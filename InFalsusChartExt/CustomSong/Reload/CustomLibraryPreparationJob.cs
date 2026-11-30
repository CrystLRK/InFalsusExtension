using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace InFalsusChartExt
{
    /// <summary>One worker; generation-local native probes advance only on Unity's thread.</summary>
    internal sealed class CustomLibraryPreparationJob : IDisposable
    {
        private sealed class Probe
        {
            internal readonly OwnedNativeValueCodec.NativeValues Values;
            internal readonly TaskCompletionSource<bool> Completion =
                new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal Probe(OwnedNativeValueCodec.NativeValues values) { Values = values; }
        }

        private readonly CancellationTokenSource _cancel = new();
        private readonly ConcurrentQueue<Probe> _pending = new();
        private readonly Task<CustomLibraryGeneration> _task;
        private Task _releaseTask;
        internal bool IsDisposalComplete => _disposed && (_releaseTask == null || _releaseTask.IsCompleted);
        private readonly long _activeBytes;
        private Probe _current;
        private OwnedNativeChartModel _model;
        private bool _disposed, _taken;
        private long _candidateBytes;
        private string _stage = "Reading custom library inputs";
        internal string Stage => Volatile.Read(ref _stage);
        internal bool IsCompleted => _task.IsCompleted;

        internal CustomLibraryPreparationJob(string authorRoot, string cacheRoot,
            CustomCompilePolicy policy, long activeBytes, bool recoverPreviousSession = false)
        {
            _activeBytes = activeBytes;
            CustomLibraryGenerationStore.CheckMemory(activeBytes, 0);
            CancellationToken token = _cancel.Token;
            _task = Task.Run(() => Prepare(authorRoot, cacheRoot, policy, token, recoverPreviousSession), token);
        }

        private CustomLibraryGeneration Prepare(string root, string cacheRoot,
            CustomCompilePolicy policy, CancellationToken token, bool recoverPreviousSession)
        {
            CustomLibraryCacheOwner.ReclaimResult recovery = null;
            if (recoverPreviousSession)
            {
                Volatile.Write(ref _stage, "Reclaiming previous session cache");
                try { recovery = CustomLibraryCacheOwner.Reclaim(cacheRoot, token); }
                catch (InvalidDataException error)
                { throw new CustomLibraryCacheOwner.ReclaimException(new CustomLibraryCacheOwner.ReclaimResult { Failed = 1 }, error); }
                ChartExtMod.Log.Msg("[CustomReload] Startup cache recovery: " + recovery.Summary);
            }
            var collector = new CustomLibraryInputCollector(root, token);
            CustomLibraryInputSnapshot inputs;
            try { inputs = collector.Capture(cacheRoot); }
            catch (IOException error) when (recovery?.HasResidual == true)
            { throw new CustomLibraryCacheOwner.ReclaimException(recovery, error); }
            try
            {
                Volatile.Write(ref _stage, "Checking custom chart snapshot");
                _candidateBytes = inputs.MetadataBytes;
                CustomLibraryGenerationStore.CheckMemory(_activeBytes, _candidateBytes);
                var library = CustomLibraryValidation.Compile(inputs.Root, policy, token,
                    values => ValidateNative(values, token),
                    bytes =>
                    {
                        _candidateBytes = checked(bytes + inputs.MetadataBytes);
                        CustomLibraryGenerationStore.CheckMemory(_activeBytes, _candidateBytes);
                    });
                Volatile.Write(ref _stage, "Verifying author input identity");
                inputs.ValidateSources(token);
                collector.ValidateLayout();
                token.ThrowIfCancellationRequested();
                return new CustomLibraryGeneration(library, inputs);
            }
            catch { inputs.Dispose(); throw; }
        }

        private void ValidateNative(OwnedNativeValueCodec.NativeValues values, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            // Native lists have exactly these capacities; include list/array headers
            // and both managed value buffers, in addition to the compiler reservation.
            long native = checked(128L * values.NoteCount + 32L * values.EventCount + 512L);
            CustomLibraryGenerationStore.CheckMemory(_activeBytes, _candidateBytes, native);
            var probe = new Probe(values);
            _pending.Enqueue(probe);
            probe.Completion.Task.WaitAsync(token).GetAwaiter().GetResult();
        }

        internal void Tick()
        {
            if (_disposed) return;
            if (_current == null && !_pending.TryDequeue(out _current)) return;
            try
            {
                _model ??= new OwnedNativeChartModel(_current.Values);
                if (!_model.Advance()) return;
                _current.Completion.TrySetResult(true);
            }
            catch (Exception error)
            { _current.Completion.TrySetException(new CustomNativeValidationException(error)); }
            finally
            {
                if (_current.Completion.Task.IsCompleted)
                { _model?.Dispose(); _model = null; _current = null; }
            }
        }

        internal CustomLibraryGeneration TakeCompleted()
        {
            if (_disposed || _taken) throw new ObjectDisposedException(nameof(CustomLibraryPreparationJob));
            if (!_task.IsCompleted) throw new InvalidOperationException("Custom library preparation is incomplete");
            CustomLibraryGeneration result = _task.GetAwaiter().GetResult();
            _taken = true;
            return result;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; _cancel.Cancel();
            _current?.Completion.TrySetCanceled(); _current = null;
            while (_pending.TryDequeue(out var probe)) probe.Completion.TrySetCanceled();
            _model?.Dispose(); _model = null;
            if (!_taken)
                _releaseTask = _task.ContinueWith(ReleaseUnclaimed, CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            else
                _releaseTask = _task.ContinueWith(ObserveFailure, CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            _cancel.Dispose();
        }

        private static void ReleaseUnclaimed(Task<CustomLibraryGeneration> task)
        {
            if (task.Status == TaskStatus.RanToCompletion) task.Result.Dispose();
            else if (task.IsFaulted) GC.KeepAlive(task.Exception);
        }
        private static void ObserveFailure(Task<CustomLibraryGeneration> task) { GC.KeepAlive(task.Exception); }
    }
}
