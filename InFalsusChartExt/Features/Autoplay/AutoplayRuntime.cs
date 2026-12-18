using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;

namespace InFalsusChartExt
{
    internal enum AutoplayMode
    {
        Off = 0,
        Auto = 1,
        Engine = 2,
    }

    internal enum AutoplayRange
    {
        All,
        Ground,
        Sky,
    }

    /// <summary>
    /// autoplay：把每个可判定音符自动判为最高 EXACT（大 EXACT / Shiny，记录字节 6），
    /// 覆盖原版与扩展音符；**noinput 跳过**（其记录被 park，不参与任何判定与计分），
    /// bomb 交给独立 BombJudgeRuntime（不点=EXACT、点击=BREAK）。
    ///
    /// 机制与炸弹同源：`_Oz` 后置在 `_Tz` 消费事件之前改写记录判定字节 →
    /// 连击/实时分数/判定反馈/结算全部走原生链路。多段记录逐段改写；
    /// SkyArea 没有可等待的原生 head 判定，因此 Auto 必须在同一次操作中
    /// 同时写 judgment 和 final，再按 record 入队一次原生表现。原生 finalize
    /// 要求 judgment==0 才继续处理，任何 judgment-only 的中间态都会让该
    /// record 永久停留在 final=0。
    /// </summary>
    internal static class AutoplayRuntime
    {
        private static bool _enabled;
        private static AutoplayMode _mode;
        private static AutoplayRange _range;
        private static int _cursor;
        private static int _continuousCursor;
        private static double _lastOutcomeNow = double.NaN;
        private static readonly List<ChartExtState.AutoplayDue> OutcomeCandidates =
            new List<ChartExtState.AutoplayDue>();
        private static readonly List<ChartExtState.AutoplayDue>
            ActiveContinuous =
                new List<ChartExtState.AutoplayDue>();
        private static readonly HashSet<long> AutoplaySkyHits =
            new HashSet<long>();
        private static readonly HashSet<long> AutoplaySkyPresented =
            new HashSet<long>();
        private static readonly List<(long GlobalIndex, double Relative)>
            ChangedSkyRecords =
                new List<(long GlobalIndex, double Relative)>(16);
        private static int _errors;

        internal static bool Enabled
        {
            get => PracticeRuntime.OwnsNativeGame ? PracticeRuntime.PracticeAutoplayActive : _enabled;
            set
            {
                if (_enabled == value) return;
                bool engineOwnedSkyInput = EngineOwnsSkyInput;
                _enabled = value;
                if (value) CustomRatingRun.Cancel();
                if (!_enabled)
                {
                    _mode = AutoplayMode.Off;
                    DisableInputs();
                }
                else if (_mode == AutoplayMode.Off)
                {
                    _mode = AutoplayEngineInput.Enabled
                        ? AutoplayMode.Engine
                        : AutoplayMode.Auto;
                }
                SyncSkyInputOwner(engineOwnedSkyInput);
                ResetCursors();
                try { ChartExtMod.Log.Msg($"[ChartExt] autoplay {(_enabled ? "ON" : "OFF")}"); } catch { }
            }
        }

        /// <summary>
        /// Session-only Autoplay mode. Auto uses record replacement and the
        /// engine cursor only for visual feedback; Engine uses native input
        /// simulation and never rewrites judgement records.
        /// </summary>
        internal static AutoplayMode Mode
        {
            get => _mode;
            set
            {
                if (_mode == value) return;
                bool engineOwnedSkyInput = EngineOwnsSkyInput;
                _mode = value;
                if (_mode == AutoplayMode.Off)
                {
                    _enabled = false;
                    DisableInputs();
                }
                else
                {
                    AutoplayEngineInput.Enabled =
                        _mode == AutoplayMode.Engine;
                    _enabled = true;
                    CustomRatingRun.Cancel();
                }
                SyncSkyInputOwner(engineOwnedSkyInput);
                ResetCursors();
                try
                {
                    ChartExtMod.Log.Msg(
                        "[ChartExt] autoplay mode " + _mode);
                }
                catch { }
            }
        }

