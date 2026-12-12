using System;
using System.Threading;

namespace InFalsusChartExt
{
    // Pitch is preserved by overlapping original-rate grains. The nominal source cursor
    // is independent of the waveform search so local corrections cannot accumulate drift.
    internal sealed class ReplayRateStretch
    {
        private readonly ReplayRateDecoder _source;
        private readonly int _channels, _hop, _radius, _coarse, _stride;
        private readonly long _start;
        private readonly double _rate;
        private readonly float[] _window, _weights, _grain;
        private readonly float[] _prior;
        private long _output;
        private int _grainIndex;

        internal long Frames { get; }
        internal long Remaining => Frames - _output;

        internal ReplayRateStretch(ReplayRateDecoder source, int mixRate, long start, double rate)
        {
            _source = source;
            _channels = source.Channels;
            _hop = (int)Math.Round(mixRate * .020);
            _radius = (int)Math.Round(mixRate * .008);
            _coarse = Math.Max(1, mixRate / 6000);
            _stride = Math.Max(1, mixRate / 11025);
            _rate = rate;
            _start = Math.Clamp(start, 0, source.Frames);
            Frames = checked((long)Math.Ceiling((source.Frames - _start) / rate));
            _weights = new float[_hop];
            _window = new float[(2 * _hop + 2 * _radius) * _channels];
            _prior = new float[2 * _hop * _channels];
            _grain = new float[_hop * _channels];
            for (int i = 0; i < _hop; i++)
                _weights[i] = (float)(.5 - .5 * Math.Cos(Math.PI * (i + .5) / _hop));
            _grainIndex = _hop;
        }

        internal void Read(Span<short> target, CancellationToken cancel)
        {
            int frames = target.Length / _channels;
            int written = 0;
            while (written < frames)
            {
                if (_grainIndex == _hop) Generate(cancel);
                int part = Math.Min(_hop - _grainIndex, frames - written);
                int input = _grainIndex * _channels;
                for (int i = 0; i < part * _channels; i++)
                    target[written * _channels + i] = (short)Math.Clamp((int)Math.Round(_grain[input + i] * 32768f),
                        short.MinValue, short.MaxValue);
                written += part;
                _grainIndex += part;
                _output += part;
            }
        }

        private void Generate(CancellationToken cancel)
        {
            cancel.ThrowIfCancellationRequested();
            long nominal = _start + (long)Math.Min(_source.Frames - _start, Math.Round(_output * _rate));
            long minimum = Math.Max(_start, nominal - _radius);
            int center = (int)(nominal - minimum);
            int last = (int)(Math.Min(_source.Frames, nominal + _radius) - minimum);
            long remaining = Frames - _output;
            if (_output != 0 && remaining <= _hop)
            {
                // The final grain uses the actual source tail, with only overlap samples read beyond it.
                minimum = Math.Max(_start, _source.Frames - remaining);
                center = last = 0;
            }
            _source.Fill(minimum, _window.AsSpan(0, (last + 2 * _hop) * _channels), cancel);
            int selected = center;
            if (_output != 0 && remaining > _hop)
            {
                selected = FindMatch(0, last, _coarse, center, center, _stride);
                selected = FindMatch(Math.Max(0, selected - _coarse), Math.Min(last, selected + _coarse),
                    1, selected, center, 1);
            }
            int frame = selected * _channels;
            for (int i = 0; i < _hop; i++)
            {
                float blend = _output == 0 ? 1f : _weights[i];
                int row = i * _channels;
                for (int ch = 0; ch < _channels; ch++)
                {
                    int index = row + ch;
                    _grain[index] = _prior[_hop * _channels + index] * (1f - blend) + _window[frame + index] * blend;
                }
            }
            _window.AsSpan(frame, _prior.Length).CopyTo(_prior);
            _grainIndex = 0;
        }

        private int FindMatch(int low, int high, int step, int initial, int nominal, int stride)
        {
            int best = initial;
            double bestScore = Correlation(best, nominal, stride);
            for (int candidate = low; candidate <= high; candidate += step)
            {
                double score = Correlation(candidate, nominal, stride);
                if (score > bestScore)
                {
                    best = candidate;
                    bestScore = score;
                }
            }
            return best;
        }

        private double Correlation(int candidate, int nominal, int stride)
        {
            int width = _hop * _channels;
            int start = candidate * _channels;
            double correlation = 0d, aSquared = 0d, bSquared = 0d;
            for (int i = 0; i < width; i += stride * _channels)
            {
                for (int ch = 0; ch < _channels; ch++)
                {
                    float a = _prior[width + i + ch];
                    float b = _window[start + i + ch];
                    correlation += a * b;
                    aSquared += a * a;
                    bSquared += b * b;
                }
            }
            return correlation / (Math.Sqrt(aSquared * bSquared) + 1e-15) - Math.Abs(candidate - nominal) * 1e-6;
        }
    }
}
