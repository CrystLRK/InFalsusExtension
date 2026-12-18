using System;
using System.IO;
using System.Reflection;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Bindings;

namespace InFalsusChartExt
{
    /// <summary>Loads a named shader using the verified Unity 6000.3 span calls.</summary>
    internal static class EmbeddedShaderBundle
    {
        internal static unsafe Shader Load(string resourceName, string assetName, string shaderName,
            out AssetBundle bundle)
        {
            bundle = null;
            if (IL2CPP.il2cpp_resolve_icall("UnityEngine.AssetBundle::LoadFromMemory_Internal_Injected") == IntPtr.Zero ||
                IL2CPP.il2cpp_resolve_icall("UnityEngine.AssetBundle::LoadAsset_Internal_Injected") == IntPtr.Zero)
                throw new MissingMethodException("Unity AssetBundle span API is unavailable");

            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName);
            if (stream == null || stream.Length <= 0 || stream.Length > 16 * 1024 * 1024)
                throw new InvalidDataException("Invalid embedded shader bundle: " + resourceName);
            var bytes = new byte[(int)stream.Length];
            for (int offset = 0; offset < bytes.Length;)
            {
                int count = stream.Read(bytes, offset, bytes.Length - offset);
                if (count == 0) throw new EndOfStreamException(resourceName);
                offset += count;
            }

            fixed (byte* data = bytes)
            {
                var span = Describe(data, bytes.Length);
                IntPtr handle = AssetBundle.LoadFromMemory_Internal_Injected(ref span, 0);
                if (handle == IntPtr.Zero) throw new InvalidDataException("Could not load " + resourceName);
#if LAYER_CANVAS
                bundle = UnityEngine.Object.MarshalledUnityObject.Unmarshal<AssetBundle>(handle);
#else
                bundle = Unmarshal.UnmarshalUnityObject<AssetBundle>(handle);
#endif
            }
            if (bundle == null) throw new InvalidDataException("Bundle is unavailable: " + resourceName);

            var type = Il2CppSystem.Type.GetTypeFromHandle(RuntimeReflectionHelper.GetRuntimeTypeHandle<Shader>());
            IntPtr native = UnityEngine.Object.MarshalledUnityObject.MarshalNotNull<AssetBundle>(bundle);
            if (native == IntPtr.Zero || type == null) throw new InvalidDataException("Shader loader is unavailable");
            fixed (char* name = assetName)
            {
                var span = Describe(name, assetName.Length);
                IntPtr handle = AssetBundle.LoadAsset_Internal_Injected(native, ref span, type);
                if (handle == IntPtr.Zero) throw new InvalidDataException("Missing asset: " + assetName);
#if LAYER_CANVAS
                Shader shader = UnityEngine.Object.MarshalledUnityObject.Unmarshal<UnityEngine.Object>(handle)?.TryCast<Shader>();
#else
                Shader shader = Unmarshal.UnmarshalUnityObject<UnityEngine.Object>(handle)?.TryCast<Shader>();
#endif
                if (shader == null || shader.name != shaderName || !shader.isSupported)
                    throw new InvalidDataException("Unsupported shader: " + shaderName);
                return shader;
            }
        }

        private static unsafe ManagedSpanWrapper Describe(void* start, int count)
        {
            var span = new ManagedSpanWrapper(start, count);
            if (span.begin != (IntPtr)start || span.length != count)
                throw new InvalidDataException("Invalid Unity span descriptor");
            return span;
        }
    }
}
