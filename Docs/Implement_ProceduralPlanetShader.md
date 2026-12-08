# Implement: Procedural Planet, Atmosphere, Ring & Star Shader System

> **สถานะ:** **พร้อมส่งต่อให้ Agent Dev เริ่มลงมือ (`PPS-0` → `PPS-8`)** (อัปเดต 2026-12-07)
> **ที่มา:** อ่านวิเคราะห์จาก `planet_base.blend`, `planet_gas_base.blend`, `planet_moon_base.blend` ใน `F:\Work_new\3D\Speacship\Map\planet\`, โค้ดจริงใน `Assets/AstralDeep/SystemView/`, `Assets/AstralDeep/Data/galaxies.json`, `Assets/AstralDeep/Editor/MainSceneBuilder.cs`, `Assets/AstralDeep/Editor/SandboxSceneBuilder.cs` และคำตัดสินของผู้ใช้ (2026-12-07)
> **เป้าหมาย:** เลิกใช้ texture cube-cross 4064² ที่ bake จาก Blender แล้วเปลี่ยนเป็นระบบ Procedural Shader เต็มรูปแบบสำหรับ **ดาวเคราะห์ 6 ชนิด (Rocky, Desert, Ice, Lava, Gas, Moon)**, **วงแหวน (ทั้ง Gas และ Rocky)**, **ชั้นบรรยากาศเมื่อซูมใกล้ที่อ้างอิงดาวฤกษ์ (Star-Referenced Atmosphere)** และ **ดาวฤกษ์ Procedural (`StarSurface` + `StarCorona`)** พร้อม **Render Range / Focus-Based Detail LOD** และ **Camera Proximity Overlap Fade** สำหรับการ์ดจอระดับเริ่มต้น **NVIDIA GTX 1050**
> **เอกสารที่เกี่ยวข้อง:** [Implement_SystemScaleAndWarp.md](Implement_SystemScaleAndWarp.md) · [CodingStandards.md](CodingStandards.md) · [Architecture.md](Architecture.md) · [tasks.md](../tasks.md)

---

## 1. ผลวิเคราะห์ต้นฉบับ Blender และข้อมูลจริงจาก `galaxies.json`

### 1.1 สูตรจากไฟล์ `.blend` ต้นฉบับ

| ชนิด | สูตรใน Blender | จุดที่ต้องระวังตอนแปลง |
|---|---|---|
| **Rocky** (`planet_01`) | Mix 20% ระหว่างพิกัด Generated กับ ridged noise (scale 0.1) → Mapping → Ridged Multifractal (scale 2, detail 15, rough 0.508, lacunarity 2.7, offset 0.85, gain 3.6) → ColorRamp 6 สี (LINEAR) | noise ตัว warp ใช้ **UV** เป็น input ใน Rocky (ไม่ใช่ 3D) ใน shader เปลี่ยนเป็นพิกัด 3D เพื่อไม่ให้มีรอยตะเข็บและขั้วบีบ ลายจะต่างจาก bake เดิมเล็กน้อย |
| **Moon** (`planet_01` ใน `moon_base`) | โครงเดียวกับ Rocky: offset −0.35, gain 2, lacunarity 3, Mapping หมุน/scale 0.5, ramp 6 สีโทนเทา | warp ใช้พิกัด Generated ใช้ shader ตัวเดียวกับ Rocky ได้ |
| **Gas** (`planet_0`) | พิกัด Object × (0,0,1) เหลือแค่ Z → Mapping offset (2.3, 3.2, −3.4) → Mix 10.8% กับ FBM (scale 3.9, detail 14.6, distortion 2.5, lacunarity 3.9) → FBM (scale 2, detail 15) → ColorRamp 9 สี | แถบเกิดจากการแปรผันตามแกน Z เป็นหลัก noise ทำหน้าที่ทำให้แถบเป็นคลื่น |
| **Ring** (`planet_ring`) | Length ของพิกัด Object (รัศมี) → Mapping → FBM scale 10 → ColorRamp 3 จุด (alpha 0 → 1) → Mix Shader กับ Transparent | ใช้ `length(positionOS.xz)` ของ mesh วงแหวน ต้องใช้ blend แบบโปร่งใส |

ข้อเท็จจริงจากไฟล์ `.blend`:
- ทุก ColorRamp เป็น `LINEAR` และ color mode `RGB` จึงแปลงเป็น Texture2D 1D lookup (`256×1`) ได้ตรงๆ
- `Image Texture "Bake"` ในไฟล์ gas/moon ไม่ได้ต่อเข้า node ใด ไม่ต้องสนใจ
- ต้นฉบับไม่มี displacement และไม่มี normal map (Principled roughness 0, emission 0)
- mesh `Sherep` เดิมมีเพียง 602 vertices ขอบดาวจะเห็นเป็นเหลี่ยมเมื่อซูมใกล้ ดูหัวข้อ 7
- noise ของ Blender ใช้ hash/perlin เฉพาะตัว จึงเลียนแบบสูตรและ mood/vibe ได้ แต่ **ไม่เหมือน bake เดิมทีละ pixel** (ผู้ใช้ยอมรับแล้ว)

### 1.2 Real Data Baseline จาก `Assets/AstralDeep/Data/galaxies.json`

จากการตรวจสอบข้อมูลจริงใน `Assets/AstralDeep/Data/galaxies.json`:
- **Stars (`1,000` ดวง):**
  - Spectral `Class`: `M: 374`, `K: 259`, `G: 208`, `F: 91`, `A: 51`, `B: 13`, `O: 4`
  - ตัวอย่างค่า `Color` (hex): `#ffb46b`, `#fff4ea`, `#ffd2a1`, `#f8f7ff`, `#cad7ff`, `#9bb0ff`, `#aabfff`
  - `RadiusKm`: `208,869` – `8,210,804` km (`208.9` – `8,210.8` scaled units ที่ `SolarSystemBuilder.Scale = 1e-6`)
- **Planets (`3,903` ดวง):**
  - `PlanetType`: `"None": 3,655`, `"Gas": 248`
  - `OrbitAU`: `0.36` – `10.614` AU
  - `RadiusKm`: `2,000` – `79,945` km (`2.0` – `79.95` scaled units)
- **Rings (`Ring == true`):**
  - มีดาวที่ตั้งค่า `Ring: true` ไว้แล้วใน JSON: **non-Gas (`PlanetType == "None"`) จำนวน `293` ดวง** และ **Gas จำนวน `20` ดวง**
  - ดังนั้น **ไม่ต้องแก้ไข schema หรือข้อมูลใน `galaxies.json` เลย** แค่เปิดให้ Rocky model รองรับวงแหวนและส่งผ่าน `OrbitAU` + `StarData.Seed/Class` เข้าระบบ
- **ช่องว่างในโค้ดปัจจุบันที่ต้องต่อเพิ่ม (จากไฟล์ที่อ่านจริง):**
  - `SystemLayout.Create(StarData)` (`Assets/AstralDeep/SystemView/Scripts/SystemLayout.cs`) ยังไม่ได้ส่ง `star.Seed`, `star.Class`, และ `planet.OrbitAU` เข้า `CelestialBody`
  - `SolarSystemBuilder.cs:139` มี shortcut `// shortcut: only the gas model has a ring mesh...` ทำให้ดาวหินที่มี `Ring: true` ทั้ง 293 ดวงยังไม่แสดงวงแหวน
  - `Assets/AstralDeep/Shared/Settings/SpaceVolumeProfile.asset` ปัจจุบันตั้ง `Bloom` ไว้เป็น `active: 0` (ปิดอยู่) แต่เปิด `ScreenSpaceLensFlare` (`active: 1`) ดังนั้น `StarSurface` และ `StarCorona` ต้องดูสวยและเรืองแสงในตัวได้แม้ Bloom จะปิดอยู่

---

## 2. การตัดสินใจที่ปิดแล้ว (Locked Decisions — 2026-12-07) และขอบเขตงาน

คำถามเปิดทั้ง 5 ข้อและความต้องการเพิ่มเติมจากผู้ใช้ได้รับการตัดสินใจครบแล้ว ดังนี้:

