# Implement: สเกลจริงในระบบดาว + Scaled Space + Floating Origin + Warp

> สถานะ: ทำขั้น A0–D แล้ว (2026-12-06) ใช้ค่าแนะนำทุกข้อในหัวข้อ 12 และโมเดล/texture ดาวจาก pack ของผู้ใช้ (render ด้วย shader ล้วนเป็นงานภายหลัง)
> ตอบคำถามเปิดข้อ 5 (สเกลระบบดาว) และเกี่ยวกับข้อ 3, 4 ใน [Architecture.md](Architecture.md) หัวข้อ 9
> แนวคิดอ้างอิงจาก EVE Online: ขนาดจริง, ตำแหน่งแบบ double, grid รอบตัวผู้เล่น, warp เป็นโหมดแยก

---

## 1. เป้าหมาย: ผู้เล่นจะเห็นอะไร

1. เข้าระบบดาว ยานยาว ~50 m ลอยอยู่ห่างดาวเคราะห์ ~2,000 km ดาวเคราะห์กินจอครึ่งหนึ่ง ดาวฤกษ์เป็นจุดสว่างใหญ่ไกลๆ ยานดูเล็กมาก
2. บินด้วยความเร็วปกติ (m/s) ใช้ระบบสั่ง approach (A / คลิก / คลิก) เหมือนเดิม ดาวแทบไม่ขยับ เพราะไกลมาก ไม่มีอาการภาพสั่น
3. เลือกเป้าหมาย (ดาวฤกษ์ / ดาวเคราะห์ / ดวงจันทร์) แล้วกด warp: ยานหันหัว → เร่ง → ดาวเป้าหมายขยายเข้ามาเรื่อยๆ → ชะลอ → หยุดห่างเป้าหมายตามระยะที่เลือก ใช้เวลา 10 ถึง 45 วินาทีตามระยะทางและชนิดยาน
4. HUD แสดงระยะเป็น m / km / AU เช่น "Kepler-b  2.4 AU"
5. ลงดาวไม่ได้ ดาวมีระยะห้ามเข้าใกล้ (ผิวดาว + ระยะปลอดภัย)

สิ่งที่ **ไม่ทำ** ในรอบนี้: jump gate ข้ามระบบ, สถานี/จุดขุดแร่ที่มีโมเดล, effect อุโมงค์ warp แบบสวยงาม, UI Overview เต็มรูปแบบ, การชนดาว (ใช้ระยะห้ามเข้าใกล้แทน)

---

## 2. ปัญหาที่ต้องแก้

ตอนนี้ `1 unit = 1 m` และตำแหน่งเป็น `float` (แม่น ~7 หลัก)

| ระยะจาก (0,0,0) | ความละเอียดของ float | ผล |
|---|---|---|
| 10 km | ~1 mm | ดี |
| 1,000 km | ~6 cm | ยาน/กล้องสั่น |
| 1 AU | ~16 km | ใช้ไม่ได้ |

และตอนนี้ `SolarSystemBuilder` สร้างดาวขนาดไม่กี่เมตร (`1 + starGrowth`) วงโคจรห่างกันระดับ 10 m ยานกับดาวจึงขนาดเท่ากัน

ทางแก้มี 3 ชิ้น ใช้คู่กัน:

| ชิ้น | แก้อะไร |
|---|---|
| **System coordinates (double)** | เก็บตำแหน่งจริงทุกอย่างในระบบดาวเป็น `double` หน่วยเมตร แม่นระดับ mm ได้ถึง ~50 AU |
| **Floating origin (local grid)** | ฉาก Unity เก็บเฉพาะของรอบตัวยาน (float) และเลื่อนจุด (0,0,0) ตามยานไป ไม่ให้ห่างเกิน 5 km |
| **Scaled space** | วาดดาวฤกษ์/ดาวเคราะห์ด้วยกล้องอีกตัวในฉากย่อ 1:1,000,000 แล้วซ้อนกล้องยานทับ มุมมองเท่าของจริงทุกประการ |

---

## 3. ระบบพิกัด

```
System space (double, เมตร)   ตำแหน่งจริงในระบบดาว ดาวฤกษ์อยู่ที่ (0,0,0)
        |
        |  local = system - Origin
        v
Local space (float, เมตร)     ฉาก Unity ปกติ: ยาน, gizmo, กล้องยาน (ห่าง 0,0,0 ไม่เกิน ~5 km)

        |  scaled = system * 1e-6
        v
Scaled space (float, 1 unit = 1,000 km)   ดาวฤกษ์ ดาวเคราะห์ ดวงจันทร์ เส้นวงโคจร
```

- `Origin` (double3) คือตำแหน่งใน system space ของจุด (0,0,0) ของ local space มีที่เดียวคือ `SystemSpace`
- ตำแหน่งจริงของยาน = `Origin + ship.position`
- ใช้ `double3` จาก `Unity.Mathematics` (มากับ URP อยู่แล้ว ต้องเพิ่ม reference ใน asmdef) ไม่เขียน struct เอง

### 3.1 Floating origin (rebase)

ตอนต้น `SystemViewMode.Update` (ก่อน `PlayerPilot.Tick`) ถ้า `ship.position.magnitude > 5,000 m`:

1. `delta = ship.position`
2. `Origin += delta`
3. ทุก child ของ `LocalSpace` (root ของยาน) เลื่อน `-delta`
4. เรียก `ship.ShiftOrigin(-delta)` ให้ยานเลื่อน `_destination` ตาม (ตอนนี้เก็บเป็นพิกัดโลก)

กล้องไม่ต้องทำอะไร เพราะ `SystemViewMode.LateUpdate` เรียก `SetPivot(ship.position)` ทุกเฟรมอยู่แล้ว และขอบเขต pivot ของ SystemCamera ตั้งไว้ ±100 km (มากกว่า 5 km)

