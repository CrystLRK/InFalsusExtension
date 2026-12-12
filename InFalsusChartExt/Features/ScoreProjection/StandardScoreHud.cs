using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2Cppifapp.Game.Tweens;
using Il2Cpp_m;
using ScoreText = Il2CppFastText.FastText;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
using ifapp.Game.Tweens;
using _m;
using ScoreText = FastText.FastText;
#endif

namespace InFalsusChartExt
{
    internal static class StandardScoreHud
    {
        private const string GameHash =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash =
            "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";

        // _Rb takes the live slice of _cd at _Dd, rather than the backing array length.
        private const int CompiledRecordMemoryOffset = 0xB0;
        private const int RecordMemoryLengthOffset = 0x0C;
        private const int PayloadSize = 0x1B8;
        private const int StoryOffset = 0x00;
        private const int EncounterOffset = 0x20;
        private const int ModeOffset = 0x24;
        private const int SpecialSceneOffset = 0x25;

        private static bool _checkedLayout;
        private static bool _validLayout;
        private static IntPtr _payloadField;
        private static bool _failed;
        private static ScoreContainer _owner;
        private static long _shownValue;
        private static long _actualValue;

        internal static bool Enabled { get; set; }

        internal static void LateTick()
        {
            try
            {
                if (!Enabled || _failed || !SupportsCurrentLayout() || !TryGetContext(out var hud))
                {
                    RestoreActualScore();
                    return;
                }
                if (_owner != null && _owner != hud)
                    RestoreActualScore();
                var feedback = GameScene._xn._NN;
                if (feedback != null && feedback.Count != 0)
                    return;
                if (TryReadSnapshot(hud, out var snapshot) &&
                    StandardScoreProjection.TryProject(snapshot, out long projected) &&
                    ShowProjection(hud, snapshot.NativeScore, projected))
                    return;
                RestoreActualScore();
            }
            catch (Exception e)
            {
                DisableProjection(e);
            }
        }

        [HarmonyPatch(typeof(ScoreContainer), "_pCA")]
        private static class NativeDisplay
        {
            [HarmonyPrepare]
            private static bool Prepare() => BuildProfile.Supports(NativeCapability.NativeRead);

            [HarmonyPrefix]
            private static bool Prefix(ScoreContainer __instance, long __0)
            {
                if ((!Enabled || _failed) && _owner == null) return true;
                try
                {
                    if (!Enabled || _failed || !SupportsCurrentLayout() ||
                        !TryGetContext(out var hud) || hud != __instance)
                    {
                        if (_owner != null && _owner == __instance)
                        {
                            _actualValue = __0;
                            RestoreActualScore();
                        }
                        return true;
                    }
                    if (_owner == hud)
                    {
                        // Feedback can arrive in batches. The true score remains
                        // available while the matching snapshot settles.
                        _actualValue = __0;
                        return false;
                    }
                    return !TryReadSnapshot(hud, out var snapshot) || snapshot.NativeScore != __0 ||
                        !StandardScoreProjection.TryProject(snapshot, out long projected) ||
                        !ShowProjection(hud, snapshot.NativeScore, projected);
                }
                catch (Exception error)
                {
                    DisableProjection(error);
                    return true;
                }
            }
        }

        private static bool SupportsCurrentLayout()
        {
            if (_checkedLayout)
                return _validLayout;

            _checkedLayout = true;
            var profile = BuildProfile.Current;
            _validLayout = profile.Abi != null && profile.Supports(NativeCapability.NativeRead) &&
                string.Equals(profile.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(profile.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase) &&
                InteropUtil.FieldOffset(Il2CppClassPointerStore<Il2Cpp_b._T>.NativeClassPtr, "_cd") ==
                    CompiledRecordMemoryOffset &&
                InteropUtil.FieldOffset(Il2CppClassPointerStore<Il2Cpp_b._T>.NativeClassPtr, "_Dd") == 0xD8 &&
                TryResolvePayloadField();
            return _validLayout;
        }

        private static bool TryResolvePayloadField()
        {
            IntPtr payloadClass = Il2CppClassPointerStore<Il2Cpp_b._nG>.NativeClassPtr;
            if (payloadClass == IntPtr.Zero)
                return false;

            uint alignment = 0;
            const int boxedHeader = 0x10;
            if (IL2CPP.il2cpp_class_value_size(payloadClass, ref alignment) != PayloadSize ||
                InteropUtil.FieldOffset(payloadClass, "_GYA") != boxedHeader + StoryOffset ||
                InteropUtil.FieldOffset(payloadClass, "_HYA") != boxedHeader + EncounterOffset ||
                InteropUtil.FieldOffset(payloadClass, "_iYA") != boxedHeader + ModeOffset ||
                InteropUtil.FieldOffset(payloadClass, "_IYA") != boxedHeader + SpecialSceneOffset)
                return false;

            _payloadField = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<GameScene>.NativeClassPtr, "_dN");
            return _payloadField != IntPtr.Zero;
        }

