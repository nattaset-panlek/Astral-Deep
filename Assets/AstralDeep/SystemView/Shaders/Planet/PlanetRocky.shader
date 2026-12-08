// Procedural rocky surface: Rocky, Desert, Ice, Lava and Moon (_NoiseParams2.w picks the biome).
// The pattern is a function of the position on the sphere, so there are no UVs, no seams and no texture to run out of
// resolution. Lit only by the star (_StarPositionWS), as ScaledBody is.
Shader "AstralDeep/PlanetRocky"
{
    Properties
    {
        _RampTex ("Ramp", 2D) = "gray" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Header(Style. Not set by the seed)]
        _ContrastMultiplier ("Contrast", Range(0.3, 2)) = 1
        _HazeStrength ("Limb Haze", Range(0, 3)) = 1
        _IceGloss ("Ice Reflection", Range(0, 3)) = 1
        _LavaGlow ("Lava Glow", Range(0, 3)) = 1
        [Header(Seed data. Overwritten per body)]
        _NoiseParams ("Scale, Warp, Lacunarity, Gain", Vector) = (2, 0.2, 2.7, 3.6)
        _NoiseParams2 ("RidgeOffset, Roughness, RampBias, Biome (0 Rocky 1 Desert 2 Ice 3 Lava 4 Moon)", Vector) = (0.85, 0.5, 0, 0)
        _ShapeParams ("Contrast, -, -, -", Vector) = (1, 0, 0, 0)
        _NoiseOffset ("Noise Offset", Vector) = (0, 0, 0, 0)
        _FeatureParams ("LavaThreshold, LavaBoost, IceSpecular, Ambient", Vector) = (0.35, 3, 0.6, 0.03)
        _AtmoColor ("Atmosphere", Color) = (0.4, 0.6, 1, 1)
        _AtmoSunsetColor ("Atmosphere Sunset", Color) = (1, 0.5, 0.25, 1)
        _AtmoParams ("Density, Scale, Mie, RimPower", Vector) = (0.5, 1.05, 0.5, 3)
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
            float4 _NoiseParams2;
            float4 _ShapeParams;
            float4 _NoiseOffset;
            float4 _FeatureParams;
            half4 _AtmoColor;
            half4 _AtmoSunsetColor;
            float4 _AtmoParams;
            float _ContrastMultiplier;
            float _HazeStrength;
            float _IceGloss;
            float _LavaGlow;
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

            // Returns the surface value 0..1 that indexes the ramp; crack gets the lava mask (0..1).
            float SurfaceValue(float3 positionOS, float2 screenUV, float ndv, int biome, out float crack)
            {
                crack = 0.0;
                // Render range tier: a uniform per body, so every pixel of the planet takes the same branch.
                int tier = (int)(_BodyLodParams.x + 0.5);
                if (tier >= 3) // a few pixels across: the middle of the ramp is all anyone can see
                    return saturate(0.5 + _NoiseParams2.z);

                float maxOctaves = PlanetMaxOctavesForBody();
                float scale = _NoiseParams.x;
                // "Generated" coordinates of the Blender material: the sphere's bounding box mapped to 0..1.
                float3 gen = positionOS + 0.5;
                float3 p = gen * scale + _NoiseOffset.xyz;
                float octaves = PlanetVisibleOctaves(p, maxOctaves);
                if (tier == 0) // finest octaves only where the player is looking: centre of the screen, surface facing the camera
                {
                    float focus = smoothstep(0.65, 0.15, length(screenUV - 0.5)) * smoothstep(0.15, 0.45, ndv);
                    octaves = lerp(min(octaves, 6.0), octaves, focus);
                }

                // The Blender material mixes a little of a slow noise into the coordinates; this is the same domain warp.
                if (tier < 2) // far bodies skip the warp noise
                {
                    float warp = PlanetFbm(gen * 1.6 + _NoiseOffset.xyz * 0.37, 2.0, 0.5, min(octaves, 3.0));
                    p = lerp(p, warp.xxx * scale, _NoiseParams.y);
                }

                if (biome == 1) // Desert: dunes stretch along the latitude
                    p.y *= 2.2;

                float ridged = PlanetRidged(p, _NoiseParams.z, _NoiseParams.w, _NoiseParams2.x, _NoiseParams2.y, octaves);
                float value = ridged;
                if (biome == 2) // Ice: smooth plates under sharp fractures
                    value = lerp(PlanetFbm(p * 0.7, 2.0, 0.5, min(octaves, 5.0)), ridged, 0.55);
                else if (biome == 3) // Lava: the low ground of the ridges is where the magma shows
                    crack = 1.0 - smoothstep(_FeatureParams.x * 0.5, _FeatureParams.x * 1.5, ridged);
                else if (biome == 1)
                    value = lerp(PlanetFbm(p, 2.0, 0.5, min(octaves, 6.0)), ridged, 0.6);
                return saturate((value - 0.5) * _ShapeParams.x * _ContrastMultiplier + 0.5 + _NoiseParams2.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                PlanetClipFade(input.positionWS, input.positionCS);

                int biome = (int)(_NoiseParams2.w + 0.5);
                float crack;
                float2 screenUV = input.positionCS.xy / _ScreenParams.xy;
                float ndv = saturate(dot(normalize(input.normalWS), normalize(_WorldSpaceCameraPos - input.positionWS)));
                float value = SurfaceValue(input.positionOS, screenUV, ndv, biome, crack);
                half3 albedo = PlanetSampleRamp(value) * _BaseColor.rgb;

                float3 normal = normalize(input.normalWS);
                float3 toStar = PlanetStarDirection(input.positionWS);
                float3 view = normalize(_WorldSpaceCameraPos - input.positionWS);
                half ndl = saturate(dot(normal, toStar));
                half ambient = _FeatureParams.w;
                half3 starLight = PlanetStarLight();
                half3 color = albedo * starLight * (ambient + (1 - ambient) * ndl);

                if (biome == 2) // ice glints in the star's reflection
                {
                    // Gloss mask: smooth glassy plates reflect, frosted and fractured ground does not, so the glint breaks up across the surface.
                    int tierIce = (int)(_BodyLodParams.x + 0.5);
                    float gloss = 0.5;
                    if (tierIce < 3)
                    {
                        float3 gp = (input.positionOS + 0.5) * (_NoiseParams.x * 1.7) + _NoiseOffset.xyz * 1.3 + 17.0;
                        gloss = PlanetFbm(gp, 2.1, 0.5, tierIce >= 2 ? 2.0 : 4.0);
                    }
                    float mask = smoothstep(0.42, 0.62, gloss) * smoothstep(0.75, 0.35, value); // bright frost (high ramp value) is rough
                    float3 halfDir = normalize(toStar + view);
                    float sharp = lerp(28.0, 220.0, mask); // glassy patches also give a tighter highlight
                    color += starLight * (pow(saturate(dot(normal, halfDir)), sharp) * _FeatureParams.z * 1.6 * _IceGloss * mask);
                }
                if (biome == 3) // magma glows on the night side too, so it is not lit by the star
                    color += lerp(half3(1.0, 0.25, 0.03), half3(1.0, 0.8, 0.25), crack * crack) * (crack * _FeatureParams.y * _LavaGlow);

                // Thin atmosphere haze on the limb and a warm band where day meets night.
                float density = _AtmoParams.x;
                if (density > 0.001)
                {
                    float rim = pow(1.0 - saturate(dot(normal, view)), _AtmoParams.w);
                    float ndlSigned = dot(normal, toStar);
                    half3 dayHaze = lerp(_AtmoColor.rgb, starLight, 0.35) * saturate(ndlSigned + 0.25);
                    half3 twilight = _AtmoSunsetColor.rgb * starLight * (smoothstep(-0.15, 0.05, ndlSigned) * (1.0 - smoothstep(0.05, 0.3, ndlSigned)));
                    color += (dayHaze + twilight) * (rim * density * _HazeStrength);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }

        // URP may draw depth first (depth priming) and then Forward with ZTest Equal: this pass must discard the same pixels.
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
