using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Independent renderer for target normal SkyBlock members. The native
    /// SkyArea objects remain untouched and are removed from the target spawn
    /// list; this runtime owns visibility and lifetime for target members only.
    /// </summary>
    internal static class SkyBlockVisualRuntime
    {
        private const double EndRetainMs = 2000.0;
        private const double BracketLeadMinMs = 5.0;
        private const int MaxCreationsPerFrame = 8;
        private const uint HeadFlag = 0x2000u;
        private const uint TailFlag = 0x4000u;

        private sealed class Entry
        {
            internal SkyBlockMember Member;
            internal GameObject AlphaRoot;
            internal GameObject Band;
            internal GameObject Shadow;
            internal OwnedSkyContinuousMesh BandMesh, ShadowMesh;
            internal SkyAreaOpacity.Layer ShadowAlpha, LeftBracketAlpha, RightBracketAlpha;
            internal GameObject LeftBracket;
            internal GameObject RightBracket;
            internal Il2Cppifapp.Game.Scenes.Game.SkySafeArea
                BandArea;
            internal Il2Cppifapp.Game.Scenes.Game.SkySafeArea
                ShadowArea;
            internal UnityEngine.MeshRenderer[] BandRenderers;
            internal UnityEngine.MeshRenderer[] ShadowRenderers;
            internal Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails
                BaseColorDetails;
            internal Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails
                BombColorDetails;
            internal bool BracketsActive;
            internal bool BandActive;
            internal bool ShadowActive;
            internal bool RenderSuppressed;
            internal readonly List<Material> OwnedMaterials =
                new List<Material>(4);
        }

        private static readonly List<SkyBlockMember>
            ActiveMembers =
                new List<SkyBlockMember>(64);
        private static readonly Stack<Entry> FreeEntries =
            new Stack<Entry>(64);
        private static readonly Stack<Entry> FreeAlphaEntries =
            new Stack<Entry>();
        private static Entry[] _entries = Array.Empty<Entry>();
        private static ContinuousVisualPath[] _paths = Array.Empty<ContinuousVisualPath>();
        private static int _generation = -1;
        private static SkyVisualWindowIndex _windowIndex;
        private static SkyBlockPlan _windowPlan;
        private static int _windowGeneration = -1;
        private static int _windowSlotVersion = -1;
        private static bool _windowUsesFallback;
        private static readonly List<int> WindowCandidates = new List<int>(64);
        private static readonly List<int> RetainedCandidates = new List<int>();
        private static int[] _lastWindowVisit = Array.Empty<int>();
        private static bool[] _memberActive = Array.Empty<bool>();
        private static int _windowVisit;
        private static double _lastNow = double.NaN;
        private static double _visualNowInput = double.NaN;
        private static double _visualNowValue = double.NaN;
        private static double _spawnLeadMs =
            VisualSpawnTiming.NativeQuickLeadMs;
        private static int _creationsThisFrame;
        private static int _errors;
        private static bool _lineActive;
        private static long _lineMemberId;
        private static float _lineLo;
        private static float _lineHi;
        private static double _lineProgress;
        private static readonly Dictionary<long, int> VisualIndexById =
            new Dictionary<long, int>();
        private static readonly HashSet<long> AbandonedVisualIds =
            new HashSet<long>();

        internal static bool IsVisualAbandoned(long id)
            => AbandonedVisualIds.Contains(id);

        private static void MarkVisualAbandoned(long id)
        {
            if (id >= 0) AbandonedVisualIds.Add(id);
        }

        internal static bool HasActiveEntry(long id)
        {
            if (!VisualIndexById.TryGetValue(id, out int index))
                return false;
            if (index < 0 || index >= _entries.Length)
                return false;
            Entry entry = _entries[index];
            return entry != null &&
                   entry.BandActive &&
                   entry.Band != null;
        }

        /// <summary>
        /// The member currently crossing the judgement line, as decided by
        /// this frame's render pass (after release checks). The line glow
        /// consumes this state instead of recomputing its own window, so
        /// both appear and disappear on the same frame.
        /// </summary>
        internal static bool TryGetLineState(
            out long id, out float lo, out float hi,
            out double progress)
        {
            id = _lineMemberId;
            lo = _lineLo;
            hi = _lineHi;
            progress = _lineProgress;
            return _lineActive;
        }

        internal static void OnChartCompiled()
        {
            if (!BuildProfile.Supports(NativeCapability.SkyBlock))
                return;
            SkyBlockPlan plan = CurrentPlan();
            int generation = plan?.Generation ?? -1;
            if (_generation == generation) return;
            DestroyAll();
            AbandonedVisualIds.Clear();
            _generation = generation;
            ClearWindowIndex();
            _lastNow = double.NaN;
            _visualNowInput = double.NaN;
            _visualNowValue = double.NaN;
            ActiveMembers.Clear();
            _entries = plan == null ||
                       plan.VisualMembers.Count == 0
                ? Array.Empty<Entry>()
                : new Entry[plan.VisualMembers.Count];
            _paths = new ContinuousVisualPath[_entries.Length];
            VisualIndexById.Clear();
            if (plan != null)
            {
                for (int i = 0;
                     i < plan.VisualMembers.Count;
                     i++)
                {
                    SkyBlockMember member =
                        plan.VisualMembers[i];
                    VisualIndexById[member.Id] = i;
                    _paths[i] = ContinuousVisualPath.ForGroup(member.TimingGroup, member.StartMs, member.EndMs);
                    member.VisualTimingGeneration = -1;
                    member.VisualStartMs = 0.0;
                    member.VisualEndMs = 0.0;
                }
            }
        }

        internal static void Tick(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!BuildProfile.Supports(NativeCapability.SkyBlock))
                return;
            try
            {
                if (track == null ||
                    track.Pointer == IntPtr.Zero)
                    return;
                SkyBlockPlan plan = CurrentPlan();
                if (plan == null ||
                    plan.VisualMembers.Count == 0 ||
                    !SkyBlockRuntimeSlots.Ensure(plan))
                    return;
                if (_generation != plan.Generation)
                    OnChartCompiled();
                if (_entries.Length != plan.VisualMembers.Count)
                    return;
                if (TimingGroupRuntime.IsResumeTransition())
                    return;

                double now =
                    TimingGroupRuntime.CurrentMs();
                if (double.IsNaN(now)) return;
                _lineActive = false;
                _spawnLeadMs =
                    VisualSpawnTiming.MaxLeadMs(
                        track.Pointer);
                _creationsThisFrame = 0;
                RefreshActiveMembers(plan, now);

                for (int i = 0;
                     i < ActiveMembers.Count;
                     i++)
                {
                    SkyBlockMember member =
                        ActiveMembers[i];
                    bool continuousBomb =
                        member.BombAreaRetained;
                    if (SceneControlRuntime.IsNoteHidden(member.Id))
                    {
                        Entry hiddenEntry =
                            _entries[member.VisualIndex];
                        if (hiddenEntry != null)
                            SetEntryRenderVisible(
                                hiddenEntry, false);
                        if (continuousBomb)
                            continue;
                        if (now <
                            member.EndMs + EndRetainMs)
                            continue;
                        ReleaseActiveAt(i);
                        i--;
                        continue;
                    }
                    if (!SkyBlockRuntimeSlots.TryNote(
                            member, out IntPtr notePtr))
                    {
                        Entry unavailableEntry =
                            _entries[member.VisualIndex];
                        if (unavailableEntry != null)
                            Hide(unavailableEntry);
                        if (!ShouldRetainUnavailableMember(
                                member, now))
                        {
                            ReleaseActiveAt(i);
                            i--;
                        }
                        continue;
                    }
                    if (!continuousBomb &&
                        now >= member.EndMs &&
                        !member.JudgementSettled)
                        SyncFinalRecordState(member);
                    // Safety valve: a member must never outlive its authored
                    // interval indefinitely. The normal release path still
                    // uses the visual timeline; this cap only catches a
                    // stalled or inconsistent visual window.
                    if (continuousBomb)
                    {
                        member.PastEndSinceMs = double.NaN;
                    }
                    else if (now >= member.EndMs)
                    {
                        if (double.IsNaN(member.PastEndSinceMs))
                            member.PastEndSinceMs = now;
                        double authoredMs = Math.Max(
                            0.0,
                            (double)member.EndMs - member.StartMs);
                        double releaseCapMs = Math.Max(
                            EndRetainMs, authoredMs * 4.0);
                        if (now - member.PastEndSinceMs >=
                            releaseCapMs)
                        {
                            ReleaseActiveAt(i);
                            i--;
                            continue;
                        }
                    }
                    else
                    {
                        member.PastEndSinceMs = double.NaN;
                    }
                    if (!TryGetVisualTiming(
                            member, now,
                            out double visualNow,
                            out double visualStart,
                            out double visualEnd))
                    {
                        Entry existing = _entries[member.VisualIndex];
                        if (existing?.AlphaRoot != null &&
                            ChartExtState.GroupAlphaAt(member.TimingGroup, now) == 0f)
                            SetAlphaOutputVisible(existing, false);
                        continue;
                    }
                    if (continuousBomb && visualNow < visualEnd)
                        visualNow = visualEnd;

                    double leadMs = PositionLeadMs(
                        visualStart, visualNow);
                    double durationMs =
                        visualEnd - visualStart;
                    double endDeltaMs =
                        visualEnd - visualNow;
                    if (!_paths[member.VisualIndex].Intersects(visualNow, EndRetainMs, _spawnLeadMs))
                    {
                        ReleaseActiveAt(i);
                        i--;
                        continue;
                    }
                    double visualProgress = RawProgress(member, now);
                    double meshProgress = RawProgress(member, now);
                    double lifetimeProgress = meshProgress;
                    double lifetimeEndDelta = member.EndMs - now;
                    if (ShouldReleaseAfterLine(
                            member, lifetimeProgress, lifetimeEndDelta,
                            now) && !continuousBomb)
                    {
                        ReleaseActiveAt(i);
                        i--;
                        continue;
                    }
                    bool retainWholeStrip =
                        ShouldRetainWholeStrip(
                            member, now);
                    bool forceFullRed =
                        visualProgress >= 1.0 && retainWholeStrip;

                    PublishLineState(
                        member, meshProgress, now);

                    Entry entry = _entries[member.VisualIndex];
                    if (entry == null)
                    {
                        if (_creationsThisFrame >=
                            MaxCreationsPerFrame)
                            continue;
                        _creationsThisFrame++;
                        entry = AcquireEntry(track, member);
                        if (entry == null)
                        {
                            MarkVisualAbandoned(member.Id);
                            continue;
                        }
                        _entries[member.VisualIndex] = entry;
                    }
                    UpdateEntry(
                        track, entry, notePtr,
                        now, visualNow, leadMs, durationMs,
                        meshProgress, retainWholeStrip,
                        forceFullRed);
                }
            }
            catch (Exception e)
            {
                LogError("tick", e);
            }
        }

        internal static void HideReplayOutput()
        {
            while (ActiveMembers.Count != 0)
                ReleaseActiveAt(ActiveMembers.Count - 1);
            _lineActive = false;
        }

        internal static void ResetForChartSwitch()
        {
            DestroyAll();
            AbandonedVisualIds.Clear();
            _lineActive = false;
            ActiveMembers.Clear();
            _entries = Array.Empty<Entry>();
            _paths = Array.Empty<ContinuousVisualPath>();
            _generation = -1;
            ClearWindowIndex();
            _lastNow = double.NaN;
            _visualNowInput = double.NaN;
            _visualNowValue = double.NaN;
        }

        private static void ClearWindowIndex()
        {
            _windowIndex = null;
            _windowPlan = null;
            _windowGeneration = -1;
            _windowSlotVersion = -1;
            _windowUsesFallback = false;
            WindowCandidates.Clear();
            RetainedCandidates.Clear();
            _lastWindowVisit = Array.Empty<int>();
            _memberActive = Array.Empty<bool>();
            _windowVisit = 0;
        }

        private static void RefreshActiveMembers(SkyBlockPlan plan, double now)
        {
            bool newPlan = !ReferenceEquals(_windowPlan, plan) ||
                _windowGeneration != ChartExtState.ChartGeneration;
            bool rebuild = newPlan || _windowIndex == null ||
                (_windowUsesFallback &&
                 _windowSlotVersion != SkyBlockRuntimeSlots.BindingVersion);
            bool rewind = !double.IsNaN(_lastNow) && now + 0.001 < _lastNow;
            if (newPlan || rewind)
            {
                ActiveMembers.Clear();
                if (newPlan)
                {
                    _lastWindowVisit = new int[plan.VisualMembers.Count];
                    _memberActive = new bool[plan.VisualMembers.Count];
                    _windowVisit = 0;
                }
                else
                {
                    Array.Clear(_lastWindowVisit, 0, _lastWindowVisit.Length);
                    Array.Clear(_memberActive, 0, _memberActive.Length);
                }
                for (int i = 0; rewind && i < _entries.Length; i++)
                    if (_entries[i] != null) Hide(_entries[i]);
            }
            if (rebuild) BuildWindowIndex(plan, now);
            if (_windowVisit == int.MaxValue)
            {
                Array.Clear(_lastWindowVisit, 0, _lastWindowVisit.Length);
                _windowVisit = 0;
            }
            int previousVisit = _windowVisit;
            int visit = ++_windowVisit;
            WindowCandidates.Clear();
            for (int clock = 0; clock < _windowIndex.ClockCount; clock++)
            {
                int domain = _windowIndex.ClockAt(clock);
                double visualNow = domain < 0 ? now :
                    IndependentVisualClock.VisualTimeMs(domain, now);
                _windowIndex.Query(clock, visualNow, _spawnLeadMs,
                    EndRetainMs, WindowCandidates);
            }
            for (int i = 0; i < RetainedCandidates.Count; i++)
                WindowCandidates.Add(RetainedCandidates[i]);
            for (int i = 0; i < WindowCandidates.Count; i++)
            {
                int index = WindowCandidates[i];
                SkyBlockMember member = plan.VisualMembers[index];
                if (!member.BombAreaRetained &&
                    (!TryGetVisualTiming(member, now, out double vn,
                        out double vs, out double ve) ||
                     !_paths[index].Intersects(vn, EndRetainMs, _spawnLeadMs) ||
                     !ShouldTrackMember(member, now)))
                    continue;
                int lastVisit = _lastWindowVisit[index];
                _lastWindowVisit[index] = visit;
                // Releasing a judged member inside one continuous window
                // must not recreate it every frame. A genuine exit/re-entry
                // (including a local/group reversal) can activate it again.
                if (_memberActive[index] ||
                    (previousVisit != 0 && lastVisit == previousVisit))
                    continue;
                _memberActive[index] = true;
                ActiveMembers.Add(member);
            }
            _lastNow = now;
        }

        private static void BuildWindowIndex(SkyBlockPlan plan, double now)
        {
            var windows = new List<SkyVisualWindowIndex.Window>(
                plan.VisualMembers.Count);
            RetainedCandidates.Clear();
            _windowUsesFallback = false;
            for (int i = 0; i < plan.VisualMembers.Count; i++)
            {
                SkyBlockMember member = plan.VisualMembers[i];
                if (member.BombAreaRetained)
                {
                    RetainedCandidates.Add(i);
                    continue;
                }
                ContinuousVisualPath path = _paths[i];
                // Include extrema inside a reversal, even when both endpoints coincide.
                double start = path.Minimum, end = path.Maximum;
                if (end <= start) end = start + 1e-6;
                windows.Add(new SkyVisualWindowIndex.Window(i, member.TimingGroup, start, end));
            }
            _windowIndex = new SkyVisualWindowIndex(windows);
            _windowPlan = plan;
            _windowGeneration = ChartExtState.ChartGeneration;
            _windowSlotVersion = SkyBlockRuntimeSlots.BindingVersion;
            if (WindowCandidates.Capacity < plan.VisualMembers.Count)
                WindowCandidates.Capacity = plan.VisualMembers.Count;
        }

        private static double PositionLeadMs(
            double visualStart,
            double visualNow)
        {
            return visualStart - visualNow;
        }

        /// <summary>
        /// Native Track.Update positions ordinary notes from the compiled `_IA`
        /// scroll times and the current global visual time. The mesh trim
        /// progress is a separate raw `_Ee` quantity. Keep this method limited
        /// to the geometry clock; callers source mesh progress from authored
        /// milliseconds. A positive timing group keeps its projected timeline.
        /// </summary>
        internal static bool TryGetVisualTiming(
            SkyBlockMember member,
            double now,
            out double visualNow,
            out double visualStart,
            out double visualEnd)
        {
            visualNow = IndependentVisualClock.VisualTimeMs(member.TimingGroup, now);
            visualStart = IndependentVisualClock.VisualTimeMs(member.TimingGroup, member.StartMs);
            visualEnd = IndependentVisualClock.VisualTimeMs(member.TimingGroup, member.EndMs);
            return IsFinite(visualNow) && IsFinite(visualStart) && IsFinite(visualEnd);
        }

        private static bool TryGetCachedGlobalVisualTiming(
            SkyBlockMember member,
            out double startMs,
            out double endMs)
        {
            startMs = 0.0;
            endMs = 0.0;
            int generation = ChartExtState.CompileGeneration;
            if (generation >= 0 &&
                member.VisualTimingGeneration == generation)
            {
                startMs = member.VisualStartMs;
                endMs = member.VisualEndMs;
                return true;
            }
            if (!TimingGroupRuntime.TryGetCompiledVisualTimes(
                    member.Id,
                    member.StartMs,
                    member.EndMs,
                    out startMs,
                    out endMs))
                return false;
            if (generation >= 0)
            {
                member.VisualStartMs = startMs;
                member.VisualEndMs = endMs;
                member.VisualTimingGeneration = generation;
            }
            return true;
        }

        private static double GlobalVisualNow(double now)
        {
            if (double.IsNaN(now) ||
                double.IsInfinity(now))
                return double.NaN;
            if (!double.IsNaN(_visualNowInput) &&
                now == _visualNowInput)
                return _visualNowValue;
            double value =
                IndependentVisualClock.VisualTimeMs(0, now);
            _visualNowInput = now;
            _visualNowValue = value;
            return value;
        }

        internal static double RawProgress(
            SkyBlockMember member, double now)
        {
            if (member == null)
                return 0.0;
            double duration =
                (double)member.EndMs - member.StartMs;
            if (!(duration > 0.0))
                return 0.0;
            double value =
                (now - member.StartMs) / duration;
            if (value <= 0.0) return 0.0;
            if (value >= 1.0) return 1.0;
            return value;
        }

        private static bool ShouldTrackMember(
            SkyBlockMember member, double now)
        {
            if (member != null && member.BombAreaRetained)
                return true;
            if (!TryGetEffectiveVisualWindow(
                    member, now,
                    out double visualNow,
                    out double visualEnd))
                return now < member.EndMs + EndRetainMs;
            return now < member.EndMs || visualNow < _paths[member.VisualIndex].Maximum + EndRetainMs;
        }

        internal static bool ShouldRetainUnavailableMember(
            SkyBlockMember member, double now)
        {
            if (member == null)
                return false;
            if (member.BombAreaRetained)
                return true;
            if (!TryGetEffectiveVisualWindow(
                    member, now,
                    out double visualNow,
                    out double visualEnd))
                return now < member.EndMs + EndRetainMs;
            return now < member.EndMs || visualNow < _paths[member.VisualIndex].Maximum + EndRetainMs;
        }

        private static bool TryGetEffectiveVisualWindow(
            SkyBlockMember member,
            double now,
            out double visualNow,
            out double visualEnd)
        {
            if (!TryGetVisualTiming(
                    member, now,
                    out visualNow,
                    out _,
                    out visualEnd))
                return false;
            if (member.TimingGroup == 0)
            {
                double authoredEnd =
                    IndependentVisualClock.VisualTimeMs(
                        0, member.EndMs);
                if (IsFinite(authoredEnd) && authoredEnd > visualEnd)
                    visualEnd = authoredEnd;
            }
            return true;
        }

        private static bool ShouldReleaseAfterLine(
            SkyBlockMember member,
            double progress,
            double endDeltaMs,
            double now)
        {
            if (progress < 1.0)
                return false;
            if (SkyBlockJudgeRuntime.IsMemberInNormalState(
                    member, now))
                return true;
            return endDeltaMs <= -EndRetainMs;
        }

        private static bool ShouldRetainWholeStrip(
            SkyBlockMember member, double now)
        {
            return !SkyBlockJudgeRuntime.IsMemberInNormalState(
                member, now);
        }

        private static void PublishLineState(
            SkyBlockMember member,
            double progress,
            double now)
        {
            if (!(progress >= 0.0 && progress < 1.0))
                return;
            if (!SkyBlockJudgeRuntime.IsMemberInNormalState(
                    member, now) &&
                !SkyBlockJudgeRuntime.IsMemberGlowActive(
                    member, now))
                return;
            if (_lineActive && progress <= _lineProgress)
                return;
            SkyBandRange range =
                member.RangeAtProgress(progress);
            if (!IsFinite(range.Lo) || !IsFinite(range.Hi))
                return;
            _lineActive = true;
            _lineMemberId = member.Id;
            _lineLo = range.Lo;
            _lineHi = range.Hi;
            _lineProgress = progress;
        }


        private static void ReleaseActiveAt(int index)
        {
            SkyBlockMember member = ActiveMembers[index];
            if (member.VisualIndex >= 0 && member.VisualIndex < _memberActive.Length)
                _memberActive[member.VisualIndex] = false;
            ReleaseMember(member);
            int last = ActiveMembers.Count - 1;
            ActiveMembers[index] = ActiveMembers[last];
            ActiveMembers.RemoveAt(last);
        }

        private static unsafe void SyncFinalRecordState(
            SkyBlockMember member)
        {
            if (TryReadFinalRecordState(
                    member.Id,
                    out bool final,
                    out byte judgement) &&
                final)
            {
                member.JudgementSettled = true;
                member.LastJudgement = judgement;
                if (judgement != ChartExtState.JudgeNone &&
                    judgement != ChartExtState.JudgeMiss)
                    member.WasJudged = true;
            }
        }

        private static unsafe bool TryReadFinalRecordState(
            long id, out bool final, out byte judgement)
        {
            final = false;
            judgement = ChartExtState.JudgeNone;
            try
            {
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                if (player == null ||
                    player.Pointer == IntPtr.Zero)
                    return false;
                IfceRef0008.IfceRef0024 compiled = player.IfceRef0222;
                if (compiled == null ||
                    compiled.Pointer == IntPtr.Zero)
                    return false;
                var records = compiled.IfceRef0223;
                if (records == null ||
                    records.Pointer == IntPtr.Zero ||
                    !records.ContainsKey(id))
                    return false;
                Il2CppSystem.Memory<IfceRef0012.IfceRef0021> memory =
                    records[id];
                if (memory._object == null ||
                    memory._object.Pointer == IntPtr.Zero)
                    return false;
                int count = memory._length;
                int sliceIndex = memory._index;
                IntPtr arrayObject = memory._object.Pointer;
                int arrayLength = Marshal.ReadInt32(
                    arrayObject +
                    NativeLayoutCatalog.ArrayLengthOffset);
                if (count <= 0 ||
                    sliceIndex < 0 ||
                    sliceIndex + count > arrayLength)
                    return false;
                byte* record = InteropUtil.RecordPointer(
                    arrayObject, sliceIndex, count - 1);
                final = *(record +
                    NativeLayoutCatalog.Record.Final) != 0;
                judgement = *(record +
                    NativeLayoutCatalog.Record.Judgment);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static Entry CreateEntry(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            SkyBlockMember member, bool alphaTarget)
        {
            Entry entry = null;
            try
            {
                entry = new Entry { Member = member };
                Transform parent = track.notesContainer;
                if (alphaTarget && parent != null && parent.Pointer != IntPtr.Zero)
                {
                    entry.AlphaRoot = TryCreateAlphaRoot(parent);
                    if (entry.AlphaRoot != null)
                        parent = entry.AlphaRoot.transform;
                }
                entry.Band = CreateArea(
                    parent, track.safeAreaPrefab,
                    $"IFCE_SkyBlock_{member.Id}",
                    entry.OwnedMaterials);
                bool noShadow = ChartExtState.NoShadow(member.TimingGroup);
                entry.Shadow = noShadow ? null : CreateArea(
                    parent, track.safeAreaShadowPrefab,
                    $"IFCE_SkyBlockShadow_{member.Id}",
                    entry.OwnedMaterials);
                if (entry.Band == null ||
                    (!noShadow && entry.Shadow == null))
                {
                    DestroyEntry(entry);
                    return null;
                }
                entry.BandArea = entry.Band.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                entry.ShadowArea = entry.Shadow?.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                entry.BandRenderers =
                    entry.Band.GetComponentsInChildren<
                        UnityEngine.MeshRenderer>(true);
                entry.ShadowRenderers =
                    entry.Shadow?.GetComponentsInChildren<
                        UnityEngine.MeshRenderer>(true);
                entry.BandMesh = new OwnedSkyContinuousMesh(entry.Band, false);
                entry.ShadowMesh = noShadow ? null : new OwnedSkyContinuousMesh(entry.Shadow, true);
                if (!noShadow && entry.AlphaRoot != null)
                    entry.ShadowAlpha = SkyAreaOpacity.TryBindLayer(
                        entry.ShadowRenderers, entry.OwnedMaterials, shadow: true);
                entry.BandActive = true;
                entry.ShadowActive = !noShadow;
                entry.RenderSuppressed = false;
                var details = track.safeAreaColorDetails;
                if (details == null && entry.BandArea != null)
                    details = entry.BandArea.colorDetails;
                entry.BaseColorDetails = details;
                if (entry.BandArea != null && details != null)
                    entry.BandArea.colorDetails = details;
                if (entry.ShadowArea != null && details != null)
                    entry.ShadowArea.colorDetails = details;
                if (entry.BandArea != null &&
                    entry.BaseColorDetails == null)
                {
                    entry.BaseColorDetails =
                        track.safeAreaColorDetails;
                    entry.BandArea.colorDetails =
                        entry.BaseColorDetails;
                }
                return entry;
            }
            catch (Exception e)
            {
                DestroyEntry(entry);
                LogError("create", e);
                return null;
            }
        }

        private static GameObject TryCreateAlphaRoot(Transform parent)
        {
            GameObject root = null;
            try
            {
                root = new GameObject("IFCE_SkyBlockAlphaOutput");
                root.SetActive(false);
                root.transform.SetParent(parent, false);
                return root;
            }
            catch (Exception error)
            {
                TryDestroy(root);
                LogError("alpha root", error);
                return null;
            }
        }

        private static Entry AcquireEntry(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            SkyBlockMember member)
        {
            // The plan has already excluded the chart-end native block.
            bool alphaTarget = member.Mode == SkyBlockMode.Normal &&
                ChartExtState.HasGroupAlphaTarget(member.TimingGroup);
            Stack<Entry> pool = alphaTarget ? FreeAlphaEntries : FreeEntries;
            Entry entry;
            if (pool.Count > 0)
            {
                entry = pool.Pop();
                entry.BandMesh?.InvalidateMaterial();
                entry.Member = member;
            }
            else
            {
                entry = CreateEntry(track, member, alphaTarget);
            }
            if (entry == null)
                return null;
            // The native spawn list is filtered before Track.Update consumes
            // it. This target-only guard handles an object that was already
            // materialized before the filter ran.
            SpawnOrderFilter.HideNativeTarget(member.Id);
            return entry;
        }

        private static void ReleaseMember(
            SkyBlockMember member)
        {
            if (member == null ||
                member.VisualIndex < 0 ||
                member.VisualIndex >= _entries.Length)
                return;
            Entry entry = _entries[member.VisualIndex];
            if (entry == null) return;
            _entries[member.VisualIndex] = null;
            Hide(entry);
            (entry.AlphaRoot != null ? FreeAlphaEntries : FreeEntries).Push(entry);
        }

        private static GameObject CreateArea(
            Transform parent, GameObject prefab, string name,
            List<Material> ownedMaterials)
        {
            if (prefab == null ||
                prefab.Pointer == IntPtr.Zero)
                return null;
            GameObject go = null;
            try
            {
                go = UnityEngine.Object.Instantiate(prefab);
                go.name = name;
                if (parent != null &&
                    parent.Pointer != IntPtr.Zero)
                    go.transform.SetParent(parent, false);

                var area = go.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                var filter = go.GetComponent<MeshFilter>();
                var renderer = go.GetComponent<MeshRenderer>();
                if (area != null)
                {
                    if (filter != null) area.meshFilter = filter;
                    if (renderer != null)
                        area.meshRenderer = renderer;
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

        private static unsafe void UpdateEntry(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry, IntPtr notePtr,
            double rawNowMs, double visualNowMs,
            double leadMs,
            double durationMs, double progress,
            bool retainWholeStrip,
            bool forceFullRed)
        {
            SkyBlockMember member = entry.Member;
            SetEntryRenderVisible(entry, true);
            IfceRef0008.IfceRef0022 note =
                Unsafe.ReadUnaligned<IfceRef0008.IfceRef0022>(
                    (void*)notePtr);
            IntPtr local =
                (IntPtr)Unsafe.AsPointer(ref note);

            uint flags = (uint)Marshal.ReadInt32(
                local + NativeLayoutCatalog.Note.Flags);
            flags &= ~(HeadFlag | TailFlag);
            if (member.IsFirst &&
                !member.HasAdjacentSameAuthoredPrevious)
                flags |= HeadFlag;
            if (member.IsLast)
                flags |= TailFlag;
            Marshal.WriteInt32(
                local + NativeLayoutCatalog.Note.Flags,
                unchecked((int)flags));

            Vector2 previousRange =
                GetRenderRange(member, true);
            Vector2 nextRange =
                GetRenderRange(member, false);
            ApplyColor(
                track, entry, member.AuthoredGroup, rawNowMs);

            float bandScale = ReadFloat(
                track.Pointer +
                NativeLayoutCatalog.Track.TrackWidth);
            float shadowScale = ReadFloat(
                track.Pointer +
                NativeLayoutCatalog.Track.NoteWidthScale);
            double trackLength =
                BitConverter.Int64BitsToDouble(
                    Marshal.ReadInt64(
                        track.Pointer +
                        NativeLayoutCatalog.Track.BaseSpeed));
            double speed =
                BitConverter.Int64BitsToDouble(
                    Marshal.ReadInt64(
                        track.Pointer +
                        NativeLayoutCatalog.Track.DepthFactor));
            double trackScale =
                trackLength / 3.333333334;
            double visualScale = trackScale * speed;
            double zPerMs = visualScale / 1000.0;
            double durationSeconds =
                Math.Max(0.0, durationMs) / 1000.0;
            float bandZScale = (float)visualScale;
            float shadowZScale = (float)trackScale;
            double visualLength =
                durationSeconds * visualScale;
            double displayLeadMs = leadMs;
            double displayProgress = progress;
            if (member.BombAreaRetained)
            {
                // The authored strip has finished; keep its final geometry
                // exactly on the judgement line while hit records continue
                // to be evaluated by the independent judge.
                displayLeadMs = 0.0;
                displayProgress = 0.0;
            }
            double chartSeconds = visualNowMs / 1000.0;
            double noteStartSeconds =
                chartSeconds + displayLeadMs / 1000.0;
            float redFactor = forceFullRed
                ? 1f
                : SkyBlockJudgeRuntime.TryGetMemberRedFactor(
                        member, rawNowMs, out float currentRed)
                    ? currentRed
                    : 0f;
            if (member.Mode == SkyBlockMode.BombArea)
                redFactor = 0f;
            // Native visual lifetime is decided by the last record, not by
            // whether any earlier record was successful. Keep the full strip
            // while the last record is pending or is Miss.
            double meshProgress = retainWholeStrip
                ? 0.0
                : displayProgress;

            bool bracketsVisible =
                member.IsFirst &&
                !member.HasAdjacentSameAuthoredPrevious &&
                note.IfceRef0369 > BracketLeadMinMs &&
                displayLeadMs <= _spawnLeadMs;
            float groupAlpha = 1f;
            float materialAlpha = 1f;
            if (entry.AlphaRoot != null)
            {
                groupAlpha = ChartExtState.GroupAlphaAt(member.TimingGroup, rawNowMs);
                if (bracketsVisible && entry.LeftBracket == null)
                    CreateBrackets(track, entry);
                if (entry.ShadowAlpha != null &&
                    (!bracketsVisible || (entry.LeftBracketAlpha != null && entry.RightBracketAlpha != null)))
                    materialAlpha = groupAlpha;
            }

            bool angled = GroupPointFlight.TryGetAxis(member.TimingGroup, out Vector3 axis);
            Vector3 shadowAxis = new Vector3(axis.x, 0f, axis.z);
            if (entry.BandArea != null)
            {
                UpdateOwnedMesh(entry.BandMesh, entry.BandArea, entry, rawNowMs,
                    visualNowMs, meshProgress, bandScale, zPerMs, bandZScale, redFactor, flags, previousRange, nextRange,
                    signedSkyEligible: member.Mode == SkyBlockMode.Normal,
                    flightAxis: angled ? axis : null, groupAlpha: materialAlpha,
                    useGroupOpacity: entry.AlphaRoot != null);
                Vector3 zero = ReadVector3(
                    track.Pointer +
                    NativeLayoutCatalog.Track.RestPosition);
                float x = -bandScale * 0.5f +
                          bandScale * note.IfceRef0370.IfceRef0371;
                float z = (float)(zPerMs * displayLeadMs);
                Vector3 position = new Vector3(zero.x + x, zero.y, zero.z + z);
                entry.Band.transform.localPosition = angled
                    ? GroupPointFlight.Apply(position, zero.z, z, axis) : position;
                if (!entry.BandActive)
                {
                    entry.Band.SetActive(true);
                    entry.BandActive = true;
                }
            }

            if (entry.ShadowArea != null)
            {
                UpdateOwnedMesh(entry.ShadowMesh, entry.ShadowArea, entry, rawNowMs,
                    visualNowMs, meshProgress, shadowScale, zPerMs, shadowZScale, redFactor, flags, previousRange, nextRange,
                    flightAxis: angled ? shadowAxis : null);
                Vector3 zero = ReadVector3(
                    track.Pointer +
                    NativeLayoutCatalog.Track.HomePosition);
                float x = -shadowScale * 0.5f +
                          shadowScale * note.IfceRef0370.IfceRef0371;
                float z = (float)(zPerMs * displayLeadMs);
                Vector3 position = new Vector3(zero.x + x, zero.y, zero.z + z);
                entry.Shadow.transform.localPosition = angled
                    ? GroupPointFlight.Apply(position, zero.z, z, shadowAxis) : position;
                if (!entry.ShadowActive)
                {
                    entry.Shadow.SetActive(true);
                    entry.ShadowActive = true;
                }
            }

            if (entry.AlphaRoot != null)
            {
                float layerAlpha = entry.BandMesh.HasOpacityOutput ? materialAlpha : 1f;
                if (!ApplyLayerAlpha(entry, bracketsVisible, layerAlpha) && layerAlpha != 1f)
                {
                    ApplyLayerAlpha(entry, bracketsVisible, 1f);
                    entry.BandMesh.RestoreGroupOpacity();
                }
            }
            UpdateBrackets(track, entry, ref note, bracketsVisible);
            if (entry.AlphaRoot != null)
            {
                // Keep the existing zero-output rule for depth and fallback
                // materials. Fractional color is handled by the owned shaders.
                SetAlphaOutputVisible(entry, groupAlpha != 0f);
            }
        }

        private static bool ApplyLayerAlpha(Entry entry, bool bracketsVisible, float factor)
        {
            bool shadow = entry.Shadow == null || entry.ShadowAlpha?.TryApply(factor) == true;
            float bracketFactor = bracketsVisible ? factor : 1f;
            bool left = entry.LeftBracketAlpha?.TryApply(bracketFactor) == true;
            bool right = entry.RightBracketAlpha?.TryApply(bracketFactor) == true;
            return shadow && (!bracketsVisible || (left && right));
        }

        private static void UpdateOwnedMesh(OwnedSkyContinuousMesh mesh,
            Il2Cppifapp.Game.Scenes.Game.SkySafeArea area, Entry entry, double now, double visualNow,
            double progress, float width, double zPerMs, double materialScale, float red,
            uint flags, Vector2 previous, Vector2 next, bool signedSkyEligible = false,
            Vector3? flightAxis = null, float groupAlpha = 1f, bool useGroupOpacity = false)
        {
            SkyBlockMember member = entry.Member;
            ContinuousVisualPath path = _paths[member.VisualIndex];
            double cut = member.StartMs + (member.EndMs - member.StartMs) * progress;
            double anchor = member.BombAreaRetained ? visualNow : path.Wind[0];
            mesh.Update(path, cut, member.StartCenter, member.StartWidth, member.EndCenter,
                member.EndWidth, member.LeftEase, member.RightEase, width, zPerMs, visualNow,
                anchor, materialScale, red, (flags & HeadFlag) != 0, (flags & TailFlag) != 0,
                previous, next, area.colorDetails, signedSkyEligible, flightAxis, groupAlpha, useGroupOpacity);
        }

        private static Vector2 GetRenderRange(
            SkyBlockMember member, bool previous)
        {
            SkyBandRange range = previous
                ? member.PreviousRange
                : member.NextRange;
            return new Vector2(range.Lo, range.Hi);
        }

        private static void ApplyColor(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry, long authoredGroup, double nowMs)
        {
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails details =
                entry.BaseColorDetails ??
                track.safeAreaColorDetails;
            if (entry.Member != null &&
                entry.Member.Mode == SkyBlockMode.BombArea)
            {
                bool failed = entry.Member.BombAreaFailed;
                uint bombRgba = failed
                    ? SkyColorRuntime.GetDefaultSkyAreaRgba(track)
                    : BombAreaDarkRgba(entry.Member, nowMs);
                Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails
                    source = entry.BaseColorDetails ??
                             track.safeAreaColorDetails;
                if (failed)
                {
                    details = source ?? details;
                }
                else if (source != null &&
                         source.Pointer != IntPtr.Zero)
                {
                    if (entry.BombColorDetails == null)
                        entry.BombColorDetails =
                            SkyColorRuntime.CreateOwnedClone(
                                source.Pointer);
                    if (entry.BombColorDetails != null &&
                        (!SkyColorRuntime.TryGetOwnedRgba(
                             entry.BombColorDetails.Pointer.ToInt64(),
                             out uint appliedRgba) ||
                         appliedRgba != bombRgba))
                    {
                        SkyColorRuntime.ApplyOwnedColors(
                            source.Pointer,
                            entry.BombColorDetails,
                            bombRgba,
                            true);
                    }
                    if (entry.BombColorDetails != null)
                        details = entry.BombColorDetails;
                }
                if (entry.BandArea != null)
                    entry.BandArea.colorDetails = details;
                if (entry.ShadowArea != null)
                    entry.ShadowArea.colorDetails = details;
                return;
            }
            if (ChartExtState.SkyColorEvents.Count == 0)
            {
                if (entry.BandArea != null)
                    entry.BandArea.colorDetails = details;
                if (entry.ShadowArea != null)
                    entry.ShadowArea.colorDetails = details;
                return;
            }
            if (SkyColorRuntime.TryGetActiveColor(
                    authoredGroup,
                    nowMs,
                    out var style) &&
                track.safeAreaColorDetails != null)
            {
                var tinted = SkyColorRuntime.GetClone(
                    track.safeAreaColorDetails.Pointer,
                    style);
                if (tinted != null) details = tinted;
            }
            if (entry.BandArea != null)
                entry.BandArea.colorDetails = details;
            if (entry.ShadowArea != null)
                entry.ShadowArea.colorDetails = details;
        }

        private static uint BombAreaDarkRgba(
            SkyBlockMember member, double nowMs)
        {
            if (member == null || !member.BombAreaRetained)
                return 0x6A1010FFu;
            double u = member.BombAreaDarkProgress;
            double eased = u * u * (3.0 - 2.0 * u);
            uint r = (uint)Math.Round(0x6A * (1.0 - eased));
            uint g = (uint)Math.Round(0x10 * (1.0 - eased));
            uint b = (uint)Math.Round(0x10 * (1.0 - eased));
            return (r << 24) | (g << 16) | (b << 8) | 0xFFu;
        }

        private static void UpdateBrackets(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry, ref IfceRef0008.IfceRef0022 note,
            bool visible)
        {
            if (!visible)
            {
                SetBracketsActive(entry, false);
                return;
            }
            if (entry.LeftBracket == null && entry.AlphaRoot == null)
                CreateBrackets(track, entry);
            if (entry.LeftBracket == null ||
                entry.RightBracket == null ||
                entry.Band == null)
                return;

            float bandScale = ReadFloat(
                track.Pointer +
                NativeLayoutCatalog.Track.TrackWidth);
            Vector3 bandPosition =
                entry.Band.transform.localPosition;
            Quaternion rotation = ReadQuaternion(
                track.Pointer +
                NativeLayoutCatalog.Track.RestRotation);
            float halfWidth =
                bandScale *
                Math.Abs(note.IfceRef0372.IfceRef0371) * 0.5f;
            entry.LeftBracket.transform.localPosition =
                new Vector3(
                    bandPosition.x - halfWidth,
                    bandPosition.y,
                    bandPosition.z);
            entry.RightBracket.transform.localPosition =
                new Vector3(
                    bandPosition.x + halfWidth,
                    bandPosition.y,
                    bandPosition.z);
            entry.LeftBracket.transform.localRotation =
                rotation;
            entry.RightBracket.transform.localRotation =
                rotation * Quaternion.Euler(0f, 180f, 0f);
            SetBracketsActive(entry, true);
        }

        private static void CreateBrackets(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            Entry entry)
        {
            try
            {
                if (track.safeAreaEntryBracketPrefab == null ||
                    track.safeAreaEntryBracketPrefab.Pointer ==
                    IntPtr.Zero)
                    return;
                entry.LeftBracket =
                    UnityEngine.Object.Instantiate(
                        track.safeAreaEntryBracketPrefab);
                entry.RightBracket =
                    UnityEngine.Object.Instantiate(
                        track.safeAreaEntryBracketPrefab);
                entry.LeftBracket.name =
                    $"IFCE_SkyBlockBracketL_{entry.Member.Id}";
                entry.RightBracket.name =
                    $"IFCE_SkyBlockBracketR_{entry.Member.Id}";
                Transform parent = entry.AlphaRoot != null
                    ? entry.AlphaRoot.transform : track.notesContainer;
                if (parent != null &&
                    parent.Pointer != IntPtr.Zero)
                {
                    entry.LeftBracket.transform.SetParent(
                        parent, false);
                    entry.RightBracket.transform.SetParent(
                        parent, false);
                }
                List<Material> bracketMaterials =
                    CloneMaterials(entry.LeftBracket);
                bracketMaterials.AddRange(
                    CloneMaterials(entry.RightBracket));
                entry.OwnedMaterials.AddRange(
                    bracketMaterials);
                if (entry.AlphaRoot != null)
                {
                    entry.LeftBracketAlpha = SkyAreaOpacity.TryBindLayer(
                        entry.LeftBracket.GetComponentsInChildren<MeshRenderer>(true),
                        bracketMaterials, shadow: false);
                    entry.RightBracketAlpha = SkyAreaOpacity.TryBindLayer(
                        entry.RightBracket.GetComponentsInChildren<MeshRenderer>(true),
                        bracketMaterials, shadow: false);
                }
                entry.LeftBracket.SetActive(false);
                entry.RightBracket.SetActive(false);
                entry.BracketsActive = false;
            }
            catch (Exception e)
            {
                TryDestroy(entry.LeftBracket);
                TryDestroy(entry.RightBracket);
                entry.LeftBracket = null;
                entry.RightBracket = null;
                entry.LeftBracketAlpha = null;
                entry.RightBracketAlpha = null;
                LogError("brackets", e);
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
            if (entry.BracketsActive == active) return;
            entry.BracketsActive = active;
            try
            {
                if (entry.LeftBracket != null)
                    entry.LeftBracket.SetActive(active);
                if (entry.RightBracket != null)
                    entry.RightBracket.SetActive(active);
            }
            catch { }
        }

        private static void Hide(Entry entry)
        {
            if (entry == null) return;
            SetAlphaOutputVisible(entry, false);
            SetEntryRenderVisible(entry, true);
            try
            {
                if (entry.Band != null)
                    entry.Band.SetActive(false);
                if (entry.Shadow != null)
                    entry.Shadow.SetActive(false);
            }
            catch { }
            entry.BandActive = false;
            entry.ShadowActive = false;
            SetBracketsActive(entry, false);
        }

        private static void SetAlphaOutputVisible(Entry entry, bool visible)
        {
            GameObject root = entry.AlphaRoot;
            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);
        }

        /// <summary>
        /// Hidegroup only suppresses the managed meshes. The entry stays
        /// active and owned so native visuals/judgement remain stripped and
        /// the managed judge keeps consuming records while hidden.
        /// </summary>
        private static void SetEntryRenderVisible(
            Entry entry, bool visible)
        {
            if (entry == null) return;
            try
            {
                if (visible)
                {
                    if (!entry.RenderSuppressed) return;
                    SetRenderersEnabled(
                        entry.BandRenderers, true);
                    SetRenderersEnabled(
                        entry.ShadowRenderers, true);
                    entry.RenderSuppressed = false;
                    return;
                }
                SetRenderersEnabled(
                    entry.BandRenderers, false);
                SetRenderersEnabled(
                    entry.ShadowRenderers, false);
                entry.RenderSuppressed = true;
                SetBracketsActive(entry, false);
            }
            catch { }
        }

        private static void SetRenderersEnabled(
            UnityEngine.MeshRenderer[] renderers,
            bool enabled)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                UnityEngine.MeshRenderer renderer =
                    renderers[i];
                if (renderer != null &&
                    renderer.Pointer != IntPtr.Zero)
                    renderer.enabled = enabled;
            }
        }

        private static void DestroyAll()
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                DestroyEntry(_entries[i]);
                _entries[i] = null;
            }
            while (FreeEntries.Count > 0)
                DestroyEntry(FreeEntries.Pop());
            while (FreeAlphaEntries.Count > 0)
                DestroyEntry(FreeAlphaEntries.Pop());
        }

        private static void DestroyEntry(Entry entry)
        {
            if (entry == null) return;
            entry.BandMesh?.Dispose();
            entry.ShadowMesh?.Dispose();
            entry.BandMesh = entry.ShadowMesh = null;
            DestroyMaterials(entry.OwnedMaterials);
            entry.OwnedMaterials.Clear();
            try
            {
                if (entry.BombColorDetails != null &&
                    entry.BombColorDetails.Pointer != IntPtr.Zero)
                {
                    SkyColorRuntime.ForgetOwned(
                        entry.BombColorDetails.Pointer);
                    UnityEngine.Object.Destroy(
                        entry.BombColorDetails);
                }
            }
            catch { }
            entry.BombColorDetails = null;
            TryDestroy(entry.Band);
            TryDestroy(entry.Shadow);
            TryDestroy(entry.LeftBracket);
            TryDestroy(entry.RightBracket);
            TryDestroy(entry.AlphaRoot);
        }

        private static void TryDestroy(GameObject go)
        {
            try
            {
                if (go != null &&
                    go.Pointer != IntPtr.Zero)
                    UnityEngine.Object.Destroy(go);
            }
            catch { }
        }

        private static void DestroyMaterials(
            IReadOnlyList<Material> materials)
        {
            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                try
                {
                    if (material != null &&
                        material.Pointer != IntPtr.Zero)
                        UnityEngine.Object.Destroy(material);
                }
                catch
                {
                }
            }
        }

        private static Vector3 ReadVector3(IntPtr address)
        {
            return new Vector3(
                ReadFloat(address),
                ReadFloat(address + 4),
                ReadFloat(address + 8));
        }

        private static Quaternion ReadQuaternion(
            IntPtr address)
        {
            return new Quaternion(
                ReadFloat(address),
                ReadFloat(address + 4),
                ReadFloat(address + 8),
                ReadFloat(address + 12));
        }

        private static float ReadFloat(IntPtr address)
            => BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(address));

        private static SkyBlockPlan CurrentPlan()
        {
            ChartRuntimeFrame frame =
                ChartRuntimeContext.Current;
            return ChartRuntimeContext.IsActive
                ? frame?.SkyBlocks
                : null;
        }


        private static bool IsFinite(double value)
            => !double.IsNaN(value) &&
               !double.IsInfinity(value);

        private static void LogError(
            string where, Exception error)
        {
            if (_errors++ >= 20) return;
            try
            {
                ChartExtMod.Log.Error(
                    $"[ChartExt] skyblock visual {where} failed: " +
                    error);
            }
            catch { }
        }
    }
}
