#if LAYER_CANVAS
using System;
using System.Collections.Generic;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using Il2CppLowiro.LayerCanvas;
#else
using Lowiro.LayerCanvas;
#endif
using UnityEngine;

namespace InFalsusChartExt
{
    internal static partial class SongTitleFontFallback
    {
        private static readonly Dictionary<int, FontFamilySet> LayerFamilies = new();
        private static readonly Dictionary<int, HashSet<uint>> LayerCoverage = new();

        internal static FontFamilySet ForLayer(TextNode node, string value)
        {
            if (!Enabled() || node == null || string.IsNullOrEmpty(value)) return null;
            try
            {
                var family = node.Font;
                if (family == null || node.parentCanvas == null) return null;
                var source = family.Get(node.DefaultWeight, node.parentCanvas.GetLocalization());
                if (source == null) return null;
                int id = source.GetInstanceID();
                if (!LayerCoverage.TryGetValue(id, out var covered))
                {
                    if (LayerCoverage.Count >= SourceLimit) { LimitReached(); return null; }
                    var bytes = source.SourceFontByteBacking;
                    if (bytes == null || source.FaceIndex < 0) return null;
                    covered = SongTitleFontCoverage.Read((byte[])bytes, (uint)source.FaceIndex);
                    LayerCoverage.Add(id, covered);
                }
                if (covered == null || CoversTitle(value, covered)) return null;
                int face = ChooseFace(value);
                if (face < 0) return null;
                if (LayerFamilies.TryGetValue(face, out var existing)) return existing;
                var raw = _fallbackBytes;
                var coverage = _fallbackCoverage;
                if (face > 0)
                {
                    var local = LocalFaces[face - 1];
                    raw = local.Shared ??= new Il2CppStructArray<byte>(local.Bytes);
                    coverage = local.Coverage;
                    local.Bytes = null;
                }
                var result = BuildLayerFamily(raw, coverage);
                LayerFamilies.Add(face, result);
                return result;
            }
            catch (Exception e) { Report(e); return null; }
        }

        private static FontFamilySet BuildLayerFamily(Il2CppStructArray<byte> raw, HashSet<uint> coverage)
        {
            byte[] bytes = (byte[])raw;
            int U16(int p) => BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(p));
            int Metric(int p) => BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(p));
            int Table(uint tag, uint minimum)
            {
                for (int i = 0; i < U16(4); ++i)
                {
                    var entry = bytes.AsSpan(12 + i * 16, 16);
                    if (BinaryPrimitives.ReadUInt32BigEndian(entry) != tag) continue;
                    uint start = BinaryPrimitives.ReadUInt32BigEndian(entry.Slice(8));
                    uint size = BinaryPrimitives.ReadUInt32BigEndian(entry.Slice(12));
                    if (size < minimum || (long)start + size > bytes.Length) break;
                    return checked((int)start);
                }
                throw new InvalidDataException("Missing font metrics");
            }
            int head = Table(0x68656164, 20), hhea = Table(0x68686561, 10), maxp = Table(0x6D617870, 6);
            int units = U16(head + 18), count = U16(maxp + 4);
            if (units < 16 || units > 16384 || count == 0) throw new InvalidDataException("Bad face metrics");
            var points = new uint[coverage.Count];
            coverage.CopyTo(points);
            Array.Sort(points);
            var pointer = IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<LayerFontRuntimeData>.NativeClassPtr);
            if (pointer == IntPtr.Zero) throw new InvalidDataException("Layer font allocation failed");
            var data = new LayerFontRuntimeData(pointer)
            {
                glyphCount = count,
                metrics = new LayerFontMetrics { unitsPerEm = units, ascender = Metric(hhea + 4),
                    descender = Metric(hhea + 6), lineGap = Metric(hhea + 8) },
                coverage = new LayerFontCoverageMetadata { fullFace = true, missingGlyphId = 0,
                    replacementGlyphId = 0, unicodeScalars = new Il2CppStructArray<uint>(points) }
            };
            var font = ScriptableObject.CreateInstance<LayerFontAsset>();
            FontFamilySet family = null;
            try
            {
                font.sourceSha256 = Convert.ToHexString(SHA256.HashData(bytes));
                font.sourceIdentity = "IFCE." + font.sourceSha256;
                font.faceIndex = 0;
                font.formatVersion = LayerFontAsset.CurrentFormatVersion;
                font.geometryVersion = LayerFontAsset.CurrentGeometryVersion;
                font.transientSourceFontBytes = raw;
                font.runtimeData = data;
                family = ScriptableObject.CreateInstance<FontFamilySet>();
                family.normal = family.bold = family.italic = family.light = family.medium = family.semibold = font;
                return family;
            }
            catch
            {
                if (family != null) UnityEngine.Object.Destroy(family);
                UnityEngine.Object.Destroy(font);
                throw;
            }
        }

        internal static void ReleaseLayerFamilies()
        {
            foreach (var family in LayerFamilies.Values)
            {
                if (family == null) continue;
                if (family.normal != null) UnityEngine.Object.Destroy(family.normal);
                UnityEngine.Object.Destroy(family);
            }
            LayerFamilies.Clear();
            LayerCoverage.Clear();
        }
    }
}
#endif
