// Ship hull surface (URP, forward). Layers, bottom to top:
//   Base (colour + optional metallic/AO/smoothness mask) -> normal + height (parallax) -> two RGBA "skin" layers drawn over the base
//   -> wear (a mask texture, scrubbed by one 0..1 slider: 0 = brand new, 1 = fully worn; it chips the skins and exposes bare metal)
//   -> glow (windows / engines, from an RGB mask).
// All maps use UV0, so the atlas every ship already has works unchanged.
Shader "AstralDeep/ShipSurface"
{
    Properties
    {
        [Header(Base)]
        _BaseMap ("Base Map (optional)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.35, 0.4, 0.47, 1)
        [NoScaleOffset] _MaskMap ("Mask: R metallic, G occlusion, A smoothness", 2D) = "white" {}
        _Metallic ("Metallic", Range(0, 1)) = 0.5
        _Smoothness ("Smoothness", Range(0, 1)) = 0.45
        _OcclusionStrength ("Occlusion", Range(0, 1)) = 1

        [Header(Relief)]
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        [NoScaleOffset] _HeightMap ("Height Map (displacement, G channel)", 2D) = "gray" {}
        _HeightScale ("Displacement Depth", Range(0, 0.08)) = 0.02

        [Header(Skin 1 (RGBA over base))]
        [NoScaleOffset] _Skin1Map ("Skin 1 RGBA", 2D) = "black" {}
        _Skin1Tint ("Skin 1 Tint", Color) = (1, 1, 1, 1)
        _Skin1Strength ("Skin 1 Opacity", Range(0, 1)) = 0

        [Header(Skin 2 (RGBA over skin 1))]
        [NoScaleOffset] _Skin2Map ("Skin 2 RGBA", 2D) = "black" {}
        _Skin2Tint ("Skin 2 Tint", Color) = (1, 1, 1, 1)
        _Skin2Strength ("Skin 2 Opacity", Range(0, 1)) = 0

        [Header(Paint)]
        _SkinMetallic ("Paint Metallic", Range(0, 1)) = 0.1
        _SkinSmoothness ("Paint Smoothness", Range(0, 1)) = 0.35

        [Header(Wear)]
        _WearMask ("Wear Mask (R, white = wears first)", 2D) = "black" {}
        _WearAmount ("Wear Amount (0 new, 1 worn)", Range(0, 1)) = 0
        _WearSoftness ("Wear Edge Softness", Range(0.01, 0.5)) = 0.15
        _WearColor ("Worn Metal / Grime Colour", Color) = (0.42, 0.43, 0.46, 1)
        _WearTint ("Worn Colour Strength", Range(0, 1)) = 0.7
        _WearMetallic ("Worn Metallic", Range(0, 1)) = 0.8
        _WearRoughen ("Worn Roughness", Range(0, 1)) = 0.5
        _WearStripSkin ("Skin Chipped By Wear", Range(0, 1)) = 1

        [Header(Glow)]
        [NoScaleOffset] _GlowMask ("Glow Mask: R windows, G engines", 2D) = "black" {}
        [HDR] _WindowColor ("Window Colour", Color) = (1, 0.85, 0.5, 1)
        _WindowIntensity ("Window Intensity", Range(0, 8)) = 0
        [HDR] _EngineColor ("Engine Colour", Color) = (0.4, 0.7, 1, 1)
        _EngineIntensity ("Engine Intensity (set from throttle)", Range(0, 16)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MaskMap);   SAMPLER(sampler_MaskMap);
        TEXTURE2D(_BumpMap);   SAMPLER(sampler_BumpMap);
        TEXTURE2D(_HeightMap); SAMPLER(sampler_HeightMap);
        TEXTURE2D(_Skin1Map);  SAMPLER(sampler_Skin1Map);
        TEXTURE2D(_Skin2Map);  SAMPLER(sampler_Skin2Map);
        TEXTURE2D(_WearMask);  SAMPLER(sampler_WearMask);
        TEXTURE2D(_GlowMask);  SAMPLER(sampler_GlowMask);

        // Same buffer in every pass so the SRP Batcher accepts the shader.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _WearMask_ST;
            half4 _BaseColor;
            half4 _Skin1Tint, _Skin2Tint, _WearColor, _WindowColor, _EngineColor;
            half _Metallic, _Smoothness, _OcclusionStrength, _BumpScale, _HeightScale;
            half _Skin1Strength, _Skin2Strength, _SkinMetallic, _SkinSmoothness;
            half _WearAmount, _WearSoftness, _WearTint, _WearMetallic, _WearRoughen, _WearStripSkin;
            half _WindowIntensity, _EngineIntensity;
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
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/ParallaxMapping.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3; // w = bitangent sign
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Displacement: shift the UV along the view ray by the height map (one-step parallax, so keep the depth small).
                half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
                half height = SAMPLE_TEXTURE2D(_HeightMap, sampler_HeightMap, input.uv).g;
                float2 uv = input.uv + ParallaxOffset1Step(height, _HeightScale, viewDirTS);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);

                // Wear: 0 -> nothing worn, 1 -> everything worn. The mask decides which areas go first.
                half wearMask = SAMPLE_TEXTURE2D(_WearMask, sampler_WearMask, TRANSFORM_TEX(uv, _WearMask)).r;
                half edge = lerp(1 + _WearSoftness, 0, _WearAmount);
                half wear = smoothstep(edge - _WearSoftness, edge, wearMask);

                half4 skin1 = SAMPLE_TEXTURE2D(_Skin1Map, sampler_Skin1Map, uv);
                half4 skin2 = SAMPLE_TEXTURE2D(_Skin2Map, sampler_Skin2Map, uv);
                half chip = 1 - wear * _WearStripSkin;
                half alpha1 = skin1.a * _Skin1Strength * chip;
                half alpha2 = skin2.a * _Skin2Strength * chip;

                half3 albedo = lerp(baseSample.rgb, skin1.rgb * _Skin1Tint.rgb, alpha1);
                albedo = lerp(albedo, skin2.rgb * _Skin2Tint.rgb, alpha2);
                half paint = saturate(alpha1 + alpha2);

                half metallic = lerp(mask.r * _Metallic, _SkinMetallic, paint);
                half smoothness = lerp(mask.a * _Smoothness, _SkinSmoothness, paint);

                half wornAmount = wear * _WearTint;
                albedo = lerp(albedo, _WearColor.rgb, wornAmount);
                metallic = lerp(metallic, _WearMetallic, wornAmount);
                smoothness *= 1 - wear * _WearRoughen;

                half3 glow = SAMPLE_TEXTURE2D(_GlowMask, sampler_GlowMask, uv).rgb;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = metallic;
                surface.smoothness = smoothness;
                surface.normalTS = normalTS;
                surface.occlusion = lerp(1, mask.g, _OcclusionStrength);
                surface.emission = glow.r * _WindowColor.rgb * _WindowIntensity + glow.g * _EngineColor.rgb * _EngineIntensity;
                surface.alpha = 1;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                half3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
                inputData.tangentToWorld = half3x3(input.tangentWS.xyz, bitangent, input.normalWS);
                inputData.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(surface.normalTS, inputData.tangentToWorld));
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return half4(color.rgb, 1);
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

        // Depth prepass / priming: without it the ship is missing from depth and draws broken (same reason as ScaledBody).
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

            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
