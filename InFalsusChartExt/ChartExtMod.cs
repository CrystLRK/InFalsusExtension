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
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Arm(root, gameHash, metadataHash);
#endif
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
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Boundary();
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.Update);
#endif
#if LAYER_CANVAS
            CustomSongLaunchNotice.Tick();
            ScreenResourceNotice.Tick();
            CustomLibraryReloadCoordinator.TickNotice();
            AutoplayScoreGuard.TickMarker();
#endif
            StaticPortraitRuntime.Tick();
            StartupLoadingScreen.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Lifecycle))
#endif
            ChartRuntimeLifecycle.Tick();
            SpecialScreenRuntime.WatchLifetime();
            StoryTransitionLaunchRuntime.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Slots))
#endif
            NativeNoteSlotTable.Refresh();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Replay))
#endif
            ReplayNativeWatch.Tick();
            CustomRatingRun.ObserveFrameEnd();
            ReplayPlayerCapture.ObserveFrameEnd();
            if (!ReplayNativeWatch.OwnsActiveGame)
            {
                if (PracticeRuntime.AllowsTailGuard)
                    GameplayStateGuard.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
                using (new FrameProbe.Scope(FrameProbe.Part.AutoTick))
#endif
                AutoplayRuntime.Tick();
            }
            AutoplaySettingsOverlay.Tick();
            AudioOffsetRuntime.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Options))
#endif
            OptionsOverlay.Tick();
            DisplayModeRuntime.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Practice))
#endif
            PracticeRuntime.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Library))
#endif
            RunMergedSubsystem("installer", () => CustomSongRuntime.Tick());
        }

        internal static void LateTick()
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.LateUpdate);
#endif
            StorySkipRuntime.LateTick();
            ReplayLibraryOverlay.LateTick();
            CustomRatingRun.ObserveFrameEnd();
            ReplayPlayerCapture.ObserveFrameEnd();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Score))
#endif
            StandardScoreHud.LateTick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Details))
#endif
            JudgmentDetailsHud.LateTick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Hud))
#endif
            HudDisplay.LateTick();
#if LAYER_CANVAS
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.Feedback))
#endif
            TrackMoveFeedbackRuntime.LateTick();
#endif
        }

        internal static void OnGUI()
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.Gui);
#endif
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
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Scene(sceneName, true);
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.SceneChange);
#endif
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
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Scene(sceneName, false);
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.SceneChange);
#endif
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
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Focus(focus);
#endif
            ReplayLibraryOverlay.OnApplicationFocus(focus);
            ReplayNativeWatch.OnApplicationFocus(focus);
            AutoplaySettingsOverlay.OnApplicationFocus(focus);
            PracticeRuntime.OnApplicationFocus(focus);
            DisplayModeRuntime.OnApplicationFocus(focus);
        }

        internal static void OnApplicationQuit()
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Boundary(true);
#endif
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
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            FrameProbe.Boundary(true);
#endif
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

