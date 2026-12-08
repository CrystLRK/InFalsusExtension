using System;
using InFalsusChartExt.CustomSong.Discovery;
using UnityEngine;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2CppFastText.Data;
using Il2Cppifapp.Game.UI.Common;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2CppStr;
using TransitionLayer = Il2Cpp.SongTransitionLayer;
using Text = Il2CppFastText.FastText;
#elif BEPINEX
using FastText.Data;
using ifapp.Game.UI.Common;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using Str;
using TransitionLayer = global::SongTransitionLayer;
using Text = FastText.FastText;
#endif

namespace InFalsusChartExt
{
    internal sealed class OwnedLoadingChartCredit
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private const int Idle = 0;
        private const int Entering = 1;
        private const int Showing = 2;
        private const int Leaving = 3;

        private static OwnedLoadingChartCredit _current;
        private static bool _reportedFailure;

        private readonly long _requestId;
        private readonly ushort _songId;
        private readonly ChartDifficultyFlag _difficulty;
        private readonly string _baseName;
        private readonly TransitionLayer _layer;
        private readonly Constrained2D _donor;
        private readonly Constrained2D _container;
        private readonly Constrained2D _backing;
        private readonly Constrained2D _label;
        private readonly Constrained2D _value;
        private readonly float _backingWidth;
        private readonly float _labelPadding;
        private readonly float _valuePadding;
        private string _caption;
        private string _author;
        private int _phase;
        private bool _labelFitted, _valueFitted;
        private bool _completed;

        private OwnedLoadingChartCredit(CustomChartLaunchRequest request, TransitionLayer layer,
            Constrained2D donor, Constrained2D container, Constrained2D backing,
            Constrained2D label, Constrained2D value, string caption, string author)
        {
            _requestId = request.Id;
            _songId = request.Chart.Song.RuntimeSongId;
            _difficulty = request.Chart.Difficulty;
            _baseName = request.Chart.Song.BaseName;
            _layer = layer;
            _donor = donor;
            _container = container;
            _backing = backing;
            _label = label;
            _value = value;
            _caption = caption;
            _author = author;
            _backingWidth = backing._a.x;
            _labelPadding = Math.Abs(label.constrained2DTransform.offset.x);
            _valuePadding = Math.Abs(value.constrained2DTransform.offset.x);
        }

