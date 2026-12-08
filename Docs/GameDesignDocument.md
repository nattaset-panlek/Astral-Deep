# Astral Deep RENEW — Master Game Design Document (GDD)

> **แพลตฟอร์ม:** PC (`1920×1080`, 16:9) · เมาส์และคีย์บอร์ด · เล่นคนเดียวออฟไลน์  
> **เอนจิน & สถาปัตยกรรม:** Unity C# (`.asmdef` Modular Architecture) · Deterministic Seeded Universe (`1,000` ระบบดาว, `2,358` สถานี)  
> **สถานะเอกสาร:** Master GDD Synthesis — รวมเนื้อหาที่ตรวจสอบความถูกต้องตรงกันแล้วทั้ง 5 เล่ม (`01`–`05`) + แผนงานพัฒนา (`tasks.md`)  
> **เอกสารหลักและข้อกำหนดของโค้ดเบส (Read-Only Anchor):** [GameplayDesign.md](GameplayDesign.md) · [Architecture.md](Architecture.md) · [CodingStandards.md](CodingStandards.md) · [tasks.md](../tasks.md) · [UI DESIGN.md](../Design/UI/DESIGN.md) · [UI BRIEF.md](../Design/UI/BRIEF.md)

---

## สารบัญเอกสารชุด GDD (Navigation Index)

| เอกสาร | ขอบเขตเนื้อหาหลัก |
|---|---|
| **[01 — Attributes, Bidirectional Formulas & Overcap](GDD/01_Attributes_Formulas_And_Overcap.md)** | พจนานุกรมพารามิเตอร์ยาน (`ShipStats.cs` + Reactor/Thermal/Stealth/Pilot), สมการแปลงค่าไปมาได้, Power Allocation Matrix, Soft-Caps, Ship/Cargo/Purity Overcap และตารางคำนวณจริง 5 สภาพยาน |
| **[02 — Economy, Arbitrage & Multi-Path Resources](GDD/02_Economy_Arbitrage_And_Resources.md)** | ระบบทรัพยากร 5 ตระกูล × 4 Tier (20 ชนิด × 4+ ทางเลือก), Procedural Pricing Engine จาก `galaxies.json`, Saturation & Mean Reversion, กรณีศึกษาจริง `A → Z-10 → FBQZ-441` และ Feel-Good Money Flow |
| **[03 — Core Loops, Challenge, Discovery & Charters](GDD/03_CoreLoops_Goals_And_Discovery.md)** | Compulsion Loops 3 ระดับ (Micro/Meso/Macro), Out-of-the-Box Challenge & Anti-Softlock, 6 Untaught Discovery Rewards, 4 Selectable Ambition Charters (จบได้จริง) และโหมดเล่นต่อไร้ขีดจำกัด `Open Cap` |
| **[04 — Technical Parameters & UI/UX Flow](GDD/04_Technical_Parameters_And_UI_Flow.md)** | การแมปลง `.asmdef` (`AstralDeep.*`), Schema ข้อมูล 6 ตัวหลัก, State Machine เกมเพลย์, Deterministic Seed + Delta-Only Save, **EVE-Style Auto-Route & Coordinate Plotter**, และสเปก Contextual HUD / Floating Windows ตาม `DESIGN.md` |
| **[05 — Runtime World Sim & Modular Architecture](GDD/05_Runtime_World_Sim_And_Modular_Architecture.md)** | สถาปัตยกรรม Pull-Based Core Data (`PlayerRuntimeData` + `RuntimeWorldData`), **3-Tier Active/Warm/Cold Simulation**, กฎไม่แก้ข้ามสคริปต์ และแนวทางแบ่งพัฒนาแบบสลับลำดับได้ |
| **[Master Task Board (`tasks.md`)](../tasks.md)** | แผนการพัฒนาทีละระบบ (`SYS-M` Movement ก่อน → `SYS-0` Data Spine → Pluggable `SYS-A..F`), จุดเชื่อมข้อมูล, Checklist 6 สถานะ และ **กฎบันทึกเวลาการทำงานของ AI/Agent** |

---

## 1. วิสัยทัศน์หลักและคำตอบต่อ 8 เสาหลักการออกแบบ

*Astral Deep RENEW* คือเกมจำลองชีวิตนักบินอวกาศและนักค้า/นักสำรวจที่เปลี่ยนโครงสร้างขับเคลื่อนด้วยฟิสิกส์และเศรษฐกิจจริง ให้ผู้เล่นรู้สึกถึง **การตัดสินใจที่มีความหมาย (Risk-Calculated Agency)** ตั้งแต่ 20 นาทีแรกจนถึงชั่วโมงที่ 12+ ใน `Open Cap`:

