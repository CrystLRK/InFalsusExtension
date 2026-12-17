// Code organization: native ABI layout catalog. Runtime behavior is unchanged.
using System;
using System.Text;
using Il2CppInterop.Runtime;

namespace InFalsusChartExt
{
    /// <summary>
    /// Central native ABI values shared by raw-access modules. Values here are
    /// build-layout data, not feature policy. Known builds are validated field
    /// by field before features that write through these offsets are enabled.
    /// </summary>
    internal static class NativeLayoutCatalog
    {
        // Size of the unboxed launch value copied by il2cpp_field_static_get_value.
#if LAYER_CANVAS
        internal const int LaunchPayloadSize = 456;
        internal const int LaunchDifficultyOffset = 440;
#else
        internal const int LaunchPayloadSize = 440;
        internal const int LaunchDifficultyOffset = 432;
#endif
        internal static readonly int SideCount = Abi("NativeLayoutCatalog", "SideCount");
        internal static readonly int NoteStride = Abi("NativeLayoutCatalog", "NoteStride");
        internal static readonly int BoxedValueHeader = Abi("NativeLayoutCatalog", "BoxedValueHeader");
        internal static readonly int ArrayLengthOffset = Abi("NativeLayoutCatalog", "ArrayLengthOffset");
        internal static readonly int ArrayDataOffset = Abi("NativeLayoutCatalog", "ArrayDataOffset");

        internal static class Runtime
        {
            internal static readonly int CachedPointer = Abi("Runtime", "CachedPointer");
            internal static readonly int ListItems = Abi("Runtime", "ListItems");
            internal static readonly int ListCount = Abi("Runtime", "ListCount");
            internal static readonly int MemoryObject = Abi("Runtime", "MemoryObject");
            internal static readonly int MemoryIndex = Abi("Runtime", "MemoryIndex");
            internal static readonly int MemoryLength = Abi("Runtime", "MemoryLength");
            internal static readonly int OperationInternalHandle = Abi("Runtime", "OperationInternalHandle");
            internal static readonly int OperationVersion = Abi("Runtime", "OperationVersion");
            internal static readonly int OperationPadding = Abi("Runtime", "OperationPadding");
            internal static readonly int OperationLocationName = Abi("Runtime", "OperationLocationName");
        }

        internal static class CompiledSide
        {
            internal static readonly int PositionArray = Abi("CompiledSide", "PositionArray");
            internal static readonly int MemoryObject = Abi("CompiledSide", "MemoryObject");
            internal static readonly int MemoryIndex = Abi("CompiledSide", "MemoryIndex");
            internal static readonly int MemoryCount = Abi("CompiledSide", "MemoryCount");
        }

        internal static class Note
        {
            internal static readonly int Id = Abi("Note", "Id");
            internal static readonly int Group = Abi("Note", "Group");
            internal static readonly int Side = Abi("Note", "Side");
            internal static readonly int Type = Abi("Note", "Type");
            internal static readonly int StartMs = Abi("Note", "StartMs");
            internal static readonly int EndMs = Abi("Note", "EndMs");
            internal static readonly int PackedStart = Abi("Note", "PackedStart");
            internal static readonly int PackedEnd = Abi("Note", "PackedEnd");
            internal static readonly int PackedStartWidth = Abi("Note", "PackedStartWidth");
            internal static readonly int PackedEndWidth = Abi("Note", "PackedEndWidth");
            internal static readonly int Lane = Abi("Note", "Lane");
            internal static readonly int StartCenter = Abi("Note", "StartCenter");
            internal static readonly int EndCenter = Abi("Note", "EndCenter");
            internal static readonly int StartWidth = Abi("Note", "StartWidth");
            internal static readonly int EndWidth = Abi("Note", "EndWidth");
            internal static readonly int RuntimeLead = Abi("Note", "RuntimeLead");
            internal static readonly int Consumed = Abi("Note", "Consumed");
            internal static readonly int Flags = Abi("Note", "Flags");
            internal static readonly int LaneFirst = Abi("Note", "LaneFirst");
            internal static readonly int LaneLast = Abi("Note", "LaneLast");
        }

        internal static class Compiled
        {
            internal static readonly int RecordDictionary = Abi("Compiled", "RecordDictionary");
            internal static readonly int WarpMemoryObject = Abi("Compiled", "WarpMemoryObject");
            internal static readonly int WarpMemoryIndex = Abi("Compiled", "WarpMemoryIndex");
            internal static readonly int WarpMemoryLength = Abi("Compiled", "WarpMemoryLength");
            internal static readonly int WarpEntryStride = Abi("Compiled", "WarpEntryStride");
            internal static readonly int WarpEntryEnd = Abi("Compiled", "WarpEntryEnd");
        }

