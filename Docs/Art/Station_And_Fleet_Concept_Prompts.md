# Astral Deep RENEW — 3D-Ready Station (`S/M/L`) & Future Fleet Carrier Prompt Bible

> **วัตถุประสงค์:** รวม Prompt สำหรับสร้างภาพ Concept **สถานีอวกาศ (`S / M / L`)** ทั้งแบบ **ลอยบนวงโคจรดาวเคราะห์ (Planetary Orbital)** และ **ลอยกลางอวกาศเปิด (Deep-Space Free-Floating)** รวมถึง **ยานแม่แบบ Fleet (`Mobile Station` — Concept สำหรับอนาคต)** เพื่อใช้ปั้นโมเดล 3D / Image-to-3D ก่อนแล้วค่อยต่อยอดสเกลให้รับยานแต่ละขนาดได้อย่างสมจริง  
> **เอกสารคู่ขนานสำหรับยานปกติ (`S/M/L`):** [Ship_Concept_Prompts.md](Ship_Concept_Prompts.md)

---

## 0. สัดส่วนมาตรฐาน (Unified Scale Contract) & คู่มือปรับแต่ง Prompt

เพื่อให้สถานี `S / M / L` รองรับยาน `S / M / L` และยาน `Fleet Carrier` เทียบเท่าสถานีเคลื่อนที่ได้ตรงสเกล (`1 Unity unit = 1 metre` ตาม `DistanceUnits.cs`):

| ประเภทสิ่งก่อสร้าง / ยาน | Class | ค่า `Size` ใน `galaxies.json` | ขนาดความยาว / เส้นผ่านศูนย์กลางอ้างอิง | ช่องจอด / การรองรับยาน (`S / M / L`) |
|---|---|---|---|---|
| **ยานเล็ก (`Small`)** | Ship `S` | — | `13 – 22 m` (`S-01..03`, `C-10`, `O-10`, `R-10`, `N-01`) | ใช้ Docking Pad `S` (`30 × 30 m`) |
| **ยานกลาง (`Medium`)** | Ship `M` | — | `24 – 42 m` (`M-10/20`, `C-20`, `O-20`, `R-20`, `N-02/03`) | ใช้ Docking Pad `M` (`60 × 60 m`) |
| **ยานใหญ่ (`Large`)** | Ship `L` | — | `45 – 70 m` (`M-30`, `C-30`, `O-30`, `R-30`) | ใช้ Docking Bay / Clamp `L` (`100 × 120 m`) |
| **สถานีเล็ก (`Station S`)** | `Size 1` | `Size = 1` *(เช่น `Outpost Z-10`)* | **`~260 – 350 m`** *(ใหญ่กว่ายาน L `4–5×`)* | ลานจอด `S/M` ภายนอก + แขน Gantry หนีบเทียบข้างสำหรับยาน `L` `1` ลำ |
| **สถานีกลาง (`Station M`)** | `Size 2` | `Size = 2` | **`~650 – 850 m`** *(ใหญ่กว่ายาน L `10–12×`)* | ลานจอด `S/M` หลายชั้น + ปากอู่ Hangar Bay `L` ภายในตัวสถานี `2` ช่อง |
| **สถานีใหญ่ (`Station L`)** | `Size 3` | `Size = 3` *(เช่น `Lantern Dock A`, `FBQZ-441`)* | **`~1,400 – 2,000 m`** *(ใหญ่กว่ายาน L `20–30×`)* | ลานจอด `S/M` เป็นขั้นบันได + อู่จอดแห้ง Drydock `L` ขนาดยักษ์หลายช่อง |
| **Fleet Carrier (`Concept XL`)** | `Mobile Station` | Future Concept | **`~850 – 1,100 m`** *(ขนาดระดับ `Station M–L`)* | สถานีเคลื่อนที่ติดเครื่องวาร์ป มีดาดฟ้า/อู่ภายในรองรับยาน `S`, `M`, `L` ครบทุกไซส์ |