| เสาหลักของเกม | กลไกแกนกลางที่รองรับใน GDD |
|---|---|
| **1. พารามิเตอร์ลึกและแปลงค่าไปมาได้** | มวลรวม $M_{\text{total}}$ แปลงเป็น Mass Ratio $\mu$ ที่คุมทั้งอัตราเร่ง $a_{\text{eff}}$, อัตราเลี้ยว $\omega_{\text{eff}}$, รัศมีวงโคจร $R_{\text{orbit,min}}$, เวลา Warp Spool และเชื้อเพลิงวาร์ป $F_{\text{warp}}$ พร้อม **Power Allocation Matrix** โยกกำลังข้าม Thruster / Sensor / Cooling แบบ Real-time |
| **2. Feel-Good Money Flow** | ทุกธุรกรรมแยก Breakdown แบบ Tabular (`Base + Arbitrage + Purity − Tax = Net`), ติด Badge `ARBITRAGE ×4.33`, เตือนผลกระทบสูตรก่อนขาย (Recipe Impact Preview), และสร้างจังหวะ **Tension → Relief → Euphoria** เมื่อรอดเข้าท่าสำเร็จ |
| **3. ท้าทายเมื่อเริ่มเล่นนอกกรอบ** | การทิ้งงานบอร์ดแล้วบรรทุก `Cargo Overcap` ($\rho \le 1.50$) วิ่งข้ามเขต Low/Null-Sec แลกมาด้วยน้ำหนักถ่วง $\times 1.6$, Warp Spool ยาวขึ้น, แรงเครียด High-G, และ $\text{SigMult}$ พุ่ง พร้อมตาข่าย **Anti-Softlock 4 ชั้น** ไม่ให้เซฟพัง |
| **4. รางวัลจากการค้นพบเอง (ไร้ Tutorial ชี้)** | **6 Untaught Systemic Discoveries** ที่เกิดจากกฎฟิสิกส์และตลาดจริง (เช่น Arbitrage `A → Z-10` เปิด Shadow Broker, Cold-Drift Stealth, Ghost Relay Orbit Resonance, Purity Reverse-Engineering, Star-Corona Skim, Supply-Chain Awakening) |
| **5. ทรัพยากรทางเลือกเยอะ (Multi-Path)** | ทรัพยากร **5 ตระกูล × 4 Tier (20 ชนิด)** ทุกชิ้นใช้งานได้ **4+ ทาง** (ขายทันที / ขน Arbitrage / กลั่น Overcap Purity $\pi$ / คราฟต์โมดูล / ฉีดบัฟหรือป้อน Outpost) |
| **6. เป้าหมายชัดเจน จบได้ แต่เล่นต่อแบบ `Open Cap`** | **4 Ambition Charters** (`Relay Architect`, `Meridian Mogul`, `Abyssal Cartographer`, `Sovereign Outfitter`) มี Act 1–3 + Finale + End Credits จบได้จริง แล้วเล่นต่อในเซฟเดิมด้วยโหมด **`Open Cap`** |
| **7. ระบบ `Overcap` ทั้งยานและทรัพยากร** | **Ship Overcap** (Reactor/Engine/Module/Cargo) ช่วง Mid-game `100%–150%` ปลดล็อกเป็น `250%+` ใน `Open Cap` ควบคู่กับ **Resource Purity Overcap** ($\pi \in [1.0, 2.0]$) ที่คูณทั้ง Stat คราฟต์และราคาขาย |
| **8. Compulsion Loop ที่ติดและไม่ซ้ำซาก** | วงจร 3 ระดับ (**Micro** 30s–3m, **Meso** 10–25m, **Macro** 2–12h) ผสาน **Sawtooth Tension Curve** และ Anti-Boredom Valves (Market Saturation, Mean Reversion, Role Fluidity) |

---

## 2. ข้อมูลอ้างอิงโลกจริง (`galaxies.json`) และ Tier 0 Prologue Baseline

### 2.1 ระบบดาวแกนหลักจาก `galaxies.json` (`1,000` ระบบดาว, `2,358` สถานี)

ขอบเขตกาแล็กซีใน [GalaxyData.cs](../Assets/AstralDeep/Data/Scripts/GalaxyData.cs): `X ∈ [-504.58, 499.19]`, `Y ∈ [-499.99, 503.74]`, `Z (Height) ∈ [-29.95, 29.99]`, `SecurityLevel` $S_g \in [-1.0, +1.0]$ (High-Sec $[+0.5, +1.0]$, Mid-Sec $(0.0, +0.5)$, Low-Sec $[-0.5, 0.0]$, Null-Sec $[-1.0, -0.5)$), `Size` $Z_s \in [1, 3]$, `Technology` $T_s \in [1, 9]$, `Factions` $F_s \in [1, 4]$:

| ระบบดาวอ้างอิง | Index | พิกัด `(X, Y, Z)` | $S_g$ | ลักษณะเด่น & สถานีอ้างอิง | ระยะ 3D จาก A ($D_{AB}$) |
|---|---|---|---|---|---|
| **`GBZB-575` (Origin)** | `0` | `(8.83, -4.69, 20.88)` | `+0.8` (High-Sec) | `6 MiningSites`, Planet 3 (`Gas, LifeRate=0.9`)<br>• **Station A — Lantern Dock (ท่าโคมไฟ):** `Size=3, Fac=4, Tech=1`<br>• **Station B — Rimside Dock (ท่าริมวง):** `Size=3, Fac=1, Tech=2` | `0.00` (จุดเริ่มต้น) |
| **`FBQZ-441` (Null-Tech)** | `2` | `(4.16, 9.09, 20.47)` | `-0.6` (Null-Sec) | `1 MiningSite` *(ขาดแคลนแร่ดิบ)*, Planet 4 (`None, LifeRate=0.8, OnGround=true`)<br>• **Station 0:** `Size=3, Fac=3, Tech=7` | `14.56` map units |
| **`TNWZ-441` (Sector Z-10)** | `10` | `(-4.50, 14.31, -27.07)` | `-0.4` (Low-Sec) | `4 MiningSites`, Planet 3 (`None, LifeRate=0.4, OnGround=true`)<br>• **Outpost Z-10 (สถานีชายขอบ Z-10):** `Planet 3 Station 1` (`Size=1, Fac=2, Tech=3`) | `53.27` map units |

