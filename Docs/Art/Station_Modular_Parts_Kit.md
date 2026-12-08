# Astral Deep RENEW — 3D Modular Station Parts Kitbash & Socket Spec

> **แนวคิดหลัก:** แทนที่จะ Gen สถานีทั้งหลังในภาพเดียวแล้วโมเดล 3D เก็บรายละเอียดไม่ครบ ให้ Gen แยกเป็น **ชิ้นส่วนโมดูลาร์ 16 ชิ้น (Clean Low-to-Mid Detail)** ที่มีรอยต่อแบบ **คอหน้าแปลนแปดเหลี่ยมแบน (`Octagonal Mating Flange`)** แล้วนำเข้า Unity เพื่อสเกลและประกอบเป็นสถานี `S / M / L` ทั้งแบบ Orbital, Deep-Space และ Fleet Carrier ได้ทันที  
> **บันทึกจุด Pivot & Connector ไว้ให้ครบแล้ว:** ทุกชิ้นมีค่า **`Pivot (0,0,0)`**, **`Bounding Box (W × H × D)`** และ **`Socket LocalPosition / Normal`** ที่คำนวณไว้ตายตัวเพื่อเสียบต่อกันใน Unity โดยไม่ต้องมานั่งกะหรือคำนวณตำแหน่งใหม่เอง

---

## 0. มาตรฐานแกนพิกัด, จุด Pivot, และขนาด Socket (`1 Unity unit = 1 metre`)

- **ระบบพิกัด (Unity Standard):** `+Y` = ขึ้น (Zenith), `-Y` = ลง (Nadir), `+Z` = หน้า, `+X` = ขวา (`Right = +X, Up = +Y, Forward = +Z`)
- **ฐาน Snap Grid:** ช่องหลัก `10 m` (ช่องย่อย `2 m`)

### 0.1 ชนิดของ Connector Socket มาตรฐาน

| Socket Type | หน้าตัดหน้าแปลน (Width × Height) | ใช้เชื่อมต่ออะไร | กฎการประกบ |
|---|---|---|---|
| **`SOCK_CORE_24`** | `24 × 24 m` (หน้าแปลนแปดเหลี่ยมใหญ่) | แกนกลางสถานี (`Core Hub`, `Spine`, `Ring`, `Hangar L`, `Nadir Pylon`, `Fleet Drive`) | ประกบคู่เมื่อ `SocketA.Normal == -SocketB.Normal` |
| **`SOCK_ARM_12`** | `12 × 12 m` (หน้าแปลนแปดเหลี่ยมกลาง) | แขน Truss, จุดแยก, แท่นจอด `S/M`, แขนจับ `L`, ถังเชื้อเพลิง, โรงกลั่น, คลังสินค้า | ประกบคู่เมื่อ `SocketA.Normal == -SocketB.Normal` |
| **`SOCK_CAP_12`** | `12 × 12 m` (หน้าแปลนปลายปิด) | แผงระบายความร้อน `Radiator`, เสาเรดาร์ `Spire`, ฝาปิดปลายท่อ | เสียบที่ปลาย `Tip` / `EndCap` / `Top` เท่านั้น |
| **`PAD_S` / `PAD_M` / `BAY_L`** | Anchor สำหรับเกมเพลย์ (`30×30`, `60×60`, `100×120 m`) | จุดจอด/เทียบท่าของยานผู้เล่นและ NPC ใน `SystemView` | วางเป็น Empty Child (`DockPoint_...`) ใน Prefab |

### 0.2 ขั้นตอน Normalize หลังแปลงเป็น 3D (ทำครั้งเดียวต่อ 1 Part)

1. นำไฟล์ `.glb / .fbx` ของ Part เข้า Blender หรือ Unity แล้วหมุนแกนให้ทิศ `+Z / +Y` ตรงตามตารางของชิ้นนั้น
2. **Scale ให้พอดีกับ `Bounding Box (m)`** ที่ระบุในหัวข้อของชิ้นนั้น (หน่วยเมตร `1:1`)
3. **ตั้ง Origin / Pivot `(0, 0, 0)`** ให้ตรงกับตำแหน่ง Pivot ที่ระบุ (เช่น `Bottom Flange` สำหรับแกนตั้ง หรือ `Rear Mount Flange` สำหรับแขนยื่นไปด้าน `+Z`)
4. สร้าง Empty Child ชื่อ `Socket_<SocketName>` ตามตารางพิกัด (หรือนำ JSON ใน **หมวด 7** ไปรันสคริปต์วาง Socket อัตโนมัติ)

### 0.3 Universal Negative Prompt (ใส่ในช่อง Negative Prompt ของทุก Part)

```text
text, typography, letters, numbers, watermark, signature, logo, decal, serial number, blueprint grid, wireframe, schematic lines, callout lines, HUD, UI overlay, frame border, glowing windows, illuminated windows, emissive lights, tiny spaceships, engine glow, thruster flame, exhaust plume, fire, sparks, neon lights, bloom, lens flare, volumetric fog, smoke, dust, particles, stars, nebula, galaxy background, planet, moon, clouds, ground plane, cast shadow, excessive micro-greebles, noisy cluttered surface, cropped model, cut off edges, motion blur
```

---

## 1. หมวด A: แกนกลางและวงแหวนโครงสร้าง (Structural Cores & Rings — 3 ชิ้น)

### `PART_CORE_HUB_S` · Octagonal Core Hub (แกนกลางแปดเหลี่ยมหลัก)