        internal static class Record
        {
            internal static readonly int Stride = Abi("Record", "Stride");
            internal static readonly int GlobalIndex = Abi("Record", "GlobalIndex");
            internal static readonly int RelativeTime = Abi("Record", "RelativeTime");
            internal static readonly int Judgment = Abi("Record", "Judgment");
            internal static readonly int Final = Abi("Record", "Final");
            internal static readonly int ConversionMarker = Abi("Record", "ConversionMarker");
        }

        internal static class SkyJudge
        {
            // _pEA input-contact states and _qEA per-record continuation bits
            // consumed by _pz. Array data begins at ArrayDataOffset.
            internal static readonly int InputStates = Abi("SkyJudge", "InputStates");
            internal static readonly int RecordStates = Abi("SkyJudge", "RecordStates");
            internal static readonly int InputStateStride = Abi("SkyJudge", "InputStateStride");
            internal static readonly int InputHeld = Abi("SkyJudge", "InputHeld");
            internal static readonly int InputPressed = Abi("SkyJudge", "InputPressed");
            internal static readonly int InputConsumed = Abi("SkyJudge", "InputConsumed");
            internal static readonly int InputPressedAt = Abi("SkyJudge", "InputPressedAt");
            internal static readonly int InputLastInput = Abi("SkyJudge", "InputLastInput");
            internal static readonly int RecordStateContinuation = Abi("SkyJudge", "RecordStateContinuation");
            // Current horizontal position of the native sky cursor.
            internal static readonly int CursorX = Abi("SkyJudge", "CursorX");
            // _VD._oEA raw pointer/cursor before clamping.
            internal static readonly int CursorRaw = Abi("SkyJudge", "CursorRaw");
            // Backing field for _VD._c, the chart clock in seconds.
            internal static readonly int ChartTime = Abi("SkyJudge", "ChartTime");
            // _VD._OEA sky coverage protection and current space-covered state.
            internal static readonly int WarningTime = Abi("SkyJudge", "WarningTime");
            internal static readonly int PenaltyTime = Abi("SkyJudge", "PenaltyTime");
            internal static readonly int InWindow = Abi("SkyJudge", "InWindow");
            internal static readonly int SpaceCovered = Abi("SkyJudge", "SpaceCovered");
            internal static readonly int StartOk = Abi("SkyJudge", "StartOk");
            // Queue<ValueTuple<long,int,int,long,Vector3>> filled by _Oz
            // and consumed by _Tz before GameScene._Mk.
            internal static readonly int PendingPresentation = Abi("SkyJudge", "PendingPresentation");
        }

        internal static class GameSceneAudio
        {
            // Native _Sh event layout dispatched by GameScene._Mk.
            internal static readonly int ShStride = Abi("GameSceneAudio", "ShStride");
            internal static readonly int ShType = Abi("GameSceneAudio", "ShType");
            internal static readonly int ShBool = Abi("GameSceneAudio", "ShBool");
            internal static readonly int HoldBus = Abi("GameSceneAudio", "HoldBus");
            internal static readonly int HoldBusRunning = Abi("GameSceneAudio", "HoldBusRunning");
        }

        // Bind a named instance field once, before treating a native reference as a pool.
        // Keep failures local: a bad optional preview field must not poison Track's initializer.
        internal sealed class TrackPool
        {
            private readonly string _role;
            private readonly bool _hold;
            private bool _checked, _reported;
            private int _offset;
            private IntPtr _poolClass;

            internal TrackPool(string role, bool hold = false)
            {
                _role = role;
                _hold = hold;
            }

            private void Reject(string reason)
            {
                if (_reported) return;
                _reported = true;
                ChartExtMod.Log.Warning($"[Track pool] {_role}: {reason}");
            }

            private void Bind(IntPtr trackClass)
            {
                _checked = true;
                try
                {
                    var profile = NativeAbiProfileStore.Selected;
                    string name = profile.String("Track", _role + "PoolField");
                    int offset = profile.Int("Track", _role + "PoolOffset");
                    string expected = profile.String("Track", _hold ? "HoldPoolClass" : "PlainPoolClass");
                    var field = IL2CPP.il2cpp_class_get_field_from_name(trackClass, name);
                    if (field == IntPtr.Zero || (IL2CPP.il2cpp_field_get_flags(field) & 0x10) != 0 ||
                        offset < 16 || offset % IntPtr.Size != 0 || IL2CPP.il2cpp_field_get_offset(field) != offset)
                        throw new InvalidOperationException("Track field mismatch");
                    var type = IL2CPP.il2cpp_field_get_type(field);
                    var klass = type == IntPtr.Zero ? IntPtr.Zero : IL2CPP.il2cpp_class_from_type(type);
                    // The wrapper exposes this exact native field as a property. Match its
                    // closed type, not the runtime's formatted generic name.
                    var wrapper = typeof(Il2Cppifapp.Game.Scenes.Game.Track).GetProperty(name,
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic)?.PropertyType;
                    if (klass == IntPtr.Zero || wrapper == null || IL2CPP.il2cpp_class_is_valuetype(klass) ||
                        IL2CPP.il2cpp_class_get_namespace_(klass) + "." + IL2CPP.il2cpp_class_get_name_(klass) != expected ||
                        wrapper.IsGenericType != _hold ||
                        (_hold && (wrapper.GetGenericArguments().Length != 1 ||
                            wrapper.GetGenericArguments()[0] != typeof(Il2Cppifapp.Game.Scenes.Game.HoldNoteV2))) ||
                        Il2CppClassPointerStore.GetNativeClassPointer(wrapper) != klass)
                        throw new InvalidOperationException("Track pool type mismatch");
                    _offset = offset;
                    _poolClass = klass;
                }
                catch (Exception error) { Reject(error.Message); }
            }

