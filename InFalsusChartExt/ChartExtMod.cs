// Loader-neutral runtime. The host passes a single selected profile snapshot.
using System;
using System.Collections.Generic;
using System.IO;
using InFalsusChartExt.CustomSong.Audio;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Lifecycle;

namespace InFalsusChartExt
{
    internal static class ChartExtMod
    {
        internal static Type HostType { get; private set; }

        internal static void Start(Type host, string root, string directory, object logger, object settings,
            string gameHash, string metadataHash, byte[] document)
        {
            HostType = host;
#if MELONLOADER
            PluginEnvironment.Initialize(PluginLoaderKind.MelonLoader, root, directory);
            Initialize(new PluginLog((MelonLoader.MelonLogger.Instance)logger), new PluginConfig());
#else
            PluginEnvironment.Initialize(PluginLoaderKind.BepInEx, root, directory);
            Initialize(new PluginLog((BepInEx.Logging.ManualLogSource)logger),
                new PluginConfig((BepInEx.Configuration.ConfigFile)settings,
                    Path.Combine(root, "UserData", "MelonPreferences.cfg")));
#endif
            NativeAbiProfileStore.Activate(gameHash, metadataHash, document);
            InitializeRuntime();
        }

        internal static PluginLog Log { get; private set; }
        internal static PluginConfig Config { get; private set; }

        internal static void Initialize(
            PluginLog log,
            PluginConfig config)
        {
            Log = log;
            Config = config;
        }

        internal static void InitializeRuntime()
        {
            MigrateLegacyData();
            BuildProfile.Initialize();
            StaticPortraitRuntime.Install();
            TrackFadeShaderPolicy.BeginVerification();
            LinkPlayVersionCompatibility.Install();
            CustomDifficultyUnlockPatch.Install();
            StoryReplayNativeRoutePatch.Install();
            StoryTransitionPlayNativePatch.Install();
            CustomSongLaunchRoutes.Install();
            PackScrollCapacityNativePatch.Install();
            SpecialLevelRuntime.InstallLateApply();

            // The capacity immediate patch must run before chart containers
            // are constructed.
            NumericLimitPatch.Apply();

            Log.Msg("[ChartExt] loaded; patches installed.");
            OptionsOverlay.Init();
            StartupLoadingScreen.Begin();
            SongTitleFontFallback.PrepareFonts();

            try
            {
                if (BuildProfile.Current.SupportsBackgroundNativeHook)
                    BackgroundNativeHook.Install();
                else
                    Log.Warning(
                        "[BuildProfile] native background hook disabled " +
                        "for this build.");
            }
            catch (Exception e)
            {
                Log.Error(
                    "[ChartExt] native background hook install failed: " +
                    e);
            }

        }

        internal static void MigrateLegacyData()
        {
            try
            {
                string target = PluginEnvironment.PluginDataDirectory;
                Directory.CreateDirectory(target);
                var candidates = new List<string>
                {
                    Path.Combine(
                        PluginEnvironment.GameRoot,
                        "Mods",
                        "InFalsusChartExt"),
                    Path.Combine(
                        PluginEnvironment.PluginDirectory,
                        "InFalsusChartExt"),
                };
                var seen = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);
                int copied = 0;
                foreach (string candidate in candidates)
                {
                    if (string.IsNullOrWhiteSpace(candidate) ||
                        !seen.Add(candidate) ||
                        !Directory.Exists(candidate))
                        continue;
                    copied += CopyMissing(candidate, target);
                }
                if (copied > 0)
                {
                    Log.Msg(
                        $"[ChartExt] migrated {copied} legacy data file(s) " +
                        $"to {target}");
                }
            }
            catch (Exception e)
            {
                Log.Warning(
                    "[ChartExt] legacy custom-results migration " +
                    "failed: " + e.Message);
            }
        }

        private static int CopyMissing(string source, string target)
        {
            int copied = 0;
            foreach (string file in Directory.GetFiles(source))
            {
                string destination = Path.Combine(
                    target, Path.GetFileName(file));
                if (File.Exists(destination)) continue;
                File.Copy(file, destination, overwrite: false);
                copied++;
            }
            foreach (string directory in Directory.GetDirectories(source))
            {
                string destination = Path.Combine(
                    target, Path.GetFileName(directory));
                Directory.CreateDirectory(destination);
                copied += CopyMissing(directory, destination);
            }
            return copied;
        }

        internal static void Tick()
        {
#if LAYER_CANVAS
            CustomSongLaunchNotice.Tick();
            ScreenResourceNotice.Tick();
            CustomLibraryReloadCoordinator.TickNotice();
            AutoplayScoreGuard.TickMarker();
#endif
            StaticPortraitRuntime.Tick();
            StartupLoadingScreen.Tick();
            ChartRuntimeLifecycle.Tick();
            SpecialScreenRuntime.WatchLifetime();
            StoryTransitionLaunchRuntime.Tick();
            NativeNoteSlotTable.Refresh();
            ReplayNativeWatch.Tick();
            CustomRatingRun.ObserveFrameEnd();
            ReplayPlayerCapture.ObserveFrameEnd();
            if (!ReplayNativeWatch.OwnsActiveGame)
            {
                if (PracticeRuntime.AllowsTailGuard)
                    GameplayStateGuard.Tick();
                AutoplayRuntime.Tick();
            }
            AutoplaySettingsOverlay.Tick();
            AudioOffsetRuntime.Tick();
            OptionsOverlay.Tick();
            DisplayModeRuntime.Tick();
            PracticeRuntime.Tick();
            RunMergedSubsystem("installer", () => CustomSongRuntime.Tick());
        }

