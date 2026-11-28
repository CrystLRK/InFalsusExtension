namespace InFalsusChartExt
{
    /// <summary>Per-record native inputs; no frame context or native object is retained.</summary>
    internal readonly struct CommonScreenFrameSettings
    {
        internal readonly bool AlphaOutput, FastSrgb;
        internal CommonScreenFrameSettings(bool alphaOutput, bool fastSrgb)
        { AlphaOutput = alphaOutput; FastSrgb = fastSrgb; }
        internal int Mask(bool bloom, bool grain) =>
            (FastSrgb ? 1 : 0) | (AlphaOutput ? 2 : 0) | (bloom ? 4 : 0) | (grain ? 8 : 0);
    }

    /// <summary>Actual installed pixel programs, not the shader keyword declaration list.</summary>
    internal static class CommonScreenVariantPolicy
    {
        internal const string GameAssemblySha256 = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        internal const string AssetSha256 = "C9406B8955856E67A7A70CB69CE3677AED08BF475C71EDB3D4B541027D0E23EF";
        internal const string UberShader = "Hidden/Universal Render Pipeline/UberPost";
        internal const string BloomShader = "Hidden/Universal Render Pipeline/Bloom";
        internal const int PixelGpuProgramType = 17;
        // 1.0.7 installed D3D11: Uber subshader 0/pass 0, 180 pixel programs.
        // Project-owned combinations: FastSRGB=1, Alpha=2, BloomLQ=4, Grain=8.
        // Bloom Gaussian passes 0..3 all have a non-alpha low-quality pixel program.
        internal static bool SupportsUber(int mask) => mask is 1 or 5 or 9 or 13;
        internal static bool SupportsBloom(int pass, bool alphaOutput) =>
            pass >= 0 && pass < 4 && !alphaOutput;
    }
}
