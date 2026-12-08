// Planet ring: a flat annulus in the model's XZ plane. Radius picks the ramp (its alpha is the opacity profile), a 1D fractal
// noise cuts ringlets and gaps, and the planet's shadow falls across it, worked out analytically from the star.
Shader "AstralDeep/PlanetRing"
{
    Properties
    {
        _RampTex ("Ramp (alpha = opacity)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Header(Style. Not set by the seed)]
        _OpacityMultiplier ("Opacity", Range(0, 2)) = 1
        _RingParams ("Inner, Outer (model units), Opacity, NoiseScale", Vector) = (0.65, 1.2, 0.7, 10)
        _NoiseOffset ("Noise Offset", Vector) = (0, 0, 0, 0)
        _IntersectFade ("Intersect Fade (planet diameters)", Range(0, 0.5)) = 0.2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "PlanetCommon.hlsl"
            #include "PlanetNoise.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _RampTex_ST;
                half4 _BaseColor;
                float4 _RingParams;
                float4 _NoiseOffset;
                float _IntersectFade;
                float _OpacityMultiplier;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int tier = (int)(_BodyLodParams.x + 0.5);
                float r = length(input.positionOS.xz);
                float t = (r - _RingParams.x) / max(_RingParams.y - _RingParams.x, 1e-4);
                if (t <= 0.0 || t >= 1.0)
                    discard;

                half4 ramp = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_linear_clamp, float2(t, 0.5), 0);
                // Ringlets: 1D fractal noise along the radius. Far rings keep fewer octaves.
                float octaves = tier <= 0 ? 5.0 : (tier == 1 ? 3.0 : 1.0);
                float n = PlanetFbm(float3(t * _RingParams.w, _NoiseOffset.x, _NoiseOffset.y), 2.3, 0.55, octaves);
                float density = saturate(ramp.a * (0.5 + (n - 0.5) * 3.5));
                float edge = smoothstep(0.0, 0.04, t) * (1.0 - smoothstep(0.96, 1.0, t));

                // Planet shadow: does the line from this point to the star pass through the planet?
                float3 toStar = PlanetStarDirection(input.positionWS);
                float lit = 1.0;
                if (_BodyParamsWS.w > 0.0)
                {
                    float3 toPlanet = _BodyParamsWS.xyz - input.positionWS;
                    float along = dot(toPlanet, toStar);
                    float miss = length(toPlanet - toStar * along);
                    float shadow = (1.0 - smoothstep(_BodyParamsWS.w * 0.92, _BodyParamsWS.w * 1.04, miss)) * step(0.0, along);
                    lit = 1.0 - shadow * 0.92;
                }

                // Camera proximity: soft near the camera so a flyby does not slice the ring, and gone when the body is dropped.
                float nearFade = smoothstep(0.15, 0.55, length(input.positionWS - _WorldSpaceCameraPos));

                // Force-field edge: where the ring cuts through other geometry (a ship, a moon) it fades out over a short distance.
                float2 screenUV = input.positionCS.xy / _ScreenParams.xy;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float ringDepth = LinearEyeDepth(input.positionWS, UNITY_MATRIX_V);
                float fadeDistance = max(_IntersectFade * max(_BodyParamsWS.w * 2.0, 0.01), 1e-4);
                float intersect = saturate((sceneDepth - ringDepth) / fadeDistance);

                half3 color = ramp.rgb * _BaseColor.rgb * PlanetStarLight() * (0.04 + 0.96 * lit);
                return half4(color, saturate(density * edge * _RingParams.z * _OpacityMultiplier) * nearFade * intersect);
            }
            ENDHLSL
        }
    }
}
