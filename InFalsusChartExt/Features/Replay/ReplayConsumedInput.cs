using System;
using System.Buffers.Binary;

namespace InFalsusChartExt
{
    // The timeline supplies logical chart milliseconds and consumer order.
    // Native input time is a separate value used by the input consumer.
    internal readonly record struct ReplayConsumedInput(
        double InputTimeSeconds, int Control, float Horizontal)
    {
        internal static ReplayConsumedInput Key(double inputTimeSeconds, int mappedControl) =>
            new ReplayConsumedInput(inputTimeSeconds, mappedControl, 0f);

        internal static ReplayConsumedInput Pointer(double inputTimeSeconds, float horizontalDelta) =>
            new ReplayConsumedInput(inputTimeSeconds, 0, horizontalDelta);

        internal static ReplayConsumedInput Tick(double inputTimeSeconds) =>
            new ReplayConsumedInput(inputTimeSeconds, 0, 0f);

        // Four six-slot sets, in order: pressed, held, consumed before/after.
        internal const int GroundLaneCount = 6;
        internal const uint GroundLaneMask = (1u << GroundLaneCount) - 1;
        internal const uint GroundEvaluationMask = (1u << (4 * GroundLaneCount)) - 1;

        internal static ReplayConsumedInput GroundEvaluation(double inputTimeSeconds, in ReplayNativeInputReceipt receipt) =>
            new ReplayConsumedInput(inputTimeSeconds, (int)(receipt.Before.Pressed |
                (receipt.Before.Held << GroundLaneCount) | (receipt.Before.Consumed << (2 * GroundLaneCount)) |
                (receipt.After.Consumed << (3 * GroundLaneCount))), 0f);

        internal static ReplayConsumedInput Skynote(float cursor, bool action) =>
            new ReplayConsumedInput(0d, action ? 1 : 0, cursor);
    }

    internal sealed class ReplayConsumedInputCodec : IReplayInputCodec<ReplayConsumedInput>
    {
        internal static readonly ReplayConsumedInputCodec Instance = new ReplayConsumedInputCodec();
        public int PayloadSize => 16;

        private ReplayConsumedInputCodec() { }

        public bool TryEncode(ReplayInputPhase phase, in ReplayConsumedInput input, Span<byte> payload)
        {
            if (payload.Length != PayloadSize || !IsValid(phase, input))
                return false;

            BinaryPrimitives.WriteInt64LittleEndian(payload, BitConverter.DoubleToInt64Bits(input.InputTimeSeconds));
            BinaryPrimitives.WriteInt32LittleEndian(payload[8..], input.Control);
            BinaryPrimitives.WriteInt32LittleEndian(payload[12..], BitConverter.SingleToInt32Bits(input.Horizontal));
            return true;
        }

        public bool TryDecode(ReplayInputPhase phase, ReadOnlySpan<byte> payload, out ReplayConsumedInput input)
        {
            input = default;
            if (payload.Length != PayloadSize)
                return false;

            var decoded = new ReplayConsumedInput(
                BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(payload)),
                BinaryPrimitives.ReadInt32LittleEndian(payload[8..]),
                BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(payload[12..])));
            if (!IsValid(phase, decoded))
                return false;

            input = decoded;
            return true;
        }

        private static bool IsValid(ReplayInputPhase phase, in ReplayConsumedInput input)
        {
            if (!double.IsFinite(input.InputTimeSeconds) || !float.IsFinite(input.Horizontal))
                return false;

            return phase switch
            {
                ReplayInputPhase.KeyDown or ReplayInputPhase.KeyUp =>
                    input.Control >= 0 && BitConverter.SingleToInt32Bits(input.Horizontal) == 0,
                ReplayInputPhase.GroundContact =>
                    (uint)input.Control < ReplayConsumedInput.GroundLaneCount && BitConverter.SingleToInt32Bits(input.Horizontal) == 0,
                ReplayInputPhase.GroundEvaluation =>
                    (uint)input.Control <= ReplayConsumedInput.GroundEvaluationMask &&
                    BitConverter.SingleToInt32Bits(input.Horizontal) == 0,
                ReplayInputPhase.Pointer => input.Control == 0,
                ReplayInputPhase.GameTick => input.Control == 0 && BitConverter.SingleToInt32Bits(input.Horizontal) == 0,
                ReplayInputPhase.Skynote => (uint)input.Control <= 1 && BitConverter.DoubleToInt64Bits(input.InputTimeSeconds) == 0,
                _ => false
            };
        }
    }
}