- **ขนาด (`W × H × D`):** `40 × 40 × 40 m`
- **จุด Pivot `(0, 0, 0)`:** ศูนย์กลางตัวถัง (`Center of Volume`)
- **ตาราง Connector Sockets (`6` จุด):**

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Top` | `SOCK_CORE_24` | `(0, +20, 0)` | `(0, +1, 0)` | `CORE_SPINE`, `UTIL_SPIRE_COMMS` |
| `Socket_Bottom` | `SOCK_CORE_24` | `(0, -20, 0)` | `(0, -1, 0)` | `CORE_SPINE`, `ORB_NADIR_PYLON` |
| `Socket_North` | `SOCK_ARM_12` | `(0, 0, +20)` | `(0, 0, +1)` | `ARM_TRUSS`, `DOCK_PAD_*`, `UTIL_*` |
| `Socket_South` | `SOCK_ARM_12` | `(0, 0, -20)` | `(0, 0, -1)` | `ARM_TRUSS`, `DOCK_PAD_*`, `UTIL_*` |
| `Socket_East` | `SOCK_ARM_12` | `(+20, 0, 0)` | `(+1, 0, 0)` | `ARM_TRUSS`, `DOCK_PAD_*`, `UTIL_*` |
| `Socket_West` | `SOCK_ARM_12` | `(-20, 0, 0)` | `(-1, 0, 0)` | `ARM_TRUSS`, `DOCK_PAD_*`, `UTIL_*` |

```text
3D modular kitbash game asset render of a symmetrical octagonal space station central core hub module, compact cube-like structural node 40x40x40 meters, clean flat large octagonal mating flange collars centered on all four horizontal sides and top and bottom faces, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte charcoal-slate armor plating and gunmetal titanium frame, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_CORE_SPINE` · Heavy Structural Spine Column (เสาแกนกลางแนวตั้ง)

- **ขนาด (`W × H × D`):** `24 × 60 × 24 m`
- **จุด Pivot `(0, 0, 0)`:** กึ่งกลางหน้าแปลนฐานล่าง (`Bottom Flange Center`, ตัวเสายืดขึ้นไปถึง `Y = +60 m`)
- **ตาราง Connector Sockets (`6` จุด):**

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Base` | `SOCK_CORE_24` | `(0, 0, 0)` | `(0, -1, 0)` | `CORE_HUB_S.Top`, `DOCK_HANGAR_L.Top` |
| `Socket_Top` | `SOCK_CORE_24` | `(0, +60, 0)` | `(0, +1, 0)` | `CORE_HUB_S.Bottom`, `UTIL_SPIRE_COMMS` |
| `Socket_Mid_N` | `SOCK_ARM_12` | `(0, +30, +12)` | `(0, 0, +1)` | `ARM_TRUSS` (ทำก้านยึด `RING_SEG`) |
| `Socket_Mid_S` | `SOCK_ARM_12` | `(0, +30, -12)` | `(0, 0, -1)` | `ARM_TRUSS` |
| `Socket_Mid_E` | `SOCK_ARM_12` | `(+12, +30, 0)` | `(+1, 0, 0)` | `ARM_TRUSS` |
| `Socket_Mid_W` | `SOCK_ARM_12` | `(-12, +30, 0)` | `(-1, 0, 0)` | `ARM_TRUSS` |

```text
3D modular kitbash game asset render of a vertical space station central structural spine column module, tall reinforced octagonal elevator shaft tower 24x60x24 meters, flat octagonal connector flanges at the exact top and bottom caps plus four clean square-octagonal side socket ports centered halfway up the shaft, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte gunmetal steel and dark slate structural ribs, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_CORE_RING_SEG` · Modular Ring Quarter-Arc (`90°` โค้งวงแหวน 1/4 วง)

- **ขนาด (`W × H × D`):** ส่วนโค้ง `90°` รัศมีกึ่งกลาง `R = 120 m`, หน้าตัดหนา `24 × 24 m` (ประกอบ 4 ชิ้นหมุน `Y = 0°, 90°, 180°, 270°` ได้วงแหวนเส้นผ่านศูนย์กลาง `240 m`)
- **จุด Pivot `(0, 0, 0)`:** **จุดศูนย์กลางวงแหวนในอนาคต** (หรือถ้า Export แยกชิ้นให้วางมุมด้านในไว้ที่ปลายก้าน แล้วตั้ง Pivot ที่ Ring Center เพื่อวาง 4 ชิ้นทับจุดศูนย์กลางเดียวกันได้เลย)
- **ตาราง Connector Sockets (`4` จุด — คำนวณจากรัศมี `120 m`, ขอบใน `108 m`, ขอบนอก `132 m`):**

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_ArcStart` | `SOCK_CORE_24` | `(+120, 0, 0)` | `(0, 0, -1)` | ประกบ `ArcEnd` ของชิ้นถัดไป (หมุน `-90°`) |
| `Socket_ArcEnd` | `SOCK_CORE_24` | `(0, 0, +120)` | `(-1, 0, 0)` | ประกบ `ArcStart` ของชิ้นก่อนหน้า (หมุน `+90°`) |
| `Socket_InnerSpoke` | `SOCK_ARM_12` | `(+76.37, 0, +76.37)` | `(-0.707, 0, -0.707)` | `ARM_TRUSS` เชื่อมเข้าหาแกนกลาง |
| `Socket_OuterMount` | `SOCK_ARM_12` | `(+93.34, 0, +93.34)` | `(+0.707, 0, +0.707)` | `DOCK_PAD_S`, `DOCK_PAD_M`, `UTIL_RADIATOR` |

```text
3D modular kitbash game asset render of a single 90-degree curved quarter-ring space station structural segment, horizontal curved octagonal beam arc with a 24x24 meter cross section, clean flat octagonal mating flange collars on both cut ends of the arc plus one flat inner spoke mount and one flat outer deck mount at the 45-degree midpoint, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark charcoal titanium and brushed gray steel plating, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

