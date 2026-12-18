using System;
using System.Threading;
using UnityEngine;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt
{
    internal enum CustomChartLaunchPhase { Instantiated, Confirming, Submitted, Installed, Completed, Canceled, Failed }

    /// <summary>Per-start ownership. Contains no reading/compiling/waiting phase.</summary>
    internal sealed class CustomChartLaunchRequest : IDisposable
    {
        private static long _nextId;
        internal readonly long Id, LibraryGeneration;
        internal readonly bool AnomalyEnabled;
        internal CustomChartPlan Chart { get; private set; }
        internal ValidatedCustomChartBlueprint Blueprint { get; private set; }
        internal readonly int SourceInstanceId;
        internal readonly SceneKey SourceSceneHandle;
        internal readonly string SourceSceneName;
        private Component _source;
        private OwnedNativeChartModel _model;
        private PreparedCustomChartState _prepared;
        private bool _handoffOwned;
        private readonly System.Collections.Generic.List<object> _callbacks = new(16);
        internal CustomChartLaunchPhase Phase { get; private set; }
        internal IfceRef0008.IfceRef0062 Model => _model?.Model ?? throw new InvalidOperationException("Custom model root released");
        internal bool IsTerminal => Phase==CustomChartLaunchPhase.Completed || Phase==CustomChartLaunchPhase.Canceled || Phase==CustomChartLaunchPhase.Failed;
        internal bool HasNativeOwnership => _handoffOwned || _model != null || _prepared != null;
        internal T RetainCallback<T>(T callback) where T : class
        {
            if (IsTerminal || _callbacks.Count>=24) throw new InvalidOperationException("Custom callback ownership limit");
            _callbacks.Add(callback); return callback;
        }

        private CustomChartLaunchRequest(Component source, CustomChartPlan chart, ValidatedCustomChartBlueprint blueprint,
            bool anomalyEnabled)
        {
            Id=Interlocked.Increment(ref _nextId); LibraryGeneration=blueprint.LibraryGeneration;
            Chart=chart; Blueprint=blueprint; _source=source; AnomalyEnabled=anomalyEnabled;
            SourceInstanceId=source.GetInstanceID();
            var scene=source.gameObject.scene; SourceSceneHandle=scene.IdentityKey(); SourceSceneName=scene.name;
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Custom source scene is not loaded");
        }
        internal static CustomChartLaunchRequest Instantiate(Component source, CustomChartPlan chart, ValidatedCustomChartBlueprint blueprint,
            bool anomalyEnabled, bool deferNativeModel = false)
        {
            if (source==null || chart==null || blueprint==null) throw new ArgumentNullException();
            if (!string.Equals(chart.LogicalChartKey,blueprint.LogicalKey,StringComparison.Ordinal) ||
                !string.Equals(chart.ParserKey,blueprint.ParserKey,StringComparison.Ordinal))
                throw new InvalidOperationException("Custom blueprint identity mismatch");
            var request=new CustomChartLaunchRequest(source,chart,blueprint,anomalyEnabled);
            try
            {
                CustomSnapshotRoot root=blueprint.Instantiate();
                request._model=new OwnedNativeChartModel(root.Native);
                if (!deferNativeModel)
                    request._model.Advance(int.MaxValue,double.PositiveInfinity);
                request._prepared=new PreparedCustomChartState(root,request.AnomalyEnabled);
                return request;
            }
            catch { request.Fail(); throw; }
        }

        internal void LoadModel(string key, Action load) => _model.Load(key, load);
        internal bool AdvanceReplayModel() => _model != null && _model.Advance();
        internal bool SourceIsCurrent()
        {
            if (IsTerminal || _source==null) return false;
            try
            {
                var scene=_source.gameObject.scene;
                return _source.GetInstanceID()==SourceInstanceId && scene.IdentityKey()==SourceSceneHandle &&
                    string.Equals(scene.name,SourceSceneName,StringComparison.Ordinal) && scene.IsValid() && scene.isLoaded;
            }
            catch { return false; }
        }
        internal bool TryGetAnomalyVideo(CustomLibraryGeneration generation, out string path, out string problem)
        {
            path = null; problem = null;
            if (!AnomalyEnabled || IsTerminal || Blueprint.AnomalyMedia == null) return false;
            string snapshotRoot = generation?.Number == LibraryGeneration && !generation.Retired
                ? generation.Inputs?.Root : null;
            return Blueprint.AnomalyMedia.TryGetSnapshotVideo(snapshotRoot, out path, out problem);
        }
        internal void Confirm()
        {
            if (Phase!=CustomChartLaunchPhase.Instantiated || !SourceIsCurrent()) throw new InvalidOperationException("Custom confirmation source stale");
            Phase=CustomChartLaunchPhase.Confirming;
        }
        internal void Submit(long installedGeneration)
        {
            if ((Phase!=CustomChartLaunchPhase.Instantiated && Phase!=CustomChartLaunchPhase.Confirming) ||
                installedGeneration!=LibraryGeneration || !SourceIsCurrent())
                throw new InvalidOperationException("Custom request source or library generation changed");
            Phase=CustomChartLaunchPhase.Submitted;
            _handoffOwned=true;
        }
        internal void Install(long installedGeneration)
        {
            if (Phase!=CustomChartLaunchPhase.Submitted || installedGeneration!=LibraryGeneration)
                throw new InvalidOperationException("Custom request is not the submitted generation");
            _prepared.Install(Blueprint); _prepared.Dispose(); _prepared=null;
            Phase=CustomChartLaunchPhase.Installed;
            SkynoteRuntime.InstallOwnedSource(Model, Chart.Song.BaseName + Chart.Slot + ".spc");
        }
        internal void Complete()
        {
            if (Phase==CustomChartLaunchPhase.Failed && _handoffOwned)
            { _handoffOwned=false; Release(); return; }
            if (Phase!=CustomChartLaunchPhase.Installed) throw new InvalidOperationException("Custom request not installed");
            SongTitleFontFallback.EndLoading(this, completed: true);
            _handoffOwned=false; Phase=CustomChartLaunchPhase.Completed; Release();
        }
        internal void Cancel()
        {
            if (IsTerminal) return;
            if (Phase==CustomChartLaunchPhase.Submitted || Phase==CustomChartLaunchPhase.Installed)
                throw new InvalidOperationException("Submitted custom request cannot be canceled by its old source");
            Phase=CustomChartLaunchPhase.Canceled; Release();
        }
        internal void AbandonReturnedStory()
        {
            if(Phase!=CustomChartLaunchPhase.Submitted || !_handoffOwned)
                throw new InvalidOperationException("Not an unconsumed story handoff");
            _handoffOwned=false; Phase=CustomChartLaunchPhase.Canceled; Release();
        }
        internal void Fail()
        {
            SongTitleFontFallback.EndLoading(this);
            if (!IsTerminal) Phase=CustomChartLaunchPhase.Failed;
            // Once the native handoff might own callbacks, retain its model root
            // until the final completion callback (or until those closures die).
            if (!_handoffOwned) Release();
        }
        private void Release()
        { SongTitleFontFallback.EndLoading(this); _prepared?.Dispose(); _prepared=null; _model?.Dispose(); _model=null; _source=null; Blueprint=null; Chart=null; _callbacks.Clear(); }
        public void Dispose() { Fail(); }
    }
}