**ทำไมต้องเป็นตอนต้น Update ไม่ใช่ LateUpdate:** `PlayerPilot` วาด gizmo ด้วย `LineRenderer` แบบ world space ใน Update ถ้า rebase ทีหลัง เส้นจะค้างที่ตำแหน่งเก่า 1 เฟรม (กระพริบห่าง 5 km) ทำตอนต้นเฟรมแล้วทุกอย่างในเฟรมนั้นคำนวณจากพิกัดใหม่

### 3.2 ลำดับในหนึ่งเฟรม

```
SystemViewMode.Update      rebase (ถ้าจำเป็น) → WarpController.Tick → PlayerPilot.Tick
Ship.Update                บินตามปกติ (ปิดไว้ระหว่าง warp)
SystemViewMode.LateUpdate  camera.SetPivot + Tick → ScaledSpaceView.Sync (ต้องหลังกล้องขยับ)
MoveOrderHud.LateUpdate    (order 100) เหมือนเดิม
```

`ScaledSpaceView.Sync` ถูกเรียกจาก `SystemViewMode` ตรงๆ ไม่ใช้ `LateUpdate` ของตัวเอง เพื่อไม่ต้องพึ่ง execution order

---

## 4. Scaled space (วิธีทำให้ดาวดูใหญ่)

ใช้ URP Camera Stacking:

| กล้อง | Render type | Culling mask | Near / Far | วาดอะไร |
|---|---|---|---|---|
| `ScaledSpaceCamera` | Base (Skybox) | layer `ScaledSpace` | 0.001 / 1e8 | skybox, ดาวฤกษ์, ดาวเคราะห์, ดวงจันทร์, เส้นวงโคจร |
| `SystemCamera` (ตัวเดิม) | Overlay (เคลียร์ depth) | ทุกอย่างยกเว้น `ScaledSpace` | 0.1 / 1,000,000 | ยาน, gizmo, ของใน local grid |

ทุก `LateUpdate` (หลัง rebase และหลังกล้องยานขยับ):

```
ScaledSpaceCamera.rotation = SystemCamera.rotation
ScaledSpaceCamera.position = (Origin + SystemCamera.position) * 1e-6
ScaledSpaceCamera.fieldOfView = SystemCamera.fieldOfView
```

ขนาดดาวใน scaled space = รัศมีจริง × 1e-6 และตำแหน่ง = ตำแหน่งจริง × 1e-6 อัตราส่วนเท่ากันจึงเห็นมุมเท่าของจริง

**ทำไมไม่สั่น:** ใน scaled space ระบบกว้าง 50 AU = 7.5 ล้าน unit ความละเอียดของ float ตรงนั้น ~0.5 unit = 500 km แต่ดาวอยู่ไกลมาก จึงเห็นการสั่น 500 km ไม่ถึง 1 pixel ส่วนตอนอยู่ใกล้ดาว (ระยะหลักพัน km) ความละเอียดยังพอ

**ความเสี่ยง:** near/far ต่างกัน 1e11 เท่า อาศัย reversed-Z ของ D3D11/12/Vulkan (URP เปิดให้อยู่แล้ว) ถ้าทดสอบแล้วยังเห็น z-fighting ระหว่างดาวที่ซ้อนกันในจอ ให้ใช้ทางสำรอง: วาดดาวที่ไกลกว่า X ไว้ที่ระยะ X แล้วย่อขนาดตามสัดส่วน (distance compression) ประมาณ 10 บรรทัดใน `ScaledSpaceView`

**ต้องตรวจในขั้น B:**
- Bloom/Tonemapping จาก `Global Volume` ยังทำงานเมื่อเป็น camera stack (ตั้ง Post Processing ที่กล้องไหน) ดูเอกสาร URP 17 ตอนทำ ไม่เดาไว้ก่อน
- `SystemCamera` ตอนนี้มี tag `MainCamera` และ `farClipPlane = 10,000` ให้คงไว้ (ของใน local grid ไกลเกิน 10 km ไม่ต้องวาด)

**ข้อจำกัดที่ยอมรับ:** กล้อง Overlay วาดทับฉาก scaled เสมอ ถ้ามียานอื่นอยู่ "หลังดาวเคราะห์" ก็จะเห็นทะลุดาว แต่ระยะห้ามเข้าใกล้ ≥ 1,000 km และกล้อง local เห็นไกลแค่ 10 km จึงไม่เกิดในทางปฏิบัติ

### 4.1 แสงจากดาวฤกษ์

- **ในฉาก scaled:** แต่ละดาวเคราะห์ต้องสว่างด้านที่หันเข้าหาดาวฤกษ์ ใช้ directional light ตัวเดียวไม่ถูก เพราะดาวแต่ละดวงอยู่คนละทิศ ทำ Shader Graph `ScaledBody` (Lit-like) ที่รับตำแหน่งดาวฤกษ์เป็น global property แล้วคำนวณ N·L เอง ดาวฤกษ์เองใช้ Unlit + Bloom ผ่าน Volume เดิม
- **ในฉาก local:** `Directional Light` ตัวเดิมหันทิศจากดาวฤกษ์มาหายานทุกเฟรม ยานจึงได้แสงถูกด้าน

### 4.2 เส้นวงโคจร

`OrbitLine` ย้ายไปอยู่ใน scaled space (รัศมี × 1e-6) ความกว้างเส้นต้องคงที่บนจอ ให้ตั้ง `widthMultiplier` ตามระยะจากกล้อง หรือใช้ material ที่คิดความกว้างเป็น pixel อย่างใดอย่างหนึ่ง (ตัดสินตอนทำ)

---

## 5. Layout ของระบบดาว (สเกลใหม่)

แยกการคำนวณออกจากการสร้าง GameObject: `SystemLayout.Generate(GalaxyData)` คืนรายการ `CelestialBody` (ข้อมูลล้วน, double) ใช้ seed เดิมด้วย `System.Random` ทำให้ test ได้โดยไม่ต้องเปิดฉาก

