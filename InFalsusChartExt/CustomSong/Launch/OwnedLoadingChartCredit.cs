using System;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
using UnityEngine;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2CppFastText.Data;
using Il2Cppifapp.Game.UI.Common;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2CppStr;
#if LAYER_CANVAS
using TransitionLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#endif
using Text = Il2CppFastText.FastText;
#elif BEPINEX
using FastText.Data;
using ifapp.Game.UI.Common;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using Str;
#if LAYER_CANVAS
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = global::SongTransitionLayer;
#endif
using Text = FastText.FastText;
#endif

namespace InFalsusChartExt
{
    internal sealed class OwnedLoadingChartCredit
    {
        private const int Idle = 0;
        private const int Entering = 1;
        private const int Showing = 2;
        private const int Leaving = 3;

        private static OwnedLoadingChartCredit _current;
        private static bool _reportedFailure;
        private static IntPtr _observedLayer;
        private static int _observedPhase;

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
        private readonly MeshFilter _labelMesh;
        private readonly MeshFilter _valueMesh;
        private readonly Material _backingMaterial;
        private readonly Texture2D _backingTexture;
        private readonly float _backingWidth;
        private readonly float _labelPadding;
        private readonly float _valuePadding;
        private readonly string _caption;
        private readonly string _author;
        private int _phase;
        private bool _labelFitted, _valueFitted;
        private int _boundFrame;
        private bool _retriedText;
        private bool _completed;

        private OwnedLoadingChartCredit(long requestId, ushort songId, ChartDifficultyFlag difficulty,
            string baseName, TransitionLayer layer,
            Constrained2D donor, Constrained2D container, Constrained2D backing,
            Constrained2D label, Constrained2D value, Material backingMaterial, Texture2D backingTexture,
            string caption, string author)
        {
            _requestId = requestId;
            _songId = songId;
            _difficulty = difficulty;
            _baseName = baseName;
            _layer = layer;
            _donor = donor;
            _container = container;
            _backing = backing;
            _label = label;
            _value = value;
            _labelMesh = label.GetComponent<MeshFilter>();
            _valueMesh = value.GetComponent<MeshFilter>();
            _backingMaterial = backingMaterial;
            _backingTexture = backingTexture;
            _caption = caption;
            _author = author;
            _backingWidth = backing.IfceRef0001.x;
            _labelPadding = Math.Abs(label.constrained2DTransform.offset.x);
            _valuePadding = Math.Abs(value.constrained2DTransform.offset.x);
        }

#if LAYER_CANVAS
        internal static void Begin(TransitionLayer layer, CustomChartLaunchRequest request,
            SongInfo song, ChartDifficultyFlag difficulty)
        { LayerLoadingView.Begin(layer, song, difficulty, request); }

        private static OwnedLoadingChartCredit Create(TransitionLayer layer, long requestId,
            ushort songId, ChartDifficultyFlag difficulty, string baseName, string caption, string author)
        { return null; }
#else
        internal static void Begin(TransitionLayer layer, CustomChartLaunchRequest request)
        {
            Clear();
            try
            {
                if (!IsSupportedBuild() || layer == null || (int)layer.IfceRef0041 != Idle ||
                    request.Phase != CustomChartLaunchPhase.Submitted)
                    return;

                int language = ExtensionLocalization.CurrentLanguage;
                string caption = ExtensionLocalization.Get(ExtensionLocalization.Key.LoadingChartDesigner, language);
                string author = request.Chart.ChartDesigner(language);
                if (string.IsNullOrWhiteSpace(author))
                    return;

                // The authored credit is a single line. Parse and preserve the existing author metadata.
                author = author.Trim().Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
                _current = Create(layer, request.Id, request.Chart.Song.RuntimeSongId,
                    request.Chart.Difficulty, request.Chart.Song.BaseName, caption, author);
            }
            catch (Exception error)
            {
                Report(error);
            }
        }

        private static OwnedLoadingChartCredit Create(TransitionLayer layer, long requestId,
            ushort songId, ChartDifficultyFlag difficulty, string baseName, string caption, string author)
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

