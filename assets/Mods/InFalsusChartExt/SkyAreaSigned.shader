// Owned signed SkyArea. Native signed texture depth and independent authored endpoint masks.
// Default color follows the installed D3D11 SkyArea Forward program. Styled color follows SETCOLOR.
Shader "IFCE/SkyAreaSigned"
{
    Properties
    {
        _ArchTexture ("Arch Texture", 2D) = "white" {}
        _DotTexture ("Dot Texture", 2D) = "white" {}

        [HideInInspector] _IFGroupAlpha ("Group alpha", Range(0,1)) = 1
        _Color ("Color", Color) = (0.6883454, 0.6279370, 0.9716981, 1)
        [HideInInspector] _IFSetColor ("Authored color override", Float) = 0
        [HideInInspector] _IFFlatColor ("Flat color without glow", Float) = 0
        [HideInInspector] _IFEndpointWindows ("Endpoint widths in ms and stationary flags", Vector) = (0,0,0,0)
        [HideInInspector] _IFSrcBlendAlpha ("Source alpha blend", Float) = 1
        _VisualStart ("Visual Start", Float) = 0
        _VisualLength ("Visual Length", Float) = 1
        _TrackVisualLength ("Track Visual Length", Float) = 20
        _VisualChartProgress ("Visual Chart Progress", Float) = 0
        _IsFirstOfGroup ("First Of Group", Float) = 0
        _IsLastOfGroup ("Last Of Group", Float) = 0
        _MissingRange ("Missing Range", Vector) = (0, 1, 0, 0)

        [HDR] _EdgeCenterColor ("Edge Center Color", Color) =
            (1.3579282, 1.1535546, 4.2370949, 1)
        [HDR] _EdgeGlowColor ("Edge Glow Color", Color) =
            (0.3647059, 0.1960784, 0.8509804, 0)
        _FrontBackColor ("Front Back Color", Color) =
            (0.4962241, 0.4415272, 0.7735849, 0.1294118)

        // Kept for the editor ghost material. The Forward pass reads the
        // original edge colors instead.
        [HideInInspector] _FillCenterColor ("Fill Center Color", Color) =
            (0.6883454, 0.6279370, 0.9716981, 1)
        [HideInInspector] _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _GlowColor ("Glow Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+15"
            "UniversalMaterialType" = "Unlit"
        }

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _ArchTexture_ST;
                float4 _DotTexture_ST;
                float4 _Color;
                float _IFGroupAlpha;
                float _IFSetColor;
                float _IFFlatColor;
                float4 _IFEndpointWindows;
                float _IFSrcBlendAlpha;
                float _VisualStart;
                float _VisualLength;
                float _TrackVisualLength;
                float _VisualChartProgress;
                float _IsFirstOfGroup;
                float _IsLastOfGroup;
                float4 _MissingRange;
                float4 _EdgeCenterColor;
                float4 _EdgeGlowColor;
                float4 _FrontBackColor;
                float4 _FillCenterColor;
                float4 _OutlineColor;
                float4 _GlowColor;
            CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Universal Forward"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, [_IFSrcBlendAlpha] OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex IF_SkyAreaVertex
            #pragma fragment IF_SkyAreaFragment


            TEXTURE2D(_ArchTexture);
            SAMPLER(sampler_ArchTexture);
            TEXTURE2D(_DotTexture);
            SAMPLER(sampler_DotTexture);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float2 endpointTimes : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float2 endpointTimes : TEXCOORD3;
                float3 positionWS : TEXCOORD5;
            };

            Varyings IF_SkyAreaVertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs =
                    GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.uv0 = input.uv0;
                output.uv1 = input.uv1;
                output.uv2 = input.uv2;
                output.endpointTimes = input.endpointTimes;
                return output;
            }

            // Native base coverage before arches, dots and luminous borders.
            float2 IF_BaseDirection(int2 cell)
            {
                uint h = (uint)cell.y ^ 0x41c64e6du;
                h *= h + (uint)cell.x;
                h ^= h >> 5;
                h *= 0x27d4eb2du;
                float v = (float)(h >> 8) * asfloat(0x33800001u);
                return normalize(float2(v - floor(v + 0.5), v - 0.5));
            }

            float IF_BaseCoverage(float2 uv)
            {
                float2 p = uv * 1.78;
                int2 i = (int2)floor(p);
                float2 f = frac(p);
                float2 w = f*f*f * (f*(f*6.0 - 15.0) + 10.0);
                float left = lerp(dot(IF_BaseDirection(i), f),
                    dot(IF_BaseDirection(i + int2(0,1)), f - float2(0,1)), w.y);
                float right = lerp(dot(IF_BaseDirection(i + int2(1,0)), f - float2(1,0)),
                    dot(IF_BaseDirection(i + int2(1,1)), f - float2(1,1)), w.y);
                return max(0.2, (lerp(left, right, w.x) + 0.5) * 0.4);
            }

            uint IF_SkyAreaHash(uint x, uint y)
            {
                uint h = y ^ 0x41c64e6du;
                h = h * (h + x);
                h ^= h >> 5;
                h *= 0x27d4eb2du;
                h ^= h >> 8;
                return h;
            }

            float2 IF_SkyAreaHashDirection(int2 cell, bool styled)
            {
                uint hash = IF_SkyAreaHash((uint)cell.x, (uint)cell.y);
                // The native program discards the low byte before converting to float.
                float h = styled ? (float)hash * 5.9604644775390625e-8
                                 : (float)(hash >> 8) * asfloat(0x33800001u);
                float2 direction = float2(
                    h - floor(h + 0.5),
                    h - 0.5);
                return normalize(direction);
            }

            float IF_SkyAreaGradientNoise(float2 p, bool styled)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                int2 i = (int2)cell;
                float2 fade = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float d00 = dot(
                    IF_SkyAreaHashDirection(i, styled),
                    f - float2(0.0, 0.0));
                float d10 = dot(
                    IF_SkyAreaHashDirection(i + int2(1, 0), styled),
                    f - float2(1.0, 0.0));
                float d01 = dot(
                    IF_SkyAreaHashDirection(i + int2(0, 1), styled),
                    f - float2(0.0, 1.0));
                float d11 = dot(
                    IF_SkyAreaHashDirection(i + int2(1, 1), styled),
                    f - float2(1.0, 1.0));

                float bottom = lerp(d00, d10, fade.x);
                float top = lerp(d01, d11, fade.x);
                return lerp(bottom, top, fade.y);
            }

            float3 IF_SkyAreaLinearToSRGB(float3 value)
            {
                float3 low = value * 12.92321;
                float3 high =
                    1.055 * pow(abs(value), 1.0 / 2.4) - 0.055;
                return lerp(
                    high,
                    low,
                    step(abs(value), 0.003131));
            }

            float IF_SkyAreaEndpoint(float edge, float elapsed, float width, float stationary)
            {
                if (width <= 0.0)
                    return stationary > 0.5 && elapsed == 0.0 ? saturate(edge) : 1.0;
                float fade = smoothstep(width * 0.5, width, elapsed);
                return lerp(saturate(edge), 1.0, fade);
            }

            float4 IF_SkyAreaFragment(Varyings input) : SV_Target
            {
                float u = input.uv0.x;
                float side = input.uv1.x;
                float distanceAlong = input.uv1.y;
                float edgeDelta = input.uv2.x;
                bool styled = _IFSetColor > 0.5;
                float worldZ = input.positionWS.z;

                float2 missingStart = _MissingRange.xy;
                float2 missingEnd = _MissingRange.zw;
                float isFirst = _IsFirstOfGroup;
                float isLast = _IsLastOfGroup;
                float segmentVisualStart = _VisualStart;

                float x = distanceAlong +
                          segmentVisualStart -
                          _VisualChartProgress;
                float3 textureOffset =
                    x * float3(0.08, 0.10, 0.05) +
                    _VisualChartProgress *
                    float3(0.008, 0.007, 0.006);

                // Native DXBC uses both the horizontal coordinate and scrolling offset.
                float noiseInner = IF_SkyAreaGradientNoise(
                    float2(u, styled ? u : textureOffset.y) * 1.78, styled);
                noiseInner = (noiseInner + 0.5) * 0.4;

                float rangeMask = max((x - 12.0) * (-1.0 / 12.0), 0.1);
                rangeMask = min(rangeMask, 1.0);
                float distanceMask = max(5.0 - x * 0.6, 0.0);
                float2 clampMask = min(
                    distanceMask,
                    float2(1.3, 1.0));

                float archAlphaSample, dotAlphaSample;
                if (styled)
                {
                    archAlphaSample = SAMPLE_TEXTURE2D(_ArchTexture, sampler_ArchTexture,
                        float2(u, textureOffset.x)).a;
                    dotAlphaSample = SAMPLE_TEXTURE2D(_DotTexture, sampler_DotTexture,
                        float2(u, textureOffset.z)).a;
                }
                else
                {
                    // URP SAMPLE_TEXTURE2D carries _GlobalMipBias on D3D11.
                    archAlphaSample = SAMPLE_TEXTURE2D(_ArchTexture, sampler_TrilinearRepeat,
                        float2(u, textureOffset.x)).a;
                    dotAlphaSample = SAMPLE_TEXTURE2D(_DotTexture, sampler_TrilinearRepeat,
                        float2(u, textureOffset.z)).a;
                }

                float dotAlpha = dotAlphaSample * clampMask.y;
                float archAlpha = max(clampMask.x * archAlphaSample, 0.0);
                float mask = max(noiseInner, 0.2);
                mask = max(mask, archAlpha);
                mask *= styled ? saturate(_Color.a * 1.18) : _Color.a;

                float3 baseColor = mask * _Color.rgb;
                float dotWeight = noiseInner * dotAlpha;
                float inverseDot = 1.0 - dotWeight;
                baseColor *= inverseDot;
                mask = mask * inverseDot + dotWeight;
                baseColor +=
                    dotWeight * float3(0.944564, 0.834906, 1.0);

                float2 halfSize = float2(
                    (missingEnd.y - missingEnd.x) * 0.5,
                    (missingStart.y - missingStart.x) * 0.5);
                float2 center = float2(
                    (missingEnd.y + missingEnd.x) * 0.5,
                    (missingStart.y + missingStart.x) * 0.5);
                float2 centered = u - center;
                bool2 outside = abs(centered) >= halfSize;
                float2 edgeDistance =
                    (halfSize - abs(centered)) * 1.62;
                edgeDistance = outside ? float2(0.0, 0.0) : edgeDistance;

                float headDistance = isFirst < 0.5 ? abs(distanceAlong) * rangeMask + edgeDistance.y : 1.0;
                float tailDistance = input.uv2.y * rangeMask + (isLast < 0.5 ? edgeDistance.x : 0.0);
                float headMask = IF_SkyAreaEndpoint(headDistance, input.endpointTimes.x,
                    _IFEndpointWindows.x, _IFEndpointWindows.z);
                float tailMask = IF_SkyAreaEndpoint(tailDistance, input.endpointTimes.y,
                    _IFEndpointWindows.y, _IFEndpointWindows.w);
                float pathMask = min(headMask, tailMask);

                float sideMask = side * edgeDelta * 1.62;
                float otherSide = edgeDelta * 1.62 - sideMask;
                sideMask = min(sideMask, otherSide);
                pathMask = min(pathMask, sideMask);

                float edgeAlpha = saturate(0.48 - pathMask) * 2.0;
                edgeAlpha = min(edgeAlpha, 1.0);

                float depthScale = max((worldZ + 8.8) * 0.4, 1.7);
                float edgeFade =
                    (styled ? 1.0 - edgeAlpha : asfloat(0x3da3d708u) - (edgeAlpha - 0.92)) *
                    depthScale * 12.500003;
                bool sharpEdge = edgeAlpha >= 0.92;
                float edgePower = sharpEdge ? edgeFade : edgeAlpha;
                float keepBase = sharpEdge ? 0.0 : 1.0;
                edgePower = min(edgePower, 1.0);
                float edgeLog = log(edgePower);
                edgeAlpha = max(keepBase, edgePower);

                // Keep original geometric seam/cut masks, not decorative textures.
                if (_IFFlatColor > 0.5)
                {
                    float fill = _IFSetColor > 0.5 ? _Color.a
                        : IF_BaseCoverage(float2(u, textureOffset.y)) * _Color.a;
                    return float4(_Color.rgb, edgeAlpha * saturate(fill) * _IFGroupAlpha);
                }

                float depthNoise = IF_SkyAreaGradientNoise(
                    float2(worldZ, worldZ), styled);
                float exponent = 7.0 - 0.5 * (depthNoise + 0.5);
                float edgeMix = exp(edgeLog * exponent);

                float3 centerSRGB =
                    IF_SkyAreaLinearToSRGB(_EdgeCenterColor.rgb);
                float3 glowSRGB =
                    IF_SkyAreaLinearToSRGB(_EdgeGlowColor.rgb);
                float4 edgeColor = float4(
                    centerSRGB - glowSRGB,
                    _EdgeCenterColor.a - _EdgeGlowColor.a);
                edgeColor = edgeMix * edgeColor +
                    float4(glowSRGB, _EdgeGlowColor.a);

                float inverseEdge = 1.0 - edgeColor.a;
                baseColor *= inverseEdge;
                float compositeAlpha =
                    mask * inverseEdge + edgeColor.a;
                baseColor += edgeColor.rgb * edgeColor.a;
                baseColor /= styled ? max(compositeAlpha, 0.00001) : compositeAlpha;

                float luma = dot(
                    baseColor,
                    float3(0.212673, 0.715152, 0.072175));
                baseColor =
                    (baseColor - luma) * 2.0 + luma;

                return float4(
                    baseColor,
                    edgeAlpha * (styled ? saturate(_Color.a) : saturate(compositeAlpha)) * _IFGroupAlpha);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }

            Cull Back
            ZTest LEqual
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SignedDepthVertex
            #pragma fragment SignedDepthFragment

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            DepthVaryings SignedDepthVertex(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                VertexPositionInputs position = GetVertexPositionInputs(positionOS);
                DepthVaryings output;
                output.positionCS = position.positionCS;
                output.normalWS = normalize(mul(normalOS, (float3x3)GetWorldToObjectMatrix()));
                return output;
            }

            float4 SignedDepthFragment(DepthVaryings input) : SV_Target
            {
                if (_IFGroupAlpha <= 0.0) discard;
                return float4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
