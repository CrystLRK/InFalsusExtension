using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using Il2CppStr;
using ButtonMode = IfceRef0140.IfceRef0234;
#else
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using Str;
using ButtonMode = IfceRef0144.IfceRef0234;
#endif

namespace InFalsusChartExt;

// Only runtime copies get our click handler. The native sidecar still owns
// the sprite states, tooltip, sound and collider of each button.
internal sealed class StorySkipMenu : IDisposable
{
    private readonly List<UIButton> _buttons = new();
    private readonly List<UIButton.IfceRef0399> _callbacks = new();
    private readonly StoryScene _scene;
    private readonly UIManager _ui;
    private readonly InputManager _input;
    private readonly StoryMenuContainer _menu;
    private readonly Constrained2D _expanded;
    private readonly Constrained2D _plate, _frame, _exit, _close, _hide;
    private readonly Vector2 _plateSize, _frameSize, _exitPosition;
    private readonly int _closeIndex;
    private readonly float _step;
    private readonly bool _video;
    private GameObject _root, _panel, _arrow, _closeSlot;
    private InputReceiver _receiver;
    private Constrained2D _skip;
    private bool _layoutChanged, _open, _animating;
    private Action _queued;
#if LAYER_CANVAS
    private UIButton _queuedButton;
#endif
    private int _language = -1;
    private Constrained2D _tip;

    internal bool HasFocus => _receiver != null && _input != null &&
#if LAYER_CANVAS
        _input.GetCurrentInputReceiverHead(true)?.Pointer == _receiver.Pointer && !_receiver.DisableInputEvents;
#else
        _input.GetCurrentInputReceiverHead()?.Pointer == _receiver.Pointer && !_receiver.DisableInputEvents;
#endif

    internal StorySkipMenu(StoryScene scene, bool video, Action confirm)
    {
        _scene = scene;
        _video = video;
        _ui = UIManager.IfceRef0236;
        _input = InputManager.Instance;
        _menu = scene.storyMenuContainer;
        _expanded = _menu.expandedMenuContainer;
        _plate = Child(_expanded.transform, "Backing");
        _frame = Child(_expanded.transform, "cornerbackets-9slice-40px-General");
        _exit = scene.quitButton.GetComponent<Constrained2D>();
        _hide = scene.hideUIButton.GetComponent<Constrained2D>();
        _close = scene.collapseMenuButton.GetComponent<Constrained2D>();
        _exitPosition = _exit.IfceRef0084;
        _closeIndex = _close.transform.GetSiblingIndex();
        _plateSize = _plate.IfceRef0001;
        _frameSize = _frame.IfceRef0001;
        _step = scene.settingsButton.GetComponent<Constrained2D>().IfceRef0084.x - _hide.IfceRef0084.x;
        if (_step <= 0 || _plateSize.x <= 0 || _frameSize.x <= 0 ||
            (!video && _close.transform.parent != _expanded.transform) ||
            _exit.transform.parent != _expanded.transform || _hide.transform.parent != _expanded.transform)
            throw new InvalidOperationException("Unrecognized story menu layout");
        try
        {
            if (video) BuildVideo(confirm);
            else BuildNormal(confirm);
        }
        catch { Dispose(); throw; }
    }

    private static Constrained2D Child(Transform parent, string name) =>
        parent.Find(name)?.GetComponent<Constrained2D>() ??
        throw new InvalidOperationException("Missing menu node " + name);

    private void BuildNormal(Action confirm)
    {
        _receiver = _scene;
        _root = Object.Instantiate(_scene.hideUIButton.gameObject, _expanded.transform, false);
        _root.name = "SkipStoryButton";
        _skip = SetupSkip(_root, _exitPosition, confirm);
        // Both native timelines write the arrow's offset. Translate its parent
        // once and keep the original animation target and local path intact.
        _layoutChanged = true;
        _closeSlot = new GameObject("StoryCollapseSlot");
        _closeSlot.layer = _expanded.gameObject.layer;
        _closeSlot.transform.SetParent(_expanded.transform, false);
        _closeSlot.transform.SetSiblingIndex(_closeIndex);
        var slot = _closeSlot.AddComponent<Constrained2D>();
        var layout = slot.constrained2DTransform;
        layout.transform = _closeSlot.transform;
        layout.anchor = new Vector2(.5f, .5f);
        layout.offset = new Vector2(-_step, 0);
        layout.renderableScale = Vector2.one;
        layout.color = Color.white;
        slot.constrained2DTransform = layout;
        _close.transform.SetParent(_closeSlot.transform, false);
        Resize(_plate, _frame, _plateSize, _frameSize, _step);
        _exit.IfceRef0394(_exitPosition.x - _step, _exitPosition.y);
        _root.SetActive(true);
        _animating = true;
    }