## 2. หมวด B: แขนเชื่อมและจุดแยก (Connectors & Truss Bridges — 2 ชิ้น)

### `PART_ARM_TRUSS` · Standard Girder Truss Arm (แขนโครงถักเชื่อมระยะ)

- **ขนาด (`W × H × D`):** `12 × 12 × 40 m`
- **จุด Pivot `(0, 0, 0)`:** กึ่งกลางหน้าแปลนโคน (`Root Flange` ยื่นไปตามแกน `+Z` ถึง `+40 m`)
- **ตาราง Connector Sockets (`4` จุด):**

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Root` | `SOCK_ARM_12` | `(0, 0, 0)` | `(0, 0, -1)` | `CORE_HUB_S`, `ARM_JUNCTION_T`, `CORE_SPINE` |
| `Socket_Tip` | `SOCK_ARM_12` | `(0, 0, +40)` | `(0, 0, +1)` | `DOCK_PAD_*`, `UTIL_*`, `ARM_JUNCTION_T` |
| `Socket_Side_L` | `SOCK_ARM_12` | `(-6, 0, +20)` | `(-1, 0, 0)` | `UTIL_RADIATOR`, `DOCK_PAD_S` |
| `Socket_Side_R` | `SOCK_ARM_12` | `(+6, 0, +20)` | `(+1, 0, 0)` | `UTIL_RADIATOR`, `DOCK_PAD_S` |

```text
3D modular kitbash game asset render of a straight modular space station girder truss connector arm, rigid industrial steel box-truss corridor 12x12x40 meters, clean flat octagonal mating flange collars on both ends and two flat side mount ports at the midpoint, exposed thick diagonal structural struts with solid central pressurized tube, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte gunmetal gray steel and dark iron frame, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_ARM_JUNCTION_T` · 6-Way Modular Junction Cube (กล่องแยก 6 ทิศทาง)

- **ขนาด (`W × H × D`):** `20 × 20 × 20 m`
- **จุด Pivot `(0, 0, 0)`:** ศูนย์กลางลูกบาศก์ (`Center`)
- **ตาราง Connector Sockets (`6` จุด):**

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_PosX` / `NegX` | `SOCK_ARM_12` | `(±10, 0, 0)` | `(±1, 0, 0)` | แตกกิ่งแขน `ARM_TRUSS`, `DOCK_*`, `UTIL_*` |
| `Socket_PosY` / `NegY` | `SOCK_ARM_12` | `(0, ±10, 0)` | `(0, ±1, 0)` | `UTIL_SPIRE_COMMS`, `UTIL_RADIATOR` |
| `Socket_PosZ` / `NegZ` | `SOCK_ARM_12` | `(0, 0, ±10)` | `(0, 0, ±1)` | แนวเส้นหลักของสะพานเทียบ |

