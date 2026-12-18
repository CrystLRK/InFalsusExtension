using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Independent renderer for timinggroup(noinput) sky areas.
    ///
    /// These areas never enter the native sky spawn/judge pools. The runtime
    /// borrows only the native prefab, material, mesh builder and time geometry
    /// formulas. Normal sky areas remain entirely on the original code path.
    /// </summary>
    internal static class TimingNoInputSkyVisualRuntime
    {
        /// <summary>
        /// 默认开启：noinput / noclip SkyArea 不显示入口方括号。
        /// </summary>
        internal static bool HideBrackets = true;

        private const double BracketLeadMinMs = 5.0;
        private const double JoinTimeToleranceMs = 2.0;
        private const float JoinSpaceTolerance = 1e-9f;
        private sealed class Entry
        {
            public long Id;
            public long AuthoredGroup;
            public GameObject Band;
            public GameObject Shadow;
            public OwnedSkyContinuousMesh BandMesh, ShadowMesh;
            public SkyAreaOpacity.Layer ShadowOpacity, LeftBracketOpacity, RightBracketOpacity;
            public bool HasGroupOpacity;
            public Transform BandTransform;
            public Transform ShadowTransform;
            public GameObject LeftBracket;
            public GameObject RightBracket;
            public Transform LeftBracketTransform;
            public Transform RightBracketTransform;
            public Il2Cppifapp.Game.Scenes.Game.SkySafeArea BandArea;
            public Il2Cppifapp.Game.Scenes.Game.SkySafeArea ShadowArea;
            public Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails BaseColorDetails;
            public bool IsHead;
            public bool JudgedSky;
            public bool HeadInBounds;
            public Vector2 PreviousRange = new Vector2(0f, 1f);
            public Vector2 NextRange = new Vector2(0f, 1f);
            public int SeenFrame = -1;
            public readonly List<Material> OwnedMaterials =
                new List<Material>(4);
        }

        internal sealed class RangeInfo
        {
            public long Id;
            public long Group;
            public int TimingGroup;
            public VisualNoteLifetime Lifetime;
            public int StartMs;
            public int EndMs;
            public double VisualStartMs;
            public double VisualEndMs;
            public float StartLo;
            public float StartHi;
            public float EndLo;
            public float EndHi;
            public bool IsHead = true;
            public bool JudgedSky;
            public bool IsFirst = true;
            public bool IsLast = true;
            public bool NegativeSpan;
            public Vector2 PreviousRange = new Vector2(0f, 1f);
            public Vector2 NextRange = new Vector2(0f, 1f);
            public VisualNoteDescriptor Descriptor;
            public ContinuousVisualPath Path;
        }

        private static readonly Dictionary<long, Entry> Entries =
            new Dictionary<long, Entry>();
        internal sealed class Geometry
        {
            internal readonly Dictionary<long, RangeInfo> ById = new Dictionary<long, RangeInfo>();
            internal readonly List<GroupRangeIndex> Groups = new List<GroupRangeIndex>();
            internal readonly List<RangeInfo> Negative = new List<RangeInfo>();
            internal Geometry(ChartRuntimeFrame frame)
            {
                BuildRanges(frame, ById, new List<RangeInfo>(), Negative, Groups);
            }
        }
        private static Geometry _geometry;
        private static IntPtr _ownerTrack;
        private static readonly List<RangeInfo> ActiveRanges =
            new List<RangeInfo>();
        // Each immutable index belongs to one W_g time domain. Querying by
        // interval, rather than advancing a cursor, also supports time reversal.
        internal sealed class GroupRangeIndex
        {
            internal readonly int Group;
            private readonly RangeInfo[] _items;
            private readonly double[] _maxEnds;

            internal GroupRangeIndex(int group, List<RangeInfo> items)
            {
                Group = group;
                // BuildRanges supplies the existing sorted order.
                _items = items.ToArray();
                _maxEnds = new double[_items.Length];
                BuildMaxEnds(0, _items.Length);
            }

            private double BuildMaxEnds(int first, int end)
            {
                if (first >= end) return double.NegativeInfinity;
                int mid = first + (end - first) / 2;
                double left = BuildMaxEnds(first, mid);
                double right = BuildMaxEnds(mid + 1, end);
                return _maxEnds[mid] = Math.Max(
                    _items[mid].VisualEndMs, Math.Max(left, right));
            }

            internal void Query(
                double lower, double upper, List<RangeInfo> result)
            {
                QueryNode(0, _items.Length, lower, upper, result);
            }

            private void QueryNode(
                int first, int end, double lower, double upper,
                List<RangeInfo> result)
            {
                if (first >= end) return;
                int mid = first + (end - first) / 2;
                if (_maxEnds[mid] < lower ||
                    _items[first].VisualStartMs > upper) return;
                QueryNode(first, mid, lower, upper, result);
                RangeInfo item = _items[mid];
                if (item.VisualStartMs > upper) return;
                if (item.VisualEndMs >= lower) result.Add(item);
                QueryNode(mid + 1, end, lower, upper, result);
            }
        }

        private static readonly List<long> DeadIds = new List<long>();
        private static int _generation = -1;
        private static int _errors;
        private const double RangeWindowMarginMs = 15000.0;

        internal static unsafe void Tick(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!BuildProfile.Supports(NativeCapability.VisualNotes))
                return;
            try
            {
                if (track == null || track.Pointer == IntPtr.Zero) return;
                if (TimingGroupRuntime.IsResumeTransition()) return;
                if (!EnsureChart(track)) return;

                double now = TimingGroupRuntime.CurrentMs();
                if (double.IsNaN(now)) return;
                double maxLeadMs =
                    VisualSpawnTiming.MaxLeadMs(
                        track.Pointer);
                double noClipTailMs =
                    TimingGroupRuntime.NoClipTailMs();
                if (track.safeAreaPrefab == null ||
                    track.safeAreaPrefab.Pointer == IntPtr.Zero)
                    return;

                int frame = Time.frameCount;
                CollectActiveRanges(now, maxLeadMs, noClipTailMs);

                for (int i = 0; i < ActiveRanges.Count; i++)
                {
                    RangeInfo info = ActiveRanges[i];
                    long visualId = info.Id;
                    bool noClip =
                        info.Lifetime == VisualNoteLifetime.NoClip;
                    // Noclip owns its complete independent visual lifetime.
                    // It must not inherit hidegroup visibility/removal state.
                    if (!noClip &&
                        SceneControlRuntime.IsTimingGroupHidden(
                            info.TimingGroup))
                    {
                        Hide(visualId);
                        continue;
                    }

                    int timingGroup = info.TimingGroup;
                    if (!TryGetGroupMotion(
                            timingGroup, now, info.StartMs, info.EndMs,
                            out double leadMs,
                            out double durationMs,
                            out double progress))
                        continue;
                    if (noClip)
                    {
                        // Noclip disables judgement-line consumption entirely.
                        // Keeping progress at 1 would collapse the mesh to a
                        // nearly empty line and visually equal disappearance.
                        progress = 0.0;
                    }
                    double visualNow = IndependentVisualClock.VisualTimeMs(timingGroup, now);
                    if (!info.Path.Intersects(visualNow, noClip ? noClipTailMs : maxLeadMs, maxLeadMs) ||
                        (!noClip && now >= info.EndMs))
                    {
                        Hide(visualId);
                        continue;
                    }

                    IfceRef0008.IfceRef0022 note =
                        BuildRenderNote(info, leadMs);
                    if (!Entries.TryGetValue(visualId, out Entry entry))
                    {
                        entry = CreateEntry(track, visualId, ChartExtState.HasGroupAlphaTarget(info.TimingGroup), ChartExtState.NoShadow(info.TimingGroup));
                        if (entry == null) continue;
                        entry.IsHead = info.IsHead;
                        entry.JudgedSky = info.JudgedSky;
                        entry.HeadInBounds =
                            IsBracketHeadInBounds(
                                info.StartLo, info.StartHi);
                        entry.AuthoredGroup = info.Group;
                        entry.PreviousRange = info.PreviousRange;
                        entry.NextRange = info.NextRange;
                        Entries[visualId] = entry;
                    }
                    entry.SeenFrame = frame;
                    float opacity = entry.HasGroupOpacity ? ChartExtState.GroupAlphaAt(info.TimingGroup, now) : 1f;
                    UpdateEntry(track, entry, info, ref note, now,
                        leadMs, durationMs, progress, opacity);
                    UpdateBrackets(
                        track, entry, ref note, leadMs,
                        maxLeadMs);
                    if (entry.HasGroupOpacity)
                        ApplyOpacity(entry, opacity);
                }

                DeadIds.Clear();
                foreach (Entry entry in Entries.Values)
                    if (entry.SeenFrame != frame) DeadIds.Add(entry.Id);
                for (int i = 0; i < DeadIds.Count; i++)
                {
                    long id = DeadIds[i];
                    Hide(id);
                    DestroyEntry(Entries[id]);
                    Entries.Remove(id);
                }
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] noinput sky visual tick failed: " + e);
            }
        }

        // The same mesh, motion, opacity and bracket routines as Tick, with private output.
        internal sealed class PreviewSky : IDisposable
        {
            private Entry _entry;
            private readonly RangeInfo _info;
            private bool _visible, _brackets;

            internal PreviewSky(Il2Cppifapp.Game.Scenes.Game.Track track, RangeInfo info)
            {
                _info = info;
                _entry = CreateEntry(track, info.Id, ChartExtState.HasGroupAlphaTarget(info.TimingGroup), ChartExtState.NoShadow(info.TimingGroup))
                    ?? throw new InvalidOperationException("Sky preview prefab unavailable.");
                _entry.IsHead = info.IsHead;
                _entry.JudgedSky = info.JudgedSky;
                _entry.HeadInBounds = IsBracketHeadInBounds(info.StartLo, info.StartHi);
                _entry.AuthoredGroup = info.Group;
                _entry.PreviousRange = info.PreviousRange;
                _entry.NextRange = info.NextRange;
            }

            internal void Prepare(VisualTrackFrame frame)
            {
                var info = _info;
                var track = frame.TypedTrack;
                double now = frame.NowMs;
                _visible = _brackets = false;
                if (!TryGetGroupMotion(info.TimingGroup, now, info.StartMs, info.EndMs,
                        out double lead, out double duration, out double progress))
                    return;
                if (info.Lifetime == VisualNoteLifetime.NoClip) progress = 0d;
                float opacity = _entry.HasGroupOpacity ? ChartExtState.GroupAlphaAt(info.TimingGroup, now) : 1f;
                var record = BuildRenderNote(info, lead);
                UpdateEntry(track, _entry, info, ref record, now, lead, duration, progress, opacity);
                UpdateBrackets(track, _entry, ref record, lead, frame.MaxLeadMs);
                if (_entry.HasGroupOpacity) ApplyOpacity(_entry, opacity);
                _visible = opacity != 0f;
                _brackets = _entry.LeftBracket != null && _entry.LeftBracket.activeSelf;
            }

            internal void SetActive(bool active)
            {
                if (_entry == null) return;
                if (_entry.Band != null && _entry.Band.activeSelf != (active && _visible))
                    _entry.Band.SetActive(active && _visible);
                if (_entry.Shadow != null && _entry.Shadow.activeSelf != (active && _visible))
                    _entry.Shadow.SetActive(active && _visible);
                SetBracketsActive(_entry, active && _visible && _brackets);
            }

            public void Dispose()
            {
                DestroyEntry(_entry);
                _entry = null;
            }
        }

        private static void CollectActiveRanges(
            double now, double maxLeadMs, double noClipTailMs)
        {
            ActiveRanges.Clear();
            var GroupRanges = _geometry.Groups;
            var NegativeRanges = _geometry.Negative;
            for (int i = 0; i < GroupRanges.Count; i++)
            {
                GroupRangeIndex index = GroupRanges[i];
                double visualNow = IndependentVisualClock.VisualTimeMs(index.Group, now);
                index.Query(
                    visualNow - noClipTailMs - RangeWindowMarginMs,
                    visualNow + maxLeadMs + RangeWindowMarginMs,
                    ActiveRanges);
            }
            // Negative spans retain their existing final visibility path and
            // are excluded from the indexes, so no linear Contains is needed.
            for (int i = 0; i < NegativeRanges.Count; i++)
                ActiveRanges.Add(NegativeRanges[i]);
        }

        internal static bool TryGetGroupMotion(
            int timingGroup,
            double nowMs,
            double startMs,
            double endMs,
            out double leadMs,
            out double durationMs,
            out double progress)
        {
            leadMs = 0.0;
            durationMs = 0.0;
            progress = 0.0;
            if (!ContinuousVisualTiming.TryResolve(
                    timingGroup, nowMs, startMs, endMs,
                    out ContinuousVisualMotion motion))
                return false;
            // 负速组里 W(t) 单调递减，visualEnd < visualStart；
            // 这是合法跨度，长度取负值后由 UpdateEntry 渲染到线后。


            // The scroll lead belongs entirely to this timing group.
            // UpdateEntry applies the existing display scale; global time
            // normalization here would create a one-frame position jump when
            // the main timeline changes speed.
            leadMs = motion.LeadMs;
            durationMs = motion.DurationMs;
            progress = motion.AuthoredProgress;
            return true;
        }

        private static bool EnsureChart(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            ChartRuntimeFrame frame = ChartRuntimeContext.Current;
            if (!ChartRuntimeContext.IsActive ||
                frame == null || frame.VisualChart == null)
                return false;
            int generation = frame.Generation;
            if (_generation == generation && _ownerTrack == track.Pointer &&
                _geometry != null && ReferenceEquals(_geometry, frame.SkyGeometry))
                return _geometry.ById.Count != 0;

            DestroyAll();
            ActiveRanges.Clear();
            _geometry = GetGeometry(frame);
            _ownerTrack = track.Pointer;
            _generation = generation;
            return _geometry.ById.Count != 0;
        }

        internal static void HideReplayOutput()
        {
            foreach (long id in Entries.Keys)
                Hide(id);
        }

        internal static void ResetForChartSwitch()
        {
            DestroyAll();
            ActiveRanges.Clear();
            _geometry = null;
            _ownerTrack = IntPtr.Zero;
            DeadIds.Clear();
            _generation = -1;
        }

        // Publish only a complete build. No frame, slot or Unity object is retained.
        private static Geometry GetGeometry(ChartRuntimeFrame frame) =>
            frame.SkyGeometry ??= new Geometry(frame);

        internal static IReadOnlyDictionary<long, RangeInfo> CapturePreviewRanges(ChartRuntimeFrame frame) =>
            GetGeometry(frame).ById;

        private static void BuildRanges(ChartRuntimeFrame frame,
            Dictionary<long, RangeInfo> ranges, List<RangeInfo> ordered,
            List<RangeInfo> negative, List<GroupRangeIndex> indexes)
        {
            if (frame?.VisualChart == null) return;

            for (int i = 0; i < frame.VisualChart.Notes.Count; i++)
            {
                VisualNoteDescriptor descriptor =
                    frame.VisualChart.Notes[i];
                if (descriptor == null ||
                    descriptor.Kind != VisualNoteKind.SkyArea)
                    continue;
                var info = new RangeInfo
                {
                    Id = descriptor.VisualId,
                    Group = descriptor.Group & 0xFFFFFFFFL,
                    TimingGroup = descriptor.TimingGroup,
                    Lifetime = descriptor.Lifetime,
                    StartMs = (int)descriptor.StartMs,
                    EndMs = (int)descriptor.EndMs,
                    StartLo = (float)(
                        descriptor.StartCenter -
                        descriptor.StartWidth * 0.5),
                    StartHi = (float)(
                        descriptor.StartCenter +
                        descriptor.StartWidth * 0.5),
                    EndLo = (float)(
                        descriptor.EndCenter -
                        descriptor.EndWidth * 0.5),
                    EndHi = (float)(
                        descriptor.EndCenter +
                        descriptor.EndWidth * 0.5),
                    Descriptor = descriptor,
                };
                // A playable signed strip borrows the NoInput renderer. Only the current
                // compact native membership can identify it, never the visual id alone.
                if (descriptor.Lifetime == VisualNoteLifetime.NoInput &&
                    NegativeSpeedVisualRuntime.IsIndependentSky(descriptor.SourceId) &&
                    frame.SkyBlocks != null &&
                    frame.SkyBlocks.MemberById.TryGetValue(descriptor.SourceId, out var native) &&
                    native.TimingGroup == info.TimingGroup && native.AuthoredGroup == info.Group &&
                    native.StartMs == descriptor.StartMs && native.EndMs == descriptor.EndMs)
                {
                    info.JudgedSky = true;
                    info.IsHead = frame.HasBracket(native);
                }
                info.Path = ContinuousVisualPath.ForGroup(info.TimingGroup, info.StartMs, info.EndMs);
                info.VisualStartMs = info.Path.Minimum;
                info.VisualEndMs = Math.Max(info.Path.Maximum, info.Path.Minimum + 1e-6);
                // Every signed interval now has a proper extrema index.
                info.NegativeSpan = false;
                ordered.Add(info);
                ranges[info.Id] = info;
                if (info.NegativeSpan)
                    negative?.Add(info);
            }
            ordered.Sort((a, b) =>
            {
                int c = a.VisualStartMs.CompareTo(b.VisualStartMs);
                if (c != 0) return c;
                c = a.VisualEndMs.CompareTo(b.VisualEndMs);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });

            if (indexes != null)
            {
                var byTimingGroup = new Dictionary<int, List<RangeInfo>>();
                for (int i = 0; i < ordered.Count; i++)
                {
                    RangeInfo info = ordered[i];
                    if (info.NegativeSpan) continue;
                    if (!byTimingGroup.TryGetValue(info.TimingGroup, out var group))
                        byTimingGroup[info.TimingGroup] = group = new List<RangeInfo>();
                    group.Add(info);
                }
                foreach (var pair in byTimingGroup)
                    indexes.Add(new GroupRangeIndex(pair.Key, pair.Value));
            }

            var tailsByEndBucket = new Dictionary<long, List<int>>();
            var edges = new List<(int Earlier, int Later, float Lo,
                float Hi)>();
            for (int i = 0; i < ordered.Count; i++)
            {
                RangeInfo current = ordered[i];
                long firstBucket = (long)Math.Floor(
                    (current.StartMs - JoinTimeToleranceMs) /
                    JoinTimeToleranceMs);
                long lastBucket = (long)Math.Floor(
                    (current.StartMs + JoinTimeToleranceMs) /
                    JoinTimeToleranceMs);
                for (long bucket = firstBucket;
                     bucket <= lastBucket;
                     bucket++)
                {
                    if (!tailsByEndBucket.TryGetValue(
                            bucket, out List<int> candidates))
                        continue;
                    for (int ci = 0; ci < candidates.Count; ci++)
                    {
                        int previousIndex = candidates[ci];
                        RangeInfo previous =
                            ordered[previousIndex];
                        if (previous.Lifetime != current.Lifetime)
                            continue;
                        if (previous.StartMs >= current.StartMs)
                            continue;
                        if (Math.Abs(
                                (long)current.StartMs -
                                previous.EndMs) >
                            JoinTimeToleranceMs)
                            continue;
                        float lo = Math.Max(
                            previous.EndLo, current.StartLo);
                        float hi = Math.Min(
                            previous.EndHi, current.StartHi);
                        if (lo > hi + JoinSpaceTolerance)
                            continue;
                        if (lo > hi)
                        {
                            float contact = (lo + hi) * 0.5f;
                            lo = contact;
                            hi = contact;
                        }
                        edges.Add((previousIndex, i, lo, hi));
                    }
                }

                long endBucket = (long)Math.Floor(
                    current.EndMs / JoinTimeToleranceMs);
                if (!tailsByEndBucket.TryGetValue(
                        endBucket, out List<int> endList))
                    tailsByEndBucket[endBucket] =
                        endList = new List<int>(4);
                endList.Add(i);
            }

            var parent = new int[ordered.Count];
            for (int i = 0; i < parent.Length; i++)
                parent[i] = i;
            for (int i = 0; i < edges.Count; i++)
            {
                int a = Find(parent, edges[i].Earlier);
                int b = Find(parent, edges[i].Later);
                if (a != b) parent[b] = a;
            }

            for (int i = 0; i < edges.Count; i++)
            {
                if (Find(parent, edges[i].Earlier) !=
                    Find(parent, edges[i].Later))
                    continue;
                RangeInfo previous =
                    ordered[edges[i].Earlier];
                RangeInfo current =
                    ordered[edges[i].Later];
                // The renderer consumes only the envelope of all intersections.
                Vector2 edge = new Vector2(edges[i].Lo, edges[i].Hi);
                previous.NextRange = previous.IsLast ? edge : Envelope(previous.NextRange, edge);
                current.PreviousRange = current.IsFirst ? edge : Envelope(current.PreviousRange, edge);
                previous.IsLast = false;
                current.IsFirst = false;
                if (!current.JudgedSky && !previous.JudgedSky && previous.TimingGroup == current.TimingGroup)
                    current.IsHead = false;
            }

            // A same-authored-group continuation still suppresses the next
            // head even when its geometry is disconnected. It remains a
            // separate runtime block and therefore gets an independent head.
            var priorDecoration = new Dictionary<(VisualNoteLifetime, int, long), RangeInfo>();
            var lastByAuthoredGroup =
                new Dictionary<(VisualNoteLifetime, long),
                    RangeInfo>();
            for (int i = 0; i < ordered.Count; i++)
            {
                RangeInfo current = ordered[i];
                // Keep mesh adjacency independent from the bracket policy.
                if (!current.JudgedSky)
                {
                    var localKey = (current.Lifetime, current.TimingGroup, current.Group);
                    if (priorDecoration.TryGetValue(localKey, out var prior) &&
                        prior.StartMs < current.StartMs &&
                        Math.Abs((long)current.StartMs - prior.EndMs) <= JoinTimeToleranceMs)
                        current.IsHead = false;
                    priorDecoration[localKey] = current;
                }
                var key = (current.Lifetime, current.Group);
                if (lastByAuthoredGroup.TryGetValue(
                        key, out RangeInfo previous) &&
                    previous.StartMs < current.StartMs &&
                    Math.Abs(
                        (long)current.StartMs -
                        previous.EndMs) <=
                    JoinTimeToleranceMs)
                    current.IsFirst = false;
                lastByAuthoredGroup[key] = current;
            }

        }

        private static Vector2 Envelope(Vector2 a, Vector2 b) =>
            new Vector2(Math.Min(a.x, b.x), Math.Max(a.y, b.y));

        private static int Find(int[] parent, int index)
        {
            while (parent[index] != index)
            {
                parent[index] = parent[parent[index]];
                index = parent[index];
            }
            return index;
        }

        private static unsafe IfceRef0008.IfceRef0022 BuildRenderNote(
            RangeInfo info, double leadMs)
        {
            byte* buffer = stackalloc byte[
                NativeLayoutCatalog.NoteStride];
            new Span<byte>(
                buffer, NativeLayoutCatalog.NoteStride).Clear();
            IntPtr ptr = (IntPtr)buffer;
            VisualNoteDescriptor descriptor = info.Descriptor;

            Marshal.WriteInt64(
                ptr + NativeLayoutCatalog.Note.Id, info.Id);
            Marshal.WriteInt64(
                ptr + NativeLayoutCatalog.Note.Group, info.Group);
            Marshal.WriteInt32(
                ptr + NativeLayoutCatalog.Note.Side, 4);
            Marshal.WriteInt32(
                ptr + NativeLayoutCatalog.Note.Type, 5);
            Marshal.WriteInt32(
                ptr + NativeLayoutCatalog.Note.StartMs, info.StartMs);
            Marshal.WriteInt32(
                ptr + NativeLayoutCatalog.Note.EndMs, info.EndMs);
            WriteBand(
                ptr + NativeLayoutCatalog.Note.PackedStart,
                descriptor.StartCenter);
            WriteBand(
                ptr + NativeLayoutCatalog.Note.PackedEnd,
                descriptor.EndCenter);
            WriteBand(
                ptr + NativeLayoutCatalog.Note.PackedStartWidth,
                descriptor.StartWidth);
            WriteBand(
                ptr + NativeLayoutCatalog.Note.PackedEndWidth,
                descriptor.EndWidth);
            Marshal.WriteInt64(
                ptr + NativeLayoutCatalog.Note.RuntimeLead,
                BitConverter.DoubleToInt64Bits(leadMs));
            Marshal.WriteByte(
                ptr + NativeLayoutCatalog.Note.Consumed, 0);
            uint flags = descriptor.Flags & ~0x6000u;
            if (info.IsFirst) flags |= 0x2000u;
            if (info.IsLast) flags |= 0x4000u;
            Marshal.WriteInt32(
                ptr + NativeLayoutCatalog.Note.Flags,
                unchecked((int)flags));

            return Unsafe.ReadUnaligned<IfceRef0008.IfceRef0022>(
                (void*)buffer);
        }

        private static void WriteBand(
            IntPtr address, double value)
        {
            const int denominator = 1000000;
            Marshal.WriteInt32(
                address,
                (int)Math.Round(value * denominator));
            Marshal.WriteInt32(address + 4, denominator);
            Marshal.WriteInt32(
                address + 8,
                BitConverter.SingleToInt32Bits((float)value));
        }

        private static Entry CreateEntry(
            Il2Cppifapp.Game.Scenes.Game.Track track, long id, bool groupOpacity, bool noShadow)
        {
            Entry entry = null;
            try
            {
                entry = new Entry { Id = id, HasGroupOpacity = groupOpacity };
                entry.Band = CreateArea(
                    track, track.safeAreaPrefab,
                    $"IFCE_NoInputSky_{id}",
                    entry.OwnedMaterials);
                entry.Shadow = noShadow ? null : CreateArea(
                    track, track.safeAreaShadowPrefab,
                    $"IFCE_NoInputSkyShadow_{id}",
                    entry.OwnedMaterials);
                if (entry.Band is null || (!noShadow && entry.Shadow is null))
                {
                    DestroyEntry(entry);
                    return null;
                }
                entry.BandMesh = new OwnedSkyContinuousMesh(entry.Band, false);
                entry.ShadowMesh = noShadow ? null : new OwnedSkyContinuousMesh(entry.Shadow, true);
                if (groupOpacity && !noShadow)
                    entry.ShadowOpacity = SkyAreaOpacity.TryBindLayer(
                        entry.Shadow.GetComponentsInChildren<MeshRenderer>(true), entry.OwnedMaterials, shadow: true);
                entry.BandTransform = entry.Band.transform;
                entry.ShadowTransform = entry.Shadow?.transform;
                entry.BandArea =
                    entry.Band.GetComponent<
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                entry.ShadowArea =
                    entry.Shadow?.GetComponent<
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                if (entry.BandArea != null)
                {
                    entry.BaseColorDetails = entry.BandArea.colorDetails;
                    if (entry.BaseColorDetails is null)
                        entry.BaseColorDetails = track.safeAreaColorDetails;
                    entry.BandArea.colorDetails = entry.BaseColorDetails;
                }
                return entry;
            }
            catch (Exception e)
            {
                DestroyEntry(entry);
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] noinput sky visual create failed: " + e);
                return null;
            }
        }

        private static GameObject CreateArea(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            GameObject prefab, string name,
            List<Material> ownedMaterials)
        {
            if (prefab == null || prefab.Pointer == IntPtr.Zero)
                return null;
            GameObject go = null;
            try
            {
                go = UnityEngine.Object.Instantiate(prefab);
                go.name = name;
                Transform parent = track.notesContainer;
                if (parent != null && parent.Pointer != IntPtr.Zero)
                    go.transform.SetParent(parent, false);

                var area =
                    go.GetComponent<
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                var filter = go.GetComponent<MeshFilter>();
                var renderer = go.GetComponent<MeshRenderer>();
                if (area != null)
                {
                    if (filter != null) area.meshFilter = filter;
                    if (renderer != null) area.meshRenderer = renderer;
                }
                if (renderer != null)
                    ownedMaterials.AddRange(CloneMaterials(go));
                if (renderer != null)
                {
                    renderer.forceRenderingOff = false;
                    renderer.enabled = true;
                }
                go.SetActive(true);
                return go;
            }
            catch
            {
                TryDestroy(go);
                throw;
            }
        }

        private static void UpdateEntry(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry, RangeInfo info, ref IfceRef0008.IfceRef0022 note,
            double nowMs, double leadMs, double durationMs, double progress, float opacity)
        {
            float bandWidth = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(
                track.Pointer + NativeLayoutCatalog.Track.TrackWidth));
            float shadowWidth = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(
                track.Pointer + NativeLayoutCatalog.Track.NoteWidthScale));
            double trackLength = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(
                track.Pointer + NativeLayoutCatalog.Track.BaseSpeed));
            double speed = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(
                track.Pointer + NativeLayoutCatalog.Track.DepthFactor));
            double trackScale = trackLength / 3.333333334;
            double visualScale = trackScale * speed;
            double zPerMs = visualScale / 1000.0;
            double visualNow = IndependentVisualClock.VisualTimeMs(info.TimingGroup, nowMs);
            double cut = info.StartMs + (info.EndMs - info.StartMs) * progress;
            VisualNoteDescriptor descriptor = info.Descriptor;
            uint flags = descriptor.Flags;
            int leftEase = (flags & 8) != 0 ? 1 : (flags & 16) != 0 ? 2 : 0;
            int rightEase = (flags & 64) != 0 ? 1 : (flags & 128) != 0 ? 2 : 0;
            var colors = entry.BaseColorDetails ?? track.safeAreaColorDetails;
            if (SkyColorRuntime.TryGetActiveColor(info.Group, nowMs, out var style) &&
                track.safeAreaColorDetails != null)
                colors = SkyColorRuntime.GetClone(track.safeAreaColorDetails.Pointer, style) ?? colors;
            bool angled = GroupPointFlight.TryGetAxis(info.TimingGroup, out Vector3 axis);
            Vector3 shadowAxis = new Vector3(axis.x, 0f, axis.z);
            entry.BandMesh.Update(info.Path, cut, descriptor.StartCenter, descriptor.StartWidth,
                descriptor.EndCenter, descriptor.EndWidth, leftEase, rightEase, bandWidth, zPerMs,
                visualNow, info.Path.Wind[0], visualScale, 0f, info.IsFirst, info.IsLast,
                info.PreviousRange, info.NextRange, colors, signedSkyEligible: true,
                flightAxis: angled ? axis : null, groupAlpha: opacity, useGroupOpacity: entry.HasGroupOpacity);
            entry.ShadowMesh?.Update(info.Path, cut, descriptor.StartCenter, descriptor.StartWidth,
                descriptor.EndCenter, descriptor.EndWidth, leftEase, rightEase, shadowWidth, zPerMs,
                visualNow, info.Path.Wind[0], trackScale, 0f, info.IsFirst, info.IsLast,
                info.PreviousRange, info.NextRange, colors, flightAxis: angled ? shadowAxis : null);
            Vector3 sky = ReadVector3(track.Pointer + NativeLayoutCatalog.Track.RestPosition);
            Vector3 home = ReadVector3(track.Pointer + NativeLayoutCatalog.Track.HomePosition);
            float z = (float)(leadMs * zPerMs);
            Vector3 bandPosition = new Vector3(
                sky.x + (float)((descriptor.StartCenter - 0.5) * bandWidth), sky.y, sky.z + z);
            Vector3 shadowPosition = new Vector3(
                home.x + (float)((descriptor.StartCenter - 0.5) * shadowWidth), home.y, home.z + z);
            entry.BandTransform.localPosition = angled
                ? GroupPointFlight.Apply(bandPosition, sky.z, z, axis) : bandPosition;
            if (entry.ShadowTransform != null) entry.ShadowTransform.localPosition = angled
                ? GroupPointFlight.Apply(shadowPosition, home.z, z, shadowAxis) : shadowPosition;
            bool visible = opacity != 0f;
            if (entry.Band.activeSelf != visible) entry.Band.SetActive(visible);
            if (entry.Shadow != null && entry.Shadow.activeSelf != visible) entry.Shadow.SetActive(visible);
        }

        private static void ApplyOpacity(Entry entry, float opacity)
        {
            if (opacity == 0f)
            {
                SetBracketsActive(entry, false);
                return;
            }
            bool brackets = entry.LeftBracket != null && entry.LeftBracket.activeSelf;
            float value = entry.BandMesh.HasOpacityOutput ? opacity : 1f;
            bool complete = entry.Shadow == null || entry.ShadowOpacity?.TryApply(value) == true;
            if (brackets)
            {
                complete &= entry.LeftBracketOpacity?.TryApply(value) == true;
                complete &= entry.RightBracketOpacity?.TryApply(value) == true;
            }
            if (complete || value == 1f) return;
            entry.BandMesh.RestoreGroupOpacity();
            entry.ShadowOpacity?.TryApply(1f);
            entry.LeftBracketOpacity?.TryApply(1f);
            entry.RightBracketOpacity?.TryApply(1f);
        }

        private static void UpdateBrackets(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry, ref IfceRef0008.IfceRef0022 note,
            double leadMs, double maxLeadMs)
        {
            double distance = entry.JudgedSky ? Math.Abs(leadMs) : leadMs;
            bool visible = entry.IsHead &&
                           (entry.JudgedSky || (!HideBrackets && entry.HeadInBounds)) &&
                           distance > BracketLeadMinMs && distance <= maxLeadMs;
            if (!visible)
            {
                SetBracketsActive(entry, false);
                return;
            }
            if (entry.LeftBracket is null)
                CreateBrackets(track, entry);
            if (entry.LeftBracket is null ||
                entry.RightBracket is null)
                return;
            if (entry.Band is null ||
                entry.Band.Pointer == IntPtr.Zero)
                return;

            float bandScale = BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(
                    track.Pointer + NativeLayoutCatalog.Track.TrackWidth));
            Transform bandTransform = entry.BandTransform;
            if (bandTransform == null)
                bandTransform = entry.Band.transform;
            Vector3 bandPosition =
                bandTransform.localPosition;
            Quaternion rotation =
                ReadQuaternion(
                    track.Pointer + NativeLayoutCatalog.Track.RestRotation);
            float halfWidth =
                bandScale * Math.Abs(note.IfceRef0372.IfceRef0371) * 0.5f;

            Transform leftBracket = entry.LeftBracketTransform;
            if (leftBracket == null)
                leftBracket = entry.LeftBracket.transform;
            Transform rightBracket = entry.RightBracketTransform;
            if (rightBracket == null)
                rightBracket = entry.RightBracket.transform;
            leftBracket.localPosition =
                new Vector3(
                    bandPosition.x - halfWidth,
                    bandPosition.y,
                    bandPosition.z);
            rightBracket.localPosition =
                new Vector3(
                    bandPosition.x + halfWidth,
                    bandPosition.y,
                    bandPosition.z);
            entry.LeftBracket.transform.localRotation = rotation;
            entry.RightBracket.transform.localRotation =
                rotation * Quaternion.Euler(0f, 180f, 0f);
            SetBracketsActive(entry, true);
        }

        internal static bool IsBracketHeadInBounds(
            float startLo, float startHi)
        {
            return startLo >= 0f && startHi <= 1f;
        }

        private static void CreateBrackets(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry)
        {
            try
            {
                if (track.safeAreaEntryBracketPrefab == null ||
                    track.safeAreaEntryBracketPrefab.Pointer == IntPtr.Zero)
                    return;
                entry.LeftBracket = UnityEngine.Object.Instantiate(
                    track.safeAreaEntryBracketPrefab);
                entry.RightBracket = UnityEngine.Object.Instantiate(
                    track.safeAreaEntryBracketPrefab);
                entry.LeftBracket.name =
                    $"IFCE_NoInputSkyBracketL_{entry.Id}";
                entry.RightBracket.name =
                    $"IFCE_NoInputSkyBracketR_{entry.Id}";
                entry.LeftBracketTransform = entry.LeftBracket.transform;
                entry.RightBracketTransform = entry.RightBracket.transform;
                Transform parent = track.notesContainer;
                if (parent != null && parent.Pointer != IntPtr.Zero)
                {
                    entry.LeftBracket.transform.SetParent(parent, false);
                    entry.RightBracket.transform.SetParent(parent, false);
                }
                List<Material> bracketMaterials =
                    CloneMaterials(entry.LeftBracket);
                bracketMaterials.AddRange(
                    CloneMaterials(entry.RightBracket));
                entry.OwnedMaterials.AddRange(
                    bracketMaterials);
                if (entry.HasGroupOpacity)
                {
                    entry.LeftBracketOpacity = SkyAreaOpacity.TryBindLayer(
                        entry.LeftBracket.GetComponentsInChildren<MeshRenderer>(true), bracketMaterials, shadow: false);
                    entry.RightBracketOpacity = SkyAreaOpacity.TryBindLayer(
                        entry.RightBracket.GetComponentsInChildren<MeshRenderer>(true), bracketMaterials, shadow: false);
                }
            }
            catch (Exception e)
            {
                TryDestroy(entry.LeftBracket);
                TryDestroy(entry.RightBracket);
                entry.LeftBracket = null;
                entry.RightBracket = null;
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] noinput sky bracket create failed: " + e);
            }
        }

        private static List<Material> CloneMaterials(GameObject root)
        {
            var owned = new List<Material>(4);
            if (root == null || root.Pointer == IntPtr.Zero)
                return owned;
            try
            {
                var renderers =
                    root.GetComponentsInChildren<MeshRenderer>(true);
                for (int i = 0;
                     renderers != null && i < renderers.Length;
                     i++)
                {
                    MeshRenderer renderer = renderers[i];
                    if (renderer == null ||
                        renderer.sharedMaterial == null)
                        continue;
                    Material clone = new Material(
                        renderer.sharedMaterial);
                    try
                    {
                        renderer.sharedMaterial = clone;
                        owned.Add(clone);
                    }
                    catch
                    {
                        UnityEngine.Object.Destroy(clone);
                        throw;
                    }
                }
                return owned;
            }
            catch
            {
                DestroyMaterials(owned);
                throw;
            }
        }

        private static void SetBracketsActive(
            Entry entry, bool active)
        {
            try
            {
                if (entry.LeftBracket != null &&
                    entry.LeftBracket.activeSelf != active)
                    entry.LeftBracket.SetActive(active);
            }
            catch { }
            try
            {
                if (entry.RightBracket != null &&
                    entry.RightBracket.activeSelf != active)
                    entry.RightBracket.SetActive(active);
            }
            catch { }
        }

        private static Vector3 ReadVector3(IntPtr address)
        {
            return new Vector3(
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address)),
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address + 4)),
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address + 8)));
        }

        private static Quaternion ReadQuaternion(IntPtr address)
        {
            return new Quaternion(
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address)),
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address + 4)),
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address + 8)),
                BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(address + 12)));
        }

        private static void Hide(long id)
        {
            if (!Entries.TryGetValue(id, out Entry entry)) return;
            try { if (entry.Band != null) entry.Band.SetActive(false); } catch { }
            try { if (entry.Shadow != null) entry.Shadow.SetActive(false); } catch { }
            SetBracketsActive(entry, false);
        }

        private static void DestroyAll()
        {
            foreach (Entry entry in Entries.Values)
                DestroyEntry(entry);
            Entries.Clear();
        }

        private static void DestroyEntry(Entry entry)
        {
            if (entry == null) return;
            entry.BandMesh?.Dispose(); entry.ShadowMesh?.Dispose();
            entry.BandMesh = entry.ShadowMesh = null;
            DestroyMaterials(entry.OwnedMaterials);
            entry.OwnedMaterials.Clear();
            try { if (entry.Band != null) UnityEngine.Object.Destroy(entry.Band); } catch { }
            try { if (entry.Shadow != null) UnityEngine.Object.Destroy(entry.Shadow); } catch { }
            try { if (entry.LeftBracket != null) UnityEngine.Object.Destroy(entry.LeftBracket); } catch { }
            try { if (entry.RightBracket != null) UnityEngine.Object.Destroy(entry.RightBracket); } catch { }
        }

        private static void DestroyMaterials(
            IReadOnlyList<Material> materials)
        {
            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                try
                {
                    if (material != null && material.Pointer != IntPtr.Zero)
                        UnityEngine.Object.Destroy(material);
                }
                catch
                {
                }
            }
        }

        private static void TryDestroy(GameObject go)
        {
            try
            {
                if (go != null && go.Pointer != IntPtr.Zero)
                    UnityEngine.Object.Destroy(go);
            }
            catch
            {
            }
        }
    }
}