#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
    // Temporary, local diagnostic. No new native entry points or persistent settings.
    internal static class FrameProbe
    {
        internal enum Part
        {
            Update, LateUpdate, Gui, SceneChange, Lifecycle, Slots, Replay, AutoTick,
            Options, Practice, Library, Score, Details, Hud, Feedback, TrackBefore,
            TrackAfter, Present, NormalEdges, NoInput, JudgeBefore, JudgeAfter,
            AutoInput, AutoJudge, AudioTick, AudioReplace, Count
        }

        private const int Width = (int)Part.Count;
        private const int Limit = 32;
        private static readonly long Hz = System.Diagnostics.Stopwatch.Frequency;
        private static long Now() => System.Diagnostics.Stopwatch.GetTimestamp();
        private static long Bytes() => System.GC.GetAllocatedBytesForCurrentThread();
        private static int ThreadId => System.Environment.CurrentManagedThreadId;

        private sealed class Sample
        {
            public string scene;
            public bool focused, transition, focusChanged;
            public int frames, gc0, gc1, gc2, over16, over33, over50, over100;
            public long startTicks, intervalTicks, maxTicks, bytes, scopedTicks, scopedBytes;
            public readonly int[] calls = new int[Width];
            public readonly long[] ticks = new long[Width], allocated = new long[Width], peakFrameTicks = new long[Width];

            internal void Include(Sample f)
            {
                frames++;
                intervalTicks += f.intervalTicks;
                maxTicks = Math.Max(maxTicks, f.intervalTicks);
                bytes += f.bytes;
                gc0 += f.gc0; gc1 += f.gc1; gc2 += f.gc2;
                if (f.intervalTicks > Hz / 60) over16++;
                if (f.intervalTicks > Hz / 30) over33++;
                if (f.intervalTicks > Hz / 20) over50++;
                if (f.intervalTicks > Hz / 10) over100++;
                scopedTicks += f.scopedTicks;
                scopedBytes += f.scopedBytes;
                for (int i = 0; i < Width; i++)
                {
                    calls[i] += f.calls[i];
                    ticks[i] += f.ticks[i];
                    allocated[i] += f.allocated[i];
                    peakFrameTicks[i] = Math.Max(peakFrameTicks[i], f.ticks[i]);
                }
            }
        }

        private sealed class Capture
        {
            internal readonly int Thread = ThreadId;
            internal readonly string FileName;
            internal readonly Sample[] Scenes = new Sample[64], Worst = new Sample[Limit];
            internal readonly string[] Loaded = new string[32];
            internal int SceneCount, Depth, Kept, Minimum, Overflow;
            internal bool Focused = true, Started;
            internal Sample Frame = new Sample();
            internal long Start, Previous, Allocation;
            internal int G0, G1, G2;

            internal Capture(string fileName)
            {
                FileName = fileName;
                for (int i = 0; i < Worst.Length; i++) Worst[i] = new Sample();
                for (int i = 0; i < Scenes.Length; i++) Scenes[i] = new Sample();
                Scenes[Scenes.Length - 1].scene = "(overflow)";
            }

            internal Sample Bucket()
            {
                for (int i = 0; i < SceneCount; i++)
                {
                    Sample s = Scenes[i];
                    if (s.scene == Frame.scene && s.focused == Frame.focused &&
                        s.transition == Frame.transition && s.focusChanged == Frame.focusChanged) return s;
                }
                if (SceneCount == Scenes.Length - 1) { Overflow++; return Scenes[SceneCount]; }
                Sample b = Scenes[SceneCount++];
                b.scene = Frame.scene;
                b.focused = Frame.focused;
                b.transition = Frame.transition;
                b.focusChanged = Frame.focusChanged;
                return b;
            }

            internal void Close(long now, long alloc, int g0, int g1, int g2)
            {
                Frame.intervalTicks = now - Previous;
                Frame.bytes = alloc - Allocation;
                Frame.gc0 = g0 - G0; Frame.gc1 = g1 - G1; Frame.gc2 = g2 - G2;
                Bucket().Include(Frame);
                if (Kept == Limit && Frame.intervalTicks <= Worst[Minimum].intervalTicks) return;
                int slot = Kept < Limit ? Kept++ : Minimum;
                Frame.frames = 1;
                Sample reuse = Worst[slot];
                Worst[slot] = Frame;
                Frame = reuse;
                if (Kept < Limit) return;
                Minimum = 0;
                for (int i = 1; i < Limit; i++)
                    if (Worst[i].intervalTicks < Worst[Minimum].intervalTicks) Minimum = i;
            }

            internal void Open(long now, long alloc, int g0, int g1, int g2)
            {
                if (!Started) { Start = now; Started = true; }
                Previous = now; Allocation = alloc;
                G0 = g0; G1 = g1; G2 = g2;
                Frame.startTicks = now - Start;
                Frame.scene = Depth == 0 ? "(startup/unknown)" : Loaded[Depth - 1];
                Frame.focused = Focused;
                Frame.transition = Frame.focusChanged = false;
                Frame.scopedTicks = Frame.scopedBytes = 0;
                Array.Clear(Frame.ticks, 0, Width);
                Array.Clear(Frame.allocated, 0, Width);
                Array.Clear(Frame.calls, 0, Width);
            }

            internal void Save(long end, string reason)
            {
                Array.Sort(Worst, 0, Kept, Comparer<Sample>.Create(
                    (x,y) => y.intervalTicks.CompareTo(x.intervalTicks)));
                int count = SceneCount + (Scenes[Scenes.Length - 1].frames != 0 ? 1 : 0);
                var parts = Enum.GetNames(typeof(Part));
                var report = new
                {
                    reason, frequency = Hz, elapsedTicks = Started ? end - Start : 0,
                    parts = parts[..Width], overflow = Overflow,
                    scenes = Scenes[..count], slow = Worst[..Kept]
                };
                string json = System.Text.Json.JsonSerializer.Serialize(report,
                    new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
                File.WriteAllText(FileName + ".tmp", json);
                File.Move(FileName + ".tmp", FileName);
                ChartExtMod.Log.Msg("[FrameProbe] saved " + reason + " " + FileName);
            }
        }

        private static Capture active;
        private static Capture Current
        {
            get
            {
                Capture c = active;
                return c != null && c.Thread == ThreadId ? c : null;
            }
        }

        internal static void Arm(string root, string game, string metadata)
        {
            try
            {
                if (game != "972E0BB6A121B1719F759BBC19741EFE84026E81EEB108EFC13C09B67E347B7A" ||
                    metadata != "1084CD8E7E19F28C287039D7109FDA7F0C4683AB22D9CE275DBFF3CCB8AE8FE6") return;
                string bep = Path.Combine(root, "BepInEx");
                string marker = Path.Combine(bep, "IFCE-FrameProbe.once");
                if (!File.Exists(marker) || !string.Equals(File.ReadAllText(marker).Trim(),
                        Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)) return;
                using var core = File.OpenRead(Path.Combine(bep, "core", "BepInEx.Core.dll"));
                using var sha = System.Security.Cryptography.SHA256.Create();
                if (Convert.ToHexString(sha.ComputeHash(core)) !=
                    "FD69E698A6326E5D98576D7A34C709B1F9FD74F334279026A903E37C4F419184") return;
                string output = Path.Combine(bep, "IFCE-FrameProbe-" +
                    DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture) + ".json");
                var capture = new Capture(output);
                File.Move(marker, output + ".started");
                active = capture;
                ChartExtMod.Log.Msg("[FrameProbe] armed for 300 s from first Update, main thread only");
            }
            catch (Exception ex) { Fail(ex); }
        }

        private static void Fail(Exception ex)
        {
            active = null;
            try { ChartExtMod.Log.Warning("[FrameProbe] stopped: " + ex.Message); } catch { }
        }

        internal static void Boundary(bool quit = false)
        {
            var c = Current;
            if (c == null) return;
            try
            {
                long now = Now(), bytes = Bytes();
                int g0 = System.GC.CollectionCount(0), g1 = System.GC.CollectionCount(1), g2 = System.GC.CollectionCount(2);
                if (c.Started) c.Close(now, bytes, g0, g1, g2);
                if (quit || (c.Started && now - c.Start >= 300L * Hz))
                {
                    active = null;
                    c.Save(now, quit ? "exit" : "timeout");
                    return;
                }
                c.Open(now, bytes, g0, g1, g2);
            }
            catch (Exception ex) { Fail(ex); }
        }

        internal static void Scene(string name, bool load)
        {
            var c = Current;
            if (c == null || string.IsNullOrEmpty(name)) return;
            c.Frame.transition = true;
            if (load)
            {
                if (c.Depth < c.Loaded.Length) c.Loaded[c.Depth++] = name;
                else c.Overflow++;
                return;
            }
            for (int i = c.Depth - 1; i >= 0; i--)
            {
                if (c.Loaded[i] != name) continue;
                for (int j = i + 1; j < c.Depth; j++) c.Loaded[j - 1] = c.Loaded[j];
                c.Loaded[--c.Depth] = null;
                return;
            }
        }

        internal static void Focus(bool value)
        {
            var c = Current;
            if (c == null || c.Focused == value) return;
            c.Frame.focusChanged = true;
            c.Focused = value;
        }

        // The running totals already contain all children that closed inside this scope.
        internal readonly struct Scope : IDisposable
        {
            private readonly int part;
            private readonly Sample frame;
            private readonly long started, allocated, previousTicks, previousBytes;
            internal Scope(Part id)
            {
                this = default;
                var c = Current;
                if (c == null || !c.Started) return;
                frame = c.Frame;
                part = (int)id;
                previousTicks = frame.scopedTicks;
                previousBytes = frame.scopedBytes;
                allocated = Bytes();
                started = Now();
            }
            public void Dispose()
            {
                if (frame == null || Current?.Frame != frame) return;
                long ticks = Now() - started - (frame.scopedTicks - previousTicks);
                long bytes = Bytes() - allocated - (frame.scopedBytes - previousBytes);
                frame.ticks[part] += ticks;
                frame.allocated[part] += bytes;
                frame.calls[part]++;
                frame.scopedTicks += ticks;
                frame.scopedBytes += bytes;
            }
        }
    }
#endif
}
