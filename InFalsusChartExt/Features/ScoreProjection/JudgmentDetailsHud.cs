using System;
using UnityEngine;
using UnityEngine.UI;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#else
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    internal static class JudgmentDetailsHud
    {
        private static GameObject _root;
        private static IntPtr _owner;
        private static int _generation;
        private static readonly Text[] Values = new Text[8];
        private static readonly int[] Last = new int[8];
        private static bool _fault;

        internal static void LateTick()
        {
            if (_fault || !OptionsOverlay.ShowJudgments)
            {
                if (_root != null) Dispose();
                return;
            }
            try
            {
                var scene = GameScene.IfceRef0034;
                if (scene == null || scene.Pointer != _owner || ChartExtState.CompileGeneration != _generation)
                    Dispose();
                if (scene == null || !StandardScoreHud.TryReadJudgments(out var counts))
                {
                    if (_root != null && _root.activeSelf) _root.SetActive(false);
                    return;
                }
                if (_root == null) Build(scene);
                Put(0, counts.Shiny);
                Put(1, counts.ExactEarly + counts.ExactLate);
                Put(2, counts.NearEarly + counts.NearLate);
                Put(3, counts.Miss);
                Put(4, counts.ExactEarly);
                Put(5, counts.ExactLate);
                Put(6, counts.NearEarly);
                Put(7, counts.NearLate);
                if (!_root.activeSelf) _root.SetActive(true);
            }
            catch (Exception e)
            {
                _fault = true;
                Dispose();
                ChartExtMod.Log.Warning("[Judgment details] " + e);
            }
        }

        private static void Put(int index, int value)
        {
            if (Last[index] == value) return;
            Values[index].text = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Last[index] = value;
        }

        // ResultsScene.TotalStats and the playfield prefabs share these four
        // _MainTex references. Read them without spawning feedback animations.
        private static bool TryLabel(GameScene scene, RectTransform panel, int row, float y)
        {
            GameObject node = null;
            try
            {
                var prefab = row switch
                {
                    0 => scene.exactPlusTextPrefab,
                    1 => scene.exactTextPrefab,
                    2 => scene.nearTextPrefab,
                    _ => scene.missTextPrefab
                };
                var feedback = prefab == null ? null : prefab.GetComponent<JudgementText>();
                var asset = feedback == null ? null : feedback.asset;
                if (asset == null) return false;
                var material = asset.constrained2DTransform.renderableTargetMaterial;
                if (material == null || !material.HasProperty("_MainTex")) return false;
                var texture = material.GetTexture("_MainTex");
                if (texture == null || texture.width != 512 || texture.height != 512) return false;
                node = new GameObject("Judgment grade");
                var image = node.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = texture;
                // Keep the glow. Each original uses the central 320 x 128 area.
                image.uvRect = new Rect(96f / 512f, 192f / 512f, 320f / 512f, 128f / 512f);
                var rect = node.GetComponent<RectTransform>();
                rect.SetParent(panel, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
                rect.sizeDelta = new Vector2(85, 34);
                rect.anchoredPosition = new Vector2(7, y + 1);
                return true;
            }
            catch (Exception e)
            {
                if (node != null) UnityEngine.Object.Destroy(node);
                ChartExtMod.Log.Warning("[Judgment grade] " + e.Message);
                return false;
            }
        }

        private static void Build(GameScene scene)
        {
            _owner = scene.Pointer;
            _generation = ChartExtState.CompileGeneration;
            Array.Fill(Last, -1);
            _root = RuntimeCanvasUi.CreateCanvas("IFCE_JudgmentDetails", 100).gameObject;
            _root.GetComponent<CanvasGroup>().blocksRaycasts = false;
            var anchor = new Vector2(0, .5f);
            var panel = RuntimeCanvasUi.CreatePanel(_root.transform, new Vector2(290, 172), new Vector2(22, 24),
                new Color(.02f,.035f,.08f,.74f), anchor, anchor);
            panel.GetComponent<Image>().raycastTarget = false;
            var colors = new[] { new Color(1,.91f,.58f), new Color(.62f,.92f,1),
                new Color(.83f,.74f,1), new Color(1,.54f,.61f) };
            var labels = new[] { "SHINY", "EXACT", "NEAR", "BREAK" };
            for (int i = 0; i < 4; i++)
            {
                float y = -29 - i * 34;
                RuntimeCanvasUi.CreatePanel(panel,new Vector2(3,22),new Vector2(0,y-5),colors[i])
                    .GetComponent<Image>().raycastTarget = false;
                if (!TryLabel(scene, panel, i, y))
                    RuntimeCanvasUi.CreateText(panel,labels[i],16,new Vector2(72,32),new Vector2(12,y)).color = colors[i];
                Values[i] = RuntimeCanvasUi.CreateText(panel,"",20,new Vector2(65,32),new Vector2(80,y),TextAnchor.MiddleRight);
            }
            for (int i = 0; i < 2; i++)
            {
                int x = 154 + i * 64;
                RuntimeCanvasUi.CreateText(panel,i == 0 ? "EARLY" : "LATE",12,new Vector2(58,22),
                    new Vector2(x,-8),TextAnchor.MiddleRight).color = new Color(.73f,.8f,.9f);
                for (int row = 0; row < 2; row++)
                    Values[4+row*2+i] = RuntimeCanvasUi.CreateText(panel,"",16,new Vector2(58,32),
                        new Vector2(x,-63-row*34),TextAnchor.MiddleRight);
            }
        }

        internal static void Dispose()
        {
            if (_root == null) return;
            _root.SetActive(false);
            UnityEngine.Object.Destroy(_root);
            _root = null;
            Array.Clear(Values, 0, Values.Length);
            _owner = IntPtr.Zero;
        }
    }
}
