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
        private static int _diagLogs;

        private const double BracketLeadMinMs = 5.0;
        private const double JoinTimeToleranceMs = 2.0;
        private const float JoinSpaceTolerance = 1e-9f;
        // SkySafeArea 的 _KZ 网格缓存键（与 NegativeSpeedVisualRuntime 一致）。
        private const int SkyCacheKeyOffset = 0x58;
        private const double SkyCacheInvalid = -2.0;
        private static int _negDebugLogs;
        private static int _meshDebugLogs;

        private sealed class Entry
        {
            public long Id;
            public long AuthoredGroup;
            public GameObject Band;
            public GameObject Shadow;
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
            public bool HeadInBounds;
            public Vector2 PreviousRange = new Vector2(0f, 1f);
            public Vector2 NextRange = new Vector2(0f, 1f);
            public int SeenFrame = -1;
            public readonly List<Material> OwnedMaterials =
                new List<Material>(4);
        }

        private sealed class RangeInfo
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
            public bool IsHead;
            public bool IsFirst = true;
            public bool IsLast = true;
            public bool NegativeSpan;
            public Vector2 PreviousRange = new Vector2(0f, 1f);
            public Vector2 NextRange = new Vector2(0f, 1f);
            public readonly List<Vector2> PreviousRanges =
                new List<Vector2>(2);
            public readonly List<Vector2> NextRanges =
                new List<Vector2>(2);
            public VisualNoteDescriptor Descriptor;
        }

        private static readonly Dictionary<long, Entry> Entries =
            new Dictionary<long, Entry>();
        private static readonly Dictionary<long, RangeInfo> Ranges =
            new Dictionary<long, RangeInfo>();
        private static readonly List<RangeInfo> OrderedRanges =
            new List<RangeInfo>();
        private static readonly List<RangeInfo> ActiveRanges =
            new List<RangeInfo>();
        private static readonly List<RangeInfo> NegativeRanges =
            new List<RangeInfo>();
        // Each immutable index belongs to one W_g time domain. Querying by
        // interval, rather than advancing a cursor, also supports time reversal.
        private sealed class GroupRangeIndex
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

        private static readonly List<GroupRangeIndex> GroupRanges =
            new List<GroupRangeIndex>();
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
                    if (_diagLogs < 24 && leadMs > 0.0 && leadMs < 4000.0)
                    {
                        _diagLogs++;
                        ChartExtMod.Log.Msg(
                            $"[diag-sky] id={visualId} group={timingGroup}" +
                            $" start={info.StartMs} end={info.EndMs}" +
                            $" lead={leadMs:F1} dur={durationMs:F1}" +
                            $" prog={progress:F3}");
                    }
                    if (noClip)
                    {
                        // Noclip disables judgement-line consumption entirely.
                        // Keeping progress at 1 would collapse the mesh to a
                        // nearly empty line and visually equal disappearance.
                        progress = 0.0;
                    }
                    bool pastVisibleTail = noClip &&
                        leadMs < -noClipTailMs;
                    if (leadMs > maxLeadMs ||
                        (!noClip && progress >= 1.0) ||
                        pastVisibleTail)
                    {
                        Hide(visualId);
                        continue;
                    }

                    Il2Cpp_b._fA note =
                        BuildRenderNote(info, leadMs);
                    if (!Entries.TryGetValue(visualId, out Entry entry))
                    {
                        entry = CreateEntry(track, visualId);
                        if (entry == null) continue;
                        entry.IsHead = info.IsFirst;
                        entry.HeadInBounds =
                            IsBracketHeadInBounds(
                                info.StartLo, info.StartHi);
                        entry.AuthoredGroup = info.Group;
                        entry.PreviousRange = info.PreviousRange;
                        entry.NextRange = info.NextRange;
                        Entries[visualId] = entry;
                    }
                    entry.SeenFrame = frame;
                    UpdateEntry(track, entry, ref note, now,
                        leadMs, durationMs, progress);
                    UpdateBrackets(
                        track, entry, ref note, leadMs,
                        maxLeadMs);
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

        private static void CollectActiveRanges(
            double now, double maxLeadMs, double noClipTailMs)
        {
            ActiveRanges.Clear();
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
            if (!motion.HasVisualSpan)
                return false;

            // The scroll lead belongs entirely to this timing group.
            // UpdateEntry applies the existing display scale; global time
            // normalization here would create a one-frame position jump when
            // the main timeline changes speed.
            leadMs = motion.LeadMs;
            durationMs = motion.DurationMs;
            progress = motion.Progress;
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
            if (_generation == generation)
                return true;

            DestroyAll();
            Ranges.Clear();
            OrderedRanges.Clear();
            ActiveRanges.Clear();
            NegativeRanges.Clear();
            GroupRanges.Clear();
            BuildRanges();
            _generation = generation;
            return Ranges.Count > 0;
        }

        internal static void ResetForChartSwitch()
        {
            DestroyAll();
            Ranges.Clear();
            OrderedRanges.Clear();
            ActiveRanges.Clear();
            NegativeRanges.Clear();
            GroupRanges.Clear();
            DeadIds.Clear();
            _generation = -1;
        }

        private static void BuildRanges()
        {
            Ranges.Clear();
            OrderedRanges.Clear();
            NegativeRanges.Clear();
            GroupRanges.Clear();
            ChartRuntimeFrame frame = ChartRuntimeContext.Current;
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
                info.VisualStartMs = IndependentVisualClock.VisualTimeMs(
                    info.TimingGroup, info.StartMs);
                info.VisualEndMs = IndependentVisualClock.VisualTimeMs(
                    info.TimingGroup, info.EndMs);
                info.NegativeSpan =
                    info.VisualEndMs < info.VisualStartMs;
                if (!double.IsFinite(info.VisualStartMs))
                    info.VisualStartMs = info.StartMs;
                if (!double.IsFinite(info.VisualEndMs))
                    info.VisualEndMs = info.EndMs;
                OrderedRanges.Add(info);
                Ranges[info.Id] = info;
                if (info.NegativeSpan)
                    NegativeRanges.Add(info);
            }
            OrderedRanges.Sort((a, b) =>
            {
                int c = a.VisualStartMs.CompareTo(b.VisualStartMs);
                if (c != 0) return c;
                c = a.VisualEndMs.CompareTo(b.VisualEndMs);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });

            var byTimingGroup = new Dictionary<int, List<RangeInfo>>();
            for (int i = 0; i < OrderedRanges.Count; i++)
            {
                RangeInfo info = OrderedRanges[i];
                if (info.NegativeSpan) continue;
                if (!byTimingGroup.TryGetValue(info.TimingGroup, out var group))
                    byTimingGroup[info.TimingGroup] = group = new List<RangeInfo>();
                group.Add(info);
            }
            foreach (var pair in byTimingGroup)
                GroupRanges.Add(new GroupRangeIndex(pair.Key, pair.Value));

            var tailsByEndBucket = new Dictionary<long, List<int>>();
            var edges = new List<(int Earlier, int Later, float Lo,
                float Hi)>();
            for (int i = 0; i < OrderedRanges.Count; i++)
            {
                RangeInfo current = OrderedRanges[i];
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
                            OrderedRanges[previousIndex];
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

            var parent = new int[OrderedRanges.Count];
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
                    OrderedRanges[edges[i].Earlier];
                RangeInfo current =
                    OrderedRanges[edges[i].Later];
                previous.IsLast = false;
                current.IsFirst = false;
                AddRange(
                    previous.NextRanges,
                    new Vector2(edges[i].Lo, edges[i].Hi));
                AddRange(
                    current.PreviousRanges,
                    new Vector2(edges[i].Lo, edges[i].Hi));
            }

            // A same-authored-group continuation still suppresses the next
            // head even when its geometry is disconnected. It remains a
            // separate runtime block and therefore gets an independent head.
            var lastByAuthoredGroup =
                new Dictionary<(VisualNoteLifetime, long),
                    RangeInfo>();
            for (int i = 0; i < OrderedRanges.Count; i++)
            {
                RangeInfo current = OrderedRanges[i];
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

            for (int i = 0; i < OrderedRanges.Count; i++)
            {
                RangeInfo info = OrderedRanges[i];
                info.PreviousRange = MergeRenderRanges(
                    info.PreviousRanges);
                info.NextRange = MergeRenderRanges(
                    info.NextRanges);
            }
        }

        private static Vector2 MergeRenderRanges(
            List<Vector2> ranges)
        {
            if (ranges.Count == 0)
                return new Vector2(0f, 1f);
            float lo = ranges[0].x;
            float hi = ranges[0].y;
            for (int i = 1; i < ranges.Count; i++)
            {
                if (ranges[i].x < lo) lo = ranges[i].x;
                if (ranges[i].y > hi) hi = ranges[i].y;
            }
            return new Vector2(lo, hi);
        }

        private static void AddRange(
            List<Vector2> ranges, Vector2 added)
        {
            int insert = 0;
            while (insert < ranges.Count &&
                   ranges[insert].x < added.x)
                insert++;
            ranges.Insert(insert, added);

            int write = 0;
            for (int read = 0; read < ranges.Count; read++)
            {
                if (write == 0)
                {
                    ranges[write++] = ranges[read];
                    continue;
                }
                Vector2 previous = ranges[write - 1];
                Vector2 current = ranges[read];
                if (current.x <=
                    previous.y + JoinSpaceTolerance)
                {
                    ranges[write - 1] = new Vector2(
                        previous.x,
                        Math.Max(previous.y, current.y));
                }
                else
                {
                    ranges[write++] = current;
                }
            }
            if (write < ranges.Count)
                ranges.RemoveRange(write, ranges.Count - write);
        }

        private static int Find(int[] parent, int index)
        {
            while (parent[index] != index)
            {
                parent[index] = parent[parent[index]];
                index = parent[index];
            }
            return index;
        }

        private static unsafe Il2Cpp_b._fA BuildRenderNote(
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

            return Unsafe.ReadUnaligned<Il2Cpp_b._fA>(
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
            Il2Cppifapp.Game.Scenes.Game.Track track, long id)
        {
            Entry entry = null;
            try
            {
                entry = new Entry { Id = id };
                entry.Band = CreateArea(
                    track, track.safeAreaPrefab,
                    $"IFCE_NoInputSky_{id}",
                    entry.OwnedMaterials);
                entry.Shadow = CreateArea(
                    track, track.safeAreaShadowPrefab,
                    $"IFCE_NoInputSkyShadow_{id}",
                    entry.OwnedMaterials);
                if (entry.Band is null || entry.Shadow is null)
                {
                    DestroyEntry(entry);
                    return null;
                }
                entry.BandTransform = entry.Band.transform;
                entry.ShadowTransform = entry.Shadow.transform;
                entry.BandArea =
                    entry.Band.GetComponent<
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                entry.ShadowArea =
                    entry.Shadow.GetComponent<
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
            Entry entry, ref Il2Cpp_b._fA note,
            double nowMs, double leadMs,
            double durationMs, double progress)
        {
            float bandScale = BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(
                    track.Pointer + NativeLayoutCatalog.Track.TrackWidth));
            float shadowScale = BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(
                    track.Pointer + NativeLayoutCatalog.Track.NoteWidthScale));
            double trackLength = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    track.Pointer + NativeLayoutCatalog.Track.BaseSpeed));
            double speed = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    track.Pointer + NativeLayoutCatalog.Track.DepthFactor));
            double trackScale = trackLength / 3.333333334;
            double visualScale = trackScale * speed;
            double zPerMs = visualScale / 1000.0;
            float bandZScale = (float)visualScale;
            float shadowZScale = (float)trackScale;
            double durationSeconds = durationMs / 1000.0;
            double visualLength = durationSeconds * visualScale;
            double anchorLead = leadMs;
            double bandProgress = progress;
            double anchorSeconds = leadMs;
            bool mirroredBand = false;
            if (durationMs < 0.0)
            {
                // 负速组：整条带长度不变，只在判定线处逐段消耗。
                // 用 progress（0..1）交给 _KZ 裁剪，网格与材质做
                // 轴对称；锚点保持在头部，长度取正值。
                visualLength = Math.Abs(
                    durationSeconds * visualScale);
                anchorLead = leadMs;
                bandProgress = progress;
                anchorSeconds = leadMs;
                mirroredBand = true;
                // 条带锚在尾端时，_fA 的运行时 lead 也必须同步为尾端，
                // 否则 _KZ 会按头部时间与尾端长度错配，把条带压扁。
                note._Ee = anchorSeconds;
                if (_negDebugLogs < 120)
                {
                    _negDebugLogs++;
                    ChartExtMod.Log.Msg(
                        "[noinput-debug] id=" + entry.Id +
                        " now=" + nowMs.ToString("F1") +
                        " leadS=" + leadMs.ToString("F3") +
                        " dur=" + durationMs.ToString("F3") +
                        " progress=" + progress.ToString("F4") +
                        " len=" + visualLength.ToString("F4") +
                        " z=" + (zPerMs * anchorLead).ToString("F3"));
                }
            }
            double chartSeconds = nowMs / 1000.0;
            double noteStartSeconds =
                chartSeconds + anchorSeconds / 1000.0;
            Vector2 rangePrev = mirroredBand
                ? Vector2.zero : entry.PreviousRange;
            Vector2 rangeNext = mirroredBand
                ? Vector2.zero : entry.NextRange;

            if (entry.BandArea != null)
            {
                if (SkyColorRuntime.TryGetActiveColor(
                        entry.AuthoredGroup, nowMs,
                        out uint rgba, out bool edgeGlow) &&
                    track.safeAreaColorDetails != null)
                {
                    var tinted = SkyColorRuntime.GetClone(
                        track.safeAreaColorDetails.Pointer,
                        rgba, edgeGlow);
                    if (tinted != null)
                        entry.BandArea.colorDetails = tinted;
                }
                else
                {
                    entry.BandArea.colorDetails =
                            entry.BaseColorDetails ?? track.safeAreaColorDetails;
                }
            }

            if (entry.BandArea != null)
            {
                if (durationMs < 0.0)
                    InvalidateSkyCache(entry.BandArea);
                entry.BandArea._KZ(
                    ref note,
                    bandScale,
                    (float)chartSeconds,
                    noteStartSeconds,
                    visualLength,
                    bandZScale,
                    0f,
                    bandProgress,
                    rangePrev,
                    rangeNext);
                Vector3 zero = ReadVector3(
                    track.Pointer + NativeLayoutCatalog.Track.RestPosition);
                float x = -bandScale * 0.5f +
                          bandScale * note._Ce._LD;
                float z = (float)(zPerMs * anchorLead);
                Transform tr = entry.BandTransform;
                if (tr == null) tr = entry.Band.transform;
                tr.localPosition = new Vector3(
                    zero.x + x, zero.y,
                    zero.z + z);
                if (!entry.Band.activeSelf) entry.Band.SetActive(true);
                if (durationMs < 0.0)
                {
                    MirrorArea(entry.BandArea, entry.Band);
                    if (_meshDebugLogs < 60)
                    {
                        _meshDebugLogs++;
                        try
                        {
                            MeshFilter filter = entry.BandArea.meshFilter;
                            Mesh mesh = filter == null
                                ? null : filter.sharedMesh;
                            if (mesh != null &&
                                mesh.Pointer != IntPtr.Zero)
                            {
                                Bounds b = mesh.bounds;
                                ChartExtMod.Log.Msg(
                                    "[noinput-mesh] id=" + entry.Id +
                                    " want=" +
                                    visualLength.ToString("F4") +
                                    " size=(" +
                                    b.size.x.ToString("F3") + "," +
                                    b.size.y.ToString("F3") + "," +
                                    b.size.z.ToString("F3") + ")" +
                                    " center=(" +
                                    b.center.x.ToString("F3") + "," +
                                    b.center.y.ToString("F3") + "," +
                                    b.center.z.ToString("F3") + ")");
                            }
                        }
                        catch { }
                    }
                }
            }

            if (entry.ShadowArea != null)
            {
                if (durationMs < 0.0)
                    InvalidateSkyCache(entry.ShadowArea);
                entry.ShadowArea._KZ(
                    ref note,
                    shadowScale,
                    (float)chartSeconds,
                    noteStartSeconds,
                    visualLength,
                    shadowZScale,
                    0f,
                    bandProgress,
                    rangePrev,
                    rangeNext);
                Vector3 zero = ReadVector3(
                    track.Pointer + NativeLayoutCatalog.Track.HomePosition);
                float x = -shadowScale * 0.5f +
                          shadowScale * note._Ce._LD;
                float z = (float)(zPerMs * anchorLead);
                Transform tr = entry.ShadowTransform;
                if (tr == null) tr = entry.Shadow.transform;
                tr.localPosition = new Vector3(
                    zero.x + x, zero.y,
                    zero.z + z);
                if (!entry.Shadow.activeSelf) entry.Shadow.SetActive(true);
                if (durationMs < 0.0)
                    MirrorArea(entry.ShadowArea, entry.Shadow);
            }
        }

        private static void InvalidateSkyCache(
            Il2Cppifapp.Game.Scenes.Game.SkySafeArea area)
        {
            try
            {
                if (area == null || area.Pointer == IntPtr.Zero) return;
                Marshal.WriteInt64(
                    area.Pointer + SkyCacheKeyOffset,
                    BitConverter.DoubleToInt64Bits(SkyCacheInvalid));
            }
            catch { }
        }

        /// <summary>
        /// 负速条带的轴对称：沿局部 Y（长度轴）镜像网格并反转三角形
        /// 绕序，同时把材质的可见区间映射到 p -> -p。
        /// </summary>
        private static void MirrorArea(
            Il2Cppifapp.Game.Scenes.Game.SkySafeArea area,
            GameObject go)
        {
            try
            {
                if (area == null || area.Pointer == IntPtr.Zero) return;
                MeshFilter filter = area.meshFilter;
                if (filter == null && go != null &&
                    go.Pointer != IntPtr.Zero)
                {
                    try { filter = go.GetComponent<MeshFilter>(); }
                    catch { }
                }
                Mesh mesh = filter == null ? null : filter.sharedMesh;
                if (mesh == null || mesh.Pointer == IntPtr.Zero) return;
                Vector3[] vertices = mesh.vertices;
                if (vertices == null || vertices.Length == 0) return;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 v = vertices[i];
                    v.y = -v.y;
                    vertices[i] = v;
                }
                mesh.vertices = vertices;
                int[] triangles = mesh.triangles;
                if (triangles != null)
                {
                    for (int i = 0; i + 2 < triangles.Length; i += 3)
                    {
                        int swap = triangles[i + 1];
                        triangles[i + 1] = triangles[i + 2];
                        triangles[i + 2] = swap;
                    }
                    mesh.triangles = triangles;
                }
                mesh.RecalculateBounds();
                MeshRenderer renderer = area.meshRenderer;
                if (renderer == null && go != null &&
                    go.Pointer != IntPtr.Zero)
                {
                    try { renderer = go.GetComponent<MeshRenderer>(); }
                    catch { }
                }
                Material material = renderer == null
                    ? null
                    : renderer.material;
                if (material == null ||
                    material.Pointer == IntPtr.Zero) return;
                if (!material.HasProperty("_VisualStart") ||
                    !material.HasProperty("_VisualLength")) return;
                float start = material.GetFloat("_VisualStart");
                float length = material.GetFloat("_VisualLength");
                if (float.IsNaN(start) || float.IsNaN(length) ||
                    float.IsInfinity(start) || float.IsInfinity(length))
                    return;
                material.SetFloat("_VisualStart", -(start + length));
            }
            catch { }
        }

        private static void UpdateBrackets(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry, ref Il2Cpp_b._fA note,
            double leadMs, double maxLeadMs)
        {
            if (HideBrackets)
            {
                SetBracketsActive(entry, false);
                return;
            }
            bool visible = entry.IsHead &&
                           entry.HeadInBounds &&
                           note._Ee > BracketLeadMinMs &&
                           leadMs <= maxLeadMs;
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
                bandScale * Math.Abs(note._De._LD) * 0.5f;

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
