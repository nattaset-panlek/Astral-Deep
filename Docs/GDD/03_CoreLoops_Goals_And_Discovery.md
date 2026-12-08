# 03 · Core Loops, Out-of-the-Box Challenge, Untaught Discovery & Ambition Charters

> **สถานะเอกสาร:** GDD Module 03 — Game Loop, Progression, Secret Discovery & End-Game (`Open Cap`)  
> **เอกสารอ้างอิงหลัก:** [GameplayDesign.md](../GameplayDesign.md) · [Architecture.md](../Architecture.md) · [ShipStats.cs](../../Assets/AstralDeep/Ships/Scripts/ShipStats.cs) · [GalaxyData.cs](../../Assets/AstralDeep/Data/Scripts/GalaxyData.cs) · [StationData.cs](../../Assets/AstralDeep/Data/Scripts/StationData.cs)  
> **เอกสารคู่ขนาน:** `01_Attributes_Formulas_And_Overcap.md` · `02_Economy_Arbitrage_And_Resources.md` · `04_Technical_Parameters_And_UI_Flow.md`

---

## 0. Shared Design Backbone (จุดยึดข้อมูลและสูตรร่วมทั้งโปรเจกต์)

เพื่อให้ระบบ Loop, Progression, Discovery และ Charter ทำงานเชื่อมกับสมการยานและตลาดได้ตรงกัน 100% เอกสารฉบับนี้ยึดค่าตั้งต้นและสูตรมาตรฐานต่อไปนี้:

### 0.1 ข้อมูลอ้างอิงจาก `galaxies.json` และ `GameplayDesign.md`

| ระบบดาว / จุดอ้างอิง | Index | พิกัด `(X, Y, Z)` | `SecurityLevel` ($S_g$) | สถานีและพารามิเตอร์สำคัญ | ระยะ 3D จาก `GBZB-575` ($D_{AB}$) |
|---|---|---|---|---|---|
| **Origin: `GBZB-575`** | `0` | `(8.83, -4.69, 20.88)` | `+0.8` (High-Sec) | `Station A` — **Lantern Dock (ท่าโคมไฟ)** (`Size=3, Factions=4, Tech=1`)<br>`Station B` — **Rimside Dock (ท่าริมวง)** (`Size=3, Factions=1, Tech=2`)<br>`Planet 3` (`Gas`, `LifeRate=0.9`), `6 MiningSites` | `0.00` (ระบบเริ่มต้น) |
| **Null-Sec High-Tech: `FBQZ-441`** | `2` | `(4.16, 9.09, 20.47)` | `-0.6` (Null-Sec) | `Planet 4 Station 0` (`Size=3, Factions=3, Tech=7`), `1 MiningSite` (ขาดแคลนแร่ดิบ) | `14.56` map units |
| **Frontier: `TNWZ-441` (Sector Z-10)** | `10` | `(-4.50, 14.31, -27.07)` | `-0.4` (Low-Sec) | **Outpost Z-10 (สถานีชายขอบ Z-10)** (`Planet 3 Station 1`: `Size=1, Factions=2, Tech=3`), `4 MiningSites` | `53.27` map units |
| **Deep-Rim Bounds (`galaxies.json`)** | `0..999` | `X ∈ [-504.58, 499.19]`<br>`Y ∈ [-499.99, 503.74]`<br>`Z ∈ [-29.95, 29.99]` | `S_g ∈ [-1.0, +1.0]` | รวม `1,000` ระบบดาว, `2,358` สถานี (`Size ∈ [1, 3]`, `Tech ∈ [1, 9]`, `Factions ∈ [1, 4]`) | สูงสุด `~700+` map units |

- **Tier 0 Prologue Baseline (`StandardShip`):** `StartingCredits = 40 Cr`, สัญญาขนส่ง `A <-> B = +70 Cr`, `CargoCap = 3 Units` (`5 t/unit` nominal) + `1 Contract Slot` + `5 Data Buffer Slots (0 t)`, `Scrap Metal` (`10 Cr`, 1 cargo), `Sensor Core` (`40 Cr`, 1 cargo), `Basic Scanner Mk.I` (ซื้อ `180 Cr` หรือประกอบ `100 Cr + 2 Scrap Metal + 1 Sensor Core`), `Signal Report` (`45 Cr`, 0 cargo) พร้อมเบาะแสสถานีถ่ายทอดสัญญาณที่เงียบหาย
- **Flight & Thermal Baseline (`ShipStats.cs` & Core Specs):** `MaxSpeed = 300 m/s`, `Acceleration = 30 m/s^2`, `TurnRate = 20 deg/s`, `MaxOrderRadius = 10 km`, `OrbitRadius = 1,000 m` (ค่าหลัง rebalance สเกลจริง ดู [Implement_SystemScaleAndWarp.md §13](../Implement_SystemScaleAndWarp.md)), `MaxJumpRange = 35.0 map units` ($R_{\text{jump,base}}$, `ShipStats._maxJumpRange = 35f`), `DryMass = 100 t`, `ReactorOutput = 100 MW`, `ThermalCap = 100 HU`, `CoolingRate = 6 HU/s`, `BaseSignature = 25 m`, `WarpFuelCap = 100 Cells`
- **Core Control Loop (`Architecture.md` + Auto-Route):** `GalaxyMap` (เห็น **"You Are Here" Beacon**, ค้นหารหัสระบบ/ชื่อท่า/พิกัด `(X, Y, Z)`, วาง Multi-Waypoint Queue แล้วกด `F`) <-> `GameModeManager` <-> `SystemView` (สั่งบิน Approach: `A` ตั้งรัศมี/มุม -> คลิกซ้าย -> `W/S` ปรับ Throttle -> `Tab` `FlyThrough`/`Orbit`, กด `[J]` Direct Chain-Jump ข้าม Hop ถัดไปโดยไม่ต้องเปิด Map ซ้ำ, หรือกด `[V]` Autopilot Toggle) โดย `GalaxyMap` และ `SystemView` ห้ามอ้างถึงกันตรงๆ

### 0.2 Canonical Core Formulas ที่ Loop & Discovery อ้างอิง

- **Mass & Flight Conversion:**
  $$M_{\text{total}} = M_{\text{dry}} + M_{\text{modules}} + M_{\text{cargo}}, \quad \mu = \frac{M_{\text{dry}}}{M_{\text{total}}}$$
  $$a_{\text{eff}} = a_{\text{base}} \cdot \mu^{0.85} \cdot (1 + \beta_{\text{thrust}}), \quad \omega_{\text{eff}} = \omega_{\text{base}} \cdot \mu^{0.70} \cdot (1 + \beta_{\text{rcs}}), \quad R_{\text{orbit,min}} = \max\!\left(R_{\text{orbit,base}}, 1.2\,\frac{v}{\omega_{\text{eff,rad}}}\right)$$
- **Unified Overcap Curve** ($\rho = \frac{\text{Current}}{\text{Cap}}$, $\Delta\rho = \max(0, \rho - 1.0)$):
  - **Normal:** $\rho \le 1.0$ | **Mid-game Overcap:** $1.0 < \rho \le 1.50$ | **Open Cap:** ขยายได้ถึง $\rho = 2.50+$
  - **Output Multiplier:** $G_{\text{overcap}}(\Delta\rho) = 1 + 0.75 \cdot (\Delta\rho)^{0.80}$
  - **Thermal & Signature Penalty:** $\dot{H}_{\text{overcap}} = \dot{H}_{\text{base}} \cdot \left(e^{2.4 \cdot \Delta\rho} - 1\right)$, $\text{SigMult} = 1 + 2.5 \cdot (\Delta\rho)^2$
  - **Cargo Overcap** ($1.0 < \rho_{\text{cargo}} \le 1.50$): Excess cargo mass weighted $\times 1.6$, Warp Spool Time $\times (1 + 1.8 \cdot \Delta\rho_{\text{cargo}})$
  - **Resource Purity Overcap** ($\pi \in [1.0, 2.0]$): Crafted stat bonus $\times (1 + 0.6(\pi - 1))$, Sale value $\times \pi^{1.35}$
- **Galactic Jump, Jump Range & Dynamic Pricing:**
  $$D_{AB} = \sqrt{(X_B - X_A)^2 + (Y_B - Y_A)^2 + (Z_B - Z_A)^2}, \quad R_{\text{jump,eff}} = R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}})$$
  $$F_{\text{warp}} = F_{\text{base}} \cdot D_{AB} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}}, \quad F_{\text{route}} = \sum_{k=1}^{N_{\text{hops}}} F_{\text{base}} \cdot D_{u_{k-1}, u_k} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}} \cdot \eta_{\text{route}}(u_{k-1}, u_k)$$
  $$P(i, s, t) = P_{\text{base}}(i) \cdot A_{\text{prod}}(i, s) \cdot R_{\text{sec}}(i, S_g) \cdot \left(\frac{D_{\text{demand}}(i, s, t)}{S_{\text{supply}}(i, s, t)}\right)^{\gamma_i} \cdot E_{\text{event}}(g, t)$$

---

## 1. วิเคราะห์ Compulsion Loop 3 ระดับ (ทำไมเล่นแล้วติดและสนุกได้เรื่อยๆ)

หัวใจของ *Astral Deep RENEW* คือการเปลี่ยนเกมขับยานขนส่งที่มักน่าเบื่อแบบ "กดจุด A ไปจุด B" ให้กลายเป็นวงจรการตัดสินใจแบบ **Risk-Calculated Agency** (ผู้เล่นเป็นคนคำนวณและเลือกเสี่ยงเอง) ผ่านลูป 3 ระดับที่ซ้อนรับกันพอดี:

