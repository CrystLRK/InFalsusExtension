using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
#if MELONLOADER
using NativeBackground = Il2Cpp.GenericGameplayBackground;
using NativeSpecialSceneAssets = Il2Cppifapp.Game.Scenes.Game.SpecialSceneAssets;
#else
using NativeBackground = GenericGameplayBackground;
using NativeSpecialSceneAssets = ifapp.Game.Scenes.Game.SpecialSceneAssets;
#endif

namespace InFalsusChartExt
{
    /// <summary>Per-chart handles and copies. Asset results are never modified.</summary>
    internal sealed class SpecialScreenResources : IDisposable
    {
        internal sealed class Family : IDisposable
        {
            internal readonly SpecialScreenCatalog.Family Spec;
            internal readonly bool NeedsBackground, NeedsPost;
            internal readonly SpecialScreenCatalog.Parameter[] BackgroundReset, PostReset;
            private AsyncOperationHandle<UnityEngine.Object> _assets;
            private AsyncOperationHandle<GameObject> _prefab;
            private bool _assetsHeld, _prefabHeld, _disposed;
            internal bool Ready, Failed;
            internal Material BackgroundMaterial, PostMaterial;
            internal GameObject BackgroundRoot;
            internal NativeBackground Background;
            internal long PostOrder = long.MaxValue;
            internal bool BackgroundActive;

            internal Family(SpecialScreenCatalog.Family spec, bool background, bool post)
            {
                Spec = spec; NeedsBackground = background; NeedsPost = post;
                BackgroundReset = ResetParameters(spec.Name, true);
                PostReset = ResetParameters(spec.Name, false);
                try
                {
                    _assets = Addressables.LoadAssetAsync<UnityEngine.Object>((Il2CppSystem.String)spec.AssetKey);
                    _assetsHeld = true;
                    if (background)
                    {
                        _prefab = Addressables.LoadAssetAsync<GameObject>((Il2CppSystem.String)spec.BackgroundPrefab);
                        _prefabHeld = true;
                    }
                }
                catch { Dispose(); throw; }
            }

            private static SpecialScreenCatalog.Parameter[] ResetParameters(string family, bool background)
            {
                var result = new List<SpecialScreenCatalog.Parameter>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var effect in SpecialScreenCatalog.Effects.Values)
                {
                    if (effect.Family != family) continue;
                    if ((effect.Channel == "background") == background)
                        foreach (var parameter in effect.Parameters)
                            if (parameter.Component <= 0 && seen.Add(parameter.Property)) result.Add(parameter);
                    if (background)
                        foreach (string property in effect.AlsoBackgroundProperties)
                            if (seen.Add(property)) result.Add(new SpecialScreenCatalog.Parameter {
                                Property = property, Kind = "float", Component = -1
                            });
                }
                return result.ToArray();
            }