        internal static bool GroundOnly => _range == AutoplayRange.Ground;
        internal static bool SkyOnly => _range == AutoplayRange.Sky;
        internal static bool EngineOwnsSkyInput => Enabled && _mode == AutoplayMode.Engine && !GroundOnly;
        private static bool CanApplyInputs => Enabled &&
            (!EngineOwnsSkyInput || PracticeRuntime.PracticeAutoplayActive || EngineMouseInputLease.OwnsCurrentInput);
        internal static bool CanAutomateSky => !GroundOnly && !ReplayNativeWatch.OwnsActiveGame && CanApplyInputs;

        internal static bool HasPendingGroundInput =>
            RdAutoplayRuntime.HasPendingGroundInput ||
            AutoplayEngineInput.HasPendingGroundInput;

        internal static bool TryToggleRange(AutoplayRange option)
        {
            AutoplayRange next = _range == option ? AutoplayRange.All : option;
            bool changesSkyOnly = SkyOnly || next == AutoplayRange.Sky;

            // The native lane slot does not identify the input source. An
            // existing hold can retire in its owner; switching may not clear it.
            if (changesSkyOnly && HasPendingGroundInput)
                return false;
            if (next != AutoplayRange.All && _mode == AutoplayMode.Off)
                Mode = AutoplayMode.Auto;

            bool wasGroundOnly = GroundOnly;
            bool engineOwnedSkyInput = EngineOwnsSkyInput;
            _range = next;
            SyncSkyInputOwner(engineOwnedSkyInput);
            if (changesSkyOnly)
            {
                AutoplayEngineInput.DiscardGroundSchedule();
                if (wasGroundOnly || GroundOnly)
                    AutoplayEngineInput.CancelSkyGesture();
                if (GroundOnly)
                    SkyBlockFeedbackRuntime.SetAutoplaySkyHoldActive(false);
            }
            else
            {
                AutoplayEngineInput.ReleaseAll();
                RdAutoplayRuntime.ReleaseAll();
                ResetCursors();
            }

            try { ChartExtMod.Log.Msg("[ChartExt] autoplay range " + _range); }
            catch { }
            return true;
        }

        private static void DisableInputs()
        {
            bool wasSkyOnly = SkyOnly;
            _range = AutoplayRange.All;
            AutoplayEngineInput.Enabled = false;
            if (wasSkyOnly)
            {
                AutoplayEngineInput.CancelSkyGesture();
                return;
            }
            AutoplayEngineInput.ReleaseAll();
            RdAutoplayRuntime.ReleaseAll();
        }

        private static void SyncSkyInputOwner(bool engineOwnedSkyInput)
        {
            if (engineOwnedSkyInput == EngineOwnsSkyInput)
                return;
            SkynoteInput.Suppress();
            if (engineOwnedSkyInput)
                EngineMouseInputLease.Release();
        }

        internal static bool AllowsOutcomeType(int type) => _range switch
        {
            AutoplayRange.Ground => type == 1 || type == 2,
            AutoplayRange.Sky => type == 4 || type == 5,
            _ => true,
        };

        /// <summary>每帧维护时间游标（跳过已远离的条目；时钟回退时归零自愈）。</summary>
        internal static void Tick()
        {
            try
            {
                if (PracticeRuntime.OwnsNativeGame)
                    return;
                if (!BuildProfile.Supports(NativeCapability.Autoplay))
                {
                    EngineMouseInputLease.Release();
                    return;
                }
                if (!_enabled) return;
                EngineMouseInputLease.Sync();
                if (!AutoplayScoreGuard.EnsureRunGuard())
                {
                    Enabled = false;
                    ResetCursors();
                }
            }
            catch (Exception e)
            {
                if (EngineOwnsSkyInput)
                    Enabled = false;
                if (_errors < 10) { _errors++; ChartExtMod.Log.Error("[ChartExt] autoplay tick failed: " + e); }
            }
        }

        internal static void ResetForChartSwitch()
        {
            EngineMouseInputLease.Release();
            ResetCursors();
            AutoplayEngineInput.ResetForChartSwitch();
            RdAutoplayRuntime.ResetForChartSwitch();
        }

