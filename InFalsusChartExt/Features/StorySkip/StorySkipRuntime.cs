using System;
using Il2CppInterop.Runtime;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI;
using Il2Cppifapp.Game.UI.Common;
using Il2CppStr;
using ModalIcon = IfceRef0140.IfceRef0141;
#else
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.UI;
using ifapp.Game.UI.Common;
using Str;
using ModalIcon = IfceRef0144.IfceRef0141;
#endif

namespace InFalsusChartExt;

internal sealed class StorySkipRuntime : IDisposable
{
    private static StorySkipRuntime _current;
#if !LAYER_CANVAS
    private static bool _checkScene;
#endif
    private readonly StoryScene _scene;
    private readonly C2DVideoPlayer _movie, _intro;
    private StorySkipMenu _normal, _video;
    private C2DVideoPlayer _playing;
    private UiModal _prompt;
    private int _promptId;
#if !LAYER_CANVAS
    private Il2CppSystem.Action<UiModal> _cancel, _confirm;
#endif
    private bool _afterIntro, _videoFailed;
    private float _deadline;

    internal static string Title(int language) => language switch
    {
        0 => "跳过剧情", 1 => "跳過劇情", 3 => "スキップ", 4 => "건너뛰기", _ => "Skip Story"
    };

    private static string Message(int language) => language switch
    {
        0 => "跳过本段剧情和视频？遇到选项时将暂停。",
        1 => "跳過本段劇情和影片？遇到選項時將暫停。",
        3 => "このパートの物語と映像をスキップしますか？選択肢で停止します。",
        4 => "이 구간의 스토리와 영상을 건너뛸까요? 선택지가 나오면 멈춥니다.",
        _ => "Skip this story segment and its videos? Skipping stops at choices."
    };

    private StorySkipRuntime(StoryScene scene)
    {
        _scene = scene;
        _movie = scene.c2dVideoPlayer;
        _intro = scene.introC2dVideoPlayer?.introC2dVideoPlayer;
        _normal = new StorySkipMenu(scene, false, () => Ask(null));
    }

    internal static void SceneChanged()
    {
#if !LAYER_CANVAS
        _checkScene = true;
#endif
    }

    internal static void LateTick()
#if LAYER_CANVAS
    { return; }
#else
    {
        if (!_checkScene && _current == null) return;
        try
        {
            if (_checkScene)
            {
                _checkScene = false;
                var scene = StoryScene.IfceRef0386;
                if (_current != null && (scene == null || _current._scene == null ||
                    scene.Pointer != _current._scene.Pointer)) Shutdown();
                if (_current == null && scene != null && scene.gameObject.scene.isLoaded &&
                    BuildProfile.Current.CoreAbiValidated)
                {
                    _current = new StorySkipRuntime(scene);
                    ChartExtMod.Log.Msg("[StorySkip] registered in expanded menu");
                }
            }
            if (_current == null) return;
            if (_current._scene == null) { Shutdown(); return; }
            _current.Update();
        }
        catch (Exception e)
        {
            Shutdown();
            ChartExtMod.Log.Warning("[StorySkip] unavailable: " + e);
        }
    }
#endif

    internal static void Shutdown()
    {
        var previous = _current;
        _current = null;
#if !LAYER_CANVAS
        _checkScene = false;
#endif
        try { previous?.Dispose(); }
        catch (Exception e) { ChartExtMod.Log.Warning("[StorySkip] cleanup: " + e.Message); }
    }

    private static bool Playing(C2DVideoPlayer player) => player != null && (int)player.IfceRef0397 == 4;

    private void Update()
    {
        // Do not detect videos by scanning the scene: songs and background
        // entities can own other, unrelated players.
        var playing = Playing(_intro) ? _intro : Playing(_movie) ? _movie : null;
        if (_prompt != null && !_prompt.IfceRef0041) ClearPrompt();
        if (_playing != playing)
        {
            if (_prompt != null) Dismiss();
            _video?.Dispose();
            _video = null;
            _playing = playing;
            _videoFailed = false;
        }
        if (_playing != null)
        {
#if LAYER_CANVAS
            if (_video == null && !_videoFailed && InputManager.Instance?.GetCurrentInputReceiverHead(false)?.Pointer == _scene.Pointer)
#else
            if (_video == null && !_videoFailed && InputManager.Instance?.GetCurrentInputReceiverHead()?.Pointer == _scene.Pointer)
#endif
            {
                try { _video = new StorySkipMenu(_scene, true, () => Ask(_playing)); }
                catch (Exception e)
                {
                    _videoFailed = true;
                    ChartExtMod.Log.Warning("[StorySkip] video controls unavailable: " + e);
                }
            }
            _video?.Tick();
            return;
        }
        if (_afterIntro)
        {
            if (Time.realtimeSinceStartup > _deadline || _scene.IfceRef0391 || _scene.IfceRef0392)
                _afterIntro = false;
            else if (_normal.HasFocus && _scene.IfceRef0387 != null)
            {
                _afterIntro = false;
                Submit();
            }
        }
        _normal.Tick();
    }