        private static unsafe bool IsPlainFreeplay()
        {
            // Same field-read ABI as the generated _dN getter, without boxing the
            // launch value or interpreting the references embedded in it.
            byte* payload = stackalloc byte[PayloadSize];
            IL2CPP.il2cpp_field_static_get_value(_payloadField, payload);
            return payload[ModeOffset] == 3 && payload[SpecialSceneOffset] == 0 &&
                *(uint*)(payload + StoryOffset) == 0 && *(int*)(payload + EncounterOffset) == 0;
        }

        private static bool TryGetContext(out ScoreContainer hud)
        {
            hud = null;
            // This reads the live score for either manual or simulated input.
            // Autoplay's record and save protection owns its own lifecycle.
            if ((byte)Il2Cpp_E._VD._a != 2)
                return false;

            var scene = GameScene._xn;
            var player = LogicalNotePlayer._Qe;
            if (scene == null || player == null || !player.isActiveAndEnabled ||
                scene.gameObject.Pointer != player.gameObject.Pointer)
                return false;
            // Practice advances this exact scene manually while its Unity driver is disabled.
            if (!scene.isActiveAndEnabled && !PracticeRuntime.OwnsScoreDisplay(scene))
                return false;

            var judge = GameScene._DN;
            var mode = judge?._wEA;
            if (mode == null ||
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<Il2Cpp_E._xe>.NativeClassPtr)
                return false;

            hud = scene.scoreContainer;
            return hud != null && hud.isActiveAndEnabled && IsPlainFreeplay();
        }

        internal static bool TryReadJudgments(out StandardScoreSnapshot snapshot)
        {
            snapshot = default;
            return !ReplayNativeWatch.OwnsActiveGame && SupportsCurrentLayout() &&
                TryGetContext(out var hud) && TryReadSnapshot(hud, out snapshot);
        }

        private static bool TryReadSnapshot(ScoreContainer hud, out StandardScoreSnapshot snapshot)
        {
            snapshot = default;
            var scene = GameScene._xn;
            var feedback = scene._NN;
            if (scene.scoreContainer != hud || feedback == null || feedback.Count != 0)
                return false;
            var score = GameScene._DN?._Lz();
            var compiled = LogicalNotePlayer._Qe?._ve;
            if (score == null || compiled == null || hud == null || !hud.isActiveAndEnabled ||
                (byte)score._bCb != 3 || score._aCb)
                return false;

            // The owners are rooted by the current native scene during this
            // main-thread read. No record buffer or address survives the call.
            IntPtr memory = compiled.Pointer + CompiledRecordMemoryOffset;
            int count = compiled._Dd;
            int memoryLength = Marshal.ReadInt32(memory, RecordMemoryLengthOffset) & int.MaxValue;
            if (Marshal.ReadIntPtr(memory) == IntPtr.Zero || count > memoryLength)
                return false;

            snapshot = new StandardScoreSnapshot(
                count, score._cCb, score._CCb, score._gCb, score._GCb,
                score._hCb, score._HCb, score._iCb, score._ICb, score._DCb);
            return true;
        }

        private static bool ShowProjection(ScoreContainer hud, long actual, long projected)
        {
            bool continuing = _owner == hud;
            _actualValue = actual;
            if (continuing && _shownValue == projected) return true;
            _owner = hud;
            if (!WriteDigits(hud, projected, continuing && projected > _shownValue))
            {
                _owner = null;
                return false;
            }
            _shownValue = projected;
            return true;
        }

        private static bool WriteDigits(ScoreContainer hud, long value, bool animate)
        {
            var digits = hud.scoreText;
            if (digits == null || digits.Length == 0) return false;
            for (int i = 0; i < digits.Length; i++)
                if (digits[i] == null) return false;
            for (int i = 0; i < digits.Length; i++)
            {
                var text = digits[i];
                if (animate)
                    _qi._TqA(_shownValue, value, text, text.gameObject, true, 0.5f, true);
                else
                {
                    TweenExtension.CancelTweens(text.gameObject);
                    _bI._MsA(text, value, ScoreText.UpdateType.Default, false, false);
                }
            }
            return true;
        }

        private static void RestoreActualScore()
        {
            var hud = _owner;
            _owner = null;
            if (hud != null && WriteDigits(hud, _actualValue, animate: false))
                hud._GpA = _actualValue;
        }

        private static void DisableProjection(Exception error)
        {
            _failed = true;
            Dispose();
            ChartExtMod.Log.Warning("[ScoreHUD] projection disabled: " + error.Message);
        }

        internal static void Dispose()
        {
            try { RestoreActualScore(); }
            catch { }
        }
    }
}
