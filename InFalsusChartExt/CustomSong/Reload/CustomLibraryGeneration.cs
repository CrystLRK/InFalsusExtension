using System;
using System.IO;
using System.Threading;

namespace InFalsusChartExt
{
    /// <summary>One validated library and its complete immutable input owner.</summary>
    internal sealed class CustomLibraryGeneration : IDisposable
    {
        internal readonly ValidatedCustomLibrary Library;
        internal readonly CustomLibraryInputSnapshot Inputs;
        internal long Number => Library.Generation;
        internal long AccountedBytes => checked(Library.AccountedBytes +
            (Inputs?.MetadataBytes ?? 0));
        internal bool CanRestore => Inputs != null;
        internal bool Retired { get; private set; }

        internal CustomLibraryGeneration(ValidatedCustomLibrary library, CustomLibraryInputSnapshot inputs)
        { Library = library ?? throw new ArgumentNullException(nameof(library)); Inputs = inputs; }

        internal IDisposable Acquire()
        {
            if (Retired) throw new ObjectDisposedException(nameof(CustomLibraryGeneration));
            return Inputs?.Acquire() ?? throw new InvalidOperationException("Library has no restorable input owner");
        }

        public void Dispose()
        {
            if (Retired) return;
            Retired = true;
            Inputs?.Dispose();
        }
    }

    /// <summary>At most an active generation and one pending/retired owner.</summary>
    internal sealed class CustomLibraryGenerationStore : IDisposable
    {
        internal const long MaximumCpuBytes = 512L * 1024 * 1024;
        internal const long IoReservationBytes = 2L * 1024 * 1024;
        internal CustomLibraryGeneration Active { get; private set; }
        internal CustomLibraryGeneration Retiring { get; private set; }
        internal bool CanPrepare
        {
            get
            {
                if (Retiring?.Inputs.Deleted == true) Retiring = null;
                return Active?.CanRestore == true && Retiring == null;
            }
        }

        internal static void CheckMemory(long active, long candidate, long nativeBytes = 0)
        {
            if (active < 0 || candidate < 0 || nativeBytes < 0)
                throw new ArgumentOutOfRangeException("Negative library accounting");
            long required = checked(active + candidate + CustomCompileBudget.MaximumTemporaryBytes +
                IoReservationBytes + nativeBytes);
            if (required > MaximumCpuBytes)
                throw new InvalidDataException("Combined custom library CPU preparation budget exceeded");
        }

        internal void Initialize(CustomLibraryGeneration initial)
        {
            if (Active != null || Retiring != null || initial == null)
                throw new InvalidOperationException("Initial library generation already assigned");
            Active = initial;
        }

        // Called only after the new native/menu transaction has committed.
        internal void Commit(CustomLibraryGeneration expected, CustomLibraryGeneration candidate)
        {
            if (!ReferenceEquals(Active, expected) || !CanPrepare || candidate == null ||
                candidate.Retired || !candidate.CanRestore || ReferenceEquals(expected, candidate))
                throw new InvalidOperationException("Library generation commit ownership changed");
            Retiring = expected;
            Active = candidate;
            Retiring.Dispose();
            if (Retiring.Inputs.Deleted) Retiring = null;
        }

        public void Dispose()
        {
            Active?.Dispose(); Retiring?.Dispose();
            Active = null; Retiring = null;
        }
    }
}
