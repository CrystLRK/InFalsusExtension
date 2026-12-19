#if BEPINEX
extern alias GameData;
using PackRow = GameData::IfceRef0013.IfceRef0260;
#else
using PackRow = IfceRef0012.IfceRef0260;
#endif
using System;
using System.Runtime.InteropServices;
#if BEPINEX
using ifapp.Game.Scenes;
#else
using Il2Cppifapp.Game.Scenes;
#endif
using InFalsusChartExt.CustomSong.Lifecycle;

namespace InFalsusChartExt
{
    internal static class PackScrollCapacityNativePatch
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void InitializeDelegate(IntPtr instance, IntPtr rows, int initialIndex, IntPtr method);
        private static NativeDetourHook<InitializeDelegate> _hook;
        private static InitializeDelegate _original, _replacement;
        private static int _errors;

        internal static void Install()
        {
            if (_hook != null || !BuildProfile.Supports(NativeCapability.CustomSong)) return;
            if (NativeAbiProfileStore.Selected == null ||
                !NativeAbiProfileStore.Selected.PatchTargets.ContainsKey("packScrollInitialize")) return;
            try
            {
                IntPtr target = NativePatchTargetResolver.ResolveNative("packScrollInitialize");
                if (target == IntPtr.Zero)
                    throw new InvalidOperationException(NativePatchTargetResolver.DescribeNativeFailure("packScrollInitialize"));
                _replacement = Detour;
                _hook = new NativeDetourHook<InitializeDelegate> { Target = target, DetourDelegate = _replacement };
                _hook.Attach();
                if (!_hook.IsHooked) throw new InvalidOperationException("曲包容量原生入口安装失败");
                _original = _hook.Trampoline;
                ChartExtMod.Log.Msg("[ChartExt] Pack capacity entry installed target=0x" + target.ToInt64().ToString("X"));
            }
            catch (Exception error) { Error(error); Uninstall(); }
        }

        private static void Detour(IntPtr instance, IntPtr rows, int initialIndex, IntPtr method)
        {
            try
            {
                if (CustomSongRuntime.IsInstalled && instance != IntPtr.Zero && rows != IntPtr.Zero)
                {
                    var list = new Il2CppSystem.Collections.Generic.List<PackRow>(rows);
                    ModPackCardCapacity.Prepare(new PackSelectScrollContainer(instance), list.Count);
                }
            }
            catch (Exception error) { Error(error); }
            _original(instance, rows, initialIndex, method);
        }

        internal static void Uninstall()
        {
            try { _hook?.Detach(); }
            catch (Exception error) { Error(error); }
            finally { _hook = null; _original = null; _replacement = null; ModPackCardCapacity.Shutdown(); }
        }

        private static void Error(Exception error)
        {
            if (_errors++ < 6) ChartExtMod.Log.Warning("[ChartExt] Pack capacity failed: " + error.Message);
        }
    }
}
