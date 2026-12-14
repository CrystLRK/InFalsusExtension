using System;
using System.Collections.Generic;
using UnityEngine;
using static InFalsusChartExt.PracticeAttemptChart;

namespace InFalsusChartExt
{
    /// <summary>Renders an attempt's chart in its own viewport and scroll coordinates.</summary>
    internal sealed class PracticeField
    {
        private const double FarMs = 1800;
        private const double NearMs = 430;
        private static readonly Color Ground = new(0.24f, 0.79f, 0.95f);
        private static readonly Color Sky = new(0.76f, 0.48f, 1f);
        private static readonly Color Hold = new(0.43f, 0.86f, 0.69f);
        private static readonly Color Bomb = new(1f, 0.39f, 0.39f);

        private readonly record struct ProjectedNote(DrawNote Note, double Head, double Tail)
        {
            internal double Min => Math.Min(Head, Tail);
            internal double Max => Math.Max(Head, Tail);
        }
        private readonly record struct FlickKey(int Group, double Time, uint Direction, float Center, float Width);

        private sealed class Group
        {
            internal readonly List<ProjectedNote> Notes = new();
            internal double[] MaxTail;
        }

        private readonly Dictionary<int, Group> _groups = new();
        private readonly PracticeVisualTimeline _timeline;
        private readonly PracticeSkyPalette _skyPalette;
        private readonly HashSet<long> _settled = new();

        internal PracticeField(PracticeAttemptChart chart, PracticeSelection selection, PracticeSkyPalette skyPalette = null)
        {
            _timeline = chart.VisualTimeline;
            _skyPalette = skyPalette;
            var flicks = new Dictionary<FlickKey, Queue<float>>();
            foreach (var flick in chart.ElevatedFlicks)
            {
                uint flags = (uint)flick.Direction << 8;
                var key = new FlickKey(flick.TimingGroup, flick.TimeMs, flags, flick.Center, Math.Abs(flick.Width));
                if (!flicks.TryGetValue(key, out var heights))
                    flicks.Add(key, heights = new Queue<float>());
                heights.Enqueue(flick.Y);
            }

            for (int i = 0; i < chart.NativeNoteCount; i++)
                if (chart.TryDescribeNative(i, out var note))
                {
                    if (note.Kind is VisualNoteKind.Tap or VisualNoteKind.Hold or VisualNoteKind.Bomb &&
                        chart.HasExtendedVisual(note.Id)) continue;
                    if (note.Kind == VisualNoteKind.Flick && chart.HasExtendedVisual(note.Id))
                    {
                        uint flags = note.Flags & (PracticeSkyShape.FlickLeft | PracticeSkyShape.FlickRight);
                        var key = new FlickKey(note.Group, note.Head, flags, note.HeadCenter, note.HeadWidth);
                        if (flicks.TryGetValue(key, out var heights) && heights.TryDequeue(out float y))
                            note = note with { Height = y };
                    }
                    Add(note, selection);
                }
            for (int i = 0; i < chart.VisualNoteCount; i++)
            {
                if (!chart.TryGetVisualNote(i, out var note))
                    continue;
                if (note.Kind == VisualNoteKind.Tap && (note.Flags & SkynotePlan.Flag) != 0)
                    continue;
                bool ground = note.Side is >= 1 and <= 3 &&
                    note.Kind is VisualNoteKind.Tap or VisualNoteKind.Hold or VisualNoteKind.Bomb;
                float center = ground ? (float)(note.StartCenter + note.StartWidth * .5) / 6f : (float)note.StartCenter;
                float width = ground ? (float)note.StartWidth / 6f : (float)note.StartWidth;
                if (FreeGround.IsFree(note))
                {
                    center = (float)((note.StartCenter * 4d + 1d) / 6d);
                    width = (float)(note.StartWidth * 4d / 6d);
                }
                Add(new DrawNote(note.SourceId, note.TimingGroup, note.Kind, (int)note.Side,
                    unchecked((int)note.StartMs), unchecked((int)note.EndMs), center,
                    ground ? center : (float)note.EndCenter, width,
                    ground ? width : (float)note.EndWidth, true, note.Lifetime == VisualNoteLifetime.NoClip)
                {
                    Flags = note.Flags,
                    Height = note.VisualY,
                }, selection);
            }
            if (chart.Skynotes != null)
                foreach (var note in chart.Skynotes)
                    Add(new DrawNote(note.NoInput ? note.SourceId : note.NativeId, note.TimingGroup, VisualNoteKind.Tap,
                        4, note.TimeMs, note.TimeMs, (float)note.Center, (float)note.Center, (float)note.Width,
                        (float)note.Width, note.NoInput, note.NoClip)
                    {
                        Flags = SkynotePlan.Flag,
                        Height = note.VisualY,
                    }, selection);
            foreach (var arc in chart.Arcs)
                Add(new DrawNote(long.MinValue, arc.TimingGroup, VisualNoteKind.SkyArea, 4,
                    arc.TimeMs, (double)arc.TimeMs + arc.DurationMs, arc.StartX, arc.EndX,
                    .016f, .016f, true, arc.NoClip) { Arc = arc }, selection);
            foreach (var group in _groups.Values)
            {
                group.Notes.Sort((left, right) => left.Min.CompareTo(right.Min));
                group.MaxTail = new double[checked(group.Notes.Count * 4)];
                IndexTails(group, 1, 0, group.Notes.Count);
            }
        }

