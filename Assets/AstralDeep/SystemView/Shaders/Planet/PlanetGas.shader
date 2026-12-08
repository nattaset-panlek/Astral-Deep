// Procedural gas giant: bands run along the sphere's Y axis, bent by an anisotropic noise (long in longitude) and one swirled storm.
// Lit only by the star, with the same limb haze as PlanetRocky.
Shader "AstralDeep/PlanetGas"
{
    Properties
    {
        _RampTex ("Ramp", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Header(Style. Not set by the seed)]
        _ContrastMultiplier ("Contrast", Range(0.3, 2)) = 1
        _HazeStrength ("Limb Haze", Range(0, 3)) = 1
        _StormStrength ("Storm", Range(0, 1.6)) = 1
        [Header(Seed data. Overwritten per body)]
        _NoiseParams ("Scale, Distortion, Lacunarity, Gain", Vector) = (2, 2, 2.2, 0.5)
        _GasParams ("BandFrequency, StormStrength, Ambient, Contrast", Vector) = (3, 0.6, 0.03, 1)
        _NoiseOffset ("Noise Offset", Vector) = (0, 0, 0, 0)
        _AtmoColor ("Atmosphere", Color) = (0.8, 0.7, 0.5, 1)
        _AtmoSunsetColor ("Atmosphere Sunset", Color) = (1, 0.5, 0.25, 1)
        _AtmoParams ("Density, Scale, Mie, RimPower", Vector) = (0.8, 1.05, 0.5, 2.5)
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
            float4 _GasParams;
            float4 _NoiseOffset;
            half4 _AtmoColor;
            half4 _AtmoSunsetColor;
            float4 _AtmoParams;
            float _ContrastMultiplier;
            float _HazeStrength;
            float _StormStrength;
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

            float GasValue(float3 positionOS)
            {
                int tier = (int)(_BodyLodParams.x + 0.5);
                float bandFreq = _GasParams.x;
                float lat = positionOS.y * 2.0; // -1..1 pole to pole (the model is 1 unit across)
                if (tier >= 3) // a few pixels: plain bands
                    return saturate(0.5 + 0.5 * sin(lat * bandFreq * 6.2832));

                float maxOctaves = PlanetMaxOctavesForBody();
                float3 q = float3(positionOS.x * 0.7, positionOS.y * 5.0, positionOS.z * 0.7) * _NoiseParams.x + _NoiseOffset.xyz;
                float octaves = PlanetVisibleOctaves(q, tier >= 2 ? min(maxOctaves, 3.0) : maxOctaves);
                float turbulence = PlanetFbm(q, _NoiseParams.z, _NoiseParams.w, octaves) - 0.5;
                // The bands themselves: warped latitude through a sine, with a second faster one for thin streaks.
                float warpedLat = lat * bandFreq + turbulence * _NoiseParams.y;
                float value = lerp(0.5 + 0.5 * sin(warpedLat * 6.2832), 0.5 + 0.5 * sin(warpedLat * 6.2832 * 0.61 + 1.7), 0.45);
                value = saturate(value + turbulence * 0.7); // eddies break the stripes up
                if (tier < 2) // storm: a swirl around a point on the sphere chosen by the planet's offset
                {
                    float3 stormDir = normalize(float3(sin(_NoiseOffset.x), 0.35 * sin(_NoiseOffset.y), cos(_NoiseOffset.z)));
                    float3 n = normalize(positionOS);
                    float d = acos(clamp(dot(n, stormDir), -1.0, 1.0));
                    float mask = 1.0 - smoothstep(0.05, 0.3, d);
                    if (mask > 0.0)
                    {
                        float3 rel = n - stormDir * dot(n, stormDir);
                        float angle = atan2(rel.y + rel.x * 0.31, rel.x - rel.z * 0.17) + d * 22.0;
                        float swirl = 0.5 + 0.5 * sin(angle * 2.0 + turbulence * 6.0);
                        value = lerp(value, swirl, saturate(mask * _GasParams.y * _StormStrength));
                    }
                }
                return saturate((value - 0.5) * _GasParams.w * _ContrastMultiplier + 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                PlanetClipFade(input.positionWS, input.positionCS);

                float value = GasValue(input.positionOS);
                half3 albedo = PlanetSampleRamp(value) * _BaseColor.rgb;

                float3 normal = normalize(input.normalWS);
                float3 toStar = PlanetStarDirection(input.positionWS);
                float3 view = normalize(_WorldSpaceCameraPos - input.positionWS);
                half ndl = saturate(dot(normal, toStar));
                half ambient = _GasParams.z;
                half3 starLight = PlanetStarLight();
                half3 color = albedo * starLight * (ambient + (1 - ambient) * ndl);

                // Thick haze on the limb, tinted by the planet and by the star on the lit side, plus the sunset band at the terminator.
                float density = _AtmoParams.x;
                float rim = pow(1.0 - saturate(dot(normal, view)), _AtmoParams.w);
                float ndlSigned = dot(normal, toStar);
                half3 dayHaze = lerp(_AtmoColor.rgb, starLight, 0.35) * saturate(ndlSigned + 0.25);
                half3 twilight = _AtmoSunsetColor.rgb * starLight * (smoothstep(-0.15, 0.05, ndlSigned) * (1.0 - smoothstep(0.05, 0.3, ndlSigned)));
                color += (dayHaze + twilight) * (rim * density * _HazeStrength);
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
                return input.positionCS.z; // URP may render this pass into the depth texture itself (R32), so the value must be the real depth
            }
            ENDHLSL
        }
    }
}
