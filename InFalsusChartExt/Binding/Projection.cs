using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace InFalsusChartExt.Binding;

// Build maps compiler references to tokens. Startup performs only the inverse
// transformation on our embedded module. No target assembly is ever written.
internal static class Projection
{
    private static readonly Regex Short = new(@"^((get|set|add|remove)_)?_[A-Za-z]{1,3}$");
    private static readonly Regex Lookup = new(@"IfceLookup[0-9]{4}");
    private static readonly Regex Identifier = new(@"^[A-Za-z_][A-Za-z_0-9]*$");
    private static bool Game(TypeReference type) =>
        type.Scope is AssemblyNameReference scope && Regex.IsMatch(scope.Name, @"^(Il2Cpp)?Game(\.|$)");

    internal static byte[] Apply(Stream source, Dictionary<string,string> table, bool pack, string wrappers,
        Dictionary<string,string> literals = null, Dictionary<string,string> manifest = null, bool inspectOnly = false)
    {
        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(wrappers);
        using var module = ModuleDefinition.ReadModule(source, new ReaderParameters { AssemblyResolver = resolver });
        if (module.Assembly.Name.Name != "InFalsusChartExt.Runtime")
            throw new InvalidDataException("Unexpected template identity");
        var used = new HashSet<string>(StringComparer.Ordinal);
        string Map(string name, string key, string identity)
        {
            if (pack)
            {
                if (table.TryGetValue(key, out var previous) && previous != name)
                    throw new InvalidDataException("Conflicting template slot " + key);
                table[key] = name;
                if (manifest != null) manifest[key] = identity;
                return key;
            }
            if (!table.TryGetValue(key, out var value) || value == null || value.Contains("IfceLookup",StringComparison.Ordinal) ||
                value.Length > 240 || !Identifier.IsMatch(value))
                throw new InvalidDataException("Missing or invalid binding " + key);
            used.Add(key);
            return value;
        }
        string Slot(string name, string category, string identity)
        {
            if (!pack) return name.StartsWith(category,StringComparison.Ordinal)
                ? Map(name,name,identity) : name;
            string code = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..16];
            return Map(name,category+code,identity);
        }
        string Text(string text)
        {
            if (text == null || !text.Contains("IfceLookup",StringComparison.Ordinal)) return text;
            foreach (Match match in Lookup.Matches(text))
                text = text.Replace(match.Value, Map(pack ? literals[match.Value] : null,
                    match.Value, "lookup " + match.Value), StringComparison.Ordinal);
            return text;
        }
        void Attributes(ICustomAttributeProvider owner)
        {
            if (!owner.HasCustomAttributes) return;
            foreach (var attribute in owner.CustomAttributes)
            {
                if (!attribute.AttributeType.FullName.StartsWith("HarmonyLib.",StringComparison.Ordinal)) continue;
                var args = attribute.ConstructorArguments;
                for (int i=0; i<args.Count; ++i)
                    if (args[i].Value is string value) args[i] = new CustomAttributeArgument(args[i].Type,Text(value));
            }
        }
        var members = new HashSet<MemberReference>();
        foreach (var type in module.GetTypes())
        {
            Attributes(type);
            foreach (var method in type.Methods)
            {
                Attributes(method);
                if (pack && Short.IsMatch(method.Name))
                {
                    string raw = method.Name;
                    string lookup = literals.Single(x => x.Value == raw && x.Key.StartsWith("IfceLookup",StringComparison.Ordinal)).Key;
                    method.Name = Map(raw,lookup,"lookup "+lookup);
                }
                else if (!pack && Lookup.IsMatch(method.Name)) method.Name = Text(method.Name);
                if (!pack)
                    foreach (var parameter in method.Parameters)
                        if (parameter.HasConstant && parameter.Constant is string value)
                            parameter.Constant = Text(value);
                if (!method.HasBody) continue;
                foreach (var ins in method.Body.Instructions)
                {
                    if (ins.OpCode == OpCodes.Ldstr) ins.Operand = Text((string)ins.Operand);
                    if (ins.Operand is MemberReference item && item is not TypeReference)
                        members.Add(item is MethodSpecification spec ? spec.ElementMethod : item);
                }
            }
        }
        foreach (var member in members)
        {
            if (member.DeclaringType == null || !Game(member.DeclaringType)) continue;
            if (pack && !Short.IsMatch(member.Name)) continue;
            string identity = pack ? member.DeclaringType.Scope.Name + " " + member.FullName +
                (member is MethodReference method ? " arity="+method.GenericParameters.Count+" instance="+method.HasThis : " field") : "";
            member.Name = Slot(member.Name,"IfceMember",identity);
        }
        // Compute nested identities before changing any outer type.
        var types = module.GetTypeReferences().Where(Game)
            .Select(t => (type:t, id:t.Scope.Name+" "+t.FullName)).ToArray();
        foreach (var (type,id) in types)
        {
            var parts = type.Name.Split((char)96);
            if (!pack || Short.IsMatch(parts[0]) || parts[0]=="__c")
            {
                parts[0] = Slot(parts[0],"IfceType",id);
                type.Name = string.Join((char)96,parts);
            }
            if (!pack || Regex.IsMatch(type.Namespace, @"^(Il2Cpp)?_[A-Za-z]{1,3}$"))
                type.Namespace = Slot(type.Namespace,"IfceNamespace",type.Scope.Name+" "+type.Namespace);
        }
        if (!pack && used.Count != table.Count)
            throw new InvalidDataException("Unexpected binding " + table.Keys.First(k => !used.Contains(k)));
        using var output = new MemoryStream();
        module.Write(output, new WriterParameters { DeterministicMvid = true });
        var bytes = output.ToArray();
        if (!pack && !inspectOnly)
        {
            using var bound = ModuleDefinition.ReadModule(new MemoryStream(bytes),
                new ReaderParameters { AssemblyResolver = resolver });
            Contracts.Check(bound);
        }
        return bytes;
    }
}
