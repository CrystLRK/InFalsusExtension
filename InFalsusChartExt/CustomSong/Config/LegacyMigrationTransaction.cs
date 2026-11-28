using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace InFalsusChartExt.CustomSong.Config
{
    internal sealed class LegacyMigrationReceipt
    {
        public int SchemaVersion { get; set; } = 1;
        public string TransactionId { get; set; }
        public string Folder { get; set; }
        public bool InPlace { get; set; }
        public string Phase { get; set; } = "Preparing";
        public bool AdoptExisting { get; set; }
        public bool SourceMoved { get; set; }
        public string CommittedUtc { get; set; }
        public string CleanedUtc { get; set; }
        public LegacyMigrationSnapshot Source { get; set; }
        public LegacyMigrationSnapshot Output { get; set; }
    }

    // No Unity objects, scanner state, worker threads, or native callbacks.
    internal sealed class LegacyMigrationTransaction
    {
        private readonly string _charts;
        private readonly string _legacy;
        private readonly string _privateRoot;
        private readonly Action<string> _convert;
        private readonly Action<string> _validate;
        private readonly Action<string> _checkpoint;
        private readonly List<string> _lines;
        private static readonly HashSet<string> Phases = new HashSet<string>(StringComparer.Ordinal)
            { "Preparing", "Prepared", "Publishing", "Committed", "CleanupPending", "Done" };

        internal LegacyMigrationTransaction(string charts, string legacy,
            Action<string> convert, Action<string> validate, List<string> lines,
            Action<string> checkpoint = null)
        {
            _charts = Path.GetFullPath(charts);
            _legacy = Path.GetFullPath(legacy);
            _privateRoot = Path.Combine(_charts, ".ifce-migration");
            _convert = convert;
            _validate = validate;
            _lines = lines;
            _checkpoint = checkpoint;
            if (string.Equals(_charts.TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetPathRoot(_charts).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_legacy.TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetPathRoot(_legacy).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("migration root cannot be a volume root");
            if (Nested(_charts, _legacy) || Nested(_legacy, _charts))
                throw new InvalidDataException("migration roots overlap");
            if (!string.Equals(Path.GetPathRoot(_charts), Path.GetPathRoot(_legacy),
                    StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("migration roots must share a volume");
        }

        private static bool Nested(string parent, string child) =>
            string.Equals(parent, child, StringComparison.OrdinalIgnoreCase) ||
            child.StartsWith(parent.TrimEnd(Path.DirectorySeparatorChar) +
                Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        internal List<string> Run(Action<string> progress = null)
        {
            var completed = new List<string>();
            LegacyMigrationFiles.CheckPath(_charts);
            LegacyMigrationFiles.CheckPath(_legacy);
            LegacyMigrationFiles.CheckPath(_privateRoot);
            Directory.CreateDirectory(_privateRoot);
            FileStream lease;
            try
            {
                string lockPath = Path.Combine(_privateRoot, "migration.lock");
                LegacyMigrationFiles.CheckPath(lockPath);
                lease = new FileStream(lockPath, FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                _lines.Add("migration lock unavailable; preserved for next start");
                return completed;
            }
            using (lease)
            {
                var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool unknownReceipt = false;
                foreach (string transaction in Directory.EnumerateDirectories(_privateRoot)
                             .OrderBy(x => x, StringComparer.Ordinal))
                {
                    LegacyMigrationReceipt receipt;
                    // A stop between mkdir and the first durable receipt leaves no owned data.
                    LegacyMigrationFiles.CheckPath(transaction);
                    if (Guid.TryParseExact(Path.GetFileName(transaction), "N", out _) &&
                        !Directory.EnumerateFileSystemEntries(transaction).Any())
                    {
                        Directory.Delete(transaction, false);
                        continue;
                    }
                    try { receipt = Load(transaction); }
                    catch (Exception ex)
                    {
                        _lines.Add("migration receipt rejected: " + ex.Message);
                        unknownReceipt = true;
                        continue;
                    }
                    if (receipt.Phase == "Done") continue;
                    blocked.Add(receipt.Folder);
                    Attempt(transaction, receipt, completed);
                }
                // A corrupt record cannot safely identify which visible source it owns.
                if (unknownReceipt) return completed;
                var candidates = new List<(string Path, bool InPlace)>();
                foreach (string root in new[] { _legacy, _charts })
                {
                    if (!Directory.Exists(root)) continue;
                    foreach (string source in Directory.EnumerateDirectories(root)
                                 .OrderBy(x => x, StringComparer.Ordinal))
                    {
                        string folder = Path.GetFileName(source);
                        if (folder.StartsWith(".", StringComparison.Ordinal) ||
                            blocked.Contains(folder)) continue;
                        LegacyMigrationFiles.CheckPath(source);
                        if (File.Exists(Path.Combine(source, "pack_config.json")))
                            candidates.Add((source, root == _charts));
                    }
                }
                foreach (var candidate in candidates)
                {
                    string folder = Path.GetFileName(candidate.Path);
                    if (blocked.Contains(folder)) continue;
                    blocked.Add(folder);
                    if (candidates.Count(x => string.Equals(Path.GetFileName(x.Path), folder,
                            StringComparison.OrdinalIgnoreCase)) > 1)
                    {
                        _lines.Add("two legacy sources conflict; both preserved: " + folder);
                        continue;
                    }
                    try
                    {
                        LegacyMigrationFiles.CheckRelative(folder);
                        if (folder.Contains('/')) throw new InvalidDataException("invalid pack folder");
                        progress?.Invoke("MIGRATING CHARTS: " + folder);
                        var receipt = new LegacyMigrationReceipt { Folder = folder,
                            InPlace = candidate.InPlace, TransactionId = Guid.NewGuid().ToString("N"),
                            Source = LegacyMigrationSnapshot.Capture(candidate.Path) };
                        string transaction = LegacyMigrationFiles.Child(_privateRoot, receipt.TransactionId);
                        Directory.CreateDirectory(transaction);
                        Save(transaction, receipt);
                        Attempt(transaction, receipt, completed);
                    }
                    catch (Exception ex)
                    {
                        _lines.Add("legacy pack preserved '" + folder + "': " + ex.Message);
                    }
                }
            }
            return completed;
        }

        private void Attempt(string directory, LegacyMigrationReceipt receipt, List<string> completed)
        {
            try
            {
                Advance(directory, receipt);
                if (receipt.Phase == "Done" || receipt.Phase == "CleanupPending" ||
                    receipt.Phase == "Committed") completed.Add(Target(receipt));
            }
            catch (Exception ex)
            {
                // Restore only a displaced old tree when publication left the slot empty.
                string old = Path.Combine(directory, "old");
                string target = Target(receipt);
                if (receipt.InPlace && receipt.Phase == "Publishing" &&
                    Directory.Exists(old) && !Directory.Exists(target) && !File.Exists(target))
                {
                    try
                    {
                        Require(receipt.Source, old);
                        LegacyMigrationFiles.CheckPath(target);
                        Directory.Move(old, target);
                    }
                    catch (Exception restore)
                    {
                        _lines.Add("old source retained privately; restore failed: " + restore.Message);
                    }
                }
                _lines.Add("migration '" + receipt.Folder + "' " + receipt.Phase +
                    "; preserved for retry: " + ex.Message);
                if (receipt.Phase == "CleanupPending" || receipt.Phase == "Committed")
                    completed.Add(target);
            }
        }

        private void Advance(string directory, LegacyMigrationReceipt r)
        {
            string source = Source(r);
            string target = Target(r);
            string stage = LegacyMigrationFiles.Child(directory, "stage");
            string old = LegacyMigrationFiles.Child(directory, "old");
            if (r.Phase == "Preparing")
            {
                Require(r.Source, source);
                if (Directory.Exists(stage)) DiscardStage(stage, r.Source);
                r.Source.CopyTo(source, stage);
                _checkpoint?.Invoke("copied");
                _convert(stage);
                _validate(stage);
                Require(r.Source, source);
                r.Output = LegacyMigrationSnapshot.Capture(stage);
                ValidatePreserved(r.Source, r.Output);
                r.Phase = "Prepared";
                Save(directory, r);
            }
            if (r.Phase == "Prepared")
            {
                Require(r.Source, source);
                Require(r.Output, stage);
                if (!r.InPlace && Directory.Exists(target))
                {
                    Require(r.Output, target);
                    _validate(target);
                    r.AdoptExisting = true;
                }
                else if (File.Exists(target)) throw new IOException("target is a file");
                r.Phase = "Publishing";
                Save(directory, r);
            }
            if (r.Phase == "Publishing")
            {
                if (r.InPlace && !Directory.Exists(old))
                {
                    // No deletion has happened at this phase. The old slot must still match.
                    Require(r.Source, source);
                    Directory.Move(source, old);
                    _checkpoint?.Invoke("source-displaced");
                }
                if (r.InPlace) Require(r.Source, old);
                else Require(r.Source, source);
                if (!Directory.Exists(target))
                {
                    if (r.AdoptExisting) throw new IOException("existing target disappeared");
                    Require(r.Output, stage);
                    LegacyMigrationFiles.CheckPath(target);
                    Directory.Move(stage, target);
                    _checkpoint?.Invoke("published");
                }
                Require(r.Output, target);
                _validate(target);
                Require(r.Source, r.InPlace ? old : source);
                r.Phase = "Committed";
                r.CommittedUtc = DateTime.UtcNow.ToString("O");
                Save(directory, r);
            }
            if (r.Phase == "Committed" || r.Phase == "CleanupPending")
            {
                Require(r.Output, target);
                _validate(target);
                if (r.Phase == "Committed")
                {
                    Require(r.Source, r.InPlace ? old : source);
                    r.Phase = "CleanupPending";
                    Save(directory, r);
                }
                if (!r.SourceMoved)
                {
                    if (!Directory.Exists(old))
                    {
                        Require(r.Source, source);
                        Directory.Move(source, old);
                        _checkpoint?.Invoke("source-quarantined");
                    }
                    Require(r.Source, old);
                    r.SourceMoved = true;
                    Save(directory, r); // Must be durable BEFORE the first file deletion.
                }
                if (Directory.Exists(old)) r.Source.DeleteRemaining(old, _checkpoint);
                if (Directory.Exists(stage))
                {
                    r.Output.DeleteRemaining(stage); // Also resumes partial unused-stage cleanup.
                }
                _checkpoint?.Invoke("cleaned");
                r.Phase = "Done";
                r.CleanedUtc = DateTime.UtcNow.ToString("O");
                Save(directory, r);
                _lines.Add("migration complete; old format cleaned: " + r.Folder);
            }
        }

        private string Source(LegacyMigrationReceipt r) =>
            LegacyMigrationFiles.Child(r.InPlace ? _charts : _legacy, r.Folder);
        private string Target(LegacyMigrationReceipt r) => LegacyMigrationFiles.Child(_charts, r.Folder);

        private void Save(string directory, LegacyMigrationReceipt receipt)
        {
            _checkpoint?.Invoke("before-" + receipt.Phase);
            LegacyMigrationFiles.Save(Path.Combine(directory, "receipt.json"), receipt);
            _checkpoint?.Invoke("after-" + receipt.Phase);
        }

        private static void Require(LegacyMigrationSnapshot expected, string root)
        {
            if (expected == null || !expected.Same(LegacyMigrationSnapshot.Capture(root)))
                throw new IOException("file manifest differs: " + root);
        }

        private LegacyMigrationReceipt Load(string directory)
        {
            LegacyMigrationFiles.CheckPath(directory);
            if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out _))
                throw new InvalidDataException("unknown transaction directory");
            string path = LegacyMigrationFiles.Child(directory, "receipt.json");
            LegacyMigrationReceipt r = JsonSerializer.Deserialize<LegacyMigrationReceipt>(File.ReadAllBytes(path));
            if (r == null || r.SchemaVersion != 1 || r.TransactionId != Path.GetFileName(directory) ||
                !Phases.Contains(r.Phase) || r.Source == null)
                throw new InvalidDataException("invalid transaction receipt");
            LegacyMigrationFiles.CheckRelative(r.Folder);
            if (r.Folder.Contains('/') || r.Folder.StartsWith(".", StringComparison.Ordinal))
                throw new InvalidDataException("invalid transaction pack folder");
            r.Source.Validate();
            if (r.Phase != "Preparing")
            {
                if (r.Output == null) throw new InvalidDataException("missing output manifest");
                r.Output.Validate();
            }
            if ((r.Phase == "Committed" || r.Phase == "CleanupPending" || r.Phase == "Done") &&
                !DateTime.TryParse(r.CommittedUtc, out _))
                throw new InvalidDataException("missing commit record");
            if (r.SourceMoved && r.Phase != "CleanupPending" && r.Phase != "Done")
                throw new InvalidDataException("invalid cleanup state");
            return r;
        }

        private static void ValidatePreserved(LegacyMigrationSnapshot source, LegacyMigrationSnapshot output)
        {
            var expected = new HashSet<string>(StringComparer.Ordinal);
            var actual = new Dictionary<string, LegacyMigrationFile>(StringComparer.Ordinal);
            foreach (LegacyMigrationFile item in output.Files) actual.Add(item.Path, item);
            foreach (LegacyMigrationFile file in source.Files)
            {
                string replacement = file.Path == "pack_config.json" ? "pack.json" :
                    file.Path.Split('/').Length == 2 && file.Path.EndsWith("/config.json", StringComparison.Ordinal)
                        ? file.Path.Substring(0, file.Path.Length - "config.json".Length) + "if" : null;
                expected.Add(replacement ?? file.Path);
                if (replacement == null && (!actual.TryGetValue(file.Path, out LegacyMigrationFile item) || !file.Same(item)))
                    throw new IOException("migration changed an unconverted asset: " + file.Path);
            }
            if (!expected.SetEquals(actual.Keys) ||
                !new HashSet<string>(source.Directories, StringComparer.Ordinal).SetEquals(output.Directories))
                throw new IOException("migration lost or added unowned files/directories");
        }

        private static void DiscardStage(string stage, LegacyMigrationSnapshot source)
        {
            // Preparing may have stopped between writing a new config and removing its old copy.
            var allowedFiles = new HashSet<string>(source.Files.Select(x => x.Path), StringComparer.Ordinal);
            allowedFiles.Add("pack.json");
            foreach (LegacyMigrationFile file in source.Files)
                if (file.Path.EndsWith("/config.json", StringComparison.Ordinal))
                    allowedFiles.Add(file.Path.Substring(0, file.Path.Length - "config.json".Length) + "if");
            LegacyMigrationSnapshot current = LegacyMigrationSnapshot.Capture(stage);
            bool OwnedFile(string path) => allowedFiles.Contains(path) || allowedFiles.Any(original =>
                (original == "pack.json" || original.EndsWith("/if", StringComparison.Ordinal)) &&
                path.StartsWith(original + ".tmp-", StringComparison.Ordinal) &&
                Guid.TryParseExact(path.Substring((original + ".tmp-").Length), "N", out _));
            if (current.Files.Any(x => !OwnedFile(x.Path)) ||
                current.Directories.Except(source.Directories, StringComparer.Ordinal).Any())
                throw new IOException("unknown staging data; preserved");
            current.DeleteRemaining(stage);
        }
    }
}