        internal static void LateTick()
        {
            StorySkipRuntime.LateTick();
            ReplayLibraryOverlay.LateTick();
            CustomRatingRun.ObserveFrameEnd();
            ReplayPlayerCapture.ObserveFrameEnd();
            StandardScoreHud.LateTick();
            JudgmentDetailsHud.LateTick();
            HudDisplay.LateTick();
#if LAYER_CANVAS
            TrackMoveFeedbackRuntime.LateTick();
#endif
        }

        internal static void OnGUI()
        {
            ShowTextRuntime.OnGUI();
#if !LAYER_CANVAS
            ScreenResourceNotice.OnGUI();
            CustomSongLaunchNotice.OnGUI();
#endif
#if !LAYER_CANVAS
            CustomLibraryReloadCoordinator.OnGUI();
            AutoplayScoreGuard.OnGUI();
#endif
            SpecialLevelRuntime.OnGUI();
            DisplayModeRuntime.DrawWarning();
            StartupLoadingScreen.OnGUI();
            AutoplaySettingsOverlay.OnGUI();
            ReplayLibraryOverlay.ReadPathTextEvent();
            ReplayNativeWatch.ReadSpeedTextEvent();
            CustomSongLaunchRoutes.DrawAnomaly();
            PracticeRuntime.OnGUI();
        }

        internal static void OnSceneLoaded(
            int buildIndex,
            string sceneName)
        {
            if (OwnedRehearsalBanner.OwnsScene(sceneName)) return;
            StoryTransitionLaunchRuntime.OnSceneLoaded(sceneName);
            StorySkipRuntime.SceneChanged();
            StartupLoadingScreen.OnSceneLoaded(sceneName);
            if (!string.IsNullOrWhiteSpace(sceneName) &&
                sceneName.IndexOf(
                    "Results",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                AutoplayScoreGuard.BeginResultsStart();
            }
            ChartRuntimeLifecycle.OnSceneLoaded(
                buildIndex, sceneName);
        }

        internal static void OnSceneUnloaded(
            int buildIndex,
            string sceneName)
        {
            if (OwnedRehearsalBanner.OwnsScene(sceneName)) return;
            StandardScoreHud.Dispose();
            JudgmentDetailsHud.Dispose();
            StoryTransitionLaunchRuntime.OnSceneUnloaded(sceneName);
            StorySkipRuntime.SceneChanged();
#if LAYER_CANVAS
            CustomSongLaunchNotice.Clear();
#endif
            ModPackCardCapacity.Prune();
            ChartRuntimeLifecycle.OnSceneUnloaded(
                buildIndex, sceneName);
        }

        internal static void OnApplicationFocus(bool focus)
        {
            ReplayLibraryOverlay.OnApplicationFocus(focus);
            ReplayNativeWatch.OnApplicationFocus(focus);
            AutoplaySettingsOverlay.OnApplicationFocus(focus);
            PracticeRuntime.OnApplicationFocus(focus);
            DisplayModeRuntime.OnApplicationFocus(focus);
        }

        internal static void OnApplicationQuit()
        {
            ReplayDiagnostics.Finish("quit");
            PracticeRuntime.Close();
            ReplayLibraryOverlay.Shutdown();
            AutoplaySettingsOverlay.Hide();
            ReplayNativeWatch.Close();
            CustomSongLaunchRoutes.CancelAnomaly();
            SongSelectDifficultyAppearance.Dispose();
            DifficultyPageAppearance.Dispose();
            StaticPortraitRuntime.Dispose();
            OwnedLoadingChartCredit.Clear();
#if LAYER_CANVAS
            AutoplayScoreGuard.ClearView();
            SongTitleFontFallback.ReleaseLayerFamilies();
#endif
            CustomSongAudioController.PrepareForShutdown();
        }

        internal static void Dispose()
        {
#if LAYER_CANVAS
            AutoplayScoreGuard.ClearView();
            LayerLoadingView.Clear();
            SongTitleFontFallback.ReleaseLayerFamilies();
#endif
            StorySkipRuntime.Shutdown();
            PracticeRuntime.Close();
            ReplayLibraryOverlay.Shutdown();
            AutoplaySettingsOverlay.Hide();
            ReplayNativeWatch.Close();
            ReplayResultWrites.Uninstall();
            ReplayPlayerCapture.Stop();
            StandardScoreHud.Dispose();
            JudgmentDetailsHud.Dispose();
            SongSelectDifficultyAppearance.Dispose();
            DifficultyPageAppearance.Dispose();
            StaticPortraitRuntime.Dispose();
            LinkPlayVersionCompatibility.Uninstall();
            CustomSongAudioController.PrepareForShutdown();
            ChartRuntimeLifecycle.DisposeForModUnload();
            CustomSongLaunchRoutes.Uninstall();
            StoryTransitionPlayNativePatch.Uninstall();
            PackScrollCapacityNativePatch.Uninstall();
            StoryReplayNativeRoutePatch.Uninstall();
            AutoplayResultsUpdateNativePatch.Uninstall();
            CustomDifficultyUnlockPatch.Uninstall();
            try { BackgroundNativeHook.Dispose(); }
            catch { }
            try { CustomSongRuntime.Dispose(); }
            catch { }
        }

        private static int _mergedHookErrors;

        private static void RunMergedSubsystem(
            string name,
            Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                if (_mergedHookErrors < 10)
                {
                    _mergedHookErrors++;
                    Log.Error(
                        $"[ChartExt] merged subsystem '{name}' " +
                        "tick failed: " + e);
                }
            }
        }
    }

}