```mermaid
flowchart TD
    subgraph Micro["Micro Loop (30s - 3m): SystemView Flight & Tension"]
        M1["ตั้ง Approach Order (A + Mouse) และ Throttle (W/S)"] --> M2["คุม Heat / Signature / R_orbit,min"]
        M2 --> M3{"แวะซาก / สแกน / เฉียดดาว?"}
        M3 -->|"แวะเก็บโอกาส"| M4["เลือก ArrivalMode: Orbit หรือ FlyThrough"]
        M3 -->|"บินตรง"| M5["เข้าเทียบท่า (Dock)"]
        M4 --> M5
    end

    subgraph Meso["Meso Loop (10m - 25m): Zero-Map-Toggle Route, Arbitrage & Build"]
        S1["เทียบท่า: อ่าน Ledger P(i,s,t) และจัด Cargo/Overcap/Power"] --> S2["เปิด GalaxyMap 1 ครั้ง: ดู You Are Here -> มาร์กเส้นทาง/พิกัด (X,Y,Z) -> ปิด Map"]
        S2 --> S3["SystemView: บินตาม Route Strip + Outgoing Bracket -> กด [J] Chain-Jump ต่อเนื่อง"]
        S3 --> Micro
        M5 --> S4["ขายของ / ส่งงาน / Refine Purity pi / คราฟต์โมดูล"]
        S4 --> S5["ยานเก่งขึ้น (R_jump,eff / Cargo / Stealth) -> เปิดเส้นทางและ Discovery ใหม่"]
        S5 --> S1
    end

    subgraph Macro["Macro Loop (2h - 12h): Frontier Expansion & Charter Finale"]
        L1["High-Sec GBZB-575 (Tier 0, 40->180 Cr)"] --> L2["Low-Sec TNWZ-441 Z-10 (S_g=-0.4, Arbitrage & Relays)"]
        L2 --> L3["Null-Sec FBQZ-441 (S_g=-0.6, Tech=7, Stealth & Overcap)"]
        L3 --> L4["Ambition Charter Act 1 -> Act 3 Finale"]
        L4 --> L5["จบเกมรับ Credits -> เล่นต่อใน Open Cap (rho 2.50+, 1,000 ระบบ)"]
    end

    Meso -.->|"สะสมทุน + เบาะแส + ชื่อเสียง"| Macro
```

### 1.1 Micro Loop (30 วินาที – 3 นาที): จังหวะขับขี่ การคุมความร้อน และการตัดสินใจหน้างาน

Micro Loop เกิดขึ้นทั้งหมดใน `SystemView` โดยอิงแนวทาง **Contextual HUD** (หน้าจอสะอาดเมื่อบินปกติ และโผล่เฉพาะตัวเลขที่จำเป็นเมื่อเลือกเป้าหมายหรือเข้าใกล้)

1. **Anticipation (ตั้งเป้าและประเมินทางเลือก, 5–10 วินาที):**
   - เมื่อมีเส้นทาง Active Route ค้างอยู่ `SystemView` จะแสดง **Contextual Route Strip** (แถบ Hop ด้านซ้ายบนพร้อมจุดสีตาม Security: High/Mid/Low/Null/Dest) และ **Outgoing Warp Vector Bracket** (`#8B6CFF`) ในฉาก 3D ส่วนในระบบปลายทางหรือการบินปกติ กด `A` เพื่อวางจุด Approach ในรัศมีไม่เกิน `MaxOrderRadius` (`10 km` บน `StandardShip`), ปรับมุมก้ม/เงยด้วยเมาส์, เลือก `Tab` ว่าจะ `FlyThrough` (ผ่านแล้วพุ่งต่อ) หรือ `Orbit` (วนรอบจุดที่ระยะ $R_{\text{orbit,min}}$), และคุมความเร็วด้วย `W/S`
   - *ความหมายเชิงระบบ:* ถ้าบรรทุกหนัก ($\mu$ ลดลง) หรือกด Throttle เต็มสูบขณะจะเข้า Orbit รัศมีวงเลี้ยวขั้นต่ำ $R_{\text{orbit,min}} = \max(R_{\text{orbit,base}}, 1.2\,v/\omega_{\text{eff,rad}})$ จะบานออก ผู้เล่นจึงได้ฝึก "จังหวะผ่อนคันเร่งก่อนเข้าโค้ง" ด้วยมือตัวเอง ไม่ใช่แค่คลิกอัตโนมัติ (หรือสลับให้ Autopilot `[V]` ขับ Cruise `80%` แบบยอมรับข้อจำกัด)
2. **Execution & Tension (ประคอง Heat และ Signature ระหว่างทาง, 15–120 วินาที):**
   - ระหว่างบิน ผู้เล่นต้องเลือกว่าจะเร่งเครื่องด้วย Overcap เพื่อให้ถึงเร็วขึ้น (แลกกับ $\dot{H}_{\text{overcap}}$ และ $\text{SigMult}$ ที่ทำให้ศัตรูเห็นไกลขึ้น) หรือจะลด `Throttle` / ปิดโมดูลที่ไม่ใช้เพื่อปล่อยให้ `CoolingRate = 6 HU/s` ดึงความร้อนลง
   - หากมี **ซากยาน / สัญญาณอ่อน / MiningSite** ระหว่างทาง ผู้เล่นต้องชั่งใจสดๆ ว่า "แวะดีไหม?" — แวะเก็บ `2 Scrap + 1 Sensor Core` กินเวลาเพิ่ม ~20 วินาทีและเพิ่ม $M_{\text{cargo}}$ แต่ลดต้นทุนสร้างเครื่องสแกนจาก `180 Cr` เหลือ `100 Cr` (Tier 0) หรือเปิดโอกาสเจอวัตถุดิบ Purity $\pi > 1.0$ (Mid-game)
3. **Relief & Reward (เทียบท่าสำเร็จ, 5–15 วินาที):**
   - เมื่อเข้าสู่ระยะ Dock แรงกดดันจาก `CurrentHeat`, `Signature`, หรือ `Hull Stress` หยุดลงทันที เสียงยืนยันเทียบท่า + Floating Window ของสถานีเปิดขึ้น พร้อมแสดงผลกำไรและสถานะเป้าหมายที่ติดตามอยู่ (เช่น "ขาดอีก 0 ชิ้น — พร้อมประกอบ!")

### 1.2 Meso Loop (10 – 25 นาที): เศรษฐกิจนอกกรอบ การอัปเกรด และ "ปลดล็อกทางที่เคยไปไม่ได้"

Meso Loop เชื่อม `SystemView` กับ `GalaxyMap` ผ่านการจัดชุดอุปกรณ์และการอ่านข้อมูลตลาด:

1. **Pre-Flight Strategy & One-Time Map Plot (ที่ท่า & `GalaxyMap`):** ผู้เล่นดูราคา $P(i,s,t)$ ใน Ledger เทียบกับข้อมูลระบบปลายทาง (เช่น `SecurityLevel`, `Tech`, `Size`, `MiningSites`), เลือกงาน หรือ **ปฏิเสธงานค่าจ้างตายตัว** เพื่อจัดสินค้าไปเก็งกำไร/อัด `Cargo Overcap` ($\rho_{\text{cargo}} \le 1.50$) จากนั้น **เปิด `GalaxyMap` เพียงครั้งเดียว**: เห็น **"You Are Here" Beacon** บอกจุดยืนปัจจุบัน แล้วคลิกมาร์กปลายทาง / `Shift+Click` เพิ่ม Waypoint (`Loop Route` ได้) หรือ **พิมพ์รหัสระบบ (`TNWZ-441`), ชื่อท่า (`Outpost Z-10`), หรือพิกัดดิบ `(X, Y, Z)`** โดยเลือกโปรไฟล์ `Shortest`, `Prefer Safe`, หรือ `Prefer Less Secure` แล้วปิดแผนที่
2. **Zero-Map-Toggle Expedition (`1–4+ Hops`):** เมื่อกลับเข้า `SystemView` ผู้เล่นไม่จำเป็นต้องเปิด-ปิด `GalaxyMap` ซ้ำทุก Jump อีกต่อไป เพียงบินตาม **Contextual Route Strip + Outgoing Warp Vector Bracket** แล้วกด **`[J]` Chain-Jump** ต่อเนื่องข้าม Hop (`GameModeManager.AdvanceRouteHop()`) จ่าย $F_{\text{route}}$ จนถึงระบบปลายทาง ซึ่งระบบจะ **สลับเป้าไปหาสถานีปลายทางให้อัตโนมัติ** (หรือเลือกกด `[V]` Autopilot ในเขตปลอดภัย) — ทั้งนี้หากบรรทุก Cargo Overcap $\rho_c = 1.50$ จน $R_{\text{jump,eff}}$ หดจาก `35.0` เหลือ `31.06 map units` ระบบจะ Re-plot เส้นทาง `A -> Z-10` จาก `2 Hops (55.14)` เป็น `3 Hops (67.82)` (`GBZB-575[0] -> FBQZ-441[2] -> LPJZ-330[4] -> TNWZ-441[10]`) ให้ทันที
3. **Conversion & Power Spike (กลับเข้าท่า):**
   - แปลงของที่หามาได้เป็น **3 ทางเลือกพร้อมกัน**: ขายทำเงินก้อน, แปรรูปเพิ่ม Purity $\pi$ ที่ Workstation, หรือคราฟต์/ซื้อโมดูลใหม่ (เช่น `Basic Scanner Mk.I`, Engine Booster, Nav Rig เพิ่ม $\beta_{\text{nav}}$, Heat Sink, Cargo Rack)
   - *ความฟินหลักของ Meso Loop:* โมดูลใหม่ไม่ได้แค่ "+5% Stat" แต่เปลี่ยน **สิ่งที่ทำได้จริงใน Micro Loop** เช่น สแกนเนอร์เปิดปุ่ม Scan บนสัญญาณอ่อนที่เคยล็อก, Nav/Drive Upgrade ดัน $R_{\text{jump,eff}}$ ให้ข้ามช่องว่าง `53.27` ไป `TNWZ-441` ใน **1 Hop ตรง** (`Long-Range Direct`), หรือ Cooling Module ทำให้กล้าเปิด Overcap $140\%$ หนีโจรได้

