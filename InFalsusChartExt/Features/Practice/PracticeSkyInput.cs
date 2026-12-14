using System;
using System.Collections.Generic;
using static InFalsusChartExt.PracticeAttemptChart;
using static InFalsusChartExt.PracticeGroundTap;
using Pointer = InFalsusChartExt.PracticeDeviceInput.Pointer;

namespace InFalsusChartExt
{
    /// <summary>Ordinary continuous sky tracking and directional Flicks in a single attempt.</summary>
    internal sealed class PracticeSkyInput
    {
        private const double FlickWindow = 200;
        private const double MotionWindow = 50;
        private const ulong BetterGrade = 0xFCF8F060C080;
        private const ulong BeforePoint = 0x1FDF9F1E3C181;

        internal readonly record struct SkyResult(long Id, Judgment Grade, bool RetireVisual);
        private readonly record struct Motion(double Time, float From);

        private sealed class Candidate(DrawNote note, Area contact)
        {
            internal readonly DrawNote Note = note;
            internal readonly Area Contact = contact;

            internal Judgment Best;
            internal bool Finished;
            internal double Activation => Contact?.Entry ?? Note.Head - FlickWindow;
        }

        private sealed class Area
        {
            private const double ContactGrace = 300;
            private const double ReturnAfterBreak = 500;
            private readonly HoldTiming _timing;
            private readonly double _stop;
            private double _elapsed;
            private double _next;
            private double _lastContact = double.NegativeInfinity;
            private double _blockedUntil = double.NegativeInfinity;
            private bool _initialized;
            private bool _latched;
            private bool _bombFailed;

            internal Area(HoldTiming timing, double start, double stop)
            {
                _timing = timing;
                Entry = Math.Max(timing.HeadMs, start);
                _stop = Math.Min(timing.TailMs, stop);
                double skip = Math.Max(0, Math.Ceiling((Entry - timing.HeadMs) / timing.IntervalMs) - 1);
                _elapsed = skip * timing.IntervalMs;
                NextPoint();
                while (_next < Entry)
                    NextPoint();
            }

            internal Area Previous { get; set; }
            internal double Entry { get; }
            internal bool Touching { get; private set; }
            internal bool Finished(double time) => time >= _stop && _next > _stop;

            internal void Advance(in DrawNote note, double time, Pointer previous, Pointer current,
                List<SkyResult> results)
            {
                if (note.IsBombArea)
                {
                    AdvanceBomb(note, time, previous, current, results);
                    return;
                }
                var band = PracticeSkyShape.At(note, time);
                var startingBand = PracticeSkyShape.At(note, Entry);
                bool within = time <= _stop && current.Present && band.Covers(current.Position);
                if (!_initialized)
                {
                    if (Previous != null)
                    {
                        _latched = Previous._latched;
                        _lastContact = Previous._lastContact;
                        _blockedUntil = Previous._blockedUntil;
                    }
                    bool crossed = current.Present && previous.Present &&
                        startingBand.Intersects(previous.Position, current.Position);
                    if (!_latched && (within || crossed))
                    {
                        _latched = true;
                        _lastContact = time;
                    }
                    _initialized = true;
                }

                if (within && time >= _blockedUntil)
                {
                    _latched = true;
                    _lastContact = time;
                }
                else if (_latched && time - _lastContact >= ContactGrace)
                {
                    _latched = false;
                    _blockedUntil = _lastContact + ContactGrace + ReturnAfterBreak;
                }
                Touching = _latched && within;

                while (_next <= _stop && _next <= time)
                {
                    if (!_latched && time < _stop && time >= _blockedUntil)
                        break;
                    results.Add(new SkyResult(note.Id, _latched ? Judgment.Shiny : Judgment.Miss, false));
                    NextPoint();
                }
            }

            private void AdvanceBomb(in DrawNote note, double time, Pointer previous, Pointer current,
                List<SkyResult> results)
            {
                while (_next <= _stop && _next <= time)
                {
                    var band = PracticeSkyShape.At(note, _next);
                    bool covered = current.Present && (band.Covers(current.Position) ||
                        previous.Present && band.Intersects(previous.Position, current.Position));
                    bool firstFailure = !_bombFailed && !covered;
                    _bombFailed |= !covered;
                    results.Add(new SkyResult(note.Id, _bombFailed ? Judgment.ExactEarly : Judgment.Miss,
                        firstFailure));
                    NextPoint();
                }
                Touching = !_bombFailed && current.Present &&
                    time <= _stop && PracticeSkyShape.At(note, time).Covers(current.Position);
            }

            private void NextPoint()
            {
                _next = _timing.TryNextBodyPoint(ref _elapsed, out double point)
                    ? point : double.PositiveInfinity;
            }
        }

        private readonly List<Candidate> _source = new();
        private readonly List<Candidate> _active = new();
        private readonly List<SkynoteDescriptor> _skynotes = new();
        private readonly List<SkynoteDescriptor> _activeSkynotes = new();
        private readonly HashSet<long> _touching = new();
        private readonly Queue<Motion> _motion = new();
        private Pointer _previous;
        private int _next;
        private int _nextSkynote;
        private float _direction;

