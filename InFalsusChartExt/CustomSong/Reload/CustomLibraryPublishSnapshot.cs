using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Assets;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Complete private preparation and reversible publication, only while menu consumers are isolated.</summary>
    internal sealed class CustomLibraryPublishSnapshot : IDisposable
    {
        private readonly DataAccess _access;
        private readonly CustomLibraryGeneration _previous, _next;
        private readonly CustomLibraryNativeCandidate _candidate;
        private readonly CustomLibraryNativeState _native = new();
        private readonly CustomLibraryNativeCaches _caches = new();
        private readonly JacketAliasOwnership _oldJackets;
        private readonly CustomSongRuntime.ReloadBinding _runtime;
        private readonly SongLibraryInstaller.ReloadBinding _installed;
        private readonly IEnumerator<int> _preparation;
        private readonly IfceRef0008.IfceRef0064 _oldPayload;
        private CustomLibraryTextMappings _text;
        private CustomLibraryScores _scores;
        private CustomLibraryNavigation _navigation;
        private Il2CppSystem.Object _availability;
        private CustomLibraryNativeDictionary _oldAvailability;
        private int _oldAvailabilityVersion;
        private Exception _retirementFailure;
        private bool _prepared, _published, _committed, _disposed, _resourcesRetired;

        internal CustomLibraryPublishSnapshot(DataAccess access, CustomLibraryGeneration previous,
            CustomLibraryGeneration next, CustomLibraryNativeCandidate candidate)
        {
            if (candidate == null || !candidate.IsComplete || !ReferenceEquals(candidate.Plan, next.Library.Plan))
                throw new InvalidOperationException("Native custom candidate is incomplete or belongs to another generation");
            _access = access; _previous = previous; _next = next; _candidate = candidate;
            SongLibraryInstaller.OfficialBaseline.Validate(access.SongData, access.PackData, previous.Library.Plan);
            _oldJackets = JacketMaterialService.LibraryOwnership;
            _runtime = new CustomSongRuntime.ReloadBinding(previous, next);
            _installed = new SongLibraryInstaller.ReloadBinding(candidate.CustomSongs);
            _oldPayload = OwnedCustomSceneFlow.CopyPayload(SongSelectScene.IfceRef0146);
            _native.Capture(access.SongData, "allSongInfo", "songIdJacketMaterials", "chartIdJacketMaterials",
                "IfceLookup0063", "IfceLookup0064", "IfceLookup0098", "IfceLookup0099", "IfceLookup0100");
            _native.Capture(access.PackData, "PackInfo", "IfceLookup0101", "IfceLookup0102");
            _native.Capture(access.DynamicStringMapping, "packIdTypeMapping", "songIdTitleTypeMapping",
                "songIdArtistTypeMapping", "jacketIllustratorNameTypeMapping", "IfceLookup0103");
            _preparation = Prepare().GetEnumerator();
        }

        internal bool Advance(double maximumMilliseconds = 2)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CustomLibraryPublishSnapshot));
            if (_prepared) return true;
            if (!double.IsFinite(maximumMilliseconds) || maximumMilliseconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(maximumMilliseconds));
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            do
            {
                if (!_preparation.MoveNext()) { _prepared = true; _preparation.Dispose(); return true; }
            }
            while ((System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 /
                System.Diagnostics.Stopwatch.Frequency < maximumMilliseconds);
            return false;
        }

        private IEnumerable<int> Prepare()
        {
            long rows = _candidate.Songs.Length + _candidate.Packs.Length +
                _candidate.SongJackets.Length + _candidate.ChartJackets.Length;
            var strings = _access.DynamicStringMapping;
            long textRows = checked((long)strings.packIdTypeMapping.Ids.Count + strings.songIdTitleTypeMapping.Ids.Count +
                strings.songIdArtistTypeMapping.Ids.Count + strings.jacketIllustratorNameTypeMapping.Ids.Count);
            var originalAvailability = _native.Original(_access.PackData, "IfceLookup0102");
            _oldAvailability = originalAvailability == null ? null : new CustomLibraryNativeDictionary(originalAvailability);
            _oldAvailabilityVersion = _oldAvailability?.Version ?? 0;
            long preparedBytes = checked(_candidate.EstimatedBytes + 2048L * rows + 1024L * textRows +
                512L * (_oldAvailability?.Count ?? 0) + 4L * 1024 * 1024);
            CustomLibraryGenerationStore.CheckMemory(_previous.AccountedBytes, _next.AccountedBytes, preparedBytes);
            foreach (int step in _caches.Prepare(_candidate)) yield return step;
            _text = new CustomLibraryTextMappings(_access.DynamicStringMapping, _previous.Library.Plan, _next.Library.Plan);
            yield return 0;
            _navigation = new CustomLibraryNavigation(_previous.Library.Plan, _next.Library.Plan,
                _previous.AccountedBytes, _next.AccountedBytes, preparedBytes);
            yield return 0;
            _scores = new CustomLibraryScores(_previous.Library.Plan, _candidate,
                _previous.AccountedBytes, _next.AccountedBytes, checked(preparedBytes + _navigation.EstimatedBytes));
            yield return 0;
            _availability = PrepareAvailability(_access.PackData, _previous.Library.Plan);
        }

        // Called after actual source unload and delayed chart cleanup. These calls
        // restore marker descriptors before destroying old decoded Unity objects.
        internal void RetireOldRuntimeResources()
        {
            RequirePrepared();
            _native.RequireUnchanged();
            _resourcesRetired = true;
            try
            {
                PackAssetInstaller.RetireGeneration();
                JacketMaterialService.RetireGeneration();
            }
            catch (Exception error) { _retirementFailure = error; throw; }
        }

        internal void Publish()
        {
            RequirePrepared();
            if (_published || _committed) throw new InvalidOperationException("Custom publication already started");
            SongLibraryInstaller.OfficialBaseline.Validate(_access.SongData, _access.PackData, _previous.Library.Plan);
            if (!ReferenceEquals(CustomSongRuntime.Generations.Active, _previous))
                throw new InvalidOperationException("Active library changed before custom publication");
            _native.RequireUnchanged("IfceLookup0063", "IfceLookup0064");
            if (!_resourcesRetired || _oldAvailability != null && _oldAvailability.Version != _oldAvailabilityVersion)
                throw new InvalidOperationException("Pack authorization changed or old resources are still live");
            _published = true;
            _native.Write(_access.SongData, "allSongInfo", _candidate.Songs);
            _native.Write(_access.SongData, "songIdJacketMaterials", _candidate.SongJackets);
            _native.Write(_access.SongData, "chartIdJacketMaterials", _candidate.ChartJackets);
            _native.Write(_access.PackData, "PackInfo", _candidate.Packs);
            _native.Write(_access.PackData, "IfceLookup0102", _availability);
            _text.Publish(_access.DynamicStringMapping, _native);
            _caches.Publish(_access.SongData, _access.PackData, _native);
            _runtime.Publish(); _installed.Publish(); _navigation.Publish(); _scores.Publish();
            // Complete independent reset defaults plus removal of the old song
            // identity, because runtime IDs may refer to different songs now.
            SongSelectScene.IfceRef0146 = new IfceRef0008.IfceRef0064
            {
                IfceRef0117 = (IfceRef0012.IfceRef0167)3, IfceRef0126 = (IfceRef0012.IfceRef0182)(-1),
                IfceRef0119 = CardInstance.MissingCard, IfceRef0120 = CardInstance.MissingCard,
                IfceRef0121 = CardInstance.MissingCard, IfceRef0122 = CardInstance.MissingCard,
                IfceRef0123 = CardInstance.MissingCard,
            };
            JacketMaterialService.RegisterLibrary(_access.SongData, _next.Library.Plan, _candidate.JacketOwnership);
        }

        internal void Restore()
        {
            if (_committed) throw new InvalidOperationException("Committed library cannot be restored as pending");
            if (_retirementFailure != null)
                throw new InvalidOperationException("Old runtime resource retirement was incomplete; restart required", _retirementFailure);
            var failures = new List<Exception>();
            if (_published)
            {
                Attempt(PackAssetInstaller.RetireGeneration);
                Attempt(JacketMaterialService.RetireGeneration);
                Attempt(_scores.Restore); Attempt(_navigation.Restore);
                Attempt(_installed.Restore); Attempt(_runtime.Restore);
                // Keep the live authorization table until its latest official rows
                // have been reconciled. Restoring the preparation-time reference
                // blindly could discard a purchase that arrived during loading.
                Il2CppSystem.Object authorization = null;
                bool authorizationReady = false;
                Attempt(() => { authorization = RestoreAvailability(); authorizationReady = true; });
                Attempt(() => _native.Restore("IfceLookup0102"));
                if (authorizationReady) Attempt(() => _native.Write(_access.PackData, "IfceLookup0102", authorization));
                Attempt(() => SongSelectScene.IfceRef0146 = _oldPayload);
                // The old arrays have had their original references restored by
                // retirement; never put destroyed decoded marker objects back.
                Attempt(() => SongLibraryInstaller.RefreshSongDataCaches(_access.SongData));
            }
            if (_resourcesRetired)
                Attempt(() => JacketMaterialService.RegisterLibrary(_access.SongData, _previous.Library.Plan, _oldJackets));
            if (failures.Count != 0) throw new AggregateException("Complete custom publication restoration failed", failures);
            _published = false;
            void Attempt(Action action) { try { action(); } catch (Exception error) { failures.Add(error); } }
        }

        internal void Commit()
        {
            if (!_published || _committed || !ReferenceEquals(CustomSongRuntime.Generations.Active, _previous) ||
                !CustomSongRuntime.Generations.CanPrepare)
                throw new InvalidOperationException("Custom library commit ownership changed");
            // Persist is the last fallible publication action. Resource retirement
            // after this point is cleanup of a committed generation, not rollback.
            _scores.Persist();
            _committed = true;
            CustomSongRuntime.Generations.Commit(_previous, _next);
        }

        private Il2CppSystem.Object PrepareAvailability(PackData data, CustomLibraryPlan oldPlan)
        {
            var oldIds = new HashSet<ushort>();
            foreach (CustomPackPlan pack in oldPlan.Packs)
            {
                PackId id = new() { Value = pack.RuntimePackId };
                if (data.IfceRef0183(ref id))
                    throw new InvalidOperationException("Custom pack appears in protected DLC ownership data");
                oldIds.Add(id.Value);
            }
            var original = _native.Original(data, "IfceLookup0102");
            if (original == null) return null; // Native missing availability entries are allowed.
            var source = new CustomLibraryNativeDictionary(original);
            var next = source.CreateEmpty();
            foreach (var entry in source.ReadEntries(source.Count))
            {
                var id = new PackId();
                unsafe
                {
                    if (sizeof(PackId) != 2 || source.KeyClass != Il2CppClassPointerStore<PackId>.NativeClassPtr ||
                        source.ValueClass != Il2CppClassPointerStore<bool>.NativeClassPtr)
                        throw new InvalidOperationException("Pack availability layout mismatch");
                    id = *(PackId*)IL2CPP.il2cpp_object_unbox(entry.Key.Pointer);
                }
                if (!oldIds.Contains(id.Value)) next.Add(entry.Key, entry.Value);
            }
            return new Il2CppSystem.Object(next.Pointer);
        }

        private unsafe Il2CppSystem.Object RestoreAvailability()
        {
            // The normal native writer always updates this actual current table.
            var state = new CustomLibraryNativeState();
            state.Capture(_access.PackData, "IfceLookup0102");
            var current = state.Original(_access.PackData, "IfceLookup0102");
            var original = _native.Original(_access.PackData, "IfceLookup0102");
            if (current == null) return original;
            var latest = new CustomLibraryNativeDictionary(current);
            var restored = latest.CreateEmpty();
            var currentOwned = new HashSet<ushort>();
            var oldOwned = new HashSet<ushort>();
            foreach (var pack in _next.Library.Plan.Packs) currentOwned.Add(pack.RuntimePackId);
            foreach (var pack in _previous.Library.Plan.Packs) oldOwned.Add(pack.RuntimePackId);
            int previousCount = original == null ? 0 : new CustomLibraryNativeDictionary(original).Count;
            CustomLibraryGenerationStore.CheckMemory(_previous.AccountedBytes, _next.AccountedBytes,
                checked(_candidate.EstimatedBytes + 1024L * (latest.Count + previousCount) + 65536));
            foreach (var entry in latest.ReadEntries(latest.Count))
            {
                if (latest.KeyClass != Il2CppClassPointerStore<PackId>.NativeClassPtr || sizeof(PackId) != 2)
                    throw new InvalidOperationException("Latest authorization key layout mismatch");
                ushort id = ((PackId*)IL2CPP.il2cpp_object_unbox(entry.Key.Pointer))->Value;
                if (!currentOwned.Contains(id) && !oldOwned.Contains(id)) restored.Add(entry.Key, entry.Value);
            }
            if (original != null)
            {
                var old = new CustomLibraryNativeDictionary(original);
                foreach (var entry in old.ReadEntries(old.Count))
                {
                    if (old.KeyClass != latest.KeyClass || old.ValueClass != latest.ValueClass)
                        throw new InvalidOperationException("Authorization owner type changed");
                    ushort id = ((PackId*)IL2CPP.il2cpp_object_unbox(entry.Key.Pointer))->Value;
                    if (oldOwned.Contains(id)) restored.Add(entry.Key, entry.Value);
                }
            }
            return new Il2CppSystem.Object(restored.Pointer);
        }

        private void RequirePrepared()
        {
            if (_disposed || !_prepared) throw new InvalidOperationException("Custom publication preparation is incomplete");
        }
        public void Dispose()
        {
            if (_disposed) return;
            _preparation.Dispose(); _disposed = true;
        }
    }
}
