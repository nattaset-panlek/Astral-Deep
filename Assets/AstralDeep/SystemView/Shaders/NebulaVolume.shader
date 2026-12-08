// A gas cloud ray-marched inside a unit cube. Port of the WebGL "volumetric dark nebula" study: the seed places the anchor
// points and picks one of five shapes (arc, pillars, swirl, shell, clusters); the shared noise texture tears them into wisps.
// Positions below are in "cloud space": the cube is [-1, 1] and the gas always ends inside radius 0.97, so no face cuts it.
Shader "AstralDeep/NebulaVolume"
{
    Properties
    {
        [NoScaleOffset] _NoiseTex ("Noise (Astral Deep > Bake Nebula Noise)", 3D) = "" {}
        [Header(Colour)]
        _CoreColor ("Core", Color) = (0.437, 0.527, 0.694, 1)
        _RimColor ("Rim", Color) = (0.832, 0.915, 1, 1)
        _AccentColor ("Accent", Color) = (0.844, 0.694, 0.832, 1)
        _Exposure ("Exposure", Range(0, 4)) = 1.28
        [Header(Gas)]
        _Extinction ("Density", Range(0.5, 8)) = 3.45
        _Cavity ("Cavities", Range(0, 2)) = 0.92
        _Filament ("Filaments", Range(0, 2.5)) = 1.55
        _GasGlow ("Inner Glow", Range(0, 2.5)) = 1.08
        _Rim ("Rim Light", Range(0, 4)) = 1.92
        _Warp ("Warp", Range(0, 2)) = 1.15
        _Micro ("Fine Erosion", Range(0, 2)) = 0.88
        [Header(Quality)]
        _Steps ("Steps (cost)", Range(8, 64)) = 32
        [Header(Set by the seed)]
        _ShapeSeed ("Seed", Integer) = 17
        _ShapeParams ("Spread, Stretch, Bend, Angle", Vector) = (0.9, 1.1, 0.68, 0.45)
    }
    SubShader
    {
        // Same queue as the atmospheres and the corona, so they and the clouds sort by distance.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front // back faces, so the cloud still draws with the camera inside it
            ZWrite Off
            Blend One SrcAlpha, Zero One // rgb = light the gas adds, alpha = how much of the background gets through
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Planet/PlanetCommon.hlsl"

            TEXTURE3D(_NoiseTex);
            SAMPLER(sampler_linear_repeat);

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _RimColor;
                half4 _AccentColor;
                float _Exposure;
                float _Extinction;
                float _Cavity;
                float _Filament;
                float _GasGlow;
                float _Rim;
                float _Warp;
                float _Micro;
                float _Steps;
                int _ShapeSeed;
                float4 _ShapeParams;
            CBUFFER_END

            #define SPREAD _ShapeParams.x
            #define STRETCH _ShapeParams.y
            #define BEND _ShapeParams.z
            #define ANGLE _ShapeParams.w
            #define CLOUD_RADIUS 0.97
            #define ARC 1
            #define PILLARS 2
            #define SWIRL 3
            #define SHELL 4

            // Everything the seed decides. The same for the whole cloud, so the vertex stage works it out once per corner.
            struct Shape
            {
                nointerpolation float4 a0 : TEXCOORD1; // point + radius
                nointerpolation float4 a1 : TEXCOORD2;
                nointerpolation float4 a2 : TEXCOORD3;
                nointerpolation float4 a3 : TEXCOORD4;
                nointerpolation float4 b0 : TEXCOORD5; // arc, pillars: the capsule's other end. Others: stretch + weight
                nointerpolation float4 b1 : TEXCOORD6;
                nointerpolation float4 b2 : TEXCOORD7;
                nointerpolation float4 b3 : TEXCOORD8;
                nointerpolation float3x3 rotation : TEXCOORD9; // 9, 10, 11; use as mul(p, rotation)
                nointerpolation float4 noiseShift : TEXCOORD12; // w: shape kind
                nointerpolation float4 accentAxis : TEXCOORD13; // w: spin direction, -1 or 1
                nointerpolation float4 openDir : TEXCOORD14; // w: asymmetry
            };

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 position : TEXCOORD0; // cloud space
                Shape shape;
            };

            uint Pcg(uint v)
            {
                uint state = v * 747796405u + 2891336453u;
                uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
                return (word >> 22u) ^ word;
            }

            // The seed's random number at the given place, 0 to just under 1. Whole-number maths on purpose: the study's float hash
            // rounds differently per graphics card, which gave the same seed another shape. Changing a place changes every nebula.
            float Roll(uint place)
            {
                return (Pcg(Pcg((uint)_ShapeSeed) + place) >> 8u) / 16777216.0;
            }

            float3 Roll3(uint place)
            {
                return float3(Roll(place), Roll(place + 1u), Roll(place + 2u));
            }

            float3x3 Rotation(float rx, float ry, float rz)
            {
                float sx, cx, sy, cy, sz, cz;
                sincos(rx, sx, cx);
                sincos(ry, sy, cy);
                sincos(rz, sz, cz);
                float3x3 mx = float3x3(1, 0, 0, 0, cx, -sx, 0, sx, cx);
                float3x3 my = float3x3(cy, 0, sy, 0, 1, 0, -sy, 0, cy);
                float3x3 mz = float3x3(cz, -sz, 0, sz, cz, 0, 0, 0, 1);
                return mul(mz, mul(mx, my));
            }

            void Pillar(uint place, float side, float3 base, float lengthScale, float radius, out float4 a, out float4 b)
            {
                float3 h = Roll3(place);
                float3 foot = clamp(base + float3(side * SPREAD + (h.x - 0.5) * 0.14, (h.y - 0.5) * 0.14, (h.z - 0.5) * 0.26 * SPREAD), -0.56, 0.56);
                float3 dir = normalize(float3((h.x - 0.5) * (0.65 + 0.55 * BEND), 0.85 + h.y * 0.4, (h.z - 0.5) * (0.65 + 0.45 * BEND)));
                a = float4(foot, radius * lerp(0.95, 1.35, h.y));
                b = float4(clamp(foot + dir * lengthScale * lerp(0.58, 1.18, Roll(place + 3u)), -0.62, 0.62), radius * lerp(0.38, 0.72, h.z));
            }

            void Blob(uint place, out float4 a, out float4 b)
            {
                float spreadRadius = clamp(0.44 * SPREAD, 0.16, 0.56);
                float radius = clamp(0.34 * lerp(1.12, 0.72, (SPREAD - 0.25) / 1.20), 0.16, 0.44);
                float3 u = Roll3(place);
                float3 v = Roll3(place + 3u);
                a = float4(clamp(normalize(u - 0.5 + 0.01) * spreadRadius * lerp(0.28, 1.0, v.x), -0.54, 0.54), radius * lerp(0.64, 1.24, v.y));
                b = float4(lerp(0.75, 1.45, v.z) * sqrt(STRETCH), lerp(0.75, 1.45, u.x) / sqrt(max(STRETCH * 0.85, 0.35)), lerp(0.80, 1.35, u.y), lerp(0.68, 1.15, u.z));
            }

            Shape BuildShape()
            {
                Shape s;
                int kind = (int)(Roll(0) * 5.0) + 1;
                float spin = Roll(1) > 0.5 ? 1.0 : -1.0;
                float asymmetry = lerp(0.65, 1.35, Roll(2));
                s.rotation = Rotation((Roll(3) - 0.5) * 1.85, (Roll(4) - 0.5) * 2.40, ANGLE + Roll(5) * TWO_PI);
                s.noiseShift = float4(Roll3(6) * 0.85, kind);
                s.accentAxis = float4(normalize(Roll3(9) - 0.5 + float3(0.01, 0.02, 0.0)), spin);
                s.openDir = float4(normalize(Roll3(12) - 0.5 + float3(0.05, 0.01, 0.0)), asymmetry);

                if (kind == ARC)
                {
                    // A curved spine of three capsules and one loose tendril.
                    float span = clamp(0.46 * SPREAD * lerp(0.75, 1.15, (STRETCH - 0.35) / 1.85), 0.22, 0.62);
                    float thick = clamp(0.30 / sqrt(STRETCH), 0.14, 0.42);
                    float rise = (0.28 * BEND + 0.06) * spin;
                    float3 k0 = clamp(float3(-span, -rise * 0.85, -0.10 * BEND) + (Roll3(16) - 0.5) * float3(0.12, 0.22, 0.22), -0.62, 0.62);
                    float3 k1 = clamp(float3(-span * 0.32, rise * 0.55, 0.12 * BEND) + (Roll3(19) - 0.5) * float3(0.14, 0.24, 0.24), -0.60, 0.60);
                    float3 k2 = clamp(float3(span * 0.34, rise * 0.40, -0.08 * BEND) + (Roll3(22) - 0.5) * float3(0.14, 0.24, 0.24), -0.60, 0.60);
                    float3 k3 = clamp(float3(span, -rise * 0.75, 0.14 * BEND) + (Roll3(25) - 0.5) * float3(0.12, 0.22, 0.22), -0.62, 0.62);
                    float3 t0 = clamp(k1 + (Roll3(28) - 0.5) * 0.45 * SPREAD, -0.58, 0.58);
                    float3 t1 = clamp(t0 + (Roll3(31) - 0.5) * 0.48, -0.62, 0.62);
                    s.a0 = float4(k0, thick * 0.72 * asymmetry);
                    s.b0 = float4(k1, thick * 1.12);
                    s.a1 = float4(k1, thick * 1.10);
                    s.b1 = float4(k2, thick * 0.96);
                    s.a2 = float4(k2, thick * 0.95);
                    s.b2 = float4(k3, thick * 0.65 / asymmetry);
                    s.a3 = float4(t0, thick * 0.78);
                    s.b3 = float4(t1, thick * 0.46);
                }
                else if (kind == PILLARS)
                {
                    float3 base = (Roll3(16) - 0.5) * float3(0.32, 0.24, 0.24) + float3(0.0, -0.34, 0.0);
                    float lengthScale = clamp(0.46 * lerp(0.7, 1.25, (STRETCH - 0.35) / 1.85), 0.26, 0.64);
                    float radius = clamp(0.24 / sqrt(STRETCH * 0.85), 0.12, 0.34);
                    Pillar(19, -0.36, base, lengthScale, radius, s.a0, s.b0);
                    Pillar(23, -0.12, base, lengthScale, radius, s.a1, s.b1);
                    Pillar(27, 0.12, base, lengthScale, radius, s.a2, s.b2);
                    Pillar(31, 0.36, base, lengthScale, radius, s.a3, s.b3);
                }
                else
                {
                    Blob(16, s.a0, s.b0);
                    Blob(22, s.a1, s.b1);
                    Blob(28, s.a2, s.b2);
                    Blob(34, s.a3, s.b3);
                }
                return s;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.position = input.positionOS.xyz * 2.0;
                output.shape = BuildShape();
                return output;
            }

            float4 SampleNoise(float3 uvw)
            {
                return SAMPLE_TEXTURE3D_LOD(_NoiseTex, sampler_linear_repeat, uvw, 0);
            }

            float SmoothMax(float a, float b, float k)
            {
                float h = max(k - abs(a - b), 0.0) / max(k, 1e-4);
                return max(a, b) + h * h * k * 0.25;
            }

            float Capsule(float3 p, float4 a, float4 b)
            {
                float3 pa = p - a.xyz;
                float3 ba = b.xyz - a.xyz;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-4));
                return smoothstep(1.18, 0.08, length(pa - ba * h) / max(lerp(a.w, b.w, h), 0.04));
            }

            float Ellipsoid(float3 p, float4 a, float4 b, float outer, float inner)
            {
                return smoothstep(outer, inner, length((p - a.xyz) * b.xyz) / max(a.w, 0.10));
            }

            // x density, y filament walls, z glowing gas in the cavities, w accent colour.
            float4 SampleCloud(float3 p, Shape s)
            {
                float r = length(p);
                float3 q = mul(p, s.rotation);
                float4 macro = SampleNoise(q * 0.46 + s.noiseShift.xyz);

                float noisyR = r + (macro.r - 0.5) * 0.28 + (macro.g - 0.5) * 0.16;
                float contain = smoothstep(0.95, 0.36, noisyR) * smoothstep(CLOUD_RADIUS, 0.72, r);
                if (contain < 0.002)
                    return 0;

                float3 warp = (macro.rga - 0.5) * float3(0.38, 0.34, 0.32) * _Warp;
                float4 detail = SampleNoise((q + warp) * 0.88 + s.noiseShift.xyz * 1.37);
                float3 w = q + warp * 0.52 + (detail.rga - 0.5) * 0.12 * _Warp;

                int kind = (int)s.noiseShift.w;
                float spin = s.accentAxis.w;
                float envelope = 0.0;
                float shellRim = 0.0;
                float layers;
                if (kind == ARC || kind == PILLARS)
                {
                    float k = kind == ARC ? 0.22 : 0.14;
                    envelope = SmoothMax(envelope, Capsule(w, s.a0, s.b0), k);
                    envelope = SmoothMax(envelope, Capsule(w, s.a1, s.b1), k);
                    envelope = SmoothMax(envelope, Capsule(w, s.a2, s.b2), k);
                    envelope = SmoothMax(envelope, Capsule(w, s.a3, s.b3), k);
                    layers = kind == ARC ? q.y + q.z * 0.35 : q.x * 0.85 + q.z * 0.45;
                }
                else if (kind == SWIRL)
                {
                    float rXY = length(w.xy);
                    float sn, cs;
                    sincos(rXY * (1.35 + 2.35 * BEND) * spin, sn, cs);
                    float3 arm = float3(cs * w.x - sn * w.y, sn * w.x + cs * w.y, w.z) / float3(
                        clamp(0.68 * SPREAD * sqrt(max(STRETCH, 0.35)), 0.28, 0.85),
                        clamp(0.28 / sqrt(max(STRETCH * 0.85, 0.35)), 0.14, 0.44),
                        clamp(0.36 * lerp(0.8, 1.15, SPREAD * 0.65), 0.18, 0.52));
                    float knots = max(Ellipsoid(w, s.a0, s.b0, 1.12, 0.10), Ellipsoid(w, s.a1, s.b1, 1.12, 0.10));
                    envelope = SmoothMax(smoothstep(1.06, 0.06, dot(arm, arm)), knots * 0.88, 0.18);
                    layers = rXY * 1.8 + atan2(w.y, w.x + 1e-4) * 0.35;
                }
                else if (kind == SHELL)
                {
                    float shellR = clamp(0.34 + 0.22 * SPREAD, 0.22, 0.60);
                    float thick = clamp(0.26 / sqrt(max(STRETCH, 0.4)), 0.12, 0.36);
                    float rShell = length(w * float3(1.0, lerp(0.82, 1.24, s.openDir.w - 0.65), lerp(0.86, 1.22, Roll(15))));
                    float offShell = abs(rShell - shellR);
                    float ring = smoothstep(thick, 0.02, offShell);
                    float bend = saturate(BEND * 0.72);
                    float open = smoothstep(lerp(0.92, -0.15, bend), lerp(0.35, -0.72, bend), dot(normalize(w + float3(1e-4, 0, 0)), s.openDir.xyz));
                    envelope = SmoothMax(ring * lerp(0.10, 1.0, open), Ellipsoid(w, s.a0, s.b0, 1.15, 0.12) * 0.72, 0.16);
                    shellRim = ring * smoothstep(0.05, 0.55, open) * (1.0 - smoothstep(0.0, thick * 0.6, offShell));
                    layers = rShell * 2.2;
                }
                else // clusters
                {
                    float k = lerp(0.24, 0.05, saturate((SPREAD - 0.35) / 1.05));
                    float3 c = w;
                    c.y -= (c.x * c.x - 0.12) * 0.38 * BEND * spin;
                    envelope = SmoothMax(envelope, Ellipsoid(c, s.a0, s.b0, 1.16, 0.08) * s.b0.w, k);
                    envelope = SmoothMax(envelope, Ellipsoid(c, s.a1, s.b1, 1.16, 0.08) * s.b1.w, k);
                    envelope = SmoothMax(envelope, Ellipsoid(c, s.a2, s.b2, 1.16, 0.08) * s.b2.w, k);
                    envelope = SmoothMax(envelope, Ellipsoid(c, s.a3, s.b3, 1.16, 0.08) * s.b3.w, k);
                    layers = q.y * 0.7 + q.x * 0.5;
                }

                envelope = clamp(envelope, 0.0, 1.2) * contain;
                if (envelope < 0.002)
                    return 0;

                float strata = 0.48 + 0.52 * sin(layers * 7.2 + (macro.r - 0.5) * 3.4 + detail.a * 1.4);
                strata = lerp(0.64, pow(max(strata, 0.0001), 1.35), 0.70);
                float cloud = smoothstep(0.20, 0.82, macro.r * 0.54 + detail.r * 0.56) * strata;
                float cavity = 1.0 - smoothstep(0.18, 0.76, lerp(macro.g, detail.g, 0.58));
                float density = max(0.0, cloud - cavity * 0.52 * _Cavity - (detail.a - 0.42) * 0.46 * _Micro) * envelope;

                float wall = saturate(detail.b * 0.76 + macro.b * 0.36);
                float edge = smoothstep(0.012, 0.22, density) * smoothstep(0.84, 0.12, density);
                float filament = pow(max(wall, 0.0001), 1.6) * (0.35 + 1.45 * edge) * envelope + shellRim * 0.42 * contain;
                density += filament * 0.24 * clamp(_Filament, 0.2, 2.2);

                float gas = (cavity * envelope + shellRim * 0.35) * smoothstep(0.05, 0.65, macro.r);
                float accent = smoothstep(0.28, 0.76, macro.a * 0.60 + detail.r * 0.40) * smoothstep(-0.70, 0.75, dot(q, s.accentAxis.xyz) + 0.15);
                return float4(density, filament, gas, accent);
            }

            // A cheap look toward the star: how much gas shades this point.
            float ShadeDensity(float3 p, Shape s)
            {
                float4 n = SampleNoise(mul(p, s.rotation) * 0.52 + s.noiseShift.xyz);
                return max(0.0, n.r * 0.85 + n.b * 0.25 - (1.0 - n.g) * 0.32 * _Cavity) * smoothstep(0.95, 0.22, length(p));
            }

            float3 Aces(float3 x)
            {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 camera = TransformWorldToObject(_WorldSpaceCameraPos) * 2.0;
                float3 dir = normalize(input.position - camera);
                // March from the ray's closest point to the centre, not from the camera: from far away that keeps float precision.
                float3 closest = input.position - dir * dot(input.position, dir);
                float inside = CLOUD_RADIUS * CLOUD_RADIUS - dot(closest, closest);
                if (inside <= 0.0)
                    return half4(0, 0, 0, 1);
                float end = sqrt(inside);
                float t = max(-end, dot(camera, dir));
                if (t >= end)
                    return half4(0, 0, 0, 1);

                int steps = (int)_Steps;
                float stepSize = (end - t) / steps;
                t += stepSize * PlanetDither(input.positionCS.xy);

                float3 toStar = TransformWorldToObjectDir(PlanetStarDirection(TransformObjectToWorld(float3(0, 0, 0))));
                const float g = 0.42;
                float phase = (1.0 - g * g) / (4.0 * PI * pow(max(0.05, 1.0 + g * g - 2.0 * g * dot(dir, toStar)), 1.5));
                float phaseBoost = 0.65 + phase * 1.15;

                float3 light = 0.0;
                float through = 1.0;
                [loop]
                for (int i = 0; i < steps && t < end; i++)
                {
                    float3 p = closest + dir * t;
                    float4 cloud = SampleCloud(p, input.shape);
                    if (cloud.x < 0.0045)
                    {
                        t += stepSize * 2.5; // empty: stride over it
                        continue;
                    }

                    float beer = exp(-ShadeDensity(p + toStar * 0.14, input.shape) * _Extinction * 1.5);
                    float rim = beer * (0.30 + 1.38 * (1.0 - exp(-cloud.x * 4.4))) * phaseBoost;
                    float3 scatter = _CoreColor.rgb * (0.14 + 0.28 * beer)
                        + lerp(_RimColor.rgb, _AccentColor.rgb, cloud.w * 0.68) * (rim * _Rim * 0.74)
                        + lerp(_RimColor.rgb * 1.38, _AccentColor.rgb * 1.25, cloud.w * 0.55) * (cloud.y * _Filament * (0.38 + rim * 1.35) * _Rim * 0.50)
                        + lerp(_CoreColor.rgb, _AccentColor.rgb, cloud.w * 0.50) * (cloud.z * _GasGlow * 0.28 * beer);

                    float stepThrough = exp(-cloud.x * _Extinction * 2.15 * stepSize);
                    light += through * scatter * (1.0 - stepThrough);
                    through *= stepThrough;
                    if (through < 0.02)
                    {
                        through = 0.0;
                        break;
                    }
                    t += stepSize;
                }
                // The game's volume profile has no tonemapping, so the cloud brings its own. Drop this if the profile gets one.
                return half4(Aces(light * _Exposure), through);
            }
            ENDHLSL
        }
    }
}
