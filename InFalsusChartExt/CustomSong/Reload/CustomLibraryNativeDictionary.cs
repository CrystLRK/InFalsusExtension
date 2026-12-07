using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;

namespace InFalsusChartExt
{
    /// <summary>Existing closed AOT dictionaries only; value arguments are unboxed exactly once.</summary>
    internal sealed unsafe class CustomLibraryNativeDictionary
    {
        internal sealed class Entry
        {
            internal readonly Il2CppSystem.Object Key, Value;
            internal Entry(Il2CppSystem.Object key, Il2CppSystem.Object value) { Key = key; Value = value; }
        }

        private readonly Il2CppSystem.Object _owner;
        private readonly IntPtr _class, _add, _enumerate, _count;
        internal IntPtr Pointer => _owner.Pointer;
        internal IntPtr KeyClass => IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_method_get_param(_add, 0));
        internal IntPtr ValueClass => IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_method_get_param(_add, 1));
        internal int Version
        {
            get
            {
                IntPtr metadata = IL2CPP.il2cpp_class_get_field_from_name(_class, "_version");
                if (metadata == IntPtr.Zero) throw new MissingFieldException("Native dictionary version is unavailable");
                IntPtr type = IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(metadata));
                uint alignment = 0;
                if (Name(type) != "Int32" || !IL2CPP.il2cpp_class_is_valuetype(type) ||
                    IL2CPP.il2cpp_class_value_size(type, ref alignment) != 4)
                    throw new InvalidOperationException("Native dictionary version layout mismatch");
                int value = 0; IL2CPP.il2cpp_field_get_value(Pointer, metadata, &value);
                GC.KeepAlive(_owner); return value;
            }
        }

        internal CustomLibraryNativeDictionary(Il2CppSystem.Object owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _class = IL2CPP.il2cpp_object_get_class(owner.Pointer);
            if (_class == IntPtr.Zero || Name(_class) != "Dictionary`2")
                throw new InvalidOperationException("Expected existing closed native dictionary");
            _add = Method(_class, "Add", 2);
            _enumerate = Method(_class, "GetEnumerator", 0);
            _count = Method(_class, "get_Count", 0);
            for (uint i = 0; i < 2; i++)
            {
                IntPtr type = IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_method_get_param(_add, i));
                if (type == IntPtr.Zero || !IL2CPP.il2cpp_class_is_valuetype(type))
                    throw new InvalidOperationException("Reload dictionary must contain native value keys and values");
            }
        }

        internal int Count
        {
            get
            {
                Il2CppSystem.Object boxed = Invoke(_count, Pointer, null);
                RequireValue(boxed, "Int32", 4);
                int result = Marshal.ReadInt32(IL2CPP.il2cpp_object_unbox(boxed.Pointer));
                GC.KeepAlive(boxed);
                if (result < 0 || result > 2_000_000)
                    throw new InvalidOperationException("Native dictionary count exceeds reload bounds");
                return result;
            }
        }

        internal CustomLibraryNativeDictionary CreateEmpty()
        {
            IntPtr pointer = IL2CPP.il2cpp_object_new(_class);
            if (pointer == IntPtr.Zero) throw new OutOfMemoryException("Native dictionary allocation failed");
            var root = new Il2CppSystem.Object(pointer);
            Invoke(Method(_class, ".ctor", 0), pointer, null, allowVoid: true);
            return new CustomLibraryNativeDictionary(root);
        }

        internal void Add(Il2CppSystem.Object key, Il2CppSystem.Object value)
        {
            RequireArgument(key, 0); RequireArgument(value, 1);
            IntPtr* arguments = stackalloc IntPtr[2];
            arguments[0] = IL2CPP.il2cpp_object_unbox(key.Pointer);
            arguments[1] = IL2CPP.il2cpp_object_unbox(value.Pointer);
            Invoke(_add, Pointer, (void**)arguments, allowVoid: true);
            GC.KeepAlive(key); GC.KeepAlive(value); GC.KeepAlive(_owner);
        }

        private void RequireArgument(Il2CppSystem.Object value, uint parameter)
        {
            if (value == null || IL2CPP.il2cpp_object_get_class(value.Pointer) !=
                IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_method_get_param(_add, parameter)))
                throw new InvalidOperationException("Native dictionary argument type changed");
        }

        internal List<Entry> ReadEntries(int maximum)
        {
            int count = Count;
            int version = Version;
            if (count > maximum) throw new InvalidOperationException("Native dictionary snapshot budget exceeded");
            var result = new List<Entry>(count);
            Il2CppSystem.Object enumerator = Invoke(_enumerate, Pointer, null);
            IntPtr type = IL2CPP.il2cpp_object_get_class(enumerator.Pointer);
            if (!IL2CPP.il2cpp_class_is_valuetype(type))
                throw new InvalidOperationException("Unknown native dictionary enumerator layout");
            IntPtr next = Method(type, "MoveNext", 0), current = Method(type, "get_Current", 0);
            IntPtr dispose = Method(type, "Dispose", 0);
            try
            {
                while (true)
                {
                    Il2CppSystem.Object more = Invoke(next, IL2CPP.il2cpp_object_unbox(enumerator.Pointer), null);
                    RequireValue(more, "Boolean", 1);
                    bool available = Marshal.ReadByte(IL2CPP.il2cpp_object_unbox(more.Pointer)) != 0;
                    GC.KeepAlive(more);
                    if (!available) break;
                    if (result.Count >= count) throw new InvalidOperationException("Native dictionary changed during snapshot");
                    Il2CppSystem.Object pair = Invoke(current, IL2CPP.il2cpp_object_unbox(enumerator.Pointer), null);
                    IntPtr pairClass = IL2CPP.il2cpp_object_get_class(pair.Pointer);
                    if (!IL2CPP.il2cpp_class_is_valuetype(pairClass) || Name(pairClass) != "KeyValuePair`2")
                        throw new InvalidOperationException("Unknown native dictionary entry layout");
                    IntPtr instance = IL2CPP.il2cpp_object_unbox(pair.Pointer);
                    var key = Invoke(Method(pairClass, "get_Key", 0), instance, null);
                    var value = Invoke(Method(pairClass, "get_Value", 0), instance, null);
                    RequireArgument(key, 0); RequireArgument(value, 1);
                    result.Add(new Entry(key, value));
                    GC.KeepAlive(pair);
                }
                if (result.Count != count || Count != count || Version != version)
                    throw new InvalidOperationException("Native dictionary changed during snapshot");
                return result;
            }
            finally
            {
                Invoke(dispose, IL2CPP.il2cpp_object_unbox(enumerator.Pointer), null, allowVoid: true);
                GC.KeepAlive(enumerator); GC.KeepAlive(_owner);
            }
        }

        private static IntPtr Method(IntPtr type, string name, int parameters)
        {
            IntPtr method = IL2CPP.il2cpp_class_get_method_from_name(type, name, parameters);
            if (method == IntPtr.Zero) throw new MissingMethodException("Existing native dictionary method unavailable: " + name);
            return method;
        }

        private static Il2CppSystem.Object Invoke(IntPtr method, IntPtr instance, void** arguments, bool allowVoid = false)
        {
            IntPtr error = IntPtr.Zero;
            IntPtr result = IL2CPP.il2cpp_runtime_invoke(method, instance, arguments, ref error);
            Il2CppException.RaiseExceptionIfNecessary(error);
            if (result == IntPtr.Zero)
            {
                if (allowVoid) return null;
                throw new InvalidOperationException("Native dictionary method returned no value");
            }
            return new Il2CppSystem.Object(result);
        }

        private static string Name(IntPtr type) => Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(type));
        private static void RequireValue(Il2CppSystem.Object value, string name, uint size)
        {
            IntPtr type = value == null ? IntPtr.Zero : IL2CPP.il2cpp_object_get_class(value.Pointer);
            uint alignment = 0;
            if (type == IntPtr.Zero || Name(type) != name || !IL2CPP.il2cpp_class_is_valuetype(type) ||
                IL2CPP.il2cpp_class_value_size(type, ref alignment) != size)
                throw new InvalidOperationException("Native dictionary primitive return layout mismatch");
        }
    }
}