| # | หัวข้อ | คำตัดสินที่ยืนยันแล้ว | ผลต่อการออกแบบ |
|---|---|---|---|
| 1 | **GPU ต่ำสุดที่ต้องรองรับ** | **NVIDIA GeForce GTX 1050** *(ผู้ใช้พิมพ์ "RTX 1050" หมายถึงการ์ดระดับเริ่มต้น GTX 1050 Pascal GP107, 2–4 GB VRAM, ~1.8 TFLOPS FP32, SM 4.5 / DX11 URP, ไม่มี RT cores)* | งบ GPU ทั้งหมดอ้างอิง GTX 1050 @ 1080p: Hero Planet ≤ `2.0 ms`, Hero Star ≤ `1.2 ms`, Normal System ≤ `0.6 ms`; ใช้ uniform per-body branching เลี่ยง warp divergence และใช้ analytic atmosphere (0 raymarch loops) |
| 2 | **ระยะเข้าใกล้กล้อง / Overlap** | **Fade ออกเมื่อกล้องเข้าใกล้จนใกล้ชนหรือจะทะลุผิวดาว** *(เหมือน character/wall fade)* | ใช้ Screen-Door Dither Fade ทั้งใน `Forward` และ `DepthOnly` สำหรับ Opaque (Surface/Star) และ Smooth Alpha Fade สำหรับ Transparent (Atmosphere/Ring/Corona) ไม่ให้เห็น near-clip ตัดขอบหรือด้านในทรงกลมกลวง |
| 3 | **ชนิดดาวเพิ่ม** | **เพิ่ม `Desert` (ทะเลทราย), `Ice` (น้ำแข็ง), `Lava` (ลาวา)** | รวมเป็น 6 Biomes (`Rocky`, `Desert`, `Ice`, `Lava`, `Gas`, `Moon`) สุ่มแบบ deterministic จาก `Seed` + `OrbitAU` + `StarClass` โดยไม่แก้ `galaxies.json` |
| 4 | **วงแหวนของ Rocky** | **เปิดใช้งานได้** *(ตามทฤษฎีของดาวหิน/น้ำแข็ง/ซากชน)* | เติม Ring mesh ให้ `RockyPlanet.prefab` และสุ่มโปรไฟล์วงแหวน (หิน/ฝุ่น/น้ำแข็ง) สำหรับดาวที่มี `Ring == true` ทั้ง 293 ดวง |
| 5 | **Visual Parity** | **ยอมรับได้** ที่ลายไม่ตรง bake เดิมทีละ pixel ขอให้ได้ **mood และ vibe ของดวงดาว** | ปรับสูตรและ palette ให้ได้อารมณ์อวกาศคมชัด เทียบกับ Blender reference ใน Sandbox ก่อนเดินต่อ |
| 6 | **Render Range & Focus Detail LOD** | **ทำระบบคล้าย chunk/focus LOD**: ใกล้และอยู่ในจุด Focus ลายชัดเต็มที่, ไกล/นอกโฟกัสค่อยๆ Fade รายละเอียดลง, ซูมออกไกล shader ลดการ render noise ได้จริง | คำนวณ `PlanetRenderRange` 4 ระดับ (`Hero / Mid / Far / Dot`) คุมจำนวน octave และเปิด/ปิด Atmosphere+Ring จาก CPU + Focus-Center Micro-Octave Weighting ใน shader |
| 7 | **Close-Up Star-Referenced Atmosphere** | **มีชั้นบรรยากาศตอนซูมใกล้** โดยอ้างอิงดาวฤกษ์ (ตำแหน่ง + สี + ความสว่าง) | เพิ่ม Surface Aerial Haze + `PlanetAtmosphere.shader` (Analytic Rayleigh + Terminator Twilight + Mie Backlit Crescent) |
| 8 | **Procedural Star Shader** | **ทำ shader ดาวฤกษ์ด้วย** อ้างอิง `Seed`, `StarData.Class` (`O..M`), `StarData.Color` | เพิ่ม `StarSurface.shader` + `StarCorona.shader` แทน `ScaledBody` เดิมของดาวฤกษ์ |

### ขอบเขตงานรอบนี้

**ทำในรอบนี้:**
1. ดาวเคราะห์ 6 Biomes (`Rocky`, `Desert`, `Ice`, `Lava`, `Gas`, `Moon`) + วงแหวนทั้ง Gas และ Rocky (`Ring == true`) แบบ deterministic จาก `Seed`
2. ดาวฤกษ์ Procedural (`StarSurface` + `StarCorona`) ตาม Spectral Class `O/B/A/F/G/K/M` และ `StarData.Seed`
3. Render Range & Focus-Based Detail LOD 4 ระดับ + Continuous `fwidth` Octave Fade + Focus-Center Micro-Octave Weighting
4. Camera Proximity / Overlap Fade (Dither ทั้ง Forward & DepthOnly สำหรับ Opaque, Alpha Fade สำหรับ Transparent)
5. Star-Referenced Close-Up Atmosphere (Surface Aerial Haze + Analytic Outer Shell)
6. Procedural Multi-LOD Icosphere แก้ขอบเหลี่ยมของ mesh `Sherep` เดิม
7. Visual Test Bench ใน `Scenes/Sandbox.unity` + EditMode Tests ครบชุด

**ไม่ทำในรอบนี้:**
- Geometric displacement / tessellation บน vertex (ทำให้ silhouette แตกและหนักเกิน GTX 1050)
- Volumetric cloud layer แยก mesh แบบ 3D raymarching
- City lights กลางคืน (ยังไม่มีข้อมูลประชากร/เมืองในระบบดาว)
- Multi-bounce physical raymarched atmosphere (ใช้ analytic chord optical depth แทน)
- เงาจากดาวบริวารดวงอื่นพาดข้ามดาว

---

## 3. สถาปัตยกรรมและโครงสร้างไฟล์

```text
Assets/AstralDeep/SystemView/
  Shaders/
    Planet/
      PlanetNoise.hlsl          ฟังก์ชัน noise ร่วม: PCG 3D hash, gradient noise, FBM, Ridged Multifractal, Domain Warp
      PlanetCommon.hlsl         vertex/world helpers, _StarPositionWS/_StarColor/_StarIntensity lighting, Proximity Dither Fade, Focus Weight
      PlanetRocky.shader        Rocky, Desert, Ice, Lava, Moon (Surface Aerial Haze, Lava HDR Emissive, Ice Specular, Dither DepthOnly)
      PlanetGas.shader          Gas Giants (anisotropic zonal bands, storms, Surface Aerial Haze, Dither DepthOnly)
      PlanetRing.shader         Gas & Rocky Rings (Transparent, radial FBM, analytic planet shadow, near-plane & far LOD fade)
      PlanetAtmosphere.shader   Close-Up Star-Referenced Atmosphere (Cull Front, Analytic Rayleigh/Mie/Terminator, 0 loops)
    Star/
      StarSurface.shader        Procedural Star (convection granulation, sunspots, Eddington limb darkening, Render Range LOD, Dither DepthOnly)
      StarCorona.shader         Outer Corona Shell (Cull Front, Additive, analytic glow + close-up plasma streamers)
    ScaledBody.shader           คงไว้ชั่วคราวจนถึง PPS-8 ค่อยลบพร้อม texture เก่า
  Scripts/
    PlanetBiome.cs              enum: Rocky, Desert, Ice, Lava, Gas, Moon
    PlanetLook.cs               struct ข้อมูลล้วน (ไม่มี Unity object) พารามิเตอร์สี/noise/atmosphere/ring ต่อ 1 ดาวเคราะห์/ดวงจันทร์
    StarLook.cs                 struct ข้อมูลล้วน พารามิเตอร์จาก Seed + Spectral Class สำหรับดาวฤกษ์
    PlanetLookGenerator.cs      static, deterministic (System.Random, LookVersion = 1)
    PlanetPaletteSet.cs         ScriptableObject เก็บ ColorRamp สำหรับทั้ง 6 biomes, ring, และ star classes
    PlanetRampCache.cs          สร้างและแคช Texture2D 256×1 (Linear, Clamp, RGBA32) ต่อ palette + quantized jitter
    PlanetLodState.cs           struct สถานะ LOD ต่อดวงต่อเฟรม (DetailLevel 0..3, MaxOctaves, AtmoFade, RingFade, ShouldRenderAtmo/Ring)
    PlanetRenderRange.cs        static pure math คำนวณ screenPx, focusWeight, Tier 0..3 และ hysteresis (EditMode-testable)
    ProceduralSphereMesh.cs     สร้าง Icosphere 3 ระดับ (LOD0 ~5,120 tris, LOD1 ~1,280 tris, LOD2 ~320 tris) + Annular Ring Mesh
    CelestialBody.cs            (แก้ไข) เพิ่ม Seed, IsGas, HasRing เดิม + OrbitAU, StarClass (default parameter คง backward-compat)
    SystemLayout.cs             (แก้ไข) ส่ง star.Seed, star.Class และ planet.OrbitAU เข้า CelestialBody
    PlanetModel.cs              (แก้ไข) รองรับ _atmosphere / _corona renderer, Paint(PlanetLook,...), PaintStar(StarLook,...), ApplyLodState(...)
    SolarSystemBuilder.cs       (แก้ไข) เลิกใช้ _rockyTextures/_gasTextures/_moonTextures/PickTexture, ใช้ PlanetLookGenerator + PlanetRenderRange
    SystemViewMode.cs           (แก้ไข) ส่งกล้อง scaled/FOV/focus ให้ _builder.Sync(...) และ tint _sunLight ตามสีดาวฤกษ์
  Materials/
    PlanetRocky.mat
    PlanetGas.mat
    PlanetRing.mat
    PlanetAtmosphere.mat
    StarSurface.mat
    StarCorona.mat
  Palettes/
    PlanetPaletteSet.asset

Assets/AstralDeep/Sandbox/
  AstralDeep.Sandbox.asmdef     (แก้ไข) เพิ่ม reference "AstralDeep.SystemView" (ทางเดียวเท่านั้น)
  Scripts/
    PlanetSandboxBench.cs       (ใหม่ใน PPS-0) แท่นทดสอบใน Sandbox.unity: ดาว 6 biomes, ring, star O/G/M, ปุ่มเปลี่ยน seed/ระยะ/มุมดาวฤกษ์

Assets/AstralDeep/Editor/
  MainSceneBuilder.cs           (แก้ไขใน PPS-6/7) ผูก material ใหม่, เพิ่ม ring/atmo/corona child, ถอด texture arrays เก่า
  SandboxSceneBuilder.cs        (แก้ไขใน PPS-0) เพิ่ม PlanetSandboxBench ลง Sandbox.unity

Assets/AstralDeep/Tests/EditMode/
  PlanetLookGeneratorTests.cs   (ใหม่ใน PPS-3) determinism, golden seeds, biome distribution, value ranges
  PlanetRenderRangeTests.cs     (ใหม่ใน PPS-2) screenPx, focus weighting, 4-tier thresholds, proximity fade math
  PlanetShaderCompileTests.cs   (ใหม่ใน PPS-6) Shader.Find + !ShaderUtil.ShaderHasError สำหรับทุก shader ใหม่
```

