using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;

namespace InFalsusChartExt
{
    /// <summary>Worker-only disk checks. Cache is bounded by installed resource paths, not chart instances.</summary>
    internal static class SpecialScreenBundleVerifier
    {
        private sealed class Stamp
        {
            internal long Length, Ticks;
            internal string Hash;
        }
        private static readonly ConcurrentDictionary<string, Stamp> Cache = new ConcurrentDictionary<string, Stamp>(StringComparer.OrdinalIgnoreCase);

#if LAYER_CANVAS
        // Immutable after publication to the chart owner. Shared failures reach every dependent family.
        internal static Dictionary<string, string> VerifyGroups(string gameRoot,
            List<SpecialScreenCatalog.Family> sources, CancellationToken token)
        {
            var failures = new Dictionary<string, string>(StringComparer.Ordinal);
            if (sources.Count == 0) return failures;
            string aa = Path.Combine(gameRoot, "infalsus_Data", "StreamingAssets", "aa");
            try { VerifyFile(Path.Combine(aa, "catalog.bin"), SpecialScreenCatalog.AddressablesCatalogSha256, token); }
            catch (OperationCanceledException) { return failures; }
            catch (Exception error)
            {
                foreach (var source in sources) failures[source.Name] = error.Message;
                return failures;
            }
            var checkedFiles = new Dictionary<(string, string), string>();
            foreach (var source in sources)
            {
                if (source.Bundles == null || source.Bundles.Length == 0)
                {
                    failures[source.Name] = "Missing bundle list";
                    continue;
                }
                foreach (var bundle in source.Bundles)
                {
                    if (token.IsCancellationRequested) return failures;
                    var key = (bundle.File, bundle.Hash);
                    if (!checkedFiles.TryGetValue(key, out string reason))
                    {
                        try { VerifyFile(Path.Combine(aa, "StandaloneWindows64", bundle.File), bundle.Hash, token); }
                        catch (OperationCanceledException) { return failures; }
                        catch (Exception error) { reason = error.Message; }
                        checkedFiles.Add(key, reason);
                    }
                    if (reason != null) { failures[source.Name] = reason; break; }
                }
            }
            return failures;
        }
#endif

        internal static string Verify(string gameRoot, IEnumerable<SpecialScreenCatalog.Family> families, CancellationToken token)
        {
            try
            {
                string aa = Path.Combine(gameRoot, "infalsus_Data", "StreamingAssets", "aa");
                VerifyFile(Path.Combine(aa, "catalog.bin"), SpecialScreenCatalog.AddressablesCatalogSha256, token);
                var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var family in families)
                {
                    if (family.Bundles == null || family.Bundles.Length == 0)
                        return "Missing verified SCREEN bundles for " + family.Name;
                    foreach (var bundle in family.Bundles)
                        if (visited.Add(bundle.File))
                            VerifyFile(Path.Combine(aa, "StandaloneWindows64", bundle.File), bundle.Hash, token);
                }
                return null;
            }
            catch (OperationCanceledException) { return "专属screen准备已取消"; }
            catch (Exception error) { return "专属screen本机资源校验失败：" + error.Message; }
        }

        internal static string VerifyCommon(string gameRoot, CancellationToken token)
        {
            try
            {
                VerifyFile(Path.Combine(gameRoot, "infalsus_Data", "globalgamemanagers.assets"),
                    CommonScreenVariantPolicy.AssetSha256, token);
                return null;
            }
            catch (Exception error) { return "公共screen本机URP资源校验失败：" + error.Message; }
        }

        private static void VerifyFile(string path, string expected, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var file = new FileInfo(path);
            if (!file.Exists) throw new FileNotFoundException("缺少原版素材", file.Name);
            long length = file.Length, ticks = file.LastWriteTimeUtc.Ticks;
            if (Cache.TryGetValue(path, out var cached) && cached.Length == length && cached.Ticks == ticks &&
                string.Equals(cached.Hash, expected, StringComparison.OrdinalIgnoreCase)) return;
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            byte[] buffer = new byte[64 * 1024];
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) != 0)
            {
                token.ThrowIfCancellationRequested();
                hash.AppendData(buffer, 0, read);
            }
            string actual = Convert.ToHexString(hash.GetHashAndReset());
            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("原版资源版本不匹配：" + file.Name);
            Cache[path] = new Stamp { Length = length, Ticks = ticks, Hash = actual };
        }
    }
}
