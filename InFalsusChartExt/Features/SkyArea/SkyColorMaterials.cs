using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Bindings;
using Il2CppInterop.Runtime;

namespace InFalsusChartExt
{
    // Owns signed replacements for chart-owned SkyArea material clones.
    internal static class SkyColorMaterials
    {
        private sealed class Body
        { internal MeshRenderer Renderer; internal Material Original, Target; }
        private sealed class Area
        { internal long Note; internal int Frame; internal readonly List<Body> Bodies = new List<Body>(); }
        private sealed class SignedBinding
        {
            internal Material Material;
            internal EntityId EntityId;
            internal Shader Original;
            internal int Queue;
            internal bool DepthNormals;
            internal bool? Styled;
            internal float GroupAlpha = 1f;
            internal bool Restoring;
        }
        // The shadow and bracket shaders already blend these tint alphas in
        // Forward. Capture the unfaded color once from the owned material.
        internal sealed class OwnedGroupAlphaLayer
        {
            private readonly MeshRenderer _renderer;
            private readonly Material _material;
            private readonly Shader _shader;
            private readonly string _property;
            private readonly Color _baseColor;
            private float _factor = 1f;

            internal OwnedGroupAlphaLayer(MeshRenderer renderer, Material material, string property)
            {
                _renderer = renderer;
                _material = material;
                _shader = material.shader;
                _property = property;
                _baseColor = material.GetColor(property);
            }

            internal bool TryApply(float factor)
            {
                if (_factor == 1f && factor == 1f) return true;
                try
                {
                    if (_renderer == null || _material == null ||
                        _renderer.sharedMaterial != _material || _material.shader != _shader ||
                        _renderer.HasPropertyBlock())
                        return false;
                    if (_factor != factor)
                    {
                        Color color = _baseColor;
                        color.a *= factor;
                        _material.SetColor(_property, color);
                        _factor = factor;
                    }
                    return true;
                }
                catch (Exception error)
                {
                    ReportSignedFailure(SignedStage.MaterialParameters, error);
                    return false;
                }
            }
        }

        internal static OwnedGroupAlphaLayer TryBindOwnedGroupAlphaLayer(
            MeshRenderer[] renderers, List<Material> ownedMaterials, bool shadow)
        {
            if (renderers == null || renderers.Length != 1) return null;
            try
            {
                MeshRenderer renderer = renderers[0];
                if (renderer == null || renderer.HasPropertyBlock()) return null;
                var slots = renderer.sharedMaterials;
                if (slots == null || slots.Length != 1) return null;
                Material material = null;
                foreach (Material clone in ownedMaterials)
                {
                    if (clone != slots[0]) continue;
                    material = clone;
                    break;
                }
                if (material == null || material.shader == null) return null;

                string property = shadow ? "_Color" : "_BaseColor";
                if (!material.HasProperty(property)) return null;
                if (shadow)
                {
                    if (material.shader.name != "Unlit/StenciledUnlitSprite" ||
                        material.renderQueue != 3006 || material.passCount != 1 ||
                        material.GetFloat("_Stencil") != 0f || material.GetFloat("_ZTest") != 4f)
                        return null;
                }
                else if (material.shader.name != "Universal Render Pipeline/Unlit" ||
                    material.renderQueue != 3012 || material.passCount != 4 ||
                    !material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") ||
                    material.GetFloat("_Surface") != 1f || material.GetFloat("_ZWrite") != 0f ||
                    material.GetFloat("_SrcBlend") != (float)BlendMode.SrcAlpha ||
                    material.GetFloat("_DstBlend") != (float)BlendMode.OneMinusSrcAlpha ||
                    material.GetFloat("_SrcBlendAlpha") != (float)BlendMode.One ||
                    material.GetFloat("_DstBlendAlpha") != (float)BlendMode.OneMinusSrcAlpha)
                {
                    return null;
                }
                return new OwnedGroupAlphaLayer(renderer, material, property);
            }
            catch (Exception error)
            {
                ReportSignedFailure(SignedStage.MaterialParameters, error);
                return null;
            }
        }