### กฎสถาปัตยกรรมที่ต้องรักษา (`CodingStandards.md` + `Architecture.md`)
- **Assembly DAG:** ทุกสคริปต์ runtime อยู่ใน `AstralDeep.SystemView` ไม่สร้าง `.asmdef` ใหม่และ **ห้าม** อ้างถึง `GalaxyMap` หรือ `Sandbox` (`Sandbox` อ้างถึง `SystemView` ได้ฝ่ายเดียว)
- **1 ไฟล์ = 1 type:** ทุก class / struct / enum แยกไฟล์ชื่อตรงกับชื่อ type
- **`#region` ordering:** `Constants` → `Inspector` → `State` → `Properties` → `Events` → `Unity Lifecycle` → `Public API` → `Private Methods`
- **No `UnityEngine.Random` / No `GameObject.Find` / No Tags:** ใช้ `System.Random` จาก Seed เสมอ และเก็บ reference ผ่าน `[SerializeField] private` + `Initialize(...)`
- **Object-Space Sampling:** การสุ่มลายใน shader ใช้ **Object-Space Position** (`positionOS.xyz` บน sphere เส้นผ่านศูนย์กลาง `1.0`, รัศมี `0.5`) เพื่อรักษาความละเอียดของ float ใน Scaled Space

---

## 4. Seed, Biomes, Star Classes & Data Contracts

### 4.1 การต่อข้อมูลเข้า `CelestialBody` และ `SystemLayout`

1. **`CelestialBody.cs`:** ขยาย constructor แบบ backward-compatible (ไม่ทำลาย test เดิม):
   ```csharp
   public CelestialBody(
       string name,
       CelestialKind kind,
       double3 position,
       double radius,
       Color color,
       int seed = 0,
       bool isGas = false,
       bool hasRing = false,
       double orbitAU = 1d,
       string starClass = "G")
   ```
   เพิ่ม Read-only properties: `public double OrbitAU { get; }` และ `public string StarClass { get; }`
2. **`SystemLayout.cs` (`Create(StarData star)`):**
   - ตัวดาวฤกษ์: ส่ง `seed: star.Seed`, `starClass: string.IsNullOrEmpty(star.Class) ? "G" : star.Class`
   - ดาวเคราะห์: ส่ง `orbitAU: planet.OrbitAU`, `starClass: star.Class`
   - ดวงจันทร์: ส่ง `orbitAU: planet.OrbitAU`, `starClass: star.Class`

### 4.2 การเลือก Biome จากข้อมูลจริง (`PlanetBiome`)

`PlanetLookGenerator.DetermineBiome(int seed, CelestialKind kind, bool isGas, double orbitAU, string starClass)`:
1. ถ้า `kind == CelestialKind.Moon` → `PlanetBiome.Moon`
2. ถ้า `isGas` → `PlanetBiome.Gas`
3. สำหรับดาวหิน (`PlanetType == "None"`): คำนวณ **Thermal Index** $T_{\text{norm}}$ โดยประมาณจาก `OrbitAU` และกำลังส่องสว่างสัมพันธ์ของ `StarClass` (`O/B` ร้อนสุด, `M` เย็นสุด):
   - **Hot Zone** (ใกล้ดาวมาก): bias ไปทาง `Lava` (45%), `Desert` (35%), `Rocky` (20%)
   - **Temperate Zone** (ระยะกลาง): bias ไปทาง `Rocky` (45%), `Desert` (35%), `Ice` (10%), `Lava` (10%)
   - **Cold Zone** (ไกลดาว): bias ไปทาง `Ice` (55%), `Rocky` (35%), `Desert` (10%)
   - ใช้ deterministic hash/RNG ของ `seed` เลือกจากน้ำหนักของโซนนั้น เพื่อให้ดาวใกล้ดาวฤกษ์ดูร้อนระอุและดาววงนอกดูเยือกแข็งตามหลักดาราศาสตร์ โดยยังคงความหลากหลาย

### 4.3 โปรไฟล์ภาพของดาวทั้ง 6 ชนิด

| Biome | Shader | สูตร Noise & ลักษณะลาย | Ramp / สี / พื้นผิวพิเศษ | Atmosphere Profile | Ring Profile (เมื่อ `HasRing`) |
|---|---|---|---|---|---|
| **Rocky** | `PlanetRocky` | Ridged Multifractal + 20% 3D Domain Warp (สืบทอดสูตร Blender `planet_base`) | 6 สีโทนหิน/ดิน/แร่, roughness ด้าน, specular ต่ำมาก | บรรยากาศบาง–ปานกลาง (ฟ้าหม่น / เทาอมฟ้า / อำพันอ่อน) หรือไม่มีเลย (`AtmoDensity = 0`) | วงแหวนหิน/ฝุ่นสีเทา–น้ำตาลเข้ม ช่องว่างถี่ (`Cassini-like gaps`) |
| **Desert** | `PlanetRocky` | Ridged + FBM ผสม, Warp มี anisotropy เล็กน้อยแนวละติจูดคล้ายสันทรายและหุบเขาแห้ง | 6 สีโทนทราย/สนิมเหล็ก/ดินแดง, ไม่มี specular น้ำ | บรรยากาศฝุ่นส้ม-ทอง/ชมพูหม่น (Mie dust glow ชัดตอนหันเข้าดาวฤกษ์) | วงแหวนฝุ่นทรายละเอียดสีทองหม่น-สนิม โปร่งบาง |
| **Ice** | `PlanetRocky` | Ridged รอยร้าวเปลือกน้ำแข็ง (คม, gain สูง) + FBM แผ่นน้ำแข็งเรียบ | 6 สีโทนขาว-ฟ้าใส-น้ำเงินลึก, **Specular Glint สูง** บนแผ่นน้ำแข็งเรียบเมื่อโดนแสงดาว | บรรยากาศบางสีฟ้าเย็น/ไซแอนใส | วงแหวนผลึกน้ำแข็งสีขาวอมฟ้า สะท้อนแสงดาวฤกษ์สว่างชัด |
| **Lava** | `PlanetRocky` | Ridged แบบรอยแตกเปลือกโลก (`invert ridge` ใกล้ฐาน = ร่องแมกมา) + เปลือกบะซอลต์ดำ | เปลือกหินสีถ่าน/เทาดำด้าน + **HDR Magma Emission** สีส้ม-แดง-เหลืองตามร่องแตก **สว่างเห็นได้แม้ด้านกลางคืน** | บรรยากาศควันเถ้าภูเขาไฟสีส้มแดงคล้ำ (เฉพาะด้านใกล้ดาว/ร่องแสง) | วงแหวนหินภูเขาไฟคล้ำ + ฝุ่นเรืองแสงอุ่นบางๆ รอบวงใน |
| **Gas** | `PlanetGas` | พิกัด Y (แกนตั้งของ sphere ใน Unity) × band frequency + FBM Domain Warp แรง (1.5–3.0) + Storm swirls | 9 สีสลับแถบพายุ (ครีม/ส้ม/น้ำตาล/ฟ้าคราม/ม่วงหม่น), limb haze นุ่ม | บรรยากาศหนา (ขอบฟุ้งตามสีหลักของแถบแก๊ส + scattering ด้านสว่าง) | วงแหวนกว้างหลายชั้น โปร่งแสงสลับแถบเข้มแบบดาวเสาร์ |
| **Moon** | `PlanetRocky` | Ridged offset ต่ำ + หลุมอุกกาบาต/รอยย่น, scale 0.5–1.2 (สืบทอด `planet_moon_base`) | 6 สีโทนเทา/เงิน/หินภูเขาไฟจาง, contrast ชัด | **ไม่มีชั้นบรรยากาศ** (`AtmoDensity = 0` → ปิด `PlanetAtmosphere` shell) | รองรับได้ถ้าข้อมูลระบุ (ค่าเริ่มต้นไม่มี) |

> **หมายเหตุสำคัญเรื่องแกนแถบของ Gas Giant:** ใน Blender แกนตั้งคือ `Z` แต่ใน Unity แกนตั้งของ sphere คือ `Y` (`positionOS.y` หลังหัก axial tilt) ดังนั้น `PlanetGas.shader` ต้องใช้ **`positionOS.y`** เป็นแกนหลักของแถบ ไม่ใช่ `z`

### 4.4 `StarLook` และ Spectral Class Presets (`O / B / A / F / G / K / M`)

| Spectral Class | โทนสีหลัก (`_StarColor`) | Granulation Scale | Flow Speed | Sunspot Strength | Limb Darkening (`_LimbPower`) | HDR Boost (`_EmissiveBoost`) | Corona Scale |
|---|---|---|---|---|---|---|---|
| **O / B** | ฟ้าขาว / น้ำเงินร้อน (`#9bb0ff`–`#cad7ff`) | 8.0–12.0 (เซลล์เล็กเดือดจัด) | 0.25–0.40 | ต่ำ (0.10–0.20) | 0.55 | 4.5–5.5 | 1.45–1.55× |
| **A / F** | ขาวบริสุทธิ์ / ขาวครีม (`#f8f7ff`–`#fff4ea`) | 6.0–9.0 | 0.16–0.24 | ปานกลาง (0.20–0.30) | 0.65 | 3.8–4.5 | 1.35–1.45× |
| **G** | เหลืองอุ่น (`#fff4ea`–`#ffd2a1`) | 5.0–7.5 | 0.10–0.16 | ปานกลาง (0.25–0.40) | 0.72 | 3.4–4.0 | 1.30–1.40× |
| **K / M** | ส้ม / แดงแคระ (`#ffb46b`–`#ff7b47`) | 3.5–5.5 (เซลล์พลาสมาใหญ่) | 0.05–0.10 | สูง (0.40–0.65, จุดมืดชัด) | 0.85 | 2.8–3.5 | 1.25–1.35× |

