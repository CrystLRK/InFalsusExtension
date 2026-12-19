using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// Private routing boundary for the one replay owned by this mod.
    /// Native start, result processing and scene-unload coroutines remain intact.
    /// </summary>
    internal static class StoryReplayNativeRoutePatch
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void PlayDelegate(IntPtr scene, IntPtr methodInfo);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte AssistDelegate(IntPtr state, IntPtr methodInfo);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte KeyDelegate(
            IntPtr scene, int key, double time, IntPtr modifiers, IntPtr methodInfo);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SwitchDelegate(
            IntPtr core, int flags, IntPtr before, IntPtr loaded,
            IntPtr ready, IntPtr wait, IntPtr methodInfo);

        private sealed class ReturnMethods
        {
            internal StoryReplayReturnSource Kind;
            internal IntPtr Original;
            internal IntPtr SongSelect;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);

        private static NativeDetourHook<AssistDelegate> _assistHook;
        private static NativeDetourHook<KeyDelegate> _keyHook;
        private static AssistDelegate _assistOriginal;
        private static KeyDelegate _keyOriginal;
        private static AssistDelegate _assistReplacement;
        private static KeyDelegate _keyReplacement;
        private static NativeDetourHook<PlayDelegate> _playHook;
        private static NativeDetourHook<PlayDelegate> _resultsLeaveHook;
        private static NativeDetourHook<SwitchDelegate> _switchHook;
        private static PlayDelegate _playOriginal;
        private static PlayDelegate _resultsLeaveOriginal;
        private static SwitchDelegate _switchOriginal;
        private static PlayDelegate _playReplacement;
        private static PlayDelegate _resultsLeaveReplacement;
        private static SwitchDelegate _switchReplacement;
        private static ReturnMethods[] _returns = Array.Empty<ReturnMethods>();
        private static Il2CppSystem.Action<SongSelectScene> _selectLoaded;
        private static int _errors;
        internal static bool IsReady { get; private set; }

        internal static void Install()
        {
            if (IsReady || !BuildProfile.Supports(NativeCapability.SceneControl))
                return;
            try
            {
                var profile = NativeAbiProfileStore.Selected;
                if (profile is null ||
                    !profile.Root.TryGetProperty("storyReplayRoutes", out var config))
                    return;
                IntPtr play = NativePatchTargetResolver.ResolveNative(
                    "storyReplayChallengePlay");
                if (play == IntPtr.Zero)
                    throw new MissingMethodException(
                        NativePatchTargetResolver.DescribeNativeFailure(
                            "storyReplayChallengePlay"));

                IntPtr assist = ResolveRequired("storyReplayAssistRead");
                IntPtr keyboard = ResolveRequired("storyReplayChallengeKey");
                IntPtr resultsLeave = ResolveRequired("storyReplayResultsLeave");

                // Generic expansion is deliberately local to this feature.
                // The shared resolver's Material-only behavior is unchanged.
                long rva = Convert.ToInt64(
                    config.GetProperty("rva").GetString(), 16);
                IntPtr module = GetModuleHandle("GameAssembly.dll");
                if (module == IntPtr.Zero)
                    throw new InvalidOperationException("GameAssembly is not loaded");
                IntPtr entry = new IntPtr(module.ToInt64() + rva);
                string[] bytes = config.GetProperty("prologue").GetString()
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (bytes.Length < 16)
                    throw new InvalidOperationException("scene return prologue is missing");
                for (int i = 0; i < bytes.Length; i++)
                    if (Marshal.ReadByte(entry, i) != Convert.ToByte(bytes[i], 16))
                        throw new InvalidOperationException("scene return prologue mismatch");

                IntPtr owner = Il2CppClassPointerStore<CoreScene>.NativeClassPtr;
                if (owner == IntPtr.Zero)
                    throw new MissingMethodException("CoreScene class is unavailable");
                IL2CPP.il2cpp_runtime_class_init(owner);
                IntPtr iterator = IntPtr.Zero;
                IntPtr definition = IntPtr.Zero;
                while (true)
                {
                    IntPtr method = IL2CPP.il2cpp_class_get_methods(owner, ref iterator);
                    if (method == IntPtr.Zero)
                        break;
                    if (Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name(method)) != "IfceLookup0154" ||
                        IL2CPP.il2cpp_method_get_param_count(method) != 5)
                        continue;
                    if (definition != IntPtr.Zero)
                        throw new AmbiguousMatchException("CoreScene.IfceLookup0154 is ambiguous");
                    definition = method;
                }
                if (definition == IntPtr.Zero)
                    throw new MissingMethodException("CoreScene.IfceLookup0154 is unavailable");
                _returns = new[]
                {
                    ResolveReturn<StorySongTransitionScene>(
                        StoryReplayReturnSource.Challenge, definition, owner, entry),
                    ResolveReturn<GameScene>(
                        StoryReplayReturnSource.Game, definition, owner, entry),
                    ResolveReturn<ResultsScene>(
                        StoryReplayReturnSource.Results, definition, owner, entry),
                };
                _selectLoaded = DelegateSupport.ConvertDelegate<
                    Il2CppSystem.Action<SongSelectScene>>(
                    new Action<SongSelectScene>(OnSongSelectLoaded));
                _switchReplacement = Switch;
                _switchHook = new NativeDetourHook<SwitchDelegate>
                {
                    Target = entry,
                    DetourDelegate = _switchReplacement,
                };
                _switchHook.Attach();
                if (!_switchHook.IsHooked)
                    throw new InvalidOperationException("scene return route was not installed");
                _switchOriginal = _switchHook.Trampoline;
                _playReplacement = Play;
                _playHook = new NativeDetourHook<PlayDelegate>
                {
                    Target = play,
                    DetourDelegate = _playReplacement,
                };
                _playHook.Attach();
                if (!_playHook.IsHooked)
                    throw new InvalidOperationException("challenge start route was not installed");
                _playOriginal = _playHook.Trampoline;
                _keyReplacement = Key;
                _keyHook = new NativeDetourHook<KeyDelegate>
                {
                    Target = keyboard,
                    DetourDelegate = _keyReplacement,
                };
                _keyHook.Attach();
                if (!_keyHook.IsHooked)
                    throw new InvalidOperationException("challenge keyboard route was not installed");
                _keyOriginal = _keyHook.Trampoline;
                _assistReplacement = ReadAssist;
                _assistHook = new NativeDetourHook<AssistDelegate>
                {
                    Target = assist,
                    DetourDelegate = _assistReplacement,
                };
                _assistHook.Attach();
                if (!_assistHook.IsHooked)
                    throw new InvalidOperationException("per-play assist route was not installed");
                _assistOriginal = _assistHook.Trampoline;
                _resultsLeaveReplacement = ResultsLeave;
                _resultsLeaveHook = new NativeDetourHook<PlayDelegate>
                {
                    Target = resultsLeave,
                    DetourDelegate = _resultsLeaveReplacement,
                };
                _resultsLeaveHook.Attach();
                if (!_resultsLeaveHook.IsHooked)
                    throw new InvalidOperationException("owned results leave route was not installed");
                _resultsLeaveOriginal = _resultsLeaveHook.Trampoline;
                IsReady = true;
                SafeLog("[ChartExt] story replay owned results leave route installed");
                SafeLog("[ChartExt] story replay per-play assist and ready keyboard routes installed");
                SafeLog("[ChartExt] story replay manual start and return routes installed");
            }
            catch (Exception error)
            {
                Error("install", error);
                Uninstall();
            }
        }

        private static IntPtr ResolveRequired(string key)
        {
            IntPtr entry = NativePatchTargetResolver.ResolveNative(key);
            if (entry == IntPtr.Zero)
                throw new MissingMethodException(NativePatchTargetResolver.DescribeNativeFailure(key));
            return entry;
        }

        private static byte ReadAssist(IntPtr state, IntPtr methodInfo)
        {
            // Approved read-only view. Never call the setter or save callback.
            if (StoryTransitionLaunchRuntime.ShouldReadAssistForReplay(state))
                return 1;
            return _assistOriginal(state, methodInfo);
        }

        private static byte Key(
            IntPtr scene, int key, double time, IntPtr modifiers, IntPtr methodInfo)
        {
            if (StoryTransitionLaunchRuntime.TryHandleChallengeKey(scene, key))
                return 1;
            // Preserve the full original ABI for unrelated/video-stage inputs.
            return _keyOriginal(scene, key, time, modifiers, methodInfo);
        }

        private static ReturnMethods ResolveReturn<TFrom>(
            StoryReplayReturnSource kind, IntPtr definition, IntPtr owner,
            IntPtr entry) where TFrom : Component
        {
            return new ReturnMethods
            {
                Kind = kind,
                Original = Inflate<TFrom, TimelineScene>(definition, owner, entry),
                SongSelect = Inflate<TFrom, SongSelectScene>(definition, owner, entry),
            };
        }

        private static IntPtr Inflate<TFrom, TTo>(
            IntPtr definition, IntPtr owner, IntPtr expectedEntry)
            where TFrom : Component where TTo : Component
        {
            IntPtr reflection = IL2CPP.il2cpp_method_get_object(definition, owner);
            if (reflection == IntPtr.Zero)
                throw new MissingMethodException("native generic reflection is unavailable");
            var method = new Il2CppSystem.Reflection.MethodInfo(reflection);
            if (method.GetGenericArguments().Length != 2)
                throw new InvalidOperationException("scene return generic arity mismatch");
            var types = new Il2CppReferenceArray<Il2CppSystem.Type>(2);
            types[0] = Il2CppType.Of<TFrom>();
            types[1] = Il2CppType.Of<TTo>();
            var closed = method.MakeGenericMethod(types);
            IntPtr native = IL2CPP.il2cpp_method_get_from_reflection(closed.Pointer);
            if (native == IntPtr.Zero || Marshal.ReadIntPtr(native) != expectedEntry)
                throw new InvalidOperationException("scene return generic entry mismatch");
            return native;
        }

        private static void Play(IntPtr scene, IntPtr methodInfo)
        {
            try
            {
                if (StoryTransitionLaunchRuntime.TryHandleChallengePlay(scene))
                    return;
            }
            catch (Exception error) { Error("manual start", error); }
            _playOriginal(scene, methodInfo);
        }

        private static void ResultsLeave(IntPtr scene, IntPtr methodInfo)
        {
            try
            {
                if (StoryTransitionLaunchRuntime.TryHandleResultsLeave(scene))
                    return;
            }
            catch (Exception error) { Error("results leave", error); }
            _resultsLeaveOriginal(scene, methodInfo);
        }

        internal static void ReturnResultsToSongSelect(IntPtr core)
        {
            if (!IsReady || core == IntPtr.Zero || _switchOriginal is null ||
                _selectLoaded is null)
                throw new InvalidOperationException("owned results return is unavailable");
            for (int i = 0; i < _returns.Length; i++)
            {
                ReturnMethods route = _returns[i];
                if (route.Kind != StoryReplayReturnSource.Results)
                    continue;
                _switchOriginal(core, 2, IntPtr.Zero, _selectLoaded.Pointer,
                    IntPtr.Zero, IntPtr.Zero, route.SongSelect);
                return;
            }
            throw new InvalidOperationException("owned results return identity is missing");
        }

        private static void Switch(
            IntPtr core, int flags, IntPtr before, IntPtr loaded,
            IntPtr ready, IntPtr wait, IntPtr methodInfo)
        {
            bool accepted = false;
            try
            {
                ReturnMethods route = null;
                for (int i = 0; i < _returns.Length; i++)
                    if (_returns[i].Original == methodInfo)
                    {
                        route = _returns[i];
                        break;
                    }
                // The three verified native return call sites have no ready
                // callback. Only the GameScene site has a loaded callback;
                // that Timeline callback is empty in this version. Never pass
                // a Timeline callback an object of another scene type.
                if (route is not null && ready == IntPtr.Zero &&
                    (route.Kind == StoryReplayReturnSource.Game ||
                        loaded == IntPtr.Zero) &&
                    StoryTransitionLaunchRuntime.TryClaimReturn(
                        core, route.Kind, out bool duplicate))
                {
                    accepted = true;
                    if (!duplicate)
                        _switchOriginal(
                            core, flags, before, _selectLoaded.Pointer,
                            IntPtr.Zero, wait, route.SongSelect);
                    return;
                }
            }
            catch (Exception error)
            {
                Error("return", error);
                // A native coroutine may already have started. No second route.
                if (accepted)
                    return;
            }
            // Keep every original argument for all unrelated scene switches.
            _switchOriginal(core, flags, before, loaded, ready, wait, methodInfo);
        }

        private static void OnSongSelectLoaded(SongSelectScene scene)
        {
            // The ordinary return callbacks start the _oc reveal coroutine.
            // _eVA uses that coroutine without moving the song selection.
            if (scene != null)
                scene.IfceRef0129();
        }

        internal static void Uninstall()
        {
            IsReady = false;
            StoryTransitionLaunchRuntime.DisableAssistReadView();
            try { _resultsLeaveHook?.Detach(); } catch { }
            try { _assistHook?.Detach(); } catch { }
            try { _keyHook?.Detach(); } catch { }
            try { _playHook?.Detach(); } catch { }
            try { _switchHook?.Detach(); } catch { }
            _assistHook = null;
            _resultsLeaveHook = null;
            _resultsLeaveOriginal = null;
            _resultsLeaveReplacement = null;
            _keyHook = null;
            _assistOriginal = null;
            _keyOriginal = null;
            _assistReplacement = null;
            _keyReplacement = null;
            _playHook = null;
            _switchHook = null;
            _playOriginal = null;
            _switchOriginal = null;
            _playReplacement = null;
            _switchReplacement = null;
            _selectLoaded = null;
            _returns = Array.Empty<ReturnMethods>();
        }

        private static void Error(string stage, Exception error)
        {
            if (_errors++ >= 5)
                return;
            try
            {
                ChartExtMod.Log.Warning(
                    $"[ChartExt] story replay routes {stage} failed: {error.Message}");
            }
            catch { }
        }

        private static void SafeLog(string message)
        {
            try { ChartExtMod.Log.Msg(message); } catch { }
        }
    }
}