            internal void Poll(Scene ownerScene)
            {
                if (_disposed || Failed || Ready || !_assets.IsDone || (NeedsBackground && !_prefab.IsDone)) return;
                try
                {
                    if (_assets.Status != AsyncOperationStatus.Succeeded || _assets.Result == null ||
                        (NeedsBackground && (_prefab.Status != AsyncOperationStatus.Succeeded || _prefab.Result == null)))
                        throw new InvalidOperationException("Addressables未成功加载专属screen资源");
                    string typeName = "ifapp.Game.Scenes.Game." + Path.GetFileNameWithoutExtension(Spec.AssetKey);
#if MELONLOADER
                    typeName = "Il2Cpp" + typeName;
#endif
                    Type wrapper = typeof(NativeSpecialSceneAssets).Assembly.GetType(typeName, true);
                    object assets = Activator.CreateInstance(wrapper, new object[] { _assets.Result.Pointer });
                    if (NeedsBackground) BackgroundMaterial = Clone(assets, Spec.Background);
                    if (NeedsPost) PostMaterial = Clone(assets, Spec.Post);
                    if (NeedsBackground)
                    {
                        BackgroundRoot = UnityEngine.Object.Instantiate(_prefab.Result);
                        if (BackgroundRoot == null) throw new InvalidOperationException("独立背景实例为空");
                        BackgroundRoot.SetActive(false);
                        if (!ownerScene.IsValid() || !ownerScene.isLoaded)
                            throw new InvalidOperationException("背景所属谱面场景已失效");
                        if (BackgroundRoot.scene.IdentityKey() != ownerScene.IdentityKey())
                            SceneManager.MoveGameObjectToScene(BackgroundRoot, ownerScene);
                        BackgroundRoot.name = "Ifce.SpecialScreen.Background";
                        Background = BackgroundRoot.GetComponentInChildren<NativeBackground>(true);
                        if (Background == null) throw new InvalidOperationException("专属预制体缺少GenericGameplayBackground");
                        // Complete copy of GenericGameplayBackground._o (1.0.7 RVA 0x474F50):
                        // delegate to this instance's quad with ownership=true. Calling _o itself
                        // would also enter the existing shared BackgroundSkin postfix.
                        var quad = Background.outputQuad;
                        if (quad == null) throw new InvalidOperationException("独立背景缺少输出quad");
                        quad.IfceRef0039(BackgroundMaterial, true);
                    }
                    Ready = true;
                    // Temporary acceptance probe: one per family/load, never per frame.
                    ChartExtMod.Log.Msg("[ChartExt] Screen resources ready: family=" + Spec.Name +
                        " bg=" + NeedsBackground + " pp=" + NeedsPost);
                }
                catch
                {
                    Failed = true;
                    Dispose();
                    throw;
                }
            }

            private static Material Clone(object assets, SpecialScreenCatalog.MaterialSource source)
            {
                PropertyInfo property = assets.GetType().GetProperty(source.Member,
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (property == null) throw new MissingMemberException(assets.GetType().FullName, source.Member);
                Material original = property.GetValue(assets) as Material;
                if (original == null || original.shader == null || original.shader.name != source.Shader)
                    throw new InvalidDataException("专属screen材质或shader身份不符");
#if LAYER_CANVAS
                if (!original.shader.isSupported || original.passCount < 1)
                    throw new InvalidDataException("Unsupported SCREEN material: " + source.Member);
#endif
                Material copy = new Material(original);
#if LAYER_CANVAS
                try
                {
                    copy.name = "Ifce.SpecialScreen." + source.Member;
                    foreach (string keyword in source.Keywords) copy.DisableKeyword(keyword);
                    return copy;
                }
                catch
                {
                    TryRelease(() => UnityEngine.Object.Destroy(copy));
                    throw;
                }
#else
                copy.name = "Ifce.SpecialScreen." + source.Member;
                foreach (string keyword in source.Keywords) copy.DisableKeyword(keyword);
                return copy;
#endif
            }

            internal void ShowBackground(bool active)
            {
                if (BackgroundRoot != null && BackgroundRoot.activeSelf != active) BackgroundRoot.SetActive(active);
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true; Ready = false;
                // Stop drawing and destroy instances before releasing their asset handles.
                if (BackgroundRoot != null)
                {
                    TryRelease(() => BackgroundRoot.SetActive(false));
                    TryRelease(() => UnityEngine.Object.Destroy(BackgroundRoot));
                }
                BackgroundRoot = null; Background = null;
                if (BackgroundMaterial != null) TryRelease(() => UnityEngine.Object.Destroy(BackgroundMaterial));
                if (PostMaterial != null) TryRelease(() => UnityEngine.Object.Destroy(PostMaterial));
                BackgroundMaterial = null; PostMaterial = null;
                if (_prefabHeld) { _prefabHeld = false; TryRelease(() => { if (_prefab.IsValid()) Addressables.Release(_prefab); }); }
                if (_assetsHeld) { _assetsHeld = false; TryRelease(() => { if (_assets.IsValid()) Addressables.Release(_assets); }); }
            }
        }

