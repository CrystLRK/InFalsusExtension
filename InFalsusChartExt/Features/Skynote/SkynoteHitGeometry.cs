using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Owned fixed-budget animation frames; all triangles share one centroid.</summary>
    internal static class SkynoteHitGeometry
    {
        internal const int StepMs = 2;
        internal const int FrameCount = 121;
        internal readonly struct Point
        {
            internal readonly float X, Y, R, G, B, A;
            internal Point(double x, double y, uint rgb, double alpha)
            {
                X = (float)x; Y = (float)y;
                R = ((rgb >> 16) & 255) / 255f; G = ((rgb >> 8) & 255) / 255f;
                B = (rgb & 255) / 255f; A = (float)alpha;
            }
        }
        internal sealed class Geometry
        {
            internal readonly List<Point> Vertices = new(51);
            internal readonly List<int> Indices = new(123);
        }
        internal static int FrameIndex(double ageMs) =>
            (int)Math.Clamp(ageMs / StepMs, 0, FrameCount - 1);

        internal static Geometry Build(int frame)
        {
            if (frame < 0 || frame >= FrameCount) throw new ArgumentOutOfRangeException(nameof(frame));
            double p = frame / (double)(FrameCount - 1), alpha = Math.Pow(1 - p, .8);
            double side = .6 + 1.6 * (1 - (1 - p) * (1 - p));
            var g = new Geometry();
            Triangle(g, 0, 0, side, 0x46CFF7, .38 * alpha);
            for (int i = 0; i < 4; i++)
            {
                double u0 = i / 4.0, u1 = (i + 1) / 4.0;
                double inner = side + .14 * u0, outer = side + .14 * u1;
                double innerAlpha = GlowAlpha(u0) * alpha, outerAlpha = GlowAlpha(u1) * alpha;
                Ring(g, outer, inner, 0x46CFF7, outerAlpha, innerAlpha);
            }
            Ring(g, side, side - .16, 0xDCFAFF, alpha, alpha);
            Ring(g, side * .72, side * .72 - .05, 0xDCFAFF, .85 * alpha, .85 * alpha);
            Triangle(g, 0, 0, .36, 0xFFFFFF, Math.Pow(Math.Max(0, 1 - frame * StepMs / 120.0), .6));
            for (int i = 0; i < 3; i++)
            {
                double angle = Math.PI * .5 + i * Math.PI * 2 / 3;
                double distance = .5 + .85 * p;
                Triangle(g, Math.Cos(angle) * distance, Math.Sin(angle) * distance,
                    .13 * (1 - .25 * p), 0xDCFAFF, .90 * alpha);
            }
            return g;
        }
        private static double GlowAlpha(double u)
        {
            double e = Math.Exp(-4), value = (Math.Exp(-4 * u * u) - e) / (1 - e);
            return .42 * value;
        }
        private static Point Corner(int i, double side, double x, double y, uint rgb, double alpha)
        {
            double radius = side / Math.Sqrt(3), angle = Math.PI * .5 - i * Math.PI * 2 / 3;
            return new Point(x + Math.Cos(angle) * radius, y + Math.Sin(angle) * radius, rgb, alpha);
        }
        private static void Triangle(Geometry g, double x, double y, double side, uint rgb, double alpha)
        {
            int start = g.Vertices.Count;
            for (int i = 0; i < 3; i++) g.Vertices.Add(Corner(i, side, x, y, rgb, alpha));
            g.Indices.Add(start); g.Indices.Add(start + 1); g.Indices.Add(start + 2);
        }
        private static void Ring(Geometry g, double outer, double inner, uint rgb, double outerAlpha, double innerAlpha)
        {
            int start = g.Vertices.Count;
            for (int i = 0; i < 3; i++) g.Vertices.Add(Corner(i, outer, 0, 0, rgb, outerAlpha));
            for (int i = 0; i < 3; i++) g.Vertices.Add(Corner(i, inner, 0, 0, rgb, innerAlpha));
            for (int i = 0; i < 3; i++)
            {
                int next = (i + 1) % 3;
                g.Indices.Add(start + i); g.Indices.Add(start + next); g.Indices.Add(start + i + 3);
                g.Indices.Add(start + i + 3); g.Indices.Add(start + next); g.Indices.Add(start + next + 3);
            }
        }
    }
}