                if (i == valueIndex && c2d.IfceRef0035 == Constrained2DType.FastText && c2d.IfceRef0048 != null)
                    continue;
                if (c2d.IfceRef0035 == Constrained2DType.Sprite && backingIndex < 0)
                    backingIndex = i;
                else if (c2d.IfceRef0035 == Constrained2DType.FastText && c2d.IfceRef0048 != null && labelIndex < 0)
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
            Material mirroredMaterial = null;
            Texture2D mirroredTexture = null;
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
                var nameLayout = value.constrained2DTransform;
                var plateLayout = backing.constrained2DTransform;
                if (nameLayout.anchor.x != 0.5f || plateLayout.anchor.x != 1f ||
                    plateLayout.anchor.y != nameLayout.anchor.y || plateLayout.renderableScale.x <= 0f)
                    return null;
                MirrorLayout(container, hideContainer: true);
                MirrorLayout(label);
                MirrorLayout(value);
                var titleLayout = label.constrained2DTransform;
                var mirroredNameLayout = value.constrained2DTransform;
                titleLayout.zPosition = Math.Min(titleLayout.zPosition, mirroredNameLayout.zPosition);
                label.constrained2DTransform = titleLayout;

                // The authored backing uses its right edge as its pivot. Anchor the
                // mirrored center to the same horizontal pivot as the author name.
                var nameAnchor = value.constrained2DTransform;
                float halfWidth = plateLayout.sizeInPixels.x * plateLayout.renderableScale.x * 0.5f;
                plateLayout.anchor = nameAnchor.anchor;
                plateLayout.offset = nameAnchor.offset +
                    new Vector2(halfWidth + nameLayout.offset.x - plateLayout.offset.x,
                        plateLayout.offset.y - nameLayout.offset.y);
                backing.constrained2DTransform = plateLayout;
                var donorBacking = source.GetChild(backingIndex).GetComponent<Constrained2D>();
                var original = donorBacking.IfceRef0038;
                var texture = original?.GetTexture("_MainTex")?.TryCast<Texture2D>();
                if (original == null || texture == null || texture.width > 2048 || texture.height > 2048)
                    return null;
                mirroredTexture = MirrorTexture(texture);
                mirroredMaterial = new Material(original);
                mirroredMaterial.SetTexture("_MainTex", mirroredTexture);
                plateLayout.renderableTargetMaterial = mirroredMaterial;
                backing.constrained2DTransform = plateLayout;
                DetachTextRenderState(label);
                DetachTextRenderState(value);
                clone.transform.SetParent(parent, false);

                var credit = new OwnedLoadingChartCredit(requestId, songId, difficulty, baseName, layer, donor,
                    container, backing, label, value, mirroredMaterial, mirroredTexture, caption, author);
                clone = null;
                mirroredMaterial = null;
                mirroredTexture = null;
                return credit;
            }
            finally
            {
                if (clone != null)
                    Object.Destroy(clone);
                if (mirroredMaterial != null)
                    Object.Destroy(mirroredMaterial);
                if (mirroredTexture != null)
                    Object.Destroy(mirroredTexture);
                Object.Destroy(staging);
            }
        }
