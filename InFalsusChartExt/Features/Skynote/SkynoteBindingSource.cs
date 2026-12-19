using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;

namespace InFalsusChartExt
{
    /// <summary>Chart-owned provenance. Never participates in the frozen chart schema.</summary>
    internal sealed unsafe class SkynoteBindingSource
    {
        internal readonly ChartRuntimeFrame Frame;
        private readonly int _generation;
        private readonly string _key;
        private readonly IfceRef0008.IfceRef0062 _modelRoot;
        private readonly IntPtr _notes, _events;
        private readonly OwnedNativeValueCodec.NativeValues _expected;
        private static bool _validated;
        internal const int TupleOffset = 32, CompiledOffset = 64, KeyOffset = 72;

        internal SkynoteBindingSource(ChartRuntimeFrame frame, string key, IfceRef0008.IfceRef0062 model)
        {
            Validate();
            Frame = frame; _generation = frame.Generation; _key = key;
            _modelRoot = model ?? throw new ArgumentNullException(nameof(model));
            IntPtr data = IL2CPP.il2cpp_object_unbox(model.Pointer);
            _notes = Marshal.ReadIntPtr(data + 16);
            _events = Marshal.ReadIntPtr(data + 24);
            if (_notes == IntPtr.Zero || _events == IntPtr.Zero)
                throw new InvalidOperationException("Missing Skynote source lists");
        }

        internal SkynoteBindingSource(ChartRuntimeFrame frame, string key, byte[] encoded)
        {
            Validate();
            Frame = frame; _generation = frame.Generation; _key = key;
            _expected = OwnedNativeValueCodec.Build(encoded, key);
        }

        internal bool IsInstalled => ReferenceEquals(Frame, ChartRuntimeContext.Current) &&
            ChartRuntimeContext.IsActive && _generation == ChartExtState.ChartGeneration;

        internal bool Matches(IntPtr player)
        {
            if (!IsInstalled || player == IntPtr.Zero) return false;
            IntPtr key = Marshal.ReadIntPtr(player + KeyOffset);
            if (key == IntPtr.Zero || !string.Equals(
                IL2CPP.Il2CppStringToManaged(key), _key, StringComparison.Ordinal)) return false;
            IntPtr notes = Marshal.ReadIntPtr(player + TupleOffset + 16);
            IntPtr events = Marshal.ReadIntPtr(player + TupleOffset + 24);
            if (_expected == null) return notes == _notes && events == _events;
            return Marshal.ReadInt32(player + TupleOffset) == BitConverter.SingleToInt32Bits(_expected.Bpm) &&
                Marshal.ReadInt32(player + TupleOffset + 8) == BitConverter.SingleToInt32Bits(_expected.Speed) &&
                EqualList(notes, _expected.Notes, 128, true) && EqualList(events, _expected.Events, 32, false);
        }

        private static bool EqualList(IntPtr list, byte[] expected, int stride, bool notes)
        {
            if (list == IntPtr.Zero) return false;
            IntPtr klass = IL2CPP.il2cpp_object_get_class(list);
            int itemsOffset = InteropUtil.FieldOffset(klass, "_items");
            int countOffset = InteropUtil.FieldOffset(klass, "_size");
            if (itemsOffset < 16 || countOffset < 16) return false;
            int count = Marshal.ReadInt32(list + countOffset);
            IntPtr array = Marshal.ReadIntPtr(list + itemsOffset);
            if (count != expected.Length / stride || array == IntPtr.Zero ||
                count > IL2CPP.il2cpp_array_length(array)) return false;
            byte* actual = (byte*)array + InteropUtil.ArrayDataOffset;
            for (int i = 0; i < count; i++)
            {
                int offset = i * stride;
                // Native runtime/protection clocks are not source identity.
                if (!new ReadOnlySpan<byte>(actual + offset, notes ? 80 : 32)
                    .SequenceEqual(expected.AsSpan(offset, notes ? 80 : 32))) return false;
                if (notes && Marshal.ReadInt32((IntPtr)(actual + offset + 116)) !=
                    BitConverter.ToInt32(expected, offset + 116)) return false;
            }
            return true;
        }

        private static void Validate()
        {
            if (_validated) return;
            IntPtr player = Il2CppClassPointerStore<Il2Cppifapp.Game.LogicalNotePlayer>.NativeClassPtr;
            IntPtr tuple = Il2CppClassPointerStore<Il2CppSystem.ValueTuple<IfceRef0008.IfceRef0170,
                Il2CppSystem.Collections.Generic.List<IfceRef0008.IfceRef0022>,
                Il2CppSystem.Collections.Generic.List<IfceRef0008.IfceRef0169>>>.NativeClassPtr;
            uint alignment = 0;
            if (!BuildProfile.SupportsNativeRead ||
                InteropUtil.FieldOffset(player, "IfceLookup0139") != TupleOffset ||
                InteropUtil.FieldOffset(player, "IfceLookup0140") != CompiledOffset ||
                InteropUtil.FieldOffset(player, "IfceLookup0141") != KeyOffset ||
                IL2CPP.il2cpp_class_value_size(tuple, ref alignment) != 32 ||
                InteropUtil.FieldOffset(tuple, "Item2") - NativeLayoutCatalog.BoxedValueHeader != 16 ||
                InteropUtil.FieldOffset(tuple, "Item3") - NativeLayoutCatalog.BoxedValueHeader != 24)
                throw new InvalidOperationException("Unsupported Skynote source identity layout");
            _validated = true;
        }

        internal static IntPtr SideView(IfceRef0008.IfceRef0023 list, out int count)
        {
            count = 0;
            if (list == null || list.Pointer == IntPtr.Zero) return IntPtr.Zero;
            IntPtr p = list.Pointer;
            IntPtr array = Marshal.ReadIntPtr(p + NativeLayoutCatalog.CompiledSide.MemoryObject);
            int index = array == IntPtr.Zero ? 0 : Marshal.ReadInt32(p + NativeLayoutCatalog.CompiledSide.MemoryIndex);
            int length = array == IntPtr.Zero ? -1 : Marshal.ReadInt32(p + NativeLayoutCatalog.CompiledSide.MemoryIndex + 4);
            if (array == IntPtr.Zero) array = Marshal.ReadIntPtr(p + NativeLayoutCatalog.CompiledSide.PositionArray);
            count = list.IfceRef0250;
            if (array == IntPtr.Zero)
            {
                if (count == 0) return IntPtr.Zero;
                throw new InvalidOperationException("Missing Skynote side array");
            }
            long capacity = (long)IL2CPP.il2cpp_array_length(array);
            if (index < 0 || count < 0 || (long)index + count > capacity ||
                (length >= 0 && (count > length || (long)index + length > capacity)))
                throw new InvalidOperationException("Invalid Skynote side Memory view");
            return new IntPtr(array.ToInt64() + InteropUtil.ArrayDataOffset + (long)index * NativeLayoutCatalog.NoteStride);
        }
    }
}
