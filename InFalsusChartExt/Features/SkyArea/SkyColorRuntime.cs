using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// SETCOLOR owns authored color clones and explicitly targeted materials.
    /// Native geometry, cached uniform updates, warning state and pools remain native.
    /// </summary>
    internal static class SkyColorRuntime
    {
        private static readonly int ColorDetailsOffset =
            NativeLayoutCatalog.SkySafeArea.ColorDetails;
        private static readonly int FirstDefaultColorOffset =
            NativeLayoutCatalog.SafeAreaColorDetails.MainDefault;
        private static readonly int DefaultColorStride =
            NativeLayoutCatalog.SafeAreaColorDetails.ColorStride;
        private static readonly int EdgeGlowRedOffset =
            NativeLayoutCatalog.SafeAreaColorDetails.EdgeGlowRed;
        private static readonly int EdgeCenterRedOffset =
            NativeLayoutCatalog.SafeAreaColorDetails.EdgeCenterRed;

        private static readonly Dictionary<long, Il2Cppifapp.Game.Scenes.Game.SkySafeArea>
            Applied = new Dictionary<long, Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
        private static readonly Dictionary<long, IntPtr> OriginalDetails =
            new Dictionary<long, IntPtr>();
        internal readonly record struct Style(uint Rgba, bool EdgeGlow, bool Glow, bool HasAlpha);
        private static readonly Dictionary<long, Style> AppliedStyles = new();
        private static readonly Dictionary<long,
            Il2Cppifapp.Game.Scenes.Game.SkySafeArea>
            BombAreaApplied =
                new Dictionary<long,
                    Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
        private static readonly Dictionary<long, IntPtr>
            BombAreaOriginal =
                new Dictionary<long, IntPtr>();
        private static readonly Dictionary<long,
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails>
            BombAreaClones =
                new Dictionary<long,
                    Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails>();
        private static readonly Dictionary<long, uint>
            BombAreaAppliedRgba =
                new Dictionary<long, uint>();
        private static readonly Dictionary<(IntPtr Source, Style Style),
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails> Clones = new();
        private static readonly Dictionary<long, List<long>> CandidateIdsByGroup =
            new Dictionary<long, List<long>>();
        private static readonly Dictionary<long,
            List<ChartExtState.SkyColorEntry>> ColorEventsByGroup =
            new Dictionary<long, List<ChartExtState.SkyColorEntry>>();
        private static readonly Dictionary<long,
            List<ChartExtState.SkyColorEntry>> LineColorEventsByGroup =
            new Dictionary<long, List<ChartExtState.SkyColorEntry>>();
        private static readonly List<ColorZone> ActiveZones = new List<ColorZone>();
        private static readonly Dictionary<long, MeshRenderer> ZoneRenderers =
            new Dictionary<long, MeshRenderer>();
        private static readonly List<MeshRenderer> BracketRenderers =
            new List<MeshRenderer>();
        private static readonly List<Transform> BracketTransforms =
            new List<Transform>();
        private static readonly HashSet<long> BracketRendererPtrs =
            new HashSet<long>();
        private static readonly float[] SourceColor = new float[4];
        private static readonly float[] OutputColor = new float[4];
        private static readonly Dictionary<long, uint> OwnedAppliedRgba =
            new Dictionary<long, uint>();
        private static Transform _notesContainer;
        private static IntPtr _cursorTransformPtr;
        private static Transform _cursorTransform;
        private static IntPtr _cursorRendererPtr;
        private static MeshRenderer _cursorRenderer;
        private static MaterialPropertyBlock _tintBlock;
        private static MaterialPropertyBlock _clearBlock;
        private static int _baseColorId;
        private static int _colorId;
        private static int _emissionColorId;
        private static bool _propertyIdsReady;
        private static int _bracketLogs;
        private static bool _bracketCacheReady;
        private static int _bracketCacheRefreshFrame;
        private static int _bracketTintFrame = -10;
        private static int _bracketZoneCount = -1;

        private struct ColorZone
        {
            public long Group;
            public uint Rgba;
            public Bounds Bounds;
        }

        private static int _generation = -1;
        private static int _logs;
        private static int _errors;

        internal static void ResetForChartSwitch()
        {
            try
            {
                foreach (KeyValuePair<long, Il2Cppifapp.Game.Scenes.Game.SkySafeArea> item in Applied)
                {
                    try
                    {
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea area = item.Value;
                        if (area == null || area.Pointer == IntPtr.Zero) continue;
                        if (OriginalDetails.TryGetValue(item.Key, out IntPtr source) &&
                            source != IntPtr.Zero)
                        {
                            Marshal.WriteIntPtr(area.Pointer + ColorDetailsOffset, source);
                        }
                    }
                    catch { }
                }
                foreach (Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails clone in Clones.Values)
                {
                    try
                    {
                        if (clone != null && clone.Pointer != IntPtr.Zero)
                            UnityEngine.Object.Destroy(clone);
                    }
                    catch { }
                }
                foreach (KeyValuePair<long,
                             Il2Cppifapp.Game.Scenes.Game.SkySafeArea>
                         item in BombAreaApplied)
                {
                    try
                    {
                        if (item.Value != null &&
                            item.Value.Pointer != IntPtr.Zero &&
                            BombAreaOriginal.TryGetValue(
                                item.Key, out IntPtr original) &&
                            original != IntPtr.Zero && BombAreaClones.TryGetValue(item.Key, out var owned) &&
                            owned != null && Marshal.ReadIntPtr(item.Value.Pointer + ColorDetailsOffset) == owned.Pointer)
                        {
                            Marshal.WriteIntPtr(
                                item.Value.Pointer +
                                ColorDetailsOffset,
                                original);
                        }
                    }
                    catch { }
                }
                foreach (Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails
                         clone in BombAreaClones.Values)
                {
                    try
                    {
                        if (clone != null &&
                            clone.Pointer != IntPtr.Zero)
                            UnityEngine.Object.Destroy(clone);
                    }
                    catch { }
                }
            }
            finally
            {
                Applied.Clear();
                OriginalDetails.Clear();
                AppliedStyles.Clear();
                OwnedAppliedRgba.Clear();
                Clones.Clear();
                CloneStyles.Clear();
                SkyColorMaterials.Reset();
                BombAreaApplied.Clear();
                BombAreaOriginal.Clear();
                BombAreaClones.Clear();
                BombAreaAppliedRgba.Clear();
                CandidateIdsByGroup.Clear();
                ColorEventsByGroup.Clear();
                    LineColorEventsByGroup.Clear();
                    ActiveZones.Clear();
                ZoneRenderers.Clear();
                BracketRenderers.Clear();
                BracketRendererPtrs.Clear();
                _notesContainer = null;
                _cursorTransformPtr = IntPtr.Zero;
                _cursorTransform = null;
                _cursorRendererPtr = IntPtr.Zero;
                _cursorRenderer = null;
                _bracketCacheReady = false;
                _bracketCacheRefreshFrame = 0;
                _bracketTintFrame = -10;
                _bracketZoneCount = -1;
                _generation = -1;
            }
        }

        internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!BuildProfile.Supports(NativeCapability.SkyColor))
                return;
            if (ChartExtState.SkyColorEvents.Count == 0 && !SkyColorMaterials.HasNative) return;
            SkyColorMaterials.BeginFrame();
            try
            {
                if (ChartExtState.SkyColorEvents.Count == 0 ||
                    track == null || track.Pointer == IntPtr.Zero)
                    return;

                EnsureColorData();
                if (CandidateIdsByGroup.Count == 0)
                    return;

                double nowMs = TimingGroupRuntime.CurrentMs();
                if (double.IsNaN(nowMs)) return;
                ActiveZones.Clear();

                foreach (KeyValuePair<long, List<long>> group in CandidateIdsByGroup)
                {
                    if (!TryGetActiveColor(
                            group.Key, nowMs,
                            out Style style))
                    {
                        foreach (long id in group.Value)
                            if (Applied.TryGetValue(id, out var old) && old != null && OriginalDetails.TryGetValue(id, out var source))
                            {
                                // A pooled component can already belong to another
                                // Note. Restore only the current original pool owner.
                                var current = FindSafeArea(track, id);
                                if (current != null && current.Pointer == old.Pointer)
                                    Marshal.WriteIntPtr(old.Pointer + ColorDetailsOffset, source);
                                Applied.Remove(id); OriginalDetails.Remove(id); AppliedStyles.Remove(id);
                            }
                        continue;
                    }
                    List<long> ids = group.Value;
                    for (int i = 0; i < ids.Count; i++)
                    {
                        long id = ids[i];
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea area =
                            FindSafeArea(track, id, out bool activeBody);
                        if (area == null || area.Pointer == IntPtr.Zero) continue;
                        if (!SceneControlRuntime.IsNoteHidden(id))
                            AddActiveZone(id, group.Key, style.Rgba, area);
                        if (activeBody && !style.Glow &&
                            Marshal.ReadInt64(area.Pointer + NativeLayoutCatalog.SkySafeArea.NativeNoteId) == id)
                            SkyColorMaterials.ApplyNative(id, GetZoneRenderer(id, area), style);
                        if (AppliedStyles.TryGetValue(id, out var oldStyle) &&
                            oldStyle == style &&
                            Applied.TryGetValue(id, out var oldArea) &&
                            oldArea != null && oldArea.Pointer == area.Pointer)
                            continue;

                        IntPtr original;
                        if (OriginalDetails.TryGetValue(id, out IntPtr recorded) &&
                            recorded != IntPtr.Zero)
                            original = recorded;
                        else
                            original = Marshal.ReadIntPtr(area.Pointer + ColorDetailsOffset);
                        if (original == IntPtr.Zero) continue;

                        var clone = GetClone(original, style);
                        if (clone == null || clone.Pointer == IntPtr.Zero) continue;
                        Marshal.WriteIntPtr(area.Pointer + ColorDetailsOffset, clone.Pointer);
                        Applied[id] = area;
                        OriginalDetails[id] = original;
                        AppliedStyles[id] = style;
                        if (_logs < 12)
                        {
                            _logs++;
                            ChartExtMod.Log.Msg(
                                $"[ChartExt] setcolor id={id} group={group.Key} rgba={style.Rgba:X8}");
                        }
                    }
                }

                ApplyBracketAndCursorTints(track);
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error("[ChartExt] setcolor tick failed: " + e);
            }
            finally { SkyColorMaterials.EndFrame(); }
        }

        private static void AddActiveZone(
            long id,
            long group,
            uint rgba,
            Il2Cppifapp.Game.Scenes.Game.SkySafeArea area)
        {
            try
            {
                MeshRenderer renderer = GetZoneRenderer(id, area);
                if (renderer == null) return;
                ActiveZones.Add(new ColorZone
                {
                    Group = group,
                    Rgba = rgba,
                    Bounds = renderer.bounds,
                });
                if (_notesContainer == null)
                {
                    Transform parent = area.transform.parent;
                    if (parent != null)
                    {
                        _notesContainer = parent;
                        BracketRenderers.Clear();
                        BracketRendererPtrs.Clear();
                        _bracketCacheReady = false;
                        _bracketCacheRefreshFrame = 0;
                    }
                }
            }
            catch { }
        }

        private static MeshRenderer GetZoneRenderer(
            long id,
            Il2Cppifapp.Game.Scenes.Game.SkySafeArea area)
        {
            IntPtr rendererPtr = Marshal.ReadIntPtr(
                area.Pointer + NativeLayoutCatalog.SkySafeArea.MeshRenderer);
            if (rendererPtr == IntPtr.Zero)
                return null;
            if (ZoneRenderers.TryGetValue(id, out MeshRenderer cached) &&
                cached != null &&
                cached.Pointer == rendererPtr)
                return cached;
            var renderer = new MeshRenderer(rendererPtr);
            ZoneRenderers[id] = renderer;
            return renderer;
        }

        private static void ApplyBracketAndCursorTints(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!_propertyIdsReady)
            {
                _baseColorId = Shader.PropertyToID("_BaseColor");
                _colorId = Shader.PropertyToID("_Color");
                _emissionColorId = Shader.PropertyToID("_EmissionColor");
                _tintBlock = new MaterialPropertyBlock();
                _clearBlock = new MaterialPropertyBlock();
                _propertyIdsReady = true;
            }
            if (_tintBlock == null || _clearBlock == null) return;
            int tintFrame = Time.frameCount;
            if (tintFrame - _bracketTintFrame < 2 &&
                _bracketZoneCount == ActiveZones.Count)
                return;
            _bracketTintFrame = tintFrame;
            _bracketZoneCount = ActiveZones.Count;

            if (_notesContainer != null &&
                _notesContainer.Pointer != IntPtr.Zero)
            {
                int frame = Time.frameCount;
                if (!_bracketCacheReady)
                {
                    RebuildBracketCache();
                    _bracketCacheRefreshFrame = frame + 120;
                }
                else if (BracketRenderers.Count == 0 &&
                         frame >= _bracketCacheRefreshFrame)
                {
                    // The bracket pool is fixed after chart init. Rescanning
                    // the whole notes hierarchy every 30 frames allocates a
                    // string for every child; only retry while it is empty.
                    RebuildBracketCache();
                    _bracketCacheRefreshFrame = frame + 120;
                }
                int tinted = 0;
                for (int i = 0; i < BracketRenderers.Count; i++)
                {
                    MeshRenderer mr = BracketRenderers[i];
                    if (mr == null || mr.Pointer == IntPtr.Zero) continue;
                    Transform tr = BracketTransforms[i];
                    if (tr == null || tr.Pointer == IntPtr.Zero) continue;
                    if (TryZoneColorAt(tr.position, out uint rgba))
                    {
                        ApplyTint(mr, rgba);
                        tinted++;
                    }
                    else
                    {
                        try { mr.SetPropertyBlock(_clearBlock); } catch { }
                    }
                }
                if (tinted > 0 && _bracketLogs < 8)
                {
                    _bracketLogs++;
                    ChartExtMod.Log.Msg(
                        $"[ChartExt] setcolor brackets tinted={tinted} zones={ActiveZones.Count}");
                }
            }

            // The sky cursor material supports normal material colors. The shared
            // judgement-line-glow shader only exposes a texture and opacity, so it
            // intentionally stays on its native purple texture.
            try
            {
                IntPtr cursorTransformPtr = Marshal.ReadIntPtr(
                    track.Pointer + NativeLayoutCatalog.Track.SkyCursor);
                IntPtr cursorRendererPtr = Marshal.ReadIntPtr(
                    track.Pointer + NativeLayoutCatalog.Track.SkyCursorRenderer);
                if (cursorTransformPtr != IntPtr.Zero && cursorRendererPtr != IntPtr.Zero)
                {
                    Transform cursorTransform =
                        GetCursorTransform(cursorTransformPtr);
                    MeshRenderer cursorRenderer =
                        GetCursorRenderer(cursorRendererPtr);
                    Vector3 position = cursorTransform.position;
#if LAYER_CANVAS
                    position = TrackMoveFeedbackRuntime.CursorPoint(track, cursorTransform, position);
#endif
                    if (TryZoneColorAt(position, out uint rgba))
                        ApplyTint(cursorRenderer, rgba);
                    else
                    {
                        try { cursorRenderer.SetPropertyBlock(_clearBlock); } catch { }
                    }
                }
            }
            catch { }
        }

        private static Transform GetCursorTransform(IntPtr pointer)
        {
            if (_cursorTransform == null ||
                _cursorTransformPtr != pointer)
            {
                _cursorTransformPtr = pointer;
                _cursorTransform = new Transform(pointer);
            }
            return _cursorTransform;
        }

        private static MeshRenderer GetCursorRenderer(IntPtr pointer)
        {
            if (_cursorRenderer == null ||
                _cursorRendererPtr != pointer)
            {
                _cursorRendererPtr = pointer;
                _cursorRenderer = new MeshRenderer(pointer);
            }
            return _cursorRenderer;
        }

        private static void RebuildBracketCache()
        {
            BracketRenderers.Clear();
            BracketTransforms.Clear();
            BracketRendererPtrs.Clear();
            int children;
            try { children = _notesContainer.childCount; }
            catch
            {
                _bracketCacheReady = true;
                return;
            }
            for (int i = 0; i < children; i++)
            {
                Transform child;
                try { child = _notesContainer.GetChild(i); } catch { continue; }
                if (child == null || child.Pointer == IntPtr.Zero) continue;
                string name;
                try { name = child.name; } catch { continue; }
                if (name == null ||
                    name.IndexOf(
                        "SquareBracket",
                        StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                MeshRenderer[] renderers;
                try
                {
                    renderers =
                        child.GetComponentsInChildren<MeshRenderer>(true);
                }
                catch { continue; }
                if (renderers == null) continue;
                for (int r = 0; r < renderers.Length; r++)
                {
                    MeshRenderer renderer = renderers[r];
                    if (renderer == null ||
                        renderer.Pointer == IntPtr.Zero)
                        continue;
                    if (BracketRendererPtrs.Add(
                            renderer.Pointer.ToInt64()))
                    {
                        BracketRenderers.Add(renderer);
                        BracketTransforms.Add(renderer.transform);
                    }
                }
            }
            _bracketCacheReady = true;
        }

        private static bool TryZoneColorAt(Vector3 position, out uint rgba)
        {
            rgba = 0;
            float best = float.MaxValue;
            int bestIndex = -1;
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                ColorZone zone = ActiveZones[i];
                Bounds b = zone.Bounds;
                float dx = position.x < b.min.x ? b.min.x - position.x :
                           position.x > b.max.x ? position.x - b.max.x : 0f;
                float dz = position.z < b.min.z ? b.min.z - position.z :
                           position.z > b.max.z ? position.z - b.max.z : 0f;
                if (dx > 0.4f || dz > 0.8f) continue;
                float score = dx + dz * 0.25f;
                if (score < best)
                {
                    best = score;
                    bestIndex = i;
                }
            }
            if (bestIndex < 0) return false;
            uint selected = ActiveZones[bestIndex].Rgba;
            // Overlapping different colors are ambiguous; leave the native material.
            for (int i = 0; i < ActiveZones.Count; i++)
            {
                if (i == bestIndex) continue;
                ColorZone other = ActiveZones[i];
                Bounds b = other.Bounds;
                if (position.x < b.min.x - 0.4f || position.x > b.max.x + 0.4f) continue;
                if (position.z < b.min.z - 0.8f || position.z > b.max.z + 0.8f) continue;
                if (other.Rgba != selected) return false;
            }
            rgba = selected;
            return true;
        }

        private static void ApplyTint(MeshRenderer renderer, uint rgba)
        {
            try
            {
                float r = ((rgba >> 24) & 0xFF) / 255f;
                float g = ((rgba >> 16) & 0xFF) / 255f;
                float b = ((rgba >> 8) & 0xFF) / 255f;
                Color baseColor = new Color(r, g, b, 1f);
                Color emission = new Color(r * 1.25f, g * 1.25f, b * 1.25f, 1f);
                _tintBlock.Clear();
                _tintBlock.SetColor(_baseColorId, baseColor);
                _tintBlock.SetColor(_colorId, baseColor);
                _tintBlock.SetColor(_emissionColorId, emission);
                renderer.SetPropertyBlock(_tintBlock);
            }
            catch { }
        }

        private static void BuildCandidates()
        {
            CandidateIdsByGroup.Clear();
            ColorEventsByGroup.Clear();
            LineColorEventsByGroup.Clear();
            SkyBlockPlan blockPlan =
                ChartRuntimeContext.IsActive
                    ? ChartRuntimeContext.Current?.SkyBlocks
                    : null;
            var groups = new HashSet<long>();
            foreach (ChartExtState.SkyColorEntry entry in ChartExtState.SkyColorEvents)
            {
                if (entry.Mode == ChartExtState.SkyColorModeLine)
                {
                    if (!LineColorEventsByGroup.TryGetValue(
                            entry.SkyGroupId,
                            out List<ChartExtState.SkyColorEntry> lineTimeline))
                        LineColorEventsByGroup[entry.SkyGroupId] =
                            lineTimeline = new List<ChartExtState.SkyColorEntry>();
                    lineTimeline.Add(entry);
                    continue;
                }
                groups.Add(entry.SkyGroupId);
                if (!ColorEventsByGroup.TryGetValue(
                        entry.SkyGroupId,
                        out List<ChartExtState.SkyColorEntry> timeline))
                    ColorEventsByGroup[entry.SkyGroupId] =
                        timeline = new List<ChartExtState.SkyColorEntry>();
                timeline.Add(entry);
            }
            foreach (KeyValuePair<long, long> item in ChartExtState.SkyAreaGroupById)
            {
                if (!groups.Contains(item.Value)) continue;
                if (blockPlan != null &&
                    blockPlan.IsVisualMember(item.Key))
                    continue;
                if (!CandidateIdsByGroup.TryGetValue(item.Value, out var ids))
                    CandidateIdsByGroup[item.Value] = ids = new List<long>();
                ids.Add(item.Key);
            }
            _generation = ChartExtState.ChartGeneration;
            if (_logs < 12)
            {
                _logs++;
                ChartExtMod.Log.Msg(
                    $"[ChartExt] setcolor prepared: {groups.Count} group(s), " +
                    $"{CandidateIdsByGroup.Count} mapped group(s), " +
                    $"{ChartExtState.SkyAreaGroupById.Count} skyarea id(s)");
            }
        }

        internal static void EnsureColorData()
        {
            if (_generation != ChartExtState.ChartGeneration)
                BuildCandidates();
        }

        private static ChartExtState.SkyColorEntry SelectStyle(
            List<ChartExtState.SkyColorEntry> events, double time, bool line)
        {
            int low = 0;
            int high = events.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                var entry = events[middle];
                if (entry.TimeMs < 0 || entry.TimeMs <= time)
                    low = middle + 1;
                else
                    high = middle;
            }
            if (low > 0)
                return events[low - 1];
            return line && events.Count > 0 && events[0].Legacy ? events[0] : null;
        }

        internal static bool TryGetActiveLineColor(long group, double time, out uint rgba)
        {
            rgba = 0;
            EnsureColorData();
            if (!LineColorEventsByGroup.TryGetValue(group, out var events) ||
                SelectStyle(events, time, line: true) is not { } entry)
                return false;
            rgba = entry.HasAlpha ? entry.Rgba : (entry.Rgba & 0xFFFFFF00u) | 0x7Du;
            return true;
        }

        internal static bool TryGetActiveColor(long group, double time, out Style style)
        {
            style = default;
            EnsureColorData();
            if (!ColorEventsByGroup.TryGetValue(group, out var events) ||
                SelectStyle(events, time, line: false) is not { } entry)
                return false;
            style = new Style(entry.Rgba, entry.Glow && entry.EdgeGlow, entry.Glow, entry.HasAlpha);
            return true;
        }

        internal static uint GetDefaultSkyAreaRgba(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            try
            {
                if (track == null || track.Pointer == IntPtr.Zero)
                    return 0xFFFFFFFFu;
                var details = track.safeAreaColorDetails;
                if (details == null ||
                    details.Pointer == IntPtr.Zero)
                    return 0xFFFFFFFFu;
                byte ReadChannel(int offset)
                {
                    float value = BitConverter.Int32BitsToSingle(
                        Marshal.ReadInt32(
                            details.Pointer + offset));
                    if (!float.IsFinite(value))
                        return (byte)255;
                    return (byte)Math.Clamp(
                        (int)Math.Round(value * 255f), 0, 255);
                }
                uint r = ReadChannel(FirstDefaultColorOffset);
                uint g = ReadChannel(FirstDefaultColorOffset + 4);
                uint b = ReadChannel(FirstDefaultColorOffset + 8);
                uint a = ReadChannel(FirstDefaultColorOffset + 12);
                return (r << 24) | (g << 16) | (b << 8) | a;
            }
            catch
            {
                return 0xFFFFFFFFu;
            }
        }

        private static readonly Dictionary<long, Style> CloneStyles = new();
        internal static bool TryGetCloneStyle(IntPtr pointer, out Style style) =>
            CloneStyles.TryGetValue(pointer.ToInt64(), out style);

        internal static Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails GetClone(
            IntPtr source, uint rgba, bool edgeGlow) =>
            GetClone(source, new Style(rgba, edgeGlow, edgeGlow, true));

        internal static Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails GetClone(
            IntPtr source, Style style)
        {
            var key = (source, style);
            if (Clones.TryGetValue(key, out var cached)) return cached;
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails clone =
                null;
            try
            {
                var sourceObject =
                    new Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails(source);
                clone = UnityEngine.Object.Instantiate(sourceObject);
                if (clone == null || clone.Pointer == IntPtr.Zero) return null;
                clone.name = $"IFCE_SkyColor_{style.Rgba:X8}";
                ApplyDefaultColors(source, clone.Pointer, style.Rgba, style.EdgeGlow, style.HasAlpha, authoredColor: true);
                Clones[key] = clone;
                CloneStyles[clone.Pointer.ToInt64()] = style;
                return clone;
            }
            catch (Exception e)
            {
                try
                {
                    if (clone != null && clone.Pointer != IntPtr.Zero)
                        UnityEngine.Object.Destroy(clone);
                }
                catch
                {
                }
                if (_errors++ < 20)
                    ChartExtMod.Log.Error("[ChartExt] setcolor clone failed: " + e);
                return null;
            }
        }

        internal static Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails
            CreateOwnedClone(IntPtr source)
        {
            if (source == IntPtr.Zero) return null;
            try
            {
                var sourceObject =
                    new Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails(source);
                var clone = UnityEngine.Object.Instantiate(sourceObject);
                if (clone == null || clone.Pointer == IntPtr.Zero)
                    return null;
                clone.name = "IFCE_BombAreaColor";
                return clone;
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] bombarea color clone failed: " + e);
                return null;
            }
        }

        internal static void ApplyOwnedColors(
            IntPtr source,
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails target,
            uint rgba,
            bool edgeGlow)
        {
            if (source == IntPtr.Zero || target == null ||
                target.Pointer == IntPtr.Zero)
                return;
            ApplyDefaultColors(
                source, target.Pointer, rgba, edgeGlow);
            OwnedAppliedRgba[target.Pointer.ToInt64()] = rgba;
        }

        internal static bool TryGetOwnedRgba(
            long key, out uint rgba)
        {
            return OwnedAppliedRgba.TryGetValue(key, out rgba);
        }

        internal static void ForgetOwned(IntPtr target)
        {
            if (target != IntPtr.Zero)
                OwnedAppliedRgba.Remove(target.ToInt64());
        }

        internal static bool IsBombAreaVisible(long id)
        {
            if (!BombAreaApplied.TryGetValue(id, out var area) || area == null || area.Pointer == IntPtr.Zero)
                return false;
            return Marshal.ReadInt64(area.Pointer + NativeLayoutCatalog.SkySafeArea.NativeNoteId) == id &&
                FindSafeArea(Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001, id)?.Pointer == area.Pointer;
        }

        internal static void ApplyBombAreaColor(
            long id, uint rgba, bool edgeGlow)
        {
            try
            {
                var track =
                    Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                if (track == null ||
                    track.Pointer == IntPtr.Zero)
                    return;
                var area = FindSafeArea(track, id);
                if (area == null ||
                    area.Pointer == IntPtr.Zero)
                    return;
                if (Marshal.ReadInt64(area.Pointer + NativeLayoutCatalog.SkySafeArea.NativeNoteId) != id)
                    return;
                if (BombAreaApplied.TryGetValue(id, out var previous) &&
                    (previous == null || previous.Pointer != area.Pointer))
                    ReleaseBombAreaColor(id);
                if (BombAreaApplied.TryGetValue(
                        id, out var oldArea) &&
                    oldArea != null &&
                    oldArea.Pointer == area.Pointer &&
                    BombAreaAppliedRgba.TryGetValue(
                        id, out uint oldRgba) &&
                    oldRgba == rgba &&
                    BombAreaClones.TryGetValue(id, out var applied) &&
                    applied != null && applied.Pointer != IntPtr.Zero &&
                    Marshal.ReadIntPtr(area.Pointer + ColorDetailsOffset) == applied.Pointer)
                    return;

                if (!BombAreaOriginal.TryGetValue(
                        id, out IntPtr original) ||
                    original == IntPtr.Zero)
                {
                    original = Marshal.ReadIntPtr(
                        area.Pointer + ColorDetailsOffset);
                    if (original == IntPtr.Zero) return;
                    BombAreaOriginal[id] = original;
                }
                if (!BombAreaClones.TryGetValue(
                        id, out var clone) ||
                    clone == null ||
                    clone.Pointer == IntPtr.Zero)
                {
                    clone = CreateOwnedClone(original);
                    if (clone == null) return;
                    BombAreaClones[id] = clone;
                }
                ApplyOwnedColors(
                    original, clone, rgba, edgeGlow);
                // The native strip blends its default and warning banks. Both belong
                // to this private clone and must reflect the same latest bomb point.
                for (int i = 0; i < 4; i++)
                {
                    int shift = i * DefaultColorStride;
                    Marshal.Copy(clone.Pointer + FirstDefaultColorOffset + shift, OutputColor, 0, 4);
                    Marshal.Copy(OutputColor, 0, clone.Pointer + NativeLayoutCatalog.SafeAreaColorDetails.MainRed + shift, 4);
                }
                Marshal.WriteIntPtr(
                    area.Pointer + ColorDetailsOffset,
                    clone.Pointer);
                BombAreaApplied[id] = area;
                BombAreaAppliedRgba[id] = rgba;
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] bombarea native color failed: " +
                        e.Message);
            }
        }

        internal static void ReleaseBombAreaColor(long id)
        {
            if (BombAreaApplied.TryGetValue(
                    id, out var area) &&
                area != null &&
                area.Pointer != IntPtr.Zero &&
                BombAreaOriginal.TryGetValue(
                    id, out IntPtr original) &&
                original != IntPtr.Zero)
            {
                try
                {
                    if (BombAreaClones.TryGetValue(id, out var owned) && owned != null &&
                        Marshal.ReadIntPtr(area.Pointer + ColorDetailsOffset) == owned.Pointer)
                        Marshal.WriteIntPtr(area.Pointer + ColorDetailsOffset, original);
                }
                catch { }
            }
            if (BombAreaClones.TryGetValue(
                    id, out var clone) &&
                clone != null &&
                clone.Pointer != IntPtr.Zero)
            {
                try
                {
                    ForgetOwned(clone.Pointer);
                    UnityEngine.Object.Destroy(clone);
                }
                catch { }
            }
            BombAreaApplied.Remove(id);
            BombAreaOriginal.Remove(id);
            BombAreaClones.Remove(id);
            BombAreaAppliedRgba.Remove(id);
        }

        internal static void ReleaseAllBombAreaColors()
        {
            var ids = new List<long>(
                BombAreaApplied.Keys);
            for (int i = 0; i < ids.Count; i++)
                ReleaseBombAreaColor(ids[i]);
        }

        private static Il2Cppifapp.Game.Scenes.Game.SkySafeArea FindSafeArea(
            Il2Cppifapp.Game.Scenes.Game.Track track, long id) => FindSafeArea(track, id, out _);

        private static Il2Cppifapp.Game.Scenes.Game.SkySafeArea FindSafeArea(
            Il2Cppifapp.Game.Scenes.Game.Track track, long id, out bool activeBody)
        {
            activeBody = false;
            try
            {
                var pool = track.IfceRef0346;
                if (pool != null && pool.Pointer != IntPtr.Zero)
                {
                    if (pool.IfceRef0349.ContainsKey(id))
                    {
                        activeBody = true;
                        return pool.IfceRef0349[id].Item4;
                    }
                    if (pool.IfceRef0350.ContainsKey(id)) return pool.IfceRef0350[id].Item4;
                }
                var shadow = track.IfceRef0347;
                if (shadow != null && shadow.Pointer != IntPtr.Zero)
                {
                    if (shadow.IfceRef0349.ContainsKey(id)) return shadow.IfceRef0349[id].Item4;
                    if (shadow.IfceRef0350.ContainsKey(id)) return shadow.IfceRef0350[id].Item4;
                }
            }
            catch { }
            return null;
        }

        private static void ApplyDefaultColors(
            IntPtr source, IntPtr target, uint rgba, bool edgeGlow, bool hasAlpha = true, bool authoredColor = false)
        {
            float tr = ((rgba >> 24) & 0xFF) / 255f;
            float tg = ((rgba >> 16) & 0xFF) / 255f;
            float tb = ((rgba >> 8) & 0xFF) / 255f;
            float alphaScale = hasAlpha ? (rgba & 0xFF) / 255f : 1f;
            Marshal.Copy(
                source + FirstDefaultColorOffset,
                SourceColor, 0, 4);
            float mainLuminance = Luminance(SourceColor);
            if (!(mainLuminance > 1e-4f))
                mainLuminance = 1f;
            for (int i = 0; i < 4; i++)
            {
                int offset = FirstDefaultColorOffset + i * DefaultColorStride;
                Marshal.Copy(source + offset, SourceColor, 0, 4);
                if (!edgeGlow && (i == 1 || i == 2))
                {
                    Array.Clear(OutputColor, 0, OutputColor.Length);
                    Marshal.Copy(OutputColor, 0, target + offset, 4);
                    Marshal.Copy(
                        OutputColor, 0,
                        target + (i == 1
                            ? EdgeCenterRedOffset
                            : EdgeGlowRedOffset), 4);
                    continue;
                }
                float scale = Luminance(SourceColor) / mainLuminance;
                if (scale > 1f) scale = 1f;
                OutputColor[0] = tr * scale;
                OutputColor[1] = tg * scale;
                OutputColor[2] = tb * scale;
                OutputColor[3] = authoredColor && hasAlpha && i == 0 ? alphaScale : SourceColor[3] * alphaScale;
                Marshal.Copy(OutputColor, 0, target + offset, 4);
            }
        }

        private static float Luminance(float[] color)
        {
            return 0.2126f * color[0] +
                   0.7152f * color[1] +
                   0.0722f * color[2];
        }
    }
}
