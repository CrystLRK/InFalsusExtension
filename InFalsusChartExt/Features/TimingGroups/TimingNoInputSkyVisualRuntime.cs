using System;
using System.Collections.Generic;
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
        /// 默认保留满足显示条件的入口方括号。
        /// </summary>
        internal static bool HideBrackets = false;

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
            public bool Retained;
            public int PoolKey = -1;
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
            public bool Decoration;
            internal bool SkipDrawing => Decoration && EndMs >= StartMs && (long)EndMs - StartMs < 2;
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
            internal Geometry(ChartRuntimeFrame frame)
            {
                BuildRanges(frame, ById, new List<RangeInfo>(), Groups);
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
        private readonly struct TrackView
        {
            internal readonly float Width, ShadowWidth;
            internal readonly double BaseScale, VisualScale;
            internal readonly Vector3 Rest, Home;
            internal readonly Quaternion Rotation;

            internal TrackView(IntPtr ptr)
            {
                Width = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(ptr + NativeLayoutCatalog.Track.TrackWidth));
                ShadowWidth = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(ptr + NativeLayoutCatalog.Track.NoteWidthScale));
                BaseScale = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(ptr + NativeLayoutCatalog.Track.BaseSpeed)) / 3.333333334;
                VisualScale = BaseScale * BitConverter.Int64BitsToDouble(Marshal.ReadInt64(ptr + NativeLayoutCatalog.Track.DepthFactor));
                Rest = ReadVector3(ptr + NativeLayoutCatalog.Track.RestPosition);
                Home = ReadVector3(ptr + NativeLayoutCatalog.Track.HomePosition);
                Rotation = ReadQuaternion(ptr + NativeLayoutCatalog.Track.RestRotation);
            }
        }

        private readonly struct GroupView
        {
            internal readonly double Clock;
            internal readonly bool Angled, HasAlpha, NoShadow;
            internal readonly Vector3 Axis;
            internal readonly float Opacity;

            internal GroupView(int group, double now, double clock)
            {
                Clock = clock;
                Angled = GroupPointFlight.TryGetAxis(group, out Axis);
                NoShadow = ChartExtState.NoShadow(group);
                HasAlpha = ChartExtState.HasGroupAlphaTarget(group);
                Opacity = HasAlpha ? ChartExtState.GroupAlphaAt(group, now) : 1f;
            }
        }

        private static readonly List<(int End, GroupView View)> Batches = new();

        internal static void Tick(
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

                CollectActiveRanges(now, maxLeadMs, noClipTailMs);
                DeadIds.Clear();
                foreach (Entry entry in Entries.Values)
                {
                    if (!entry.Retained) DeadIds.Add(entry.Id);
                    entry.Retained = false;
                }
                foreach (long id in DeadIds)
                {
                    var dead = Entries[id];
                    Entries.Remove(id);
                    Retire(dead);
                }
                if (ActiveRanges.Count == 0) return;
                var view = new TrackView(track.Pointer);
                int cursor = 0;
                foreach (var batch in Batches)
                {
                    for (; cursor < batch.End; cursor++)
                    {
                        var info = ActiveRanges[cursor];
                        if (Entries.TryGetValue(info.Id, out Entry entry))
                        {
                            try { PresentSky(track, entry, info, now, maxLeadMs, view, batch.View); }
                            catch
                            {
                                Entries.Remove(info.Id);
                                DestroyEntry(entry);
                                throw;
                            }
                            continue;
                        }

                        int key = Bucket(info, batch.View);
                        entry = Rent(key);
                        if (entry != null)
                        {
                            try
                            {
                                BindEntry(entry, info);
                                PresentSky(track, entry, info, now, maxLeadMs, view, batch.View);
                                if (entry.BandMesh.HasSubmission && (entry.ShadowMesh?.HasSubmission ?? true))
                                {
                                    Entries.Add(info.Id, entry);
                                    continue;
                                }
                            }
                            catch (Exception error)
                            {
                                if (_errors++ < 20) ChartExtMod.Log.Warning("[ChartExt] sky reuse failed: " + error.Message);
                            }
                            DestroyEntry(entry);
                        }

                        entry = CreateEntry(track, info.Id, batch.View.HasAlpha, batch.View.NoShadow);
                        if (entry == null) continue;
                        try
                        {
                            BindEntry(entry, info);
                            entry.PoolKey = key;
                            PresentSky(track, entry, info, now, maxLeadMs, view, batch.View);
                            Entries.Add(info.Id, entry);
                        }
                        catch
                        {
                            DestroyEntry(entry);
                            throw;
                        }
                    }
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
                BindEntry(_entry, info);
            }

            internal void Prepare(VisualTrackFrame frame)
            {
                _visible = _brackets = false;
                var track = frame.TypedTrack;
                int group = _info.TimingGroup;
                double now = frame.NowMs;
                var settings = new GroupView(group, now, IndependentVisualClock.VisualTimeMs(group, now));
                _visible = PresentSky(track, _entry, _info, now, frame.MaxLeadMs,
                    new TrackView(track.Pointer), settings);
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
            Batches.Clear();
            double rear = Math.Max(maxLeadMs, noClipTailMs);
            foreach (var index in _geometry.Groups)
            {
                double clock = IndependentVisualClock.VisualTimeMs(index.Group, now);
                int start = ActiveRanges.Count;
                // The final predicate subtracts first. Expand by a rounding bound
                // before the inverse addition so exact boundary hits survive.
                double pad = (Math.Abs(clock) + rear + 1d) * 1e-15;
                index.Query(clock - rear - pad, clock + maxLeadMs + pad, ActiveRanges);
                if (ActiveRanges.Count == start) continue;
                bool hidden = SceneControlRuntime.IsTimingGroupHidden(index.Group);
                int write = start;
                for (int i = start; i < ActiveRanges.Count; ++i)
                {
                    var info = ActiveRanges[i];
                    bool clip = info.Lifetime == VisualNoteLifetime.NoClip;
                    if (!clip && (hidden || now >= info.EndMs)) continue;
                    if (!info.Path.Intersects(clock, clip ? noClipTailMs : maxLeadMs, maxLeadMs)) continue;
                    ActiveRanges[write++] = info;
                    if (Entries.TryGetValue(info.Id, out var entry)) entry.Retained = true;
                }
                ActiveRanges.RemoveRange(write, ActiveRanges.Count - write);
                if (write > start) Batches.Add((write, new GroupView(index.Group, now, clock)));
            }
        }

        // One owner and one chart generation. Active entries are never capped.
        private const int IdleLimit = 512;
        private const int MaxPoolSegments = 64;
        private static readonly Stack<Entry>[] Idle = new Stack<Entry>[MaxPoolSegments * 8];
        private static int _idleCount;

        private static int Bucket(RangeInfo info, in GroupView group)
        {
            int segments = info.Path.Count - 1;
            if (!info.Decoration || segments < 1 || segments > MaxPoolSegments) return -1;
            return ((segments - 1) << 3) | (group.HasAlpha ? 4 : 0) |
                (group.NoShadow ? 2 : 0) | (info.Lifetime == VisualNoteLifetime.NoClip ? 1 : 0);
        }

        private static Entry Rent(int key)
        {
            if (key < 0 || Idle[key] == null) return null;
            while (Idle[key].TryPop(out var entry))
            {
                _idleCount--;
                if (entry.Band != null && entry.BandTransform != null &&
                    ((key & 2) != 0 || (entry.Shadow != null && entry.ShadowTransform != null)) &&
                    (entry.LeftBracket == null) == (entry.RightBracket == null)) return entry;
                DestroyEntry(entry);
            }
            return null;
        }

        private static void Retire(Entry entry)
        {
            try
            {
                if (entry.Band != null) entry.Band.SetActive(false);
                if (entry.Shadow != null) entry.Shadow.SetActive(false);
                if (entry.LeftBracket != null) entry.LeftBracket.SetActive(false);
                if (entry.RightBracket != null) entry.RightBracket.SetActive(false);
                int key = entry.PoolKey;
                if (key >= 0 && _idleCount < IdleLimit &&
                    entry.BandMesh.TryRetire() && (entry.ShadowMesh?.TryRetire() ?? true) &&
                    (entry.ShadowOpacity?.TryApply(1f) ?? true) &&
                    (entry.LeftBracketOpacity?.TryApply(1f) ?? true) &&
                    (entry.RightBracketOpacity?.TryApply(1f) ?? true))
                {
                    entry.Id = entry.AuthoredGroup = -1;
                    entry.IsHead = entry.JudgedSky = entry.HeadInBounds = entry.Retained = false;
                    entry.PreviousRange = entry.NextRange = default;
                    (Idle[key] ??= new Stack<Entry>()).Push(entry);
                    _idleCount++;
                    return;
                }
            }
            catch (Exception error)
            {
                if (_errors++ < 20) ChartExtMod.Log.Warning("[ChartExt] sky retirement failed: " + error.Message);
            }
            DestroyEntry(entry);
        }

        private static void BindEntry(Entry entry, RangeInfo info)
        {
            entry.Id = info.Id;
            entry.IsHead = info.IsHead;
            entry.JudgedSky = info.JudgedSky;
            entry.HeadInBounds = IsBracketHeadInBounds(info.StartLo, info.StartHi);
            entry.AuthoredGroup = info.Group;
            entry.PreviousRange = info.PreviousRange;
            entry.NextRange = info.NextRange;
        }

        private static bool PresentSky(Il2Cppifapp.Game.Scenes.Game.Track track, Entry entry,
            RangeInfo info, double now, double maxLead, in TrackView view, in GroupView group)
        {
            var wind = info.Path.Wind;
            if (!ContinuousVisualTiming.TryResolveAt(now, info.StartMs, info.EndMs,
                group.Clock, wind[0], wind[wind.Length - 1], out var motion)) return false;
            double progress = info.Lifetime == VisualNoteLifetime.NoClip ? 0d : motion.AuthoredProgress;
            UpdateEntry(track, entry, info, now, motion.LeadMs, progress, view, group);
            if (info.SkipDrawing)
            {
                // Sub-2 ms noinput/noclip strips have no native body or projection,
                // but their independent group-head brackets remain visible.
                if (entry.Band != null && entry.Band.activeSelf)
                    entry.Band.SetActive(false);
                if (entry.Shadow != null && entry.Shadow.activeSelf)
                    entry.Shadow.SetActive(false);
            }
            UpdateBrackets(track, entry, info, now, view, motion.LeadMs, maxLead);
            if (entry.HasGroupOpacity) ApplyOpacity(entry, group.Opacity);
            return group.Opacity != 0f;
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
            Batches.Clear();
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
            Batches.Clear();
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

        // Select by the compiler's authored order, never by the moving visual window.
        // Even a hidden, off-track or sub-2ms first strip consumes the group's entry.
        internal sealed class DecorationHeads
        {
            private readonly Dictionary<(VisualNoteLifetime, int, long), (uint Start, uint End, long Id)> _first = new();
            private readonly Dictionary<(VisualNoteLifetime, int, uint), List<VisualNoteDescriptor>> _cutTails = new();

            internal void Include(VisualNoteDescriptor note)
            {
                var key = (note.Lifetime, note.TimingGroup, note.Group & 0xFFFFFFFFL);
                var order = (note.StartMs, note.EndMs, note.VisualId);
                if (!_first.TryGetValue(key, out var prior) || order.CompareTo(prior) < 0)
                    _first[key] = order;
            }

            // A slice can omit both a group's owner and another group's connecting tail.
            // Keep only omitted tails that could meet an included head at the cut.
            internal static DecorationHeads BeforeSlice(CustomSnapshotRoot root, PlaybackRange range)
            {
                var chart = root.Ingress?.VisualChart;
                if (chart == null || chart.Count == 0) return null;
                var playable = root.NegativeSkyIds?.Count > 0 ? new HashSet<long>(root.NegativeSkyIds) : null;
                var heads = new DecorationHeads();
                foreach (var note in chart.Notes)
                {
                    if (note.Kind != VisualNoteKind.SkyArea ||
                        (note.Lifetime == VisualNoteLifetime.NoInput && playable?.Contains(note.SourceId) == true))
                        continue;
                    heads.Include(note);
                    if (note.StartMs >= range.EndMs || note.EndMs < range.StartMs - JoinTimeToleranceMs ||
                        note.EndMs > range.EndMs + JoinTimeToleranceMs ||
                        range.IncludesWhole(note.StartMs, note.EndMs)) continue;
                    var key = (note.Lifetime, note.TimingGroup, note.EndMs);
                    if (!heads._cutTails.TryGetValue(key, out var tails))
                        heads._cutTails.Add(key, tails = new List<VisualNoteDescriptor>());
                    tails.Add(note);
                }
                return heads;
            }

            internal bool Owns(RangeInfo head, bool mirrored)
            {
                if (!_first.TryGetValue((head.Lifetime, head.TimingGroup, head.Group), out var first) ||
                    first.Id != head.Id) return false;
                if (_cutTails.Count == 0 || head.SkipDrawing) return true;
                // Match the same spatial test and visual ordering as BuildRanges. Omitted
                // descriptors did not participate in the current frame's mirror transform.
                for (long t = Math.Max(0L, head.StartMs - (long)JoinTimeToleranceMs);
                     t <= (long)head.StartMs + (long)JoinTimeToleranceMs; ++t)
                {
                    if (!_cutTails.TryGetValue((head.Lifetime, head.TimingGroup, (uint)t), out var tails)) continue;
                    foreach (var tail in tails)
                    {
                        if (tail.StartMs >= head.StartMs) continue;
                        double x = mirrored && !ChartExtState.IgnoreMirror(head.TimingGroup)
                            ? 1 - tail.EndCenter : tail.EndCenter;
                        float lo = Math.Max((float)(x - tail.EndWidth * 0.5), head.StartLo);
                        float hi = Math.Min((float)(x + tail.EndWidth * 0.5), head.StartHi);
                        if (lo > hi + JoinSpaceTolerance) continue;
                        var path = ContinuousVisualPath.ForGroup(head.TimingGroup, tail.StartMs, tail.EndMs);
                        if ((path.Minimum, Math.Max(path.Maximum, path.Minimum + 1e-6), tail.VisualId)
                            .CompareTo((head.VisualStartMs, head.VisualEndMs, head.Id)) < 0) return false;
                    }
                }
                return true;
            }
        }

        private static void BuildRanges(ChartRuntimeFrame frame,
            Dictionary<long, RangeInfo> ranges, List<RangeInfo> ordered,
            List<GroupRangeIndex> indexes)
        {
            if (frame?.VisualChart == null) return;
            var heads = frame.PracticeSkyHeads ?? new DecorationHeads();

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
                // Playable reverse strips also use NoInput. A compact native id can
                // collide with the original index of a decoration in another group.
                info.Decoration = !info.JudgedSky &&
                    (descriptor.Lifetime == VisualNoteLifetime.NoClip ||
                     ChartExtState.NoInputTimingGroups.Contains(info.TimingGroup) ||
                     !NegativeSpeedVisualRuntime.IsIndependentSky(descriptor.SourceId));
                if (info.Decoration && frame.PracticeSkyHeads == null) heads.Include(descriptor);
                info.Path = ContinuousVisualPath.ForGroup(info.TimingGroup, info.StartMs, info.EndMs);
                info.VisualStartMs = info.Path.Minimum;
                info.VisualEndMs = Math.Max(info.Path.Maximum, info.Path.Minimum + 1e-6);
                // Every signed interval now has a proper extrema index.
                ordered.Add(info);
                ranges[info.Id] = info;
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
                    // Keep short decoration strips in the runtime index so their
                    // group-head brackets can still follow the original timing.
                    // PresentSky disables only the strip body and shadow above.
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

            // The intersection pass can veto a group's first bracket, never promote a later one.
            var lastByAuthoredGroup =
                new Dictionary<(VisualNoteLifetime, long),
                    RangeInfo>();
            for (int i = 0; i < ordered.Count; i++)
            {
                RangeInfo current = ordered[i];
                // Keep mesh adjacency independent from the bracket policy.
                if (current.Decoration && current.IsHead)
                    current.IsHead = heads.Owns(current, frame.SkyMirrored);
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
            Entry entry, RangeInfo info, double nowMs, double leadMs, double progress,
            in TrackView view, in GroupView group)
        {
            float bandWidth = view.Width, shadowWidth = view.ShadowWidth, opacity = group.Opacity;
            double trackScale = view.BaseScale, visualScale = view.VisualScale;
            double zPerMs = visualScale / 1000.0;
            double visualNow = group.Clock;
            double cut = info.StartMs + (info.EndMs - info.StartMs) * progress;
            VisualNoteDescriptor descriptor = info.Descriptor;
            uint flags = descriptor.Flags;
            int leftEase = (flags & 8) != 0 ? 1 : (flags & 16) != 0 ? 2 : 0;
            int rightEase = (flags & 64) != 0 ? 1 : (flags & 128) != 0 ? 2 : 0;
            var colors = entry.BaseColorDetails ?? track.safeAreaColorDetails;
            if (SkyColorRuntime.TryGetActiveColor(info.Group, nowMs, out var style) &&
                track.safeAreaColorDetails != null)
                colors = SkyColorRuntime.GetClone(track.safeAreaColorDetails.Pointer, style) ?? colors;
            bool angled = group.Angled;
            Vector3 axis = group.Axis;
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
            Vector3 sky = view.Rest, home = view.Home;
            float z = (float)(leadMs * zPerMs);
            Vector3 bandPosition = new Vector3(
                sky.x + (float)((descriptor.StartCenter - 0.5) * bandWidth), sky.y, sky.z + z);
            Vector3 shadowPosition = new Vector3(
                home.x + (float)((descriptor.StartCenter - 0.5) * shadowWidth), home.y, home.z + z);
            entry.BandTransform.localPosition = angled
                ? GroupPointFlight.Apply(bandPosition, sky.z, z, axis) : bandPosition;
            if (entry.ShadowTransform != null) entry.ShadowTransform.localPosition = angled
                ? GroupPointFlight.Apply(shadowPosition, home.z, z, shadowAxis) : shadowPosition;
            bool visible = opacity != 0f && entry.BandMesh.HasSubmission;
            if (entry.Band.activeSelf != visible) entry.Band.SetActive(visible);
            if (entry.Shadow != null)
            {
                bool showShadow = opacity != 0f && entry.ShadowMesh.HasSubmission;
                if (entry.Shadow.activeSelf != showShadow) entry.Shadow.SetActive(showShadow);
            }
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
            Entry entry, RangeInfo info, double now, in TrackView view,
            double leadMs, double maxLeadMs)
        {
            double distance = entry.JudgedSky ? Math.Abs(leadMs) : leadMs;
            // Re-evaluate on seek. Signed distance alone can grow again after the hit.
            bool visible = (info.Lifetime == VisualNoteLifetime.NoClip || now < info.StartMs) &&
                           entry.IsHead &&
                           // The original game draws the group-head brackets for no-input and no-clip
                           // SkyAreas even when the authored head extends beyond the normalized track
                           // bounds. HeadInBounds is retained as diagnostic state, but it must not
                           // suppress this independent decorative bracket path.
                        (entry.JudgedSky || !HideBrackets) &&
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

            Transform bandTransform = entry.BandTransform;
            if (bandTransform == null)
                bandTransform = entry.Band.transform;
            Vector3 bandPosition =
                bandTransform.localPosition;
            Quaternion rotation = view.Rotation;
            float halfWidth = view.Width * Math.Abs((float)info.Descriptor.StartWidth) * 0.5f;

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
                entry.PoolKey = -1;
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
            foreach (var bucket in Idle)
                if (bucket != null)
                    while (bucket.TryPop(out var entry)) DestroyEntry(entry);
            _idleCount = 0;
        }

        private static void DestroyEntry(Entry entry)
        {
            if (entry == null) return;
            // A lost Unity wrapper must not interrupt teardown of the rest of the pool.
            try { entry.BandMesh?.Dispose(); } catch (Exception error) { ReportDisposal(error); }
            try { entry.ShadowMesh?.Dispose(); } catch (Exception error) { ReportDisposal(error); }
            entry.BandMesh = entry.ShadowMesh = null;
            DestroyMaterials(entry.OwnedMaterials);
            entry.OwnedMaterials.Clear();
            try { if (entry.Band != null) UnityEngine.Object.Destroy(entry.Band); } catch { }
            try { if (entry.Shadow != null) UnityEngine.Object.Destroy(entry.Shadow); } catch { }
            try { if (entry.LeftBracket != null) UnityEngine.Object.Destroy(entry.LeftBracket); } catch { }
            try { if (entry.RightBracket != null) UnityEngine.Object.Destroy(entry.RightBracket); } catch { }
        }

        private static void ReportDisposal(Exception error)
        {
            if (_errors++ < 20) ChartExtMod.Log.Warning("[ChartExt] sky mesh cleanup: " + error.Message);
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
