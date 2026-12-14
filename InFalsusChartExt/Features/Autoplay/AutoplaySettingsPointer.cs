using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.UI.Common;
using Il2Cppifapp.Game.UI.Settings;
using ButtonMode = Il2Cpp_m._dI;
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.UI.Common;
using ifapp.Game.UI.Settings;
using ButtonMode = _m._dI;
#endif

namespace InFalsusChartExt
{
    internal sealed class AutoplaySettingsButtonSideCar : UIButtonSideCar
    {
        internal RuntimeCanvasUi.CanvasButton Target;
        internal AutoplaySettingsPointer Surface;

        public AutoplaySettingsButtonSideCar(IntPtr pointer) : base(pointer) { }

        public override void _HVA(UIButton button)
        {
            if (button != null && (int)button._g == 5)
                Surface?.Queue(Target);
        }
    }

    internal sealed class AutoplaySettingsPointer : IDisposable
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";

        private sealed class Target
        {
            internal RuntimeCanvasUi.CanvasButton Canvas;
            internal UIButton Native;
            internal BoxCollider Shape;
        }

        private static bool _registered;
        private readonly UiSettingGameplayPanel _owner;
        private readonly Camera _camera;
        private readonly InputManager _input;
        private readonly UIManager _ui;
        private readonly Target[] _targets;
        private GameObject _root;
        private RuntimeCanvasUi.CanvasButton _pending;
        private int _width, _height;
        private Rect _viewport;
        private Matrix4x4 _projection;
        private int _clickFrame = -1;

