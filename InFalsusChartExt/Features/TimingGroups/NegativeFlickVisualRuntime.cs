using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    /// <summary>
    /// Grouped flicks are owned by the Mod for rendering:
    /// the native spawn list entry is removed (visual only), the native judge
    /// list still performs judgement, and a VisualFlickNoteInstance draws the
    /// flick with the signed group lead. The native Track.Update negates the
    /// lead before rendering, so negative leads cannot use the native path.
    /// </summary>
    internal static class NegativeFlickVisualRuntime
    {
        private sealed class Slot
        {
            internal long Id;
            internal int Side;
            internal int Position;
            internal int Group;
            internal uint StartMs;
            internal uint EndMs;
            internal uint Flags;
            internal double Center;
            internal double Width;
            internal Vector3 Axis;
            internal bool HasAlphaTarget;
            internal OwnedFlickOpacity Opacity;
            internal GameObject Shadow;
            internal Transform ShadowRoot;
            internal bool ShadowUnavailable;
        }

        private static readonly List<Slot> Slots =
            new List<Slot>(32);
        private static readonly HashSet<long> Ids =
            new HashSet<long>();
        private static readonly Dictionary<long, VisualFlickNoteInstance>
            Instances =
                new Dictionary<long, VisualFlickNoteInstance>();
        private static int _generation = -1;
        private static int _compileGeneration = -1;
        private static IntPtr _trackOwner;
        private static int _errors;

        internal static void EnsureChart(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            int generation = ChartExtState.ChartGeneration;
            int compileGeneration = ChartExtState.CompileGeneration;
            IntPtr trackOwner = track?.Pointer ?? IntPtr.Zero;
            if (_generation == generation && _compileGeneration == compileGeneration &&
                _trackOwner == trackOwner) return;
            DisposeAll();
            _generation = generation;
            _compileGeneration = compileGeneration;
            _trackOwner = trackOwner;
            Slots.Clear();
            Ids.Clear();
            if (track == null || track.Pointer == IntPtr.Zero)
                return;
            var grouped = ChartExtState.GroupedSlots;
            for (int i = 0; i < grouped.Count; i++)
            {
                ChartExtState.GroupSlot slot = grouped[i];
                if (slot.Type != 4 || slot.Group <= 0 ||
                    ChartExtState.IndependentNativeVisualIds.Contains(slot.Id))
                    continue;
                if (!TimingGroupRuntime.TryResolveGroupedSlot(
                        slot, out IntPtr note, out _, false))
                    continue;
                if (Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) != slot.Id ||
                    slot.StartMs < 0 || slot.EndMs < slot.StartMs)
                    continue;
                bool angled = GroupPointFlight.TryGetAxis(slot.Group, out Vector3 axis);
                var item = new Slot
                {
                    Id = slot.Id,
                    Side = slot.Side,
                    Position = slot.Position,
                    Group = slot.Group,
                    // Registration can precede native spawn supplementation.
                    // Always use the compiled times, even on later calls.
                    StartMs = (uint)slot.StartMs,
                    EndMs = (uint)slot.EndMs,
                    Flags = (uint)Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.Flags),
                    Center = ReadFloat(
                        note, NativeLayoutCatalog.Note.StartCenter),
                    Width = ReadFloat(
                        note, NativeLayoutCatalog.Note.StartWidth),
                    Axis = angled ? axis : Vector3.forward,
                    HasAlphaTarget = ChartExtState.HasGroupAlphaTarget(slot.Group),
                };
                Slots.Add(item);
                Ids.Add(item.Id);
            }
        }

        internal static bool IsNegativeFlick(long id)
            => Ids.Contains(id);

        internal static void StripSpawnList(
            Il2CppSystem.Collections.Generic.Dictionary<
                IfceRef0008.IfceRef0030,
                Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            if (Ids.Count == 0 || lists == null ||
                lists.Pointer == IntPtr.Zero)
                return;
            try
            {
                for (int side = 0;
                     side < NativeLayoutCatalog.SideCount;
                     side++)
                {
                    var key = (IfceRef0008.IfceRef0030)side;
                    if (!lists.ContainsKey(key)) continue;
                    var list = lists[key];
                    if (list == null ||
                        list.Pointer == IntPtr.Zero)
                        continue;
                    IntPtr lp = list.Pointer;
                    IntPtr arr = Marshal.ReadIntPtr(
                        lp + NativeLayoutCatalog.Runtime.ListItems);
                    int count = Marshal.ReadInt32(
                        lp + NativeLayoutCatalog.Runtime.ListCount);
                    if (arr == IntPtr.Zero || count <= 0)
                        continue;
                    int capacity = Marshal.ReadInt32(
                        arr +
                        NativeLayoutCatalog.ArrayLengthOffset);
                    if (count > capacity) continue;
                    IntPtr data =
                        arr + InteropUtil.ArrayDataOffset;
                    IntPtr basePtr =
                        NativeNoteSlotTable.SlotBase(side);
                    if (basePtr == IntPtr.Zero) continue;
                    int write = 0;
                    for (int read = 0; read < count; read++)
                    {
                        int position = Marshal.ReadInt32(
                            data + read * 4);
                        if (position < 0) continue;
                        IntPtr note = basePtr +
                            position *
                            NativeLayoutCatalog.NoteStride;
                        long id = Marshal.ReadInt64(
                            note + NativeLayoutCatalog.Note.Id);
                        int type = Marshal.ReadInt32(
                            note + NativeLayoutCatalog.Note.Type);
                        if (type == 4 && Ids.Contains(id))
                            continue;
                        if (write != read)
                            Marshal.WriteInt32(
                                data + write * 4, position);
                        write++;
                    }
                    if (write != count)
                        Marshal.WriteInt32(
                            lp +
                            NativeLayoutCatalog.Runtime.ListCount,
                            write);
                }
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] negative flick strip failed: " +
                        e);
            }
        }

        internal static void Tick(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (Slots.Count == 0 ||
                track == null || track.Pointer == IntPtr.Zero)
                return;
            if (!VisualTrackFrame.TryCapture(
                    track, out VisualTrackFrame frame) ||
                !frame.IsValid)
                return;
            Vector3? shadowHome = null;
            for (int i = 0; i < Slots.Count; i++)
            {
                Slot slot = Slots[i];
                double now = frame.NowMs;
                bool hidden =
                    SceneControlRuntime.IsNoteHidden(slot.Id);
                bool beforeLine =
                    now <= slot.StartMs + 0.5;
                bool afterLine =
                    now > slot.StartMs + 0.5;
                bool judged = afterLine && IsFinalized(slot.Id);
                double lead = frame.Lead(
                    slot.Group, slot.StartMs);
                bool active = !hidden &&
                    now >= slot.StartMs - frame.MaxLeadMs &&
                    (beforeLine ||
                     (!judged && Math.Abs(lead) <= 2000.0));
                if (active)
                {
                    if (!Instances.TryGetValue(
                            slot.Id, out VisualFlickNoteInstance instance) ||
                        instance == null)
                    {
                        instance = Create(slot, frame);
                        if (instance == null) continue;
                        Instances[slot.Id] = instance;
                    }
                    float factor = slot.Opacity == null
                        ? 1f : ChartExtState.GroupAlphaAt(slot.Group, now);
                    if (factor == 0f)
                    {
                        instance.SetHidden(true);
                        SetShadowActive(slot, false);
                        continue;
                    }

                    instance.Update(frame);
                    UpdateShadow(slot, in frame, lead, ref shadowHome);
                    slot.Opacity?.Apply(frame.Alpha(lead, false), factor, slot.Shadow != null);
                }
                else if (Instances.TryGetValue(
                             slot.Id, out VisualFlickNoteInstance hiddenInstance) &&
                         hiddenInstance != null)
                {
                    hiddenInstance.SetHidden(true);
                    SetShadowActive(slot, false);
                    if (now > slot.StartMs + 2200.0)
                    {
                        hiddenInstance.Dispose();
                        Instances.Remove(slot.Id);
                        DestroyShadow(slot);
                        slot.Opacity = null;
                    }
                }
            }
        }

        private static bool IsFinalized(long id)
        {
            try
            {
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                IfceRef0008.IfceRef0024 compiled = player?.IfceRef0222;
                var records = compiled?.IfceRef0223;
                if (records == null ||
                    records.Pointer == IntPtr.Zero ||
                    !records.ContainsKey(id))
                    return false;
                Il2CppSystem.Memory<IfceRef0012.IfceRef0021> memory =
                    records[id];
                if (memory._object == null ||
                    memory._object.Pointer == IntPtr.Zero)
                    return false;
                int count = memory._length;
                if (count <= 0 || count > 4096)
                    return false;
                IntPtr arrayObject = memory._object.Pointer;
                int sliceIndex = memory._index;
                int arrayLength = Marshal.ReadInt32(
                    arrayObject +
                    NativeLayoutCatalog.ArrayLengthOffset);
                if (sliceIndex < 0 ||
                    sliceIndex + count > arrayLength)
                    return false;
                long baseOffset =
                    arrayObject.ToInt64() +
                    InteropUtil.ArrayDataOffset;
                for (int r = 0; r < count; r++)
                {
                    IntPtr record = new IntPtr(
                        baseOffset +
                        (long)(sliceIndex + r) *
                        InteropUtil.RecordStride);
                    if (Marshal.ReadByte(
                            record + InteropUtil.FinalOffset) != 0)
                        return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static VisualFlickNoteInstance Create(
            Slot slot, in VisualTrackFrame frame)
        {
            try
            {
                var descriptor = new VisualNoteDescriptor
                {
                    VisualId = slot.Id,
                    SourceId = slot.Id,
                    Kind = VisualNoteKind.Flick,
                    Lifetime = VisualNoteLifetime.NoInput,
                    TimingGroup = slot.Group,
                    Group = slot.Group,
                    Side = (uint)slot.Side,
                    StartMs = slot.StartMs,
                    EndMs = slot.EndMs,
                    Flags = slot.Flags,
                    StartCenter = slot.Center,
                    StartWidth = slot.Width,
                    EndCenter = slot.Center,
                    EndWidth = slot.Width,
                };
                var instance = new VisualFlickNoteInstance(descriptor, frame, applyGroupOpacity: false);
                if (slot.HasAlphaTarget)
                {
                    try { slot.Opacity = OwnedFlickOpacity.Bind(instance.GameObject); }
                    catch (Exception e)
                    {
                        if (_errors++ < 20)
                            ChartExtMod.Log.Warning("[ChartExt] owned flick alpha unavailable: " + e.Message);
                    }
                }
                return instance;
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] negative flick create failed: " +
                        e);
                return null;
            }
        }

        internal static void HideReplayOutput()
        {
            foreach (var instance in Instances.Values)
                instance.SetHidden(true);
        }

        internal static void ResetForChartSwitch()
        {
            DisposeAll();
            Slots.Clear();
            Ids.Clear();
            _generation = -1;
            _compileGeneration = -1;
            _trackOwner = IntPtr.Zero;
        }

        private static void DisposeAll()
        {
            foreach (VisualFlickNoteInstance instance
                     in Instances.Values)
            {
                try { instance.Dispose(); } catch { }
            }
            Instances.Clear();
            for (int i = 0; i < Slots.Count; i++)
                DestroyShadow(Slots[i]);
        }

        private static void UpdateShadow(Slot slot, in VisualTrackFrame frame, double lead, ref Vector3? shadowHome)
        {
            if (slot.ShadowUnavailable || ChartExtState.NoShadow(slot.Group))
                return;
            try
            {
                if (!TryReadConsumed(slot, out bool consumed) || (consumed && lead < 0.0))
                {
                    SetShadowActive(slot, false);
                    return;
                }

                if (slot.Shadow == null)
                    CreateShadow(slot, in frame);
                if (slot.Shadow == null)
                    return;

                Vector3 home = shadowHome ??= ReadVector3(frame.Track, NativeLayoutCatalog.Track.HomePosition);
                float centerOffset = (float)slot.Center * frame.LaneScale - frame.LaneScale * 0.5f;
                float depth = (float)frame.Distance(lead);
                // Track._gBA case 8 places the separate prefab on the ground.
                // Project the same signed trajectory as the body onto that plane.
                slot.ShadowRoot.localPosition = new Vector3(
                    home.x + centerOffset + slot.Axis.x * depth,
                    home.y,
                    home.z + slot.Axis.z * depth);
                SetShadowActive(slot, true);
            }
            catch (Exception e)
            {
                slot.ShadowUnavailable = true;
                DestroyShadow(slot);
                if (_errors++ < 20)
                    ChartExtMod.Log.Warning("[ChartExt] owned flick shadow unavailable: " + e.Message);
            }
        }

        private static bool TryReadConsumed(Slot slot, out bool consumed)
        {
            consumed = false;
            IntPtr start = NativeNoteSlotTable.SlotBase(slot.Side);
            if (start == IntPtr.Zero) return false;
            IntPtr note = start + slot.Position * NativeLayoutCatalog.NoteStride;
            if (Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) != slot.Id ||
                Marshal.ReadInt32(note + NativeLayoutCatalog.Note.Type) != 4)
                return false;
            consumed = Marshal.ReadByte(note + NativeLayoutCatalog.Note.Consumed) != 0;
            return true;
        }

        private static void CreateShadow(Slot slot, in VisualTrackFrame frame)
        {
            GameObject prefab = frame.TypedTrack.flickNoteShadowPrefab;
            if (prefab == null || frame.NotesParent == null)
            {
                slot.ShadowUnavailable = true;
                return;
            }
            slot.Shadow = UnityEngine.Object.Instantiate(prefab, frame.NotesParent, false);
            slot.Shadow.SetActive(false);
            Transform root = slot.Shadow.transform;
            Vector3 scale = root.localScale;
            scale.x = (float)slot.Width * 4f;
            root.localScale = scale;
            slot.ShadowRoot = root;
            slot.Opacity?.BindShadow(slot.Shadow);
        }

        private static void SetShadowActive(Slot slot, bool active)
        {
            if (slot.Shadow != null && slot.Shadow.activeSelf != active)
                slot.Shadow.SetActive(active);
        }

        private static void DestroyShadow(Slot slot)
        {
            if (slot.Shadow != null)
            {
                try { SetShadowActive(slot, false); } catch { }
                VisualNoteObjectUtil.Destroy(slot.Shadow);
            }
            slot.Shadow = null;
            slot.ShadowRoot = null;
        }

        private static Vector3 ReadVector3(IntPtr pointer, int offset)
        {
            return new Vector3(
                (float)ReadFloat(pointer, offset),
                (float)ReadFloat(pointer, offset + 4),
                (float)ReadFloat(pointer, offset + 8));
        }

        private static double ReadFloat(
            IntPtr note, int offset) =>
            BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(note + offset));
    }
}
