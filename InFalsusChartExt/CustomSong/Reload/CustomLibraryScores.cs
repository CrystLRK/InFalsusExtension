using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Scores;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game.Data;
#endif

namespace InFalsusChartExt
{
    /// <summary>Private highscore replacement. History and song-info mappings are never replayed.</summary>
    internal sealed unsafe class CustomLibraryScores
    {
        private readonly GameResultsV4 _owner;
        private readonly CustomLibraryNativeState _state = new();
        private readonly IntPtr _updateField;
        private readonly long _oldUpdate;
        private readonly Il2CppSystem.Object _next, _history, _songInfo;
        private readonly CustomScoreDocument _document;
        private readonly CustomScoreRuntime.ReloadBinding _binding;
        private readonly string _digest;
        private readonly long _maximumFileLength;
        private bool _published, _persisted;
        private readonly CustomLibraryNativeDictionary _originalDictionary;
        private readonly int _originalVersion;
        private readonly int _nextVersion;

        internal CustomLibraryScores(CustomLibraryPlan previous, CustomLibraryNativeCandidate candidate,
            long activeBytes, long candidateBytes, long otherPreparedBytes)
        {
            _owner = CustomScoreNativeBridge.FindGameResults()
                ?? throw new InvalidOperationException("Game results are unavailable for custom reload");
            _state.Capture(_owner, "highscores");
            _history = ReadReference("history"); _songInfo = ReadReference("songInfoMapping");
            _updateField = Field("updateId");
            RequireSize(IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(_updateField)), "Int64", 8);
            _oldUpdate = ReadUpdate();
            var source = new CustomLibraryNativeDictionary(_state.Original(_owner, "highscores"));
            _originalDictionary = source; _originalVersion = source.Version;
            RequireSize(source.KeyClass, "GameResultKey", 16);
            RequireSize(source.ValueClass, "GameResultV4", 96);
            if (sizeof(GameResultV4) != 96)
                throw new InvalidOperationException("Managed result layout differs from the native result");
            int count = source.Count;
            _maximumFileLength = CustomScoreFile.ReloadFileLength;
            if (_maximumFileLength < 0 || _maximumFileLength > 32L * 1024 * 1024)
                throw new InvalidOperationException("Custom score storage exceeds the reload allocation budget");
            // Includes copied boxes, dictionary capacity, DTOs and the bounded score file.
            CustomLibraryGenerationStore.CheckMemory(activeBytes, candidateBytes,
                checked(otherPreparedBytes + 2048L * count + 8 * _maximumFileLength + 65536));
            _document = CustomScoreFile.ReadForReload(out _digest, previous.Packs.Count == 0, _maximumFileLength);
            var logical = new Dictionary<string, CustomScoreEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (CustomScoreEntry entry in _document.Entries)
                logical.Add(CustomScoreFile.Key(entry.PackId, entry.SongId, entry.Difficulty), entry);
            var oldSongs = new Dictionary<ushort, CustomSongPlan>();
            foreach (CustomPackPlan pack in previous.Packs)
                foreach (CustomSongPlan song in pack.Songs) oldSongs.Add(song.RuntimeSongId, song);
            var replacement = source.CreateEmpty();
            foreach (var entry in source.ReadEntries(count))
            {
                // runtime_invoke returns an existing box. Wrap it once, never box its header.
                var key = new GameResultKey(entry.Key.Pointer);
                if (!oldSongs.TryGetValue(key.SongId.Value, out CustomSongPlan song) ||
                    !string.Equals(key.BaseName, song.BaseName, StringComparison.Ordinal))
                {
                    replacement.Add(entry.Key, entry.Value);
                    continue;
                }
                GameResultV4 result = *(GameResultV4*)IL2CPP.il2cpp_object_unbox(entry.Value.Pointer);
                if (result.SongId.Value != key.SongId.Value || result.Difficulty != key.Difficulty)
                    throw new InvalidOperationException("Custom highscore key/result identity mismatch");
                string difficulty = CustomScorePlanIndex.DifficultyName(key.Difficulty);
                string identity = CustomScoreFile.Key(song.Pack.Config.Id, song.Config.Id, difficulty);
                if (!logical.TryGetValue(identity, out CustomScoreEntry stored))
                {
                    stored = new CustomScoreEntry { PackId = song.Pack.Config.Id,
                        SongId = song.Config.Id, BaseName = song.BaseName, Difficulty = difficulty };
                    logical.Add(identity, stored); _document.Entries.Add(stored);
                }
                // The ready runtime has already merged the persistent best with the native best.
                stored.Best = CustomScoreNativeBridge.ToRecord(result);
                stored.BaseName = song.BaseName;
            }
            if (!CustomScoreFileValidator.Validate(_document, out string error))
                throw new InvalidOperationException("Custom score reconciliation failed: " + error);
            var songInfos = new Dictionary<ushort, SongInfo>();
            foreach (SongInfo song in candidate.CustomSongs) songInfos.Add(song.Id.Value, song);
            foreach (CustomPackPlan pack in candidate.Plan.Packs)
                foreach (CustomSongPlan song in pack.Songs)
                    foreach (CustomChartPlan chart in song.Charts)
                    {
                        if (!logical.TryGetValue(CustomScorePlanIndex.Key(pack, song, chart), out CustomScoreEntry stored) || stored.Best == null)
                            continue;
                        SongInfo info = songInfos[song.RuntimeSongId];
                        var key = new GameResultKey { BaseName = song.BaseName, SongId = info.Id, Difficulty = chart.Difficulty };
                        GameResultV4 result = CustomScoreNativeBridge.ToNative(stored.Best, info, chart);
                        IntPtr boxed = IL2CPP.il2cpp_value_box(source.ValueClass, (IntPtr)(&result));
                        if (boxed == IntPtr.Zero) throw new OutOfMemoryException("Native score value allocation failed");
                        replacement.Add(new Il2CppSystem.Object(key.Pointer), new Il2CppSystem.Object(boxed));
                        GC.KeepAlive(key); GC.KeepAlive(result);
                    }
            _next = new Il2CppSystem.Object(replacement.Pointer);
            _nextVersion = replacement.Version;
            _binding = new CustomScoreRuntime.ReloadBinding(previous, candidate.Plan, candidate.CustomSongs, _document);
        }