### 4.5 ลำดับการสุ่มใน `PlanetLookGenerator` และ `PlanetRampCache`

1. **`const int LookVersion = 1;`:** ครอบ `Generate(...)` และ `GenerateStar(...)` ไว้ ห้ามสลับลำดับ `random.Next()` / `random.NextDouble()` เด็ดขาด และให้มี Golden Seed Unit Tests ตรวจค่า
2. **`PlanetLook` (struct ล้วน):**
   - `Biome` (`PlanetBiome`), `PaletteIndex` (`int`), `HueJitter`, `SatJitter`, `ValJitter`
   - `NoiseOffset` (`Vector3`, ช่วง `[-64, +64]`), `NoiseScale`, `WarpStrength`, `Lacunarity`, `Gain`, `RidgeOffset`, `BandFrequency`, `Distortion`
   - `LavaEmissiveThreshold`, `LavaEmissiveBoost`, `IceSpecular`
   - `AxialTiltDegrees` (`Vector2` pitch/roll สำหรับหมุนแกนหมุนดาว)
   - `AtmoColor` (`Color`), `AtmoSunsetColor` (`Color`), `AtmoDensity` (`0` = ปิด), `AtmoScale` (`1.03–1.08`), `MieStrength`
   - `RingPaletteIndex` (`int`), `RingInnerRadius` (`0.62–0.75`), `RingOuterRadius` (`1.10–1.45`), `RingOpacity` (`0.45–0.90`), `RingScale`
3. **`PlanetRampCache`:** สร้าง `Texture2D(256, 1, TextureFormat.RGBA32, false, linear: true)` ที่ `wrapMode = Clamp`, `filterMode = Bilinear` แคชด้วย key `(paletteKind, paletteIndex, quantizedHue, quantizedSat, quantizedVal)` เพื่อลด draw-state churn และไม่รั่ว VRAM (`Clear()` ทำความสะอาดได้ใน EditMode tests / OnDestroy)
4. **Uniform & `MaterialPropertyBlock` Contract:**
   - **Global Shader Properties** (ตั้งโดย `SolarSystemBuilder` / `SystemViewMode` / Quality Settings):
     - `_StarPositionWS` (`Vector3`): ตำแหน่งดาวฤกษ์ใน scaled/world space เทียบกับกล้อง
     - `_StarColor` (`Color`, linear): สีของดาวฤกษ์ในระบบปัจจุบัน
     - `_StarIntensity` (`float`): ความเข้มแสงดาวฤกษ์ตาม Spectral Class (`0.85–1.35`)
     - `_PlanetMaxOctaves` (`float`): เพดาน octave ตาม Quality (`High = 10`, `Medium/GTX 1050 = 8`, `Low = 6`)
     - `_PlanetRenderRangeScale` (`float`): ตัวคูณระยะ Render Range (`High = 1.0`, `Medium = 0.8`, `Low = 0.6`)
     - `_FocusPositionWS` (`Vector3`): จุดโฟกัสในโลก scaled space (ยาน/เป้าที่เลือก) สำหรับคำนวณ Focus Priority
   - **Per-Body `MaterialPropertyBlock` Properties** (ตั้งโดย `PlanetModel` เท่านั้น ห้าม builder ตั้งเอง):
     - `_RampTex` (`Texture`), `_BaseColor` (`Color`, คูณ `CelestialBody.Color` เดิม), `_NoiseParams` (`Vector4`: scale, warp, lacunarity, gain), `_NoiseParams2` (`Vector4`: ridgeOffset, bandFreq, distortion, biomeMode), `_NoiseOffset` (`Vector3`)
     - `_FeatureParams` (`Vector4`: lavaThreshold, lavaEmissiveBoost, iceSpecular, ambient)
     - `_AtmoColor` (`Color`), `_AtmoSunsetColor` (`Color`), `_AtmoParams` (`Vector4`: density, scale, mieStrength, rimPower)
     - `_RingParams` (`Vector4`: innerRadius, outerRadius, opacity, noiseScale), `_RingRampTex` (`Texture`)
     - `_BodyParamsWS` (`Vector4`: `xyz = bodyCenterWS`, `w = bodyRadiusWS`) — **อัปเดตเมื่อกล้องขยับหรือตั้งจาก `transform.position` / `lossyScale` เพื่อให้ Proximity Fade แม่นทั้ง `Main.unity` และ `Sandbox.unity`**
     - `_BodyLodParams` (`Vector4`: `x = DetailLevel (0..3)`, `y = EffectiveMaxOctaves`, `z = DetailBlend (0..1)`, `w = FocusScreenWeight (0..1)`)

---

## 5. Shader & Performance Architecture (GTX 1050 Target)

### 5.1 Noise (`PlanetNoise.hlsl`)

- ใช้ **3D Gradient Noise ด้วย PCG Integer Hash** (ไม่มี texture lookup, ไม่มี 2D UV seam, deterministic ข้ามทุก GPU)
- **FBM:** วน loop จาก `i = 0` ถึง `maxOctaves - 1` โดยใช้ `unity_loop` / `break` เมื่อเกิน `effectiveOctaves`
- **Ridged Multifractal:** `signal = ridgeOffset - abs(n); signal *= signal; signal *= weight; weight = saturate(signal * gain);` ตามสูตร Blender
- **3D Domain Warp:** `pWarped = lerp(p, p + warpVec * 0.5, warpStrength)` รองรับ anisotropy (บีบแกน Y เพื่อทำแนวแถบ Gas/Desert)

### 5.2 Render Range & Focus-Based Detail LOD ("Chunk-Like" System)

ระบบนี้ทำงานร่วมกัน 2 ชั้น (CPU `PlanetRenderRange` + GPU Shader) เพื่อลดงาน Render ของ GPU จริงๆ เมื่อซูมออกไกลหรืออยู่นอกระยะโฟกัส:

#### ชั้นที่ 1 — CPU `PlanetRenderRange.Evaluate(...)` (Per-Body Per-Frame)

คำนวณขนาดเชิงมุมบนหน้าจอและน้ำหนัก Focus:
$$\text{screenPx} = \frac{2 \cdot R_{\text{WS}}}{\max(d_{\text{cam}}, R_{\text{WS}})} \cdot \frac{H_{\text{screen}}}{2 \tan(\text{FOV}/2)}$$
$$\text{focusWeight} = \text{smoothstep}(0.85, 0.25, \text{ndcRadiusFromCenter}) \text{ (หรือ } 1.0 \text{ เมื่อเป็นเป้าที่กำลังโฟกัส)}$$
$$\text{effectivePx} = \text{screenPx} \cdot \text{lerp}(0.65, 1.0, \text{focusWeight}) \cdot \text{\_PlanetRenderRangeScale}$$

แบ่ง Render Range ออกเป็น **4 Tier ชัดเจน** (มี hysteresis ±10% กันการกระพริบที่ขอบระยะ):

| Tier | ชื่อ | เงื่อนไข `effectivePx` | `_BodyLodParams.x` (`DetailLevel`) | Max Octaves | สิ่งที่ Shader คำนวณ | Atmosphere & Ring & Mesh |
|---|---|---|---|---|---|---|
| **Tier 0** | **Hero Close-Up** | `≥ 180 px` | `0` | `min(_PlanetMaxOctaves, 10)` | Warp + Primary Noise + Micro-Detail Octaves (ถ่วงน้ำหนักด้วย Focus Cone) + Aerial Haze + Ice Specular / Lava Emissive | เปิด Atmosphere เต็ม + เปิด Ring เต็ม + Mesh `LOD0` |
| **Tier 1** | **Mid Range** | `40 – 180 px` | `1` | `min(_PlanetMaxOctaves, 6)` | Warp เบา + Primary Noise สูงสุด 6 octaves + Aerial Haze อ่อนลง | Atmosphere ค่อยๆ Fade Out ที่ `40–70 px` + Ring เปิด (ลดเหลือ 3 octaves) + Mesh `LOD1` |
| **Tier 2** | **Far Orbit** | `8 – 40 px` | `2` | `min(_PlanetMaxOctaves, 3)` | **ตัด Domain Warp ทิ้ง** คำนวณแค่ Base FBM/Ridged 2–3 octaves + Lighting | **ปิด Atmosphere Renderer** + Ring fade out ที่ `12–25 px` + Mesh `LOD2` |
| **Tier 3** | **Dot / Macro** | `< 8 px` | `3` | `0` (Bypass Noise!) | **ข้าม loop noise ทั้งหมด!** Sample สีกลางของ Ramp (`u = 0.5`) × Star Lighting + Limb | **ปิด Atmosphere & Ring Renderer** (ไม่เสีย draw call / overdraw เลย) + Mesh `LOD2` |

