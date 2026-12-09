using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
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
        private const int DefaultTextureBudget = 8 * 1024 * 1024;
        private readonly int _textureBudget;
        private readonly bool _cacheSources;
        private readonly Dictionary<int, SourceImage> _sources = new();
        private readonly Dictionary<TextureKey, Entry> _textures = new();
        private static readonly List<Binding> Pending = new();
        private static readonly List<Binding> Retiring = new();
        private static MaterialPropertyBlock _properties;
        private static bool _warned;
        private int _pixels;
        private int _bytes;
        private ulong _textureUse;

        internal readonly record struct TextureKey(int Source, int Slot, bool Neutral, DifficultyTitleRgb Rgb);

        internal DifficultyFrameMaterials(int textureBudget = DefaultTextureBudget, bool cacheSources = true)
        {
            _textureBudget = textureBudget;
            _cacheSources = cacheSources;
        }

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
                original.shader == null || original.shader.name != Shader ||
                original.name != (results ? ResultsFrames : PackFrames)[slot]) return null;
            var source = original.GetTexture(MainTexture)?.TryCast<Texture2D>();
            if (source == null || source.width != (results ? 1024 : 256) ||
                source.height != (results ? 1024 : 64) || source.mipmapCount != 1)
                return null;

            return Queue(node, original, source, slot, rgb, neutral: false);
        }

        internal Binding BindSmallCard(Constrained2D node, Material original, int slot, DifficultyTitleRgb rgb)
        {
            if (node == null || node._d != Constrained2DType.Sprite || (uint)slot >= PackFrames.Length ||
                original == null || original.name != PackFrames[slot])
                return null;
            return BindLayer(node, original, slot, rgb);
        }

        internal Binding BindLayer(Constrained2D node, Material original, int paletteSlot, DifficultyTitleRgb rgb,
            bool neutral = false, bool bindSpriteSource = false)
        {
            if (node == null || (uint)paletteSlot >= PackFrames.Length ||
                node._d is not (Constrained2DType.Sprite or Constrained2DType.Sprite9Slice) ||
                original == null || original.shader == null || original.shader.name != Shader)
                return null;
            var source = original.GetTexture(MainTexture)?.TryCast<Texture2D>();
            if (original.name == "WhiteMat" || source == null || source.width < 1 || source.height < 1 ||
                source.mipmapCount != 1 ||
                (long)source.width * source.height * 4 > _textureBudget)
                return null;
            return Queue(node, original, source, paletteSlot, rgb, neutral, bindSpriteSource);
        }

        internal MaterialCopy CopyLayer(Material original, int slot, DifficultyTitleRgb rgb)
        {
            if (original == null || original.shader == null || original.shader.name != Shader ||
                (uint)slot >= PackFrames.Length)
                return null;
            var source = original.GetTexture(MainTexture)?.TryCast<Texture2D>();
            if (source == null || source.mipmapCount != 1 ||
                (long)source.width * source.height * 4 > _textureBudget)
                return null;
            var key = new TextureKey(source.GetInstanceID(), slot, true, rgb);
            var entry = Acquire(source, key);
            if (entry == null) return null;
            Material material = null;
            try
            {
                material = new Material(original) { name = "IFCE Rehearsal " + original.name };
                material.SetTexture(MainTexture, entry.Texture);
                return new MaterialCopy(this, key, material);
            }
            catch
            {
                if (material != null) Object.Destroy(material);
                Release(key);
                throw;
            }
        }

        internal sealed class MaterialCopy : IDisposable
        {
            private readonly DifficultyFrameMaterials _owner;
            private readonly TextureKey _key;
            internal Material Material { get; private set; }

            internal MaterialCopy(DifficultyFrameMaterials owner, TextureKey key, Material material)
            {
                _owner = owner;
                _key = key;
                Material = material;
            }

            public void Dispose()
            {
                var material = Material;
                Material = null;
                if (material is null) return;
                try { Object.Destroy(material); }
                finally { _owner.Release(_key); }
            }
        }

        internal static ColorBinding TintColor(Constrained2D node, DifficultyTitleRgb rgb, bool keepBrightness = false)
        {
            if (node == null || node._d is not (Constrained2DType.Sprite or Constrained2DType.Sprite9Slice))
                return default;
            return ApplyLocalTint(node, rgb, keepBrightness);
        }

        internal static ColorBinding TintLoadingTitleShadow(Constrained2D node, DifficultyTitleRgb rgb)
        {
            if (node == null || node._d != Constrained2DType.FastText || node.gameObject.name != "DifficultyValueShadow")
                return default;
            return ApplyLocalTint(node, rgb, keepBrightness: true);
        }

        internal static ColorBinding TintDifficultyText(Constrained2D node, DifficultyTitleRgb theme)
        {
            if (node == null || node._d != Constrained2DType.FastText)
                return default;
            return ApplyLocalTint(node, SelectedNameColor(theme), keepBrightness: false);
        }

        internal static Color ThemeTextColor(DifficultyTitleRgb theme, float alpha)
        {
            var pale = SelectedNameColor(theme);
            return new Color(pale.Red / 255f, pale.Green / 255f, pale.Blue / 255f, alpha);
        }

        internal static ColorBinding TintRatingText(Constrained2D node, DifficultyTitleRgb theme)
        {
            if (node == null || node._d != Constrained2DType.FastText || node.constrained2DTransform.disableColor)
                return default;
            var original = node._E;
            var tint = ThemeTextColor(theme, original.a);
            node._KrA(tint);
            return new ColorBinding(node, original, tint, Rating: true);
        }

        private static DifficultyTitleRgb SelectedNameColor(DifficultyTitleRgb theme)
        {
            int peak = Math.Max(theme.Red, Math.Max(theme.Green, theme.Blue));
            return peak == 0 ? new DifficultyTitleRgb(255, 255, 255) :
                new DifficultyTitleRgb(LightenChannel(theme.Red, peak),
                    LightenChannel(theme.Green, peak), LightenChannel(theme.Blue, peak));
        }

        // Round the normalized theme at 25% over white using integer arithmetic.
        private static byte LightenChannel(byte channel, int peak) =>
            (byte)((255 * (3 * peak + channel) + 2 * peak) / (4 * peak));

        private static ColorBinding ApplyLocalTint(Constrained2D node, DifficultyTitleRgb rgb, bool keepBrightness)
        {
            if (node.constrained2DTransform.disableColor) return default;
            var original = node._E;
            float scale = (keepBrightness ? Mathf.Max(original.r, Mathf.Max(original.g, original.b)) : 1f) / 255f;
            var tint = new Color(rgb.Red * scale, rgb.Green * scale, rgb.Blue * scale);
            node._grA(tint.r, tint.g, tint.b);
            return new ColorBinding(node, original, tint);
        }

        internal readonly record struct ColorBinding(Constrained2D Node, Color Original, Color Tint, bool Rating = false)
        {
            internal void Dispose()
            {
                try
                {
                    if (Node == null) return;
                    var current = Node._E;
                    if (current.r == Tint.r && current.g == Tint.g && current.b == Tint.b)
                    {
                        if (Rating) Node._KrA(new Color(Original.r, Original.g, Original.b, current.a));
                        else Node._grA(Original.r, Original.g, Original.b);
                    }
                }
                catch (Exception error) { Warn(error); }
            }
        }

        private Binding Queue(Constrained2D node, Material original, Texture2D source, int slot,
            DifficultyTitleRgb rgb, bool neutral, bool bindSpriteSource = false)
        {
            if (Retiring.Count >= 128) return null;
            if (Pending.Count >= 256)
            {
                Pending.RemoveAll(binding => !binding.IsCurrent);
                if (Pending.Count >= 256) return null;
            }
            var renderer = node.GetComponent<MeshRenderer>();
            if (renderer == null) return null;
            var binding = new Binding(this, node, renderer, original, source,
                new TextureKey(source.GetInstanceID(), slot, neutral, rgb), bindSpriteSource);
            Pending.Add(binding);
            return binding;
        }

        internal static void Flush()
        {
            for (int i = Retiring.Count - 1; i >= 0; i--)
                if (Retiring[i].Detach()) Retiring.RemoveAt(i);
            for (int i = Pending.Count - 1; i >= 0; i--)
                if (Pending[i].Publish()) Pending.RemoveAt(i);
        }

        internal static Material SpriteTemplate(Constrained2D node)
        {
            var current = node._H;
            foreach (var binding in Retiring)
                if (binding.TryGetSpriteTemplate(node, current, out var template)) return template;
            return current;
        }

        private static void Warn(Exception error)
        {
            if (_warned) return;
            _warned = true;
            ChartExtMod.Log.Warning("[CustomSong] difficulty layer: " + error.Message);
        }

        private Entry Acquire(Texture2D source, TextureKey key)
        {
            if (!_textures.TryGetValue(key, out var entry))
            {
                int bytes = checked(source.width * source.height * 4);
                while (_bytes + bytes > _textureBudget)
                {
                    if (!RetireOldestUnused()) return null;
                }
                var pixels = _cacheSources ? GetSourcePixels(source, key.Source, bytes) : ReadOriginal(source);
                var texture = CreateTexture(source, pixels, key, preserveSource: _cacheSources);
                if (texture == null) return null;
                entry = new Entry(texture, bytes);
                _textures.Add(key, entry);
                _bytes += bytes;
            }
            entry.Users++;
            entry.LastUse = ++_textureUse;
            return entry;
        }

        private byte[] GetSourcePixels(Texture2D source, int id, int bytes)
        {
            if (_sources.TryGetValue(id, out var input) && input.Texture != source)
            {
                _sources.Remove(id);
                _pixels -= input.Bytes.Length;
                input = null;
            }
            if (input == null)
            {
                while (_pixels + bytes > _textureBudget) RetireOldestSource();
                input = new SourceImage(source, ReadOriginal(source));
                _sources.Add(id, input);
                _pixels += bytes;
            }
            input.LastUse = ++_textureUse;
            return input.Bytes;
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

        private static unsafe Texture2D CreateTexture(Texture2D source, byte[] pixels, TextureKey key, bool preserveSource)
        {
            // MIN and EVO use blue/cyan, ULT uses violet and FBD uses red.
            bool neutralLayer = key.Neutral;
            for (int i = 0; neutralLayer && i < pixels.Length; i += 4)
            {
                if (pixels[i + 3] == 0) continue;
                int chroma = Math.Max(pixels[i], Math.Max(pixels[i + 1], pixels[i + 2])) -
                    Math.Min(pixels[i], Math.Min(pixels[i + 1], pixels[i + 2]));
                if (chroma > 5) neutralLayer = false;
            }
            var painted = preserveSource ? (byte[])pixels.Clone() : pixels;
            bool changed = false;
            for (int i = 0; i < painted.Length; i += 4)
            {
                if (pixels[i + 3] == 0) continue;
                byte red = pixels[i], green = pixels[i + 1], blue = pixels[i + 2];
                byte value = Math.Max(red, Math.Max(green, blue));
                byte low = Math.Min(red, Math.Min(green, blue));
                int chroma = value - low;
                if (chroma <= 5)
                {
                    if (!neutralLayer) continue;
                    low = 0;
                }
                else if (!MatchesPalette(key.Slot, red, green, blue))
                    continue;

                painted[i] = Shade(key.Rgb.Red, value, low);
                painted[i + 1] = Shade(key.Rgb.Green, value, low);
                painted[i + 2] = Shade(key.Rgb.Blue, value, low);
                changed |= painted[i] != red || painted[i + 1] != green || painted[i + 2] != blue;
            }
            if (!changed) return null;

            var texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false, false)
            {
                filterMode = source.filterMode,
                wrapModeU = source.wrapModeU,
                wrapModeV = source.wrapModeV,
                anisoLevel = source.anisoLevel,
            };
            try
            {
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

        private static bool MatchesPalette(int slot, byte r, byte g, byte b) => slot switch
        {
            0 or 1 => g > r && b > r,
            2 => r > g && b > g,
            3 => r > g && r > b,
            _ => false,
        };

        private static byte Shade(byte channel, byte value, byte low) =>
            (byte)(low + (channel * (value - low) + 127) / 255);

        private void Release(TextureKey key)
        {
            var entry = _textures[key];
            if (--entry.Users != 0) return;
            if (!_sources.ContainsKey(key.Source)) RemoveTexture(key, entry);
        }

        private bool RetireOldestUnused()
        {
            KeyValuePair<TextureKey, Entry>? oldest = null;
            foreach (var pair in _textures)
            {
                if (pair.Value.Users != 0) continue;
                if (!oldest.HasValue || pair.Value.LastUse < oldest.Value.Value.LastUse)
                    oldest = pair;
            }
            if (!oldest.HasValue) return false;
            RemoveTexture(oldest.Value.Key, oldest.Value.Value);
            return true;
        }

        private void RetireOldestSource()
        {
            KeyValuePair<int, SourceImage>? oldest = null;
            foreach (var pair in _sources)
                if (!oldest.HasValue || pair.Value.LastUse < oldest.Value.Value.LastUse) oldest = pair;
            var source = oldest.Value;
            _sources.Remove(source.Key);
            _pixels -= source.Value.Bytes.Length;
        }

        private void RemoveTexture(TextureKey key, Entry entry)
        {
            _textures.Remove(key);
            _bytes -= entry.Bytes;
            Object.Destroy(entry.Texture);
        }

        internal void ClearSources()
        {
            _sources.Clear();
            _pixels = 0;
            foreach (var pair in _textures)
                if (pair.Value.Users == 0) RemoveTexture(pair.Key, pair.Value);
        }

        private sealed class Entry
        {
            internal readonly Texture2D Texture;
            internal readonly int Bytes;
            internal ulong LastUse;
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
            internal ulong LastUse;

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
            private readonly MeshRenderer _renderer;
            private readonly Material _original;
            private readonly Texture2D _source;
            private readonly TextureKey _key;
            private readonly bool _bindSpriteSource;
            private Entry _entry;
            private Material _privateMaterial;
            private int _wait = 8;
            private bool _pending = true;
            private bool _disposed;

            internal Binding(DifficultyFrameMaterials owner, Constrained2D node, MeshRenderer renderer,
                Material original, Texture2D source, TextureKey key, bool bindSpriteSource)
            {
                _owner = owner;
                _node = node;
                _renderer = renderer;
                _original = original;
                _source = source;
                _key = key;
                _bindSpriteSource = bindSpriteSource;
            }

            internal bool Matches(Constrained2D node, Material original, DifficultyTitleRgb rgb) =>
                _node == node && _original == original && _key.Rgb == rgb && IsCurrent;

            internal bool IsCurrent
            {
                get
                {
                    if (_disposed || _node == null || _renderer == null) return false;
                    if (_pending) return true;
                    try
                    {
                        return _entry != null && (_bindSpriteSource
                            ? OwnsSpriteSource() : HasOriginalLayer() && HasOwnTexture());
                    }
                    catch (Exception error) { Warn(error); return false; }
                }
            }

            internal bool Publish()
            {
                if (_disposed || _node == null || _renderer == null || _original == null || _source == null)
                {
                    _pending = false;
                    return true;
                }
                try
                {
                    if (_bindSpriteSource) return PublishSpriteSource();
                    // A hover/selected node may not publish its material until the
                    // stock sidecar makes it visible. Keep that bounded queue entry.
                    if (!HasOriginalLayer())
                    {
                        if (!_renderer.gameObject.activeInHierarchy || --_wait > 0)
                            return false;
                        _pending = false;
                        return true;
                    }
                    _pending = false;
                    if (_renderer.HasPropertyBlock()) return true;

                    _entry = _owner.Acquire(_source, _key);
                    if (_entry == null) return true;
                    _properties ??= new MaterialPropertyBlock();
                    _properties.Clear();
                    _properties.SetTexture(MainTexture, _entry.Texture);
                    _renderer.SetPropertyBlock(_properties);
                    _properties.Clear();
                    if (!HasOwnTexture()) Dispose();
                }
                catch (Exception error)
                {
                    _pending = false;
                    Dispose();
                    Warn(error);
                }
                return true;
            }

            private bool PublishSpriteSource()
            {
                if (!_renderer.gameObject.activeInHierarchy) return false;
                if (_node._H != _original || PendingSpriteSource() != IntPtr.Zero)
                {
                    if (--_wait > 0) return false;
                    _pending = false;
                    Warn(new InvalidOperationException($"Difficulty sprite {_node.name} changed its source before recoloring"));
                    return true;
                }
                _pending = false;
                _entry = _owner.Acquire(_source, _key);
                if (_entry == null) return true;
                _privateMaterial = new Material(_original);
                _privateMaterial.SetTexture(MainTexture, _entry.Texture);
                // Let C2D derive its normal blend, masking and queue state
                // from our private source during the actual native publish.
                _node._irA(_privateMaterial, false);
                if (!OwnsSpriteSource()) Dispose();
                return true;
            }

            // Current-build SongSelect only. _irA queues its Material in
            // Constrained2D.Calculated (+0x20), _ti._pHb (+0x20).
            private IntPtr PendingSpriteSource() => Marshal.ReadIntPtr(_node.Pointer, 0x40);

            private bool OwnsSpriteSource() =>
                _privateMaterial != null && (_node._H == _privateMaterial ||
                    PendingSpriteSource() == _privateMaterial.Pointer);

            internal bool TryGetSpriteTemplate(Constrained2D node, Material current, out Material template)
            {
                template = _bindSpriteSource && _node == node && _privateMaterial != null &&
                    current == _privateMaterial ? _original : null;
                return template != null;
            }

            private bool HasOriginalLayer()
            {
                var rendered = _renderer.sharedMaterial;
                return _original != null && _source != null && _node._H == _original && rendered != null &&
                    rendered.shader == _original.shader && rendered.GetTexture(MainTexture) == _source;
            }

            private bool HasOwnTexture()
            {
                if (!_renderer.HasPropertyBlock()) return false;
                _renderer.GetPropertyBlock(_properties);
                try { return _properties.GetTexture(MainTexture) == _entry.Texture; }
                finally { _properties.Clear(); }
            }

            internal void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                if (_entry != null && !Detach()) Retiring.Add(this);
            }

            internal bool Detach()
            {
                if (_entry == null) return true;
                try
                {
                    if (_bindSpriteSource && _privateMaterial != null)
                    {
                        if (_node != null)
                        {
                            var pending = PendingSpriteSource();
                            if (pending == _privateMaterial.Pointer ||
                                (pending == IntPtr.Zero && _node._H == _privateMaterial))
                                _node._irA(_original, false);
                            if (OwnsSpriteSource() || (_renderer != null &&
                                _renderer.sharedMaterial?.GetTexture(MainTexture) == _entry.Texture))
                                return false;
                        }
                        Object.Destroy(_privateMaterial);
                        _privateMaterial = null;
                    }
                    else if (!_bindSpriteSource && _renderer != null && HasOwnTexture())
                        _renderer.SetPropertyBlock(null);
                    _owner.Release(_key);
                    _entry = null;
                    return true;
                }
                catch (Exception error)
                {
                    Warn(error);
                    return false;
                }
            }
        }
    }
}