        private static void TryRelease(Action action)
        {
            try { action(); }
            catch (Exception error) { ChartExtMod.Log.Error("[ChartExt] Special screen resource release failed: " + error.Message); }
        }

        internal readonly Dictionary<string, Family> Families = new Dictionary<string, Family>(StringComparer.Ordinal);
        internal readonly List<Family> OrderedPost = new List<Family>(12);
        private readonly Dictionary<string, int> _propertyIds = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly SpecialScreenTimeline _timeline;
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private readonly Dictionary<string, int> _requirements;
#if LAYER_CANVAS
        private readonly Task<Dictionary<string, string>> _verification;
        private readonly HashSet<string> _disabled = new(StringComparer.Ordinal);
        private readonly List<string> _notices = new(12);
#else
        private readonly Task<string> _verification;
#endif
        private bool _loadsStarted;
        private readonly int _generation;
        private bool _disposed, _missingBackgroundLogged;
        private NativeBackground _sourceBackground;
        private readonly Component _owner;
        private readonly int _ownerId;
        private readonly SceneKey _cameraScene;
        private int _sourceSearches;
        private int _nextSourceSearchFrame;
        private double _nowMs;
        private ScreenImageResources _images;
        internal ScreenImageResources Images => _images ??= new ScreenImageResources();
#if LAYER_CANVAS
        internal bool NeedsCommon { get; }
        internal bool NeedsPost { get; }
#endif
        internal Camera Camera { get; }
        internal int CameraId { get; }
        internal SceneKey SceneHandle { get; }
        internal bool Active => !_disposed && ChartExtState.ChartGeneration == _generation && Camera != null &&
            Camera.GetInstanceID() == CameraId && Camera.gameObject.scene.IdentityKey() == _cameraScene &&
            _owner != null && _owner.GetInstanceID() == _ownerId && _owner.gameObject.scene.IdentityKey() == SceneHandle;