> **เหตุผลทางเทคนิค (ป้องกัน Warp Divergence บน GTX 1050):** NVIDIA Pascal ประมวลผล fragment เป็น warp 32 threads พร้อมกัน การแตก branch ด้วย `_BodyLodParams.x` ซึ่งเป็น **uniform ต่อ 1 ดาวทั้งดวง** ทำให้ทั้ง 32 threads วิ่งเข้าทางเดียวกัน 100% จึง **ประหยัด GPU time ได้จริง** ต่างจาก if-else ที่เปลี่ยนค่าต่อ pixel

#### ชั้นที่ 2 — GPU Continuous Octave LOD + Focus-Center Micro-Octave Weighting

1. **Derivative Footprint (ก่อนเข้า loop):**
   ```hlsl
   float footprint = max(length(fwidth(positionOS * scale)), 1e-5);
   float maxVisibleOctaves = clamp(-log2(footprint) + 1.0, 1.0, _BodyLodParams.y);
   ```
   octave สุดท้ายจะ fade น้ำหนักด้วย `saturate(maxVisibleOctaves - i)` จึง **ไม่มีอาการลายเด้ง (popping)** เวลาซูมเข้า-ออก
2. **Focus-Center Micro-Octave Fade (เฉพาะ Tier 0 เมื่อซูมชิดมาก):**
   - คำนวณระยะจากจุดโฟกัสหน้าจอ (`screenUV` เทียบ `0.5, 0.5`) และมุมมองเทียบ normal (`NdotV`):
     $$\text{focusMask} = \text{smoothstep}(0.65, 0.15, \|\text{screenUV} - 0.5\|) \cdot \text{smoothstep}(0.15, 0.45, N \cdot V)$$
   - Octaves ลำดับที่ `6..9` (รายละเอียดผิวระดับจุลภาค) จะถูกคูณน้ำหนักด้วย `focusMask` ทำให้จุดที่ผู้เล่นจ้องอยู่ตรงกลางจอคมกริบเต็ม `10 octaves` ส่วนขอบโค้งของดาวและมุมขอบจอลดรายละเอียดลงอย่างนุ่มนวล ประหยัด ALU ตอนดาวใหญ่เต็มจอ

---

### 5.3 Camera Proximity / Overlap Fade (กันกล้องทะลุ/ชนผิวดาว)

เมื่อกล้องซูมหรือบินเข้าใกล้ผิวดาวจนเกือบชนหรือจะเข้าไปในทรงกลม ดาวจะต้องค่อยๆ Fade หายไปแบบเดียวกับ wall/character camera-overlap fade เพื่อไม่ให้เห็นขอบ near-clip ตัดแหว่งหรือเห็นด้านในทรงกลมกลวง:

1. **สูตรคำนวณค่า Fade (0 = หายสนิท, 1 = ทึบเต็ม):**
   - ใช้ตำแหน่งศูนย์กลางและรัศมีจาก `_BodyParamsWS` (`xyz = centerWS`, `w = radiusWS`):
     - **Whole-body Surface Clearance:**
       `surfAlt = length(_BodyParamsWS.xyz - _WorldSpaceCameraPos) - _BodyParamsWS.w;`
       `fadeStart = max(0.6, _BodyParamsWS.w * 0.12);` *(ใน scaled space `1 unit = 1,000 km`)*
       `fadeEnd = max(0.2, _BodyParamsWS.w * 0.02);`
       `bodyFade = smoothstep(fadeEnd, fadeStart, surfAlt);`
       *(ถ้ากล้องเข้าไปในระยะ `fadeEnd` หรือเข้าไปข้างในดาว `surfAlt <= 0` → `bodyFade = 0` ดาวหายไปทั้งหมด)*
     - **Per-Pixel Near-Plane Guard (กันขอบ ring หรือมุมเอียงโดน near clip `0.1`):**
       `pixelDist = length(input.positionWS - _WorldSpaceCameraPos);`
       `nearFade = smoothstep(0.15, 0.55, pixelDist);`
     - `finalFade = min(bodyFade, nearFade);`
2. **วิธี Fade สำหรับ Opaque (`PlanetRocky`, `PlanetGas`, `StarSurface`):**
   - ใช้ **Screen-Door Dither Fade** ด้วย Interleaved Gradient Noise (IGN) หรือ 4×4 Bayer matrix:
     `if (finalFade < 0.999) clip(finalFade - InterleavedGradientNoise(positionCS.xy));`
   - **กฎเหล็ก URP Depth Priming:** ต้องใส่คำสั่ง `clip(...)` ชุดเดียวกันนี้ใน **ทั้ง `Forward` pass และ `DepthOnly` pass** ของทุก Opaque shader มิฉะนั้น Depth Prepass จะเขียน Z ทึบไว้ในขณะที่ Forward pass dither ทะลุ ทำให้เกิดรอยแตกหรือเห็นภาพซ้อน
3. **วิธี Fade สำหรับ Transparent (`PlanetAtmosphere`, `PlanetRing`, `StarCorona`):**
   - ไม่ใช้ dither แต่คูณ `alpha *= finalFade` โดยตรง (สำหรับ Ring ที่ผู้เล่นบินผ่านได้ ใช้ `nearFade` ต่อ pixel ร่วมกับ `bodyFade` ของผิวดาวแยกกัน เพื่อให้เห็นวงแหวนจางนุ่มเวลาบินเฉียด)

---

### 5.4 Close-Up Star-Referenced Atmosphere

ชั้นบรรยากาศเมื่อซูมเข้าใกล้ดาวออกแบบเป็น 2 ส่วนที่ทำงานประสานกัน โดยอ้างอิงตำแหน่งและสีของดาวฤกษ์ (`_StarPositionWS`, `_StarColor`, `_StarIntensity`):

1. **Surface Aerial Haze (อยู่ใน `PlanetRocky.shader` / `PlanetGas.shader`, ~8 ALU):**
   - คำนวณ Fresnel `(1 - NdotV)^3` + มุมแสงดาว `NdotL`:
     - ด้านสว่าง (`NdotL > 0`): เติม Rayleigh rim tint จาก `lerp(_AtmoColor, _StarColor, 0.35)`
     - แนวเส้นแบ่งกลางวัน-กลางคืน (`NdotL ∈ [-0.15, 0.25]`): เติม Twilight/Sunset band สี `_AtmoSunsetColor` คูณ `_StarColor`
     - แสดงผลค่อยๆ ชัดเมื่ออยู่ใน Tier 0–1 (`AtmoFade`)
2. **Outer Atmosphere Shell (`PlanetAtmosphere.shader`, ~25 ALU, 0 raymarch loops):**
   - ใช้ Sphere shell ซ้อนบนตัวดาวที่ scale `1.03–1.08×` (`PlanetLook.AtmoScale`), `Cull Front`, `Queue=Transparent`, `ZWrite Off`, Blend `One OneMinusSrcAlpha` (หรือ Additive อ่อนๆ)
   - คำนวณ **Analytic Ray-Sphere Chord Optical Depth** (หาระยะตัดเส้นแสงกับทรงกลมบรรยากาศและทรงกลมผิวดาวด้วยสมการกำลังสองใน closed form — **ไม่มี loop** จึงเบาบน GTX 1050 มาก):
     - **Day Rayleigh Rim:** ขอบบรรยากาศเรืองแสงนุ่มและไล่จางออกนอกขอบดาว
     - **Terminator Glow:** ขอบแสงอาทิตย์ตกสีอุ่นตรงรอยต่อกลางวัน/กลางคืน
     - **Mie Forward Scattering (Backlit Crescent):** เมื่อกล้องมองดาวโดยมีดาวฤกษ์อยู่ด้านหลัง (`dot(viewDir, -starDir) > 0`), ขอบบรรยากาศด้านนั้นจะเกิดแสงฮาโลสว่างพุ่งตามสี `_StarColor` (อารมณ์ภาพถ่ายอวกาศจริง)
   - **เงื่อนไขแสดงผล:**
     - ถ้า `AtmoDensity <= 0.001` (เช่น `Moon` หรือดาวหินไร้บรรยากาศ) → ปิด Renderer ทันที
     - แสดงเฉพาะ Tier 0 และช่วงต้นของ Tier 1 (Fade เข้าที่ `180 px` → เต็มที่ `240 px`, Fade ออกตอนใกล้ชนตาม `bodyFade`)

---

### 5.5 Procedural Star Shaders (`StarSurface.shader` & `StarCorona.shader`)

1. **`StarSurface.shader`:**
   - **Surface Detail:** 3D Convection Granulation (`fbm` 4–6 octaves ที่เลื่อนไหลช้าๆ ตาม `_Time.y * _FlowSpeed`) + จุดมืดบนดวงอาทิตย์ (`Sunspots`: threshold noise) + ขอบสว่างรอบจุด (`Faculae`)
   - **Eddington Limb Darkening:** `limb = pow(saturate(dot(N, V)), _LimbPower)` ขอบดาวเข้มอิ่มสีและกลางดวงสว่างจัดตามฟิสิกส์ดาวฤกษ์จริง
   - **HDR Output:** คูณสีจาก `_RampTex` ด้วย `_EmissiveBoost` (ค่า 2.8–5.5) เพื่อรองรับทั้งเมื่อเปิด/ปิด Bloom
   - **Render Range LOD:** เมื่อ `DetailLevel >= 2` (อยู่ไกลมากในระบบ) ข้าม convection noise loop แล้ววาดแค่ Limb Darkening + HDR Core Glow
   - **Proximity Dither Fade & `DepthOnly`:** ใช้ชุดเดียวกันกับดาวเคราะห์ (กันกล้องพุ่งทะลุเข้าไปในดาวฤกษ์แล้วเห็นทรงกลมกลวง)
