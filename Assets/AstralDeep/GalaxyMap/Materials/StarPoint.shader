// A round glow facing the camera. Mesh: one quad per star, all four vertices at the star, uv = corner (-1, 1).
Shader "AstralDeep/StarPoint"
{
    Properties
    {
        _BaseColor ("Color (times vertex color)", Color) = (1, 1, 1, 1)
        _Size ("Radius (world units)", Float) = 2.5
        _MinPixels ("Smallest radius (pixels)", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Size;
                float _MinPixels;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 corner : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 corner : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 view = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                // The floor in pixels keeps far stars visible when zoomed out.
                float perPixel = -view.z * 2 / (abs(UNITY_MATRIX_P._m11) * _ScaledScreenParams.y);
                view.xy += input.corner * max(_Size, _MinPixels * perPixel);
                output.positionCS = TransformWViewToHClip(view);
                output.color = input.color * _BaseColor;
                output.corner = input.corner;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float r = length(input.corner);
                float core = smoothstep(0.4, 0.28, r);
                float glow = saturate(1 - r);
                half4 color = input.color;
                color.rgb += core * 0.35;
                color.a *= saturate(core + glow * glow * 0.7);
                return color;
            }
            ENDHLSL
        }
    }
}
