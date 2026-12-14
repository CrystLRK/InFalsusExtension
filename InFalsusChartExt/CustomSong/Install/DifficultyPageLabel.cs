using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2Cppifapp.Game.UI.Common;
using Il2CppFastText.Data;
using Il2CppStr;
#elif BEPINEX
using ifapp.Game.UI.Common;
using FastText.Data;
using Str;
#endif

namespace InFalsusChartExt
{
    internal sealed class DifficultyPageLabel
    {
        private readonly Constrained2D _rating;
        private readonly Constrained2D _label;
        private readonly string _value;
        private readonly Color? _color;

        private DifficultyPageLabel(Constrained2D rating, Constrained2D label, string value, Color? color)
        {
            _rating = rating;
            _label = label;
            _value = value;
            _color = color;
        }

        internal bool Matches(Constrained2D rating, string value, Color? color) =>
            _label != null && _rating == rating && _value == value && _color == color;

        internal static DifficultyPageLabel Create(Constrained2D rating, string value, bool results, Color? color)
        {
            if (string.IsNullOrEmpty(value) || rating == null || rating.IfceRef0048 == null ||
                rating.IfceRef0035 != Constrained2DType.FastText || rating.transform.childCount != 0 ||
                rating.GetComponents<Component>().Length != 5)
                return null;

            var staging = new GameObject("IFCE Difficulty Caption Staging");
            GameObject clone = null;
            try
            {
                staging.SetActive(false);
                SceneManager.MoveGameObjectToScene(staging, rating.gameObject.scene);
                clone = Object.Instantiate(rating.gameObject, staging.transform, false);
                clone.name = "IFCE Difficulty Caption";
                clone.SetActive(false);
                var label = clone.GetComponent<Constrained2D>();
                var mesh = clone.GetComponent<MeshFilter>();
                var renderer = clone.GetComponent<MeshRenderer>();
                var text = label?.constrained2DTransform.fastText;
                if (text == null || text.gameObject != clone || mesh == null || renderer == null)
                    return null;

                mesh.sharedMesh = null;
                renderer.sharedMaterial = null;
                var layout = label.constrained2DTransform;
                layout.sizeInPixels = new Vector2(100, 100);
                layout.sizeInParentNormalized = Vector2.zero;
                layout.anchor = new Vector2(0.5f, 0.5f);
                layout.offset = new Vector2(results ? 72f : 24f, 0f);
                layout.zPosition = 0f;
                layout.parentAlignment = Constrained2DAlignment.Center;
                layout.renderableScale = Vector2.one;
                layout.color = color ?? Color.white;
                label.constrained2DTransform = layout;
                if (color.HasValue) text.SetTextColor(color.Value);
                text.SetAlignment(AlignmentOptions.Left);
                text.SetFontSize(results ? 3.8f : 2f);
                text.textParameters = TextParameters.CreateDirectString(value);
                // Keep the label beneath the actual number node so the native
                // parent's visibility and calculated opacity drive both.
                clone.transform.SetParent(rating.transform, false);
                clone.SetActive(true);
                float measured = label.IfceRef0050().x;
                float available = results ? 144f : 46f;
                if (measured > available)
                {
                    float scale = available / measured;
                    label.IfceRef0051(scale, scale);
                }
                var owned = new DifficultyPageLabel(rating, label, value, color);
                clone = null;
                return owned;
            }
            finally
            {
                if (clone != null)
                {
                    clone.SetActive(false);
                    Object.Destroy(clone);
                }
                Object.Destroy(staging);
            }
        }

        internal void Dispose()
        {
            if (_label == null) return;
            var owned = _label.gameObject;
            owned.SetActive(false);
            owned.transform.SetParent(null, false);
            Object.Destroy(owned);
        }
    }
}
