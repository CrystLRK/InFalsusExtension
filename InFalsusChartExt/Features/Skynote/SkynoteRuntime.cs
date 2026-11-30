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
            internal int Side;
            internal int Position;
            internal bool Done;
        }

        private static SkynotePlan _plan;
        private static IntPtr _owner;
        private static readonly Dictionary<long, Binding> Bindings = new();
        private static readonly List<Binding> Due = new();
        private static readonly List<Binding> Active = new();
        private static int _cursor;
        private static int _errors;
        private static bool _failed;
        private static double _lastNow = double.NaN;

        internal static SkynotePlan CurrentPlan => ChartRuntimeContext.IsActive
            ? ChartRuntimeContext.Current?.Skynotes : null;
        internal static bool IsManaged(long id) => CurrentPlan?.NativeIds.Contains(id) == true;
        internal static bool IsSettled(long id) => Bindings.TryGetValue(id, out var binding) && binding.Done;

        internal static void OnChartCompiled(Il2Cppifapp.Game.LogicalNotePlayer player)
        {
            ResetForChartSwitch();
            SkynotePlan plan = CurrentPlan;
            if (plan == null || plan.NativeIds.Count == 0 || player == null) return;
            try
            {
                var compiled = player._ve;
                if (compiled == null) return;
                _plan = plan;
                _owner = compiled.Pointer;
                var descriptors = new Dictionary<long, SkynoteDescriptor>();
                foreach (var note in plan.Notes)
                    if (note.NativeId >= 0) descriptors.Add(note.NativeId, note);
                var sides = compiled._vC;
                for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
                {
                    var key = (Il2Cpp_b._CA)side;
                    if (!sides.ContainsKey(key)) continue;
                    var list = sides[key];
                    if (list == null || list._ye == null) continue;
                    int count = list._ze;
                    if (count > list._ye.Length) throw new InvalidOperationException("Invalid native Skynote side list");
                    IntPtr data = list._ye.Pointer + InteropUtil.ArrayDataOffset;
                    for (int position = 0; position < count; position++)
                    {
                        IntPtr native = data + position * NativeLayoutCatalog.NoteStride;
                        long id = Marshal.ReadInt64(native + NativeLayoutCatalog.Note.Id);
                        if (!descriptors.TryGetValue(id, out var descriptor)) continue;
                        if (Marshal.ReadInt32(native + NativeLayoutCatalog.Note.Type) != 1 ||
                            !compiled._XC.ContainsKey(id) || compiled._XC[id]._length != 1)
                            throw new InvalidOperationException("Skynote must own exactly one native Tap record");
                        Bindings.Add(id, new Binding { Note = descriptor, Side = side, Position = position });
                    }
                }
                if (Bindings.Count != plan.NativeIds.Count)
                    throw new InvalidOperationException("Incomplete native Skynote bindings");
                foreach (var descriptor in plan.Notes)
                    if (descriptor.NativeId >= 0) Due.Add(Bindings[descriptor.NativeId]);
                _owner = compiled.Pointer;
                _plan = plan;
                SkynoteInput.Start();
            }
            catch (Exception error)
            {
                _failed = true;
                SkynoteInput.Stop();
                Bindings.Clear(); Due.Clear(); Active.Clear();
                LogError(error);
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
                if (_plan != plan || _owner != compiled.Pointer)
                    OnChartCompiled(player);
                if (_plan != plan || _owner != compiled.Pointer || _failed) return;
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
                    IntPtr slot = NativeNoteSlotTable.SlotBase(binding.Side);
                    if (slot == IntPtr.Zero) continue;
                    IntPtr note = slot + binding.Position * NativeLayoutCatalog.NoteStride;
                    long id = binding.Note.NativeId;
                    if (Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) != id ||
                        Marshal.ReadInt32(note + NativeLayoutCatalog.Note.Type) != 1 || !compiled._XC.ContainsKey(id)) continue;
                    var memory = compiled._XC[id];
                    if (memory._object == null || memory._length != 1 || memory._index < 0 ||
                        memory._index >= Marshal.ReadInt32(memory._object.Pointer + NativeLayoutCatalog.ArrayLengthOffset)) continue;
                    byte* record = InteropUtil.RecordPointer(memory._object.Pointer, memory._index, 0);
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

        internal static void ResetForChartSwitch()
        {
            _plan = null; _owner = IntPtr.Zero; _cursor = 0; _failed = false;
            Bindings.Clear(); Due.Clear(); Active.Clear(); _lastNow = double.NaN;
            SkynoteInput.Stop(); SkynoteNativeBridge.Reset();
        }

        private static void LogError(Exception error)
        {
            if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote judge failed: " + error);
        }
    }
}
