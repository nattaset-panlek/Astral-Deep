// Base and RGBA skins share UV0. UV1 locates the baked wear on the part's exposed edges.
Shader "AstralDeep/StationSurface"
{
    Properties
    {
        [Header(Base)]
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.36, 0.38, 0.41, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.25
        _Smoothness ("Smoothness", Range(0, 1)) = 0.35
        _Fill ("Night Side Fill", Range(0, 0.5)) = 0.04

        [Header(Skin 1)]
        [NoScaleOffset] _Skin1Map ("Skin 1 RGBA", 2D) = "black" {}
        _Skin1Tint ("Skin 1 Tint", Color) = (1, 1, 1, 1)
        _Skin1Strength ("Skin 1 Opacity", Range(0, 1)) = 0
        _Skin1Wear ("Skin 1 Wear", Range(0, 1)) = 0

        [Header(Skin 2)]
        [NoScaleOffset] _Skin2Map ("Skin 2 RGBA", 2D) = "black" {}
        _Skin2Tint ("Skin 2 Tint", Color) = (1, 1, 1, 1)
        _Skin2Strength ("Skin 2 Opacity", Range(0, 1)) = 0
        _Skin2Wear ("Skin 2 Wear", Range(0, 1)) = 0

        [Header(Wear)]
        [NoScaleOffset] _WearMask ("Wear Mask (R, white wears first)", 2D) = "black" {}
        _WearAmount ("Base Wear", Range(0, 1)) = 0
        _WearColor ("Exposed Metal Color", Color) = (0.47, 0.50, 0.53, 1)
        _WearDepth ("Wear Relief (m)", Range(0, 0.15)) = 0.07
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // Same buffer in every pass so the SRP Batcher accepts the shader.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Metallic, _Smoothness, _Fill;
            half4 _Skin1Tint, _Skin2Tint, _WearColor;
            half _Skin1Strength, _Skin2Strength, _Skin1Wear, _Skin2Wear;
            half _WearAmount, _WearDepth;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Skin1Map); SAMPLER(sampler_Skin1Map);
            TEXTURE2D(_Skin2Map); SAMPLER(sampler_Skin2Map);
            TEXTURE2D(_WearMask); SAMPLER(sampler_WearMask);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 wearUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float2 wearUV : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.wearUV = input.wearUV;
                return output;
            }

            half WearCoverage(half mask, half amount)
            {
                half threshold = 1 - amount;
                return smoothstep(threshold, threshold + 0.12h, mask);
            }

            float3 WearNormal(float3 positionWS, float3 normalWS, float height)
            {
                // Surface gradient in world space, independent of UV seams and chart rotation.
                float3 dpdx = ddx(positionWS);
                float3 dpdy = ddy(positionWS);
                float3 r1 = cross(dpdy, normalWS);
                float3 r2 = cross(normalWS, dpdx);
                float determinant = dot(dpdx, r1);
                float3 gradient = (ddx(height) * r1 + ddy(height) * r2)
                    * (sign(determinant) / max(abs(determinant), 1e-8));
                return normalize(normalWS - gradient * min(1, 0.45 / max(length(gradient), 1e-4)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half mask = SAMPLE_TEXTURE2D(_WearMask, sampler_WearMask, input.wearUV).r;
                half baseChip = WearCoverage(mask, _WearAmount);
                albedo = lerp(albedo, _WearColor.rgb, baseChip);

                half4 skin1 = SAMPLE_TEXTURE2D(_Skin1Map, sampler_Skin1Map, input.uv) * _Skin1Tint;
                half4 skin2 = SAMPLE_TEXTURE2D(_Skin2Map, sampler_Skin2Map, input.uv) * _Skin2Tint;
                half chip1 = WearCoverage(mask, _Skin1Wear) * skin1.a * _Skin1Strength;
                half chip2 = WearCoverage(mask, _Skin2Wear) * skin2.a * _Skin2Strength;
                half alpha1 = skin1.a * _Skin1Strength - chip1;
                half alpha2 = skin2.a * _Skin2Strength - chip2;
                albedo = lerp(lerp(albedo, skin1.rgb, alpha1), skin2.rgb, alpha2);
                half uncovered = (1 - alpha1) * (1 - alpha2);
                half relief = baseChip * uncovered + 0.25h * (chip1 * (1 - alpha2) + chip2);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = lerp(0.12h, lerp(_Metallic, 0.67h, baseChip), uncovered);
                surface.smoothness = lerp(0.35h, lerp(_Smoothness, 0.49h, baseChip), uncovered);
                surface.occlusion = 1;
                surface.emission = albedo * _Fill;
                surface.alpha = 1;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = WearNormal(input.positionWS, NormalizeNormalPerPixel(input.normalWS), -relief * _WearDepth);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                return half4(UniversalFragmentPBR(inputData, surface).rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };

            float4 ShadowVert(ShadowAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 DepthVert(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half DepthFrag(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }

        // Screen space ambient occlusion reads normals from this pass.
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing

            struct NormalsAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct NormalsVaryings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            NormalsVaryings NormalsVert(NormalsAttributes input)
            {
                NormalsVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 NormalsFrag(NormalsVaryings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
