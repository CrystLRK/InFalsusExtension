using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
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
        private sealed class SignedBinding
        {
            internal Material Material;
            internal Shader Original;
            internal int Queue;
            internal bool DepthNormals;
            internal bool? Styled;
        }
        private const string SignedGameAssembly =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string DepthNormalsPass = "DepthNormalsOnly";
        private static readonly Dictionary<long, Area> Areas = new Dictionary<long, Area>();
        private static readonly Dictionary<long, (Material Material, Shader Shader)> Owned = new Dictionary<long, (Material, Shader)>();
        private static readonly Dictionary<long, SignedBinding> Signed = new Dictionary<long, SignedBinding>();
        private static readonly List<long> Expired = new List<long>();
        private static AssetBundle _bundle;
        private static Shader _shader;
        private static Shader _signedShader;
        private static bool _signedAttempted, _signedWarned;
        private static bool _bundleAttempted;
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
                EnsureBundle();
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

        private static void EnsureBundle()
        {
            if (_bundle != null) return;
            if (_bundleAttempted) throw new InvalidOperationException("SkyArea shader bundle unavailable");
            _bundleAttempted = true;
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("IFCE.SkyAreaColor.bundle");
            if (stream == null) throw new FileNotFoundException("Embedded SETCOLOR shader bundle missing");
            var bytes = new byte[checked((int)stream.Length)];
            int read = 0;
            while (read < bytes.Length)
            {
                int count = stream.Read(bytes, read, bytes.Length - read);
                if (count == 0) throw new EndOfStreamException();
                read += count;
            }
            _bundle = AssetBundle.LoadFromMemory(new Il2CppStructArray<byte>(bytes));
            if (_bundle == null) throw new InvalidOperationException("SETCOLOR shader bundle failed to load");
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
        internal static bool TryBindSigned(Material material)
        {
            if (material == null) return false;
            long key = material.Pointer.ToInt64();
            try
            {
                Shader original = material.shader;
                if (!string.Equals(BuildProfile.Current.GameAssemblyHash, SignedGameAssembly, StringComparison.OrdinalIgnoreCase) ||
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ||
                    original == null || original.name != "Shader Graphs/SkyArea" ||
                    !material.HasProperty("_ArchTexture") || !material.HasProperty("_DotTexture") ||
                    !material.HasProperty("_MissingRange") || material.GetShaderPassEnabled("MotionVectors"))
                {
                    ReportSignedFailure("unverified game, graphics API or source material");
                    return false;
                }
                if (!_signedAttempted)
                {
                    _signedAttempted = true;
                    EnsureBundle();
                    _signedShader = _bundle.LoadAsset<Shader>("assets/skyareasigned.shader");
                }
                if (_signedShader == null || !_signedShader.isSupported)
                {
                    ReportSignedFailure("signed shader missing or unsupported");
                    return false;
                }

                var state = new SignedBinding
                {
                    Material = material,
                    Original = original,
                    Queue = material.renderQueue,
                    DepthNormals = material.GetShaderPassEnabled(DepthNormalsPass)
                };
                Signed.Add(key, state);
                material.shader = _signedShader;
                material.renderQueue = state.Queue;
                if (material.FindPass("Universal Forward") < 0 || material.FindPass(DepthNormalsPass) < 0 ||
                    !material.HasProperty("_IFEndpointWindows"))
                    throw new InvalidOperationException("signed shader pass or uniform missing");
                return true;
            }
            catch (Exception error)
            {
                ReportSignedFailure(error.Message);
                RestoreSigned(material);
                return false;
            }
        }

        internal static void ApplySignedStyle(Material material, bool styled, uint rgba, bool glow)
        {
            var state = Signed[material.Pointer.ToInt64()];
            if (state.Styled != styled)
            {
                material.SetFloat("_IFSrcBlendAlpha", (float)(styled ? BlendMode.SrcAlpha : BlendMode.One));
                material.SetShaderPassEnabled(DepthNormalsPass, !styled && state.DepthNormals);
                state.Styled = styled;
            }
            if (styled)
                SetStyle(material, rgba, glow);
            else
            {
                material.SetFloat("_IFSetColor", 0);
                material.SetFloat("_IFFlatColor", 0);
            }
        }

        internal static void RestoreSigned(Material material)
        {
            if (material == null) return;
            long key = material.Pointer.ToInt64();
            if (!Signed.TryGetValue(key, out var state)) return;
            RestoreSignedBinding(state);
            Signed.Remove(key);
        }

        private static void RestoreSignedBinding(SignedBinding state)
        {
            if (state.Material == null || state.Material.shader != _signedShader) return;
            state.Material.shader = state.Original;
            state.Material.renderQueue = state.Queue;
            state.Material.SetShaderPassEnabled(DepthNormalsPass, state.DepthNormals);
        }

        internal static void ReportSignedFailure(string reason)
        {
            if (_signedWarned) return;
            _signedWarned = true;
            ChartExtMod.Log.Error("[ChartExt] Signed SkyArea retained its legacy renderer: " + reason);
        }

        internal static void Reset()
        {
            foreach(var area in Areas.Values)Release(area); Areas.Clear(); Expired.Clear();
            foreach(var entry in Owned.Values)if(entry.Material!=null && entry.Material.shader==_shader)entry.Material.shader=entry.Shader;
            Owned.Clear(); _shader=null;
            foreach (var state in Signed.Values) RestoreSignedBinding(state);
            Signed.Clear();
            _signedShader = null;
            _signedAttempted = false;
            _signedWarned = false;
            _bundleAttempted = false;
            if(_bundle!=null)_bundle.Unload(true);_bundle=null;_attempted=false;_warned=false;_frame=0;
        }
    }
}
