// The warp drive's picture: straight shafts of blue light and fine needles of starlight run out from the heading,
// all of it added on top of what the scaled-space camera drew. That picture is left alone: bending it needs light
// from off screen, and folding the screen back for it showed copies of any planet or star nearby.
// Everything is laid out by angle from the heading, so it holds still in the world while the camera orbits;
// lines of constant angle round that axis are straight on screen from every side.
Shader "AstralDeep/Warp Stretch"
{
    Properties
    {
        [HDR] _Deep ("Light, deep blue", Color) = (0.01, 0.03, 0.2, 1)
        [HDR] _Blue ("Light, blue", Color) = (0.03, 0.17, 0.75, 1)
        [HDR] _Cyan ("Light, pale blue", Color) = (0.16, 0.55, 1.1, 1)
        _Streams ("Shaft brightness", Range(0, 3)) = 1
        _Stars ("Starlight brightness", Range(0, 3)) = 1
        _StarAmount ("Starlight amount (0 = none)", Range(0, 4)) = 1
        _StarLength ("Starlight length (0 = dots)", Range(0, 4)) = 1
        _Flatten ("Squash top and bottom", Range(0.3, 1)) = 0.58
        _Core ("Core brightness", Range(0, 4)) = 1
        [HDR] _Glow ("Heading glow", Color) = (0.55, 0.8, 1.3, 1)
        [HDR] _FlashColor ("Flash", Color) = (0.3, 0.45, 0.85, 1)
    }
    SubShader
    {
        // Before the other transparents, so orbit lines and clouds stay on top.
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "RenderType" = "Transparent" }
        Pass
        {
            // Light only.
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep;
                float4 _Blue;
                float4 _Cyan;
                float _Streams;
                float _Stars;
                float _StarAmount;
                float _StarLength;
                float _Flatten;
                float _Core;
                float4 _Glow;
                float4 _FlashColor;
            CBUFFER_END

            float _Strength;
            float _Length;
            float _Travel;
            float _Flash;
            float4 _Heading;
            float4 _Side;
            float4 _Up;
            float4 _Tan;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 ndc : TEXCOORD0; // y up, whatever the platform does to clip space
            };

            Varyings Vert(float3 position : POSITION)
            {
                Varyings output;
                output.positionCS = float4(position.x, position.y * _ProjectionParams.x, UNITY_NEAR_CLIP_VALUE, 1);
                output.ndc = position.xy;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + float3(0.1, 0.2, 0.3));
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(
                    lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + 1), f.x), f.y),
                    f.z);
            }

            float Fbm(float3 p)
            {
                return Noise(p) * 0.57 + Noise(p * 2.03 + 11.7) * 0.29 + Noise(p * 4.11 + 5.3) * 0.14;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float strength = _Strength;
                float2 ndc = input.ndc;
                float3 ray = normalize(float3(ndc * _Tan.xy, 1));
                float3 heading = normalize(_Heading.xyz);
                float cosine = clamp(dot(ray, heading), -1, 1);
                float angle = acos(cosine);
                float3 across = normalize(ray - heading * cosine + float3(1e-5, 0, 0));
                float around = atan2(dot(ray, _Up.xyz), dot(ray, _Side.xyz));
                // Runs from far ahead to far behind and stretches both ends, as lines of flow do.
                float along = log(max(tan(angle * 0.5), 0.004));

                float flow = strength * smoothstep(0.05, 0.75, strength);
                float behind = smoothstep(0.02, 0.5, PI - angle);
                float open = smoothstep(0.01, 0.16, angle) * behind;
                // Constant along a ray and different round the axis: nothing here can bend.
                // The pattern is squashed toward the ship's level plane; rays stay rays, they only crowd to the sides.
                float2 level = float2(dot(across, _Side.xyz), dot(across, _Up.xyz));
                level = normalize(level + float2(1e-5, 0));
                float2 squashed = float2(level.x, level.y / _Flatten);
                float spread = dot(squashed, squashed);
                float2 ring = squashed / sqrt(spread);
                float turn = atan2(ring.y, ring.x);

                // Broad soft shafts, finer rays and hair lines, each added over the last.
                float shaft = smoothstep(0.38, 0.78, Fbm(float3(ring * 3.2, along * 0.3 - _Travel * 0.7)));
                float beam = saturate((Fbm(float3(ring * 13, along * 0.55 - _Travel * 2.2)) - 0.48) * 3);
                float fine = saturate((Noise(float3(ring * 48, along * 0.9 - _Travel * 4)) - 0.58) * 2.6);
                float3 light = _Blue.rgb * (shaft * 0.7) + _Cyan.rgb * (beam * beam * (0.1 + shaft * 0.7) + fine * fine * (0.1 + shaft) * 0.7);
                light *= (0.3 + 1.2 * exp(-angle * 1.4)) * (0.45 + 0.9 * level.x * level.x);
                light += _Deep.rgb * ((0.35 + exp(-angle * 1.3)) * behind);
                float3 added = light * (open * _Streams * flow) + _Deep.rgb * (behind * flow * 0.15);

                // Starlight: thin needles, a pixel or two wide, tapering behind a bright leading end.
                float pixel = 2 * _Tan.y / _ScreenParams.y;
                for (int layer = 0; layer < 2; layer++)
                {
                    float count = 150 + layer * 170;
                    float column = floor(turn / TWO_PI * count);
                    float seed = Hash(float3(column, layer, 3));
                    // Past 1 the stretches get longer, and more of them lit, so the number on screen and their speed hold.
                    float longer = max(_StarLength, 1);
                    float run = (along * (1.3 + seed) - _Travel * (3 + 4 * Hash(float3(column, layer, 5)))) / longer + seed * 31;
                    float part = floor(run);
                    float lit = step(1 - 0.24 * _StarAmount * longer, Hash(float3(column, part, layer + 9)));
                    float tail = lerp(0.03, 0.75, saturate(strength * _Length)) * (0.4 + 0.6 * Hash(float3(part, column, 13)));
                    tail = max(tail * min(_StarLength, 1), 0.012);
                    float back = 0.9 - frac(run);
                    float middle = (column + 0.2 + 0.6 * Hash(float3(column, layer, 7))) / count * TWO_PI;
                    // dturn / daround, to keep the width in pixels where the squash packs or spreads them.
                    float apart = (turn - middle) * sin(angle) * _Flatten * spread / (pixel * (1.3 - 0.4 * layer));
                    float needle = exp(-apart * apart) * saturate(1 - back / tail) * smoothstep(0, 0.02 / longer, back) * lit;
                    float3 tint = lerp(_Cyan.rgb, float3(0.8, 0.92, 1), seed * seed);
                    added += tint * (needle * (1.35 - 0.7 * layer) * strength * open * _Stars);
                }

                // The point being flown into: a white heart in a flat bloom, with a thin blade of light across it.
                float flat = angle * sqrt(spread);
                float core = exp(-flat * flat * 110) * 2.6 + exp(-flat * 7) * 0.7;
                float blade = exp(-abs(angle * level.y) * 45) * exp(-angle * 3.2) * 0.9;
                added += (_Glow.rgb * (core + blade) + float3(1, 1, 1) * (exp(-flat * flat * 420) * 2)) * (flow * behind * _Core);
                added += _FlashColor.rgb * _Flash * (0.35 + 0.65 * exp(-angle * 1.5));
                return half4(added, 0);
            }
            ENDHLSL
        }
    }
}