```text
3D modular kitbash game asset render of a compact 6-way space station corridor junction hub cube, reinforced chamfered cube 20x20x20 meters with identical flat octagonal connector flange collars centered on all six faces, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark charcoal steel and gunmetal gray trim, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

## 3. หมวด C: โมดูลเทียบจอดยาน `S / M / L` (Ship Docking Modules — 4 ชิ้น)

### `PART_DOCK_PAD_S` · Small Ship Landing Pad (แท่นจอดยานไซส์ `S`)

- **ขนาด (`W × H × D`):** `40 × 12 × 40 m` (พื้นที่จอด `PAD_S = 30 × 30 m`)
- **จุด Pivot `(0, 0, 0)`:** กึ่งกลางหน้าแปลนด้านหลัง (`Rear Flange`, ตัวแท่นยื่นไปด้าน `+Z = +40 m`, ผิวบนดาดฟ้าอยู่ที่ `Y = +6 m`)
- **ตาราง Sockets & Gameplay Anchor:**

| Name | Type | LocalPos `(X, Y, Z)` | Normal | หน้าที่ |
|---|---|---|---|---|
| `Socket_Mount` | `SOCK_ARM_12` | `(0, 0, 0)` | `(0, 0, -1)` | เสียบกับ `ARM_TRUSS.Tip` หรือ `CORE_HUB_S` |
| `DockPoint_ShipTouchdown_S` | `PAD_S` *(Anchor)* | `(0, +6, +20)` | `(0, +1, 0)` | จุดจอดยานไซส์ `S` (`13–22 m`) |

```text
3D modular kitbash game asset render of an external small spaceship landing pad platform module, flat octagonal cantilevered landing deck 40x12x40 meters with a thick structural underside support frame and low perimeter bumper curbs, one clean flat octagonal rear mating flange collar at the back edge for attaching to a station arm, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark gunmetal deck with muted warm ochre-amber border trim without text, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_DOCK_PAD_M` · Medium Ship Cantilever Landing Deck (แท่นจอดยานไซส์ `M`)

- **ขนาด (`W × H × D`):** `72 × 16 × 72 m` (พื้นที่จอด `PAD_M = 60 × 60 m`)
- **จุด Pivot `(0, 0, 0)`:** กึ่งกลางหน้าแปลนด้านหลัง (`Rear Flange`, ยื่นไปด้าน `+Z = +72 m`, ผิวบนดาดฟ้าอยู่ที่ `Y = +8 m`)
- **ตาราง Sockets & Gameplay Anchor:**

| Name | Type | LocalPos `(X, Y, Z)` | Normal | หน้าที่ |
|---|---|---|---|---|
| `Socket_Mount` | `SOCK_ARM_12` | `(0, 0, 0)` | `(0, 0, -1)` | เสียบกับ `ARM_TRUSS.Tip` หรือ `CORE_RING_SEG` |
| `DockPoint_ShipTouchdown_M` | `PAD_M` *(Anchor)* | `(0, +8, +36)` | `(0, +1, 0)` | จุดจอดยานไซส์ `M` (`24–42 m`) |

```text
3D modular kitbash game asset render of a medium spaceship cantilevered docking deck platform module, wide heavy octagonal landing deck 72x16x72 meters with deep under-slung truss support ribs, two stubby blast-deflector shields along the rear edge, and a prominent flat octagonal mounting flange collar on the back face, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte charcoal-slate steel with muted steel-blue deck edge striping without text, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_DOCK_CLAMP_L` · Large Ship External Docking Gantry (แขนจับเทียบยานไซส์ `L`)

- **ขนาด (`W × H × D`):** `32 × 28 × 90 m`
- **จุด Pivot `(0, 0, 0)`:** กึ่งกลางหน้าแปลนโคน (`Root Flange`, ยื่นไปด้าน `+Z = +90 m`)
- **ตาราง Sockets & Gameplay Anchor:**

| Name | Type | LocalPos `(X, Y, Z)` | Normal | หน้าที่ |
|---|---|---|---|---|
| `Socket_Mount` | `SOCK_ARM_12` | `(0, 0, 0)` | `(0, 0, -1)` | เสียบเข้าปลายแขนของสถานีไซส์ `S/M` |
| `DockPoint_ShipBerth_L` | `BAY_L` *(Anchor)* | `(+46, 0, +45)` | `(+1, 0, 0)` | จุดเทียบข้างนอกตัวสถานีสำหรับยาน `L` (`45–70 m`) |

```text
3D modular kitbash game asset render of an external large spaceship mooring gantry pier module, long reinforced structural docking spine 32x28x90 meters featuring a flat octagonal mounting collar at the root end and two heavy mechanical docking umbilical arms protruding sideways from the flank to clamp large freighters, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte weathered gunmetal steel with muted amber-orange clamp tips without text, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_DOCK_HANGAR_L` · Large Ship Internal Hangar Bay Block (อู่จอดภายในสำหรับยาน `L`)

- **ขนาด (`W × H × D`):** `120 × 60 × 140 m` (ช่องปากอู่ `100 × 44 m`, ลึก `120 m`)
- **จุด Pivot `(0, 0, 0)`:** กึ่งกลางผนังด้านท้ายของอู่ (`Rear Bulkhead Center`, ตัวอู่ยื่นไปทาง `+Z` เปิดปากอู่ที่ `+Z = +140 m`)
- **ตาราง Sockets & Gameplay Anchors (`5` Sockets + `2` Anchors):**

| Name | Type | LocalPos `(X, Y, Z)` | Normal | หน้าที่ |
|---|---|---|---|---|
| `Socket_Rear` | `SOCK_CORE_24` | `(0, 0, 0)` | `(0, 0, -1)` | ต่อเข้ากับ `CORE_HUB` / ฝั่งท้ายของ Fleet Carrier |
| `Socket_Top` | `SOCK_CORE_24` | `(0, +30, +70)` | `(0, +1, 0)` | ต่อ `CORE_SPINE` หรืออู่ซ้อนชั้นบน |
| `Socket_Bottom` | `SOCK_CORE_24` | `(0, -30, +70)` | `(0, -1, 0)` | ต่อ `ORB_NADIR_PYLON` หรือโครงชั้นล่าง |
| `Socket_Left` / `Right` | `SOCK_ARM_12` | `(±60, 0, +70)` | `(±1, 0, 0)` | ต่อ `UTIL_CARGO_VAULT`, `ARM_TRUSS`, `DOCK_PAD_M` |
| `DockPoint_EntryGate` | `Approach` *(Anchor)* | `(0, 0, +145)` | `(0, 0, +1)` | จุดจัดลำเข้าปากอู่ใน `SystemView` |
| `DockPoint_Touchdown_L` | `BAY_L` *(Anchor)* | `(0, -22, +70)` | `(0, +1, 0)` | จุดจอดยาน `L` ภายในอู่ |

```text
3D modular kitbash game asset render of a massive internal large spaceship hangar bay structural block, heavy armored rectangular drydock module 120x60x140 meters with one wide open recessed hangar bay mouth on the front face, thick sloped armored framing around the dark empty hangar interior, flat octagonal connector flanges centered on the rear bulkhead, top roof, bottom belly, and both side walls, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark charcoal titanium and gunmetal armor, neutral even studio lighting, clean 3/4 elevated perspective studio shot showing the open hangar mouth clearly, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

## 4. หมวด D: โมดูลเศรษฐกิจ โรงกลั่น และระบบสนับสนุน (Economy & Utility — 5 ชิ้น)

### `PART_UTIL_FUEL_SILO` · Pressurized Cryo-Gas & Warp Fuel Cluster (คลังถังก๊าซและเชื้อเพลิงวาร์ป)