### 2.2 Tier 0 Prologue & `StandardShip` Baseline

ยึดค่าเริ่มต้นจาก [GameplayDesign.md](GameplayDesign.md) และ [ShipStats.cs](../Assets/AstralDeep/Ships/Scripts/ShipStats.cs) 100%:

- **เศรษฐกิจเริ่มต้น (`GBZB-575`):** `StartingCredits = 40 Cr`, สัญญาขนส่ง `A ↔ B = +70 Cr` (`1 Contract Slot`), `Scrap Metal = 10 Cr` (`1 cargo`), `Sensor Core = 40 Cr` (`1 cargo`), `Signal Report = 45 Cr` (`0 cargo`, เก็บใน `Data Buffer Slots`), **`Basic Scanner Mk.I`** = ซื้อ `180 Cr` หรือประกอบ `100 Cr + 2 Scrap Metal + 1 Sensor Core` (พบเบาะแสสถานีถ่ายทอดสัญญาณที่เงียบหาย)
- **`StandardShip` Attributes (`1 Unity unit = 1 metre`):**
  - จาก [ShipStats.cs](../Assets/AstralDeep/Ships/Scripts/ShipStats.cs): `MaxSpeed = 300 m/s`, `Acceleration = 30 m/s²`, `TurnRate = 20 deg/s`, `MaxOrderRadius = 10 km`, `OrbitRadius = 1,000 m` (rebalance สเกลจริง ดู [Implement_SystemScaleAndWarp.md §13–14](Implement_SystemScaleAndWarp.md))
  - ส่วนขยายตัวถัง/ระบบ: `DryMass = 100 t`, `CargoCap = 3 Units` (`5 t/unit` nominal) + `1 Contract Slot` + `5 Data Buffer Slots (0 t)`, `ReactorOutput = 100 MW`, `ThermalCap = 100 HU`, `CoolingRate = 6 HU/s`, `BaseSignature = 25 m`, `WarpFuelCap = 100 Cells` (`F_base = 1.0 Cells/map unit`), **`MaxJumpRange = 35.0 map units`** (`ShipStats._maxJumpRange = 35f`)

---

## 3. แกนสมการคณิตศาสตร์และสมดุลยาน (Canonical Formulas & Worked Numbers)

### 3.1 ชุดสมการหลักที่ใช้ตรงกันทั้ง 4 เล่ม

- **Mass & Flight Conversion:**
  $$M_{\text{total}} = M_{\text{dry}} + M_{\text{modules}} + M_{\text{cargo,eff}}, \qquad \mu = \frac{M_{\text{dry}}}{M_{\text{total}}}$$
  $$a_{\text{eff}} = a_{\text{base}} \cdot \mu^{0.85} \cdot (1 + \beta_{\text{thrust}}), \qquad \omega_{\text{eff}} = \omega_{\text{base}} \cdot \mu^{0.70} \cdot (1 + \beta_{\text{rcs}}), \qquad R_{\text{orbit,min}} = \max\!\left(R_{\text{orbit,base}},\; 1.2\,\frac{v}{\omega_{\text{eff,rad}}}\right)$$
  *(หมายเหตุ: ในโค้ด [Ship.cs](../Assets/AstralDeep/Ships/Scripts/Ship.cs) ปัจจุบันใช้ `TurnRadius = CurrentSpeed / (TurnRate * Mathf.Deg2Rad)` และ `OrbitRadius = Mathf.Max(_stats.OrbitRadius, TurnRadius * 1.2f)` ตรงกับสูตรข้างต้น ยานที่ต้องการวนแคบสุดต้องลดความเร็วลงสู่ $v_{\text{safe}} \le R_{\text{orbit,base}} \cdot \omega_{\text{eff,rad}} / 1.2$ เมื่อเข้า Orbit)*
- **Unified Overcap Curve** ($\rho = \text{Current} / \text{Cap}$, $\Delta\rho = \max(0, \rho - 1.0)$; Normal $\rho \le 1.0$, Mid-game $1.0 < \rho \le 1.50$, `Open Cap` $2.50+$):
  $$G_{\text{overcap}}(\Delta\rho) = 1 + 0.75 \cdot (\Delta\rho)^{0.80}, \qquad \dot{H}_{\text{overcap}}(\Delta\rho) = H_{\text{base}} \cdot \left(e^{2.4 \cdot \Delta\rho} - 1\right), \qquad \text{SigMult}(\Delta\rho) = 1 + 2.5 \cdot (\Delta\rho)^2$$
