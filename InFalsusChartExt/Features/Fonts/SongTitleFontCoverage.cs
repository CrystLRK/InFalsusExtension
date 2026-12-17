using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    internal static unsafe class SongTitleFontCoverage
    {
        private const uint InvalidCodePoint = uint.MaxValue;
        private const int ReadOnlyMemory = 1;

        // Unity loads this native shaper from its player data directory. Bind the same
        // DLL explicitly so the managed plugin directory does not affect resolution.
        internal static HashSet<uint> Read(byte[] data, uint index = 0)
        {
            if (data == null || data.Length == 0) return null;
            string libraryPath = Path.Combine(Application.dataPath, "Plugins", "x86_64", "libHarfBuzzSharp.dll");
            IntPtr library = NativeLibrary.Load(libraryPath);
            try
            {
                var createBlob = (delegate* unmanaged[Cdecl]<byte*, uint, int, IntPtr, IntPtr, IntPtr>)
                    NativeLibrary.GetExport(library, "hb_blob_create");
                var destroyBlob = (delegate* unmanaged[Cdecl]<IntPtr, void>)NativeLibrary.GetExport(library, "hb_blob_destroy");
                var createFace = (delegate* unmanaged[Cdecl]<IntPtr, uint, IntPtr>)NativeLibrary.GetExport(library, "hb_face_create");
                var destroyFace = (delegate* unmanaged[Cdecl]<IntPtr, void>)NativeLibrary.GetExport(library, "hb_face_destroy");
                var glyphCount = (delegate* unmanaged[Cdecl]<IntPtr, uint>)NativeLibrary.GetExport(library, "hb_face_get_glyph_count");
                var collectCodes = (delegate* unmanaged[Cdecl]<IntPtr, IntPtr, void>)NativeLibrary.GetExport(library, "hb_face_collect_unicodes");
                var createSet = (delegate* unmanaged[Cdecl]<IntPtr>)NativeLibrary.GetExport(library, "hb_set_create");
                var destroySet = (delegate* unmanaged[Cdecl]<IntPtr, void>)NativeLibrary.GetExport(library, "hb_set_destroy");
                var nextCode = (delegate* unmanaged[Cdecl]<IntPtr, uint*, int>)NativeLibrary.GetExport(library, "hb_set_next");
                fixed (byte* bytes = data)
                {
                    IntPtr blob = IntPtr.Zero;
                    IntPtr face = IntPtr.Zero;
                    IntPtr codes = IntPtr.Zero;
                    try
                    {
                        blob = createBlob(bytes, (uint)data.Length, ReadOnlyMemory, IntPtr.Zero, IntPtr.Zero);
                        face = createFace(blob, index);
                        if (glyphCount(face) == 0) return null;

                        codes = createSet();
                        collectCodes(face, codes);
                        var result = new HashSet<uint>();
                        uint code = InvalidCodePoint;
                        while (nextCode(codes, &code) != 0)
                            result.Add(code);
                        return result.Count == 0 ? null : result;
                    }
                    finally
                    {
                        if (codes != IntPtr.Zero) destroySet(codes);
                        if (face != IntPtr.Zero) destroyFace(face);
                        if (blob != IntPtr.Zero) destroyBlob(blob);
                    }
                }
            }
            finally
            {
                NativeLibrary.Free(library);
            }
        }
    }
}
