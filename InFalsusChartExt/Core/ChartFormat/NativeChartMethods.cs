using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;

namespace InFalsusChartExt
{
    // Enumerate the declaring class itself. A failed token lookup in Interop can
    // otherwise manufacture a non-null MethodInfo with no callable method.
    internal static class NativeChartMethods
    {
        private const int VoidType = 0x01, Int32Type = 0x08, UInt32Type = 0x09, StringType = 0x0e;

        internal static IntPtr Constructor(IntPtr owner, IntPtr tuple)
        {
            var profile = NativeAbiProfileStore.Selected;
            if (profile == null || tuple == IntPtr.Zero) throw new InvalidOperationException("Missing chart ABI");
            string name = profile.String("ChartMethods", "modelName");
            if (name != ".ctor") throw new MissingMethodException("Invalid chart constructor name");
            return Find(owner, profile.Int("ChartMethods", "modelToken"), name, 2, method =>
                Primitive(IL2CPP.il2cpp_method_get_return_type(method), VoidType) &&
                Value(IL2CPP.il2cpp_method_get_param(method, 0), tuple) &&
                Primitive(IL2CPP.il2cpp_method_get_param(method, 1), StringType));
        }

        internal static IntPtr Reader(IntPtr owner, IntPtr container, IntPtr span)
        {
            var profile = NativeAbiProfileStore.Selected;
            if (profile == null || container == IntPtr.Zero || span == IntPtr.Zero)
                throw new InvalidOperationException("Missing archive ABI");
            string result = profile.String("ChartMethods", "readResult");
            return Find(owner, profile.Int("ChartMethods", "readToken"),
                profile.String("ChartMethods", "readName"), 3, method =>
                Primitive(IL2CPP.il2cpp_method_get_param(method, 0), UInt32Type) &&
                Value(IL2CPP.il2cpp_method_get_param(method, 1), span) &&
                Primitive(IL2CPP.il2cpp_method_get_param(method, 2), UInt32Type, true) &&
                Result(IL2CPP.il2cpp_method_get_return_type(method), container, result));
        }

        private static bool Primitive(IntPtr type, int kind, bool byRef = false) =>
            type != IntPtr.Zero && IL2CPP.il2cpp_type_is_byref(type) == byRef &&
            IL2CPP.il2cpp_type_get_type(type) == kind;

        private static bool Value(IntPtr type, IntPtr expected) =>
            type != IntPtr.Zero && !IL2CPP.il2cpp_type_is_byref(type) &&
            IL2CPP.il2cpp_class_from_type(type) == expected;

        private static bool Result(IntPtr type, IntPtr container, string name)
        {
            if (type == IntPtr.Zero || IL2CPP.il2cpp_type_is_byref(type)) return false;
            IntPtr value = IL2CPP.il2cpp_class_from_type(type);
            return value != IntPtr.Zero && IL2CPP.il2cpp_class_is_enum(value) &&
                IL2CPP.il2cpp_class_get_declaring_type(value) == container &&
                Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(value)) == name &&
                Primitive(IL2CPP.il2cpp_class_enum_basetype(value), Int32Type);
        }

        private static IntPtr Find(IntPtr owner, int token, string name, uint count, Func<IntPtr,bool> signature)
        {
            if (owner == IntPtr.Zero || (token >> 24) != 6 || string.IsNullOrEmpty(name))
                throw new MissingMethodException("Incomplete chart method profile");
            IntPtr iterator = IntPtr.Zero, found = IntPtr.Zero;
            while (true)
            {
                IntPtr method = IL2CPP.il2cpp_class_get_methods(owner, ref iterator);
                if (method == IntPtr.Zero) break;
                if (IL2CPP.il2cpp_method_get_token(method) != (uint)token) continue;
                if (found != IntPtr.Zero || IL2CPP.il2cpp_method_get_class(method) != owner ||
                    !IL2CPP.il2cpp_method_is_instance(method) || IL2CPP.il2cpp_method_is_generic(method) ||
                    Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name(method)) != name ||
                    IL2CPP.il2cpp_method_get_param_count(method) != count || !signature(method) ||
                    Marshal.ReadIntPtr(method) == IntPtr.Zero)
                    throw new MissingMethodException($"Chart method mismatch: {name} token 0x{token:X8}");
                found = method;
            }
            if (found == IntPtr.Zero)
                throw new MissingMethodException($"Chart method absent: {name} token 0x{token:X8}");
            return found;
        }
    }
}
