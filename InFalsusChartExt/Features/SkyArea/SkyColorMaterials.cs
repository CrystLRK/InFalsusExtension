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
    // SETCOLOR body materials only. Normal UV and signed layouts share one bundle.
    internal static class SkyColorMaterials
    {
        private sealed class Area
        {
            internal long Note;
            internal int Frame;
            internal MeshRenderer Renderer;
            internal Material Original, Target;
        }
        private sealed class BodyBinding
        {
            internal Material Material;
            internal EntityId EntityId;
            internal Shader Original;
            internal int Queue;
            internal bool DepthNormals;
            internal bool? Styled;
            internal bool Restoring;
        }
        private const string DepthNormalsPass = "DepthNormalsOnly";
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
        private static readonly Dictionary<long, BodyBinding> Owned = new();
        private static readonly Dictionary<long, BodyBinding> Signed = new Dictionary<long, BodyBinding>();
        private static readonly List<long> Expired = new List<long>();
        private static AssetBundle _bundle;
        private static Shader _shader;
        private static Shader _signedShader;
        private static bool _signedAttempted, _signedRejected, _closing, _unloadAttempted;
        private static int _logGeneration = -1;
        private static ulong _reportedFailures;
        private static bool _reportedSuccess, _flatWarned, _flatAttempted, _flatRejected;
        private static int _frame;
        internal static bool HasNative => Areas.Count != 0;
        internal static void BeginFrame() { _frame++; }

        internal static bool Prepare()
        {
            if (_closing || _flatRejected) return false;
            if (_flatAttempted) return _shader != null;
            _flatAttempted = true;
            var stage = SignedStage.SourceMaterial;
            try
            {
                if (!BuildProfile.Current.SupportsFeature(VerifiedFeature.SkyColorMaterials) ||
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                    throw new InvalidOperationException("Unverified game or graphics API");
                _shader = ReadShader("assets/ifceskyareacolor.shader", "IFCE/SkyAreaColor", ref stage);
                return true;
            }
            catch (Exception error)
            {
                ReportFlatFailure(stage, error);
                return false;
            }
        }

        private static void ReportFlatFailure(SignedStage stage, Exception error)
        {
            ResetDiagnosticsForGeneration();
            if (_flatWarned) return;
            _flatWarned = true;
            ChartExtMod.Log.Warning($"[ChartExt] Flat SkyArea generation={_logGeneration} stage={stage}: {error.Message}");
        }

        private static unsafe void EnsureBundle(ref SignedStage stage)
        {
            if (_bundle != null) return;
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
#if LAYER_CANVAS
                var bundle = UnityEngine.Object.MarshalledUnityObject.Unmarshal<AssetBundle>(handle);
#else
                var bundle = Unmarshal.UnmarshalUnityObject<AssetBundle>(handle);
#endif
                if (bundle == null) throw new InvalidDataException("Bundle handle did not resolve to a live AssetBundle");
                _bundle = bundle;
            }
        }

        private static unsafe Shader ReadShader(string assetName, string expected, ref SignedStage stage)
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

            UnityEngine.Object asset;
            fixed (char* begin = assetName)
            {
                stage = SignedStage.NamedDescriptor;
                var name = DescribeSpan(begin, assetName.Length);
                stage = SignedStage.NamedICall;
                IntPtr handle = AssetBundle.LoadAsset_Internal_Injected(nativeBundle, ref name, shaderType);
                stage = SignedStage.ShaderUnmarshal;
                if (handle == IntPtr.Zero) throw new InvalidDataException("Shader ICall returned a zero handle");
#if LAYER_CANVAS
                asset = UnityEngine.Object.MarshalledUnityObject.Unmarshal<UnityEngine.Object>(handle);
#else
                asset = Unmarshal.UnmarshalUnityObject<UnityEngine.Object>(handle);
#endif
                if (asset == null) throw new InvalidDataException("Shader handle did not resolve to a live object");
            }

            stage = SignedStage.ShaderType;
            var shader = asset.TryCast<Shader>();
            if (shader == null) throw new InvalidDataException("Named asset is not a Shader");
            stage = SignedStage.ShaderValidation;
            if (shader.name != expected) throw new InvalidDataException("Unexpected SkyArea Shader name");
            if (!shader.isSupported) throw new InvalidOperationException("SkyArea Shader is unsupported");
            return shader;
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

        private static void SetStyle(Material material, uint rgba, bool glow, bool hasAlpha)
        {
            material.SetFloat("_IFSetColor", hasAlpha ? 1 : 0);
            material.SetFloat("_IFFlatColor", glow ? 0 : 1);
            if (!hasAlpha) return;
            var color = material.GetColor("_Color");
            color.a = (rgba & 255) / 255f;
            material.SetColor("_Color", color);
        }
        private static bool IsBody(Material material) =>
            material != null && material.shader != null && material.shader.name == "Shader Graphs/SkyArea" &&
            material.HasProperty("_ArchTexture") && material.HasProperty("_DotTexture") &&
            material.HasProperty("_MissingRange") && !material.GetShaderPassEnabled("MotionVectors");

        internal static bool IsFlat(Material material) =>
            _shader != null && material != null && material.shader == _shader;

        private static void ValidateFlat(Material material)
        {
            if (!IsFlat(material) || material.FindPass("Universal Forward") < 0 ||
                material.FindPass(DepthNormalsPass) < 0 || !material.HasProperty("_IFFlatColor") ||
                !material.HasProperty("_IFSrcBlendAlpha") || !material.HasProperty(SkyAreaOpacity.BodyProperty))
            {
                _flatRejected = true;
                throw new InvalidDataException("Flat SkyArea pass or uniform missing");
            }
        }

        private static void SetFlat(Material material, SkyColorRuntime.Style style, bool normals)
        {
            material.SetShaderPassEnabled(DepthNormalsPass, normals && !style.HasAlpha);
            material.SetFloat("_IFSrcBlendAlpha", (float)(style.HasAlpha ? BlendMode.SrcAlpha : BlendMode.One));
            SetStyle(material, style.Rgba, false, style.HasAlpha);
        }

        // Only the confirmed band renderer is leased, never child or shadow renderers.
        internal static void ApplyNative(long note, MeshRenderer renderer, SkyColorRuntime.Style style)
        {
            if (style.Glow || renderer == null || !Prepare()) return;
            long key = renderer.Pointer.ToInt64();
            try
            {
                if (Areas.TryGetValue(key, out var area) &&
                    (area.Note != note || area.Renderer != renderer || area.Target == null ||
                     area.Original == null || renderer.sharedMaterial != area.Target))
                {
                    Release(area);
                    Areas.Remove(key);
                    area = null;
                }
                if (area == null)
                {
                    var source = renderer.sharedMaterial;
                    if (!IsBody(source)) return;
                    area = new Area { Note = note, Renderer = renderer, Original = source, Target = new Material(source) };
                    Areas.Add(key, area);
                    area.Target.shader = _shader;
                    ValidateFlat(area.Target);
                }
                // The game updates the original handle. Read current UV uniforms every frame.
                var target = area.Target;
                target.CopyPropertiesFromMaterial(area.Original);
                target.renderQueue = area.Original.renderQueue;
                target.SetFloat(SkyAreaOpacity.BodyProperty, 1f);
                SetFlat(target, style, area.Original.GetShaderPassEnabled(DepthNormalsPass));
                if (renderer.sharedMaterial == area.Original) renderer.sharedMaterial = target;
                area.Frame = _frame;
            }
            catch (Exception error)
            {
                _flatRejected = true;
                ReportFlatFailure(SignedStage.MaterialBinding, error);
            }
        }

        internal static void EndFrame()
        {
            if (Areas.Count == 0) return;
            Expired.Clear();
            foreach (var pair in Areas)
                if (pair.Value.Frame != _frame) Expired.Add(pair.Key);
            foreach (long key in Expired)
            {
                try { Release(Areas[key]); Areas.Remove(key); }
                catch (Exception error) { ReportFlatFailure(SignedStage.Cleanup, error); }
            }
        }

        private static void Release(Area area)
        {
            if (area.Target != null && area.Renderer != null && area.Renderer.sharedMaterial == area.Target)
                area.Renderer.sharedMaterial = area.Original;
            if (area.Target != null) UnityEngine.Object.Destroy(area.Target);
        }

        internal static bool ApplyOwned(Material material, SkyColorRuntime.Style style, out bool pending)
        {
            pending = false;
            if (style.Glow || material == null || !Prepare()) return false;
            long key = material.Pointer.ToInt64();
            try
            {
                if (!Owned.TryGetValue(key, out var state))
                {
                    if (!IsBody(material)) return false;
                    state = new BodyBinding { Material = material, EntityId = material.GetEntityId(),
                        Original = material.shader, Queue = material.renderQueue,
                        DepthNormals = material.GetShaderPassEnabled(DepthNormalsPass) };
                    Owned.Add(key, state);
                    material.shader = _shader;
                    material.renderQueue = state.Queue;
                    ValidateFlat(material);
                }
                SetFlat(material, style, state.DepthNormals);
                return true;
            }
            catch (Exception error)
            {
                _flatRejected = true;
                ReportFlatFailure(SignedStage.MaterialBinding, error);
                pending = !RestoreOwned(material);
                return false;
            }
        }

        internal static bool RestoreOwned(Material material)
        {
            if (material == null) return true;
            long key = material.Pointer.ToInt64();
            return !Owned.TryGetValue(key, out var state) || RestoreBinding(key, state, Owned, _shader);
        }

        internal static bool TryBindSigned(Material material, out bool restorePending)
        {
            restorePending = false;
            SignedStage stage = SignedStage.SourceMaterial;
            long key = 0;
            BodyBinding registered = null;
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
                if (!BuildProfile.Current.SupportsFeature(VerifiedFeature.SkyColorMaterials) ||
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ||
                    original == null || original.name != "Shader Graphs/SkyArea" ||
                    !material.HasProperty("_ArchTexture") || !material.HasProperty("_DotTexture") ||
                    !material.HasProperty("_MissingRange") || material.GetShaderPassEnabled("MotionVectors"))
                    throw new InvalidOperationException("Unverified game, graphics API or source material");

                if (!_signedAttempted)
                {
                    _signedAttempted = true;
                    _signedShader = ReadShader(SignedAsset, "IFCE/SkyAreaSigned", ref stage);
                }
                if (_signedRejected || _signedShader == null) return false;

                stage = SignedStage.MaterialBinding;
                var state = new BodyBinding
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
                    !material.HasProperty("_IFEndpointWindows") || !material.HasProperty(SkyAreaOpacity.BodyProperty))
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

        internal static void ApplySignedStyle(Material material, bool styled, SkyColorRuntime.Style style)
        {
            var state = Signed[material.Pointer.ToInt64()];
            bool explicitAlpha = styled && style.HasAlpha;
            if (state.Styled != explicitAlpha)
            {
                material.SetFloat("_IFSrcBlendAlpha", (float)(explicitAlpha ? BlendMode.SrcAlpha : BlendMode.One));
                material.SetShaderPassEnabled(DepthNormalsPass, !explicitAlpha && state.DepthNormals);
                state.Styled = explicitAlpha;
            }
            if (styled)
                SetStyle(material, style.Rgba, style.Glow, style.HasAlpha);
            else
            {
                material.SetFloat("_IFSetColor", 0);
                material.SetFloat("_IFFlatColor", 0);
            }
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

        private static bool TryRestoreSignedBinding(long key, BodyBinding state) =>
            RestoreBinding(key, state, Signed, _signedShader);

        private static bool RestoreBinding(long key, BodyBinding state,
            Dictionary<long, BodyBinding> bindings, Shader replacement)
        {
            try
            {
                // Query the native identity before touching a wrapper that may
                // outlive its Unity object (or whose GC handle is already gone).
                if (UnityEngine.Object.DoesObjectWithInstanceIDExist(state.EntityId))
                {
                    Material material = state.Material;
                    Shader current = material.shader;
                    if (current == replacement || (state.Restoring && current == state.Original))
                    {
                        state.Restoring = true;
                        material.shader = state.Original;
                        if (material.shader != state.Original) throw new InvalidOperationException("Source Shader restore failed");
                        material.renderQueue = state.Queue;
                        material.SetShaderPassEnabled(DepthNormalsPass, state.DepthNormals);
                    }
                }
                bindings.Remove(key);
                return true;
            }
            catch (Exception error)
            {
                if (bindings == Owned) ReportFlatFailure(SignedStage.Cleanup, error);
                else ReportSignedFailure(SignedStage.Cleanup, error);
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
            _flatWarned = false;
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
            _closing = true;
            BeginFrame();
            EndFrame();
            Expired.Clear();
            Expired.AddRange(Owned.Keys);
            foreach (long key in Expired)
                RestoreBinding(key, Owned[key], Owned, _shader);
            if (Owned.Count == 0)
            {
                _shader = null;
                _flatAttempted = false;
                _flatRejected = false;
            }
            _frame = 0;

            Expired.Clear();
            Expired.AddRange(Signed.Keys);
            foreach (long key in Expired)
                TryRestoreSignedBinding(key, Signed[key]);
            Expired.Clear();
            if (Signed.Count != 0 || Owned.Count != 0 || Areas.Count != 0) return;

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
