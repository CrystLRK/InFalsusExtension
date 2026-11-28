using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace InFalsusChartExt
{
    /// <summary>Immutable sidecar contents belonging to one validated startup identity.</summary>
    internal sealed class CustomPreparedBindings
    {
        internal sealed class Document
        {
            internal readonly string Path, Content, Error;
            private readonly byte[] _jsonBytes;
            internal long ByteCount => 2L*(Content?.Length ?? 0)+(_jsonBytes?.Length ?? 0);
            internal Document(string path, string content, string error, byte[] jsonBytes=null)
            { Path = path; Content = content; Error = error; _jsonBytes=jsonBytes; }
            internal JsonDocument ParseJson() => _jsonBytes==null ? JsonDocument.Parse(Content) : JsonDocument.Parse(_jsonBytes);
        }
        internal readonly Document Text, Screen;
        internal long ByteCount => Text.ByteCount+Screen.ByteCount;
        private CustomPreparedBindings(Document text, Document screen) { Text = text; Screen = screen; }

        internal static CustomPreparedBindings Capture(string source, string parserKey)
        {
            string directory = System.IO.Path.GetDirectoryName(source);
            string stem = System.IO.Path.GetFileNameWithoutExtension(source);
            var candidates = new List<string> { stem + ".text.json", stem + ".spc.text.json" };
            string fallback = System.IO.Path.GetFileNameWithoutExtension(parserKey) + ".text.json";
            if (!candidates.Contains(fallback)) candidates.Add(fallback);
            if (!candidates.Contains(parserKey + ".text.json")) candidates.Add(parserKey + ".text.json");
            Document text = null;
            foreach (string name in candidates)
            {
                string path = System.IO.Path.Combine(directory, name);
                if (!File.Exists(path)) continue;
                text = Read(path, 64 * 1024 * 1024); break;
            }
            text ??= new Document(null, null, "no text sidecar in startup snapshot");
            return new CustomPreparedBindings(text, Read(System.IO.Path.ChangeExtension(source, ".screen.json"), 1024 * 1024,true));
        }
        private static Document Read(string path, int maximum,bool binaryJson=false)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (stream.Length > maximum) throw new InvalidDataException("sidecar exceeds startup budget");
                if(binaryJson)
                {
                    var bytes=new byte[checked((int)stream.Length)]; int read=0;
                    while(read<bytes.Length) { int count=stream.Read(bytes,read,bytes.Length-read); if(count==0) throw new EndOfStreamException(); read+=count; }
                    return new Document(path,null,null,bytes);
                }
                using var reader = new StreamReader(stream, detectEncodingFromByteOrderMarks: true);
                return new Document(path, reader.ReadToEnd(), null);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            { return new Document(path, null, error.Message); }
        }
    }
}