### 1.3 Macro Loop (2 – 12 ชั่วโมง): การขยายพรมแดนและจุดหมายปลายทางที่จับต้องได้

1. **Phase 1 — High-Sec Cradle (`GBZB-575`, 0–45 นาที):** เรียนรู้การบิน การเทียบท่า ความคุ้มค่าของการแวะเก็บซาก และสัมผัส "โมเมนต์เปิดโลก" เมื่อติดตั้ง `Basic Scanner Mk.I` แล้วอ่านสัญญาณแรกได้เบาะแสสถานีถ่ายทอดสัญญาณที่เงียบหาย
2. **Phase 2 — Frontier Awakening (`TNWZ-441` / `Outpost Z-10`, 45 นาที – 4 ชั่วโมง):** ก้าวออกจากระบบปลอดภัย ($S_g = +0.8$) ข้ามระยะ `53.27` หน่วยไปสู่ Low-Sec ($S_g = -0.4$) ค้นพบว่าการค้าและวัตถุดิบนอก High-Sec ทำกำไรทวีคูณ เลือก **Ambition Charter** ของตัวเอง และเริ่มใช้ `Mid-game Overcap` ($\rho \le 1.50$) + `Purity Refining`
3. **Phase 3 — Null-Sec Mastery (`FBQZ-441` & Deep Sectors, 4 – 10 ชั่วโมง):** เข้าสู่ Null-Sec ($S_g = -0.6$, `Tech=7`, ขาดแคลนแร่ดิบ) ซึ่งต้องใช้ทั้ง Stealth, การคำนวณ Fuel-Mass Ratio, และ Prototype Modules เพื่อพิชิต Act 2–3 ของ Charter
4. **Phase 4 — Charter Finale & `Open Cap` Ascension (10 – 12+ ชั่วโมง):** ปิดฉาก Charter หลักอย่างสมศักดิ์ศรี เห็นผลกระทบต่อเครือข่ายกาแล็กซี แล้วปลดล็อก **`Open Cap`** เพื่อก้าวสู่ 1,000 ระบบดาวอย่างไร้เพดาน

### 1.4 Pacing, Dopamine Curve, Friction vs Flow และ Anti-Boredom Valves

| มิติการวิเคราะห์ | ปัญหาของเกมอวกาศทั่วไป ("FedEx Trap") | กลไกแก้เกมของ *Astral Deep RENEW* |
|---|---|---|
| **Pacing & Dopamine Curve** | กราฟแบนราบ: รับงาน -> บินตรง 5 นาที -> ส่ง -> ซ้ำเดิม จนหลับคาจอ | **Sawtooth Tension Curve:** ระยะบินตรงใน `SystemView` สั้นเพียง 20–40 วินาที (ระดับ Micro) แต่คั่นด้วยจุดแวะ, การปรับ `MoveOrderGizmo` แบบ Real-time, และคลื่นความเสี่ยงจาก Heat/Signature ทำให้มีจุดพีคเล็กๆ ทุก 1–2 นาที และจุดพีคใหญ่ทุก 15–20 นาทีเมื่อปิดดีล Arbitrage หรือประกอบ Prototype สำเร็จ |
| **Friction vs Flow** | UI รกเต็มจอ หรือความสมจริงจ๋าจนขับยากเกินไป | ใช้ **Contextual UI** (`DESIGN.md`): ระหว่างบินหน้าจอโล่ง เห็นเฉพาะเป้าที่ติดตาม; แรงเสียดทานเชิงกลไก (Friction) ถูกย้ายไปอยู่ที่ **ฟิสิกส์การตัดสินใจ** ($\mu$, $R_{\text{orbit,min}}$, $F_{\text{warp}}$, $\dot{H}_{\text{overcap}}$) ซึ่งผู้เล่น "แก้ทางได้ด้วยฝีมือ" จึงรู้สึกเป็น Flow มากกว่าภาระ |
| **Anti-Boredom Valve #1: Multi-Use Resources** | ของแต่ละชิ้นมีหน้าที่เดียว (ขยะขายทิ้ง, พัสดุส่งจบ) | ทรัพยากร 1 ชิ้นมี 3–4 ทางใช้ (ขาย / Arbitrage / Over-refine $\pi$ / คราฟต์โมดูล / เติม Economy ของสถานี) ทำให้การตัดสินใจที่ท่าไม่ซ้ำเดิม |
| **Anti-Boredom Valve #2: Market Saturation & Events** | เจอเส้นทางรวยทางเดียวแล้วกดวิ่งซ้ำๆ 100 รอบ | ราคา $P(i,s,t)$ ผูกกับ $D_{\text{demand}}/S_{\text{supply}}$ และการเสื่อมราคาเมื่อเทขายซ้ำ (Saturation) + $E_{\text{event}}(g,t)$ บีบให้ผู้เล่นขยับไปหา Arbitrage Pair ใหม่หรือแวะฟื้นฟูตลาด |
| **Anti-Boredom Valve #3: Role Fluidity** | ซื้อยานผิดสายแล้วต้องเริ่มเล่นใหม่ | ยานแต่ละลำสลับ Loadout โมดูลที่สถานีได้ตลอด เวลาเบื่อขนของสามารถถอด Cargo Rack ใส่ Scanner + Stealth Module ออกไปล่า Ghost Relay ได้ทันที |

---

## 2. ความท้าทายจากการเล่นนอกกรอบ ("Out-of-the-Box" Challenge Curve)

เกมตั้งใจวาง **"ทางเดินที่ปลอดภัยแต่กำไรปานกลาง"** ไว้ให้เห็นชัด (เช่น สัญญา `A <-> B` ได้ `+70 Cr` ใน `GBZB-575`) เพื่อให้ผู้เล่นที่กล้าทำอะไรนอกกรอบรู้สึกตื่นเต้นและภูมิใจเมื่อกฎของ Simulation ยอมรับและให้ผลตอบแทนจริง

### 2.1 พฤติกรรมนอกกรอบที่ระบบออกแบบมารองรับ

1. **ทิ้งสัญญาบอร์ดแล้ววิ่ง Arbitrage ข้ามระบบ (`GBZB-575` -> `TNWZ-441`):**
   - *ความท้าทาย:* จาก `GBZB-575` (`S_g = +0.8`) ไป `TNWZ-441` Outpost Z-10 (`S_g = -0.4`) ไกลถึง $D = 53.27$ map units บน `StandardShip` ที่มี `WarpFuelCap = 100 Cells` หากไม่คำนวณมวล $M_{\text{total}}$ เชื้อเพลิงอาจเหลือปริ่มหรือขากลับไม่พอ ต้องบริหาร Cargo Weight และหาแวะเติม/Scoop เอง
2. **อัด Cargo Overcap 140% ($\rho_{\text{cargo}} = 1.40, \Delta\rho_{\text{cargo}} = 0.40$):**
   - *ตัวอย่างคำนวณจริงบน `StandardShip` + Cargo Rack (`+2 CargoCap`, $M_{\text{modules}} = 5\text{ t}$, รวม `CargoCap = 5` หน่วย):*
     - บรรทุกปกติ 5 หน่วย = $25\text{ t}$, ยัดเกินอีก 2 หน่วย (รวม $7/5$ หน่วย = $140\%$) น้ำหนักส่วนเกินถูกคูณ $\times 1.6 \Rightarrow 2 \times 5 \times 1.6 = 16\text{ t}$
     - $M_{\text{cargo}} = 41\text{ t}$, $M_{\text{total}} = 100 + 5 + 41 = 146\text{ t}$, $\mu = \frac{100}{146} \approx 0.6849$
     - อัตราเร่งลดเหลือ $0.6849^{0.85} \approx 72.49\%$ ของฐาน, อัตราเลี้ยวลดเหลือ $0.6849^{0.70} \approx 76.73\%$, **Warp Spool Time นานขึ้น** $1 + 1.8(0.40) = 1.72\times$, และ **กินเชื้อเพลิงวาร์ปมากขึ้น** $\mu^{-0.65} \approx 1.2789\times$ แถมหากหักเลี้ยววงแคบที่ความเร็วเต็มที่ จะเกิด **High-G Hull Stress**
   - *ผลตอบแทน:* ขนของได้มากขึ้น $+40\%$ ต่อเที่ยว ลดต้นทุนค่าเทียบ/เวลาบิน และปั่นกำไรต่อ Jump พุ่งสูงกว่าเที่ยวปกติอย่างมาก
3. **เดินเครื่อง Reactor / Engine Overcap ($\rho = 1.40, \Delta\rho = 0.40$):**
   - ได้กำลังขับและเอาต์พุตโมดูลเพิ่มขึ้น $G_{\text{overcap}}(0.40) = 1 + 0.75(0.40)^{0.80} \approx 1.3603\times$ (`+36.03%`)
   - แต่แลกกับภาระความร้อน $\dot{H}_{\text{overcap}} = \dot{H}_{\text{base}}(e^{2.4 \times 0.40} - 1) \approx 1.6117 \cdot \dot{H}_{\text{base}}$ และระยะถูกตรวจจับพองตัว $\text{SigMult} = 1 + 2.5(0.40)^2 = 1.400\times$ (`25 m -> 35 m` หรือบานกว่านั้นเมื่อรวมความร้อน)
