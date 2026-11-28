using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace InFalsusChartExt
{
    /// <summary>One background job and at most one private native probe at a time.</summary>
    internal sealed class CustomStartupValidationJob : IDisposable
    {
        private sealed class Probe
        {
            internal readonly OwnedNativeValueCodec.NativeValues Values;
            internal readonly TaskCompletionSource<bool> Completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal Probe(OwnedNativeValueCodec.NativeValues values) { Values = values; }
        }
        private readonly CancellationTokenSource _cancel = new();
        private readonly ConcurrentQueue<Probe> _pending = new();
        private readonly Task<ValidatedCustomLibrary> _task;
        private Probe _current;
        private OwnedNativeChartModel _model;
        private bool _disposed;
        internal bool IsCompleted => _task.IsCompleted;

        internal CustomStartupValidationJob(string root, CustomCompilePolicy policy)
        {
            CancellationToken token = _cancel.Token;
            _task = Task.Run(() => CustomLibraryValidation.Compile(root, policy, token, values =>
            {
                token.ThrowIfCancellationRequested();
                var probe = new Probe(values);
                _pending.Enqueue(probe);
                // Only this private worker waits. Unity's thread only advances a
                // bounded probe and never waits for the worker or holds its lock.
                probe.Completion.Task.WaitAsync(token).GetAwaiter().GetResult();
            }), token);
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
                { _model?.Dispose(); _model=null; _current=null; }
            }
        }
        internal ValidatedCustomLibrary GetCompleted()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CustomStartupValidationJob));
            if (!_task.IsCompleted) throw new InvalidOperationException("Startup validation is not complete");
            return _task.GetAwaiter().GetResult();
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed=true; _cancel.Cancel();
            _current?.Completion.TrySetCanceled(); _current=null;
            while (_pending.TryDequeue(out var probe)) probe.Completion.TrySetCanceled();
            _model?.Dispose(); _model=null; _cancel.Dispose();
            // Observe terminal failures after cancellation without retaining the
            // job/result or blocking unload on an in-flight IO/compiler step.
            _ = _task.ContinueWith(ObserveFailure, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
        private static void ObserveFailure(Task<ValidatedCustomLibrary> task) { GC.KeepAlive(task.Exception); }
    }
}