        private const string SignedGameAssembly =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string DepthNormalsPass = "DepthNormalsOnly";
        private const string GroupAlphaProperty = "_IFGroupAlpha";
        private const string SignedAsset = "assets/skyareasigned.shader";
        private const string MemoryICall = "UnityEngine.AssetBundle::LoadFromMemory_Internal_Injected";
        private const string NamedICall = "UnityEngine.AssetBundle::LoadAsset_Internal_Injected";

        internal enum SignedStage
        {
            SourceMaterial, ResourceBytes, MemoryICall, MemoryDescriptor, BundleUnmarshal,
            NamedICall, NamedArguments, NamedDescriptor, ShaderUnmarshal, ShaderType,
            ShaderValidation, MaterialBinding, MeshLayout, MaterialParameters, Cleanup
        }
        private static readonly Dictionary<long, Area> Areas = new Dictionary<long, Area>();
        private static readonly Dictionary<long, (Material Material, Shader Shader)> Owned = new Dictionary<long, (Material, Shader)>();
        private static readonly Dictionary<long, SignedBinding> Signed = new Dictionary<long, SignedBinding>();
        private static readonly List<long> Expired = new List<long>();
        private static AssetBundle _bundle;
        private static Shader _shader;
        private static Shader _signedShader;
        private static bool _signedAttempted, _signedRejected, _closing, _unloadAttempted;
        private static int _logGeneration = -1;
        private static ulong _reportedFailures;
        private static bool _reportedSuccess, _legacyWarned;
        private static int _frame;
        internal static void BeginFrame() { _frame++; }

        internal static bool Prepare() => Ensure();

        private static bool Ensure()
        {
            // The fixed embedded legacy asset has no Forward pass. Keep this gate
            // ahead of resource lookup, even when signed has already loaded the bundle.
            ResetDiagnosticsForGeneration();
            if (!_legacyWarned)
            {
                _legacyWarned = true;
                ChartExtMod.Log.Warning($"[ChartExt] SkyArea generation={_logGeneration} asset=assets/ifceskyareacolor.shader stage=LegacyForwardUnavailable");
            }
            return false;
        }

        private static unsafe void EnsureBundle(ref SignedStage stage)
        {
            stage = SignedStage.ResourceBytes;
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("IFCE.SkyAreaColor.bundle");
            if (stream == null) throw new FileNotFoundException("Embedded SkyArea shader bundle missing");
            var bytes = new byte[checked((int)stream.Length)];
            if (bytes.Length == 0) throw new InvalidDataException("Embedded SkyArea shader bundle is empty");
            int read = 0;
            while (read < bytes.Length)
            {
                int count = stream.Read(bytes, read, bytes.Length - read);
                if (count == 0) throw new EndOfStreamException();
                read += count;
            }

            fixed (byte* begin = bytes)
            {
                stage = SignedStage.MemoryDescriptor;
                var binary = DescribeSpan(begin, bytes.Length);
                stage = SignedStage.MemoryICall;
                IntPtr handle = AssetBundle.LoadFromMemory_Internal_Injected(ref binary, 0);
                stage = SignedStage.BundleUnmarshal;
                if (handle == IntPtr.Zero) throw new InvalidDataException("Bundle ICall returned a zero handle");
                var bundle = Unmarshal.UnmarshalUnityObject<AssetBundle>(handle);
                if (bundle == null) throw new InvalidDataException("Bundle handle did not resolve to a live AssetBundle");
                _bundle = bundle;
            }
        }