2. **`StarCorona.shader`:**
   - Sphere shell รัศมี `1.25–1.55×` ของดาวฤกษ์, `Cull Front`, `Queue=Transparent`, `Blend One One` (Additive), `ZWrite Off`
   - **Glow + Streamers:** ใช้ radial falloff (`pow(edgeFactor, power)`) รวมกับ 2-octave radial plasma streamers ที่หมุนช้าๆ เฉพาะตอนกล้องเข้าใกล้ (`DetailLevel <= 1`); เมื่อซูมไกลจะยุบเหลือ soft radial exponential halo เพื่อให้ดาวฤกษ์ยังคงดูมีรัศมีเรืองแสงแม้ `SpaceVolumeProfile` จะปิด Bloom อยู่
   - คูณ `bodyFade` เมื่อกล้องใกล้ชนผิวดาวฤกษ์

---

### 5.6 Ring Shader (`PlanetRing.shader`) และวงแหวนบน Rocky

- `PlanetRing.shader`: `Queue=Transparent`, `Cull Off`, `ZWrite Off`, `Blend SrcAlpha OneMinusSrcAlpha`
- อ่านรัศมีจาก `r = length(positionOS.xz)` (mesh วงแหวนควรมี inner/outer normalized หรือ map ผ่าน `_RingParams.xy`), คำนวณ FBM 1D/2D ตามรัศมี (Tier 0: 5 octaves + fine Cassini ringlets, Tier 1: 3 octaves, Tier 2+: fade out)
- **Analytic Planet Shadow on Ring (~6 ALU):** ตรวจว่ารังสีจากจุดบนวงแหวนไปยัง `_StarPositionWS` ตัดผ่านทรงกลมผิวดาว `_BodyParamsWS` หรือไม่ → ทำให้เกิดเงาดาวพาดลงบนวงแหวนฝั่งกลางคืนจริง เพิ่มมิติแบบอวกาศมากโดยแทบไม่กิน GPU
- **เปิดใช้งานบน Rocky (`RockyPlanet.prefab`):**
  - ใน `MainSceneBuilder.CreatePlanetPrefab(...)` ถ้า model FBX ไม่มี child ชื่อ `ring` (เช่น `RockyPlanet.fbx`), ให้สร้าง child ชื่อ `Ring` จาก `ProceduralSphereMesh.CreateRingDisc(...)` (หรือ shared asset) และผูก `PlanetRing.mat` ให้ `PlanetModel`
  - ถอด `// shortcut: only the gas model has a ring mesh...` ออกจาก `SolarSystemBuilder.cs:139` ทำให้ดาวหินทั้ง `293` ดวงที่มี `Ring: true` ใน `galaxies.json` แสดงวงแหวนตามชนิดของมันทันที

---

### 5.7 งบประมาณ GPU (GTX 1050 @ 1080p) และประตูตัดสิน Tier 2

| สถานการณ์ทดสอบ (GTX 1050, 1920×1080) | งบเป้าหมาย (GPU Time) | รายละเอียดย่อย |
|---|---|---|
| **1 Hero Planet เต็มจอ + Atmo + Ring** | **≤ 2.0 ms** | Surface ≤ 1.50 ms · Atmosphere ≤ 0.35 ms · Ring ≤ 0.15 ms |
| **1 Hero Star ใกล้จอ + Corona** | **≤ 1.2 ms** | StarSurface ≤ 0.90 ms · StarCorona ≤ 0.30 ms |
| **Normal System View** (1 Star + 4–8 Planets + Moons) | **≤ 0.6 ms รวม** | ดาวส่วนใหญ่ตก Tier 2–3 (0–3 octaves, ไม่มี Atmo/Ring) |

**ประตูตัดสิน (`PPS-2`):**
- ทดสอบบน `Sandbox.unity` ที่ 1080p ด้วย Unity Profiler / Frame Debugger และปรับเทียบกับสเปก GTX 1050 (หรือวัดบนเครื่องเป้าหมายจริง) โดยตั้ง `_PlanetMaxOctaves = 8` (ค่า Medium/GTX 1050)
- **ถ้า** Hero Planet เกิน `2.0 ms` แม้ลด `_PlanetMaxOctaves = 8` และใช้ Focus-Center Weighting แล้ว → เปิดแผนสำรอง **Tier 2: Bake Cubemap** (1024² ต่อ seed สำหรับ base 0–6 octaves, shader คำนวณเฉพาะ octave 7–8 + haze ตอนใกล้)
- **ถ้าไม่เกินงบ** → ไม่ทำ Tier 2 เพื่อลดความซับซ้อนและ VRAM บนการ์ด 2 GB
- บันทึกตัวเลขที่วัดได้และผลตัดสินลง `tasks.md` ที่ขั้นตอน `PPS-2`

---

## 6. แผนงาน Implementation สำหรับ Agent Dev (`PPS-0` → `PPS-8`)

> **กฎการทำงานบังคับสำหรับ Agent Dev (อ้างอิง `CLAUDE.md` & `tasks.md`):**
> 1. **ก่อนเริ่มทำแต่ละ Task (`PPS-x`):** อัปเดต checkbox ใน `tasks.md` เป็น `[/]` พร้อม `StartedAt: YYYY-MM-DD HH:mm (UTC+7)` และชื่อ Agent/Model
> 2. **เมื่อแก้เสร็จ:** เปลี่ยนเป็น `[?]` พร้อม `CompletedAt` และรายชื่อไฟล์ที่แตะ
> 3. **ก่อนเปลี่ยนเป็น `[x]`:** ต้องรันตรวจครบ 3 อย่างและบันทึกผล:
>    - `unity command script recompile` (0 compile errors)
>    - `unity command test run` (EditMode tests ผ่านทั้งหมด)
>    - Play ใน `Scenes/Main.unity` (หรือ `Sandbox.unity` ในเฟส `PPS-0..2`) และ `unity command console get` = 0 errors
> 4. **ลงบันทึกใน `Agent Timestamp Audit Log`** ท้าย `tasks.md` ทุกเฟส

### ภาพรวมเฟสงาน

| เฟส | ชื่อเฟส | ผลลัพธ์ที่ตรวจได้ | ไฟล์หลัก |
|---|---|---|---|
| **PPS-0** | Visual Test Bench in Sandbox | เวทีทดสอบใน `Sandbox.unity`: ดาว 6 biomes + ring + star O/G/M + UI ปรับ seed/ระยะ/มุมไฟ | `Sandbox/*`, `SandboxSceneBuilder.cs` |
| **PPS-1** | Noise Library + `PlanetRocky.shader` + Proximity Fade | `PlanetNoise.hlsl`, `PlanetCommon.hlsl`, `PlanetRocky.shader` (5 rocky biomes + Dither Forward/DepthOnly) เทียบภาพกับ Blender | `Shaders/Planet/*` |
| **PPS-2** | Render Range / Focus LOD + GTX 1050 Benchmark | `PlanetRenderRange`, `PlanetLodState` + วัด GPU time 3 ระยะ + ตัดสินประตู Tier 2 ใน `tasks.md` | `Scripts/PlanetRenderRange*`, `tasks.md` |
| **PPS-3** | Data Contracts, `PlanetLookGenerator` & `PlanetRampCache` | `CelestialBody`/`SystemLayout` extensions + generator + ramp cache + EditMode tests (Golden Seeds + RenderRange) | `Scripts/*`, `Tests/EditMode/*` |
| **PPS-4** | `PlanetGas`, `PlanetRing` (Gas+Rocky) & `PlanetAtmosphere` | Gas bands, Ring + shadow, Star-Referenced Atmosphere + `PlanetModel` update ตรวจใน Sandbox | `Shaders/Planet/*`, `PlanetModel.cs` |
| **PPS-5** | Procedural Star (`StarSurface` + `StarCorona`) | ดาวฤกษ์ O/B/A/F/G/K/M + Corona ตรวจใน Sandbox (ทั้ง Bloom เปิด/ปิด) | `Shaders/Star/*`, `PlanetModel.cs` |
| **PPS-6** | Integration into `SolarSystemBuilder` & `MainSceneBuilder` | `Main.unity` ใช้ shader ใหม่ทั้งระบบ, 293 Rocky rings แสดงผล, ShaderCompile tests ผ่าน, Play 0 error | `SolarSystemBuilder.cs`, `SystemViewMode.cs`, `MainSceneBuilder.cs`, `Tests/*` |
| **PPS-7** | Multi-LOD Procedural Sphere & Close-Up QA | Icosphere LOD0/1/2 แทน mesh 602-vert + Ring disc + QA ซูมใกล้/ทะลุดาว/Warp | `ProceduralSphereMesh.cs`, `MainSceneBuilder.cs` |
| **PPS-8** | Legacy Asset Cleanup *(รอผู้ใช้ยืนยันก่อนลบ)* | ลบ PNG 4064² ใน `Textures/Planets/` และ `ScaledBody.shader` ที่ไม่ได้ใช้ | `Textures/Planets/*`, `ScaledBody.shader` |

### รายละเอียดงานทีละเฟสสำหรับ Agent Dev

