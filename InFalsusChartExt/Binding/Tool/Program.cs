using System.Text.Json;
using System.Text.RegularExpressions;
using InFalsusChartExt.Binding;

if (args.Length == 0 || args[0] is not ("expand" or "pack"))
    return Candidate.Run(args);

var names = ProfileSnapshot.Read(File.ReadAllBytes(args[1])).Deserialize<Dictionary<string,string>>();
string destination = args[2];
Directory.CreateDirectory(destination);
if (args[0] == "expand")
{
    // Loader-specific compiler names are only used by the second (LayerCanvas) template.
    if (args.Length == 5 && args[4] == "Melon")
    {
        foreach (var pair in names.Where(p => p.Key.StartsWith("MelonRef", StringComparison.Ordinal)).ToArray())
        {
            string key = "IfceRef" + pair.Key["MelonRef".Length..];
            if (!names.ContainsKey(key)) throw new InvalidDataException("Unknown Melon slot: " + key);
            names[key] = pair.Value;
        }
    }
    var identifiers = new Regex(@"\bIfceRef\d{4}\b");
    var files = new List<string>();
    foreach (var path in File.ReadLines(args[3]))
    {
        string output = Path.Combine(destination,files.Count+".cs");
        File.WriteAllText(output, identifiers.Replace(File.ReadAllText(path),m=>names.TryGetValue(m.Value, out var name) ? name : m.Value));
        files.Add(output);
    }
    File.WriteAllLines(Path.Combine(destination,"sources.txt"),files);
}
else
{
    using var source = File.OpenRead(args[3]);
    var table = new Dictionary<string,string>();
    var manifest = new Dictionary<string,string>();
    var image = Projection.Apply(source,table,true,args[4],names,manifest);
    File.WriteAllBytes(Path.Combine(destination,"runtime.bin"),image);
    File.WriteAllText(Path.Combine(destination,"table.json"),JsonSerializer.Serialize(table));
    File.WriteAllText(Path.Combine(destination,"manifest.json"),JsonSerializer.Serialize(manifest));
}
return 0;
