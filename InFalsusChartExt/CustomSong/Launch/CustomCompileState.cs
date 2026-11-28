// Independent copy for startup compilation; never installs active state.
using System;
using System.Collections.Generic;
using System.IO;
namespace InFalsusChartExt
{
    internal sealed class CustomCompilePolicy
    {
        internal readonly float OverlapHitPadding;
        internal readonly bool MergeAcrossAuthoredGroups, EnableSharedBranchJudgement;
        internal CustomCompilePolicy(float padding, bool merge, bool shared)
        { OverlapHitPadding = padding; MergeAcrossAuthoredGroups = merge; EnableSharedBranchJudgement = shared; }
    }
    internal sealed class CustomCompileState
    {
        internal readonly List<ChartExtState.TrackMoveEntry> TrackMoves = new List<ChartExtState.TrackMoveEntry>();
        internal readonly HashSet<long> BombIds = new HashSet<long>();
        internal readonly List<ChartExtState.SideSlot> SkyAreaSlots = new List<ChartExtState.SideSlot>();
        internal readonly List<ChartExtState.NegativeSlot> NegativeSpeedSlots = new List<ChartExtState.NegativeSlot>();
        internal readonly List<ChartExtState.GroupSlot> GroupedSlots = new List<ChartExtState.GroupSlot>();
        internal readonly List<ChartExtState.ShowTextEntry> ShowTextEntries = new List<ChartExtState.ShowTextEntry>();
        internal readonly List<ChartExtState.SceneControlEntry> SceneControls = new List<ChartExtState.SceneControlEntry>();
        internal readonly HashSet<int> HideGroupControlledTimingGroups = new HashSet<int>();
        internal readonly List<ChartExtState.SkyColorEntry> SkyColorEvents = new List<ChartExtState.SkyColorEntry>();
        internal readonly List<ChartExtState.LineEntry> LineEntries = new List<ChartExtState.LineEntry>();
        internal readonly List<ChartExtState.ArcEntry> ArcEntries = new List<ChartExtState.ArcEntry>();
        internal readonly List<ChartExtState.Flick3DEntry> Flick3DEntries = new List<ChartExtState.Flick3DEntry>();
        internal readonly List<ChartExtState.BombAreaEntry> BombAreaEntries = new List<ChartExtState.BombAreaEntry>();
        internal readonly HashSet<long> BombAreaIds = new HashSet<long>();
        internal readonly Dictionary<int, ChartExtState.TimingGroupAngle> TimingGroupAngles = new Dictionary<int, ChartExtState.TimingGroupAngle>();
        internal readonly HashSet<long> IndependentNativeVisualIds = new HashSet<long>();
        internal readonly List<ChartExtState.GroupSlot> IndependentVisualSlots = new List<ChartExtState.GroupSlot>();
        internal readonly Dictionary<long, long> SkyAreaGroupById = new Dictionary<long, long>();
        internal readonly HashSet<int> NoInputTimingGroups = new HashSet<int>();
        internal readonly HashSet<int> NoClipTimingGroups = new HashSet<int>();
        internal readonly Dictionary<long, int> NoteTimingGroup = new Dictionary<long, int>();
        internal readonly List<ChartExtState.GroupSpeed> GroupSpeeds = new List<ChartExtState.GroupSpeed>();
        internal readonly Dictionary<int, double> GroupOrigins = new Dictionary<int, double>();
        internal readonly List<ChartExtState.AutoplayDue> AutoplayDues = new List<ChartExtState.AutoplayDue>();
        internal readonly List<ChartExtState.SpeedEvent> SpeedEvents = new List<ChartExtState.SpeedEvent>();
        internal readonly HashSet<long> SpawnKeysNow = new HashSet<long>();
        internal readonly CustomCompilePolicy Policy;
        internal CustomCompileState(CustomCompilePolicy policy) { Policy = policy ?? throw new ArgumentNullException(nameof(policy)); }
        internal bool HasAudioOffset, LastChartIsExtension;
        internal int AudioOffsetMs, ChartGeneration, CompileGeneration, ExpectedSkyAreaCount;
        internal string LastChartName;
        internal readonly List<string> Diagnostics = new();
        internal int TimingGroupOf(long id) => NoteTimingGroup.TryGetValue(id, out int group) ? group : 0;
    }

}
