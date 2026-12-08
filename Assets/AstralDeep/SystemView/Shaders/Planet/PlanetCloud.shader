// Procedural cloud layer on a sphere just above a planet's surface.
Shader "AstralDeep/PlanetCloud"
{
    Properties
    {
        [Header(Shared Cloud Style)]
        _OpacityMultiplier ("Opacity Multiplier", Range(0, 2)) = 1.0
        _CoverageBias ("Coverage Bias", Range(-0.4, 0.4)) = 0.0
        _FlowMultiplier ("Flow Speed Multiplier", Range(0, 4)) = 1.0
        _TwilightStrength ("Terminator Sunset Strength", Range(0, 2)) = 0.72
        _LimbTintStrength ("Atmosphere Limb Tint", Range(0, 2)) = 0.35

        [Header(Cloud Colour and Shape)]
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _AtmoColor ("Atmosphere Tint", Color) = (0.4, 0.6, 1, 1)
        _AtmoSunsetColor ("Atmosphere Sunset", Color) = (1, 0.5, 0.25, 1)
        _CloudParams ("Scale, Warp, Coverage, Softness", Vector) = (2.6, 0.65, 0.54, 0.14)
        _CloudStyle ("Opacity, FlowSpeed, SelfShadow, Ambient", Vector) = (0.92, 0.65, 0.65, 0.03)
        _NoiseOffset ("Noise Offset", Vector) = (7.3, -4.1, 2.9, 0)
    }

    SubShader
    {
        // Draw after the surface and before the ring and atmosphere.
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent-1"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            // Front faces of the outer cloud shell; transparent so terrain shows through gaps.
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            // Reuse AstralDeep's existing lighting, LOD, proximity fade, and 3D PCG noise.
            #include "PlanetCommon.hlsl"
            #include "PlanetNoise.hlsl"

            // Cloud appearance is shared across all bodies that use this material.
            CBUFFER_START(UnityPerMaterial)
                half4 _CloudColor;
                half4 _AtmoColor;
                half4 _AtmoSunsetColor;
                float4 _CloudParams;   // x: Scale, y: DomainWarp, z: Coverage, w: EdgeSoftness
                float4 _CloudStyle;    // x: Opacity, y: FlowSpeed, z: SelfShadow, w: Ambient
                float4 _NoiseOffset;   // xyz: Shared offset in noise space
                float _OpacityMultiplier;
                float _CoverageBias;
                float _FlowMultiplier;
                float _TwilightStrength;
                float _LimbTintStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            // ----------------------------------------------------------------
            // Procedural 3D spherical cloud density in [0, 1].
            // - Uses object-space coordinates so clouds stick cleanly to the
            //   spinning cloud shell mesh with zero UV seams at the poles.
            // - Domain-warped FBM produces realistic cyclonic swirls and
            //   longitudinal trade-wind streaks.
            // ----------------------------------------------------------------
            float SampleCloudDensity(float3 posOS, float octaves, float flowT, bool useWarp)
            {
                // Slight anisotropic stretch: slightly wider along longitude (XZ) than latitude (Y)
                // to mimic planetary Coriolis wind bands.
                float3 p = float3(posOS.x * 0.92, posOS.y * 1.25, posOS.z * 0.92) * _CloudParams.x + _NoiseOffset.xyz;

                // Subtle morphing drift through 3D noise space so cloud shapes evolve over time
                // as the shell spins with the planet.
                float3 drift = float3(flowT * 0.12, flowT * 0.03, -flowT * 0.09);

                // Domain warp: bends weather fronts into swirling storm systems.
                float warpAmt = _CloudParams.y;
                if (useWarp && warpAmt > 0.001)
                {
                    float wOct = min(octaves, 3.0);
                    float3 warpVec = float3(
                        PlanetFbm(p * 0.65 + drift, 2.0, 0.5, wOct),
                        PlanetFbm(p * 0.65 + float3(5.2, 1.3, 2.8) - drift * 0.7, 2.0, 0.5, wOct),
                        PlanetFbm(p * 0.65 + float3(9.7, 4.1, 6.4) + drift * 0.5, 2.0, 0.5, wOct)
                    ) - 0.5;
                    p += warpVec * (warpAmt * 1.6);
                }

                // Combine large cloud decks with finer high-frequency wispy edges.
                float baseCloud = PlanetFbm(p + drift * 0.6, 2.15, 0.55, octaves);
                float wisp = PlanetFbm(p * 2.15 - drift * 1.1 + 3.7, 2.1, 0.5, min(octaves, 4.0));
                float raw = lerp(baseCloud, baseCloud * 0.68 + wisp * 0.32, 0.55);

                // Coverage maps [0..1] to threshold so higher Coverage = fuller cloud cover.
                float coverage = saturate(_CloudParams.z + _CoverageBias);
                float threshold = 1.0 - coverage;
                float softness = max(_CloudParams.w, 0.02);
                return smoothstep(threshold - softness, threshold + softness, raw);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Smooth alpha fade near the camera
                // so the cloud layer blends away as the camera approaches it.
                float proxFade = PlanetProximityFade(input.positionWS);
                if (proxFade <= 0.001)
                    discard;

                // LOD tier from PlanetCommon.hlsl (_BodyLodParams.x: 0 Close .. 3 Dot).
                int tier = (int)(_BodyLodParams.x + 0.5);
                float maxOctaves = PlanetMaxOctavesForBody();
                float3 pVis = input.positionOS * _CloudParams.x + _NoiseOffset.xyz;

                float octaves = 2.0;
                if (tier == 0)
                    octaves = PlanetVisibleOctaves(pVis, min(maxOctaves, 6.0));
                else if (tier == 1)
                    octaves = PlanetVisibleOctaves(pVis, min(maxOctaves, 4.0));
                else if (tier == 2)
                    octaves = min(maxOctaves, 3.0);

                bool useWarp = (tier < 2);
                float flowT = _Time.y * _CloudStyle.y * _FlowMultiplier;

                // Evaluate main cloud coverage & opacity.
                float density = SampleCloudDensity(input.positionOS, octaves, flowT, useWarp);
                float alpha = saturate(density * _CloudStyle.x * _OpacityMultiplier) * proxFade;

                // Early-out fully clear sky pixels to reduce blend overhead.
                if (alpha < 0.004)
                    discard;

                float3 normal = normalize(input.normalWS);
                float3 toStar = PlanetStarDirection(input.positionWS);
                float3 view = normalize(_WorldSpaceCameraPos - input.positionWS);
                float ndlSigned = dot(normal, toStar);
                float ndv = saturate(dot(normal, view));

                // ------------------------------------------------------------
                // Directional 3D Cloud-Top Relief / Self-Shadowing (Close/Mid LOD)
                // Samples cloud density slightly toward the star in OBJECT SPACE
                // so the relief remains accurate even when the cloud sphere spins
                // or the planet has axial tilt.
                // ------------------------------------------------------------
                float selfLit = 1.0;
                if (tier <= 1 && _CloudStyle.z > 0.01 && ndlSigned > -0.2)
                {
                    float3 toStarOS = normalize(TransformWorldToObjectDir(toStar));
                    float3 normalOS = normalize(input.positionOS);
                    float3 tangentTowardStarOS = toStarOS - normalOS * dot(toStarOS, normalOS);
                    float tangLen = length(tangentTowardStarOS);
                    if (tangLen > 1e-4)
                    {
                        float3 samplePosOS = input.positionOS + (tangentTowardStarOS / tangLen) * 0.012;
                        float dTowardStar = SampleCloudDensity(samplePosOS, min(octaves, 3.0), flowT, useWarp);
                        // Brighten star-facing ridges, darken opposite slopes
                        float relief = saturate(0.72 + (density - dTowardStar) * 2.2);
                        selfLit = lerp(1.0, relief, _CloudStyle.z);
                    }
                }

                // ------------------------------------------------------------
                // Star Lighting + Terminator Sunset + Atmospheric Limb Aerial Tint
                // Matches the lighting aesthetic of PlanetRocky.shader & PlanetAtmosphere.shader.
                // ------------------------------------------------------------
                half3 starLight = PlanetStarLight();

                // Soft wrap diffuse: high-altitude clouds catch sunlight slightly past the ground terminator.
                float wrapLit = smoothstep(-0.16, 0.55, ndlSigned);
                float ambient = _CloudStyle.w;
                half3 dayCol = _CloudColor.rgb * starLight * (ambient + (1.0 - ambient) * wrapLit * selfLit);

                // Warm orange/red sunset glow along the day-night terminator band.
                float twilightMask = smoothstep(-0.22, 0.03, ndlSigned) * (1.0 - smoothstep(0.03, 0.34, ndlSigned));
                half3 twilight = _AtmoSunsetColor.rgb * starLight * (twilightMask * _TwilightStrength);

                // Subtle atmospheric scatter tint near the planet's horizon limb.
                float rim = pow(1.0 - ndv, 2.8);
                half3 limbTint = _AtmoColor.rgb * starLight * (rim * _LimbTintStrength * saturate(ndlSigned + 0.25));

                half3 finalColor = dayCol + twilight + limbTint;
                return half4(finalColor, alpha);
            }
            ENDHLSL
        }
    }
}