            internal IntPtr Read(IntPtr track)
            {
                if (track == IntPtr.Zero) return IntPtr.Zero;
                if (!_checked) Bind(IL2CPP.il2cpp_object_get_class(track));
                if (_poolClass == IntPtr.Zero) return IntPtr.Zero;
                var pool = System.Runtime.InteropServices.Marshal.ReadIntPtr(track, _offset);
                if (pool == IntPtr.Zero || IL2CPP.il2cpp_object_get_class(pool) == _poolClass) return pool;
                Reject("Unexpected pool instance");
                return IntPtr.Zero;
            }
        }

        internal static class Track
        {
            internal static readonly int RightLaneElements = Abi("Track", "RightLaneElements");
            internal static readonly int RightLaneAnchor = Abi("Track", "RightLaneAnchor");
            internal static readonly int RightLaneRenderer = Abi("Track", "RightLaneRenderer");
            internal static readonly int LeftLaneRenderer = Abi("Track", "LeftLaneRenderer");
            internal static readonly int LeftLaneJudgementLine = Abi("Track", "LeftLaneJudgementLine");
            internal static readonly int MasterScene = Abi("Track", "MasterScene");
            internal static readonly int SkyCursor = Abi("Track", "SkyCursor");
            internal static readonly int SkyCursorRenderer = Abi("Track", "SkyCursorRenderer");
            internal static readonly int SkyGhostCursor = Abi("Track", "SkyGhostCursor");
            internal static readonly int CursorExtrasContainer = Abi("Track", "CursorExtrasContainer");
            internal static readonly int SkyJudgementLineGlowRenderer = Abi("Track", "SkyJudgementLineGlowRenderer");
            internal static readonly int NotesContainer = Abi("Track", "NotesContainer");
            internal static readonly int LeftWallRenderer = Abi("Track", "LeftWallRenderer");
            internal static readonly int RightWallRenderer = Abi("Track", "RightWallRenderer");
            internal static readonly int RuntimeRenderers = Abi("Track", "RuntimeRenderers");
            internal static readonly int HomePosition = Abi("Track", "HomePosition");
            internal static readonly int CenterRotation = Abi("Track", "CenterRotation");
            internal static readonly int HoldRotation = Abi("Track", "HoldRotation");
            internal static readonly int RestPosition = Abi("Track", "RestPosition");
            internal static readonly int RestRotation = Abi("Track", "RestRotation");
            internal static readonly int SideLeftPosition = Abi("Track", "SideLeftPosition");
            internal static readonly int SideLeftRotation = Abi("Track", "SideLeftRotation");
            internal static readonly int SideRightPosition = Abi("Track", "SideRightPosition");
            internal static readonly int SideRightRotation = Abi("Track", "SideRightRotation");
            internal static readonly int CenterScaleX = Abi("Track", "CenterScaleX");
            internal static readonly int CenterScaleY = Abi("Track", "CenterScaleY");
            internal static readonly int CenterScaleZ = Abi("Track", "CenterScaleZ");
            internal static readonly int SideScaleVector = Abi("Track", "SideScaleVector");
            internal static readonly int SideScaleY = Abi("Track", "SideScaleY");
            internal static readonly int SideScaleZ = Abi("Track", "SideScaleZ");
            internal static readonly int LaneCenters = Abi("Track", "LaneCenters");
            internal static readonly int TrackWidth = Abi("Track", "TrackWidth");
            internal static readonly int NoteWidthScale = Abi("Track", "NoteWidthScale");
            internal static readonly int BaseSpeed = Abi("Track", "BaseSpeed");
            internal static readonly int DepthFactor = Abi("Track", "DepthFactor");
            internal static readonly int LaneRenderers = Abi("Track", "LaneRenderers");
        }

        internal static class SkySafeArea
        {
            internal static readonly int MeshRenderer = Abi("SkySafeArea", "MeshRenderer");
            internal static readonly int ColorDetails = Abi("SkySafeArea", "ColorDetails");
            internal static readonly int NativeNoteId = Abi("SkySafeArea", "NativeNoteId");
        }