        private static unsafe void ReadSignedShader(ref SignedStage stage)
        {
            stage = SignedStage.MemoryICall;
            RequireICall(MemoryICall);
            stage = SignedStage.NamedICall;
            RequireICall(NamedICall);
            EnsureBundle(ref stage);

            stage = SignedStage.NamedArguments;
            IntPtr nativeBundle = UnityEngine.Object.MarshalledUnityObject.MarshalNotNull<AssetBundle>(_bundle);
            if (nativeBundle == IntPtr.Zero) throw new InvalidDataException("Bundle marshaller returned a zero self pointer");
            var shaderType = Il2CppSystem.Type.GetTypeFromHandle(RuntimeReflectionHelper.GetRuntimeTypeHandle<Shader>());
            if (shaderType == null) throw new InvalidDataException("Shader IL2CPP type is unavailable");

            string assetName = SignedAsset;
            UnityEngine.Object asset;
            fixed (char* begin = assetName)
            {
                stage = SignedStage.NamedDescriptor;
                var name = DescribeSpan(begin, assetName.Length);
                stage = SignedStage.NamedICall;
                IntPtr handle = AssetBundle.LoadAsset_Internal_Injected(nativeBundle, ref name, shaderType);
                stage = SignedStage.ShaderUnmarshal;
                if (handle == IntPtr.Zero) throw new InvalidDataException("Shader ICall returned a zero handle");
                asset = Unmarshal.UnmarshalUnityObject<UnityEngine.Object>(handle);
                if (asset == null) throw new InvalidDataException("Shader handle did not resolve to a live object");
            }

            stage = SignedStage.ShaderType;
            var shader = asset.TryCast<Shader>();
            if (shader == null) throw new InvalidDataException("Named asset is not a Shader");
            stage = SignedStage.ShaderValidation;
            if (shader.name != "IFCE/SkyAreaSigned") throw new InvalidDataException("Unexpected signed Shader name");
            if (!shader.isSupported) throw new InvalidOperationException("Signed Shader is unsupported");
            _signedShader = shader;
        }

        private static void RequireICall(string name)
        {
            if (IL2CPP.il2cpp_resolve_icall(name) == IntPtr.Zero)
                throw new MissingMethodException(name);
        }

        private static unsafe ManagedSpanWrapper DescribeSpan(void* begin, int length)
        {
            var span = new ManagedSpanWrapper(begin, length);
            if (span.begin != (IntPtr)begin || span.length != length)
                throw new InvalidDataException("Unity span descriptor does not match the pinned buffer");
            return span;
        }