        internal static void Begin(TransitionLayer layer, CustomChartLaunchRequest request)
        {
            Clear();
            try
            {
                var build = BuildProfile.Current;
                if (!string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase) ||
                    layer == null || (int)layer._A != Idle ||
                    request.Phase != CustomChartLaunchPhase.Submitted)
                    return;

                var (language, caption) = GetLanguage((int)Strings.GetCurrentLocalization());
                string author = request.Chart.ChartDesigner(language);
                if (string.IsNullOrWhiteSpace(author))
                    return;

                // The authored credit is a single line. Parse and preserve the existing author metadata.
                author = author.Trim().Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
                _current = Create(layer, request, caption, author);
            }
            catch (Exception error)
            {
                Report(error);
            }
        }

        internal static (int language, string caption) GetLanguage(int localization) =>
            localization switch
            {
                2 => (3, "譜面制作者"),
                3 => (4, "채보 제작자"),
                4 => (1, "譜師"),
                5 => (0, "谱师"),
                _ => (CustomSongSchema.FallbackLanguage, "Chart Designer"),
            };

        private static OwnedLoadingChartCredit Create(TransitionLayer layer, CustomChartLaunchRequest request,
            string caption, string author)
        {
            var donor = layer.illustratorContainer;
            var names = layer.illustratorName;
            if (donor == null || names == null || names.Length != 1 || names[0] == null)
                return null;

            var source = donor.transform;
            var parent = source.parent;
            var originalValue = names[0].transform;
            if (parent == null || !parent.IsChildOf(layer.transform) ||
                source.childCount != 3 || originalValue.parent != source)
                return null;

            int valueIndex = originalValue.GetSiblingIndex();
            int backingIndex = -1;
            int labelIndex = -1;
            for (int i = 0; i < source.childCount; i++)
            {
                var child = source.GetChild(i);
                var c2d = child.GetComponent<Constrained2D>();
                if (c2d == null || child.childCount != 0)
                    return null;

                if (i == valueIndex && c2d._d == Constrained2DType.FastText && c2d._i != null)
                    continue;
                if (c2d._d == Constrained2DType.Sprite && backingIndex < 0)
                    backingIndex = i;
                else if (c2d._d == Constrained2DType.FastText && c2d._i != null && labelIndex < 0)
                    labelIndex = i;
                else
                    return null;
            }

            if (backingIndex < 0 || labelIndex < 0 || backingIndex == valueIndex || labelIndex == valueIndex)
                return null;

            // Instantiate under an inactive parent so no FastText or C2D runtime registration
            // occurs until the clone has its own geometry and every transient renderer reference is detached.
            var staging = new GameObject("IFCE Loading Credit Staging");
            GameObject clone = null;
            try
            {
                staging.SetActive(false);
                clone = Object.Instantiate(donor.gameObject, staging.transform, false);
                clone.name = "IFCE Loading Chart Credit";
                clone.SetActive(false);
                var container = clone.GetComponent<Constrained2D>();
                var backing = clone.transform.GetChild(backingIndex).GetComponent<Constrained2D>();
                var label = clone.transform.GetChild(labelIndex).GetComponent<Constrained2D>();
                var value = clone.transform.GetChild(valueIndex).GetComponent<Constrained2D>();
                MirrorLayout(container, flipSprite: false, hideContainer: true);
                MirrorLayout(backing, flipSprite: true, hideContainer: false);
                MirrorLayout(label, flipSprite: false, hideContainer: false);
                MirrorLayout(value, flipSprite: false, hideContainer: false);
                var donorBacking = source.GetChild(backingIndex).GetComponent<Constrained2D>();
                if (donorBacking._H == null)
                    return null;
                backing._irA(donorBacking._H, false);
                DetachTextRenderState(label);
                DetachTextRenderState(value);
                clone.transform.SetParent(parent, false);

                var credit = new OwnedLoadingChartCredit(request, layer, donor,
                    container, backing, label, value, caption, author);
                clone = null;
                return credit;
            }
            finally
            {
                if (clone != null)
                    Object.Destroy(clone);
                Object.Destroy(staging);
            }
        }

        private static void MirrorLayout(Constrained2D node, bool flipSprite, bool hideContainer)
        {
            // Read back and write the clone's own serialized value. Its component references
            // were remapped by Instantiate and never copied from the live source's native state.
            var layout = node.constrained2DTransform;
            layout.anchor = new Vector2(1f - layout.anchor.x, layout.anchor.y);
            layout.offset = new Vector2(-layout.offset.x, layout.offset.y);
            layout.parentAlignment = layout.parentAlignment switch
            {
                Constrained2DAlignment.Left => Constrained2DAlignment.Right,
                Constrained2DAlignment.Right => Constrained2DAlignment.Left,
                Constrained2DAlignment.TopLeft => Constrained2DAlignment.TopRight,
                Constrained2DAlignment.TopRight => Constrained2DAlignment.TopLeft,
                Constrained2DAlignment.BottomLeft => Constrained2DAlignment.BottomRight,
                Constrained2DAlignment.BottomRight => Constrained2DAlignment.BottomLeft,
                _ => layout.parentAlignment,
            };
            if (flipSprite)
                layout.renderableScale = new Vector2(-layout.renderableScale.x, layout.renderableScale.y);
            if (hideContainer)
            {
                var color = layout.color;
                color.a = 0f;
                layout.color = color;
            }
            node.constrained2DTransform = layout;
        }

        private static void DetachTextRenderState(Constrained2D node)
        {
            node.GetComponent<MeshFilter>().sharedMesh = null;
            node.GetComponent<MeshRenderer>().sharedMaterial = null;
        }

        internal static void Tick()
        {
            var credit = _current;
            if (credit == null)
                return;
            try
            {
                if (!credit.Update())
                    Clear();
            }
            catch (Exception error)
            {
                Clear();
                Report(error);
            }
        }

        private bool Update()
        {
            if (_layer == null || _layer != TransitionLayer._zB || _donor == null || _container == null)
                return false;

            int phase = (int)_layer._A;
            if (phase == Idle)
                return _phase == Idle && !_completed;
            if (phase < Entering || phase > Leaving || phase < _phase)
                return false;

            if (_phase == Idle)
            {
                // The actual game payload is checked once before this persistent layer can
                // display the credit. A later original launch can reuse the same layer.
                var payload = GameScene._dN;
                if (payload == null || payload._LYA.Id.Value != _songId ||
                    payload._mYA != _difficulty ||
                    !string.Equals(payload._LYA.BaseName, _baseName, StringComparison.Ordinal))
                    return false;

                // Both copies use the original font, style and sizing. Only the text and direction differ.
                _container.gameObject.SetActive(true);
                BindText(_label._i, _caption);
                BindText(_value._i, _author);
                _caption = null;
                _author = null;
            }
            _phase = phase;

            if (!_labelFitted || !_valueFitted)
            {
                float width = Math.Abs(_backing.transform.localScale.x);
                if (width > 0f)
                {
                    if (!_labelFitted && _label._i.Bounds.size.x > 0f)
                    {
                        FitLine(_label, _label._i.Bounds, _labelPadding, width);
                        _labelFitted = true;
                    }
                    if (!_valueFitted && _value._i.Bounds.size.x > 0f)
                    {
                        FitLine(_value, _value._i.Bounds, _valuePadding, width);
                        _valueFitted = true;
                    }
                }
            }

            _container._jrA(_donor._E.a);
            return true;
        }

        private static void BindText(Text text, string value)
        {
            var alignment = text.Alignment switch
            {
                AlignmentOptions.TopRight => AlignmentOptions.TopLeft,
                AlignmentOptions.TopLeft => AlignmentOptions.TopRight,
                AlignmentOptions.Right => AlignmentOptions.Left,
                AlignmentOptions.Left => AlignmentOptions.Right,
                AlignmentOptions.BottomRight => AlignmentOptions.BottomLeft,
                AlignmentOptions.BottomLeft => AlignmentOptions.BottomRight,
                _ => text.Alignment,
            };
            text.SetAlignment(alignment);
            var fallback = SongTitleFontFallback.SelectForText(text, value);
            if (fallback != null) text.SetFontFamilyAsset(fallback);
            text.SetTextNonLocalized(value);
        }

        private void FitLine(Constrained2D node, Bounds bounds, float padding, float backingWidth)
        {
            float available = backingWidth * (1f - 2f * padding / _backingWidth);
            float measured = Math.Abs(node.transform.localScale.x) * bounds.size.x;
            if (available > 0f && measured > available)
            {
                Vector2 scale = node._D;
                node._crA(scale.x * (available / measured), scale.y);
            }
        }

        // CoreScene can call its completion while the exit animation is still running.
        internal static void Complete(long requestId)
        {
            if (_current?._requestId == requestId)
                _current._completed = true;
        }

        internal static void Abort(long requestId)
        {
            if (_current?._requestId == requestId)
                Clear();
        }

        internal static void Clear()
        {
            var previous = _current;
            _current = null;
            try
            {
                if (previous?._container == null)
                    return;
                var root = previous._container.gameObject;
                try { root.SetActive(false); }
                finally { Object.Destroy(root); }
            }
            catch (Exception error)
            {
                Report(error);
            }
        }

        private static void Report(Exception error)
        {
            if (_reportedFailure)
                return;
            _reportedFailure = true;
            try { ChartExtMod.Log.Warning("[CustomSong] loading chart credit skipped: " + error.Message); }
            catch { }
        }
    }
}
