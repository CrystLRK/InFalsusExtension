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
        private static readonly Dictionary<long, uint> AppliedRgba =
            new Dictionary<long, uint>();
        private static readonly Dictionary<long, bool> AppliedEdgeGlow =
            new Dictionary<long, bool>();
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
        private static readonly Dictionary<(IntPtr Source, uint Rgba, bool EdgeGlow),
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails> Clones =
            new Dictionary<(IntPtr, uint, bool),
                Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails>();
        private static readonly Dictionary<long, List<long>> CandidateIdsByGroup =
            new Dictionary<long, List<long>>();
        private static readonly Dictionary<long,
            List<ChartExtState.SkyColorEntry>> ColorEventsByGroup =
            new Dictionary<long, List<ChartExtState.SkyColorEntry>>();
        private static readonly Dictionary<long,
            List<ChartExtState.SkyColorEntry>> LineColorEventsByGroup =
            new Dictionary<long, List<ChartExtState.SkyColorEntry>>();
        private sealed class ColorState
        {
            public int Cursor;
            public double LastNow = double.NaN;
            public uint Rgba;
            public bool EdgeGlow = true;
            public bool HasColor;
        }
        private static readonly Dictionary<long, ColorState> ColorStates =
            new Dictionary<long, ColorState>();
        private static readonly Dictionary<long, ColorState> LineColorStates =
            new Dictionary<long, ColorState>();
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
                            original != IntPtr.Zero)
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
                AppliedRgba.Clear();
                AppliedEdgeGlow.Clear();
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
                ColorStates.Clear();
                LineColorEventsByGroup.Clear();
                LineColorStates.Clear();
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
                SkyColorMaterials.BeginFrame();

                foreach (KeyValuePair<long, List<long>> group in CandidateIdsByGroup)
                {
                    if (!TryGetActiveColor(
                            group.Key, nowMs,
                            out uint rgba, out bool edgeGlow))
                    {
                        foreach (long id in group.Value)
                            if (Applied.TryGetValue(id, out var old) && old != null && OriginalDetails.TryGetValue(id, out var source))
                            {
                                // A pooled component can already belong to another
                                // Note. Restore only the current original pool owner.
                                var current = FindSafeArea(track, id);
                                if (current != null && current.Pointer == old.Pointer)
                                    Marshal.WriteIntPtr(old.Pointer + ColorDetailsOffset, source);
                                Applied.Remove(id); OriginalDetails.Remove(id); AppliedRgba.Remove(id); AppliedEdgeGlow.Remove(id);
                            }
                        continue;
                    }
                    List<long> ids = group.Value;
                    for (int i = 0; i < ids.Count; i++)
                    {
                        long id = ids[i];
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea area =
                            FindSafeArea(track, id);
                        if (area == null || area.Pointer == IntPtr.Zero) continue;
                        if (!SceneControlRuntime.IsNoteHidden(id))
                            AddActiveZone(id, group.Key, rgba, area);
                        SkyColorMaterials.ApplyNative(id, area, rgba, edgeGlow);
                        if (AppliedRgba.TryGetValue(id, out uint oldRgba) &&
                            oldRgba == rgba &&
                            AppliedEdgeGlow.TryGetValue(
                                id, out bool oldEdgeGlow) &&
                            oldEdgeGlow == edgeGlow &&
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

                        var clone = GetClone(original, rgba, edgeGlow);
                        if (clone == null || clone.Pointer == IntPtr.Zero) continue;
                        Marshal.WriteIntPtr(area.Pointer + ColorDetailsOffset, clone.Pointer);
                        Applied[id] = area;
                        OriginalDetails[id] = original;
                        AppliedRgba[id] = rgba;
                        AppliedEdgeGlow[id] = edgeGlow;
                        if (_logs < 12)
                        {
                            _logs++;
                            ChartExtMod.Log.Msg(
                                $"[ChartExt] setcolor id={id} group={group.Key} rgba={rgba:X8}");
                        }
                    }
                }
                SkyColorMaterials.EndFrame();
                ApplyBracketAndCursorTints(track);
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error("[ChartExt] setcolor tick failed: " + e);
            }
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
                    if (TryZoneColorAt(cursorTransform.position, out uint rgba))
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
            ColorStates.Clear();
            LineColorEventsByGroup.Clear();
            LineColorStates.Clear();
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

        internal static bool TryGetActiveLineColor(
            long group, double nowMs, out uint rgba)
        {
            rgba = 0;
            EnsureColorData();
            if (!LineColorEventsByGroup.TryGetValue(
                    group, out List<ChartExtState.SkyColorEntry> events))
                return false;
            if (!LineColorStates.TryGetValue(group, out ColorState state))
            {
                state = new ColorState();
                LineColorStates[group] = state;
            }
            if (!double.IsNaN(state.LastNow) &&
                nowMs + 0.5 < state.LastNow)
            {
                state.Cursor = 0;
                state.HasColor = false;
                state.Rgba = 0;
            }
            if (!state.HasColor &&
                events.Count > 0 &&
                nowMs < events[0].TimeMs)
            {
                state.Rgba = events[0].Rgba;
                state.HasColor = true;
            }
            while (state.Cursor < events.Count &&
                   events[state.Cursor].TimeMs <= nowMs)
            {
                ChartExtState.SkyColorEntry entry =
                    events[state.Cursor++];
                state.Rgba = entry.Rgba;
                state.HasColor = true;
            }
            state.LastNow = nowMs;
            rgba = state.Rgba;
            return state.HasColor;
        }

        internal static bool TryGetActiveColor(
            long group, double nowMs,
            out uint rgba, out bool edgeGlow)
        {
            rgba = 0;
            edgeGlow = true;
            if (!ColorEventsByGroup.TryGetValue(
                    group, out List<ChartExtState.SkyColorEntry> events))
                return false;
            if (!ColorStates.TryGetValue(group, out ColorState state))
            {
                state = new ColorState();
                ColorStates[group] = state;
            }
            if (!double.IsNaN(state.LastNow) &&
                nowMs + 0.5 < state.LastNow)
            {
                state.Cursor = 0;
                state.HasColor = false;
                state.Rgba = 0;
                state.EdgeGlow = true;
            }
            while (state.Cursor < events.Count &&
                   events[state.Cursor].TimeMs <= nowMs)
            {
                ChartExtState.SkyColorEntry entry =
                    events[state.Cursor++];
                state.Rgba = entry.Rgba;
                state.EdgeGlow = entry.EdgeGlow;
                state.HasColor = true;
            }
            state.LastNow = nowMs;
            rgba = state.Rgba;
            edgeGlow = state.EdgeGlow;
            return state.HasColor && rgba != 0;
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

        private static readonly Dictionary<long, (uint Rgba, bool Glow)> CloneStyles = new Dictionary<long, (uint, bool)>();
        internal static bool TryGetCloneStyle(IntPtr pointer, out uint rgba, out bool glow)
        {
            if (CloneStyles.TryGetValue(pointer.ToInt64(), out var style)) { rgba = style.Rgba; glow = style.Glow; return true; }
            rgba = 0; glow = true; return false;
        }

        internal static Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails GetClone(
            IntPtr source, uint rgba, bool edgeGlow)
        {
            var key = (source, rgba, edgeGlow);
            if (Clones.TryGetValue(key, out var cached)) return cached;
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails clone =
                null;
            try
            {
                var sourceObject =
                    new Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails(source);
                clone = UnityEngine.Object.Instantiate(sourceObject);
                if (clone == null || clone.Pointer == IntPtr.Zero) return null;
                clone.name = $"IFCE_SkyColor_{rgba:X8}";
                ApplyDefaultColors(
                    source, clone.Pointer, rgba, edgeGlow, true);
                Clones[key] = clone;
                CloneStyles[clone.Pointer.ToInt64()] = (rgba, edgeGlow);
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

        internal static void ApplyBombAreaColor(
            long id, uint rgba, bool edgeGlow)
        {
            try
            {
                var track =
                    Il2Cppifapp.Game.Scenes.Game.Track._a;
                if (track == null ||
                    track.Pointer == IntPtr.Zero)
                    return;
                var area = FindSafeArea(track, id);
                if (area == null ||
                    area.Pointer == IntPtr.Zero)
                    return;
                if (BombAreaApplied.TryGetValue(
                        id, out var oldArea) &&
                    oldArea != null &&
                    oldArea.Pointer == area.Pointer &&
                    BombAreaAppliedRgba.TryGetValue(
                        id, out uint oldRgba) &&
                    oldRgba == rgba)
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
                    Marshal.WriteIntPtr(
                        area.Pointer + ColorDetailsOffset,
                        original);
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
            Il2Cppifapp.Game.Scenes.Game.Track track, long id)
        {
            try
            {
                var pool = track._UMA;
                if (pool != null && pool.Pointer != IntPtr.Zero)
                {
                    if (pool._QXA.ContainsKey(id)) return pool._QXA[id].Item4;
                    if (pool._rXA.ContainsKey(id)) return pool._rXA[id].Item4;
                }
                var shadow = track._vMA;
                if (shadow != null && shadow.Pointer != IntPtr.Zero)
                {
                    if (shadow._QXA.ContainsKey(id)) return shadow._QXA[id].Item4;
                    if (shadow._rXA.ContainsKey(id)) return shadow._rXA[id].Item4;
                }
            }
            catch { }
            return null;
        }

        private static void ApplyDefaultColors(
            IntPtr source, IntPtr target, uint rgba, bool edgeGlow, bool authoredColor = false)
        {
            float tr = ((rgba >> 24) & 0xFF) / 255f;
            float tg = ((rgba >> 16) & 0xFF) / 255f;
            float tb = ((rgba >> 8) & 0xFF) / 255f;
            float alphaScale = (rgba & 0xFF) / 255f;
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
                OutputColor[3] = authoredColor && i == 0 ? alphaScale : SourceColor[3] * alphaScale;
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