        private static void SetStyle(Material material, uint rgba, bool glow)
        {
            material.SetFloat("_IFSetColor",1); material.SetFloat("_IFFlatColor",glow?0:1);
            var color = material.GetColor("_Color");
            color.a = (rgba & 255) / 255f;
            material.SetColor("_Color", color);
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
        internal static bool TryBindSigned(Material material, out bool restorePending)
        {
            restorePending = false;
            SignedStage stage = SignedStage.SourceMaterial;
            long key = 0;
            SignedBinding registered = null;
            try
            {
                if (_closing)
                {
                    stage = SignedStage.Cleanup;
                    throw new InvalidOperationException("Prior SkyArea bundle has pending cleanup");
                }
                if (material == null) return false;
                key = material.Pointer.ToInt64();
                Shader original = material.shader;
                if (!string.Equals(BuildProfile.Current.GameAssemblyHash, SignedGameAssembly, StringComparison.OrdinalIgnoreCase) ||
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ||
                    original == null || original.name != "Shader Graphs/SkyArea" ||
                    !material.HasProperty("_ArchTexture") || !material.HasProperty("_DotTexture") ||
                    !material.HasProperty("_MissingRange") || material.GetShaderPassEnabled("MotionVectors"))
                    throw new InvalidOperationException("Unverified game, graphics API or source material");

                if (!_signedAttempted)
                {
                    _signedAttempted = true;
                    ReadSignedShader(ref stage);
                }
                if (_signedRejected || _signedShader == null) return false;

                stage = SignedStage.MaterialBinding;
                var state = new SignedBinding
                {
                    Material = material,
                    EntityId = material.GetEntityId(),
                    Original = original,
                    Queue = material.renderQueue,
                    DepthNormals = material.GetShaderPassEnabled(DepthNormalsPass)
                };
                Signed.Add(key, state);
                registered = state;
                material.shader = _signedShader;
                if (material.shader != _signedShader) throw new InvalidOperationException("Signed Shader assignment failed");
                material.renderQueue = state.Queue;
                stage = SignedStage.ShaderValidation;
                if (material.FindPass("Universal Forward") < 0 || material.FindPass(DepthNormalsPass) < 0 ||
                    !material.HasProperty("_IFEndpointWindows") || !material.HasProperty(GroupAlphaProperty))
                {
                    // No further material may bind this asset during this chart.
                    _signedRejected = true;
                    throw new InvalidDataException("Signed Shader pass or uniform missing");
                }
                return true;
            }
            catch (Exception error)
            {
                ReportSignedFailure(stage, error);
                if (registered != null) restorePending = !TryRestoreSignedBinding(key, registered);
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

        internal static void ApplySignedGroupAlpha(Material material, float opacity)
        {
            var state = Signed[material.Pointer.ToInt64()];
            if (state.GroupAlpha == opacity)
                return;

            // _Color.a also participates in the fill and edge color. Fade the
            // final fragment instead so the current style keeps its own inputs.
            material.SetFloat(GroupAlphaProperty, opacity);
            state.GroupAlpha = opacity;
        }

        internal static bool RestoreSigned(Material material)
        {
            try
            {
                if (material == null) return true;
                long key = material.Pointer.ToInt64();
                return !Signed.TryGetValue(key, out var state) || TryRestoreSignedBinding(key, state);
            }
            catch (Exception error)
            {
                ReportSignedFailure(SignedStage.Cleanup, error);
                return false;
            }
        }

        private static bool TryRestoreSignedBinding(long key, SignedBinding state)
        {
            try
            {
                // Query the native identity before touching a wrapper that may
                // outlive its Unity object (or whose GC handle is already gone).
                if (UnityEngine.Object.DoesObjectWithInstanceIDExist(state.EntityId))
                {
                    Material material = state.Material;
                    Shader current = material.shader;
                    if (current == _signedShader || (state.Restoring && current == state.Original))
                    {
                        state.Restoring = true;
                        material.shader = state.Original;
                        if (material.shader != state.Original) throw new InvalidOperationException("Source Shader restore failed");
                        material.renderQueue = state.Queue;
                        material.SetShaderPassEnabled(DepthNormalsPass, state.DepthNormals);
                    }
                }
                Signed.Remove(key);
                return true;
            }
            catch (Exception error)
            {
                ReportSignedFailure(SignedStage.Cleanup, error);
                return false;
            }
        }

        private static void ResetDiagnosticsForGeneration()
        {
            int generation = ChartExtState.ChartGeneration;
            if (_logGeneration == generation) return;
            _logGeneration = generation;
            _reportedFailures = 0;
            _reportedSuccess = false;
            _legacyWarned = false;
        }

        internal static void ReportSignedFailure(SignedStage stage, Exception error)
        {
            ResetDiagnosticsForGeneration();
            ulong flag = 1UL << (int)stage;
            if ((_reportedFailures & flag) != 0) return;
            _reportedFailures |= flag;
            ChartExtMod.Log.Error($"[ChartExt] Signed SkyArea generation={_logGeneration} asset={SignedAsset} stage={stage}: {error}");
        }

        internal static void ReportSignedSubmitted()
        {
            ResetDiagnosticsForGeneration();
            if (_reportedSuccess) return;
            _reportedSuccess = true;
            ChartExtMod.Log.Msg($"[ChartExt] Signed SkyArea generation={_logGeneration} asset={SignedAsset} submitted");
        }

        internal static void Reset()
        {
            foreach(var area in Areas.Values) Release(area);
            Areas.Clear();
            foreach(var entry in Owned.Values)
                if(entry.Material!=null && entry.Material.shader==_shader) entry.Material.shader=entry.Shader;
            Owned.Clear();
            _shader = null;
            _frame = 0;

            _closing = true;
            Expired.Clear();
            Expired.AddRange(Signed.Keys);
            foreach (long key in Expired)
                TryRestoreSignedBinding(key, Signed[key]);
            Expired.Clear();
            if (Signed.Count != 0) return;

            try
            {
                if (_bundle != null)
                {
                    // An exception from Unload leaves ownership uncertain.
                    if (_unloadAttempted) return;
                    _unloadAttempted = true;
                    _bundle.Unload(true);
                }
            }
            catch (Exception error)
            {
                ReportSignedFailure(SignedStage.Cleanup, error);
                return;
            }

            _bundle = null;
            _signedShader = null;
            _signedAttempted = false;
            _signedRejected = false;
            _unloadAttempted = false;
            _closing = false;
        }
    }
}
