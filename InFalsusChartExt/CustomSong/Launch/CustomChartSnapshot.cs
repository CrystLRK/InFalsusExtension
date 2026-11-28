using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

namespace InFalsusChartExt
{
    /// <summary>
    /// Private in-process value/index snapshot. Contains no live chart objects.
    /// Its closed schema accepts only the explicitly inventoried managed data types.
    /// </summary>
    internal sealed class CustomChartSnapshot
    {
        private const uint Magic = 0x53353352;
        internal const int MaximumBytes = 256 * 1024 * 1024;
        internal const int MaximumRelations = 500_000;
        private readonly byte[] _bytes;
        internal int ByteCount => _bytes.Length;
        private CustomChartSnapshot(byte[] bytes) { _bytes = bytes; }

        internal static CustomChartSnapshot Freeze(CustomSnapshotRoot root)
        {
            if (root == null) throw new ArgumentNullException(nameof(root));
            var context = new WriterContext();
            context.Reference(root);
            using var stream = new LimitedBuffer(MaximumBytes);
            using var writer = new BinaryWriter(stream);
            writer.Write(Magic); writer.Write(1); writer.Write(0);
            for (int i = 0; i < context.Nodes.Count; i++)
            {
                CustomCompileBudget.Check();
                object value = context.Nodes[i];
                TypePlan plan = Schema.Get(value.GetType());
                writer.Write(plan.Id);
                long lengthOffset = stream.Position;
                writer.Write(0);
                int count = plan.Count(value);
                writer.Write(count);
                long start = stream.Position;
                switch (plan.Kind)
                {
                    case Kind.Bytes:
                        writer.Write((byte[])value); break;
                    case Kind.Dictionary:
                    case Kind.List:
                    case Kind.Set:
                    case Kind.Array:
                        plan.WriteCollection(value, writer, context);
                        break;
                    default:
                        plan.WriteEntity(value, writer, context);
                        break;
                }
                long end = stream.Position;
                stream.Position = lengthOffset;
                writer.Write(checked((int)(end - start)));
                stream.Position = end;
            }
            stream.Position = 8; writer.Write(context.Nodes.Count);
            return new CustomChartSnapshot(stream.ToArray());
        }

        internal CustomSnapshotRoot Instantiate()
        {
            using var stream = new MemoryStream(_bytes, false);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != Magic || reader.ReadInt32() != 1) throw Invalid("snapshot header");
            int count = reader.ReadInt32();
            if (count <= 0 || count > MaximumRelations) throw Invalid("snapshot node count");
            var nodes = new object[count];
            var plans = new TypePlan[count];
            var starts = new int[count];
            var lengths = new int[count];
            for (int i = 0; i < count; i++)
            {
                TypePlan plan = Schema.ById(reader.ReadInt32());
                int length = reader.ReadInt32(), items = reader.ReadInt32();
                if (length < 0 || length > stream.Length - stream.Position || items < 0 ||
                    (plan.Kind == Kind.Bytes ? items != length : items > MaximumRelations))
                    throw Invalid("snapshot record size");
                plans[i] = plan; starts[i] = checked((int)stream.Position); lengths[i] = length;
                nodes[i] = plan.Create(items);
                stream.Position += length;
            }
            if (stream.Position != stream.Length) throw Invalid("snapshot trailing bytes");
            // Value structs must be filled before any field or list copies them.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < count; i++)
                {
                    TypePlan plan = plans[i];
                    if (plan.Type.IsValueType != (pass == 0)) continue;
                    stream.Position = starts[i];
                    object value = nodes[i];
                    int end = checked(starts[i] + lengths[i]);
                    switch (plan.Kind)
                    {
                        case Kind.Bytes:
                            byte[] bytes = (byte[])value;
                            if (reader.Read(bytes, 0, bytes.Length) != bytes.Length) throw Invalid("snapshot bytes");
                            break;
                        case Kind.Dictionary:
                        case Kind.List:
                        case Kind.Set:
                        case Kind.Array:
                            plan.ReadCollection(value, reader, nodes, end);
                            break;
                        default:
                            plan.ReadEntity(value, reader, nodes);
                            break;
                    }
                    if (stream.Position != end) throw Invalid("snapshot record boundary");
                }
            return nodes[0] as CustomSnapshotRoot ?? throw Invalid("snapshot root type");
        }

