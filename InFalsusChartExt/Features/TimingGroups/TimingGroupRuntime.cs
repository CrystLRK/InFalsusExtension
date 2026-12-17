using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    /// <summary>
    /// timinggroup 运行期（视觉接管）。
    ///
    /// 判定完全不受影响：本模块只在**渲染相**（Track.Update 顶部 `_hb` 之后、渲染循环
    /// 之前）把带组音符的时间字段临时改写，使引擎用全局时间轴渲染出"该组独立
    /// W(t)=∫speed dt 时间线"的等价位置：
    ///
    ///   be' = W_global⁻¹( W_global(now) + ( W_group(be) − W_group(now) ) )
    ///
    /// 渲染结束（Track.Update 末尾）立即还原 be/end —— 判定相 `_hb` 与所有判定逻辑
    /// 读到的仍是真实时间；`_Ee` 同步改写为 be'−now，两条渲染取数路径都覆盖。
    /// 该机制对 tap/hold/flick/skyarea 一视同仁（长度由引擎自己按 be/end 推导），
    /// 无需接触任何渲染对象。
    /// </summary>
    internal static class TimingGroupRuntime
    {
        private static readonly List<WarpSession> Sessions =
            new List<WarpSession>();
        private static int _sessionCount;
        private static int _errors;
        private static int _lastFrame = -1;
        private static int _iaSkipLogs;
        private static int _restoreSkipLogs;
        private static bool _visualClockPaused;
        private static double _visualClockHoldMs;
        private static ReplaySeekPreview _presentationPreview;
        private static SpeedCurve _globalCurve;
        private static readonly Dictionary<int, SpeedCurve> GroupCurves =
            new Dictionary<int, SpeedCurve>();
        /// <summary>
        /// 组 BPM 阶梯时间线（type5 高 32 位）。只用于长音符 record 密度，
        /// 不参与视觉/判定。0 表示未携带，回落到 chart 基础 BPM。
        /// </summary>
        private static readonly Dictionary<int, List<(double Time, double Bpm)>>
            GroupBpmSteps =
                new Dictionary<int, List<(double Time, double Bpm)>>();
        private static int _curveGeneration = -1;
        private static int _curveGlobalEvents = -1;
        private static int _curveGroupEvents = -1;
        private static int _visualTableCompileGeneration = -1;
        private static IntPtr _visualTableBase = IntPtr.Zero;
        private static IntPtr _visualTableOwner = IntPtr.Zero;
        private static int _visualTableLength;
        private static bool _visualTableReady;

        private sealed class WarpSession
        {
            internal int Side;
            internal int Position;
            internal int Group;
            internal int Type;
            internal long Id;
            internal IntPtr CompiledOwner;
            internal int CompileGeneration;

            internal int OriginalStartMs;
            internal int OriginalEndMs;
            internal long OriginalRuntimeLeadBits;
            internal int WarpedStartMs;
            internal int WarpedEndMs;
            internal long WarpedRuntimeLeadBits;

            internal long OriginalIaStartBits;
            internal long OriginalIaEndBits;
            internal long WrittenIaStartBits;
            internal long WrittenIaEndBits;

            internal bool IaStartWritten;
            internal bool IaEndWritten;
            internal bool StartWritten;
            internal bool EndWritten;
            internal bool RuntimeLeadWritten;
            internal bool VisualFieldsApplied;
        }

        internal sealed class SpeedCurve
        {
            private readonly List<double> _times = new List<double>();
            private readonly List<double> _windAt = new List<double>();
            private readonly List<double> _multAfter = new List<double>();
            private readonly List<double> _runningMax = new List<double>();
            private double[] _futurePeakTree = Array.Empty<double>();
            private int _futurePeakLeaves;
            private bool _extendFirst;

            internal bool AllPositive { get; private set; } = true;

            internal void AppendBreakpoints(double start, double end, List<double> output)
            {
                int index = FirstEventAtOrAfter(start);
                for (; index < _times.Count && _times[index] < end; index++)
                    if (_times[index] > start &&
                        (output.Count == 0 || output[output.Count - 1] != _times[index]))
                        output.Add(_times[index]);
            }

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
                    int mid = lo + ((hi - lo) >> 1);
                    if (_windAt[mid] < target) lo = mid + 1;
                    else hi = mid;
                }
                return lo < _windAt.Count ? lo : -1;
            }
        }

        private static readonly Dictionary<int, double> WarpNow = new();

        internal static bool Active => ChartExtState.GroupedSlots.Count > 0;

        internal static void ApplyWarp()
        {
            if (!BuildProfile.Supports(NativeCapability.TimingGroup))
                return;
            try
            {
                List<ChartExtState.GroupSlot> slots = ChartExtState.GroupedSlots;
                if (slots.Count == 0) return;
                // 同一帧只改写一次（`_hb` 可能被调用多次；已改写状态下重复计算会叠乘）。
                if (UnityEngine.Time.frameCount == _lastFrame &&
                    _sessionCount > 0)
                    return;
                _lastFrame = UnityEngine.Time.frameCount;
                // 上一帧若未来得及还原（异常路径），先把真实时间放回去，避免叠乘。
                if (_sessionCount > 0) Restore();
                double nowMs = NowMs();
                if (double.IsNaN(nowMs)) return;

                double wNowGlobal = WGlobal(nowMs);
                double spawnLeadMs =
                    VisualSpawnTiming.NativeQuickLeadMs;
                try
                {
                    Il2Cppifapp.Game.Scenes.Game.Track track =
                        Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                    if (track != null &&
                        track.Pointer != IntPtr.Zero)
                        spawnLeadMs =
                            VisualSpawnTiming.MaxLeadMs(
                                track.Pointer);
                }
                catch { }
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                if (player == null || player.Pointer == IntPtr.Zero)
                    return;
                IfceRef0008.IfceRef0024 compiled = player.IfceRef0222;
                if (compiled == null || compiled.Pointer == IntPtr.Zero)
                    return;
                GroupRecordDensityRuntime.Apply(compiled);
                IntPtr compiledOwner = compiled.Pointer;
                int compileGeneration = ChartExtState.CompileGeneration;
                if (!TryResolveWarpTable(
                        compiled, out IntPtr iaBase, out int iaLength))
                    return;

                ClearSessions();
                WarpNow.Clear();

                for (int i = 0; i < slots.Count; i++)
                {
                    ChartExtState.GroupSlot slot = slots[i];
                    if (slot.CompiledOwner != compiledOwner ||
                        slot.CompileGeneration != compileGeneration ||
                        !TryResolveSlotNote(slot, out IntPtr note) ||
                        Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) != slot.Id)
                        continue;
                    int be = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.StartMs);
                    double rel = be - nowMs;
                    // 用原版 authored 生成窗口，而不是固定 3000ms：
                    // 组2/3/7 这类非 complex SkyArea 在 3000ms 窗口外
                    // 仍会被原版生成，先按 authored 长度画一帧，进入
                    // 窗口后才切换，表现为长度跳变。
                    bool inVisualWindow =
                        Math.Abs(rel) <= spawnLeadMs + 2000.0;
                    if (!inVisualWindow) continue;
                    int end = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.EndMs);

                    if (!WarpNow.TryGetValue(slot.Group, out double wgNow))
                        WarpNow.Add(slot.Group, wgNow = WGroup(slot.Group, nowMs));
                    double groupLead = WGroup(slot.Group, be) - wgNow;
                    double groupEndLead = WGroup(slot.Group, end) - wgNow;
                    double targetBe = wNowGlobal + groupLead;
                    double targetEnd = wNowGlobal + groupEndLead;
                    if (!IsFinite(targetBe) ||
                        !IsFinite(targetEnd))
                        continue;
                    double invBe = InvGlobal(
                        targetBe, nowMs, be);
                    double invEnd = InvGlobal(
                        targetEnd, nowMs, end);
                    if (!IsFinite(invBe) ||
                        !IsFinite(invEnd))
                        continue;
                    int beW = (int)Math.Round(invBe);
                    int endW = (int)Math.Round(invEnd);
                    // 非单调曲线上 InvGlobal 可能落到兜底分支（now±60000）。
                    // 反解结果必须真的产生目标距离，否则本帧保留 authored 时间。
                    double verifyStart = WGlobal(beW) - wNowGlobal;
                    double verifyEnd = WGlobal(endW) - wNowGlobal;
                    double verifyTolerance = Math.Max(
                        500.0,
                        Math.Max(
                            Math.Abs(groupLead),
                            Math.Abs(groupEndLead)) * 0.25);
                    if (Math.Abs(verifyStart - groupLead) >
                            verifyTolerance ||
                        Math.Abs(verifyEnd - groupEndLead) >
                            verifyTolerance)
                        continue;
                    // 注意：这里先不写 note+0x18/0x1C。
                    // `_hb` 用 note start 判断“距离不足 1000ms 立即生成”，
                    // 若在 `_hb` 前缀就写 warp 后的短时间，低流速音符会被
                    // 这个 1 秒快速路径提前加入生成列表，表现为远处突然出现。
                    // `_hb` 返回后再由 ApplyVisualFields() 写入渲染时间。
                    // `_IA` 表项 = 渲染真正消费的"音符时间"，**单位是秒**（探针实证：
                    // id=0/be=1000 → 1.0；id=104/be=14000 → 14.0），16 字节/项、按 id 索引、
                    // 基址 = object + 0x20 + index*16。写入 warp 空间的目标时间（秒）；
                    // 先做 sanity（nan/inf/与原时间偏离过大都跳过），防止再次写坏。
                    long id = Marshal.ReadInt64(
                        note + NativeLayoutCatalog.Note.Id);
                    if (id < 0 || id >= iaLength)
                        continue;

                    IntPtr entry = new IntPtr(
                        iaBase.ToInt64() + id *
                        NativeLayoutCatalog.Compiled.WarpEntryStride);
                    long origBits = Marshal.ReadInt64(entry);
                    long orig2Bits = Marshal.ReadInt64(new IntPtr(
                        entry.ToInt64() +
                        NativeLayoutCatalog.Compiled.WarpEntryEnd));
                    double orig = BitConverter.Int64BitsToDouble(origBits);
                    double orig2 = BitConverter.Int64BitsToDouble(orig2Bits);
                    // Native _Kb writes integrated scroll seconds, not raw
                    // authored seconds. Validate in that same coordinate space.
                    bool sane = IsCompiledWindValid(orig, WGlobal(be));
                    bool saneEnd = IsCompiledWindValid(orig2, WGlobal(end));
                    if (!sane || !saneEnd)
                    {
                        if (_iaSkipLogs < 6)
                        {
                            _iaSkipLogs++;
                            ChartExtMod.Log.Warning(
                                "[ChartExt] timing warp: ia entry skipped " +
                                $"id={id} start={orig:F3}s/{be} " +
                                $"end={orig2:F3}s/{end}");
                        }
                        continue;
                    }

                    // A zero-speed fold can collapse several source timestamps
                    // onto the same global time. Preserve a positive visual
                    // duration for holds/skyareas so the native mesh path never
                    // receives an inverted interval (which aborts Track.Update
                    // and briefly removes the whole sky layer).
                    if (endW < beW) endW = beW;
                    if (end > be && endW <= beW) endW = beW + 1;

                    WarpSession session = AcquireSession();
                    session.Side = slot.Side;
                    session.Position = slot.Position;
                    session.Group = slot.Group;
                    session.Type = slot.Type;
                    session.Id = id;
                    session.CompiledOwner = compiledOwner;
                    session.CompileGeneration = compileGeneration;
                    session.OriginalStartMs = be;
                    session.OriginalEndMs = end;
                    session.WarpedStartMs = beW;
                    session.WarpedEndMs = endW;
                    session.OriginalIaStartBits = origBits;
                    session.OriginalIaEndBits = orig2Bits;
                    session.WrittenIaStartBits =
                        BitConverter.DoubleToInt64Bits(targetBe / 1000.0);
                    session.WrittenIaEndBits =
                        BitConverter.DoubleToInt64Bits(targetEnd / 1000.0);
                    session.IaStartWritten = true;
                    session.IaEndWritten = true;
                    session.StartWritten = false;
                    session.EndWritten = false;
                    session.RuntimeLeadWritten = false;
                    session.VisualFieldsApplied = false;
                    _sessionCount++;

                    Marshal.WriteInt64(
                        entry, session.WrittenIaStartBits);
                    Marshal.WriteInt64(
                        new IntPtr(
                            entry.ToInt64() +
                            NativeLayoutCatalog.Compiled.WarpEntryEnd),
                        session.WrittenIaEndBits);
                }
            }
            catch (Exception e)
            {
                if (_errors < 20) { _errors++; ChartExtMod.Log.Error("[ChartExt] timing warp failed: " + e); }
                Restore();
            }
        }

        /// <summary>渲染结束立即还原真实时间字段（判定/结算读到的永远是原值）。</summary>
        internal static void Restore()
        {
            int count = _sessionCount;
            if (count == 0) return;
            try
            {
                bool sameCompiledOwner = TryGetCompiledOwner(
                    out IntPtr currentOwner);
                bool tableReady = false;
                IntPtr iaBase = IntPtr.Zero;
                int iaLength = 0;
                if (sameCompiledOwner)
                {
                    Il2Cppifapp.Game.LogicalNotePlayer player =
                        Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                    IfceRef0008.IfceRef0024 compiled = player?.IfceRef0222;
                    tableReady = compiled != null &&
                        TryResolveWarpTable(
                            compiled, out iaBase, out iaLength);
                }

                for (int i = count - 1; i >= 0; i--)
                {
                    WarpSession session = Sessions[i];
                    bool sameOwner = sameCompiledOwner &&
                        IsSameOwner(
                            session,
                            currentOwner,
                            ChartExtState.CompileGeneration);
                    if (!sameOwner)
                    {
                        LogRestoreSkip(
                            $"owner changed id={session.Id}");
                        continue;
                    }

                    if (TryResolveSessionNote(session, out IntPtr note))
                    {
                        RestoreInt32(
                            note + NativeLayoutCatalog.Note.StartMs,
                            session.WarpedStartMs,
                            session.OriginalStartMs,
                            session.StartWritten,
                            session.Id,
                            "start");
                        RestoreInt32(
                            note + NativeLayoutCatalog.Note.EndMs,
                            session.WarpedEndMs,
                            session.OriginalEndMs,
                            session.EndWritten,
                            session.Id,
                            "end");
                        RestoreInt64(
                            note + NativeLayoutCatalog.Note.RuntimeLead,
                            session.WarpedRuntimeLeadBits,
                            session.OriginalRuntimeLeadBits,
                            session.RuntimeLeadWritten,
                            session.Id,
                            "runtimeLead");
                    }
                    else
                    {
                        LogRestoreSkip(
                            $"slot changed id={session.Id}");
                    }

                    if (!tableReady)
                    {
                        LogRestoreSkip(
                            $"compiled table unavailable id={session.Id}");
                        continue;
                    }
                    if (session.Id < 0 || session.Id >= iaLength)
                    {
                        LogRestoreSkip(
                            $"ia range changed id={session.Id}");
                        continue;
                    }

                    IntPtr entry = new IntPtr(
                        iaBase.ToInt64() + session.Id *
                        NativeLayoutCatalog.Compiled.WarpEntryStride);
                    RestoreInt64(
                        entry,
                        session.WrittenIaStartBits,
                        session.OriginalIaStartBits,
                        session.IaStartWritten,
                        session.Id,
                        "iaStart");
                    RestoreInt64(
                        new IntPtr(
                            entry.ToInt64() +
                            NativeLayoutCatalog.Compiled.WarpEntryEnd),
                        session.WrittenIaEndBits,
                        session.OriginalIaEndBits,
                        session.IaEndWritten,
                        session.Id,
                        "iaEnd");
                }
            }
            catch (Exception e)
            {
                if (_errors < 20) { _errors++; ChartExtMod.Log.Error("[ChartExt] timing restore failed: " + e); }
            }
            finally
            {
                ClearSessions();
            }
        }

        /// <summary>
        /// `_Ib` 编译边界。旧 compiled 对象仍可通过 session owner 校验时先恢复，
        /// 然后推进独立 compile epoch；同一 `_ve` 指针被再次编译时也不会误认领旧事务。
        /// </summary>
        internal static void BeginCompile()
        {
            Restore();
            TimingGroupVisualRuntime.EndCompile();
            GroupSlotWindows.Reset();
            ChartExtState.CompileGeneration++;
            _lastFrame = -1;
            ResetVisualTableCache();
        }

        /// <summary>
        /// 切谱边界：把上一张谱可能尚未还原的 timinggroup 渲染时间写回，
        /// 再丢弃所有临时状态。必须在下一张谱编译/渲染开始前调用，否则
        /// `_IA` 中残留的压缩时间会让新谱部分 note 视觉提前出现。
        /// </summary>
        internal static void ResetForChartSwitch()
        {
            try { Restore(); }
            catch { }
            TimingGroupVisualRuntime.EndCompile();
            GroupSlotWindows.Reset();
            WarpNow.Clear();
            _lastFrame = -1;
            _visualClockPaused = false;
            _visualClockHoldMs = 0.0;
            ResetVisualTableCache();
        }

        /// <summary>
        /// `_hb` 已用真实 note start 完成本帧生成列表筛选后，在进入原版
        /// Track 渲染循环前写入变速后的起止时间与 `_Ee`。这样：
        /// 1. 低流速音符不会命中 `_hb` 的 start&lt;1000ms 快速生成路径；
        /// 2. 位置、hold/skyarea 长度仍按 timinggroup 时间线渲染；
        /// 3. 判定相看到的仍是原始时间，Track.Update 末尾统一还原。
        /// </summary>
        internal static void ApplyVisualFields()
        {
            try
            {
                double nowMs = NowMs();
                if (double.IsNaN(nowMs))
                    return;
                if (!TryGetCompiledOwner(out IntPtr currentOwner))
                    return;
                for (int i = 0; i < _sessionCount; i++)
                {
                    WarpSession session = Sessions[i];
                    if (session.VisualFieldsApplied)
                        continue;
                    if (!IsSameOwner(
                            session,
                            currentOwner,
                            ChartExtState.CompileGeneration))
                        continue;
                    if (!TryResolveSessionNote(session, out IntPtr note))
                        continue;

                    // The spawn clock is still needed by _hb for the following slots.
                    // A hidden tap, however, has no native mesh consuming these fields.
                    if (session.Type == 1 && !ChartExtState.BombIds.Contains(session.Id) &&
                        Marshal.ReadInt32(note + NativeLayoutCatalog.Note.Type) == 6)
                        continue;

                    session.OriginalRuntimeLeadBits =
                        Marshal.ReadInt64(
                            note +
                            NativeLayoutCatalog.Note.RuntimeLead);
                    session.WarpedRuntimeLeadBits =
                        BitConverter.DoubleToInt64Bits(
                            session.WarpedStartMs - nowMs);
                    session.StartWritten = true;
                    Marshal.WriteInt32(
                        note + NativeLayoutCatalog.Note.StartMs,
                        session.WarpedStartMs);
                    session.EndWritten = true;
                    Marshal.WriteInt32(
                        note + NativeLayoutCatalog.Note.EndMs,
                        session.WarpedEndMs);
                    session.RuntimeLeadWritten = true;
                    Marshal.WriteInt64(
                        note + NativeLayoutCatalog.Note.RuntimeLead,
                        session.WarpedRuntimeLeadBits);
                    session.VisualFieldsApplied = true;
                }
            }
            catch (Exception e)
            {
                if (_errors < 20)
                {
                    _errors++;
                    ChartExtMod.Log.Error("[ChartExt] timing visual fields failed: " +
                                          e.Message);
                }
                Restore();
            }
        }

        private static WarpSession AcquireSession()
        {
            if (_sessionCount == Sessions.Count)
                Sessions.Add(new WarpSession());
            return Sessions[_sessionCount];
        }

        private static void ClearSessions()
        {
            _sessionCount = 0;
        }

        private static bool TryResolveSlotNote(
            ChartExtState.GroupSlot slot, out IntPtr note)
        {
            note = IntPtr.Zero;
            if (slot == null)
                return false;
            IntPtr basePtr = NativeNoteSlotTable.SlotBase(slot.Side);
            if (basePtr == IntPtr.Zero)
                return false;
            note = basePtr +
                slot.Position * NativeLayoutCatalog.NoteStride;
            return true;
        }

        /// <summary>
        /// Check generation and live id here. Write transactions also check
        /// the compiled owner once for their entire batch. Callers that
        /// temporarily flip the visual type may also accept the already-flipped
        /// state so the operation remains idempotent.
        /// </summary>
        internal static bool TryResolveGroupedSlot(
            ChartExtState.GroupSlot slot,
            out IntPtr note,
            out int currentType,
            bool allowVisualType)
        {
            note = IntPtr.Zero;
            currentType = 0;
            if (slot == null || slot.CompileGeneration != ChartExtState.CompileGeneration)
                return false;
            IntPtr basePtr = NativeNoteSlotTable.SlotBase(slot.Side);
            if (basePtr == IntPtr.Zero)
                return false;
            IntPtr candidate = basePtr +
                slot.Position * NativeLayoutCatalog.NoteStride;
            if (Marshal.ReadInt64(candidate + NativeLayoutCatalog.Note.Id) != slot.Id)
                return false;
            currentType = Marshal.ReadInt32(
                candidate + NativeLayoutCatalog.Note.Type);
            if (currentType != slot.Type &&
                !(allowVisualType && currentType == 6))
                return false;
            note = candidate;
            return true;
        }

        internal static bool HasCurrentCompiledIdentity(
            IntPtr expectedOwner,
            int expectedCompileGeneration)
        {
            return expectedOwner != IntPtr.Zero &&
                   expectedCompileGeneration ==
                   ChartExtState.CompileGeneration &&
                   TryGetCompiledOwner(out IntPtr currentOwner) &&
                   currentOwner == expectedOwner;
        }

        private static bool TryResolveSessionNote(
            WarpSession session, out IntPtr note)
        {
            note = IntPtr.Zero;
            IntPtr basePtr = NativeNoteSlotTable.SlotBase(session.Side);
            if (basePtr == IntPtr.Zero)
                return false;
            IntPtr candidate = basePtr +
                session.Position * NativeLayoutCatalog.NoteStride;
            long currentId = Marshal.ReadInt64(
                candidate + NativeLayoutCatalog.Note.Id);
            if (!IsSameSlotIdentity(session.Id, currentId))
                return false;
            note = candidate;
            return true;
        }

        private static bool TryGetCompiledOwner(out IntPtr owner)
        {
            owner = IntPtr.Zero;
            try
            {
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                if (player == null || player.Pointer == IntPtr.Zero)
                    return false;
                IfceRef0008.IfceRef0024 compiled = player.IfceRef0222;
                if (compiled == null || compiled.Pointer == IntPtr.Zero)
                    return false;
                owner = compiled.Pointer;
                return true;
            }
            catch
            {
                owner = IntPtr.Zero;
                return false;
            }
        }

        internal static bool TryResolveWarpTable(
            IfceRef0008.IfceRef0024 compiled,
            out IntPtr iaBase,
            out int iaLength)
        {
            iaBase = IntPtr.Zero;
            iaLength = 0;
            if (compiled == null || compiled.Pointer == IntPtr.Zero)
                return false;
            try
            {
                IntPtr tableObj = Marshal.ReadIntPtr(
                    compiled.Pointer +
                    NativeLayoutCatalog.Compiled.WarpMemoryObject);
                int tableIndex = Marshal.ReadInt32(
                    compiled.Pointer +
                    NativeLayoutCatalog.Compiled.WarpMemoryIndex);
                iaLength = Marshal.ReadInt32(
                    compiled.Pointer +
                    NativeLayoutCatalog.Compiled.WarpMemoryLength);
                if (tableObj == IntPtr.Zero ||
                    tableIndex < 0 ||
                    iaLength < 0)
                {
                    iaLength = 0;
                    return false;
                }
                int capacity = Marshal.ReadInt32(
                    tableObj + NativeLayoutCatalog.ArrayLengthOffset);
                if ((long)tableIndex + iaLength > capacity)
                {
                    iaLength = 0;
                    return false;
                }
                iaBase = new IntPtr(
                    tableObj.ToInt64() +
                    NativeLayoutCatalog.ArrayDataOffset +
                    (long)tableIndex *
                    NativeLayoutCatalog.Compiled.WarpEntryStride);
                return true;
            }
            catch
            {
                iaBase = IntPtr.Zero;
                iaLength = 0;
                return false;
            }
        }

        private static void RestoreInt32(
            IntPtr address,
            int writtenValue,
            int originalValue,
            bool wasWritten,
            long id,
            string field)
        {
            if (!wasWritten) return;
            if (!ValueStillOwned(
                    Marshal.ReadInt32(address),
                    writtenValue,
                    wasWritten))
            {
                LogRestoreSkip(
                    $"{field} changed id={id}");
                return;
            }
            Marshal.WriteInt32(address, originalValue);
        }

        private static void RestoreInt64(
            IntPtr address,
            long writtenValue,
            long originalValue,
            bool wasWritten,
            long id,
            string field)
        {
            if (!wasWritten) return;
            if (!ValueStillOwned(
                    Marshal.ReadInt64(address),
                    writtenValue,
                    wasWritten))
            {
                LogRestoreSkip(
                    $"{field} changed id={id}");
                return;
            }
            Marshal.WriteInt64(address, originalValue);
        }

        private static bool IsSameSlotIdentity(
            long expectedId, long currentId)
        {
            return expectedId == currentId;
        }

        private static bool IsSameOwner(
            WarpSession session,
            IntPtr currentOwner,
            int currentCompileGeneration)
        {
            return session.CompiledOwner == currentOwner &&
                   session.CompileGeneration ==
                   currentCompileGeneration;
        }

        private static bool ValueStillOwned(
            long currentValue,
            long writtenValue,
            bool wasWritten)
        {
            return wasWritten &&
                   currentValue == writtenValue;
        }

        private static void LogRestoreSkip(string detail)
        {
            if (_restoreSkipLogs >= 12) return;
            _restoreSkipLogs++;
            ChartExtMod.Log.Warning(
                "[ChartExt] timing restore skipped: " + detail);
        }

        private static double NowMs()
        {
            IfceRef0010.IfceRef0026 judge = Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
            if (judge == null || judge.Pointer == IntPtr.Zero) return double.NaN;
#if LAYER_CANVAS
            double raw = judge.IfceRef0405 * 1000.0;
#else
            double raw = judge.IfceRef0084 * 1000.0;
#endif
            bool gameplay = (byte)IfceRef0010.IfceRef0026.IfceRef0001 == 2;
            bool pauseLayerActive = IsPauseLayerActive();
            if (ShouldHoldVisualClock(
                    gameplay,
                    pauseLayerActive))
            {
                if (!_visualClockPaused)
                {
                    _visualClockPaused = true;
                    _visualClockHoldMs = raw;
                }
                return _visualClockHoldMs;
            }
            _visualClockPaused = false;
            return raw;
        }

        /// <summary>
        /// Freeze every timing-group consumer until both gameplay has resumed
        /// and the pause layer has closed. Holding only on the gameplay state
        /// lets native and independent visuals advance during the resume fade.
        /// </summary>
        internal static bool ShouldHoldVisualClock(
            bool gameplay,
            bool pauseLayerActive)
        {
            return !gameplay || pauseLayerActive;
        }

        internal static double CurrentMs() => _presentationPreview?.PresentationMs ?? NowMs();

        internal static double LiveMs() => NowMs();

        internal static double RawPresentationTime(double liveMs) =>
            _presentationPreview?.PresentationMs ?? liveMs;

        internal static bool? PreviewGroupHidden(int group) => _presentationPreview?.IsGroupHidden(group, _presentationPreview.PresentationMs);

        internal static void SetPresentationPreview(ReplaySeekPreview preview) => _presentationPreview = preview;

        internal static bool IsVisualClockPaused =>
            _visualClockPaused;

        /// <summary>
        /// The pause layer remains active during the resume transition. Mod
        /// visuals must hold their last pose until control returns to gameplay.
        /// </summary>
        internal static bool IsPauseLayerActive()
        {
            try
            {
                var scene =
                    Il2Cppifapp.Game.Scenes.GameScene.IfceRef0034;
                if (scene == null ||
                    scene.Pointer == IntPtr.Zero)
                    return false;
                var pause = scene.pauseLayer;
                return pause != null &&
                       pause.Pointer != IntPtr.Zero &&
                       pause.gameObject != null &&
                       pause.gameObject.activeSelf;
            }
            catch
            {
                return false;
            }
        }

        internal static bool IsResumeTransition()
        {
            return (byte)IfceRef0010.IfceRef0026.IfceRef0001 == 2 &&
                   IsPauseLayerActive();
        }

        /// <summary>
        /// Conservative noClip tail length derived from the current track
        /// scale. Two visible track lengths are enough for the independent
        /// object to pass behind the camera without using a fixed 2s/3s cull.
        /// </summary>
        internal static double NoClipTailMs()
        {
            Il2Cppifapp.Game.Scenes.Game.Track track =
                Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
            if (track == null || track.Pointer == IntPtr.Zero)
                return 8000.0;
            double speed = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    track.Pointer + NativeLayoutCatalog.Track.DepthFactor));
            if (double.IsNaN(speed) || double.IsInfinity(speed))
                return 8000.0;
            double magnitude = Math.Abs(speed);
            if (magnitude < 1e-4)
                return 120000.0;
            return Math.Min(120000.0, 8000.0 / magnitude);
        }

        internal static double DebugWGroup(int group, double t) => WGroup(group, t);

        /// <summary>
        /// 长条区间内是否存在负流速段（含进入区间时已生效的负流速）。
        /// </summary>
        internal static bool HasNegativeSegment(
            int group, double startMs, double endMs)
        {
            EnsureCurves();
            SpeedCurve curve;
            if (group > 0)
            {
                if (!GroupCurves.TryGetValue(group, out curve))
                    return false;
            }
            else
            {
                curve = _globalCurve;
            }
            return curve != null &&
                   curve.HasNegativeInRange(startMs, endMs);
        }

        internal static bool HasSpeedChange(
            int group, double startMs, double endMs)
        {
            EnsureCurves();
            SpeedCurve curve;
            if (group > 0)
            {
                if (!GroupCurves.TryGetValue(group, out curve))
                    return false;
            }
            else
            {
                curve = _globalCurve;
            }
            return curve != null &&
                   curve.HasSpeedChangeInRange(startMs, endMs);
        }

        /// <summary>
        /// L2：一个组的独立时间线快照（组号 / 起点 / 当前速度 / 当前 BPM）。
        /// 组时间线只在 [Origin, ∞) 有定义；不持有全局时间线引用。
        /// </summary>
        internal readonly struct GroupTimeline
        {
            internal readonly int Group;
            internal readonly double OriginMs;
            internal readonly double Speed;
            internal readonly double Bpm;

            internal GroupTimeline(
                int group, double originMs, double speed, double bpm)
            {
                Group = group;
                OriginMs = originMs;
                Speed = speed;
                Bpm = bpm;
            }
        }

        internal static double GroupOrigin(int group)
        {
            return ChartExtState.GroupOrigins.TryGetValue(
                group, out double origin)
                ? origin
                : 0.0;
        }

        internal static GroupTimeline QueryGroup(int group, double t)
        {
            return new GroupTimeline(
                group,
                GroupOrigin(group),
                SpeedAt(group, t),
                GroupBpmAt(group, t));
        }

        /// <summary>
        /// 指定时间点的流速倍率（用于“note 自身速度”语义）。
        /// </summary>
        internal static double SpeedAt(int group, double t)
        {
            if (t < 0.0) t = 0.0;
            EnsureCurves();
            SpeedCurve curve;
            if (group > 0)
            {
                if (!GroupCurves.TryGetValue(group, out curve))
                    return 1.0;
            }
            else
            {
                curve = _globalCurve;
            }
            return curve != null ? curve.MultiplierAt(t) : 1.0;
        }

        /// <summary>该计时组在原始谱面时间 t 的视觉时间 W_g(t)。
        /// group=0 表示全局时间线。</summary>
        internal static double VisualTimeMs(int group, double t)
        {
            return group > 0 ? WGroup(group, t) : WGlobal(t);
        }

        /// <summary>
        /// 该组时间线在 now 之后、音符 be 之前是否先越过 W(be) 再折返。
        /// 成立时音符会提前过线，独立视觉应只在“速度为负且位于近侧”时显示。
        /// </summary>
        internal static bool CrossesBackAfter(
            int group, double now, double be)
        {
            EnsureCurves();
            if (group > 0 &&
                GroupCurves.TryGetValue(group, out SpeedCurve curve))
                return curve.CrossesBackAfter(now, be);
            return _globalCurve != null &&
                   _globalCurve.CrossesBackAfter(now, be);
        }

        /// <summary>
        /// Projects a timing-group visual interval into the native global-time
        /// coordinates used by Track.Update. This is the same transformation
        /// as ApplyWarp(), but performed without mutating native note fields.
        /// It prevents a group speed near 1.0 from being multiplied by the
        /// global track speed a second time.
        /// Negative/equal spans are preserved for independent line visuals;
        /// callers decide how to render them.
        /// </summary>
        internal static bool TryGetNativeVisualTiming(
            int group,
            double nowMs,
            double startMs,
            double endMs,
            out double visualNow,
            out double visualStart,
            out double visualEnd)
        {
            if (group == 0)
            {
                visualNow = nowMs;
                visualStart = startMs;
                visualEnd = endMs;
            }
            else
            {
                EnsureCurves();
                double groupNow = WGroup(group, nowMs);
                double globalNow = WGlobal(nowMs);
                double startLead = WGroup(group, startMs) - groupNow;
                double endLead = WGroup(group, endMs) - groupNow;
                visualNow = nowMs;
                double invStart = InvGlobal(
                    globalNow + startLead, nowMs, startMs);
                double invEnd = InvGlobal(
                    globalNow + endLead, nowMs, endMs);
                if (!IsFinite(invStart) ||
                    !IsFinite(invEnd))
                {
                    visualStart = 0.0;
                    visualEnd = 0.0;
                    return false;
                }
                visualStart = invStart;
                visualEnd = invEnd;
            }
            return IsFinite(visualNow) &&
                   IsFinite(visualStart) &&
                   IsFinite(visualEnd);
        }

        /// <summary>
        /// Reads the compiled per-note render times consumed by Track.Update.
        /// The values are integrated scroll-time seconds and are the coordinate
        /// source used by native Flick placement. They must not be treated as
        /// raw authored milliseconds. The Mod's visual transform consumes this
        /// scroll-time coordinate directly. They must not be replaced with _Ee,
        /// which is an asynchronously populated cache.
        /// </summary>
        internal static bool TryGetCompiledVisualTimes(
            long id,
            double expectedStartMs,
            double expectedEndMs,
            out double startMs,
            out double endMs)
        {
            startMs = 0.0;
            endMs = 0.0;
            if (id < 0 || !EnsureCompiledVisualTable())
                return false;
            try
            {
                if (id >= _visualTableLength)
                    return false;
                IntPtr entry = new IntPtr(
                    _visualTableBase.ToInt64() +
                    id * NativeLayoutCatalog.Compiled.WarpEntryStride);
                startMs = BitConverter.Int64BitsToDouble(
                    Marshal.ReadInt64(entry)) * 1000.0;
                endMs = BitConverter.Int64BitsToDouble(
                    Marshal.ReadInt64(new IntPtr(
                        entry.ToInt64() +
                        NativeLayoutCatalog.Compiled.WarpEntryEnd))) *
                    1000.0;
                // This fallback reads the global compiled coordinates. A
                // zero-speed section may validly integrate to zero, and a
                // negative-speed section may reverse the endpoint order.
                return IsCompiledWindValid(startMs / 1000.0, WGlobal(expectedStartMs)) &&
                       IsCompiledWindValid(endMs / 1000.0, WGlobal(expectedEndMs));
            }
            catch
            {
                startMs = 0.0;
                endMs = 0.0;
                return false;
            }
        }

        private static bool EnsureCompiledVisualTable()
        {
            int generation = ChartExtState.CompileGeneration;
            if (!TryGetCompiledOwner(out IntPtr owner))
            {
                ResetVisualTableCache();
                return false;
            }
            if (_visualTableCompileGeneration == generation && _visualTableOwner == owner)
                return _visualTableReady;
            _visualTableCompileGeneration = generation;
            _visualTableBase = IntPtr.Zero;
            _visualTableLength = 0;
            _visualTableReady = false;
            _visualTableOwner = owner;
            try
            {
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                IfceRef0008.IfceRef0024 compiled = player?.IfceRef0222;
                if (compiled == null ||
                    compiled.Pointer != owner ||
                    !TryResolveWarpTable(
                        compiled,
                        out _visualTableBase,
                        out _visualTableLength))
                    return false;
                _visualTableReady = true;
                return true;
            }
            catch
            {
                _visualTableBase = IntPtr.Zero;
                _visualTableLength = 0;
                return false;
            }
        }

        private static void ResetVisualTableCache()
        {
            _visualTableCompileGeneration = -1;
            _visualTableOwner = IntPtr.Zero;
            _visualTableBase = IntPtr.Zero;
            _visualTableLength = 0;
            _visualTableReady = false;
        }

        // Native multipliers are floats accumulated in double precision.
        // Permit rounding at that precision, never raw-vs-integral distance.
        internal static bool IsCompiledWindValid(double seconds, double expectedMs)
        {
            double actualMs = seconds * 1000.0;
            if (!IsFinite(actualMs) || !IsFinite(expectedMs)) return false;
            double tolerance = Math.Max(1.0, Math.Abs(expectedMs) * 1e-6);
            return Math.Abs(actualMs - expectedMs) <= tolerance;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) &&
                   !double.IsInfinity(value);
        }

        private static void EnsureCurves()
        {
            int generation = ChartExtState.ChartGeneration;
            int globalEvents = ChartExtState.SpeedEvents.Count;
            int groupEvents = ChartExtState.GroupSpeeds.Count;
            if (_curveGeneration == generation &&
                _curveGlobalEvents == globalEvents &&
                _curveGroupEvents == groupEvents)
                return;

            var global =
                new List<(double Time, double Mult, int Order)>(
                    globalEvents);
            for (int i = 0; i < globalEvents; i++)
            {
                ChartExtState.SpeedEvent item = ChartExtState.SpeedEvents[i];
                global.Add((
                    item.TimeMs,
                    item.Mult,
                    item.SourceOrder));
            }
            _globalCurve = new SpeedCurve();
            _globalCurve.Build(global);

            GroupCurves.Clear();
            GroupBpmSteps.Clear();
            var speedBuckets =
                new Dictionary<int, List<(double Time, double Mult, int Order)>>();
            var bpmBuckets =
                new Dictionary<int, List<(double Time, double Bpm)>>();
            for (int i = 0; i < groupEvents; i++)
            {
                ChartExtState.GroupSpeed item = ChartExtState.GroupSpeeds[i];
                if (!speedBuckets.TryGetValue(
                        item.Group,
                        out List<(double Time, double Mult, int Order)> events))
                {
                    events = new List<(double Time, double Mult, int Order)>();
                    speedBuckets[item.Group] = events;
                }
                events.Add((
                    item.TimeMs, item.Mult, item.SourceOrder));
                if (item.Bpm > 0.0 &&
                    !double.IsNaN(item.Bpm) &&
                    !double.IsInfinity(item.Bpm))
                {
                    if (!bpmBuckets.TryGetValue(
                            item.Group,
                            out List<(double Time, double Bpm)> bpmSteps))
                    {
                        bpmSteps = new List<(double Time, double Bpm)>();
                        bpmBuckets[item.Group] = bpmSteps;
                    }
                    bpmSteps.Add((item.TimeMs, item.Bpm));
                }
            }
            foreach (var pair in speedBuckets)
            {
                var curve = new SpeedCurve();
                curve.Build(pair.Value, true);
                GroupCurves[pair.Key] = curve;
            }
            foreach (var pair in bpmBuckets)
                GroupBpmSteps[pair.Key] = pair.Value;
            _curveGeneration = generation;
            _curveGlobalEvents = globalEvents;
            _curveGroupEvents = groupEvents;
        }

        /// <summary>
        /// 该计时组在原始谱面时间 t 的组 BPM（阶梯，取最后一条不晚于 t 的
        /// 组 BPM 事件）。返回 0 表示谱面未指定，调用方应回落到 chart 基础 BPM。
        /// 仅供长音符 record 密度使用；不改变判定与视觉。
        /// </summary>
        internal static double GroupBpmAt(int group, double t)
        {
            if (group <= 0)
                return 0.0;
            EnsureCurves();
            if (!GroupBpmSteps.TryGetValue(
                    group, out List<(double Time, double Bpm)> steps) ||
                steps == null || steps.Count == 0)
                return 0.0;
            double result = 0.0;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Time > t)
                    break;
                result = steps[i].Bpm;
            }
            return result;
        }

        internal static void AppendVisualBreakpoints(int group, double start, double end, List<double> output)
        {
            EnsureCurves();
            if (start < 0.0 && end > 0.0) output.Add(0.0);
            if (group == 0) _globalCurve.AppendBreakpoints(start, end, output);
            else if (GroupCurves.TryGetValue(group, out SpeedCurve curve))
                curve.AppendBreakpoints(start, end, output);
        }

        private static double WGlobal(double t)
        {
            EnsureCurves();
            return _globalCurve.Evaluate(t);
        }

        private static double WGroup(int group, double t)
        {
            // Chart speed events are authored on the chart timeline, whose origin is 0.
            // `judge._c` is negative during the pre-roll. Applying the default 1.0 there
            // makes a group whose first event is `track(0, x)` run at 1.0 until the
            // countdown reaches zero, then visibly snap to x. Keep the group timeline at
            // its initial value during pre-roll; this is visual-only and never changes
            // note/judgement timestamps.
            if (t < 0.0) t = 0.0;
            EnsureCurves();
            return GroupCurves.TryGetValue(group, out SpeedCurve curve)
                ? curve.Evaluate(t)
                : t;
        }

        /// <summary>
        /// Invert the global scroll timeline exactly on its piecewise-linear
        /// speed segments. The old fixed 481-point table sampled every 250 ms;
        /// Outliers changes track() every ~19 ms, so interpolation produced up
        /// to tens of milliseconds of visual error and left SkyArea tails after
        /// their native lifetime.
        /// </summary>
        private static double InvGlobal(
            double target, double nowMs) =>
            InvGlobal(target, nowMs, nowMs);

        private static double InvGlobal(
            double target, double nowMs, double expectedMs)
        {
            EnsureCurves();
            if (_globalCurve.AllPositive)
            {
                double candidate = _globalCurve.Inverse(target);
                return IsFinite(candidate)
                    ? candidate
                    : double.NaN;
            }
            return _globalCurve.TryInverseNear(
                target, expectedMs, nowMs, out double result)
                ? result
                : double.NaN;
        }

        /// <summary>
        /// 把全局视觉时间换算回原生 note 字段使用的原始时间。
        /// </summary>
        internal static double GlobalTimeFor(
            double target, double nowMs) =>
            InvGlobal(target, nowMs);

        private static double InvGlobalSlow(double target, double nowMs)
        {
            const double half = 60000.0;
            const double tolerance = 1e-7;
            double begin = nowMs - half;
            double end = nowMs + half;
            List<ChartExtState.SpeedEvent> events =
                ChartExtState.SpeedEvents;

            double multiplier = 1.0;
            int eventIndex = 0;
            while (eventIndex < events.Count &&
                   events[eventIndex].TimeMs <= begin)
            {
                multiplier = events[eventIndex].Mult;
                eventIndex++;
            }

            double segmentStart = begin;
            double wStart = WGlobal(begin);
            double wNow = WGlobal(nowMs);
            bool forward = target > wNow;
            double best = double.NaN;
            double bestDistance = double.PositiveInfinity;

            for (; eventIndex < events.Count; eventIndex++)
            {
                double segmentEnd = events[eventIndex].TimeMs;
                if (segmentEnd >= end) break;
                if (segmentEnd <= segmentStart)
                {
                    multiplier = events[eventIndex].Mult;
                    continue;
                }

                double wEnd = wStart +
                              multiplier * (segmentEnd - segmentStart);
                ConsiderInverseSegment(
                    segmentStart, segmentEnd, wStart, wEnd,
                    target, nowMs, tolerance, forward,
                    ref best, ref bestDistance);

                segmentStart = segmentEnd;
                wStart = wEnd;
                multiplier = events[eventIndex].Mult;
            }

            if (segmentStart < end)
            {
                double wEnd = wStart +
                              multiplier * (end - segmentStart);
                ConsiderInverseSegment(
                    segmentStart, end, wStart, wEnd,
                    target, nowMs, tolerance, forward,
                    ref best, ref bestDistance);
            }

            if (!double.IsNaN(best)) return best;

            double wBegin = WGlobal(begin);
            double wFinish = WGlobal(end);
            return Math.Abs(target - wBegin) <
                   Math.Abs(target - wFinish)
                ? begin
                : end;
        }

        private static void ConsiderInverseSegment(
            double start, double end, double wStart, double wEnd,
            double target, double nowMs, double tolerance, bool forward,
            ref double best, ref double bestDistance)
        {
            double lo = Math.Min(wStart, wEnd) - tolerance;
            double hi = Math.Max(wStart, wEnd) + tolerance;
            if (target < lo || target > hi) return;

            double candidate;
            double span = wEnd - wStart;
            if (Math.Abs(span) < tolerance)
            {
                candidate = Math.Max(start, Math.Min(nowMs, end));
            }
            else
            {
                candidate = start +
                            (target - wStart) * (end - start) / span;
                candidate = Math.Max(start, Math.Min(candidate, end));
            }

            // 非单调曲线上同一个视觉时间可能有多个解；只接受与目标方向
            // 一致的那一支，避免把未来的音符反解到 now 之前（视觉提前）。
            if (forward && candidate < nowMs) return;
            if (!forward && candidate > nowMs) return;

            double distance = Math.Abs(candidate - nowMs);
            if (distance >= bestDistance) return;
            best = candidate;
            bestDistance = distance;
        }
    }
}
