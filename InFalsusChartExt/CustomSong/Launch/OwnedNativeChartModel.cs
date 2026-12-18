using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Builds only new private, layout-checked native value lists; no _Gab/Span/tuple wrapper.</summary>
    internal sealed unsafe class OwnedNativeChartModel : IDisposable
    {
        [StructLayout(LayoutKind.Explicit, Size = 32)]
        private struct LogicalChartArguments
        {
            [FieldOffset(0)] internal float Bpm;
            [FieldOffset(8)] internal float Speed;
            [FieldOffset(16)] internal IntPtr Notes;
            [FieldOffset(24)] internal IntPtr Events;
        }
        private OwnedNativeValueCodec.NativeValues _values;
        private List<IfceRef0008.IfceRef0022> _notes;
        private List<IfceRef0008.IfceRef0169> _events;
        private IntPtr _noteArray, _eventArray;
        private int _noteIndex, _eventIndex;
        private static bool _layoutsValidated;
        private static IntPtr _constructor;
        internal IfceRef0008.IfceRef0062 Model { get; private set; }
        internal bool IsComplete => Model != null;

        internal OwnedNativeChartModel(OwnedNativeValueCodec.NativeValues values)
        {
            _values = values ?? throw new ArgumentNullException(nameof(values));
            ValidateLayouts();
            _notes = new List<IfceRef0008.IfceRef0022>(values.NoteCount);
            _events = new List<IfceRef0008.IfceRef0169>(values.EventCount);
            _noteArray = Items(_notes, Il2CppClassPointerStore<IfceRef0008.IfceRef0022>.NativeClassPtr, values.NoteCount);
            _eventArray = Items(_events, Il2CppClassPointerStore<IfceRef0008.IfceRef0169>.NativeClassPtr, values.EventCount);
        }

        internal bool Advance(int maximumRecords = 1024, double maximumMilliseconds = 2)
        {
            if (_values == null) throw new ObjectDisposedException(nameof(OwnedNativeChartModel));
            if (IsComplete) return true;
            if (maximumRecords < 1 || maximumMilliseconds <= 0) throw new ArgumentOutOfRangeException();
            long start = Stopwatch.GetTimestamp(); int records = 0;
            while (_noteIndex < _values.NoteCount && records < maximumRecords)
            {
                CopyRecord(_values.Notes, _noteIndex++, 128, _noteArray); records++;
                if (Elapsed(start) >= maximumMilliseconds) return false;
            }
            while (_eventIndex < _values.EventCount && records < maximumRecords)
            {
                CopyRecord(_values.Events, _eventIndex++, 32, _eventArray); records++;
                if (Elapsed(start) >= maximumMilliseconds) return false;
            }
            if (_noteIndex != _values.NoteCount || _eventIndex != _values.EventCount) return false;
            SetCount(_notes, _values.NoteCount); SetCount(_events, _values.EventCount);
            LogicalChartArguments tuple = new()
            { Bpm = _values.Bpm, Speed = _values.Speed, Notes = _notes.Pointer, Events = _events.Pointer };
            var result = new IfceRef0008.IfceRef0062();
            IntPtr* arguments = stackalloc IntPtr[2];
            arguments[0] = (IntPtr)(&tuple); arguments[1] = IntPtr.Zero;
            IntPtr exception = IntPtr.Zero;
            IL2CPP.il2cpp_runtime_invoke(_constructor, IL2CPP.il2cpp_object_unbox(result.Pointer), (void**)arguments, ref exception);
            Il2CppException.RaiseExceptionIfNecessary(exception);
            byte* output = (byte*)IL2CPP.il2cpp_object_unbox(result.Pointer);
            if (*(int*)output != BitConverter.SingleToInt32Bits(tuple.Bpm) || *(int*)(output + 8) != BitConverter.SingleToInt32Bits(tuple.Speed) ||
                *(IntPtr*)(output + 16) != tuple.Notes || *(IntPtr*)(output + 24) != tuple.Events ||
                *(IntPtr*)(output + 32) != IntPtr.Zero)
                throw new InvalidOperationException("Native custom model constructor roundtrip mismatch");
            Model = result;
            GC.KeepAlive(_notes); GC.KeepAlive(_events);
            return true;
        }
        [ThreadStatic] private static OwnedNativeChartModel _loading;
        private string _loadingKey;
        private ChartRuntimeFrame _loadingFrame;
        private bool _selective;
        private bool _transformed;

        internal void Load(string key, Action load)
        {
            bool selective = false;
            foreach (var pair in ChartExtState.TimingGroupAngles)
                if (pair.Value.IgnoreMirror) { selective = true; break; }
            var frame = ChartRuntimeContext.Current;
            if (!selective && (frame == null || (frame.SkyBlocks == null && frame.Skynotes == null &&
                frame.Bombs == null && frame.VisualChart == null && ChartExtState.LineEntries.Count == 0))) { load(); return; }
            if (_loading != null || !IsComplete || !ChartRuntimeContext.IsActive)
                throw new InvalidOperationException("Invalid custom mirror scope");
            _loadingFrame = frame;
            _selective = selective;
            _loadingKey = key;
            _loading = this;
            try { load(); }
            finally
            {
                _loading = null;
                _loadingFrame = null;
                _selective = false;
                _loadingKey = null;
                // The compiler retains the original source lists for subsequent consumers.
                if (_transformed)
                {
                    _transformed = false;
                    for (int i = 0; i < _values.NoteCount; ++i) CopyRecord(_values.Notes, i, 128, _noteArray);
                    for (int i = 0; i < _values.EventCount; ++i) CopyRecord(_values.Events, i, 32, _eventArray);
                }
            }
        }

        internal static void BindGroupMirror(string key, ref bool mirror)
        {
            var owner = _loading;
            if (!mirror || owner == null || owner._loadingKey != key || owner._transformed) return;
            var frame = owner._loadingFrame;
            if (!ChartRuntimeContext.IsActive || !ReferenceEquals(frame, ChartRuntimeContext.Current)) return;
            // Keep the native compiler responsible for the unfiltered mirror branch.
            if (!owner._selective)
            {
                MirrorSkyAndLines(frame);
                MirrorBombs(frame);
                return;
            }
            owner._transformed = true;
            for (int i = 0; i < owner._values.EventCount; i++)
            {
                byte* value = (byte*)owner._eventArray + InteropUtil.ArrayDataOffset + i * 32 + 16;
                *value = unchecked((byte)(5 - *value));
            }
            for (int i = 0; i < owner._values.NoteCount; i++)
            {
                byte* n = (byte*)owner._noteArray + InteropUtil.ArrayDataOffset + i * 128;
                if (!ChartExtState.IgnoreMirror(ChartExtState.TimingGroupOf(*(long*)n)))
                    MirrorRecord((int*)n);
            }
            MirrorVisuals(frame);
            mirror = false;
        }

        private static int Ground(int lane, int width) =>
            width > 1 ? Math.Min(4 - lane, 6 - lane - width) : 5 - lane;
        private static uint Side(uint side) => side is 2 or 3 ? 5u - side : side;
        private static uint Swipe(uint f) => (f & 0x1000) != 0 ? (f & ~0x1400u) | 0x400u :
            (f & 0x400) != 0 ? (f & ~0x1400u) | 0x1000u : f;
        private static uint Edges(uint f) => (f & ~0xd8u) | ((f & 0x18) << 3) | ((f & 0xc0) >> 3);

        // _Ib mirror branch on the validated 128-byte private records only.
        internal static void MirrorRecord(int* n)
        {
            int kind = n[5];
            if (kind is 1 or 2)
            {
                n[8] = Ground(n[8], n[14]);
                n[4] = (int)Side((uint)n[4]);
            }
            if (kind is 4 or 5)
            {
                n[8] = n[9] - n[8];
                n[29] = (int)(kind == 4 ? Swipe((uint)n[29]) : Edges((uint)n[29]));
                if (kind == 5)
                {
                    n[11] = n[12] - n[11];
                    ((float*)n)[13] = (float)n[11] / n[12];
                }
            }
            if (kind is 1 or 2 or 4 or 5) ((float*)n)[10] = (float)n[8] / n[9];
            n[30] = n[4] switch { 1 => n[8], 2 => 0, 3 => 5, _ => -1 };
            n[31] = n[4] == 1 ? n[8] + n[14] - 1 : n[30];
        }

        private static SkyBandRange Reflect(SkyBandRange r) => new(1f - r.Hi, 1f - r.Lo);
        private static void Reflect(System.Collections.Generic.List<SkyBandRange> ranges)
        {
            for (int i = 0; i < ranges.Count; i++) ranges[i] = Reflect(ranges[i]);
            ranges.Reverse();
        }

        private static void MirrorSkyAndLines(ChartRuntimeFrame frame)
        {
            if (frame.SkyMirrored) return;
            if (frame.SkyBlocks != null)
                foreach (var m in frame.SkyBlocks.Members)
                {
                    if (ChartExtState.IgnoreMirror(m.TimingGroup)) continue;
                    m.StartCenter = 1 - m.StartCenter; m.EndCenter = 1 - m.EndCenter;
                    (m.LeftEase, m.RightEase) = (m.RightEase, m.LeftEase);
                    m.PreviousRange = Reflect(m.PreviousRange); m.NextRange = Reflect(m.NextRange);
                    Reflect(m.PreviousInternalRanges); Reflect(m.NextInternalRanges);
                }
            if (frame.Skynotes != null)
                foreach (var s in frame.Skynotes.Notes)
                    if (!ChartExtState.IgnoreMirror(s.TimingGroup)) s.Center = 1 - s.Center;
            if (frame.VisualChart != null)
                foreach (var d in frame.VisualChart.Notes)
                    if (d.Kind == VisualNoteKind.SkyArea && !ChartExtState.IgnoreMirror(d.TimingGroup))
                    {
                        d.StartCenter = 1 - d.StartCenter; d.EndCenter = 1 - d.EndCenter;
                        d.Flags = Edges(d.Flags);
                    }
            foreach (var line in ChartExtState.LineEntries)
                if (!ChartExtState.IgnoreMirror(line.TimingGroup))
                { line.StartX = 1 - line.StartX; line.EndX = 1 - line.EndX; }
            frame.SkyGeometry = null;
            frame.SkyMirrored = true;
        }

        // Compiled lanes already drive judgement. Reflect only the private draw data.
        private static void MirrorBombs(ChartRuntimeFrame frame)
        {
            if (frame.BombsMirrored) return;
            frame.BombsMirrored = true;
            if (frame.Bombs != null)
                foreach (var b in frame.Bombs.NativeMembers)
                    if (!ChartExtState.IndependentNativeVisualIds.Contains(b.NativeId) &&
                        !ChartExtState.IgnoreMirror(b.TimingGroup))
                    {
                        b.Lane = Ground(b.Lane, b.Width);
                        b.Side = Side(b.Side);
                        b.StartCenter = b.EndCenter = b.Lane / 4d;
                    }
            if (frame.VisualChart == null) return;
            foreach (var d in frame.VisualChart.Notes)
            {
                if (d.Kind != VisualNoteKind.Bomb || FreeGround.IsFree(d) ||
                    ChartExtState.IgnoreMirror(d.TimingGroup)) continue;
                d.StartCenter = d.EndCenter = Ground(VisualNoteObjectUtil.Lane(d), VisualNoteObjectUtil.Width(d)) / 4d;
                d.Side = Side(d.Side);
            }
        }

        private static void MirrorVisuals(ChartRuntimeFrame frame)
        {
            MirrorSkyAndLines(frame);
            MirrorBombs(frame);
            if (frame.SelectiveVisualsMirrored) return;
            frame.SelectiveVisualsMirrored = true;
            foreach (var arc in ChartExtState.ArcEntries)
                if (!ChartExtState.IgnoreMirror(arc.TimingGroup))
                { arc.StartX = 1 - arc.StartX; arc.EndX = 1 - arc.EndX; }
            foreach (var flick in ChartExtState.Flick3DEntries)
                if (!ChartExtState.IgnoreMirror(flick.TimingGroup))
                { flick.Center = 1 - flick.Center; flick.Direction = (int)(Swipe((uint)flick.Direction << 8) >> 8); }
            if (frame.VisualChart == null) return;
            foreach (var d in frame.VisualChart.Notes)
            {
                if (d.Kind is VisualNoteKind.SkyArea or VisualNoteKind.Bomb || ChartExtState.IgnoreMirror(d.TimingGroup) || FreeGround.IsFree(d)) continue;
                if (d.Kind is VisualNoteKind.Tap or VisualNoteKind.Hold)
                {
                    d.StartCenter = d.EndCenter = Ground(VisualNoteObjectUtil.Lane(d), VisualNoteObjectUtil.Width(d)) / 4d;
                    d.Side = Side(d.Side);
                }
                else
                {
                    d.StartCenter = 1 - d.StartCenter; d.EndCenter = 1 - d.EndCenter;
                    d.Flags = d.Kind == VisualNoteKind.Flick ? Swipe(d.Flags) : Edges(d.Flags);
                }
            }
        }

        private static double Elapsed(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        private static void CopyRecord(byte[] bytes, int index, int stride, IntPtr array)
        {
            fixed (byte* source = bytes)
            {
                byte* destination = (byte*)array + InteropUtil.ArrayDataOffset + (long)index * stride;
                var input = new ReadOnlySpan<byte>(source + index * stride, stride);
                input.CopyTo(new Span<byte>(destination, stride));
                if (!input.SequenceEqual(new ReadOnlySpan<byte>(destination, stride)))
                    throw new InvalidOperationException("Native custom value roundtrip mismatch");
            }
        }
        private static IntPtr Items(Il2CppObjectBase list, IntPtr element, int count)
        {
            IntPtr klass = IL2CPP.il2cpp_object_get_class(list.Pointer);
            IntPtr field = IL2CPP.GetIl2CppField(klass, "_items");
            if (field == IntPtr.Zero) throw new MissingFieldException("private custom List._items");
            IntPtr array = IntPtr.Zero;
            IL2CPP.il2cpp_field_get_value(list.Pointer, field, &array);
            if (array == IntPtr.Zero || IL2CPP.il2cpp_array_length(array) < (uint)count ||
                IL2CPP.il2cpp_class_get_element_class(IL2CPP.il2cpp_object_get_class(array)) != element)
                throw new InvalidOperationException("private custom List array layout mismatch");
            return array;
        }
        private static void SetCount(Il2CppObjectBase list, int count)
        {
            IntPtr klass = IL2CPP.il2cpp_object_get_class(list.Pointer);
            foreach (string name in new[] { "_size", "_version" })
            {
                IntPtr field = IL2CPP.GetIl2CppField(klass, name);
                if (field == IntPtr.Zero) throw new MissingFieldException(name);
                IL2CPP.il2cpp_field_set_value(list.Pointer, field, &count);
            }
        }
        private static void ValidateLayouts()
        {
            if (_layoutsValidated) return;
            // All offsets below are native value offsets, never a boxed object
            // header treated as payload. The current SHA/profile remains mandatory.
            if (!BuildProfile.Supports(NativeCapability.CustomSong)) throw new InvalidOperationException("CustomSong ABI unavailable");
            CheckValue<IfceRef0008.IfceRef0022>(128, new[] { "IfceLookup0011","IfceLookup0013","IfceLookup0014","IfceLookup0015","IfceLookup0016","IfceLookup0017","IfceLookup0018","IfceLookup0019","IfceLookup0020","IfceLookup0021","IfceLookup0022","IfceLookup0083","IfceLookup0084","IfceLookup0085","IfceLookup0023","IfceLookup0024","IfceLookup0025","IfceLookup0026" },
                new[] { 0,8,16,20,24,28,32,44,56,68,80,88,96,104,112,116,120,124 });
            CheckValue<IfceRef0008.IfceRef0169>(32, new[] { "IfceLookup0086","IfceLookup0087","IfceLookup0088","IfceLookup0089","IfceLookup0158","IfceLookup0090","IfceLookup0091","IfceLookup0092" }, new[] { 0,8,12,16,20,16,24,16 });
            CheckValue<IfceRef0008.IfceRef0170>(12, new[] { "IfceLookup0093","IfceLookup0094" }, new[] { 0,8 });
            CheckValue<IfceRef0008.IfceRef0062>(40, new[] { "IfceLookup0095","IfceLookup0096" }, new[] { 0,32 });
            IntPtr tuple = Il2CppClassPointerStore<Il2CppSystem.ValueTuple<IfceRef0008.IfceRef0170, List<IfceRef0008.IfceRef0022>, List<IfceRef0008.IfceRef0169>>>.NativeClassPtr;
            CheckValue(tuple,32,new[] { "Item1","Item2","Item3" },new[] {0,16,24});
            IntPtr owner = Il2CppClassPointerStore<IfceRef0008.IfceRef0062>.NativeClassPtr;
            if (Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(owner)) != "IfceLookup0097")
                throw new MissingMethodException("Unexpected custom chart model class");
            _constructor = NativeChartMethods.Constructor(owner, tuple);
            _layoutsValidated=true;
        }
        private static void CheckValue<T>(int size, string[] names, int[] offsets)
            => CheckValue(Il2CppClassPointerStore<T>.NativeClassPtr,size,names,offsets);
        private static void CheckValue(IntPtr klass, int size, string[] names, int[] offsets)
        {
            if (klass == IntPtr.Zero) throw new InvalidOperationException("Custom native value class missing");
            IL2CPP.il2cpp_runtime_class_init(klass); uint alignment = 0;
            if (!IL2CPP.il2cpp_class_is_valuetype(klass) || IL2CPP.il2cpp_class_value_size(klass, ref alignment) != size)
                throw new InvalidOperationException("Custom native value size mismatch");
            for (int i=0;i<names.Length;i++)
                if (InteropUtil.FieldOffset(klass,names[i]) - NativeLayoutCatalog.BoxedValueHeader != offsets[i])
                    throw new InvalidOperationException("Custom native value offset mismatch: " + names[i]);
        }
        public void Dispose()
        { Model=null; _notes=null; _events=null; _values=null; _noteArray=IntPtr.Zero; _eventArray=IntPtr.Zero; }
    }
}
