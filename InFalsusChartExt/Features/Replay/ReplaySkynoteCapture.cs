using System;

namespace InFalsusChartExt
{
    // Bound by the owned Skynote consumer to one validated compilation and judge.
    // The attempt is already running and owns the rest of the replay stream.
    internal sealed class ReplaySkynoteCapture
    {
        private readonly ReplayAutoRecording<ReplayConsumedInput> _recorder;
        private readonly IReplayPlayerAttempt<ReplayConsumedInput> _attempt;
        private readonly IntPtr _judge;
        private readonly long _compilation;

        internal ReplaySkynoteCapture(ReplayAutoRecording<ReplayConsumedInput> recorder,
            IReplayPlayerAttempt<ReplayConsumedInput> attempt, IntPtr judge, long compilation)
        {
            _recorder = recorder;
            _attempt = attempt;
            _judge = judge;
            _compilation = compilation;
        }

        internal bool IsActive => _recorder.Owns(_attempt);

        internal bool Matches(IntPtr judge, long compilation) =>
            judge == _judge && compilation == _compilation && IsActive;

        internal void Observe(double chartTimeMs, float cursor, bool action)
        {
            if (!IsActive)
                return;

            if (!double.IsFinite(chartTimeMs) || !float.IsFinite(cursor) ||
                !_attempt.TryRecordConsumed(chartTimeMs, ReplayInputPhase.Skynote,
                    ReplayConsumedInput.Skynote(cursor, action)))
                Cancel();
        }

        internal void Cancel() => _recorder.AbortAttempt(_attempt);
    }
}
