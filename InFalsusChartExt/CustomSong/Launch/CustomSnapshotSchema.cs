// Closed managed data schema. Adding a field requires explicit snapshot review.
using System;
using System.Collections.Generic;
namespace InFalsusChartExt
{
    internal static class CustomSnapshotSchema
    {
        internal static readonly Dictionary<Type, string[]> Fields = new()
        {
            [typeof(InFalsusChartExt.SkynoteDescriptor)] = new[] { "Center", "NativeId", "NoClip", "NoInput", "SourceId", "TimeMs", "TimingGroup", "VisualY", "Width" },
            [typeof(InFalsusChartExt.SkynotePlan)] = new[] { "NativeIds", "Notes" },
            [typeof(InFalsusChartExt.BombDescriptor)] = new[] { "AuthoredGroup", "EndCenter", "EndMs", "EndWidth", "Lane", "Mode", "NativeId", "NativePosition", "NativeSide", "Side", "SourceId", "StartCenter", "StartMs", "StartWidth", "TimingGroup", "VisualId", "VisualIndex", "Width" },
            [typeof(InFalsusChartExt.BombPlan)] = new[] { "Descriptors", "Due", "NativeMembers", "VisualMembers", "_byNativeId", "_bySourceId", "_byVisualId" },
            [typeof(InFalsusChartExt.ChartExtState.ArcEntry)] = new[] { "DurationMs", "Ease", "EndX", "EndY", "GroupId", "NoClip", "NoInput", "SourceOrder", "StartX", "StartY", "TimeMs", "TimingGroup" },
            [typeof(InFalsusChartExt.ChartExtState.AutoplayDue)] = new[] { "EndMs", "Id", "Position", "Side", "SourceOrder", "StartMs", "Type" },
            [typeof(InFalsusChartExt.ChartExtState.BombAreaEntry)] = new[] { "NoteId", "SourceOrder" },
            [typeof(InFalsusChartExt.ChartExtState.Flick3DEntry)] = new[] { "Center", "Direction", "NoClip", "NoInput", "SourceOrder", "TimeMs", "TimingGroup", "Width", "Y" },
            [typeof(InFalsusChartExt.ChartExtState.GroupSlot)] = new[] { "CompileGeneration", "CompiledOwner", "EndMs", "Group", "Id", "Position", "Side", "StartMs", "Type" },
            [typeof(InFalsusChartExt.ChartExtState.GroupSpeed)] = new[] { "Bpm", "Group", "Mult", "SourceOrder", "TimeMs" },
            [typeof(InFalsusChartExt.ChartExtState.LineEntry)] = new[] { "DurationMs", "Ease", "EndX", "EndY", "GroupId", "NoClip", "NoInput", "SourceOrder", "StartX", "StartY", "TimeMs", "TimingGroup" },
            [typeof(InFalsusChartExt.ChartExtState.NegativeSlot)] = new[] { "EndMs", "Group", "Id", "Position", "Side", "StartMs", "Type" },
            [typeof(InFalsusChartExt.ChartExtState.SceneControlEntry)] = new[] { "DurationMs", "GroupId", "Mode", "ScreenAux0", "ScreenAux1", "ScreenAux2", "ScreenAux3", "ScreenAux4", "ScreenAux5", "ScreenEffect", "ScreenOperation", "ScreenStrength", "SourceOrder", "TimeMs", "Value" },
            [typeof(InFalsusChartExt.ChartExtState.ShowTextEntry)] = new[] { "Id", "Size", "SourceOrder", "TimeMs" },
            [typeof(InFalsusChartExt.ChartExtState.SideSlot)] = new[] { "EndMs", "Id", "Position", "Side", "StartMs" },
            [typeof(InFalsusChartExt.ChartExtState.SkyColorEntry)] = new[] { "EdgeGlow", "Glow", "HasAlpha", "Legacy", "Mode", "Rgba", "SkyGroupId", "SourceOrder", "TimeMs" },
            [typeof(InFalsusChartExt.ChartExtState.SpeedEvent)] = new[] { "Mult", "SourceOrder", "TimeMs" },
            [typeof(InFalsusChartExt.ChartExtState.TimingGroupAngle)] = new[] { "AngleX", "AngleY", "IgnoreMirror", "NoShadow" },
            [typeof(InFalsusChartExt.ChartExtState.TrackMoveEntry)] = new[] { "AngXoy", "AngXoz", "AngYoz", "DurationMs", "Ease", "SourceOrder", "TimeMs", "X", "Y", "Z" },
            [typeof(InFalsusChartExt.ChartIngressResult)] = new[] { "Bombs", "ChartKey", "Generation", "IsExtension", "NativeChart", "Rules", "SkyBlocks", "Skynotes", "Source", "VisualChart" },
            [typeof(InFalsusChartExt.ChartRuntimeRules)] = new[] { "AudioOffsetMs", "NoClipTimingGroups", "NoInputTimingGroups", "NoteTimingGroups", "SceneControlCount", "ShowTextCount", "SkyColorCount", "TrackMoveCount" },
            [typeof(InFalsusChartExt.CustomCompilePolicy)] = new[] { "EnableSharedBranchJudgement", "MergeAcrossAuthoredGroups", "OverlapHitPadding" },
            [typeof(InFalsusChartExt.CustomCompileState)] = new[] { "ArcEntries", "AudioOffsetMs", "AutoplayDues", "BombAreaEntries", "BombAreaIds", "BombIds", "ChartGeneration", "CompileGeneration", "Diagnostics", "ExpectedSkyAreaCount", "Flick3DEntries", "GroupOrigins", "GroupSpeeds", "GroupedSlots", "HasAudioOffset", "HideGroupControlledTimingGroups", "IndependentNativeVisualIds", "IndependentVisualSlots", "LastChartIsExtension", "LastChartName", "LineEntries", "NegativeSpeedSlots", "NoClipTimingGroups", "NoInputTimingGroups", "NoteTimingGroup", "Policy", "SceneControls", "ShowTextEntries", "SkyAreaGroupById", "SkyAreaSlots", "SkyColorEvents", "SpawnKeysNow", "SpeedEvents", "TimingGroupAngles", "TrackMoves" },
            [typeof(InFalsusChartExt.CustomSnapshotRoot)] = new[] { "Ingress", "Native", "NegativeSkyIds", "State" },
            [typeof(InFalsusChartExt.NativeChart)] = new[] { "BombCount", "EventCount", "FlickCount", "HoldCount", "NativeType2Events", "NoteIdSet", "NoteIds", "SkyAreaCount", "TapCount" },
            [typeof(InFalsusChartExt.OwnedNativeValueCodec.NativeValues)] = new[] { "Bpm", "Events", "Notes", "Speed" },
            [typeof(InFalsusChartExt.SkyBandRange)] = new[] { "Hi", "Lo" },
            [typeof(InFalsusChartExt.SkyBlock)] = new[] { "Broken", "Covered", "EndMs", "EvaluatedFrame", "GroupStates", "HasEverCovered", "Members", "Mode", "OverlapPeers", "RedFactor", "RequiresIndependentJudge", "RuntimeGroup", "SharedLayers", "StartMs", "TimelineLayers" },
            [typeof(InFalsusChartExt.SkyBlockMember)] = new[] { "AdjacentSameAuthoredPrevious", "AuthoredGroup", "Block", "BombAreaFailed", "BombAreaPassedRecords", "BombAreaTotalRecords", "EndCenter", "EndMs", "EndWidth", "GlowSerial", "GroupState", "HasAdjacentSameAuthoredPrevious", "HasNextEdge", "HasPreviousEdge", "Id", "IsFirst", "IsLast", "JudgementSettled", "LastJudgement", "LeftEase", "Mode", "NextInternalRanges", "NextRange", "PastEndSinceMs", "Position", "PreviousInternalRanges", "PreviousRange", "RightEase", "RuntimeGroup", "Side", "StartCenter", "StartMs", "StartWidth", "TimingGroup", "VisualEndMs", "VisualIndex", "VisualStartMs", "VisualTimingGeneration", "WasJudged" },
            [typeof(InFalsusChartExt.SkyBlockPlan)] = new[] { "Blocks", "Generation", "JudgeLayers", "JudgeMemberIds", "JudgeMembers", "MemberById", "Members", "SharedLayers", "VisualMemberIds", "VisualMembers", "_chartLastEnd" },
            [typeof(InFalsusChartExt.SkyGroupState)] = new[] { "Block", "Covered", "EvaluatedFrame", "GlowOwner", "HasRecordClock", "InitialRecordMs", "LastRecordMs", "LastTimelineLayer", "Latch", "Members", "PenaltyMs", "RedLatched", "WarningMs" },
            [typeof(InFalsusChartExt.SkyJudgmentLayer)] = new[] { "Block", "EndMs", "GroupStates", "Members", "StartMs" },
            [typeof(InFalsusChartExt.VisualChart)] = new[] { "Ids", "Notes" },
            [typeof(InFalsusChartExt.VisualNoteDescriptor)] = new[] { "Cipher", "EndCenter", "EndMs", "EndWidth", "Flags", "Group", "Kind", "Lifetime", "Pairs", "Side", "SourceId", "StartCenter", "StartMs", "StartWidth", "TimingGroup", "TrajectoryAngleX", "TrajectoryAngleY", "VisualEndMs", "VisualId", "VisualStartMs", "VisualTimingGeneration", "VisualY" },
        };
    }
}
