// Star corona: additive glow around the star with radial streamers. Drawn on the back faces of a bigger sphere, analytic (no loops).
// Even when far away it stays a soft halo, so the star glows with Bloom off.
Shader "AstralDeep/StarCorona"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Header(Style. Not set by the seed)]
        _Brightness ("Brightness", Range(0, 3)) = 1
        _WidthMultiplier ("Width", Range(0.5, 2)) = 1
        _Softness ("Falloff (higher = tighter)", Range(0.3, 3)) = 1
        _StreamerStrength ("Streamers", Range(0, 2)) = 1
        [Header(Seed data. Overwritten per body)]
        _StarTint ("Star Tint", Color) = (1, 0.8, 0.5, 1)
        _CoronaParams ("Scale, Power, Streamers, Brightness", Vector) = (1.4, 2.2, 0.6, 1)
        _NoiseOffset ("Noise Offset", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "PlanetCommon.hlsl"
            #include "PlanetNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _CoronaParams;
                float4 _NoiseOffset;
                half4 _StarTint;
                float _Brightness;
                float _WidthMultiplier;
                float _Softness;
                float _StreamerStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 center = _BodyParamsWS.xyz;
                float starR = _BodyParamsWS.w;
                float shellR = starR * _CoronaParams.x;
                float3 dir = normalize(input.positionWS - _WorldSpaceCameraPos);

                // Closest approach of the view ray to the star's centre: how far out from the limb this pixel is.
                float3 toCentre = center - _WorldSpaceCameraPos;
                float along = dot(toCentre, dir);
                float3 closest = _WorldSpaceCameraPos + dir * along - center;
                float impact = length(closest);
                float x = saturate((impact - starR) / max(shellR - starR, 1e-4)); // 0 at the limb, 1 at the shell edge
                float halo = pow(1.0 - x, _CoronaParams.y * _Softness);

                int tier = (int)(_BodyLodParams.x + 0.5);
                float streamers = 1.0;
                if (tier <= 1)
                {
                    // Plasma streamers: noise around the star's disc as seen from the camera, drifting slowly.
                    float3 right = UNITY_MATRIX_V[0].xyz;
                    float3 up = UNITY_MATRIX_V[1].xyz;
                    float angle = atan2(dot(closest, up), dot(closest, right));
                    float3 q = float3(cos(angle), sin(angle), _Time.y * 0.03) * 2.2 + _NoiseOffset.xyz;
                    float n = PlanetFbm(q, 2.0, 0.55, tier == 0 ? 3.0 : 2.0);
                    streamers = lerp(1.0, saturate(n * 2.0), saturate(_CoronaParams.z * _StreamerStrength) * (1.0 - x));
                }

                float fade = PlanetProximityFade(input.positionWS);
                half3 glow = _BaseColor.rgb * _StarTint.rgb * (halo * streamers * _CoronaParams.w * _Brightness * fade);
                return half4(glow, 1);
            }
            ENDHLSL
        }
    }
}
