// Independent copy for startup compilation; never installs active state.
using System;
using System.Collections.Generic;
using System.IO;
namespace InFalsusChartExt
{
    internal sealed class OwnedSkyBlockBuilder
    {
        private readonly CustomCompileState _state;
        internal OwnedSkyBlockBuilder(CustomCompileState state) { _state = state; }
        private const double JoinTimeToleranceMs = 2.0;
        private const float JoinSpaceTolerance = 1e-9f;

        internal readonly Dictionary<long, SkyBlockMember> MemberById =
            new Dictionary<long, SkyBlockMember>();
        internal readonly List<SkyBlockMember> Members =
            new List<SkyBlockMember>();
        internal readonly List<SkyBlockMember> VisualMembers =
            new List<SkyBlockMember>();
        internal readonly List<SkyBlockMember> JudgeMembers =
            new List<SkyBlockMember>();
        internal readonly HashSet<long> VisualMemberIds =
            new HashSet<long>();
        internal readonly HashSet<long> JudgeMemberIds =
            new HashSet<long>();
        internal readonly List<SkyBlock> Blocks =
            new List<SkyBlock>();
        internal readonly List<SkyJudgmentLayer> SharedLayers =
            new List<SkyJudgmentLayer>();
        internal readonly List<SkyJudgmentLayer> JudgeLayers =
            new List<SkyJudgmentLayer>();
        internal int Generation;
        private uint _chartLastEnd;

        internal bool IsVisualMember(long id)
            => VisualMemberIds.Contains(id);

        internal bool IsJudgeMember(long id)
            => JudgeMemberIds.Contains(id);

        /// <summary>
        /// Removes only the visual ownership of selected members. Their
        /// native judge membership and record data stay untouched.
        /// </summary>
        internal void ExcludeVisualMembers(
            IReadOnlyCollection<long> ids)
        {
            if (ids == null || ids.Count == 0) return;
            var excluded = new HashSet<long>(ids);
            VisualMembers.RemoveAll(
                member => excluded.Contains(member.Id));
            foreach (long id in excluded)
                VisualMemberIds.Remove(id);
        }

        /// <summary>
        /// Writes the monotonic runtime-group alias into the in-memory payload
        /// handed to the game. Authored groups stay in each SkyBlockMember for
        /// setcolor and diagnostics; neither the source chart nor converter is
        /// changed.
        /// </summary>
        internal int ApplyRuntimeGroups(
            IReadOnlyList<Icp1Codec.Note> notes)
        {
            if (notes == null || notes.Count == 0)
                return 0;
            var ordered = new List<Icp1Codec.Note>(notes.Count);
            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                Icp1Codec.Note note = notes[i];
                if (note != null && note.Type == 5)
                    ordered.Add(note);
            }
            ordered.Sort((a, b) =>
            {
                int c = a.StartMs.CompareTo(b.StartMs);
                if (c != 0) return c;
                c = a.EndMs.CompareTo(b.EndMs);
                return c != 0 ? c : a.Index.CompareTo(b.Index);
            });

            int nextRuntimeGroup = 0;
            int changed = 0;
            bool hasPrevious = false;
            (int TimingGroup, long Authored) previousKey = default;
            int previousRuntimeGroup = 0;
            uint previousEndMs = 0;
            for (int i = 0; i < ordered.Count; i++)
            {
                CustomCompileBudget.Check();
                Icp1Codec.Note note = ordered[i];
                int timingGroup =
                    _state.TimingGroupOf(note.Index);
                long authored =
                    (long)((ulong)note.Group & 0xFFFFFFFFUL);
                var key = (timingGroup, authored);
                bool sameRun =
                    hasPrevious &&
                    key == previousKey &&
                    note.StartMs <= previousEndMs + 2u;
                int runtimeGroup;
                if (!sameRun)
                {
                    runtimeGroup = nextRuntimeGroup++;
                }
                else
                {
                    runtimeGroup = previousRuntimeGroup;
                }
                hasPrevious = true;
                previousKey = key;
                previousRuntimeGroup = runtimeGroup;
                previousEndMs = sameRun
                    ? Math.Max(previousEndMs, note.EndMs)
                    : note.EndMs;

                long alias = (uint)runtimeGroup;
                long updated =
                    (note.Group & ~0xFFFFFFFFL) | alias;
                if (note.Group == updated)
                    continue;
                note.Group = updated;
                changed++;
            }
            return changed;
        }

        internal void Clear()
        {
            MemberById.Clear();
            Members.Clear();
            VisualMembers.Clear();
            JudgeMembers.Clear();
            VisualMemberIds.Clear();
            JudgeMemberIds.Clear();
            Blocks.Clear();
            SharedLayers.Clear();
            JudgeLayers.Clear();
            Generation = 0;
        }

        internal OwnedSkyBlockBuilder TryBuild(
            IReadOnlyList<Icp1Codec.Note> notes,
            int generation, uint? sourceLastEnd = null)
        {
            if (notes == null || notes.Count == 0) return null;
            var plan = new OwnedSkyBlockBuilder(_state) { Generation = generation };
            try
            {
                plan.Build(notes, sourceLastEnd);
                return plan;
            }
            catch (Exception e)
            {
                try
                {
                    _state.Diagnostics.Add(
                        "[ChartExt] sky block plan failed: " + e);
                }
                catch { }
                plan.Clear();
                throw new InvalidDataException("sky block construction failed", e);
            }
        }

