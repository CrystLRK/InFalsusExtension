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
            internal Point(double x, double y, float r, float g, float b, float a)
            { X = (float)x; Y = (float)y; R = r; G = g; B = b; A = a; }
        }
        internal sealed class Geometry
        {
            internal readonly List<Point> Vertices;
            internal readonly List<int> Indices;
            internal Geometry(int vertices = 27, int indices = 51)
            { Vertices = new(vertices); Indices = new(indices); }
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
            for (int i = 0; i < g.Vertices.Count; i++)
            {
                Point point = g.Vertices[i];
                g.Vertices[i] = new Point(point.X * .8, point.Y * .8,
                    point.R, point.G, point.B, point.A);
            }
            return g;
        }
        // Halo alpha is spatial mask data; time intensity belongs to the individual hit.
        internal static Geometry BuildHalo(int frame)
        {
            if (frame < 0 || frame >= FrameCount) throw new ArgumentOutOfRangeException(nameof(frame));
            double p = frame / (double)(FrameCount - 1);
            double side = .8 * (.6 + 1.6 * (1 - (1 - p) * (1 - p)));
            var g = new Geometry(48, 144);
            for (int i = 0; i < 8; i++)
            {
                double u0 = i / 8.0, u1 = (i + 1) / 8.0;
                Ring(g, side + 1.12 * u1, side + 1.12 * u0, 0x46CFF7, HaloMask(u1), HaloMask(u0));
            }
            return g;
        }
        internal static double HaloIntensity(double ageMs)
        {
            if (!double.IsFinite(ageMs) || ageMs <= 0 || ageMs >= 240) return 0;
            double rise = Math.Clamp(ageMs / 20, 0, 1);
            double fall = Math.Clamp((ageMs - 20) / 220, 0, 1);
            double tail = (Math.Exp(-3 * fall) - Math.Exp(-3)) / (1 - Math.Exp(-3));
            return rise * rise * (3 - 2 * rise) * tail;
        }
        internal static double HaloMask(double u)
        {
            double sample = Math.Clamp(u, 0, 1) * 8;
            int i = Math.Min(7, (int)sample);
            return HaloKnot(i) + (HaloKnot(i + 1) - HaloKnot(i)) * (sample - i);
        }
        private static double HaloKnot(int i) => i switch
        {
            0 => .95, 1 => .95, 2 => .90, 3 => .82, 4 => .70,
            5 => .50, 6 => .30, 7 => .12, _ => 0
        };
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
