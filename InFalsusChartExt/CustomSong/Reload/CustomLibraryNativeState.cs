using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;

namespace InFalsusChartExt
{
    /// <summary>GC-rooted reference snapshots and typed metadata writes for the explicit reload write set.</summary>
    internal sealed unsafe class CustomLibraryNativeState
    {
        private sealed class Field
        {
            internal readonly Il2CppObjectBase Owner;
            internal readonly string Name;
            internal readonly IntPtr Metadata;
            internal readonly IntPtr ValueClass;
            internal readonly Il2CppSystem.Object Original;
            internal Field(Il2CppObjectBase owner, string name)
            {
                Owner = owner ?? throw new ArgumentNullException(nameof(owner));
                Name = name;
                IntPtr type = IL2CPP.il2cpp_object_get_class(owner.Pointer);
                Metadata = IL2CPP.il2cpp_class_get_field_from_name(type, name);
                ValueClass = Metadata == IntPtr.Zero ? IntPtr.Zero :
                    IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(Metadata));
                if (Metadata == IntPtr.Zero || ValueClass == IntPtr.Zero ||
                    (IL2CPP.il2cpp_field_get_flags(Metadata) & 0x10) != 0 || IL2CPP.il2cpp_class_is_valuetype(ValueClass))
                    throw new InvalidOperationException("Reload reference field layout unavailable: " + name);
                IntPtr value = IntPtr.Zero;
                IL2CPP.il2cpp_field_get_value(owner.Pointer, Metadata, &value);
                Original = value == IntPtr.Zero ? null : new Il2CppSystem.Object(value);
            }
            internal void Write(Il2CppObjectBase value)
            {
                IntPtr pointer = value?.Pointer ?? IntPtr.Zero;
                if (pointer != IntPtr.Zero && !IL2CPP.il2cpp_class_is_assignable_from(
                    ValueClass, IL2CPP.il2cpp_object_get_class(pointer)))
                    throw new InvalidOperationException("Reload reference field type mismatch: " + Name);
                // Reference setters consume the object pointer itself; getters use an output buffer.
                IL2CPP.il2cpp_field_set_value(Owner.Pointer, Metadata, (void*)pointer);
                IntPtr actual = IntPtr.Zero;
                IL2CPP.il2cpp_field_get_value(Owner.Pointer, Metadata, &actual);
                if (actual != pointer) throw new InvalidOperationException("Reload reference field roundtrip mismatch: " + Name);
                GC.KeepAlive(value); GC.KeepAlive(Owner);
            }
        }

        private readonly List<Field> _fields = new();
        internal void Capture(Il2CppObjectBase owner, params string[] names)
        {
            foreach (string name in names)
            {
                if (_fields.Exists(f => f.Owner.Pointer == owner.Pointer && f.Name == name))
                    throw new InvalidOperationException("Reload field already captured: " + name);
                _fields.Add(new Field(owner, name));
            }
        }
        internal Il2CppSystem.Object Original(Il2CppObjectBase owner, string name) => Find(owner, name).Original;
        internal void RequireUnchanged(params string[] ignoredNames)
        {
            foreach (Field field in _fields)
            {
                if (Array.IndexOf(ignoredNames, field.Name) >= 0) continue;
                IntPtr actual = IntPtr.Zero;
                IL2CPP.il2cpp_field_get_value(field.Owner.Pointer, field.Metadata, &actual);
                if (actual != (field.Original?.Pointer ?? IntPtr.Zero))
                    throw new InvalidOperationException("Reload field changed during preparation: " + field.Name);
            }
        }
        internal void Write(Il2CppObjectBase owner, string name, Il2CppObjectBase value) => Find(owner, name).Write(value);
        internal void Restore(params string[] excludedNames)
        {
            // Restoration is best-effort over the entire write set, never stop
            // after the first field while leaving later arrays in the new generation.
            var failures = new List<Exception>();
            for (int i = _fields.Count - 1; i >= 0; i--)
            {
                if (Array.IndexOf(excludedNames, _fields[i].Name) >= 0) continue;
                try { _fields[i].Write(_fields[i].Original); }
                catch (Exception error) { failures.Add(error); }
            }
            if (failures.Count != 0) throw new AggregateException("Custom library native restoration failed", failures);
        }
        private Field Find(Il2CppObjectBase owner, string name) =>
            _fields.Find(f => f.Owner.Pointer == owner.Pointer && f.Name == name)
            ?? throw new InvalidOperationException("Reload write was not captured: " + name);
    }
}