        private void Build(IReadOnlyList<Icp1Codec.Note> notes, uint? sourceLastEnd)
        {
            _chartLastEnd = sourceLastEnd.GetValueOrDefault();
            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                Icp1Codec.Note note = notes[i];
                if (note != null && note.EndMs > _chartLastEnd)
                    _chartLastEnd = note.EndMs;
            }

            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                Icp1Codec.Note note = notes[i];
                if (note == null || note.Type != 5) continue;
                if (!TryReadGeometry(
                        note,
                        out double startCenter,
                        out double startWidth,
                        out double endCenter,
                        out double endWidth))
                    continue;

                float startLo =
                    (float)(startCenter - startWidth * 0.5);
                float startHi =
                    (float)(startCenter + startWidth * 0.5);
                float endLo =
                    (float)(endCenter - endWidth * 0.5);
                float endHi =
                    (float)(endCenter + endWidth * 0.5);
                var member = new SkyBlockMember
                {
                    Id = note.Index,
                    AuthoredGroup = (long)(
                        (ulong)note.Group & 0xFFFFFFFFUL),
                    TimingGroup =
                        _state.TimingGroupOf(note.Index),
                    Mode = ModeOf(note),
                    StartMs = note.StartMs,
                    EndMs = note.EndMs,
                    StartCenter = startCenter,
                    StartWidth = startWidth,
                    EndCenter = endCenter,
                    EndWidth = endWidth,
                    LeftEase = DecodeEase(
                        note.Flags & 0x1Cu, 0x04, 0x08, 0x10),
                    RightEase = DecodeEase(
                        note.Flags & 0xE0u, 0x20, 0x40, 0x80),
                };
                Members.Add(member);
                MemberById[member.Id] = member;
            }

            if (Members.Count == 0) return;
            Members.Sort((a, b) =>
            {
                int c = a.StartMs.CompareTo(b.StartMs);
                if (c != 0) return c;
                c = a.EndMs.CompareTo(b.EndMs);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            var lastByAuthoredGroup =
                new Dictionary<(SkyBlockMode, long),
                    SkyBlockMember>();
            for (int i = 0; i < Members.Count; i++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember current = Members[i];
                var key = (
                    current.Mode,
                    current.AuthoredGroup);
                if (lastByAuthoredGroup.TryGetValue(
                        key, out SkyBlockMember previous) &&
                    previous.StartMs < current.StartMs)
                {
                    current.HasAdjacentSameAuthoredPrevious =
                        Math.Abs(
                            (long)current.StartMs -
                            previous.EndMs) <=
                        JoinTimeToleranceMs;
                    if (current.HasAdjacentSameAuthoredPrevious)
                        current.AdjacentSameAuthoredPrevious =
                            previous;
                }
                lastByAuthoredGroup[key] = current;
            }

            var parent = new int[Members.Count];
            for (int i = 0; i < parent.Length; i++)
                parent[i] = i;
            var edges = new List<(int Earlier, int Later)>();
            var tails = new Dictionary<long, List<int>>();

            for (int i = 0; i < Members.Count; i++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember current = Members[i];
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
                    CustomCompileBudget.Check();
                    if (!tails.TryGetValue(
                            bucket, out List<int> candidates))
                        continue;
                    for (int ci = 0; ci < candidates.Count; ci++)
                    {
                        CustomCompileBudget.Check();
                        int previousIndex = candidates[ci];
                        SkyBlockMember previous =
                            Members[previousIndex];
                        if (!CanConnect(previous, current))
                            continue;
                        int a = Find(parent, previousIndex);
                        int b = Find(parent, i);
                        if (a != b) parent[b] = a;
                        edges.Add((previousIndex, i));
                    }
                }

                long endBucket = (long)Math.Floor(
                    current.EndMs / JoinTimeToleranceMs);
                if (!tails.TryGetValue(
                        endBucket, out List<int> endList))
                    tails[endBucket] = endList = new List<int>(4);
                endList.Add(i);
            }

            var byRoot = new Dictionary<int, SkyBlock>();
            for (int i = 0; i < Members.Count; i++)
            {
                CustomCompileBudget.Check();
                int root = Find(parent, i);
                if (!byRoot.TryGetValue(root, out SkyBlock block))
                {
                    block = new SkyBlock
                    {
                        Mode = Members[i].Mode,
                        StartMs = Members[i].StartMs,
                        EndMs = Members[i].EndMs,
                    };
                    byRoot[root] = block;
                    Blocks.Add(block);
                }
                block.Members.Add(Members[i]);
                Members[i].Block = block;
                if (Members[i].StartMs < block.StartMs)
                    block.StartMs = Members[i].StartMs;
                if (Members[i].EndMs > block.EndMs)
                    block.EndMs = Members[i].EndMs;
            }

            Blocks.Sort((a, b) =>
            {
                int c = a.StartMs.CompareTo(b.StartMs);
                if (c != 0) return c;
                long aid = a.Members.Count > 0
                    ? a.Members[0].Id
                    : long.MaxValue;
                long bid = b.Members.Count > 0
                    ? b.Members[0].Id
                    : long.MaxValue;
                return aid.CompareTo(bid);
            });

            for (int i = 0; i < edges.Count; i++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember earlier =
                    Members[edges[i].Earlier];
                SkyBlockMember later =
                    Members[edges[i].Later];
                if (earlier.Block != later.Block) continue;

                float lo = Math.Max(
                    (float)(earlier.EndCenter -
                            earlier.EndWidth * 0.5),
                    (float)(later.StartCenter -
                            later.StartWidth * 0.5));
                float hi = Math.Min(
                    (float)(earlier.EndCenter +
                            earlier.EndWidth * 0.5),
                    (float)(later.StartCenter +
                            later.StartWidth * 0.5));
                if (lo > hi + JoinSpaceTolerance)
                    continue;
                if (lo > hi)
                {
                    float contact = (lo + hi) * 0.5f;
                    lo = contact;
                    hi = contact;
                }

                earlier.IsLast = false;
                later.IsFirst = false;
                AddOrMergeRange(
                    earlier.NextInternalRanges,
                    new SkyBandRange(lo, hi));
                AddOrMergeRange(
                    later.PreviousInternalRanges,
                    new SkyBandRange(lo, hi));
                earlier.HasNextEdge = true;
                later.HasPreviousEdge = true;
            }

            for (int bi = 0; bi < Blocks.Count; bi++)
            {
                CustomCompileBudget.Check();
                SkyBlock block = Blocks[bi];
                block.RuntimeGroup = bi;
                block.Members.Sort((a, b) =>
                    a.Id.CompareTo(b.Id));
                for (int mi = 0; mi < block.Members.Count; mi++)
                {
                    CustomCompileBudget.Check();
                    SkyBlockMember member = block.Members[mi];
                    member.RuntimeGroup = block.RuntimeGroup;
                    member.PreviousRange =
                        MergeRenderRanges(
                            member.PreviousInternalRanges,
                            member.HasPreviousEdge);
                    member.NextRange =
                        MergeRenderRanges(
                            member.NextInternalRanges,
                            member.HasNextEdge);
                }
                BuildGroupStates(block);
                if (block.Mode == SkyBlockMode.Normal ||
                    block.Mode == SkyBlockMode.BombArea)
                    BuildTimeline(block);
            }

            BuildOverlapPeers();
            MarkIndependentJudgeBlocks();
            BuildVisualAndJudgeLists();
        }

        private void BuildGroupStates(SkyBlock block)
        {
            block.GroupStates.Clear();
            if (block.Members.Count == 0)
                return;

            // Coverage, warning, penalty, red and glow ownership belong to the
            // connected runtime group. Authored groups remain on each member
            // for source color and record identity only.
            var state = new SkyGroupState
            {
                Block = block,
            };
            for (int i = 0; i < block.Members.Count; i++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember member = block.Members[i];
                member.GroupState = state;
                state.Members.Add(member);
            }
            block.GroupStates.Add(state);
            ValidateGroupStateOwnership(block);
        }

        private void ValidateGroupStateOwnership(
            SkyBlock block)
        {
            if (block.GroupStates.Count != 1)
                throw new InvalidOperationException(
                    "SkyBlock runtime-group state count is invalid.");
            SkyGroupState state = block.GroupStates[0];
            if (state == null || state.Block != block)
                throw new InvalidOperationException(
                    "SkyBlock runtime-group state owner is invalid.");
            for (int i = 0; i < block.Members.Count; i++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember member = block.Members[i];
                if (member.GroupState != state)
                    throw new InvalidOperationException(
                        $"SkyBlock member {member.Id} has invalid runtime-group state.");
            }
            if (state.Members.Count != block.Members.Count)
                throw new InvalidOperationException(
                    "SkyBlock runtime-group member list is inconsistent.");
        }

        private void BuildOverlapPeers()
        {
            if (Blocks.Count < 2) return;

            var ordered = new int[Blocks.Count];
            for (int i = 0; i < ordered.Length; i++)
                ordered[i] = i;
            Array.Sort(ordered, (a, b) =>
            {
                SkyBlock blockA = Blocks[a];
                SkyBlock blockB = Blocks[b];
                int c = blockA.StartMs.CompareTo(blockB.StartMs);
                if (c != 0) return c;
                c = blockA.EndMs.CompareTo(blockB.EndMs);
                return c != 0
                    ? c
                    : blockA.RuntimeGroup.CompareTo(
                        blockB.RuntimeGroup);
            });

            var active = new SortedSet<int>();
            var endings = new PriorityQueue<int, uint>();
            for (int oi = 0; oi < ordered.Length; oi++)
            {
                CustomCompileBudget.Check();
                int currentIndex = ordered[oi];
                SkyBlock current = Blocks[currentIndex];
                while (endings.TryPeek(
                           out int endedIndex,
                           out uint endedAt) &&
                       endedAt <= current.StartMs)
                {
                    CustomCompileBudget.Check();
                    endings.Dequeue();
                    active.Remove(endedIndex);
                }

                if (current.Mode == SkyBlockMode.Normal)
                {
                    foreach (int peerIndex in active)
                    {
                        CustomCompileBudget.Check();
                        SkyBlock peer = Blocks[peerIndex];
                        if (peer.Mode != SkyBlockMode.Normal)
                            continue;
                        current.OverlapPeers.Add(peer);
                        peer.OverlapPeers.Add(current);
                    }
                }

                active.Add(currentIndex);
                endings.Enqueue(currentIndex, current.EndMs);
            }
        }

        private void MarkIndependentJudgeBlocks()
        {
            if (!_state.Policy.EnableSharedBranchJudgement)
                return;
            for (int bi = 0; bi < Blocks.Count; bi++)
            {
                CustomCompileBudget.Check();
                SkyBlock block = Blocks[bi];
                if (block.Mode != SkyBlockMode.Normal) continue;
                if (block.SharedLayers.Count > 0)
                    block.RequiresIndependentJudge = true;
                for (int mi = 0; mi < block.Members.Count; mi++)
                {
                    CustomCompileBudget.Check();
                    SkyBlockMember member = block.Members[mi];
                    SkyBlockMember previous =
                        member.AdjacentSameAuthoredPrevious;
                    if (previous == null ||
                        previous.Block == null ||
                        previous.Block == block)
                        continue;
                    block.RequiresIndependentJudge = true;
                    previous.Block.RequiresIndependentJudge = true;
                }
            }

            for (int a = 0; a < Blocks.Count; a++)
            {
                CustomCompileBudget.Check();
                SkyBlock blockA = Blocks[a];
                if (blockA.Mode != SkyBlockMode.Normal) continue;
                for (int pi = 0; pi < blockA.OverlapPeers.Count; pi++)
                {
                    CustomCompileBudget.Check();
                    SkyBlock blockB = blockA.OverlapPeers[pi];
                    if (blockB.Mode != SkyBlockMode.Normal ||
                        blockA.RuntimeGroup >=
                        blockB.RuntimeGroup)
                        continue;
                    if (!BlocksOverlapAtTime(blockA, blockB))
                        continue;
                    blockA.RequiresIndependentJudge = true;
                    blockB.RequiresIndependentJudge = true;
                }
            }
        }

        private void BuildVisualAndJudgeLists()
        {
            // The native judge ends the chart after its last judge-list note.
            // If the final normal block is moved to the independent judge,
            // its trailing part is filtered out of the native list and the
            // game can end before that block finishes. Leave the whole tail
            // block native: the spawn list feeds the judge list, so keeping
            // a managed visual would still remove it from the native judge.
            for (int bi = 0; bi < Blocks.Count; bi++)
            {
                CustomCompileBudget.Check();
                SkyBlock block = Blocks[bi];
                bool bombArea =
                    block.Mode == SkyBlockMode.BombArea;
                if (block.Mode != SkyBlockMode.Normal &&
                    !bombArea)
                    continue;
                block.RequiresIndependentJudge = true;
                bool visual = block.RequiresIndependentJudge;
                long authoredGroup = block.Members.Count > 0
                    ? block.Members[0].AuthoredGroup
                    : 0;
                for (int mi = 0; mi < block.Members.Count; mi++)
                {
                    CustomCompileBudget.Check();
                    SkyBlockMember member = block.Members[mi];
                    if (member.AuthoredGroup != authoredGroup)
                        visual = true;
                    if (member.HasAdjacentSameAuthoredPrevious &&
                        member.AdjacentSameAuthoredPrevious.Block !=
                        block)
                        visual = true;
                    if (!visual &&
                        HasSpeedChange(
                            member.TimingGroup,
                            member.StartMs,
                            member.EndMs))
                        visual = true;
                }
                if (!visual) continue;

                if (!bombArea &&
                    _chartLastEnd > 0 &&
                    block.EndMs >= _chartLastEnd)
                {
                    // Fully native tail: native visual + native judgement,
                    // so the chart end waits for the final skyarea.
                    _state.Diagnostics.Add(
                        "[ChartExt] sky block tail kept native: " +
                        $"first={block.Members[0].Id} " +
                        $"end={block.EndMs}ms");
                    continue;
                }

                block.RequiresIndependentJudge = true;

                // BombArea keeps the native SkyArea visual object. Only its
                // colour details and judgement ownership move to the Mod, so
                // there is no cloned strip left behind after the native
                // SkyArea has moved or expired.
                if (!bombArea)
                {
                    for (int mi = 0; mi < block.Members.Count; mi++)
                    {
                        CustomCompileBudget.Check();
                        SkyBlockMember member = block.Members[mi];
                        member.VisualIndex = VisualMembers.Count;
                        VisualMembers.Add(member);
                        VisualMemberIds.Add(member.Id);
                    }
                }

                for (int mi = 0; mi < block.Members.Count; mi++)
                {
                    CustomCompileBudget.Check();
                    SkyBlockMember member = block.Members[mi];
                    JudgeMembers.Add(member);
                    JudgeMemberIds.Add(member.Id);
                }
                for (int li = 0; li < block.TimelineLayers.Count; li++)
                    JudgeLayers.Add(block.TimelineLayers[li]);
            }

            JudgeMembers.Sort((a, b) =>
                a.Id.CompareTo(b.Id));
            VisualMembers.Sort((a, b) =>
            {
                int c = a.StartMs.CompareTo(b.StartMs);
                if (c != 0) return c;
                c = a.EndMs.CompareTo(b.EndMs);
                return c != 0 ? c : a.Id.CompareTo(b.Id);
            });
            for (int i = 0; i < VisualMembers.Count; i++)
                VisualMembers[i].VisualIndex = i;
            JudgeLayers.Sort((a, b) =>
            {
                int c = a.StartMs.CompareTo(b.StartMs);
                if (c != 0) return c;
                c = a.Block.RuntimeGroup.CompareTo(
                    b.Block.RuntimeGroup);
                return c != 0 ? c : a.EndMs.CompareTo(b.EndMs);
            });
        }

        private bool BlocksOverlapAtTime(
            SkyBlock a, SkyBlock b)
        {
            for (int ai = 0; ai < a.Members.Count; ai++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember am = a.Members[ai];
                for (int bi = 0; bi < b.Members.Count; bi++)
                {
                    CustomCompileBudget.Check();
                    SkyBlockMember bm = b.Members[bi];
                    uint lo = Math.Max(am.StartMs, bm.StartMs);
                    uint hi = Math.Min(am.EndMs, bm.EndMs);
                    if (lo >= hi) continue;
                    if (MembersOverlapAcross(
                            am, bm, lo, hi))
                        return true;
                }
            }
            return false;
        }

        private bool MembersOverlapAcross(
            SkyBlockMember a,
            SkyBlockMember b,
            double lo,
            double hi)
        {
            if (RangesOverlapAt(a, b, lo) ||
                RangesOverlapAt(a, b, hi))
                return true;
            return MembersOverlapInterval(a, b, lo, hi, 0);
        }

        private bool MembersOverlapInterval(
            SkyBlockMember a,
            SkyBlockMember b,
            double lo,
            double hi,
            int depth)
        {
            double mid = (lo + hi) * 0.5;
            SkyBandRange ar = a.RangeAt(mid);
            SkyBandRange br = b.RangeAt(mid);
            if (ar.Overlaps(br, JoinSpaceTolerance))
                return true;

            double half = (hi - lo) * 0.5;
            double aLeft = BoundaryRate(a, true);
            double aRight = BoundaryRate(a, false);
            double bLeft = BoundaryRate(b, true);
            double bRight = BoundaryRate(b, false);
            double firstLower =
                (ar.Lo - br.Hi) -
                (aLeft + bRight) * half;
            double secondLower =
                (br.Lo - ar.Hi) -
                (bLeft + aRight) * half;
            if (firstLower > JoinSpaceTolerance ||
                secondLower > JoinSpaceTolerance)
                return false;

            if (hi - lo <= 0.01 || depth >= 40)
            {
                return ar.Overlaps(
                           br, JoinSpaceTolerance) ||
                       RangesOverlapAt(a, b, lo) ||
                       RangesOverlapAt(a, b, hi);
            }
            return MembersOverlapInterval(
                       a, b, lo, mid, depth + 1) ||
                   MembersOverlapInterval(
                       a, b, mid, hi, depth + 1);
        }

        private bool RangesOverlapAt(
            SkyBlockMember a,
            SkyBlockMember b,
            double timeMs)
        {
            return a.RangeAt(timeMs).Overlaps(
                b.RangeAt(timeMs), JoinSpaceTolerance);
        }

        private double BoundaryRate(
            SkyBlockMember member,
            bool left)
        {
            if (member.EndMs <= member.StartMs)
                return 0.0;
            double start = left
                ? member.StartCenter - member.StartWidth * 0.5
                : member.StartCenter + member.StartWidth * 0.5;
            double end = left
                ? member.EndCenter - member.EndWidth * 0.5
                : member.EndCenter + member.EndWidth * 0.5;
            int ease = left
                ? member.LeftEase
                : member.RightEase;
            double easeDerivative = 1.0;
            if (ease == 1 || ease == 2)
                easeDerivative = Math.PI * 0.5;
            return Math.Abs(end - start) /
                   (member.EndMs - member.StartMs) *
                   easeDerivative;
        }

        private void BuildTimeline(SkyBlock block)
        {
            var events =
                new List<(uint Time, int Start, SkyBlockMember Member)>(
                    block.Members.Count * 2);
            for (int i = 0; i < block.Members.Count; i++)
            {
                CustomCompileBudget.Check();
                SkyBlockMember member = block.Members[i];
                if (member.EndMs <= member.StartMs) continue;
                events.Add((member.StartMs, 1, member));
                events.Add((member.EndMs, 0, member));
            }
            events.Sort((a, b) =>
            {
                int c = a.Time.CompareTo(b.Time);
                if (c != 0) return c;
                c = a.Start.CompareTo(b.Start);
                return c != 0 ? c : a.Member.Id.CompareTo(b.Member.Id);
            });

            var active = new List<SkyBlockMember>(4);
            var indices = new Dictionary<long, int>(4);
            int cursor = 0;
            while (cursor < events.Count)
            {
                CustomCompileBudget.Check();
                uint time = events[cursor].Time;
                while (cursor < events.Count &&
                       events[cursor].Time == time)
                {
                    CustomCompileBudget.Check();
                    var ev = events[cursor++];
                    if (ev.Start != 0)
                    {
                        indices[ev.Member.Id] = active.Count;
                        active.Add(ev.Member);
                        continue;
                    }
                    if (!indices.TryGetValue(
                            ev.Member.Id, out int index))
                        continue;
                    int last = active.Count - 1;
                    SkyBlockMember moved = active[last];
                    active[index] = moved;
                    active.RemoveAt(last);
                    indices.Remove(ev.Member.Id);
                    if (index != last)
                        indices[moved.Id] = index;
                }
                if (cursor >= events.Count || active.Count == 0)
                    continue;
                uint next = events[cursor].Time;
                if (next <= time) continue;

                var layer = new SkyJudgmentLayer
                {
                    Block = block,
                    StartMs = time,
                    EndMs = next,
                };
                layer.Members.AddRange(active);
                layer.Members.Sort((a, b) =>
                    a.Id.CompareTo(b.Id));
                for (int i = 0; i < layer.Members.Count; i++)
                {
                    CustomCompileBudget.Check();
                    SkyGroupState state =
                        layer.Members[i].GroupState;
                    if (state != null &&
                        state.LastTimelineLayer != layer)
                    {
                        layer.GroupStates.Add(state);
                        state.LastTimelineLayer = layer;
                    }
                }
                block.TimelineLayers.Add(layer);
                if (layer.Members.Count > 1)
                {
                    block.SharedLayers.Add(layer);
                    SharedLayers.Add(layer);
                }
            }
        }

        private void AddOrMergeRange(
            List<SkyBandRange> ranges, SkyBandRange added)
        {
            int insert = 0;
            while (insert < ranges.Count &&
                   ranges[insert].Lo < added.Lo)
                insert++;
            ranges.Insert(insert, added);

            int write = 0;
            for (int read = 0; read < ranges.Count; read++)
            {
                CustomCompileBudget.Check();
                if (write == 0)
                {
                    ranges[write++] = ranges[read];
                    continue;
                }
                SkyBandRange previous = ranges[write - 1];
                SkyBandRange current = ranges[read];
                if (current.Lo <=
                    previous.Hi + JoinSpaceTolerance)
                {
                    ranges[write - 1] = new SkyBandRange(
                        previous.Lo,
                        Math.Max(previous.Hi, current.Hi));
                }
                else
                {
                    ranges[write++] = current;
                }
            }
            if (write < ranges.Count)
                ranges.RemoveRange(write, ranges.Count - write);
        }

        internal SkyBandRange MergeRenderRanges(
            List<SkyBandRange> ranges,
            bool hasEdge)
        {
            if (!hasEdge || ranges.Count == 0)
                return new SkyBandRange(0f, 1f);
            float lo = ranges[0].Lo;
            float hi = ranges[0].Hi;
            for (int i = 1; i < ranges.Count; i++)
            {
                CustomCompileBudget.Check();
                if (ranges[i].Lo < lo) lo = ranges[i].Lo;
                if (ranges[i].Hi > hi) hi = ranges[i].Hi;
            }
            return new SkyBandRange(lo, hi);
        }

        private bool TryReadGeometry(
            Icp1Codec.Note note,
            out double startCenter,
            out double startWidth,
            out double endCenter,
            out double endWidth)
        {
            startCenter = 0.0;
            startWidth = 0.0;
            endCenter = 0.0;
            endWidth = 0.0;
            if (!note.TryGetScaledPair(
                    0, out int scn, out int scd) ||
                !note.TryGetScaledPair(
                    1, out int ecn, out int ecd) ||
                !note.TryGetScaledPair(
                    2, out int swn, out int swd) ||
                !note.TryGetScaledPair(
                    3, out int ewn, out int ewd))
                return false;

            startCenter = scn / (double)scd;
            endCenter = ecn / (double)ecd;
            startWidth = Math.Abs(swn / (double)swd);
            endWidth = Math.Abs(ewn / (double)ewd);
            return IsFinite(startCenter) &&
                   IsFinite(startWidth) &&
                   IsFinite(endCenter) &&
                   IsFinite(endWidth);
        }

        private bool CanConnect(
            SkyBlockMember previous,
            SkyBlockMember current)
        {
            if (previous.StartMs >= current.StartMs) return false;
            if (previous.Mode != current.Mode)
                return false;
            if (Math.Abs(
                    (long)current.StartMs -
                    previous.EndMs) >
                JoinTimeToleranceMs)
                return false;
            if (previous.TimingGroup != current.TimingGroup)
                return false;
            if (!_state.Policy.MergeAcrossAuthoredGroups &&
                previous.AuthoredGroup != current.AuthoredGroup)
                return false;

            double previousLo =
                previous.EndCenter -
                previous.EndWidth * 0.5;
            double previousHi =
                previous.EndCenter +
                previous.EndWidth * 0.5;
            double currentLo =
                current.StartCenter -
                current.StartWidth * 0.5;
            double currentHi =
                current.StartCenter +
                current.StartWidth * 0.5;
            return Math.Min(previousHi, currentHi) +
                       JoinSpaceTolerance >=
                   Math.Max(previousLo, currentLo);
        }

        private SkyBlockMode ModeOf(Icp1Codec.Note note)
        {
            if (note.Type != 5)
                return SkyBlockMode.Normal;
            if (_state.BombAreaIds.Contains(note.Index))
                return SkyBlockMode.BombArea;
            return SkyBlockMode.Normal;
        }

        private int DecodeEase(
            uint bits, uint first, uint second, uint third)
        {
            if ((bits & third) == third) return 2;
            if ((bits & second) == second) return 1;
            return 0;
        }

        private bool IsFinite(double value)
            => !double.IsNaN(value) &&
               !double.IsInfinity(value);

        private int Find(int[] parent, int index)
        {
            while (parent[index] != index)
            {
                CustomCompileBudget.Check();
                parent[index] = parent[parent[index]];
                index = parent[index];
            }
            return index;
        }
    
        internal SkyBlockPlan ToRuntimePlan()
        {
            var result = new SkyBlockPlan { Generation = Generation };
            foreach (var entry in MemberById) result.MemberById.Add(entry.Key, entry.Value);
            result.Members.AddRange(Members);
            result.VisualMembers.AddRange(VisualMembers);
            result.JudgeMembers.AddRange(JudgeMembers);
            result.VisualMemberIds.UnionWith(VisualMemberIds);
            result.JudgeMemberIds.UnionWith(JudgeMemberIds);
            result.Blocks.AddRange(Blocks);
            result.SharedLayers.AddRange(SharedLayers);
            result.JudgeLayers.AddRange(JudgeLayers);
            RuntimeChartLastEnd.SetValue(result, _chartLastEnd);
            return result;
        }
        private static readonly System.Reflection.FieldInfo RuntimeChartLastEnd =
            typeof(SkyBlockPlan).GetField("_chartLastEnd", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("SkyBlockPlan end field is unavailable");
        private readonly Dictionary<int, SpeedCurve> _ownedSpeedCurves = new();
        private bool HasSpeedChange(int group, double startMs, double endMs)
        {
            if (_ownedSpeedCurves.TryGetValue(group, out var existing))
                return existing != null && existing.HasSpeedChangeInRange(startMs, endMs);
            var events = new List<(double Time, double Mult, int Order)>();
            if (group > 0)
            {
                foreach (var item in _state.GroupSpeeds)
                    if (item.Group == group) events.Add((item.TimeMs, item.Mult, item.SourceOrder));
                if (events.Count == 0) { _ownedSpeedCurves.Add(group, null); return false; }
            }
            else foreach (var item in _state.SpeedEvents) events.Add((item.TimeMs, item.Mult, item.SourceOrder));
            var curve = new SpeedCurve();
            curve.Build(events, group > 0);
            _ownedSpeedCurves.Add(group, curve);
            return curve.HasSpeedChangeInRange(startMs, endMs);
        }
        private sealed class SpeedCurve
        {
            private readonly List<double> _times = new List<double>();
            private readonly List<double> _windAt = new List<double>();
            private readonly List<double> _multAfter = new List<double>();
            private readonly List<double> _runningMax = new List<double>();
            private double[] _futurePeakTree = Array.Empty<double>();
            private int _futurePeakLeaves;
            private bool _extendFirst;

            internal bool AllPositive { get; private set; } = true;

            internal void Build(
                List<(double Time, double Mult, int Order)> events,
                bool extendFirst = false)
            {
                _times.Clear();
                _windAt.Clear();
                _multAfter.Clear();
                _runningMax.Clear();
                _extendFirst = extendFirst;
                AllPositive = true;
                events.Sort((a, b) =>
                {
                    int time = a.Time.CompareTo(b.Time);
                    return time != 0
                        ? time
                        : a.Order.CompareTo(b.Order);
                });
                double previous = 0.0;
                double wind = 0.0;
                // 组的时间线从第一条 track 开始：该时刻之前没有合法音符，
                // 但 note 的接近段仍需按“组起点流速”渲染，否则会从
                // 判定线前方出现。统一用第一条 track 的值向前延伸。
                double multiplier =
                    extendFirst && events.Count > 0 ? events[0].Mult : 1.0;
                double running = double.NegativeInfinity;
                for (int i = 0; i < events.Count; i++)
                {
                    CustomCompileBudget.Check();
                    double eventTime = events[i].Time;
                    double eventMult = events[i].Mult;
                    wind += multiplier * (eventTime - previous);
                    previous = eventTime;
                    multiplier = eventMult;
                    if (!(eventMult > 0.0))
                        AllPositive = false;
                    _times.Add(eventTime);
                    _windAt.Add(wind);
                    _multAfter.Add(eventMult);
                    running = Math.Max(running, wind);
                    _runningMax.Add(running);
                }
                _futurePeakLeaves = 1;
                while (_futurePeakLeaves < _windAt.Count) _futurePeakLeaves <<= 1;
                _futurePeakTree = new double[_futurePeakLeaves * 2];
                Array.Fill(_futurePeakTree, double.NegativeInfinity);
                for (int i = 0; i < _windAt.Count; i++)
                {
                    CustomCompileBudget.Check();
                    _futurePeakTree[_futurePeakLeaves + i] = _windAt[i];
                }
                for (int i = _futurePeakLeaves - 1; i > 0; i--)
                    _futurePeakTree[i] = Math.Max(
                        _futurePeakTree[i * 2], _futurePeakTree[i * 2 + 1]);
            }

            internal double Evaluate(double t)
            {
                if (_times.Count == 0) return t;
                int eventIndex = FirstEventAtOrAfter(t);
                if (eventIndex == 0)
                    return _extendFirst
                        ? _windAt[0] + _multAfter[0] * (t - _times[0])
                        : t;
                int previous = eventIndex - 1;
                return _windAt[previous] +
                       _multAfter[previous] * (t - _times[previous]);
            }

            internal double MultiplierAt(double t)
            {
                int index = LastEventAtOrBefore(t);
                if (index >= 0) return _multAfter[index];
                return _extendFirst && _times.Count > 0
                    ? _multAfter[0]
                    : 1.0;
            }

            /// <summary>
            /// 该时间线在 now 之后、音符到达 be 之前，是否会先升到 W(be) 之上
            /// 再落回。成立时该音符会提前过线并折返，视觉上只能从近侧出现。
            /// </summary>
            internal bool CrossesBackAfter(double now, double be)
            {
                if (!double.IsFinite(now) || !double.IsFinite(be) || now >= be)
                    return false;
                double target = Evaluate(be);
                double peak = Evaluate(now);
                // Every linear segment reaches its maximum at an endpoint.
                // Query only future endpoints; an older peak cannot hide a
                // later one with the same or a smaller absolute height.
                int left = LastEventAtOrBefore(now) + 1;
                int right = FirstEventAtOrAfter(be);
                for (left += _futurePeakLeaves, right += _futurePeakLeaves;
                     left < right; left >>= 1, right >>= 1)
                {
                    if ((left & 1) != 0) peak = Math.Max(peak, _futurePeakTree[left++]);
                    if ((right & 1) != 0) peak = Math.Max(peak, _futurePeakTree[--right]);
                }
                return peak > target + 1e-6;
            }

            /// <summary>
            /// 该时间线在 [start, end) 内是否存在非正流速（进入区间时已生效的
            /// 事件也算）。用于编译期筛选需要接管视觉的长条。
            /// </summary>
            internal bool HasNegativeInRange(double start, double end)
            {
                if (AllPositive) return false;
                double atStart = MultiplierAt(start);
                // 0 速也需要走 W 运行时：原生位置按“当前 DepthFactor”
                // 直接缩放，0 速会把所有音符压到判定线；W 运行时能让
                // 它们停在冻结前的位置。是否镜像仍由 W(end)<anchor
                // 单独决定（0 速不会触发镜像）。
                if (!(atStart > 0.0)) return true;
                int cursor = FirstEventAtOrAfter(start);
                for (; cursor < _times.Count && _times[cursor] < end;
                     cursor++)
                {
                    CustomCompileBudget.Check();
                    if (!(_multAfter[cursor] > 0.0)) return true;
                }
                return false;
            }

            internal bool HasSpeedChangeInRange(double start, double end)
            {
                double atStart = MultiplierAt(start);
                int cursor = FirstEventAtOrAfter(start);
                for (; cursor < _times.Count && _times[cursor] < end;
                     cursor++)
                {
                    CustomCompileBudget.Check();
                    if (_multAfter[cursor] != atStart)
                        return true;
                }
                return false;
            }

            /// <summary>
            /// 区间内是否存在非 1.0 的流速（含进入区间时已生效的流速）。
            private int LastEventAtOrBefore(double t)
            {
                int lo = 0;
                int hi = _times.Count;
                while (lo < hi)
                {
                    CustomCompileBudget.Check();
                    int mid = lo + ((hi - lo) >> 1);
                    if (_times[mid] <= t) lo = mid + 1;
                    else hi = mid;
                }
                return lo - 1;
            }

            internal double Inverse(double target)
            {
                if (_times.Count == 0)
                    return target;
                if (target <= 0.0)
                    return target;

                int eventIndex = FirstWindAtOrAbove(target);
                if (eventIndex < 0)
                {
                    int last = _times.Count - 1;
                    double multiplier = _multAfter[last];
                    if (!(multiplier > 1e-12)) return _times[last];
                    return _times[last] +
                           (target - _windAt[last]) / multiplier;
                }
                if (eventIndex == 0)
                    return target;

                int previous = eventIndex - 1;
                double segmentMult = _multAfter[previous];
                if (!(segmentMult > 1e-12))
                    return _times[previous];
                return _times[previous] +
                       (target - _windAt[previous]) / segmentMult;
            }

            /// <summary>
            /// Inverse on a non-monotonic curve. Several source times can map
            /// to the same visual time; pick the root closest to the authored
            /// time, then closest to now. No fixed +/-60s clamp is used.
            /// </summary>
            internal bool TryInverseNear(
                double target,
                double expected,
                double now,
                out double result)
            {
                result = double.NaN;
                if (_times.Count == 0)
                {
                    result = target;
                    return true;
                }
                if (double.IsNaN(expected) ||
                    double.IsInfinity(expected))
                    expected = now;
                if (AllPositive)
                {
                    result = Inverse(target);
                    return !double.IsNaN(result) &&
                           !double.IsInfinity(result);
                }

                double span = Math.Abs(expected - now);
                double margin = Math.Max(
                    5000.0, span * 0.5 + 2000.0);
                double lo = Math.Min(expected, now) - margin;
                double hi = Math.Max(expected, now) + margin;
                double best = double.NaN;
                double bestExpected = double.MaxValue;
                double bestNow = double.MaxValue;

                void Consider(double t)
                {
                    if (double.IsNaN(t) ||
                        double.IsInfinity(t))
                        return;
                    if (t < lo - 1e-6 || t > hi + 1e-6)
                        return;
                    double toExpected = Math.Abs(t - expected);
                    double toNow = Math.Abs(t - now);
                    if (toExpected < bestExpected - 1e-6 ||
                        (Math.Abs(toExpected - bestExpected) <= 1e-6 &&
                         toNow < bestNow))
                    {
                        best = t;
                        bestExpected = toExpected;
                        bestNow = toNow;
                    }
                }

                void ConsiderSegment(
                    double segStart,
                    double segEnd,
                    double windStart,
                    double slope)
                {
                    if (!(segEnd >= segStart)) return;
                    if (!(Math.Abs(slope) > 1e-12))
                    {
                        if (Math.Abs(windStart - target) <= 1e-6)
                            Consider(Math.Max(
                                segStart,
                                Math.Min(expected, segEnd)));
                        return;
                    }
                    double t = segStart +
                               (target - windStart) / slope;
                    if (t >= segStart - 1e-6 &&
                        t <= segEnd + 1e-6)
                        Consider(Math.Max(
                            segStart, Math.Min(t, segEnd)));
                }

                double firstTime = _times[0];
                if (lo < firstTime)
                {
                    double segStart = lo;
                    double segEnd = Math.Min(hi, firstTime);
                    if (segEnd > segStart)
                    {
                        double slope = _extendFirst
                            ? _multAfter[0]
                            : 1.0;
                        double windStart = _extendFirst
                            ? _windAt[0] +
                              _multAfter[0] *
                              (segStart - firstTime)
                            : segStart;
                        ConsiderSegment(
                            segStart, segEnd,
                            windStart, slope);
                    }
                }

                int firstIndex = LastEventAtOrBefore(lo);
                if (firstIndex < 0) firstIndex = 0;
                for (int i = firstIndex;
                     i < _times.Count; i++)
                {
                    CustomCompileBudget.Check();
                    if (_times[i] > hi) break;
                    double segStart = Math.Max(lo, _times[i]);
                    double segEnd = i + 1 < _times.Count
                        ? Math.Min(hi, _times[i + 1])
                        : hi;
                    if (segEnd < segStart) continue;
                    double slope = _multAfter[i];
                    double windStart =
                        _windAt[i] +
                        slope * (segStart - _times[i]);
                    ConsiderSegment(
                        segStart, segEnd,
                        windStart, slope);
                }
                if (double.IsNaN(best))
                    return false;
                result = best;
                return true;
            }

            private int FirstEventAtOrAfter(double t)
            {
                int lo = 0;
                int hi = _times.Count;
                while (lo < hi)
                {
                    CustomCompileBudget.Check();
                    int mid = lo + ((hi - lo) >> 1);
                    if (_times[mid] < t) lo = mid + 1;
                    else hi = mid;
                }
                return lo;
            }

            private int FirstWindAtOrAbove(double target)
            {
                int lo = 0;
                int hi = _windAt.Count;
                while (lo < hi)
                {
                    CustomCompileBudget.Check();
                    int mid = lo + ((hi - lo) >> 1);
                    if (_windAt[mid] < target) lo = mid + 1;
                    else hi = mid;
                }
                return lo < _windAt.Count ? lo : -1;
            }
        }

    }

}