- **ขนาด (`W × H × D`):** `32 × 32 × 36 m`
- **จุด Pivot `(0, 0, 0)`:** หน้าแปลนด้านหลัง (`Rear Flange` ยื่นถึง `+Z = +36 m`)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Mount` | `SOCK_ARM_12` | `(0, 0, 0)` | `(0, 0, -1)` | `CORE_HUB_S`, `ARM_TRUSS`, `ARM_JUNCTION_T` |
| `Socket_EndCap` | `SOCK_CAP_12` | `(0, 0, +36)` | `(0, 0, +1)` | `UTIL_RADIATOR`, `UTIL_SPIRE_COMMS` |

```text
3D modular kitbash game asset render of a pressurized cryo-gas and warp fuel storage tank cluster module, symmetrical industrial truss rack 32x32x36 meters holding four chunky spherical fuel tanks inside protective tubular roll-cage framing, clean flat octagonal mounting flanges at the front and rear center axis, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte gunmetal frame with muted pale gray-white tanks and subtle ochre bands without text, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_UTIL_REFINERY` · Ore Smelter & Purity-Refining Drum (โมดูลหลอมแร่และกลั่น Purity $\pi$)

- **ขนาด (`W × H × D`):** `36 × 36 × 50 m`
- **จุด Pivot `(0, 0, 0)`:** หน้าแปลนด้านหลัง (`Rear Flange` ยื่นถึง `+Z = +50 m`)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Mount` | `SOCK_ARM_12` | `(0, 0, 0)` | `(0, 0, -1)` | `CORE_HUB_S`, `ARM_TRUSS`, `ARM_JUNCTION_T` |
| `Socket_EndCap` | `SOCK_CAP_12` | `(0, 0, +50)` | `(0, 0, +1)` | `UTIL_RADIATOR`, `UTIL_FUEL_SILO` |

```text
3D modular kitbash game asset render of an industrial orbital ore-smelter and purity-refinery drum module, stout cylindrical rotating drum furnace 36x36x50 meters encased in heavy bolted steel truss collars with thick solid external coolant pipes along the top and bottom, flat octagonal mating flanges on both front and rear ends, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte weathered dark iron and gunmetal with muted terracotta-copper piping, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_UTIL_CARGO_VAULT` · Modular Bulk Trade Container Vault (โมดูลคลังตู้สินค้า Arbitrage)

- **ขนาด (`W × H × D`):** `40 × 30 × 50 m`
- **จุด Pivot `(0, 0, 0)`:** หน้าแปลนท้าย (`Rear Flange` ยื่นถึง `+Z = +50 m`)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Rear` / `Front` | `SOCK_ARM_12` | `(0, 0, 0)` / `(0, 0, +50)` | `(0, 0, -1)` / `(0, 0, +1)` | ต่อเป็นขบวนคลังสินค้ายาวๆ หรือติดข้าง `HANGAR_L` |
| `Socket_Top` / `Bottom` | `SOCK_ARM_12` | `(0, +15, +25)` / `(0, -15, +25)` | `(0, +1, 0)` / `(0, -1, 0)` | ซ้อนตู้หรือวาง `DOCK_PAD_S` ด้านบน |

```text
3D modular kitbash game asset render of a modular bulk space station cargo container vault block, heavy industrial storage chassis 40x30x50 meters holding six chunky ribbed rectangular freight containers locked inside an outer structural frame, flat octagonal mounting flanges centered on the front, rear, top, and bottom faces for modular stacking, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark charcoal frame with muted industrial amber-bronze container doors without text, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_UTIL_RADIATOR` · Flat Passive Thermal Radiator Wing (ปีกระบายความร้อน)

- **ขนาด (`W × H × D`):** `4 × 24 × 60 m`
- **จุด Pivot `(0, 0, 0)`:** โคนคอหน้าแปลน (`Root Collar` ยื่นไปตาม `+Z = +60 m`)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Mount` | `SOCK_CAP_12` | `(0, 0, 0)` | `(0, 0, -1)` | เสียบตาม `Side_L/R`, `EndCap`, หรือ `OuterMount` |

```text
3D modular kitbash game asset render of a large flat passive thermal radiator fin wing module for a space station, thin rigid structural wing panel 4x24x60 meters featuring wide clean slatted heat-dissipation louver ribs held between two sturdy perimeter spine rails, single flat octagonal mounting collar at the root end, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark graphite composite with muted copper-slate fins, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_UTIL_SPIRE_COMMS` · Zenith Traffic Control & Relay Spire (เสาควบคุมจราจรและ Relay)

- **ขนาด (`W × H × D`):** `20 × 70 × 20 m`
- **จุด Pivot `(0, 0, 0)`:** ฐานหน้าแปลนล่าง (`Base Collar` ยืดขึ้นด้านบน `+Y = +70 m`)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_Base` | `SOCK_CAP_12` | `(0, 0, 0)` | `(0, -1, 0)` | เสียบยอด `CORE_HUB_S.Top` หรือ `CORE_SPINE.Top` |

```text
3D modular kitbash game asset render of a vertical space station communications and traffic control spire tower module, tapered octagonal control tower mast 20x70x20 meters with a wide flat octagonal base mounting collar, two mid-height compact armored observation ring collars without glowing windows, and a sturdy geometric subspace relay dish and antenna mast at the tip, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte gunmetal titanium and dark slate alloy, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

## 5. หมวด E: ชิ้นส่วนเฉพาะวงโคจรและ Fleet Carrier (Orbital & Mobile Station — 2 ชิ้น)

### `PART_ORB_NADIR_PYLON` · Orbital Nadir Gas-Intake Pylon (เสาดูดก๊าซ / ท่อส่งลงดาว)

- **ขนาด (`W × H × D`):** `28 × 80 × 28 m`
- **จุด Pivot `(0, 0, 0)`:** ฐานบนสุด (`Top Mount Collar` ยืดลงล่าง `-Y = -80 m` ชี้เข้าหาดาวเคราะห์)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_TopMount` | `SOCK_CORE_24` | `(0, 0, 0)` | `(0, +1, 0)` | เสียบใต้ `CORE_HUB_S.Bottom` หรือ `DOCK_HANGAR_L.Bottom` ของสถานี Orbital |

```text
3D modular kitbash game asset render of a downward-pointing orbital space station nadir gas-harvesting intake pylon module, inverted tapered heavy industrial shaft 28x80x28 meters with a wide flat octagonal top mounting flange collar, structural ring baffles along the column, and a flared octagonal intake nozzle cone at the bottom tip, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark charcoal steel and gunmetal with muted bronze intake trim, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

