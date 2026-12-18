using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using InFalsusChartExt.CustomSong.Lifecycle;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using IfceRef0008;
using IfceRef0063;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Data.Story;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using TextKey = Il2CppStr.Strings.Key;
#elif BEPINEX
using IfceRef0009;
#if LAYER_CANVAS
using IfceRef0401;
#else
using IfceRef0035;
#endif
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Data.Story;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using TextKey = Str.Strings.Key;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// Isolated copy of the original challenge-button handoff. The game owns
    /// the challenge scene, video, story effects and subsequent gameplay.
    /// </summary>
    internal enum StoryReplayReturnSource { Challenge, Game, Results }

    internal static class StoryTransitionLaunchRuntime
    {
        internal static bool StoryReplayMode;
        private static volatile ReplayRequest _current;
        private static long _nextRequest;
        private static int _errors;
        private static int _skips;
        internal static bool HasReloadBlocker => _current != null;

        private sealed class ReplayRequest
        {
            internal long Id;
            internal IntPtr Source;
            internal int SourceInstanceId;
            internal SceneKey SourceSceneHandle;
            internal string SourceSceneName;
            internal bool BlockSource = true;
            internal uint StoryId;
            internal ushort SongId;
            internal string CustomSongName;
            internal long CustomGeneration;
            internal SongSelectScene CustomSource;
            internal IfceRef0064 CustomPayload;
            internal OwnedCustomReplayIntro CustomIntro;
            internal OwnedReplayDifficultyAppearance DifficultyAppearance;
            internal OwnedReplayChartCredit ChartCredit;
            internal SongTitleFontFallback.TitleFamilies TitleFonts;
            internal StorySongTransitionScene TitleOwner;
            internal bool ReadyTitleChecked;
            internal UnityAction<Scene, LoadSceneMode> CustomSceneLoaded;
            internal ChartDifficultyFlag Difficulty;
            internal CoreScene Core;
            internal StorySongTransitionScene Target;
            internal IntPtr TargetPointer;
            internal SceneKey TargetSceneHandle;
            internal string TargetSceneName;
            internal Il2CppSystem.Action<StorySongTransitionScene> Loaded;
            internal bool Unlinked;
            internal bool LabelApplied;
            internal bool StartConsumed;
            internal bool Returning;
            internal Component Owner;
            internal IntPtr OwnerPointer;
            internal int OwnerInstanceId;
            internal SceneKey OwnerSceneHandle;
            internal string OwnerSceneName;
            internal StoryReplayReturnSource OwnerKind;
            internal bool OwnerPayloadVerified;
            internal IntPtr AssistState;
            internal volatile bool AssistActive;
            internal bool InputLogged;
            internal bool OwnershipErrorLogged;
        }

        // True consumes this start, including repeated starts during handoff.
        internal static bool TryStartReplayFromNativeScene(IntPtr instance)
        {
            if (instance == IntPtr.Zero || (!StoryReplayMode && _current is null))
                return false;
            bool handoffStarted = false;
            try
            {
                var scene = new SongSelectScene(instance);
                var sourceScene = scene.gameObject.scene;
                int sourceId = scene.GetInstanceID();
                ReplayRequest previous = _current;
                if (previous is not null &&
                    (previous.BlockSource || !sourceScene.isLoaded) &&
                    previous.Source == instance &&
                    previous.SourceInstanceId == sourceId &&
                    previous.SourceSceneHandle == sourceScene.IdentityKey())
                    return true;
                if (!sourceScene.IsValid() || !sourceScene.isLoaded)
                    return false;
                if (previous is not null)
                    ClearRequest("new source start");
                if (!StoryReplayMode ||
                    !BuildProfile.Supports(NativeCapability.SceneControl) ||
                    !StoryReplayNativeRoutePatch.IsReady)
                    return false;
                // Genuine story selections keep their own native start.
                if (SongSelectScene.IfceRef0146.IfceRef0073.underlyingValue != 0)
                {
                    Skip("existing original story context");
                    return false;
                }
                var rows = scene.IfceRef0066;
                int index = scene.IfceRef0067;
                if (rows is null || index < 0 || index >= rows.Count)
                {
                    Skip("invalid song selection index");
                    return false;
                }
                var row = rows[index];
                if (row is null)
                {
                    Skip("selected song row is null");
                    return false;
                }
                SongInfo song = row.IfceRef0068;
                ChartDifficultyFlag difficulty = scene.IfceRef0057;
                DataAccess access = scene.dataAccess;
#if LAYER_CANVAS
                CoreScene core = CoreScene.IfceRef0403;
#else
                CoreScene core = CoreScene.IfceRef0084;
#endif
                if (access is null || access.StoryDetails is null ||
                    core is null || song.Id.Value == 0 ||
                    song.Id.Value != scene.IfceRef0056.Value ||
                    string.IsNullOrWhiteSpace(song.BaseName))
                {
                    Skip("selection data unavailable or stale");
                    return false;
                }
                if (CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value, out _))
                {
                    Skip("custom song selection");
                    return false;
                }
                // In _pP, zero means automatic difficulty selection.
                if (difficulty == 0)
                {
                    Skip("no explicit selected difficulty");
                    return false;
                }
                if (!TryFindStory(access, song.BaseName, out var story))
                {
                    Skip("no unique story mapping");
                    return false;
                }
                // Same playability gate as _tN; no invented state whitelist.
                if (!scene.IfceRef0069())
                {
                    Skip("original playability gate rejected selection");
                    return false;
                }
                IfceRef0064 payload = new();
                payload.IfceRef0357(access, story);
                if (payload.IfceRef0073.underlyingValue != story.underlyingValue ||
                    !string.Equals(payload.IfceRef0075.SongId, song.BaseName,
                        StringComparison.Ordinal))
                {
                    Skip("original story payload does not match selection");
                    return false;
                }
                var request = new ReplayRequest
                {
                    Id = ++_nextRequest,
                    Source = instance,
                    SourceInstanceId = sourceId,
                    SourceSceneHandle = sourceScene.IdentityKey(),
                    SourceSceneName = sourceScene.name,
                    StoryId = story.underlyingValue,
                    SongId = song.Id.Value,
                    Difficulty = difficulty,
                    Core = core,
                    Unlinked = IsOriginalUnlinked(scene),
                };
                request.Loaded =
                    DelegateSupport.ConvertDelegate<
                        Il2CppSystem.Action<StorySongTransitionScene>>(
                        new Action<StorySongTransitionScene>(
                            target => OnOriginalChallengeLoaded(request, target)));
                StartOriginalChallenge(core, ref payload, song, difficulty,
                    story, request, ref handoffStarted);
                SafeLog("[ChartExt] original story challenge submitted " +
                    $"story=0x{story.underlyingValue:X8} " +
                    $"song={song.BaseName} difficulty={difficulty}");
                return true;
            }
            catch (Exception error)
            {
                Fail(handoffStarted ? "submit" : "prepare", error);
                // Once _cj is invoked, an exception cannot prove its native
                // coroutine had no side effects. Never start another path.
                return handoffStarted ||
                    (_current is not null && _current.Source == instance);
            }
        }

        private static void StartOriginalChallenge(
            CoreScene core, ref IfceRef0064 payload, SongInfo song,
            ChartDifficultyFlag difficulty, StoryIdentifier story,
            ReplayRequest request, ref bool handoffStarted)
        {
            // Full original _hD handoff: _eKA -> _pP -> _cj. Pass the
            // selected difficulty explicitly instead of automatic selection.
            payload.IfceRef0147(song, difficulty);
            if (payload.IfceRef0073.underlyingValue != story.underlyingValue ||
                payload.IfceRef0070.Id.Value != song.Id.Value ||
                payload.IfceRef0071 != difficulty)
                throw new InvalidOperationException(
                    "original challenge payload validation failed");
            StorySongTransitionScene.IfceRef0083(ref payload, difficulty);
            _current = request;
            handoffStarted = true;
            core.IfceRef0085<StorySongTransitionScene>(
                (IfceRef0086)2, null, request.Loaded, null, null);
        }

        internal static bool OwnsCustomSource(SongSelectScene source)
        {
            var request = _current;
            return request != null && request.CustomSongName != null && request.BlockSource &&
                source != null && source.Pointer == request.Source &&
                source.GetInstanceID() == request.SourceInstanceId &&
                source.gameObject.scene.IdentityKey() == request.SourceSceneHandle;
        }

        internal static void StartCustomChallenge(SongSelectScene source, SongInfo song,
            ChartDifficultyFlag difficulty, long generation)
        {
#if LAYER_CANVAS
            var core = CoreScene.IfceRef0403;
#else
            var core = CoreScene.IfceRef0084;
#endif
            var scene = source.gameObject.scene;
            if (_current != null || !StoryReplayNativeRoutePatch.IsReady || core == null ||
                !scene.IsValid() || !scene.isLoaded || song.Id.Value != source.IfceRef0056.Value ||
                difficulty == 0 || string.IsNullOrEmpty(song.BaseName) ||
                generation != CustomSongRuntime.ValidatedGeneration)
                throw new InvalidOperationException("自制谱重演的选曲场景或曲库已变化");

            var payload = new IfceRef0064();
            payload.IfceRef0135();
            payload.IfceRef0147(song, difficulty);
            var request = new ReplayRequest
            {
                Id = ++_nextRequest,
                Source = source.Pointer,
                SourceInstanceId = source.GetInstanceID(),
                SourceSceneHandle = scene.IdentityKey(),
                SourceSceneName = scene.name,
                SongId = song.Id.Value,
                CustomSongName = song.BaseName,
                CustomGeneration = generation,
                CustomSource = source,
                CustomPayload = payload,
                Difficulty = difficulty,
                Core = core,
            };
            request.Loaded = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<StorySongTransitionScene>>(
                new Action<StorySongTransitionScene>(target => OnOriginalChallengeLoaded(request, target)));
            if (CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value, out var plan))
                foreach (var chart in plan.Charts)
                    if (chart.Difficulty == difficulty &&
                        CustomSongRuntime.TryGetValidatedChart(chart, out var blueprint))
                    {
                        request.CustomIntro = OwnedCustomReplayIntro.TryPrepare(blueprint,
                            CustomSongRuntime.Generations.Active);
                        break;
                    }
            _current = request;
            if (request.CustomIntro == null) OpenCustomChallenge(request);
        }

        private static void OpenCustomChallenge(ReplayRequest request)
        {
            try
            {
                try
                {
                    request.CustomSceneLoaded = DelegateSupport.ConvertDelegate<UnityAction<Scene, LoadSceneMode>>(
                        new Action<Scene, LoadSceneMode>((scene, mode) => OnCustomSceneLoaded(request, scene, mode)));
                    SceneManager.add_sceneLoaded(request.CustomSceneLoaded);
                }
                catch (Exception error)
                {
                    UnsubscribeCustomScene(request);
                    Fail("observe custom replay scene", error, true);
                }
                var payload = request.CustomPayload;
                StorySongTransitionScene.IfceRef0083(ref payload, request.Difficulty);
                request.Core.IfceRef0085<StorySongTransitionScene>((IfceRef0086)2, null, request.Loaded, null, null);
                request.CustomSource = null;
            }
            catch
            {
                if (ReferenceEquals(_current, request)) ClearRequest("custom replay scene submission failed");
                throw;
            }
        }

        private static void OnCustomSceneLoaded(ReplayRequest request, Scene scene, LoadSceneMode mode)
        {
            if (!ReferenceEquals(_current, request) || mode != LoadSceneMode.Additive) return;
            try
            {
                var payload = StorySongTransitionScene.IfceRef0176;
                if (!PayloadBelongs(request, payload) || payload.IfceRef0071 != request.Difficulty ||
                    !OwnedCustomReplayIntro.MatchesNativeLoad(scene)) return;
                var target = OwnedCustomReplayIntro.FindSceneController(scene);
                if (target == null) return;
                UnsubscribeCustomScene(request);
                try
                {
                    if (!target.didStart)
                    {
                        request.TitleFonts = SongTitleFontFallback.PrepareRehearsalTitle(target, payload.IfceRef0070.Id);
                        if (request.TitleFonts != null) request.TitleOwner = target;
                    }
                }
                catch (Exception error) { Fail("custom replay title preparation", error, true); }
                try { PrepareCustomChartCredit(request, target); }
                catch (Exception error)
                {
                    Fail("custom replay chart credit preparation", error, true);
                    ReleaseChartCredit(request);
                }
                request.CustomIntro?.Attach(scene, target);
            }
            catch (Exception error) { Fail("custom replay scene setup", error, true); }
        }

        private static void PrepareCustomChartCredit(ReplayRequest request, StorySongTransitionScene target)
        {
            if (request.ChartCredit != null ||
                !CustomSongRuntime.TryGetSongByRuntimeId(request.SongId, out var song) ||
                song.BaseName != request.CustomSongName) return;
            request.ChartCredit = new OwnedReplayChartCredit(target, song);
            request.ChartCredit.Prepare(request.Difficulty);
        }

        private static void UnsubscribeCustomScene(ReplayRequest request)
        {
            var callback = request.CustomSceneLoaded;
            request.CustomSceneLoaded = null;
            if (callback == null) return;
            try { SceneManager.remove_sceneLoaded(callback); }
            catch (Exception error) { Fail("custom replay scene callback removal", error, true); }
        }

        private static void AdvanceCustomIntro(ReplayRequest request)
        {
            var source = request.CustomSource;
            if (source == null || source.IfceRef0056.Value != request.SongId || source.IfceRef0057 != request.Difficulty ||
                !source.gameObject.scene.isLoaded || source.gameObject.scene.IdentityKey() != request.SourceSceneHandle ||
                request.CustomGeneration != CustomSongRuntime.ValidatedGeneration)
            {
                ClearRequest("custom replay preparation no longer owns the selection");
                return;
            }
            if (request.CustomIntro.Preparing()) return;
            if (!request.CustomIntro.Ready)
            {
                request.CustomIntro.Dispose();
                request.CustomIntro = null;
            }
            OpenCustomChallenge(request);
        }

        internal static StorySongTransitionScene FindCustomChallenge(IfceRef0064 payload)
        {
            var request = _current;
            if (request == null || request.CustomSongName == null || request.Returning ||
                request.OwnerKind != StoryReplayReturnSource.Challenge || !IsLiveOwner(request) ||
                !PayloadBelongs(request, payload))
                return null;
            return request.Target;
        }

        private static void OnOriginalChallengeLoaded(
            ReplayRequest request, StorySongTransitionScene scene)
        {
            if (!ReferenceEquals(_current, request))
                return;
            // Original _QD checks non-null then calls an empty method.
            if (scene is null)
            {
                Fail("loaded", new InvalidOperationException(
                    "original challenge scene callback was null"));
                if (request.CustomSongName != null) ClearRequest("custom challenge scene callback was null");
                return;
            }
            UnsubscribeCustomScene(request);
            var targetScene = scene.gameObject.scene;
            request.Target = scene;
            request.TargetPointer = scene.Pointer;
            request.TargetSceneHandle = targetScene.IdentityKey();
            request.TargetSceneName = targetScene.name;
            SetOwner(request, scene, StoryReplayReturnSource.Challenge);
            if (request.TitleFonts != null && request.TitleOwner != scene) ReleaseTitle(request);
            request.CustomIntro?.ConfirmLoaded(scene);
            if (request.CustomSongName != null)
            {
                try
                {
                    if (CustomSongRuntime.TryGetSongByRuntimeId(request.SongId, out var song) &&
                        song.BaseName == request.CustomSongName &&
                        PayloadBelongs(request, StorySongTransitionScene.IfceRef0176))
                    {
                        request.DifficultyAppearance = OwnedReplayDifficultyAppearance.Bind(scene, song);
                    }
                }
                catch (Exception error) { Fail("custom replay difficulty appearance", error, true); }
                try
                {
                    if (PayloadBelongs(request, StorySongTransitionScene.IfceRef0176))
                        PrepareCustomChartCredit(request, scene);
                }
                catch (Exception error)
                {
                    Fail("custom replay chart credit preparation", error, true);
                    ReleaseChartCredit(request);
                }
            }
            else if (OwnedLoadingChartCredit.IsSupportedBuild())
            {
                try
                {
                    var payload = StorySongTransitionScene.IfceRef0176;
                    if (PayloadBelongs(request, payload) &&
                        OwnedLoadingChartCredit.FindOfficialSong(payload.IfceRef0070) is SongInfo officialSong)
                    {
                        request.ChartCredit = new OwnedReplayChartCredit(scene, officialSong);
                        if (scene.IfceRef0173())
                            request.ChartCredit.Prepare(StorySongTransitionScene.IfceRef0174());
                    }
                }
                catch (Exception error)
                {
                    Fail("official replay chart credit preparation", error, true);
                    ReleaseChartCredit(request);
                }
            }
            SafeLog("[ChartExt] original story challenge ready " +
                $"request={request.Id} scene={request.TargetSceneName}");
        }

        private static bool IsOriginalUnlinked(SongSelectScene scene)
        {
            // This is the state already calculated by the original encounter
            // widget, including unavailable-encounter fallback. Not card count.
            var remembrance = scene.songSelectRemembranceContainer;
            return remembrance != null && remembrance.freeplayContainer != null &&
                remembrance.freeplayContainer.gameObject.activeSelf;
        }

        internal static void OnSceneLoaded(string sceneName)
        {
            ReplayRequest request = _current;
            if (request is null)
                return;
            if (string.Equals(sceneName, request.SourceSceneName, StringComparison.Ordinal))
            {
                ClearRequest("source scene reloaded");
                return;
            }
            if (request.Returning)
                return;
            string operation = "scene index lookup";
            try
            {
                // Inspect only this newly loaded scene, once, while an owned
                // handoff exists. No global search or frame-by-frame scans.
                if (!TryGetLoadedScene(sceneName, out var loaded))
                    return;
                operation = "root list";
                var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
                loaded.GetRootGameObjects(roots);
                for (int i = 0; i < roots.Count; i++)
                {
                    var root = roots[i];
                    if (root == null)
                        continue;
                    operation = "GameScene component";
                    var game = root.GetComponentInChildren(Il2CppType.Of<GameScene>(), true);
                    if (game != null)
                    {
                        SetOwner(request, game, StoryReplayReturnSource.Game);
                        return;
                    }
                    operation = "ResultsScene component";
                    var results = root.GetComponentInChildren(Il2CppType.Of<ResultsScene>(), true);
                    if (results != null)
                    {
                        SetOwner(request, results, StoryReplayReturnSource.Results);
                        return;
                    }
                    operation = "exit scene component";
                    if (root.GetComponentInChildren(Il2CppType.Of<HubScene>(), true) != null ||
                        root.GetComponentInChildren(Il2CppType.Of<TimelineScene>(), true) != null)
                    {
                        ClearRequest("left owned replay chain");
                        return;
                    }
                }
            }
            catch (Exception error)
            {
                if (!request.OwnershipErrorLogged)
                {
                    request.OwnershipErrorLogged = true;
                    Fail("scene ownership: " + operation, error, true);
                }
            }
        }

        private static bool TryGetLoadedScene(string sceneName, out Scene loaded)
        {
            // The generated GetSceneByName wrapper uses a missing span API in
            // the current loader. Integer-indexed native calls avoid it.
            loaded = default;
            if (string.IsNullOrEmpty(sceneName))
                return false;
            bool found = false;
            int count = SceneManager.sceneCount;
            for (int i = 0; i < count; i++)
            {
                Scene candidate = SceneManager.GetSceneAt(i);
                if (!candidate.IsValid() || !candidate.isLoaded ||
                    !string.Equals(candidate.name, sceneName, StringComparison.Ordinal))
                    continue;
                if (found && loaded.handle != candidate.handle)
                    throw new InvalidOperationException("ambiguous loaded scene name");
                loaded = candidate;
                found = true;
            }
            return found;
        }

        internal static void OnSceneUnloaded(string sceneName)
        {
            ReplayRequest request = _current;
            if (request is null)
                return;
            if (string.Equals(sceneName, request.SourceSceneName, StringComparison.Ordinal))
            {
                request.BlockSource = false;
                SafeLog("[ChartExt] story replay source released " +
                    $"request={request.Id} scene={sceneName}");
            }
            if (string.Equals(sceneName, request.TargetSceneName, StringComparison.Ordinal))
            {
                ReleaseAppearance(request);
                request.CustomIntro?.Dispose();
                request.CustomIntro = null;
                request.Target = null;
            }
            if (string.Equals(sceneName, request.OwnerSceneName, StringComparison.Ordinal))
                request.Owner = null;
        }

        private static void SetOwner(
            ReplayRequest request, Component owner, StoryReplayReturnSource kind)
        {
            var incomingScene = owner.gameObject.scene;
            int incomingId = owner.GetInstanceID();
            if (request.Owner == owner && request.OwnerKind == kind &&
                request.OwnerInstanceId == incomingId &&
                request.OwnerSceneHandle == incomingScene.IdentityKey())
                return;
            bool verifiedGame = request.OwnerKind == StoryReplayReturnSource.Game &&
                request.OwnerPayloadVerified;
            // _xm copies the result payload before Results is loaded. _bM
            // later consumes it with _IKA before requesting the return scene.
            request.OwnerPayloadVerified = kind switch
            {
                StoryReplayReturnSource.Game => PayloadBelongs(request, GameScene.IfceRef0088),
                StoryReplayReturnSource.Results => verifiedGame &&
                    PayloadBelongs(request, ResultsScene.IfceRef0072),
                _ => false,
            };
            if (kind != StoryReplayReturnSource.Challenge &&
                !request.OwnerPayloadVerified)
                request.AssistActive = false;
            request.Owner = owner;
            request.OwnerPointer = owner.Pointer;
            request.OwnerKind = kind;
            request.OwnerInstanceId = owner.GetInstanceID();
            var scene = owner.gameObject.scene;
            request.OwnerSceneHandle = scene.IdentityKey();
            request.OwnerSceneName = scene.name;
            SafeLog("[ChartExt] story replay owner " +
                $"request={request.Id} kind={kind} scene={scene.name}");
        }

        private static bool IsLiveOwner(ReplayRequest request)
        {
            Component owner = request.Owner;
            if (owner == null || owner.GetInstanceID() != request.OwnerInstanceId)
                return false;
            var scene = owner.gameObject.scene;
            return scene.IsValid() && scene.isLoaded &&
                scene.IdentityKey() == request.OwnerSceneHandle;
        }

        internal static void Tick()
        {
            ReplayRequest request = _current;
            if (request?.CustomSource is not null)
            {
                try { AdvanceCustomIntro(request); }
                catch (Exception error)
                {
                    Fail("custom replay prepare/open", error);
                    if (ReferenceEquals(_current, request)) ClearRequest("custom replay preparation failed");
                }
                return;
            }
            if (request?.CustomIntro?.NeedsReturn == true && request.Target != null)
            {
                request.CustomIntro.Dispose();
                request.CustomIntro = null;
                request.Returning = true;
                try
                {
                    request.Core.IfceRef0134<StorySongTransitionScene, SongSelectScene>((IfceRef0086)2, null, null, null, null);
                }
                catch (Exception error)
                {
                    Fail("custom replay failed return", error, true);
                    ClearRequest("custom replay return submission failed");
                }
                return;
            }
            RefreshReadyCustomTitle(request);
            if (request?.DifficultyAppearance != null && request.OwnerKind == StoryReplayReturnSource.Challenge &&
                !request.Returning && IsLiveOwner(request))
            {
                try { request.DifficultyAppearance.RefreshRatings(); }
                catch (Exception error)
                {
                    var appearance = request.DifficultyAppearance;
                    request.DifficultyAppearance = null;
                    appearance.Dispose();
                    Fail("custom replay rating label", error, true);
                }
            }
            if (request?.ChartCredit != null && request.OwnerKind == StoryReplayReturnSource.Challenge &&
                !request.Returning)
            {
                try
                {
                    if (IsLiveOwner(request)) request.ChartCredit.Tick();
                }
                catch (Exception error)
                {
                    Fail("replay chart credit", error, true);
                    ReleaseChartCredit(request);
                }
            }
            if (request is null || !request.Unlinked || request.LabelApplied ||
                request.Returning || request.Target is null)
                return;
            try
            {
                var target = request.Target;
                if (target == null || !IsLiveOwner(request) ||
                    request.OwnerKind != StoryReplayReturnSource.Challenge)
                    return;
                if (target.mainActionButton == null)
                    return;
                target.mainActionButton.IfceRef0358(
                    Il2CppStr.TextParameters.Create(TextKey.PlayUpper));
                request.LabelApplied = true;
                SafeLog("[ChartExt] story replay unlinked manual start button " +
                    $"request={request.Id}");
            }
            catch (Exception error) { Fail("manual button", error); }
        }

        private static void RefreshReadyCustomTitle(ReplayRequest request)
        {
            if (request?.CustomSongName == null || request.ReadyTitleChecked || request.TitleFonts != null ||
                request.Returning || request.OwnerKind != StoryReplayReturnSource.Challenge) return;
            try
            {
                var target = request.Target;
                if (target == null || !target.IfceRef0173() || !IsLiveOwner(request)) return;
                request.ReadyTitleChecked = true;
                var payload = StorySongTransitionScene.IfceRef0176;
                if (!PayloadBelongs(request, payload)) return;
                request.TitleFonts = SongTitleFontFallback.ApplyReadyRehearsalTitle(target, payload.IfceRef0070.Id);
                if (request.TitleFonts != null) request.TitleOwner = target;
            }
            catch (Exception error)
            {
                request.ReadyTitleChecked = true;
                Fail("custom replay ready title", error, true);
            }
        }

        internal static bool TryHandleChallengePlay(IntPtr instance)
        {
            ReplayRequest request = _current;
            if (request is null || !request.Unlinked ||
                request.TargetPointer != instance || instance == IntPtr.Zero)
                return false;
            if (request.StartConsumed || request.Returning)
                return true;
            if (request.Target is null ||
                request.OwnerKind != StoryReplayReturnSource.Challenge)
                return false;
            bool gameHandoffStarted = false;
            try
            {
                if (!IsLiveOwner(request))
                    return false;
                if (request.StartConsumed || request.Returning)
                    return true;
                var target = request.Target;
                LogManualInput(request, target);
                // The original mouse callback gates on DisableInputEvents.
                // _uT is a skip window that can survive the end of the video.
                if (target.DisableInputEvents)
                    return true;
                IfceRef0064 payload = StorySongTransitionScene.IfceRef0176;
                if (!PayloadBelongs(request, payload))
                    return false;
                var state = IfceRef0012.IfceRef0043.IfceRef0044;
                if (state is null || target.dataAccess is null)
                    return false;
                ChartDifficultyFlag difficulty = StorySongTransitionScene.IfceRef0174();
                // The original _rP shows these tutorial/availability dialogs.
                // Let that complete native branch run instead of bypassing it.
                if ((difficulty == (ChartDifficultyFlag)4 &&
#if LAYER_CANVAS
                        state.IfceRef0157(TutorialFlagsV2.UltGameplayTutorialSeen)) ||
                    (difficulty == (ChartDifficultyFlag)8 &&
                        state.IfceRef0157(TutorialFlagsV2.FbdGameplayTutorialSeen)))
#else
                        state.IfceRef0157(TutorialFlags.UltGameplayTutorialSeen)) ||
                    (difficulty == (ChartDifficultyFlag)8 &&
                        state.IfceRef0157(TutorialFlags.FbdGameplayTutorialSeen)))