4. **ปิดเครื่องยนต์ลอยตัวเข้าโซน Low/Null-Sec (Zero-Throttle Silent Drift):**
   - ผู้เล่นที่สังเกตว่า `BaseSignature` และ `CurrentHeat` ทำให้โจรตรวจจับได้ จึงเร่งความเร็วจากขอบระบบแล้วกด `S` ลด `Throttle = 0` ในโหมด `FlyThrough` ปล่อยให้ยานลอยด้วยโมเมนตัมเงียบเชียบผ่านเส้นทางลาดตระเวน
5. **ความตึงเครียดระหว่าง Autopilot `[V]` vs Manual Chain-Jump `[J]` (EVE-Style Route Risk):**
   - *ความท้าทายจากการขี้เกียจ vs ขับเอง:* เมื่อวิ่งเส้นทาง `GBZB-575[0]` $\to$ `TNWZ-441[10]` ที่ $R_{\text{jump,base}} = 35.0$ ผู้เล่นต้องชั่งน้ำหนักระหว่าง 2 โปรไฟล์:
     - **`Prefer Safe` (`4 Hops = 78.28` map units):** `GBZB-575[0, +0.8] -> TIQX-101[17, +0.6] -> VQCU-140[19, +0.3] -> YJCT-632[9, +0.1] -> TNWZ-441[10, -0.4]` — เลี่ยง Null-Sec `-0.8` ทั้งหมด จึงกด **Autopilot `[V]`** เดินทางสบายใจได้ (แลกกับกินเชื้อเพลิงเพิ่ม `~47%`)
     - **`Shortest` (`2 Hops = 55.14` map units):** `GBZB-575[0, +0.8] -> LPJZ-330[4, -0.8] -> TNWZ-441[10, -0.4]` — ประหยัดเชื้อเพลิงและเร็วสุด แต่ตัดผ่าน Null-Sec `LPJZ-330` (`S_g = -0.8`) หากฝืนเปิด **Autopilot `[V]`** ในเส้นทางนี้ ยานจะถูกบังคับวิ่งที่ **Cruise `80% MaxSpeed`**, เพิ่ม **Spool Buffer `+2.5s`** ต่อ Hop, **ออกจาก Warp ห่าง Vector ถึง `10 km`** (ต้องคลานเข้าจุด Warp ถัดไปนานกว่าปกติ), **ล็อก `Reactor Overcap` ($\rho_{\text{reactor}} \le 1.0$)** และตัดการทำงานอัตโนมัติหากเกิด `ThermalCrisis >= 90%` หรือถูก Warp Scramble ทำให้เสี่ยงโดนดักซุ่มโจมตีเหมือน *Gate Camp* ใน EVE Online! ในทางกลับกัน ผู้เล่นที่คุมมือด้วย **`[J]` Manual Chain-Jump** + `Cold-Drift` หรือ `Burst Overcap` จะออก Warp ชิด Vector, กด Jump ทันทีไม่ต้องรอ Buffer และหนี/ฝ่าด่าน Null-Sec ได้อย่างฉับไว

### 2.2 ตาราง Risk vs Reward Calibration

| รูปแบบการเล่น | ระดับความเสี่ยง | ตัวชี้วัดเชิงสูตรที่กดดันผู้เล่น | อัตราผลตอบแทนเทียบฐาน (Benchmark) | ความรู้สึกทางอารมณ์ |
|---|---|---|---|---|
| **In-System Courier (`A <-> B`)** | ต่ำมาก (`S_g = +0.8`) | ไม่มี Overcap, เชื้อเพลิง 0, Heat ต่ำ | `1.0x` (`70 Cr/เที่ยว`, ~1–2 นาที) | ปลอดภัย มั่นคง เหมาะสร้างฐานทุนแรก |
| **Multi-Drop Salvage + Survey** | ต่ำ–กลาง | เสียเวลาแวะ + $M_{\text{cargo}}$ เพิ่มเล็กน้อย | `1.3x–1.8x` (ค่าจ้าง + `45 Cr` รายงาน + ซาก) | รู้สึกฉลาดในการจัดเส้นทางประหยัดเที่ยวบิน |
| **Prefer-Safe Autopilot (`A -> Z-10`)** | กลาง (`4 Hops = 78.28`) | กิน Fuel เพิ่ม `~47%`, Cruise `80%`, Spool `+2.5s` | `2.0x–3.0x` (สบายมือ แต่หักค่าน้ำมันเพิ่ม) | ผ่อนคลายในโซนปลอดภัย เหมาะวางแผนจอรอง |
| **Frontier Arbitrage (`Shortest` 2 Hops / `J`)** | กลาง–สูง (`S_g = -0.4/-0.8`) | `55.14` ผ่าน Null-Sec `LPJZ-330`, Manual `[J]` | `2.5x–4.0x` ต่อเที่ยว (ขึ้นกับ $P(i,s,t)$) | ตื่นเต้นเหมือนนักค้าของเถื่อนที่อ่านตลาดขาด |
| **Cargo / Reactor Overcap ($\rho = 1.35–1.50$)** | สูง (`3 Hops = 67.82`) | $R_{\text{jump,eff}}$ หดเหลือ `31.06`, Spool $\times 1.72$, $\dot{H}_{\text{overcap}}$ | `1.4x` Payload + หนี/สู้รอดในจังหวะเป็นตาย | ลุ้นระทึกทุกวินาทีที่เห็นเกจความร้อนไต่ขึ้น |
| **Null-Sec High-Tech Loop (`FBQZ-441`)** | สูงมาก (`S_g = -0.6`) | `Tech=7` แต่ขาดแร่ (`1 MiningSite`), Patrol ถี่ | `4.5x–7.0x` + โอกาสได้แร่/อุปกรณ์ $\pi \ge 1.5$ | กดดันสุดขีด แต่เมื่อเทียบท่าได้จะฟินระดับ Apex |

### 2.3 Anti-Softlock Safety Net (พลาดได้ เจ็บจริง มีบทเรียน แต่ไม่พังเซฟ)

เพื่อไม่ให้การทดลองนอกกรอบลงเอยด้วยอาการ Soft-lock (เงิน 0 น้ำมันหมด ค้างกลางอวกาศโหลดเซฟไม่ได้) เกมวางตาข่ายนิรภัยที่สอดคล้องกับโลกของเกมไว้ 4 ชั้น:

1. **Emergency Solar Trickle / Corona Skim (กู้ชีพเชื้อเพลิงด้วยตัวเอง):** หาก `WarpFuel` หมดกลางระบบดาว ผู้เล่นยังบินใน `SystemView` เข้าใกล้ดาวฤกษ์ได้เสมอเพื่อชาร์จ Emergency Capacitor / เก็บประจุพอทำ **Emergency Micro-Jump** กลับไปยัง High-Sec (`GBZB-575`) ที่ใกล้ที่สุดได้ (แต่ใช้เวลาชาร์จนานและทิ้งรอย Signature สูง)
2. **Distress Tow-Back Beacon (หน่วยกู้ภัยพร้อมบิลค่าปรับ):** หาก `HullIntegrity` ตกถึงจุดวิกฤตหรือติดค้าง ระบบส่งสัญญาณกู้ภัยลากยานกลับสถานี High-Sec ล่าสุด โดย **หักค่าประกัน/ค่าลากจูงแบบเปอร์เซ็นต์จากเครดิตที่มี (หรือหักจากสัญญาถัดไปเป็น Debt Tab ไม่เกินเพดานที่ชดใช้ได้ใน 2 เที่ยว)** และของเถื่อน/สินค้าที่ทำหล่นบางส่วนจะกลายเป็น **ซากของตัวเอง (`Own Wreck`)** ที่ยังบินกลับไปกู้คืนได้ภายในเวลาจำกัด
3. **Immutable Tier-0 Contract Floor:** ที่ `GBZB-575` (`Lantern Dock` / `Rimside Dock`) จะมีสัญญาขนส่งพื้นฐาน `A <-> B` (`+70 Cr`) และซากรีสปอว์นระดับพื้นฐานเสมอ ทำให้ต่อให้ผู้เล่นขายวัตถุดิบผิดพลาดหรือขาดทุนหมดตัว ก็ยังมีช่องทางหาทุนตั้งตัวใหม่ได้โดยไม่ต้องสร้างตัวละครใหม่
4. **Clear Post-Incident Lesson Log:** ทุกครั้งที่เจ็บตัวจากการเล่นนอกกรอบ (เช่น เครื่องดับเพราะ Thermal Runaway หรือโดนดักปล้นเพราะ SigMult พุ่งตอน Overcap) หน้าต่างสรุปเหตุการณ์จะบอกสาเหตุด้วยตัวเลขจริง (เช่น *"Detection Range: 1,420 m (SigMult 1.625x from Reactor Overcap)"*) เพื่อให้ผู้เล่นได้ความรู้กลับไปแก้เกมในรอบหน้า

---

## 3. ระบบรางวัลสำหรับการค้นพบด้วยตนเองที่ "ไม่มีสอนใน Tutorial" (6 Untaught Systemic Discovery Rewards)

