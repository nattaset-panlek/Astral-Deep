// The jump black hole: a ray-marched Schwarzschild-style lens with a tilted accretion disk, drawn on a camera-facing quad.
// Port of the "BLACK HOLE" preset of dimensional_rift_warp_shader_prototype.html. All maths is in "study space": the
// prototype's right-handed units (the quad is 48 wide), i.e. the object's right, up and BACK. The object's forward (+Z)
// points away from the arriving ship; its scale times 1 unit quad times 48 sets the size.
// Needs the URP asset's Opaque Texture (the bent background).
Shader "AstralDeep/JumpRift"
{
    Properties
    {
        // Same hole, same light bending; only how it is painted changes.
        [Enum(Realistic, 0, Poster, 1, Violet, 2, Facets, 3, Ink, 4, Scope, 5, Quasar, 6)] _Look ("Look", Float) = 0
        _RiftOpen ("Open", Range(0, 1)) = 1
        _Collapse ("Implode", Range(0, 1)) = 0
        _EntryFlash ("Entry Flash", Range(0, 1.5)) = 0
        _Ripple ("Closing Ripple", Range(0, 1)) = 0
        _RippleStrength ("Ripple Bend", Range(0, 0.4)) = 0.22
        _DiskRadius ("Disk Radius", Range(3, 12)) = 7
        _Size ("Size", Range(0.5, 2)) = 1
        // Widens the quad it is drawn on, for a disk or jets that would otherwise be cut off.
        _Reach ("Reach", Range(1, 2)) = 1
        _LensingStrength ("Lensing", Range(0, 2)) = 1.1
        _ChromaticShift ("Chromatic Shift", Range(0, 0.05)) = 0.018
        _Turbulence ("Turbulence", Range(0, 1.5)) = 0.85

        // The gas streams. The animation writes only Open, Implode, Entry Flash and Closing Ripple, never these.
        [Header(Gas motion)]
        _SpinSpeed ("Spin Speed", Range(-5, 5)) = 1.1
        _Swirl ("Swirl (spiral twist)", Range(0, 10)) = 2.8

        [Header(Violet broad lines)]
        _BandCount ("Count", Range(0.1, 4)) = 0.8
        _BandWidth ("Thickness", Range(0, 1)) = 0.5
        _BandBright ("Brightness", Range(0, 4)) = 1.5

        [Header(Violet thin lines)]
        _ThreadCount ("Count", Range(0.2, 10)) = 2.3
        _ThreadWidth ("Thickness", Range(0.2, 5)) = 1
        _ThreadBright ("Brightness", Range(0, 4)) = 1.1

        [Header(Violet line shape)]
        _Wobble ("Wobble (big uneven bends)", Range(0, 4)) = 1
        _Jagged ("Jagged (0 = smooth)", Range(0, 4)) = 1
        _JaggedDetail ("Jagged Detail (teeth per turn)", Range(0.1, 5)) = 0.8

        [Header(Violet noise mask)]
        _Break ("Break Into Arcs", Range(0, 1.3)) = 0.85
        _BreakScale ("Break Count", Range(0.1, 3)) = 0.5
        _Lopsided ("Heavier On One Side", Range(0, 1)) = 0.42
        _RimTear ("Torn Outer Rim", Range(0, 1.5)) = 0.7
        _Haze ("Glow Between Lines", Range(0, 1.5)) = 0.28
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
                float _DiskRadius;
                float _LensingStrength;
                float _ChromaticShift;
                float _Turbulence;
                float _Look;
                float _Size;
                float _Reach;
                float _SpinSpeed;
                float _Swirl;
                float _BandCount;
                float _BandWidth;
                float _BandBright;
                float _ThreadCount;
                float _ThreadWidth;
                float _ThreadBright;
                float _Wobble;
                float _Jagged;
                float _JaggedDetail;
                float _Break;
                float _BreakScale;
                float _Lopsided;
                float _RimTear;
                float _Haze;
            CBUFFER_END

            #define LOOK_POSTER 1
            #define LOOK_VIOLET 2
            #define LOOK_FACETS 3
            #define LOOK_INK 4
            #define LOOK_SCOPE 5
            #define LOOK_QUASAR 6

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float2 quadP : TEXCOORD2;
            };

            float3 ObjectAxis(int column)
            {
                float4x4 m = GetObjectToWorldMatrix();
                return float3(m[0][column], m[1][column], m[2][column]);
            }

            float3 ToStudy(float3 v)
            {
                return float3(dot(v, normalize(ObjectAxis(0))), dot(v, normalize(ObjectAxis(1))), -dot(v, normalize(ObjectAxis(2))));
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float size = length(ObjectAxis(0));
                o.positionWS = ObjectAxis(3) + (UNITY_MATRIX_V[0].xyz * input.positionOS.x + UNITY_MATRIX_V[1].xyz * input.positionOS.y) * size * _Reach;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.quadP = input.positionOS.xy * 2.0;
                return o;
            }

            float2 Hash22(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(dot(Hash22(i), f), dot(Hash22(i + float2(1, 0)), f - float2(1, 0)), u.x),
                    lerp(dot(Hash22(i + float2(0, 1)), f - float2(0, 1)), dot(Hash22(i + float2(1, 1)), f - float2(1, 1)), u.x),
                    u.y);
            }

            float Fbm(float2 p)
            {
                float value = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    value += amp * Noise2D(p);
                    p = float2(0.8 * p.x - 0.6 * p.y, 0.6 * p.x + 0.8 * p.y) * 2.04;
                    amp *= 0.5;
                }
                return value;
            }

            // Disk space to study space: tilt 0.16 around Z after 0.10 around X.
            float3x3 DiskRotation()
            {
                float cz = cos(0.16), sz = sin(0.16), cx = cos(0.10), sx = sin(0.10);
                float3x3 rz = float3x3(cz, sz, 0, -sz, cz, 0, 0, 0, 1);
                float3x3 rx = float3x3(1, 0, 0, 0, cx, sx, 0, -sx, cx);
                return mul(rz, rx);
            }

            // Flat paint for the disk: returns colour already weighted by its cover, as SampleDisk does.
            float4 PaintDisk(int look, float2 xz, float rDisk, float radialT)
            {
                float turn = atan2(xz.y, xz.x) / (2.0 * PI) + 0.5;
                float3 col = 0;
                float cover = 1.0;
                if (look == LOOK_POSTER)
                {
                    // Four flat bands, ink between them and ink slashes dragged round; the rim breaks up.
                    float band = radialT * 4.0;
                    col = band < 1.0 ? float3(0.98, 0.92, 0.76) : band < 2.0 ? float3(0.96, 0.55, 0.2)
                        : band < 3.0 ? float3(0.86, 0.27, 0.31) : float3(0.36, 0.17, 0.45);
                    float slash = step(0.17, Noise2D(float2(rDisk * 7.0, 0.0) + normalize(xz) * 2.2)) * step(0.1, radialT);
                    float edge = step(abs(frac(band) - 0.5), 0.43);
                    col = lerp(float3(0.03, 0.02, 0.07), col, edge * (1.0 - slash * 0.9));
                    cover = radialT > 0.72 ? step(Noise2D(normalize(xz) * 5.0 + rDisk * 2.0), 0.05) : 1.0;
                }
                else if (look == LOOK_FACETS)
                {
                    // Rings of plates, each cut corner to corner, in the colours of the hulls.
                    float ring = floor(radialT * 5.0);
                    float count = 10.0 + ring * 5.0;
                    float around = turn * count + ring * 0.37;
                    float2 cell = float2(frac(around), frac(radialT * 5.0));
                    float upper = step(cell.x, cell.y);
                    float2 id = float2(fmod(floor(around), count) + upper * 0.5, ring);
                    float pick = frac(sin(dot(id, float2(127.1, 311.7))) * 43758.5453);
                    col = pick < 0.34 ? float3(0.36, 0.43, 0.52) : pick < 0.6 ? float3(0.2, 0.24, 0.34)
                        : pick < 0.86 ? float3(0.545, 0.42, 1.0) : pick < 0.93 ? float3(0.9, 0.66, 0.26) : float3(0.84, 0.87, 0.95);
                    col *= 1.2 - radialT * 0.5;
                    float seam = min(min(cell.x, 1.0 - cell.x), min(cell.y, 1.0 - cell.y));
                    cover = step(0.045, seam) * step(frac(pick * 7.31), 1.15 - radialT);
                }
                else
                {
                    // The drive's own reading: rings and spokes, one colour.
                    float rings = step(abs(frac(radialT * 9.0) - 0.5), 0.07);
                    float spokes = step(abs(frac(turn * 48.0) - 0.5), 0.5 - 0.46 * saturate(1.0 - radialT * 0.3)) * step(0.12, radialT);
                    float limits = step(radialT, 0.03) + step(0.97, radialT);
                    cover = saturate(max(max(rings, spokes), limits));
                    col = lerp(float3(0.545, 0.42, 1.0), float3(0.94, 0.92, 1.0), saturate(limits + step(radialT, 0.14))) * (1.15 - radialT * 0.55);
                }
                return float4(col * cover, cover * 0.97);
            }

            float4 SampleDisk(float3 dPos, float3 viewDir, float activeScale, float rs, float3x3 diskRot, float densityScale)
            {
                float rDisk = length(dPos.xz);
                float innerR = rs * 1.42;
                float outerR = _DiskRadius * activeScale;
                if (rDisk <= innerR || rDisk >= outerR)
                    return 0;

                float radialT = saturate((rDisk - innerR) / max(outerR - innerR, 0.05));
                int look = (int)_Look;
                // The painted looks are drawn on the plane of the disk only (densityScale is lower for the volume).
                bool isFlat = look == LOOK_POSTER || look == LOOK_FACETS || look == LOOK_SCOPE;
                if (isFlat && densityScale < 0.5)
                    return 0;
                float innerEdge = smoothstep(innerR, innerR + rs * 0.32, rDisk);
                float outerFade = pow(max(1.0 - radialT, 0.0), 1.1);

                float thickness = (0.065 + 0.14 * radialT) * activeScale;
                float vertNorm = dPos.y / max(thickness, 0.02);
                float vertFade = exp(-vertNorm * vertNorm * 2.4);
                if (vertFade < 0.01)
                    return 0;

                float angle = -_Time.y * _SpinSpeed - _Swirl / (rDisk + 0.45) - _Collapse * 6.5;
                float ca = cos(angle), sa = sin(angle);
                float2 rotXZ = float2(ca * dPos.x + sa * dPos.z, -sa * dPos.x + ca * dPos.z);

                if (isFlat)
                    return PaintDisk(look, rotXZ, rDisk, radialT);

                float n1 = Fbm(rotXZ * 1.65);
                float n2 = Fbm(rotXZ * 3.8 + float2(n1 * 1.4, -_Time.y * 0.25));
                float striations = 0.5 + 0.5 * sin(rDisk * 20.0 + n1 * 5.0 * _Turbulence);
                float wispy = lerp(1.0, smoothstep(-0.35, 0.55, n1 * 0.7 + n2 * 0.5), 0.45 + 0.45 * _Turbulence);
                float dustLane = 1.0 - smoothstep(0.32, 0.85, radialT) * smoothstep(0.08, 0.55, n2) * 0.62 * _Turbulence;

                float3 tangent = mul(diskRot, normalize(float3(-dPos.z, 0.0, dPos.x) + float3(1e-4, 0.0, 0.0)));
                float doppler = clamp(dot(tangent, -viewDir), -1.0, 1.0);
                float beam = pow(max(1.0 + doppler * 0.42, 0.25), 1.65);

                float heat = clamp((1.0 - radialT) * 1.15 + striations * 0.28 + doppler * 0.22, 0.0, 1.35);
                float3 col = lerp(float3(0.72, 0.18, 0.03), float3(1.0, 0.58, 0.14), smoothstep(0.0, 0.58, heat));
                col = lerp(col, float3(1.0, 0.94, 0.82), smoothstep(0.55, 1.15, heat));

                if (look == LOOK_VIOLET)
                {
                    // Hot gas that never quite settles: a few broad bands and some thin threads, unevenly spaced, broken into arcs,
                    // heavier on one side and torn at the rim.
                    float warped = rDisk + _Wobble * 1.3 * Noise2D(rotXZ * 0.32) + _Jagged * 0.5 * Noise2D(rotXZ * _JaggedDetail + 21.0);
                    float thicken = (_BandWidth - 0.5) * 0.8;
                    float broad = smoothstep(-0.2 - thicken, 0.22 - thicken, Noise2D(float2(warped * _BandCount, 0.37)));
                    float thread = pow(saturate(1.0 - abs(Noise2D(float2(warped * _ThreadCount, 5.2))) * 6.0 / _ThreadWidth), 2.0)
                        * smoothstep(-0.12, 0.2, Noise2D(float2(warped * 0.8, 9.1)));
                    float arcs = lerp(1.3 - _Break, 1.3, smoothstep(-0.28, 0.28, Noise2D(rotXZ * _BreakScale + 7.0)));
                    float lopsided = 1.0 + _Lopsided * dot(rotXZ / rDisk, float2(0.8, 0.6));
                    heat = clamp((1.0 - radialT) * 1.15 + thread * 0.35 + broad * 0.12 + doppler * 0.22, 0.0, 1.35);
                    col = lerp(float3(0.36, 0.13, 0.85), float3(0.6, 0.44, 1.0), smoothstep(0.1, 0.7, heat));
                    col = lerp(col, float3(0.96, 0.93, 1.0), smoothstep(0.85, 1.3, heat));
                    striations = thread;
                    wispy = (_Haze + broad * _BandBright + thread * _ThreadBright) * arcs * lopsided * (1.0 + 0.5 * n2);
                    outerFade = pow(max(1.0 - radialT, 0.0), 0.65) * (1.0 - smoothstep(0.5, 1.0, radialT * 0.85 + Noise2D(rotXZ * 0.45 + 13.0) * _RimTear));
                    dustLane = 1.0;
                }
                else if (look == LOOK_INK)
                {
                    float2 warp = float2(Fbm(rotXZ * 1.4 + 3.1), Fbm(rotXZ * 1.4 + 9.4));
                    float thread = pow(max(1.0 - abs(Fbm(rotXZ * 1.9 + warp * 3.5) * 2.2), 0.0), 5.0);
                    col = lerp(float3(0.34, 0.12, 0.9), float3(1.0, 0.3, 0.68), smoothstep(-0.15, 0.2, warp.x));
                    col = lerp(col, float3(1.0, 0.92, 1.0), thread * thread);
                    wispy = smoothstep(-0.12, 0.28, Fbm(rotXZ * 0.9 + warp * 2.0)) * 0.7 + thread * 1.6;
                    striations = thread;
                    dustLane = 1.0;
                }
                else if (look == LOOK_QUASAR)
                {
                    col = lerp(float3(0.02, 0.1, 0.55), float3(0.1, 0.55, 1.0), smoothstep(0.0, 0.6, heat));
                    col = lerp(col, float3(0.9, 0.98, 1.0), smoothstep(0.6, 1.15, heat));
                    beam = pow(max(1.0 + doppler * 0.8, 0.12), 2.4);
                }

                float intensity = innerEdge * outerFade * vertFade * wispy * (0.68 + 0.52 * striations) * beam * (1.0 + _EntryFlash * 0.9);
                return float4(col * intensity * dustLane * (1.25 * densityScale + 0.15), clamp(intensity * densityScale, 0.0, 0.92));
            }

            // The prototype blends its colours as written (sRGB); the project renders linear.
            half4 Output(float3 srgb, float alpha)
            {
                return half4(SRGBToLinear(saturate(srgb)), alpha);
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

                // Half the quad's height on screen, in UV.
                float halfUV = 0.25 * length(ObjectAxis(0)) * abs(UNITY_MATRIX_P[1][1]) / distance(GetCameraPositionWS(), ObjectAxis(3));
                float2 offset = quadP / max(quadLength, 1e-4) * bend * life * _RippleStrength * halfUV;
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

                float unit = length(ObjectAxis(0)) / 48.0;
                float3 ro = ToStudy(GetCameraPositionWS() - ObjectAxis(3)) / (unit * 2.05 * _Size);
                float3 rdInit = ToStudy(normalize(input.positionWS - GetCameraPositionWS()));

                float b = dot(ro, rdInit);
                float bound = _DiskRadius + 1.85;
                float disc = b * b - (dot(ro, ro) - bound * bound);
                clip(disc);
                float sqrtDisc = sqrt(disc);
                clip(sqrtDisc - b);

                float rs = 0.64 * activeScale;
                int look = (int)_Look;
                float3x3 diskRot = DiskRotation();
                float3x3 diskInv = transpose(diskRot);

                float3 pos = ro + rdInit * max(0.0, -b - sqrtDisc);
                float3 dir = rdInit;
                float3 prevDPos = mul(diskInv, pos);

                float3 light = 0;
                float transmittance = 1.0;
                float photonGlow = 0.0;
                bool hitHorizon = false;

                [loop]
                for (int i = 0; i < 112; i++)
                {
                    float r2 = dot(pos, pos);
                    float r = sqrt(r2);
                    if (r < rs * 1.02)
                    {
                        hitHorizon = true;
                        break;
                    }
                    if (r > bound + 0.15 && dot(pos, dir) > 0.0)
                        break;

                    float photonDist = abs(r - rs * 1.48) / max(rs, 0.05);
                    photonGlow += exp(-photonDist * 18.0) * 0.085 * transmittance * (1.0 + _EntryFlash * 1.3) * saturate(activeScale * 2.0 - 0.2);

                    float stepLen = clamp(0.11 * max(r - rs * 0.72, 0.08), 0.03, 0.34);
                    float3 h = cross(pos, dir);
                    float3 accel = -1.5 * rs * _LensingStrength * dot(h, h) * pos / (r2 * r2 * r + 1e-4);

                    if (look == LOOK_QUASAR || look == LOOK_VIOLET)
                    {
                        // Two jets along the axis of the disk.
                        float3 axis = mul(diskInv, pos);
                        float up = abs(axis.y);
                        bool isLong = look == LOOK_VIOLET;
                        float jet = exp(-dot(axis.xz, axis.xz) * 9.0 / (0.35 + up * (isLong ? 0.2 : 0.35))) * smoothstep(rs * 1.3, rs * 3.0, up)
                            * exp(-up * (isLong ? 0.2 : 0.42)) * smoothstep(bound, bound * 0.5, up);
                        float3 jetColor = isLong ? float3(0.68, 0.55, 1.0) : float3(0.35, 0.7, 1.0);
                        light += transmittance * jetColor * jet * stepLen * (isLong ? 2.2 : 1.5) * activeScale;
                    }

                    float3 nextDir = normalize(dir + accel * stepLen);
                    float3 nextPos = pos + 0.5 * (dir + nextDir) * stepLen;
                    float3 dPos = mul(diskInv, pos);

                    if (prevDPos.y * dPos.y <= 0.0 && i > 0)
                    {
                        float3 crossing = lerp(prevDPos, dPos, abs(prevDPos.y) / (abs(prevDPos.y) + abs(dPos.y) + 1e-4));
                        crossing.y = 0.0;
                        float4 hit = SampleDisk(crossing, dir, activeScale, rs, diskRot, 0.72);
                        light += transmittance * hit.rgb;
                        transmittance *= 1.0 - hit.a * 0.65;
                    }

                    float4 slab = SampleDisk(dPos, dir, activeScale, rs, diskRot, 0.26);
                    if (slab.a > 0.002)
                    {
                        light += transmittance * slab.rgb;
                        transmittance *= 1.0 - slab.a;
                    }

                    if (transmittance < 0.015)
                        break;

                    prevDPos = dPos;
                    pos = nextPos;
                    dir = nextDir;
                }

                float3 background = 0;
                float lensMag = 0.0;
                screenUV -= ripple;
                if (!hitHorizon)
                {
                    float3 defl = dir - rdInit;
                    lensMag = length(defl);
                    float2 offset = float2(dot(defl, ToStudy(UNITY_MATRIX_V[0].xyz)), dot(defl, ToStudy(UNITY_MATRIX_V[1].xyz))) * (0.36 * _LensingStrength);
                    float2 chroma = normalize(offset + float2(1e-4, 0.0)) * _ChromaticShift * clamp(lensMag * 1.4, 0.0, 1.5);
                    float2 uv = screenUV - offset;
                    background = LinearToSRGB(float3(
                        SampleSceneColor(clamp(uv + chroma, 0.002, 0.998)).r,
                        SampleSceneColor(clamp(uv, 0.002, 0.998)).g,
                        SampleSceneColor(clamp(uv - chroma, 0.002, 0.998)).b));
                }

                float3 ringColor = look == LOOK_POSTER ? float3(0.98, 0.92, 0.76) : look == LOOK_FACETS ? float3(0.86, 0.82, 1.0)
                    : look == LOOK_VIOLET || look == LOOK_SCOPE ? float3(0.82, 0.75, 1.0) : look == LOOK_INK ? float3(0.8, 0.55, 1.0)
                    : look == LOOK_QUASAR ? float3(0.7, 0.9, 1.0) : float3(1.0, 0.88, 0.65);
                // A painted ring has an edge; a lit one fades.
                if (look == LOOK_POSTER || look == LOOK_FACETS || look == LOOK_SCOPE)
                    photonGlow = smoothstep(0.3, 0.42, photonGlow);
                float3 col = background * transmittance + light + ringColor * photonGlow;
                float alpha = max(max(hitHorizon ? 1.0 : 0.0, 1.0 - transmittance),
                                  max(saturate(lensMag * 1.65 * _LensingStrength), saturate(photonGlow * 1.4)));
                return Output(col, max(saturate(alpha) * quadFade, rippleMask));
            }
            ENDHLSL
        }
    }
}
