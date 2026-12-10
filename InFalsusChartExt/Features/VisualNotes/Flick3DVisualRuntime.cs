using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>
    /// Independent visual for the internal 3D flick syntax. The native type-4
    /// note still owns judgement; only its ordinary skin is removed from the
    /// spawn list.
    /// </summary>
    internal static class Flick3DVisualRuntime
    {
        private static readonly Dictionary<long, VisualNoteInstance> Instances =
            new Dictionary<long, VisualNoteInstance>();
        private static int _generation = -1;
        private static int _errors;

        internal static void Tick(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!BuildProfile.Supports(NativeCapability.VisualNotes))
                return;
            try
            {
                if (ChartExtState.Flick3DEntries.Count == 0)
                {
                    if (Instances.Count > 0)
                        ResetForChartSwitch();
                    return;
                }
                if (track == null || track.Pointer == IntPtr.Zero)
                    return;
                if (_generation != ChartExtState.ChartGeneration)
                {
                    ResetForChartSwitch();
                    _generation = ChartExtState.ChartGeneration;
                }
                if (!VisualTrackFrame.TryCapture(track, out VisualTrackFrame frame) ||
                    !frame.IsValid)
                    return;

                for (int i = 0;
                     i < ChartExtState.Flick3DEntries.Count;
                     i++)
                {
                    ChartExtState.Flick3DEntry entry =
                        ChartExtState.Flick3DEntries[i];
                    long visualId = 0x2000000000000000L | (uint)i;
                    double lead = frame.Lead(
                        entry.TimingGroup, (uint)entry.TimeMs);
                    ChartExtState.TimingGroupAngles.TryGetValue(
                        entry.TimingGroup, out ChartExtState.TimingGroupAngle angle);
                    // W(t) is signed inside negative-speed groups: an approaching
                    // flick already has lead < 0 before its authored time. Use
                    // the authored boundary for ownership, and the signed lead
                    // only for visibility distance. This matches the separate
                    // negative-flick runtime without changing native judgement.
                    bool beforeLine =
                        frame.NowMs <= entry.TimeMs + 0.5;
                    bool active = lead <= frame.MaxLeadMs &&
                        (beforeLine
                            ? Math.Abs(lead) <= frame.MaxLeadMs
                            : entry.NoClip &&
                              lead >= -frame.NoClipTailMs);
                    if (!active)
                    {
                        Destroy(visualId);
                        continue;
                    }

                    bool hidden = !entry.NoClip &&
                        SceneControlRuntime.IsTimingGroupHidden(
                            entry.TimingGroup);
                    if (hidden && !Instances.ContainsKey(visualId))
                        continue;

                    if (!Instances.TryGetValue(
                            visualId, out VisualNoteInstance instance))
                    {
                        var descriptor = new VisualNoteDescriptor
                        {
                            VisualId = visualId,
                            SourceId = visualId,
                            Kind = VisualNoteKind.Flick,
                            Lifetime = entry.NoClip
                                ? VisualNoteLifetime.NoClip
                                : VisualNoteLifetime.NoInput,
                            TimingGroup = entry.TimingGroup,
                            StartMs = (uint)entry.TimeMs,
                            EndMs = (uint)entry.TimeMs,
                            StartCenter = entry.Center,
                            StartWidth = Math.Abs(entry.Width),
                            Flags = (uint)(entry.Direction << 8),
                            VisualY = entry.Y,
                            TrajectoryAngleX = angle?.AngleX ?? 0,
                            TrajectoryAngleY = angle?.AngleY ?? 0,
                        };
                        instance = new VisualFlickNoteInstance(
                            descriptor, in frame);
                        Instances[visualId] = instance;
                    }
                    instance.SetHidden(hidden);
                    if (!hidden)
                        instance.Update(in frame);
                }
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] 3D flick visual tick failed: " + e);
            }
        }

        internal static void HideReplayOutput()
        {
            foreach (var instance in Instances.Values)
                instance.SetHidden(true);
        }

        internal static void ResetForChartSwitch()
        {
            foreach (VisualNoteInstance instance in Instances.Values)
            {
                try { instance.Dispose(); }
                catch { }
            }
            Instances.Clear();
            _generation = -1;
        }

        private static void Destroy(long visualId)
        {
            if (!Instances.TryGetValue(visualId, out VisualNoteInstance instance))
                return;
            Instances.Remove(visualId);
            try { instance.Dispose(); }
            catch { }
        }
    }
}
