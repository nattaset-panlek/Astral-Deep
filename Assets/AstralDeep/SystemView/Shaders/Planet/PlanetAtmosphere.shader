// Atmosphere glow: the shell around a planet that you see as dusty light fading out beyond the limb.
// Drawn on the back faces of a slightly larger sphere. Everything is closed-form (ray vs two spheres), no loops.
Shader "AstralDeep/PlanetAtmosphere"
{
    Properties
    {
        [Header(Style. Not set by the seed)]
        _GlowWidth ("Glow Width", Range(0.5, 8)) = 3
        _GlowFollowsSurface ("Colour follows planet", Range(0, 1)) = 0.7
        _AtmoColor ("Atmosphere", Color) = (0.4, 0.6, 1, 1)
        _AtmoSunsetColor ("Atmosphere Sunset", Color) = (1, 0.5, 0.25, 1)
        _AtmoParams ("Density, Scale, Mie, Falloff", Vector) = (0.6, 1.05, 0.5, 2.2)
        _AtmoFade ("Fade", Float) = 1
        _GlowOpacity ("Glow Opacity (multiplier)", Range(0, 3)) = 0.15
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
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "PlanetCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _AtmoColor;
                half4 _AtmoSunsetColor;
                float4 _AtmoParams;
                float _AtmoFade;
                float _GlowOpacity;
                float _GlowWidth; // read by PlanetModel, which sizes the shell
                float _GlowFollowsSurface; // read by PlanetModel, which blends the colour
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

            // Distances along the ray where it enters and leaves a sphere; x > y means it misses.
            float2 RaySphere(float3 origin, float3 dir, float3 center, float radius)
            {
                float3 oc = origin - center;
                float b = dot(oc, dir);
                float disc = b * b - (dot(oc, oc) - radius * radius);
                if (disc <= 0.0)
                    return float2(1.0, -1.0);
                float s = sqrt(disc);
                return float2(-b - s, -b + s);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 center = _BodyParamsWS.xyz;
                float planetR = _BodyParamsWS.w;
                float shellR = planetR * _AtmoParams.y;
                float3 dir = normalize(input.positionWS - _WorldSpaceCameraPos);

                float2 shell = RaySphere(_WorldSpaceCameraPos, dir, center, shellR);
                if (shell.x > shell.y)
                    return 0;
                float tNear = max(shell.x, 0.0);
                float tFar = shell.y;
                float2 ground = RaySphere(_WorldSpaceCameraPos, dir, center, planetR);
                if (ground.x < ground.y && ground.y > 0.0)
                    tFar = min(tFar, max(ground.x, 0.0)); // the planet's body ends the path

                float chord = max(tFar - tNear, 0.0);
                // Longest possible chord is the one that grazes the surface: 2 * sqrt(shell^2 - planet^2).
                float longest = 2.0 * sqrt(max(shellR * shellR - planetR * planetR, 1e-6));
                float depth = saturate(chord / longest);

                // Fog density: thickest low down, so look at how deep the midpoint of the chord sits in the shell.
                float3 mid = _WorldSpaceCameraPos + dir * (tNear + tFar) * 0.5;
                float3 radial = mid - center;
                float height = saturate((length(radial) - planetR) / max(shellR - planetR, 1e-4));
                float fog = depth * pow(1.0 - height, _AtmoParams.w) * 2.4;

                float3 normal = normalize(radial);
                float3 toStar = PlanetStarDirection(mid);
                float ndl = dot(normal, toStar);
                half3 starLight = PlanetStarLight();
                half3 dayTint = lerp(_AtmoColor.rgb, starLight, 0.25) * smoothstep(-0.25, 0.55, ndl);
                half3 twilight = _AtmoSunsetColor.rgb * starLight * (smoothstep(-0.25, 0.0, ndl) * (1.0 - smoothstep(0.0, 0.35, ndl)));
                // Looking toward the star past the planet's edge: the dust scatters it forward as a bright halo.
                float forward = pow(saturate(dot(dir, toStar)), 6.0);
                half3 mie = starLight * _AtmoColor.rgb * (forward * _AtmoParams.z * 2.0);

                half3 glow = (dayTint + twilight) * starLight + mie;
                float strength = saturate(fog * _AtmoParams.x * _AtmoFade * _GlowOpacity) * PlanetProximityFade(input.positionWS);
                // Premultiplied: colour is added, alpha only dims what is behind, so the glow stays bright over black space.
                return half4(glow * strength, strength * 0.35);
            }
            ENDHLSL
        }
    }
}
