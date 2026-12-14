#if MELONLOADER
using System;
using System.IO;
using System.Runtime.Loader;
using Il2CppInterop.Runtime.Injection;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.UI.Common;
using Mono.Cecil;

namespace InFalsusChartExt
{
    // The injector prefixes the type but still searches the native assembly name.
    // Restrict forwarding to the synchronous registration call and to these signatures.
    internal static class MelonInputRegistration
    {
        private static class Attempt<T>
        {
            internal static bool Started, Complete;
        }

        internal static void Register<T>() where T : UnityEngine.MonoBehaviour
        {
            if (Attempt<T>.Complete) return;
            if (Attempt<T>.Started)
                throw new InvalidOperationException($"Input registration previously failed for {typeof(T).Name}.");
            Attempt<T>.Started = true;
            try
            {
                bool settings = typeof(T) == typeof(AutoplaySettingsButtonSideCar);
                WithSignatureTypes(settings, () => ClassInjector.RegisterTypeInIl2Cpp<T>());
                Attempt<T>.Complete = true;
            }
            catch (Exception ex)
            {
                ChartExtMod.Log.Error($"[Input] {typeof(T).Name} registration failed: {ex}");
                throw;
            }
        }

        internal static void WithSignatureTypes(bool settings, Action register)
        {
            string name = settings ? "Game.UI.Common" : "Game.Input";
            Type[] types = settings ? new[] { typeof(UIButton) } :
                new[] { typeof(CurrentKeyboardModifiersState), typeof(InputReceiverMouseButton) };
            bool Resolves(Type t) => Type.GetType(t.FullName + ", " + name, false) == t;
            if (Array.TrueForAll(types, Resolves))
            {
                register();
                return;
            }

            var context = new AssemblyLoadContext("IFCE:" + name, isCollectible: true);
            try
            {
                using var module = ModuleDefinition.CreateModule(name, ModuleKind.Dll);
                foreach (Type t in types)
                {
                    var reference = module.ImportReference(t);
                    module.ExportedTypes.Add(new ExportedType(t.Namespace, t.Name, module, reference.Scope)
                        { IsForwarder = true, IsPublic = true });
                }
                using var buffer = new MemoryStream();
                module.Write(buffer);
                buffer.Position = 0;
                context.LoadFromStream(buffer);
                using var scope = context.EnterContextualReflection();
                foreach (Type t in types)
                    if (!Resolves(t))
                        throw new TypeLoadException($"Cannot resolve {t.FullName} through {name}.");
                register();
            }
            finally { context.Unload(); }
        }
    }
}
#endif