> **กฎเหล็กการออกแบบ (Design Iron Rule):**
> 1. **ห้ามมี Tutorial Pop-up, Marker เรืองแสงบอกใบ้, หรือ Hint ตรงๆ** ว่า "ลองทำสิ่งนี้สิ" ก่อนที่ผู้เล่นจะทำสำเร็จครั้งแรก
> 2. **ทุกความลับคือกฎฟิสิกส์/เศรษฐกิจของ Simulation ที่ทำงานจริงเสมอ** ผู้เล่นที่สังเกตตัวเลขดิบบน UI (`SecurityLevel`, `Tech`, `MiningSites`, `CurrentHeat`, `Signature`, `Orbit` phase, `Purity`) จะปะติดปะต่อและค้นพบได้เองตามธรรมชาติ
> 3. **รางวัลเป็นระบบหลายชั้น (Layered Rewards):** ไม่ใช่แค่ถ้วยรางวัล แต่ให้เครดิต, ส่วนลดถาวร, ทางลัด, สูตรลับ, และผู้ติดต่อใหม่ที่เปลี่ยนการเล่นระยะยาว

### 3.1 Cross-System Price Arbitrage & Shadow Brokerage (`Station A -> Outpost Z-10 -> FBQZ-441`)

- **กฎ Simulation ที่ฝังไว้:**
  - `GBZB-575` (`Lantern Dock`, $S_g = +0.8, T_s = 1, Z_s = 3$) มี `Planet 3 (Gas, LifeRate=0.9)` และ `6 MiningSites` จึงผลิต **Gas Isotopes, Bio-Supplies และแร่พื้นฐาน** ได้ราคาถูก ($A_{\text{prod}} < 1.0$)
  - `TNWZ-441` (`Outpost Z-10`, $S_g = -0.4, Z_s = 1, T_s = 3$) เป็นสถานีเล็กใน Low-Sec ที่มี `Size = 1` และความเสี่ยงสูง ($R_{\text{sec}} > 1.0$) จึงขาดแคลน **Bio-Life & Colony Hardware** อย่างหนักแต่มีของกู้ซาก Low-Sec ราคาถูก
  - `FBQZ-441` ($S_g = -0.6, T_s = 7, Z_s = 3$) มีเทคโนโลยีสูงถึง `Tech = 7` แต่มีเพียง **`1 MiningSite`** จึงกระหาย **Structural Alloys / Ores** ในขณะที่ขายชิ้นส่วน Quantum/Sensor ราคาฐานต่ำกว่าชายขอบ
- **สิ่งที่ผู้เล่นสังเกตเห็นเอง:**
  - ไม่มีเควสต์บอกให้ซื้อของจาก `Station A` ไปขาย `Z-10` แต่เมื่อผู้เล่นคลิกดูระบบดาวอื่นใน `GalaxyMap` แล้วเทียบตัวเลข `Tech`, `Size`, `MiningSites`, `SecurityLevel` กับราคาสินค้าในหน้า Ledger ของ `Station A` จะเห็นโอกาสทำกำไรส่วนต่างข้ามระบบด้วยตัวเอง
- **เงื่อนไขทริกเกอร์ลับ:**
  - ทำการค้าข้ามระบบโดยไม่ผ่านสัญญาบอร์ด (Uncontracted Arbitrage) จนมี **Cumulative Arbitrage Profit $\ge 1,500\text{ Cr}$** หรือทำกำไรสุทธิเกิน `+80%` ต่อเที่ยวติดต่อกัน **$\ge 3$ เที่ยว** ข้าม Security Zone
- **Layered Rewards (รางวัลที่ได้รับ):**
  - **Layer 1 (Immediate):** กำไรก้อนโตจากการค้าข้ามระบบ (สูงกว่าสัญญาปกติ `2.5x–4.5x`)
  - **Layer 2 (Access):** ข้อความเข้ารหัสจาก **Shadow Broker** เด้งในบันทึก (Log) เปิดช่องทาง **Off-Ledger Market** ใน Low/Null-Sec
  - **Layer 3 (Systemic Perk):** ลดค่าธรรมเนียมสถานี ($\tau_s$) ของเครือข่าย Shadow Broker ลง **50%** และเปิดรับสัญญาขนส่งสินค้าเฉพาะทางที่มี Margin สูงกว่ากระดานทั่วไป

### 3.2 Cold-Drift Stealth & Overcap Ambush Avoidance

- **กฎ Simulation ที่ฝังไว้:**
  - ระยะตรวจจับของ Patrol/Pirate AI คำนวณจริงจากสมการ:
    $$R_{\text{detect}} = R_{\text{sensor,AI}} \cdot \text{SigMult}(\Delta\rho) \cdot \left(0.65 + 0.70 \cdot \frac{\text{CurrentHeat}}{\text{ThermalCap}}\right) \cdot \left(0.50 + 0.50 \cdot \frac{\text{Throttle}}{1.0}\right)$$
  - เมื่อผู้เล่นเข้าใกล้โซนอันตรายแล้วกดลด `Throttle = 0` (ในโหมด `ArrivalMode.FlyThrough` ยานจะไม่เบรกทันทีหากใช้ Coasting/Inertia Drift หรือปรับ Power Allocation ปิดโมดูลเสริม), `CurrentHeat` จะถูกระบายออกด้วย `CoolingRate = 6 HU/s` และ $\Delta\rho = 0 \Rightarrow \text{SigMult} = 1.0$
- **สิ่งที่ผู้เล่นสังเกตเห็นเอง:**
  - สังเกตแถบ Thermal / Signature ที่พุ่งสูงเวลาเร่งเครื่องหรือ Overcap แล้วทดลอง "ดับเครื่องลอยตัว" ผ่านหน้าเรดาร์ของศัตรูใน Low-Sec (`TNWZ-441`) หรือ Null-Sec (`FBQZ-441`)
- **เงื่อนไขทริกเกอร์ลับ:**
  - บินผ่านระยะตรวจจับปกติของหน่วยลาดตระเวนศัตรู ($d < R_{\text{sensor,AI}}$) โดยไม่ถูกตรวจพบ (`Stealth Margin > 0`) ติดต่อกัน **$\ge 15$ วินาที** ด้วย `Throttle <= 0.1` และ `CurrentHeat / ThermalCap <= 0.20`
- **Layered Rewards (รางวัลที่ได้รับ):**
  - **Layer 1 (Tactical):** ประหยัดค่าซ่อมยาน/ค่าคุ้มครอง และขนของร้อนผ่านด่านได้ฟรี
  - **Layer 2 (Intel):** หากเปิดสแกนเนอร์แบบ Passive-Listen ขณะ Cold-Drift ใกล้ศัตรูที่มองไม่เห็นเรา จะดักจับ **`Encrypted Transponder Ping`** เผยตำแหน่ง **Pirate Supply Cache** ในระบบนั้น
  - **Layer 3 (Blueprint):** ปลดล็อกแนวทางดัดแปลงโมดูล **Thermal Baffle** (ลด `BaseSignature` พื้นฐานลง `15%–25%`)

### 3.3 Ghost Relay Resonance (Silent Frequency Triangulation)

- **กฎ Simulation ที่ฝังไว้:**
  - ในระบบดาวที่มี `GalaxyData.Seed` เข้าเงื่อนไข (เช่น ดาวเคราะห์ที่มีวงแหวน `Ring == true` หรือดวงจันทร์ไร้สถานี) ตัวสร้างระบบ (`SolarSystemBuilder`) จะวางจุด **Harmonic Resonance Window** ไว้ที่มุมวงโคจรเฉพาะ (ไม่ปรากฏเป็นเป้าบน HUD จนกว่าจะเข้าเงื่อนไข)
  - เมื่อผู้เล่นติดตั้ง `Basic Scanner Mk.I` (หรือสูงกว่า), สั่งยานบิน **`ArrivalMode.Orbit`** รอบวัตถุนั้นที่ระยะใกล้เคียง $R_{\text{orbit}}$ และรักษาค่า $\text{SigMult} \le 1.15$ (ไม่เปิด Overcap รบกวนคลื่นความถี่) คลื่นสแกนจะเริ่มเกิด Resonance (`PhaseMatch >= 0.85`)
- **สิ่งที่ผู้เล่นสังเกตเห็นเอง:**
  - ระหว่างบิน Orbit รอบดาวที่ไม่ใช่จุดเควสต์ สัญญาณคลื่นบน Scanner UI จะกระเพื่อมเป็นจังหวะสม่ำเสมอเป็นวงรอบ (Audio/Visual Pulse) หากผู้เล่นสังเกตและวนต่อจนครบ 1 รอบวงโคจร
- **เงื่อนไขทริกเกอร์ลับ:**
  - รักษา `ArrivalMode.Orbit` ในมุม Resonance (`PhaseMatch >= 0.85`) เป็นเวลา **$\ge 12$ วินาที** โดยไม่มีสัญญาณรบกวนจาก Reactor Overcap ($\text{SigMult} \le 1.15$)
- **Layered Rewards (รางวัลที่ได้รับ):**
  - **Layer 1 (Discovery & Secret Vector):** เปิดพิกัด **Ghost Relay / Derelict Beacon** ในระบบนั้น พร้อมถอดรหัส **Raw 3D Coordinates `(X, Y, Z)`** จาก Blackbox / Triangulation ซึ่ง **ไม่แสดงเป็นดาวบนแผนที่ `GalaxyMap` ปกติ** — ผู้เล่นสามารถนำพิกัด `(X, Y, Z)` ที่ถอดได้ไปพิมพ์ใส่ช่อง **Coordinate Input** ของ `GalaxyMap` เพื่อ Lock Vector วาร์ปลับไปยังจุดซ่อนเร้นกลางห้วงอวกาศ (Uncharted Deep-Space Node) ได้เอง
  - **Layer 2 (Loot & Lore):** ได้ข้อมูล `Deep-Band Signal Report` (ขายได้ราคาสูงกว่า `45 Cr` ปกติ `3x–5x`) พร้อมบันทึกประวัติเครือข่าย Relay โบราณ
  - **Layer 3 (Equipment):** ดรอป **`Resonance Blueprint`** สำหรับโมดูลสายสำรวจ/Capacitor หายาก (และ Nav Rig เพิ่ม $\beta_{\text{nav}}$)

