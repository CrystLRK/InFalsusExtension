using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text;
using Mono.Cecil;
using InFalsusChartExt.Binding;

internal static class Candidate
{
    private static volatile bool cancelled;
    private static void CheckCancel()
    {
        if (cancelled) throw new OperationCanceledException();
    }

    internal static int Run(string[] args)
    {
        if (args.Length != 7 || args[0] != "generate" || args[1] is not ("Melon" or "BepInEx"))
        {
            Console.Error.WriteLine("dotnet ProfileTool.dll generate Melon|BepInEx GAME WRAPPERS MOD_DLL REFERENCE_JSON NEW_OUTPUT");
            return 2;
        }
        Console.CancelKeyPress += (_,e) => { e.Cancel = true; cancelled = true; };
        string staging = null;
        try
        {
            string game = Path.GetFullPath(args[2]), wrappers = Path.GetFullPath(args[3]);
            string destination = Path.GetFullPath(args[6]);
            string parent = Path.GetDirectoryName(destination);
            if (!Directory.Exists(parent) || Directory.Exists(destination) || File.Exists(destination))
                throw new IOException("Choose a new directory under an existing parent");
            foreach (var input in new[] { game, wrappers, Path.GetDirectoryName(Path.GetFullPath(args[5])) })
            {
                string relative = Path.GetRelativePath(input, destination);
                if (!Path.IsPathRooted(relative) && !relative.StartsWith(".."+Path.DirectorySeparatorChar,StringComparison.Ordinal))
                    throw new IOException("Output must be separate from the game, wrappers and reference profiles");
            }
            for (var dir = new DirectoryInfo(parent); dir != null; dir=dir.Parent)
                if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Output parent cannot be a link");
            using (var pe = new System.Reflection.PortableExecutable.PEReader(
                File.OpenRead(Path.Combine(game,"GameAssembly.dll"))))
                if (pe.PEHeaders.PEHeader == null || pe.PEHeaders.SectionHeaders.Length == 0)
                    throw new InvalidDataException("Invalid game image");
            using (var metadataFile = new BinaryReader(File.OpenRead(Path.Combine(game,"infalsus_Data",
                "il2cpp_data","Metadata","global-metadata.dat"))))
                if (metadataFile.BaseStream.Length < 256 || metadataFile.ReadUInt32()!=0xFAB11BAF)
                    throw new InvalidDataException("Invalid metadata file");
            string code = ProfileSnapshot.Hash(Path.Combine(game,"GameAssembly.dll"));
            string metadata = ProfileSnapshot.Hash(Path.Combine(game,"infalsus_Data","il2cpp_data","Metadata","global-metadata.dat"));
            var reference = ProfileSnapshot.Read(File.ReadAllBytes(args[5]));
            if (reference.GetProperty("bindingStatus").GetString()!="verified" ||
                reference.GetProperty("schemaVersion").GetInt32()!=2)
                throw new InvalidDataException("Expected a reviewed reference");
            var table = reference.GetProperty("bindings").GetProperty(args[1]).Deserialize<Dictionary<string,string>>();
            var report = new StringBuilder();
            report.AppendLine("# Profile 兼容性差异").AppendLine()
                .AppendLine($"参考 {reference.GetProperty("id")}，加载器 {args[1]}，模组 SHA256 {ProfileSnapshot.Hash(args[4])}")
                .AppendLine($"游戏 {code}，元数据 {metadata}")
                .AppendLine("以下均为待审候选。签名相同仍需核对用途。所有原生地址、布局、资源、反射和回调均未授权。")
                .AppendLine();
            var rows = new List<object>();
            using var host = ModuleDefinition.ReadModule(args[4]);
            byte[] template = ((EmbeddedResource)host.Resources.Single(r=>r.Name==ProfileSnapshot.Template(reference))).GetResourceData();
            var neutralBytes = new MemoryStream(template);
            using var neutral = ModuleDefinition.ReadModule(neutralBytes);
            var bound = Projection.Apply(new MemoryStream(template),table,false,wrappers,inspectOnly:true);
            using var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(wrappers);
            using var module = ModuleDefinition.ReadModule(new MemoryStream(bound),new ReaderParameters { AssemblyResolver=resolver });
            var assemblies = module.AssemblyReferences.Where(a=>a.Name.StartsWith("Il2CppGame") ||
                a.Name=="Game" || a.Name.StartsWith("Game.")).ToArray();
            if (assemblies.Length==0 || assemblies.Any(a=>!File.Exists(Path.Combine(wrappers,a.Name+".dll"))))
                throw new FileNotFoundException("Incomplete wrapper set for this loader");
            foreach (var a in assemblies)
                report.AppendLine(a.Name+" "+ProfileSnapshot.Hash(Path.Combine(wrappers,a.Name+".dll")));
            var slots = new Dictionary<string,MemberReference>();
            var recorded = new HashSet<string>();
            void Record(string key,string state,string source,IEnumerable<string> names)
            {
                var list = names.Distinct().OrderBy(n=>n,StringComparer.Ordinal).ToArray();
                rows.Add(new { key, state, source, candidates=list, enabled=false });
                recorded.Add(key);
                report.AppendLine($"- {key}　{state}　{source}　{string.Join(", ",list)}");
            }
            var bodies = module.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody);
            foreach (var method in bodies)
            {
                CheckCancel();
                var origin = (MethodDefinition)neutral.LookupToken(method.MetadataToken);
                var current = method.Body.Instructions;
                for (int i=0;i<current.Count;++i)
                {
                    if (origin.Body.Instructions[i].Operand is not MemberReference before ||
                        current[i].Operand is not MemberReference after || !before.Name.StartsWith("IfceMember")) continue;
                    slots.TryAdd(before.Name,after is MethodSpecification spec ? spec.ElementMethod : after);
                }
            }
            foreach (var (key,request) in slots)
            {
                CheckCancel();
                var owner = request.DeclaringType.Resolve();
                if (owner == null) { Record(key,"类型缺失",request.FullName,Array.Empty<string>()); continue; }
                var all = Contracts.Candidates(owner,request)
                    .Where(c=>c is not MethodDefinition method || !method.IsConstructor).ToArray();
                var matches = all.Where(m=>Contracts.Shape(request,m)).Select(m=>m.Name).ToArray();
                var state = Classify(request.Name,all.Any(m=>m.Name==request.Name),matches);
                Record(key,state,request.FullName,state=="同名同签名" ? new[]{request.Name} : matches);
                if (state=="改名候选") table[key]=matches.Single();
            }
            foreach (var type in neutral.GetTypeReferences().Where(Contracts.Game))
            {
                var slot = type.Name.Split((char)96)[0];
                if (!table.ContainsKey(slot)) continue;
                var active = (TypeReference)module.LookupToken(type.MetadataToken);
                if (active.Name.Split((char)96)[0] != table[slot])
                    throw new InvalidDataException("Template type ordering changed");
                Record(slot,active.Resolve()==null ? "类型缺失" : "同名类型，布局待核",active.FullName,Array.Empty<string>());
            }
            foreach (var (key,value) in table.Where(p=>!recorded.Contains(p.Key)))
                Record(key,"命名空间、反射或回调待核",value,Array.Empty<string>());
            var appearance = reference.GetProperty("Appearance");
            foreach (var row in appearance.GetProperty("owners").EnumerateObject())
            {
                var owner = (args[1]=="Melon" ? "Il2Cpp" : "") + row.Value.GetString();
                var name = appearance.GetProperty(row.Name).GetString();
                var type = module.GetTypeReferences().FirstOrDefault(t=>t.FullName==owner)?.Resolve();
                bool missing = string.IsNullOrEmpty(name) || type == null;
                if (!missing && row.Name == "difficultyBind")
                {
                    var expected = appearance.GetProperty("difficultyParameters").Deserialize<string[]>();
                    var methods = type.Methods.Where(m=>m.IsPublic && !m.IsStatic && m.ReturnType.FullName=="System.Void" &&
                        m.Parameters.Select(p=>p.ParameterType.FullName.Replace("Il2Cppifapp","ifapp").Replace("Il2Cpp_","_"))
                            .SequenceEqual(expected)).Select(m=>m.Name).ToArray();
                    var state = Classify(name,type.Methods.Any(m=>m.Name==name),methods);
                    if (methods.Length == 0 && expected.Length >= 3)
                    {
                        methods = type.Methods.Where(m=>m.IsPublic && !m.IsStatic &&
                            m.ReturnType.FullName=="System.Void" && Math.Abs(m.Parameters.Count-expected.Length)==1 &&
                            m.Parameters.Select(p=>p.ParameterType.FullName.Replace("Il2Cppifapp","ifapp").Replace("Il2Cpp_","_"))
                                .TakeLast(3).SequenceEqual(expected.TakeLast(3))).Select(m=>m.FullName).ToArray();
                        if (methods.Length>0) state = methods.Length>1 ? "多解" : "签名变化候选";
                    }
                    Record(row.Name,state,owner+"."+name,methods);
                }
                else
                {
                    bool present = !missing && type.Properties.Any(p=>p.Name==name && p.GetMethod!=null &&
                        (row.Name!="colors" || p.SetMethod!=null));
                    Record(row.Name,present ? "装饰属性待核" : "装饰属性缺失",owner+"."+name,Array.Empty<string>());
                }
            }
            foreach (var target in reference.GetProperty("PatchTargets").EnumerateObject())
                Record(target.Name,"原生入口待核",target.Value.GetProperty("managedType")+"."+target.Value.GetProperty("method"),Array.Empty<string>());
            string id = "candidate-"+code[..12]+"-"+metadata[..12];
            var candidate=JsonNode.Parse(reference.GetRawText()).AsObject();
            candidate["id"]=id;
            candidate["kind"]="newUnvalidated";
            candidate["gameAssemblySha256"]=code;
            candidate["metadataSha256"]=metadata;
            candidate["bindingStatus"]="candidate";
            candidate["verifiedFeatures"]=new JsonArray();
            candidate["capabilities"]=new JsonArray();
            candidate["bindings"]=new JsonObject { [args[1]]=JsonSerializer.SerializeToNode(table) };
            candidate["review"]=JsonSerializer.SerializeToNode(rows);
            foreach (var block in new[]{"Replay","Availability","storyReplayRoutes","SpecialScreen","TrackAssets","Appearance","ChartMethods"})
                candidate.Remove(block);
            candidate["PatchTargets"]=new JsonObject();
            var delta=new {schemaVersion=2,enabled=false,profiles=new[]{new{id,file="profiles/"+id+".json",gameAssemblySha256=code,metadataSha256=metadata}}};
            CheckCancel();
            staging=Path.Combine(parent,".ifce-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            var format=new JsonSerializerOptions { WriteIndented=true };
            File.WriteAllText(Path.Combine(staging,id+".json"),candidate.ToJsonString(format));
            File.WriteAllText(Path.Combine(staging,"index-delta.json"),JsonSerializer.Serialize(delta,format));
            File.WriteAllText(Path.Combine(staging,"diff.md"),report.ToString());
            CheckCancel();
            Directory.Move(staging,destination);
            staging=null;
            Console.WriteLine($"Generated {id}, {slots.Count} direct slots, review required.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
        finally
        {
            if (staging != null && Directory.Exists(staging))
            {
                foreach (var file in Directory.GetFiles(staging))
                    if (Path.GetFileName(file) is "diff.md" or "index-delta.json" ||
                        Path.GetFileName(file).StartsWith("candidate-",StringComparison.Ordinal))
                        File.Delete(file);
                Directory.Delete(staging);
            }
        }
    }

    internal static string Classify(string original,bool exists,string[] matches)
    {
        int same=matches.Count(name=>name==original);
        if (same==1) return "同名同签名";
        if (matches.Length>1) return "多解";
        if (exists) return "签名变化";
        return matches.Length==1 ? "改名候选" : "缺失";
    }
}