```
CelestialBody { Name, Kind (Star/Planet/Moon), double3 Position, double Radius, int ParentIndex }
```

| ค่า | สูตรที่เสนอ (ปรับได้) | ช่วงที่ได้ |
|---|---|---|
| รัศมีดาวฤกษ์ | `starGrowth` (5..15) → 0.5..3 × 696,000 km | 350,000 – 2,100,000 km |
| รัศมีดาวเคราะห์หิน (`PlanetType` = None) | lerp(2,000, 15,000 km, Size/100) | Size ใน JSON อยู่ช่วง 0–100 ค่ากลาง 24 |
| รัศมีดาวเคราะห์แก๊ส (`Gas`) | lerp(25,000, 80,000 km, Size/100) | |
| วงโคจรดาวเคราะห์ลำดับ i | `0.4 AU × 1.7^i × (0.9..1.1 สุ่ม)` | ดวงที่ 1 ~0.4 AU, ดวงที่ 8 ~16 AU |
| มุมบนวงโคจร | สุ่ม 0..360° ความสูง (y) = 0 | |
| ดวงจันทร์ | วงโคจร = รัศมีดาวแม่ × (8..40), รัศมี 300–3,000 km | |

**ต้องตัดสินใจ: ดาวโคจรหรือนิ่ง?** แนะนำให้ **นิ่ง** แบบ EVE (หมุนรอบตัวเองได้ด้วย `CelestialSpin` เดิม) เพราะดาวเป็นเป้าหมายของ warp ถ้าดาวเคลื่อนที่ จุดจอดก็ต้องเคลื่อนตาม และ bookmark/สถานีในอนาคตจะยากขึ้นมาก ถ้าเลือกนิ่ง จะลบ `OrbitMotion` ทิ้ง

---

## 6. Warp

### 6.1 กติกา

| กติกา | ค่า |
|---|---|
| เป้าหมาย | ดาวฤกษ์, ดาวเคราะห์, ดวงจันทร์ (ภายหลัง: สถานี, bookmark) |
| ระยะขั้นต่ำที่จะ warp ได้ | 150 km จากจุดจอด |
| จุดจอด | บนเส้นจากยานไปเป้าหมาย ห่างผิวดาว = รัศมี + ระยะปลอดภัย + ระยะที่เลือก (0 / 10 / 50 / 100 km) ระยะปลอดภัยของดาวเคราะห์ = 1,000 km, ดาวฤกษ์ = รัศมี × 0.5 |
| Align | ยานบินต่อและค่อย ๆ โค้งหันไปทางเป้าหมายด้วย `TurnRate` + `TurnAcceleration` เมื่อเหลือไม่เกิน 1° ก็เข้า warp · สั่งหยุดกลาง warp จะไต่ความเร็วลงด้วย `WarpDeceleration` · จบ warp แล้วบินต่อตามคันเร่ง |
| ระหว่าง warp | สั่งบิน/เปลี่ยน throttle ไม่ได้ ออกจาก warp กลางทางได้ด้วย `G` หรือเมนู (`WarpController.Cancel`) |
| เส้นทางผ่านดาว | warp เป็นเส้นตรง ถ้ามีดาวขวางก็บินทะลุ (EVE ก็ทำแบบนี้) ไม่ต้องหาเส้นทางอ้อม |
| ออกจาก warp | ความเร็วปกติ = 0, ยานหันไปทางเป้าหมาย |

### 6.2 รูปความเร็ว (คำนวณแบบปิดได้ ไม่สะสม error)

3 ช่วง ทั้งหมดอยู่ใน `WarpProfile` (struct ล้วน, double):

```
เร่ง     v(t) = v0 · e^(a·t)          จาก v0 = 100 m/s จนถึง V
ล่องตัว  v = V                          V = ความเร็ว warp (AU/s ของยาน)
ชะลอ    v(t) = V · e^(-b·t)           จนเหลือ vl = 100 m/s แล้วหยุดที่จุดจอดพอดี

ระยะช่วงเร่ง Da = (V - v0)/a     ระยะช่วงชะลอ Db = (V - vl)/b
ถ้า Da + Db > D (ทางสั้น ไม่ถึงความเร็วสูงสุด): V = (D + v0/a + vl/b) / (1/a + 1/b)
```

`WarpProfile.DistanceAt(t)` คืนระยะที่ไปแล้วที่เวลา t แบบปิด ทุกเฟรมตั้ง `Origin = start + dir · DistanceAt(t) - ship.position` แล้วยานถึงจุดจอดพอดี ไม่ว่า frame rate จะเท่าไร

### 6.3 ค่าตัวอย่าง (คำนวณจากสูตรข้างบน)

| ยาน | V (AU/s) | a | b | 150 km | 0.1 AU | 1 AU | 5 AU | 20 AU | 40 AU |
|---|---|---|---|---|---|---|---|---|---|
| เล็ก | 5 | 5 | 2.5 | 4.7 s | 11.6 s | 13.0 s | 14.0 s | 17.0 s | 21.0 s |
| กลาง (StandardShip) | 3 | 4 | 2 | 5.7 s | 14.3 s | 16.1 s | 17.6 s | 22.6 s | 29.3 s |
| ใหญ่ | 1.5 | 3 | 1.5 | 7.3 s | 18.8 s | 21.1 s | 23.9 s | 33.9 s | 47.2 s |

ไม่รวมเวลา align เวลาส่วนใหญ่อยู่ในช่วงเร่ง/ชะลอ ระยะไกลขึ้น 400 เท่าแต่เวลาเพิ่มแค่ราว 2 เท่า ความรู้สึกเหมือน EVE

ค่าใหม่ใน `ShipStats`: `WarpSpeed` (AU/s), `WarpAcceleration` (a), `WarpDeceleration` (b)

### 6.4 ภาพระหว่าง warp