### 3.4 Workstation Reverse-Engineering & Purity Overcap Refining

- **กฎ Simulation ที่ฝังไว้:**
  - เวิร์กช็อปของสถานีทุกแห่งใช้สูตร Purity Overcap ($\pi \in [1.0, 2.0]$): โบนัสค่า Stat ของไอเทมที่คราฟต์คือ $\times (1 + 0.6(\pi - 1))$ และราคาขายคือ $\times \pi^{1.35}$
  - นอกเหนือจากสูตรมาตรฐานที่โชว์ในร้าน ช่อง **Experimental Blend** ของเวิร์กช็อปยอมรับการนำวัตถุดิบที่มี Purity $\pi > 1.0$ หลายตระกูลมาผสมหรือกลั่นซ้ำ (Over-Refine) โดยไม่มีป้ายบอกสูตรสำเร็จล่วงหน้า มีเพียงแถบ **Material Resonance / Stability %** ที่คำนวณจากสมการ Purity และ Tech ของสถานี ($T_s$)
- **สิ่งที่ผู้เล่นสังเกตเห็นเอง:**
  - ผู้เล่นทดลองใส่วัตถุดิบ Purity สูง ($\pi = 1.25+$) จากต่างแหล่งลงไปหลอมรวมกัน หรือลองกลั่น `Scrap Metal` / `Sensor Core` ซ้ำอีกรอบเพื่อดูว่าค่า $\pi$ ขยับขึ้นได้แค่ไหน
- **เงื่อนไขทริกเกอร์ลับ:**
  - สังเคราะห์หรือ Over-Refine วัตถุดิบจนได้ผลลัพธ์ **$\pi \ge 1.50$** (ซึ่งให้โบนัส Stat `1.30x` และราคาขาย `1.50^1.35 ≈ 1.7287x`) หรือผสมข้ามตระกูลที่เข้าคู่กันสำเร็จโดยไม่ล้มเหลว
- **Layered Rewards (รางวัลที่ได้รับ):**
  - **Layer 1 (Economic):** วัตถุดิบหรือชิ้นส่วน Purity สูงขายได้กำไรทวีคูณตาม $\pi^{1.35}$
  - **Layer 2 (Prototype Unlock):** ปลดล็อก **Prototype Blueprint** นอกร้านค้า (เช่น `Phase-Tuned Scanner`, `Zero-Loss Heat Sink`) ที่ค่า Stat พุ่งตาม $1 + 0.6(\pi - 1)$
  - **Layer 3 (Catalog Mastery):** สูตรที่ค้นพบถูกบันทึกเข้า **Personal Fabrication Catalog** สามารถผลิตซ้ำได้ที่ทุกสถานีที่ $T_s$ ถึงเกณฑ์

### 3.5 Thermal Slingshot / Star-Corona Skimming

- **กฎ Simulation ที่ฝังไว้:**
  - ดาวฤกษ์ตรงกลาง `SystemView` ไม่ได้เป็นแค่ฉาก แต่ปล่อย **Thermal Flux** และ **Solar Plasma Density** ตามระยะห่างผกผันกำลังสองจากศูนย์กลาง: ยิ่งเข้าใกล้ `Corona Zone` ความร้อน $\dot{H}_{\text{env}}$ ยิ่งสูง แต่ความหนาแน่นอนุภาคสำหรับการเติมเชื้อเพลิง/ชาร์จประจุก็ยิ่งสูง
  - ผู้เล่นที่กล้าสั่ง `FlyThrough` เฉียดขอบ Corona ในช่วง `CurrentHeat` `75%–95%` (`ThermalCap` เกือบเต็มแต่ยังไม่ Meltdown) แล้วจังหวะดีดตัวออก (หรือกด Micro-Warp ระยะสั้นอาศัยแรงส่งความร้อน)
- **สิ่งที่ผู้เล่นสังเกตเห็นเอง:**
  - เกจความร้อนขึ้นแม้ไม่ได้เร่งเครื่องเมื่อบินเข้าใกล้ดาวฤกษ์ และค่า `Solar Flux` / `Fuel Scoop Rate` (หรือ Capacitor Recharge) ขยับขึ้นตามความใกล้
- **เงื่อนไขทริกเกอร์ลับ:**
  - บินผ่านหรือ `Orbit` เฉียด Corona จน `CurrentHeat ∈ [0.75, 0.95] * ThermalCap` ต่อเนื่อง **$\ge 6$ วินาที** แล้วออกจากโซนอันตรายได้โดยไม่เกิด Thermal Shutdown
- **Layered Rewards (รางวัลที่ได้รับ):**
  - **Layer 1 (Survival/Economy):** เติม `WarpFuel` ฟรีกลางอวกาศ ลดค่าใช้จ่ายเชื้อเพลิงระยะยาว (จำเป็นมากเวลาวิ่งเส้นทางยาวอย่าง `53.27` ไป `Z-10` หรือ `Deep-Rim`)
  - **Layer 2 (Rare Drop):** มีโอกาสควบแน่นได้ **`Solar-Tempered Isotope`** ($\pi \in [1.35, 1.75]$) เข้าห้องบรรทุกโดยไม่ต้องขุดจาก Asteroid
  - **Layer 3 (Maneuver Perk):** ได้รับบัฟชั่วคราว **`Corona Thermal Charge`** ลดค่า `F_warp` ของ Jump ถัดไปลง **15%**

### 3.6 Supply-Chain Awakening (Economic Terraforming)

- **กฎ Simulation ที่ฝังไว้:**
  - สถานีชายขอบขนาดเล็ก (`Size = 1`) เช่น **Outpost Z-10** ใน `TNWZ-441` (`Tech = 3, Size = 1`) มีค่า `SupplyHealth` ที่ผูกกับอัตราส่วน $\frac{S_{\text{supply}}(i, s, t)}{D_{\text{demand}}(i, s, t)}$ ของสินค้าจำเป็นพื้นฐาน (Structural Alloys, Fuel Isotopes, Bio-Life Supplies)
  - หากปล่อยไว้เฉยๆ สถานีขนาดเล็กใน Low-Sec จะขาดแคลนเรื้อรัง บริการซ่อม/คราฟต์จำกัด และราคาขายของเข้าสูงลิ่ว แต่ระบบไม่ได้ล็อกให้สถานีตายตัวตลอดไป
- **สิ่งที่ผู้เล่นสังเกตเห็นเอง:**
  - ทุกครั้งที่ผู้เล่นนำสินค้าที่ Outpost กำลังขาดแคลนไปส่ง/ขาย สัดส่วน Demand/Supply ใน Ledger จะค่อยๆ สมดุลขึ้น และข้อความสถานะท่าเปลี่ยนจาก *"Critical Shortage"* เป็น *"Stabilizing"*
- **เงื่อนไขทริกเกอร์ลับ:**
  - เติมสินค้าหลักที่สถานีระดับ `Size = 1` ขาดแคลนจน **ค่าเฉลี่ย `SupplyHealth >= 1.35`** ต่อเนื่องกันอย่างน้อย **3 รอบ Jump / Cycle**
- **Layered Rewards (รางวัลที่ได้รับ):**
  - **Layer 1 (Reputation & Tariff):** ได้สถานะ **`Founding Supplier`** ลดภาษีท่า $\tau_s$ ที่สถานีนั้นถาวร
  - **Layer 2 (Infrastructure Upgrade):** สถานีเกิด **Economic Awakening** — ยกระดับบริการใน Runtime State (`Effective Size +1`, `Effective Tech +1` เช่น Outpost Z-10 อัปเกรดขีดความสามารถ Workshop จาก `Tech 3 -> Tech 4`) เปิดจุดซ่อม/กลั่นแร่/เติมเชื้อเพลิงขั้นสูงกลาง Low-Sec
  - **Layer 3 (Strategic Hub):** กลายเป็น **Forward Operating Base (FOB)** ที่ปลอดภัยขึ้นสำหรับผู้เล่นในการบุกต่อไปยัง Null-Sec (`FBQZ-441`) และ Deep-Rim

---

## 4. เป้าหมายของผู้เล่นที่เลือกได้ชัดเจน (4 Selectable Ambition Charters — จบได้จริง ไม่สะเปะสะปะ)

หลังจบ Tier 0 Prologue (สแกนสัญญาณอ่อนครั้งแรกใน `GBZB-575` และพบเบาะแสสถานีถ่ายทอดสัญญาณที่เงียบหาย) ผู้เล่นจะไม่ถูกปล่อยลอยแพแบบ "เล่นไปเรื่อยๆ ไม่มีจุดจบ" แต่จะได้เลือก **Ambition Charter (สัญญาอุดมการณ์)** 1 ใน 4 สายจากหน้า Terminal ของสถานี

- **กฎการเลือกและสลับ Charter:**
  - ผู้เล่นตั้ง **Primary Charter** ได้ครั้งละ 1 สายเพื่อแสดง Tracker บนหน้าต่างสถานี (ไม่รก HUD ขณะบิน)
  - **สลับ Primary Charter ได้ตลอดเวลาที่สถานี** โดยความคืบหน้าของสายที่ทำค้างไว้จะถูกเก็บไว้ครบ 100% และความก้าวหน้าหลายอย่าง (เช่น เครดิต, พิกัดที่ค้นพบ, Prototype Blueprint) ช่วยส่งต่อกันได้
  - ทุกสายมีโครงสร้าง **3 Acts + Finale Clear Condition + Ending State** ที่จบเกมและขึ้นเครดิตได้จริง

