using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace InFalsusChartExt.Binding;

internal sealed class ProfileSnapshot
{
    internal string Game { get; private init; }
    internal string Metadata { get; private init; }
    internal string Id { get; private init; }
    internal byte[] Body { get; private init; }
    internal JsonElement Config { get; private init; }

    internal static string Hash(string path)
    {
        using var input = File.OpenRead(path);
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(input));
    }

    internal static JsonElement Read(byte[] bytes)
    {
        using var document = JsonDocument.Parse(bytes);
        CheckKeys(document.RootElement);
        return document.RootElement.Clone();
    }

    private static void CheckKeys(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in node.EnumerateObject())
            {
                if (!names.Add(field.Name)) throw new InvalidDataException("Duplicate key " + field.Name);
                CheckKeys(field.Value);
            }
        }
        else if (node.ValueKind == JsonValueKind.Array)
            foreach (var item in node.EnumerateArray()) CheckKeys(item);
    }

    internal static string Template(JsonElement config)
    {
        if (!config.TryGetProperty("template", out var value)) return "IFCE.Runtime";
        return value.GetString() switch
        {
            "layerCanvas" => "IFCE.LayerCanvas",
            _ => throw new InvalidDataException("Unknown template")
        };
    }

    internal static ProfileSnapshot Select(string root)
    {
        string game = Hash(Path.Combine(root, "GameAssembly.dll"));
        string metadata = Hash(Path.Combine(root, "infalsus_Data", "il2cpp_data", "Metadata", "global-metadata.dat"));
        string directory = Path.Combine(root, "InFalsusChartExt");
        var index = Read(File.ReadAllBytes(Path.Combine(directory, "native-profiles.json")));
        bool Matches(JsonElement row) =>
            StringComparer.OrdinalIgnoreCase.Equals(row.GetProperty("gameAssemblySha256").GetString(), game) &&
            StringComparer.OrdinalIgnoreCase.Equals(row.GetProperty("metadataSha256").GetString(), metadata);
        if (index.GetProperty("schemaVersion").GetInt32() != 2)
            throw new InvalidDataException("Unknown profile index format");
        var entries = index.GetProperty("profiles").EnumerateArray().Where(Matches).ToArray();
        if (entries.Length != 1) throw new InvalidDataException("Expected one matching game/metadata profile");
        var entry = entries[0];
        string file = entry.GetProperty("file").GetString();
        if (string.IsNullOrEmpty(file) || Path.IsPathRooted(file) || file.Contains("..") || file.Contains(':'))
            throw new InvalidDataException("Unsafe profile path");
        string path = Path.GetFullPath(Path.Combine(directory, file));
        if (!path.StartsWith(Path.GetFullPath(directory)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Profile outside shared folder");
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint)!=0)
            throw new InvalidDataException("Linked profile file");
        for (var folder = new FileInfo(path).Directory; folder != null &&
             !string.Equals(folder.FullName,Path.GetFullPath(root),StringComparison.OrdinalIgnoreCase);
             folder=folder.Parent)
            if ((folder.Attributes & FileAttributes.ReparsePoint)!=0)
                throw new InvalidDataException("Linked profile directory");
        var bytes = File.ReadAllBytes(path);
        var body = Read(bytes);
        string id = body.GetProperty("id").GetString();
        if (!Matches(body) || body.GetProperty("schemaVersion").GetInt32()!=2 ||
            string.IsNullOrWhiteSpace(id) || entry.GetProperty("id").GetString()!=id ||
            body.GetProperty("bindingStatus").GetString()!="verified")
            throw new InvalidDataException("Unverified or mismatched profile");
        return new ProfileSnapshot { Game=game, Metadata=metadata, Id=id, Body=bytes, Config=body };
    }
}
