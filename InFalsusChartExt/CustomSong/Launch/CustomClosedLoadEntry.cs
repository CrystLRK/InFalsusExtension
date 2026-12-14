using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;

namespace InFalsusChartExt
{
    /// <summary>Startup-only validation of the three existing custom source wrapper MethodInfo stores.</summary>
    internal static class CustomClosedLoadEntry
    {
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);

        internal static IntPtr Resolve(NativePatchTargetProfile target, IntPtr ownerClass,
            IntPtr songSelectMethod, IntPtr resultsMethod, IntPtr storyMethod)
        {
            // The common resolver deliberately supports Material only. Do not
            // broaden it or reconstruct a different generic method here: the
            // wrapper has already closed each exact, explicitly allowed source.
            if(!NativePatchTargetResolver.IsAvailable("customSharedLoad"))
                throw new InvalidOperationException("Custom shared managed signature unavailable");
            IntPtr module=GetModuleHandle("GameAssembly.dll");
            if(module==IntPtr.Zero || ownerClass==IntPtr.Zero)
                throw new InvalidOperationException("Custom shared native module/class unavailable");
            IntPtr entry=IntPtr.Zero;
            foreach(IntPtr method in new[] { songSelectMethod,resultsMethod,storyMethod })
            {
                if(method==IntPtr.Zero) throw new InvalidOperationException("Custom closed source MethodInfo missing");
                IntPtr klass=IL2CPP.il2cpp_method_get_class(method);
                if(klass!=ownerClass) throw new InvalidOperationException("Custom closed source MethodInfo owner mismatch");
                IntPtr current=Marshal.ReadIntPtr(method);
                if(current==IntPtr.Zero) throw new InvalidOperationException("Custom closed source native entry missing");
                long rva=current.ToInt64()-module.ToInt64();
                if(rva!=target.Rva || target.Prologue.Length==0)
                    throw new InvalidOperationException($"Custom closed source entry is outside the expected body: actual RVA=0x{rva:X}");
                IntPtr image=IL2CPP.il2cpp_class_get_image(klass);
                string assembly=image==IntPtr.Zero ? null : Marshal.PtrToStringAnsi(IL2CPP.il2cpp_image_get_name(image));
                byte[] prologue=new byte[target.Prologue.Length];
                Marshal.Copy(current,prologue,0,prologue.Length);
                Verify(target,assembly,
                    Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_namespace(klass)),
                    Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(klass)),
                    Marshal.PtrToStringAnsi(IL2CPP.il2cpp_method_get_name(method)),
                    IL2CPP.il2cpp_method_is_inflated(method),IL2CPP.il2cpp_method_is_instance(method),
                    checked((int)IL2CPP.il2cpp_method_get_param_count(method)),
                    rva,prologue);
                if(entry!=IntPtr.Zero && entry!=current)
                    throw new InvalidOperationException("Custom source generic bodies do not share the validated entry");
                entry=current;
            }
            return entry;
        }

        // Kept separate so malformed/wrong-body observations can be executed
        // against this production guard offline, without starting native Unity.
        internal static void Verify(NativePatchTargetProfile target,string assembly,string ns,string cls,
            string method,bool inflated,bool instance,int parameters,long rva,byte[] prologue)
        {
            if(target==null || target.Key!="customSharedLoad" || string.IsNullOrEmpty(target.Method) || target.ReturnType!="System.Void" ||
                target.GenericArity!=1 || target.ParameterTypes.Length!=4 || target.Rva<=0 || target.Prologue.Length==0)
                throw new InvalidOperationException("Custom shared target profile is incomplete");
            static string Image(string name) => name!=null && name.EndsWith(".dll",StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
            if(!string.Equals(Image(assembly),Image(target.Assembly),StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(ns,target.Namespace,StringComparison.Ordinal) || !string.Equals(cls,target.Class,StringComparison.Ordinal) ||
                !string.Equals(method,target.Method,StringComparison.Ordinal) || !inflated || instance || parameters!=4)
                throw new InvalidOperationException("Custom closed source native identity/signature mismatch");
            if(rva!=target.Rva || prologue==null || !prologue.AsSpan().SequenceEqual(target.Prologue))
                throw new InvalidOperationException($"Custom closed source native entry mismatch: actual RVA=0x{rva:X}, expected=0x{target.Rva:X}");
        }
    }
}
