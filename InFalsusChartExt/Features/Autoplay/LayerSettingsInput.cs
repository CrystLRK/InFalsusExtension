#if LAYER_CANVAS
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.LayerCanvas;
using Il2CppLowiro.LayerCanvas;
#else
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.UI.LayerCanvas;
using Lowiro.LayerCanvas;
#endif
using UnityEngine;
using Key = UnityEngine.InputSystem.Key;
#if MELONLOADER
using Receiver = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasInputReceiver;
using Button = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasButton;
using ButtonFlags = IfceRef0446.IfceRef0425;
#else
using Receiver = ifapp.Game.UI.LayerCanvas.LayerCanvasInputReceiver;
using Button = ifapp.Game.UI.LayerCanvas.LayerCanvasButton;
using ButtonFlags = IfceRef0417.IfceRef0425;
#endif

namespace InFalsusChartExt;

// The settings component isn't an InputReceiver. Register hit targets with its
// own LayerCanvas so native focus, release, and modal priority remain in charge.
internal sealed class LayerSettingsInput : IDisposable
{
    private readonly LayerCanvasSettingsLayer _settings;
    private readonly Receiver _receiver;
    private readonly Camera _camera;
    private readonly SceneKey _scene;
    private readonly RuntimeCanvasUi.CanvasButton[] _targets;
    private GameObject[] _nodes = Array.Empty<GameObject>();
    private readonly RectTransform _panel;
    private bool _held;
    private int _edge = -1;
    private readonly Rect _viewport;
    private readonly int _width, _height;
    private readonly Matrix4x4 _projection, _cameraView, _canvasTransform;
    private readonly Vector2 _parentPosition, _parentScale;
    private readonly Vector2Int _resolution;
    private Receiver.IfceRef0442 _keys;
    private Receiver.IfceRef0430 _keySlot;
    private bool _registered, _disposed;
    private int _pending = -1, _hover = -1;
    private Color _baseColor;

    internal static LayerCanvasSettingsLayer Current => CoreScene.IfceRef0403?.layerCanvasSettingsLayer;
    internal static InputReceiver CurrentReceiver => Visible(Current) ? Pair(Current)?.Owner : null;
    internal static bool Visible(LayerCanvasSettingsLayer page)
    {
        if (page == null || !Application.isFocused || CoreScene.IfceRef0404 ||
            !page.isActiveAndEnabled || page.self == null || !page.self.isActiveAndEnabled ||
            (int)page.IfceRef0431 != 2 || page.IfceRef0426 != null) return false;
        var panel = page.gameplayPanel;
        var prompt = CoreScene.IfceRef0403?.LayerCanvasModal;
        return panel != null && panel.self != null && panel.self.isActiveAndEnabled &&
            (prompt == null || !prompt.IfceRef0041);
    }

    internal static bool Shared(InputReceiver owner) =>
        owner != null && owner.TryCast<Receiver>() != null;

    private static InputOwnershipPair Pair(LayerCanvasSettingsLayer page)
    {
        var input = InputManager.Instance;
        var stack = input?.inputOwnershipStack;
        var head = input?.inputOwnershipStackHead ?? -1;
        if (stack == null || head < 0 || head >= stack.Length) return null;
        var canvas = page.self.parentCanvas;
        if (canvas == null) return null;
        for (int i = head; i >= 0; i--)
        {
            var pair = stack[i];
            var receiver = pair?.Owner?.TryCast<Receiver>();
            if (receiver != null && receiver.layerCanvas?.Pointer == canvas.Pointer &&
                receiver.isActiveAndEnabled && !receiver.DisableInputEvents && pair.Camera != null)
                return pair;
        }
        return null;
    }

    internal static LayerSettingsInput Create(RuntimeCanvasUi.CanvasButton[] targets, RectTransform panel = null)
    {
        var page = Current;
        if (!Visible(page) || (targets != null && !panel)) return null;
        var pair = Pair(page);
        if (pair == null) return null;
        var surface = new LayerSettingsInput(page, pair, targets, panel);
        try
        {
            surface.Build();
            return surface;
        }
        catch { surface.Dispose(); throw; }
    }

