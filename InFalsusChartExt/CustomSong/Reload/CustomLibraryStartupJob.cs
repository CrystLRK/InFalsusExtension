using System;
using System.IO;

namespace InFalsusChartExt
{
    /// <summary>Establish the initial restorable generation without making cache IO a startup dependency.</summary>
    internal sealed class CustomLibraryStartupJob : IDisposable
    {
        private readonly string _root;
        private readonly CustomCompilePolicy _policy;
        private CustomLibraryPreparationJob _snapshot;
        private CustomStartupValidationJob _fallback;
        private CustomLibraryGeneration _result;
        private Exception _failure;
        private bool _disposed, _claimed;
        internal bool IsCompleted => _result != null || _failure != null;

        internal CustomLibraryStartupJob(string root, CustomCompilePolicy policy)
        {
            _root = root; _policy = policy;
            try
            {
                string cache = Path.Combine(PluginEnvironment.SharedDataDirectory, "cache", "library");
                _snapshot = new CustomLibraryPreparationJob(root, cache, policy, 0);
            }
            catch (Exception error) when (IsCacheFailure(error)) { UseOrdinaryStartup(error); }
        }

        private static bool IsCacheFailure(Exception error) =>
            error is IOException || error is UnauthorizedAccessException || error is NotSupportedException;

        private void UseOrdinaryStartup(Exception error)
        {
            _snapshot?.Dispose(); _snapshot = null;
            ChartExtMod.Log.Warning("[CustomReload] Initial resource snapshot unavailable; full reload disabled for this session: " + error.Message);
            _fallback = new CustomStartupValidationJob(_root, _policy);
        }

        internal void Tick()
        {
            if (_disposed || IsCompleted) return;
            try
            {
                if (_snapshot != null)
                {
                    _snapshot.Tick();
                    if (!_snapshot.IsCompleted) return;
                    try { _result = _snapshot.TakeCompleted(); }
                    catch (Exception error) when (IsCacheFailure(error)) { UseOrdinaryStartup(error); }
                    if (_result != null) return;
                }
                if (_fallback != null)
                {
                    _fallback.Tick();
                    if (_fallback.IsCompleted) _result = new CustomLibraryGeneration(_fallback.GetCompleted(), null);
                }
            }
            catch (Exception error) { _failure = error; }
        }

        internal ValidatedCustomLibrary GetCompleted()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CustomLibraryStartupJob));
            if (_failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(_failure).Throw();
            return _result?.Library ?? throw new InvalidOperationException("Initial custom library checking is incomplete");
        }

        internal CustomLibraryGeneration ClaimGeneration()
        {
            GetCompleted();
            if (_claimed) throw new InvalidOperationException("Initial custom library generation already claimed");
            _claimed = true; return _result;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _snapshot?.Dispose(); _fallback?.Dispose();
            _snapshot = null; _fallback = null;
            if (!_claimed) _result?.Dispose();
            _result = null;
        }
    }
}