        internal PracticeSkyInput(PracticeAttemptChart chart, PracticeSelection selection)
        {
            var latestByGroup = new Dictionary<uint, Candidate>();
            for (int i = 0; i < chart.NativeNoteCount; i++)
            {
                if (!(chart.TryGetOrdinarySky(i, out var note, out var timing) ||
                      chart.TryGetBombArea(i, out note, out timing)) ||
                    note.Head >= selection.RangeEndMs || note.Tail < selection.SeekTimeMs)
                    continue;

                var area = note.Kind == VisualNoteKind.SkyArea
                    ? new Area(timing, selection.SeekTimeMs, selection.RangeEndMs) : null;
                var candidate = new Candidate(note, area);
                if (area != null && !note.IsBombArea)
                {
                    if (latestByGroup.TryGetValue(note.AuthoredGroup, out var previous) &&
                        previous.Note.Tail == note.Head && previous.Note.Head < note.Head)
                        area.Previous = previous.Contact;
                    latestByGroup[note.AuthoredGroup] = candidate;
                }
                _source.Add(candidate);
            }
            _source.Sort((left, right) =>
            {
                int time = left.Activation.CompareTo(right.Activation);
                return time != 0 ? time : left.Note.Id.CompareTo(right.Note.Id);
            });
            if (chart.Skynotes != null)
                foreach (var note in chart.Skynotes)
                    if (!note.NoInput && note.NativeId >= 0 &&
                        note.TimeMs >= selection.SeekTimeMs && note.TimeMs < selection.RangeEndMs)
                        _skynotes.Add(note);
        }

        internal bool IsTouching(long id) => _touching.Contains(id);

        internal void Advance(double time, double inputTimeMs, Pointer pointer, List<SkyResult> results)
        {
            Pointer previous = _previous;
            bool samePointer = previous.Present && pointer.Present &&
                previous.Device == pointer.Device && previous.Contact == pointer.Contact;
            RecordMotion(inputTimeMs, previous, pointer, samePointer);
            _previous = pointer;
            _touching.Clear();
            while (_next < _source.Count && _source[_next].Activation <= time)
                _active.Add(_source[_next++]);

            int keep = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                var candidate = _active[i];
                var note = candidate.Note;
                if (candidate.Contact != null)
                {
                    var area = candidate.Contact;
                    area.Advance(note, time, samePointer ? previous : default, pointer, results);
                    if (area.Touching)
                        _touching.Add(note.Id);
                    candidate.Finished = area.Finished(time);
                }
                else
                    JudgeFlick(candidate, time, pointer, results);
                if (!candidate.Finished)
                    _active[keep++] = candidate;
            }
            _active.RemoveRange(keep, _active.Count - keep);
            AdvanceSkynotes(time, pointer, results);
        }

        private void AdvanceSkynotes(double time, Pointer pointer, List<SkyResult> results)
        {
            while (_nextSkynote < _skynotes.Count &&
                _skynotes[_nextSkynote].TimeMs - time <= SkynoteJudgment.WindowMs)
                _activeSkynotes.Add(_skynotes[_nextSkynote++]);

            int write = 0;
            for (int i = 0; i < _activeSkynotes.Count; i++)
            {
                var note = _activeSkynotes[i];
                bool hit = pointer.Present && pointer.Action &&
                    SkynoteJudgment.Covers(note.Center, note.Width, pointer.Position);
                byte grade = 0;
                bool final = false;
                SkynoteJudgment.Step(time - note.TimeMs, hit, ref grade, ref final);
                if (final)
                    results.Add(new SkyResult(note.NativeId, (Judgment)grade, true));
                else
                    _activeSkynotes[write++] = note;
            }
            _activeSkynotes.RemoveRange(write, _activeSkynotes.Count - write);
        }

        internal void ResetPointer()
        {
            _previous = default;
            _motion.Clear();
            _direction = 0;
        }

        private void RecordMotion(double time, Pointer previous, Pointer current, bool samePointer)
        {
            if (!samePointer)
            {
                _motion.Clear();
                _direction = 0;
                return;
            }
            while (_motion.TryPeek(out var first) && time - first.Time > MotionWindow)
                _motion.Dequeue();
            float delta = current.Position - previous.Position;
            if (delta == 0)
                return;
            float direction = Math.Sign(delta);
            if (_direction != direction)
            {
                _motion.Clear();
                _direction = direction;
            }
            if (_motion.Count == 128)
                _motion.Dequeue();
            _motion.Enqueue(new Motion(time, previous.Position));
        }

        private void JudgeFlick(Candidate candidate, double time, Pointer pointer, List<SkyResult> results)
        {
            var note = candidate.Note;
            var head = PracticeSkyShape.AtHead(note);
            uint desiredDirection = (note.Flags & PracticeSkyShape.FlickRight) != 0
                ? PracticeSkyShape.FlickRight : PracticeSkyShape.FlickLeft;
            uint currentDirection = _direction > 0 ? PracticeSkyShape.FlickRight : PracticeSkyShape.FlickLeft;
            bool contact = pointer.Present && currentDirection == desiredDirection &&
                _motion.TryPeek(out var first) && Math.Abs(pointer.Position - first.From) > .001f &&
                head.Intersects(first.From, pointer.Position, 0);

            double ahead = note.Head - time;
            var grade = FlickGrade(ahead);
            ulong mask = ahead >= 0 ? BeforePoint : BetterGrade;
            bool candidateCanImprove = (mask & 1UL << (7 * (int)grade + (int)candidate.Best)) != 0;
            if (candidateCanImprove && (contact || grade == Judgment.Miss))
                candidate.Best = grade;
            if (ahead >= 0 || candidateCanImprove && candidate.Best != Judgment.Shiny)
                return;
            candidate.Finished = true;
            results.Add(new SkyResult(note.Id, candidate.Best, true));
        }

        private static Judgment FlickGrade(double ahead)
        {
            double error = Math.Abs(ahead);
            if (error <= 50)
                return Judgment.Shiny;
            if (error <= 100)
                return ahead > 0 ? Judgment.ExactEarly : Judgment.ExactLate;
            if (error <= FlickWindow)
                return ahead > 0 ? Judgment.NearEarly : Judgment.NearLate;
            return ahead < 0 ? Judgment.Miss : Judgment.Pending;
        }
    }
}
