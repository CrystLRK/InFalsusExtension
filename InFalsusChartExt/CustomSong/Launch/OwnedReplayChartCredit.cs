using System;
using InFalsusChartExt.CustomSong.Discovery;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using Text = Il2CppFastText.FastText;
using Family = Il2CppFastText.Data.FastTextFontFamily;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using Text = FastText.FastText;
using Family = FastText.Data.FastTextFontFamily;
#endif

namespace InFalsusChartExt
{
    internal sealed class OwnedReplayChartCredit : IDisposable
    {
        private readonly StorySongTransitionScene _scene;
        private readonly CustomSongPlan _song;
        private readonly SongInfo _officialSong;
        private Constrained2D _donor;
        private Constrained2D _donorLabel;
        private Constrained2D _donorValue;
        private Constrained2D _donorBacking;
        private Constrained2D _root;
        private Constrained2D _backing;
        private CreditLine _label;
        private CreditLine _value;
        private Texture2D _texture;
        private Material _material;
        private ChartDifficultyFlag _difficulty;
        private int _language = -1;
        private int _submittedFrame;
        private bool _fitted;
        private bool _hasAuthor;

        internal OwnedReplayChartCredit(StorySongTransitionScene scene, CustomSongPlan song)
        {
            _scene = scene;
            _song = song;
        }

        internal OwnedReplayChartCredit(StorySongTransitionScene scene, SongInfo song)
        {
            _scene = scene;
            _officialSong = song;
        }

        internal void Prepare(ChartDifficultyFlag difficulty)
        {
            if (_scene == null) return;
            int language = ExtensionLocalization.CurrentLanguage;
            if (_difficulty == difficulty && _language == language) return;
            _difficulty = difficulty;
            _language = language;
            string author = null;
            if (_officialSong != null)
                author = OwnedLoadingChartCredit.ReadOfficialAuthor(_officialSong, difficulty);
            else
                foreach (var chart in _song.Charts)
                    if (chart.Difficulty == difficulty)
                    {
                        author = chart.ChartDesigner(language);
                        break;
                    }
            _hasAuthor = !string.IsNullOrWhiteSpace(author);
            if (!_hasAuthor)
            {
                Show(false);
                return;
            }
            if (_root == null) Create();
            if (_root == null) return;

            Show(true);
            _root.IfceRef0108(0f);
            _label.Set(ExtensionLocalization.Get(ExtensionLocalization.Key.LoadingChartDesigner, language));
            _value.Set(author.Trim().Replace('\r', ' ').Replace('\n', ' '));
            _fitted = false;
            _submittedFrame = Time.frameCount;
        }

        internal void Tick()
        {
            if (_scene == null) return;
            if (_scene.IfceRef0173()) Prepare(StorySongTransitionScene.IfceRef0174());
            if (!_hasAuthor || _root == null || !_root.gameObject.activeInHierarchy) return;
            if (!_fitted)
            {
                if (_submittedFrame == Time.frameCount || !_label.IsReady() || !_value.IsReady()) return;
                float width = _backing.constrained2DTransform.sizeInPixels.x;
                _label.Fit(width);
                _value.Fit(width);
                _fitted = true;
            }

            // Start deactivates the three donor leaves when illustrator credit
            // is absent. Both columns otherwise share the jacket animation parent.
            bool donorHasCredit = _donorValue.gameObject.activeSelf;
            _root.IfceRef0108(donorHasCredit ? (_donor.gameObject.activeSelf ? _donor.IfceRef0011.a : 0f) : 1f);
            _label.Node.IfceRef0108(donorHasCredit ? _donorLabel.IfceRef0011.a : 1f);
            _value.Node.IfceRef0108(donorHasCredit ? _donorValue.IfceRef0011.a : 1f);
            _backing.IfceRef0108(donorHasCredit ? _donorBacking.IfceRef0011.a : 1f);
        }

        private void Show(bool visible)
        {
            if (_root != null && _root.gameObject.activeSelf != visible) _root.gameObject.SetActive(visible);
        }