        private static void WriteValue(BinaryWriter writer, Type type, object value, WriterContext context)
        {
            if (type == typeof(string))
            {
                string text = (string)value;
                writer.Write(text?.Length ?? -1);
                if (text != null) foreach (char item in text) writer.Write((ushort)item);
            }
            else if (type.IsEnum) writer.Write(Convert.ToInt32(value));
            else if (type == typeof(bool)) writer.Write((bool)value);
            else if (type == typeof(int)) writer.Write((int)value);
            else if (type == typeof(uint)) writer.Write((uint)value);
            else if (type == typeof(long)) writer.Write((long)value);
            else if (type == typeof(ulong)) writer.Write((ulong)value);
            else if (type == typeof(float)) writer.Write((float)value);
            else if (type == typeof(double)) writer.Write((double)value);
            else if (type == typeof(byte)) writer.Write((byte)value);
            else if (type == typeof(IntPtr))
            {
                if ((IntPtr)value != IntPtr.Zero) throw Invalid("live native address in startup snapshot");
                writer.Write(0L);
            }
            else writer.Write(context.Reference(value));
        }

        private static object ReadValue(BinaryReader reader, Type type, object[] nodes)
        {
            if (type == typeof(string))
            {
                int count = reader.ReadInt32();
                if (count == -1) return null;
                if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / 2) throw Invalid("snapshot string");
                var chars = new char[count];
                for (int i = 0; i < count; i++) chars[i] = (char)reader.ReadUInt16();
                return new string(chars);
            }
            if (type.IsEnum) return Enum.ToObject(type, reader.ReadInt32());
            if (type == typeof(bool)) return reader.ReadBoolean();
            if (type == typeof(int)) return reader.ReadInt32();
            if (type == typeof(uint)) return reader.ReadUInt32();
            if (type == typeof(long)) return reader.ReadInt64();
            if (type == typeof(ulong)) return reader.ReadUInt64();
            if (type == typeof(float)) return reader.ReadSingle();
            if (type == typeof(double)) return reader.ReadDouble();
            if (type == typeof(byte)) return reader.ReadByte();
            if (type == typeof(IntPtr))
            {
                if (reader.ReadInt64() != 0) throw Invalid("native snapshot address");
                return IntPtr.Zero;
            }
            int id = reader.ReadInt32();
            if (id == -1) return null;
            if ((uint)id >= nodes.Length || !type.IsInstanceOfType(nodes[id])) throw Invalid("snapshot reference");
            return nodes[id];
        }

        private sealed class WriterContext
        {
            private readonly Dictionary<object, int> _ids = new(ReferenceComparer.Instance);
            internal readonly List<object> Nodes = new();
            private int _relations;
            internal int Reference(object value)
            {
                CustomCompileBudget.Check();
                if (++_relations > MaximumRelations) throw Invalid("startup graph relation budget");
                if (value == null) return -1;
                if (_ids.TryGetValue(value, out int old)) return old;
                Schema.Get(value.GetType());
                int id = Nodes.Count;
                if (id >= MaximumRelations) throw Invalid("startup graph node budget");
                _ids.Add(value, id); Nodes.Add(value); return id;
            }
        }
        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            internal static readonly ReferenceComparer Instance = new();
            public new bool Equals(object a, object b) => ReferenceEquals(a, b);
            public int GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
        }
        private sealed class LimitedBuffer : MemoryStream
        {
            private readonly int _limit;
            internal LimitedBuffer(int limit) { _limit = limit; }
            public override void Write(byte[] buffer, int offset, int count)
            { Guard(count); base.Write(buffer, offset, count); }
            public override void Write(ReadOnlySpan<byte> bytes)
            { Guard(bytes.Length); base.Write(bytes); }
            public override void WriteByte(byte value)
            { Guard(1); base.WriteByte(value); }
            private void Guard(int count)
            { if (count < 0 || Position > _limit - count) throw Invalid("startup static snapshot byte budget"); }
        }
        private enum Kind { Entity, Bytes, List, Set, Dictionary, Array }
        private sealed class TypePlan
        {
            internal int Id;
            internal Type Type;
            internal Kind Kind;
            internal Type Key, Element;
            internal Action<object, BinaryWriter, WriterContext> WriteEntity;
            internal Action<object, BinaryReader, object[]> ReadEntity;
            internal Action<object, BinaryWriter, WriterContext> WriteCollection;
            internal Action<object, BinaryReader, object[], int> ReadCollection;
            internal Func<object, int> Count = _ => 0;
            internal Func<int, object> Create;
            internal Action<object, object> Add;
        }
        private static class Schema
        {
            private static readonly Dictionary<Type, TypePlan> Types = new();
            private static readonly List<TypePlan> Plans = new();
            static Schema() { Register(typeof(CustomSnapshotRoot)); }
            internal static TypePlan Get(Type type) => Types.TryGetValue(type, out var plan) ? plan : throw Invalid("snapshot type not inventoried: " + type.FullName);
            internal static TypePlan ById(int id) => (uint)id < Plans.Count ? Plans[id] : throw Invalid("snapshot type id");
            private static bool Atomic(Type type) => type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(IntPtr);
            private static void Register(Type type)
            {
                if (Atomic(type) || Types.ContainsKey(type)) return;
                var plan = new TypePlan { Id = Plans.Count, Type = type };
                Types.Add(type, plan); Plans.Add(plan);
                if (type == typeof(byte[]))
                {
                    plan.Kind = Kind.Bytes; plan.Count = o => ((byte[])o).Length; plan.Create = count => new byte[count]; return;
                }
                if (type.IsArray)
                {
                    if (type.GetArrayRank() != 1) throw Invalid("snapshot multidimensional array");
                    plan.Kind = Kind.Array; plan.Element = type.GetElementType();
                    Register(plan.Element);
                    plan.Count = value => ((Array)value).Length;
                    plan.Create = count => Array.CreateInstance(plan.Element, count);
                    BindCollection(plan);
                    return;
                }
                if (type.IsGenericType)
                {
                    Type generic = type.GetGenericTypeDefinition();
                    var args = type.GetGenericArguments();
                    if (generic == typeof(List<>)) plan.Kind = Kind.List;
                    else if (generic == typeof(HashSet<>)) plan.Kind = Kind.Set;
                    else if (generic == typeof(Dictionary<,>)) plan.Kind = Kind.Dictionary;
                    else throw Invalid("snapshot collection: " + type);
                    plan.Key = plan.Kind == Kind.Dictionary ? args[0] : null;
                    plan.Element = args[args.Length - 1];
                    if (plan.Key != null && !Atomic(plan.Key)) throw Invalid("non-value snapshot key");
                    foreach (var argument in args) Register(argument);
                    var countProperty = type.GetProperty("Count");
                    var countMethod = new DynamicMethod("R35Count", typeof(int), new[] { typeof(object) }, typeof(CustomChartSnapshot), true);
                    var il = countMethod.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Castclass, type); il.Emit(OpCodes.Callvirt, countProperty.GetMethod); il.Emit(OpCodes.Ret);
                    plan.Count = (Func<object, int>)countMethod.CreateDelegate(typeof(Func<object, int>));
                    var constructor = type.GetConstructor(new[] { typeof(int) }) ?? throw Invalid("snapshot collection capacity constructor");
                    var createMethod = new DynamicMethod("R35CollectionCreate", typeof(object), new[] { typeof(int) }, typeof(CustomChartSnapshot), true);
                    il = createMethod.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Newobj, constructor); il.Emit(OpCodes.Ret);
                    plan.Create = (Func<int, object>)createMethod.CreateDelegate(typeof(Func<int, object>));
                    if (plan.Kind == Kind.Set)
                    {
                        var addMethod = new DynamicMethod("R35SetAdd", typeof(void), new[] { typeof(object), typeof(object) }, typeof(CustomChartSnapshot), true);
                        il = addMethod.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Castclass, type); il.Emit(OpCodes.Ldarg_1); il.Emit(plan.Element.IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, plan.Element);
                        il.Emit(OpCodes.Callvirt, type.GetMethod("Add", new[] { plan.Element })); il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ret);
                        plan.Add = (Action<object, object>)addMethod.CreateDelegate(typeof(Action<object, object>));
                    }
                    BindCollection(plan);
                    return;
                }
                if (!CustomSnapshotSchema.Fields.TryGetValue(type, out string[] expected)) throw Invalid("snapshot entity: " + type);
                var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
                if (!fields.Select(f => f.Name).SequenceEqual(expected)) throw Invalid("snapshot schema drift: " + type);
                plan.Kind = Kind.Entity;
                plan.Create = _ => RuntimeHelpers.GetUninitializedObject(type);
                CompileEntity(plan, fields);
                foreach (var field in fields) Register(field.FieldType);
            }
            private static void BindCollection(TypePlan plan)
            {
                string suffix = plan.Kind.ToString();
                Type[] args = plan.Kind == Kind.Dictionary ? new[] { plan.Key, plan.Element } : new[] { plan.Element };
                const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
                plan.WriteCollection = (Action<object, BinaryWriter, WriterContext>)typeof(CustomChartSnapshot)
                    .GetMethod("Write" + suffix, flags).MakeGenericMethod(args)
                    .CreateDelegate(typeof(Action<object, BinaryWriter, WriterContext>));
                plan.ReadCollection = (Action<object, BinaryReader, object[], int>)typeof(CustomChartSnapshot)
                    .GetMethod("Read" + suffix, flags).MakeGenericMethod(args)
                    .CreateDelegate(typeof(Action<object, BinaryReader, object[], int>));
            }
            private static void CompileEntity(TypePlan plan, FieldInfo[] fields)
            {
                Type owner = plan.Type;
                var write = new DynamicMethod("R35WriteEntity", typeof(void), new[] { typeof(object), typeof(BinaryWriter), typeof(WriterContext) }, typeof(CustomChartSnapshot), true);
                var read = new DynamicMethod("R35ReadEntity", typeof(void), new[] { typeof(object), typeof(BinaryReader), typeof(object[]) }, typeof(CustomChartSnapshot), true);
                ILGenerator output = write.GetILGenerator(), input = read.GetILGenerator();
                var source = output.DeclareLocal(owner.IsValueType ? owner.MakeByRefType() : owner);
                var target = input.DeclareLocal(owner.IsValueType ? owner.MakeByRefType() : owner);
                output.Emit(OpCodes.Ldarg_0); output.Emit(owner.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, owner); output.Emit(OpCodes.Stloc, source);
                input.Emit(OpCodes.Ldarg_0); input.Emit(owner.IsValueType ? OpCodes.Unbox : OpCodes.Castclass, owner); input.Emit(OpCodes.Stloc, target);
                const BindingFlags helperFlags = BindingFlags.Static | BindingFlags.NonPublic;
                foreach (FieldInfo field in fields)
                {
                    Type type = field.FieldType;
                    output.Emit(OpCodes.Ldarg_1); output.Emit(OpCodes.Ldloc, source); output.Emit(OpCodes.Ldfld, field);
                    input.Emit(OpCodes.Ldloc, target); input.Emit(OpCodes.Ldarg_1);
                    if (Atomic(type))
                    {
                        Type wire = type.IsEnum ? Enum.GetUnderlyingType(type) : type;
                        bool special = wire == typeof(string) || wire == typeof(IntPtr);
                        MethodInfo writer = special
                            ? typeof(CustomChartSnapshot).GetMethod(wire == typeof(string) ? nameof(WriteString) : nameof(WriteZeroPointer), helperFlags)
                            : typeof(BinaryWriter).GetMethod("Write", new[] { wire });
                        MethodInfo reader = special
                            ? typeof(CustomChartSnapshot).GetMethod(wire == typeof(string) ? nameof(ReadString) : nameof(ReadZeroPointer), helperFlags)
                            : typeof(BinaryReader).GetMethod("Read" + (wire == typeof(float) ? "Single" : wire == typeof(bool) ? "Boolean" : wire.Name), Type.EmptyTypes);
                        if (writer == null || reader == null) throw Invalid("snapshot field codec: " + field);
                        output.Emit(special ? OpCodes.Call : OpCodes.Callvirt, writer);
                        input.Emit(special ? OpCodes.Call : OpCodes.Callvirt, reader);
                    }
                    else
                    {
                        if (type.IsValueType) output.Emit(OpCodes.Box, type);
                        output.Emit(OpCodes.Ldarg_2);
                        output.Emit(OpCodes.Call, typeof(CustomChartSnapshot).GetMethod(nameof(WriteReference), helperFlags));
                        input.Emit(OpCodes.Ldarg_2);
                        input.Emit(OpCodes.Call, typeof(CustomChartSnapshot).GetMethod(nameof(ReadReference), helperFlags));
                        input.Emit(type.IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, type);
                    }
                    input.Emit(OpCodes.Stfld, field);
                }
                output.Emit(OpCodes.Ret); input.Emit(OpCodes.Ret);
                plan.WriteEntity = (Action<object, BinaryWriter, WriterContext>)write.CreateDelegate(typeof(Action<object, BinaryWriter, WriterContext>));
                plan.ReadEntity = (Action<object, BinaryReader, object[]>)read.CreateDelegate(typeof(Action<object, BinaryReader, object[]>));
            }
        }
        private static class ElementCodec<T>
        {
            internal static readonly Func<BinaryReader, object[], T> Read = BuildReader();
            internal static readonly Action<BinaryWriter, T, WriterContext> Write = BuildWriter();
            private static Func<BinaryReader, object[], T> BuildReader()
            {
                Type type = typeof(T), wire = type.IsEnum ? Enum.GetUnderlyingType(type) : type;
                var method = new DynamicMethod("R35ReadElement", type, new[] { typeof(BinaryReader), typeof(object[]) }, typeof(CustomChartSnapshot), true);
                var il = method.GetILGenerator(); il.Emit(OpCodes.Ldarg_0);
                MethodInfo read;
                if (wire == typeof(string) || wire == typeof(IntPtr))
                    read = typeof(CustomChartSnapshot).GetMethod(wire == typeof(string) ? nameof(ReadString) : nameof(ReadZeroPointer), BindingFlags.Static | BindingFlags.NonPublic);
                else if (wire.IsPrimitive)
                    read = typeof(BinaryReader).GetMethod("Read" + (wire == typeof(float) ? "Single" : wire == typeof(bool) ? "Boolean" : wire.Name), Type.EmptyTypes);
                else
                {
                    il.Emit(OpCodes.Ldarg_1);
                    il.Emit(OpCodes.Call, typeof(CustomChartSnapshot).GetMethod(nameof(ReadReference), BindingFlags.Static | BindingFlags.NonPublic));
                    il.Emit(type.IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, type); il.Emit(OpCodes.Ret);
                    return (Func<BinaryReader, object[], T>)method.CreateDelegate(typeof(Func<BinaryReader, object[], T>));
                }
                il.Emit(wire.IsPrimitive ? OpCodes.Callvirt : OpCodes.Call, read); il.Emit(OpCodes.Ret);
                return (Func<BinaryReader, object[], T>)method.CreateDelegate(typeof(Func<BinaryReader, object[], T>));
            }
            private static Action<BinaryWriter, T, WriterContext> BuildWriter()
            {
                Type type = typeof(T), wire = type.IsEnum ? Enum.GetUnderlyingType(type) : type;
                var method = new DynamicMethod("R35WriteElement", typeof(void), new[] { typeof(BinaryWriter), type, typeof(WriterContext) }, typeof(CustomChartSnapshot), true);
                var il = method.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1);
                if (wire == typeof(string) || wire == typeof(IntPtr))
                    il.Emit(OpCodes.Call, typeof(CustomChartSnapshot).GetMethod(wire == typeof(string) ? nameof(WriteString) : nameof(WriteZeroPointer), BindingFlags.Static | BindingFlags.NonPublic));
                else if (wire.IsPrimitive) il.Emit(OpCodes.Callvirt, typeof(BinaryWriter).GetMethod("Write", new[] { wire }));
                else
                {
                    if (type.IsValueType) il.Emit(OpCodes.Box, type);
                    il.Emit(OpCodes.Ldarg_2);
                    il.Emit(OpCodes.Call, typeof(CustomChartSnapshot).GetMethod(nameof(WriteReference), BindingFlags.Static | BindingFlags.NonPublic));
                }
                il.Emit(OpCodes.Ret);
                return (Action<BinaryWriter, T, WriterContext>)method.CreateDelegate(typeof(Action<BinaryWriter, T, WriterContext>));
            }
        }
        private static void WriteArray<T>(object value, BinaryWriter writer, WriterContext context)
        { foreach (T item in (T[])value) ElementCodec<T>.Write(writer, item, context); }
        private static void ReadArray<T>(object value, BinaryReader reader, object[] nodes, int end)
        { var array = (T[])value; for (int i = 0; i < array.Length; i++) array[i] = ElementCodec<T>.Read(reader, nodes); }
        private static void WriteList<T>(object value, BinaryWriter writer, WriterContext context)
        { foreach (T item in (List<T>)value) ElementCodec<T>.Write(writer, item, context); }
        private static void ReadList<T>(object value, BinaryReader reader, object[] nodes, int end)
        { var list = (List<T>)value; while (reader.BaseStream.Position < end) list.Add(ElementCodec<T>.Read(reader, nodes)); }
        private static void WriteSet<T>(object value, BinaryWriter writer, WriterContext context)
        { foreach (T item in (HashSet<T>)value) ElementCodec<T>.Write(writer, item, context); }
        private static void ReadSet<T>(object value, BinaryReader reader, object[] nodes, int end)
        { var set = (HashSet<T>)value; while (reader.BaseStream.Position < end) set.Add(ElementCodec<T>.Read(reader, nodes)); }
        private static void WriteDictionary<K, V>(object value, BinaryWriter writer, WriterContext context)
        { foreach (var item in (Dictionary<K, V>)value) { ElementCodec<K>.Write(writer, item.Key, context); ElementCodec<V>.Write(writer, item.Value, context); } }
        private static void ReadDictionary<K, V>(object value, BinaryReader reader, object[] nodes, int end)
        { var map = (Dictionary<K, V>)value; while (reader.BaseStream.Position < end) map.Add(ElementCodec<K>.Read(reader, nodes), ElementCodec<V>.Read(reader, nodes)); }
        private static void WriteReference(BinaryWriter writer, object value, WriterContext context)
            => writer.Write(context.Reference(value));
        private static object ReadReference(BinaryReader reader, object[] nodes)
        {
            int id = reader.ReadInt32();
            if (id == -1) return null;
            if ((uint)id >= nodes.Length) throw Invalid("snapshot reference index");
            return nodes[id];
        }
        private static void WriteString(BinaryWriter writer, string text)
        {
            writer.Write(text?.Length ?? -1);
            if (text != null) foreach (char item in text) writer.Write((ushort)item);
        }
        private static string ReadString(BinaryReader reader)
        {
            int count = reader.ReadInt32();
            if (count == -1) return null;
            if (count < 0 || count > (reader.BaseStream.Length - reader.BaseStream.Position) / 2) throw Invalid("snapshot string");
            return string.Create(count, reader, static (chars, source) =>
            { for (int i = 0; i < chars.Length; i++) chars[i] = (char)source.ReadUInt16(); });
        }
        private static void WriteZeroPointer(BinaryWriter writer, IntPtr value)
        {
            if (value != IntPtr.Zero) throw Invalid("live native address in startup snapshot");
            writer.Write(0L);
        }
        private static IntPtr ReadZeroPointer(BinaryReader reader)
        {
            if (reader.ReadInt64() != 0) throw Invalid("native snapshot address");
            return IntPtr.Zero;
        }
        private static InvalidDataException Invalid(string message) => new("R35: " + message);
    }
}
