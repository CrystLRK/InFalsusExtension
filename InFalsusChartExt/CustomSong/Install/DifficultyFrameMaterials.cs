using System;
using System.Collections.Generic;
using InFalsusChartExt.CustomSong.Discovery;
using UnityEngine;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2Cppifapp.Game.UI.Common;
#elif BEPINEX
using ifapp.Game.UI.Common;
#endif

namespace InFalsusChartExt
{
    internal sealed class DifficultyFrameMaterials
    {
        private const string Shader = "Unlit/StenciledUnlitSpriteVertexColorMaskable";
        private const string MainTexture = "_MainTex";
        private const int TextureBudget = 8 * 1024 * 1024;
        private readonly Dictionary<int, SourceImage> _sources = new();
        private readonly Dictionary<(int Source, DifficultyTitleRgb Rgb), Entry> _textures = new();
        private int _pixels;
        private int _bytes;

        private static readonly string[] PackFrames =
        {
            "songcard-dificulty-easy", "songcard-dificulty-medium",
            "songcard-dificulty-hard", "songcard-dificulty-xhardard",
        };
        private static readonly string[] ResultsFrames =
        {
            "songdiff-frame-easy", "songdiff-frame-medium",
            "songdiff-frame-hard", "songdiff-frame-xtreme",
        };

        internal Binding Bind(Constrained2D node, Material original, int slot, bool results, DifficultyTitleRgb rgb)
        {
            if (node == null || original == null || slot < 0 || slot >= PackFrames.Length ||
                node._d != (results ? Constrained2DType.Sprite : Constrained2DType.Sprite9Slice) ||
                node._H != original || original.shader == null || original.shader.name != Shader ||
                original.name != (results ? ResultsFrames : PackFrames)[slot]) return null;
            var source = original.GetTexture(MainTexture)?.TryCast<Texture2D>();
            if (source == null || source.width != (results ? 1024 : 256) ||
                source.height != (results ? 1024 : 64) || source.mipmapCount != 1)
                return null;

            return BindTexture(node, original, source, rgb);
        }

        internal Binding BindAccent(Constrained2D node, DifficultyTitleRgb rgb)
        {
            if (node == null || node._d is not (Constrained2DType.Sprite or Constrained2DType.Sprite9Slice))
                return null;
            var original = node._H;
            if (original == null || original.shader == null || original.shader.name != Shader)
                return null;
            var source = original.GetTexture(MainTexture)?.TryCast<Texture2D>();
            if (source == null || source.width < 1 || source.height < 1 ||
                (long)source.width * source.height * 4 > TextureBudget)
                return null;
            return BindTexture(node, original, source, rgb);
        }

        private Binding BindTexture(Constrained2D node, Material original, Texture2D source, DifficultyTitleRgb rgb)
        {
            var key = (source.GetInstanceID(), rgb);
            if (!_textures.TryGetValue(key, out var entry))
            {
                int bytes = checked(source.width * source.height * 4);
                if (_bytes + bytes > TextureBudget) return null;
                if (_sources.TryGetValue(key.Item1, out var input) && input.Texture != source)
                {
                    _sources.Remove(key.Item1);
                    _pixels -= input.Bytes.Length;
                    input = null;
                }
                if (input == null)
                {
                    if (_pixels + bytes > TextureBudget) return null;
                    input = new SourceImage(source, ReadOriginal(source));
                    _sources.Add(key.Item1, input);
                    _pixels += bytes;
                }
                entry = new Entry(CreateTexture(source, input.Bytes, rgb), bytes);
                _textures.Add(key, entry);
                _bytes += bytes;
            }
            entry.Users++;
            Material material = null;
            try
            {
                material = new Material(original) { name = "IFCE Difficulty Frame" };
                material.SetTexture(MainTexture, entry.Texture);
                var binding = new Binding(this, node, original, source, material, key);
                node._irA(material, false);
                return binding;
            }
            catch
            {
                if (material != null)
                {
                    if (node != null && node._H == material) node._irA(original, false);
                    Object.Destroy(material);
                }
                Release(key);
                throw;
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
                    throw new InvalidOperationException("Incomplete frame texture");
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

        private static unsafe Texture2D CreateTexture(Texture2D source, byte[] pixels, DifficultyTitleRgb rgb)
        {
            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false)
            {
                filterMode = source.filterMode,
                wrapModeU = source.wrapModeU,
                wrapModeV = source.wrapModeV,
                anisoLevel = source.anisoLevel,
            };
            try
            {
                var painted = new byte[pixels.Length];
                for (int i = 0; i < painted.Length; i += 4)
                {
                    byte value = Math.Max(pixels[i], Math.Max(pixels[i + 1], pixels[i + 2]));
                    painted[i] = Shade(rgb.Red, value);
                    painted[i + 1] = Shade(rgb.Green, value);
                    painted[i + 2] = Shade(rgb.Blue, value);
                    painted[i + 3] = pixels[i + 3];
                }
                fixed (byte* start = painted) texture.LoadRawTextureData((IntPtr)start, painted.Length);
                texture.Apply(false, true);
                return texture;
            }
            catch
            {
                Object.Destroy(texture);
                throw;
            }
        }

        private static byte Shade(byte channel, byte value) => (byte)((channel * value + 127) / 255);

        private void Release((int Source, DifficultyTitleRgb Rgb) key)
        {
            var entry = _textures[key];
            if (--entry.Users != 0) return;
            _textures.Remove(key);
            _bytes -= entry.Bytes;
            Object.Destroy(entry.Texture);
        }

        internal void ClearSources()
        {
            _sources.Clear();
            _pixels = 0;
        }

        private sealed class Entry
        {
            internal readonly Texture2D Texture;
            internal readonly int Bytes;
            internal int Users;

            internal Entry(Texture2D texture, int bytes)
            {
                Texture = texture;
                Bytes = bytes;
            }
        }

        private sealed class SourceImage
        {
            internal readonly Texture2D Texture;
            internal readonly byte[] Bytes;

            internal SourceImage(Texture2D texture, byte[] bytes)
            {
                Texture = texture;
                Bytes = bytes;
            }
        }

        internal sealed class Binding
        {
            private readonly DifficultyFrameMaterials _owner;
            private readonly Constrained2D _node;
            private readonly Material _original, _material;
            private readonly Texture _source;
            private readonly (int Source, DifficultyTitleRgb Rgb) _key;

            internal Binding(DifficultyFrameMaterials owner, Constrained2D node, Material original, Texture source,
                Material material, (int Source, DifficultyTitleRgb Rgb) key)
            {
                _owner = owner;
                _node = node;
                _original = original;
                _source = source;
                _material = material;
                _key = key;
            }

            internal bool Matches(Constrained2D node, Material original, DifficultyTitleRgb rgb)
            {
                if (_node == null || _node != node || _original != original || _key.Rgb != rgb) return false;
                if (node._H == original) node._irA(_material, false);
                return node._H == _material;
            }

            internal bool IsCurrent => _node != null && _node._H == _material;

            internal void Dispose()
            {
                try
                {
                    if (_material != null) _material.SetTexture(MainTexture, _source);
                    if (_node != null && _original != null && _node._H == _material)
                        _node._irA(_original, false);
                }
                finally
                {
                    if (_material != null) Object.Destroy(_material);
                    _owner.Release(_key);
                }
            }
        }
    }
}