### 0.1 Universal Negative Prompt (ใส่ในช่อง Negative Prompt หรือ `--no`)

```text
text, typography, letters, numbers, watermark, signature, logo, decal, serial number, blueprint grid, wireframe, schematic lines, callout lines, HUD, UI overlay, frame border, glowing windows, illuminated windows, emissive lights, docking beacon glow, tiny spaceships flying around, space traffic, miniature fighters, engine glow, thruster flame, exhaust plume, fire, sparks, neon lights, bloom, lens flare, volumetric fog, smoke, dust, particles, stars, nebula, galaxy background, planet, moon, clouds, ground plane, cast shadow, cropped structure, cut off wings, motion blur
```

### 0.2 ตัวสลับความละเอียด Detail & มุมกล้อง (Optional Modifiers)

| วัตถุประสงค์ | ข้อความสำหรับก๊อปวางแทนที่ / ต่อท้าย Prompt |
|---|---|
| **ปรับ Detail น้อยลง (Clean / Modular Blockout)** | แทนที่วลี `balanced mid-detail hard-surface megastructure paneling` ด้วย: `clean low-detail stylized hard-surface architecture, large bold readable geometric volumes, minimal panel seams, zero micro-greebles` |
| **Detail มาตรฐาน (Default — Balanced 3D Reference)** | `balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints` |
| **ปรับ Detail เยอะขึ้น (High-Detail Industrial Megastructure)** | แทนที่วลีกลางด้วย: `high-detail intricate hard-surface megastructure engineering, layered heavy armor hulls, dense modular piping, external cranes, scaffolding trusses and crisp mechanical greebles` |
| **มุม Orthographic 3 ด้าน (Top / Side / Front Sheet)** | แทนที่ `clean 3/4 elevated perspective studio shot` ด้วย: `strict flat orthographic 3-view turnaround sheet showing top view, side elevation view, and front view aligned cleanly, zero perspective distortion` |

---

## 1. สถานีลอยบนวงโคจรดาวเคราะห์ (Planetary Orbital Stations)

> **ทรงสถาปัตยกรรม:** มีแกนบน–ล่างชัดเจน (**Nadir–Zenith Axis**) — ด้านล่างมีเสาดูดก๊าซ / จานส่งสัญญาณลงผิวโลก (`StationOnGround` / `Gas Giant`), ด้านบนและแนวขวางเป็นขั้นบันไดลานจอด `S/M` และอู่ลึกสำหรับยาน `L` (ไม่มีตัวดาวเคราะห์โผล่ในภาพ เพื่อให้ปั้น 3D สถานีเพียวๆ)

### `ST-ORB-S` · Orbital Outpost (`Size 1 / S`, ~280 m)

```text
3D concept render of a small planetary orbital outpost space station, vertical nadir-oriented industrial truss-cylinder architecture about 280 meters tall, central cylindrical habitat core with a downward-pointing orbital communications and drop-chute boom underneath, two flat cantilevered octagonal S-class landing pad platforms, one wider M-class landing deck, and one heavy external structural L-class ship docking clamp gantry extending from the side, folded flat passive radiator panels, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte charcoal-slate steel and gunmetal titanium with muted warm ochre-amber landing deck markings without text, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `ST-ORB-M` · Orbital Regional Hub (`Size 2 / M`, ~750 m)

```text
3D concept render of a medium planetary orbital regional hub space station, monumental balanced orbital architecture about 750 meters wide, twin stacked counter-balanced hexagonal structural habitat rings surrounding a central vertical traffic and elevator spire, wide cantilevered multi-pad horizontal landing terraces with clearly visible flat S-class and M-class landing pads, twin deep cavernous rectangular L-class internal hangar bay mouths built into the lower ring bulkhead, large vertical radiator fins, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte gunmetal gray and dark titanium armor plating with subtle muted steel-blue structural bands, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `ST-ORB-L` · Orbital Starport (`Size 3 / L`, ~1,600 m — `Lantern Dock A` / `Rimside Dock B` Archetype)