- MVP: ไม่มี effect พิเศษ เพราะ scaled space ทำให้เห็นดาวเป้าหมายขยายเข้ามาจริงอยู่แล้ว เพิ่มแค่ FOV กว้างขึ้นเล็กน้อยตามความเร็ว
- ภายหลัง: อุโมงค์/เส้นดาว particle รอบกล้อง

---

## 7. การควบคุม (ปุ่มใหม่ใน action map `SystemView`)

| ปุ่ม | ทำอะไร |
|---|---|
| `[` / `]` | เลือกเป้าหมาย warp ก่อนหน้า/ถัดไป (เรียงตามระยะ) HUD แสดงชื่อ + ระยะ |
| `G` | warp ไปเป้าหมายที่เลือก |
| `1`-`4` | ระยะจอด 0 / 10 / 50 / 100 km |

ปุ่มชุดนี้เป็นชั่วคราว ภายหลังเปลี่ยนเป็นแผง Overview (คลิกขวาที่รายการ → Warp to) ตามระบบ UI ของเกม ปุ่มเดิม (A, W/S, Tab, Esc) ไม่เปลี่ยน

---

## 8. ไฟล์ที่ต้องแตะ

| Module | ไฟล์ | การเปลี่ยนแปลง |
|---|---|---|
| Core | `DistanceUnits.cs` | เพิ่ม `MetresPerAU`, `Format(double)` แสดง m / km / AU (≥ 0.1 AU ใช้ AU) |
| Core | `OrbitCamera.cs` | ไม่ต้องแก้ (ปรับ `_maxDistance` ใน `MainSceneBuilder` ถ้าอยากซูมออกไกลกว่า 700 m) |
| Core asmdef | | อ้าง `Unity.Mathematics` |
| Ships | `ShipStats.cs` | `WarpSpeed`, `WarpAcceleration`, `WarpDeceleration` |
| Ships | `Ship.cs` | `ShiftOrigin(Vector3)` (เลื่อน `_destination`), `IsWarping` ปิด `Tick` ระหว่าง warp |
| Ships | `WarpProfile.cs` ใหม่ | คณิตศาสตร์ warp ล้วน (หัวข้อ 6.2) ใช้แค่ `System.Math` Ships จึงยังไม่ต้องอ้างอะไรเพิ่ม |
| SystemView | `SystemLayout.cs` ใหม่ + `CelestialBody.cs` ใหม่ | สร้าง layout ล้วนจาก seed (หัวข้อ 5) |
| SystemView | `SolarSystemBuilder.cs` | ใช้ `SystemLayout` แล้วสร้างดาวใน scaled space (layer `ScaledSpace`) แทนการคำนวณเอง |
| SystemView | `SystemSpace.cs` ใหม่ | เก็บ `Origin` (double3) ทำ rebase (หัวข้อ 3.1) แปลง system ↔ local ↔ scaled |
| SystemView | `ScaledSpaceView.cs` ใหม่ | sync `ScaledSpaceCamera` กับกล้องยาน, ตั้ง global property ตำแหน่งดาวฤกษ์, หมุน sun light |
| SystemView | `WarpController.cs` ใหม่ | state Idle → Align → Warping → Idle, ใช้ `WarpProfile` ขยับ `Origin` |
| SystemView | `WarpTargetSelector.cs` ใหม่ + HUD | เลือกเป้าหมาย, ระยะจอด, แสดงบน `MoveOrderHud` (หรือ HUD ใหม่ข้างๆ) |
| SystemView | `SystemViewMode.cs`, `SystemViewInput.cs` | ต่อปุ่มใหม่, ยานเกิดห่างดาวเคราะห์ดวงแรก 2,000 km (ตอบคำถามเปิดข้อ 4 ชั่วคราว) |
| SystemView | `OrbitMotion.cs` | ลบ (ถ้าเลือกดาวนิ่ง) |
| SystemView | `OrbitLine.cs` | วาดใน scaled space, กว้างคงที่บนจอ |
| SystemView | `Materials/ScaledBody.shadergraph` ใหม่ | แสงจากตำแหน่งดาวฤกษ์ |
| Editor | `MainSceneBuilder.cs` | สร้าง `ScaledSpaceCamera` (Base) + ตั้ง `SystemCamera` เป็น Overlay, สร้าง `LocalSpace` root, layer `ScaledSpace` |
| Project | `TagManager.asset` | เพิ่ม layer `ScaledSpace` (layer ไม่ใช่ tag จึงไม่ผิดกฎ) |
| Docs | `Architecture.md` | อัปเดตตาราง class, ปุ่ม, ตอบคำถามเปิดข้อ 5 |

GalaxyMap และ Data ไม่ต้องแตะ GalaxyMap กับ SystemView ยังไม่อ้างถึงกัน

---

## 9. Test (EditMode)

| Test | ตรวจอะไร |
|---|---|
| `SystemLayoutTests` | seed เดียวกันได้ layout เหมือนเดิม; วงโคจรไม่ทับกัน; ดาวไม่ซ้อนกัน; ดวงจันทร์อยู่นอกรัศมีดาวแม่; หน่วยเป็นเมตร |
| `WarpProfileTests` | `DistanceAt(TotalTime) == D` (คลาดไม่เกิน 1 m); ทางสั้นได้ V น้อยกว่าค่าสูงสุด; ระยะเพิ่มขึ้นเสมอ (monotonic); เวลาตรงกับตารางหัวข้อ 6.3 |
| `SystemSpaceTests` | rebase แล้วตำแหน่งจริงของยานไม่เปลี่ยน; destination ของยานเลื่อนตาม |
| `DistanceUnitsTests` | 52 → "52 m", 1,200 → "1.2 km", 3.4 AU → "3.4 AU" |
| `ShipTests`, `PlayerPilotTests` เดิม | ต้องผ่านเหมือนเดิม |
| `SolarSystemBuilderTests` เดิม | ต้องแก้: ดาวย้ายไปอยู่ใน scaled space และ layout มาจาก `SystemLayout` (การเช็ก "สร้างซ้ำได้ผลเหมือนเดิม" ย้ายไป `SystemLayoutTests`) |

