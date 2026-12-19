using System;
using System.IO;
using System.Threading;

namespace InFalsusChartExt
{
    // The imported timeline belongs to a single playback attempt. This reader
    // has no input, judgment, scene, or progression callbacks.
    internal sealed class ReplayPlayback<T> : IDisposable where T : unmanaged
    {
        private ReplayInputTimeline<T> _timeline;
        private int _next;
        private int _claimed;

        private ReplayPlayback(ReplayInputTimeline<T> timeline)
        {
            _timeline = timeline;
        }

        internal static ReplayReadStatus Open(string path, ReplayFileIdentity expected,
            ReadOnlySpan<byte> expectedGameplayParameters, IReplayInputCodec<T> codec,
            out ReplayPlayback<T> playback)
        {
            playback = null;
            if (string.IsNullOrWhiteSpace(path))
                return ReplayReadStatus.Unreadable;

            try
            {
                path = Path.GetFullPath(path);
            }
            catch (ArgumentException)
            {
                return ReplayReadStatus.Unreadable;
            }
            catch (IOException)
            {
                return ReplayReadStatus.Unreadable;
            }
            if (!string.Equals(Path.GetExtension(path), ".replay", StringComparison.OrdinalIgnoreCase))
                return ReplayReadStatus.Unreadable;

            ReplayReadStatus result;
            ReplayFileContent<T> content;
            try
            {
                result = ReplayFile.Read(path, expected, codec, out content);
            }
            catch (IOException)
            {
                return ReplayReadStatus.Unreadable;
            }
            catch (UnauthorizedAccessException)
            {
                return ReplayReadStatus.Unreadable;
            }
            if (result != ReplayReadStatus.Success)
                return result;
            if (!content.GameplayParameters.Span.SequenceEqual(expectedGameplayParameters))
                return ReplayReadStatus.IncompatibleGameplayParameters;

            playback = new ReplayPlayback<T>(content.Timeline);
            return ReplayReadStatus.Success;
        }

        internal ReadOnlySpan<ReplayInputEntry<T>> UnreadEntries =>
            _timeline == null ? default : _timeline.Entries[_next..];

        internal bool TryPeek(out int position, out ReplayInputEntry<T> entry)
        {
            var timeline = _timeline;
            if (timeline != null && _next < timeline.Entries.Length)
            {
                position = _next;
                entry = timeline.Entries[position];
                return true;
            }
            position = -1;
            entry = default;
            return false;
        }

        // The private host takes ownership once, after the file passed the
        // compatibility checks. A retired or partially read cursor cannot start.
        internal bool TryClaim() =>
            _timeline != null && _next == 0 && Interlocked.CompareExchange(ref _claimed, 1, 0) == 0;

        // The owner acknowledges a phase only after consuming it, including
        // performing the actual owned input reset for SegmentStart.
        internal bool TryAdvance(int position)
        {
            if (_timeline == null || position != _next)
                return false;

            if (++_next == _timeline.Entries.Length)
                Dispose();
            return true;
        }

        public void Dispose()
        {
            _timeline = null;
        }
    }
}
