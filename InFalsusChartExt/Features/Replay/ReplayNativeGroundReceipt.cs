using System;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    // Optional on a subscription from IReplayPlayerSource; receives a native
    // consumption receipt to correlate with the source's full input stream.
    internal interface IReplayGroundReceiptSink
    {
        void ObserveGroundConsumption(in ReplayGroundConsumption receipt);
    }

    internal readonly record struct ReplayGroundConsumption(double ChartTimeMs, double EvaluationTimeSeconds,
        uint ConsumedPresses, uint Held, ReplayGroundEventTimes EventTimes);

    internal readonly record struct ReplayGroundEventTimes(double Lane0, double Lane1, double Lane2,
        double Lane3, double Lane4, double Lane5);

    internal static class ReplayNativeGroundReceipt
    {
        private const int GroundLanes = 6;
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";

        internal readonly record struct Probe(ReplayPlayerCapture Owner, IntPtr InputArray,
            uint Pressed, uint Held, uint AlreadyConsumed, double ChartTimeMs, double EvaluationTimeSeconds);

        internal static Probe BeforeJudge(Il2Cpp_E._VD judge, double evaluationTimeSeconds)
        {
            ReplayPlayerCapture capture = null;
            try
            {
                if (!ReplayPlayerCapture.TryGetGroundReceiptSink(judge?.Pointer ?? IntPtr.Zero,
                    out capture, out _))
                    return default;

                var profile = BuildProfile.Current;
                double chartTimeMs = judge._c * 1000.0;
                if (!profile.CoreAbiValidated || !profile.Supports(NativeCapability.NativeRead) ||
                    !string.Equals(profile.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(profile.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase) ||
                    !double.IsFinite(evaluationTimeSeconds) || !double.IsFinite(chartTimeMs) ||
                    !TryReadSlots(judge.Pointer, out var array, out uint pressed, out uint held, out uint consumed))
                {
                    capture.Abort();
                    return default;
                }

                return new Probe(capture, array, pressed, held, consumed, chartTimeMs, evaluationTimeSeconds);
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
                if (!ReplayPlayerCapture.TryGetGroundReceiptSink(judge?.Pointer ?? IntPtr.Zero,
                        out var capture, out var sink) || !ReferenceEquals(capture, probe.Owner))
                    return;

                if (!TryReadSlots(judge.Pointer, out var array, out uint pressed, out uint held, out uint consumed) ||
                    array != probe.InputArray || pressed != probe.Pressed || held != probe.Held)
                {
                    capture.Abort();
                    return;
                }

                // _pz changes InputConsumed after taking an available press into
                // ground judgment. A retained 1 cannot prove a second consumption.
                uint accepted = consumed & ~probe.AlreadyConsumed & probe.Pressed;
                if (accepted == 0)
                    return;

                Span<double> times = stackalloc double[GroundLanes];
                times.Clear();
                for (int lane = 0; lane < GroundLanes; lane++)
                {
                    if ((accepted & (1u << lane)) == 0)
                        continue;
                    times[lane] = BitConverter.Int64BitsToDouble(
                        Marshal.ReadInt64(Slot(array, lane), NativeLayoutCatalog.SkyJudge.InputLastInput));
                    if (!double.IsFinite(times[lane]))
                    {
                        capture.Abort();
                        return;
                    }
                }
                sink.ObserveGroundConsumption(new ReplayGroundConsumption(probe.ChartTimeMs, probe.EvaluationTimeSeconds,
                    accepted, held, new ReplayGroundEventTimes(times[0], times[1], times[2], times[3], times[4], times[5])));
            }
            catch (Exception error)
            {
                Abort(probe.Owner, error);
            }
        }

        private static bool TryReadSlots(IntPtr judge, out IntPtr array, out uint pressed, out uint held, out uint consumed)
        {
            pressed = held = consumed = 0;
            array = Marshal.ReadIntPtr(judge, NativeLayoutCatalog.SkyJudge.InputStates);
            if (array == IntPtr.Zero ||
                Marshal.ReadInt32(array, NativeLayoutCatalog.ArrayLengthOffset) < GroundLanes)
                return false;

            for (int lane = 0; lane < GroundLanes; lane++)
            {
                IntPtr slot = Slot(array, lane);
                uint bit = 1u << lane;
                if (Marshal.ReadByte(slot, NativeLayoutCatalog.SkyJudge.InputPressed) != 0)
                    pressed |= bit;
                if (Marshal.ReadByte(slot, NativeLayoutCatalog.SkyJudge.InputHeld) != 0)
                    held |= bit;
                if (Marshal.ReadByte(slot, NativeLayoutCatalog.SkyJudge.InputConsumed) != 0)
                    consumed |= bit;
            }
            return true;
        }

        private static IntPtr Slot(IntPtr array, int lane) =>
            array + NativeLayoutCatalog.ArrayDataOffset + lane * NativeLayoutCatalog.SkyJudge.InputStateStride;

        private static void Abort(ReplayPlayerCapture capture, Exception error)
        {
            capture?.Abort();
            ChartExtMod.Log.Warning("[Replay] Ground consumption observation closed: " + error.Message);
        }
    }
}
