// Lines drawn in pixels that no near or far plane can cut: ZClip False clamps their depth instead of clipping it, so planets
// in front still hide them. Mesh: one quad per segment, built by SystemLineMesh.
Shader "AstralDeep/SystemLine"
{
    Properties
    {
        _BaseColor ("Color (times vertex color)", Color) = (1, 1, 1, 1)
        _WidthPixels ("Width (pixels)", Range(0.5, 16)) = 1.5
        _DashPixels ("Dash Length (pixels, 0 = solid)", Range(0, 64)) = 0
        [HideInInspector] _DashCount ("Exact dash count, set by script (0 = use Dash Length)", Float) = 0
        _DashFill ("Dash Fill", Range(0.05, 0.95)) = 0.5
        _FadeStart ("Fade Start (1 unit = 1,000 km)", Float) = 0
        _FadeEnd ("Fade End (0 = no fade)", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest (Always = over planets)", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest [_ZTest]
            ZClip False

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _WidthPixels;
                float _DashPixels;
                float _DashCount;
                float _DashFill;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float3 toOtherEnd : TEXCOORD0;
                float3 segment : TEXCOORD1; // x: side (-1, 1), y: 1 at the segment's start and -1 at its end, z: 0 to 1 along the line
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 edge : TEXCOORD0; // x: pixels from the centre times w, y: w, z: 0 to 1 along the line
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float4 clip = TransformObjectToHClip(input.positionOS.xyz);
                float4 toOther = mul(UNITY_MATRIX_VP, float4(TransformObjectToWorldDir(input.toOtherEnd, false), 0));

                // Screen direction without dividing by w, so a segment that passes behind the camera keeps its direction.
                float2 direction = (toOther.xy * clip.w - clip.xy * toOther.w) * _ScaledScreenParams.xy * input.segment.y;
                direction /= max(length(direction), 1e-20);

                float pixels = (_WidthPixels * 0.5 + 1) * input.segment.x; // one extra pixel for the soft edge
                clip.xy += float2(-direction.y, direction.x) * pixels * 2 / _ScaledScreenParams.xy * clip.w;

                output.positionCS = clip;
                output.color = input.color * _BaseColor;
                output.edge = float3(pixels * clip.w, clip.w, input.segment.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = input.color;
                color.a *= saturate(_WidthPixels * 0.5 + 0.5 - abs(input.edge.x / input.edge.y));

                float perPixel = max(length(float2(ddx(input.edge.z), ddy(input.edge.z))), 1e-12);
                if (_DashPixels > 0 || _DashCount > 0)
                {
                    // Powers of two keep the dashes near the chosen length at any zoom and closed around the ring.
                    float count = _DashCount > 0 ? _DashCount : exp2(max(0, round(log2(_DashFill / (max(_DashPixels, 1) * perPixel)))));
                    // Dashes centred on whole numbers: both ends of an open line are drawn, never a gap.
                    float along = input.edge.z * count;
                    float fromCentre = abs(along - round(along));
                    color.a *= saturate((_DashFill * 0.5 - fromCentre) / (perPixel * count) + 0.5);
                }
                if (_FadeEnd > 0)
                    color.a *= 1 - smoothstep(_FadeStart, max(_FadeEnd, _FadeStart + 0.001), input.edge.y);
                return color;
            }
            ENDHLSL
        }
    }
}