    private void Ask(C2DVideoPlayer movie)
#if LAYER_CANVAS
    { return; }
#else
    {
        if (_prompt != null || _afterIntro || _scene.IfceRef0392 || _scene.IfceRef0391 ||
            _scene.IfceRef0387?.HasChoiceLayerOpen == true || _scene.IfceRef0390 > 0) return;
        if (movie == null && _scene.IfceRef0387 == null) return;
        var modal = CoreScene.IfceRef0084?.UiModal;
        if (modal == null || modal.IfceRef0041) return;
        var source = _scene.IfceRef0387;
        int language = ExtensionLocalization.CurrentLanguage;
        int id = ++_promptId;
        _cancel = Callback(id, m => Finish(m, false));
        _confirm = Callback(id, m => Finish(m, _playing == movie &&
            _scene.IfceRef0387?.Pointer == source?.Pointer));
        _prompt = modal;
        modal.IfceRef0393(TextParameters.CreateDirectString(Title(language)),
            TextParameters.CreateDirectString(Message(language)), (ModalIcon)1, (ModalIcon)6,
            Strings.Key.Cancel, Strings.Key.Modal_ButtonTextOk, _cancel, _confirm, false);
    }
#endif

    private Il2CppSystem.Action<UiModal> Callback(int id, Action<UiModal> action) =>
        DelegateSupport.ConvertDelegate<Il2CppSystem.Action<UiModal>>(new Action<UiModal>(m =>
        {
            if (_current != this || _scene == null || m == null || _prompt != m || _promptId != id) return;
            try { action(m); }
            catch (Exception e) { ChartExtMod.Log.Warning("[StorySkip] confirmation: " + e); }
        }));

    private void Finish(UiModal modal, bool accepted)
    {
        ClearPrompt();
#if LAYER_CANVAS
        modal.IfceRef0414();
#else
        modal.IfceRef0156();
#endif
        if (!accepted || _scene.IfceRef0387?.HasChoiceLayerOpen == true ||
            _scene.IfceRef0392 || _scene.IfceRef0391 || _scene.IfceRef0390 > 0) return;
        if (_playing != null)
        {
            if (!Playing(_playing)) return;
            // Signal the native end state. The two original coroutines own
            // player cleanup, audio shutdown and the handoff to the story.
            bool intro = _playing == _intro;
            if (!intro && !Submit()) return;
            _playing.IfceRef0398();
            if (intro)
            {
                _deadline = Time.realtimeSinceStartup + 15;
                _afterIntro = true;
            }
            _video.Close();
            return;
        }
        if (Submit()) _normal.Close();
    }

    private bool Submit()
    {
        if (StorySkipBoundary.Submit(_scene, _scene.IfceRef0387)) return true;
        ChartExtMod.Log.Warning("[StorySkip] no safe range available, leaving progression to StoryScene");
        return false;
    }

    private void ClearPrompt()
    {
        _prompt = null;
#if !LAYER_CANVAS
        _cancel = _confirm = null;
#endif
    }

    private void Dismiss()
    {
        var modal = _prompt;
        ClearPrompt();
        if (modal != null && modal.IfceRef0041 &&
#if LAYER_CANVAS
            InputManager.Instance?.GetCurrentInputReceiverHead(false)?.Pointer == modal.Pointer)
            modal.IfceRef0414();
#else
            InputManager.Instance?.GetCurrentInputReceiverHead()?.Pointer == modal.Pointer)
            modal.IfceRef0156();
#endif
    }

    public void Dispose()
    {
        try { Dismiss(); }
        finally
        {
            try { _video?.Dispose(); }
            finally { _normal?.Dispose(); }
        }
    }
}
