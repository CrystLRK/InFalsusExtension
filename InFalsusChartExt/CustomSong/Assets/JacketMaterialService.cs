using System;
using System.Collections.Generic;
using System.IO;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Lifecycle;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game.Data;
#endif
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace InFalsusChartExt.CustomSong.Assets
{
    internal static class JacketMaterialService
    {
        private static readonly Dictionary<IntPtr, OwnedMaterial> Owned =
            new Dictionary<IntPtr, OwnedMaterial>();
        private static readonly Dictionary<IntPtr, Material>
            TemplateMaterials =
            new Dictionary<IntPtr, Material>();
        private static readonly HashSet<IntPtr> TemplateFailures =
            new HashSet<IntPtr>();
        private static readonly List<DeferredSong> Pending =
            new List<DeferredSong>();

        private static readonly List<BindingUndo> Bindings = new List<BindingUndo>();
        internal static JacketAliasOwnership LibraryOwnership { get; private set; }

        internal static void RegisterLibrary(
            SongData data,
            CustomLibraryPlan plan,
            JacketAliasOwnership ownership)
        {
            Pending.Clear();
            LibraryOwnership = ownership;
            if (!JacketAddressablesNativeHook.Install())
            {
                ChartExtMod.Log.Error(
                    "[CustomSong] custom jackets disabled because " +
                    "the marker hook is unavailable.");
                StartupLoadingScreen.MarkJacketsReady();
                return;
            }
            foreach (CustomPackPlan pack in plan.Packs)
            {
                foreach (CustomSongPlan song in pack.Songs)
                {
                    if (!HasAnyJacket(song))
                    {
                        continue;
                    }
                    Pending.Add(new DeferredSong(data, song, ownership));
                }
            }
            if (Pending.Count == 0)
                StartupLoadingScreen.MarkJacketsReady();
            else
                ChartExtMod.Log.Msg(
                    $"[CustomSong] jacket loading started: " +
                    $"{Pending.Count} song(s)");
        }

        internal static void Tick()
        {
            if (Pending.Count == 0) return;
            const int MaxAttempts = 8;
            const int MaxApplied = 2;
            int attempts = 0;
            int applied = 0;
            SongData refreshData = null;
            int i = Pending.Count - 1;
            while (i >= 0 &&
                   attempts < MaxAttempts &&
                   applied < MaxApplied)
            {
                attempts++;
                DeferredSong pending = Pending[i];
                if (!CustomSongRuntime.TryGetSongByRuntimeId(pending.Song.RuntimeSongId, out CustomSongPlan current) ||
                    !ReferenceEquals(current, pending.Song))
                {
                    Pending.RemoveAt(i--);
                    continue;
                }
                if (pending.Deadline < DateTime.UtcNow)
                {
                    ChartExtMod.Log.Warning(
                        $"[CustomSong] jacket skipped after timeout: " +
                        pending.Song.Config.Id);
                    Pending.RemoveAt(i);
                    i--;
                    continue;
                }
                try
                {
                    StartupLoadingScreen.SetStatus(
                        "LOADING JACKETS: " +
                        pending.Song.Config.Id);
                    if (TryApply(pending))
                    {
                        Pending.RemoveAt(i);
                        applied++;
                        refreshData = pending.Data;
                    }
                }
                catch (Exception exception)
                {
                    Pending.RemoveAt(i);
                    ChartExtMod.Log.Error(
                        $"[CustomSong] jacket failed for " +
                        $"'{pending.Song.Config.Id}': {exception}");
                }
                i--;
            }
            if (refreshData is not null)
                SongLibraryInstaller.RefreshSongDataCaches(refreshData);
            if (Pending.Count == 0)
            {
                StartupLoadingScreen.MarkJacketsReady();
                ChartExtMod.Log.Msg(
                    "[CustomSong] jacket loading complete");
            }
        }

        internal static void Dispose()
        {
            RetireGeneration();
            JacketAddressablesNativeHook.Dispose();
        }

        // Resource retirement belongs to one library. The Addressables hook
        // retains the Mod's global lifetime and is not torn down by a reload.
        internal static void RetireGeneration()
        {
            Pending.Clear();
            var restoredData = new Dictionary<IntPtr, SongData>();
            for (int i = Bindings.Count - 1; i >= 0; i--)
            {
                Bindings[i].Restore();
                restoredData[Bindings[i].Data.Pointer] = Bindings[i].Data;
            }
            foreach (SongData data in restoredData.Values)
                SongLibraryInstaller.RefreshSongDataCaches(data);
            Bindings.Clear();
            foreach (OwnedMaterial material in Owned.Values)
            {
                JacketAddressablesNativeHook.Unregister(
                    material.Reference);
                if (material.Material is not null)
                    UnityEngine.Object.Destroy(
                        material.Material);
#if LAYER_CANVAS
                if (material.Lease != null) material.Lease.Retire();
                else
#endif
                if (material.Texture is not null)
                    UnityEngine.Object.Destroy(
                        material.Texture);
            }
            Owned.Clear();
            TemplateMaterials.Clear();
            TemplateFailures.Clear();
            LibraryOwnership = null;
        }

        private static bool TryApply(DeferredSong pending)
        {
            SongData data = pending.Data;
            if (data is null || data.Pointer == IntPtr.Zero)
                return false;
            SongJacketEntry selector =
                FindSelector(data, pending.Song.TemplateSongId);
            Material largeTemplate =
                Resolve(selector.JacketLargeMaterial);
            Material smallTemplate =
                Resolve(selector.JacketSmallMaterial);
            if (largeTemplate is null || smallTemplate is null)
                return false;

            var largeByPath =
                new Dictionary<string, PendingReference>(
                    StringComparer.OrdinalIgnoreCase);
            var smallByPath =
                new Dictionary<string, PendingReference>(
                    StringComparer.OrdinalIgnoreCase);
            bool committed = false;
            var undo = new List<BindingUndo>();
            try
            {
                var largeBySlot =
                    new PendingReference[4];
                var smallBySlot =
                    new PendingReference[4];
                for (int slot = 0; slot < 4; slot++)
                {
                    largeBySlot[slot] = CreatePending(
                        pending.Song.JacketLargeFor(slot),
                        largeTemplate,
                        largeByPath);
                    smallBySlot[slot] = CreatePending(
                        pending.Song.JacketSmallFor(slot),
                        smallTemplate,
                        smallByPath);
                }
                PendingReference selectorLarge =
                    largeBySlot[0] ?? FirstPending(largeBySlot);
                PendingReference selectorSmall =
                    smallBySlot[0] ?? FirstPending(smallBySlot);
                AssetReferenceT<Material> largeReference =
                    selectorLarge?.Reference ??
                    selector.JacketLargeMaterial;
                AssetReferenceT<Material> smallReference =
                    selectorSmall?.Reference ??
                    selector.JacketSmallMaterial;

                var selectorEntries =
                    data.songIdJacketMaterials;
                bool ownsSelector = pending.Ownership.TrySong(data.Pointer,
                    pending.Song.RuntimeSongId, out int selectorIndex);
                if (!ownsSelector || selectorIndex < 0 || selectorIndex >= selectorEntries.Length ||
                    selectorEntries[selectorIndex].SongId.Value != pending.Song.RuntimeSongId)
                    throw new InvalidOperationException(
                        "custom song jacket slot is missing");
                SongJacketEntry selectorEntry =
                    selectorEntries[selectorIndex];
                undo.Add(new BindingUndo(data, selectorIndex, null, pending.Song.RuntimeSongId,
                    selectorEntry.JacketLargeMaterial, selectorEntry.JacketSmallMaterial,
                    largeReference, smallReference));
                selectorEntry.JacketLargeMaterial = largeReference;
                selectorEntry.JacketSmallMaterial = smallReference;
                selectorEntries[selectorIndex] = selectorEntry;
                data.songIdJacketMaterials = selectorEntries;

                var chartEntries =
                    data.chartIdJacketMaterials;
                foreach (CustomChartPlan chart in pending.Song.Charts)
                {
                    string parserStem =
                        Path.GetFileNameWithoutExtension(
                            chart.ParserKey);
                    foreach (string chartId in new[]
                             {
                                 chart.LogicalChartKey,
                                 parserStem,
                             })
                    {
                        if (!pending.Ownership.TryChart(data.Pointer, chartId,
                                chart.LogicalChartKey, out int index))
                            continue; // Not created for this logical chart.
                        if (index < 0 || index >= chartEntries.Length ||
                            !string.Equals(chartEntries[index].ChartId, chartId,
                                StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("owned jacket alias changed: " + chartId);
                        SongDataChartJacketEntry entry =
                            chartEntries[index];
                        PendingReference chartLarge =
                            largeBySlot[chart.Slot] ??
                            selectorLarge;
                        PendingReference chartSmall =
                            smallBySlot[chart.Slot] ??
                            selectorSmall;
                        AssetReferenceT<Material> nextLarge =
                            chartLarge?.Reference ?? selector.JacketLargeMaterial;
                        AssetReferenceT<Material> nextSmall =
                            chartSmall?.Reference ?? selector.JacketSmallMaterial;
                        undo.Add(new BindingUndo(data, index, chartId, 0,
                            entry.JacketLargeMaterial, entry.JacketSmallMaterial,
                            nextLarge, nextSmall));
#if LAYER_CANVAS
                        var largeTexture = (CustomSongRuntime.TryGetValidatedChart(chart, out _)
                            ? chartLarge?.LoadingTexture() : null) ?? data.FallbackJacketLargeTexture;
                        undo[undo.Count - 1].Remember(entry.JacketLargeTexture, largeTexture);
                        entry.JacketLargeTexture = largeTexture;
#endif
                        entry.JacketLargeMaterial = nextLarge;
                        entry.JacketSmallMaterial = nextSmall;
                        chartEntries[index] = entry;
                    }
                }
                data.chartIdJacketMaterials = chartEntries;
                foreach (PendingReference value
                         in largeByPath.Values)
                    Register(value);
                foreach (PendingReference value
                         in smallByPath.Values)
                    Register(value);
                Bindings.AddRange(undo);
                committed = true;
                return true;
            }
            finally
            {
                if (!committed)
                {
                    for (int i = undo.Count - 1; i >= 0; i--) undo[i].Restore();
                    SongLibraryInstaller.RefreshSongDataCaches(data);
                    foreach (PendingReference value
                             in largeByPath.Values)
                        UnregisterAndDispose(value);
                    foreach (PendingReference value
                             in smallByPath.Values)
                        UnregisterAndDispose(value);
                }
            }
        }

        private static bool HasAnyJacket(CustomSongPlan song)
        {
            for (int slot = 0; slot < 4; slot++)
            {
                if (!string.IsNullOrWhiteSpace(
                        song.JacketLargeFor(slot)) ||
                    !string.IsNullOrWhiteSpace(
                        song.JacketSmallFor(slot)))
                    return true;
            }
            return false;
        }

        private static PendingReference FirstPending(
            PendingReference[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (values[i] is not null)
                    return values[i];
            return null;
        }

        private static PendingReference CreatePending(
            string path,
            Material template,
            Dictionary<string, PendingReference> cache)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            if (cache.TryGetValue(path, out PendingReference existing))
                return existing;
            PendingReference created = CreatePending(path, template);
            cache[path] = created;
            return created;
        }

        private static PendingReference CreatePending(
            string path,
            Material template)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            string marker = "ifce-" + Guid.NewGuid().ToString("N");
            Texture2D texture = PngImage.CreateTexture(
                File.ReadAllBytes(path));
            Material material = null;
            AssetReferenceT<Material> reference = null;
            try
            {
                material = new Material(template);
                material.mainTexture = texture;
                reference =
                    new AssetReferenceT<Material>(marker);
                object handleRoot =
                    JacketAddressablesNativeHook.Register(
                        reference,
                        material,
                        out JacketAddressablesNativeHook
                            .NativeAsyncOperationHandle handle);
                return new PendingReference(
                    reference,
                    material,
                    texture,
                    handleRoot,
                    handle);
            }
            catch
            {
                JacketAddressablesNativeHook.Unregister(reference);
                if (material is not null)
                    UnityEngine.Object.Destroy(material);
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }

        private static void Register(PendingReference pending)
        {
            if (pending is null) return;
            Owned[pending.Material.Pointer] = new OwnedMaterial(
                pending.Reference,
                pending.Material,
                pending.Texture,
                pending.HandleRoot);
#if LAYER_CANVAS
            Owned[pending.Material.Pointer].Lease = pending.Lease;
#endif
        }

        private static void UnregisterAndDispose(
            PendingReference pending)
        {
            if (pending is null) return;
            if (pending.Material is not null)
            {
                Owned.Remove(pending.Material.Pointer);
            }
            pending.Dispose();
        }

        private static Material Resolve(
            AssetReferenceT<Material> reference)
        {
            if (reference is null) return null;
            IntPtr key = reference.Pointer;
            if (key == IntPtr.Zero) return null;
            if (TemplateMaterials.TryGetValue(
                    key, out Material cached))
            {
                return cached;
            }
            try
            {
                Material asset = reference.Asset as Material;
                if (asset is not null &&
                    asset.Pointer != IntPtr.Zero)
                {
                    TemplateMaterials[key] = asset;
                    return asset;
                }
                if (TemplateFailures.Contains(key))
                    return null;
                AsyncOperationHandle<Material> operation =
                    reference.LoadAssetAsync();
                asset = operation.WaitForCompletion();
                if (asset is not null &&
                    asset.Pointer != IntPtr.Zero)
                {
                    TemplateMaterials[key] = asset;
                    return asset;
                }
                TemplateFailures.Add(key);
            }
            catch
            {
                TemplateFailures.Add(key);
            }
            return null;
        }

        private static SongJacketEntry FindSelector(
            SongData data,
            ushort templateSongId)
        {
            var entries = data.songIdJacketMaterials;
            int index = FindSongEntry(entries, templateSongId);
            if (index < 0)
                throw new InvalidOperationException(
                    "template selector jacket is missing");
            return entries[index];
        }

        private static int FindSongEntry(
            Il2CppReferenceArray<SongJacketEntry> entries,
            ushort songId)
        {
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].SongId.Value == songId)
                    return i;
            return -1;
        }

        private static int FindChartEntry(
            Il2CppReferenceArray<SongDataChartJacketEntry> entries,
            string chartId)
        {
            for (int i = 0; i < entries.Length; i++)
                if (string.Equals(
                        entries[i].ChartId,
                        chartId,
                        StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        private sealed class BindingUndo
        {
            internal readonly SongData Data;
            private readonly int _index;
            private readonly string _chart;
            private readonly ushort _song;
            private readonly AssetReferenceT<Material> _oldLarge, _oldSmall, _newLarge, _newSmall;
#if LAYER_CANVAS
            private AssetReferenceT<Texture2D> _before, _after;
            internal void Remember(AssetReferenceT<Texture2D> before, AssetReferenceT<Texture2D> after)
            { _before = before; _after = after; }
#endif
            internal BindingUndo(SongData data, int index, string chart, ushort song,
                AssetReferenceT<Material> oldLarge, AssetReferenceT<Material> oldSmall,
                AssetReferenceT<Material> newLarge, AssetReferenceT<Material> newSmall)
            { Data=data; _index=index; _chart=chart; _song=song;
              _oldLarge=oldLarge; _oldSmall=oldSmall; _newLarge=newLarge; _newSmall=newSmall; }
            private static bool Same(AssetReferenceT<Material> a, AssetReferenceT<Material> b)
                => (a?.Pointer ?? IntPtr.Zero) == (b?.Pointer ?? IntPtr.Zero);
            internal void Restore()
            {
                if (Data == null || Data.Pointer == IntPtr.Zero) return;
                if (_chart == null)
                {
                    var entries = Data.songIdJacketMaterials;
                    if (entries == null || _index >= entries.Length || entries[_index].SongId.Value != _song) return;
                    var entry=entries[_index];
                    if (Same(entry.JacketLargeMaterial,_newLarge)) entry.JacketLargeMaterial=_oldLarge;
                    if (Same(entry.JacketSmallMaterial,_newSmall)) entry.JacketSmallMaterial=_oldSmall;
                    entries[_index]=entry;
                }
                else
                {
                    var entries = Data.chartIdJacketMaterials;
                    if (entries == null || _index >= entries.Length ||
                        !string.Equals(entries[_index].ChartId,_chart,StringComparison.OrdinalIgnoreCase)) return;
                    var entry=entries[_index];
#if LAYER_CANVAS
                    if (_after != null && entry.JacketLargeTexture?.Pointer == _after.Pointer) entry.JacketLargeTexture = _before;
#endif
                    if (Same(entry.JacketLargeMaterial,_newLarge)) entry.JacketLargeMaterial=_oldLarge;
                    if (Same(entry.JacketSmallMaterial,_newSmall)) entry.JacketSmallMaterial=_oldSmall;
                    entries[_index]=entry;
                }
            }
        }

        private sealed class DeferredSong
        {
            internal DeferredSong(
                SongData data,
                CustomSongPlan song,
                JacketAliasOwnership ownership)
            {
                Data = data;
                Song = song;
                Ownership = ownership;
                Deadline = DateTime.UtcNow.AddSeconds(30);
            }

            internal SongData Data { get; }
            internal CustomSongPlan Song { get; }
            internal JacketAliasOwnership Ownership { get; }
            internal DateTime Deadline { get; }
        }

        private sealed class OwnedMaterial
        {
#if LAYER_CANVAS
            internal JacketAddressablesNativeHook.TextureLease Lease;
#endif
            internal OwnedMaterial(
                AssetReferenceT<Material> reference,
                Material material,
                Texture2D texture,
                object handleRoot)
            {
                Reference = reference;
                Material = material;
                Texture = texture;
                HandleRoot = handleRoot;
            }

            internal AssetReferenceT<Material> Reference { get; }
            internal Material Material { get; }
            internal Texture2D Texture { get; }
            internal object HandleRoot { get; }
        }

        private sealed class PendingReference
        {
#if LAYER_CANVAS
            internal JacketAddressablesNativeHook.TextureLease Lease;
            private bool _attempted;
            internal AssetReferenceT<Texture2D> LoadingTexture()
            {
                if (!_attempted)
                {
                    _attempted = true;
                    Lease = JacketAddressablesNativeHook.TryTexture(Texture);
                }
                return Lease?.Reference;
            }
#endif
            internal PendingReference(
                AssetReferenceT<Material> reference,
                Material material,
                Texture2D texture,
                object handleRoot,
                JacketAddressablesNativeHook
                    .NativeAsyncOperationHandle handle)
            {
                Reference = reference;
                Material = material;
                Texture = texture;
                HandleRoot = handleRoot;
                Handle = handle;
            }

            internal AssetReferenceT<Material> Reference { get; }
            internal Material Material { get; }
            internal Texture2D Texture { get; }
            internal object HandleRoot { get; }
            internal JacketAddressablesNativeHook
                .NativeAsyncOperationHandle Handle { get; }

            internal void Dispose()
            {
                JacketAddressablesNativeHook.Unregister(
                    Reference);
                if (Material is not null)
                    UnityEngine.Object.Destroy(Material);
#if LAYER_CANVAS
                if (Lease != null) Lease.Retire();
                else
#endif
                if (Texture is not null)
                    UnityEngine.Object.Destroy(Texture);
            }
        }
    }

}