#### `PPS-0`: Visual Test Bench ใน `Sandbox.unity`
- แก้ `Assets/AstralDeep/Sandbox/AstralDeep.Sandbox.asmdef` เพิ่ม `"AstralDeep.SystemView"` ใน `references`
- สร้าง `Assets/AstralDeep/Sandbox/Scripts/PlanetSandboxBench.cs` (ตามกฎ `#region`):
  - วางแถว sphere สำหรับทดสอบ Rocky, Desert, Ice, Lava, Gas, Moon (+ วงแหวน) และลูกดาวฤกษ์ตัวอย่าง (`O`, `G`, `M`)
  - วางจุดจำลอง `_StarPositionWS` ที่หมุนรอบแถวดาวได้ (กดปุ่ม/ปุ่มลัดหรือ OnGUI เล็กๆ ใน Sandbox) เพื่อตรวจ Terminator, Mie backlit, และเงาบนวงแหวน
  - ปุ่มเปลี่ยน `Seed` (Prev / Next / Random), ปุ่มสลับ Preset ระยะกล้อง (Hero Close / Mid / Far / Overlap), และตัวแสดงค่า `screenPx` / `DetailLevel` / `BodyFade`
- อัปเดต `Assets/AstralDeep/Editor/SandboxSceneBuilder.cs` ให้สร้าง bench นี้เมื่อกด `Astral Deep/Build Sandbox Scene`

#### `PPS-1`: `PlanetNoise.hlsl`, `PlanetCommon.hlsl`, `PlanetRocky.shader`
- เขียน `PlanetNoise.hlsl`:
  - `Hash33` (PCG integer hash — pure ALU, 0 texture taps)
  - `GradNoise3D(float3 p)`
  - `Fbm3D(float3 p, float lacunarity, float gain, float maxOctaves)`
  - `RidgedMultifractal3D(float3 p, float lacunarity, float gain, float offset, float maxOctaves)`
  - `DomainWarp3D(float3 p, float warpStrength, float lacunarity, float gain, float maxOctaves)`
- เขียน `PlanetCommon.hlsl`:
  - Global uniforms: `_StarPositionWS`, `_StarColor`, `_StarIntensity`, `_PlanetMaxOctaves`, `_PlanetRenderRangeScale`, `_FocusPositionWS`
  - Per-body helper: `ComputeProximityFade(float3 positionWS, float4 bodyParamsWS, float2 screenPos)` (คำนวณ `bodyFade` + `nearFade` + IGN screen-door dither `ClipDitherFade`)
  - Lighting helper: Lambert/wrapped diffuse จาก `_StarPositionWS` + `_StarColor * _StarIntensity` + `_Ambient`
  - Focus helper: `ComputeFocusWeight(float4 positionCS, float3 normalWS, float3 viewDirWS)`
- เขียน `PlanetRocky.shader` (`RenderPipeline = UniversalPipeline`, `Queue = Geometry`):
  - Pass `Forward` (`LightMode = UniversalForward`) + Pass `DepthOnly` (`LightMode = DepthOnly`, **ต้องมี `ClipDitherFade` เหมือน Forward 100%**)
  - รองรับ 5 โหมดด้วย uniform `_NoiseParams2.w` (`Rocky`, `Desert`, `Ice`, `Lava`, `Moon`): Lava มี night-side HDR magma emission, Ice มี star specular glint, ทุกชนิดมี Surface Aerial Haze ที่ขอบและ terminator
  - ตรวจใน Sandbox เทียบหน้าตา `Rocky` และ `Moon` กับภาพจาก Blender ก่อนไป `PPS-2`

#### `PPS-2`: Render Range / Focus LOD & GTX 1050 Benchmark Gate
- สร้าง `PlanetLodState.cs` และ `PlanetRenderRange.cs` (pure static math ไม่มี `MonoBehaviour`, ใช้ `UnityEngine.Mathf` / `Unity.Mathematics`)
- ต่อ `PlanetRocky.shader` เข้ากับ `_BodyLodParams` (`DetailLevel 0..3` uniform branching + `fwidth` continuous octave fade + Tier 0 Focus-Center Micro-Octave Weighting)
- วัด GPU Frame Time บน `Sandbox.unity` ที่ 1080p ใน 3 กรณี:
  1. Hero Close-Up (1 ดาวเต็มจอ, `_PlanetMaxOctaves = 8`)
  2. Mid Range (หลายดวงคละระยะ)
  3. Far / Dot Range (ทั้งระบบซูมไกล)
- **Decision Gate:** บันทึกตัวเลขลง `tasks.md` ในรายการ `PPS-2` ถ้าไม่เกินงบ `2.0 ms` (GTX 1050 target) ให้ปิดประตู Tier 2 Cubemap แล้วเดินหน้า `PPS-3`

#### `PPS-3`: Data Contracts, `PlanetLookGenerator` & `PlanetRampCache`
- อัปเดต `CelestialBody.cs` (`OrbitAU`, `StarClass`) และ `SystemLayout.cs` (ส่ง `star.Seed`, `star.Class`, `planet.OrbitAU`)
- สร้าง `PlanetBiome.cs`, `PlanetLook.cs`, `StarLook.cs`, `PlanetPaletteSet.cs` (ScriptableObject) และ `Palettes/PlanetPaletteSet.asset` (ดึง ramp จริงของ Blender เป็นชุดตั้งต้นสำหรับ Rocky/Moon/Gas/Ring + ออกแบบชุดสีสำหรับ Desert, Ice, Lava และ Star O..M)
- สร้าง `PlanetLookGenerator.cs` (`LookVersion = 1`, `System.Random` คงลำดับสุ่ม) และ `PlanetRampCache.cs` (`256×1` Linear RGBA32 cache)
- เขียน EditMode Tests:
  - `PlanetLookGeneratorTests.cs`: ทดสอบ Seed เดียวกันได้ค่าเท่ากันทุก field, Seed ต่างกันได้ค่าต่างกัน, Golden Seed 5 ค่าล็อกผลถาวร, Hot/Cold zone bias ทำงานถูกต้อง
  - `PlanetRenderRangeTests.cs`: ทดสอบ `screenPx`, Tier 0..3 thresholds, hysteresis, และค่า proximity fade

#### `PPS-4`: `PlanetGas`, `PlanetRing`, `PlanetAtmosphere` & `PlanetModel`
- เขียน `PlanetGas.shader`: แถบแกน `positionOS.y` + FBM warp + storm swirls + Surface Aerial Haze + 4-Tier LOD + Proximity Dither Fade (Forward + DepthOnly)
- เขียน `PlanetRing.shader`: Double-sided transparent + radial FBM + Analytic Planet Sphere Shadow + Render Range LOD + near-plane & body fade
- เขียน `PlanetAtmosphere.shader`: `Cull Front`, Transparent, Analytic Ray-Sphere Chord Optical Depth (0 loops), Star-Referenced Rayleigh/Terminator/Mie Backlit Crescent, distance & overlap fade
- อัปเดต `PlanetModel.cs`:
  - เพิ่ม `[SerializeField] private Renderer _atmosphere;` และ `[SerializeField] private Renderer _corona;` (คง backward-compat ของ `Initialize(Renderer, Renderer)` เดิมและเพิ่ม overload)
  - เพิ่ม `Paint(PlanetLook look, Color tint, PlanetRampCache cache)` (ตั้ง MPB ให้ `_surface`, `_atmosphere`, `_ring` ครบ)
  - เพิ่ม `ApplyLodState(PlanetLodState state, Vector3 bodyCenterWS, float bodyRadiusWS)` สำหรับอัปเดต `_BodyParamsWS`, `_BodyLodParams`, และเปิด/ปิด `_atmosphere.enabled` + `_ring.enabled` ตาม Render Range

#### `PPS-5`: `StarSurface.shader` & `StarCorona.shader`
- เขียน `StarSurface.shader`: Convection granulation, Sunspots + Faculae, Eddington Limb Darkening, HDR spectral output, 4-Tier LOD, Proximity Dither Fade (Forward + DepthOnly)
- เขียน `StarCorona.shader`: Outer shell (`Cull Front`, Additive, `ZWrite Off`), analytic glow + close-up plasma streamers, Render Range & Proximity Fade
- เพิ่ม `PlanetModel.PaintStar(StarLook look, PlanetRampCache cache)` และ `ApplyStarLodState(...)`
- ตรวจสอบดาวฤกษ์ทั้ง 7 class (`O..M`) ใน `Sandbox.unity` ทั้งกรณี Bloom ปิด (`SpaceVolumeProfile` ปัจจุบัน) และ Bloom เปิด

#### `PPS-6`: Integration into `SolarSystemBuilder`, `SystemViewMode` & `MainSceneBuilder`
- อัปเดต `SolarSystemBuilder.cs`:
  - ถอด `_rockyTextures`, `_gasTextures`, `_moonTextures`, `PickTexture`
  - เพิ่ม `[SerializeField] private PlanetPaletteSet _paletteSet;` และสร้าง `PlanetRampCache` ภายใน instance (dispose ใน `OnDestroy` / `Clear`)
  - ใน `Build(...)`: สร้าง `StarLook` ให้ดาวฤกษ์ (`PaintStar`) และ `PlanetLook` ให้ดาวเคราะห์/ดวงจันทร์ (`Paint`), เปิด `ShowRing(body.HasRing)` สำหรับทั้ง Gas และ Rocky
  - ใน `Sync(double3 cameraPosition, float fovDeg, int screenHeight, Vector3 focusWS)`: ตั้ง Global `_StarPositionWS`, `_StarColor`, `_StarIntensity`, `_FocusPositionWS` และวนอัปเดต `PlanetRenderRange.Evaluate(...)` → `PlanetModel.ApplyLodState(...)` ทุกดวงในระบบ (คง overload `Sync(double3)` เดิมไว้ให้ test เก่าผ่านหรืออัปเดต test คู่กันอย่างสะอาด)
