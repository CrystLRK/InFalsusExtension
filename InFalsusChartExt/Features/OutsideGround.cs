using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    // One attempt, one compile. A lane exists only for the native chart histogram.
    internal sealed class OutsideGround
    {
        private sealed class Target
        {
            internal readonly VisualNoteDescriptor Note;
            internal int Slot = -1, Point;
            internal Target(VisualNoteDescriptor note) => Note = note;
        }

        private readonly Dictionary<long, Target> _targets = new();
        private readonly HashSet<int> _slots = new();
        private readonly PriorityQueue<Target, (double Time, long Id)> _keys = new(), _bombs = new();
        private readonly IntPtr _player, _compiled;
        private readonly int _generation = ChartExtState.CompileGeneration;
        private bool _reported;

        private OutsideGround(IntPtr player, IntPtr compiled)
        {
            _player = player;
            _compiled = compiled;
        }

        internal static OutsideGround Create(VisualChart chart, IntPtr player, IntPtr compiled)
        {
            OutsideGround result = null;
            if (chart != null)
                foreach (var note in chart.Notes)
                    if (FreeGround.IsOutside(note))
                        (result ??= new(player, compiled))._targets.Add(note.SourceId, new Target(note));
            return result;
        }

        internal static OutsideGround Current
        {
            get
            {
                var plan = ChartRuntimeContext.Current?.Outside;
                if (plan == null || !ChartRuntimeContext.IsActive ||
                    plan._generation != ChartExtState.CompileGeneration) return null;
                var player = Il2Cppifapp.Game.LogicalNotePlayer._Qe;
                return player?.Pointer == plan._player && player._ve?.Pointer == plan._compiled ? plan : null;
            }
        }

        internal bool Contains(long id) => _targets.ContainsKey(id);
        internal bool OwnsSlot(int slot) => _slots.Contains(slot);

        internal void Bind(long id, int side, int slot, int type, int start, int end)
        {
            var target = _targets[id];
            var note = target.Note;
            if (side != 1 || slot < 0 || target.Slot >= 0 || !_slots.Add(slot) ||
                type != (note.Kind == VisualNoteKind.Hold ? 2 : 1) ||
                start != note.StartMs || end != note.EndMs ||
                !ChartExtState.IndependentNativeVisualIds.Contains(id))
                throw new InvalidDataException("Invalid outside ground slot " + id);
            target.Slot = slot;
            (note.Kind == VisualNoteKind.Bomb ? _bombs : _keys).Enqueue(target, (start, id));
        }

        internal void Validate()
        {
            if (_slots.Count != _targets.Count || !BuildProfile.Supports(NativeCapability.BombJudge) ||
                !NativePatchTargetResolver.IsAvailable("logicalNotePlayerHb") ||
                !NativePatchTargetResolver.IsAvailable("judgeOz"))
                throw new InvalidDataException("Incomplete outside ground binding");
        }

        internal static void AfterNativeJudge(Il2Cpp_E._VD judge)
        {
            var plan = ChartRuntimeContext.Current?.Outside;
            if (plan == null) return;
            try
            {
                if (judge == null || judge.Pointer == IntPtr.Zero || Current != plan ||
                    Il2Cppifapp.Game.Scenes.GameScene._DN?.Pointer != judge.Pointer) return;
                double now = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(
                    judge.Pointer + NativeLayoutCatalog.SkyJudge.ChartTime)) * 1000.0;
                if (!double.IsFinite(now)) return;
                plan.Advance(judge, now);
            }
            catch (Exception ex)
            {
                if (plan._reported) return;
                plan._reported = true;
                ChartExtMod.Log.Error("[ChartExt] outside ground judge: " + ex);
            }
        }

        private void Advance(Il2Cpp_E._VD judge, double now)
        {
            if ((!_keys.TryPeek(out _, out var k) || k.Time > now) &&
                (!_bombs.TryPeek(out _, out var b) || b.Time > now)) return;

            bool auto = !ReplayNativeWatch.OwnsActiveGame && AutoplayRuntime.Enabled &&
                !AutoplayRuntime.SkyOnly && !AutoplayEngineInput.Enabled &&
                BuildProfile.Supports(NativeCapability.Autoplay) && AutoplayScoreGuard.EnsureRunGuard();
            var track = Il2Cppifapp.Game.Scenes.Game.Track._a;
            if (track == null || !SkynoteNativeBridge.EnsurePresentationQueue(judge)) return;
            var compiled = Il2Cppifapp.Game.LogicalNotePlayer._Qe._ve;
            while (true)
            {
                bool key = _keys.TryPeek(out _, out k) && Due(now, k.Time, auto);
                bool bomb = _bombs.TryPeek(out _, out b) && Due(now, b.Time, true);
                if (!key && !bomb) return;
                // Merge by effective deadline so a late frame cannot reorder the combo.
                bool takeBomb = bomb && (!key || b.CompareTo((k.Time + (auto ? 0 : 100), k.Id)) < 0);
                var queue = takeBomb ? _bombs : _keys;
                var target = queue.Peek();
                double next = Step(compiled, track, target, now, takeBomb || auto);
                queue.Dequeue();
                if (double.IsFinite(next)) queue.Enqueue(target, (next, target.Note.SourceId));
                if (auto) AutoplayScoreGuard.MarkUsed();
            }
        }

        internal static bool Due(double now, double time, bool shiny) =>
            shiny ? now >= time : now > time + 100.0;

        // Re-resolve the entire slice on every point. A density rebuild can replace
        // both the record array and the global index without changing the chart.
        private static unsafe double Step(Il2Cpp_b._T compiled, Il2Cppifapp.Game.Scenes.Game.Track track,
            Target target, double now, bool shiny)
        {
            long id = target.Note.SourceId;
            var side = compiled._vC[(Il2Cpp_b._CA)1];
            var notes = side._ye;
            if (target.Slot >= side._ze || target.Slot >= notes.Length ||
                notes[target.Slot]._ZD != id || !compiled._XC.ContainsKey(id))
                throw new InvalidDataException("Stale outside ground slot " + id);
            var memory = compiled._XC[id];
            var pool = compiled._cd;
            var array = memory?._object;
            int count = compiled._Dd;
            if (array == null || array.Pointer == IntPtr.Zero || pool?._object?.Pointer != array.Pointer ||
                pool._index < 0 || count <= 0 || count > pool._length ||
                (long)pool._index + pool._length > Marshal.ReadInt32(array.Pointer + NativeLayoutCatalog.ArrayLengthOffset) ||
                memory._index < pool._index || target.Point >= memory._length ||
                (long)memory._index + memory._length > (long)pool._index + count)
                throw new InvalidDataException("Stale outside ground records " + id);
            try
            {
                byte* record = InteropUtil.RecordPointer(array.Pointer, memory._index, target.Point);
                long index = *(long*)record;
                if (index != (long)memory._index + target.Point - pool._index)
                    throw new InvalidDataException("Invalid outside ground record index " + id);
                double time = target.Note.StartMs + *(double*)(record + NativeLayoutCatalog.Record.RelativeTime);
                if (!double.IsFinite(time)) throw new InvalidDataException("Invalid ground time");
                if (!Due(now, time, shiny)) return time;
                bool last = target.Point + 1 == memory._length;
                double next = double.PositiveInfinity;
                if (!last)
                {
                    next = target.Note.StartMs + *(double*)(record + NativeLayoutCatalog.Record.Stride +
                        NativeLayoutCatalog.Record.RelativeTime);
                    if (!double.IsFinite(next) || next < time) throw new InvalidDataException("Invalid Hold point");
                }
                if (record[InteropUtil.FinalOffset] == 0)
                {
                    var position = track._dBA(0.5f);
                    byte old = record[InteropUtil.JudgmentOffset];
                    record[InteropUtil.JudgmentOffset] = shiny ? ChartExtState.JudgeShiny : ChartExtState.JudgeMiss;
                    record[InteropUtil.FinalOffset] = 1;
                    try
                    {
                        if (!SkynoteNativeBridge.EnqueuePresentation(id, -1, -1, index, position))
                            throw new InvalidOperationException("Outside ground presentation failed");
                    }
                    catch
                    {
                        record[InteropUtil.JudgmentOffset] = old;
                        record[InteropUtil.FinalOffset] = 0;
                        throw;
                    }
                }
                if (last)
                    Marshal.WriteByte(notes.Pointer + InteropUtil.ArrayDataOffset +
                        target.Slot * NativeLayoutCatalog.NoteStride + NativeLayoutCatalog.Note.Consumed, 1);
                target.Point++;
                return next;
            }
            finally
            {
                GC.KeepAlive(memory);
                GC.KeepAlive(notes);
            }
        }
    }
}
