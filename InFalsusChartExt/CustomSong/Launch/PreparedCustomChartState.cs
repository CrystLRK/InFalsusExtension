using System;

namespace InFalsusChartExt
{
    /// <summary>Preallocate before source side effects; transfer only the new custom frame at final load.</summary>
    internal sealed class PreparedCustomChartState : IDisposable
    {
        private CustomCompileState _state;
        private ChartRuntimeFrame _frame;
        private System.Collections.Generic.List<long> _negativeSkyIds;
        private bool _installed;
        private readonly bool _anomalyEnabled;
        private readonly double _initialLineSpeed;
        private readonly double _initialVisualSpeed;
        internal PreparedCustomChartState(CustomSnapshotRoot root, bool anomalyEnabled,
            TimingNoInputSkyVisualRuntime.DecorationHeads practiceSkyHeads = null)
        {
            if (root == null || root.State == null || root.Ingress == null) throw new ArgumentNullException(nameof(root));
            _state=root.State; _negativeSkyIds=root.NegativeSkyIds;
            _anomalyEnabled=anomalyEnabled;
            _initialVisualSpeed = IndependentVisualClock.ReadInitialGlobalSpeed(root.Native.Events);
            _initialLineSpeed = _state.LineEntries.Count == 0 ? 1.0 : _initialVisualSpeed;
            NegativeSpeedVisualRuntime.ReserveCustomIndependentSky(_negativeSkyIds?.Count ?? 0);
            ChartExtState.TrackMoves.EnsureCapacity(_state.TrackMoves.Count);
            ChartExtState.BombIds.EnsureCapacity(_state.BombIds.Count);
            ChartExtState.SpeedEvents.EnsureCapacity(_state.SpeedEvents.Count);
            ChartExtState.ShowTextEntries.EnsureCapacity(_state.ShowTextEntries.Count);
            ChartExtState.SceneControls.EnsureCapacity(_state.SceneControls.Count);
            ChartExtState.HideGroupControlledTimingGroups.EnsureCapacity(_state.HideGroupControlledTimingGroups.Count);
            ChartExtState.SkyColorEvents.EnsureCapacity(_state.SkyColorEvents.Count);
            ChartExtState.LineEntries.EnsureCapacity(_state.LineEntries.Count);
            ChartExtState.ArcEntries.EnsureCapacity(_state.ArcEntries.Count);
            ChartExtState.Flick3DEntries.EnsureCapacity(_state.Flick3DEntries.Count);
            ChartExtState.BombAreaEntries.EnsureCapacity(_state.BombAreaEntries.Count);
            ChartExtState.TimingGroupAngles.EnsureCapacity(_state.TimingGroupAngles.Count);
            ChartExtState.IndependentNativeVisualIds.EnsureCapacity(_state.IndependentNativeVisualIds.Count);
            ChartExtState.SkyAreaGroupById.EnsureCapacity(_state.SkyAreaGroupById.Count);
            ChartExtState.NoInputTimingGroups.EnsureCapacity(_state.NoInputTimingGroups.Count);
            ChartExtState.NoClipTimingGroups.EnsureCapacity(_state.NoClipTimingGroups.Count);
            ChartExtState.NoteTimingGroup.EnsureCapacity(_state.NoteTimingGroup.Count);
            ChartExtState.GroupSpeeds.EnsureCapacity(_state.GroupSpeeds.Count);
            ChartExtState.GroupOrigins.EnsureCapacity(_state.GroupOrigins.Count);
            ChartExtState.BombAreaIds.EnsureCapacity(_state.BombAreaIds.Count);
            _frame=ChartRuntimeContext.Prepare(root.Ingress) ?? throw new InvalidOperationException("custom frame not prepared");
            _frame.PracticeSkyHeads = practiceSkyHeads;
        }
        internal void Install(ValidatedCustomChartBlueprint blueprint)
        {
            if (_state==null || _frame==null || _installed) throw new InvalidOperationException("custom state already consumed");
            int next=checked(ChartExtState.ChartGeneration+1);
            ChartRuntimeLifecycle.DisposeForChartTransform();
            ChartExtState.TrackMoves.Clear();
            ChartExtState.TrackMoves.AddRange(_state.TrackMoves);
            ChartExtState.BombIds.Clear();
            ChartExtState.BombIds.UnionWith(_state.BombIds);
            ChartExtState.SpeedEvents.Clear();
            ChartExtState.SpeedEvents.AddRange(_state.SpeedEvents);
            ChartExtState.SpawnKeysNow.Clear();
            ChartExtState.SkyAreaSlots.Clear();
            ChartExtState.GroupedSlots.Clear();
            ChartExtState.NegativeSpeedSlots.Clear();
            ChartExtState.ShowTextEntries.Clear();
            ChartExtState.ShowTextEntries.AddRange(_state.ShowTextEntries);
            ChartExtState.SceneControls.Clear();
            foreach (var control in _state.SceneControls)
                if (!ChartExtState.SceneControlTargetsGroup(control.Mode) ||
                    ChartExtState.IsSceneControlGroupTarget(control.GroupId))
                    ChartExtState.SceneControls.Add(control);
            ChartExtState.HideGroupControlledTimingGroups.Clear();
            foreach (int groupId in _state.HideGroupControlledTimingGroups)
                if (ChartExtState.IsSceneControlGroupTarget(groupId))
                    ChartExtState.HideGroupControlledTimingGroups.Add(groupId);
            ChartExtState.SkyColorEvents.Clear();
            ChartExtState.SkyColorEvents.AddRange(_state.SkyColorEvents);
            ChartExtState.LineEntries.Clear();
            ChartExtState.LineEntries.AddRange(_state.LineEntries);
            ChartExtState.ArcEntries.Clear();
            ChartExtState.ArcEntries.AddRange(_state.ArcEntries);
            ChartExtState.Flick3DEntries.Clear();
            ChartExtState.Flick3DEntries.AddRange(_state.Flick3DEntries);
            ChartExtState.BombAreaEntries.Clear();
            ChartExtState.BombAreaEntries.AddRange(_state.BombAreaEntries);
            ChartExtState.TimingGroupAngles.Clear();
            foreach (var item in _state.TimingGroupAngles) ChartExtState.TimingGroupAngles.Add(item.Key,item.Value);
            ChartExtState.IndependentNativeVisualIds.Clear();
            ChartExtState.IndependentNativeVisualIds.UnionWith(_state.IndependentNativeVisualIds);
            ChartExtState.IndependentVisualSlots.Clear();
            ChartExtState.SkyAreaGroupById.Clear();
            foreach (var item in _state.SkyAreaGroupById) ChartExtState.SkyAreaGroupById.Add(item.Key,item.Value);
            ChartExtState.NoInputTimingGroups.Clear();
            ChartExtState.NoInputTimingGroups.UnionWith(_state.NoInputTimingGroups);
            ChartExtState.NoClipTimingGroups.Clear();
            ChartExtState.NoClipTimingGroups.UnionWith(_state.NoClipTimingGroups);
            ChartExtState.NoteTimingGroup.Clear();
            foreach (var item in _state.NoteTimingGroup) ChartExtState.NoteTimingGroup.Add(item.Key,item.Value);
            ChartExtState.GroupSpeeds.Clear();
            ChartExtState.GroupSpeeds.AddRange(_state.GroupSpeeds);
            ChartExtState.GroupOrigins.Clear();
            foreach (var item in _state.GroupOrigins) ChartExtState.GroupOrigins.Add(item.Key,item.Value);
            ChartExtState.AutoplayDues.Clear();
            ChartExtState.BombAreaIds.Clear();
            ChartExtState.BombAreaIds.UnionWith(_state.BombAreaIds);
            ChartExtState.HasAudioOffset=_state.HasAudioOffset;
            ChartExtState.AudioOffsetMs=_state.AudioOffsetMs;
            ChartExtState.LastChartName=_state.LastChartName;
            ChartExtState.LastChartIsExtension=_state.LastChartIsExtension;
            ChartExtState.ExpectedSkyAreaCount=_state.ExpectedSkyAreaCount;
            ChartExtState.ChartGeneration=next;
            ChartExtState.CompileGeneration=next;
            IndependentVisualClock.Configure(next, _initialVisualSpeed);
            LineVisualRuntime.ConfigureInitialGlobalSpeed(next, _initialLineSpeed);
            _frame.Generation=next;
            if (_frame.SkyBlocks!=null) _frame.SkyBlocks.Generation=next;
            if (_negativeSkyIds!=null)
                foreach(long id in _negativeSkyIds) NegativeSpeedVisualRuntime.RegisterIndependentSky(id);
            ChartRuntimeContext.InstallPrepared(_frame);
            CustomPreparedBindingScope.Install(blueprint,next,_anomalyEnabled);
            if (ChartExtState.SkyColorEvents.Exists(e => e.Mode == ChartExtState.SkyColorModeSkyArea && !e.Glow)) SkyColorMaterials.Prepare();
            _installed=true; _frame=null; _state=null; _negativeSkyIds=null;
            ChartRuntimeLifecycle.MarkChartActive();
        }
        public void Dispose()
        {
            if (!_installed) ChartRuntimeContext.DiscardPrepared(_frame);
            _frame=null; _state=null; _negativeSkyIds=null;
        }
    }
}
