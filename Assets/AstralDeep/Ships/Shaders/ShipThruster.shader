// Steady-light thruster plume, raymarched inside a closed hexagonal prism (ThrusterMesh):
// z runs 0 (nozzle) to 1 (tip), the glow is a circle of radius 0.5 around z. No noise, ripples, flicker or textures.
Shader "AstralDeep/ShipThruster"
{
    Properties
    {
        // Multiply the size each ship gives in Ship.json.
        _Width ("Size: Width", Range(0.2, 4)) = 1
        _Length ("Size: Length", Range(0.2, 4)) = 1
        _OuterColor ("Outer Glow", Color) = (0.114, 0.306, 0.847, 1)
        _MidColor ("Middle Energy", Color) = (0.133, 0.827, 0.933, 1)
        _CoreColor ("Core", Color) = (0.94, 0.976, 1, 1)
        _Power ("Power", Range(0, 1.5)) = 1
        _Softness ("Edge Softness", Range(0, 1)) = 0.25
        _CoreGain ("Core Intensity", Range(0.2, 1.6)) = 0.9
        _Steps ("Raymarch Steps", Range(6, 32)) = 14
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Thruster"
            Tags { "LightMode" = "UniversalForward" }
            // Back faces, so the plume still draws with the camera inside it.
            Cull Front
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OuterColor, _MidColor, _CoreColor;
                float _Power, _Softness, _CoreGain, _Steps, _Width, _Length;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            float3 Size() { return float3(_Width, _Width, _Length); }

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                // Only the drawn prism grows; the march below stays in the unit prism.
                o.positionCS = TransformObjectToHClip(positionOS.xyz * Size());
                o.positionOS = positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 ro = TransformWorldToObject(GetCameraPositionWS()) / Size();
                float3 ray = i.positionOS - ro;
                float tMax = length(ray);
                float3 rd = ray / max(tMax, 1e-5);

                // Where the ray enters the box around the glow.
                float3 inv = 1.0 / (abs(rd) < 1e-6 ? 1e-6 : rd);
                float3 near = min((float3(-0.5, -0.5, 0) - ro) * inv, (float3(0.5, 0.5, 1) - ro) * inv);
                float tStart = max(0.0, max(max(near.x, near.y), near.z));
                if (tStart >= tMax) discard;

                float dt = (tMax - tStart) / _Steps;
                // Densities were tuned on a plume 2.4 times longer than wide; measuring the step there keeps every size alike.
                float stepLen = length(rd * dt * float3(1, 1, 2.4));
                // Fixed per pixel, so the light never crawls.
                float jitter = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                float t = tStart + dt * jitter;

                float speedBoost = 0.2 + _Power * 1.48;
                float edgeInner = lerp(0.45, 0.0, _Softness);
                float tipCurve = lerp(1.15, 2.25, _Softness);

                float3 accum = 0;
                float trans = 1;
                int steps = (int)_Steps;

                [loop]
                for (int s = 0; s < steps; s++, t += dt)
                {
                    float3 p = ro + rd * t;
                    float y = p.z;
                    float r = length(p.xy) * 2.0;
                    if (y < 0.0 || y > 1.0 || r >= 1.0) continue;

                    float nozzleFade = smoothstep(0.0, 0.055, y);
                    float outer = smoothstep(1.0, edgeInner, r) * nozzleFade * pow(saturate(1.0 - y), tipCurve);
                    float coreDist = r / max(0.08, lerp(0.44, 0.16, y));
                    float core = exp(-coreDist * coreDist * 2.2) * nozzleFade * pow(saturate(1.0 - y), 1.55);

                    float density = (outer * 0.92 + core * 1.45) * speedBoost;
                    float3 colour = lerp(_OuterColor.rgb, _MidColor.rgb, smoothstep(0.14, 0.82, outer * 0.845 + core));
                    colour = lerp(colour, _CoreColor.rgb, saturate(core * _CoreGain));

                    accum += trans * colour * density * (0.72 + core * 2.65 * _CoreGain) * stepLen * 1.65;
                    trans *= exp(-outer * (0.42 + _Softness * 0.55) * stepLen * 0.92);
                }

                float3 final = 1.0 - exp(-accum * 1.15);
                float alpha = saturate(1.0 - trans + max(final.r, max(final.g, final.b)) * 0.65);
                return half4(final, alpha);
            }
            ENDHLSL
        }
    }
}