        internal void Settle(long id) => _settled.Add(id);

        private void Add(DrawNote note, PracticeSelection selection)
        {
            if (note.Head >= selection.RangeEndMs || note.Head < selection.SeekTimeMs &&
                (note.Kind == VisualNoteKind.Hold || note.Tail < selection.SeekTimeMs && !note.RetainAfterLine))
                return;
            double head = _timeline.PositionMs(note.Group, note.Head);
            double tail = _timeline.PositionMs(note.Group, Math.Max(note.Head, note.Tail));
            if (!double.IsFinite(head) || !double.IsFinite(tail))
                return;
            if (!_groups.TryGetValue(note.Group, out var group))
                _groups.Add(note.Group, group = new Group());
            group.Notes.Add(new ProjectedNote(note, head, tail));
        }

        private static double IndexTails(Group group, int node, int first, int end)
        {
            int count = end - first;
            if (count == 1)
                return group.MaxTail[node] = group.Notes[first].Max;
            int middle = first + count / 2;
            return group.MaxTail[node] = Math.Max(IndexTails(group, node * 2, first, middle),
                IndexTails(group, node * 2 + 1, middle, end));
        }

        internal void Draw(Rect viewport, double time, uint held, PracticeGroundInput ground)
            => Draw(viewport, time, held, default, ground, null);

        internal void Draw(Rect viewport, double time, uint held, PracticeDeviceInput.Pointer pointer,
            PracticeGroundInput ground, PracticeSkyInput sky)
        {
            float center = viewport.center.x;
            float lane = viewport.width / 6f;
            float line = ViewLine(viewport);
            DrawRect(viewport, new Color(.028f, .046f, .075f));
            for (int i = 0; i < 6; i++)
            {
                Color laneColor = (held & (1u << i)) != 0
                    ? new Color(.10f, .22f, .33f)
                    : i % 2 == 0 ? new Color(.07f, .105f, .16f) : new Color(.055f, .088f, .14f);
                DrawRect(new Rect(viewport.x + lane * i + 1, viewport.y, lane - 2, viewport.height), laneColor);
            }
            foreach (var (groupId, group) in _groups)
                DrawVisible(group, 1, 0, group.Notes.Count, viewport, time,
                    _timeline.PositionMs(groupId, time), ground, sky);
            DrawRect(new Rect(center - viewport.width * .5f, line - 1, viewport.width, 2),
                new Color(.86f, .95f, 1f));
            if (pointer.Present)
            {
                float x = ViewX(viewport, pointer.Position, 0);
                float y = ViewY(viewport, 0, true);
                DrawClipped(viewport, new Rect(x - 2, y - 10, 4, 20), Color.white);
            }
        }

        private void DrawVisible(Group group, int node, int first, int end, Rect viewport, double time, double origin,
            PracticeGroundInput ground, PracticeSkyInput sky)
        {
            if (group.Notes[first].Min > origin + FarMs || group.MaxTail[node] < origin - NearMs)
                return;
            if (end - first == 1)
            {
                DrawNoteAt(group.Notes[first], viewport, time, origin, ground, sky);
                return;
            }
            int mid = first + (end - first) / 2;
            DrawVisible(group, node * 2, first, mid, viewport, time, origin, ground, sky);
            DrawVisible(group, node * 2 + 1, mid, end, viewport, time, origin, ground, sky);
        }

