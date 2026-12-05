using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace InFalsusChartExt
{
    // Owns only explicitly SETCOLOR-targeted material replacements. Native
    // geometry, uniform updates, shadow, pool membership and judgement remain native.
    internal static class SkyColorMaterials
    {
        private sealed class Body
        { internal MeshRenderer Renderer; internal Material Original, Target; }
        private sealed class Area
        { internal long Note; internal int Frame; internal readonly List<Body> Bodies = new List<Body>(); }
        private static readonly Dictionary<long, Area> Areas = new Dictionary<long, Area>();
        private static readonly Dictionary<long, (Material Material, Shader Shader)> Owned = new Dictionary<long, (Material, Shader)>();
        private static readonly List<long> Expired = new List<long>();
        private static AssetBundle _bundle;
        private static Shader _shader;
        private static bool _attempted, _warned;
        private static int _frame;
        internal static void BeginFrame() { _frame++; }

        internal static bool Prepare() => Ensure();

        private static bool Ensure()
        {
            if (_shader != null && _shader.isSupported) return true;
            if (_attempted) return false;
            _attempted = true;
            try
            {
                using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("IFCE.SkyAreaColor.bundle");
                if (stream == null) throw new FileNotFoundException("Embedded SETCOLOR shader bundle missing");
                var bytes = new byte[checked((int)stream.Length)];
                int read = 0; while (read < bytes.Length) { int count = stream.Read(bytes, read, bytes.Length-read); if (count == 0) throw new EndOfStreamException(); read += count; }
                _bundle = AssetBundle.LoadFromMemory(new Il2CppStructArray<byte>(bytes));
                if (_bundle == null) throw new InvalidOperationException("SETCOLOR shader bundle failed to load");
                _shader = _bundle.LoadAsset<Shader>("assets/ifceskyareacolor.shader");
                if (_shader == null) throw new InvalidOperationException("SETCOLOR shader asset was not found in bundle");
                if (!_shader.isSupported) throw new InvalidOperationException("SETCOLOR shader is not supported by this GPU");
                return true;
            }
            catch (Exception error)
            {
                if (!_warned) { _warned = true; ChartExtMod.Log.Error("[ChartExt] SETCOLOR glow/alpha material unavailable: " + error); }
                return false;
            }
        }
        private static void SetStyle(Material material, uint rgba, bool glow)
        {
            material.SetFloat("_IFSetColor",1); material.SetFloat("_IFFlatColor",glow?0:1);
            var color = material.GetColor("_Color"); color.a = (rgba & 255)/255f; material.SetColor("_Color",color);
        }
        internal static void ApplyNative(long note, Il2Cppifapp.Game.Scenes.Game.SkySafeArea native, uint rgba, bool glow)
        {
            if (!Ensure()) return;
            long key = native.Pointer.ToInt64();
            if (Areas.TryGetValue(key,out var area) && area.Note != note) { Release(area); Areas.Remove(key); area = null; }
            if (area == null)
            {
                area = new Area { Note=note }; Areas[key]=area;
                foreach (var renderer in native.gameObject.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var source = renderer.sharedMaterial;
                    if (source == null || !source.HasProperty("_ArchTexture") || !source.HasProperty("_DotTexture") || !source.HasProperty("_MissingRange")) continue;
                    var target = new Material(source) { name="IFCE_SETColorMaterial", shader=_shader, renderQueue=source.renderQueue };
                    area.Bodies.Add(new Body { Renderer=renderer, Original=source, Target=target });
                    renderer.sharedMaterial=target;
                }
            }
            area.Frame=_frame;
            foreach (var body in area.Bodies)
            {
                if (body.Renderer == null || body.Original == null || body.Target == null) continue;
                // Native _KZ retains its own material handle. Consume its CURRENT
                // uniforms, not a frozen clone from the first colored frame.
                body.Target.CopyPropertiesFromMaterial(body.Original);
                SetStyle(body.Target,rgba,glow);
                if (body.Renderer.sharedMaterial != body.Target) body.Renderer.sharedMaterial=body.Target;
            }
        }
        internal static void EndFrame()
        {
            Expired.Clear(); foreach(var pair in Areas) if(pair.Value.Frame!=_frame) Expired.Add(pair.Key);
            foreach(long key in Expired) { Release(Areas[key]); Areas.Remove(key); }
        }
        private static void Release(Area area)
        {
            foreach(var body in area.Bodies)
            {
                try { if(body.Renderer!=null && body.Renderer.sharedMaterial==body.Target) body.Renderer.sharedMaterial=body.Original; }
                finally { if(body.Target!=null) UnityEngine.Object.Destroy(body.Target); }
            }
            area.Bodies.Clear();
        }
        internal static void ApplyOwned(Material material,uint rgba,bool glow)
        {
            if(material==null||!Ensure()) return;
            long key=material.Pointer.ToInt64();
            if(!Owned.ContainsKey(key)) Owned[key]=(material,material.shader);
            material.shader=_shader; SetStyle(material,rgba,glow);
        }
        internal static void RestoreOwned(Material material)
        {
            if(material==null)return;
            long key=material.Pointer.ToInt64(); if(!Owned.TryGetValue(key,out var entry))return;
            if(material.shader==_shader)material.shader=entry.Shader; Owned.Remove(key);
        }
        internal static void Reset()
        {
            foreach(var area in Areas.Values)Release(area); Areas.Clear(); Expired.Clear();
            foreach(var entry in Owned.Values)if(entry.Material!=null && entry.Material.shader==_shader)entry.Material.shader=entry.Shader;
            Owned.Clear(); _shader=null;
            if(_bundle!=null)_bundle.Unload(true);_bundle=null;_attempted=false;_warned=false;_frame=0;
        }
    }
}
