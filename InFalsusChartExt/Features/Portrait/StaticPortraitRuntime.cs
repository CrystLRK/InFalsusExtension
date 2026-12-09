using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
#elif BEPINEX
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
#endif

namespace InFalsusChartExt
{
    internal static class StaticPortraitRuntime
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private const string PortraitShader = "Unlit/StenciledUnlitSpriteVertexColorMaskable";
        private const string TextureProperty = "_MainTex";
        private const int MaxFileBytes = 8 * 1024 * 1024;
        private const int MaxEdge = 2048;
        private const int PixelBudget = 8 * 1024 * 1024;

        // The character index and exact main-body C2D material are from the app's
        // four serialized SwappableStandingCharacterContainer arrays.
        private static readonly (string role, string material)[] Roles =
        {
            ("Nia", "Nia_UIcharacterillust"),
            ("Mei", "Mei_UIcharacterillust"),
            ("Ayame", "Ayame_UIcharacterillust"),
            ("Iris", "Iris_UI_characterillust"),
            ("Story", "Story_UIcharacterillust"),
        };

        private static UnityAction<Scene, LoadSceneMode> _loaded;
        private static UnityAction<Scene> _unloaded;
        private static ScenePortraits _active;
        private static string _directory;
        private static bool _warned;

        internal static void Install()
        {
            if (_loaded != null) return;
            try
            {
                var build = BuildProfile.Current;
                if (!string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase))
                    return;

                string root = PluginEnvironment.PluginDataDirectory;
                string directory = Path.Combine(root, "portraits");
                if (!IsLocalDirectory(root) || !IsLocalDirectory(directory))
                    return;
                _directory = directory;
                _loaded = DelegateSupport.ConvertDelegate<UnityAction<Scene, LoadSceneMode>>(
                    new Action<Scene, LoadSceneMode>(OnLoaded));
                _unloaded = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(
                    new Action<Scene>(OnUnloaded));
                SceneManager.add_sceneLoaded(_loaded);
                SceneManager.add_sceneUnloaded(_unloaded);
            }
            catch (Exception error)
            {
                Dispose();
                Warn(error);
            }
        }

        private static bool IsLocalDirectory(string path)
        {
            if (!Directory.Exists(path)) return false;
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
        }

        internal static void Dispose()
        {
            var loaded = _loaded;
            var unloaded = _unloaded;
            _loaded = null;
            _unloaded = null;
            _directory = null;
            try { if (loaded != null) SceneManager.remove_sceneLoaded(loaded); }
            catch (Exception error) { Warn(error); }
            try { if (unloaded != null) SceneManager.remove_sceneUnloaded(unloaded); }
            catch (Exception error) { Warn(error); }
            Release();
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_directory == null || !scene.IsValid() || !scene.isLoaded)
                return;
            try
            {
                if (_active?.SceneHandle == scene.handle)
                    return;
                var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
                scene.GetRootGameObjects(roots);
                HubScene hub = null;
                for (int i = 0; i < roots.Count; i++)
                {
                    HubScene found = roots[i].GetComponent(Il2CppType.Of<HubScene>())?.TryCast<HubScene>();
                    if (found == null) continue;
                    if (hub != null) return;
                    hub = found;
                }
                if (hub == null || !IsLocalDirectory(_directory) ||
                    !IsLocalDirectory(PluginEnvironment.PluginDataDirectory))
                    return;

                Release();
                var next = new ScenePortraits(scene.handle);
                try
                {
                    next.Bind(hub);
                    _active = next;
                }
                catch
                {
                    next.Dispose();
                    throw;
                }
            }
            catch (Exception error) { Warn(error); }
        }

        private static void OnUnloaded(Scene scene)
        {
            if (_active?.SceneHandle == scene.handle)
                Release();
        }

        private static void Release()
        {
            var current = _active;
            _active = null;
            current?.Dispose();
        }

        private static void Warn(Exception error)
        {
            if (_warned) return;
            _warned = true;
            try { ChartExtMod.Log.Warning("[Portrait] static portrait skipped: " + error.Message); }
            catch { }
        }

        private sealed class ScenePortraits : IDisposable
        {
            internal int SceneHandle { get; }
            private readonly List<Binding> _bindings = new(20);
            private readonly HashSet<int> _nodes = new();
            private readonly Texture2D[] _textures = new Texture2D[Roles.Length];
            private readonly bool[] _attempted = new bool[Roles.Length];
            private int _pixels;

            internal ScenePortraits(int sceneHandle) => SceneHandle = sceneHandle;

            internal void Bind(HubScene hub)
            {
                BindContainer(hub.characterContainer);
                var select = hub.characterSelectLayer;
                if (!InScene(select))
                    return;
                BindSelectionSlot(select, select.centerCharacterContainer);
                BindSelectionSlot(select, select.leftCharacterContainer);
                BindSelectionSlot(select, select.rightCharacterContainer);
            }

            private void BindSelectionSlot(CharacterSelectLayer select, SwappableStandingCharacterContainer owner)
            {
                if (InScene(owner) && owner.transform.IsChildOf(select.transform))
                    BindContainer(owner);
            }

            private bool InScene(Component node) =>
                node != null && node.gameObject.scene.handle == SceneHandle;

            private void BindContainer(SwappableStandingCharacterContainer owner)
            {
                if (!InScene(owner)) return;
                var characters = owner.characterToContainer;
                if (characters == null || characters.Length != Roles.Length) return;

                for (int i = 0; i < characters.Length; i++)
                {
                    var standing = characters[i];
                    if (!InScene(standing) || (int)standing._b != i ||
                        !standing.transform.IsChildOf(owner.transform)) continue;
                    var parts = standing._A;
                    if (parts == null || parts.Length == 0) continue;
                    var body = parts[0];
                    if (!InScene(body) || body._d != Constrained2DType.Sprite ||
                        !body.transform.IsChildOf(standing.transform) ||
                        !_nodes.Add(body.GetInstanceID())) continue;

                    var original = body._H;
                    var renderer = body.GetComponent<MeshRenderer>();
                    if (original == null || original.shader == null || renderer == null ||
                        original.shader.name != PortraitShader ||
                        original.name != Roles[i].material ||
                        !original.HasProperty(TextureProperty) ||
                        original.GetTexture(TextureProperty) == null) continue;

                    var texture = GetTexture(i);
                    if (texture == null) continue;
                    var copy = new Material(original)
                    {
                        name = "Ifce.StaticPortrait." + Roles[i].role,
                    };
                    var binding = new Binding(body, renderer, original, copy);
                    _bindings.Add(binding);
                    copy.SetTexture(TextureProperty, texture);
                    // false lets the game create its normal C2D render-queue,
                    // blend and stencil variant from this private template.
                    body._irA(copy, false);
                }
            }

            private Texture2D GetTexture(int index)
            {
                if (_attempted[index]) return _textures[index];
                _attempted[index] = true;
                string path = Path.Combine(_directory, Roles[index].role + ".png");
                if (!File.Exists(path)) return null;

                Texture2D texture = null;
                try
                {
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                        throw new InvalidDataException("portrait symlinks are unsupported");
                    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    if (stream.Length < 45 || stream.Length > MaxFileBytes)
                        throw new InvalidDataException("portrait exceeds its encoded size limit");
                    byte[] png = new byte[(int)stream.Length];
                    for (int offset = 0; offset < png.Length;)
                    {
                        int count = stream.Read(png, offset, png.Length - offset);
                        if (count == 0) throw new EndOfStreamException();
                        offset += count;
                    }
                    var (width, height) = GetPngDimensions(png);
                    int pixels = width * height;
                    if (pixels > PixelBudget - _pixels)
                        throw new InvalidDataException("portrait pixel budget exceeded");
                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ScreenImageDecode.LoadImage(texture, png, markNonReadable: true) ||
                        texture.width != width || texture.height != height)
                        throw new InvalidDataException("portrait PNG failed to decode");
                    texture.name = "Ifce.StaticPortrait." + Roles[index].role;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;
                    _pixels += pixels;
                    _textures[index] = texture;
                    return texture;
                }
                catch (Exception error)
                {
                    if (texture != null) Object.Destroy(texture);
                    Warn(error);
                    return null;
                }
            }

            public void Dispose()
            {
                foreach (var binding in _bindings)
                    binding.Restore();
                foreach (var texture in _textures)
                    if (texture != null) Object.Destroy(texture);
                _bindings.Clear();
            }
        }

        private sealed class Binding
        {
            private readonly Constrained2D _node;
            private readonly MeshRenderer _renderer;
            private readonly Material _original;
            private readonly Material _copy;

            internal Binding(Constrained2D node, MeshRenderer renderer, Material original, Material copy)
            {
                _node = node;
                _renderer = renderer;
                _original = original;
                _copy = copy;
            }

            internal void Restore()
            {
                try
                {
                    if (_node == null || _original == null) return;
                    var material = _node._H;
                    if (material != _copy && material != _original) return;
                    // Cancel a pending C2D write as well as restoring a published
                    // one. Detach the private texture before queuing its destroy.
                    var originalTexture = _original.GetTexture(TextureProperty);
                    var replacement = _copy.GetTexture(TextureProperty);
                    _copy.SetTexture(TextureProperty, originalTexture);
                    if (material == _copy && replacement != null && _renderer != null)
                    {
                        var rendered = _renderer.sharedMaterial;
                        if (rendered != null && rendered != _original &&
                            rendered.GetTexture(TextureProperty) == replacement)
                            rendered.SetTexture(TextureProperty, originalTexture);
                    }
                    _node._irA(_original, false);
                }
                catch (Exception error) { Warn(error); }
                finally { if (_copy != null) Object.Destroy(_copy); }
            }
        }

        internal static (int width, int height) GetPngDimensions(ReadOnlySpan<byte> png)
        {
            if (png.Length < 45 || BinaryPrimitives.ReadUInt64BigEndian(png) != 0x89504E470D0A1A0AUL ||
                BinaryPrimitives.ReadUInt32BigEndian(png[8..]) != 13 ||
                BinaryPrimitives.ReadUInt32BigEndian(png[12..]) != 0x49484452)
                throw new InvalidDataException("portrait is not a PNG");
            int width = BinaryPrimitives.ReadInt32BigEndian(png[16..]);
            int height = BinaryPrimitives.ReadInt32BigEndian(png[20..]);
            if (width < 1 || height < 1 || width > MaxEdge || height > MaxEdge ||
                png[24] != 8 || png[25] != 6 || png[26] != 0 || png[27] != 0 || png[28] != 0)
                throw new InvalidDataException("portrait must be an 8-bit RGBA PNG at most 2048 pixels per side");

            bool hasData = false;
            for (int offset = 33; offset <= png.Length - 12;)
            {
                int length = BinaryPrimitives.ReadInt32BigEndian(png[offset..]);
                if (length < 0 || length > png.Length - offset - 12)
                    break;
                uint type = BinaryPrimitives.ReadUInt32BigEndian(png[(offset + 4)..]);
                offset += length + 12;
                if (type == 0x49484452) break;
                if (type == 0x49444154) hasData = true;
                if (type == 0x49454E44)
                {
                    if (hasData && length == 0 && offset == png.Length)
                        return (width, height);
                    break;
                }
            }
            throw new InvalidDataException("portrait PNG chunk boundaries are invalid");
        }
    }
}
