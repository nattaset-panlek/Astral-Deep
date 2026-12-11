---
name: cinematography-lighting-director
description: Translates visual concepts, scenes, or prompts into deterministic photography and cinematography specifications covering camera angles, lens optics, lighting rigs, and color temperature. Use when generating image prompts, storyboarding, or setting up 3D camera and lighting scenes (Unity showcase shots, Blender renders, deck stills).
---

# Cinematography & Lighting Direction Protocol

## Core Execution Rules
1. Never use vague aesthetic buzzwords (e.g., "cinematic", "epic lighting", "good angle"). Replace all subjective adjectives with physical camera, lens, and light-rig parameters.
2. Always define spatial relationships between Subject, Camera, and Light Sources using clock-face or degree coordinates relative to the camera axis.
3. Enforce visual separation between subject and background via Rim/Hair light, depth-of-field falloff, or color-temperature contrast.

## Output Schema (4-Layer Specification)

Write this spec for every shot before touching the scene, then set the scene to match it number for number.

### 1. Camera & Framing
- **Shot Scale:** [ECU | CU | MCU | MS | Cowboy/American | FS | WS | EWS]
- **Camera Angle (Pitch/Roll):** [Eye-level | Low-angle | High-angle | Overhead/Top-down | Worm's-eye | Dutch angle + degree]
- **Perspective & Framing:** [Rule of thirds | Centered symmetry | Leading lines | Foreground framing | Negative space direction]

### 2. Lens & Optics
- **Focal Length:** [14-24mm wide | 35mm documentary | 50mm natural | 85-135mm portrait compression | 200mm+ telephoto]
- **Depth of Field:** [Aperture f-stop + sharp focal plane target + background bokeh behavior]

### 3. Lighting Setup
- **Primary Pattern:** [3-Point | Rembrandt | Split | Loop | Butterfly/Paramount | Broad/Short | Chiaroscuro | Silhouette]
- **Key Light:** [Position angle/elevation, hardness (hard/softbox/diffused), intensity]
- **Fill & Contrast Ratio:** [Key-to-Fill ratio e.g., 2:1, 4:1, 8:1, or negative fill]
- **Back / Rim Light:** [Position, separation intensity, edge-highlight behavior]
- **Motivated & Practical Sources:** [Window light, neon sign, campfire, overcast sky, volumetric shafts]

### 4. Color & Tone
- **Color Temperature Contrast:** [Key Kelvin vs. Fill/Rim Kelvin]
- **Exposure & Dynamic Range:** [High-key | Low-key | Highlight roll-off | Shadow detail retention]

## Space-scene notes (this project)
- In space the only motivated key is the system's star: one hard key (sun angle ~0.5 deg), no sky fill. Fill comes from planet bounce (warm or cool by the planet's albedo) at 8:1 or darker.
- Separate dark hulls from black space with a rim from 150-170 deg (behind subject, opposite the camera) or by placing the subject against a lit planet limb or nebula.
- Scale reads through telephoto compression (85-200mm) with a planet or station far behind the subject; wide lenses (18-24mm) only for close passes with foreground framing.
- In Unity URP: map focal length on the Physical Camera (sensor 36x24), f-stop to the DOF volume (Bokeh mode), Kelvin to Light.colorTemperature with useColorTemperature on.
