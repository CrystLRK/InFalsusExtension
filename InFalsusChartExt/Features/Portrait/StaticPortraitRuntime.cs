using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FileAction = InFalsusChartExt.PortraitFiles.Action;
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
        private const int MaxEdge = 4096;
        private const int PixelBudget = 5 * MaxEdge * MaxEdge;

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
                if (hub == null) return;
                string root = PluginEnvironment.PluginDataDirectory;
                Directory.CreateDirectory(root);
                if (!IsLocalDirectory(root)) return;
                Directory.CreateDirectory(_directory);
                if (!IsLocalDirectory(_directory)) return;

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

        private static Task _lastWriter;
        internal static void Tick()
        {
            var scene = _active;
            if (scene == null || !scene.Pending) return;
            try { scene.Advance(); }
            catch (Exception error)
            {
                scene.Cancel();
                Warn(error);
            }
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
            private readonly PortraitFiles _files = new(_directory, GameHash + "/" + MetadataHash);
            private readonly List<(int Index, Constrained2D Body, Material Material, MeshRenderer Renderer)> _targets = new(20);
            private readonly Texture2D[] _sources = new Texture2D[Roles.Length];
            private readonly bool[] _conflict = new bool[Roles.Length];
            private readonly Queue<(int Index, PortraitFiles.Job Job)> _jobs = new();
            private readonly CancellationTokenSource _stop = new();
            private int _checks, _exports, _checked, _exported;
            private float _start;
            private bool _showing;
            private Task<string> _work;
            private string _temp;
            internal bool Pending => _jobs.Count != 0;
            private int _pixels;

            internal ScenePortraits(int sceneHandle) => SceneHandle = sceneHandle;

            internal void Bind(HubScene hub)
            {
                BindContainer(hub.characterContainer);
                var select = hub.characterSelectLayer;
                if (InScene(select))
                {
                    BindSelectionSlot(select, select.centerCharacterContainer);
                    BindSelectionSlot(select, select.leftCharacterContainer);
                    BindSelectionSlot(select, select.rightCharacterContainer);
                }
                var checks = new List<(int, PortraitFiles.Job)>();
                for (int i = 0; i < Roles.Length; i++)
                {
                    var source = _sources[i];
                    if (source == null || _conflict[i]) continue;
                    try
                    {
                        int w = source.width, h = source.height;
                        if (w < 1 || h < 1 || w > MaxEdge || h > MaxEdge)
                            throw new InvalidDataException("invalid original dimensions");
                        var kind = _files.Inspect(Roles[i].role, w, h, out var png);
                        if (kind == FileAction.Replace) Apply(i, png);
                        else if (kind != FileAction.Original)
                        {
                            var item = (i, new PortraitFiles.Job(Roles[i].role, w, h, kind));
                            if (kind == FileAction.Check) checks.Add(item);
                            else _jobs.Enqueue(item);
                        }
                    }
                    catch (Exception error) { Report(i, error); }
                }
                _exports = _jobs.Count;
                _checks = checks.Count;
                foreach (var check in checks) _jobs.Enqueue(check);
                if (Pending) _start = Time.realtimeSinceStartup;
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

                    var source = original.GetTexture(TextureProperty).TryCast<Texture2D>();
                    if (source == null) continue;
                    if (_sources[i] != null && _sources[i] != source) _conflict[i] = true;
                    _sources[i] = source;
                    _targets.Add((i, body, original, renderer));
                }
            }

            private static void Report(int index, Exception error)
            {
                try { ChartExtMod.Log.Warning("[Portrait] " + Roles[index].role + " skipped: " + error.Message); }
                catch { }
            }

            private void Apply(int index, byte[] png)
            {
                var texture = Decode(index, png);
                foreach (var target in _targets)
                {
                    if (target.Index != index || !InScene(target.Body) || target.Renderer == null ||
                        target.Material == null || target.Body._H != target.Material ||
                        target.Material.GetTexture(TextureProperty) != _sources[index]) continue;
                    var copy = new Material(target.Material) { name = "Ifce.StaticPortrait." + Roles[index].role };
                    _bindings.Add(new Binding(target.Body, target.Renderer, target.Material, copy));
                    copy.SetTexture(TextureProperty, texture);
                    target.Body._irA(copy, false);
                }
            }

            private Texture2D Decode(int index, byte[] png)
            {
                Texture2D texture = null;
                try
                {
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
                catch
                {
                    if (texture != null) Object.Destroy(texture);
                    throw;
                }
            }

            internal void Advance()
            {
                if (Time.realtimeSinceStartup - _start >= 60f)
                    throw new TimeoutException("portrait preparation timed out");
                var (index, job) = _jobs.Peek();
                if (!_showing)
                {
                    string stage = job.Kind == FileAction.Check
                        ? $"CHECKING PORTRAITS  {++_checked}/{_checks}"
                        : $"EXPORTING PORTRAITS  {++_exported}/{_exports}";
                    if (!StartupLoadingScreen.ShowPortraitProgress(stage + "  " + job.Role.ToUpperInvariant()))
                        throw new InvalidOperationException("loading canvas unavailable");
                    _showing = true;
                    return; // Give the status line a frame before the GPU readback.
                }
                if (_work == null && _lastWriter is { IsCompleted: false }) return;
                if (_work is { IsCompleted: false }) return;
                try
                {
                    if (!IsLocalDirectory(PluginEnvironment.PluginDataDirectory) || !IsLocalDirectory(_directory))
                        throw new IOException("portrait directory changed");
                    if (_work == null)
                    {
                        var pixels = ReadOriginal(_sources[index]);
                        var token = _stop.Token;
                        string path = _temp = _files.TemporaryPath();
                        _work = Task.Run(() => PortraitFiles.Encode(path, job, pixels, token), token);
                        _lastWriter = _work;
                        return;
                    }
                    string hash = _work.GetAwaiter().GetResult();
                    _files.Publish(job, _temp, hash);
                    if (job.Kind == FileAction.Check &&
                        _files.Inspect(job.Role, job.Width, job.Height, out var png) == FileAction.Replace)
                        Apply(index, png);
                }
                catch (Exception error) { Report(index, error); }
                PortraitFiles.Discard(_temp);
                _temp = null;
                _work = null;
                _showing = false;
                _jobs.Dequeue();
                if (!Pending) StartupLoadingScreen.EndPortraitProgress();
            }

            internal void Cancel()
            {
                if (!Pending) return;
                _jobs.Clear();
                _stop.Cancel();
                if (_work != null)
                    _lastWriter = _work.ContinueWith(DiscardCancelled, _temp, CancellationToken.None,
                        TaskContinuationOptions.None, TaskScheduler.Default);
                StartupLoadingScreen.EndPortraitProgress();
            }

            private static void DiscardCancelled(Task<string> done, object temp)
            {
                _ = done.Exception;
                PortraitFiles.Discard((string)temp);
            }

            public void Dispose()
            {
                Cancel();
                _stop.Dispose();
                foreach (var binding in _bindings)
                    binding.Restore();
                foreach (var texture in _textures)
                    if (texture != null) Object.Destroy(texture);
                _bindings.Clear();
            }
        }

        private static byte[] ReadOriginal(Texture2D source)
        {
            int width = source.width, height = source.height;
            var previous = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            var staging = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            Texture2D reader = null;
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, staging);
                RenderTexture.active = staging;
                reader = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
                reader.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                var pixels = reader.GetRawTextureData();
                if (pixels == null || pixels.Length != width * height * 4)
                    throw new InvalidOperationException("Incomplete portrait texture");
                return pixels.AsSpan().ToArray();
            }
            finally
            {
                GL.sRGBWrite = srgb;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(staging);
                if (reader != null) Object.Destroy(reader);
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
                throw new InvalidDataException("portrait must be an 8-bit RGBA PNG at most 4096 pixels per side");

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
