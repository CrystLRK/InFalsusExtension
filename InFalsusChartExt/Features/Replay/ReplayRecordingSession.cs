using System;
using System.Threading;

namespace InFalsusChartExt
{
    // Owned by one authenticated player run on its input/scene thread.
    // The owner supplies post-consumption values, verified resets and completion.
    internal sealed class ReplayRecordingSession<T> where T : unmanaged
    {
        private readonly ReplayFileIdentity _identity;
        private readonly IReplayInputCodec<T> _codec;
        private readonly byte[] _parameters;
        private readonly ReplayInputTimeline<T>.Recorder _recorder;
        private bool _suspended;
        private bool _ended;

        internal ReplayRecordingSession(ReplayFileIdentity identity, ReadOnlySpan<byte> gameplayParameters,
            IReplayInputCodec<T> codec)
        {
            _identity = identity;
            _codec = codec;
            _recorder = new ReplayInputTimeline<T>.Recorder(ReplayFile.RecordingCapacity(
                gameplayParameters.Length, codec));
            _parameters = gameplayParameters.ToArray();
        }

        internal bool TryRecordConsumed(double chartTimeMs, ReplayInputPhase phase, T input)
        {
            return !_ended && !_suspended && _recorder.TryRecord(chartTimeMs, phase, input);
        }

        internal void Suspend()
        {
            if (!_ended)
                _suspended = true;
        }

        internal bool TryResumeAfterInputReset(double chartTimeMs)
        {
            if (_ended || !_suspended || !_recorder.TryBeginSegment(chartTimeMs))
                return false;

            _suspended = false;
            return true;
        }

        internal bool TryFinishNormally(out ReplaySave<T> save)
        {
            save = null;
            if (_ended)
                return false;

            _ended = true;
            if (_suspended || !_recorder.TryComplete(out var timeline))
            {
                _recorder.Abort();
                return false;
            }

            save = new ReplaySave<T>(_identity, _parameters, timeline, _codec);
            return true;
        }

        internal void Abort()
        {
            _ended = true;
            _recorder.Abort();
        }
    }

    // A completed replay's file work can run independently of the owning scene.
    // Its codec must be value-only and safe on the publication thread.
    internal sealed class ReplaySave<T> where T : unmanaged
    {
        private const int Ready = 0;
        private const int Publishing = 1;
        private const int Published = 2;

        private readonly ReplayFileIdentity _identity;
        private readonly byte[] _parameters;
        private readonly IReplayInputCodec<T> _codec;
        private ReplayInputTimeline<T> _timeline;
        private int _state;

        internal ReplaySave(ReplayFileIdentity identity, byte[] parameters, ReplayInputTimeline<T> timeline,
            IReplayInputCodec<T> codec)
        {
            _identity = identity;
            _parameters = parameters;
            _timeline = timeline;
            _codec = codec;
        }

        internal bool TryPublish(string path)
        {
            if (Interlocked.CompareExchange(ref _state, Publishing, Ready) != Ready)
                return false;

            try
            {
                ReplayFile.Write(path, _identity, _parameters, _timeline, _codec);
                _timeline = null;
                Volatile.Write(ref _state, Published);
                return true;
            }
            catch
            {
                Volatile.Write(ref _state, Ready);
                throw;
            }
        }
    }
}