        internal static bool SupportsCurrentProfile =>
            BuildProfile.Current.CoreAbiValidated &&
            string.Equals(BuildProfile.Current.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(BuildProfile.Current.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);

        internal bool IsCurrent => _root != null && _owner != null && _owner.gameObject.activeInHierarchy &&
            _input != null && InputManager.Instance?.Pointer == _input.Pointer &&
            _camera != null && _input.camera2d?.Pointer == _camera.Pointer &&
            _ui != null && UIManager._sjb?.Pointer == _ui.Pointer;

        private bool CanReceive => IsCurrent && Application.isFocused && !_owner.DisableInputEvents &&
            _input.GetCurrentInputReceiverHead()?.Pointer == _owner.Pointer &&
            !ReplayLibraryOverlay.OwnsClick;

        private AutoplaySettingsPointer(UiSettingGameplayPanel owner, InputManager input, UIManager ui, Camera camera,
            int targetCount)
        {
            _owner = owner;
            _input = input;
            _ui = ui;
            _camera = camera;
            _targets = new Target[targetCount];
        }

        internal static AutoplaySettingsPointer TryCreate(UiSettingGameplayPanel owner,
            RuntimeCanvasUi.CanvasButton[] buttons)
        {
            var input = InputManager.Instance;
            var ui = UIManager._sjb;
            var camera = input?.camera2d;
            if (!SupportsCurrentProfile || !Application.isFocused || owner == null || ui == null || camera == null ||
                input.GetCurrentInputReceiverHead()?.Pointer != owner.Pointer)
                return null;
            var sample = owner.resetDefaultsButton?.ButtonCollider;
            if (sample == null || (InputManager.LayerMask & (1 << sample.gameObject.layer)) == 0)
                throw new InvalidOperationException("Gameplay settings has no collider on the input camera's raycast layer.");

            if (!_registered)
            {
#if MELONLOADER
                MelonInputRegistration.Register<AutoplaySettingsButtonSideCar>();
#else
                ClassInjector.RegisterTypeInIl2Cpp<AutoplaySettingsButtonSideCar>();
#endif
                _registered = true;
            }

            var surface = new AutoplaySettingsPointer(owner, input, ui, camera, buttons.Length);
            bool accepted = false;
            try
            {
                surface._root = new GameObject("IFCE Autoplay Settings Input");
                surface._root.transform.SetParent(camera.transform, false);
                for (int i = 0; i < buttons.Length; i++)
                    surface.Create(i, buttons[i], sample.gameObject.layer);
                surface.RefreshProjection();
                accepted = true;
                return surface;
            }
            finally
            {
                if (!accepted)
                    surface.Dispose();
            }
        }

        private void Create(int index, RuntimeCanvasUi.CanvasButton target, int layer)
        {
            var item = new GameObject("Settings Button Input");
            item.SetActive(false);
            item.layer = layer;
            item.transform.SetParent(_root.transform, false);
            var native = item.AddComponent<UIButton>();
            var controller = item.GetComponent<Constrained2D>();
            var shape = item.GetComponent<BoxCollider>();
            var sideCar = item.AddComponent<AutoplaySettingsButtonSideCar>();
            if (controller == null || shape == null || sideCar == null || !HasDispatch(sideCar))
                throw new InvalidOperationException("The native settings click control cannot be created.");
            controller.enabled = false;
            shape.enabled = false;
            sideCar.Target = target;
            sideCar.Surface = this;
            native.sideCar = sideCar;
            native.flags = UIButton.Flags.DoesConsumeTouchOnPress | UIButton.Flags.DoesHoverBlockOtherHover |
                UIButton.Flags.CanCauseCursorHover;
            item.SetActive(true);
            if (native.ButtonCollider?.Pointer != shape.Pointer)
                throw new InvalidOperationException("The native settings button selected an unexpected collider.");
            native._dSA((ButtonMode)1);
            _targets[index] = new Target { Canvas = target, Native = native, Shape = shape };
            _ui._mtA(native, _owner);
            var registered = _ui._Sjb[shape];
            if (registered?._Ojb?.Pointer != _owner.Pointer || registered._ojb?.Pointer != native.Pointer)
                throw new InvalidOperationException("The native settings button did not register with its page.");
        }

        private static bool HasDispatch(AutoplaySettingsButtonSideCar sideCar)
        {
            var original = IL2CPP.il2cpp_class_get_method_from_name(
                Il2CppClassPointerStore<UIButtonSideCar>.NativeClassPtr, "_HVA", 1);
            var actualType = IL2CPP.il2cpp_object_get_class(sideCar.Pointer);
            var replacement = IL2CPP.il2cpp_class_get_method_from_name(actualType, "_HVA", 1);
            return original != IntPtr.Zero && replacement != IntPtr.Zero && replacement != original &&
                IL2CPP.il2cpp_object_get_virtual_method(sideCar.Pointer, original) == replacement;
        }

        internal void RefreshProjection()
        {
            var viewport = _camera.pixelRect;
            var projection = _camera.projectionMatrix;
            int width = Screen.width;
            int height = Screen.height;
            if (_width == width && _height == height && _viewport == viewport && _projection == projection)
                return;
            _width = width;
            _height = height;
            _viewport = viewport;
            _projection = projection;
            Canvas.ForceUpdateCanvases();

            float near = _camera.nearClipPlane;
            float depth = near + Mathf.Min(.05f, (_camera.farClipPlane - near) * .1f);
            if (!(depth > near))
                throw new InvalidOperationException("The input camera does not have room for the settings hit targets.");
            float thickness = (depth - near) * .25f;

            foreach (var target in _targets)
            {
                var rect = target.Canvas.Rect;
                Rect bounds = rect.rect;
                var low = RectTransformUtility.WorldToScreenPoint(null,
                    rect.TransformPoint(new Vector3(bounds.xMin, bounds.yMin)));
                var high = RectTransformUtility.WorldToScreenPoint(null,
                    rect.TransformPoint(new Vector3(bounds.xMax, bounds.yMax)));
                var start = ToLocal(low, depth);
                var end = ToLocal(high, depth);
                var size = end - start;
                if (!(size.x > 0 && size.y > 0))
                    throw new InvalidOperationException("An Autoplay button has no screen area.");
                target.Shape.transform.localPosition = (start + end) * .5f;
                target.Shape.size = new Vector3(size.x, size.y, thickness);
                target.Shape.enabled = true;
            }
            Physics.SyncTransforms();
            foreach (var target in _targets)
            {
                var center = _camera.WorldToScreenPoint(target.Shape.transform.position);
                var ray = _camera.ScreenPointToRay(center);
                if (!target.Shape.Raycast(ray, out _, depth + thickness))
                    throw new InvalidOperationException("An Autoplay button could not be hit from the game input camera.");
            }
            _input.RequestLastMouseMoveReplay();
        }

        private Vector3 ToLocal(Vector2 point, float depth) => _camera.transform.InverseTransformPoint(
            _camera.ScreenToWorldPoint(new Vector3(point.x, point.y, depth)));

        internal void Queue(RuntimeCanvasUi.CanvasButton target)
        {
            if (target != null && _clickFrame != Time.frameCount && CanReceive)
            {
                _pending = target;
                _clickFrame = Time.frameCount;
            }
        }

        internal void Dispatch()
        {
            var target = _pending;
            _pending = null;
            if (target != null && CanReceive)
                target.OnClick();
        }

        public void Dispose()
        {
            _pending = null;
            var root = _root;
            _root = null;
            if (root == null)
                return;
            root.SetActive(false);
            try
            {
                if (_ui != null && UIManager._sjb?.Pointer == _ui.Pointer)
                    foreach (var target in _targets)
                        if (target?.Native != null)
                            _ui._ktA(target.Native);
            }
            finally { UnityEngine.Object.Destroy(root); }
        }
    }
}
