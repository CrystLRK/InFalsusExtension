using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game.Data;
#endif

namespace InFalsusChartExt
{
    /// <summary>Copy-on-write replacements of only the four custom display tables.</summary>
    internal sealed class CustomLibraryTextMappings
    {
        private readonly DynamicStringMapping.StringTypeMapping<PackId> _packs;
        private readonly DynamicStringMapping.StringTypeMapping<SongId> _titles, _artists, _illustrators;
        private readonly Il2CppReferenceArray<DynamicStringMapping.IfceRef0185> _derived;

        internal CustomLibraryTextMappings(DynamicStringMapping source, CustomLibraryPlan oldPlan, CustomLibraryPlan candidate)
        {
            var packs = new System.Collections.Generic.HashSet<ushort>();
            var songs = new System.Collections.Generic.HashSet<ushort>();
            foreach (CustomPackPlan pack in oldPlan.Packs)
            {
                if (!packs.Add(pack.RuntimePackId)) throw new InvalidOperationException("Duplicate old custom pack identity");
                foreach (CustomSongPlan song in pack.Songs)
                    if (!songs.Add(song.RuntimeSongId)) throw new InvalidOperationException("Duplicate old custom song identity");
            }
            _packs = Clone(source.packIdTypeMapping, id => packs.Contains(id.Value));
            _titles = Clone(source.songIdTitleTypeMapping, id => songs.Contains(id.Value));
            _artists = Clone(source.songIdArtistTypeMapping, id => songs.Contains(id.Value));
            _illustrators = Clone(source.jacketIllustratorNameTypeMapping, id => songs.Contains(id.Value));
            if (source.IfceRef0186 == null || source.IfceRef0186.Length != 16)
                throw new InvalidOperationException("Native dynamic text dispatch is not initialized");
            _derived = new Il2CppReferenceArray<DynamicStringMapping.IfceRef0185>(16);
            for (int i = 0; i < 16; i++) _derived[i] = source.IfceRef0186[i];
            // Complete current native dispatch slot order, with only our four
            // replaced tables changed; unrelated table dictionaries stay intact.
            _derived[1] = _titles.Cast<DynamicStringMapping.IfceRef0185>();
            _derived[2] = _artists.Cast<DynamicStringMapping.IfceRef0185>();
            _derived[6] = _packs.Cast<DynamicStringMapping.IfceRef0185>();
            _derived[14] = _illustrators.Cast<DynamicStringMapping.IfceRef0185>();
            var packIds = KnownIds(_packs); var titleIds = KnownIds(_titles);
            var artistIds = KnownIds(_artists); var illustratorIds = KnownIds(_illustrators);
            foreach (CustomPackPlan pack in candidate.Packs)
            {
                AddText(_packs, packIds, new PackId { Value = pack.RuntimePackId }, pack.Titles);
                foreach (CustomSongPlan song in pack.Songs)
                {
                    SongId id = new() { Value = song.RuntimeSongId };
                    AddText(_titles, titleIds, id, song.Titles);
                    AddText(_artists, artistIds, id, song.Composers);
                    AddText(_illustrators, illustratorIds, id, song.Illustrators);
                }
            }
            _packs.IfceRef0052(); _titles.IfceRef0052(); _artists.IfceRef0052(); _illustrators.IfceRef0052();
        }

        internal void Publish(DynamicStringMapping target, CustomLibraryNativeState state)
        {
            state.Write(target, "packIdTypeMapping", _packs);
            state.Write(target, "songIdTitleTypeMapping", _titles);
            state.Write(target, "songIdArtistTypeMapping", _artists);
            state.Write(target, "jacketIllustratorNameTypeMapping", _illustrators);
            state.Write(target, "IfceLookup0103", _derived);
            // Only candidate lists/values are changed. The old mapping objects and
            // their derived dictionaries remain intact for exact restoration.
        }