        internal SpecialScreenResources(SpecialScreenTimeline timeline, List<ChartExtState.SceneControlEntry> events, Camera camera, Component owner)
        {
            if (camera == null) throw new ArgumentNullException(nameof(camera));
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (!string.Equals(BuildProfile.Current.GameAssemblyHash, SpecialScreenCatalog.GameAssemblySha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("本机游戏版本与专属screen资源契约不匹配");
            _generation = ChartExtState.ChartGeneration; _timeline = timeline;
            Camera = camera; CameraId = camera.GetInstanceID(); _cameraScene = camera.gameObject.scene.IdentityKey();
            _owner = owner; _ownerId = owner.GetInstanceID(); SceneHandle = owner.gameObject.scene.IdentityKey();
            var requirements = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in events)
            {
                if (entry.ScreenOperation != 0 || !SpecialScreenCatalog.Effects.TryGetValue(entry.ScreenEffect, out var spec)) continue;
                if (spec.Family == "common")
                {
#if LAYER_CANVAS
                    NeedsCommon = true; NeedsPost = true;
#endif
                    continue;
                }
#if LAYER_CANVAS
                if (spec.Channel == "post") NeedsPost = true;
#endif
                requirements.TryGetValue(spec.Family, out int flags);
                requirements[spec.Family] = flags | (spec.UsesBackground ? 1 : 0) | (spec.Channel == "post" ? 2 : 0);
            }
            try
            {
                _requirements = requirements;
                var sources = new List<SpecialScreenCatalog.Family>(requirements.Count);
                foreach (string name in requirements.Keys) sources.Add(SpecialScreenCatalog.Families[name]);
                CancellationToken cancellation = _cancellation.Token;
                string gameRoot = PluginEnvironment.GameRoot;
#if LAYER_CANVAS
                _verification = Task.Run(() => SpecialScreenBundleVerifier.VerifyGroups(gameRoot, sources, cancellation));
#else
                _verification = Task.Run(() => SpecialScreenBundleVerifier.Verify(gameRoot, sources, cancellation));
#endif
                foreach (var spec in SpecialScreenCatalog.Effects.Values)
                {
                    if (!requirements.ContainsKey(spec.Family)) continue;
                    foreach (var parameter in spec.Parameters) Id(parameter.Property);
                    foreach (string property in spec.AlsoBackgroundProperties) Id(property);
                }
                foreach (string name in new[] { "_BaseMap", "_SpecialMap", "_BrightMap", "_CurrentTime", "_FrameCount", "_Aspect", "_R2" }) Id(name);
            }
            catch { Dispose(); throw; }
        }

        private int Id(string property)
        {
            if (!_propertyIds.TryGetValue(property, out int id)) { id = Shader.PropertyToID(property); _propertyIds.Add(property, id); }
            return id;
        }

#if LAYER_CANVAS
        internal bool Accepts(int effect) => effect == 10 || _disabled.Count == 0 ||
            !SpecialScreenCatalog.Effects.TryGetValue(effect, out var spec) || !_disabled.Contains(spec.Family);

        private void Reject(string name, string reason)
        {
            if (!_disabled.Add(name)) return;
            if (Families.TryGetValue(name, out var failed)) failed.Dispose();
            _notices.Add(name);
            ChartExtMod.Log.Warning("[ChartExt] SCREEN " + name + ": " + reason);
        }

        internal bool PrepareFamilies()
        {
            if (!Active || !_verification.IsCompleted) return false;
            if (!_loadsStarted)
            {
                var failures = _verification.GetAwaiter().GetResult();
                foreach (var item in _requirements)
                {
                    string name = item.Key;
                    if (failures.TryGetValue(name, out string reason)) { Reject(name, reason); continue; }
                    try
                    {
                        Families.Add(name, new Family(SpecialScreenCatalog.Families[name],
                            (item.Value & 1) != 0, (item.Value & 2) != 0));
                    }
                    catch (Exception error) { Reject(name, error.Message); }
                }
                _loadsStarted = true;
            }
            foreach (Family family in Families.Values)
            {
                if (family.Ready || _disabled.Contains(family.Spec.Name)) continue;
                try { family.Poll(_owner.gameObject.scene); }
                catch (Exception error) { Reject(family.Spec.Name, error.Message); }
            }
            if (_notices.Count == 0) return false;
            ScreenResourceNotice.Report(string.Join(", ", _notices));
            _notices.Clear();
            return true;
        }
#endif

        internal void Tick(double nowMs)
        {
            if (!Active) return;
            _nowMs = nowMs;
#if !LAYER_CANVAS
            if (!_loadsStarted)
            {
                if (!_verification.IsCompleted) return;
                string error = _verification.GetAwaiter().GetResult();
                if (error != null) throw new InvalidDataException(error);
                foreach (var requirement in _requirements)
                    Families.Add(requirement.Key, new Family(SpecialScreenCatalog.Families[requirement.Key],
                        (requirement.Value & 1) != 0, (requirement.Value & 2) != 0));
                _loadsStarted = true;
            }
#endif
            OrderedPost.Clear();
            foreach (Family family in Families.Values)
            {
#if !LAYER_CANVAS
                try { family.Poll(_owner.gameObject.scene); }
                catch (Exception error) { ChartExtMod.Log.Error("[ChartExt] Screen resource " + family.Spec.Name + " failed: " + error.Message); }
#endif
                family.PostOrder = long.MaxValue; family.BackgroundActive = false;
            }
            Texture source = null;
            foreach (var state in _timeline.States.Values)
                if (state.Active && state.Effect.UsesBackground && Families.TryGetValue(state.Effect.Family, out var ready) && ready.Ready)
                {
#if LAYER_CANVAS
                    try { source = CurrentBackground(); }
                    catch (Exception error)
                    {
                        if (!_missingBackgroundLogged)
                            ChartExtMod.Log.Warning("[ChartExt] SCREEN background read failed: " + error.Message);
                        _missingBackgroundLogged = true;
                    }
#else
                    source = CurrentBackground();
#endif
                    break;
                }
            foreach (var state in _timeline.States.Values)
            {
                if (!state.Active || !Families.TryGetValue(state.Effect.Family, out var family) || !family.Ready) continue;
                if (state.Effect.UsesBackground && source == null || !ImageReady(state)) continue;
                if (state.Effect.UsesBackground) family.BackgroundActive = true;
                if (state.Effect.Channel == "post") family.PostOrder = Math.Min(family.PostOrder, state.Order);
            }
            foreach (Family family in Families.Values)
            {
                if (!family.Ready) continue;
                if (family.BackgroundActive) ResetMaterial(family.BackgroundMaterial, family.Spec.Background, family.BackgroundReset);
                if (family.PostOrder != long.MaxValue) ResetMaterial(family.PostMaterial, family.Spec.Post, family.PostReset);
            }
            foreach (var state in _timeline.States.Values)
            {
                if (!state.Active || !Families.TryGetValue(state.Effect.Family, out var family) || !family.Ready) continue;
                if (state.Effect.UsesBackground && source == null || !ImageReady(state)) continue;
                Material target = state.Effect.Channel == "background" ? family.BackgroundMaterial : family.PostMaterial;
                if (state.Effect.Keyword != null) target.EnableKeyword(state.Effect.Keyword);
                ApplyParameters(target, state);
#if LAYER_CANVAS
                SpecialScreenRuntime.TraceMaterial(state, target);
#endif
                if (state.Effect.Name == "latentduality.blur") target.SetTexture(Id("_SpecialMap"), source);
                else if (state.Effect.Name == "latentduality.hacker_transition" && Images.TryGet(state.Effect.Name, out var targetImage))
                    target.SetTexture(Id("_SpecialMap"), targetImage);
                else if (state.Effect.Name == "memoire.bright" && Images.TryGet(state.Effect.Name, out var brightImage))
                    target.SetTexture(Id("_BrightMap"), brightImage);
                foreach (string property in state.Effect.AlsoBackgroundProperties)
                    family.BackgroundMaterial.SetFloat(Id(property), state.Value[0]);
            }
            foreach (Family family in Families.Values)
            {
                if (!family.Ready) continue;
                if (family.BackgroundActive)
                {
                    if (source != null) family.BackgroundMaterial.SetTexture(Id("_BaseMap"), source);
                    else if (!_missingBackgroundLogged)
                    {
                        _missingBackgroundLogged = true;
                        ChartExtMod.Log.Error("[ChartExt] Special screen background unavailable; background output disabled");
                    }
                }
                family.ShowBackground(family.BackgroundActive && source != null);
                if (family.PostOrder != long.MaxValue) OrderedPost.Add(family);
            }
            if (source == null && _sourceSearches >= 6 && !_missingBackgroundLogged)
                foreach (var state in _timeline.States.Values)
                    if (state.Active && state.Effect.UsesBackground)
                    {
                        _missingBackgroundLogged = true;
                        ChartExtMod.Log.Error("[ChartExt] Special screen current background unavailable; linked background output disabled");
                        break;
                    }
            OrderedPost.Sort(ComparePost);
        }

        private static int ComparePost(Family left, Family right)
        {
            int order = left.PostOrder.CompareTo(right.PostOrder);
            return order != 0 ? order : string.CompareOrdinal(left.Spec.Name, right.Spec.Name);
        }

        private bool ImageReady(SpecialScreenTimeline.State state) =>
            state.Effect.Name != "memoire.bright" && state.Effect.Name != "latentduality.hacker_transition" ||
            Images.TryGet(state.Effect.Name, out _);

        private void ResetMaterial(Material material, SpecialScreenCatalog.MaterialSource source, SpecialScreenCatalog.Parameter[] parameters)
        {
            if (material == null) return;
            foreach (string keyword in source.Keywords) material.DisableKeyword(keyword);
            foreach (var parameter in parameters)
            {
                if (parameter.Component < 0) material.SetFloat(Id(parameter.Property), 0);
                else material.SetVector(Id(parameter.Property), Vector4.zero);
            }
            int frame = Time.frameCount;
            double x = frame * 0.7548776662466927, y = frame * 0.5698402909980532;
            material.SetInt(Id("_FrameCount"), frame);
            material.SetFloat(Id("_CurrentTime"), (float)Math.Max(-3, _nowMs / 1000.0));
            material.SetVector(Id("_R2"), new Vector4((float)(x - Math.Floor(x)), (float)(y - Math.Floor(y)), 0, 0));
            float aspect = Math.Max(1, Camera.pixelWidth) / (float)Math.Max(1, Camera.pixelHeight);
            material.SetVector(Id("_Aspect"), new Vector4(aspect, 1 / aspect, 0, 0));
        }

        private void ApplyParameters(Material target, SpecialScreenTimeline.State state)
        {
            var parameters = state.Effect.Parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];
                if (parameter.Component < 0) target.SetFloat(Id(parameter.Property), state.Value[i]);
                else if (parameter.Component == 0)
                {
                    Vector4 vector = Vector4.zero;
                    for (int j = i; j < parameters.Length && parameters[j].Property == parameter.Property; j++)
                        vector[parameters[j].Component] = state.Value[j];
                    target.SetVector(Id(parameter.Property), vector);
                }
            }
        }