### `PART_FLEET_DRIVE_BLOCK` · Fleet Carrier Capital Warp-Drive Stern (ชุดท้ายเครื่องยนต์ Fleet Carrier)

- **ขนาด (`W × H × D`):** `80 × 50 × 60 m`
- **จุด Pivot `(0, 0, 0)`:** ผนังหน้า (`Front Mount Bulkhead` ยื่นไปด้านหลัง `-Z = -60 m`)

| Socket Name | Type | LocalPos `(X, Y, Z)` | Outward Normal | ใช้ต่อกับอะไร |
|---|---|---|---|---|
| `Socket_FrontMount` | `SOCK_CORE_24` | `(0, 0, 0)` | `(0, 0, +1)` | เสียบเข้าหลัง `DOCK_HANGAR_L.Rear` เพื่อแปลงชุดโมดูลเป็น Fleet Carrier! |

```text
3D modular kitbash game asset render of a colossal capital fleet carrier rear propulsion and warp-ring stern block module, heavy armored drive section 80x50x60 meters featuring a flat octagonal front bulkhead mounting collar, a solid thick structural warp-coil ring framing the hull, and six oversized cylindrical dead thruster bells facing backward, clean low-to-mid detail modular hard-surface 3D game asset, bold readable silhouette, clean flat beveled panels, minimal micro-greebles, matte dark charcoal titanium and gunmetal armor with muted slate-violet accents, neutral even studio lighting, clean 3/4 elevated perspective studio shot, full object completely visible inside frame with generous padding, isolated on a solid flat pure black background (#000000), completely empty background, all lights turned off, no emissive windows, no glowing lights, no ships, no flames, no exhaust, no lens flare, no bloom, no particles, no stars, no nebula, no smoke, no floor shadow, no text, no labels, no numbers, no logos, no decals, no callout lines, no blueprint grid, no UI, no watermark
```

---

## 6. สูตรประกอบ Prefab ใน Unity (`5` รูปแบบสถานีจาก 16 ชิ้นเดิม)

> **วิธีใช้:** ใช้สคริปต์หรือ Prefab วางชิ้น Root ที่ `(0,0,0)` แล้ว Snap ชิ้นลูกเข้ากับ `Socket` ที่ระบุ (ใช้ระบบ `SocketA.WorldPos == SocketB.WorldPos` และหมุนให้ `SocketB.Normal == -SocketA.Normal`)

### Recipe 1 · `Outpost Z-10` (Deep-Space Station `S / Size 1`, ~260 m)
- Root: `PART_CORE_HUB_S` ที่ `(0,0,0)`
- `Top` → `PART_UTIL_SPIRE_COMMS`
- `Bottom` → `PART_UTIL_FUEL_SILO` *(หมุนชี้ลง `-Y`)*
- `North` → `PART_ARM_TRUSS` → `Tip` → `PART_DOCK_PAD_S` (`PAD_S`)
- `East` → `PART_ARM_TRUSS` → `Tip` → `PART_DOCK_PAD_M` (`PAD_M`)
- `West` → `PART_ARM_TRUSS` → `Tip` → `PART_DOCK_CLAMP_L` (`BAY_L` เทียบข้าง)
- `South` → `PART_UTIL_RADIATOR` (คู่ซ้าย/ขวาผ่าน `ARM_JUNCTION_T`)

### Recipe 2 · `Orbital Regional Hub` (Orbital Station `M / Size 2`, ~520 m)
- Root: `PART_CORE_SPINE` (`#1`, `(0,0,0)`) + `PART_CORE_HUB_S` บนยอด `Top` (`Y=+80`)
- ใต้ Spine (`(0,0,0)`) → `PART_ORB_NADIR_PYLON` *(ชี้ลงหาดาว)*
- รอบจุด `Mid` ของ Spine (`Y=+30`) → `4× PART_ARM_TRUSS` ต่อเข้า `4× PART_CORE_RING_SEG` (`R=120m`, เส้นผ่านศูนย์กลาง `240m`)
- รอบนอก `OuterMount` ของ Ring ทั้ง 4 มุม → สลับติด `2× PART_DOCK_PAD_M`, `2× PART_DOCK_PAD_S` และแขวน `1× PART_DOCK_HANGAR_L` ใต้ `Hub`
- ยอดบนสุด → `PART_UTIL_SPIRE_COMMS`

### Recipe 3 · `Lantern Dock (A)` (Orbital Starport `L / Size 3`, ~900+ m)
- แกนกลาง 3 ชั้น: `ORB_NADIR_PYLON` → `CORE_SPINE (#1)` → `CORE_HUB_S` → `CORE_SPINE (#2)` → `UTIL_SPIRE_COMMS`
- วงแหวน 2 ชั้น (ชั้นล่าง `R=120m` + ชั้นบนขยาย Scale `1.5×` หรือต่อแขน `ARM_TRUSS` ออก `2` ท่อน)
- ต่อ `3× PART_DOCK_HANGAR_L` ออก 3 ทิศ (หันปากอู่ออกด้านนอก `0°, 120°, 240°`) + `2× PART_UTIL_FUEL_SILO` + `4× PART_DOCK_PAD_M` + `4× PART_DOCK_PAD_S`

