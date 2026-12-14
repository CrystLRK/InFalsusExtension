using System;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Audio;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// Keeps the native judge in the gameplay state through the chart tail.
    /// The game can leave gameplay when its internal audio worker ends, which
    /// may be before the final SkyArea. This guard restores `_VD._a = 2` only
    /// in the tail window, then releases it after the chart end + 1s or the
    /// audio end + 1s (whichever is later).
    /// </summary>
    internal static class GameplayStateGuard
    {
        private const string VerifiedGameHash =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private static bool _layoutChecked;
        private static bool _layoutValid;
        private static IntPtr _ownerJudge;
        private static IntPtr _ownerPlayer;
        private static int _generation = -1;
        private static int _compileGeneration = -1;
        private static double _lastEndMs;
        private static double _forceStartMs;
        private static double _restoreAtMs;
        private static double _audioEndMs;
        private static bool _forcing;
        private static bool _finishTimeApplied;

        internal static void Reset()
        {
            _generation = -1;
            _compileGeneration = -1;
            _lastEndMs = 0.0;
            _forceStartMs = 0.0;
            _restoreAtMs = 0.0;
            _audioEndMs = 0.0;
            _forcing = false;
            _finishTimeApplied = false;
            _ownerJudge = IntPtr.Zero;
            _ownerPlayer = IntPtr.Zero;
        }

        internal static void Tick()
        {
            try
            {
                ChartRuntimeFrame frame = ChartRuntimeContext.Current;
                if (!HasValidOwner(frame, ChartExtState.ChartGeneration,
                        ChartExtState.LastChartName) || !ValidateWriteBoundary())
                    return;
                var tail = frame.JudgmentTail;
                if (tail.Player == IntPtr.Zero || tail.Compile != ChartExtState.CompileGeneration)
                    return;
                Il2Cpp_E._VD judge = GameScene._DN;
                if (judge is null ||
                    judge.Pointer == IntPtr.Zero)
                    return;
                LogicalNotePlayer player = LogicalNotePlayer._Qe;
                if (player is null || player.Pointer != tail.Player)
                    return;
                if (_generation != frame.Generation || _compileGeneration != tail.Compile ||
                    _ownerJudge != judge.Pointer || _ownerPlayer != player.Pointer)
                {
                    PrepareWindow(tail.EndMs);
                    _generation = frame.Generation;
                    _compileGeneration = tail.Compile;
                    _ownerJudge = judge.Pointer;
                    _ownerPlayer = player.Pointer;
                    _forcing = false;
                    _finishTimeApplied = false;
                }
                if (_lastEndMs <= 0.0)
                    return;
                if (!_finishTimeApplied)
                    _finishTimeApplied = ApplyNativeFinishTime(_audioEndMs);
                double now = judge._c * 1000.0;
                if (!double.IsFinite(now)) return;
                if (now < _forceStartMs)
                    return;
                if (now > _restoreAtMs)
                {
                    if (_forcing)
                    {
                        WriteState(0);
                        _forcing = false;
                    }
                    return;
                }
                if (TimingGroupRuntime.IsPauseLayerActive())
                    return;
                if ((byte)Il2Cpp_E._VD._a != 2)
                {
                    WriteState(2);
                    _forcing = true;
                }
            }
            catch
            {
            }
        }

        private static void PrepareWindow(double judgmentEndMs)
        {
            _lastEndMs = judgmentEndMs;
            for (int i = 0;
                 i < ChartExtState.SceneControls.Count;
                 i++)
            {
                ChartExtState.SceneControlEntry entry =
                    ChartExtState.SceneControls[i];
                if (entry.Mode == ChartExtState.SceneScreen &&
                    entry.TimeMs + entry.DurationMs > _lastEndMs)
                    _lastEndMs =
                        entry.TimeMs + entry.DurationMs;
            }
            if (_lastEndMs <= 0.0)
                return;
            double audioEndMs = _lastEndMs + 3000.0;
            if (CustomSongAudioController
                    .TryGetGameplayLengthMs(out uint lengthMs) &&
                lengthMs > 0)
                audioEndMs = lengthMs;
            _forceStartMs = _lastEndMs - 5000.0;
            _restoreAtMs = Math.Max(
                _lastEndMs + 1000.0,
                audioEndMs + 1000.0);
            _audioEndMs = audioEndMs;
        }

        private static bool ApplyNativeFinishTime(
            double audioEndMs)
        {
            try
            {
                LogicalNotePlayer player =
                    LogicalNotePlayer._Qe;
                if (player is null ||
                    player.Pointer == IntPtr.Zero)
                    return false;
                if (player.Pointer != _ownerPlayer) return false;
                double desired = Math.Max(_lastEndMs + 1000.0, audioEndMs + 1000.0);
                double finish = player._Xe;
                if (double.IsFinite(finish) && finish < desired)
                    player._Xe = desired;
                double forceComplete = player._xe;
                double target = _lastEndMs - 1000.0;
                if (double.IsFinite(forceComplete) && target > 0.0 &&
                    Math.Abs(forceComplete - target) > 0.5)
                    player._xe = target;
            }
            catch
            {
                return false;
            }
            return true;
        }

        internal static bool HasValidOwner(ChartRuntimeFrame frame,
            int generation, string chartKey)
        {
            return frame != null && frame.IsExtension &&
                frame.Generation == generation &&
                string.Equals(frame.ChartKey, chartKey, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ValidateWriteBoundary()
        {
            GameBuildProfile profile = BuildProfile.Current;
            if (profile.Abi == null || !profile.CoreAbiValidated ||
                !profile.Supports(NativeCapability.NativeRead | NativeCapability.AudioOffset) ||
                !string.Equals(profile.GameAssemblyHash, VerifiedGameHash,
                    StringComparison.OrdinalIgnoreCase)) return false;
            if (_layoutChecked) return _layoutValid;
            _layoutChecked = true;
            IntPtr player = Il2CppClassPointerStore<LogicalNotePlayer>.NativeClassPtr;
            IntPtr judge = Il2CppClassPointerStore<Il2Cpp_E._VD>.NativeClassPtr;
            _layoutValid = player != IntPtr.Zero && judge != IntPtr.Zero &&
                InteropUtil.FieldOffset(player, "_xe") == 0x60 &&
                InteropUtil.FieldOffset(player, "_Xe") == 0x68 &&
                InteropUtil.FieldOffset(judge, "_nEA") == 0 &&
                InteropUtil.FieldOffset(judge, "_NEA") == 1;
            return _layoutValid;
        }

        private static void WriteState(byte value)
        {
            // Called only inside the authenticated, same-generation tail path.
            // The generated field accessors resolve static storage through the
            // current metadata; no image RVA or IL2CPP class-header offset.
            Il2Cpp_E._VD._nEA = (Il2Cpp_E._VD._WD)value;
            Il2Cpp_E._VD._NEA = (Il2Cpp_E._VD._WD)value;
        }
    }
}