---

## 10. ลำดับการทำ (แต่ละขั้นเล่นได้และตรวจได้)

| ขั้น | งาน | ตรวจว่าเสร็จ |
|---|---|---|
| A0 | (ถ้าเลือกให้ tool คำนวณ layout) แก้ `generator.ts` ตามหัวข้อ 11, export `galaxies.json` ใหม่, เพิ่ม property ในคลาส Data | `npm test` และ `GalaxyDatabaseTests` ผ่าน, ไม่มีชื่อซ้ำในระบบ |
| A | `DistanceUnits` AU + `SystemLayout` + test | test ผ่าน, ยังไม่เปลี่ยนภาพในเกม |
| B | Scaled space + floating origin + ยานเกิดใกล้ดาวเคราะห์ | Play mode: ยานเล็กหน้าดาวยักษ์, บินออกไป 20 km แล้วไม่สั่น, screenshot เทียบ |
| C | `WarpProfile` + `WarpController` + ปุ่ม `[ ] G 1-4` + HUD | warp ไปทุกดาวได้, จอดที่ระยะที่เลือก, เวลาตรงตาราง, Console ไม่มี error |
| D | แสง/shader ดาว, เส้นวงโคจร, FOV ตอน warp, อัปเดต `Architecture.md` | ดูสวยพอสำหรับเล่นทดสอบ |

ขั้น B เป็นจุดเสี่ยงที่สุด (camera stacking + depth) ทำให้เสร็จและตรวจภาพก่อน แล้วค่อยทำ C

---

## 11. ตัวสร้าง galaxies.json (`D:\Game Project\Tools\dax-galaxy-generator`)

ไม่ต้องแก้ก็ทำขั้น A–C ได้ (Unity คำนวณ layout จาก seed เอง) แต่ถ้าแก้ตามนี้งานฝั่ง Unity จะง่ายขึ้นและปรับค่าได้จาก UI ของ tool

### 11.1 ต้องแก้ (เป็นบั๊กที่กระทบ warp)

| ปัญหา | ตัวอย่าง | แก้ |
|---|---|---|
| ชื่อซ้ำในระบบเดียวกัน 3,768 จาก 16,269 ชื่อ เพราะชื่อดวงจันทร์/สถานีไม่ใส่เลขดาวเคราะห์ | ดาวเคราะห์ 0 และ 1 ต่างมี "Station GBZB-575 0" | `Moon ${name} ${i}-${m}`, `Station ${name} ${i}-${s}` (รายการเป้าหมาย warp จะได้ไม่ซ้ำ) |
| ชื่อดาวฤกษ์มีช่องว่างท้าย | `"GBZB-575 Star "` | ตัดช่องว่าง และแก้ test ที่เช็ก `endsWith(" Star ")` |

### 11.2 ควรเพิ่ม: ให้ tool คำนวณค่าทางกายภาพแทน Unity

เพิ่ม field ใหม่ (ของเดิมไม่ลบ JSON เก่ายังอ่านได้):

| Object | Field ใหม่ | หน่วย |
|---|---|---|
| `_Spheres` (ดาวฤกษ์) | `Class` (M K G F A B O), `RadiusKm`, `Color` (hex) | km |
| Planet | `RadiusKm`, `OrbitAU`, `OrbitAngle` | km, AU, องศา |
| Moon | `RadiusKm`, `OrbitKm`, `OrbitAngle` | km, km จากศูนย์กลางดาวแม่, องศา |
| Station | `OrbitKm`, `OrbitAngle` | ใช้เป็นเป้าหมาย warp ในอนาคต |
| MiningSite | `OrbitAU`, `OrbitAngle` | ตอนนี้ไม่มีตำแหน่งเลย |
| Nebula (`_Nebulae`, ใหม่ 2026-12-08) | `Size` (10–100), `RadiusKm` (Size × 10,000), `OrbitAU`, `OrbitAngle` | km, AU, องศา อยู่ในช่องว่างระหว่างวงโคจรดาวเคราะห์ ก้อนเมฆวาดขนาดจริงตาม `RadiusKm` รูปทรงมาจาก `Seed` และ Focus ถอยไป 2.5 เท่าของรัศมี |

ผลที่ได้:
- สูตรในหัวข้อ 5 ย้ายไปอยู่ใน `generator.ts` ที่เดียว ใช้ RNG ตัวเดียว ฝั่ง Unity `SystemLayout` เหลือแค่แปลงหน่วย (km/AU → m, มุม → ตำแหน่ง) ไม่มีการสุ่ม
- tool แสดงภาพระบบดาว (คลิกระบบบนแผนที่ → เห็นวงโคจร) และตรวจกฎ (วงโคจรไม่ทับ, ดวงจันทร์อยู่นอกรัศมีดาวแม่) ได้ใน `npm test`
- ปรับสเกลหรือความหนาแน่นได้จาก slider แล้ว export ใหม่ ไม่ต้อง compile Unity

ฝั่ง Unity ต้องเพิ่ม property ใน `StarData`, `PlanetData`, `MoonData`, `StationData`, `MiningSiteData` และ `GalaxyDatabaseTests`

**ไม่แนะนำ:** เปลี่ยนชื่อ `_Spheres` หรือเปลี่ยนรูปไฟล์ (ได้แค่ความสวยงาม แต่ต้องแก้ทั้งสองฝั่ง)

---

## 12. ต้องตัดสินใจก่อนเริ่ม

1. **ดาวนิ่งหรือโคจร** (แนะนำ นิ่ง) หัวข้อ 5
2. **สเกล:** ใช้ช่วงตามหัวข้อ 5 (ใกล้ของจริงแต่บีบระยะ) หรืออยากได้ของจริงเต็มๆ (ระบบกว้างขึ้น warp นานขึ้น)
3. **ความเร็ว warp:** ใช้ตารางหัวข้อ 6.3 เป็นจุดเริ่มต้นไหม
4. **ปุ่มชั่วคราว** `[ ] G 1-4` ระหว่างรอ UI Overview โอเคไหม
5. **ใครคำนวณ layout:** tool (หัวข้อ 11.2 แนะนำ) หรือ Unity จาก seed

