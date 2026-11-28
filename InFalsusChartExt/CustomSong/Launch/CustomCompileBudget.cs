using System;
using System.IO;
using System.Threading;

namespace InFalsusChartExt
{
    /// <summary>Scoped to the single background compiler, never the active chart.</summary>
    internal sealed class CustomCompileBudget : IDisposable
    {
        internal const long MaximumTemporaryBytes = 256L * 1024 * 1024;
        [ThreadStatic] private static CustomCompileBudget _current;
        private readonly CancellationToken _cancel;
        private readonly long _initialAllocated;
        private int _polls;

        internal CustomCompileBudget(CancellationToken cancel)
        {
            if (_current != null) throw new InvalidOperationException("Nested startup compilation");
            _cancel = cancel;
            _initialAllocated = GC.GetAllocatedBytesForCurrentThread();
            _current = this;
            CheckNow();
        }
        internal static void Preflight(int bytes, uint notes, uint events)
        {
            // Reserve before decoding input lists and their fraction arrays. The
            // runtime allocation ledger below also covers graph expansion/freezing.
            long reservation = checked(2L * bytes + 1536L * notes + 512L * events);
            if (reservation > MaximumTemporaryBytes)
                throw new InvalidDataException($"Startup temporary reservation {reservation} exceeds {MaximumTemporaryBytes}");
            Check();
        }
        internal static void Check()
        {
            var current = _current;
            if (current != null && (++current._polls & 255) == 0) current.CheckNow();
        }
        internal void CheckNow()
        {
            _cancel.ThrowIfCancellationRequested();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - _initialAllocated;
            if (allocated > MaximumTemporaryBytes)
                throw new InvalidDataException($"Startup temporary allocation ledger {allocated} exceeds {MaximumTemporaryBytes}");
        }
        public void Dispose() { if (ReferenceEquals(_current, this)) _current = null; }
    }
}
