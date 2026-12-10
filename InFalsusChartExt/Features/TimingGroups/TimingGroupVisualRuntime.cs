using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// timinggroup 独立视觉时间线（tap）。
    ///
    /// 判定音符仍保留原始时间；渲染相把组内 tap 暂时改成 type=6，使原版
    /// Track 不再绘制它。这里用一份原版 TapNote 模板独立生成视觉对象，
    /// 位置、scaleY 和 alpha 都按原版 Track 的公式计算，但当前时间使用该
    /// timinggroup 自己的 W_g(t)。这样不会修改全局 `_IA` 时间线，也不会
    /// 伪造判定时间。
    /// </summary>
    internal static class TimingGroupVisualRuntime
    {
        private const int VisibleType = 6;
        private static readonly Dictionary<long, VisualEntry> Entries =
            new Dictionary<long, VisualEntry>();
        private static IntPtr _track;
        private static GameObject _template;
        private static GameObject _spanTemplate;
        private static readonly bool[] TemplateFailures = new bool[4];
        private static GameObject _sideLeftTemplate;
        private static GameObject _sideRightTemplate;
        private static List<Material> _templateMaterials;
        private static List<Material> _spanTemplateMaterials;
        private static List<Material> _sideLeftTemplateMaterials;
        private static List<Material> _sideRightTemplateMaterials;
        private static Il2Cppifapp.Game.Scenes.Game.Track.__c
            _tapPoolCallback;
        private static Transform _parent;
        private static float _rootY;
        private static Quaternion _rootRot = Quaternion.identity;
        private static Vector3 _rootScale = Vector3.one;
        private static int _rootLayer;
        private static string _chartKey;
        private static int _chartGeneration = -1;
        private static int _errors;
        private static readonly Dictionary<int, double> GroupVelocityCache =
            new Dictionary<int, double>();
        private static readonly Dictionary<int, double> GroupNowVisualCache =
            new Dictionary<int, double>();
        private static int _groupCacheFrame = -1;
        private static int _lastSpawnFlipFrame = -1;
        private static readonly List<long> DeadEntryIds =
            new List<long>();

        private readonly struct FlipTarget
        {
            internal FlipTarget(IntPtr address, int currentType, int targetType)
            {
                Address = address;
                CurrentType = currentType;
                TargetType = targetType;
            }

            internal IntPtr Address { get; }
            internal int CurrentType { get; }
            internal int TargetType { get; }
        }

        private static readonly List<FlipTarget> FlipTargets =
            new List<FlipTarget>();

        private sealed class VisualEntry
        {
            public GameObject Go;
            public Il2Cppifapp.Game.Scenes.Game.TapNote Note;
            public MeshRenderer Renderer;
            public OwnedTapAlpha GroupAlpha;
            public float RootY;
            public Quaternion RootRot;
            public Vector3 RootScale;
            public bool Visible;
            public int EndMs;
            public int TemplateKind;
            public readonly List<Material> OwnedMaterials =
                new List<Material>(4);
        }

        internal static void ApplyFlip(
            bool spawnPhase, IntPtr trackPtr = default)
        {
            try
            {
                if (spawnPhase)
                {
                    int frame = Time.frameCount;
                    if (_lastSpawnFlipFrame == frame)
                        return;
                    _lastSpawnFlipFrame = frame;
                    if (trackPtr != IntPtr.Zero && ChartExtState.LastChartIsExtension &&
                        ChartExtState.GroupedSlots.Count != 0)
                        PrepareTapTemplates(new Il2Cppifapp.Game.Scenes.Game.Track(trackPtr));
                }
                FlipTargets.Clear();
                var slots = ChartExtState.GroupedSlots;
                double nowMs = spawnPhase
                    ? TimingGroupRuntime.CurrentMs()
                    : double.NaN;
                double windowEnd = spawnPhase
                    ? nowMs + (trackPtr != IntPtr.Zero
                        ? VisualSpawnTiming.MaxLeadMs(trackPtr)
                        : 4000.0) + 1000.0
                    : double.NaN;
                double windowStart = spawnPhase
                    ? nowMs - 3000.0
                    : double.NaN;
                if (!spawnPhase)
                {
                    // A chart recompile can invalidate the locked slot
                    // identity after a note was flipped to type 6. Restore
                    // by raw side/position first; otherwise the note stays
                    // hidden forever because the identity check skips it.
                    for (int i = 0; i < slots.Count; i++)
                    {
                        var s = slots[i];
                        if (s.Type != 1 ||
                            ChartExtState.BombIds.Contains(s.Id))
                            continue;
                        RestoreRawSlotType(s);
                    }
                }
                for (int i = 0; i < slots.Count; i++)
                {
                    var s = slots[i];
                    if (s.Type != 1) continue;
                    if (spawnPhase &&
                        (s.StartMs > windowEnd ||
                         s.EndMs < windowStart))
                        continue;
                    if (!TimingGroupRuntime.TryResolveGroupedSlot(
                            s, out IntPtr note, out int currentType, true))
                    {
                        // Owner/generation can change during a chart rebuild.
                        // If the raw slot still holds the same note id, hide
                        // it by position; otherwise leave it to native.
                        if (!TryResolveRawSlot(
                                s,
                                out note,
                                out currentType,
                                out bool sameId) ||
                            !sameId)
                        {
                            LogFlipIdentityMismatch(s);
                            continue;
                        }
                    }
                    if (ChartExtState.BombIds.Contains(s.Id))
                        continue;
                    if (spawnPhase)
                    {
                        int lane = Marshal.ReadInt32(
                            note + NativeLayoutCatalog.Note.Lane);
                        int width = Marshal.ReadInt32(note + NativeLayoutCatalog.Note.PackedStartWidth);
                        GameObject template = TemplateFor(lane, width);
                        if (template == null)
                        {
                            // Never hide the native note when the replacement
                            // template for this lane is not ready.
                            continue;
                        }
                    }
                    int targetType = spawnPhase ? VisibleType : s.Type;
                    if (currentType == targetType) continue;
                    if ((spawnPhase && currentType != s.Type) ||
                        (!spawnPhase && currentType != VisibleType))
                    {
                        LogFlipIdentityMismatch(s);
                        continue;
                    }
                    FlipTargets.Add(new FlipTarget(
                        note + NativeLayoutCatalog.Note.Type,
                        currentType,
                        targetType));
                }

                int written = 0;
                try
                {
                    for (; written < FlipTargets.Count; written++)
                    {
                        FlipTarget target = FlipTargets[written];
                        Marshal.WriteInt32(target.Address, target.TargetType);
                    }
                }
                catch (Exception e)
                {
                    RollbackFlipWrites(written);
                    if (_errors++ < 20)
                        ChartExtMod.Log.Error(
                            "[ChartExt] timing visual type flip failed and " +
                            "was rolled back: " + e.Message);
                }
            }
            catch (Exception e)
            {
                RollbackFlipWrites(FlipTargets.Count);
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] timing visual flip failed: " + e.Message);
            }
            finally
            {
                FlipTargets.Clear();
            }
        }

        private static void RollbackFlipWrites(int count)
        {
            for (int i = Math.Min(count, FlipTargets.Count) - 1;
                 i >= 0;
                 i--)
            {
                FlipTarget target = FlipTargets[i];
                try
                {
                    if (Marshal.ReadInt32(target.Address) ==
                        target.TargetType)
                        Marshal.WriteInt32(
                            target.Address, target.CurrentType);
                }
                catch { }
            }
        }

        private static void LogFlipIdentityMismatch(
            ChartExtState.GroupSlot slot)
        {
            if (_errors++ >= 20) return;
            ChartExtMod.Log.Warning(
                $"[ChartExt] timing visual flip skipped: " +
                $"side={slot.Side} pos={slot.Position} id={slot.Id} " +
                $"owner/gen changed");
        }

        private static void RestoreRawSlotType(
            ChartExtState.GroupSlot slot)
        {
            try
            {
                IntPtr basePtr =
                    NativeNoteSlotTable.SlotBase(slot.Side);
                if (basePtr == IntPtr.Zero)
                    return;
                IntPtr note = basePtr +
                    slot.Position * NativeLayoutCatalog.NoteStride;
                if (Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.Type) ==
                    VisibleType)
                {
                    Marshal.WriteInt32(
                        note + NativeLayoutCatalog.Note.Type,
                        1);
                }
            }
            catch
            {
            }
        }

        private static bool TryResolveRawSlot(
            ChartExtState.GroupSlot slot,
            out IntPtr note,
            out int currentType,
            out bool sameId)
        {
            note = IntPtr.Zero;
            currentType = 0;
            sameId = false;
            try
            {
                if (slot.Side < 0 || slot.Position < 0)
                    return false;
                IntPtr basePtr =
                    NativeNoteSlotTable.SlotBase(slot.Side);
                if (basePtr == IntPtr.Zero)
                    return false;
                note = basePtr +
                    slot.Position * NativeLayoutCatalog.NoteStride;
                sameId = Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.Id) == slot.Id;
                currentType = Marshal.ReadInt32(
                    note + NativeLayoutCatalog.Note.Type);
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            try
            {
                if (!TimingGroupRuntime.Active ||
                    track == null || track.Pointer == IntPtr.Zero)
                    return;
                PrepareTapTemplates(track);

                if (!VisualTrackFrame.TryCapture(
                        track, out VisualTrackFrame frame) ||
                    !frame.IsValid)
                    return;
                double maxLeadMs = frame.MaxLeadMs;
                double nowMs = frame.NowMs;
                double windowEnd = nowMs + maxLeadMs + 1000.0;
                double windowStart = nowMs - 3000.0;
                int frameIndex = Time.frameCount;
                if (_groupCacheFrame != frameIndex)
                {
                    _groupCacheFrame = frameIndex;
                    GroupVelocityCache.Clear();
                    GroupNowVisualCache.Clear();
                }

                var slots = ChartExtState.GroupedSlots;
                for (int i = 0; i < slots.Count; i++)
                {
                    var slot = slots[i];
                    if (slot.Type != 1) continue;
                    if (slot.StartMs > windowEnd ||
                        slot.EndMs < windowStart)
                        continue;
                    if (!TimingGroupRuntime.TryResolveGroupedSlot(
                            slot, out IntPtr note, out _, true))
                        continue;
                    long id = Marshal.ReadInt64(
                        note + NativeLayoutCatalog.Note.Id);
                    if (ChartExtState.BombIds.Contains(id))
                        continue;

                    int be = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.StartMs);
                    int end = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.EndMs);
                    int lane = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.Lane);
                    int width = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.PackedStartWidth);
                    if (lane < 0 || lane > 5) continue;
                    if (!GroupNowVisualCache.TryGetValue(
                            slot.Group, out double nowVisual))
                    {
                        nowVisual = TimingGroupRuntime.VisualTimeMs(
                            slot.Group, nowMs);
                        GroupNowVisualCache[slot.Group] = nowVisual;
                    }
                    double lead = TimingGroupRuntime.VisualTimeMs(
                        slot.Group, be) - nowVisual;
                    bool consumed = Marshal.ReadByte(
                        note + NativeLayoutCatalog.Note.Consumed) != 0;
                    bool groupHidden =
                        SceneControlRuntime.IsNoteHidden(id);
                    // Negative-speed groups approach the line with a negative
                    // lead. Pick the approaching side from the local group
                    // velocity so notes still disappear after crossing.
                    double alignment = Math.Abs(lead);
                    if (!GroupVelocityCache.TryGetValue(
                            slot.Group, out double groupVelocity))
                    {
                        groupVelocity =
                            TimingGroupRuntime.DebugWGroup(
                                slot.Group, nowMs) -
                            TimingGroupRuntime.DebugWGroup(
                                slot.Group, nowMs - 1.0);
                        GroupVelocityCache[slot.Group] = groupVelocity;
                    }
                    bool approaching = groupVelocity >= 0.0
                        ? lead >= 0.0
                        : lead <= 0.0;
                    bool negativeGroup = groupVelocity < 0.0;
                    // 该音符到达前 W(t) 会先越过 W(be) 再折返时，物件会提前
                    // 过线、后退、再回到判定线。此时只显示“速度为负且位于
                    // 近侧”的接近段，避免远端驶来与近侧折返叠成两段运动。
                    bool crossesBack =
                        TimingGroupRuntime.CrossesBackAfter(
                            slot.Group, nowMs, be);
                    bool visible = !groupHidden &&
                        alignment <= maxLeadMs && !consumed &&
                        (crossesBack
                            ? negativeGroup && lead <= 0.0
                            : approaching);
                    if (!visible)
                    {
                        if (Entries.TryGetValue(id, out VisualEntry hidden))
                        {
                            if (hidden.Visible)
                            {
                                try { hidden.Go.SetActive(false); }
                                catch { }
                                hidden.Visible = false;
                            }
                            hidden.EndMs = end;
                            if (nowMs > end + 2000.0)
                            {
                                DestroyEntry(hidden);
                                Entries.Remove(id);
                            }
                        }
                        continue;
                    }

                    Entries.TryGetValue(id, out VisualEntry e);
                    if (e != null && e.TemplateKind != TemplateKind(lane, width))
                    {
                        DestroyEntry(e);
                        Entries.Remove(id);
                        e = null;
                    }
                    if (e == null)
                    {
                        e = CreateEntry(lane, width, slot.Group);
                        if (e == null) continue;
                        Entries[id] = e;
                    }
                    e.EndMs = end;
                    Transform tr = e.Go.transform;
                    // Negative speed starts on the player-near side and moves
                    // toward the far side. Keep the signed Z, but clamp the
                    // near end so it stays in front of the camera.
                    double distance = frame.Distance(lead);
                    if (negativeGroup && distance < 0.0)
                    {
                        double nearLimit =
                            -frame.Distance(maxLeadMs * 0.5);
                        if (nearLimit < 0.0 && distance < nearLimit)
                            distance = nearLimit;
                    }
                    float normalized =
                        VisualTapNoteInstance.NormalizedDistance(
                            in frame,
                            distance);
                    if (lane >= 1 && lane <= 4)
                    {
                        tr.localPosition = GroupPointFlight.Apply(
                            slot.Group, new Vector3(
                                frame.LaneX(lane, width),
                                0f,
                                (float)distance),
                            0f, (float)distance);
                        tr.localRotation = frame.CenterRotation;
                        tr.localScale = new Vector3(
                            width * frame.CenterScale.x,
                            2f * normalized + frame.CenterScale.y,
                            frame.CenterScale.z);
                    }
                    else if (lane == 0)
                    {
                        tr.localPosition = GroupPointFlight.Apply(
                            slot.Group, new Vector3(
                                frame.SideLeftPosition.x,
                                frame.SideLeftPosition.y,
                                frame.SideLeftPosition.z + (float)distance),
                            frame.SideLeftPosition.z, (float)distance);
                        tr.localRotation = frame.SideLeftRotation;
                        tr.localScale = new Vector3(
                            1.08f,
                            frame.SideScaleY,
                            2f * normalized + frame.SideScaleZ);
                    }
                    else
                    {
                        tr.localPosition = GroupPointFlight.Apply(
                            slot.Group, new Vector3(
                                frame.SideRightPosition.x,
                                frame.SideRightPosition.y,
                                frame.SideRightPosition.z + (float)distance),
                            frame.SideRightPosition.z, (float)distance);
                        tr.localRotation = frame.SideRightRotation;
                        tr.localScale = new Vector3(
                            1.08f,
                            frame.SideScaleY,
                            2f * normalized + frame.SideScaleZ);
                    }

                    float alpha = frame.Alpha(lead, false);
                    if (e.Note != null && e.Note.Pointer != IntPtr.Zero)
                        e.Note._ybA(e.GroupAlpha.Apply(e.Note, slot.Group, nowMs, alpha));
                    if (!e.Visible)
                    {
                        e.Go.SetActive(true);
                        e.Visible = true;
                    }
                }

                // Entries whose slot fell out of the window are no longer
                // visited above; prune them after their own end time.
                if ((frameIndex & 31) == 0)
                {
                    DeadEntryIds.Clear();
                    foreach (var pair in Entries)
                    {
                        if (nowMs > pair.Value.EndMs + 2000.0)
                            DeadEntryIds.Add(pair.Key);
                    }
                    for (int i = 0; i < DeadEntryIds.Count; i++)
                    {
                        long id = DeadEntryIds[i];
                        if (!Entries.TryGetValue(id, out VisualEntry dead))
                            continue;
                        DestroyEntry(dead);
                        Entries.Remove(id);
                    }
                }
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error("[ChartExt] timing visual tick failed: " +
                                          e.Message);
            }
        }

        internal static void HideReplayOutput()
        {
            foreach (var entry in Entries.Values)
            {
                if (entry.Go != null) entry.Go.SetActive(false);
                entry.Visible = false;
            }
        }

        internal static void ResetForChartSwitch()
        {
            _chartKey = null;
            _chartGeneration = -1;
            _track = IntPtr.Zero;
            DestroyEntries();
            DestroyTemplates();
        }

        /// <summary>
        /// Restore native visibility type after the render phase. A failed
        /// per-slot flip/restore transaction must not leave a tap at type 6,
        /// which is render-only and therefore not judged.
        /// </summary>
        internal static void RestoreAllVisualTypes()
        {
            var slots = ChartExtState.GroupedSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.Type != 1 ||
                    ChartExtState.BombIds.Contains(slot.Id))
                    continue;
                RestoreRawSlotType(slot);
            }
        }

        private static VisualEntry CreateEntry(int lane, int width, int group)
        {
            GameObject go = null;
            List<Material> materials = null;
            try
            {
                GameObject source = TemplateFor(lane, width);
                if (source == null) return null;
                Transform sourceTransform = source.transform;
                go = UnityEngine.Object.Instantiate(source);
                go.name = "IFCE_TGTap";
                Transform tr = go.transform;
                if (_parent != null && _parent.Pointer != IntPtr.Zero)
                    tr.SetParent(_parent, false);
                tr.localPosition = sourceTransform.localPosition;
                tr.localRotation = sourceTransform.localRotation;
                tr.localScale = sourceTransform.localScale;
                go.layer = source.layer;
                materials = CloneMaterials(go);
                go.SetActive(true);
                var note = go.GetComponent<Il2Cppifapp.Game.Scenes.Game.TapNote>();
                var mr2 = Marshal.ReadIntPtr(
                        note.Pointer +
                        NativeLayoutCatalog.TapNote.MeshRenderer) != IntPtr.Zero
                    ? new MeshRenderer(Marshal.ReadIntPtr(
                        note.Pointer +
                        NativeLayoutCatalog.TapNote.MeshRenderer))
                    : go.GetComponent<MeshRenderer>();
                bool hasGroupAlpha = ChartExtState.HasGroupAlphaTarget(group);
                Material material = null;
                if (mr2 != null)
                {
                    material = hasGroupAlpha ? mr2.sharedMaterial : mr2.material;
                    Marshal.WriteIntPtr(
                        note.Pointer +
                        NativeLayoutCatalog.TapNote.RuntimeMaterial,
                        material.Pointer);
                }
                ApplyTapGuideSetting(go, tr, note);
                var result = new VisualEntry
                {
                    Go = go, Note = note, Renderer = mr2,
                    GroupAlpha = hasGroupAlpha
                        ? OwnedTapAlpha.Bind(go, mr2, material, materials, lane == 0 || lane == 5) : default,
                    TemplateKind = TemplateKind(lane, width),
                    RootY = tr.localPosition.y,
                    RootRot = tr.localRotation,
                    RootScale = tr.localScale,
                    Visible = true,
                };
                result.OwnedMaterials.AddRange(materials);
                materials = null;
                return result;
            }
            catch (Exception e)
            {
                DestroyMaterials(materials);
                try
                {
                    if (go != null)
                        UnityEngine.Object.Destroy(go);
                }
                catch { }
                if (_errors++ < 20)
                    ChartExtMod.Log.Error("[ChartExt] timing visual create failed: " +
                                          e.Message);
                return null;
            }
        }

        private static GameObject CloneTemplate(
            GameObject prefab, string name,
            out List<Material> materials)
        {
            materials = null;
            if (prefab == null || prefab.Pointer == IntPtr.Zero) return null;
            GameObject tpl = null;
            try
            {
                tpl = UnityEngine.Object.Instantiate(prefab);
                tpl.name = name;
                tpl.SetActive(false);
                materials = CloneMaterials(tpl);
                return tpl;
            }
            catch
            {
                DestroyMaterials(materials);
                materials = null;
                try
                {
                    if (tpl != null)
                        UnityEngine.Object.Destroy(tpl);
                }
                catch { }
                return null;
            }
        }

        private static int TemplateKind(int lane, int width) => lane == 0 ? 2 : lane == 5 ? 3 : width > 1 ? 1 : 0;

        private static GameObject TemplateFor(int lane, int width) => TemplateKind(lane, width) switch
        {
            0 => _template,
            1 => _spanTemplate,
            2 => _sideLeftTemplate,
            _ => _sideRightTemplate,
        };

        private static void PrepareTapTemplates(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            string key = ChartExtState.LastChartName ?? "";
            int generation = ChartExtState.ChartGeneration;
            if (_track != track.Pointer || _chartGeneration != generation ||
                !string.Equals(key, _chartKey, StringComparison.Ordinal))
            {
                DestroyEntries();
                DestroyTemplates();
                _track = track.Pointer;
                _chartKey = key;
                _chartGeneration = generation;
            }
            EnsureTapTemplate(track);
        }

        private static GameObject BuildTemplate(GameObject prefab, string name, int kind, out List<Material> materials)
        {
            materials = null;
            if (TemplateFailures[kind]) return null;
            GameObject template = CloneTemplate(prefab, name, out materials);
            if (template == null)
            {
                TemplateFailures[kind] = true;
                ChartExtMod.Log.Error("[ChartExt] timing tap template unavailable: " + name);
            }
            return template;
        }

        private static void EnsureTapTemplate(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            try
            {
                if (_parent == null)
                {
                    try { _parent = track.transform.Find("NotesContainer"); }
                    catch { }
                    if (_parent == null)
                    {
                        var found = GameObject.Find("NotesContainer");
                        if (found != null) _parent = found.transform;
                    }
                }
                if (_template == null)
                {
                    _template = BuildTemplate(
                        track.notePrefab,
                        "IFCE_TGTapTemplate", 0,
                        out _templateMaterials);
                    ApplyTapGuideSetting(
                        _template,
                        _template?.transform,
                        _template?.GetComponent<
                            Il2Cppifapp.Game.Scenes.Game.TapNote>());
                }
                if (_spanTemplate == null)
                {
                    _spanTemplate = BuildTemplate(track.noteSpanPrefab,
                        "IFCE_TGTapSpanTemplate", 1, out _spanTemplateMaterials);
                    ApplyTapGuideSetting(_spanTemplate, _spanTemplate?.transform,
                        _spanTemplate?.GetComponent<Il2Cppifapp.Game.Scenes.Game.TapNote>());
                }
                if (_sideLeftTemplate == null)
                {
                    _sideLeftTemplate = BuildTemplate(
                        track.sideNotePrefab,
                        "IFCE_TGTapSideLeftTemplate", 2,
                        out _sideLeftTemplateMaterials);
                    ApplyTapGuideSetting(
                        _sideLeftTemplate,
                        _sideLeftTemplate?.transform,
                        _sideLeftTemplate?.GetComponent<
                            Il2Cppifapp.Game.Scenes.Game.TapNote>());
                }
                if (_sideRightTemplate == null)
                {
                    _sideRightTemplate = BuildTemplate(
                        track.sideNoteAltPrefab,
                        "IFCE_TGTapSideRightTemplate", 3,
                        out _sideRightTemplateMaterials);
                    ApplyTapGuideSetting(
                        _sideRightTemplate,
                        _sideRightTemplate?.transform,
                        _sideRightTemplate?.GetComponent<
                            Il2Cppifapp.Game.Scenes.Game.TapNote>());
                }
                if (_template != null)
                {
                    Transform tr = _template.transform;
                    _rootY = tr.localPosition.y;
                    _rootRot = tr.localRotation;
                    _rootScale = tr.localScale;
                    _rootLayer = _template.layer;
                }
            }
            catch { }
        }

        private static void ApplyTapGuideSetting(
            GameObject gameObject,
            Transform root,
            Il2Cppifapp.Game.Scenes.Game.TapNote note)
        {
            if (gameObject == null || root == null || note == null)
                return;
            try
            {
                _tapPoolCallback ??= new
                    Il2Cppifapp.Game.Scenes.Game.Track.__c();
                var tuple = new Il2CppSystem.ValueTuple<
                    GameObject,
                    Transform,
                    Il2Cppifapp.Game.Scenes.Game.TapNote>(
                        gameObject, root, note);
                _tapPoolCallback._LBA(tuple);
            }
            catch { }
        }

        private static List<Material> CloneMaterials(GameObject root)
        {
            var owned = new List<Material>(4);
            if (root == null || root.Pointer == IntPtr.Zero)
                return owned;
            try
            {
                var mrs =
                    root.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0;
                     mrs != null && i < mrs.Length;
                     i++)
                {
                    MeshRenderer renderer = mrs[i];
                    if (renderer == null ||
                        renderer.sharedMaterial == null)
                        continue;
                    Material clone = new Material(
                        renderer.sharedMaterial);
                    try
                    {
                        renderer.sharedMaterial = clone;
                        owned.Add(clone);
                    }
                    catch
                    {
                        UnityEngine.Object.Destroy(clone);
                        throw;
                    }
                }
                return owned;
            }
            catch
            {
                DestroyMaterials(owned);
                throw;
            }
        }

        private static void DestroyEntries()
        {
            foreach (var e in Entries.Values)
                DestroyEntry(e);
            Entries.Clear();
        }

        private static void DestroyEntry(VisualEntry entry)
        {
            if (entry == null) return;
            DestroyMaterials(entry.OwnedMaterials);
            entry.OwnedMaterials.Clear();
            try
            {
                if (entry.Go != null)
                    UnityEngine.Object.Destroy(entry.Go);
            }
            catch { }
        }

        private static void DestroyTemplates()
        {
            Array.Clear(TemplateFailures, 0, TemplateFailures.Length);
            DestroyMaterials(_templateMaterials);
            _templateMaterials = null;
            DestroyMaterials(_spanTemplateMaterials);
            _spanTemplateMaterials = null;
            try { if (_spanTemplate != null) UnityEngine.Object.Destroy(_spanTemplate); }
            catch { }
            _spanTemplate = null;
            DestroyMaterials(_sideLeftTemplateMaterials);
            _sideLeftTemplateMaterials = null;
            DestroyMaterials(_sideRightTemplateMaterials);
            _sideRightTemplateMaterials = null;
            try { if (_template != null) UnityEngine.Object.Destroy(_template); }
            catch { }
            try
            {
                if (_sideLeftTemplate != null)
                    UnityEngine.Object.Destroy(_sideLeftTemplate);
            }
            catch { }
            try
            {
                if (_sideRightTemplate != null)
                    UnityEngine.Object.Destroy(_sideRightTemplate);
            }
            catch { }
            _template = null;
            _sideLeftTemplate = null;
            _sideRightTemplate = null;
            _parent = null;
            _rootY = 0f;
            _rootRot = Quaternion.identity;
            _rootScale = Vector3.one;
            _rootLayer = 0;
        }

        private static void DestroyMaterials(
            IReadOnlyList<Material> materials)
        {
            if (materials == null)
                return;
            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                try
                {
                    if (material != null && material.Pointer != IntPtr.Zero)
                        UnityEngine.Object.Destroy(material);
                }
                catch
                {
                }
            }
        }
    }

}
