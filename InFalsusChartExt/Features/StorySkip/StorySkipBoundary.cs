using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.NovelEngine;
using Il2Cppifapp.Game.NovelEngine.Command;
#else
using ifapp.Game.Scenes;
using ifapp.Game.NovelEngine;
using ifapp.Game.NovelEngine.Command;
#endif

namespace InFalsusChartExt;

// A limit is exclusive. The engine consumes it on its own next update and
// resumes normal processing, including the end-of-story coroutine.
internal static class StorySkipBoundary
{
    internal static bool Submit(StoryScene scene, StoryState state)
    {
        if (state == null || state.HasChoiceLayerOpen || scene.IfceRef0391 || scene.IfceRef0392 ||
            scene.IfceRef0390 > 0) return false;
        var memory = scene.IfceRef0388;
        int next = scene.IfceRef0389;
        int start = memory._index, count = memory._length;
        if (count <= 0 || (uint)next > (uint)count || start < 0 ||
            (next == count && !state.HasAnyOngoingCommands())) return false;

        // Read only the actual slice. Memory<T>.Span cannot cross the interop boundary.
        var storage = memory._object;
        if (storage == null || IL2CPP.il2cpp_class_get_element_class(
                IL2CPP.il2cpp_object_get_class(storage.Pointer)) != Il2CppClassPointerStore<IStoryCommand>.NativeClassPtr)
            throw new InvalidOperationException("Unexpected story command storage");
        var commands = new Il2CppReferenceArray<IStoryCommand>(storage.Pointer);
        if (start > commands.Length || count > commands.Length - start)
            throw new InvalidOperationException("Invalid story command range");

        // The processor slices the entire block even when only the first command
        // runs. Never pass a prefix cutting through a block containing a choice.
        int end = count;
        for (int i = next; i < count; i++)
        {
            var command = commands[start + i] ?? throw new InvalidOperationException("Missing story command");
            if (command.TryCast<StoryChoiceLayerCommand>() != null)
            {
                end = i;
                break;
            }
        }
        if (end < count)
        {
            for (int i = end - 1; i >= 0; i--)
            {
                var block = commands[start + i].TryCast<StoryBlockCommand>();
                if (block == null) continue;
                if (!ValidBlock(block, count)) return false;
                if (block.StartIndex + block.Length > end) end = i;
            }
        }
        var active = state.OngoingBlockCommands;
        for (int i = 0; i < active.Count; i++)
        {
            var block = active[i];
            if (!ValidBlock(block, end)) return false;
            for (int j = block.StartIndex; j < block.StartIndex + block.Length; ++j)
                if (commands[start + j].TryCast<StoryChoiceLayerCommand>() != null) return false;
        }
        if (end <= 0 || end < next || scene.IfceRef0387?.Pointer != state.Pointer ||
            scene.IfceRef0389 != next || state.HasChoiceLayerOpen) return false;
        scene.IfceRef0390 = end;
        ChartExtMod.Log.Msg($"[StorySkip] requested {next}..{end} of {count}");
        return true;
    }

    private static bool ValidBlock(StoryBlockCommand block, int size) =>
        block != null && block.StartIndex >= 0 && block.StartIndex <= size &&
        block.Length >= 0 && block.Length <= size - block.StartIndex;
}
