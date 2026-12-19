using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace InFalsusChartExt.CustomSong.Assets
{
    /// <summary>
    /// Resolves mod-owned jacket markers without changing the shared generic
    /// Addressables method context used by unrelated resource loads.
    /// </summary>
    internal static class JacketAddressablesNativeHook
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct NativeAsyncOperationHandle
        {
            internal IntPtr InternalOperation;
            internal int Version;
            internal int Padding;
            internal IntPtr LocationName;
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate IntPtr LoadAssetAsyncFn(
            IntPtr result,
            IntPtr instance,
            IntPtr key,
            IntPtr methodInfo);

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate IntPtr AcquireFn(
            IntPtr result,
            ref NativeAsyncOperationHandle source,
            IntPtr methodInfo);

        private static readonly object Gate = new object();
        private static readonly Dictionary<IntPtr, Replacement>
            Replacements =
            new Dictionary<IntPtr, Replacement>();
        private static readonly LoadAssetAsyncFn DetourDelegate =
            LoadAssetDetour;

        private static NativeDetourHook<LoadAssetAsyncFn> _hook;
        private static LoadAssetAsyncFn _trampoline;
        private static IntPtr _acquireMethodInfo;
        private static AcquireFn _acquire;
        private static bool _installed;

#if LAYER_CANVAS
        private static IntPtr _textureMethod;
        private static readonly Dictionary<IntPtr, Replacement> Textures = new();
        private static readonly Queue<TextureLease> Retired = new();

        internal sealed class TextureLease
        {
            private readonly Il2CppSystem.Object _key;
            private readonly AsyncOperationHandle<Texture2D> _handle;
            private readonly AsyncOperationHandle<Texture2D> _observer;
            private readonly Texture2D _texture;
            private bool _warned;
            internal readonly AssetReferenceT<Texture2D> Reference;
            private bool _retired;

            internal TextureLease(Texture2D texture)
            {
                Reference = new AssetReferenceT<Texture2D>(Guid.NewGuid().ToString("N"));
                _key = Reference.RuntimeKey;
                if (!Reference.RuntimeKeyIsValid() || _key == null || Reference.RuntimeKey?.Pointer != _key.Pointer)
                    throw new InvalidOperationException("Unstable jacket texture key");
                _texture = texture;
                _handle = (AsyncOperationHandle<Texture2D>)CreateCompletedHandle(texture, out var handle);
                try
                {
                    // Release clears its own handle. Preserve the original version without Acquire.
                    var copy = IL2CPP.il2cpp_value_box(Il2CppClassPointerStore<AsyncOperationHandle<Texture2D>>.NativeClassPtr,
                        IL2CPP.il2cpp_object_unbox(_handle.Pointer));
                    if (copy == IntPtr.Zero) throw new InvalidOperationException("Cannot track loading art lifetime");
                    _observer = new AsyncOperationHandle<Texture2D>(copy);
                    if (!_observer.IsValid()) throw new InvalidOperationException("Invalid loading art handle");
                    lock (Gate) Textures.Add(_key.Pointer, new Replacement(handle, this));
                }
                catch
                {
                    lock (Gate) Textures.Remove(_key.Pointer);
                    _handle.Release();
                    throw;
                }
            }

            internal void Retire()
            {
                lock (Gate)
                {
                    if (_retired) return;
                    _retired = true;
                    Textures.Remove(_key.Pointer);
                }
                Retired.Enqueue(this);
                try { _handle.Release(); }
                catch (Exception e) { ChartExtMod.Log.Warning("[Jacket] Release: " + e.Message); }
            }

            internal bool TryCollect()
            {
                try
                {
                    if (_observer.IsValid()) return false;
                    if (_texture != null) UnityEngine.Object.Destroy(_texture);
                    return true;
                }
                catch (Exception e)
                {
                    if (!_warned) ChartExtMod.Log.Warning("[Jacket] Retained loading art: " + e.Message);
                    _warned = true;
                    return false;
                }
            }
        }

        internal static TextureLease TryTexture(Texture2D texture)
        {
            if (_textureMethod == IntPtr.Zero) return null;
            try { return new TextureLease(texture); }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Jacket] Using default loading art: " + error.Message);
                return null;
            }
        }

        internal static void CollectReleased(bool shutdown = false)
        {
            int count = shutdown ? Retired.Count : Math.Min(4, Retired.Count);
            while (count-- > 0)
            {
                var lease = Retired.Dequeue();
                if (!lease.TryCollect()) Retired.Enqueue(lease);
            }
        }
