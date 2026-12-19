using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Owns only Skynote native records, slot bindings and candidate lifetimes.</summary>
    internal static class SkynoteRuntime
    {
        private sealed class Binding
        {
            internal SkynoteDescriptor Note;
            internal IntPtr Native;
            internal bool Done, RecordErrorLogged;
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
        private static ReplaySkynoteCapture _replayCapture;

        internal static SkynotePlan CurrentPlan => ChartRuntimeContext.IsActive
            ? ChartRuntimeContext.Current?.Skynotes : null;
        internal static SkynotePlan OwnedPlan => IsCurrent(Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028) ? _plan : null;
        internal static bool IsManaged(long id) => OwnedPlan?.NativeIds.Contains(id) == true;
        internal static bool IsManagedFor(Il2Cppifapp.Game.LogicalNotePlayer player, long id) =>
            IsCurrent(player) && _plan.NativeIds.Contains(id);
        internal static bool IsSettled(long id) => _ready && OwnedPlan != null &&
            Bindings.TryGetValue(id, out var binding) && binding.Done;
        internal static bool IsVisualCurrent(SkynotePlan plan) => _ready && ReferenceEquals(plan, OwnedPlan);

        internal static void InstallOwnedSource(IfceRef0008.IfceRef0062 model, string key)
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
            if (player.Pointer == _player)
            {
                CancelReplayCapture();
                _lastPlayerCompile = next;
            }
        }

        // Only an authenticated player recorder can opt in. A chart install or
        // device event alone never opens an attempt.
        internal static bool TryAttachReplayCapture(ChartRuntimeFrame frame, IfceRef0010.IfceRef0026 judge,
            ReplayAutoRecording<ReplayConsumedInput> recorder, IReplayPlayerAttempt<ReplayConsumedInput> attempt)
        {
            if (ReplayRecordingPreference.Current?.Enabled != true || !_ready || _failed || frame == null ||
                !ReferenceEquals(_source?.Frame, frame) || recorder == null || !recorder.Owns(attempt) ||
                _replayCapture?.IsActive == true || AutoplayRuntime.Enabled)
                return false;

            var activeJudge = GameScene.IfceRef0224;
            var scene = GameScene.IfceRef0034;
            var player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
            if (judge == null || judge.Pointer == IntPtr.Zero || activeJudge == null ||
                activeJudge.Pointer != judge.Pointer || scene == null || !scene.isActiveAndEnabled ||
                !IsCurrent(player) || !player.isActiveAndEnabled || scene.gameObject.Pointer != player.gameObject.Pointer)
                return false;

            _replayCapture = new ReplaySkynoteCapture(recorder, attempt, judge.Pointer, _bindingSequence);
            return true;
        }

        internal static void CancelReplayCapture()
        {
            var capture = _replayCapture;
            _replayCapture = null;
            capture?.Cancel();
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
            var compiled = player.IfceRef0222;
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
                var sides = compiled.IfceRef0248;
                var views = new IntPtr[SideBases.Length];
                var counts = new int[SideCounts.Length];
                for (int side = 0; side < views.Length; side++)
                {
                    var key = (IfceRef0008.IfceRef0030)side;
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
                            !compiled.IfceRef0223.ContainsKey(id))
                            throw new InvalidOperationException("Invalid native Skynote carrier");
                        var memory = ResolveCurrentRecord(compiled, id, out IntPtr record, out _, out string recordError);
                        if (memory == null) throw new InvalidOperationException(recordError);
                        if (!recordAddresses.Add(record))
                            throw new InvalidOperationException("Skynote carriers share a native record");
                        next.Add(id, new Binding { Note = descriptor, Native = native });
                        GC.KeepAlive(memory);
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

        private static int _clickFrame = -1;

        internal static void CollectTargets(double now, List<SkynoteDescriptor> result)
        {
            result.Clear();
            if (!_ready || _failed || Due.Count == 0 || !ReferenceEquals(_plan, CurrentPlan)) return;
            int lo = 0, hi = Due.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (Due[mid].Note.TimeMs < now - SkynoteJudgment.WindowMs) lo = mid + 1;
                else hi = mid;
            }
            for (int i = lo; i < Due.Count; ++i)
            {
                var binding = Due[i];
                if (binding.Note.TimeMs > now + 200d) break;
                if (!binding.Done && !binding.Note.NoInput && !binding.Note.NoClip)
                    result.Add(binding.Note);
            }
        }

        internal static bool CanClick(SkynoteDescriptor note, double now, float cursor)
            => !note.NoInput && !note.NoClip && SkynoteJudgment.Candidate(now - note.TimeMs) == 6 &&
                SkynoteJudgment.Covers(note.Center, note.Width, cursor);

        private static bool EngineClick(double now, float cursor)
        {
            int frame = Time.frameCount;
            if (_clickFrame == frame || AutoplayEngineInput.Failed) return false;
            // A single event is shared by all overlapping candidates, like a manual click.
            foreach (var binding in Active)
                if (!binding.Done && CanClick(binding.Note, now, cursor))
                {
                    _clickFrame = frame;
                    return true;
                }
            return false;
        }

        internal static unsafe void AfterNativeJudge(IfceRef0010.IfceRef0026 judge)
        {
            SkynotePlan plan = CurrentPlan;
            if (plan == null || plan.NativeIds.Count == 0) return;
            ReplaySkynoteCapture capture = null;
            try
            {
                bool replay = ReplayNativeWatch.OwnsActiveGame;
                bool action;
                if (replay)
                {
                    if (!ReplayNativeWatch.TryTakeSkynoteAction(judge, out action)) return;
                }
                else action = SkynoteInput.ReadAction();
                if (!SkynoteInput.GameplayGate || judge == null ||
                    !BuildProfile.Supports(NativeCapability.BombJudge)) return;
                bool autoRequested = AutoplayRuntime.CanAutomateSky;
                if (!replay && !autoRequested && !SkynoteInput.Gate) return;
                var player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                var compiled = player?.IfceRef0222;
                if (compiled == null) return;
                if (!_ready || _failed || !IsCurrent(player) || !ReferenceEquals(plan, _plan)) return;
                if (_replayCapture?.Matches(judge.Pointer, _bindingSequence) == true)
                    capture = _replayCapture;
                if (capture != null && AutoplayRuntime.Enabled)
                {
                    CancelReplayCapture();
                    capture = null;
                }
                double now = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(
                    judge.Pointer + NativeLayoutCatalog.SkyJudge.ChartTime)) * 1000.0;
                float cursor = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(
                    judge.Pointer + NativeLayoutCatalog.SkyJudge.CursorX));
                bool auto = autoRequested && AutoplayScoreGuard.EnsureRunGuard();
                if (!replay && !auto && !SkynoteInput.Gate) return;
                bool engine = auto && AutoplayEngineInput.Enabled;
                if (!double.IsFinite(now) || ((!auto || engine) && !float.IsFinite(cursor)))
                {
                    capture?.Cancel();
                    return;
                }
                if (now + 0.001 < _lastNow)
                {
                    CancelReplayCapture();
                    capture = null;
                    _clickFrame = -1; _cursor = 0; Active.Clear(); SkynoteInput.Suppress(); action = false;
                }
                _lastNow = now;
                if (!SkynoteNativeBridge.EnsurePresentationQueue(judge)) return;
                var track = Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                if (track == null) return;
                if (!replay && !auto && action)
                    ReplayPlayerCapture.ObserveSkynoteAction(judge, now);
                while (_cursor < Due.Count && Due[_cursor].Note.TimeMs - SkynoteJudgment.WindowMs <= now)
                    Active.Add(Due[_cursor++]);
                if (auto) action = engine && EngineClick(now, cursor);
                bool consumed = false;
                for (int i = Active.Count - 1; i >= 0; i--)
                {
                    Binding binding = Active[i];
                    if (binding.Done) { Active.RemoveAt(i); continue; }
                    IntPtr note = binding.Native;
                    long id = binding.Note.NativeId;
                    if (Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) != id ||
                        Marshal.ReadInt32(note + NativeLayoutCatalog.Note.Type) != 1)
                    {
                        capture?.Cancel();
                        continue;
                    }
                    // A timing-group density rebuild can replace every record
                    // slice without replacing the compiled chart or source.
                    var memory = ResolveCurrentRecord(compiled, id, out IntPtr address, out long recordIndex, out string recordError);
                    if (memory == null)
                    {
                        capture?.Cancel();
                        if (!binding.RecordErrorLogged)
                        {
                            binding.RecordErrorLogged = true;
                            LogError(new InvalidOperationException(recordError));
                        }
                        continue;
                    }
                    byte* record = (byte*)address;
                    try
                    {
                        if (record[InteropUtil.FinalOffset] != 0)
                        { binding.Done = true; Active.RemoveAt(i); continue; }
                        // Skynote uses now - authored time; ordinary native windows
                        // and the independent visual clock remain unchanged.
                        double delta = now - binding.Note.TimeMs;
                        if (!double.IsFinite(delta)) continue;
                        byte oldGrade = record[InteropUtil.JudgmentOffset];
                        byte grade = oldGrade;
                        bool final = false;
                        bool automaticAction = auto && !engine && now >= binding.Note.TimeMs;
                        bool hit = automaticAction || (action && SkynoteJudgment.Covers(
                            binding.Note.Center, binding.Note.Width, cursor));
                        // Auto samples the exact target even after a delayed frame.
                        double judgedDelta = automaticAction ? 0.0 : delta;
                        SkynoteJudgment.Step(judgedDelta, hit, ref grade, ref final);
                        Vector3 position = final
                            ? track.IfceRef0233(grade == 1 || automaticAction ? (float)binding.Note.Center : cursor)
                            : default;
                        record[InteropUtil.JudgmentOffset] = grade;
                        record[InteropUtil.FinalOffset] = final ? (byte)1 : (byte)0;
                        if (!final)
                        {
                            consumed = true;
                            continue;
                        }
                        bool queued;
                        try { queued = SkynoteNativeBridge.EnqueuePresentation(id, -1, -1, recordIndex, position); }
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
                            capture?.Cancel();
                            continue;
                        }
                        if (auto) AutoplayScoreGuard.MarkUsed();
                        Marshal.WriteByte(note + NativeLayoutCatalog.Note.Consumed, 1);
                        binding.Done = true;
                        consumed = true;
                        if (grade == 6 && !ReplayNativeWatch.IsRestoringInput(judge))
                        {
                            SkynoteNativeBridge.PlayHit(Marshal.ReadInt32(
                                note + NativeLayoutCatalog.Note.LaneFirst));
                            SkynoteHitEffectRuntime.Request(plan, binding.Note, track, now);
                        }
                        Active.RemoveAt(i);
                    }
                    finally { GC.KeepAlive(memory); }
                }
                if (consumed)
                    capture?.Observe(now, cursor, action);
            }
            catch (Exception error)
            {
                capture?.Cancel();
                LogError(error);
            }
        }

        // The generated Memory wrappers keep the current array rooted for the
        // entire judge transaction. No record pointer survives this operation.
        private static Il2CppSystem.Memory<IfceRef0012.IfceRef0021> ResolveCurrentRecord(
            IfceRef0008.IfceRef0024 compiled, long id, out IntPtr record, out long recordIndex, out string error)
        {
            record = IntPtr.Zero; recordIndex = -1; error = null;
            if (!compiled.IfceRef0223.ContainsKey(id))
                { error = "Missing current Skynote record"; return null; }
            var memory = compiled.IfceRef0223[id];
            var pool = compiled.IfceRef0266;
            int count = compiled.IfceRef0267;
            var array = memory?._object;
            var poolArray = pool?._object;
            if (array == null || poolArray == null || array.Pointer == IntPtr.Zero ||
                array.Pointer != poolArray.Pointer || memory._length != 1 ||
                memory._index < 0 || pool._index < 0 || pool._length < 0 ||
                count <= 0 || count > pool._length)
                { error = "Skynote record is not in the active pool"; return null; }
            int capacity = Marshal.ReadInt32(array.Pointer + NativeLayoutCatalog.ArrayLengthOffset);
            if ((long)pool._index + pool._length > capacity ||
                memory._index < pool._index || (long)memory._index >= (long)pool._index + count)
                { error = "Invalid current Skynote record slice"; return null; }
            record = new IntPtr(array.Pointer.ToInt64() + InteropUtil.ArrayDataOffset +
                (long)memory._index * NativeLayoutCatalog.Record.Stride);
            recordIndex = Marshal.ReadInt64(record);
            if (recordIndex != (long)memory._index - pool._index)
                { error = "Skynote record index does not match the active pool"; return null; }
            return memory;
        }

        private static void ResetBindings()
        {
            CancelReplayCapture();
            _plan = null; _owner = _player = _key = _notes = _events = IntPtr.Zero;
            _clickFrame = -1; _cursor = 0; _failed = false; _ready = false;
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
