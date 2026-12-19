using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;

namespace InFalsusChartExt.Binding;

// Compare the bound request against actual wrapper metadata, without loading
// Unity objects or running the wrappers' static constructors.
internal static class Contracts
{
    internal static bool Game(TypeReference type) =>
        type.Scope is AssemblyNameReference scope && (scope.Name == "Game" || scope.Name == "Il2CppGame" ||
        scope.Name.StartsWith("Game.",StringComparison.Ordinal) || scope.Name.StartsWith("Il2CppGame.",StringComparison.Ordinal));

    internal static bool Same(TypeReference a, TypeReference b)
    {
        if (a is GenericParameter g)
            return b is GenericParameter h && g.Position == h.Position && g.Type == h.Type;
        if (a is GenericInstanceType left)
        {
            if (b is not GenericInstanceType right || !Same(left.ElementType,right.ElementType) ||
                left.GenericArguments.Count != right.GenericArguments.Count) return false;
            for (int i=0;i<left.GenericArguments.Count;++i)
                if (!Same(left.GenericArguments[i],right.GenericArguments[i])) return false;
            return true;
        }
        if (a is TypeSpecification t)
            return b is TypeSpecification u && t.GetType()==u.GetType() &&
                (t is not ArrayType array || ((ArrayType)u).Rank==array.Rank) && Same(t.ElementType,u.ElementType);
        return a.FullName == b.FullName && (!Game(a) || a.Scope.Name == (b.Scope is ModuleDefinition mod ? mod.Assembly.Name.Name : b.Scope.Name));
    }

    internal static bool Shape(MemberReference request, IMemberDefinition candidate)
    {
        if (request is FieldReference f && candidate is FieldDefinition field)
            return Same(f.FieldType,field.FieldType);
        if (request is not MethodReference m || candidate is not MethodDefinition method ||
            m.HasThis != method.HasThis || m.GenericParameters.Count != method.GenericParameters.Count ||
            !Same(m.ReturnType,method.ReturnType) || m.Parameters.Count != method.Parameters.Count)
            return false;
        for (int i=0;i<m.Parameters.Count;++i)
            if (!Same(m.Parameters[i].ParameterType, method.Parameters[i].ParameterType)) return false;
        return true;
    }

    internal static IEnumerable<IMemberDefinition> Candidates(TypeDefinition type, MemberReference request)
    {
        if (request is MethodReference) return type.Methods;
        return type.Fields;
    }

    private static bool Overrides(TypeDefinition parent, MethodDefinition method)
    {
        foreach (var candidate in parent.Methods)
            if (candidate.IsVirtual && candidate.Name == method.Name && Shape(method,candidate)) return true;
        return false;
    }

    internal static void Check(ModuleDefinition module)
    {
        foreach (var type in module.GetTypeReferences())
        {
            if (!Game(type)) continue;
            var definition = type.Resolve();
            if (definition == null || type.IsValueType && !definition.IsValueType)
                throw new TypeLoadException(type.FullName);
        }
        foreach (var member in module.GetMemberReferences())
        {
            if (!Game(member.DeclaringType)) continue;
            var type = member.DeclaringType.Resolve();
            int found = 0;
            foreach (var possible in Candidates(type,member))
                if (possible.Name == member.Name && Shape(member,possible)) ++found;
            if (found != 1) throw new MissingMemberException(member.FullName+" matches="+found);
        }
        foreach (var type in module.GetTypes())
        {
            if (type.BaseType == null || !Game(type.BaseType)) continue;
            foreach (var method in type.Methods)
            {
                if (!method.IsVirtual || method.IsNewSlot) continue;
                var parent = type.BaseType.Resolve();
                if (!Overrides(parent,method))
                    throw new MissingMethodException("Invalid input override: "+method.FullName);
            }
        }
    }
}
