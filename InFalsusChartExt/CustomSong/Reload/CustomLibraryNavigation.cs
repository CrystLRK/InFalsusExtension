using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game.Data;
#endif

namespace InFalsusChartExt
{
    /// <summary>Rebind only the two navigation fields; never invoke the mutating navigation getter.</summary>
    internal sealed unsafe class CustomLibraryNavigation
    {
#if LAYER_CANVAS
        private readonly SingleFileSaveDataV4 _save;
#else
        private readonly SingleFileSaveDataV2 _save;
#endif
        private readonly IntPtr _generalField, _selectedField, _mapField, _packClass, _songClass;
        private readonly Il2CppSystem.Object _oldMap, _oldSelected, _nextMap, _nextSelected;
        private bool _published;
        internal long EstimatedBytes { get; }
        private readonly CustomLibraryNativeDictionary _originalDictionary;
        private readonly int _originalVersion;

        internal CustomLibraryNavigation(CustomLibraryPlan oldPlan, CustomLibraryPlan nextPlan,
            long activeBytes, long candidateBytes, long otherPreparedBytes)
        {
            _save = CurrentSave();
            _generalField = Field(IL2CPP.il2cpp_object_get_class(_save.Pointer), "GeneralSaveState");
            var general = ReadFieldObject(_save.Pointer, _generalField);
            IntPtr generalClass = IL2CPP.il2cpp_object_get_class(general.Pointer);
            _selectedField = Field(generalClass, "LastSelectedPackId");
            _mapField = Field(generalClass, "PackIdToSelectedSongId");
            _oldMap = ReadFieldObject(general.Pointer, _mapField);
            _oldSelected = ReadFieldObject(general.Pointer, _selectedField);
            var previous = new CustomLibraryNativeDictionary(_oldMap);
            _originalDictionary = previous; _originalVersion = previous.Version;
            _packClass = previous.KeyClass; _songClass = previous.ValueClass;
            RequireIdClass(_packClass, "PackId"); RequireIdClass(_songClass, "SongId");
            if (IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(_selectedField)) != _packClass)
                throw new InvalidOperationException("Navigation selected pack type differs from dictionary key");
            int count = previous.Count;
            var baseline = SongLibraryInstaller.OfficialBaseline.Packs;
            EstimatedBytes = checked(512L * count + 4096 + 64L * baseline.Length);
            CustomLibraryGenerationStore.CheckMemory(activeBytes, candidateBytes, checked(otherPreparedBytes + EstimatedBytes));

            // Current identities, never the candidate's potentially reused numeric slots.
            ushort special = PackId.Invalid.Value;
            var official = new HashSet<ushort>();
            for (int i = 0; i < baseline.Length; ++i)
            {
                var item = baseline[i];
                if (item != null && item.Id.Value != special) official.Add(item.Id.Value);
            }

            var oldPacks = new Dictionary<ushort, CustomPackPlan>();
            var oldSongs = new Dictionary<ushort, CustomSongPlan>();
            var newPacks = new Dictionary<string, CustomPackPlan>(StringComparer.OrdinalIgnoreCase);
            foreach (CustomPackPlan pack in oldPlan.Packs)
            {
                RequireCustomId(pack.RuntimePackId, special, official);
                oldPacks.Add(pack.RuntimePackId, pack);
                foreach (CustomSongPlan song in pack.Songs) oldSongs.Add(song.RuntimeSongId, song);
            }
            foreach (CustomPackPlan pack in nextPlan.Packs)
            {
                RequireCustomId(pack.RuntimePackId, special, official);
                newPacks.Add(pack.Config.Id, pack);
            }
            var next = previous.CreateEmpty();
            foreach (var entry in previous.ReadEntries(count))
            {
                ushort packId = ReadId(entry.Key, _packClass);
                ushort songId = ReadId(entry.Value, _songClass);
                if (!oldPacks.TryGetValue(packId, out CustomPackPlan oldPack))
                {
                    // The game's fallback list is a real navigation key even without a PackInfo.
                    if (!KeepOtherSelection(packId, special, official, oldSongs.ContainsKey(songId))) continue;
                    next.Add(entry.Key, entry.Value);
                    continue;
                }
                if (!newPacks.TryGetValue(oldPack.Config.Id, out CustomPackPlan newPack)) continue;
                ushort selected = SongId.Invalid.Value;
                if (oldSongs.TryGetValue(songId, out CustomSongPlan oldSong))
                    foreach (CustomSongPlan song in newPack.Songs)
                        if (string.Equals(song.Config.Id, oldSong.Config.Id, StringComparison.OrdinalIgnoreCase))
                        { selected = song.RuntimeSongId; break; }
                next.Add(BoxId(_packClass, newPack.RuntimePackId), BoxId(_songClass, selected));
            }
            _nextMap = new Il2CppSystem.Object(next.Pointer);
            ushort last = ReadId(_oldSelected, _packClass);
            if (oldPacks.TryGetValue(last, out CustomPackPlan selectedPack))
                _nextSelected = BoxId(_packClass, newPacks.TryGetValue(selectedPack.Config.Id, out CustomPackPlan replacement)
                    ? replacement.RuntimePackId : PackId.Invalid.Value);
            else _nextSelected = _oldSelected;
            GC.KeepAlive(general);
        }