        internal static class SafeAreaColorDetails
        {
            internal static readonly int MainDefault = Abi("SafeAreaColorDetails", "MainDefault");
            internal static readonly int EdgeCenterDefault = Abi("SafeAreaColorDetails", "EdgeCenterDefault");
            internal static readonly int EdgeGlowDefault = Abi("SafeAreaColorDetails", "EdgeGlowDefault");
            internal static readonly int FrontBackDefault = Abi("SafeAreaColorDetails", "FrontBackDefault");
            internal static readonly int MainRed = Abi("SafeAreaColorDetails", "MainRed");
            internal static readonly int EdgeCenterRed = Abi("SafeAreaColorDetails", "EdgeCenterRed");
            internal static readonly int EdgeGlowRed = Abi("SafeAreaColorDetails", "EdgeGlowRed");
            internal static readonly int FrontBackRed = Abi("SafeAreaColorDetails", "FrontBackRed");
            internal static readonly int ColorStride = Abi("SafeAreaColorDetails", "ColorStride");
        }

        internal static class Background
        {
            internal static readonly int OutputQuad = Abi("Background", "OutputQuad");
            internal static readonly int ConstrainedMaterial = Abi("Background", "ConstrainedMaterial");
        }

        internal static class FlickNote
        {
            internal static readonly int BackingMeshRenderer = Abi("FlickNote", "BackingMeshRenderer");
        }

        internal static class TapNote
        {
            internal static readonly int MeshRenderer = Abi("TapNote", "MeshRenderer");
            internal static readonly int LeftGuideObjects = Abi("TapNote", "LeftGuideObjects");
            internal static readonly int RightGuideObjects = Abi("TapNote", "RightGuideObjects");
            internal static readonly int RuntimeMaterial = Abi("TapNote", "RuntimeMaterial");
        }

        internal static class Audio
        {
            internal static readonly int Channel = Abi("Audio", "Channel");
        }

        internal static class CustomSong
        {
            internal static readonly int SongArray = Abi("CustomSong", "SongArray");
            internal static readonly int SongIdJacketArray = Abi("CustomSong", "SongIdJacketArray");
            internal static readonly int ChartIdJacketArray = Abi("CustomSong", "ChartIdJacketArray");
            internal static readonly int SongIdJacketCache = Abi("CustomSong", "SongIdJacketCache");
            internal static readonly int ChartIdJacketCache = Abi("CustomSong", "ChartIdJacketCache");
            internal static readonly int AudioChannel = Abi("CustomSong", "AudioChannel");
            internal static readonly int AudioSound = Abi("CustomSong", "AudioSound");
            internal static readonly int AudioPreviewStart = Abi("CustomSong", "AudioPreviewStart");
            internal static readonly int AudioPreviewEnd = Abi("CustomSong", "AudioPreviewEnd");
            internal static readonly int AudioSelectorCallback = Abi("CustomSong", "AudioSelectorCallback");
            internal static readonly int AudioPaused = Abi("CustomSong", "AudioPaused");
            internal static readonly int AudioSkipPreviewSeek = Abi("CustomSong", "AudioSkipPreviewSeek");
            internal static readonly int AudioConfigured = Abi("CustomSong", "AudioConfigured");
        }

        internal static class Result
        {
            internal static readonly int Pace = Abi("Result", "Pace");
            internal static readonly int TapCounts = Abi("Result", "TapCounts");
            internal static readonly int HoldCounts = Abi("Result", "HoldCounts");
            internal static readonly int SkyAreaCounts = Abi("Result", "SkyAreaCounts");
            internal static readonly int FlickCounts = Abi("Result", "FlickCounts");
            internal static readonly int PlayerScore = Abi("Result", "PlayerScore");
        }

        internal static class Presentation
        {
            internal static readonly int Stride =
                Abi("Presentation", "Stride");
            internal static readonly int NoteId =
                Abi("Presentation", "NoteId");
            internal static readonly int RecordStart =
                Abi("Presentation", "RecordStart");
            internal static readonly int RecordCount =
                Abi("Presentation", "RecordCount");
            internal static readonly int RecordIndex =
                Abi("Presentation", "RecordIndex");
            internal static readonly int PositionX =
                Abi("Presentation", "PositionX");
            internal static readonly int PositionY =
                Abi("Presentation", "PositionY");
            internal static readonly int PositionZ =
                Abi("Presentation", "PositionZ");
            internal static readonly int EnqueueParameterSize =
                Abi("Presentation", "EnqueueParameterSize");

            internal static string EnqueueMethodName =>
                NativeAbiProfileStore.Selected?.Presentation
                    .EnqueueMethodName;
        }

        internal static class Capacity
        {
            internal static readonly int OriginalSideNote = Abi("Capacity", "OriginalSideNote");
            internal static readonly int OriginalAuxTable = Abi("Capacity", "OriginalAuxTable");
            internal static readonly int OriginalRecord = Abi("Capacity", "OriginalRecord");
            internal static readonly int OriginalJudgeState = Abi("Capacity", "OriginalJudgeState");
        }