```text
3D concept render of a colossal large-class planetary orbital starport space station, Lantern Dock archetype, massive triple-tier circular orbital megastructure about 1600 meters across, giant downward-extending gas-harvesting intake pylon and spherical storage manifolds underneath, sweeping upper terraced docking rings featuring multiple distinct S-class and M-class courier landing decks, three enormous recessed rectangular L-class internal drydock hangar bays carved into the heavy central ring, towering zenith traffic control spire without lights, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte charcoal-slate hull and raw alloy steel with muted warm amber-bronze industrial stripes, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `ST-ORB-L-TECH` · High-Tech Orbital Citadel (`Size 3 / L · Tech 7–9`, ~1,750 m — `FBQZ-441` Archetype)

```text
3D concept render of a colossal high-tech orbital citadel space station, precision geometric dark-titanium megastructure about 1750 meters wide, concentric angled octagonal armor rings surrounding an ultra-clean central quantum research tower, deep sheltered L-class docking trenches and wide recessed armored hangar throats capable of housing multiple large cruisers, tiered precision S-class and M-class flight terraces, tall vertical zenith subspace relay needle array, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte obsidian-titanium composite and brushed satin gunmetal plating with subtle muted violet-slate trim, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

---

## 2. สถานีลอยกลางอวกาศเปิด (Deep-Space Free-Floating Stations)

> **ทรงสถาปัตยกรรม:** ออกแบบรอบแกน **360° Omnidirectional / Radial** (ไม่ต้องอิงแรงโน้มถ่วงดาว) มีแขนเทียบจอดยื่นรอบทิศ, ถังเชื้อเพลิง/ดรัมกลั่นแร่ขนาดใหญ่, และอุโมงค์ Dock ทะลุกลางลำสำหรับสถานีขนาด `L`

### `ST-SPC-S` · Deep-Space Waystation (`Size 1 / S`, ~300 m — `Outpost Z-10` Archetype)

```text
3D concept render of a small free-floating deep-space frontier waystation, Outpost Z-10 archetype, compact symmetrical cross-shaped industrial girder station about 300 meters wide, armored central octagonal command hub, clustered spherical cryo-fuel storage tanks mounted around the core, three radial cantilevered docking arms with flat S-class and M-class landing pads, one heavy reinforced L-class external cargo clamp gantry arm, one tall directional subspace relay antenna dish, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte weathered dark steel and raw gunmetal with muted rust-orange frontier trim, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `ST-SPC-M` · Deep-Space Trade & Refining Hub (`Size 2 / M`, ~800 m)

```text
3D concept render of a medium free-floating deep-space trade and refining hub station, spoked hexagonal wheel megastructure about 800 meters across, four long radial docking piers extending outward with lined S-class and M-class external landing pads along their flanks, two wide recessed central L-class ship hangar throats inside the armored hub bulkhead, colossal cylindrical purity-refining drums and pressurized pipeline manifolds built between the spokes, wide flat thermal radiator wings, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte dark charcoal iron and machined alloy steel with muted copper-amber accents, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `ST-SPC-L` · Deep-Space Astral Nexus (`Size 3 / L`, ~1,800 m)

```text
3D concept render of a colossal large-class free-floating deep-space nexus station, omnidirectional industrial megastructure about 1800 meters wide, built around a massive hollow octagonal central fly-through docking corridor large enough for multiple L-class freighters inside, four towering radial cargo, logistics, and drydock arms extending outward with terraced S-class and M-class landing platforms, huge pressurized sphere tank farms and giant multi-tier passive thermal radiator fin arrays, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte dark slate-titanium and gunmetal steel with muted bronze and slate-violet identification stripes, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `ST-SPC-MINE` · Deep-Space Mining & Salvage Foundry (`Size 2 / M`, ~700 m — `MiningSites` Archetype)

```text
3D concept render of a medium deep-space mining and salvage foundry station, rugged asymmetrical industrial smelter megastructure about 700 meters long, massive forward mechanical ore-crusher intake jaws and skeletal gantry crane frames, huge exposed vertical cylindrical blast-smelter towers and raw-alloy storage silos, tiered external S-class and M-class ore-barge unloading pads plus one heavy external L-class bulk hauler clamp berth, dense stacked heat-sink radiator fins, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte weathered raw iron and dark charcoal steel with muted industrial yellow-ochre hazard stripes without text, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

