using System;

namespace InFalsusChartExt
{
    // A replay's private gameplay host supplies its current attempt, opens no
    // player input routes, and only acknowledges events that it has applied.
    internal interface IReplayPlaybackHost
    {
        object ActiveAttempt { get; }
        // Returning false must leave input and time unchanged so the exact
        // same phase can be offered again without repeating a side effect.
        bool TryReanchorInput(object attempt, double chartTimeMs);
        bool TryConsume(object attempt, in ReplayInputEntry<ReplayConsumedInput> entry);
    }

    internal enum ReplayPumpStatus
    {
        WaitingForChartClock,
        WaitingForConsumer,
        BatchLimit,
        Reanchored,
        InputEnded,
        Retired
    }

    // The host pumps before it advances gameplay or drawing past due input.
    // InputEnded only closes the stream. Audio, visuals and private completion
    // remain the host's responsibility, including any tail after the last row.
    internal sealed class ReplayPlaybackRun : IDisposable
    {
        private IReplayPlaybackHost _host;
        private object _attempt;
        private ReplayPlayback<ReplayConsumedInput> _playback;
        private bool _inputEnded;
        private bool _pumping;

        private ReplayPlaybackRun(IReplayPlaybackHost host, object attempt, ReplayPlayback<ReplayConsumedInput> playback)
        {
            _host = host;
            _attempt = attempt;
            _playback = playback;
        }

        // Validate the file with ReplayPlayback.Open before opening the private
        // scene. Transfer the validated cursor only after its attempt exists.
        internal static bool TryAttach(ReplayPlayback<ReplayConsumedInput> playback, IReplayPlaybackHost host, object attempt,
            out ReplayPlaybackRun run)
        {
            ArgumentNullException.ThrowIfNull(playback);
            ArgumentNullException.ThrowIfNull(host);
            ArgumentNullException.ThrowIfNull(attempt);
            if (!ReferenceEquals(host.ActiveAttempt, attempt) || !playback.TryClaim())
            {
                run = null;
                return false;
            }
            run = new ReplayPlaybackRun(host, attempt, playback);
            return true;
        }

        internal ReplayPumpStatus Pump(double chartTimeMs, int budget)
        {
            if (!double.IsFinite(chartTimeMs))
                throw new ArgumentOutOfRangeException(nameof(chartTimeMs));
            if (budget <= 0)
                throw new ArgumentOutOfRangeException(nameof(budget));
            if (_pumping)
                throw new InvalidOperationException("The private gameplay host may not reenter its replay pump.");

            var playback = _playback;
            var host = _host;
            var attempt = _attempt;
            if (playback == null || !ReferenceEquals(host.ActiveAttempt, attempt))
                return Retire();
            if (_inputEnded)
                return ReplayPumpStatus.InputEnded;

            _pumping = true;
            try
            {
                for (int i = 0; i < budget; i++)
                {
                    if (!playback.TryPeek(out int position, out var entry))
                    {
                        _inputEnded = true;
                        return ReplayPumpStatus.InputEnded;
                    }

                    bool reset = entry.Phase == ReplayInputPhase.SegmentStart;
                    if (!reset && entry.ChartTimeMs > chartTimeMs)
                        return ReplayPumpStatus.WaitingForChartClock;

                    bool applied = reset
                        ? host.TryReanchorInput(attempt, entry.ChartTimeMs)
                        : host.TryConsume(attempt, entry);
                    if (_playback != playback || !ReferenceEquals(host.ActiveAttempt, attempt))
                        return Retire();
                    if (!applied)
                        return ReplayPumpStatus.WaitingForConsumer;
                    if (!playback.TryAdvance(position))
                        return Retire();
                    if (reset)
                        return ReplayPumpStatus.Reanchored;
                }
                return ReplayPumpStatus.BatchLimit;
            }
            catch
            {
                Dispose();
                throw;
            }
            finally
            {
                _pumping = false;
            }
        }

        public void Dispose()
        {
            var playback = _playback;
            _playback = null;
            _host = null;
            _attempt = null;
            playback?.Dispose();
        }

        private ReplayPumpStatus Retire()
        {
            Dispose();
            return ReplayPumpStatus.Retired;
        }
    }
}
