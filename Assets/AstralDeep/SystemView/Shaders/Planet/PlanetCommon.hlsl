// Shared by the planet shaders: star lighting (same model as ScaledBody, but with the star's colour), the camera
// proximity fade, and the per-body LOD parameters the CPU sets (PlanetModel.ApplyLodState).
#ifndef ASTRAL_PLANET_COMMON_INCLUDED
#define ASTRAL_PLANET_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Globals, set by SolarSystemBuilder (the sandbox bench sets them itself).
float3 _StarPositionWS;
half4 _StarColor;
half _StarIntensity;
float _PlanetMaxOctaves;

TEXTURE2D(_RampTex);
SAMPLER(sampler_linear_clamp);

// Per-body, set through a MaterialPropertyBlock. Defaults of 0 mean "no fade, full detail".
float4 _BodyParamsWS; // xyz centre, w radius, in world space
float4 _BodyLodParams; // x DetailLevel 0..3, y max octaves for this body, z detail blend, w focus weight

float PlanetMaxOctavesForBody()
{
    float cap = _PlanetMaxOctaves > 0.5 ? _PlanetMaxOctaves : 8.0;
    return _BodyLodParams.y > 0.5 ? min(cap, _BodyLodParams.y) : cap;
}

float3 PlanetStarDirection(float3 positionWS)
{
    return normalize(_StarPositionWS - positionWS);
}

half3 PlanetStarLight()
{
    half intensity = _StarIntensity > 0.001h ? _StarIntensity : 1.0h;
    half3 color = dot(_StarColor.rgb, 1.0h) > 0.001h ? _StarColor.rgb : half3(1, 1, 1);
    return color * intensity;
}

half3 PlanetSampleRamp(float t)
{
    return SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_linear_clamp, float2(saturate(t), 0.5), 0).rgb;
}

// Interleaved gradient noise, the screen-door pattern for the fade.
float PlanetDither(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// 1 = solid, 0 = gone. Fades the body out as the camera nears or enters it, like a wall fading when the camera clips it.
float PlanetProximityFade(float3 positionWS)
{
    float pixelFade = smoothstep(0.004, 0.012, length(positionWS - _WorldSpaceCameraPos));
    if (_BodyParamsWS.w <= 0.0)
        return pixelFade;
    float altitude = length(_BodyParamsWS.xyz - _WorldSpaceCameraPos) - _BodyParamsWS.w;
    // Scaled units (1 = 1000 km): solid down to 25 km, gone at 8 km. Cruise stops at 50 km, so a parked ship never fades it.
    return min(smoothstep(0.008, 0.025, altitude), pixelFade);
}

// Must run identically in the Forward and the DepthOnly pass, or depth priming draws the body solid where Forward discarded it.
void PlanetClipFade(float3 positionWS, float4 positionCS)
{
    float fade = PlanetProximityFade(positionWS);
    if (fade < 0.999)
        clip(fade - PlanetDither(positionCS.xy));
}

#endif