### Recipe 4 · `Mining & Salvage Foundry` (Deep-Space `M / Size 2`, ~480 m)
- Root: `PART_CORE_HUB_S`
- `North` → `PART_DOCK_HANGAR_L` (`BAY_L` สำหรับเรือขนแร่ใหญ่)
- `East` & `West` → `PART_ARM_TRUSS` → `PART_UTIL_REFINERY` → `EndCap` → `PART_UTIL_RADIATOR`
- `South` → `PART_UTIL_CARGO_VAULT` × `2` ต่อเรียงกัน + `PART_DOCK_PAD_S` บนหลังคาคลังสินค้า

### Recipe 5 · `Meridian Fleet Carrier` (Future Mobile Station `XL`, ~350–950 m)
- แกนหลักเรียงตามแกน `+Z`:
  1. `PART_FLEET_DRIVE_BLOCK` (อยู่ด้านท้าย, `FrontMount` ชี้ `+Z`)
  2. `PART_DOCK_HANGAR_L` (`Rear` ประกบ `FrontMount`, หันปากอู่เปิดไปด้านหน้าหรือกลับหัวให้ปากอู่อยู่ด้านหน้า/ข้าง)
  3. ต่อ `2× PART_UTIL_CARGO_VAULT` ขนาบซ้าย/ขวาที่ `Left` / `Right` ของ `HANGAR_L`
  4. บนหลังคา `Socket_Top` → `PART_CORE_HUB_S` → วาง `PART_DOCK_PAD_M` + `PART_DOCK_PAD_S` บนดาดฟ้า + `PART_UTIL_SPIRE_COMMS` เป็นหอบังคับการ
  5. ข้างตัวถังติด `2× PART_UTIL_RADIATOR`

---

## 7. JSON Socket Manifest (สำหรับวาง `Socket_*` อัตโนมัติใน Unity Editor)

คัดลอก JSON นี้ไปให้สคริปต์ Editor อ่านเพื่อสร้าง Child GameObjects บน Prefab ทั้ง 16 ชิ้นได้ทันทีโดยไม่ต้องกรอกพิกัดมือ:

```json
{
  "version": "1.0",
  "unit": "metre",
  "parts": {
    "PART_CORE_HUB_S": {
      "size": [40, 40, 40],
      "pivot": "center",
      "sockets": [
        { "name": "Socket_Top", "type": "SOCK_CORE_24", "pos": [0, 20, 0], "normal": [0, 1, 0] },
        { "name": "Socket_Bottom", "type": "SOCK_CORE_24", "pos": [0, -20, 0], "normal": [0, -1, 0] },
        { "name": "Socket_North", "type": "SOCK_ARM_12", "pos": [0, 0, 20], "normal": [0, 0, 1] },
        { "name": "Socket_South", "type": "SOCK_ARM_12", "pos": [0, 0, -20], "normal": [0, 0, -1] },
        { "name": "Socket_East", "type": "SOCK_ARM_12", "pos": [20, 0, 0], "normal": [1, 0, 0] },
        { "name": "Socket_West", "type": "SOCK_ARM_12", "pos": [-20, 0, 0], "normal": [-1, 0, 0] }
      ]
    },
    "PART_CORE_SPINE": {
      "size": [24, 60, 24],
      "pivot": "bottom_flange",
      "sockets": [
        { "name": "Socket_Base", "type": "SOCK_CORE_24", "pos": [0, 0, 0], "normal": [0, -1, 0] },
        { "name": "Socket_Top", "type": "SOCK_CORE_24", "pos": [0, 60, 0], "normal": [0, 1, 0] },
        { "name": "Socket_Mid_N", "type": "SOCK_ARM_12", "pos": [0, 30, 12], "normal": [0, 0, 1] },
        { "name": "Socket_Mid_S", "type": "SOCK_ARM_12", "pos": [0, 30, -12], "normal": [0, 0, -1] },
        { "name": "Socket_Mid_E", "type": "SOCK_ARM_12", "pos": [12, 30, 0], "normal": [1, 0, 0] },
        { "name": "Socket_Mid_W", "type": "SOCK_ARM_12", "pos": [-12, 30, 0], "normal": [-1, 0, 0] }
      ]
    },
    "PART_CORE_RING_SEG": {
      "size": [132, 24, 132],
      "pivot": "ring_center",
      "sockets": [
        { "name": "Socket_ArcStart", "type": "SOCK_CORE_24", "pos": [120, 0, 0], "normal": [0, 0, -1] },
        { "name": "Socket_ArcEnd", "type": "SOCK_CORE_24", "pos": [0, 0, 120], "normal": [-1, 0, 0] },
        { "name": "Socket_InnerSpoke", "type": "SOCK_ARM_12", "pos": [76.37, 0, 76.37], "normal": [-0.707, 0, -0.707] },
        { "name": "Socket_OuterMount", "type": "SOCK_ARM_12", "pos": [93.34, 0, 93.34], "normal": [0.707, 0, 0.707] }
      ]
    },
    "PART_ARM_TRUSS": {
      "size": [12, 12, 40],
      "pivot": "root_flange",
      "sockets": [
        { "name": "Socket_Root", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "Socket_Tip", "type": "SOCK_ARM_12", "pos": [0, 0, 40], "normal": [0, 0, 1] },
        { "name": "Socket_Side_L", "type": "SOCK_ARM_12", "pos": [-6, 0, 20], "normal": [-1, 0, 0] },
        { "name": "Socket_Side_R", "type": "SOCK_ARM_12", "pos": [6, 0, 20], "normal": [1, 0, 0] }
      ]
    },
    "PART_ARM_JUNCTION_T": {
      "size": [20, 20, 20],
      "pivot": "center",
      "sockets": [
        { "name": "Socket_PosX", "type": "SOCK_ARM_12", "pos": [10, 0, 0], "normal": [1, 0, 0] },
        { "name": "Socket_NegX", "type": "SOCK_ARM_12", "pos": [-10, 0, 0], "normal": [-1, 0, 0] },
        { "name": "Socket_PosY", "type": "SOCK_ARM_12", "pos": [0, 10, 0], "normal": [0, 1, 0] },
        { "name": "Socket_NegY", "type": "SOCK_ARM_12", "pos": [0, -10, 0], "normal": [0, -1, 0] },
        { "name": "Socket_PosZ", "type": "SOCK_ARM_12", "pos": [0, 0, 10], "normal": [0, 0, 1] },
        { "name": "Socket_NegZ", "type": "SOCK_ARM_12", "pos": [0, 0, -10], "normal": [0, 0, -1] }
      ]
    },
    "PART_DOCK_PAD_S": {
      "size": [40, 12, 40],
      "pivot": "rear_flange",
      "sockets": [
        { "name": "Socket_Mount", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "DockPoint_ShipTouchdown_S", "type": "PAD_S", "pos": [0, 6, 20], "normal": [0, 1, 0] }
      ]
    },
    "PART_DOCK_PAD_M": {
      "size": [72, 16, 72],
      "pivot": "rear_flange",
      "sockets": [
        { "name": "Socket_Mount", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "DockPoint_ShipTouchdown_M", "type": "PAD_M", "pos": [0, 8, 36], "normal": [0, 1, 0] }
      ]
    },
    "PART_DOCK_CLAMP_L": {
      "size": [32, 28, 90],
      "pivot": "root_flange",
      "sockets": [
        { "name": "Socket_Mount", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "DockPoint_ShipBerth_L", "type": "BAY_L", "pos": [46, 0, 45], "normal": [1, 0, 0] }
      ]
    },
    "PART_DOCK_HANGAR_L": {
      "size": [120, 60, 140],
      "pivot": "rear_bulkhead",
      "sockets": [
        { "name": "Socket_Rear", "type": "SOCK_CORE_24", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "Socket_Top", "type": "SOCK_CORE_24", "pos": [0, 30, 70], "normal": [0, 1, 0] },
        { "name": "Socket_Bottom", "type": "SOCK_CORE_24", "pos": [0, -30, 70], "normal": [0, -1, 0] },
        { "name": "Socket_Left", "type": "SOCK_ARM_12", "pos": [-60, 0, 70], "normal": [-1, 0, 0] },
        { "name": "Socket_Right", "type": "SOCK_ARM_12", "pos": [60, 0, 70], "normal": [1, 0, 0] },
        { "name": "DockPoint_EntryGate", "type": "APPROACH", "pos": [0, 0, 145], "normal": [0, 0, 1] },
        { "name": "DockPoint_Touchdown_L", "type": "BAY_L", "pos": [0, -22, 70], "normal": [0, 1, 0] }
      ]
    },
    "PART_UTIL_FUEL_SILO": {
      "size": [32, 32, 36],
      "pivot": "rear_flange",
      "sockets": [
        { "name": "Socket_Mount", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "Socket_EndCap", "type": "SOCK_CAP_12", "pos": [0, 0, 36], "normal": [0, 0, 1] }
      ]
    },
    "PART_UTIL_REFINERY": {
      "size": [36, 36, 50],
      "pivot": "rear_flange",
      "sockets": [
        { "name": "Socket_Mount", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "Socket_EndCap", "type": "SOCK_CAP_12", "pos": [0, 0, 50], "normal": [0, 0, 1] }
      ]
    },
    "PART_UTIL_CARGO_VAULT": {
      "size": [40, 30, 50],
      "pivot": "rear_flange",
      "sockets": [
        { "name": "Socket_Rear", "type": "SOCK_ARM_12", "pos": [0, 0, 0], "normal": [0, 0, -1] },
        { "name": "Socket_Front", "type": "SOCK_ARM_12", "pos": [0, 0, 50], "normal": [0, 0, 1] },
        { "name": "Socket_Top", "type": "SOCK_ARM_12", "pos": [0, 15, 25], "normal": [0, 1, 0] },
        { "name": "Socket_Bottom", "type": "SOCK_ARM_12", "pos": [0, -15, 25], "normal": [0, -1, 0] }
      ]
    },
    "PART_UTIL_RADIATOR": {
      "size": [4, 24, 60],
      "pivot": "root_collar",
      "sockets": [
        { "name": "Socket_Mount", "type": "SOCK_CAP_12", "pos": [0, 0, 0], "normal": [0, 0, -1] }
      ]
    },
    "PART_UTIL_SPIRE_COMMS": {
      "size": [20, 70, 20],
      "pivot": "base_collar",
      "sockets": [
        { "name": "Socket_Base", "type": "SOCK_CAP_12", "pos": [0, 0, 0], "normal": [0, -1, 0] }
      ]
    },
    "PART_ORB_NADIR_PYLON": {
      "size": [28, 80, 28],
      "pivot": "top_mount",
      "sockets": [
        { "name": "Socket_TopMount", "type": "SOCK_CORE_24", "pos": [0, 0, 0], "normal": [0, 1, 0] }
      ]
    },
    "PART_FLEET_DRIVE_BLOCK": {
      "size": [80, 50, 60],
      "pivot": "front_bulkhead",
      "sockets": [
        { "name": "Socket_FrontMount", "type": "SOCK_CORE_24", "pos": [0, 0, 0], "normal": [0, 0, 1] }
      ]
    }
  }
}
```
