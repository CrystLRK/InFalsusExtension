using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Only chart-owned image bytes and Texture2D instances; never original asset textures.</summary>
    internal sealed class ScreenImageResources : IDisposable
    {
        private sealed class Image
        {
            internal string Path, Error;
            internal byte[] Bytes;
            internal Texture2D Texture;
        }
        private sealed class Manifest
        {
            internal readonly Dictionary<string, Image> Images = new(StringComparer.Ordinal);
            internal readonly Dictionary<string, string> Effects = new(StringComparer.Ordinal);
            internal string Error;
        }
        private readonly CancellationTokenSource _cancel = new();
        private readonly Task<Manifest> _loading;
        private Manifest _manifest;
        private bool _disposed;
        private readonly HashSet<string> _reported = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Slots = new(StringComparer.Ordinal) {
            ["memoire.bright"] = "secondImage", ["latentduality.hacker_transition"] = "secondImage",
            ["common.filmgrain"] = "grainTexture"
        };

        internal ScreenImageResources()
        {
            string chartPath = null;
            if (CustomSong.Lifecycle.CustomSongRuntime.TryGetChartByAnyKey(ChartExtState.LastChartName, out var chart))
                chartPath = chart?.SourcePath;
            CancellationToken token = _cancel.Token;
            CustomPreparedBindingScope.TryGet(ChartExtState.LastChartName, out var prepared);
            _loading = Task.Run(() => Read(chartPath, token, prepared?.Screen));
        }

        internal bool TryGet(string effect, out Texture texture)
        {
            texture = null;
            if (_disposed) return false;
            if (_manifest == null)
            {
                if (!_loading.IsCompleted) return false;
                try { _manifest = _loading.GetAwaiter().GetResult(); }
                catch (Exception error) { _manifest = new Manifest { Error = error.Message }; }
            }
            if (_manifest.Error != null) return Missing(effect, _manifest.Error);
            if (!_manifest.Effects.TryGetValue(effect, out string id))
                return Missing(effect, "资源槽未配置");
            Image image = _manifest.Images[id];
            if (image.Error != null) return Missing(effect, id + " / " + image.Path + " / " + image.Error);
            if (image.Texture == null)
            {
                try
                {
                    var created = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    try
                    {
                        if (!ScreenImageDecode.LoadImage(created, image.Bytes, true))
                            throw new InvalidDataException("图片解码失败");
                        if (_disposed)
                        {
                            UnityEngine.Object.Destroy(created);
                            return false;
                        }
                        created.name = "Ifce.Screen.Image." + id;
                        created.wrapMode = TextureWrapMode.Clamp;
                        image.Texture = created;
                    }
                    catch { UnityEngine.Object.Destroy(created); throw; }
                    finally { image.Bytes = null; }
                }
                catch (Exception error)
                {
                    if (_disposed) return false;
                    image.Error = error.Message;
                    return Missing(effect, id + " / " + image.Path + " / " + image.Error);
                }
            }
            texture = image.Texture;
            return true;
        }

        private bool Missing(string effect, string reason)
        {
            if (_reported.Add(effect)) ScreenResourceNotice.Report(effect + ": " + reason);
            return false;
        }

        private static void Keys(JsonElement value, params string[] allowed)
        {
            if (value.ValueKind != JsonValueKind.Object) throw new InvalidDataException("清单项必须为对象");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in value.EnumerateObject())
                if (!seen.Add(item.Name) || Array.IndexOf(allowed, item.Name) < 0)
                    throw new InvalidDataException("清单有重复或未知键：" + item.Name);
            if (seen.Count != allowed.Length) throw new InvalidDataException("清单缺少必要键");
        }

        private static Manifest Read(string chartPath, CancellationToken token, CustomPreparedBindings.Document prepared)
        {
            var result = new Manifest();
            try
            {
                if (string.IsNullOrEmpty(chartPath) && prepared == null) throw new InvalidDataException("未找到本谱文件归属");
                string file = prepared?.Path ?? Path.ChangeExtension(chartPath, ".screen.json");
                JsonDocument document;
                if (prepared != null)
                {
                    if (prepared.Error != null) throw new InvalidDataException(prepared.Error);
                    document=prepared.ParseJson();
                }
                else
                {
                    if (!File.Exists(file)) throw new FileNotFoundException("未提供本谱.screen.json", file);
                    if (new FileInfo(file).Length > 1024 * 1024) throw new InvalidDataException("资源清单超过1MiB");
                    document=JsonDocument.Parse(File.ReadAllBytes(file));
                }
                using var doc = document;
                var root = doc.RootElement;
                Keys(root, "schema", "images", "effects");
                if (root.GetProperty("schema").GetString() != "ifce.screen-resources.1")
                    throw new InvalidDataException("资源清单版本错误");
                string directory = Path.GetDirectoryName(Path.GetFullPath(file));
                var images = root.GetProperty("images");
                if (images.ValueKind != JsonValueKind.Object) throw new InvalidDataException("images必须为对象");
                long totalPixels = 0, totalBytes = 0;
                foreach (var entry in images.EnumerateObject())
                {
                    token.ThrowIfCancellationRequested();
                    if (result.Images.Count >= 32) throw new InvalidDataException("本谱图片超过32项");
                    if (!Regex.IsMatch(entry.Name, "^[A-Za-z0-9_-]{1,64}$") || result.Images.ContainsKey(entry.Name))
                        throw new InvalidDataException("资源ID非法或重复");
                    Keys(entry.Value, "path");
                    string relative = entry.Value.GetProperty("path").GetString();
                    var image = new Image { Path = relative };
                    result.Images.Add(entry.Name, image);
                    try
                    {
                        string path = SafePath(directory, relative);
                        var info = new FileInfo(path);
                        if (!info.Exists || info.Length <= 0 || info.Length > 32L * 1024 * 1024)
                            throw new InvalidDataException("图片缺失、空文件或超过32MiB");
                        if (totalBytes + info.Length > 128L * 1024 * 1024) throw new InvalidDataException("本谱编码图片总量超过128MiB");
                        image.Bytes = File.ReadAllBytes(path);
                        var size = ImageSize(image.Bytes);
                        if (size.width <= 0 || size.height <= 0 || size.width > 4096 || size.height > 4096)
                            throw new InvalidDataException("图片尺寸非法或超过4096");
                        long pixels = (long)size.width * size.height * 4;
                        if (totalPixels + pixels > 128L * 1024 * 1024) throw new InvalidDataException("本谱图片RGBA预算超过128MiB");
                        totalPixels += pixels;
                        totalBytes += image.Bytes.Length;
                    }
                    catch (Exception error) when (error is not OperationCanceledException) { image.Error = error.Message; image.Bytes = null; }
                }
                var effects = root.GetProperty("effects");
                if (effects.ValueKind != JsonValueKind.Object) throw new InvalidDataException("effects必须为对象");
                foreach (var effect in effects.EnumerateObject())
                {
                    if (!Slots.TryGetValue(effect.Name, out var slot) || result.Effects.ContainsKey(effect.Name))
                        throw new InvalidDataException("未知或重复效果资源项：" + effect.Name);
                    Keys(effect.Value, slot);
                    string id = effect.Value.GetProperty(slot).GetString();
                    if (id == null || !result.Images.ContainsKey(id)) throw new InvalidDataException("未知图片引用：" + effect.Name);
                    result.Effects.Add(effect.Name, id);
                }
                token.ThrowIfCancellationRequested();
            }
            catch (Exception error) { result.Error = error.Message; }
            return result;
        }

        private static string SafePath(string root, string relative)
        {
            if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) || relative.Contains(':'))
                throw new InvalidDataException("图片必须为曲包内相对路径");
            string normalized = relative.Replace('\\', '/');
            foreach (string part in normalized.Split('/'))
                if (part.Length == 0 || part == "." || part == "..") throw new InvalidDataException("图片路径越界");
            string path = Path.GetFullPath(Path.Combine(root, normalized));
            if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("图片路径越界");
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") throw new InvalidDataException("仅支持PNG/JPEG");
            for (string current = path; !string.Equals(current, root, StringComparison.OrdinalIgnoreCase); current = Path.GetDirectoryName(current))
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("图片路径不能包含链接");
            return path;
        }

        private static (int width, int height) ImageSize(byte[] b)
        {
            int U16(int p) => (b[p] << 8) | b[p + 1];
            int U32(int p) => (b[p] << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3];
            if (b.Length >= 24 && b[0] == 137 && b[1] == 80 && b[2] == 78 && b[3] == 71 &&
                b[4] == 13 && b[5] == 10 && b[6] == 26 && b[7] == 10 && U32(12) == 0x49484452)
                return (U32(16), U32(20));
            if (b.Length > 4 && b[0] == 255 && b[1] == 216)
            {
                int p = 2;
                while (p + 4 <= b.Length)
                {
                    if (b[p++] != 255) break;
                    while (p < b.Length && b[p] == 255) p++;
                    if (p >= b.Length) break;
                    int marker = b[p++];
                    if (marker == 217 || marker == 218) break;
                    if (marker == 1 || marker >= 208 && marker <= 215) continue;
                    if (p + 2 > b.Length) break;
                    int len = U16(p);
                    if (len < 2 || p + len > b.Length) break;
                    if (len >= 7 && marker >= 192 && marker <= 207 && marker != 196 && marker != 200 && marker != 204)
                        return (U16(p + 5), U16(p + 3));
                    p += len;
                }
            }
            throw new InvalidDataException("非法PNG/JPEG头");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _cancel.Cancel(); _cancel.Dispose();
            if (_manifest != null)
                foreach (var image in _manifest.Images.Values)
                {
                    if (image.Texture != null) UnityEngine.Object.Destroy(image.Texture);
                    image.Texture = null; image.Bytes = null;
                }
        }
    }

    internal static class ScreenResourceNotice
    {
#if LAYER_CANVAS
        private static readonly PlaybackNotice View = new("IFCE.ScreenNotice", 140);
#endif
        private static readonly Queue<string> Pending = new();
#if !LAYER_CANVAS
        private static string _current;
        private static float _until;
#endif
        internal static void Report(string message)
        {
            ChartExtMod.Log.Warning("[ChartExt] Screen effect disabled: " + message);
            if (Pending.Count < 8) Pending.Enqueue(message);
        }
#if LAYER_CANVAS
        internal static void Tick()
        {
            View.Tick();
            if (!View.Active && Pending.Count != 0)
            {
                View.Report("screen effect disabled\n" + Pending.Dequeue(), 8);
                View.Tick();
            }
        }
        internal static void Clear() { Pending.Clear(); View.Clear(); }
#else
        internal static void OnGUI()
        {
            if (_current != null && Time.realtimeSinceStartup >= _until) _current = null;
            if (_current == null && Pending.Count != 0) { _current = Pending.Dequeue(); _until = Time.realtimeSinceStartup + 8; }
            if (_current == null) return;
            GUI.Box(new Rect(20, 20, Math.Min(Screen.width - 40, 1100), 68), "screen effect disabled\n" + _current);
        }
        internal static void Clear() { Pending.Clear(); _current = null; }
#endif
    }
}