---

## 13. Rebalance ความเร็วบินปกติ (sub-warp) ให้เข้ากับสเกลจริง

> **ค่าความเร็ว อัตราเร่ง วงโคจร และ `G_hull` ในหัวข้อนี้ถูกแทนด้วยหัวข้อ 14 (2026-12-07)** คงไว้เพื่อดูที่มา
>
> สถานะ: ใส่ค่าบินใหม่ใน `ShipStats` (default) และ `StandardShip.prefab` แล้ว (2026-12-06, `M.1.0`) ส่วน `G_hull`, μ และสูตร Hull Stress ยังรอ `M.1.1`–`M.1.2`
> เอกสารนี้เป็นที่มาของตัวเลข ไฟล์อื่น (GDD 01/03/04, `GameDesignDocument.md`, `studio_slices`) อ้างค่าชุดนี้

### 13.1 ทำไมต้องเปลี่ยน

ค่าเดิมตั้งไว้ตอนแผนที่ในระบบดาวกว้างระดับ 10 m แต่ตอนนี้ระยะในระบบดาวเป็น km และ AU:

| สิ่งที่ต้องบินถึง | ระยะ | ที่ 15 m/s (เดิม) | ที่ 150 m/s (ใหม่) |
|---|---|---|---|
| ระยะจอด warp หนึ่งขั้น (หัวข้อ 6.1) | 10 km | 11 นาที | 67 s |
| ระยะขั้นต่ำที่ warp ได้ | 150 km | 2.8 ชั่วโมง | 17 นาที (จึงต้อง warp) |
| วงโคจรฐาน vs ตัวยานยาว ~50 m | 30 m | วงเล็กกว่าตัวยาน | 500 m |

หลักคิดแบบ EVE: บินปกติไว้ขยับในระยะ 0–20 km รอบจุดจอด ไกลกว่านั้นใช้ warp

### 13.2 ค่าใหม่ของ `StandardShip`

| ค่า | เดิม | ใหม่ | ช่วงปกติ → Open Cap | ที่มา |
|---|---|---|---|---|
| `MaxSpeed` | 15 m/s | **150 m/s** | 150–350 → 600+ | ระยะจอดหนึ่งขั้น (10 km) บินถึงใน ~1 นาที |
| `Acceleration` | 5 m/s² | **15 m/s²** | 15–42 → 90+ | 0 → เต็มความเร็วใน 10 s (ยานเปล่า) |
| `TurnRate` | 45 °/s | **20 °/s** | 20–40 → 70+ | กลับลำ 180° ใน 9 s, วงเลี้ยวเต็มความเร็ว 430 m |
| `MaxOrderRadius` | 90 m | **10 km** | 10–25 km → 50 km+ | สั่งหนึ่งครั้งไปได้หนึ่งขั้นระยะจอด rebase (5 km) เลื่อน `_destination` ให้อยู่แล้ว |
| `OrbitRadius` | 30 m | **500 m** | 300–1,000 m (ขยายอัตโนมัติ) | 10 เท่าของตัวยาน ยังมองเห็นเป้าในกล้อง (`_maxDistance` 3,000 m) |
| `G_hull` (ใหม่) | 1.05 G (ฝังในสูตร) | **4.67 G** | ตามตัวถัง | ดู 13.3 |

ยาน S5 (Deep-Rim Hull Mk.IV) ใน GDD 01 หัวข้อ 4: `v 220 m/s`, `a 21 m/s²`, `ω 24 °/s`, `R_orbit 600 m` (คงสัดส่วนเดิมเทียบ StandardShip)

เปอร์เซ็นต์โบนัส/Overcap ทั้งหมดไม่เปลี่ยน (เช่น Speed Soft-Cap `+60%` = 240 m/s) Autopilot `80% MaxSpeed` = 120 m/s

### 13.3 สูตรที่ต้องแก้ตาม

1. **วงโคจรขั้นต่ำ:** สูตร Canonical เดิม `max(R_base, v²/ω)` หน่วยไม่ใช่เมตร (ได้ 64 km ที่ค่าใหม่) ให้ใช้สูตรเดียวกับ `Ship.cs`:
   `R_orbit,min = max(R_orbit,base, 1.2 · v / ω_eff,rad)` และความเร็วที่วนได้ที่ `R_orbit,base` พอดี `v_safe = R_orbit,base · ω_eff,rad / 1.2`
2. **Hull Stress:** `G_turn = v · ω / 9.81` เลี้ยวเต็มความเร็วตอนนี้ได้ 5.3 G (เดิม 1.2 G) ถ้าคงขีด 1.05 G ยานจะพังทุกครั้งที่เลี้ยว จึงเปลี่ยนเป็น
   `G_limit = G_hull / (1 + Δρ_cargo)`, `G_hull = 1.05 × (150 · 20°) / (15 · 45°) = 4.67 G`
   อัตราส่วน `G_turn / G_limit` เท่าเดิมทุกกรณี ดาเมจและ Throttle ที่ต้องลดจึงเท่าเดิม (ตัวอย่าง S3: 0.56 HP/s, ลดเหลือ ≤ 103 m/s = Throttle 0.69)
3. **Autopilot `[V]`:** จุดออกจาก warp ห่างเป้าหมาย `120 m` → **`10 km`** (ระยะจอดหนึ่งขั้น ต้องบินเข้าเองอีก ~83 s ที่ 120 m/s จึงยังเสี่ยงถูกดักแบบ Gate Camp)
4. **กล้องซูมออกอัตโนมัติ:** เกณฑ์ `> 30 m/s` → `> 300 m/s` (Open Cap)

### 13.4 ผลที่คำนวณได้ (StandardShip, สูตรใหม่)

