using System;
using System.IO;
using UnityEngine;
using UnityEngine.Bindings;

namespace InFalsusChartExt
{
    /// <summary>Chart-owned image decoding with the original Unity marshalling chain.</summary>
    internal static class ScreenImageDecode
    {
        internal static unsafe bool LoadImage(Texture2D texture, byte[] bytes, bool markNonReadable)
        {
            if (texture == null) throw new ArgumentNullException(nameof(texture));
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length == 0) throw new ArgumentException("图片数据为空", nameof(bytes));

            IntPtr nativeTexture = UnityEngine.Object.MarshalledUnityObject.MarshalNotNull<Texture2D>(texture);
            if (nativeTexture == IntPtr.Zero) throw new InvalidDataException("图片原生纹理指针为空");

            // Keep only the managed encoding pinned for the synchronous Unity call.
            // The generated ReadOnlySpan overload requires a missing IL2CPP member.
            fixed (byte* begin = bytes)
            {
                var wrapper = new ManagedSpanWrapper(begin, bytes.Length);
                if (wrapper.begin != (IntPtr)begin || wrapper.length != bytes.Length)
                    throw new InvalidDataException("图片字节描述与固定数据不一致");
                return ImageConversion.LoadImage_Injected(nativeTexture, ref wrapper, markNonReadable);
            }
        }
    }
}