- **Cargo Overcap ($1.0 < \rho_{\text{cargo}} \le 1.50$, Open Cap $2.50$):** น้ำหนักส่วนเกินคูณ $\times 1.6$ ($8\ \text{t/unit}$), `Warp Spool Time` คูณ $\times (1 + 1.8 \cdot \Delta\rho_{\text{cargo}})$, และตรวจ `Hull Stress` ในโค้ง High-G
- **Resource Purity Overcap ($\pi \in [1.0, 2.0]$):** โบนัส Stat ของอุปกรณ์ที่คราฟต์ $\times (1 + 0.6(\pi - 1))$, มูลค่าขาย $\times \pi^{1.35}$ (การกลั่นใช้ $\text{InputQty}(\pi) = \lceil 2\pi \rceil$ และ $\text{CraftFee}(\pi) = \text{Fee}_{\text{std}} \cdot \pi^2$ เพื่อกันปั๊มเงินในท่าเดียว)
- **Galactic Jump, EVE-Style Multi-Hop Auto-Route & Dynamic Station Pricing:**
  $$D_{AB} = \sqrt{(X_B - X_A)^2 + (Y_B - Y_A)^2 + (Z_B - Z_A)^2}, \qquad R_{\text{jump,eff}} = R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}})$$
  $$F_{\text{warp}} = F_{\text{base}} \cdot D_{AB} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}}, \qquad F_{\text{route}} = \sum_{k=1}^{N_{\text{hops}}} F_{\text{base}} \cdot D_{u_{k-1}, u_k} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}} \cdot \eta_{\text{route}}(u_{k-1}, u_k)$$
  **Edge Weight 3 โปรไฟล์** (เชื่อมต่อเฉพาะคู่ระบบที่ $D_{uv} \le R_{\text{jump,eff}}$): `Shortest` ($W_{uv} = D_{uv}$), `Prefer Safe` ($W_{uv} = D_{uv}(1 + 8.0 \cdot \max(0, 0.5 - S_v)^2)$), `Prefer Less Secure` ($W_{uv} = D_{uv}(1 + 6.0 \cdot \max(0, S_v - 0.2)^2)$)
  $$P(i, s, t) = P_{\text{base}}(i) \cdot A_{\text{prod}}(i, s) \cdot R_{\text{sec}}(i, S_g) \cdot \left(\frac{D_{\text{demand}}(i, s, t)}{S_{\text{supply}}(i, s, t)}\right)^{\gamma_i} \cdot E_{\text{event}}(g, t)$$
  $$R_{\text{sec}}(i, S_g) = 1 + \alpha_i \cdot \max(0,\; 0.8 - S_g), \qquad \text{BuyPrice} = P(i,s,t)(1 + \tau_s), \qquad \text{SellPrice} = P(i,s,t)(1 - \tau_s)$$

### 3.2 ตารางเปรียบเทียบสมรรถนะจริง 5 สภาพยาน (สรุปจาก [01](GDD/01_Attributes_Formulas_And_Overcap.md))

| พารามิเตอร์ | S1: Tier 0 เปล่า (`0/3`) | S2: เต็ม (`3/3`) | S3: Cargo Overcap (`4.5/3`, $\rho_c=1.5$) | S4: Reactor Overcap ($\rho_r=1.35$ + Boost) | S5: Open Cap Tier ($\rho_r=2.20$, $\eta=0.75$) |
|---|---|---|---|---|---|
| **$M_{\text{total}}$ (`t`) / $\mu$** | `100.00` / `1.0000` | `115.00` / `0.8696` | `127.00` *(raw 122.5)* / `0.7874` | `117.00` / `0.8547` | `205.00` / `0.7805` |
| **$a_{\text{eff}}$ (`m/s²`) / $\omega_{\text{eff}}$ (`°/s`)** | `30.00` / `20.00` | `26.64` / `18.14` | `24.48` / `16.92` | `34.75` / `20.82` | `63.55` / `28.93` |
| **$R_{\text{orbit,min}}$ (`m`) / $v_{\text{safe}}$** | `1031.3` / `290.9 m/s` | `1137.3` / `263.8 m/s` | `1219.2` / `246.1 m/s` | `1151.1` / `302.8 m/s` | `1499.3` / `505.0 m/s` |
| **$G_{\text{overcap}}$ / $\dot{H}_{\text{overcap}}$** | `1.0000x` / `0.00 HU/s` | `1.0000x` / `0.00 HU/s` | `1.0000x` / `0.00 HU/s` | `1.3238x` / `5.92 HU/s` | `1.8678x` / `134.51 HU/s` |
| **$\text{SigMult}$ / `Warp Spool`** | `1.0000x` / `4.00 s` | `1.0000x` / `4.20 s` | `1.0000x` / `8.26 s` (`1.90x`) | `1.3063x` / `3.78 s` | `4.6000x` / `3.40 s` |
| **$R_{\text{jump,eff}}$ (`map units`)** | **`35.00`** *(454/1,000)* | **`32.64`** | **`31.06`** *(Re-plot 3-Hop)* | **`36.02`** | **`69.07`** *(1,000/1,000!)* |
| **Route ไป `Z-10` (`Shortest` / `Safe`)** | `2 Hops (55.14)` / `4 (78.28)` | `2 Hops (55.14)` / `4 (78.28)` | **`3 Hops (67.82)`** / `4 (78.28)` | `2 Hops (55.14)` / `4 (78.28)` | `1 Hop ตรง` (`53.27`) |
| **$F_{\text{route}}$ (`Shortest` / `Prefer Safe`)** | `55.14` / `78.28 Cells` | `60.38` / `85.72 Cells` | **`79.22`** / `91.44 Cells` | `61.06` / `86.69 Cells` | **`46.94 Cells`** *(1-Hop)* |
| **$F_{\text{warp}}$ Direct `Z-10` (`53.27`) / `FBQZ` (`14.56`)** | `53.27` *(ต้อง R≥54)* / `14.56` | `58.34` *(ต้อง R≥54)* / `15.94` | `62.23` *(ต้อง R≥54)* / `17.00` | `59.00` *(ต้อง R≥54)* / `16.12` | `46.94` *(ถึงจริง)* / `12.82` |