        private void Create()
        {
            var nodes = _scene.illustratorElements;
            var value = _scene.illustratorText;
            if (value == null || nodes == null || nodes.Length != 3 || value.IfceRef0035 != Constrained2DType.FastText)
                return;
            var group = value.transform.parent;
            var parent = group == null ? null : group.parent;
            SceneKey handle = _scene.gameObject.scene.IdentityKey();
            if (parent == null || group.childCount != 3 || parent.gameObject.scene.IdentityKey() != handle ||
                value.gameObject.scene.IdentityKey() != handle)
                return;
            var donor = group.GetComponent<Constrained2D>();
            Constrained2D label = null;
            Constrained2D backing = null;
            foreach (var node in nodes)
            {
                if (node == null || node.transform.parent != group || node.transform.childCount != 0) return;
                if (node == value) continue;
                if (node.IfceRef0035 == Constrained2DType.FastText) label = node;
                else if (node.IfceRef0035 == Constrained2DType.Sprite) backing = node;
            }
            if (donor == null || label == null || backing == null) return;
            var original = backing.IfceRef0038;
            var texture = original?.GetTexture("_MainTex")?.TryCast<Texture2D>();
            if (texture == null || texture.width != 1024 || texture.height != 64) return;

            var staging = new GameObject("IFCE Rehearsal Credit Staging");
            GameObject clone = null;
            Material material = null;
            Texture2D mirrored = null;
            try
            {
                staging.SetActive(false);
                SceneManager.MoveGameObjectToScene(staging, _scene.gameObject.scene);
                clone = Object.Instantiate(donor.gameObject, staging.transform, false);
                clone.SetActive(false);
                clone.name = "IFCE Rehearsal Chart Credit";
                var root = clone.GetComponent<Constrained2D>();
                var clonedLabel = clone.transform.GetChild(label.transform.GetSiblingIndex()).GetComponent<Constrained2D>();
                var clonedValue = clone.transform.GetChild(value.transform.GetSiblingIndex()).GetComponent<Constrained2D>();
                var plate = clone.transform.GetChild(backing.transform.GetSiblingIndex()).GetComponent<Constrained2D>();
                OwnedLoadingChartCredit.MirrorLayout(root);
                OwnedLoadingChartCredit.MirrorLayout(clonedLabel);
                OwnedLoadingChartCredit.MirrorLayout(clonedValue);
                OwnedLoadingChartCredit.MirrorLayout(plate);
                mirrored = OwnedLoadingChartCredit.MirrorTexture(texture);
                material = new Material(original) { name = "IFCE Rehearsal Credit Backing" };
                material.SetTexture("_MainTex", mirrored);
                var plateLayout = plate.constrained2DTransform;
                plateLayout.renderableTargetMaterial = material;
                plate.constrained2DTransform = plateLayout;
                var titleLine = new CreditLine(clonedLabel);
                var authorLine = new CreditLine(clonedValue);
                clonedLabel.gameObject.SetActive(true);
                clonedValue.gameObject.SetActive(true);
                plate.gameObject.SetActive(true);
                var layout = root.constrained2DTransform;
                var color = layout.color;
                color.a = 0f;
                layout.color = color;
                root.constrained2DTransform = layout;
                clone.transform.SetParent(parent, false);

                _donor = donor;
                _donorLabel = label;
                _donorValue = value;
                _donorBacking = backing;
                _root = root;
                _backing = plate;
                _label = titleLine;
                _value = authorLine;
                _material = material;
                _texture = mirrored;
                clone = null;
                material = null;
                mirrored = null;
            }
            finally
            {
                if (clone != null) Object.Destroy(clone);
                if (material != null) Object.Destroy(material);
                if (mirrored != null) Object.Destroy(mirrored);
                Object.Destroy(staging);
            }
        }

        private sealed class CreditLine
        {
            internal readonly Constrained2D Node;
            private readonly Text _text;
            private readonly MeshFilter _mesh;
            private readonly Family _font;
            private readonly Vector2 _scale;
            private string _value;
            private bool _aligned;

            internal CreditLine(Constrained2D node)
            {
                Node = node;
                _text = node.GetComponent<Text>();
                _mesh = node.GetComponent<MeshFilter>();
                if (_text == null || _mesh == null || node.GetComponent<MeshRenderer>() == null)
                    throw new InvalidOperationException("原画师文字的渲染组件不匹配");
                _font = _text.FontFamilyAsset;
                _scale = node.constrained2DTransform.renderableScale;
                OwnedLoadingChartCredit.DetachTextRenderState(node);
            }

            internal void Set(string value)
            {
                _value = value;
                if (!_aligned)
                {
                    OwnedLoadingChartCredit.MirrorTextAlignment(_text);
                    _aligned = true;
                }
                if (_text.FontFamilyAsset != _font) _text.SetFontFamilyAsset(_font);
                var fallback = SongTitleFontFallback.SelectForText(_text, value);
                if (fallback != null) _text.SetFontFamilyAsset(fallback);
                Node.IfceRef0051(_scale.x, _scale.y);
                OwnedLoadingChartCredit.SubmitText(_text, value);
            }

            internal bool IsReady() => OwnedLoadingChartCredit.IsTextReady(_text, _mesh, _value);

            internal void Fit(float width)
            {
                float available = width - 2f * Math.Abs(Node.constrained2DTransform.offset.x);
                float measured = Math.Abs(Node.transform.localScale.x) * _text.Bounds.size.x;
                if (available > 0f && measured > available)
                    Node.IfceRef0051(_scale.x * (available / measured), _scale.y);
            }
        }

        public void Dispose()
        {
            try
            {
                if (_root != null)
                {
                    var root = _root.gameObject;
                    try { root.SetActive(false); }
                    finally { Object.Destroy(root); }
                }
            }
            finally
            {
                _root = null;
                if (_material != null) Object.Destroy(_material);
                if (_texture != null) Object.Destroy(_texture);
                _material = null;
                _texture = null;
            }
        }
    }
}