        /// <summary>
        /// Runs immediately before the native judge consumes input states.
        /// Auto mode rewrites records; Engine mode injects native input.
        /// </summary>
        internal static void ApplyInputs(bool judgePass, double gestureClock = double.NaN)
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(judgePass ? FrameProbe.Part.AutoJudge : FrameProbe.Part.AutoInput);
#endif
            if (!BuildProfile.Supports(NativeCapability.Autoplay))
                return;
            if (!CanApplyInputs)
                return;
            try
            {
                if (!AutoplayScoreGuard.EnsureRunGuard())
                {
                    Enabled = false;
                    AutoplayEngineInput.ReleaseAll();
                    return;
                }
                double now = NowMs();
                if (double.IsNaN(now))
                    return;
                if (!AutoplayEngineInput.Enabled)
                {
                    RdAutoplayRuntime.Tick(now, judgePass, gestureClock);
                    return;
                }
                AutoplayEngineInput.Tick(now, judgePass, gestureClock);
                if (AutoplayEngineInput.HasActed)
                    AutoplayScoreGuard.MarkUsed();
            }
            catch (Exception e)
            {
                if (_errors < 10)
                {
                    _errors++;
                    ChartExtMod.Log.Error(
                        "[ChartExt] autoplay input failed: " + e);
                }
            }
        }

        private static void ResetCursors()
        {
            _cursor = 0;
            _continuousCursor = 0;
            ActiveContinuous.Clear();
            OutcomeCandidates.Clear();
            _lastOutcomeNow = double.NaN;
            AutoplaySkyHits.Clear();
            AutoplaySkyPresented.Clear();
            ChangedSkyRecords.Clear();
            SkyBlockFeedbackRuntime.SetAutoplaySkyHoldActive(false);
        }

        private static void UpdateActiveContinuous(double now)
        {
            List<ChartExtState.AutoplayDue> dues =
                ChartExtState.AutoplayDues;
            while (_continuousCursor < dues.Count)
            {
                ChartExtState.AutoplayDue due = dues[_continuousCursor];
                if (due.StartMs > now + 300.0)
                    break;
                _continuousCursor++;
                if (due.Type != 2 && due.Type != 5)
                    continue;
                if (now > due.EndMs + 150.0)
                    continue;
                ActiveContinuous.Add(due);
            }
            for (int i = ActiveContinuous.Count - 1; i >= 0; i--)
            {
                if (now > ActiveContinuous[i].EndMs + 150.0)
                    ActiveContinuous.RemoveAt(i);
            }
        }

        internal static IReadOnlyList<ChartExtState.AutoplayDue> CollectOutcomeCandidates(double now)
        {
            OutcomeCandidates.Clear();
            if (!double.IsFinite(now)) return OutcomeCandidates;
            if (!double.IsNaN(_lastOutcomeNow) && now + 0.001 < _lastOutcomeNow)
            {
                _cursor = 0;
                _continuousCursor = 0;
                ActiveContinuous.Clear();
            }
            UpdateActiveContinuous(now);
            var dues = ChartExtState.AutoplayDues;
            double recentStart = now - 5000.0;
            while (_cursor < dues.Count && dues[_cursor].StartMs < recentStart)
                _cursor++;
            for (int i = _cursor; i < dues.Count && dues[i].StartMs <= now + 300.0; i++)
                OutcomeCandidates.Add(dues[i]);
            for (int i = 0; i < ActiveContinuous.Count; i++)
                if (ActiveContinuous[i].StartMs < recentStart)
                    OutcomeCandidates.Add(ActiveContinuous[i]);
            _lastOutcomeNow = now;
            return OutcomeCandidates;
        }