#endif
        internal static bool Installed => _installed;

        internal static bool Install()
        {
            lock (Gate)
            {
                if (_installed)
                    return true;
                try
                {
                    IntPtr loadTarget =
                        NativePatchTargetResolver.ResolveNative(
                            "addressablesMaterialByKey");
                    IntPtr acquireTarget =
                        NativePatchTargetResolver.ResolveNative(
                            "addressablesHandleAcquire");
                    IntPtr acquireMethod =
                        NativePatchTargetResolver.ResolveNativeMethod(
                            "addressablesHandleAcquire");
                    if (loadTarget == IntPtr.Zero ||
                        acquireTarget == IntPtr.Zero ||
                        acquireMethod == IntPtr.Zero)
                    {
                        throw new MissingMethodException(
                            "Addressables marker or handle-acquire " +
                            "native target is unavailable.");
                    }

#if LAYER_CANVAS
                    try { _textureMethod = NativePatchTargetResolver.TextureLoadMethod(loadTarget); }
                    catch (Exception e) { ChartExtMod.Log.Warning("[Jacket] Texture method: " + e.Message); }
                    if (_textureMethod == IntPtr.Zero)
                        ChartExtMod.Log.Warning("[Jacket] Texture loading method unavailable, using default art.");
#endif
                    _acquireMethodInfo = acquireMethod;
                    _acquire = Marshal.GetDelegateForFunctionPointer<
                        AcquireFn>(acquireTarget);
                    _hook = new NativeDetourHook<LoadAssetAsyncFn>();
                    _hook.Target = loadTarget;
                    _hook.DetourDelegate = DetourDelegate;
                    _hook.Attach();
                    if (!_hook.IsHooked)
                        throw new InvalidOperationException(
                            "Jacket Addressables native hook failed.");
                    _trampoline = _hook.Trampoline;
                    _installed = true;
                    ChartExtMod.Log.Msg(
                        "[CustomSong] jacket native marker hook " +
                        $"installed: load=0x{loadTarget.ToInt64():X}, " +
                        $"acquire=0x{acquireTarget.ToInt64():X}");
                    return true;
                }
                catch (Exception exception)
                {
                    try { _hook?.Detach(); }
                    catch { }
                    _hook = null;
                    _trampoline = null;
                    _acquire = null;
                    _acquireMethodInfo = IntPtr.Zero;
                    _installed = false;
                    ChartExtMod.Log.Error(
                        "[CustomSong] jacket native marker hook " +
                        "unavailable: " + exception.Message);
                    return false;
                }
            }
        }

        internal static object Register(
            AssetReferenceT<Material> marker,
            Material material,
            out NativeAsyncOperationHandle handle)
        {
            if (marker is null || marker.Pointer == IntPtr.Zero)
                throw new ArgumentNullException(nameof(marker));
            object root = CreateCompletedHandle(
                material, out handle);
            lock (Gate)
            {
                Replacements[marker.Pointer] =
                    new Replacement(handle, root);
            }
            return root;
        }

        internal static void Unregister(
            AssetReferenceT<Material> marker)
        {
            if (marker is null ||
                marker.Pointer == IntPtr.Zero)
            {
                return;
            }
            lock (Gate)
                Replacements.Remove(marker.Pointer);
        }

        internal static void Dispose()
        {
            lock (Gate)
            {
                Replacements.Clear();
#if LAYER_CANVAS
                _textureMethod = IntPtr.Zero;
                CollectReleased(shutdown: true);
#endif
                try { _hook?.Detach(); }
                catch { }
                _hook = null;
                _trampoline = null;
                _acquire = null;
                _acquireMethodInfo = IntPtr.Zero;
                _installed = false;
            }
        }

        private static IntPtr LoadAssetDetour(
            IntPtr result,
            IntPtr instance,
            IntPtr key,
            IntPtr methodInfo)
        {
            try
            {
#if LAYER_CANVAS
                if (key != IntPtr.Zero && methodInfo != IntPtr.Zero && methodInfo == _textureMethod)
                {
                    lock (Gate)
                    {
                        if (Textures.TryGetValue(key, out var texture))
                        {
                            var operation = texture.Handle;
                            return _acquire(result, ref operation, _acquireMethodInfo);
                        }
                    }
                }
#endif
                Replacement replacement;
                lock (Gate)
                {
                    if (key == IntPtr.Zero ||
                        !Replacements.TryGetValue(
                            key, out replacement))
                    {
                        replacement = default;
                    }
                }
                if (replacement.Handle.InternalOperation !=
                    IntPtr.Zero)
                {
                    NativeAsyncOperationHandle source =
                        replacement.Handle;
                    return _acquire(
                        result, ref source, _acquireMethodInfo);
                }
            }
            catch (Exception exception)
            {
                try
                {
                    ChartExtMod.Log.Error(
                        "[CustomSong] jacket marker acquire " +
                        "failed: " + exception.Message);
                }
                catch { }
            }

            return _trampoline(
                result, instance, key, methodInfo);
        }

        private static object CreateCompletedHandle(
            UnityEngine.Object material,
            out NativeAsyncOperationHandle handle)
        {
            if (material is null ||
                material.Pointer == IntPtr.Zero)
            {
                throw new ArgumentNullException(nameof(material));
            }
            object manager = Addressables.ResourceManager ??
                throw new InvalidOperationException(
                    "Addressables.ResourceManager is unavailable.");
            MethodInfo factory = manager.GetType()
                .GetMethods(
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic)
                .FirstOrDefault(method =>
                    method.Name == "CreateCompletedOperation" &&
                    method.IsGenericMethodDefinition &&
                    method.GetParameters().Length == 2);
            if (factory is null)
            {
                throw new MissingMethodException(
                    manager.GetType().FullName,
                    "CreateCompletedOperation<T>(T,string)");
            }

            object boxed = factory
                .MakeGenericMethod(material is Texture2D ? typeof(Texture2D) : typeof(Material))
                .Invoke(
                    manager,
                    new object[] { material, null });
            if (boxed is not Il2CppObjectBase native ||
                native.Pointer == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "CreateCompletedOperation<Material> did not " +
                    "return a native boxed handle.");
            }
            IntPtr value = IL2CPP.il2cpp_object_unbox(
                native.Pointer);
            if (value == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "The completed Material handle could not be " +
                    "unboxed.");
            }

            handle = new NativeAsyncOperationHandle
            {
                InternalOperation = Marshal.ReadIntPtr(
                    value + NativeLayoutCatalog.Runtime
                        .OperationInternalHandle),
                Version = Marshal.ReadInt32(
                    value + NativeLayoutCatalog.Runtime
                        .OperationVersion),
                Padding = Marshal.ReadInt32(
                    value + NativeLayoutCatalog.Runtime
                        .OperationPadding),
                LocationName = Marshal.ReadIntPtr(
                    value + NativeLayoutCatalog.Runtime
                        .OperationLocationName),
            };
            if (handle.InternalOperation == IntPtr.Zero)
            {
                throw new InvalidOperationException(
                    "The completed Material handle has no internal " +
                    "operation.");
            }
            return boxed;
        }

        private readonly struct Replacement
        {
            internal Replacement(
                NativeAsyncOperationHandle handle,
                object root)
            {
                Handle = handle;
                Root = root;
            }

            internal NativeAsyncOperationHandle Handle { get; }
            internal object Root { get; }
        }
    }
}