- อัปเดต `SystemViewMode.cs`:
  - ส่ง `fovDeg`, `screenHeight`, และ `focusWS` ให้ `_builder.Sync(...)`
  - Tint `_sunLight.color` ให้ตรงกับสีดาวฤกษ์ในระบบ (`_builder.StarColor`) เพื่อให้แสงบนตัวเรือสอดคล้องกับแสงบนดาว
- อัปเดต `MainSceneBuilder.cs`:
  - สร้าง Material asset ใหม่ (`PlanetRocky.mat`, `PlanetGas.mat`, `PlanetRing.mat`, `PlanetAtmosphere.mat`, `StarSurface.mat`, `StarCorona.mat`)
  - `PrepareStarPrefab()`: ติด Corona child shell ให้ `CelestialBody.prefab`
  - `CreatePlanetPrefab(...)`: ติด Atmosphere shell (scale `1.06`) ให้ทั้ง Rocky และ Gas, และสร้าง/ผูก Ring child ให้ `RockyPlanet.prefab` ด้วย
  - ผูก `_paletteSet` (`PlanetPaletteSet.asset`) เข้า `SolarSystemBuilder`
- เพิ่ม `PlanetShaderCompileTests.cs` ตรวจ compile ทุก shader (`PlanetRocky`, `PlanetGas`, `PlanetRing`, `PlanetAtmosphere`, `StarSurface`, `StarCorona`)
- รัน `Astral Deep/Build Main Scene`, `unity command script recompile`, `unity command test run`, และ Play ทดสอบใน `Main.unity`

#### `PPS-7`: Multi-LOD Procedural Sphere & Close-Up QA
- สร้าง `ProceduralSphereMesh.cs` (Icosphere 3 ระดับ LOD0/LOD1/LOD2 เส้นผ่านศูนย์กลาง `1.0` + `CreateRingDisc` สำหรับวงแหวน)
- ผูก mesh swapping ตาม `DetailLevel` ใน `PlanetModel` / `MainSceneBuilder` (แทน `Sherep` 602-vert ที่ขอบเป็นเหลี่ยม)
- ทดสอบ Play ใน `Main.unity` แบบจัดเต็ม: Warp เข้าชิดผิวดาว 6 biomes, บินเข้าใกล้จน trigger Proximity Fade (ต้องไม่เห็น near-clip หรือด้านในทรงกลม), สังเกต Render Range ตอนซูมออกทั้งระบบ, ตรวจ Console 0 errors

#### `PPS-8`: Legacy Cleanup *(ห้ามทำก่อนผู้ใช้ยืนยัน)*
- **ต้องถามและรอการยืนยันจากผู้ใช้ก่อนเสมอ**
- เมื่อได้รับอนุญาต: ลบ PNG 4064² ใน `Assets/AstralDeep/SystemView/Textures/Planets/` และลบ `ScaledBody.shader` (ถ้าไม่มีใครใช้งานแล้ว)

---

## 7. Silhouette, Geometry & Multi-LOD Sphere

- mesh `Sherep` เดิมใน `RockyPlanet.fbx` / `GasPlanet.fbx` มีเพียง 602 vertices จึงเห็นขอบเป็นเหลี่ยมชัดเมื่อซูมใกล้และไม่มี LOD สำหรับระยะไกล
- **แนวทางใน `PPS-7`:** สร้าง `ProceduralSphereMesh.cs` (static utility) สร้าง **Icosphere 3 ระดับความละเอียด** ที่มีเส้นผ่านศูนย์กลาง `1.0` (`radius = 0.5` ตรงกับ contract เดิมของ `PlanetModel`) และ `normal = normalize(positionOS)` (ไม่ต้องใช้ UV เพราะ shader คำนวณจาก 3D object-space):
  - **LOD0 (Tier 0 Hero):** Subdivision Level 4 (~5,120 triangles) — ขอบทรงกลมเรียบเนียนแม้เต็มจอ 1080p
  - **LOD1 (Tier 1 Mid):** Subdivision Level 3 (~1,280 triangles)
  - **LOD2 (Tier 2–3 Far/Dot):** Subdivision Level 2 (~320 triangles)
- สำหรับ **วงแหวนของ Rocky (`CreateRingDisc`):** สร้าง annular disc บนระนาบ `XZ` (`innerRadius = 0.60`, `outerRadius = 1.45`, `segments = 96`) ให้สเกลสอดคล้องกับ `PlanetRing.shader` และเก็บเป็น sub-asset หรือสร้างใน runtime/editor โดยคงการ cleanup mesh ตามกฎของ `MainSceneBuilder` / `SolarSystemBuilder`

---

## 8. กฎกันหลุด (Guardrails & Invariants)

1. **`LookVersion = 1` คงที่ถาวร:** ห้ามแก้ลำดับการสุ่มใน `PlanetLookGenerator` หรือแทรก/ลบ palette กลางรายการใน `PlanetPaletteSet` (เพิ่มได้เฉพาะท้ายรายการเท่านั้น) ต้องมี Golden Seed test จับเสมอ
2. **MPB Ownership:** ค่าพารามิเตอร์ต่อดวงทั้งหมดต้องไหลผ่าน `PlanetLook`/`StarLook` → `PlanetModel.Paint` / `ApplyLodState` เท่านั้น ห้าม `SolarSystemBuilder` หรือสคริปต์อื่นไปแก้ property บน Material/MPB โดยตรง
3. **DepthOnly Dither Parity:** ทุก Opaque shader (`PlanetRocky`, `PlanetGas`, `StarSurface`) ที่ใช้ `clip(...)` ทำ Camera Proximity Fade **ต้อง** รัน `ClipDitherFade` แบบเดียวกันทั้งใน `Forward` และ `DepthOnly` pass เพื่อไม่ให้ URP Depth Priming พัง
4. **Uniform Per-Body Branching Only:** การสลับ Tier 0..3 ใน shader ต้องอิง uniform `_BodyLodParams.x` (ค่าคงที่ทั้ง 1 ดาว) ห้ามแตก branch ด้วยค่าที่เปลี่ยนตาม pixel ตรงโค้ด loop หลัก เพื่อให้ GTX 1050 ได้ประโยชน์จาก Render Range เต็มที่
5. **Bloom-Off Star Readability:** เพราะ `SpaceVolumeProfile.asset` ปัจจุบันปิด `Bloom` (`active: 0`), `StarSurface` และ `StarCorona` ต้องสวยชัดด้วย gradient/limb/corona ในตัวเอง ไม่พึ่ง post-process bloom อย่างเดียว
6. **ไม่แตะ Data & Source Assets:** ห้ามแก้ schema ของ `galaxies.json` และห้ามแก้ไขไฟล์ `.blend` ต้นฉบับใน `F:\Work_new\3D\Speacship\Map\planet\`
7. **ปรับ Quality ได้จากจุดเดียว:** ใช้ global `_PlanetMaxOctaves` และ `_PlanetRenderRangeScale` เท่านั้น ไม่ hardcode เพดาน quality แยกในแต่ละ shader

---

## 9. ความเสี่ยงและวิธีรับมือ

| ความเสี่ยง | ผลกระทบ | วิธีรับมือ |
|---|---|---|
| **GTX 1050 fillrate เต็มตอนดาวใหญ่เต็มจอ** | เฟรมตกต่ำกว่า 60 fps ตอนชิดดาว | Octave LOD (`fwidth`) + Focus-Center Weighting + Analytic Atmosphere (0 loop) + ประตูตัดสิน Tier 2 Cubemap ที่ `PPS-2` |
| **URP Depth Priming แตกตอน Proximity Dither Fade** | ดาวกระพริบหรือหายเป็นแผ่นตอนเข้าใกล้ | ใส่ `ClipDitherFade` เหมือนกันทั้งใน `Forward` และ `DepthOnly` และทดสอบเข้าประชิดผิวดาวจริงใน `PPS-1` และ `PPS-7` |
| **Warp divergence บน Pascal จาก shader branching** | ลด octave แล้ว GPU time ไม่ลดลง | ใช้ `_BodyLodParams.x` เป็น uniform ต่อ 1 ดาว ไม่ใช่ per-pixel branch |
| **Sorting ผิดพลาดระหว่าง Ring กับ Atmosphere** | วงแหวนทะลุหรือโดนบรรยากาศบังแปลกๆ | Atmosphere ใช้ `Cull Front` + `ZWrite Off` + renderQueue ปรับเทียบกับ Ring (`Transparent` vs `Transparent+1`) และทดสอบกับ Gas+Ring ใน `PPS-4` |
| **Precision ของ float ที่ octave สูง / ระยะไกล** | ลายเป็นบล็อกหรือสั่นตอนซูมสุด | ใช้ `positionOS` (ช่วง `[-0.5, 0.5]`), จำกัด `NoiseOffset ≤ 64`, จำกัด octave สูงสุด 10 |
| **ดาวฤกษ์ดูแบนเมื่อ Bloom ปิดอยู่** | `SpaceVolumeProfile` ปิด Bloom แล้วดาวไม่เรืองแสง | `StarCorona.shader` วาด analytic radial halo + streamers ที่นุ่มในตัวเอง |
| **ลบ texture เก่าก่อนผู้ใช้พอใจ** | ย้อนกลับไม่ได้ | เก็บไว้จนถึง `PPS-8` และต้องขออนุญาตผู้ใช้ก่อนลบเสมอ |
