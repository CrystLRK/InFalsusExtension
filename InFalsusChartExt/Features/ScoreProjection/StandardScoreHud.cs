using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2Cppifapp.Game.Tweens;
using IfceRef0140;
using ScoreText = Il2CppFastText.FastText;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
using ifapp.Game.Tweens;
using IfceRef0144;
using ScoreText = FastText.FastText;
#endif

namespace InFalsusChartExt
{
    internal static class StandardScoreHud
    {

        // _Rb takes the live slice of _cd at _Dd, rather than the backing array length.
        private const int CompiledRecordMemoryOffset = 0xB0;
        private const int RecordMemoryLengthOffset = 0x0C;
        private const int PayloadSize = NativeLayoutCatalog.LaunchPayloadSize;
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
                var feedback = GameScene.IfceRef0034.IfceRef0285;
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

        [HarmonyPatch(typeof(ScoreContainer), "IfceLookup0132")]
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
                profile.SupportsFeature(VerifiedFeature.StandardScoreHud) &&
                InteropUtil.FieldOffset(Il2CppClassPointerStore<IfceRef0008.IfceRef0024>.NativeClassPtr, "IfceLookup0133") ==
                    CompiledRecordMemoryOffset &&
                InteropUtil.FieldOffset(Il2CppClassPointerStore<IfceRef0008.IfceRef0024>.NativeClassPtr, "IfceLookup0134") == 0xD8 &&
                TryResolvePayloadField();
            return _validLayout;
        }

        private static bool TryResolvePayloadField()
        {
            IntPtr payloadClass = Il2CppClassPointerStore<IfceRef0008.IfceRef0064>.NativeClassPtr;
            if (payloadClass == IntPtr.Zero)
                return false;

            uint alignment = 0;
            const int boxedHeader = 0x10;
            if (IL2CPP.il2cpp_class_value_size(payloadClass, ref alignment) != PayloadSize ||
                InteropUtil.FieldOffset(payloadClass, "IfceLookup0135") != boxedHeader + StoryOffset ||
                InteropUtil.FieldOffset(payloadClass, "IfceLookup0136") != boxedHeader + EncounterOffset ||
                InteropUtil.FieldOffset(payloadClass, "IfceLookup0137") != boxedHeader + ModeOffset ||
                InteropUtil.FieldOffset(payloadClass, "IfceLookup0138") != boxedHeader + SpecialSceneOffset)
                return false;

            _payloadField = IL2CPP.GetIl2CppField(Il2CppClassPointerStore<GameScene>.NativeClassPtr, "IfceLookup0075");
            return _payloadField != IntPtr.Zero &&
                (IL2CPP.il2cpp_field_get_flags(_payloadField) & 0x10) != 0 &&
                IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(_payloadField)) == payloadClass;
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
            if ((byte)IfceRef0010.IfceRef0026.IfceRef0001 != 2)
                return false;

            var scene = GameScene.IfceRef0034;
            var player = LogicalNotePlayer.IfceRef0028;
            if (scene == null || player == null || !player.isActiveAndEnabled ||
                scene.gameObject.Pointer != player.gameObject.Pointer)
                return false;
            // Practice advances this exact scene manually while its Unity driver is disabled.
            if (!scene.isActiveAndEnabled && !PracticeRuntime.OwnsScoreDisplay(scene))
                return false;

            var judge = GameScene.IfceRef0224;
            var mode = judge?.IfceRef0271;
            if (mode == null ||
#if LAYER_CANVAS
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<IfceRef0010.IfceRef0408>.NativeClassPtr)
#else
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<IfceRef0010.IfceRef0226>.NativeClassPtr)
#endif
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
            var scene = GameScene.IfceRef0034;
            var feedback = scene.IfceRef0285;
            if (scene.scoreContainer != hud || feedback == null || feedback.Count != 0)
                return false;
            var score = GameScene.IfceRef0224?.IfceRef0270();
            var compiled = LogicalNotePlayer.IfceRef0028?.IfceRef0222;
            if (score == null || compiled == null || hud == null || !hud.isActiveAndEnabled ||
                (byte)score.IfceRef0277 != 3 || score.IfceRef0276)
                return false;

            // The owners are rooted by the current native scene during this
            // main-thread read. No record buffer or address survives the call.
            IntPtr memory = compiled.Pointer + CompiledRecordMemoryOffset;
            int count = compiled.IfceRef0267;
            int memoryLength = Marshal.ReadInt32(memory, RecordMemoryLengthOffset) & int.MaxValue;
            if (Marshal.ReadIntPtr(memory) == IntPtr.Zero || count > memoryLength)
                return false;

            snapshot = new StandardScoreSnapshot(
                count, score.IfceRef0293, score.IfceRef0294, score.IfceRef0295, score.IfceRef0296,
                score.IfceRef0297, score.IfceRef0298, score.IfceRef0299, score.IfceRef0300, score.IfceRef0301);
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
                    IfceRef0214.IfceRef0362(_shownValue, value, text, text.gameObject, true, 0.5f, true);
                else
                {
                    TweenExtension.CancelTweens(text.gameObject);
                    IfceRef0363.IfceRef0364(text, value, ScoreText.UpdateType.Default, false, false);
                }
            }
            return true;
        }

        private static void RestoreActualScore()
        {
            var hud = _owner;
            _owner = null;
            if (hud != null && WriteDigits(hud, _actualValue, animate: false))
                hud.IfceRef0365 = _actualValue;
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
