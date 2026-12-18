using System;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    // An authenticated source receives one receipt per returned _Oz call.
    // These are consumer states. The device event that caused the call is not
    // encoded here, and a call does not imply a judgment was produced.
    internal interface IReplayNativeInputReceiptSink
    {
        bool BeforeJudge(IfceRef0010.IfceRef0026 judge, double chartTimeMs);
        void ObserveFrameEnd();
        void ObserveJudgeInput(in ReplayNativeInputReceipt receipt);
    }

    internal readonly record struct ReplayNativeInputReceipt(double ChartTimeMs, double EvaluationTimeSeconds,
        double GroundClockSeconds,
        ReplayNativeInputState Before, ReplayNativeInputState After)
    {
        internal uint ConsumedPresses => After.Consumed & ~Before.Consumed & Before.Pressed;
    }

    internal readonly record struct ReplayNativeInputState(uint Pressed, uint Held, uint Consumed,
        ReplayGroundEventTimes LastInputSeconds, float RawCursor, float SkyCursor, float PositiveDirectionSum,
        float NegativeDirectionSum);

    internal readonly record struct ReplayGroundEventTimes(double Lane0, double Lane1, double Lane2,
        double Lane3, double Lane4, double Lane5)
    {
        internal double At(int lane) => lane switch
        {
            0 => Lane0,
            1 => Lane1,
            2 => Lane2,
            3 => Lane3,
            4 => Lane4,
            5 => Lane5,
            _ => throw new ArgumentOutOfRangeException(nameof(lane))
        };
    }

    internal static class ReplayNativeGroundReceipt
    {
        private const int GroundLanes = 6;

#if LAYER_CANVAS
        private const int PositiveDirectionOffset = 0x90;
        private const int NegativeDirectionOffset = 0x88;
#else
        // Same-generation dump and _Mz/_Oz: _sEA receives positive motion,
        // _SEA receives negative motion, each _TD caps its accumulated window.
        private const int PositiveDirectionOffset = 0x88;
        private const int NegativeDirectionOffset = 0x90;
#endif
        private const int DirectionSumOffset = 0x18;

        internal readonly record struct Probe(ReplayPlayerCapture Owner, IntPtr InputArray,
            IntPtr PositiveDirection, IntPtr NegativeDirection, double ChartTimeMs, double EvaluationTimeSeconds,
            double GroundClockSeconds, ReplayNativeInputState Before);

        internal static bool SupportsCurrentProfile()
        {
            var profile = BuildProfile.Current;
            return profile.CoreAbiValidated && profile.Supports(NativeCapability.NativeRead) &&
                profile.SupportsFeature(VerifiedFeature.ReplayNativeGroundReceipt) &&
                NativePatchTargetResolver.IsAvailable("judgeOz");
        }

        internal static Probe BeforeJudge(IfceRef0010.IfceRef0026 judge, double evaluationTimeSeconds)
        {
            ReplayPlayerCapture capture = null;
            try
            {
                if (!ReplayPlayerCapture.TryGetNativeInputReceiptSink(judge?.Pointer ?? IntPtr.Zero,
                    out capture, out var sink))
                    return default;

#if LAYER_CANVAS
                double chartTimeMs = judge.IfceRef0405 * 1000.0;
#else
                double chartTimeMs = judge.IfceRef0084 * 1000.0;
#endif
                double groundClockSeconds = IfceRef0004.IfceRef0203.IfceRef0041;
                if (!double.IsFinite(evaluationTimeSeconds) || !double.IsFinite(chartTimeMs) ||
                    !double.IsFinite(groundClockSeconds) ||
                    !TryReadState(judge.Pointer, out var array, out var positive, out var negative, out var before))
                {
                    capture.Reject("before-clock-or-state");
                    capture.Abort();
                    return default;
                }

                capture.Diagnostics?.Evaluation(chartTimeMs);
                return sink.BeforeJudge(judge, chartTimeMs)
                    ? new Probe(capture, array, positive, negative, chartTimeMs, evaluationTimeSeconds,
                        groundClockSeconds, before)
                    : default;
            }
            catch (Exception error)
            {
                Abort(capture, error);
                return default;
            }
        }

        internal static void AfterJudge(IfceRef0010.IfceRef0026 judge, in Probe probe)
        {
            if (probe.Owner == null)
                return;

            try
            {
                if (!ReplayPlayerCapture.TryGetNativeInputReceiptSink(judge?.Pointer ?? IntPtr.Zero,
                        out var capture, out var sink) || !ReferenceEquals(capture, probe.Owner))
                {
                    probe.Owner.Reject("after-owner");
                    probe.Owner.Abort();
                    return;
                }

                bool valid = TryReadState(judge.Pointer, out var array, out var positive, out var negative, out var after);
                if (!valid || array != probe.InputArray || positive != probe.PositiveDirection ||
                    negative != probe.NegativeDirection || after.Pressed != probe.Before.Pressed ||
                    after.Held != probe.Before.Held)
                {
                    capture.Reject(!valid ? "after-read" : array != probe.InputArray ? "input-array" :
                        positive != probe.PositiveDirection || negative != probe.NegativeDirection ? "direction-array" :
                        after.Pressed != probe.Before.Pressed ? "pressed-changed" :
                        after.Held != probe.Before.Held ? "held-changed" : "after-state");
                    capture.Abort();
                    return;
                }

                var receipt = new ReplayNativeInputReceipt(probe.ChartTimeMs, probe.EvaluationTimeSeconds,
                    probe.GroundClockSeconds, probe.Before, after);
                capture.ObserveVersionTwo(receipt);
                sink.ObserveJudgeInput(receipt);
            }
            catch (Exception error)
            {
                Abort(probe.Owner, error);
            }
        }

        private static bool TryReadState(IntPtr judge, out IntPtr array, out IntPtr positive, out IntPtr negative,
            out ReplayNativeInputState state)
        {
            state = default;
            array = Marshal.ReadIntPtr(judge, NativeLayoutCatalog.SkyJudge.InputStates);
            positive = Marshal.ReadIntPtr(judge, PositiveDirectionOffset);
            negative = Marshal.ReadIntPtr(judge, NegativeDirectionOffset);
            if (array == IntPtr.Zero || positive == IntPtr.Zero || negative == IntPtr.Zero ||
                Marshal.ReadInt32(array, NativeLayoutCatalog.ArrayLengthOffset) < GroundLanes)
                return false;

            float cursor = ReadSingle(judge, NativeLayoutCatalog.SkyJudge.CursorX);
            float rawCursor = ReadSingle(judge, NativeLayoutCatalog.SkyJudge.CursorRaw);
            float positiveSum = ReadSingle(positive, DirectionSumOffset);
            float negativeSum = ReadSingle(negative, DirectionSumOffset);
            if (!float.IsFinite(cursor) || !float.IsFinite(rawCursor) || !float.IsFinite(positiveSum) || !float.IsFinite(negativeSum))
                return false;

            uint pressed = 0, held = 0, consumed = 0;
            Span<double> times = stackalloc double[GroundLanes];
            for (int lane = 0; lane < GroundLanes; lane++)
            {
                IntPtr slot = array + NativeLayoutCatalog.ArrayDataOffset + lane * NativeLayoutCatalog.SkyJudge.InputStateStride;
                uint bit = 1u << lane;
                if (Marshal.ReadByte(slot, NativeLayoutCatalog.SkyJudge.InputPressed) != 0)
                    pressed |= bit;
                if (Marshal.ReadByte(slot, NativeLayoutCatalog.SkyJudge.InputHeld) != 0)
                    held |= bit;
                if (Marshal.ReadByte(slot, NativeLayoutCatalog.SkyJudge.InputConsumed) != 0)
                    consumed |= bit;

                times[lane] = BitConverter.Int64BitsToDouble(
                    Marshal.ReadInt64(slot, NativeLayoutCatalog.SkyJudge.InputLastInput));
                if (!double.IsFinite(times[lane]))
                    return false;
            }

            var eventTimes = new ReplayGroundEventTimes(times[0], times[1], times[2], times[3], times[4], times[5]);
            state = new ReplayNativeInputState(pressed, held, consumed, eventTimes, rawCursor, cursor, positiveSum, negativeSum);
            return true;
        }

        private static float ReadSingle(IntPtr owner, int offset) =>
            BitConverter.Int32BitsToSingle(Marshal.ReadInt32(owner, offset));

        private static void Abort(ReplayPlayerCapture capture, Exception error)
        {
            capture?.Reject("receipt-exception");
            capture?.Abort();
            ChartExtMod.Log.Warning("[Replay] Input consumption observation closed: " + error.Message);
        }
    }
}