*(รายละเอียด Power Allocation Matrix 3 บัส `Thruster / Sensor / Cooling` และตาราง Soft-Caps ทั้ง 5 ค่า ดูใน [01_Attributes_Formulas_And_Overcap.md](GDD/01_Attributes_Formulas_And_Overcap.md#24-real-time-power-allocation-matrix-เมทริกซ์ผันพลังงาน-3-บัส))*

---

## 4. ระบบเศรษฐกิจ ทรัพยากร 4+ ทางเลือก และ Feel-Good Money Flow

### 4.1 ระบบนิเวศทรัพยากร 5 ตระกูล × 4 Tier (20 ชนิด)

ทุกตระกูลเชื่อมตรงกับ Attributes ใน `galaxies.json` และทุกชิ้นมีทางเลือกอย่างน้อย 4 ทาง (ขายสด / Arbitrage / กลั่น Purity $\pi$ / คราฟต์โมดูลหรือบัฟฉุกเฉิน / ส่งโครงการพัฒนาสถานีหรือเนื้อเรื่อง):

1. **`MAT` (Structural Alloys & Ores, $\gamma=0.60, \alpha=0.15$):** `Scrap Metal` (`10`) → `Refined Alloy Plate` (`38`) → `Titanium Composite` (`115`) → `Void-Forged Latticite` (`340`, `2u`)
2. **`GAS` (Gas & Fuel Isotopes, $\gamma=0.55, \alpha=0.25$):** `Compressed Cryo-Gas` (`16`) → `Stabilized Warp Cells` (`48`, เติมถังได้ `+100 Cells`) → `Deuterium-3 Plasma` (`145`) → `Aether-Helium Condensate` (`420`)
3. **`ELC` (Sensor & Quantum Electronics, $\gamma=0.45, \alpha=0.30$):** `Sensor Core` (`40`) → `Nav-Logic Circuit` (`95`) → `Quantum Transceiver` (`260`) → `Entangled Relay Matrix` (`720`)
4. **`BIO` (Bio-Life & Colony Supplies, $\gamma=0.50, \alpha=0.20$):** `Hydro-Ration Pack` (`18`) → `Cryo-Med Gel` (`55`) → `Bio-Dome Catalyst` (`165`) → `Xenobiotic Serum` (`480`)
5. **`ANO` (Anomaly & Relay Artifacts, $\gamma=0.50, \alpha=0.10$):** `Signal Report` (`45`, `0u`) → `Encrypted Blackbox` (`120`, `0u`) → `Resonant Shard` (`310`, `1u`) → `Precursor Relay Core` (`880`, `2u`)

### 4.2 เปรียบเทียบผลลัพธ์จริง: ในกรอบ vs Arbitrage นอกกรอบ vs Overcap (สรุปจาก [02](GDD/02_Economy_Arbitrage_And_Resources.md))

| กรณีศึกษา | เส้นทางและกลยุทธ์ | กำไรสุทธิรวม | กำไรเฉลี่ย / เที่ยว | อัตราเปรียบเทียบ |
|---|---|---|---|---|
| **(ก) วิ่งตามกรอบ (`3` เที่ยว)** | สัญญา `A ↔ B` ใน `GBZB-575` (`3 × +70 Cr`) | **`+210.00 Cr`** | `+70.00 Cr` | `1.00×` (ปลอดภัย 100%, 0 Fuel) |
| **(ข-เบื้องต้น) `StandardShip` 3 ช่อง** | ขน `3× Cryo-Med Gel` จาก `A` ไปขายเองที่ `Outpost Z-10` (`D=53.27`) | **`+149.70 Cr`** | `+149.70 Cr` | `2.14×` ใน 1 Jump (เปิด First Discovery) |
| **(ข) สามเหลี่ยม Arbitrage (`5/5`, $\rho=1.0, \pi=1.0$)** | `A` (`GAS_T1`) → `Z-10` (`MAT_T1`) → `FBQZ-441` (`ELC_T1`) → `A` | **`+1,329.31 Cr`** | `+443.10 Cr` | `6.33×` (Fuel `138.09 Cells`) |
| **(ค) Overcap Triangle (`7/5`, $\rho=1.4, \pi=1.5$)** | เหมือน (ข) แต่ยัด `Cargo Overcap 140%` + กลั่น $\pi=1.50$ | **`+2,906.67 Cr`** | `+968.89 Cr` | `13.84×` (Spool `1.72×`, High-G & Null-Sec Risk) |

- **กลไกกันเงินเฟ้อและกันวิ่งซ้ำ:** Batch Slippage ($Q > 3$), Route Saturation เมื่อ $S_{\text{supply}} > 1.35\,S_0$, และ Mean Reversion ตาม $\lambda_{\text{jump}}(Z_s, F_s)$ (`Station A` ฟื้น `40.5%/Jump`, `Outpost Z-10` ฟื้น `18.1%/Jump`) บังคับให้ผู้เล่นขยายเส้นทางไปยังระบบใหม่อยู่เสมอ
- **Auto-Route Trade Corridor (`GBZB-575[0]` $\to$ `TNWZ-441[10]`):**
  - **`Shortest` (`R_jump=35`):** `2 Hops = 55.14 u` ผ่าน Null-Sec `LPJZ-330[4, S=-0.8]` (`65.39 Cells` @ `5/5`, เสี่ยงถูกปล้น ไม่ควรเปิด Autopilot `[V]`)
  - **`Overcap Re-Plot` ($\rho_c=1.50 \Rightarrow R_{\text{jump,eff}}=31.06$):** บังคับอ้อมเป็น `3 Hops = 67.82 u` (`0 -> FBQZ-441[2] -> LPJZ-330[4] -> 10`)
  - **`Prefer Safe` ($\lambda_{\text{safe}}=8.0$):** `4 Hops = 78.28 u` (`0 -> TIQX-101[17, +0.6] -> VQCU-140[19, +0.3] -> YJCT-632[9, +0.1] -> 10`) ปลอดภัยสำหรับ Autopilot `[V]` แต่กิน Fuel `+47%` (`92.84 Cells` @ `5/5`) และระบบคั่นกลาง `[19],[9]` มี `0 Stations` ต้องเติม/พก `Stabilized Warp Cells` ไปเอง
  - **`Long-Range Direct` ($R_{\text{jump}} \ge 55$):** `1 Hop = 53.27 u` ตรงกับตัวเลขกรณีศึกษา (ข)/(ค)
- **Feel-Good Money Flow:** แยก Payout Breakdown ให้เห็นกำไรจากการตัดสินใจ (`Base + Purity + Arbitrage − Tax`), แสดง Chip `ARBITRAGE ×4.33 · SELF-DISCOVERED ROUTE`, และเตือน Impact ต่อสูตรคราฟต์ที่ติดตามอยู่ก่อนกดขาย

---

## 5. Compulsion Loops, ความท้าทายนอกกรอบ และ Untaught Discovery

### 5.1 วงจรการเล่น 3 ระดับและ Anti-Boredom Valves

```mermaid
flowchart LR
    Micro["Micro Loop (30s-3m)\nApproach A -> Throttle W/S -> Heat/Sig -> Orbit/Dock"] -->|"Tension -> Relief"| Meso["Meso Loop (10-25m)\nLedger -> Overcap/Loadout -> Warp Jump -> Craft/Refine"]
    Meso -->|"Capacity + Clues + Profit"| Macro["Macro Loop (2-12h)\nGBZB-575 -> Z-10 -> FBQZ-441 -> Charter Finale -> Open Cap"]
    Macro -.->|"World Shifts & Legacy Gear"| Micro
```

- **Micro (`30s–3m`):** สร้าง **Sawtooth Tension Curve** จากการคุม $R_{\text{orbit,min}}$, ความร้อน/Signature และทางเลือกแวะเก็บซากระหว่างทาง 20–40 วินาที
- **Meso (`10–25m`):** วางแผนใน `GalaxyMap` ครั้งเดียวแล้วบินข้ามหลาย Hop ใน `SystemView` ด้วย **Zero-Map-Toggle Route Strip + Outgoing Warp Vector Bracket** (กด **`[J]` Direct Chain-Jump** หรือ **`[V]` Autopilot Toggle** ที่บิน Cruise `80%`, Spool `+2.5 s`, ออกจาก Warp ห่าง `10 km`, ล็อก $\rho_r \le 1.0$ และตัดอัตโนมัติที่ Heat $\ge 90\%$/Scramble — ทำให้เกิด Gate-Camp Tension ถ้าเผลอเปิด `[V]` ผ่าน Null-Sec `LPJZ-330`) โมดูลใหม่ปลดล็อกคำสั่งและระยะกระโดดจริง
- **Macro (`2–12h`):** ขยายจาก High-Sec `GBZB-575` สู่ Low-Sec `TNWZ-441` (`Z-10`) และ Null-Sec `FBQZ-441`
- **Anti-Softlock 4 ชั้น:** (1) Emergency Solar Trickle / Corona Skim ชาร์จ Micro-Jump กลับ High-Sec, (2) Distress Tow-Back Beacon พร้อม Debt Tab ไม่เกิน 2 เที่ยว + ซากตัวเองที่เก็บคืนได้, (3) สัญญาพื้นฐาน `A ↔ B` (`+70 Cr`) คงอยู่เสมอ, (4) Post-Incident Lesson Log อธิบายสาเหตุด้วยตัวเลขจริง

### 5.2 6 Untaught Systemic Discoveries (รางวัลจากการสังเกตเอง ไม่มี Tutorial)

1. **Cross-System Arbitrage & Shadow Brokerage:** ทำกำไรข้ามระบบด้วยตัวเอง ($\ge 1,500\text{ Cr}$ สะสม หรือ $+80\%$ ต่อเที่ยว 3 ครั้งติด) $\to$ เปิด Shadow Broker Off-Ledger Market และลด $\tau_s$ `50%`
2. **Cold-Drift Stealth & Ambush Avoidance:** ปิด Throttle/ลด Heat ผ่านระยะเรดาร์ศัตรู $\ge 15\text{ s}$ $\to$ ดักฟัง `Encrypted Transponder Ping` เผย Pirate Cache และปลดล็อก Blueprint `Thermal Baffle`
3. **Ghost Relay Resonance:** บิน `Orbit` รอบดาว/ดวงจันทร์ที่ Seed กำหนดด้วย `SigMult <= 1.15` นาน $\ge 12\text{ s}$ (`PhaseMatch >= 0.85`) $\to$ เปิดพิกัด Ghost Relay + `Deep-Band Signal Report` (`3x–5x`) + `Resonance Blueprint` และถอดพิกัด `(X, Y, Z)` ใส่ช่อง **`CoordinateSearchBar`** ใน `GalaxyMap` เพื่อ Lock Vector สู่จุดลับที่ไม่แสดงเป็นดาวบนแผนที่
4. **Workstation Reverse-Engineering ($\pi \ge 1.50$):** ทดลองผสม/Over-Refine วัตถุดิบ Purity สูงในช่อง Experimental Blend $\to$ ปลดล็อก **Prototype Blueprints** นอกร้าน
5. **Thermal Slingshot / Star-Corona Skimming:** เฉียดดาวฤกษ์ที่ Heat `75%–95%` นาน $\ge 6\text{ s}$ แล้วรอด $\to$ เติม `WarpFuel` ฟรี + ลุ้น `Solar-Tempered Isotope` + บัฟลด `F_warp -15%`
6. **Supply-Chain Awakening (`Outpost Z-10`):** เติมสินค้าที่สถานี `Size=1` ขาดแคลนจน `SupplyHealth >= 1.35` ต่อเนื่อง 3 รอบ Jump $\to$ สถานียกระดับ (`Effective Size +1, Tech +1`), ลดภาษีถาวร, กลายเป็น Forward Base

---

## 6. เป้าหมายที่เลือกได้ (4 Ambition Charters) & `Open Cap` (`250%+`)

หลังจบ Tier 0 ผู้เล่นเลือกตั้ง **Primary Charter** ได้ 1 จาก 4 สาย (สลับได้ที่สถานีโดยไม่เสียความคืบหน้า) ทุกสายมี **Act 1 → Act 2 → Act 3 → Finale & Credits**:

| Ambition Charter | แนวทางหลัก | จุดเปลี่ยน Finale & Ending State | Legacy Blueprint (ติดตัวสู่ `Open Cap`) |
|---|---|---|---|
| **1. The Relay Architect** *(เรื่องหลัก)* | ปลุกเครือข่ายสถานีถ่ายทอดจาก `GBZB-575` → `Z-10` → `FBQZ-441` | เลือกฝ่ายครองเส้นทาง (`Free Frontier Pact` / `Core Syndicate Grid` / `Black-Sky Autonomy`) เปลี่ยนสมดุลภาคส่วนถาวร | `Architect's Quantum Relay` |
| **2. The Meridian Mogul** | การค้า Arbitrage + Supply-Chain Awakening + Tri-Zone Triangle | Net Worth $\ge 50,000\text{ Cr}$ + Trade Triangle เสถียร (`The Golden Ledger Clear`) | `Mogul's Sovereign Tariff Seal` |
| **3. The Abyssal Cartographer** | สำรวจนอกแผนที่, Cold-Drift Stealth, Ghost Relay & Corona | ส่งมอบ `Abyssal Anomaly Atlas` เปิดเผยทางลัดบน `GalaxyMap` | `Cartographer's Phase Lens` |
| **4. The Sovereign Outfitter** | คราฟต์โมดูลเอง, Purity $\pi \ge 1.75$, รอด Overcap Trial ใน Null-Sec | ประกอบ `Limit-Breaker Reactor Core` ($\pi \ge 1.85$) ปลดล็อก Governor | `Sovereign Prototype License` |

**โหมด `Open Cap` (ปลดล็อกหลังจบ Charter อย่างน้อย 1 สาย หรือทำ Early Override เงื่อนไขลับ 3 ข้อ):**
- ปลดเพดาน Overcap จาก `150%` ($\rho \le 1.50$) เป็น **`250%+`** ($\rho = 2.50 \Rightarrow G_{\text{overcap}} = 2.0374\times, \dot{H}_{\text{overcap}} = 35.5982 \cdot \dot{H}_{\text{base}}, \text{SigMult} = 6.625\times$)
- เปิดการสำรวจ **Deep-Rim ครบทั้ง `1,000` ระบบดาว** ($D$ สูงถึง `~700+` map units), Sector-Wide Market Shocks, และ **Apex Null-Sec Interceptors**

---

## 7. สถาปัตยกรรม Unity, Save Persistence & UI/UX Flow

```mermaid
flowchart LR
    Data["AstralDeep.Data\n(galaxies.json, Pure Math, NavGraphPathfinder, PlayerSaveState)"] --> Core["AstralDeep.Core\n(GameModeManager, AdvanceRouteHop, ModeContext, GameSessionState)"]
    Core --> GMap["AstralDeep.GalaxyMap\n(You Are Here Beacon, CoordinateSearchBar, RoutePlannerPanel)"]
    Core --> SView["AstralDeep.SystemView\n(SystemViewMode Bridge, RouteStripHud, Autopilot [V], Chain-Jump [J])"]
    Data --> GMap
    Data --> SView
    Ships["AstralDeep.Ships\n(ShipStats MaxJump=35, ShipRuntimeState, OvercapState, Ship.Tick)"] --> SView
    GMap -- "EnterSystem / SetRoute" --> Core
    SView -- "AdvanceRouteHop / ExitToMap / Save" --> Core
```

- **การรักษากฎ `.asmdef` ([Architecture.md](Architecture.md)):** `GalaxyMap` และ `SystemView` แยกขาดจากกัน `AstralDeep.Ships` ไม่ต้องอ้างถึง `Data`/`Core` โดยให้ `SystemViewMode` เป็น Bridge Layer แปลง `ShipLoadoutSnapshot` (`Data`) $\leftrightarrow$ `ShipRuntimeState` (`Ships`) และการกระโดดข้าม Hop ต่อเนื่องใน `SystemView` (`[J]` / `[V]`) ใช้ `GameModeManager.AdvanceRouteHop()` บน `NavRouteState` โดยไม่ต้องเปิด `GalaxyMap` ซ้ำ
- **State Machine & Thermal Guards:** `DockedAtStation` $\leftrightarrow$ `FlightNormal` $\leftrightarrow$ `ChainJumpHop` (`AdvanceRouteHop()`) / `OvercapWarning` ($\rho > 1.0$) $\rightarrow$ `WarpSafetyLock` (`Heat >= 85%`) $\rightarrow$ `ThermalCrisis` (`Heat >= 90%`, ตัด Autopilot `[V]`, กด **`[X]` Emergency Vent**) $\leftrightarrow$ `GalaxyMapNav` $\rightarrow$ `CharterFinaleModal` $\rightarrow$ `OpenCap`
- **Deterministic Generation & Delta-Only Save:** ใช้ FNV-1a 32-bit Hash จาก `GalaxyData.Seed` / `StationKey` สร้าง `StationMarketState` และ Discovery Nodes แบบ On-Demand และบันทึกเฉพาะ **`StationDeltas`** ของสถานีที่ผู้เล่นเคยค้าขายหรือปลุก Awakening รวมถึง `ActiveRoute` และ `5 Saved Route Slots` พร้อม Lazy Mean Reversion และ Transaction Idempotency (`CompletedTxIds`, `LootedSalvageNodeIds`)
- **UI & UX System ([DESIGN.md](../Design/UI/DESIGN.md)):**
  - **Colour & Type:** Accent `#8B6CFF`, Dark `#131316` / `#1C1C20`, Coral `#E07A6A` (เฉพาะเหตุผลที่ถูกล็อกและ Critical Alert), `Noto Sans Thai` + Tabular Figures
  - **Contextual Flight HUD & Auto-Route:** โล่งกลางจอ แสดง 1 Tracked Marker, Top-Left Route Strip + Hop Pips, Outgoing Warp Vector Bracket (`[J]`), และ **Overcap Meter (`100% -> 150% -> 250%`)** โผล่ข้างยานเฉพาะเมื่อ $\rho > 1.0$ หรือ `Heat >= 40%`
  - **Floating Station Windows:** ลาก/ย่อ (`420 px` pill มุมซ้ายล่าง)/ปรับขนาด (`min 720 px`), ไม่มี Header Icon, Footer Bar แสดง Feel-Good Money Breakdown และ Minimal Charter / Discovery Log (ไม่สปอยล์รายการ `???` ล่วงหน้า)
  - **`GalaxyMap` Navigation:** `"You Are Here"` Beacon (`CurrentLocationBeacon`), `CoordinateSearchBar` (ค้นหา System Code / Station Alias / `(X, Y, Z)`), `Shift+Click` Multi-Waypoint Queue + `Loop Route` + `5 Saved Route Slots`

---

### Item, ยาน และ Module

ทุกอย่างที่ผู้เล่นมีได้ รวมทั้งยาน เป็น item ใน `Item.json` · ยานแต่ละลำเก็บ module ของตัวเองใน 8 ช่อง: `sensor`, `thruster`, `warpDrive`, `reactor`, `cooling`, `cargo`, `utility`, `weapon` · ที่เก็บมี Station Storage (ไม่จำกัด อยู่กับสถานี) และ Cargo Hold (อยู่กับยาน) · ย้ายของด้วย Delivery (NPC ขน) หรือ Storage Network (เร็วกว่า แพงกว่า ต้องออกไปรับ) · รายละเอียดอยู่ใน [04 §1.3.1-1.3.2](GDD/04_Technical_Parameters_And_UI_Flow.md) · แผนต่อ [Plan_ItemAndShip.md](Plan_ItemAndShip.md)

---

## 8. ลำดับการพัฒนาต่อยอดจากโค้ดปัจจุบัน (Implementation Roadmap)

| เฟสพัฒนา | เป้าหมายหลัก (เชื่อม [GameplayDesign.md §7](GameplayDesign.md#7-ต่อยอดจากระบบ-renew-และลำดับสร้าง) & [CodingStandards.md §10](CodingStandards.md#10-test-และการตรวจ)) | เกณฑ์ผ่าน (Definition of Done) |
|---|---|---|
| **Milestone 1: Tier 0 Vertical Slice** | เติม `DockingBeacon`, `StationFloatingWindow` (Jobs/Shop/Cargo/Log), `Basic Scanner Mk.I`, ซากแรก และสัญญา `A ↔ B` (`+70 Cr`) ใน `GBZB-575` | เล่นจบ Tier 0 ในเซสชันเดียว ยอด `40 → 110 → 180` หรือ `100+2+1` ตรงทุกช่อง Console ไม่มี Error |
| **Milestone 2: Math, Pricing & Auto-Route** | ขยาย `ShipStats` (`MaxJumpRange=35`) + `ShipRuntimeState` ($\mu, a_{\text{eff}}, \omega_{\text{eff}}, R_{\text{jump,eff}}$), ใส่ `StationPricingMath`, `WarpJumpMath`, `NavGraphPathfinder` (3 Profiles), `AdvanceRouteHop()`, `Delta-Only Save`, และ `GalaxyMap` Beacon/Search/Tooltip | EditMode Tests (`ShipOvercapMathTests`, `StationPricingMathTests`, `WarpJumpMathTests`, `NavGraphPathfinderTests`, `SaveDeltaPersistenceTests`) ผ่าน 100% |
| **Milestone 3: Overcap, Discovery & Charters** | เพิ่ม Power Allocation Matrix, Mid-game Overcap (`150%`), Purity Refining ($\pi \in [1.0, 2.0]$), 6 Untaught Discovery Triggers และ 4 Ambition Charters | ทดสอบเส้นทาง `A → Z-10 → FBQZ-441` ครบทั้ง Overcap, Stealth, Ghost Relay และจบ Charter เข้า `Open Cap (250%+)` ได้จริง |
