using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
#endif
using UnityEngine;
using UnityEngine.UI;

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
        private static readonly Vector2 LabelSize = new Vector2(600f, 52f);

        private static bool _checkedLayout;
        private static bool _validLayout;
        private static IntPtr _payloadField;
        private static bool _failed;
        private static GameObject _ownedCanvas;
        private static Text _label;
        private static MeshRenderer _backing;
        private static IntPtr _backingOwner;
        private static float _backingWidth;
        private static long _shownValue = -1;

        internal static bool Enabled { get; set; }

        internal static void LateTick()
        {
            try
            {
                if (!Enabled || _failed || !SupportsCurrentLayout() ||
                    !TryReadSnapshot(out var hud, out var snapshot) ||
                    !StandardScoreProjection.TryProject(snapshot, out long projected) ||
                    !TryShow(hud, projected))
                    Hide();
            }
            catch (Exception e)
            {
                _failed = true;
                Dispose();
                ChartExtMod.Log.Warning("[ScoreHUD] projection disabled: " + e.Message);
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

        private static bool TryReadSnapshot(out ScoreContainer hud, out StandardScoreSnapshot snapshot)
        {
            hud = null;
            snapshot = default;
            if (AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart ||
                (byte)Il2Cpp_E._VD._a != 2)
                return false;

            var scene = GameScene._xn;
            var player = LogicalNotePlayer._Qe;
            if (scene == null || player == null || !scene.isActiveAndEnabled ||
                !player.isActiveAndEnabled || scene.gameObject.Pointer != player.gameObject.Pointer)
                return false;

            var pause = scene.pauseLayer;
            var feedback = scene._NN;
            if (pause == null || pause.gameObject.activeInHierarchy || feedback == null || feedback.Count != 0)
                return false;

            var judge = GameScene._DN;
            var mode = judge?._wEA;
            if (mode == null ||
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<Il2Cpp_E._xe>.NativeClassPtr)
                return false;

            var score = judge._Lz();
            var compiled = player._ve;
            hud = scene.scoreContainer;
            if (score == null || compiled == null || hud == null || !hud.isActiveAndEnabled ||
                (byte)score._bCb != 3 || score._aCb || hud._GpA != score._DCb || !IsPlainFreeplay())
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

        private static bool TryShow(ScoreContainer hud, long value)
        {
            var backing = hud.backingFreeplay;
            if (backing == null || !backing.isActiveAndEnabled)
                return false;

            if (_backingOwner != backing.Pointer)
            {
                _backingOwner = backing.Pointer;
                _backing = backing.GetComponent<MeshRenderer>();
                _backingWidth = backing.constrained2DTransform.sizeInPixels.x;
            }
            if (_backing == null || !_backing.enabled)
                return false;

            Bounds bounds = _backing.bounds;
            float scale = bounds.size.x / _backingWidth;
            if (!float.IsFinite(scale) || scale <= 0f)
                return false;

            if (_label == null)
                CreateLabel(hud.gameObject.layer);

            var placement = _ownedCanvas.transform;
            Vector3 bottomLeft = bounds.min;
            var position = new Vector3(bottomLeft.x + 48f * scale, bottomLeft.y - 12f * scale, bottomLeft.z);
            var rotation = _backing.transform.rotation;
            if (placement.position != position || placement.rotation != rotation)
                placement.SetPositionAndRotation(position, rotation);
            if (placement.localScale.x != scale)
                placement.localScale = new Vector3(scale, scale, scale);

            if (value != _shownValue)
            {
                _label.text = "MAX  " + value.ToString("D9", CultureInfo.InvariantCulture);
                _shownValue = value;
            }
            if (!_ownedCanvas.activeSelf)
                _ownedCanvas.SetActive(true);
            return true;
        }

        private static void CreateLabel(int layer)
        {
            var owner = new GameObject("IFCE Projected Score");
            try
            {
                owner.SetActive(false);
                owner.layer = layer;
                var canvas = owner.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                var labelObject = new GameObject("Value");
                labelObject.layer = layer;
                labelObject.transform.SetParent(owner.transform, false);
                var label = labelObject.AddComponent<Text>();
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (label.font == null)
                    throw new InvalidOperationException("HUD font missing");
                label.fontSize = 34;
                label.color = Color.white;
                label.alignment = TextAnchor.UpperLeft;
                label.raycastTarget = false;
                label.rectTransform.pivot = new Vector2(0f, 1f);
                label.rectTransform.sizeDelta = LabelSize;
                var outline = labelObject.AddComponent<Outline>();
                outline.effectColor = Color.black;
                _ownedCanvas = owner;
                _label = label;
                _shownValue = -1;
            }
            catch
            {
                UnityEngine.Object.Destroy(owner);
                throw;
            }
        }

        private static void Hide()
        {
            if (_ownedCanvas != null && _ownedCanvas.activeSelf)
                _ownedCanvas.SetActive(false);
            _backing = null;
            _backingOwner = IntPtr.Zero;
        }

        internal static void Dispose()
        {
            var owned = _ownedCanvas;
            _ownedCanvas = null;
            _label = null;
            _backing = null;
            _backingOwner = IntPtr.Zero;
            _shownValue = -1;
            if (owned == null)
                return;

            try { owned.SetActive(false); }
            catch { }
            try { UnityEngine.Object.Destroy(owned); }
            catch { }
        }
    }
}
