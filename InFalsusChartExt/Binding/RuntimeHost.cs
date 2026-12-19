using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace InFalsusChartExt.Binding;

internal static class ChartExtMod
{
    internal static Assembly Runtime { get; private set; }
    private static Action update, late, gui, quit, dispose;
    private static Action<int,string> loaded, unloaded;
    private static Action<bool> focus;
    internal static void Tick() => update?.Invoke();
    internal static void LateTick() => late?.Invoke();
    internal static void OnGUI() => gui?.Invoke();
    internal static void OnApplicationQuit() => quit?.Invoke();
    internal static void OnSceneLoaded(int index,string name) => loaded?.Invoke(index,name);
    internal static void OnSceneUnloaded(int index,string name) => unloaded?.Invoke(index,name);
    internal static void OnApplicationFocus(bool value) => focus?.Invoke(value);

    internal static void Bind(Type host, string root, string directory, object logger, object config)
    {
        if (Runtime != null) throw new InvalidOperationException("Duplicate template binding");
        var watch = Stopwatch.StartNew();
#if MELONLOADER
        const string loader = "Melon";
        var wrappers = Path.Combine(root,"MelonLoader","Il2CppAssemblies");
#else
        const string loader = "BepInEx";
        var wrappers = Path.Combine(root,"BepInEx","interop");
#endif
        var snapshot = ProfileSnapshot.Select(root);
        var table = snapshot.Config.GetProperty("bindings").GetProperty(loader)
            .Deserialize<Dictionary<string,string>>();
        string resource = ProfileSnapshot.Template(snapshot.Config);
        using var source = host.Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidDataException("Runtime template missing");
        using var image = new MemoryStream(Projection.Apply(source,table,false,wrappers));
        var runtime = AssemblyLoadContext.GetLoadContext(host.Assembly).LoadFromStream(image);
        var entry = runtime.GetType("InFalsusChartExt.ChartExtMod", true);
        T Call<T>(string name) where T:Delegate =>
            entry.GetMethod(name,BindingFlags.NonPublic | BindingFlags.Static).CreateDelegate<T>();
        var start = Call<Action<Type,string,string,object,object,string,string,byte[]>>("Start");
        update = Call<Action>("Tick");
        late = Call<Action>("LateTick");
        gui = Call<Action>("OnGUI");
        quit = Call<Action>("OnApplicationQuit");
        loaded = Call<Action<int,string>>("OnSceneLoaded");
        unloaded = Call<Action<int,string>>("OnSceneUnloaded");
        focus = Call<Action<bool>>("OnApplicationFocus");
        var close = Call<Action>("Dispose");
        Runtime = runtime;
        string message = $"[ChartExt] {snapshot.Id} bound {table.Count} symbols in {watch.ElapsedMilliseconds} ms";
#if MELONLOADER
        ((MelonLoader.MelonLogger.Instance)logger).Msg(message);
#else
        ((BepInEx.Logging.ManualLogSource)logger).LogInfo(message);
#endif
        dispose = close;
        try { start(host,root,directory,logger,config,snapshot.Game,snapshot.Metadata,snapshot.Body); }
        catch
        {
            try { Dispose(); } catch { }
            throw;
        }
    }

    internal static void Dispose()
    {
        var close = dispose;
        update = late = gui = quit = dispose = null;
        loaded = unloaded = null;
        focus = null;
        close?.Invoke();
    }
}