#endif

        internal static Texture2D MirrorTexture(Texture2D source)
        {
            var oldTarget = RenderTexture.active;
            bool oldSrgb = GL.sRGBWrite;
            var target = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D mirrored = null;
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, target, new Vector2(-1f, 1f), Vector2.right);
                RenderTexture.active = target;
                mirrored = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false)
                {
                    wrapMode = source.wrapMode,
                    filterMode = source.filterMode,
                };
                mirrored.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0, false);
                mirrored.Apply(false, true);
                var result = mirrored;
                mirrored = null;
                return result;
            }
            finally
            {
                GL.sRGBWrite = oldSrgb;
                RenderTexture.active = oldTarget;
                RenderTexture.ReleaseTemporary(target);
                if (mirrored != null) Object.Destroy(mirrored);
            }
        }

        internal static void MirrorLayout(Constrained2D node, bool hideContainer = false)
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
            if (hideContainer)
            {
                var color = layout.color;
                color.a = 0f;
                layout.color = color;
            }
            node.constrained2DTransform = layout;
        }

        internal static void DetachTextRenderState(Constrained2D node)
        {
            node.GetComponent<MeshFilter>().sharedMesh = null;
            node.GetComponent<MeshRenderer>().sharedMaterial = null;
        }

        internal static bool IsSupportedBuild()
        {
            var build = BuildProfile.Current;
            return build.SupportsFeature(VerifiedFeature.OwnedLoadingChartCredit);
        }

        internal static SongInfo FindOfficialSong(SongInfo song)
        {
            if (song == null || string.IsNullOrEmpty(song.BaseName))
                return null;
            var songs = SongLibraryInstaller.OfficialBaseline?.Songs;
            ushort id = song.Id.Value;
            if (songs == null || id >= songs.Length)
                return null;
            var original = songs[id];
            return original != null && original.Id.Value == id &&
                string.Equals(original.BaseName, song.BaseName, StringComparison.Ordinal)
                ? original : null;
        }

        internal static string ReadOfficialAuthor(SongInfo song, ChartDifficultyFlag difficulty)
        {
            var charts = song.ChartInfos;
            if (charts == null || difficulty == 0)
                return null;
            for (int i = 0; i < charts.Length; i++)
            {
                var chart = charts[i];
                if (!chart.Available || chart.Difficulty != difficulty)
                    continue;
#if LAYER_CANVAS
                string author = chart.DisplayChartDesigners == null ? null : string.Join(" / ", (string[])chart.DisplayChartDesigners).Trim();
#else
                string author = chart.DisplayChartDesigner?.Trim();
#endif
                if (string.IsNullOrEmpty(author))
                    return null;
                const string placeholder = "ChartDesigner";
                if (author.Length == placeholder.Length + 1 &&
                    author.StartsWith(placeholder, StringComparison.OrdinalIgnoreCase) &&
                    author[placeholder.Length] is >= '1' and <= '4')
                    return null;
                return author.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
            }
            return null;
        }

        internal static void Tick()
#if LAYER_CANVAS
        { LayerLoadingView.Tick(); }
#else
        {
            if (!IsSupportedBuild())
                return;
            try
            {
                var layer = TransitionLayer.IfceRef0127;
                IntPtr identity = layer == null ? IntPtr.Zero : layer.Pointer;
                int phase = identity == IntPtr.Zero ? Idle : (int)layer.IfceRef0041;
                bool entered = phase == Entering &&
                    (_observedLayer != identity || _observedPhase == Idle);
                _observedLayer = identity;
                _observedPhase = phase;

                if (_current != null && !_current.Update())
                    Clear();
                if (!entered || _current != null)
                    return;

                var payload = GameScene.IfceRef0088;
                if (payload == null)
                    return;
                var song = FindOfficialSong(payload.IfceRef0070);
                if (song == null)
                    return;
                string author = ReadOfficialAuthor(song, payload.IfceRef0071);
                if (author == null)
                    return;
                string caption = ExtensionLocalization.Get(ExtensionLocalization.Key.LoadingChartDesigner,
                    ExtensionLocalization.CurrentLanguage);
                _current = Create(layer, 0, song.Id.Value, payload.IfceRef0071, song.BaseName, caption, author);
                if (_current != null && !_current.Update())
                    Clear();
            }
            catch (Exception error)
            {
                Clear();
                Report(error);
            }
        }