        private static int Abi(string section, string key)
        {
            NativeAbiProfile profile =
                NativeAbiProfileStore.Selected;
            if (profile is null)
                return 0;
            try
            {
                return profile.Int(section, key);
            }
            catch
            {
                // Profile validation is completed by BuildProfile. Returning
                // zero keeps static initialization fail-safe so the caller can
                // disable native-write capabilities instead of crashing the
                // MelonLoader assembly at type initialization.
                return 0;
            }
        }

        private static bool _validationAttempted;
        private static bool _validated;
        private static string _validationError;

        internal static bool ValidateCurrentBuild(out string error)
        {
            if (_validationAttempted)
            {
                error = _validationError;
                return _validated;
            }
            _validationAttempted = true;

            var failures = new StringBuilder();
            bool ok = true;

            try
            {
                if (IntPtr.Size != 8)
                {
                    ok = false;
                    AddFailure(
                        "process", $"expected x64 pointers, got {IntPtr.Size * 8}-bit",
                        failures);
                }

                IntPtr noteClass = OpenClass<IfceRef0008.IfceRef0022>();
                int boxed = BoxedValueHeader;
                ok &= Field(noteClass, "IfceLookup0011", boxed + Note.Id, "IfceLookup0012.IfceLookup0011", failures);
                ok &= Field(noteClass, "IfceLookup0013", boxed + Note.Group, "IfceLookup0012.IfceLookup0013", failures);
                ok &= Field(noteClass, "IfceLookup0014", boxed + Note.Side, "IfceLookup0012.IfceLookup0014", failures);
                ok &= Field(noteClass, "IfceLookup0015", boxed + Note.Type, "IfceLookup0012.IfceLookup0015", failures);
                ok &= Field(noteClass, "IfceLookup0016", boxed + Note.StartMs, "IfceLookup0012.IfceLookup0016", failures);
                ok &= Field(noteClass, "IfceLookup0017", boxed + Note.EndMs, "IfceLookup0012.IfceLookup0017", failures);
                ok &= Field(noteClass, "IfceLookup0018", boxed + Note.PackedStart, "IfceLookup0012.IfceLookup0018", failures);
                ok &= Field(noteClass, "IfceLookup0019", boxed + Note.PackedEnd, "IfceLookup0012.IfceLookup0019", failures);
                ok &= Field(noteClass, "IfceLookup0020", boxed + Note.PackedStartWidth, "IfceLookup0012.IfceLookup0020", failures);
                ok &= Field(noteClass, "IfceLookup0021", boxed + Note.PackedEndWidth, "IfceLookup0012.IfceLookup0021", failures);
                ok &= Field(noteClass, "IfceLookup0022", boxed + Note.RuntimeLead, "IfceLookup0012.IfceLookup0022", failures);
                ok &= Field(noteClass, "IfceLookup0023", boxed + Note.Consumed, "IfceLookup0012.IfceLookup0023", failures);
                ok &= Field(noteClass, "IfceLookup0024", boxed + Note.Flags, "IfceLookup0012.IfceLookup0024", failures);
                ok &= Field(noteClass, "IfceLookup0025", boxed + Note.LaneFirst, "IfceLookup0012.IfceLookup0025", failures);
                ok &= Field(noteClass, "IfceLookup0026", boxed + Note.LaneLast, "IfceLookup0012.IfceLookup0026", failures);
                ok &= ValueSize(noteClass, NoteStride, "IfceLookup0012", failures);

                IntPtr sideClass = OpenClass<IfceRef0008.IfceRef0023>();
                ok &= Field(sideClass, "IfceLookup0002", CompiledSide.PositionArray, "IfceLookup0001.IfceLookup0002", failures);
                ok &= Field(sideClass, "IfceLookup0027", CompiledSide.MemoryObject, "IfceLookup0001.IfceLookup0027", failures);
                ok &= Field(sideClass, "IfceLookup0028", CompiledSide.MemoryCount, "IfceLookup0001.IfceLookup0028", failures);

                IntPtr compiledClass = OpenClass<IfceRef0008.IfceRef0024>();
                ok &= Field(compiledClass, "IfceLookup0029", Compiled.RecordDictionary, "IfceLookup0003.IfceLookup0029", failures);
                ok &= Field(compiledClass, "IfceLookup0030", Compiled.WarpMemoryObject, "IfceLookup0003.IfceLookup0030", failures);
                IntPtr warpEntryClass = OpenClass<IfceRef0008.IfceRef0025>();
                ok &= Field(warpEntryClass, "IfceLookup0031", boxed, "IfceLookup0032.IfceLookup0031", failures);
                ok &= Field(warpEntryClass, "IfceLookup0033",
                    boxed + Compiled.WarpEntryEnd, "IfceLookup0032.IfceLookup0033", failures);
                ok &= ValueSize(
                    warpEntryClass, Compiled.WarpEntryStride, "IfceLookup0032", failures);

                IntPtr recordClass = OpenClass<IfceRef0012.IfceRef0021>();
                ok &= Field(recordClass, "IfceLookup0034", boxed + Record.GlobalIndex, "IfceLookup0035.IfceLookup0034", failures);
                ok &= Field(recordClass, "IfceLookup0007", boxed + Record.RelativeTime, "IfceLookup0035.IfceLookup0007", failures);
                ok &= Field(recordClass, "IfceLookup0005", boxed + Record.Judgment, "IfceLookup0035.IfceLookup0005", failures);
                ok &= Field(recordClass, "IfceLookup0006", boxed + Record.Final, "IfceLookup0035.IfceLookup0006", failures);
                ok &= ValueSize(recordClass, Record.Stride, "IfceLookup0035", failures);

                IntPtr judgeClass = OpenClass<IfceRef0010.IfceRef0026>();
                ok &= Field(judgeClass, "IfceLookup0036",
                    SkyJudge.CursorX, "IfceLookup0004.IfceLookup0036", failures);
                ok &= Field(judgeClass, "IfceLookup0037",
                    SkyJudge.ChartTime, "IfceLookup0004.IfceLookup0037", failures);
                ok &= Field(judgeClass, "IfceLookup0038",
                    SkyJudge.PendingPresentation,
                    "IfceLookup0004.IfceLookup0038", failures);
                ok &= Field(judgeClass, "IfceLookup0039",
                    SkyJudge.InputStates,
                    "IfceLookup0004.IfceLookup0039", failures);
                ok &= Field(judgeClass, "IfceLookup0040",
                    SkyJudge.RecordStates,
                    "IfceLookup0004.IfceLookup0040", failures);

                IntPtr trackClass =
                    OpenClass<Il2Cppifapp.Game.Scenes.Game.Track>();
                ok &= Field(trackClass, "rightLaneElements", Track.RightLaneElements, "Track.rightLaneElements", failures);
                ok &= Field(trackClass, "leftLane", Track.LeftLaneRenderer, "Track.leftLane", failures);
                ok &= Field(
                    trackClass,
                    "leftLaneJudgementLine",
                    Track.LeftLaneJudgementLine,
                    "Track.leftLaneJudgementLine",
                    failures);
                ok &= Field(trackClass, "masterScene", Track.MasterScene, "Track.masterScene", failures);
                ok &= Field(trackClass, "skyCursor", Track.SkyCursor, "Track.skyCursor", failures);
                ok &= Field(trackClass, "skyCursorMeshRenderer", Track.SkyCursorRenderer, "Track.skyCursorMeshRenderer", failures);
                ok &= Field(trackClass, "skyGhostCursor", Track.SkyGhostCursor, "Track.skyGhostCursor", failures);
                ok &= Field(trackClass, "cursorExtrasContainer", Track.CursorExtrasContainer, "Track.cursorExtrasContainer", failures);
                ok &= Field(trackClass, "skyJudgementLineGlowRenderer", Track.SkyJudgementLineGlowRenderer, "Track.skyJudgementLineGlowRenderer", failures);
                ok &= Field(trackClass, "notesContainer", Track.NotesContainer, "Track.notesContainer", failures);
                ok &= Field(trackClass, "leftWallRenderer", Track.LeftWallRenderer, "Track.leftWallRenderer", failures);
                ok &= Field(trackClass, "rightWallRenderer", Track.RightWallRenderer, "Track.rightWallRenderer", failures);
                ok &= Field(trackClass, "IfceLookup0041", Track.RuntimeRenderers, "Track.IfceLookup0041", failures);
                ok &= Field(trackClass, "IfceLookup0042", Track.HomePosition, "Track.IfceLookup0042", failures);
                ok &= Field(trackClass, "IfceLookup0043", Track.CenterRotation, "Track.IfceLookup0043", failures);
                ok &= Field(trackClass, "IfceLookup0044", Track.HoldRotation, "Track.IfceLookup0044", failures);
                ok &= Field(trackClass, "IfceLookup0045", Track.RestPosition, "Track.IfceLookup0045", failures);
                ok &= Field(trackClass, "IfceLookup0046", Track.RestRotation, "Track.IfceLookup0046", failures);
                ok &= Field(trackClass, "IfceLookup0047", Track.SideLeftPosition, "Track.IfceLookup0047", failures);
                ok &= Field(trackClass, "IfceLookup0048", Track.SideLeftRotation, "Track.IfceLookup0048", failures);
                ok &= Field(trackClass, "IfceLookup0049", Track.SideRightPosition, "Track.IfceLookup0049", failures);
                ok &= Field(trackClass, "IfceLookup0050", Track.SideRightRotation, "Track.IfceLookup0050", failures);
                ok &= Field(trackClass, "IfceLookup0051", Track.CenterScaleX, "Track.IfceLookup0051", failures);
                ok &= Field(trackClass, "IfceLookup0052", Track.SideScaleVector, "Track.IfceLookup0052", failures);
                ok &= Field(trackClass, "IfceLookup0053", Track.LaneCenters, "Track.IfceLookup0053", failures);
                ok &= Field(trackClass, "IfceLookup0054", Track.TrackWidth, "Track.IfceLookup0054", failures);
                ok &= Field(trackClass, "IfceLookup0055", Track.NoteWidthScale, "Track.IfceLookup0055", failures);
                ok &= Field(trackClass, "IfceLookup0056", Track.BaseSpeed, "Track.IfceLookup0056", failures);
                ok &= Field(trackClass, "IfceLookup0057", Track.DepthFactor, "Track.IfceLookup0057", failures);
                ok &= Field(trackClass, "IfceLookup0058", Track.LaneRenderers, "Track.IfceLookup0058", failures);

                IntPtr skyClass =
                    OpenClass<Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                ok &= Field(skyClass, "meshRenderer", SkySafeArea.MeshRenderer, "SkySafeArea.meshRenderer", failures);
                ok &= Field(skyClass, "colorDetails", SkySafeArea.ColorDetails, "SkySafeArea.colorDetails", failures);
                ok &= Field(skyClass, "IfceLookup0059", SkySafeArea.NativeNoteId, "SkySafeArea.IfceLookup0059", failures);

                IntPtr colorClass =
                    OpenClass<Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails>();
                ok &= Field(colorClass, "MainColorDefault", SafeAreaColorDetails.MainDefault, "SafeAreaColorDetails.MainColorDefault", failures);
                ok &= Field(colorClass, "EdgeCenterColorDefault", SafeAreaColorDetails.EdgeCenterDefault, "SafeAreaColorDetails.EdgeCenterColorDefault", failures);
                ok &= Field(colorClass, "EdgeGlowColorDefault", SafeAreaColorDetails.EdgeGlowDefault, "SafeAreaColorDetails.EdgeGlowColorDefault", failures);
                ok &= Field(colorClass, "FrontBackDefault", SafeAreaColorDetails.FrontBackDefault, "SafeAreaColorDetails.FrontBackDefault", failures);
                ok &= Field(colorClass, "MainColorRed", SafeAreaColorDetails.MainRed, "SafeAreaColorDetails.MainColorRed", failures);
                ok &= Field(colorClass, "EdgeCenterColorRed", SafeAreaColorDetails.EdgeCenterRed, "SafeAreaColorDetails.EdgeCenterColorRed", failures);
                ok &= Field(colorClass, "EdgeGlowColorRed", SafeAreaColorDetails.EdgeGlowRed, "SafeAreaColorDetails.EdgeGlowRed", failures);
                ok &= Field(colorClass, "FrontBackRed", SafeAreaColorDetails.FrontBackRed, "SafeAreaColorDetails.FrontBackRed", failures);

                IntPtr backgroundClass = OpenClass<IFCEGenericGameplayBackground>();
                ok &= Field(backgroundClass, "outputQuad", Background.OutputQuad, "GenericGameplayBackground.outputQuad", failures);

                IntPtr flickNoteClass = OpenClass<IFCEFlickNoteV3>();
                ok &= Field(flickNoteClass, "backingMeshRenderer", FlickNote.BackingMeshRenderer, "FlickNoteV3.backingMeshRenderer", failures);

                IntPtr tapNoteClass =
                    OpenClass<Il2Cppifapp.Game.Scenes.Game.TapNote>();
                ok &= Field(tapNoteClass, "meshRenderer", TapNote.MeshRenderer, "TapNote.meshRenderer", failures);
                ok &= Field(tapNoteClass, "leftGuideObjects", TapNote.LeftGuideObjects, "TapNote.leftGuideObjects", failures);
                ok &= Field(tapNoteClass, "rightGuideObjects", TapNote.RightGuideObjects, "TapNote.rightGuideObjects", failures);
                ok &= Field(tapNoteClass, "IfceLookup0060", TapNote.RuntimeMaterial, "TapNote.IfceLookup0060", failures);

                IntPtr audioClass = OpenClass<IfceRef0002.IfceRef0027>();
                ok &= Field(audioClass, "IfceLookup0061", Audio.Channel, "IfceLookup0062.IfceLookup0061", failures);

                IntPtr resultClass =
                    OpenClass<Il2Cppifapp.Game.Data.GameResultV4>();
                ok &= Field(resultClass, "CalculatedPaceValue", boxed + Result.Pace, "GameResultV4.CalculatedPaceValue", failures);
                ok &= Field(resultClass, "TapCounts", boxed + Result.TapCounts, "GameResultV4.TapCounts", failures);
                ok &= Field(resultClass, "HoldCounts", boxed + Result.HoldCounts, "GameResultV4.HoldCounts", failures);
                ok &= Field(resultClass, "SkyAreaCounts", boxed + Result.SkyAreaCounts, "GameResultV4.SkyAreaCounts", failures);
                ok &= Field(resultClass, "FlickCounts", boxed + Result.FlickCounts, "GameResultV4.FlickCounts", failures);
                ok &= Field(resultClass, "PlayerScore", boxed + Result.PlayerScore, "GameResultV4.PlayerScore", failures);

                IntPtr songDataClass =
                    OpenClass<Il2Cppifapp.Game.Data.SongData>();
                ok &= Field(songDataClass, "allSongInfo",
                    CustomSong.SongArray, "SongData.allSongInfo", failures);
                ok &= Field(songDataClass, "songIdJacketMaterials",
                    CustomSong.SongIdJacketArray,
                    "SongData.songIdJacketMaterials", failures);
                ok &= Field(songDataClass, "chartIdJacketMaterials",
                    CustomSong.ChartIdJacketArray,
                    "SongData.chartIdJacketMaterials", failures);
                ok &= Field(songDataClass, "IfceLookup0063",
                    CustomSong.SongIdJacketCache,
                    "SongData.IfceLookup0063", failures);
                ok &= Field(songDataClass, "IfceLookup0064",
                    CustomSong.ChartIdJacketCache,
                    "SongData.IfceLookup0064", failures);

                IntPtr customAudioClass = OpenClass<IfceRef0002.IfceRef0027>();
                ok &= Field(customAudioClass, "IfceLookup0061",
                    CustomSong.AudioChannel, "IfceLookup0062.IfceLookup0061", failures);
                ok &= Field(customAudioClass, "IfceLookup0065",
                    CustomSong.AudioSound, "IfceLookup0062.IfceLookup0065", failures);
                ok &= Field(customAudioClass, "IfceLookup0066",
                    CustomSong.AudioConfigured,
                    "IfceLookup0062.IfceLookup0066", failures);

                // Constrained2D._H is a property whose generated proxy type is
                // intentionally absent. Verify the owning class exists, while the
                // offset remains documented in Background.ConstrainedMaterial.
                if (OpenClassAny(
                        new[] { "Game.UI.Common.dll", "Game.Common.dll", "Game.dll" },
                        "ifapp.Game.UI.Common",
                        "Constrained2D", out string classError) == IntPtr.Zero)
                {
                    ok = false;
                    AddFailure("Constrained2D", classError, failures);
                }

                if (ok && !InteropUtil.ResolveRecordLayout())
                {
                    ok = false;
                    AddFailure(
                        "record runtime layout",
                        "InteropUtil could not resolve the live IfceLookup0035 record layout",
                        failures);
                }
            }
            catch (Exception e)
            {
                ok = false;
                AddFailure("validation", e.Message, failures);
            }

            _validated = ok;
            _validationError = ok ? null : failures.ToString().Trim();
            error = _validationError;
            if (ok) BuildProfile.MarkCoreAbiValidated();
            return ok;
        }

