using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Owns only Skynote native records, slot bindings and candidate lifetimes.</summary>
    internal static class SkynoteRuntime
    {
        private sealed class Binding
        {
            internal SkynoteDescriptor Note;
            internal IntPtr Native, Record;
            internal bool Done;
        }

        private static SkynoteBindingSource _source;
        private static SkynotePlan _plan;
        private static IntPtr _owner, _player, _key, _notes, _events;
        private static long _sequence, _bindingSequence, _lastPlayerCompile;
        private static bool _ready;
        private static readonly IntPtr[] SideBases = new IntPtr[NativeLayoutCatalog.SideCount];
        private static readonly int[] SideCounts = new int[NativeLayoutCatalog.SideCount];
        private static readonly Dictionary<long, Binding> Bindings = new();
        private static readonly List<Binding> Due = new();
        private static readonly List<Binding> Active = new();
        private static int _cursor;
        private static int _errors;
        private static bool _failed;
        private static double _lastNow = double.NaN;

        internal static SkynotePlan CurrentPlan => ChartRuntimeContext.IsActive
            ? ChartRuntimeContext.Current?.Skynotes : null;
        internal static SkynotePlan OwnedPlan => IsCurrent(Il2Cppifapp.Game.LogicalNotePlayer._Qe) ? _plan : null;
        internal static bool IsManaged(long id) => OwnedPlan?.NativeIds.Contains(id) == true;
        internal static bool IsManagedFor(Il2Cppifapp.Game.LogicalNotePlayer player, long id) =>
            IsCurrent(player) && _plan.NativeIds.Contains(id);
        internal static bool IsSettled(long id) => _ready && OwnedPlan != null &&
            Bindings.TryGetValue(id, out var binding) && binding.Done;
        internal static bool IsVisualCurrent(SkynotePlan plan) => _ready && ReferenceEquals(plan, OwnedPlan);

        internal static void InstallOwnedSource(Il2Cpp_b._R model, string key)
        {
            if (CurrentPlan == null) return;
            var source = new SkynoteBindingSource(ChartRuntimeContext.Current, key, model);
            ResetForChartSwitch();
            _source = source;
        }

        internal static void InstallParsedSource(byte[] encoded, string key)
        {
            if (CurrentPlan == null) return;
            var source = new SkynoteBindingSource(ChartRuntimeContext.Current, key, encoded);
            ResetForChartSwitch();
            _source = source;
        }

        internal static void BeginCompile(Il2Cppifapp.Game.LogicalNotePlayer player)
        {
            if (_source == null || player == null) return;
            long next = ++_sequence;
            if (player.Pointer == _player) _lastPlayerCompile = next;
        }

        private static bool IsCurrent(Il2Cppifapp.Game.LogicalNotePlayer player)
        {
            if (_source == null || !_source.IsInstalled || _plan == null ||
                !ReferenceEquals(_source.Frame.Skynotes, _plan) || player == null ||
                player.Pointer != _player || _bindingSequence != _lastPlayerCompile) return false;
            IntPtr p = player.Pointer;
            return Marshal.ReadIntPtr(p + SkynoteBindingSource.CompiledOffset) == _owner &&
                Marshal.ReadIntPtr(p + SkynoteBindingSource.KeyOffset) == _key &&
                Marshal.ReadIntPtr(p + SkynoteBindingSource.TupleOffset + 16) == _notes &&
                Marshal.ReadIntPtr(p + SkynoteBindingSource.TupleOffset + 24) == _events;
        }

        internal static IntPtr SideView(int side, out int count)
        {
            count = 0;
            if ((uint)side >= SideBases.Length || OwnedPlan == null) return IntPtr.Zero;
            count = SideCounts[side]; return SideBases[side];
        }

        internal static void RequireReady()
        {
            if (CurrentPlan != null && (!_ready || _failed || OwnedPlan == null))
                throw new InvalidOperationException("Custom Skynote compilation is not ready");
        }

        internal static void OnChartCompiled(Il2Cppifapp.Game.LogicalNotePlayer player)
        {
            // A foreign/pre-install compile must not reset a valid chart's table.
            if (_source == null || player == null || !_source.Matches(player.Pointer)) return;
            SkynotePlan plan = CurrentPlan;
            var compiled = player._ve;
            if (plan == null || compiled == null) return;
            ResetBindings();
            _plan = plan; _player = player.Pointer; _owner = compiled.Pointer;
            _key = Marshal.ReadIntPtr(_player + SkynoteBindingSource.KeyOffset);
            _notes = Marshal.ReadIntPtr(_player + SkynoteBindingSource.TupleOffset + 16);
            _events = Marshal.ReadIntPtr(_player + SkynoteBindingSource.TupleOffset + 24);
            _bindingSequence = _lastPlayerCompile = ++_sequence;
            var next = new Dictionary<long, Binding>();
            long differingId = -1;
            try
            {
                if (!InteropUtil.ResolveRecordLayout())
                    throw new InvalidOperationException("Unsupported Skynote record layout");
                var recordAddresses = new HashSet<IntPtr>();
                var descriptors = new Dictionary<long, SkynoteDescriptor>();
                foreach (var note in plan.Notes)
                    if (note.NativeId >= 0) descriptors.Add(note.NativeId, note);
                var sides = compiled._vC;
                var views = new IntPtr[SideBases.Length];
                var counts = new int[SideCounts.Length];
                for (int side = 0; side < views.Length; side++)
                {
                    var key = (Il2Cpp_b._CA)side;
                    if (!sides.ContainsKey(key)) continue;
                    views[side] = SkynoteBindingSource.SideView(sides[key], out counts[side]);
                }
                Array.Copy(views, SideBases, views.Length);
                Array.Copy(counts, SideCounts, counts.Length);
                for (int side = 0; side < views.Length; side++)
                {
                    for (int position = 0; position < counts[side]; position++)
                    {
                        IntPtr native = views[side] + position * NativeLayoutCatalog.NoteStride;
                        long id = Marshal.ReadInt64(native + NativeLayoutCatalog.Note.Id);
                        if (!descriptors.TryGetValue(id, out var descriptor)) continue;
                        differingId = id;
                        if (Marshal.ReadInt32(native + NativeLayoutCatalog.Note.Type) != 1 ||
                            Marshal.ReadInt32(native + NativeLayoutCatalog.Note.StartMs) != descriptor.TimeMs ||
                            Marshal.ReadInt32(native + NativeLayoutCatalog.Note.EndMs) != descriptor.TimeMs ||
                            Marshal.ReadInt32(native + NativeLayoutCatalog.Note.PackedStartWidth) != 1 ||
                            !compiled._XC.ContainsKey(id))
                            throw new InvalidOperationException("Invalid native Skynote carrier");
                        var memory = compiled._XC[id];
                        if (memory._object == null || memory._length != 1 || memory._index < 0 ||
                            memory._index >= Marshal.ReadInt32(memory._object.Pointer + NativeLayoutCatalog.ArrayLengthOffset))
                            throw new InvalidOperationException("Skynote must own exactly one native Tap record");
                        IntPtr record = new IntPtr(memory._object.Pointer.ToInt64() + InteropUtil.ArrayDataOffset +
                            (long)memory._index * NativeLayoutCatalog.Record.Stride);
                        if (!recordAddresses.Add(record))
                            throw new InvalidOperationException("Skynote carriers share a native record");
                        next.Add(id, new Binding { Note = descriptor, Native = native, Record = record });
                    }
                }
                if (next.Count != plan.NativeIds.Count)
                {
                    foreach (long id in plan.NativeIds) if (!next.ContainsKey(id)) { differingId = id; break; }
                    throw new InvalidOperationException("Incomplete native Skynote bindings");
                }
                foreach (var pair in next) Bindings.Add(pair.Key, pair.Value);
                foreach (var descriptor in plan.Notes)
                    if (descriptor.NativeId >= 0) Due.Add(Bindings[descriptor.NativeId]);
                if (Due.Count != 0) SkynoteInput.Start();
                _ready = true;
            }
            catch (Exception error)
            {
                _failed = true;
                SkynoteInput.Stop();
                Bindings.Clear(); Due.Clear(); Active.Clear();
                ChartExtMod.Log.Error("[ChartExt] Skynote binding failed: " + new InvalidOperationException("key=" + _source.Frame.ChartKey +
                    " generation=" + _source.Frame.Generation + " compile=" + _bindingSequence +
                    " expected=" + plan.NativeIds.Count + " actual=" + next.Count + " first=" + differingId, error));
            }
        }

        internal static unsafe void AfterNativeJudge(Il2Cpp_E._VD judge)
        {
            SkynotePlan plan = CurrentPlan;
            if (plan == null || plan.NativeIds.Count == 0) return;
            try
            {
                bool action = SkynoteInput.ReadAction();
                if (!SkynoteInput.Gate || judge == null ||
                    !BuildProfile.Supports(NativeCapability.BombJudge)) return;
                var player = Il2Cppifapp.Game.LogicalNotePlayer._Qe;
                var compiled = player?._ve;
                if (compiled == null) return;
                if (!_ready || _failed || !IsCurrent(player) || !ReferenceEquals(plan, _plan)) return;
                double now = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(
                    judge.Pointer + NativeLayoutCatalog.SkyJudge.ChartTime)) * 1000.0;
                float cursor = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(
                    judge.Pointer + NativeLayoutCatalog.SkyJudge.CursorX));
                if (!double.IsFinite(now) || !float.IsFinite(cursor)) return;
                if (now + 0.001 < _lastNow)
                {
                    _cursor = 0; Active.Clear(); SkynoteInput.Suppress(); action = false;
                }
                _lastNow = now;
                if (!SkynoteNativeBridge.EnsurePresentationQueue(judge)) return;
                var track = Il2Cppifapp.Game.Scenes.Game.Track._a;
                if (track == null) return;
                bool auto = AutoplayRuntime.Enabled && !AutoplayRuntime.GroundOnly &&
                    AutoplayScoreGuard.EnsureRunGuard();
                while (_cursor < Due.Count && Due[_cursor].Note.TimeMs - 50.0 <= now)
                    Active.Add(Due[_cursor++]);
                for (int i = Active.Count - 1; i >= 0; i--)
                {
                    Binding binding = Active[i];
                    if (binding.Done) { Active.RemoveAt(i); continue; }
                    IntPtr note = binding.Native;
                    long id = binding.Note.NativeId;
                    if (Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) != id ||
                        Marshal.ReadInt32(note + NativeLayoutCatalog.Note.Type) != 1 || !compiled._XC.ContainsKey(id)) continue;
                    byte* record = (byte*)binding.Record;
                    if (record[InteropUtil.FinalOffset] != 0)
                    { binding.Done = true; Active.RemoveAt(i); continue; }
                    // Skynote uses now - authored time; ordinary native windows
                    // and the independent visual clock remain unchanged.
                    double delta = now - binding.Note.TimeMs;
                    if (!double.IsFinite(delta)) continue;
                    byte oldGrade = record[InteropUtil.JudgmentOffset];
                    byte grade = oldGrade;
                    bool final = false;
                    bool automaticAction = auto && now >= binding.Note.TimeMs;
                    bool hit = automaticAction || (action && SkynoteJudgment.Covers(
                        binding.Note.Center, binding.Note.Width, cursor));
                    // Auto samples the exact target even after a delayed frame.
                    double judgedDelta = automaticAction ? 0.0 : delta;
                    SkynoteJudgment.Step(judgedDelta, hit, ref grade, ref final);
                    Vector3 position = final
                        ? track._dBA(grade == 1 || automaticAction ? (float)binding.Note.Center : cursor)
                        : default;
                    record[InteropUtil.JudgmentOffset] = grade;
                    record[InteropUtil.FinalOffset] = final ? (byte)1 : (byte)0;
                    if (!final) continue;
                    bool queued;
                    try { queued = SkynoteNativeBridge.EnqueuePresentation(id, -1, -1, *(long*)record, position); }
                    catch
                    {
                        record[InteropUtil.JudgmentOffset] = oldGrade;
                        record[InteropUtil.FinalOffset] = 0;
                        throw;
                    }
                    if (!queued)
                    {
                        record[InteropUtil.JudgmentOffset] = oldGrade;
                        record[InteropUtil.FinalOffset] = 0;
                        continue;
                    }
                    if (automaticAction) AutoplayScoreGuard.MarkUsed();
                    Marshal.WriteByte(note + NativeLayoutCatalog.Note.Consumed, 1);
                    binding.Done = true;
                    if (grade == 6)
                        SkynoteNativeBridge.PlayHit(Marshal.ReadInt32(
                            note + NativeLayoutCatalog.Note.LaneFirst));
                    Active.RemoveAt(i);
                }
            }
            catch (Exception error) { LogError(error); }
        }

        private static void ResetBindings()
        {
            _plan = null; _owner = _player = _key = _notes = _events = IntPtr.Zero;
            _cursor = 0; _failed = false; _ready = false;
            Bindings.Clear(); Due.Clear(); Active.Clear(); _lastNow = double.NaN;
            Array.Clear(SideBases, 0, SideBases.Length); Array.Clear(SideCounts, 0, SideCounts.Length);
            SkynoteInput.Stop(); SkynoteNativeBridge.Reset();
        }

        internal static void ResetForChartSwitch()
        {
            ResetBindings(); _source = null;
        }

        private static void LogError(Exception error)
        {
            if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote judge failed: " + error);
        }
    }
}
