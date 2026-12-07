using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Deterministic fixed-pitch equilateral tessellation. No Unity objects or shared native state.</summary>
    internal static class SkynoteSkinGeometry
    {
        internal readonly struct Point
        {
            internal readonly double X, Y, Z;
            internal readonly uint Rgb;
            internal Point(double x, double y, double z, uint rgb) { X = x; Y = y; Z = z; Rgb = rgb; }
        }
        internal sealed class Result
        {
            internal readonly List<Point> Vertices = new();
            internal readonly List<int> Indices = new();
            internal double Side, Height, Left, Right;
            internal int WholeTriangles;
        }
        private readonly struct XY
        {
            internal readonly double X, Y;
            internal XY(double x, double y) { X = x; Y = y; }
        }
        internal static Result Build(double left, double right, double bottom, double top, double z, double referenceHeight = 0)
        {
            double height = top - bottom, width = right - left;
            if (!double.IsFinite(left) || !double.IsFinite(right) || !double.IsFinite(bottom) ||
                !double.IsFinite(top) || !double.IsFinite(height) || !double.IsFinite(width) || !double.IsFinite(z) || height <= 0 || width <= 0)
                throw new ArgumentOutOfRangeException(nameof(right), "Invalid Skynote rectangle");
            var r = new Result { Height = height, Left = left, Right = right };
            double border = height * .055;
            if (width <= border * 3) { Rectangle(r, left, right, bottom, top, z, 0x125A78); return r; }
            Frame(r, left, right, bottom, top, border, z, 0x125A78);
            Frame(r, left + border, right - border, bottom + border, top - border, border * .5, z, 0x8DCCE4);
            double inset = border * 1.5;
            double l = left + inset, h = right - inset, b = bottom + inset, t = top - inset;
            if (h <= l || t <= b) return r;
            // Side depends only on reference Flick height, never the note's horizontal width.
            double pitch = (referenceHeight > 0 ? referenceHeight : height) / 3.0;
            double side = pitch * 2 / Math.Sqrt(3);
            r.Side = side;
            int columns = checked((int)Math.Ceiling(width / side) + 3);
            if (columns > 1000) throw new InvalidOperationException("Skynote tessellation exceeds its bounded geometry budget");
            for (int row = -1; row < 4; row++)
            {
                double y0 = bottom + row * pitch, y1 = y0 + pitch;
                double shift = (row & 1) == 0 ? 0 : side * .5;
                for (int col = -2; col < columns; col++)
                {
                    double x = left + col * side + shift;
                    Facet(r, new[] { new XY(x, y0), new XY(x + side, y0), new XY(x + side * .5, y1) }, l, h, b, t, z - .0002);
                    Facet(r, new[] { new XY(x + side, y0), new XY(x + side * 1.5, y1), new XY(x + side * .5, y1) }, l, h, b, t, z - .0002);
                }
            }
            double cx = (left + right) * .5, cy = (bottom + top) * .5;
            double marker = height * .24;
            double radius = marker * .23;
            for (int i = 0; i < 24; i++)
            {
                double a = i * Math.PI / 12, next = (i + 1) * Math.PI / 12;
                XY innerA = new XY(cx + Math.Cos(a) * radius, cy + Math.Sin(a) * radius);
                XY innerB = new XY(cx + Math.Cos(next) * radius, cy + Math.Sin(next) * radius);
                double outerA = marker * .5 / Math.Max(Math.Abs(Math.Cos(a)), Math.Abs(Math.Sin(a)));
                double outerB = marker * .5 / Math.Max(Math.Abs(Math.Cos(next)), Math.Abs(Math.Sin(next)));
                XY squareA = new XY(cx + Math.Cos(a) * outerA, cy + Math.Sin(a) * outerA);
                XY squareB = new XY(cx + Math.Cos(next) * outerB, cy + Math.Sin(next) * outerB);
                Polygon(r, new[] { innerA, squareA, squareB }, l, h, b, t, z - .001, 0xFFFFFF);
                Polygon(r, new[] { innerA, squareB, innerB }, l, h, b, t, z - .001, 0xFFFFFF);
                Polygon(r, new[] { new XY(cx, cy), innerA, innerB }, l, h, b, t, z - .001, 0x249ABC);
            }
            return r;
        }
        private static void Facet(Result r, XY[] triangle, double left, double right, double bottom, double top, double z)
        {
            var p = new List<XY>(triangle);
            p = Clip(p, 0, left, true); p = Clip(p, 0, right, false);
            p = Clip(p, 1, bottom, true); p = Clip(p, 1, top, false);
            if (p.Count < 3) return;
            double x = 0, y = 0;
            foreach (XY v in triangle) { x += v.X / 3; y += v.Y / 3; }
            double horizontal = Math.Abs(x - (r.Left + r.Right) * .5) / Math.Max((r.Right - r.Left) * .5, 1e-9);
            double vertical = Math.Abs(y - (bottom + top) * .5) / Math.Max((top - bottom) * .5, 1e-9);
            double light = Math.Clamp(Math.Max(horizontal, vertical) * .85 + (triangle[0].Y < triangle[2].Y ? 0 : .12), 0, 1);
            uint rgb = Mix(0x359FBF, 0x83C6DE, light);
            double mx = (r.Left + r.Right) * .5, my = (bottom + top) * .5, half = r.Height * .12;
            if (p.TrueForAll(v => v.X <= mx - half) || p.TrueForAll(v => v.X >= mx + half) ||
                p.TrueForAll(v => v.Y <= my - half) || p.TrueForAll(v => v.Y >= my + half))
                EmitFacet(r, p, z, rgb);
            else
            {
                // Disjoint rectangles subtract the fixed-size click marker. No alpha stacking.
                EmitFacet(r, Clip(p, 0, mx - half, false), z, rgb);
                EmitFacet(r, Clip(p, 0, mx + half, true), z, rgb);
                var middle = Clip(Clip(p, 0, mx - half, true), 0, mx + half, false);
                EmitFacet(r, Clip(middle, 1, my - half, false), z, rgb);
                EmitFacet(r, Clip(middle, 1, my + half, true), z, rgb);
            }
            if (r.Vertices.Count > 48000) throw new InvalidOperationException("Skynote mesh vertex budget exceeded");
        }
        private static void EmitFacet(Result r, List<XY> p, double z, uint rgb)
        {
            if (p.Count < 3) return;
            int first = r.Vertices.Count;
            foreach (XY v in p) r.Vertices.Add(new Point(v.X, v.Y, z, rgb));
            for (int i = 1; i + 1 < p.Count; i++)
            {
                r.Indices.AddRange(new[] { first, first + i, first + i + 1 });
                double Length(XY a, XY b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
                if (Math.Abs(Length(p[0], p[i]) - r.Side) < 1e-10 &&
                    Math.Abs(Length(p[0], p[i + 1]) - r.Side) < 1e-10 &&
                    Math.Abs(Length(p[i], p[i + 1]) - r.Side) < 1e-10) r.WholeTriangles++;
            }
        }
        private static List<XY> Clip(List<XY> input, int axis, double edge, bool minimum)
        {
            var output = new List<XY>(8);
            if (input.Count == 0) return output;
            XY prev = input[input.Count - 1];
            double previous = axis == 0 ? prev.X : prev.Y;
            bool prevIn = minimum ? previous >= edge : previous <= edge;
            foreach (XY cur in input)
            {
                double current = axis == 0 ? cur.X : cur.Y;
                bool inside = minimum ? current >= edge : current <= edge;
                if (inside != prevIn)
                {
                    double f = (edge - previous) / (current - previous);
                    output.Add(new XY(prev.X + (cur.X - prev.X) * f, prev.Y + (cur.Y - prev.Y) * f));
                }
                if (inside) output.Add(cur);
                prev = cur; previous = current; prevIn = inside;
            }
            return output;
        }
        private static void Polygon(Result r, XY[] triangle, double left, double right, double bottom, double top, double z, uint rgb)
        {
            var p = Clip(new List<XY>(triangle), 0, left, true);
            p = Clip(p, 0, right, false); p = Clip(p, 1, bottom, true); p = Clip(p, 1, top, false);
            for (int i = 1; i + 1 < p.Count; i++) Triangle(r, p[0], p[i], p[i + 1], z, rgb);
        }
        private static void Rectangle(Result r, double left, double right, double bottom, double top, double z, uint rgb)
        {
            Triangle(r, new XY(left, bottom), new XY(right, bottom), new XY(right, top), z, rgb);
            Triangle(r, new XY(left, bottom), new XY(right, top), new XY(left, top), z, rgb);
        }
        private static void Frame(Result r, double left, double right, double bottom, double top, double thickness, double z, uint rgb)
        {
            Rectangle(r, left, right, bottom, bottom + thickness, z, rgb);
            Rectangle(r, left, right, top - thickness, top, z, rgb);
            Rectangle(r, left, left + thickness, bottom + thickness, top - thickness, z, rgb);
            Rectangle(r, right - thickness, right, bottom + thickness, top - thickness, z, rgb);
        }
        private static void Triangle(Result r, XY a, XY b, XY c, double z, uint rgb)
        {
            int i = r.Vertices.Count;
            r.Vertices.Add(new Point(a.X, a.Y, z, rgb)); r.Vertices.Add(new Point(b.X, b.Y, z, rgb)); r.Vertices.Add(new Point(c.X, c.Y, z, rgb));
            r.Indices.AddRange(new[] { i, i + 1, i + 2 });
        }
        private static uint Mix(uint a, uint b, double f)
        {
            uint result = 0;
            for (int shift = 0; shift <= 16; shift += 8)
                result |= (uint)Math.Round(((a >> shift) & 255) * (1 - f) + ((b >> shift) & 255) * f) << shift;
            return result;
        }
    }
}