---

## 3. Future Concept: ยานแม่แบบ Fleet Carrier / Mobile Station (`ขนาดเท่า Station M–L`)

> **หมายเหตุตาม Roadmap:** ส่วนนี้เป็น **Concept Art เป้าหมายสำหรับเฟสขยายอนาคต** — ยานแม่ระดับ `Fleet` ที่ทำหน้าที่เป็น **สถานีเคลื่อนที่ (`Mobile Station`)** มีทั้งระบบขับเคลื่อนวาร์ปขนาดยักษ์และอู่จอด/ซ่อม/ค้าขายที่รองรับยาน `S`, `M`, และ `L` ได้จริง

### `FC-01` · Meridian Fleet Carrier (Mobile Trade & Arbitrage Station — ~950 m)

```text
3D concept render of a colossal mobile fleet carrier spaceship acting as a moving trade space station, Meridian Fleet Carrier, massive flat-top industrial carrier megastructure about 950 meters long, wide armored dorsal flight deck featuring clear recessed S-class and M-class landing pad bays, twin cavernous ventral L-class ship hangar bay doors beneath the forward bow, giant modular cargo container vaults clamped along both flanks, tall off-center starboard command bridge tower, colossal structural warp-coil ring and massive multi-nozzle capital propulsion block astern, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte dark charcoal titanium and gunmetal gray with muted amber-gold fleet stripes, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `FC-02` · Abyssal Expedition Ark (Deep-Rim Explorer Mobile Base — ~850 m)

```text
3D concept render of a colossal deep-space expedition ark fleet carrier acting as a mobile exploration station, Abyssal Expedition Ark, monumental split-hull long-range carrier about 850 meters long, wide curved layered ceramic forward thermal heat-shield prow, long open central spine docking bay housing mechanical cradles capable of docking S-class, M-class, and L-class explorer ships, giant articulated dorsal phase-lens dish array and subspace telemetry masts, huge external cryo-fuel drum racks, twin colossal side-mounted capital warp nacelles astern, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte obsidian-titanium composite and satin pale gray armor with muted slate-violet accents, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```

### `FC-03` · Sovereign Mobile Foundry (Overcap Flying Drydock-Station — ~1,100 m)

```text
3D concept render of a colossal mobile shipyard and refinery fleet carrier acting as a moving overcap space station, Sovereign Mobile Foundry, brutalist U-shaped open-frame flying drydock megastructure about 1100 meters long, twin massive forward gantry arms enclosing an enormous central exposed drydock bay with overhead crane rails large enough to service L-class ships and multiple S-class and M-class vessels, central rotating purity-refining reactor core housing, colossal multi-tiered armored radiator vane banks folding along the exterior flanks, heavy armored stern command bridge and eight giant rear capital engine bells, balanced mid-detail hard-surface megastructure paneling, distinct tiered docking platforms, clear structural trusses and joints, matte raw titanium and heavy carbon-steel armor with muted terracotta-copper accents, realistic matte PBR metal and composite materials, clean 3/4 elevated perspective studio shot, entire megastructure completely visible inside frame with generous padding, neutral even studio lighting, crisp hard-surface silhouettes, isolated on a solid flat pure black background (#000000), completely empty background, all lights and docking beacons powered off, no emissive windows, no glowing lights, no ships flying around it, no engine glow, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no planet, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark, ready for 3D modeling reference
```