        /// <summary>`_Oz` 后置：窗口内的音符记录判定改写为 6（保留实时反馈链路）。</summary>
        internal static void ApplyOutcomes()
        {
            if (!BuildProfile.Supports(NativeCapability.Autoplay))
                return;
            if (!CanApplyInputs)
                return;
            try
            {
                if (!AutoplayScoreGuard.EnsureRunGuard())
                {
                    Enabled = false;
                    ResetCursors();
                    return;
                }
                double now = NowMs();
                if (double.IsNaN(now)) return;
                List<ChartExtState.AutoplayDue> dues = ChartExtState.AutoplayDues;
                if (dues.Count == 0) return;
                Il2Cppifapp.Game.LogicalNotePlayer player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                if (player == null || player.Pointer == IntPtr.Zero) return;
                IfceRef0008.IfceRef0024 compiled = player.IfceRef0222;
                if (compiled == null || compiled.Pointer == IntPtr.Zero) return;
                var records = compiled.IfceRef0223;
                if (records == null || records.Pointer == IntPtr.Zero) return;
                if (AutoplayEngineInput.Enabled)
                {
                    AutoplayEngineInput.ConsumeGroundEdges();
                    return;
                }
                bool skyHoldActive = false;
                var candidates = CollectOutcomeCandidates(now);
                for (int i = 0; i < candidates.Count; i++)
                {
                    ChartExtState.AutoplayDue due = candidates[i];
                    bool sky = due.Type == 5 && !GroundOnly &&
                        !SkyBlockJudgeRuntime.IsManagedMember(due.Id);
                    if (sky && now >= due.StartMs && now < due.EndMs)
                        skyHoldActive = true;
                    RewriteCandidate(due, records, now, sky);
                }
                SkyBlockFeedbackRuntime.SetAutoplaySkyHoldActive(skyHoldActive);

            }
            catch (Exception e)
            {
                if (_errors < 20) { _errors++; ChartExtMod.Log.Error("[ChartExt] autoplay outcome failed: " + e); }
            }
        }


        private static void RewriteCandidate(ChartExtState.AutoplayDue due,
            Il2CppSystem.Collections.Generic.Dictionary<long,
                Il2CppSystem.Memory<IfceRef0012.IfceRef0021>> records, double now, bool sky)
        {
                        ChangedSkyRecords.Clear();
                        bool changed = RewriteDue(
                            due, records, ChangedSkyRecords);
                        if (changed)
                            AutoplayScoreGuard.MarkUsed();
                        if (sky &&
                            ChangedSkyRecords.Count > 0)
                        {
                            IfceRef0010.IfceRef0026 judge =
                                Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
                            if (SkyBlockJudgeRuntime
                                    .EnsureNativePresentationQueue(judge))
                            {
                                for (int ci = 0;
                                     ci < ChangedSkyRecords.Count;
                                     ci++)
                                {
                                    var item =
                                        ChangedSkyRecords[ci];
                                    long key =
                                        item.GlobalIndex;
                                    if (!AutoplaySkyPresented.Add(key))
                                        continue;
                                    SkyBlockJudgeRuntime
                                        .EnqueuePresentation(
                                            due.Id,
                                            item.GlobalIndex,
                                            SkyPresentationPosition(
                                                due,
                                                item.Relative));
                                }
                            }
                        }
                        if (sky &&
                            ChangedSkyRecords.Count > 0 &&
                            now >= due.StartMs &&
                            now <= due.StartMs + 200.0 &&
                            AutoplaySkyHits.Add(due.Id))
                            SkyBlockFeedbackRuntime.PlayHit();
        }