    private static void Resize(Constrained2D plate, Constrained2D frame, Vector2 plateSize,
        Vector2 frameSize, float delta)
    {
        float width = plateSize.x * .75f;
        if (width + delta <= 0) throw new InvalidOperationException("Invalid menu width");
        float ratio = (width + delta) / width;
        plate.IfceRef0107(new Vector2(plateSize.x * ratio, plateSize.y));
        frame.IfceRef0107(new Vector2(frameSize.x * ratio, frameSize.y));
    }

    private void BuildVideo(Action confirm)
    {
        // A separate root is required: StoryScene fades out the entire original
        // menu and disables its own receiver while the movie is running.
        _root = new GameObject("StoryVideoMenu");
        _root.SetActive(false);
        SceneManager.MoveGameObjectToScene(_root, _scene.gameObject.scene);
        _root.layer = _menu.gameObject.layer;
        var top = _root.AddComponent<Constrained2D>();
        var layout = top.constrained2DTransform;
        var source = _menu.self.constrained2DTransform;
        layout.sizeInPixels = source.sizeInPixels;
        layout.anchor = source.anchor;
        layout.offset = source.offset;
        layout.zPosition = source.zPosition;
        layout.parentAlignment = source.parentAlignment;
        layout.renderableScale = Vector2.one;
        layout.color = Color.white;
        layout.transform = _root.transform;
        top.constrained2DTransform = layout;
        // The concrete native receiver hides its own object in Awake and
        // releases input in OnDisable. Keep it on a separate leaf.
        var gate = new GameObject("StoryVideoInput");
        gate.transform.SetParent(_root.transform, false);
        _receiver = gate.AddComponent<UIModalStandalone>();
        _arrow = Object.Instantiate(_scene.expandMenuButton.gameObject, _root.transform, false);
        Place(_arrow, new Vector2(-.1f * _step, -.3f * _step));
        Register(_arrow, () => Expand(true));
        _panel = new GameObject("ExpandedMenuContainer");
        _panel.layer = _root.layer;
        _panel.transform.SetParent(_root.transform, false);
        var panel = _panel.AddComponent<Constrained2D>();
        var p = panel.constrained2DTransform;
        p.transform = _panel.transform;
        p.anchor = new Vector2(1, 1);
        p.sizeInPixels = Vector2.zero;
        p.offset = new Vector2(0, -.3f * _step);
        p.renderableScale = Vector2.one;
        p.color = Color.white;
        panel.constrained2DTransform = p;
        var plate = Object.Instantiate(_plate.gameObject, _panel.transform, false).GetComponent<Constrained2D>();
        var frame = Object.Instantiate(_frame.gameObject, _panel.transform, false).GetComponent<Constrained2D>();
        ResetStyle(plate, new Vector2(.75f, 1), .4f, Vector2.one);
        ResetStyle(frame, Vector2.one, 1f, new Vector2(3.08f, 1.1f));
        Resize(plate, frame, _plateSize, _frameSize, -2 * _step);
        var skip = Object.Instantiate(_scene.hideUIButton.gameObject, _panel.transform, false);
        _skip = SetupSkip(skip, new Vector2(-_step * .5f, _exitPosition.y), confirm);
        ResetStyle(_skip, Vector2.one, 1, Vector2.one);
        var collapse = Object.Instantiate(_scene.collapseMenuButton.gameObject, _panel.transform, false);
        Place(collapse, new Vector2(-1.3f * _step, 0));
        Register(collapse, () => Expand(false));
        Expand(false);
        _root.SetActive(true);
        gate.SetActive(true);
        _input.TakeInputControl(_receiver);
        if (!HasFocus) throw new InvalidOperationException("Video menu could not take input");
    }

    private static void ResetStyle(Constrained2D node, Vector2 scale, float opacity, Vector2 extra)
    {
        var style = node.constrained2DTransform;
        style.renderableScale = scale;
        style.typeSpecificExtraScale = extra;
        var color = style.color;
        color.a = opacity;
        style.color = color;
        node.constrained2DTransform = style;
        node.gameObject.SetActive(true);
    }

    private static void Place(GameObject button, Vector2 offset)
    {
        var node = button.GetComponent<Constrained2D>();
        ResetStyle(node, Vector2.one, 1, Vector2.one);
        node.IfceRef0246(Vector2.one);
        node.IfceRef0394(offset.x, offset.y);
    }

    private void Expand(bool show)
    {
        _arrow.SetActive(!show);
        _panel.SetActive(show);
    }

