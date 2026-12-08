// Kept for later, not used by the game. The "Ink abyss" rift: a black pool with smoke and threads of light dragged round it, drawn on a camera-facing quad.
// Port of look 5 in Design/VFX/BlackHole_Concepts/concepts.template.html (the earlier ray-marched black hole is kept
// there as JumpRift_realistic.shader.txt). The quad's scale sets the size.
// Needs the URP asset's Opaque Texture (the dragged background).
Shader "AstralDeep/JumpRiftInkAbyss"
{
    Properties
    {
        _RiftOpen ("Open", Range(0, 1)) = 1
        _Collapse ("Implode", Range(0, 1)) = 0
        _EntryFlash ("Entry Flash", Range(0, 1.5)) = 0
        _Ripple ("Closing Ripple", Range(0, 1)) = 0
        _RippleStrength ("Ripple Bend", Range(0, 0.4)) = 0.22
        _InkColor ("Ink Light", Color) = (0.38, 0.18, 0.95, 1)
        _HotColor ("Ink Light 2", Color) = (1, 0.32, 0.7, 1)
        _SpinSpeed ("Spin", Range(0, 2)) = 0.35
        _Drag ("Background Drag", Range(0, 0.3)) = 0.09
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "DisableBatching" = "True" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _RiftOpen;
                float _Collapse;
                float _EntryFlash;
                float _Ripple;
                float _RippleStrength;
                float4 _InkColor;
                float4 _HotColor;
                float _SpinSpeed;
                float _Drag;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD1;
                float2 quadP : TEXCOORD0;
            };

            float3 ObjectAxis(int column)
            {
                float4x4 m = GetObjectToWorldMatrix();
                return float3(m[0][column], m[1][column], m[2][column]);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float size = length(ObjectAxis(0));
                float3 positionWS = ObjectAxis(3) + (UNITY_MATRIX_V[0].xyz * input.positionOS.x + UNITY_MATRIX_V[1].xyz * input.positionOS.y) * size;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.quadP = input.positionOS.xy * 2.0;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float value = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 6; i++)
                {
                    value += amp * Noise(p);
                    p = p * 2.03 + float2(1.7, 9.2);
                    amp *= 0.5;
                }
                return value;
            }

            // Half the quad's height on screen, in UV.
            float HalfQuadUV()
            {
                return 0.25 * length(ObjectAxis(0)) * abs(UNITY_MATRIX_P[1][1]) / distance(GetCameraPositionWS(), ObjectAxis(3));
            }

            // The hole's closing wave: two rings that bend, split and magnify what is behind them, adding no light of their own.
            // Returns the screen offset; mask says where the bent picture replaces the straight one.
            float2 Ripple(float2 quadP, out float mask)
            {
                float quadLength = length(quadP);
                float bend = 0.0;
                mask = 0.0;
                for (int i = 0; i < 2; i++)
                {
                    float band = (quadLength - (_Ripple - i * 0.22) * 0.95) / 0.11;
                    float envelope = exp(-band * band) / (1 + i);
                    bend += band * envelope * 2.33;
                    mask = max(mask, envelope);
                }
                float life = smoothstep(0.0, 0.08, _Ripple) * (1.0 - smoothstep(0.55, 1.0, _Ripple)) * smoothstep(1.0, 0.85, quadLength);
                mask = saturate(mask * 3.0) * life;

                float2 offset = quadP / max(quadLength, 1e-4) * bend * life * _RippleStrength * HalfQuadUV();
                offset.x *= _ScreenParams.y / _ScreenParams.x;
                return offset;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float quadLength = length(input.quadP);
                float quadFade = smoothstep(0.99, 0.72, quadLength);
                clip(quadFade - 0.001);

                // A short swell before the hole shrinks away.
                float gulp = 1.0 + 0.14 * sin(saturate(_Collapse / 0.18) * PI) * (1.0 - step(0.18, _Collapse));
                float shrink = pow(max(1.0 - smoothstep(0.16, 0.88, _Collapse), 0.0), 2.1);
                float activeScale = smoothstep(0.0, 1.0, _RiftOpen) * gulp * shrink;

                float rippleMask;
                float2 ripple = Ripple(input.quadP, rippleMask);
                float2 screenUV = input.screenPos.xy / input.screenPos.w;

                if (activeScale <= 0.004)
                {
                    clip(rippleMask - 0.01);
                    float3 bent = float3(
                        SampleSceneColor(clamp(screenUV - ripple * 1.15, 0.002, 0.998)).r,
                        SampleSceneColor(clamp(screenUV - ripple, 0.002, 0.998)).g,
                        SampleSceneColor(clamp(screenUV - ripple * 0.85, 0.002, 0.998)).b);
                    return half4(bent * (1.0 + 0.6 * rippleMask), rippleMask);
                }

                // The look was drawn in units of 0.62 quad heights; everything grows and shrinks with the hole.
                float2 q = input.quadP * 0.62 / activeScale;
                float r = length(q);
                float time = fmod(_Time.y, 600.0);

                // Wound tighter toward the middle, and wound hard again while it opens or collapses.
                float turn = 1.7 / (r * 3.2 + 0.34) - time * _SpinSpeed + _Collapse * 6.5 + (1.0 - saturate(_RiftOpen)) * 3.0;
                float2 w = float2(cos(turn) * q.x - sin(turn) * q.y, sin(turn) * q.x + cos(turn) * q.y);
                float2 warp = float2(Fbm(w * 5.0 + time * 0.11), Fbm(w * 5.0 + 7.3 - time * 0.09));
                float n = Fbm(w * 7.0 + warp * 3.2);

                float edge = r - 0.24 - (n - 0.5) * 0.36;
                float smoke = smoothstep(0.2, -0.05, edge);
                float filament = pow(max(1.0 - abs(Fbm(w * 9.0 + warp * 4.0) * 2.0 - 1.0), 0.0), 9.0);
                float core = smoothstep(0.045, -0.02, r - 0.105 - (Fbm(w * 4.0 + 3.0) - 0.5) * 0.09);

                float3 ink = LinearToSRGB(_InkColor.rgb);
                float3 light = lerp(ink, LinearToSRGB(_HotColor.rgb), smoothstep(0.35, 0.7, warp.x)) * filament * smoothstep(0.2, 0.0, abs(edge + 0.01)) * 1.5;
                light += lerp(ink, float3(0.45, 0.3, 1.0), 0.5) * exp(-abs(edge) / 0.022) * 0.55 * smoothstep(0.35, 0.7, n);
                light += float3(0.95, 0.9, 1.0) * filament * filament * filament * exp(-abs(edge) / 0.018);
                light *= (1.0 + _EntryFlash * 1.5) * (1.0 - core);

                float drag = exp(-r * 3.0);
                float2 offset = (warp - 0.5) * _Drag * drag * activeScale / 0.62 * HalfQuadUV();
                offset.x *= _ScreenParams.y / _ScreenParams.x;
                float3 background = LinearToSRGB(SampleSceneColor(clamp(screenUV - ripple + offset, 0.002, 0.998)));

                float3 col = lerp(background, float3(0.012, 0.004, 0.03), smoke);
                col = lerp(col + light, 0.0, core);

                float alpha = max(max(smoke, core), saturate(max(light.r, max(light.g, light.b)) * 2.0));
                alpha = max(alpha, saturate(drag * 2.5 - 0.3));
                // The look is blended as written (sRGB); the project renders linear.
                return half4(SRGBToLinear(saturate(col)), max(alpha * quadFade, rippleMask));
            }
            ENDHLSL
        }
    }
}