### 4.1 Charter #1: The Relay Architect (เส้นทางเรื่องหลัก — สถาปนิกเครือข่ายถ่ายทอดสัญญาณ)

> *"เชื่อมต่อระบบดาวที่ถูกตัดขาด ปลุกสถานีถ่ายทอดสัญญาณที่เงียบหาย และตัดสินว่าใครจะได้ถือครองเส้นทางสายใหม่"*

| ระยะ | เป้าหมายหลักและเส้นทางที่ต้องผ่าน | เงื่อนไขผ่าน (Concrete Mechanics) |
|---|---|---|
| **Act 1: Echoes in the Cradle** | ถอดรหัสเบาะแสจากสัญญาณอ่อนใน `GBZB-575` หาต้นตอของ Relay ที่เงียบไป | ติดตั้ง `Basic Scanner Mk.I`, ส่ง `Signal Report` (`45 Cr`), ติดตามคลื่นไปยังจุด Node ชายขอบใน High-Sec |
| **Act 2: Crossing the Void to Z-10** | ขยายระยะเดินทางข้าม `53.27` map units สู่ Low-Sec `TNWZ-441` (`Outpost Z-10`) และ `FBQZ-441` | กู้ข้อมูล Relay Black-Box ในเขต `S_g <= -0.4`, ใช้ `Sensor Core` / `Relay Artifacts` สร้าง **Subspace Relay Transponder** |
| **Act 3: The Silent Backbone** | เชื่อม Relay Hub ทั้ง 3 วงโคจร (`High-Sec -> Low-Sec -> Null-Sec`) ท่ามกลางแรงกดดันจากฝ่ายต่างๆ | ติดตั้งและจูนความถี่ Relay Node ใน Null-Sec (`S_g <= -0.5`) พร้อมคุม `Signature` หรือฝ่าแนวป้องกัน |
| **Finale & Ending State** | **เลือกฝ่ายผู้รับสิทธิ์เส้นทาง** (ตาม `GameplayDesign.md`: การเปิดเส้นทางเปลี่ยนคนที่ติดต่อผู้เล่นช่วงท้าย):<br>1) **Free Frontier Pact** (เปิดเสรีให้ Outpost เล็กๆ อย่าง Z-10 เติบโต)<br>2) **Core Syndicate Grid** (รวมศูนย์การค้าและ Security กลับ High-Sec)<br>3) **Black-Sky Autonomy** (เก็บเป็นเส้นทางลับเฉพาะนักบินอิสระ) | ผลักดันเส้นทางค้า/ความมั่นคงทั่วภาคส่วนเปลี่ยนถาวร, ปลดล็อก Legacy Blueprint **`Architect's Quantum Relay`**, เปิดสู่ **`Open Cap`** |

### 4.2 Charter #2: The Meridian Mogul (เจ้าสัวการค้าและเจ้าแห่ง Arbitrage)

> *"เปลี่ยนทุกความขาดแคลนให้เป็นกำไร ปลุก Outpost ที่กำลังจะตายให้กลายเป็นศูนย์กลางการค้าของกาแล็กซี"*

| ระยะ | เป้าหมายหลักและเส้นทางที่ต้องผ่าน | เงื่อนไขผ่าน (Concrete Mechanics) |
|---|---|---|
| **Act 1: Breaking the 70-Credit Ceiling** | ก้าวพ้นงานขนส่งในระบบ `GBZB-575` สู่การเก็งกำไรข้ามระบบด้วยตัวเอง | ทำกำไรจาก Uncontracted Arbitrage สะสมครบ **`2,500 Cr`** และขยาย `CargoCap` / ติดตั้งระบบขับเคลื่อนข้ามระบบ |
| **Act 2: Supply-Chain Awakening** | พลิกฟื้นเศรษฐกิจของสถานีขนาดเล็กใน Frontier (`Size = 1`) เช่น `Outpost Z-10` | ทำ **Supply-Chain Awakening** สำเร็จอย่างน้อย **`2` สถานี** (ยกระดับ `SupplyHealth >= 1.35` ต่อเนื่อง) และปลดล็อก Shadow Brokerage |
| **Act 3: The Tri-Zone Trade Triangle** | สร้างวงจรค้าขายความเสี่ยงสูงเชื่อมต่อ `GBZB-575` (`Tech=1, 6 MiningSites`) <-> `TNWZ-441` (`S_g=-0.4`) <-> `FBQZ-441` (`Tech=7, 1 MiningSite`) | ส่งมอบสินค้า High-Tier ที่ผ่าน **Purity Overcap ($\pi \ge 1.40$)** หรือ **Cargo Overcap ($\rho_{\text{cargo}} \ge 1.30$)** สำเร็จครบตามโควตาโดยไม่ล้มละลาย |
| **Finale & Ending State** | **The Golden Ledger Clear:** Net Worth สะสม $\ge 50,000\text{ Cr}$ + เส้นทาง Trade Triangle เสถียร + ถือครองสิทธิพิเศษลด $\tau_s$ ข้ามเขต | ชื่อผู้เล่นจารึกเป็น **Meridian Trade Patron**, ได้รับ **`Mogul's Sovereign Tariff Seal`** (ลดภาษีท่าทุกแห่งถาวร), เปิดสู่ **`Open Cap`** |

### 4.3 Charter #3: The Abyssal Cartographer (นักสำรวจรอยร้าวและซากโบราณ)

> *"ไปในที่ที่ไม่มีแผนที่นำทาง สดับฟังความเงียบของอวกาศลึก และบันทึกความลับที่หายไปจากประวัติศาสตร์"*

| ระยะ | เป้าหมายหลักและเส้นทางที่ต้องผ่าน | เงื่อนไขผ่าน (Concrete Mechanics) |
|---|---|---|
| **Act 1: Beyond the Beacons** | อัปเกรดระบบสแกนและการพรางตัวเพื่อสำรวจนอกแนวโคจรสถานี | สแกนวัตถุ/ซากนอกเส้นทางหลักครบ **`10` แห่ง** และทำ **Cold-Drift Stealth** ผ่านด่านตรวจจับสำเร็จ |
| **Act 2: Triangulating the Ghosts** | ตามล่าจุด **Ghost Relay Resonance** ในระบบดาวที่ Seed กำหนด | ค้นพบ **Ghost Relay** ด้วยการทำ Silent Orbit Resonance ครบ **`3` ระบบดาว** (รวมเขต Low-Sec / Null-Sec) |
| **Act 3: Deep-Anomaly Survey** | บุกเข้าไปสแกนความผิดปกติกลาง Null-Sec (`S_g <= -0.6`) และโซน Star-Corona | ส่งมอบ **`Abyssal Anomaly Atlas`** (ชุดข้อมูลสแกนครบ 4 ระดับความเสี่ยง + วัตถุดิบ `Solar-Tempered` หรือ `Relay Artifacts`) |
| **Finale & Ending State** | **The Uncharted Starlight Clear:** แผนที่ Anomaly ของภาคส่วนสมบูรณ์, เปิดเผยเส้นทางลัดลับใน `GalaxyMap` | ได้รับ **`Cartographer's Phase Lens`** (เพิ่ม `SensorRange` และ `ScanBandwidth` ขั้นสุด), เปิดสู่ **`Open Cap`** |

### 4.4 Charter #4: The Sovereign Outfitter (ช่างใหญ่ผู้ปลดล็อกขีดจำกัดยานและ Overcap)

> *"ตัวเลขบนสเปกชีตเป็นเพียงคำแนะนำของโรงงาน วิศวกรที่แท้จริงสร้างยานที่เหนือกว่าขีดจำกัดของมันเอง"*

| ระยะ | เป้าหมายหลักและเส้นทางที่ต้องผ่าน | เงื่อนไขผ่าน (Concrete Mechanics) |
|---|---|---|
| **Act 1: Mastering the Mass & Heat Curve** | ปรับแต่งยานด้วยโมดูลที่ประกอบเองและเรียนรู้การคุม $\mu$ กับ $\dot{H}$ | คราฟต์โมดูลเองอย่างน้อย **`4` ชิ้น** (ไม่ใช่ซื้อสำเร็จรูป) และทำ **Star-Corona Skimming** รอดชีวิตกลับมาเทียบท่า |
| **Act 2: Purity & Reverse-Engineering** | ก้าวข้ามขีดจำกัดวัตถุดิบพื้นฐาน 100% ด้วย Purity Overcap และสูตรทดลอง | ค้นพบ **Prototype Blueprint** ด้วย Reverse-Engineering อย่างน้อย **`2` แบบ** และกลั่นวัตถุดิบถึง **$\pi \ge 1.75$** |
| **Act 3: The Limit-Breaker Proving Ground** | ประกอบยาน Masterwork แล้วนำออกไปทดสอบขีดจำกัด Overcap ระดับสูงสุดของ Mid-game | รอดชีวิตจาก **Sustained Overcap Trial ($\rho = 1.50$)** นานต่อเนื่องใน Null-Sec (`FBQZ-441` หรือเทียบเท่า) พร้อมทำภารกิจ/ต่อสู้/หลบหนีสำเร็จโดย Hull ไม่แตก |
| **Finale & Ending State** | **The Unbound Frame Clear:** ประกอบ **`Limit-Breaker Reactor Core`** ($\pi \ge 1.85$) สำเร็จ | ปลดล็อก Safety Governor ของยานทั้งหมดอย่างเป็นทางการ, ได้รับ **`Sovereign Prototype License`**, เปิดสู่ **`Open Cap`** |

---

## 5. โหมดเล่นต่อไร้ขีดจำกัด: `Open Cap` End-Game & Post-Victory Rules