        private static DynamicStringMapping.StringTypeMapping<T> Clone<T>(
            DynamicStringMapping.StringTypeMapping<T> source, Func<T, bool> owned)
        {
            if (source?.Ids == null || source.IdValues == null || source.Ids.Count != source.IdValues.Count ||
                source.Ids.Count > 100_000 || source.IdStr != null && source.IdStr.Count != 0 && source.IdStr.Count != source.Ids.Count)
                throw new InvalidOperationException("Display mapping lists are inconsistent; refusing partial custom reload");
            var result = new DynamicStringMapping.StringTypeMapping<T>
            {
                Ids = new List<T>(),
                IdValues = new List<DynamicStringMapping.TextMappingValues>(),
                IdStr = source.IdStr == null ? null : new List<string>(),
                Mapping = null,
            };
            int count = source.Ids.Count;
            for (int i = 0; i < count; i++)
            {
                T id = source.Ids[i];
                if (owned(id)) continue;
                DynamicStringMapping.TextMappingValues value = ReadTextValue(source.IdValues, i);
                result.Ids.Add(id);
#if BEPINEX
                BepInExValueTypeListBridge.Add(result.IdValues, value);
#else
                result.IdValues.Add(value);
#endif
                result.IdStr?.Add(source.IdStr.Count == 0 ? value.English : source.IdStr[i]);
            }
            result.IfceRef0052();
            GC.KeepAlive(source);
            return result;
        }

        private static unsafe DynamicStringMapping.TextMappingValues ReadTextValue(
            List<DynamicStringMapping.TextMappingValues> list, int index)
        {
            IntPtr method = IL2CPP.il2cpp_class_get_method_from_name(IL2CPP.il2cpp_object_get_class(list.Pointer), "get_Item", 1);
            if (method == IntPtr.Zero) throw new MissingMethodException("Native text mapping list getter is unavailable");
            IntPtr* arguments = stackalloc IntPtr[1]; arguments[0] = (IntPtr)(&index);
            IntPtr error = IntPtr.Zero;
            IntPtr result = IL2CPP.il2cpp_runtime_invoke(method, list.Pointer, (void**)arguments, ref error);
            Il2CppException.RaiseExceptionIfNecessary(error);
            if (result == IntPtr.Zero || IL2CPP.il2cpp_object_get_class(result) !=
                Il2CppClassPointerStore<DynamicStringMapping.TextMappingValues>.NativeClassPtr)
                throw new InvalidOperationException("Native display mapping value type mismatch");
            // runtime_invoke has already boxed the value. The pointer constructor
            // wraps that exact box; never apply il2cpp_value_box a second time.
            var value = new DynamicStringMapping.TextMappingValues(result);
            GC.KeepAlive(list);
            return value;
        }

        private static System.Collections.Generic.HashSet<T> KnownIds<T>(DynamicStringMapping.StringTypeMapping<T> mapping)
        {
            var result = new System.Collections.Generic.HashSet<T>();
            for (int i = 0; i < mapping.Ids.Count; i++)
                if (!result.Add(mapping.Ids[i])) throw new InvalidOperationException("Duplicate unowned text mapping identity");
            return result;
        }

        // Complete fresh-row copy of DisplayMetadataInstaller's language values
        // and loader-specific insertion. Rebuild each derived map once per table.
        private static void AddText<T>(DynamicStringMapping.StringTypeMapping<T> mapping,
            System.Collections.Generic.HashSet<T> known, T id, string[] languages)
        {
            if (!known.Add(id)) throw new InvalidOperationException("Custom text identity overlaps an unowned row");
            var value = new DynamicStringMapping.TextMappingValues
            {
                SimplifiedChinese = Language(languages, 0), TraditionalChinese = Language(languages, 1),
                English = Language(languages, 2), Japanese = Language(languages, 3), Korean = Language(languages, 4),
            };
            mapping.Ids.Add(id);
#if BEPINEX
            BepInExValueTypeListBridge.Add(mapping.IdValues, value);
#else
            mapping.IdValues.Add(value);
#endif
            mapping.IdStr?.Add(value.English);
        }
        private static string Language(string[] values, int index)
        {
            if (values != null && index >= 0 && index < values.Length && !string.IsNullOrEmpty(values[index])) return values[index];
            if (values != null) foreach (string value in values) if (!string.IsNullOrEmpty(value)) return value;
            return string.Empty;
        }
    }
}