    private LayerSettingsInput(LayerCanvasSettingsLayer page, InputOwnershipPair pair,
        RuntimeCanvasUi.CanvasButton[] targets, RectTransform panel)
    {
        _settings = page;
        _scene = page.gameObject.scene.IdentityKey();
        _receiver = pair.Owner.Cast<Receiver>();
        _camera = pair.Camera;
        _viewport = _camera.pixelRect;
        _projection = _camera.projectionMatrix;
        _cameraView = _camera.worldToCameraMatrix;
        _canvasTransform = _receiver.layerCanvas.transform.localToWorldMatrix;
        _parentPosition = page.self.Position;
        _parentScale = page.self.Scale;
        _resolution = _receiver.layerCanvas.GetDesignResolution();
        _width = Screen.width;
        _height = Screen.height;
        _targets = targets;
        _panel = panel;
    }

    internal bool IsCurrent => !_disposed && _settings != null && Current?.Pointer == _settings.Pointer &&
        Visible(_settings) && _settings.gameObject.scene.IdentityKey() == _scene &&
        (_targets == null || (_panel && _panel.gameObject.activeInHierarchy)) &&
        _receiver != null && _receiver.isActiveAndEnabled && !_receiver.DisableInputEvents &&
        _camera != null && _width == Screen.width && _height == Screen.height &&
        _viewport == _camera.pixelRect && _projection == _camera.projectionMatrix &&
        _resolution == _receiver.layerCanvas.GetDesignResolution() &&
        _parentPosition == _settings.self.Position && _parentScale == _settings.self.Scale &&
        _cameraView == _camera.worldToCameraMatrix && _canvasTransform == _receiver.layerCanvas.transform.localToWorldMatrix &&
        _settings.self.parentCanvas?.Pointer == _receiver.layerCanvas.Pointer;

    private bool Top => IsCurrent && InputManager.Instance?.GetCurrentInputReceiverHead(true)?.Pointer == _receiver.Pointer;
    internal bool ModalCurrent => _targets == null && Top;
    private bool Active => Top && !ReplayLibraryOverlay.OwnsClick;