เพื่อตอบโจทย์ **"มีเป้าหมายที่ชัดเจนและจบได้ แต่ยังเล่นต่อแบบไร้ขีดจำกัดได้"** ระบบ `Open Cap` ถูกออกแบบให้เป็นเฟส **Post-Victory Sandbox & Limit-Break** ในเซฟเดิม

### 5.1 สองเส้นทางสู่การปลดล็อก `Open Cap`

1. **Standard Victory Unlock (เส้นทางปกติ):**
   - เมื่อเคลียร์ **Ambition Charter สายใดก็ได้ครบ 1 สาย** เกมจะแสดงฉากสรุปผล (Ending Epilogue & World Impact) และ End Credits
   - หลังจบเครดิต ผู้เล่นเลือก **"Continue in Open Cap"** เพื่อกลับเข้าสู่จักรวาลเดิมพร้อมสถานะโลกที่เปลี่ยนไปจาก Charter นั้น และสามารถรับ Charter อีก 3 สายที่เหลือมาเล่นต่อได้ทั้งหมด
2. **Early Open Cap Unlock (เส้นทางลัดสำหรับสายเล่นนอกกรอบ):**
   - ผู้เล่นที่ไม่ต้องการรอจบเนื้อเรื่องสามารถ "แฮ็กปลดล็อกตัวจำกัดกำลังของยาน" ได้เองกลางเกม หากผ่านเงื่อนไขทางเทคนิค 3 ข้อพร้อมกัน:
     1) กลั่น/ครอบครองชิ้นส่วนหลักระดับ **`Purity` $\pi \ge 1.85$**
     2) ติดตั้ง Prototype Blueprint จาก Reverse-Engineering อย่างน้อย `1` ชิ้น
     3) ผ่านบททดสอบ **Thermal & Cargo Overcap ($\rho = 1.50$)** ในเขต Null-Sec (`S_g <= -0.5`) แล้วเทียบท่าสำเร็จ
   - เมื่อทำครบ เวิร์กช็อปจะปรากฏตัวเลือก **`[OVERRIDE SAFETY GOVERNOR -> ENTER OPEN CAP]`** พร้อมคำเตือนชัดเจนว่าความร้อนและความเสี่ยงจะทวีคูณแบบ Exponential

### 5.2 กติกาที่เปลี่ยนแปลงเมื่อเข้าสู่โหมด `Open Cap`

| ระบบ | กติกาใน Main Game (Tier 0 – Act 3) | กติกาใน `Open Cap` Mode (Post-Victory / Unbound) |
|---|---|---|
| **Open Cap Ceiling ($\rho$)** | ถูกล็อกเพดานที่ **$\rho \le 1.50$** ($\Delta\rho \le 0.50$, สูงสุด $G_{\text{overcap}} \approx 1.4308\times$) และ `MaxJumpRange` ฐาน `35.0` | ปลดเพดานเป็น **$\rho \in (1.0, 2.50+]$** แบบ Dynamic Scaling:<br>• ที่ $\rho = 2.00$ ($\Delta\rho = 1.00$): $G_{\text{overcap}} = 1.750\times$, $\dot{H}_{\text{overcap}} = 10.0232 \cdot \dot{H}_{\text{base}}$, $\text{SigMult} = 3.500\times$<br>• ที่ $\rho = 2.50$ ($\Delta\rho = 1.50$): $G_{\text{overcap}} = 2.0374\times$, $\dot{H}_{\text{overcap}} = 35.5982 \cdot \dot{H}_{\text{base}}$, $\text{SigMult} = 6.625\times$<br>• ผสาน High-Tier Nav Rig ดัน $R_{\text{jump,eff}} \ge 65.0$ (`68.90+` map units) เชื่อมถึง **`1,000/1,000` ระบบ (`100%`)** และกระโดดตรง 1 Hop (`53.27`) ไป `Z-10` ได้ทันที |
| **ขอบเขตกาแล็กซี (`galaxies.json`)** | เน้นกลุ่มแกนกลาง–ชายขอบรอบ `GBZB-575` (`D ~ 15–100` map units) | เปิดเส้นทาง **Deep-Rim Expeditions** ครอบคลุมทั้ง **`1,000` ระบบดาว** (`X, Y ∈ [-500, +500]`, ระยะ `D` สูงถึง `~700+` map units) ต้องวางแผน Multi-Hop Refueling, Star-Corona Skim และปลุก Outpost ระหว่างทางเป็น Forward Base |
| **Prestige & Legacy Blueprints** | มีเฉพาะ Blueprint มาตรฐานและ Prototype จากการผสม | Charter ที่จบแล้วแต่ละสายมอบ **Legacy Blueprint** ระดับสูงสุด (เช่น `Architect's Quantum Relay`, `Mogul's Tariff Seal`, `Cartographer's Phase Lens`, `Sovereign Reactor Core`) ที่ใช้ร่วมกับ Purity $\pi \to 2.0$ เพื่อคุมความร้อนระดับ $\rho > 2.0$ ได้ |
| **Dynamic Threats & Apex Markets** | เหตุการณ์ระดับสถานี และ AI ลาดตระเวนมาตรฐาน | เพิ่ม **Sector-Wide Market Shocks** ($E_{\text{event}}(g, t)$ ผันผวนแรงขึ้นเปิด Arbitrage ระดับหมื่น/แสนเครดิต), สัญญา Tier 3+ และ **Apex Null-Sec Interceptors** ที่ตรวจจับคลื่น $\text{SigMult} \ge 3.5\times$ ข้ามโซนได้ (บังคับให้ผู้เล่นสลับใช้ `Cold-Drift` กับ `Burst Overcap` อย่างมีชั้นเชิง) |
| **Infinite Mastery Goals** | จบที่ Finale ของ Charter | เพิ่ม **Open Cap Milestones** แบบไม่มีทางตัน (เช่น ปลุกเศรษฐกิจ Outpost ครบ 10 แห่งใน 4 มุมกาแล็กซี, ทำความเร็วยานเหนือ Soft-Cap โดยไม่เกิด Meltdown, เก็บ Atlas ครบทุก Region) |

---

## 6. ตารางสรุป State & Telemetry Hooks สำหรับเอกสาร `04` (Integration Contract)

เพื่อให้ `04_Technical_Parameters_And_UI_Flow.md` แมปตัวแปรลง `AstralDeep.Data`, `AstralDeep.Ships` และ `AstralDeep.Core` ได้ทันทีโดยไม่ละเมิดขอบเขต `.asmdef` ระหว่าง `GalaxyMap` และ `SystemView` ระบบ Loop, Discovery และ Charter ใช้ State Hooks ดังนี้:

| กลุ่มข้อมูล | Field / State Key ที่ต้องบันทึกใน Save State | ตำแหน่งที่อัปเดต (Assembly Scope) | เงื่อนไข UI (`DESIGN.md` Compliant) |
|---|---|---|---|
| **Ambition Charter State** | `ActiveCharterId`, `CharterAct[0..3]`, `CharterProgressCounters`, `CompletedChartersMask`, `FinaleChoiceId` | `AstralDeep.Data` (อ่าน/เขียนผ่าน Station Terminal ใน `SystemView`) | แสดงในหน้าต่างสถานี (แท็บ Charter/Log) เท่านั้น ไม่ขึ้นบน HUD ระหว่างบิน |
| **Untaught Discovery Flags** | `DiscoveredSystemsMask`, `ShadowBrokerUnlocked`, `KnownPrototypeRecipes[]`, `AwakenedStationDeltas[]` (เฉพาะสถานีที่เปลี่ยนจริง) | `AstralDeep.Data` + ตรวจเงื่อนไขแบบ Deterministic จาก `GalaxyData.Seed` และเหตุการณ์บินใน `SystemView` | **ห้ามแจ้งเตือนล่วงหน้า** แสดงผลเฉพาะตอน "ทริกเกอร์สำเร็จแล้ว" เป็น Log Toast สั้นๆ สี `#8B6CFF` |
| **Flight Telemetry Triggers** | `StealthCoastTimer`, `OrbitResonanceTimer`, `CoronaSkimTimer`, `MaxSustainedOvercapRho`, `OvercapTrialTimer` | `AstralDeep.Ships` / `AstralDeep.SystemView` | ใช้เฉพาะตัวเลข/แถบ Contextual ข้างยานหรือเป้าหมายเมื่อเข้าโซนวิกฤต (Heat สี `#E07A6A`) |
| **Auto-Route & Coordinate Nav** | `ActiveRouteState`, `SavedRouteSlots[5]`, `AutopilotEnabled`, `UnchartedCoordBookmarks[]` | `AstralDeep.Data` (`NavGraphPathfinder`) -> `Core` (`AdvanceRouteHop`) -> `SystemView` (`RouteStripHud`, `AutopilotController`) | แสดง Route Strip ซ้ายบน + Outgoing Bracket `#8B6CFF`, `[J]` Chain-Jump และ `[V]` Autopilot โดยไม่ต้องสลับกลับ `GalaxyMap` |
| **`Open Cap` State** | `IsOpenCapUnlocked`, `OpenCapUnlockSource` (`CharterVictory` / `EarlyOverride`), `MaxAllowedOvercapRatio` (`1.50` -> `2.50+`) | `AstralDeep.Data` & `AstralDeep.Ships` | ปลดแถบ Overcap Meter ส่วนขยาย `150% -> 250%+` ใน Ship & Station UI |

---

*เอกสารนี้สอดคล้องกับ `Docs/GameplayDesign.md`, `Docs/Architecture.md`, `Assets/AstralDeep/Ships/Scripts/ShipStats.cs`, `Assets/AstralDeep/Data/Scripts/GalaxyData.cs`, `StationData.cs` และข้อมูล `galaxies.json` ทุกประการ*