#endif
                    return false;
                if (difficulty == 0)
                    return false;
                // Copy the original assist-confirm preparation, with a local
                // read view instead of _foA/save. All gameplay stays native.
                SongInfo song = payload.IfceRef0070;
                StoryIdentifier story = payload.IfceRef0073;
                request.StartConsumed = true;
                request.AssistState = state.Pointer;
                request.AssistActive = true;
                payload.IfceRef0357(target.dataAccess, story);
                payload.IfceRef0147(song, difficulty);
                if (!PayloadBelongs(request, payload) ||
                    payload.IfceRef0071 != difficulty ||
                    !string.Equals(payload.IfceRef0075.SongId, song.BaseName,
                        StringComparison.Ordinal))
                    throw new InvalidOperationException("assist replay payload mismatch");
                StorySongTransitionScene.IfceRef0176 = payload;
                request.Difficulty = difficulty;
                SafeLog("[ChartExt] story replay per-play assist enabled " +
                    $"request={request.Id} savedAssistUnchanged=true");
                var audio = IfceRef0002.IfceRef0076.IfceRef0077;
                audio.IfceRef0080((IfceRef0002.IfceRef0081)5, (IfceRef0002.IfceRef0033.IfceRef0082)8);
                audio.IfceRef0078(target.IfceRef0097, 0.3);
                try
                {
                    gameHandoffStarted = true;
                    IfceRef0065.IfceRef0087<StorySongTransitionScene>(
                        target.dataAccess, state, ref payload, default);
                }
                finally
                {
                    // _wA consumes the original by-ref payload in its tail.
                    StorySongTransitionScene.IfceRef0176 = payload;
                }
                SafeLog("[ChartExt] story replay unlinked manual start submitted " +
                    $"request={request.Id} difficulty={difficulty}");
                return true;
            }
            catch (Exception error)
            {
                Fail("manual start", error);
                if (!gameHandoffStarted)
                    request.AssistActive = false;
                // Do not launch an alternative path after possible side effects.
                return request.StartConsumed;
            }
        }

        internal static bool TryHandleChallengeKey(IntPtr instance, int key)
        {
            // Complete original ready-state confirm/back branches. Keep the
            // original key handler for the video stage and all other keys.
            if (key != 1 && key != 2 && key != 60)
                return false;
            ReplayRequest request = _current;
            if (request is null || !request.Unlinked || instance == IntPtr.Zero ||
                request.TargetPointer != instance)
                return false;
            if (request.StartConsumed || request.Returning)
                return true;
            bool submitted = false;
            try
            {
                var target = request.Target;
                if (target is null || request.OwnerKind != StoryReplayReturnSource.Challenge ||
                    !IsLiveOwner(request) || !target.IfceRef0173() || target.DisableInputEvents)
                    return false;
                var hand = target.handSelectLayer;
                if (hand == null)
                    return false;
                if (hand.isActiveAndEnabled)
                    return true;
                submitted = true;
                if (key == 60)
                    target.IfceRef0359();
                else
                    target.IfceRef0360();
                return true;
            }
            catch (Exception error)
            {
                Fail("ready keyboard", error);
                return submitted;
            }
        }

        // Hot native getter path: no Unity access, scans, allocation or logging.
        internal static bool ShouldReadAssistForReplay(IntPtr state)
        {
            ReplayRequest request = _current;
            return request is not null && request.AssistActive &&
                request.Unlinked && state != IntPtr.Zero &&
                request.AssistState == state;
        }

        internal static void DisableAssistReadView()
        {
            ReplayRequest request = _current;
            if (request is not null)
                request.AssistActive = false;
        }

        private static void LogManualInput(
            ReplayRequest request, StorySongTransitionScene target)
        {
            if (request.InputLogged)
                return;
            request.InputLogged = true;
            // Diagnostic reads must never decide or interrupt the start path.
            try
            {
                SafeLog("[ChartExt] story replay manual input " +
                    $"request={request.Id} disabled={target.DisableInputEvents} " +
                    $"ready={target.IfceRef0173()} skipWindow={target.IfceRef0109}");
            }
            catch { }
        }

        internal static bool TryHandleResultsLeave(IntPtr instance)
        {
            ReplayRequest request = _current;
            if (!StoryReplayNativeRoutePatch.IsReady || request is null ||
                instance == IntPtr.Zero || request.OwnerPointer != instance ||
                request.OwnerKind != StoryReplayReturnSource.Results)
                return false;
            if (request.Returning)
                return true;
            bool claimed = false;
            try
            {
                if (!request.OwnerPayloadVerified || !IsLiveOwner(request) ||
                    request.Core is null)
                    return false;
                var results = new ResultsScene(instance);
                var audio = IfceRef0002.IfceRef0076.IfceRef0077;
                if (audio is null)
                    return false;
                if (!TryClaimReturn(request.Core.Pointer,
                        StoryReplayReturnSource.Results, out bool duplicate))
                    return false;
                claimed = true;
                if (duplicate)
                    return true;
                // Complete original ordinary-result return tail. The story
                // continuation in _bM is never entered for this owned replay.
                audio.IfceRef0078(results.IfceRef0079, 1.0);
                audio.IfceRef0080((IfceRef0002.IfceRef0081)6, (IfceRef0002.IfceRef0033.IfceRef0082)8);
                ResultsScene.IfceRef0361();
                StoryReplayNativeRoutePatch.ReturnResultsToSongSelect(
                    request.Core.Pointer);
                SafeLog("[ChartExt] story replay results leave submitted " +
                    $"request={request.Id}");
                return true;
            }
            catch (Exception error)
            {
                Fail("results leave", error, true);
                // Once claimed, neither the original story branch nor a
                // second scene transition can safely be started.
                return claimed || request.Returning;
            }
        }

        internal static bool TryClaimReturn(
            IntPtr core, StoryReplayReturnSource kind, out bool duplicate)
        {
            duplicate = false;
            ReplayRequest request = _current;
            if (request is null || request.Core is null ||
                request.Core.Pointer != core || request.OwnerKind != kind)
                return false;
            try
            {
                if (request.Returning)
                {
                    duplicate = true;
                    return true;
                }
                if (!IsLiveOwner(request))
                    return false;
                IfceRef0064 payload = kind switch
                {
                    StoryReplayReturnSource.Challenge => StorySongTransitionScene.IfceRef0176,
                    StoryReplayReturnSource.Game => GameScene.IfceRef0088,
                    _ => ResultsScene.IfceRef0072,
                };
                if (kind == StoryReplayReturnSource.Results &&
                    !request.OwnerPayloadVerified)
                    return false;
                if (!PayloadBelongs(request, payload) &&
                    !(kind == StoryReplayReturnSource.Results &&
                        IsOriginalConsumedResult(request, payload)))
                    return false;
                duplicate = request.Returning;
                request.Returning = true;
                // Original result processing is complete at this handoff.
                // Release the view before the menu can run Awake/Start.
                request.AssistActive = false;
                SafeLog("[ChartExt] story replay return to song select " +
                    $"request={request.Id} source={kind} duplicate={duplicate}");
                return true;
            }
            catch (Exception error)
            {
                Fail("return ownership", error);
                return false;
            }
        }

        private static bool IsOriginalConsumedResult(ReplayRequest request, IfceRef0064 payload)
        {
            // Match the original _IKA marker, including the retained song.
            // Never treat default/foreign results as an owned replay return.
            return payload.IfceRef0070.Id.Value == request.SongId &&
                payload.IfceRef0073.underlyingValue == 0 && payload.IfceRef0071 == 0 &&
                payload.IfceRef0075.StoryIdentifier.underlyingValue == 0 &&
                payload.IfceRef0075.SongId is null && payload.IfceRef0116.Value == 0 &&
                (int)payload.IfceRef0117 == 3 && (int)payload.IfceRef0126 == -1;
        }

        private static bool PayloadBelongs(ReplayRequest request, IfceRef0064 payload)
        {
            return payload.IfceRef0073.underlyingValue == request.StoryId &&
                payload.IfceRef0070.Id.Value == request.SongId && payload.IfceRef0071 != 0 &&
                (request.CustomSongName == null ||
                    (request.CustomGeneration == CustomSongRuntime.ValidatedGeneration &&
                     string.Equals(payload.IfceRef0070.BaseName, request.CustomSongName, StringComparison.Ordinal)));
        }

        private static bool TryFindStory(
            DataAccess access, string songName, out StoryIdentifier story)
        {
            story = default;
            Il2CppReferenceArray<StoryEntrySongPlayRequirement> entries =
                access.StoryDetails.orderedStoryEntrySongPlayRequirements;
            if (entries is null)
                return false;
            for (int i = 0; i < entries.Length; i++)
            {
                StoryEntrySongPlayRequirement entry = entries[i];
                if (!string.Equals(entry.SongId, songName, StringComparison.Ordinal))
                    continue;
                if (story.underlyingValue != 0 && story.underlyingValue !=
                    entry.StoryIdentifier.underlyingValue)
                    return false;
                story = entry.StoryIdentifier;
            }
            return story.underlyingValue != 0;
        }

        private static void ClearRequest(string reason)
        {
            ReplayRequest request = _current;
            if (request is not null)
                request.AssistActive = false;
            _current = null;
            if (request is not null)
            {
                UnsubscribeCustomScene(request);
                ReleaseAppearance(request);
                request.CustomIntro?.Dispose();
                request.CustomIntro = null;
                request.CustomSource = null;
                request.Target = null;
                request.Owner = null;
                request.Core = null;
                request.Loaded = null;
                SafeLog("[ChartExt] story replay request released " +
                    $"request={request.Id} reason={reason}");
            }
        }

        private static void ReleaseAppearance(ReplayRequest request)
        {
            ReleaseTitle(request);
            ReleaseChartCredit(request);
            var difficulty = request.DifficultyAppearance;
            request.DifficultyAppearance = null;
            try { difficulty?.Dispose(); }
            catch (Exception error) { Fail("custom replay difficulty disposal", error, true); }
        }

        private static void ReleaseTitle(ReplayRequest request)
        {
            var titleFonts = request.TitleFonts;
            request.TitleFonts = null;
            request.TitleOwner = null;
            titleFonts?.Dispose();
        }

        private static void ReleaseChartCredit(ReplayRequest request)
        {
            var credit = request.ChartCredit;
            request.ChartCredit = null;
            try { credit?.Dispose(); }
            catch (Exception error) { Fail("custom replay chart credit disposal", error, true); }
        }

        internal static void Reset()
        {
            ClearRequest("mod reset");
            _errors = 0;
            _skips = 0;
        }

        private static void Skip(string reason)
        {
            if (_skips++ < 8)
                SafeLog("[ChartExt] story replay skipped: " + reason);
        }

        private static void Fail(string stage, Exception error, bool includeStack = false)
        {
            if (_errors++ < 5)
            {
                try
                {
                    ChartExtMod.Log.Warning(
                        $"[ChartExt] original story transition {stage} failed: " +
                        (includeStack ? error.ToString() : error.Message));
                }
                catch { }
            }
        }

        private static void SafeLog(string message)
        {
            try { ChartExtMod.Log.Msg(message); }
            catch { }
        }
    }
}