        private static bool RewriteDue(
            ChartExtState.AutoplayDue due,
            Il2CppSystem.Collections.Generic.Dictionary<
                long,
                Il2CppSystem.Memory<IfceRef0012.IfceRef0021>> records,
            List<(long GlobalIndex, double Relative)> changedRecords = null)
        {
            if (SkyBlockJudgeRuntime.IsManagedMember(due.Id))
                return false;
            if (!AllowsOutcomeType(due.Type))
                return false;
            IntPtr basePtr = NativeNoteSlotTable.SlotBase(due.Side);
            if (basePtr == IntPtr.Zero) return false;
            IntPtr note = basePtr +
                due.Position * NativeLayoutCatalog.NoteStride;
            if (Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.Id) != due.Id)
                return false;
            double ee = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.RuntimeLead));
            if (!records.ContainsKey(due.Id)) return false;
            Il2CppSystem.Memory<IfceRef0012.IfceRef0021> memory =
                records[due.Id];
            if (memory._object == null ||
                memory._object.Pointer == IntPtr.Zero)
                return false;
            int count = memory._length;
            if (count <= 0 || count > 4096) return false;
            IntPtr arrayObject = memory._object.Pointer;
            int sliceIndex = memory._index;
            int arrayLength = Marshal.ReadInt32(
                arrayObject +
                NativeLayoutCatalog.ArrayLengthOffset);
            if (sliceIndex < 0 ||
                sliceIndex + count > arrayLength)
                return false;
            // SkyArea has no native head pass that can finalize this
            // record later. Write final in the same operation so the
            // native skip rule (judgment==0) can never strand it at
            // judgment=6/final=0.
            bool atomicRecord = due.Type == 5;
            bool changed = false;
            unsafe
            {
                for (int r = 0; r < count; r++)
                {
                    byte* record = InteropUtil.RecordPointer(
                        arrayObject,
                        sliceIndex,
                        r);
                    byte final =
                        *(record + InteropUtil.FinalOffset);
                    byte judgment =
                        *(record + InteropUtil.JudgmentOffset);
                    if (final != 0)
                    {
                        if (judgment != ChartExtState.JudgeShiny)
                        {
                            *(record + InteropUtil.JudgmentOffset) =
                                ChartExtState.JudgeShiny;
                            changed = true;
                        }
                    }
                    else
                    {
                        double rel =
                            BitConverter.Int64BitsToDouble(
                                *(long*)(record +
                                    NativeLayoutCatalog.Record
                                        .RelativeTime));
                        double v25 = rel + ee;
                        if (v25 <= 0.0)
                        {
                            bool atomic = atomicRecord;
                            bool wrote = false;
                            if (judgment != ChartExtState.JudgeShiny)
                            {
                                *(record + InteropUtil.JudgmentOffset) =
                                    ChartExtState.JudgeShiny;
                                wrote = true;
                            }
                            if (atomic)
                            {
                                *(record + InteropUtil.FinalOffset) = 1;
                                wrote = true;
                            }
                            if (wrote)
                            {
                                if (atomic &&
                                    changedRecords != null)
                                {
                                    changedRecords.Add((
                                        *(long*)record,
                                        rel));
                                }
                                changed = true;
                            }
                        }
                    }
                }
            }
            return changed;
        }

        private static UnityEngine.Vector3 SkyPresentationPosition(
            ChartExtState.AutoplayDue due,
            double relativeMs)
        {
            IntPtr basePtr =
                NativeNoteSlotTable.SlotBase(due.Side);
            if (basePtr == IntPtr.Zero)
                return default;
            IntPtr note = new IntPtr(
                basePtr.ToInt64() +
                (long)due.Position *
                NativeLayoutCatalog.NoteStride);
            float startCenter = BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(
                    note + NativeLayoutCatalog.Note.StartCenter));
            float endCenter = BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(
                    note + NativeLayoutCatalog.Note.EndCenter));
            int startMs = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.StartMs);
            int endMs = Marshal.ReadInt32(
                note + NativeLayoutCatalog.Note.EndMs);
            double t = endMs > startMs
                ? Math.Max(
                    0.0,
                    Math.Min(
                        1.0,
                        (startMs + relativeMs - startMs) /
                        (double)(endMs - startMs)))
                : 0.0;
            float center = (float)(
                startCenter +
                (endCenter - startCenter) * t);
            Il2Cppifapp.Game.Scenes.Game.Track track =
                Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
            return track is null ||
                   track.Pointer == IntPtr.Zero
                ? default
                : track.IfceRef0233(center);
        }

        private static double NowMs()
        {
            IfceRef0010.IfceRef0026 judge = Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
            if (judge == null || judge.Pointer == IntPtr.Zero) return double.NaN;
#if LAYER_CANVAS
            return judge.IfceRef0405 * 1000.0;
#else
            return judge.IfceRef0084 * 1000.0;
#endif
        }
    }

}