        private Texture CurrentBackground()
        {
            Texture current = BackgroundSkin.ScreenSourceTexture;
            if (current != null) return current;
#if LAYER_CANVAS
            // Standard gameplay assigns its background directly to the scene's
            // Constrained2D. Read the published material, never the pending tuple.
            var scene = ifapp.Game.Scenes.GameScene.IfceRef0034;
            if (scene == null || scene.gameObject.scene.IdentityKey() != SceneHandle) return null;
            var track = scene.track;
            if (track == null || track.Pointer != _owner.Pointer) return null;
            var quad = scene.backgroundObject;
            if (quad != null && quad.gameObject.activeInHierarchy &&
                quad.gameObject.scene.IdentityKey() == SceneHandle)
            {
                var material = quad.IfceRef0038;
                if (material != null && material.HasProperty(Id("_MainTex")))
                {
                    current = material.GetTexture(Id("_MainTex"));
                    if (current != null) return current;
                }
            }
#endif
            if (_sourceBackground != null && _sourceBackground.gameObject.activeInHierarchy &&
                _sourceBackground.gameObject.scene.IdentityKey() == SceneHandle && _sourceBackground.outputQuad != null)
                return ReadTexture(_sourceBackground.outputQuad.IfceRef0038);
            _sourceBackground = null;
            if (_sourceSearches >= 6 || Time.frameCount < _nextSourceSearchFrame) return null;
            _sourceSearches++;
            _nextSourceSearchFrame = Time.frameCount + 60;
            NativeBackground candidateOwner = null;
            Material candidate = null;
            foreach (NativeBackground background in UnityEngine.Object.FindObjectsOfType<NativeBackground>())
            {
                bool owned = false;
                foreach (Family family in Families.Values)
                    if (family.Background != null && family.Background.Pointer == background.Pointer) { owned = true; break; }
                if (owned || !background.gameObject.activeInHierarchy || background.gameObject.scene.IdentityKey() != SceneHandle || background.outputQuad == null) continue;
                Material material = background.outputQuad.IfceRef0038;
                if (ReadTexture(material) == null) continue;
                if (candidate != null && candidate.Pointer != material.Pointer) return null;
                candidate = material; candidateOwner = background;
            }
            _sourceBackground = candidateOwner;
            return ReadTexture(candidate);
        }
        private static Texture ReadTexture(Material material) => material == null ? null :
            material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : material.mainTexture;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; OrderedPost.Clear();
            _images?.Dispose(); _images = null;
            _cancellation.Cancel();
            _cancellation.Dispose();
            foreach (Family family in Families.Values) family.Dispose();
            Families.Clear(); _sourceBackground = null;
        }
    }
}
