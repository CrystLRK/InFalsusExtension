// Loader-neutral runtime plus thin MelonLoader/BepInEx host entries.
using System;
using System.IO;
using InFalsusChartExt.Binding;
#if MELONLOADER
using MelonLoader;
#elif BEPINEX
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#endif

#if MELONLOADER
[assembly: MelonInfo(
    typeof(InFalsusChartExt.MelonChartExtMod),
    "InFalsus Chart Ext",
    InFalsusChartExt.ChartExtVersion.Current,
    "IFCE")]
[assembly: MelonGame("lowiro", "infalsus")]
#endif

[assembly: System.Reflection.AssemblyInformationalVersion(InFalsusChartExt.ChartExtVersion.Current)]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.3")]

namespace InFalsusChartExt
{
    internal static class ChartExtVersion
    {
        internal const string Current = "1.0.0-preview3";
    }

#if MELONLOADER
    public sealed class MelonChartExtMod : MelonMod
    {
        public override void OnInitializeMelon()
        {
            string pluginDirectory = Path.GetDirectoryName(
                typeof(MelonChartExtMod).Assembly.Location)
                ?? Environment.CurrentDirectory;
            string gameRoot = Path.GetFullPath(
                Path.Combine(pluginDirectory, ".."));
            try
            {
                ChartExtMod.Bind(GetType(), gameRoot, pluginDirectory, LoggerInstance, null);
                HarmonyInstance.PatchAll(ChartExtMod.Runtime);
            }
            catch (Exception error)
            {
                try { HarmonyInstance.UnpatchSelf(); } catch { }
                LoggerInstance.Error("[ChartExt] initialization failed: " + error);
                ChartExtMod.Dispose();
            }
        }

        public override void OnUpdate()
        {
            ChartExtMod.Tick();
        }

        public override void OnLateUpdate()
        {
            ChartExtMod.LateTick();
        }

        public override void OnGUI()
        {
            ChartExtMod.OnGUI();
        }

        public override void OnSceneWasLoaded(
            int buildIndex,
            string sceneName)
        {
            ChartExtMod.OnSceneLoaded(buildIndex, sceneName);
        }

        public override void OnSceneWasUnloaded(
            int buildIndex,
            string sceneName)
        {
            ChartExtMod.OnSceneUnloaded(buildIndex, sceneName);
        }

        public void OnApplicationFocus(bool focus)
        {
            ChartExtMod.OnApplicationFocus(focus);
        }

        public override void OnApplicationQuit()
        {
            ChartExtMod.OnApplicationQuit();
        }

        public override void OnDeinitializeMelon()
        {
            ChartExtMod.Dispose();
        }
    }
#elif BEPINEX
    [BepInPlugin(
        "com.ifce.chartext",
        "InFalsus Chart Ext",
        ChartExtVersion.Current)]
    [BepInProcess("infalsus.exe")]
    public sealed class BepInExChartExtPlugin : BasePlugin
    {
        private static readonly UnityAction<Scene, LoadSceneMode>
            SceneLoadedHandler =
                DelegateSupport.ConvertDelegate<
                    UnityAction<Scene, LoadSceneMode>>(
                    new Action<Scene, LoadSceneMode>(
                        OnSceneLoaded));
        private static readonly UnityAction<Scene>
            SceneUnloadedHandler =
                DelegateSupport.ConvertDelegate<
                    UnityAction<Scene>>(
                    new Action<Scene>(OnSceneUnloaded));

        private Harmony _harmony;
        private BepInExRuntimeBehaviour _behaviour;

        public override void Load()
        {
            string pluginDirectory = Path.GetDirectoryName(
                typeof(BepInExChartExtPlugin).Assembly.Location)
                ?? Environment.CurrentDirectory;
            try
            {
                ChartExtMod.Bind(GetType(), BepInEx.Paths.GameRootPath, pluginDirectory, Log, Config);
                _harmony = new Harmony("com.ifce.chartext");
                _harmony.PatchAll(ChartExtMod.Runtime);
                SceneManager.add_sceneLoaded(SceneLoadedHandler);
                SceneManager.add_sceneUnloaded(SceneUnloadedHandler);
                _behaviour = AddComponent<BepInExRuntimeBehaviour>();
            }
            catch
            {
                Unload();
                throw;
            }
            Log.LogInfo(
                "[ChartExt] BepInEx plugin loaded; patches installed.");
        }

        public override bool Unload()
        {
            try
            {
                SceneManager.remove_sceneLoaded(
                    SceneLoadedHandler);
                SceneManager.remove_sceneUnloaded(
                    SceneUnloadedHandler);
            }
            catch
            {
            }
            try { _harmony?.UnpatchSelf(); }
            catch { }
            ChartExtMod.Dispose();
            _behaviour = null;
            _harmony = null;
            return true;
        }

        private static void OnSceneLoaded(
            Scene scene,
            LoadSceneMode mode)
        {
            ChartExtMod.OnSceneLoaded(
                scene.buildIndex, scene.name);
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            ChartExtMod.OnSceneUnloaded(
                scene.buildIndex, scene.name);
        }
    }

    public sealed class BepInExRuntimeBehaviour : MonoBehaviour
    {
        public void Update()
        {
            ChartExtMod.Tick();
        }

        public void LateUpdate()
        {
            ChartExtMod.LateTick();
        }

        public void OnGUI()
        {
            ChartExtMod.OnGUI();
        }

        public void OnApplicationFocus(bool focus)
        {
            ChartExtMod.OnApplicationFocus(focus);
        }

        public void OnApplicationQuit()
        {
            ChartExtMod.OnApplicationQuit();
        }
    }
#endif
}