        private static void RequireCustomId(ushort id, ushort special, HashSet<ushort> official)
        {
            if (id == special || official.Contains(id))
                throw new InvalidOperationException("Custom pack conflicts with a reserved navigation key");
        }

        private static bool KeepOtherSelection(ushort id, ushort special, HashSet<ushort> official, bool customSong)
        {
            if (id == special) return true;
            if (!official.Contains(id)) return false;
            if (customSong)
                throw new InvalidOperationException("Official navigation references a custom song; ownership is ambiguous");
            return true;
        }

        internal void Publish()
        {
            if (_published) throw new InvalidOperationException("Navigation already published");
            if (CurrentSave().Pointer != _save.Pointer)
                throw new InvalidOperationException("Save owner changed while preparing custom reload");
            var current = ReadFieldObject(_save.Pointer, _generalField);
            if (_originalDictionary.Version != _originalVersion ||
                ReadFieldObject(current.Pointer, _mapField).Pointer != _oldMap.Pointer ||
                ReadId(ReadFieldObject(current.Pointer, _selectedField), _packClass) != ReadId(_oldSelected, _packClass))
                throw new InvalidOperationException("Navigation changed while preparing custom reload");
            // Mark before the first write: even a later native field failure must
            // let the enclosing transaction attempt complete restoration.
            _published = true;
            Write(current, _nextMap, _nextSelected);
        }

        internal void Restore()
        {
            if (!_published) return;
            if (CurrentSave().Pointer != _save.Pointer)
                throw new InvalidOperationException("Cannot restore navigation to a different save owner");
            Write(ReadFieldObject(_save.Pointer, _generalField), _oldMap, _oldSelected);
            _published = false;
        }

        private void Write(Il2CppSystem.Object freshGeneral, Il2CppSystem.Object map, Il2CppSystem.Object selected)
        {
            IntPtr pointer = map.Pointer;
            // Only the reference field takes a direct pointer; both value fields below take unboxed buffers.
            IL2CPP.il2cpp_field_set_value(freshGeneral.Pointer, _mapField, (void*)pointer);
            IL2CPP.il2cpp_field_set_value(freshGeneral.Pointer, _selectedField, (void*)IL2CPP.il2cpp_object_unbox(selected.Pointer));
            // Fresh copy preserves every unrelated current GeneralSaveState field.
            // The native metadata setter performs the value/reference write barriers.
            IL2CPP.il2cpp_field_set_value(_save.Pointer, _generalField, (void*)IL2CPP.il2cpp_object_unbox(freshGeneral.Pointer));
            var roundtrip = ReadFieldObject(_save.Pointer, _generalField);
            if (ReadFieldObject(roundtrip.Pointer, _mapField).Pointer != pointer ||
                ReadId(ReadFieldObject(roundtrip.Pointer, _selectedField), _packClass) != ReadId(selected, _packClass))
                throw new InvalidOperationException("Custom navigation publication roundtrip failed");
            GC.KeepAlive(roundtrip); GC.KeepAlive(freshGeneral); GC.KeepAlive(map); GC.KeepAlive(selected); GC.KeepAlive(_save);
        }

#if LAYER_CANVAS
        private static SingleFileSaveDataV4 CurrentSave() => IfceRef0012.IfceRef0043.IfceRef0044?.IfceRef0180?.IfceRef0181
#else
        private static SingleFileSaveDataV2 CurrentSave() => IfceRef0012.IfceRef0043.IfceRef0044?.IfceRef0180?.IfceRef0181
#endif
            ?? throw new InvalidOperationException("Current save owner is unavailable for custom reload");
        private static IntPtr Field(IntPtr type, string name)
        {
            IntPtr field = IL2CPP.il2cpp_class_get_field_from_name(type, name);
            if (field == IntPtr.Zero || (IL2CPP.il2cpp_field_get_flags(field) & 0x10) != 0)
                throw new MissingFieldException("Native navigation field unavailable: " + name);
            return field;
        }
        private static Il2CppSystem.Object ReadFieldObject(IntPtr instance, IntPtr field)
        {
            IntPtr value = IL2CPP.il2cpp_field_get_value_object(field, instance);
            if (value == IntPtr.Zero) throw new InvalidOperationException("Native navigation field is null");
            return new Il2CppSystem.Object(value);
        }
        private static void RequireIdClass(IntPtr type, string name)
        {
            uint alignment = 0;
            if (System.Runtime.InteropServices.Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(type)) != name ||
                !IL2CPP.il2cpp_class_is_valuetype(type) || IL2CPP.il2cpp_class_value_size(type, ref alignment) != 2)
                throw new InvalidOperationException("Native navigation ID layout mismatch");
        }
        private static ushort ReadId(Il2CppSystem.Object value, IntPtr type)
        {
            if (IL2CPP.il2cpp_object_get_class(value.Pointer) != type)
                throw new InvalidOperationException("Native navigation ID type mismatch");
            ushort result = 0;
            IL2CPP.il2cpp_field_get_value(value.Pointer, Field(type, "Value"), &result);
            return result;
        }
        private static Il2CppSystem.Object BoxId(IntPtr type, ushort value)
        {
            IntPtr result = IL2CPP.il2cpp_value_box(type, (IntPtr)(&value));
            if (result == IntPtr.Zero) throw new OutOfMemoryException("Native navigation ID allocation failed");
            return new Il2CppSystem.Object(result);
        }
    }
}