    private Constrained2D SetupSkip(GameObject copy, Vector2 position, Action confirm)
    {
        var node = copy.GetComponent<Constrained2D>();
        node.IfceRef0394(position.x, position.y);
        var donor = _scene.menuFastForwardButton.transform;
        foreach (var suffix in new[] { "", "-hover" })
        {
            var icon = Child(copy.transform, "icon-button-hideui" + suffix);
            var sprite = Child(donor, "icon-button-fastforward" + suffix);
            var layout = icon.constrained2DTransform;
            layout.renderableTargetMaterial = sprite.constrained2DTransform.renderableTargetMaterial;
            icon.constrained2DTransform = layout;
        }
        _tip = Child(copy.transform, "ToolTip/Label");
        _tip.GetComponent<MeshFilter>().sharedMesh = null;
        _tip.GetComponent<MeshRenderer>().sharedMaterial = null;
        UpdateText();
        Register(copy, confirm);
        return node;
    }

    private void UpdateText()
    {
        int language = ExtensionLocalization.CurrentLanguage;
        if (_language == language) return;
        _tip.constrained2DTransform.fastText.textParameters =
            TextParameters.CreateDirectString(StorySkipRuntime.Title(language));
        _language = language;
    }

    private void Register(GameObject copy, Action click)
    {
        var native = copy.GetComponent<UIButton>();
        native.ButtonCollider = copy.GetComponent<BoxCollider>();
        var visual = native.sideCar.TryCast<UIButtonSimpleStatesSideCar>();
        if (visual == null || visual.gameObject != copy || native.ButtonCollider == null ||
            native.ButtonCollider.gameObject != copy)
            throw new InvalidOperationException("Invalid native button clone");
#if LAYER_CANVAS
        native.flags |= UIButton.Flags.DoesConsumeTouchOnPress | UIButton.Flags.DoesHoverBlockOtherHover;
        var released = DelegateSupport.ConvertDelegate<UIButton.IfceRef0399>(new Action<UIButton>(sender =>
        {
            if (_queued != null || !Application.isFocused || !HasFocus || !native ||
                sender?.Pointer != native.Pointer || !copy.activeInHierarchy ||
                CoreScene.IfceRef0403?.LayerCanvasModal?.IfceRef0041 == true) return;
            _queuedButton = native;
            _queued = click;
        }));
#else
        var released = DelegateSupport.ConvertDelegate<UIButton.IfceRef0399>(
            new Action<UIButton>(_ => _queued = click));
#endif
        _callbacks.Add(released);
        native.IfceRef0400 = released;
        native.IfceRef0237((ButtonMode)1);
        _buttons.Add(native);
        _ui.IfceRef0238(native, _receiver);
        var registration = _ui.IfceRef0239[native.ButtonCollider];
        if (registration?.IfceRef0240?.Pointer != _receiver.Pointer ||
            registration.IfceRef0241?.Pointer != native.Pointer)
            throw new InvalidOperationException("Native story button registration failed");
    }

    internal void Tick()
    {
        if (!_video)
        {
            bool visible = _expanded.gameObject.activeInHierarchy;
            if (visible && (!_open || _animating || _menu.showAnimator.IfceRef0396 || _menu.hideAnimator.IfceRef0396))
            {
                var scale = _hide.IfceRef0168;
                _skip.IfceRef0051(scale.x, scale.y);
                _skip.IfceRef0108(_hide.IfceRef0011.a);
                _animating = _menu.showAnimator.IfceRef0396 || _menu.hideAnimator.IfceRef0396;
            }
            if (visible && !_open) UpdateText();
            _open = visible;
        }
        var click = _queued;
        _queued = null;
#if LAYER_CANVAS
        var button = _queuedButton;
        _queuedButton = null;
        if (click == null || !button || !button.gameObject.activeInHierarchy ||
            CoreScene.IfceRef0403?.LayerCanvasModal?.IfceRef0041 == true) return;
#endif
        if (click != null && HasFocus && Application.isFocused && (_video || _open))
            click();
    }

    internal void Close()
    {
        if (_video) Expand(false);
        else if (_expanded.gameObject.activeInHierarchy) _menu.IfceRef0395();
    }

    public void Dispose()
    {
        _queued = null;
#if LAYER_CANVAS
        _queuedButton = null;
#endif
        try
        {
            if (_root != null) _root.SetActive(false);
            foreach (var button in _buttons)
                if (button != null && _ui != null && UIManager.IfceRef0236?.Pointer == _ui.Pointer)
                {
                    button.IfceRef0400 = null;
                    _ui.IfceRef0242(button);
                }
        }
        finally
        {
            if (_root != null) Object.Destroy(_root);
            if (_layoutChanged && _expanded != null)
            {
                if (_closeSlot != null)
                {
                    if (_close != null && _close.transform.parent == _closeSlot.transform)
                    {
                        _close.transform.SetParent(_expanded.transform, false);
                        _close.transform.SetSiblingIndex(_closeIndex);
                    }
                    Object.Destroy(_closeSlot);
                }
                _plate.IfceRef0107(_plateSize);
                _frame.IfceRef0107(_frameSize);
                _exit.IfceRef0394(_exitPosition.x, _exitPosition.y);
            }
        }
    }
}
