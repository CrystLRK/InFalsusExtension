using InFalsusChartExt.CustomSong.Discovery;
#if MELONLOADER
using Il2CppStr;
#elif BEPINEX
using Str;
#endif

namespace InFalsusChartExt
{
    internal static class ExtensionLocalization
    {
        internal enum Key
        {
            LoadingChartDesigner,
        }

        // Locale order is shared with authored multilingual chart metadata.
        private static readonly string[] LoadingChartDesigner =
        {
            "谱面设计", "譜師", "Chart Designer", "譜面制作者", "채보 제작자",
        };

        internal static int CurrentLanguage => CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());

        internal static string Get(Key key, int language) => key switch
        {
            Key.LoadingChartDesigner => CustomSongSchema.Language(LoadingChartDesigner, language),
            _ => string.Empty,
        };
    }
}