        private void DrawNoteAt(ProjectedNote projected, Rect viewport, double time, double origin,
            PracticeGroundInput ground, PracticeSkyInput sky)
        {
            var note = projected.Note;
            if (!note.RetainAfterLine && time > note.Tail + (note.VisualOnly ? 0 : 100) ||
                !note.VisualOnly && _settled.Contains(note.Id))
                return;
            bool aerial = note.Side is 0 or 4 || note.Kind is VisualNoteKind.SkyArea or VisualNoteKind.Flick;
            if (note.Kind == VisualNoteKind.SkyArea)
            {
                if (note.Arc != null)
                {
                    DrawArc(projected, viewport, time, origin);
                    return;
                }
                DrawSkyArea(projected, viewport, time, origin, !note.VisualOnly && sky?.IsTouching(note.Id) == true);
                return;
            }
            float headY = ViewY(viewport, projected.Head - origin, aerial);
            if (aerial && float.IsFinite(note.Height))
                headY = ViewY(viewport, projected.Head - origin, false) - HeightOffset(viewport, note.Height);
            float tailY = ViewY(viewport, projected.Tail - origin, aerial);
            float headX = ViewX(viewport, note.HeadCenter, projected.Head - origin);
            float tailX = ViewX(viewport, note.TailCenter, projected.Tail - origin);
            float headWidth = ViewWidth(viewport, note.HeadWidth, projected.Head - origin);
            float tailWidth = ViewWidth(viewport, note.TailWidth, projected.Tail - origin);
            bool skynote = (note.Flags & SkynotePlan.Flag) != 0;
            Color color = skynote ? Ground : note.Kind == VisualNoteKind.Bomb ? Bomb : aerial ? Sky :
                note.Kind == VisualNoteKind.Hold ? Hold : Ground;
            bool holding = !note.VisualOnly && note.Kind == VisualNoteKind.Hold &&
                time >= note.Head && time <= note.Tail && ground.IsHoldActive(note.Id);
            if (holding)
                color = Color.Lerp(color, Color.white, .4f);
            bool clippedHold = note.Kind == VisualNoteKind.Hold && !note.RetainAfterLine &&
                time >= note.Head && time <= note.Tail && projected.Head <= origin && projected.Tail >= origin;
            if (holding || clippedHold)
            {
                headY = ViewLine(viewport);
                headX = ViewX(viewport, note.HeadCenter, 0);
                headWidth = ViewWidth(viewport, note.HeadWidth, 0);
            }
            if (note.VisualOnly)
                color.a = .55f;
            if (note.Tail > note.Head && note.Kind == VisualNoteKind.Hold)
            {
                color.a *= .6f;
                DrawBody(viewport, headX, headY, headWidth, tailX, tailY, tailWidth, color);
            }
            if (holding || clippedHold || projected.Head - origin is >= -NearMs and <= FarMs)
            {
                DrawClipped(viewport, new Rect(headX - headWidth * .5f, headY - 5, headWidth, 10), color);
                if (skynote)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float cap = headWidth * (i + 1) / 5f;
                        DrawClipped(viewport, new Rect(headX - cap * .5f, headY - 15 + i * 2, cap, 2), color);
                    }
                }
                if (note.Kind == VisualNoteKind.Flick)
                {
                    bool right = (note.Flags & PracticeSkyShape.FlickRight) != 0;
                    float edge = headX + headWidth * (right ? .36f : -.36f);
                    DrawClipped(viewport, new Rect(edge - 3, headY - 8, 6, 16), Color.white);
                }
            }
        }

        private void DrawArc(ProjectedNote projected, Rect view, double time, double origin)
        {
            var note = projected.Note;
            var arc = note.Arc;
            if (arc.DurationMs <= 0)
                return;
            double first = note.RetainAfterLine ? note.Head : Math.Max(note.Head, Math.Min(note.Tail, time));
            const int strips = 24;
            Color color = _skyPalette?.Edge ?? Sky;
            color.a = arc.NoInput ? .45f : .8f;
            for (int i = 0; i < strips; i++)
            {
                double at = first + (note.Tail - first) * (i + .5) / strips;
                double depth = _timeline.PositionMs(note.Group, at) - origin;
                if (depth < -NearMs || depth > FarMs)
                    continue;
                float fraction = (float)((at - note.Head) / arc.DurationMs);
                var (xCurve, yCurve) = ArcProgress(arc.Ease, fraction);
                float x = ViewX(view, Mathf.Lerp(arc.StartX, arc.EndX, xCurve), depth);
                float y = ViewY(view, depth, false) - HeightOffset(view, Mathf.Lerp(arc.StartY, arc.EndY, yCurve));
                float width = Mathf.Max(3f, view.width * .016f * Scale(depth));
                float height = Mathf.Max(3f, view.height * (float)((note.Tail - first) / (strips * FarMs)));
                DrawClipped(view, new Rect(x - width * .5f, y - height * .5f, width, height), color);
            }
        }

        private static (float X, float Y) ArcProgress(int ease, float t)
        {
            float fast = (float)Math.Sin(t * Math.PI * .5);
            float slow = (float)(1 - Math.Cos(t * Math.PI * .5));
            float composite = t <= .5 ? (float)((1 - Math.Cos(t * Math.PI)) * .5) :
                (float)(.5 + Math.Sin((t * 2 - 1) * Math.PI * .5) * .5);
            return ease switch
            {
                1 => (fast, t),
                2 => (slow, t),
                3 => (fast, fast),
                4 => (fast, slow),
                5 => (slow, fast),
                6 => (slow, slow),
                7 => (composite, composite),
                _ => (t, t),
            };
        }

        private void DrawSkyArea(ProjectedNote projected, Rect viewport, double time, double origin, bool touching)
        {
            var note = projected.Note;
            double start = note.RetainAfterLine ? note.Head : Math.Max(note.Head, Math.Min(note.Tail, time));
            if (start >= note.Tail)
                return;
            Color baseColor = note.IsBombArea ? _skyPalette?.Warning ?? Bomb : _skyPalette?.Body ?? Sky;
            Color color = touching ? Color.Lerp(baseColor, Color.white, .48f) : baseColor;
            color.a = note.VisualOnly ? .42f : .65f;

            const int strips = 16;
            double step = (note.Tail - start) / strips;
            double previous = _timeline.PositionMs(note.Group, start) - origin;
            for (int i = 0; i < strips; i++)
            {
                double end = i == strips - 1 ? note.Tail : start + (i + 1) * step;
                double next = _timeline.PositionMs(note.Group, end) - origin;
                if (Math.Max(previous, next) >= -NearMs && Math.Min(previous, next) <= FarMs)
                {
                    var band = PracticeSkyShape.At(note, end - step * .5);
                    double depth = (previous + next) * .5;
                    float min = ViewX(viewport, band.Left, depth);
                    float max = ViewX(viewport, band.Right, depth);
                    float a = ViewY(viewport, previous, true);
                    float b = ViewY(viewport, next, true);
                    float height = Mathf.Max(1, Mathf.Abs(a - b) + .25f);
                    float top = Mathf.Min(a, b);
                    DrawClipped(viewport, new Rect(min, top, Mathf.Max(1, max - min), height), color);
                    if (!note.IsBombArea && max > min)
                    {
                        Color edge = _skyPalette?.Edge ?? Sky;
                        edge.a = color.a;
                        DrawClipped(viewport, new Rect(min, top, 1, height), edge);
                        DrawClipped(viewport, new Rect(max - 1, top, 1, height), edge);
                    }
                }
                previous = next;
            }
        }

        private static void DrawBody(Rect viewport, float ax, float ay, float aw, float bx, float by, float bw, Color color)
        {
            // Screen-space slices use both endpoint centers and widths in the independent field.
            if (ay > by)
            {
                (ax, bx) = (bx, ax);
                (ay, by) = (by, ay);
                (aw, bw) = (bw, aw);
            }
            float top = Mathf.Max(viewport.yMin, ay);
            float end = Mathf.Min(viewport.yMax, by);
            if (end <= top)
                return;
            if (ax == bx && aw == bw)
            {
                DrawClipped(viewport, new Rect(ax - aw * .5f, top, aw, end - top), color);
                return;
            }
            const int strips = 12;
            float step = (end - top) / strips;
            for (int i = 0; i < strips; i++)
            {
                float y = top + step * i;
                float part = (y + step * .5f - ay) / (by - ay);
                float x = Mathf.Lerp(ax, bx, part);
                float width = Mathf.Lerp(aw, bw, part);
                DrawClipped(viewport, new Rect(x - width * .5f, y, width, step + .25f), color);
            }
        }

        private static float ViewLine(Rect view) => view.y + view.height * .76f;

        private static float HeightOffset(Rect view, float height) => (height + .2f) / 1.2f * view.height * .13f;

        private static float ViewY(Rect view, double z, bool aerial) =>
            ViewLine(view) - (float)(z / FarMs) * view.height * .73f - (aerial ? .13f * view.height : 0);

        private static float Scale(double z) => 1f - .35f * Mathf.Clamp01((float)(z / FarMs));

        private static float ViewX(Rect view, float position, double z) =>
            view.center.x + (Mathf.Clamp01(position) - .5f) * view.width * Scale(z);

        private static float ViewWidth(Rect view, float width, double z) =>
            Mathf.Clamp(width * view.width * Scale(z), 7f, view.width);

        private static void DrawClipped(Rect view, Rect rect, Color color)
        {
            float left = Mathf.Max(view.xMin, rect.xMin), right = Mathf.Min(view.xMax, rect.xMax);
            float top = Mathf.Max(view.yMin, rect.yMin), bottom = Mathf.Min(view.yMax, rect.yMax);
            if (right > left && bottom > top)
                DrawRect(new Rect(left, top, right - left, bottom - top), color);
        }

        internal static void DrawRect(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
