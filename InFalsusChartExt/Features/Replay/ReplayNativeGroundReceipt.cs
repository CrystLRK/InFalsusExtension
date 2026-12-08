using System;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    // An authenticated source receives one receipt per returned _Oz call.
    // These are consumer states. The device event that caused the call is not
    // encoded here, and a call does not imply a judgment was produced.
    internal interface IReplayNativeInputReceiptSink
    {
        void ObserveJudgeInput(in ReplayNativeInputReceipt receipt);
    }

    internal readonly record struct ReplayNativeInputReceipt(double ChartTimeMs, double EvaluationTimeSeconds,
        ReplayNativeInputState Before, ReplayNativeInputState After)
    {
        internal uint ConsumedPresses => After.Consumed & ~Before.Consumed & Before.Pressed;
    }

    internal readonly record struct ReplayNativeInputState(uint Pressed, uint Held, uint Consumed,
        ReplayGroundEventTimes LastInputSeconds, float SkyCursor, float PositiveDirectionSum, float NegativeDirectionSum);

    internal readonly record struct ReplayGroundEventTimes(double Lane0, double Lane1, double Lane2,
        double Lane3, double Lane4, double Lane5);

    internal static class ReplayNativeGroundReceipt
    {
        private const int GroundLanes = 6;
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";

        // Same-generation dump and _Mz/_Oz: _sEA receives positive motion,
        // _SEA receives negative motion, each _TD caps its accumulated window.
        private const int PositiveDirectionOffset = 0x88;
        private const int NegativeDirectionOffset = 0x90;
        private const int DirectionSumOffset = 0x18;

        internal readonly record struct Probe(ReplayPlayerCapture Owner, IntPtr InputArray,
            IntPtr PositiveDirection, IntPtr NegativeDirection, double ChartTimeMs, double EvaluationTimeSeconds,
            ReplayNativeInputState Before);

        internal static Probe BeforeJudge(Il2Cpp_E._VD judge, double evaluationTimeSeconds)
        {
            ReplayPlayerCapture capture = null;
            try
            {
                if (!ReplayPlayerCapture.TryGetNativeInputReceiptSink(judge?.Pointer ?? IntPtr.Zero,
                    out capture, out _))
                    return default;

                var profile = BuildProfile.Current;
                double chartTimeMs = judge._c * 1000.0;
                if (!profile.CoreAbiValidated || !profile.Supports(NativeCapability.NativeRead) ||
                    !string.Equals(profile.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(profile.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase) ||
                    !double.IsFinite(evaluationTimeSeconds) || !double.IsFinite(chartTimeMs) ||
                    !TryReadState(judge.Pointer, out var array, out var positive, out var negative, out var before))
                {
                    capture.Abort();
                    return default;
                }

                return new Probe(capture, array, positive, negative, chartTimeMs, evaluationTimeSeconds, before);
            }
            catch (Exception error)
            {
                Abort(capture, error);
                return default;
            }
        }

        internal static void AfterJudge(Il2Cpp_E._VD judge, in Probe probe)
        {
            if (probe.Owner == null)
                return;

            try
            {
                if (!ReplayPlayerCapture.TryGetNativeInputReceiptSink(judge?.Pointer ?? IntPtr.Zero,
                        out var capture, out var sink) || !ReferenceEquals(capture, probe.Owner))
                {
                    probe.Owner.Abort();
                    return;
                }

                if (!TryReadState(judge.Pointer, out var array, out var positive, out var negative, out var after) ||
                    array != probe.InputArray || positive != probe.PositiveDirection ||
                    negative != probe.NegativeDirection || after.Pressed != probe.Before.Pressed ||
                    after.Held != probe.Before.Held || after.LastInputSeconds != probe.Before.LastInputSeconds)
                {
                    capture.Abort();
                    return;
                }

                sink.ObserveJudgeInput(new ReplayNativeInputReceipt(probe.ChartTimeMs, probe.EvaluationTimeSeconds,
                    probe.Before, after));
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
            float positiveSum = ReadSingle(positive, DirectionSumOffset);
            float negativeSum = ReadSingle(negative, DirectionSumOffset);
            if (!float.IsFinite(cursor) || !float.IsFinite(positiveSum) || !float.IsFinite(negativeSum))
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
            state = new ReplayNativeInputState(pressed, held, consumed, eventTimes, cursor, positiveSum, negativeSum);
            return true;
        }

        private static float ReadSingle(IntPtr owner, int offset) =>
            BitConverter.Int32BitsToSingle(Marshal.ReadInt32(owner, offset));

        private static void Abort(ReplayPlayerCapture capture, Exception error)
        {
            capture?.Abort();
            ChartExtMod.Log.Warning("[Replay] Input consumption observation closed: " + error.Message);
        }
    }
}
