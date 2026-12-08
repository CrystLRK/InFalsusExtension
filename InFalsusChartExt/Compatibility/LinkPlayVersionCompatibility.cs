using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace InFalsusChartExt
{
    /// <summary>One comparison-site compatibility shim. Never changes reflected attributes.</summary>
    internal static class LinkPlayVersionCompatibility
    {
        private const string Owner = "com.ifce.linkplay.version-comparison";
        private const string AdapterName = "InFalsus.LinkPlay.InFalsusExtensionChart";
        private static readonly object Sync = new();
        private static readonly HashSet<Assembly> Examined = new();
        private static HarmonyLib.Harmony _harmony;
        private static MethodInfo _target;
        private static Assembly _adapterAssembly;
        private static bool _subscribed;
        private static volatile bool _compatible;

        internal static void Install()
        {
            lock (Sync)
            {
                if (_subscribed) return;
                _harmony = new HarmonyLib.Harmony(Owner);
                AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
                _subscribed = true;
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                    TryInstall(assembly);
            }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            lock (Sync)
                if (_subscribed) TryInstall(args.LoadedAssembly);
        }

        private static void TryInstall(Assembly assembly)
        {
            if (!string.Equals(assembly.GetName().Name, "InFalsus.LinkPlay", StringComparison.Ordinal) ||
                !Examined.Add(assembly)) return;
            try
            {
                if (_adapterAssembly != null) throw new InvalidOperationException("Multiple LinkPlay assemblies");
                Type adapter = assembly.GetType(AdapterName, false);
                MethodInfo entry = adapter?.GetMethod("GetSong", BindingFlags.NonPublic | BindingFlags.Static,
                    null, new[] { typeof(string) }, null);
                if (entry == null || entry.ReturnType != typeof(object))
                    throw new InvalidOperationException("LinkPlay Extension adapter is unavailable");
                List<Instruction> outer = Read(entry);
                if (!outer.Any(i => Equals(i.Operand, "TryGetSongByBaseName")) ||
                    !outer.Any(i => Equals(i.Operand, "InFalsusChartExt.CustomSong.Lifecycle.CustomSongRuntime")))
                    throw new InvalidOperationException("Unknown LinkPlay song lookup contract");
                ValidateContract(typeof(ChartExtMod).Assembly);
                if (IsNativeAdapter(entry, outer))
                {
                    _adapterAssembly = assembly;
                    ChartExtMod.Log.Msg("[LinkPlayCompat] Native Extension contract recognized; no version patch required.");
                    return;
                }
#if MELONLOADER
                const string attributeName = "MelonLoader.MelonInfoAttribute";
                const string attributeSource = "System.Reflection.Assembly";
                IList<CustomAttributeData> ownAttributes = typeof(ChartExtMod).Assembly.GetCustomAttributesData();
#else
                const string attributeName = "BepInEx.BepInPlugin";
                const string attributeSource = "System.Reflection.MemberInfo";
                if (!outer.Any(i => Equals(i.Operand, "InFalsusChartExt.BepInExChartExtPlugin")))
                    throw new InvalidOperationException("Unknown LinkPlay BepInEx attribute source");
                IList<CustomAttributeData> ownAttributes = typeof(BepInExChartExtPlugin).GetCustomAttributesData();
#endif
                if (!outer.Any(i => i.Operand is MethodInfo method &&
                    method.Name == "GetCustomAttributesData" && method.DeclaringType?.FullName == attributeSource))
                    throw new InvalidOperationException("Unknown LinkPlay attribute read");
                if (ownAttributes.Count(a => a.AttributeType.FullName == attributeName &&
                    a.ConstructorArguments.Count > 2 && Equals(a.ConstructorArguments[2].Value, "0.5.0")) != 1)
                {
                    ChartExtMod.Log.Msg("[LinkPlayCompat] Legacy 0.5.0 version shim is unavailable for this release.");
                    return;
                }
                MethodInfo[] predicates = outer.Where(i => i.Code == OpCodes.Ldftn)
                    .Select(i => i.Operand as MethodInfo)
                    .Where(m => m != null && m.ReturnType == typeof(bool) &&
                        m.GetParameters().Length == 1 &&
                        m.GetParameters()[0].ParameterType == typeof(CustomAttributeData)).Distinct().ToArray();
                if (predicates.Length != 1 || predicates[0].DeclaringType?.Assembly != assembly)
                    throw new InvalidOperationException("Ambiguous LinkPlay version predicate");
                MethodInfo predicate = predicates[0];
                int comparison = Match(Read(predicate), attributeName);
                if (comparison < 0)
                    throw new InvalidOperationException("Unrecognized LinkPlay version-check structure");
                var existing = HarmonyLib.Harmony.GetPatchInfo(predicate);
                if (existing != null && existing.Owners.Any(id => id != Owner))
                    throw new InvalidOperationException("LinkPlay version predicate already patched");
                _target = predicate;
                _harmony.Patch(predicate, transpiler: new HarmonyMethod(
                    typeof(LinkPlayVersionCompatibility), nameof(Transpile)));
                _compatible = true;
                _adapterAssembly = assembly;
                ChartExtMod.Log.Msg("[LinkPlayCompat] Extension version comparison enabled; loader metadata unchanged.");
            }
            catch (Exception error)
            {
                _compatible = false;
                if (_target != null)
                {
                    try { _harmony.Unpatch(_target, HarmonyPatchType.All, Owner); }
                    catch { }
                    _target = null;
                }
                ChartExtMod.Log.Warning("[LinkPlayCompat] Compatibility disabled: " + error.Message);
            }
        }

        // The original ordinal equality remains the first branch, including null equality.
        internal static bool Compare(string actual, string expected)
            => string.Equals(actual, expected, StringComparison.Ordinal) ||
               (_compatible && string.Equals(actual, "0.5.0", StringComparison.Ordinal) &&
                string.Equals(expected, "0.4.0", StringComparison.Ordinal));

        // Recognize the actual assembly-name lookup, never a release number.
        // Inspect IL only: do not invoke a third-party catalog or launch method.
        internal static bool IsNativeAdapter(MethodInfo entry, IReadOnlyList<Instruction> outer)
        {
            if (outer.Any(i => Equals(i.Operand, "0.4.0") ||
                i.Operand is MethodInfo read && read.Name == "GetCustomAttributesData"))
                return false;
            MethodInfo[] finders = outer.Where(i => i.Code == OpCodes.Call &&
                    i.Operand is MethodInfo method && method.IsStatic &&
                    method.DeclaringType == entry.DeclaringType &&
                    method.ReturnType == typeof(Assembly) && method.GetParameters().Length == 0)
                .Select(i => (MethodInfo)i.Operand).Distinct().ToArray();
            if (finders.Length != 1) return false;
            List<Instruction> finder = Read(finders[0]);
            if (!finder.Any(i => IsMember(i, typeof(AppDomain), "GetAssemblies")) ||
                !finder.Any(i => i.Operand is MethodInfo m && m.DeclaringType == typeof(Enumerable) &&
                    m.Name == "SingleOrDefault" && m.IsGenericMethod &&
                    m.GetGenericArguments().SequenceEqual(new[] { typeof(Assembly) })))
                return false;
            MethodInfo[] predicates = finder.Where(i => i.Code == OpCodes.Ldftn)
                .Select(i => i.Operand as MethodInfo)
                .Where(m => m != null && m.DeclaringType?.Assembly == entry.Module.Assembly &&
                    m.ReturnType == typeof(bool) && m.GetParameters().Length == 1 &&
                    m.GetParameters()[0].ParameterType == typeof(Assembly)).Distinct().ToArray();
            if (predicates.Length != 1) return false;
            Instruction[] predicate = Read(predicates[0]).Where(i => i.Code != OpCodes.Nop).ToArray();
            return predicate.Length == 6 && Canonical(predicate[0].Code) == "ldarg" &&
                IsMember(predicate[1], typeof(Assembly), "GetName") &&
                IsMember(predicate[2], typeof(AssemblyName), "get_Name") &&
                predicate[3].Code == OpCodes.Ldstr && Equals(predicate[3].Operand, "InFalsusChartExt") &&
                IsEquality(predicate[4]) && predicate[5].Code == OpCodes.Ret;
        }

        private static IEnumerable<CodeInstruction> Transpile(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = instructions.ToList();
#if MELONLOADER
            const string attributeName = "MelonLoader.MelonInfoAttribute";
#else
            const string attributeName = "BepInEx.BepInPlugin";
#endif
            var parsed = code.Select(i => new Instruction(i.opcode, i.operand)).ToList();
            for (int n = 0; n < code.Count; n++)
                if (code[n].operand is Label label)
                    parsed[n].TargetIndex = code.FindIndex(i => i.labels.Contains(label));
            int index = Match(parsed, attributeName);
            if (original != _target || index < 0)
                throw new InvalidOperationException("LinkPlay predicate changed during patch installation");
            // Retain this instruction's labels/exception blocks and every other instruction.
            code[index].operand = typeof(LinkPlayVersionCompatibility).GetMethod(nameof(Compare),
                BindingFlags.Static | BindingFlags.NonPublic);
            return code;
        }

        internal sealed class Instruction
        {
            internal readonly OpCode Code;
            internal readonly object Operand;
            internal int TargetIndex = -1;
            internal int Offset;
            internal Instruction(OpCode code, object operand) { Code = code; Operand = operand; }
        }

        // Structural shape from both real loaders. Tokens, lambda names, local indexes,
        // short/long branches, offsets and the LinkPlay version number are not keys.
        internal static int Match(IReadOnlyList<Instruction> source, string attributeName)
        {
            var code = source.Select((i, n) => (Value: i, Index: n))
                .Where(i => i.Value.Code != OpCodes.Nop).ToArray();
            string shape = string.Join(" ", code.Select(i => Canonical(i.Value.Code)));
            const string expected = "ldarg callvirt callvirt ldstr call brfalse ldarg callvirt callvirt ldc.i4 ble ldarg callvirt ldc.i4 callvirt stloc ldloca call isinst stloc ldloc brfalse ldloc ldstr call ret ldc.i4 ret";
            if ((shape != expected && shape != expected + " ldc.i4 ret") || !Equals(code[3].Value.Operand, attributeName) ||
                !Equals(code[23].Value.Operand, "0.4.0") ||
                Integer(code[9].Value) != 2 || Integer(code[13].Value) != 2 ||
                Integer(code[26].Value) != 0 || (code.Length == 30 && Integer(code[28].Value) != 0))
                return -1;
            int lastFalse = code[code.Length - 2].Index;
            if ((code[5].Value.TargetIndex != lastFalse && code[5].Value.TargetIndex != code[26].Index) ||
                (code[10].Value.TargetIndex != lastFalse && code[10].Value.TargetIndex != code[26].Index) ||
                (code[21].Value.TargetIndex != lastFalse && code[21].Value.TargetIndex != code[26].Index) ||
                Variable(code[0].Value) != Variable(code[6].Value) ||
                Variable(code[0].Value) != Variable(code[11].Value) ||
                Variable(code[15].Value) != Variable(code[16].Value) ||
                Variable(code[19].Value) != Variable(code[20].Value) ||
                Variable(code[19].Value) != Variable(code[22].Value)) return -1;
            if (!IsMember(code[1].Value, typeof(CustomAttributeData), "get_AttributeType") ||
                !IsMember(code[2].Value, typeof(Type), "get_FullName") ||
                !IsEquality(code[4].Value) || !IsEquality(code[24].Value) ||
                !IsMember(code[7].Value, typeof(CustomAttributeData), "get_ConstructorArguments") ||
                !IsMember(code[12].Value, typeof(CustomAttributeData), "get_ConstructorArguments") ||
                !IsMember(code[17].Value, typeof(CustomAttributeTypedArgument), "get_Value") ||
                !Equals(code[18].Value.Operand, typeof(string))) return -1;
            if (code[8].Value.Operand is not MethodInfo count || count.Name != "get_Count" ||
                count.DeclaringType != typeof(ICollection<CustomAttributeTypedArgument>) ||
                code[14].Value.Operand is not MethodInfo item || item.Name != "get_Item" ||
                item.DeclaringType != typeof(IList<CustomAttributeTypedArgument>) ||
                item.ReturnType != typeof(CustomAttributeTypedArgument)) return -1;
            return code[24].Index;
        }

        private static bool IsMember(Instruction instruction, Type type, string name)
            => instruction.Operand is MethodInfo method && method.DeclaringType == type && method.Name == name;
        private static bool IsEquality(Instruction instruction)
            => instruction.Code == OpCodes.Call && instruction.Operand is MethodInfo method &&
               method.DeclaringType == typeof(string) && method.Name == "op_Equality" &&
               method.ReturnType == typeof(bool) && method.GetParameters().Length == 2 &&
               method.GetParameters().All(p => p.ParameterType == typeof(string));

        private static string Canonical(OpCode code)
        {
            string name = code.Name;
            foreach (string prefix in new[] { "ldarg", "ldloca", "ldloc", "stloc", "ldc.i4" })
                if (name == prefix || name.StartsWith(prefix + ".", StringComparison.Ordinal)) return prefix;
            return name.EndsWith(".s", StringComparison.Ordinal) ? name.Substring(0, name.Length - 2) : name;
        }
        private static int Integer(Instruction instruction)
        {
            if (instruction.Code == OpCodes.Ldc_I4) return (int)instruction.Operand;
            if (instruction.Code == OpCodes.Ldc_I4_S) return Convert.ToInt32(instruction.Operand);
            string name = instruction.Code.Name;
            return name.StartsWith("ldc.i4.", StringComparison.Ordinal) && int.TryParse(name.Substring(7), out int n) ? n : -1;
        }

        private static int Variable(Instruction instruction)
        {
            if (instruction.Operand is LocalBuilder local) return local.LocalIndex;
            string name = instruction.Code.Name;
            int dot = name.LastIndexOf('.');
            return dot >= 0 && int.TryParse(name.Substring(dot + 1), out int n)
                ? n : Convert.ToInt32(instruction.Operand);
        }

        private static readonly Dictionary<short, OpCode> Opcodes = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null))
            .ToDictionary(o => o.Value);

        internal static List<Instruction> Read(MethodInfo method)
        {
            byte[] bytes = method.GetMethodBody()?.GetILAsByteArray()
                ?? throw new InvalidOperationException("LinkPlay method body unavailable");
            var result = new List<Instruction>();
            int offset = 0;
            while (offset < bytes.Length)
            {
                int start = offset;
                short key = bytes[offset++];
                if (key == 0xFE) key = unchecked((short)(0xFE00 | bytes[offset++]));
                if (!Opcodes.TryGetValue(key, out OpCode op))
                    throw new InvalidOperationException("Invalid LinkPlay opcode");
                object operand = null;
                int token;
                switch (op.OperandType)
                {
                    case OperandType.InlineNone: break;
                    case OperandType.ShortInlineI: operand = (sbyte)bytes[offset++]; break;
                    case OperandType.ShortInlineVar: operand = (int)bytes[offset++]; break;
                    case OperandType.InlineVar: operand = (int)BitConverter.ToUInt16(bytes, offset); offset += 2; break;
                    case OperandType.InlineI:
                    case OperandType.InlineBrTarget: operand = BitConverter.ToInt32(bytes, offset); offset += 4; break;
                    case OperandType.ShortInlineBrTarget: operand = (sbyte)bytes[offset++]; break;
                    case OperandType.InlineI8: operand = BitConverter.ToInt64(bytes, offset); offset += 8; break;
                    case OperandType.ShortInlineR: operand = BitConverter.ToSingle(bytes, offset); offset += 4; break;
                    case OperandType.InlineR: operand = BitConverter.ToDouble(bytes, offset); offset += 8; break;
                    case OperandType.InlineSwitch:
                        int count = BitConverter.ToInt32(bytes, offset);
                        if (count < 0 || count > (bytes.Length - offset - 4) / 4)
                            throw new InvalidOperationException("Invalid LinkPlay switch");
                        offset += checked(4 + count * 4); break;
                    case OperandType.InlineString:
                        token = BitConverter.ToInt32(bytes, offset); offset += 4;
                        operand = method.Module.ResolveString(token); break;
                    case OperandType.InlineField:
                    case OperandType.InlineMethod:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                        token = BitConverter.ToInt32(bytes, offset); offset += 4;
                        operand = method.Module.ResolveMember(token, method.DeclaringType?.GetGenericArguments(),
                            method.IsGenericMethod ? method.GetGenericArguments() : null); break;
                    default: throw new InvalidOperationException("Unsupported LinkPlay operand");
                }
                if (offset > bytes.Length) throw new InvalidOperationException("Truncated LinkPlay method body");
                var instruction = new Instruction(op, operand) { Offset = start };
                if (op.OperandType == OperandType.InlineBrTarget || op.OperandType == OperandType.ShortInlineBrTarget)
                    instruction.TargetIndex = checked(offset + Convert.ToInt32(operand));
                result.Add(instruction);
            }
            foreach (Instruction instruction in result)
                if (instruction.TargetIndex >= 0)
                {
                    int destination = instruction.TargetIndex;
                    instruction.TargetIndex = result.FindIndex(i => i.Offset == destination);
                    if (instruction.TargetIndex < 0)
                        throw new InvalidOperationException("Invalid LinkPlay branch target");
                }
            return result;
        }

        private static void ValidateContract(Assembly own)
        {
            Type runtime = own.GetType("InFalsusChartExt.CustomSong.Lifecycle.CustomSongRuntime", true);
            Type song = own.GetType("InFalsusChartExt.CustomSong.Discovery.CustomSongPlan", true);
            Type chart = own.GetType("InFalsusChartExt.CustomSong.Discovery.CustomChartPlan", true);
            Type blueprint = own.GetType("InFalsusChartExt.ValidatedCustomChartBlueprint", true);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            foreach (string name in new[] { "TryGetSongByBaseName", "TryGetValidatedChart" })
            {
                MethodInfo m = runtime.GetMethod(name, flags);
                Type identity = name == "TryGetSongByBaseName" ? typeof(string) : chart;
                Type value = name == "TryGetSongByBaseName" ? song : blueprint;
                if (m == null || !m.IsStatic || m.ReturnType != typeof(bool) ||
                    m.GetParameters().Length != 2 || m.GetParameters()[0].ParameterType != identity ||
                    m.GetParameters()[1].ParameterType != value.MakeByRefType())
                    throw new MissingMethodException(runtime.FullName, name);
            }
            Type config = song.GetProperty("Config", flags)?.PropertyType;
            if (config?.GetProperty("Id", flags)?.PropertyType != typeof(string) ||
                config.GetProperty("Title", flags)?.PropertyType != typeof(string) ||
                song.GetProperty("Charts", flags) == null || chart.GetProperty("Slot", flags)?.PropertyType != typeof(int) ||
                blueprint.GetField("LibraryGeneration", flags)?.FieldType != typeof(long))
                throw new InvalidOperationException("Unsupported LinkPlay Extension data contract");
            Type request = own.GetType("InFalsusChartExt.CustomChartLaunchRequest", true);
            MethodInfo instantiate = request.GetMethod("Instantiate", flags);
            MethodInfo prepare = own.GetType("InFalsusChartExt.OwnedCustomSceneFlow", true).GetMethod("PrepareLoad", flags);
            if (instantiate == null || !instantiate.IsStatic || instantiate.GetParameters().Length != 3 ||
                instantiate.GetParameters()[1].ParameterType != chart ||
                instantiate.GetParameters()[2].ParameterType != blueprint ||
                !typeof(IDisposable).IsAssignableFrom(instantiate.ReturnType) ||
                prepare == null || !prepare.IsStatic || !prepare.IsGenericMethodDefinition ||
                prepare.GetGenericArguments().Length != 1 || prepare.GetParameters().Length != 5)
                throw new InvalidOperationException("Unsupported LinkPlay Extension launch contract");
        }

        internal static void Uninstall()
        {
            lock (Sync)
            {
                _compatible = false;
                if (_subscribed) AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
                _subscribed = false;
                try { _harmony?.UnpatchSelf(); }
                catch (Exception error)
                { ChartExtMod.Log.Warning("[LinkPlayCompat] Patch cleanup failed; compatibility disabled: " + error.Message); }
                finally { _harmony = null; _target = null; _adapterAssembly = null; Examined.Clear(); }
            }
        }
    }
}
