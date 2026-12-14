using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    /// <summary>
    /// Experimental engine-level input simulation. It writes the same
    /// per-record contact states and sky cursor that native input produces,
    /// then lets the original _pz finalize judgements. It never writes a
    /// judgement record and must not run together with the record rewrite.
    /// </summary>
    internal static class AutoplayEngineInput
    {
        private const int LaneCount = 6;
        private const int TapHoldMs = 50;
        private const double CursorSpeed = 3.0;
        private const double FlickApproachMs = 600.0;
        private const double FlickGroupWindowMs = 16.0;
        private const double FlickEarlyWindowMs = 80.0;
        private const double FlickGestureStepCap = 0.25;
        private const double GroundEarlyWindowMs = 20.0;
        private const double SkyLockMaxLeadMs = 300.0;
        private const double BombAreaSafeMargin = SkyBlockJudgeRuntime.CursorTolerance + 0.003;
        private const int MaxFlickGroup = 16;

        private static readonly Dictionary<long, ActiveInput> Active =
            new Dictionary<long, ActiveInput>();
        private static readonly HashSet<long> SwipedFlicks =
            new HashSet<long>();
        private static readonly double[] FlickGroupCenters =
            new double[MaxFlickGroup];
        private static readonly double[] FlickGroupHalves =
            new double[MaxFlickGroup];
        private static readonly double[] FlickGroupSigns =
            new double[MaxFlickGroup];
        private static int _flickGroupCount;
        private static double _gestureClock;
        private static double _sequenceSign, _sequenceStart = double.NaN;
        private static readonly double[] FlickLeads = new double[MaxFlickGroup];

        // Keep the original extent until the last member retires. Native final
        // can lag the physical sweep or remove just part of a simultaneous chord.
        private enum SweepPhase { Approach, Crossing, Arrived }
        private struct FlickChord
        {
            internal int Time, Count;
            internal double Direction, Entry, EntryTolerance, Exit, Lead;
            internal bool Mixed;

            internal void Include(int time, double lead, double center, double half, double direction)
            {
                // The window is ordered by authored time, then by source order.
                if (Count != 0 && time != Time)
                {
                    if ((double)time - Time <= FlickGroupWindowMs) Mixed = true;
                    return;
                }
                double inset = Math.Min(.025, half * .7);
                double start = Math.Clamp(center - direction * inset, 0, 1);
                double end = Math.Clamp(center + direction * inset, 0, 1);
                if (Count++ == 0)
                {
                    Time = time;
                    Direction = direction;
                    Entry = start;
                    EntryTolerance = inset;
                    Exit = end;
                    Lead = lead;
                    return;
                }
                if (direction != Direction) Mixed = true;
                if (direction * (start - Entry) < 0)
                {
                    Entry = start;
                    EntryTolerance = inset;
                }
                if (direction * (end - Exit) > 0) Exit = end;
                Lead = Math.Min(Lead, lead);
            }
        }

        private static FlickChord _chord;
        private static SweepPhase _phase;
        private readonly record struct CursorSample(double Time, double X, double Target, double Lead, double Left, double Right);
        private static readonly CursorSample[] Recent = new CursorSample[8];
        private static readonly string[] Misses = new string[6];
        private static int _samples, _missCount;
        private static void FlushMisses()
        {
            if (_missCount != 0)
            {
                ChartExtMod.Log.Msg("[EngineCursor] " + string.Join(" | ", Misses, 0, _missCount));
                Array.Clear(Misses, 0, _missCount);
            }
            _samples = _missCount = 0;
            _sequenceStart = double.NaN;
        }
        private static long _preferredSky = -1;
        private static readonly long[] SkyIds = new long[MaxActiveSkies];
        private static double _skyLeft, _skyRight;
        private static int _lastGroundLane = -1;
        private static readonly List<long> Scratch =
            new List<long>();
        private static int _groundCursor, _groundPresses, _groundConsumed, _groundConflicts, _hbTicks, _judgeTicks;
        private static double _lastGroundMs = double.NaN;
        private static readonly List<ActiveInput> Pending = new(12);
        private static readonly List<ChartExtState.AutoplayDue> SkyWindow = new(64);
        private static int _skyCursor;
        private static double _skyTime = double.NaN;
        private static bool _failed;
        private static bool _cursorMotionLogged;
        private static double _lastCursorMoveTime = -1.0;
        private static int _cursorInjectedFrame = -1;
        private const int MaxActiveSkies = 16;
        private static readonly double[] ActiveSkyCenters =
            new double[MaxActiveSkies];
        private static readonly double[] ActiveSkyHalves =
            new double[MaxActiveSkies];
        private static readonly double[] ActiveSkyLeads =
            new double[MaxActiveSkies];
        private static int _activeSkyCount;
        private static readonly List<SkyBandRange> Barriers = new(16);
        private static readonly List<SkynoteDescriptor> SkyClicks = new(16);
        private static Il2Cppifapp.Game.Scenes.Game.Track
            _visualTrack;
        private static bool _visualSyncDisabled;
        private static bool _visualSyncErrorLogged;

        private static bool _enabled;

        internal static bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value)
                    return;
                _enabled = value;
                if (!_enabled)
                    ReleaseAll();
            }
        }

        internal static bool HasActed { get; private set; }

        internal static bool Failed => _failed;

        internal static void ResetForChartSwitch()
        {
            ReleaseAll();
            SwipedFlicks.Clear();
            _failed = false;
            _cursorMotionLogged = false;
            HasActed = false;
            _lastCursorMoveTime = -1.0;
            _cursorInjectedFrame = -1;
            _visualTrack = null;
            _visualSyncDisabled = false;
            _visualSyncErrorLogged = false;
            _flickGroupCount = 0;
            _lastGroundLane = -1;
        }

        internal static bool HasPendingGroundInput
        {
            get
            {
                foreach (ActiveInput input in Active.Values)
                    if (input.IsGround && input.Pressed)
                        return true;
                return false;
            }
        }

        // Active holds only ground attempts. Caller checks for a completed
        // injection before discarding entries with no ownership.
        internal static void DiscardGroundSchedule()
        {
            Active.Clear();
            ResetGroundWindow();
            _lastGroundLane = -1;
        }

        internal static void CancelSkyGesture()
        {
            FlushMisses();
            _chord = default;
            _phase = SweepPhase.Approach;
            SkyWindow.Clear();
            _skyTime = double.NaN;
            _skyCursor = 0;
            _preferredSky = -1;
            _lastCursorMoveTime = -1;
            _cursorInjectedFrame = -1;
            SwipedFlicks.Clear();
            Barriers.Clear();
            SkyClicks.Clear();
        }

        internal static void ReleaseAll()
        {
            foreach (ActiveInput input in Active.Values)
            {
                try
                {
                    ClearIfGround(input, false);
                }
                catch
                {
                }
            }
            Active.Clear();
            ResetGroundWindow();
            CancelSkyGesture();
            _cursorInjectedFrame = -1;
        }

        internal static void Tick(double nowMs, bool judgePass, double gestureClock)
        {
            if (!Enabled || _failed)
                return;
            IntPtr judge = JudgePointer();
            if (judge == IntPtr.Zero)
                return;
            try
            {
                if (!AutoplayRuntime.SkyOnly)
                {
                    // _hb may run several times before the judge, or be skipped during a seek.
                    // _Oz is the only writer, after the native input reset for this evaluation.
                    if (!judgePass) _hbTicks++;
                    else DriveGround(judge, nowMs);
                }
                if (!AutoplayRuntime.GroundOnly && judgePass)
                    TickCursorOnly(nowMs, gestureClock);
                ClampCursorState(judge);
            }
            catch (Exception exception)
            {
                Fail("input tick", exception);
            }
        }

        /// <summary>
        /// Track._BBA (0x180672FC0) feeds its argument straight into
        /// (x - 0.5) * trackWidth without clamping. Autoplay can push the raw
        /// cursor outside [0,1] while chasing an out-of-bounds note; keep both
        /// logical cursor fields inside the track and resync the visual ghost
        /// cursor so manual input can recover.
        /// </summary>
        private static void ClampCursorState(IntPtr judge)
        {
            if (judge == IntPtr.Zero) return;
            try
            {
                float x = ReadFloat(
                    judge, NativeLayoutCatalog.SkyJudge.CursorX);
                float raw = ReadFloat(
                    judge, NativeLayoutCatalog.SkyJudge.CursorRaw);
                if (!float.IsFinite(x) || !float.IsFinite(raw))
                    return;
                float clampedX = Math.Max(0f, Math.Min(1f, x));
                float clampedRaw = Math.Max(0f, Math.Min(1f, raw));
                if (clampedX == x && clampedRaw == raw)
                    return;
                Marshal.WriteInt32(
                    judge + NativeLayoutCatalog.SkyJudge.CursorX,
                    BitConverter.SingleToInt32Bits(clampedX));
                Marshal.WriteInt32(
                    judge + NativeLayoutCatalog.SkyJudge.CursorRaw,
                    BitConverter.SingleToInt32Bits(clampedRaw));
                SyncVisualCursor(judge);
            }
            catch { }
        }

        internal static void TickCursorOnly(double nowMs, double gestureClock)
        {
            if (_failed)
                return;
            IntPtr judge = JudgePointer();
            if (judge == IntPtr.Zero)
                return;
            int frame = UnityEngine.Time.frameCount;
            if (_cursorInjectedFrame == frame)
                return;
            if (!double.IsFinite(gestureClock)) return;
            if (nowMs < _skyTime - 100d) CancelSkyGesture();
            _gestureClock = gestureClock;
            _cursorInjectedFrame = frame;
            UpdateCursor(judge, nowMs);
        }

        private static bool ShouldDrive(
            ChartExtState.AutoplayDue due)
        {
            if (SkyBlockJudgeRuntime.IsManagedMember(due.Id))
                return false;
            if (!AutoplayRuntime.GroundOnly)
                return true;
            return due.Type == 1 || due.Type == 2;
        }

        private static void ResetGroundWindow()
        {
            if (_groundPresses != 0 || _groundConflicts != 0)
                ChartExtMod.Log.Msg($"[EngineGround] hb={_hbTicks} judge={_judgeTicks} presses={_groundPresses} consumed={_groundConsumed} busy={_groundConflicts}");
            _groundCursor = _groundPresses = _groundConsumed = _groundConflicts = _hbTicks = _judgeTicks = 0;
            _lastGroundMs = double.NaN;
            Pending.Clear();
            _lastGroundLane = -1;
        }

        private static void DriveGround(IntPtr judge, double nowMs)
        {
            if (nowMs < _lastGroundMs - 100d)
            {
                foreach (var entry in Active.Values) ClearIfGround(entry, false);
                Active.Clear();
                ResetGroundWindow();
            }
            _judgeTicks++;
            _lastGroundMs = nowMs;
            var dues = ChartExtState.AutoplayDues;
            while (_groundCursor < dues.Count && dues[_groundCursor].StartMs <= nowMs)
            {
                var due = dues[_groundCursor++];
                if (due.Type is not (1 or 2 or 3) || !ShouldDrive(due) ||
                    due.StartMs < nowMs - 100d || Active.ContainsKey(due.Id)) continue;
                Active.Add(due.Id, new ActiveInput { Due = due, IsGround = true, ReleaseAtMs = double.MaxValue });
            }
            double clock = IfceRef0004.IfceRef0203.IfceRef0041;
            ReleaseExpired(nowMs, clock);
            Pending.Clear();
            foreach (var input in Active.Values)
            {
                if (input.Pressed)
                {
                    WriteLanes(judge, input.Lane, false, clock);
                    continue;
                }
                var note = NotePointer(input.Due);
                if (note == IntPtr.Zero || !EngineHeadReady(input.Due, note)) continue;
                input.First = Marshal.ReadInt32(note + NativeLayoutCatalog.Note.LaneFirst);
                input.Last = Marshal.ReadInt32(note + NativeLayoutCatalog.Note.LaneLast);
                if (input.First < 0 || input.Last >= LaneCount || input.First > input.Last) continue;
                Pending.Add(input);
            }
            if (Pending.Count > 1) Pending.Sort(static (a, b) =>
            {
                int order = a.Due.StartMs.CompareTo(b.Due.StartMs);
                if (order != 0) return order;
                order = (a.Last - a.First).CompareTo(b.Last - b.First);
                return order != 0 ? order : a.Due.SourceOrder.CompareTo(b.Due.SourceOrder);
            });
            foreach (var input in Pending)
            {
                int lane = ChooseGroundLane(input);
                if (lane < 0) { _groundConflicts++; continue; }
                double timestamp = clock - Math.Max(0d, nowMs - input.Due.StartMs) / 1000d;
                if (!WriteLanes(judge, lane, true, timestamp)) continue;
                input.Lane = _lastGroundLane = lane;
                input.Pressed = input.EdgePending = true;
                input.ReleaseAtMs = input.Due.Type == 2 ? input.Due.EndMs : nowMs + TapHoldMs;
                _groundPresses++;
                HasActed = true;
            }
        }

        private static unsafe bool EngineHeadReady(ChartExtState.AutoplayDue due, IntPtr note)
        {
            double lead = ReadRuntimeLead(note);
            if (!double.IsFinite(lead) || lead > 0 || lead < -100) return false;
            var records = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028?.IfceRef0222?.IfceRef0223;
            if (records == null || !records.ContainsKey(due.Id)) return false;
            var memory = records[due.Id];
            if (memory._object == null || memory._length <= 0 || memory._index < 0) return false;
            var ptr = memory._object.Pointer;
            if (ptr == IntPtr.Zero || memory._length > Marshal.ReadInt32(ptr + NativeLayoutCatalog.ArrayLengthOffset) - memory._index)
                return false;
            var head = InteropUtil.RecordPointer(ptr, memory._index, 0);
            if (head[InteropUtil.FinalOffset] != 0) return false;
            if (due.Type == 2) return true;
            double offset = *(double*)(head + NativeLayoutCatalog.Record.RelativeTime);
            return double.IsFinite(offset) && offset + lead <= 0;
        }

        private static void UpdateCursor(
            IntPtr judge,
            double nowMs)
        {
            // A replayed mouse event can reach the judge before the frame tick
            // with an old timestamp. Only _Mz needs the event timestamp in Auto.
            double now = _enabled || PracticeRuntime.OwnsNativeGame
                ? _gestureClock
                : IfceRef0004.IfceRef0203.IfceRef0041;
            if (!double.IsFinite(now))
                return;
            double dt = _lastCursorMoveTime < 0.0
                ? 1.0 / 60.0
                : now - _lastCursorMoveTime;
            _lastCursorMoveTime = now;
            if (dt < 0.0)
                dt = 0.0;
            if (dt > 0.1)
                dt = 0.1;

            double current = ReadFloat(
                judge, NativeLayoutCatalog.SkyJudge.CursorX);
            if (!double.IsFinite(current))
                current = 0.5;

            var dues = ChartExtState.AutoplayDues;
            _skyTime = nowMs;
            for (int i = SkyWindow.Count - 1; i >= 0; --i)
            {
                var item = SkyWindow[i];
                if (nowMs <= Math.Max(item.StartMs, item.EndMs) + 150d) continue;
                SwipedFlicks.Remove(item.Id);
                SkyWindow.RemoveAt(i);
            }
            while (_skyCursor < dues.Count && dues[_skyCursor].StartMs <= nowMs + FlickApproachMs)
            {
                var item = dues[_skyCursor++];
                if (item.Type is 4 or 5 && nowMs <= Math.Max(item.StartMs, item.EndMs) + 150d)
                    SkyWindow.Add(item);
            }
            _activeSkyCount = 0;
            _flickGroupCount = 0;
            double flickGroupStartMs = double.NaN;
            FlickChord chord = default;
            int nearSkyStart = 0;
            bool hasNearSky = false;
            double nearSkyLeadMs = double.MaxValue;
            double nearSkyCenter = 0.0, nearHalf = 0.0;
            double approach = current, approachMs = double.MaxValue;
            double sweepStart = SkyBlockJudgeRuntime.CollectBombWindow(nowMs, Barriers, current);
            SkynoteRuntime.CollectTargets(nowMs, SkyClicks);

            foreach (var due in SkyWindow)
            {
                bool managedSky =
                    due.Type == 5 &&
                    SkyBlockJudgeRuntime.IsManagedMember(due.Id) &&
                    !AutoplayRuntime.GroundOnly;
                if (!ShouldDrive(due) && !managedSky)
                    continue;
                IntPtr note = NotePointer(due);
                if (note == IntPtr.Zero && !managedSky)
                    continue;
                if (due.Type == 4)
                {
                    if (SwipedFlicks.Contains(due.Id))
                        continue;
                    double runtimeLead = ReadRuntimeLead(note);
                    if (!double.IsFinite(runtimeLead) || runtimeLead > SkyLockMaxLeadMs)
                        continue;
                    if (FlickFinal(due.Id))
                    {
                        SwipedFlicks.Add(due.Id);
                        continue;
                    }
                    if (runtimeLead < -100) continue;
                    if (!TryGetFlickRange(
                            note,
                            out double flickCenter,
                            out double flickSign,
                            out _,
                            out double flickHalf))
                        continue;
                    chord.Include(due.StartMs, runtimeLead, flickCenter, flickHalf, flickSign);
                    if (runtimeLead > FlickEarlyWindowMs)
                    {
                        if (runtimeLead < approachMs)
                        {
                            approach = flickCenter - flickSign * Math.Min(.03, flickHalf * .65);
                            approachMs = runtimeLead;
                        }
                        continue;
                    }
                    if (_flickGroupCount == 0)
                        flickGroupStartMs = due.StartMs;
                    else if (Math.Abs(
                                 due.StartMs -
                                 flickGroupStartMs) >
                             FlickGroupWindowMs)
                        continue;
                    if (_flickGroupCount >= MaxFlickGroup)
                        continue;
                    FlickGroupCenters[_flickGroupCount] =
                        flickCenter;
                    FlickGroupHalves[_flickGroupCount] =
                        flickHalf;
                    FlickGroupSigns[_flickGroupCount] =
                        flickSign;
                    FlickLeads[_flickGroupCount] = runtimeLead;
                    _flickGroupCount++;
                }
                else if (due.Type == 5)
                {
                    if (managedSky)
                    {
                        if (_activeSkyCount <
                                MaxActiveSkies &&
                            TryGetManagedSkyRange(
                                due.Id,
                                nowMs,
                                out double skyX,
                                out double skyHalf,
                                out double skyLeadMs))
                        {
                            if (skyLeadMs <= 0.0)
                            {
                                SkyIds[_activeSkyCount] = due.Id;
                                ActiveSkyCenters[_activeSkyCount] =
                                    skyX;
                                ActiveSkyHalves[_activeSkyCount] =
                                    skyHalf;
                                ActiveSkyLeads[_activeSkyCount] =
                                    Math.Max(0.0, -skyLeadMs);
                                _activeSkyCount++;
                            }
                            else if (skyLeadMs <=
                                         SkyLockMaxLeadMs &&
                                     skyLeadMs < nearSkyLeadMs)
                            {
                                hasNearSky = true;
                                nearSkyStart = due.StartMs;
                                nearSkyLeadMs = skyLeadMs;
                                nearSkyCenter = skyX;
                                nearHalf = skyHalf;
                            }
                        }
                    }
                    else if (nowMs >= due.StartMs &&
                             nowMs <= due.EndMs + 30.0 &&
                             _activeSkyCount < MaxActiveSkies &&
                             TryGetBarRange(
                                 note,
                                 nowMs,
                                 out double activeX,
                                 out double activeHalf))
                    {
                        SkyIds[_activeSkyCount] = due.Id;
                        ActiveSkyCenters[_activeSkyCount] = activeX;
                        ActiveSkyHalves[_activeSkyCount] =
                            activeHalf;
                        ActiveSkyLeads[_activeSkyCount] =
                            nowMs - due.StartMs;
                        _activeSkyCount++;
                    }
                    else if (due.StartMs > nowMs &&
                             due.StartMs - nowMs <=
                                 SkyLockMaxLeadMs &&
                             due.StartMs - nowMs <
                                 nearSkyLeadMs &&
                             TryGetBarRange(
                                 note,
                                 due.StartMs,
                                 out double nextX,
                                 out double nextHalf))
                    {
                        hasNearSky = true;
                        nearSkyStart = due.StartMs;
                        nearSkyLeadMs = due.StartMs - nowMs;
                        nearSkyCenter = nextX;
                        nearHalf = nextHalf;
                    }
                }
            }

            _skyLeft = 0;
            _skyRight = 1;
            int preferred = -1;
            for (int i = 0; i < _activeSkyCount; i++)
            {
                _skyLeft = Math.Max(_skyLeft, ActiveSkyCenters[i] - ActiveSkyHalves[i]);
                _skyRight = Math.Min(_skyRight, ActiveSkyCenters[i] + ActiveSkyHalves[i]);
                if (preferred < 0 || SkyIds[i] == _preferredSky ||
                    (SkyIds[preferred] != _preferredSky && ActiveSkyLeads[i] < ActiveSkyLeads[preferred]))
                    preferred = i;
            }
            bool swipe = _flickGroupCount != 0;
            double step = Math.Min(FlickGestureStepCap, Math.Max(.04, dt * 9d));
            bool routed = TrackChord(chord);
            double target = swipe && !routed ? FlickTarget(current, flickGroupStartMs) : current;
            if (preferred >= 0 && _skyRight < _skyLeft)
            {
                // Disjoint active bands cannot both contain the endpoint. Begin
                // the transfer when only the travel time plus one frame remains.
                if (swipe && _enabled && !routed)
                {
                    double best = double.PositiveInfinity;
                    for (int i = 0; i < _flickGroupCount; ++i)
                    {
                        if (FlickGroupSigns[i] != _sequenceSign) continue;
                        double distance = Math.Abs(FlickGroupCenters[i] - current);
                        double eta = (Math.Ceiling(distance / step) + 1) * Math.Max(1, dt * 1000);
                        if (FlickLeads[i] > eta) continue;
                        for (int j = 0; j < _activeSkyCount; ++j)
                        {
                            double gap = Math.Abs(FlickGroupCenters[i] - ActiveSkyCenters[j]);
                            if (gap > ActiveSkyHalves[j] + FlickGroupHalves[i] || gap >= best) continue;
                            best = gap;
                            preferred = j;
                        }
                    }
                }
                _skyLeft = Math.Clamp(ActiveSkyCenters[preferred] - ActiveSkyHalves[preferred], 0, 1);
                _skyRight = Math.Clamp(ActiveSkyCenters[preferred] + ActiveSkyHalves[preferred], 0, 1);
            }
            _preferredSky = preferred < 0 ? -1 : SkyIds[preferred];
            double margin = Math.Min(.005, (_skyRight - _skyLeft) * .25);
            if (preferred >= 0) { _skyLeft += margin; _skyRight -= margin; }
            // Auto follows the active band even while the cursor is still inside.
            // Upcoming notes must not pull it away before an actual flick gesture.
            bool routeNow = routed && (swipe || preferred < 0 && (!hasNearSky || nearSkyStart >= chord.Time));
            if (routeNow)
            {
                bool landing = hasNearSky && nearSkyStart == chord.Time;
                target = RouteChord(current, dt, landing, nearSkyCenter, nearHalf, ref step);
                // Approach uses the same bounded input path. Keep the actual
                // gesture flag separate for pending Skynote and diagnostic logic.
            }
            else if (!_enabled && !swipe && preferred >= 0)
                target = (_skyLeft + _skyRight) * 0.5;
            else if (!swipe && approachMs < nearSkyLeadMs)
                target = approach;
            else if (!swipe && hasNearSky)
            {
                double half = nearHalf * .9;
                target = Math.Clamp(current, nearSkyCenter - half, nearSkyCenter + half);
            }
            target = Math.Clamp(target, _skyLeft, _skyRight);
            if (!ChooseTarget(current, sweepStart, nowMs, target, _skyLeft, _skyRight, swipe, out double safe))
                return;
            if (swipe && _enabled)
                Recent[_samples++ % Recent.Length] = new CursorSample(nowMs, current, safe, FlickLeads[0], _skyLeft, _skyRight);
            MoveCursor(judge, current, safe, swipe || routeNow, dt, step);
        }

        private static bool TrackChord(FlickChord pending)
        {
            bool same = pending.Count != 0 && _chord.Count != 0 &&
                pending.Time == _chord.Time && pending.Direction == _chord.Direction;
            // Retiring one direction of a mixed group must not reclassify
            // its remaining members as a new chord at the same timestamp.
            if (_chord.Mixed && pending.Count != 0 && pending.Time == _chord.Time)
                pending.Mixed = true;
            if (pending.Mixed || pending.Count == 0 || (!same && pending.Count < 2))
            {
                _chord = pending.Mixed ? pending : default;
                _phase = SweepPhase.Approach;
                return false;
            }
            if (!same)
            {
                _chord = pending;
                _phase = SweepPhase.Approach;
            }
            else _chord.Lead = pending.Lead;
            return true;
        }

        private static double RouteChord(double current, double dt, bool landing,
            double center, double half, ref double step)
        {
            double sign = _chord.Direction;
            double end = _chord.Exit;
            if (landing)
            {
                double edge = Math.Clamp(center - sign * Math.Max(0, half - .005), 0, 1);
                if (sign * (edge - end) > 0) end = edge;
            }

            // Budget includes this input. At low frame rates we may need the
            // full early window. Otherwise start inside the native shiny window.
            double frameMs = Math.Max(1, dt * 1000);
            double frames = Math.Max(1, Math.Ceiling(_chord.Lead / frameMs));
            if (_phase == SweepPhase.Approach)
            {
                double needed = Math.Ceiling(Math.Abs(end - _chord.Entry) / FlickGestureStepCap);
                double gap = sign * (current - _chord.Entry);
                // A preceding SkyArea can still be opening towards the first
                // member. Do not reverse short of it just because time is tight.
                bool shortOfEntry = gap > _chord.EntryTolerance && _chord.Lead > -50;
                if (_chord.Lead > FlickEarlyWindowMs || shortOfEntry ||
                    (frames > needed && (_chord.Lead > 50 || gap > .001)))
                {
                    double available = Math.Max(1, frames - needed);
                    step = Math.Min(FlickGestureStepCap, Math.Max(step, Math.Abs(gap) / available));
                    return _chord.Entry;
                }
                _phase = SweepPhase.Crossing;
            }

            // Advance on the measured cursor only. A clipped/blocked move does
            // not complete the chord. Never reverse to entry while awaiting final.
            if (sign * (current - _chord.Exit) >= -.001)
                _phase = SweepPhase.Arrived;
            if (_phase == SweepPhase.Arrived && !landing)
                return current;
            double remaining = sign * (end - current);
            if (remaining <= 0) return current;
            step = Math.Min(FlickGestureStepCap, Math.Max(step, remaining / frames));
            return end;
        }

        private static unsafe bool FlickFinal(long id)
        {
            var records = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028?.IfceRef0222?.IfceRef0223;
            if (records == null || !records.ContainsKey(id)) return false;
            var memory = records[id];
            if (memory._object == null || memory._length < 1 || memory._index < 0) return false;
            IntPtr ptr = memory._object.Pointer;
            if (ptr == IntPtr.Zero || memory._index >= Marshal.ReadInt32(ptr + NativeLayoutCatalog.ArrayLengthOffset))
                return false;
            var record = InteropUtil.RecordPointer(ptr, memory._index, 0);
            if (record[InteropUtil.FinalOffset] == 0) return false;
            if (_enabled && record[InteropUtil.JudgmentOffset] == 1 && _missCount < Misses.Length)
            {
                var text = new System.Text.StringBuilder();
                text.Append($"id={id} final={record[InteropUtil.FinalOffset]} time={_skyTime:F1}");
                for (int i = Math.Max(0, _samples - Recent.Length); i < _samples; ++i)
                    text.Append(" ").Append(Recent[i % Recent.Length]);
                Misses[_missCount++] = text.ToString();
            }
            return true;
        }

        // Re-evaluate after each actual input. Only native finalization retires a flick.
        private static double FlickTarget(double current, double groupStart)
        {
            double leftMin = 1, leftMax = 0, rightMin = 1, rightMax = 0;
            bool left = false, right = false;
            for (int i = 0; _enabled && i < _flickGroupCount; ++i)
            {
                double mid = FlickGroupCenters[i], inset = Math.Min(.025, FlickGroupHalves[i] * .7);
                if (FlickGroupSigns[i] < 0)
                {
                    left = true;
                    leftMin = Math.Min(leftMin, mid - inset);
                    leftMax = Math.Max(leftMax, mid + inset);
                }
                else
                {
                    right = true;
                    rightMin = Math.Min(rightMin, mid - inset);
                    rightMax = Math.Max(rightMax, mid + inset);
                }
            }
            // Price both sweeps including their turnaround. Once committed,
            // finish that direction before changing course on native final.
            if (!_enabled) _sequenceSign = FlickGroupSigns[0];
            else if (!left || !right) _sequenceSign = left ? -1 : 1;
            else if (_sequenceStart != groupStart)
            {
                double leftFirst = Math.Abs(current - leftMax) + Math.Abs(leftMin - rightMin);
                double rightFirst = Math.Abs(current - rightMin) + Math.Abs(rightMax - leftMax);
                _sequenceSign = leftFirst <= rightFirst ? -1 : 1;
            }
            _sequenceStart = groupStart;
            double sign = _sequenceSign;
            double entry = 1, exit = 0;
            for (int i = 0; i < _flickGroupCount; i++)
            {
                if (FlickGroupSigns[i] != sign) continue;
                double mid = sign > 0 ? FlickGroupCenters[i] : 1 - FlickGroupCenters[i];
                double inset = Math.Min(.025, FlickGroupHalves[i] * .7);
                entry = Math.Min(entry, mid - inset);
                exit = Math.Max(exit, mid + inset);
            }
            double x = sign > 0 ? current : 1 - current;
            // An existing approach in the requested direction can cross the note directly.
            double target = x < entry - .04 ? entry : x >= exit - .001 ? entry : exit;
            return sign > 0 ? target : 1 - target;
        }

        // Limit the destination to the free interval containing the last judged cursor.
        // MoveCursor can only shorten that segment, so even a capped step stays on this side.
        internal static bool ChooseTarget(double current, double previous, double now, double target,
            double skyLo, double skyHi, bool swipe, out double result)
        {
            result = current;
            double lo = 0, hi = 1;
            bool trapped = false;
            foreach (var range in Barriers)
            {
                double left = range.Lo - BombAreaSafeMargin, right = range.Hi + BombAreaSafeMargin;
                if (previous <= left) hi = Math.Min(hi, left);
                else if (previous >= right) lo = Math.Max(lo, right);
                else trapped = true;
            }
            if (lo > hi) return false;
            if (trapped)
            {
                // A moving or upcoming area can surround us. Escape its connected union
                // by the shortest path, never through an unrelated strip.
                double a = previous, b = previous;
                Barriers.Sort(static (x, y) => x.Lo.CompareTo(y.Lo));
                for (int i = Barriers.Count - 1; i >= 0; --i)
                {
                    var r = Barriers[i];
                    if (a > r.Lo - BombAreaSafeMargin && a < r.Hi + BombAreaSafeMargin)
                        a = r.Lo - BombAreaSafeMargin;
                }
                foreach (var r in Barriers)
                    if (b > r.Lo - BombAreaSafeMargin && b < r.Hi + BombAreaSafeMargin)
                        b = r.Hi + BombAreaSafeMargin;
                if (a < lo && b > hi) return false;
                result = a >= lo && (b > hi || previous - a <= b - previous) ? a : b;
                return true;
            }
            double leftBound = Math.Max(lo, skyLo), rightBound = Math.Min(hi, skyHi);
            if (leftBound > rightBound) { leftBound = lo; rightBound = hi; }
            result = Math.Clamp(target, leftBound, rightBound);
            foreach (var click in SkyClicks)
            {
                double start = Math.Max(lo, click.Center - click.Width * .5);
                double end = Math.Min(hi, click.Center + click.Width * .5);
                if (start > end) continue;
                // Stay inside the current band whenever the two requirements intersect.
                if (start <= rightBound && end >= leftBound)
                {
                    start = Math.Max(start, leftBound);
                    end = Math.Min(end, rightBound);
                }
                else if (click.TimeMs > now + SkynoteJudgment.WindowMs) continue;
                if (swipe && click.TimeMs > now && (result < start || result > end)) continue;
                double inset = Math.Min(.004, (end - start) * .25);
                result = Math.Clamp(result, start + inset, end - inset);
                break;
            }
            return true;
        }

        private static void MoveCursor(
            IntPtr judge,
            double current,
            double target,
            bool gesture,
            double dt,
            double gestureStepCap = FlickGestureStepCap)
        {
            if (!double.IsFinite(current) ||
                !double.IsFinite(target))
                return;
            double distance = Math.Abs(target - current);
            if (distance < 0.001)
                return;
            double catchUpSpeed = Math.Max(
                CursorSpeed,
                distance * 24.0);
            double maxStep = gesture
                ? gestureStepCap
                : Math.Min(catchUpSpeed * dt, 0.12);
            if (maxStep <= 0.0)
                return;
            double delta = target - current;
            if (delta > maxStep)
                delta = maxStep;
            if (delta < -maxStep)
                delta = -maxStep;
            if (Math.Abs(delta) < 0.0005)
                return;
            if (!InjectMouseDelta(delta))
            {
                Fail(
                    "cursor move",
                    new InvalidOperationException(
                        "mouse delta injection failed"));
                return;
            }
            HasActed = true;
            if (!_cursorMotionLogged)
            {
                _cursorMotionLogged = true;
                ChartExtMod.Log.Msg(
                    "[AutoplayInput] input event " +
                    "injection active");
            }
        }

        private static bool InjectMouseDelta(double deltaX)
        {
            Il2Cppifapp.Game.Scenes.GameScene scene =
                Il2Cppifapp.Game.Scenes.GameScene.IfceRef0034;
            if (scene is null ||
                scene.Pointer == IntPtr.Zero)
                return false;
            IfceRef0010.IfceRef0026 judge =
                Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
            if (judge is null ||
                judge.Pointer == IntPtr.Zero)
                return false;
            try
            {
                double sensitivity = ReadDouble(
                    judge.Pointer, 184);
                if (!double.IsFinite(sensitivity) ||
                    Math.Abs(sensitivity) < 0.0001)
                    sensitivity = 1.0;
                var move =
                    new UnityEngine.Vector2(
                        (float)(deltaX / sensitivity),
                        0f);
                double clock = _gestureClock;
                float cursorX = ReadFloat(
                    judge.Pointer,
                    NativeLayoutCatalog.SkyJudge.CursorX);
                if (float.IsFinite(cursorX))
                {
                    Marshal.WriteInt32(
                        judge.Pointer +
                        NativeLayoutCatalog.SkyJudge.CursorRaw,
                        BitConverter.SingleToInt32Bits(
                            cursorX));
                }
                judge.IfceRef0230(
                    clock,
                    move);
                SyncVisualCursor(judge.Pointer);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void SyncVisualCursor(IntPtr judge)
        {
            if (judge == IntPtr.Zero ||
                _visualSyncDisabled)
                return;
            try
            {
                Il2Cppifapp.Game.Scenes.Game.Track track =
                    _visualTrack;
                if (track is null ||
                    track.Pointer == IntPtr.Zero)
                {
                    track =
                        Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                    if (track is null ||
                        track.Pointer == IntPtr.Zero)
                        return;
                    _visualTrack = track;
                }

                float cursorX = ReadFloat(
                    judge,
                    NativeLayoutCatalog.SkyJudge.CursorX);
                float cursorRaw = ReadFloat(
                    judge,
                    NativeLayoutCatalog.SkyJudge.CursorRaw);
                if (float.IsFinite(cursorX))
                    track.IfceRef0231(cursorX);
                if (float.IsFinite(cursorRaw))
                    track.IfceRef0232(cursorRaw);
            }
            catch (Exception exception)
            {
                _visualSyncDisabled = true;
                _visualTrack = null;
                if (_visualSyncErrorLogged)
                    return;
                _visualSyncErrorLogged = true;
                ChartExtMod.Log.Warning(
                    "[AutoplayInput] visual cursor sync " +
                    "failed; autoplay continues: " +
                    exception.Message);
            }
        }

        private static bool WriteLanes(
            IntPtr judge,
            int lane,
            bool press,
            double nowSeconds)
        {
            IntPtr states = Marshal.ReadIntPtr(
                judge + NativeLayoutCatalog.SkyJudge.InputStates);
            if (states == IntPtr.Zero ||
                !LooksLikeArray(states))
                return false;
            int length = Marshal.ReadInt32(
                states +
                NativeLayoutCatalog.ArrayLengthOffset);
            if (lane < 0 || lane >= length)
                return false;

            IntPtr data = IntPtr.Add(
                states, NativeLayoutCatalog.ArrayDataOffset);
            int stride =
                NativeLayoutCatalog.SkyJudge.InputStateStride;
            IntPtr entry = IntPtr.Add(
                data, lane * stride);
            Marshal.WriteByte(
                entry,
                NativeLayoutCatalog.SkyJudge.InputHeld,
                1);
            if (press)
            {
                Marshal.WriteByte(
                    entry,
                    NativeLayoutCatalog.SkyJudge.InputConsumed,
                    0);
                Marshal.WriteByte(
                    entry,
                    NativeLayoutCatalog.SkyJudge.InputPressed,
                    1);
                Marshal.WriteInt64(
                    entry,
                    NativeLayoutCatalog.SkyJudge.InputPressedAt,
                    BitConverter.DoubleToInt64Bits(nowSeconds));
                Marshal.WriteInt64(
                    entry,
                    NativeLayoutCatalog.SkyJudge.InputLastInput,
                    BitConverter.DoubleToInt64Bits(nowSeconds));
            }
            return true;
        }

        private static int ChooseGroundLane(ActiveInput input)
        {
            int fallback = -1;
            for (int lane = input.First; lane <= input.Last; lane++)
            {
                if (LaneHeldByOther(input.Due.Id, lane)) continue;
                if (lane != _lastGroundLane) return lane;
                fallback = lane;
            }
            return fallback;
        }

        // Auto retains its existing exact-timing correction. Engine never calls this method.
        internal static bool TryPressGroundWhenDue(
            ChartExtState.AutoplayDue due,
            IntPtr note)
        {
            Il2Cppifapp.Game.LogicalNotePlayer player =
                Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
            IfceRef0008.IfceRef0024 compiled = player?.IfceRef0222;
            if (compiled is null ||
                compiled.Pointer == IntPtr.Zero)
                return false;
            var records = compiled.IfceRef0223;
            if (records is null ||
                !records.ContainsKey(due.Id))
                return false;
            Il2CppSystem.Memory<IfceRef0012.IfceRef0021> memory =
                records[due.Id];
            if (memory._object is null ||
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

            double delta = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.RuntimeLead));
            if (!double.IsFinite(delta))
                return false;
            if (due.Type == 2)
            {
                // The native hold head is judged by the press edge at the
                // authored start. Do not wait for the first interval record
                // (which can be 100ms+ after the head on grouped holds).
                if (delta > GroundEarlyWindowMs)
                    return false;
                return true;
            }
            unsafe
            {
                for (int r = 0; r < count; r++)
                {
                    byte* record = InteropUtil.RecordPointer(
                        arrayObject, sliceIndex, r);
                    if (*(record + InteropUtil.FinalOffset) != 0)
                        continue;
                    double offset =
                        BitConverter.Int64BitsToDouble(
                            *(long*)(record +
                                NativeLayoutCatalog.Record
                                    .RelativeTime));
                    if (!double.IsFinite(offset) ||
                        offset + delta > GroundEarlyWindowMs)
                        return false;
                    double corrected = -offset - 1.0;
                    Marshal.WriteInt64(
                        note + NativeLayoutCatalog.Note.RuntimeLead,
                        BitConverter.DoubleToInt64Bits(
                            corrected));
                    return true;
                }
            }
            return false;
        }

        private static double ReadRuntimeLead(IntPtr note) =>
            BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.RuntimeLead));

        internal static bool TryGetFlickRange(
            IntPtr note,
            out double center,
            out double sign,
            out double move,
            out double halfWidth)
        {
            center = ReadFloat(
                note, NativeLayoutCatalog.Note.StartCenter);
            int flags = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.Flags);
            int direction = (flags >> 8) & 0xFF;
            sign = direction == 16 ? -1.0 :
                direction == 4 ? 1.0 : 0.0;
            double width = ReadFloat(
                note, NativeLayoutCatalog.Note.StartWidth);
            move = 0.0;
            halfWidth = 0.0;
            if (!double.IsFinite(center) || sign == 0.0 ||
                !double.IsFinite(width) || width <= 0.0001)
                return false;
            halfWidth = width * 0.5;
            move = Math.Min(halfWidth, 0.08);
            if (move <= 0.0001)
                move = 0.0001;
            return true;
        }

        private static bool TryGetFlickSign(
            IntPtr note,
            out double sign)
        {
            int flags = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.Flags);
            int direction = (flags >> 8) & 0xFF;
            sign = direction == 16 ? -1.0 :
                direction == 4 ? 1.0 : 0.0;
            return sign != 0.0;
        }

        private static void ReleaseExpired(double nowMs, double clock)
        {
            Scratch.Clear();
            foreach (KeyValuePair<long, ActiveInput> pair
                     in Active)
            {
                var input = pair.Value;
                if (input.Pressed ? nowMs < input.ReleaseAtMs : nowMs <= input.Due.StartMs + 100d)
                    continue;
                Scratch.Add(pair.Key);
            }
            for (int i = 0; i < Scratch.Count; i++)
            {
                long id = Scratch[i];
                if (!Active.TryGetValue(id, out ActiveInput input))
                    continue;
                // Native _qz clears Held and records the release time. _pz reads
                // that time for a tail crossed between two judge passes.
                if (input.Pressed)
                    ClearIfGround(input, true, clock - Math.Max(0d, nowMs - input.ReleaseAtMs) / 1000d);
                Active.Remove(id);
            }
        }

        private static void ClearIfGround(
            ActiveInput input,
            bool preserveOtherHeld,
            double releasedAt = 0d)
        {
            if (input.IsGround)
                ClearLanes(
                    input.Lane,
                    input.Due.Id,
                    preserveOtherHeld, releasedAt);
        }

        private static void ClearLanes(
            int lane,
            long excludedId,
            bool preserveOtherHeld,
            double releasedAt = 0d)
        {
            IntPtr judge = JudgePointer();
            if (judge == IntPtr.Zero)
                return;
            IntPtr states = Marshal.ReadIntPtr(
                judge + NativeLayoutCatalog.SkyJudge.InputStates);
            if (states == IntPtr.Zero ||
                !LooksLikeArray(states))
                return;
            int length = Marshal.ReadInt32(
                states +
                NativeLayoutCatalog.ArrayLengthOffset);
            if (lane < 0 || lane >= length)
                return;
            if (preserveOtherHeld &&
                LaneHeldByOther(excludedId, lane))
                return;
            IntPtr data = IntPtr.Add(
                states, NativeLayoutCatalog.ArrayDataOffset);
            int stride =
                NativeLayoutCatalog.SkyJudge.InputStateStride;
            IntPtr entry = IntPtr.Add(
                data, lane * stride);
            Marshal.WriteByte(
                entry,
                NativeLayoutCatalog.SkyJudge.InputHeld,
                0);
            Marshal.WriteByte(
                entry,
                NativeLayoutCatalog.SkyJudge.InputPressed,
                0);
            Marshal.WriteByte(
                entry,
                NativeLayoutCatalog.SkyJudge.InputConsumed,
                0);
            Marshal.WriteInt64(
                entry,
                NativeLayoutCatalog.SkyJudge.InputPressedAt,
                0);
            Marshal.WriteInt64(
                entry,
                NativeLayoutCatalog.SkyJudge.InputLastInput,
                BitConverter.DoubleToInt64Bits(releasedAt));
        }

        internal static void ConsumeGroundEdges()
        {
            if (!Enabled || _failed || AutoplayRuntime.SkyOnly)
                return;
            IntPtr judge = JudgePointer();
            if (judge == IntPtr.Zero)
                return;
            IntPtr states = Marshal.ReadIntPtr(
                judge + NativeLayoutCatalog.SkyJudge.InputStates);
            if (states == IntPtr.Zero ||
                !LooksLikeArray(states))
                return;
            int length = Marshal.ReadInt32(
                states +
                NativeLayoutCatalog.ArrayLengthOffset);
            IntPtr data = IntPtr.Add(
                states, NativeLayoutCatalog.ArrayDataOffset);
            int stride =
                NativeLayoutCatalog.SkyJudge.InputStateStride;
            foreach (ActiveInput input in Active.Values)
            {
                if (!input.IsGround ||
                    !input.EdgePending)
                    continue;
                int lane = input.Lane;
                if (lane < 0 || lane >= length)
                    continue;
                IntPtr entry = IntPtr.Add(
                    data, lane * stride);
                if (Marshal.ReadByte(entry, NativeLayoutCatalog.SkyJudge.InputConsumed) != 0)
                    _groundConsumed++;
                Marshal.WriteByte(entry, NativeLayoutCatalog.SkyJudge.InputPressed, 0);
                input.EdgePending = false;
            }
        }

        private static bool LaneHeldByOther(
            long excludedId,
            int lane)
        {
            foreach (KeyValuePair<long, ActiveInput> pair in Active)
            {
                ActiveInput other = pair.Value;
                if (other.Due.Id == excludedId ||
                    !other.IsGround ||
                    !other.Pressed)
                    continue;
                if (other.Lane == lane)
                    return true;
            }
            return false;
        }

        internal static bool TryGetBarRange(
            IntPtr note,
            double nowMs,
            out double center,
            out double half)
        {
            center = double.NaN;
            half = 0.0;
            int startMs = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.StartMs);
            int endMs = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.EndMs);
            double duration = endMs - startMs;
            double startX = ReadFloat(
                note, NativeLayoutCatalog.Note.StartCenter);
            double endX = ReadFloat(
                note, NativeLayoutCatalog.Note.EndCenter);
            double startW = ReadFloat(
                note, NativeLayoutCatalog.Note.StartWidth);
            double endW = ReadFloat(
                note, NativeLayoutCatalog.Note.EndWidth);
            if (!double.IsFinite(startX) ||
                !double.IsFinite(endX) ||
                !double.IsFinite(startW) ||
                !double.IsFinite(endW))
                return false;
            if (duration <= 0.5)
            {
                center = startX;
                half = Math.Abs(startW) * 0.5;
                return true;
            }
            double progress = Math.Max(
                0.0,
                Math.Min(
                    1.0,
                    (nowMs - startMs) / duration));
            int flags = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.Flags);
            double left = Ease(
                (flags & 0x08) != 0 ? 1 :
                ((flags & 0x10) != 0 ? 2 : 0),
                progress);
            double right = Ease(
                (flags & 0x40) != 0 ? 1 :
                ((flags & 0x80) != 0 ? 2 : 0),
                progress);
            double x0 = -startW * 0.5 + startX +
                ((endX - endW * 0.5) -
                 (startX - startW * 0.5)) * left;
            double x1 = startW * 0.5 + startX +
                ((endX + endW * 0.5) -
                 (startX + startW * 0.5)) * right;
            center = (x0 + x1) * 0.5;
            half = Math.Abs(x1 - x0) * 0.5;
            return true;
        }

        private static double Ease(int kind, double progress)
        {
            const double HalfPi = Math.PI / 2.0;
            switch (kind)
            {
                case 1: return Math.Sin(progress * HalfPi);
                case 2: return 1.0 - Math.Cos(progress * HalfPi);
                default: return progress;
            }
        }

        internal static bool TryGetManagedSkyRange(
            long id,
            double nowMs,
            out double center,
            out double half,
            out double leadMs)
        {
            center = double.NaN;
            half = 0.0;
            leadMs = double.NaN;
            if (!ChartRuntimeContext.IsActive)
                return false;
            SkyBlockPlan plan =
                ChartRuntimeContext.Current?.SkyBlocks;
            if (plan == null ||
                !plan.MemberById.TryGetValue(
                    id, out SkyBlockMember member) || member.Mode == SkyBlockMode.BombArea)
                return false;
            if (!SkyBlockVisualRuntime.TryGetVisualTiming(
                    member,
                    nowMs,
                    out double visualNow,
                    out double visualStart,
                    out double visualEnd))
                return false;
            if (visualEnd <= visualStart ||
                visualNow > visualEnd)
                return false;
            double progress = visualNow < visualStart
                ? 0.0
                : (visualNow - visualStart) /
                  (visualEnd - visualStart);
            double authoredMs =
                member.StartMs +
                progress * (member.EndMs - member.StartMs);
            SkyBandRange range = member.RangeAt(authoredMs);
            center = (range.Lo + range.Hi) * 0.5;
            half = (range.Hi - range.Lo) * 0.5;
            leadMs = visualStart - visualNow;
            return double.IsFinite(center) &&
                   double.IsFinite(half);
        }

        internal static float ReadFloat(
            IntPtr pointer,
            int offset) =>
            BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(pointer, offset));

        internal static double ReadDouble(
            IntPtr pointer,
            int offset) =>
            BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(pointer, offset));

        internal static IntPtr NotePointer(
            ChartExtState.AutoplayDue due)
        {
            IntPtr basePtr =
                NativeNoteSlotTable.SlotBase(due.Side);
            if (basePtr == IntPtr.Zero)
                return IntPtr.Zero;
            IntPtr note = IntPtr.Add(
                basePtr,
                due.Position *
                NativeLayoutCatalog.NoteStride);
            if (Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.Id) !=
                due.Id)
                return IntPtr.Zero;
            return note;
        }

        internal static IntPtr JudgePointer()
        {
            IfceRef0010.IfceRef0026 judge =
                Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
            return judge is null
                ? IntPtr.Zero
                : judge.Pointer;
        }

        private static bool LooksLikeArray(IntPtr array)
        {
            if (array == IntPtr.Zero)
                return false;
            int length = Marshal.ReadInt32(
                array +
                NativeLayoutCatalog.ArrayLengthOffset);
            return length >= 0 && length <= 1_000_000;
        }

        private static void Fail(
            string stage,
            Exception exception)
        {
            _failed = true;
            try
            {
                ChartExtMod.Log.Error(
                    $"[AutoplayInput] {stage} failed; engine input " +
                    "mode and autoplay disabled; record fallback " +
                    "was not used: " + exception);
            }
            catch
            {
            }
            if (PracticeRuntime.OwnsNativeGame)
            {
                PracticeRuntime.StopFailedAutoplay(exception);
                return;
            }
            Enabled = false;
            AutoplayRuntime.Enabled = false;
        }

        private sealed class ActiveInput
        {
            internal ChartExtState.AutoplayDue Due;
            internal bool Pressed;
            internal bool IsGround;
            internal bool EdgePending;
            internal int First, Last;
            internal int Lane = -1;
            internal double ReleaseAtMs;
        }
    }
}