        private static IntPtr OpenClass<T>()
        {
            IntPtr klass = Il2CppClassPointerStore<T>.NativeClassPtr;
            if (klass != IntPtr.Zero)
                IL2CPP.il2cpp_runtime_class_init(klass);
            return klass;
        }

        private static IntPtr OpenClassAny(
            string[] assemblies,
            string namespaceName,
            string className,
            out string error)
        {
            error = null;
            for (int i = 0; i < assemblies.Length; i++)
            {
                try
                {
                    IntPtr klass = IL2CPP.GetIl2CppClass(
                        assemblies[i], namespaceName, className);
                    if (klass != IntPtr.Zero) return klass;
                }
                catch (Exception e)
                {
                    error = e.Message;
                }
            }
            if (string.IsNullOrEmpty(error))
                error = $"class {namespaceName}.{className} was not found";
            return IntPtr.Zero;
        }

        private static bool Field(
            IntPtr klass,
            string fieldName,
            int expectedOffset,
            string label,
            StringBuilder failures)
        {
            if (klass == IntPtr.Zero)
            {
                AddFailure(label, "owning class was not found", failures);
                return false;
            }
            IntPtr field = IL2CPP.GetIl2CppField(klass, fieldName);
            if (field == IntPtr.Zero)
            {
                AddFailure(label, "field was not found", failures);
                return false;
            }
            int actual = (int)IL2CPP.il2cpp_field_get_offset(field);
            if (actual == expectedOffset) return true;
            AddFailure(
                label,
                $"expected 0x{expectedOffset:X}, got 0x{actual:X}",
                failures);
            return false;
        }

        private static bool ValueSize(
            IntPtr klass,
            int expectedSize,
            string label,
            StringBuilder failures)
        {
            if (klass == IntPtr.Zero)
            {
                AddFailure(label, "class was not found", failures);
                return false;
            }
            uint alignment = 0;
            int actual = (int)IL2CPP.il2cpp_class_value_size(
                klass, ref alignment);
            if (actual == expectedSize) return true;
            AddFailure(
                label,
                $"expected value size 0x{expectedSize:X}, got 0x{actual:X}",
                failures);
            return false;
        }

        private static void AddFailure(
            string label,
            string reason,
            StringBuilder failures)
        {
            if (failures.Length > 0) failures.AppendLine();
            failures.Append(label).Append(": ").Append(reason);
        }
    }
}
