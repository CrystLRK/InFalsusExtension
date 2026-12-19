using System;
using System.Buffers.Binary;
using System.Collections.Generic;
#if MELONLOADER
using IfceRef0004;
#elif BEPINEX
using IfceRef0005;
#endif

namespace InFalsusChartExt
{
    /// <summary>Reads the installed chart into data used only by the independent visit.</summary>
    internal sealed class PracticeOfficialChartSource : PracticeChartSource
    {
        private static readonly CustomCompilePolicy OfficialPolicy = new(0, false, false);
        private readonly string _key;
        private OwnedNativeValueCodec.NativeValues _values;
        private readonly List<ChartExtState.SpeedEvent> _speeds = new();

        private PracticeOfficialChartSource(string key, PracticeAudioAsset audio, OwnedNativeValueCodec.NativeValues values)
        {
            _key = key;
            Audio = audio;
            _values = values;
            ReadOnlySpan<byte> events = values.Events;
            for (int i = 0; i < values.EventCount; i++)
            {
                var entry = events.Slice(i * 32, 32);
                if (BinaryPrimitives.ReadInt64LittleEndian(entry) != i ||
                    BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]) != 0)
                    continue;
                _speeds.Add(new ChartExtState.SpeedEvent
                {
                    TimeMs = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]),
                    Mult = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(entry[16..])),
                    SourceOrder = i,
                });
            }
        }

        internal override PracticeAudioAsset Audio { get; }

        internal static bool TryRead(string baseName, int slot, out PracticeOfficialChartSource source)
        {
            source = null;
            var container = IfceRef0014.IfceRef0015;
            if (container == null ||
                !container.IfceRef0016(baseName + ".wav", out int audioIndex) ||
                (uint)audioIndex > 0xFFFFFFu ||
                !container.IfceRef0323(audioIndex, out int descriptor))
                return false;

            string key = baseName + (char)('0' + slot) + ".spc";
            if (!InstalledChartMember.TryRead(key, out byte[] bytes))
                return false;

            var values = OwnedNativeValueCodec.Build(bytes, key);
            source = new PracticeOfficialChartSource(key, PracticeAudioAsset.OfficialFile(audioIndex, descriptor), values);
            return true;
        }

        internal override CustomSnapshotRoot Instantiate()
        {
            var values = _values ?? throw new ObjectDisposedException(nameof(PracticeOfficialChartSource));
            var state = new CustomCompileState(OfficialPolicy) { LastChartName = _key };
            state.SpeedEvents.AddRange(_speeds);
            return new CustomSnapshotRoot
            {
                State = state,
                Native = values,
                Ingress = new ChartIngressResult { ChartKey = _key, Source = "PracticeOfficial", VisualChart = new VisualChart() },
            };
        }

        public override void Dispose()
        {
            _values = null;
            _speeds.Clear();
        }
    }
}
