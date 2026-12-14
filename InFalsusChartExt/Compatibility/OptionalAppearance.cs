using System;
using System.Reflection;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#else
using ifapp.Game;
using ifapp.Game.Scenes;
#endif
using UnityEngine;

namespace InFalsusChartExt;

// Do not import an optional getter into the callers' IL, even behind a guard.
// Each missing accessor disables only the decoration that owns it.
internal static class OptionalAppearance
{
    private static readonly Func<PackSongCardMember,bool> Hidden = Resolve<Func<PackSongCardMember,bool>>(
        typeof(PackSongCardMember),"packHidden",false);
    private static readonly Func<SongTransitionDifficultyButton,Il2CppStructArray<Color>> Read =
        Resolve<Func<SongTransitionDifficultyButton,Il2CppStructArray<Color>>>(typeof(SongTransitionDifficultyButton),"colors",false);
    private static readonly Action<SongTransitionDifficultyButton,Il2CppStructArray<Color>> Write =
        Resolve<Action<SongTransitionDifficultyButton,Il2CppStructArray<Color>>>(typeof(SongTransitionDifficultyButton),"colors",true);

    private static T Resolve<T>(Type owner, string key, bool setter) where T : Delegate
    {
        try
        {
            var name = NativeAbiProfileStore.Selected.String("Appearance", key);
            if (string.IsNullOrWhiteSpace(name)) return null;
            var property = owner.GetProperty(name,BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            return (setter ? property?.SetMethod : property?.GetMethod)?.CreateDelegate<T>();
        }
        catch (Exception error)
        {
            ChartExtMod.Log.Warning("[Appearance] unavailable " + key + ": " + error.Message);
            return null;
        }
    }

    internal static bool IsUnavailable(PackSongCardMember card) => Hidden == null || Hidden(card);
    internal static Il2CppStructArray<Color> ReadColors(SongTransitionDifficultyButton button) =>
        Write == null ? null : Read?.Invoke(button);
    internal static void WriteColors(SongTransitionDifficultyButton button, Il2CppStructArray<Color> colors) =>
        Write?.Invoke(button, colors);
}
