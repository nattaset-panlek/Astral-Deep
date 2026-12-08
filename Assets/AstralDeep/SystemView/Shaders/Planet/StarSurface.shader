// Procedural star surface: boiling convection cells, sunspots with bright rims, limb darkening, HDR output.
// It emits its own light, so nothing here depends on the star's direction.
Shader "AstralDeep/StarSurface"
{
    Properties
    {
        _RampTex ("Ramp", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Header(Style. Not set by the seed)]
        _Brightness ("Brightness", Range(0.2, 2)) = 1
        _PlasmaOpacity ("Plasma Opacity", Range(0, 1)) = 0.5
        _PlasmaSize ("Plasma Size", Range(0.3, 3)) = 1
        _FlowMultiplier ("Flow Speed", Range(0, 4)) = 1
        _RimGlow ("Rim Glow (0 dark edge, 1 bright edge)", Range(0, 1)) = 0.6
        [Header(Seed data. Overwritten per body)]
        _StarTint ("Star Tint", Color) = (1, 1, 1, 1)
        _NoiseParams ("GranulationScale, FlowSpeed, SunspotStrength, LimbPower", Vector) = (5, 0.1, 0.3, 0.7)
        _StarParams ("EmissiveBoost, -, -, -", Vector) = (3.5, 0, 0, 0)
        _NoiseOffset ("Noise Offset", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "PlanetCommon.hlsl"
        #include "PlanetNoise.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _RampTex_ST;
            half4 _BaseColor;
            float4 _NoiseParams;
            float4 _StarParams;
            half4 _StarTint;
            float _Brightness;
            float _PlasmaOpacity;
            float _PlasmaSize;
            float _FlowMultiplier;
            float _RimGlow;
            float4 _NoiseOffset;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionOS = input.positionOS.xyz;
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                PlanetClipFade(input.positionWS, input.positionCS);

                float ndv = saturate(dot(normalize(input.normalWS), normalize(_WorldSpaceCameraPos - input.positionWS)));
                float limb = pow(ndv, _NoiseParams.w); // the edge looks through cooler, thinner gas, so it is darker
                int tier = (int)(_BodyLodParams.x + 0.5);

                float value = 0.5; // far stars: the middle of the ramp, darkened only by the limb
                if (tier < 3)
                {
                    float maxOctaves = PlanetMaxOctavesForBody();
                    float3 gen = input.positionOS + 0.5;
                    float size = max(_PlasmaSize, 0.05); // plasma size: bigger = coarser cells and threads
                    float3 p = gen * (_NoiseParams.x * 3.5 / size) + _NoiseOffset.xyz; // fine cells, like granulation
                    // The pattern drifts through a third dimension, so cells appear, boil and fade instead of sliding.
                    p.z += _Time.y * _NoiseParams.y * _FlowMultiplier;
                    float octaves = tier >= 2 ? min(maxOctaves, 2.0) : min(maxOctaves, 4.0);
                    float cells = PlanetFbm(p, 2.1, 0.55, octaves);
                    value = saturate(0.28 + (cells - 0.5) * 2.8 * lerp(0.35, 1.0, _PlasmaOpacity)); // the mottled plasma base (cells), with the filaments laid over it

                    if (tier < 2)
                    {
                        // Flow filaments: the zero-contours of a noise that is warped by a slow vector field curl into thin bright
                        // threads and swirls, like the chromosphere. Active regions (a slow mask) carry more and brighter threads.
                        float3 q = gen * (_NoiseParams.x * 2.2 / size) + _NoiseOffset.zxy;
                        q.z += _Time.y * _NoiseParams.y * _FlowMultiplier * 0.5;
                        float3 flow = float3(PlanetFbm(q * 0.45, 2.0, 0.5, 1.0), PlanetFbm(q * 0.45 + 7.3, 2.0, 0.5, 1.0), PlanetFbm(q * 0.45 + 13.1, 2.0, 0.5, 1.0)) - 0.5;
                        float3 w = q * 4.5 + flow * 6.0;
                        float lines = pow(saturate(1.0 - abs(PlanetGradNoise(w)) * 8.0), 3.0);
                        if (tier == 0) // finer threads only close up
                            lines = max(lines, pow(saturate(1.0 - abs(PlanetGradNoise(w * 2.1 + flow * 3.0)) * 9.0), 3.0) * 0.8);
                        float hotZone = smoothstep(0.35, 0.75, PlanetFbm(gen * 1.3 + _NoiseOffset.yzx * 0.4, 2.0, 0.5, 3.0));
                        // The star's own noise masks the filaments: they gather in the bright cells and the active zones, and the rest stays plain plasma.
                        float patch = PlanetFbm(gen * 3.1 + _NoiseOffset.xyz * 0.7, 2.0, 0.5, 2.0);
                        float mask = smoothstep(0.42, 0.68, cells * 0.6 + patch * 0.4 + hotZone * 0.2);
                        value = saturate(value + (lines * mask * (0.35 + 0.65 * hotZone) + hotZone * 0.1) * _PlasmaOpacity); // PlasmaOpacity scales the threads and active zones
                    }
                    if (tier < 2)
                    {
                        // Sunspots: big slow patches where the surface is darker, with a bright ring (faculae) around them.
                        float spotNoise = PlanetFbm((input.positionOS + 0.5) * 1.6 + _NoiseOffset.yzx * 0.5, 2.0, 0.5, 2.0);
                        float spot = smoothstep(0.62, 0.74, spotNoise) * _NoiseParams.z * 2.4;
                        float ring = smoothstep(0.54, 0.62, spotNoise) * (1.0 - smoothstep(0.62, 0.7, spotNoise));
                        value = saturate(value - spot * 0.6 + ring * 0.25 * _NoiseParams.z);
                    }
                }

                // Brightness across the disc: RimGlow 0 is the dark-limb sun, 1 is a hot star whose edge is brightest and falls off toward the centre.
                float rimFactor = 0.62 + 0.9 * pow(1.0 - ndv, 2.2);
                float discBrightness = lerp(lerp(0.35, 1.0, limb), rimFactor, _RimGlow);
                half3 color = PlanetSampleRamp(value) * _BaseColor.rgb * _StarTint.rgb * (0.55 + 0.1 * _StarParams.x) * discBrightness; // ~0.9..1.1: bright but not clipped, so the cells show even with Bloom off
                color = pow(max(color, 0.0), half3(1.5, 1.9, 2.6)) * (1.35 * _Brightness); // deeper orange in the shadows, the lines stay near-white
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Must discard the same pixels as Forward (URP depth priming).
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag

            float DepthFrag(Varyings input) : SV_Target
            {
                PlanetClipFade(input.positionWS, input.positionCS);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
