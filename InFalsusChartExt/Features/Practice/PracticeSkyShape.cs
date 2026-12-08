using System;
using static InFalsusChartExt.PracticeAttemptChart;

namespace InFalsusChartExt
{
    /// <summary>Normalized authored sky boundaries shared by the private draw and input paths.</summary>
    internal static class PracticeSkyShape
    {
        internal const uint FlickLeft = 0x1000;
        internal const uint FlickRight = 0x400;
        private const float ContactPadding = .02f;

        internal readonly record struct Band(float Left, float Right)
        {
            internal bool Covers(float position) => position >= Left - ContactPadding && position <= Right + ContactPadding;

            internal bool Intersects(float previous, float current, float padding = ContactPadding)
                => Math.Min(previous, current) <= Right + padding && Math.Max(previous, current) >= Left - padding;
        }

        internal static Band At(in DrawNote note, double time)
        {
            double progress = note.Tail <= note.Head ? 0 : Math.Clamp((time - note.Head) / (note.Tail - note.Head), 0, 1);
            float startLeft = note.HeadCenter - note.HeadWidth * .5f;
            float startRight = note.HeadCenter + note.HeadWidth * .5f;
            float endLeft = note.TailCenter - note.TailWidth * .5f;
            float endRight = note.TailCenter + note.TailWidth * .5f;
            return new Band(
                startLeft + (float)(endLeft - startLeft) * Ease(progress, note.Flags, 0x08, 0x10),
                startRight + (float)(endRight - startRight) * Ease(progress, note.Flags, 0x40, 0x80));
        }

        internal static Band AtHead(in DrawNote note) =>
            new(note.HeadCenter - note.HeadWidth * .5f, note.HeadCenter + note.HeadWidth * .5f);

        private static float Ease(double u, uint flags, uint easeOut, uint easeIn)
        {
            if ((flags & easeOut) != 0)
                return (float)Math.Sin(u * Math.PI * .5);
            if ((flags & easeIn) != 0)
                return (float)(1 - Math.Cos(u * Math.PI * .5));
            return (float)u;
        }
    }
}
