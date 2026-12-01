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
            internal readonly List<Point> Vertices = new(75);
            internal readonly List<int> Indices = new(195);
        }
        internal static int FrameIndex(double ageMs) =>
            (int)Math.Clamp(ageMs / StepMs, 0, FrameCount - 1);

        internal static Geometry Build(int frame)
        {
            if (frame < 0 || frame >= FrameCount) throw new ArgumentOutOfRangeException(nameof(frame));
            double p = frame / (double)(FrameCount - 1), alpha = BrightnessAtAge(frame * StepMs);
            double side = .6 + 1.6 * (1 - (1 - p) * (1 - p));
            var g = new Geometry();
            Triangle(g, 0, 0, side, 0x46CFF7, .65 * alpha);
            for (int i = 0; i < 8; i++)
            {
                double u0 = i / 8.0, u1 = (i + 1) / 8.0;
                double inner = side + .56 * u0, outer = side + .56 * u1;
                double innerAlpha = GlowAlpha(u0) * alpha, outerAlpha = GlowAlpha(u1) * alpha;
                Ring(g, outer, inner, 0x46CFF7, outerAlpha, innerAlpha);
            }
            Ring(g, side, side - .16, 0xFFFFFF, alpha, alpha);
            Ring(g, side * .72, side * .72 - .05, 0xDCFAFF, .95 * alpha, .95 * alpha);
            Triangle(g, 0, 0, side * .60, 0xFFFFFF, alpha);
            for (int i = 0; i < 3; i++)
            {
                double angle = Math.PI * .5 + i * Math.PI * 2 / 3;
                double distance = .5 + .85 * p;
                Triangle(g, Math.Cos(angle) * distance, Math.Sin(angle) * distance,
                    .13 * (1 - .25 * p), 0xDCFAFF, .90 * alpha);
            }
            return g;
        }
        // Peak reference from the actual 120-Hz left/right Flick sprites, not an HDR multiplier.
        internal static double BrightnessAtAge(double ageMs)
        {
            double age = Math.Clamp(ageMs, 0, 240), sample = age * .12;
            int i = Math.Min(28, (int)sample);
            double peak = FlickPeak(i) + (FlickPeak(i + 1) - FlickPeak(i)) * (sample - i);
            double tail = Math.Clamp((age - 180) / 60, 0, 1);
            return peak * (1 - tail * tail * (3 - 2 * tail));
        }
        private static double FlickPeak(int frame) => frame switch
        {
            0 => 1.000000000000,
            1 => 1.000000000000,
            2 => 1.000000000000,
            3 => 1.000000000000,
            4 => 1.000000000000,
            5 => 1.000000000000,
            6 => 1.000000000000,
            7 => 1.000000000000,
            8 => 1.000000000000,
            9 => 1.000000000000,
            10 => 1.000000000000,
            11 => 1.000000000000,
            12 => 1.000000000000,
            13 => 1.000000000000,
            14 => 0.998867450980,
            15 => 0.996665098039,
            16 => 1.000000000000,
            17 => 0.996911108035,
            18 => 0.994704313725,
            19 => 0.979665974625,
            20 => 0.974263987697,
            21 => 0.962532719723,
            22 => 0.957290429835,
            23 => 0.952356921184,
            24 => 0.924309690119,
            25 => 0.913379284890,
            26 => 0.888244613610,
            27 => 0.827458775855,
            28 => 0.752503829296,
            29 => 0.692942117647,
            _ => 0
        };
        private static double GlowAlpha(double u)
        {
            double e = Math.Exp(-3), value = (Math.Exp(-3 * u * u) - e) / (1 - e);
            return .78 * value;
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
