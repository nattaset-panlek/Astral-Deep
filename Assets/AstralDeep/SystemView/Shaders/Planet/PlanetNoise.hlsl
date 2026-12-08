// Noise for the procedural planet shaders. Pure ALU (PCG hash), no textures, so the result is the same on every GPU
// and there are no UV seams. Every function takes a float "octaves" count: whole octaves count fully, the last
// partial one is faded in, so changing the count never pops.
#ifndef ASTRAL_PLANET_NOISE_INCLUDED
#define ASTRAL_PLANET_NOISE_INCLUDED

#define PLANET_MAX_OCTAVES 12

uint3 PlanetPcg3d(uint3 v)
{
    v = v * 1664525u + 1013904223u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    v ^= v >> 16u;
    v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    return v;
}

float3 PlanetGradient(int3 cell)
{
    return float3(PlanetPcg3d(asuint(cell))) * (2.0 / 4294967295.0) - 1.0;
}

// Gradient noise in about [-1, 1].
float PlanetGradNoise(float3 p)
{
    float3 cell = floor(p);
    float3 f = p - cell;
    int3 i = (int3)cell;
    float3 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

    float n000 = dot(PlanetGradient(i + int3(0, 0, 0)), f - float3(0, 0, 0));
    float n100 = dot(PlanetGradient(i + int3(1, 0, 0)), f - float3(1, 0, 0));
    float n010 = dot(PlanetGradient(i + int3(0, 1, 0)), f - float3(0, 1, 0));
    float n110 = dot(PlanetGradient(i + int3(1, 1, 0)), f - float3(1, 1, 0));
    float n001 = dot(PlanetGradient(i + int3(0, 0, 1)), f - float3(0, 0, 1));
    float n101 = dot(PlanetGradient(i + int3(1, 0, 1)), f - float3(1, 0, 1));
    float n011 = dot(PlanetGradient(i + int3(0, 1, 1)), f - float3(0, 1, 1));
    float n111 = dot(PlanetGradient(i + int3(1, 1, 1)), f - float3(1, 1, 1));

    float x00 = lerp(n000, n100, u.x), x10 = lerp(n010, n110, u.x);
    float x01 = lerp(n001, n101, u.x), x11 = lerp(n011, n111, u.x);
    return lerp(lerp(x00, x10, u.y), lerp(x01, x11, u.y), u.z) * 0.9;
}

// Fractal Brownian motion, normalised to [0, 1].
float PlanetFbm(float3 p, float lacunarity, float gain, float octaves)
{
    float sum = 0.0, amp = 1.0, norm = 0.0;
    [loop] for (int i = 0; i < PLANET_MAX_OCTAVES; i++)
    {
        float w = saturate(octaves - i);
        if (w <= 0.0)
            break;
        sum += PlanetGradNoise(p) * amp * w;
        norm += amp * w;
        p *= lacunarity;
        amp *= gain;
    }
    return saturate(sum / max(norm, 1e-4) * 0.5 + 0.5);
}

// Ridged multifractal after Musgrave (the Blender "Ridged Multifractal" noise), normalised to about [0, 1].
// offset: ridge height, gain: how much each octave is weighted by the one below, roughness: amplitude falloff.
float PlanetRidged(float3 p, float lacunarity, float gain, float offset, float roughness, float octaves)
{
    float sum = 0.0, amp = 1.0, norm = 0.0, weight = 1.0;
    [loop] for (int i = 0; i < PLANET_MAX_OCTAVES; i++)
    {
        float w = saturate(octaves - i);
        if (w <= 0.0)
            break;
        float signal = offset - abs(PlanetGradNoise(p));
        signal *= signal;
        signal *= weight;
        weight = saturate(signal * gain);
        sum += signal * amp * w;
        norm += amp * w;
        p *= lacunarity;
        amp *= roughness;
    }
    return saturate(sum / max(norm, 1e-4) / max(offset * offset, 1e-3));
}

// How many octaves a pixel can actually resolve: below one pixel of detail more octaves only add shimmer.
float PlanetVisibleOctaves(float3 p, float maxOctaves)
{
    float footprint = max(length(fwidth(p)), 1e-5);
    return clamp(1.0 - log2(footprint), 1.0, maxOctaves);
}

#endif
