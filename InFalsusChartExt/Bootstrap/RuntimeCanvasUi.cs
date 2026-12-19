using System;
using UnityEngine;
using UnityEngine.UI;
using Mouse = UnityEngine.InputSystem.Mouse;

namespace InFalsusChartExt
{
    /// <summary>
    /// Minimal runtime Canvas UI used above the game's own UI. IMGUI can be
    /// covered by the game's ScreenSpaceOverlay canvases in this build.
    /// </summary>
    internal static class RuntimeCanvasUi
    {
        internal static Canvas CreateCanvas(
            string name,
            int sortingOrder)
        {
            var root = new GameObject(name);
            try { return InitializeCanvas(root, sortingOrder); }
            catch
            {
                UnityEngine.Object.Destroy(root);
                throw;
            }
        }

        private static Canvas InitializeCanvas(GameObject root, int sortingOrder)
        {
            UnityEngine.Object.DontDestroyOnLoad(root);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution =
                new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform rect = EnsureRect(root);
            rect.sizeDelta = new Vector2(
                Math.Max(1, Screen.width),
                Math.Max(1, Screen.height));
            rect.localScale = Vector3.one;
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;
            group.interactable = false;
            return canvas;
        }

        internal static RectTransform CreatePanel(
            Transform parent,
            Vector2 size,
            Vector2 position,
            Color color,
            Vector2? anchor = null,
            Vector2? pivot = null)
        {
            var go = new GameObject("Panel");
            var image = go.AddComponent<Image>();
            var rect = EnsureRect(go);
            rect.SetParent(parent, false);
            Vector2 at = anchor ?? new Vector2(0f, 1f);
            rect.anchorMin = at;
            rect.anchorMax = at;
            rect.pivot = pivot ?? at;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            image.color = color;
            image.raycastTarget = true;
            return rect;
        }

        internal static RectTransform CreateFullScreenPanel(
            Transform parent,
            Color color)
        {
            var go = new GameObject("FullScreen");
            var image = go.AddComponent<Image>();
            var rect = EnsureRect(go);
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            image.color = color;
            image.raycastTarget = true;
            return rect;
        }

        internal static Text CreateCenteredText(
            Transform parent,
            string value,
            int fontSize,
            Vector2 size,
            float y,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text");
            var text = go.AddComponent<Text>();
            var rect = EnsureRect(go);
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(0f, y);
            text.font = SharedFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = value ?? string.Empty;
            text.raycastTarget = false;
            return text;
        }

        internal static Text CreateText(
            Transform parent,
            string value,
            int fontSize,
            Vector2 size,
            Vector2 position,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var go = new GameObject("Text");
            var text = go.AddComponent<Text>();
            var rect = EnsureRect(go);
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            text.font = SharedFont;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.text = value ?? string.Empty;
            text.raycastTarget = false;
            return text;
        }

        internal static CanvasButton CreateButton(
            Transform parent,
            string label,
            Vector2 size,
            Vector2 position,
            Action onClick)
        {
            var go = new GameObject("Button");
            var image = go.AddComponent<Image>();
            var rect = EnsureRect(go);
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            image.color = new Color(
                0.16f, 0.16f, 0.16f, 0.96f);

            Text text = CreateText(
                go.transform,
                label,
                16,
                size,
                Vector2.zero,
                TextAnchor.MiddleCenter);
            RectTransform textRect =
                text.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            return new CanvasButton
            {
                Rect = rect,
                Label = text,
                OnClick = onClick,
            };
        }

        private static Font _shared;
        private static bool _warned;
        internal static Font SharedFont
        {
            get
            {
                if (_shared != null) return _shared;
                // The single-name OS factory throws in the current IL2CPP interop.
                foreach (var name in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
                {
                    try
                    {
                        _shared = Resources.GetBuiltinResource<Font>(name);
                        if (_shared != null) return _shared;
                    }
                    catch { }
                }
                if (!_warned)
                {
                    _warned = true;
                    ChartExtMod.Log?.Warning("[Fonts] Built-in UI font unavailable.");
                }
                return null;
            }
        }

        internal static void SetLabel(Text label, string value)
        {
            if (label == null) return;
            var font = SharedFont;
            if (font != null && label.font != font) label.font = font;
            label.text = value ?? string.Empty;
        }

        private static RectTransform EnsureRect(GameObject go)
        {
            RectTransform rect =
                go.GetComponent<RectTransform>();
            if (rect is null)
                rect = go.AddComponent<RectTransform>();
            return rect;
        }

        internal sealed class CanvasButton
        {
            internal RectTransform Rect;
            internal Text Label;
            internal Action OnClick;
        }

        internal static bool TryReadClick(out Vector2 position)
        {
            try
            {
                var mouse = Mouse.current;
                if (mouse is not null && mouse.leftButton.wasPressedThisFrame)
                {
                    position = mouse.position.ReadValue();
                    return true;
                }
            }
            catch { }

            try
            {
                if (UnityEngine.Input.GetMouseButtonDown(0))
                {
                    position = UnityEngine.Input.mousePosition;
                    return true;
                }
            }
            catch { }

            position = default;
            return false;
        }

        internal static bool Contains(CanvasButton button, Vector2 position) =>
            button?.Rect != null && button.Rect.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(button.Rect, position, null);

        internal static bool PrimaryClickInFlight()
        {
            try
            {
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    var button = mouse.leftButton;
                    return button.isPressed || button.wasPressedThisFrame || button.wasReleasedThisFrame;
                }
            }
            catch { }

            try
            {
                return Input.GetMouseButton(0) || Input.GetMouseButtonDown(0) || Input.GetMouseButtonUp(0);
            }
            catch { return false; }
        }
    }
}
