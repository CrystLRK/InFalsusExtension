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
        private List<Il2Cpp_b._fA> _notes;
        private List<Il2Cpp_b._eA> _events;
        private IntPtr _noteArray, _eventArray;
        private int _noteIndex, _eventIndex;
        private static bool _layoutsValidated;
        private static IntPtr _constructor;
        internal Il2Cpp_b._R Model { get; private set; }
        internal bool IsComplete => Model != null;

        internal OwnedNativeChartModel(OwnedNativeValueCodec.NativeValues values)
        {
            _values = values ?? throw new ArgumentNullException(nameof(values));
            ValidateLayouts();
            _notes = new List<Il2Cpp_b._fA>(values.NoteCount);
            _events = new List<Il2Cpp_b._eA>(values.EventCount);
            _noteArray = Items(_notes, Il2CppClassPointerStore<Il2Cpp_b._fA>.NativeClassPtr, values.NoteCount);
            _eventArray = Items(_events, Il2CppClassPointerStore<Il2Cpp_b._eA>.NativeClassPtr, values.EventCount);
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
            var result = new Il2Cpp_b._R();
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
            CheckValue<Il2Cpp_b._fA>(128, new[] { "_ZD","_ae","_Ae","_be","_Be","_ce","_Ce","_de","_De","_ee","_Ee","_fe","_Fe","_ge","_Ge","_he","_He","_ie" },
                new[] { 0,8,16,20,24,28,32,44,56,68,80,88,96,104,112,116,120,124 });
            CheckValue<Il2Cpp_b._eA>(32, new[] { "_TD","_uD","_UD","_vD","_VD","_wD","_WD","_xD" }, new[] { 0,8,12,16,20,16,24,16 });
            CheckValue<Il2Cpp_b._t>(12, new[] { "_uC","_UC" }, new[] { 0,8 });
            CheckValue<Il2Cpp_b._R>(40, new[] { "_rC","_RC" }, new[] { 0,32 });
            IntPtr tuple = Il2CppClassPointerStore<Il2CppSystem.ValueTuple<Il2Cpp_b._t, List<Il2Cpp_b._fA>, List<Il2Cpp_b._eA>>>.NativeClassPtr;
            CheckValue(tuple,32,new[] { "Item1","Item2","Item3" },new[] {0,16,24});
            _constructor=IL2CPP.GetIl2CppMethodByToken(Il2CppClassPointerStore<Il2Cpp_b._R>.NativeClassPtr,100663486);
            if (_constructor==IntPtr.Zero) throw new MissingMethodException("validated custom _R constructor");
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
