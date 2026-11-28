using System;
using System.Threading;

namespace InFalsusChartExt
{
    /// <summary>Real instance/scene identity supplied by the native read boundary.</summary>
    internal readonly struct SceneOwner : IEquatable<SceneOwner>
    {
        internal readonly int ChartGeneration, SceneHandle, TrackInstanceId, CameraInstanceId;
        internal readonly IntPtr Track, Camera;
        internal readonly bool Valid;
        internal SceneOwner(int generation, int sceneHandle, IntPtr track, int trackId,
                            IntPtr camera, int cameraId, bool sceneIsValid)
        {
            ChartGeneration = generation; SceneHandle = sceneHandle; Track = track; TrackInstanceId = trackId;
            Camera = camera; CameraInstanceId = cameraId;
            Valid = sceneIsValid && track != IntPtr.Zero && camera != IntPtr.Zero;
        }
        public bool Equals(SceneOwner other) => Valid && other.Valid && ChartGeneration == other.ChartGeneration &&
            SceneHandle == other.SceneHandle && Track == other.Track && TrackInstanceId == other.TrackInstanceId &&
            Camera == other.Camera && CameraInstanceId == other.CameraInstanceId;
        public override bool Equals(object obj) => obj is SceneOwner other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ChartGeneration, SceneHandle, Track, TrackInstanceId, Camera, CameraInstanceId, Valid);
    }

    /// <summary>Captured by every asynchronous resource or rendering operation.</summary>
    internal sealed class SceneLifetime
    {
        private int _active = 1;
        internal readonly SceneOwner Owner;
        internal readonly long Epoch;
        internal readonly string ProgramHash, LogicalChartKey, SourcePath;
        internal bool Active => Volatile.Read(ref _active) != 0;
        internal SceneLifetime(SceneProgram program, SceneOwner owner, long epoch)
        {
            SceneJson.Require(owner.Valid && epoch > 0, "演出缺少真实场景/Track/Camera归属");
            Owner = owner; Epoch = epoch; ProgramHash = program.ProgramHash;
            LogicalChartKey = program.LogicalChartKey; SourcePath = program.SourcePath;
        }
        internal bool Matches(SceneOwner owner) => Active && Owner.Equals(owner);
        internal void Invalidate() => Interlocked.Exchange(ref _active, 0);
    }

    /// <summary>Private logical-clock hold; no wall time or shared pause cache.</summary>
    internal sealed class SceneClock
    {
        internal double TimeMs { get; private set; }
        internal bool HasValue { get; private set; }
        internal bool Paused { get; private set; }
        internal bool MovedBackward { get; private set; }

        internal bool Observe(double logicalMs, bool nativeClockReady, bool paused)
        {
            MovedBackward = false;
            if (!nativeClockReady || !double.IsFinite(logicalMs)) return false;
            if (!HasValue)
            { TimeMs = logicalMs; HasValue = true; Paused = paused; return true; }
            Paused = paused;
            if (paused) return true;
            MovedBackward = logicalMs < TimeMs;
            TimeMs = logicalMs;
            return true;
        }
        internal void Reset() { TimeMs = 0; HasValue = false; Paused = false; MovedBackward = false; }
    }
}
