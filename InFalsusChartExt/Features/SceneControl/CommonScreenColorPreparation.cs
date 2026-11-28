using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Chart-owned copies of the installed URP color preparation. No IL2CPP tuple fields.</summary>
    internal static class CommonScreenColorPreparation
    {
        // Verified against the installed 1.0.7 ColorUtils native implementations.
        private static float Luminance(Vector4 rgb) =>
            rgb.x * 0.2126729f + rgb.y * 0.7151522f + rgb.z * 0.072175f;

        private static Vector4 LinearRgb(Vector4 value, float scale) => new Vector4(
            Mathf.GammaToLinearSpace(value.x) * scale,
            Mathf.GammaToLinearSpace(value.y) * scale,
            Mathf.GammaToLinearSpace(value.z) * scale, 0);

        internal static void PrepareLiftGammaGain(Vector4 lift, Vector4 gamma, Vector4 gain,
            out Vector4 preparedLift, out Vector4 preparedGamma, out Vector4 preparedGain)
        {
            Vector4 rgb = LinearRgb(lift, 0.15f);
            float luminance = Luminance(rgb);
            preparedLift = new Vector4(rgb.x - luminance + lift.w,
                rgb.y - luminance + lift.w, rgb.z - luminance + lift.w, 0);

            rgb = LinearRgb(gamma, 0.8f);
            luminance = Luminance(rgb);
            float offset = gamma.w + 1f;
            float x = rgb.x - luminance + offset;
            float y = rgb.y - luminance + offset;
            float z = rgb.z - luminance + offset;
            // Keep the native comparison, including its handling of nonfinite inputs.
            preparedGamma = new Vector4(1f / (x <= 0.001f ? 0.001f : x),
                1f / (y <= 0.001f ? 0.001f : y), 1f / (z <= 0.001f ? 0.001f : z), 0);

            rgb = LinearRgb(gain, 0.8f);
            luminance = Luminance(rgb);
            offset = gain.w + 1f;
            preparedGain = new Vector4(rgb.x - luminance + offset,
                rgb.y - luminance + offset, rgb.z - luminance + offset, 0);
        }

        private static Vector4 PrepareRange(Vector4 value)
        {
            Vector4 rgb = LinearRgb(value, 1f);
            float offset = value.w * (value.w >= 0f ? 4f : 1f);
            float x = rgb.x + offset, y = rgb.y + offset, z = rgb.z + offset;
            return new Vector4(x <= 0f ? 0f : x, y <= 0f ? 0f : y, z <= 0f ? 0f : z, 0);
        }

        internal static void PrepareShadowsMidtonesHighlights(Vector4 shadows, Vector4 midtones,
            Vector4 highlights, out Vector4 preparedShadows, out Vector4 preparedMidtones, out Vector4 preparedHighlights)
        {
            preparedShadows = PrepareRange(shadows);
            preparedMidtones = PrepareRange(midtones);
            preparedHighlights = PrepareRange(highlights);
        }

        internal static void PrepareSplitToning(Vector4 shadows, Vector4 highlights, float balance,
            out Vector4 preparedShadows, out Vector4 preparedHighlights)
        {
            preparedShadows = new Vector4(shadows.x, shadows.y, shadows.z, balance / 100f);
            preparedHighlights = new Vector4(highlights.x, highlights.y, highlights.z, 0);
        }
    }
}