#endif

        private bool Update()
        {
            if (_layer == null || _layer != TransitionLayer.IfceRef0127 || _donor == null || _container == null)
                return false;

            int phase = (int)_layer.IfceRef0041;
            if (phase == Idle)
                return _phase == Idle && !_completed;
            if (phase < Entering || phase > Leaving || phase < _phase)
                return false;

            if (_phase == Idle)
            {
                // The actual game payload is checked once before this persistent layer can
                // display the credit. A later original launch can reuse the same layer.
                var payload = GameScene.IfceRef0088;
                if (payload == null || payload.IfceRef0070.Id.Value != _songId ||
                    payload.IfceRef0071 != _difficulty ||
                    !string.Equals(payload.IfceRef0070.BaseName, _baseName, StringComparison.Ordinal))
                    return false;

                // Both clones are independent, even when the left credit is
                // hidden by the native animation during startup.
                _label.gameObject.SetActive(true);
                _value.gameObject.SetActive(true);
                _container.gameObject.SetActive(true);
                PrepareText(_label.IfceRef0048, _caption);
                PrepareText(_value.IfceRef0048, _author);
                _boundFrame = Time.frameCount;
            }
            _phase = phase;

            if (!_labelFitted || !_valueFitted)
            {
                bool titleReady = IsTextReady(_label.IfceRef0048, _labelMesh, _caption);
                bool authorReady = IsTextReady(_value.IfceRef0048, _valueMesh, _author);
                if (!_retriedText && Time.frameCount != _boundFrame)
                {
                    // FastText registers both nodes on enable. Resubmit once if
                    // its initial mesh still belongs to the cloned placeholder.
                    _retriedText = true;
                    if (!titleReady) SubmitText(_label.IfceRef0048, _caption);
                    if (!authorReady) SubmitText(_value.IfceRef0048, _author);
                }
                float width = Math.Abs(_backing.transform.localScale.x);
                if (width > 0f)
                {
                    if (!_labelFitted && titleReady)
                    {
                        FitLine(_label, _label.IfceRef0048.Bounds, _labelPadding, width);
                        _labelFitted = true;
                    }
                    if (!_valueFitted && authorReady)
                    {
                        FitLine(_value, _value.IfceRef0048.Bounds, _valuePadding, width);
                        _valueFitted = true;
                    }
                }
            }

            _container.IfceRef0108(_labelFitted && _valueFitted ? _donor.IfceRef0011.a : 0f);
            return true;
        }

        internal static bool IsTextReady(Text text, MeshFilter filter, string value)
        {
            if (text == null || !text.isActiveAndEnabled || filter == null) return false;
            var mesh = filter.sharedMesh;
            return mesh != null && mesh.vertexCount > 0 && text.Bounds.size.x > 0f &&
                string.Equals(text.textParameters.Param0_String, value, StringComparison.Ordinal);
        }

        private static void PrepareText(Text text, string value)
        {
            MirrorTextAlignment(text);
            var fallback = SongTitleFontFallback.SelectForText(text, value);
            if (fallback != null) text.SetFontFamilyAsset(fallback);
            SubmitText(text, value);
        }

        internal static void MirrorTextAlignment(Text text)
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
            text.SetAlignment(alignment, Text.UpdateType.DontUpdateMesh);
            text.SetMaxVisibleCharacters(int.MaxValue, Text.UpdateType.DontUpdateMesh);
        }

        internal static void SubmitText(Text text, string value)
        {
            var parameters = TextParameters.CreateDirectString(value);
            text.SetText(ref parameters);
        }

        private void FitLine(Constrained2D node, Bounds bounds, float padding, float backingWidth)
        {
            float available = backingWidth * (1f - 2f * padding / _backingWidth);
            float measured = Math.Abs(node.transform.localScale.x) * bounds.size.x;
            if (available > 0f && measured > available)
            {
                Vector2 scale = node.IfceRef0168;
                node.IfceRef0051(scale.x * (available / measured), scale.y);
            }
        }

        // CoreScene can call its completion while the exit animation is still running.
        internal static void Complete(long requestId)
#if LAYER_CANVAS
        { LayerLoadingView.Finish(requestId, false); }
#else
        {
            if (_current?._requestId == requestId)
                _current._completed = true;
        }
#endif

        internal static void Abort(long requestId)
#if LAYER_CANVAS
        { LayerLoadingView.Finish(requestId, true); }
#else
        {
            if (_current?._requestId == requestId)
                Clear();
        }
#endif

        internal static void Clear()
#if LAYER_CANVAS
        { LayerLoadingView.Clear(); }
#else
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
            finally
            {
                if (previous?._backingMaterial != null) Object.Destroy(previous._backingMaterial);
                if (previous?._backingTexture != null) Object.Destroy(previous._backingTexture);
            }
        }
#endif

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