    private bool OwnsNavigation()
    {
        if (_targets == null) return ModalCurrent;
        if (!Active) return false;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) return false;
        if (_held || _edge == Time.frameCount) return true;
        if (mouse.leftButton.isPressed && !mouse.leftButton.wasPressedThisFrame) return false;
        return RectTransformUtility.RectangleContainsScreenPoint(_panel, mouse.position.ReadValue(), null);
    }

    private void UpdateGesture()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse == null) { _held = false; return; }
        var left = mouse.leftButton;
        if (!_held && !left.wasPressedThisFrame) return;
        if (!Active) { _held = false; return; }
        if (left.wasPressedThisFrame)
            _held = RectTransformUtility.RectangleContainsScreenPoint(_panel, mouse.position.ReadValue(), null);
        if (_held && !left.isPressed)
        {
            _edge = Time.frameCount;
            _held = false;
        }
    }

    private Vector2 Project(Vector2 screen)
    {
        var t = _receiver.layerCanvas.transform;
        var ray = _camera.ScreenPointToRay(new Vector3(screen.x, screen.y, 0));
        var normal = t.forward;
        float denominator = Vector3.Dot(normal, ray.direction);
        if (Mathf.Abs(denominator) < 1e-6f) throw new InvalidOperationException("Settings projection is parallel");
        var world = ray.GetPoint(Vector3.Dot(t.position - ray.origin, normal) / denominator);
        var p = t.InverseTransformPoint(world);
        // Center anchor of the full-size settings group removes the half-resolution offset.
        var parent = _settings.self;
        var offset = parent.Position;
        var scale = parent.Scale;
        if (Mathf.Abs(scale.x * scale.y) < 1e-6f) throw new InvalidOperationException("Settings scale is zero");
        return new Vector2((p.x * _resolution.x - offset.x) / scale.x,
            (p.y * _resolution.y - offset.y) / scale.y);
    }

    private Rect ProjectBounds(RectTransform rect)
    {
        var bounds = rect.rect;
        Vector2 Corner(float x, float y) => Project(RectTransformUtility.WorldToScreenPoint(
            null, rect.TransformPoint(new Vector3(x, y))));
        var a = Corner(bounds.xMin, bounds.yMin);
        var b = Corner(bounds.xMax, bounds.yMax);
        var c = Corner(bounds.xMin, bounds.yMax);
        var d = Corner(bounds.xMax, bounds.yMin);
        var low = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
        var high = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
        if (!(high.x > low.x && high.y > low.y)) throw new InvalidOperationException("Invalid settings hit rectangle");
        return new Rect(low.x, low.y, high.x - low.x, high.y - low.y);
    }

    // Split the background at actual row boundaries. No interactive background
    // shares a button interior, regardless of the receiver's sibling hit order.
    private static List<Rect> Margins(Rect panel, Rect[] controls)
    {
        var rows = new List<float> { panel.yMin, panel.yMax };
        var sorted = (Rect[])controls.Clone();
        Array.Sort(sorted, (a, b) => a.xMin.CompareTo(b.xMin));
        foreach (var rect in sorted)
        {
            if (rect.yMin > panel.yMin && rect.yMin < panel.yMax) rows.Add(rect.yMin);
            if (rect.yMax > panel.yMin && rect.yMax < panel.yMax) rows.Add(rect.yMax);
        }
        rows.Sort();
        var result = new List<Rect>();
        void AddGap(float left, float right, float bottom, float top)
        {
            if (right <= left) return;
            for (int i = result.Count - 1; i >= 0; --i)
            {
                var last = result[i];
                if (last.xMin != left || last.width != right - left || last.yMax != bottom) continue;
                result[i] = new Rect(left, last.yMin, right - left, top - last.yMin);
                return;
            }
            result.Add(new Rect(left, bottom, right - left, top - bottom));
        }
        // Keep each outer edge as one receiver instead of cutting it at every row.
        float innerLeft = panel.xMin, innerRight = panel.xMax;
        if (sorted.Length != 0)
        {
            innerLeft = Math.Clamp(sorted[0].xMin, panel.xMin, panel.xMax);
            innerRight = innerLeft;
            foreach (var rect in sorted)
                innerRight = Math.Max(innerRight, Math.Min(rect.xMax, panel.xMax));
            AddGap(panel.xMin, innerLeft, panel.yMin, panel.yMax);
            AddGap(innerRight, panel.xMax, panel.yMin, panel.yMax);
        }
        for (int row = 1; row < rows.Count; row++)
        {
            float bottom = rows[row - 1], top = rows[row];
            if (top <= bottom) continue;
            float left = innerLeft;
            foreach (var rect in sorted)
            {
                if (rect.yMax <= bottom || rect.yMin >= top || rect.xMax <= left) continue;
                if (rect.xMin >= innerRight) break;
                AddGap(left, rect.xMin, bottom, top);
                left = Math.Max(left, rect.xMax);
            }
            AddGap(left, innerRight, bottom, top);
        }
        return result;
    }

    private void Build()
    {
        Rect panel;
        var controls = new Rect[_targets?.Length ?? 0];
        if (_targets != null)
        {
            Canvas.ForceUpdateCanvases();
            panel = ProjectBounds(_panel);
            for (int i = 0; i < controls.Length; ++i)
                controls[i] = ProjectBounds(_targets[i].Rect);
        }
        else
        {
            var low = Project(_viewport.min);
            var size = Project(_viewport.max) - low;
            if (!(size.x > 0 && size.y > 0)) throw new InvalidOperationException("Invalid modal viewport");
            panel = new Rect(low.x, low.y, size.x, size.y);
        }
        var margins = Margins(panel, controls);
        // Native filtering removes its own hit before restricting the remaining list.
        var allowed = new LayerGroup[margins.Count + controls.Length];
        _nodes = new GameObject[allowed.Length + 1];
        for (int i = 0; i < _nodes.Length; i++)
        {
            bool filter = i == allowed.Length;
            int index = filter ? -1 : i - margins.Count;
            var hit = filter ? panel : index < 0 ? margins[i] : controls[index];
            var item = _nodes[i] = new GameObject("IFCE Settings Input");
            item.SetActive(false);
            item.transform.SetParent(_settings.self.transform, false);
            item.transform.SetAsLastSibling();
            var group = item.AddComponent<LayerGroup>();
            group.scale = Vector2.one;
            group.pivot = new Vector2(.5f, .5f);
            group.parentAnchor = ParentAnchor.Center;
            group.opacity = 1;
            group.collisionBox = true;
            group.position = (hit.min + hit.max) * .5f;
            group.collisionRect = new Rect(0, 0, hit.width, hit.height);
            var button = item.AddComponent<Button>();
            const int press = 4, hover = 32, wheel = 256;
            button.flags = (ButtonFlags)(press | hover | wheel);
            button.button = (InputReceiverMouseButton)0;
            button.useVisualGroups = false;
            if (filter)
            {
                foreach (var own in allowed) button.IfceRef0443(own);
                item.SetActive(true);
                if (!_receiver.layerCanvas.IsValid(group.RegistrySlot))
                    throw new InvalidOperationException("Panel input filter did not register");
                continue;
            }
            allowed[i] = group;
            button.IfceRef0444 = DelegateSupport.ConvertDelegate<Button.IfceRef0445>(
                new Func<Button,Vector2,CurrentKeyboardModifiersState,bool>((_,_,_) =>
                    _targets == null ? ModalCurrent : Active));
            if (index >= 0)
            {
                button.IfceRef0423 = DelegateSupport.ConvertDelegate<Button.IfceRef0427>(new Action<Button>(b =>
                {
                    if (!_disposed && _hover == index && Active) _pending = index;
                }));
                button.IfceRef0435 = DelegateSupport.ConvertDelegate<Button.IfceRef0438>(new Action<Button,bool>((b, over) =>
                {
                    if (_disposed) return;
                    if (over && Active) Hover(index);
                    else if (_hover == index) Hover(-1);
                }));
                button.IfceRef0437 = DelegateSupport.ConvertDelegate<Button.IfceRef0439>(new Action<Button>(b =>
                {
                    if (_pending == index) _pending = -1;
                }));
            }
            item.SetActive(true);
            if (!_receiver.layerCanvas.IsValid(group.RegistrySlot))
                throw new InvalidOperationException("Settings input group did not register");
            if (i == 0) RegisterKeys(group.RegistrySlot);
        }
        InputManager.Instance.RequestLastMouseMoveReplay();
    }

    private void RegisterKeys(SlotHandle slot)
    {
        _keySlot = new Receiver.IfceRef0430 { IfceRef0436 = slot };
        _keys = new Receiver.IfceRef0442
        {
            IfceRef0433 = slot,
            IfceRef0422 = DelegateSupport.ConvertDelegate<Receiver.IfceRef0440>(
                new Func<Key,double,CurrentKeyboardModifiersState,Receiver.IfceRef0429>((key,_,_) =>
                    (Receiver.IfceRef0429)((_targets == null || key != Key.Escape) && OwnsNavigation() ? 1 : 0))),
            IfceRef0434 = DelegateSupport.ConvertDelegate<Receiver.IfceRef0441>(
                new Action<Key,double,CurrentKeyboardModifiersState>((_,_,_) => { })),
            IfceRef0424 = DelegateSupport.ConvertDelegate<Receiver.IfceRef0428>(
                new Func<Vector2,CurrentKeyboardModifiersState,Receiver.IfceRef0429>((_,_) => (Receiver.IfceRef0429)(OwnsNavigation() ? 1 : 0)))
        };
        _receiver.IfceRef0421(_keys);
        _registered = true;
    }

    private void Hover(int index)
    {
        if (index == _hover) return;
        if (_hover >= 0 && _targets[_hover].Label != null) _targets[_hover].Label.color = _baseColor;
        _hover = index;
        if (index < 0) return;
        var label = _targets[index].Label;
        _baseColor = label.color;
        label.color = new Color(.45f, .92f, 1f, 1f);
    }

    internal void RefreshHover()
    {
        if (_hover < 0 || _disposed) return;
        var label = _targets[_hover].Label;
        var active = new Color(.45f, .92f, 1f, 1f);
        if (label == null || label.color == active) return;
        _baseColor = label.color;
        label.color = active;
    }

    internal void Dispatch()
    {
        UpdateGesture();
        int index = _pending;
        _pending = -1;
        if (index >= 0 && Active && _targets[index].Rect.gameObject.activeInHierarchy)
            _targets[index].OnClick();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _held = false;
        _pending = -1;
        try
        {
            try { Hover(-1); } catch (Exception e) { ChartExtMod.Log.Warning("[Settings] " + e.Message); }
            if (_registered && _receiver != null) _receiver.IfceRef0432(_keySlot);
        }
        finally
        {
            _registered = false;
            _keys = null;
            foreach (var node in _nodes)
            {
                if (node == null) continue;
                try { node.SetActive(false); UnityEngine.Object.Destroy(node); }
                catch (Exception e) { ChartExtMod.Log.Warning("[Settings] " + e.Message); }
            }
        }
    }
}
#endif