| สภาพ | μ | v (m/s) | a (m/s²) | ω (°/s) | 0 → v | `R_orbit,min` ที่ v เต็ม | `v_safe` ที่วง 500 m |
|---|---|---|---|---|---|---|---|
| S1 ตัวเปล่า | 1.0000 | 150.00 | 15.00 | 20.00 | 10.0 s | 515.7 m | 145.4 m/s |
| S2 บรรทุกเต็ม | 0.8696 | 150.00 | 13.32 | 18.14 | 11.3 s | 568.7 m | 131.9 m/s |
| S3 Cargo Overcap 1.5 | 0.7874 | 150.00 | 12.24 | 16.92 | 12.3 s | 609.6 m | 123.0 m/s |
| S4 Reactor 1.35 + Boost | 0.8547 | 174.29 | 17.38 | 20.82 | 10.0 s | 575.6 m | 151.4 m/s |
| S5 Open Cap (วง 600 m) | 0.7805 | 315.46 | 31.77 | 28.93 | 9.9 s | 749.6 m | 252.5 m/s |

### 13.5 Warp ไม่ต้องเปลี่ยน

ค่า warp (หัวข้อ 6) ออกแบบมาสำหรับสเกลใหม่แล้ว ตรวจด้วยสูตรใน `WarpProfile.cs` ตรงกับตาราง 6.3 ยกเว้นคอลัมน์ 150 km ที่แก้แล้ว `WarpProfile.ExitSpeed = 100 m/s` เป็นแค่จุดเริ่มของเส้นความเร็ว warp (ถึงหลักพัน m/s ในไม่ถึง 1 s) ยานที่เร็ว 150 m/s จึงไม่เห็นอาการชะลอก่อนเข้า warp

ข้อเสนอ (ยังไม่ทำ ต้องตัดสินใจ): ให้เข้า warp ได้เมื่อหันหัวเหลือ ≤ 5° **และ** ความเร็ว ≥ 75% `MaxSpeed` แบบ EVE ค่า `Acceleration` จะมีผลต่อเวลา align (StandardShip ~7.5 s)

### 13.6 ไม่อยู่ในรอบนี้ (ระยะที่ยังเป็นสเกลเดิม)

- `SensorRange` 80 / 180 m และ Soft-Cap 300 → 900 m (GDD 01 หัวข้อ 1.2, 2.5): ยานเห็นไม่พ้นวงโคจรตัวเอง ต้อง rebalance รอบถัดไป
- Hitbox อาวุธ `Conical Sweep (120 m)` ใน `slice_03`
- ระยะกระโดดบน GalaxyMap (map units) ไม่เกี่ยวกับสเกลในระบบดาว ไม่เปลี่ยน

---

## 14. Cruise และความเร็วปกติ ×2 (2026-12-07)

ช่องว่างระหว่างบินปกติ (150 m/s) กับ warp (ขั้นต่ำ 150 km, จอดห่างผิวดาว 1,000 km) ต้องบินเป็นชั่วโมง จึงเพิ่มเกียร์กลาง:

| เกียร์ | ใช้ทำอะไร | ความเร็ว Lantern | ปุ่ม |
|---|---|---|---|
| ปกติ | สู้ เข้าจอด วนรอบเป้า | 300 m/s | W/S |
| Cruise | เดินทางใกล้ดาว | 20 km/s | C |
| Warp | ข้ามดาวในระบบ | 3 AU/s | G |

### 14.1 ค่ายาน

| ยาน | `MaxSpeed` | `Acceleration` | `TurnRate` | `OrbitRadius` | `CruiseSpeed` | `CruiseAcceleration` | `CruiseTurnRate` |
|---|---|---|---|---|---|---|---|
| S-01 Lantern / StandardShip | 300 m/s | 30 m/s² | 20 °/s | 1,000 m | 20 km/s | 2,000 m/s² | 5 °/s |
| S-02 Mule | 240 m/s | 20 m/s² | 14 °/s | 1,200 m | 16 km/s | 1,400 m/s² | 3.5 °/s |
| S-03 Sparrow | 360 m/s | 44 m/s² | 30 °/s | 800 m | 24 km/s | 2,800 m/s² | 7 °/s |

`CruiseChargeTime` 3 s ทุกลำ ค่าอยู่ใน prefab และ `ShipPrefabBuilder.cs` (Build Main Scene เขียนทับ prefab จากตารางในไฟล์นั้น)

### 14.2 กฎของ Cruise (`Ship.cs`, `SystemViewMode.UpdateCruise`)

1. กด C แล้วชาร์จ 3 s ตั้ง Throttle เต็ม ถ้ากำลังวนรอบเป้าจะออกจากวง กด C อีกครั้งเพื่อออก
2. ถ้ามีจุดหมายแต่หันผิดทางเกิน 5° จะบินที่ความเร็วปกติจนหันตรงก่อน
3. เบรกเองให้เหลือความเร็วปกติที่ `MaxSpeed² / Acceleration` (3 km สำหรับ Lantern) ก่อนถึงจุดหมาย แล้วออกจาก Cruise ใกล้กว่านั้นเริ่ม Cruise ไม่ได้
4. ออกเองเมื่อมุ่งหน้าเข้าหาดาวและจะเบรกไม่ทันที่ความสูง 50 km
5. เร็วเกิน `MaxSpeed` ใช้ `CruiseTurnRate` และ `CruiseAcceleration` รวมถึงตอนเบรกออกจาก Cruise

### 14.3 ผลที่คำนวณได้ (แทนตาราง 13.4)

`v`, `a`, `R_orbit,base` คูณ 2 และ `ω` เท่าเดิม เวลาเร่งจึงเท่าเดิม ส่วน `G_hull` เป็น 9.33 G เพื่อให้ `G_turn / G_limit` และดาเมจเท่าเดิม
ยาน S5: `v 440 m/s`, `a 42 m/s²`, `ω 24 °/s`, `R_orbit 1,200 m`

