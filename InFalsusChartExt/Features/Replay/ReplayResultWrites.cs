using System;
using System.Linq;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    internal sealed class ReplayResultWrites
    {
        private const int DelegateMethodInfo = 0x28;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SortDelegate(IntPtr inventory, IntPtr method);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void LootDelegate(IntPtr loot, int table, ulong state, IntPtr method);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);

        [ThreadStatic]
        private static ReplayResultWrites _scope;
        private static NativeDetourHook<SortDelegate> _sort;
        private static NativeDetourHook<LootDelegate> _loot;
        private static IntPtr _saveFirst, _saveSecond, _saveThird;

        private readonly IntPtr _save, _results, _inventory, _drops;
        private readonly ushort _songId;
        private readonly ChartDifficultyFlag _difficulty;
        private readonly long _best;

        private ReplayResultWrites(IfceRef0012.IfceRef0043 save, SongInfo song, ChartDifficultyFlag difficulty)
        {
            var results = save.IfceRef0130();
            _save = save.Pointer;
            _results = results.Pointer;
            _inventory = save.IfceRef0336().Pointer;
            _drops = save.IfceRef0337().Pointer;
            _songId = song.Id.Value;
            _difficulty = difficulty;
            if (_save == IntPtr.Zero || _results == IntPtr.Zero || _inventory == IntPtr.Zero || _drops == IntPtr.Zero)
                throw new InvalidOperationException("Replay result save owners are unavailable.");
            if (results.TryGetResult(ref song, difficulty, out GameResultV4 best))
                _best = unchecked((long)best.PlayerScore);
        }

        internal static ReplayResultWrites Prepare(SongInfo song, ChartDifficultyFlag difficulty)
        {
            EnsureInstalled();
            var save = IfceRef0012.IfceRef0043.IfceRef0044 ?? throw new InvalidOperationException("Current save is unavailable.");
            return new ReplayResultWrites(save, song, difficulty);
        }

        internal void Enter()
        {
            var save = IfceRef0012.IfceRef0043.IfceRef0044;
#if LAYER_CANVAS
            if (!ReplayNativeWatch.CanWatch(out var reason)) throw new InvalidOperationException(reason);
#endif
            if (_scope != null || save?.Pointer != _save || save.IfceRef0130()?.Pointer != _results ||
                save.IfceRef0336()?.Pointer != _inventory || save.IfceRef0337()?.Pointer != _drops)
                throw new InvalidOperationException("Replay result save owners changed before Start.");
            _scope = this;
        }

        internal void Exit()
        {
            if (ReferenceEquals(_scope, this))
                _scope = null;
        }

        internal static bool ProtectBest(IntPtr table, IntPtr song, IntPtr result, IntPtr existingScore)
        {
            var scope = _scope;
            if (scope == null || table != scope._results || song == IntPtr.Zero || result == IntPtr.Zero ||
                (ushort)Marshal.ReadInt16(song) != scope._songId ||
                (ushort)Marshal.ReadInt16(result) != scope._songId ||
                Marshal.ReadByte(result, 2) != (byte)scope._difficulty)
                return false;
            if (existingScore != IntPtr.Zero)
                Marshal.WriteInt64(existingScore, scope._best);
            return true;
        }

        internal static bool ProtectSave(IntPtr save, IntPtr callback)
        {
            var scope = _scope;
            if (scope == null || save != scope._save || callback == IntPtr.Zero)
                return false;
            var method = Marshal.ReadIntPtr(callback, DelegateMethodInfo);
            return method == _saveFirst || method == _saveSecond || method == _saveThird;
        }

        internal static bool ProtectInventory(IntPtr inventory) =>
            _scope != null && inventory == _scope._inventory;

        private static void Sort(IntPtr inventory, IntPtr method)
        {
            if (!ProtectInventory(inventory))
                _sort.Trampoline(inventory, method);
        }

        private static void SetLoot(IntPtr loot, int table, ulong state, IntPtr method)
        {
            if (_scope == null || loot != _scope._drops)
                _loot.Trampoline(loot, table, state, method);
        }

        internal static void EnsureInstalled()
        {
            if (_sort?.IsHooked == true && _loot?.IsHooked == true)
                return;
            var profile = BuildProfile.Current;
            if (!profile.SupportsFeature(VerifiedFeature.ReplayResultWrites) ||
                !HasPrefix(NativePatchTargetResolver.ResolveHarmony("resultsStart"), typeof(ResultsScoreCapturePatch)) ||
                !HasPrefix(NativePatchTargetResolver.ResolveHarmony("saveRequest"), typeof(AutoplaySaveFreezePatch)) ||
                !HasPrefix(AccessTools.Method(typeof(IotaInventory), "Add", new[] { typeof(IotaInstance) }),
                    typeof(AutoplayInventoryAddPatch)))
                throw new InvalidOperationException("Replay result write protection does not match this game build.");

            IntPtr module = GetModuleHandle("GameAssembly.dll");
            if (module == IntPtr.Zero)
                throw new InvalidOperationException("GameAssembly is unavailable.");
            IntPtr resultsClass = Il2CppClassPointerStore<ResultsScene>.NativeClassPtr;
            IntPtr lambdaClass = IL2CPP.GetIl2CppNestedType(resultsClass, "<>c");
            _saveFirst = ValidateSaveCallback(lambdaClass, "IfceLookup0125", module);
            _saveSecond = ValidateSaveCallback(lambdaClass, "IfceLookup0126", module);
            _saveThird = ValidateSaveCallback(lambdaClass, "IfceLookup0156", module);
            if (_saveFirst == _saveSecond || _saveFirst == _saveThird || _saveSecond == _saveThird)
                throw new InvalidOperationException("Replay result save callbacks do not have distinct metadata.");

            var sort = ValidateEntry(Il2CppClassPointerStore<IotaInventory>.NativeClassPtr, "EnsureSorted", 0, module,
                profile.Abi.Int("Replay", "sort"), profile.Abi.String("Replay", "sortPrefix"));
            var loot = ValidateEntry(Il2CppClassPointerStore<LootDropState>.NativeClassPtr, "Set", 2, module,
                profile.Abi.Int("Replay", "loot"), profile.Abi.String("Replay", "lootPrefix"));
            if (!AutoplayResultsUpdateNativePatch.Install())
                throw new InvalidOperationException("Replay result best-score detour is unavailable.");

            try
            {
                _sort = new NativeDetourHook<SortDelegate> { Target = sort, DetourDelegate = Sort };
                _loot = new NativeDetourHook<LootDelegate> { Target = loot, DetourDelegate = SetLoot };
                _sort.Attach();
                _loot.Attach();
                if (!_sort.IsHooked || _sort.Trampoline == null || !_loot.IsHooked || _loot.Trampoline == null)
                    throw new InvalidOperationException("Replay result write detours did not attach.");
            }
            catch
            {
                Uninstall();
                throw;
            }
        }

        private static bool HasPrefix(System.Reflection.MethodBase method, Type patch) => method != null &&
            HarmonyLib.Harmony.GetPatchInfo(method)?.Prefixes.Any(prefix => prefix.PatchMethod.DeclaringType == patch) == true;

        private static IntPtr ValidateSaveCallback(IntPtr klass, string methodName, IntPtr module)
        {
            if (klass == IntPtr.Zero)
                throw new MissingMemberException("ResultsScene", "<>c");
            var method = IL2CPP.il2cpp_class_get_method_from_name(klass, methodName, 1);
            if (method == IntPtr.Zero || IL2CPP.il2cpp_method_get_class(method) != klass ||
                Marshal.ReadIntPtr(method) != IntPtr.Add(module, NativeAbiProfileStore.Selected.Int("Replay", "save")))
                throw new MissingMethodException("ResultsScene.<>c", methodName);
            return method;
        }

        private static IntPtr ValidateEntry(IntPtr klass, string name, int arguments,
            IntPtr module, int rva, string prologue)
        {
            if (klass == IntPtr.Zero)
                throw new MissingMethodException(name);
            var method = IL2CPP.il2cpp_class_get_method_from_name(klass, name, arguments);
            var entry = IntPtr.Add(module, rva);
            if (method == IntPtr.Zero || IL2CPP.il2cpp_method_get_class(method) != klass ||
                Marshal.ReadIntPtr(method) != entry)
                throw new MissingMethodException(name);
            byte[] expected = Convert.FromHexString(prologue);
            byte[] actual = new byte[expected.Length];
            Marshal.Copy(entry, actual, 0, actual.Length);
            if (!actual.AsSpan().SequenceEqual(expected))
                throw new InvalidOperationException("Replay result native entry changed: " + name);
            return entry;
        }

        internal static void Uninstall()
        {
            _loot?.Detach();
            _sort?.Detach();
            _loot = null;
            _sort = null;
        }
    }
}
