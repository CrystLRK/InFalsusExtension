using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    /// <summary>Actual installed D3D11 forward-pass combinations, never keyword declarations.</summary>
    internal static class TrackFadeShaderPolicy
    {
        private static Task<string> _verification;
        internal static void BeginVerification()
        {
            if (_verification != null) return;
            string root = PluginEnvironment.GameRoot;
            _verification = Task.Run(() => VerifyAssets(root));
        }

        private static string VerifyAssets(string root)
        {
            try
            {
#if LAYER_CANVAS
                if (!BuildProfile.Current.SupportsFeature(VerifiedFeature.TrackFadeShaderPolicy))
                    return "Track fade resources are unverified on this build";
#endif
                var profile = NativeAbiProfileStore.Selected;
                foreach (string slot in new[] { "primary", "secondary" })
                {
                    string file = profile.String("TrackAssets", slot);
                    if (Path.GetFileName(file) != file || file.Contains(':') || !file.EndsWith(".bundle", StringComparison.Ordinal))
                        throw new InvalidDataException("Invalid track asset");
                    Verify(Path.Combine(root, "infalsus_Data", "StreamingAssets", "aa", "StandaloneWindows64", file),
                        profile.String("TrackAssets", slot+"Hash"));
                }
                Verify(Path.Combine(root, "infalsus_Data", "globalgamemanagers.assets"), CommonScreenVariantPolicy.AssetSha256);
                return null;
            }
            catch (Exception error) { return "Track fade assets rejected: " + error.Message; }
        }

        private static void Verify(string path, string expected)
        {
            using var input = File.OpenRead(path);
            using var hash = SHA256.Create();
            if (!string.Equals(Convert.ToHexString(hash.ComputeHash(input)), expected, StringComparison.Ordinal))
                throw new InvalidDataException("Unexpected asset hash: " + Path.GetFileName(path));
        }

        internal static bool VerificationPending => _verification == null || !_verification.IsCompleted;

        internal static bool ResourcesReady(out string error)
        {
            BeginVerification();
            if (!_verification.IsCompleted) { error = "Track fade asset verification is pending"; return false; }
            error = _verification.Result;
            return error == null;
        }

        internal static bool TryAdmit(Material source, out bool transparentKeyword, out string error)
        {
            transparentKeyword = false; error = null;
            if (!ResourcesReady(out error)) return false;
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ||
                !BuildProfile.Current.SupportsFeature(VerifiedFeature.TrackFadeShaderPolicy))
            { error = "Unsupported track fade native build or graphics API"; return false; }
            Shader shader = source.shader;
            if (shader == null || source.passCount < 1) { error = "Missing track fade forward pass"; return false; }
            var nativeKeywords = source.shaderKeywords;
            var keywords = new string[nativeKeywords?.Length ?? 0];
            for (int i = 0; i < keywords.Length; i++) keywords[i] = nativeKeywords[i];
            keywords = AdmissionView(shader, keywords);
            if (!Supports(shader.name, keywords, out transparentKeyword))
            { error = "Unsupported track fade shader combination: " + shader.name; return false; }
            return true;
        }

        internal static string[] AdmissionView(Shader shader, string[] keywords)
        {
            if (shader == null || keywords == null) return keywords;
            List<string> admitted = null;
            string shaderName = shader.name;
            for (int i = 0; i < keywords.Length; i++)
            {
                string name = keywords[i];
                bool residual = IsVerifiedResidual(shaderName, name) &&
                    !new LocalKeyword(shader, name).isValid;
                if (residual && admitted == null)
                {
                    admitted = new List<string>(keywords.Length);
                    for (int j = 0; j < i; j++) admitted.Add(keywords[j]);
                }
                if (!residual && admitted != null) admitted.Add(name);
            }
            return admitted == null ? keywords : admitted.ToArray();
        }

        private static bool IsVerifiedResidual(string shader, string keyword)
        {
            // Only names absent from the verified current forward programs.
            // A name that becomes a valid local keyword must never be removed.
            return shader switch
            {
                "Shader Graphs/matid_edgeglow" => keyword is
                    "_ALPHAPREMULTIPLY_ON" or "_EMISSION" or
                    "_ENVIRONMENTREFLECTIONS_OFF" or "_NORMALMAP" or
                    "_RECEIVE_SHADOWS_OFF" or "_SPECULARHIGHLIGHTS_OFF" or
                    "_SURFACE_TYPE_TRANSPARENT",
                "Shader Graphs/TrackControllableHighlight" => keyword == "_RECEIVE_SHADOWS_OFF",
                "Universal Render Pipeline/Unlit" => keyword == "_EMISSION",
                _ => false,
            };
        }

        internal static bool Supports(string shader, string[] keywords, out bool transparentKeyword)
        {
            transparentKeyword = false;
            if (keywords == null) return false;
            // Global light-cookie state is supplied by URP; no new local keyword is invented.
            bool one = keywords.Length == 1;
            bool empty = keywords.Length == 0;
            switch (shader)
            {
                case "Universal Render Pipeline/Lit":
                case "Shader Graphs/matid_edgeglow":
#if LAYER_CANVAS
                    // Both forward programs in this catalog only ship the empty variant.
                    return empty;
#else
                    return empty || one && keywords[0] == "_LIGHT_COOKIES";
#endif
                case "Universal Render Pipeline/Unlit":
                case "Shader Graphs/GameplayBottomLane":
                case "Shader Graphs/TrackControllableHighlight":
                case "Shader Graphs/GameplayWall":
                case "Shader Graphs/SkyJudgementLineGlow":
                    transparentKeyword = true;
                    return empty || one && keywords[0] == "_SURFACE_TYPE_TRANSPARENT";
                case "Unlit/StenciledUnlitSpriteVertexColorMaskable":
                    return empty || one && keywords[0] is "_LOWIRO_EFFECTTYPE_OVERLAY" or "_LOWIRO_EFFECTTYPE_TINT" or "_LOWIRO_EFFECTTYPE_MULTIPLY";
                case "Shader Graphs/FlickV5":
                case "Unlit/TestMeshJudgementLineEffectEnlarge":
                case "Unlit/StenciledUnlitSprite":
                case "Unlit/StenciledUnlitSpriteOpaqueNoZWrite":
                case "Sprites/Default":
                case "UI/Default":
                    return empty;
                default: return false;
            }
        }

        internal static void Prepare(Material material, bool transparentKeyword)
        {
            material.SetOverrideTag("RenderType", "Transparent");
            if (transparentKeyword) material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Set("_Surface", 1); Set("_Blend", 0); Set("_SrcBlend", 5); Set("_DstBlend", 10);
            Set("_SrcBlendAlpha", 1); Set("_DstBlendAlpha", 10); Set("_ZWrite", 0);
            material.renderQueue = 3000;
            void Set(string name, float value)
            {
                int id = Shader.PropertyToID(name);
                if (material.HasProperty(id)) material.SetFloat(id, value);
            }
        }
    }
}