        internal void Publish()
        {
            if (_published || _persisted) throw new InvalidOperationException("Custom scores already published");
            CheckOwner();
            if (_originalDictionary.Version != _originalVersion || ReadUpdate() != _oldUpdate ||
                ReadReference("highscores").Pointer != _state.Original(_owner, "highscores").Pointer)
                throw new InvalidOperationException("Game results changed during reload preparation");
            CustomScoreFile.ReadForReload(out string current, _digest == "MISSING", _maximumFileLength);
            if (!string.Equals(current, _digest, StringComparison.Ordinal))
                throw new InvalidOperationException("Custom scores changed during reload preparation");
            long nextUpdate = checked(_oldUpdate + 1);
            _published = true;
            _state.Write(_owner, "highscores", _next);
            WriteUpdate(nextUpdate);
            _binding.Publish();
            CheckProtected();
        }

        // The enclosing transaction invokes this last, only after the menu is ready.
        internal void Persist()
        {
            if (!_published || _persisted) throw new InvalidOperationException("Custom score commit state is invalid");
            CheckOwner(); CheckProtected();
            CustomScoreFile.SaveForReload(_document, _digest, _maximumFileLength);
            _persisted = true;
        }

        internal void Restore()
        {
            if (!_published) return;
            if (_persisted) throw new InvalidOperationException("Committed scores cannot be rolled back as a pending reload");
            CheckOwner();
            var live = ReadReference("highscores");
            long version = ReadUpdate();
            if (live?.Pointer != _next.Pointer && live?.Pointer != _state.Original(_owner, "highscores").Pointer ||
                version != _oldUpdate && version != checked(_oldUpdate + 1) ||
                live?.Pointer == _next.Pointer && new CustomLibraryNativeDictionary(live).Version != _nextVersion)
                throw new InvalidOperationException("Game results changed after custom publication; refusing to overwrite newer progress");
            var failures = new List<Exception>();
            try { _state.Restore(); } catch (Exception error) { failures.Add(error); }
            try { WriteUpdate(_oldUpdate); } catch (Exception error) { failures.Add(error); }
            try { _binding.Restore(); } catch (Exception error) { failures.Add(error); }
            try { CheckProtected(); } catch (Exception error) { failures.Add(error); }
            if (failures.Count != 0) throw new AggregateException("Custom score restoration failed", failures);
            _published = false;
        }

        private void CheckOwner()
        {
            if (CustomScoreNativeBridge.FindGameResults()?.Pointer != _owner.Pointer)
                throw new InvalidOperationException("Game result owner changed during custom reload");
        }
        private void CheckProtected()
        {
            if (ReadReference("history")?.Pointer != _history?.Pointer ||
                ReadReference("songInfoMapping")?.Pointer != _songInfo?.Pointer)
                throw new InvalidOperationException("Protected result containers changed during custom reload");
        }
        private IntPtr Field(string name)
        {
            IntPtr field = IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(_owner.Pointer), name);
            if (field == IntPtr.Zero || (IL2CPP.il2cpp_field_get_flags(field) & 0x10) != 0)
                throw new MissingFieldException("Native result field unavailable: " + name);
            return field;
        }
        private Il2CppSystem.Object ReadReference(string name)
        {
            IntPtr field = Field(name), type = IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(field));
            if (IL2CPP.il2cpp_class_is_valuetype(type)) throw new InvalidOperationException("Expected result reference field");
            IntPtr pointer = IntPtr.Zero;
            IL2CPP.il2cpp_field_get_value(_owner.Pointer, field, &pointer);
            return pointer == IntPtr.Zero ? null : new Il2CppSystem.Object(pointer);
        }
        private long ReadUpdate()
        {
            long value = 0; IL2CPP.il2cpp_field_get_value(_owner.Pointer, _updateField, &value); return value;
        }
        private void WriteUpdate(long value)
        {
            IL2CPP.il2cpp_field_set_value(_owner.Pointer, _updateField, &value);
            if (ReadUpdate() != value) throw new InvalidOperationException("Result version write did not roundtrip");
            GC.KeepAlive(_owner);
        }
        private static void RequireSize(IntPtr type, string name, int size)
        {
            uint alignment = 0;
            if (type == IntPtr.Zero || Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(type)) != name ||
                !IL2CPP.il2cpp_class_is_valuetype(type) || IL2CPP.il2cpp_class_value_size(type, ref alignment) != size)
                throw new InvalidOperationException("Native custom score layout mismatch: " + name);
        }
    }
}