| สภาพ | v (m/s) | a (m/s²) | ω (°/s) | `R_orbit,min` ที่ v เต็ม | `v_safe` ที่วงฐาน |
|---|---|---|---|---|---|
| S1 ตัวเปล่า | 300.00 | 30.00 | 20.00 | 1,031.3 m | 290.9 m/s |
| S2 บรรทุกเต็ม | 300.00 | 26.64 | 18.14 | 1,137.3 m | 263.8 m/s |
| S3 Cargo Overcap 1.5 | 300.00 | 24.48 | 16.92 | 1,219.2 m | 246.1 m/s |
| S4 Reactor 1.35 + Boost | 348.57 | 34.75 | 20.82 | 1,151.1 m | 302.8 m/s |
| S5 Open Cap (วง 1,200 m) | 630.91 | 63.55 | 28.93 | 1,499.3 m | 505.0 m/s |

ยังไม่กำหนด: Hull Stress ระหว่าง Cruise (ต้องตัดสินใจตอนทำ `M.1.2`), เชื้อเพลิงและความร้อนของ Cruise

---

## 15. กล้องอิสระ ตั้งระยะ Orbit และระยะห้ามเข้าใกล้ (2026-12-07)

### 15.1 กล้อง (`SystemViewMode.ReadFreeCamera`, `SetFocus`)

1. กดล้อเมาส์ลากเกิน 6 px กล้องหลุดจากยานและอยู่กับที่ในระบบ คำสั่ง A และ `MoveOrderGizmo` ยังอ้างอิงยาน
2. Focus target ในเมนูคลิกขวาทำให้เป้าเป็นจุดกลางกล้อง ซูมเข้าได้ใกล้สุด 1.3 เท่าของรัศมีดาว ลากล้อเมาส์เพื่อหลุดจากเป้า
3. X กลับมาที่ยานด้วยระยะซูมก่อนหลุด
4. ตอน Focus จะเห็นเส้นวงโคจรของทุกอย่างที่มี `Parent` เป็นเป้านั้น (`SolarSystemBuilder.ShowSatelliteOrbits`)

### 15.2 ตั้งระยะ Orbit (`OrbitOrder`, `OrbitGizmo`)

1. เลือก Orbit ในเมนู หรือกด O (ใช้เป้าของเมนูที่เปิดอยู่ ถ้าไม่ได้เปิดเมนูใช้พิกัดที่ล็อกไว้ก่อน แล้วค่อยเป้าที่เลือก เหมือน G) กล้องเลื่อนไปมองเป้าจากด้านบน
2. วงมีเป้าเป็นจุดกลางและตามเมาส์ ตัวเลขนับจากผิวดาว วงแดงคือระยะใกล้สุด เส้นประคือทางจากยานไปเข้าวง
3. วงไม้บรรทัด 4 วงนับจากผิวดาว ใช้สีและขนาดจาก `MoveOrderGizmo`
4. คลิกซ้ายยืนยัน Esc หรือคลิกขวายกเลิก แล้วกล้องกลับไปมุมเดิม
5. ยานบินไปจุดที่ใกล้ที่สุดบนวง เข้าวงได้ทั้งจากด้านนอกและด้านใน

### 15.3 ระยะห้ามเข้าใกล้ (`SpaceObject.KeepOutRadius`, `SystemViewMode.KeepClearOfBodies`)

| เป้า | ห้ามเข้าใกล้กว่า | Orbit ใกล้สุด |
|---|---|---|
| ดาวเคราะห์ ดวงจันทร์ | 50 km จากผิว | 50 km + 0.5% ของรัศมี |
| ดาวฤกษ์ | 0.25 เท่าของรัศมีจากผิว | ระยะห้าม + 0.5% |
| สถานี จุดขุด | 500 m | วงเลี้ยวของยาน (Lantern 1,031 m) |

ยานเริ่มเลี้ยวก่อนถึงเขตตามวงเลี้ยว แล้วบินออกไป 5 km จากขอบเขต Approach สถานีจอดที่ 1 km (เดิม 30 m)

ข้อจำกัด: ถ้ายานอยู่เหนือขั้วดาว เส้นตรงไปเข้าวงอาจตัดผ่านดาว ระบบหันกลับจะกันไว้แต่ยานไปไม่ถึงวง

---

## 16. `SpaceObject` (2026-12-07)

```
SpaceObject
  CelestialBody   มีผิว วาดโดย SolarSystemBuilder
    Star, Planet, Moon
  SpaceSite       ไม่มีผิว (รัศมี 0)
    Station, MiningSite, Nebula
```

| ค่าในคลาส | ใช้ทำอะไร |
|---|---|
| `Parent` | โคจรรอบอะไร ใช้วาดเส้นวงโคจรตอน Focus |
| `LandingAltitude` | ระยะจอดของ Warp และ Approach และระยะเริ่มต้นของ Orbit |
| `KeepOutAltitude` | ระยะห้ามเข้าใกล้ |
| `FocusDistance`, `ClosestFocusDistance` | ระยะกล้องตอน Focus และซูมใกล้สุด |
| `Allows(command)` | คำสั่งที่ขึ้นในเมนูคลิกขวา |
| `Kind` | เลือกไอคอนใน `FlightContextHud` |

**เพิ่มชนิดใหม่ (เช่น Anomaly):**
1. สร้างคลาสที่สืบทอดจาก `SpaceSite` หรือ `CelestialBody` แล้ว override เฉพาะค่าที่ต่าง
2. เพิ่มค่าใน `CelestialKind` และไอคอนใน `FlightContextHud.SymbolFor`
3. สร้างจากข้อมูลใน `SystemLayout.CreateSites`

ตำแหน่งของ `SpaceObject` ไม่เปลี่ยนหลังสร้าง ยานลำอื่นที่เคลื่อนที่ต้องเปลี่ยน `Position` ให้ขยับได้ก่อน
