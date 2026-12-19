using System;
using Il2CppInterop.Runtime;
#if MELONLOADER
using IfceRef0090;
#elif BEPINEX
using IfceRef0091;
#endif
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace InFalsusChartExt
{
    /// <summary>Metadata writes of the manager's single unload slot, with reference barriers.</summary>
    internal sealed unsafe class CustomLibrarySceneHandleField
    {
        private readonly IfceRef0092 _manager;
        private readonly IntPtr _field, _type;
        private readonly AsyncOperationHandle<SceneInstance> _empty;

        internal CustomLibrarySceneHandleField(IfceRef0092 manager, string name = "IfceLookup0104")
        {
            _manager = manager ?? throw new InvalidOperationException("Scene manager is unavailable");
            if (name != "IfceLookup0104" && name != "IfceLookup0105") throw new ArgumentException("Unsupported owned scene operation slot");
            _field = IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(manager.Pointer), name);
            if (_field == IntPtr.Zero || (IL2CPP.il2cpp_field_get_flags(_field) & 0x10) != 0)
                throw new MissingFieldException("Native unload operation slot is unavailable");
            _type = IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(_field));
            uint alignment = 0;
            if (_type != Il2CppClassPointerStore<AsyncOperationHandle<SceneInstance>>.NativeClassPtr ||
                !IL2CPP.il2cpp_class_is_valuetype(_type) || IL2CPP.il2cpp_class_value_size(_type, ref alignment) != 24)
                throw new InvalidOperationException("Native unload operation slot layout changed");
            byte* zero = stackalloc byte[24];
            for (int i = 0; i < 24; i++) zero[i] = 0;
            IntPtr boxed = IL2CPP.il2cpp_value_box(_type, (IntPtr)zero);
            if (boxed == IntPtr.Zero) throw new OutOfMemoryException("Empty native operation allocation failed");
            _empty = new AsyncOperationHandle<SceneInstance>(boxed);
        }

        internal AsyncOperationHandle<SceneInstance> Read()
        {
            IntPtr boxed = IL2CPP.il2cpp_field_get_value_object(_field, _manager.Pointer);
            if (boxed == IntPtr.Zero || IL2CPP.il2cpp_object_get_class(boxed) != _type)
                throw new InvalidOperationException("Native unload slot read layout changed");
            return new AsyncOperationHandle<SceneInstance>(boxed);
        }

        internal void Write(AsyncOperationHandle<SceneInstance> value)
        {
            if (value == null || IL2CPP.il2cpp_object_get_class(value.Pointer) != _type)
                throw new InvalidOperationException("Native unload slot write layout changed");
            IL2CPP.il2cpp_field_set_value(_manager.Pointer, _field, (void*)IL2CPP.il2cpp_object_unbox(value.Pointer));
            if (!Read().Equals(value)) throw new InvalidOperationException("Native unload slot write did not roundtrip");
            GC.KeepAlive(value); GC.KeepAlive(_manager);
        }

        internal void Clear(AsyncOperationHandle<SceneInstance> expected)
        {
            if (!Read().Equals(expected)) throw new InvalidOperationException("Native unload operation owner changed");
            Write(_empty);
        }
    }
}
