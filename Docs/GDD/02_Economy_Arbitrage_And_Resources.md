# 02 — Economy, Arbitrage & Multi-Path Resources

> **บทบาทเอกสาร:** GDD เล่มที่ 2 — ระบบนิเวศทรัพยากร เครื่องยนต์กำหนดราคาเชิงระบบจาก `galaxies.json` การคำนวณเส้นทาง Arbitrage จริง และการออกแบบ Feel-Good Money Flow  
> **ฐานข้อมูลอ้างอิง:** [GameplayDesign.md](../GameplayDesign.md) · [GalaxyData.cs](../../Assets/AstralDeep/Data/Scripts/GalaxyData.cs) · [StationData.cs](../../Assets/AstralDeep/Data/Scripts/StationData.cs) · [PlanetData.cs](../../Assets/AstralDeep/Data/Scripts/PlanetData.cs) · [MiningSiteData.cs](../../Assets/AstralDeep/Data/Scripts/MiningSiteData.cs) · `galaxies.json` (1,000 ระบบดาว, 2,358 สถานี)

---

## 0. สัญลักษณ์แกนกลางและขอบเขตความสอดคล้อง (Canonical Backbone)

ทุกสมการและค่าคงที่ในเอกสารนี้ใช้สัญลักษณ์เดียวกับเอกสารชุด GDD (`01`–`04`) และสอดคล้องกับค่าเริ่มต้น Tier 0 ใน [GameplayDesign.md](../GameplayDesign.md):

| ตัวแปร / ค่าคงที่ | นิยามและค่าอ้างอิง | แหล่งที่มา |
|---|---|---|
| `StartingCredits` | `40 Cr`, สัญญาขนส่ง A ↔ B ในระบบเริ่มต้น = `+70 Cr` | [GameplayDesign.md](../GameplayDesign.md) |
| Tier 0 Baseline Items | `Scrap Metal` (`10 Cr`, `1 cargo`), `Sensor Core` (`40 Cr`, `1 cargo`), `Signal Report` (`45 Cr`, `0 cargo`), `Basic Scanner Mk.I` (`Buy 180 Cr` / `Craft 100 Cr + 2 Scrap + 1 Sensor Core`) | [GameplayDesign.md](../GameplayDesign.md) |
| `StandardShip` Base | `DryMass` ($M_{\text{dry}}$) = `100 t`, `CargoCap` = `3 Units` (`5 t/unit` nominal), `1 Contract Slot`, `5 Data Buffer Slots (0 t)`, `WarpFuelCap` = `100 Cells` | `01_Attributes` / [ShipStats.cs](../../Assets/AstralDeep/Ships/Scripts/ShipStats.cs) |
| Security Tiers ($S_g$) | `SecurityLevel` $S_g \in [-1.0, +1.0]$: High-Sec $[+0.5, +1.0]$, Mid-Sec $(0.0, +0.5)$, Low-Sec $[-0.5, 0.0]$, Null-Sec $[-1.0, -0.5)$ | `galaxies.json` / [GalaxyData.cs](../../Assets/AstralDeep/Data/Scripts/GalaxyData.cs) |
| Station & Planet Fields | `Size` $Z_s \in [1, 3]$, `Technology` $T_s \in [1, 9]$, `Factions` $F_s \in [1, 4]$, `PlanetType` $\in \{\text{"None"}, \text{"Gas"}\}$, `LifeRate` $L_p \in [0.0, 1.0]$, `Ring` (`bool`), `StationOnGround` (`bool`), `MiningSites.Count` $M_g$ | [PlanetData.cs](../../Assets/AstralDeep/Data/Scripts/PlanetData.cs), [StationData.cs](../../Assets/AstralDeep/Data/Scripts/StationData.cs) |
| Galactic Jump & Mass | $D_{AB} = \sqrt{(X_B - X_A)^2 + (Y_B - Y_A)^2 + (Z_B - Z_A)^2}$, $\mu = M_{\text{dry}} / M_{\text{total}}$, $F_{\text{warp}} = F_{\text{base}} \cdot D_{AB} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}}$ | Canonical Core Formulas |
| Cargo Overcap ($\rho_{\text{cargo}}$) | $1.0 < \rho_{\text{cargo}} \le 1.50$ (Open Cap ขยายได้ถึง $2.50+$): Excess cargo mass weighted $\times 1.6$, Warp Spool Time $\times (1 + 1.8 \cdot \Delta\rho_{\text{cargo}})$ โดย $\Delta\rho_{\text{cargo}} = \max(0, \rho_{\text{cargo}} - 1.0)$ | Canonical Core Formulas |
| Resource Purity ($\pi$) | $\pi \in [1.0, 2.0]$: Sale value $\times \pi^{1.35}$, Crafted stat bonus $\times (1 + 0.6 \cdot (\pi - 1))$ | Canonical Core Formulas |

> **หมายเหตุรอยต่อ Tier 0 Prologue → Open Market:** ระหว่างช่วง Tier 0 Prologue ภายในระบบ `GBZB-575` (ก่อนผู้เล่นติดตั้งเครื่องสแกนและปลดล็อกการวาร์ปข้ามระบบ) กระดานรับซื้อซากของท่าโคมไฟ (A) และท่าริมวง (B) จะรับซื้อ `Scrap Metal` (`10 Cr`), `Sensor Core` (`40 Cr`), และ `Signal Report` (`45 Cr`) ใน **ราคารับประกันคงที่ระดับฐาน ($P_{\text{base}}$)** เพื่อป้องกันความสับสนของผู้เล่นใหม่ เมื่อจบ Prologue และเข้าสู่ตลาดเปิดข้ามระบบ กลไก **Procedural Pricing Engine** เต็มรูปแบบจะทำงานทันทีบนทั้ง 2,358 สถานี

---

## 1. ระบบนิเวศทรัพยากรแบบหลายทางเลือก (Multi-Path Resource Ecosystem)

หัวใจสำคัญของเศรษฐกิจใน *Astral Deep RENEW* คือ **ทรัพยากรทุกชิ้นต้องไม่เป็นเพียง "ขยะรอขาย"** แต่เป็นสินทรัพย์ที่มี **ทางเลือกการใช้งานอย่างน้อย 4 ทาง (Multi-Path Utility)** เพื่อให้ผู้เล่นชั่งน้ำหนักระหว่าง *เงินสดระยะสั้น (Liquidity)* กับ *มูลค่าเพิ่มระยะกลาง-ยาว (Leverage / Opportunity Cost)*

### 1.1 ภาพรวม 5 ตระกูลทรัพยากร × 4 ระดับ (20 Core Resources)

| ตระกูล (Family Code) | ธีมและแหล่งกำเนิดหลักใน `galaxies.json` | ความยืดหยุ่นราคา ($\gamma_i$) | ความไวต่อความเสี่ยง ($\alpha_i$) | โครงสร้าง Tier 0 → Tier 3 |
|---|---|---|---|---|
| **1. Structural Alloys & Ores (`MAT`)** | ระบบที่มี `MiningSites.Count` ($M_g$) สูง และดาวที่มี `Ring = true` | `0.60` | `0.15` | `Scrap Metal` → `Refined Alloy Plate` → `Titanium Composite` → `Void-Forged Latticite` |
| **2. Gas & Fuel Isotopes (`GAS`)** | ระบบที่มีดาว `PlanetType = "Gas"` เช่น `GBZB-575` Planet 3 | `0.55` | `0.25` | `Compressed Cryo-Gas` → `Stabilized Warp Cells` → `Deuterium-3 Plasma` → `Aether-Helium Condensate` |
| **3. Sensor & Quantum Electronics (`ELC`)** | สถานีที่มี `Technology` ($T_s$) สูง และซากดาวเทียม/สถานีร้าง | `0.45` | `0.30` | `Sensor Core` → `Nav-Logic Circuit` → `Quantum Transceiver` → `Entangled Relay Matrix` |
| **4. Bio-Life & Colony Supplies (`BIO`)** | ดาวที่มี `LifeRate` ($L_p$) สูงและปลอดภัย ($S_g \ge 0.5$) | `0.50` | `0.20` | `Hydro-Ration Pack` → `Cryo-Med Gel` → `Bio-Dome Catalyst` → `Xenobiotic Serum` |
| **5. Anomaly & Relay Artifacts (`ANO`)** | สัญญาณอ่อน, ซากใน Low/Null-Sec ($S_g < 0$) และจุดสำรวจลับ | `0.50` | `0.10` | `Signal Report` → `Encrypted Blackbox` → `Resonant Shard` → `Precursor Relay Core` |

**กฎพื้นที่บรรทุกและมวล:**
- สินค้ากายภาพมาตรฐานใช้ `1 CargoUnit` (มวลฐาน `5 t/unit`), ชิ้นส่วนโครงสร้างหนัก Tier 3 ใช้ `2 CargoUnits` (`10 t/unit`)
- ข้อมูลดิจิทัล (`Signal Report`, `Encrypted Blackbox`) เก็บใน **`Data Buffer Slots` (0 CargoUnit, 0 t)** ตามโครงสร้างยาน `StandardShip` ทำให้ผู้เล่นสายสำรวจสามารถพกข้อมูลมูลค่าสูงข้ามเขตอันตรายได้โดยไม่เพิ่ม $\mu$ หรือกินพื้นที่สินค้า Arbitrage

---

### 1.2 พจนานุกรมทรัพยากร 20 ชนิดและทางเลือก 4+ เส้นทาง (Multi-Path Matrix)

#### ตระกูลที่ 1: Structural Alloys & Ores (`MAT`)

| ID | ชื่อ (EN / TH) | Tier | $P_{\text{base}}$ | Cargo / Mass | $T_{\text{req}}$ | ทางเลือกการใช้งาน 4 ทาง (Multi-Path Options) |
|---|---|---|---|---|---|---|
| `MAT_T0` | **Scrap Metal** (เศษโลหะ) | 0 | `10 Cr` | `1 u` (`5 t`) | 1 | **1) ขายสด:** `10 Cr` (Prologue) / ตลาดเปิด<br>**2) คราฟต์อุปกรณ์:** `x2` เพื่อประกอบ `Basic Scanner Mk.I`<br>**3) ถลุงแปรรูป:** `2:1` เป็น `Refined Alloy Plate` (หรือ `3:1` เพื่อทำ Purity $\pi = 1.5$)<br>**4) Field Patch:** สละ `1` ชิ้นกลางอวกาศซ่อม `HullIntegrity +10%` ฉุกเฉิน |
| `MAT_T1` | **Refined Alloy Plate** (แผ่นอัลลอยบริสุทธิ์) | 1 | `38 Cr` | `1 u` (`5 t`) | 2 | **1) Arbitrage:** ขนจากระบบแร่เยอะ (`Z-10`, `A`) ไปขายระบบขาดแคลนแร่ (`FBQZ-441`)<br>**2) ขยายยาน:** คราฟต์ `Cargo Rack Mk.I` (`+2 CargoCap`) และเกราะเสริม<br>**3) บีบอัด/กลั่น:** แปรรูปเป็น `Titanium Composite` หรืออัด $\pi \in [1.0, 2.0]$<br>**4) พัฒนาสถานี:** ส่งเข้าโครงการ `Supply-Chain Awakening` ยกระดับ Outpost เล็ก (`Size=1`) |
| `MAT_T2` | **Titanium Composite** (ไทเทเนียมคอมโพสิต) | 2 | `115 Cr` | `1 u` (`5 t`) | 4 | **1) Arbitrage:** ขายในระบบ Shipyard / High-Tech ที่ `MiningSites` ต่ำ<br>**2) คราฟต์โมดูล:** สร้าง `Thermal Heat Sink Mk.II` และ `Heavy Cargo Bay`<br>**3) Overcap Catalyst:** ใช้อัปเกรด `Hull` เพื่อรับแรง G ตอนเลี้ยวขณะ Cargo Overcap<br>**4) สัญญาซ่อม Relay:** ส่งสัญญาโครงสร้างพื้นฐานรับค่าจ้างพรีเมียม + ค่าชื่อเสียง |
| `MAT_T3` | **Void-Forged Latticite** (แลตติไซต์หลอมสุญญากาศ) | 3 | `340 Cr` | `2 u` (`10 t`) | 7 | **1) ขายตลาด Core:** ขายในระบบ `Size=3, Factions=4` ด้วยมูลค่าสูง<br>**2) Open Cap Hull:** ปลดล็อกโครงยานเสริมแรงรับ `Cargo Overcap` ถึง `250%+`<br>**3) Prototype Catalyst:** ผสมกับ `ANO_T2` เพื่อลดมวลแห้งของโมดูล (`M_modules -25%`)<br>**4) สัญญาลับ Faction:** ก่อสร้างโครงสร้างถาวรของ Ancient Relay Gate |

#### ตระกูลที่ 2: Gas & Fuel Isotopes (`GAS`)

| ID | ชื่อ (EN / TH) | Tier | $P_{\text{base}}$ | Cargo / Mass | $T_{\text{req}}$ | ทางเลือกการใช้งาน 4 ทาง (Multi-Path Options) |
|---|---|---|---|---|---|---|
| `GAS_T0` | **Compressed Cryo-Gas** (ก๊าซความเย็นอัดแรงดัน) | 0 | `16 Cr` | `1 u` (`5 t`) | 1 | **1) Arbitrage:** ขนจากระบบ `Gas Giant` (`GBZB-575`) ไปขายดาวหิน (`Z-10`, **4.33×**)<br>**2) แปรรูปเชื้อเพลิง:** กลั่นเป็น `Stabilized Warp Cells` (`2:1`)<br>**3) Emergency Coolant:** ฉีดเข้า Reactor กลางอวกาศลด `CurrentHeat -35 HU` ทันที<br>**4) สัญญาอาณานิคม:** ส่งป้อนระบบหล่อเย็นให้สถานีภาคพื้น (`StationOnGround = true`) |
| `GAS_T1` | **Stabilized Warp Cells** (เซลล์วาร์ปเสถียร) | 1 | `48 Cr` | `1 u` (`5 t`) | 2 | **1) Arbitrage:** ซื้อที่ `A` (`30.44 Cr`) ไปขาย `Z-10` (`131.72 Cr`) หรือ `FBQZ` (`152.98 Cr`)<br>**2) สำรองเชื้อเพลิง (Fuel Arbitrage):** กดเติมเข้าถังยานได้ **`+100 Warp Cells`** เลี่ยงค่าน้ำมันแพงปลายทาง<br>**3) กลั่น Purity $\pi$:** เพิ่มมูลค่าขาย $\times \pi^{1.35}$ สำหรับสายค้าข้ามระบบ<br>**4) คราฟต์เครื่องยนต์:** วัตถุดิบสร้าง `Warp Drive Mk.II` (`eta_drive` ลดลง) |
| `GAS_T2` | **Deuterium-3 Plasma** (พลาสมาดิวเทอเรียม-3) | 2 | `145 Cr` | `1 u` (`5 t`) | 4 | **1) ขายตลาด Tech สูง:** ป้อนความต้องการพลังงานของสถานี `Tech >= 5`<br>**2) Overburn Booster:** เติมชั่วคราวเพิ่ม `ReactorOutput +25%` 1 รอบบินโดยลด Heat Spike<br>**3) คราฟต์เตาปฏิกรณ์:** วัตถุดิบหลักของ `High-Output Reactor Mk.II` และ `Thruster Overdrive`<br>**4) สัญญานอกระบบ:** ขายให้ Shadow Broker / กองเรืออิสระใน Null-Sec |
| `GAS_T3` | **Aether-Helium Condensate** (อีเทอร์-ฮีเลียมควบแน่น) | 3 | `420 Cr` | `1 u` (`5 t`) | 6 | **1) ขายระบบ Core Hubs:** ราคาสูงในเขต `High-Sec` ที่ขาดแหล่งก๊าซอวกาศลึก<br>**2) Open Cap Catalyst:** ปลดล็อก Reactor Overclock เกิน `150%` สู่ `250%+`<br>**3) Super-Warp Injection:** ลด `F_warp` ลง `40%` สำหรับการกระโดดระยะไกล ($D > 100$)<br>**4) บรรณาการ Faction:** เปิดสิทธิ์เข้าถึง Shipyard ระดับลับ |

#### ตระกูลที่ 3: Sensor & Quantum Electronics (`ELC`)

| ID | ชื่อ (EN / TH) | Tier | $P_{\text{base}}$ | Cargo / Mass | $T_{\text{req}}$ | ทางเลือกการใช้งาน 4 ทาง (Multi-Path Options) |
|---|---|---|---|---|---|---|
| `ELC_T0` | **Sensor Core** (แกนเซนเซอร์) | 0 | `40 Cr` | `1 u` (`5 t`) | 1 | **1) ขายสด:** `40 Cr` (Prologue) หรือขายทำกำไรในระบบ `Tech 1–2`<br>**2) คราฟต์อุปกรณ์:** `x1` เพื่อประกอบ `Basic Scanner Mk.I`<br>**3) อัปเกรดวงจร:** รวมกับ `MAT_T1` เป็น `Nav-Logic Circuit`<br>**4) Field Boost:** ใช้ปรับจูนฉุกเฉินเพิ่ม `ScanBandwidth +30%` 1 ครั้งเพื่อเจาะสัญญาณรบกวน |
| `ELC_T1` | **Nav-Logic Circuit** (วงจรนำร่องตรรกะ) | 1 | `95 Cr` | `1 u` (`5 t`) | 3 | **1) Reverse Arbitrage:** ซื้อจาก `FBQZ-441` (`108.40 Cr`) มาขาย `GBZB-575` (`227.76 Cr`)<br>**2) คราฟต์โมดูล:** สร้าง `Deep Scanner Mk.II` และ `Warp Spool Stabilizer`<br>**3) Purity Overcap $\pi$:** อัด $\pi$ เพื่อลด `Warp Spool Time` หรือเพิ่ม `SensorRange` ของโมดูลที่คราฟต์<br>**4) สัญญาอัปเกรดท่า:** ส่งให้สถานี `Tech 1–2` ช่วยปลดล็อกบริการซ่อม/ข้อมูลแผนที่ |
| `ELC_T2` | **Quantum Transceiver** (เครื่องรับส่งควอนตัม) | 2 | `260 Cr` | `1 u` (`5 t`) | 5 | **1) High-Margin Arbitrage:** ขนจากระบบ `Tech >= 6` สู่ `Tech 1–3` (`+329.84 Cr/unit`)<br>**2) คราฟต์ Stealth/Relay:** สร้าง `Signature Dampener` (ลด Signature ใน Low/Null-Sec)<br>**3) Purity Catalyst:** เพิ่มแบนด์วิดท์ถอดรหัสซากระดับ `ANO_T1 / T2`<br>**4) สัญญาเอกชน:** ส่งวางโครงข่ายสื่อสารระหว่างสถานี |
| `ELC_T3` | **Entangled Relay Matrix** (เมทริกซ์ถ่ายทอดพัวพันควอนตัม) | 3 | `720 Cr` | `1 u` (`5 t`) | 7 | **1) ขายตลาด Core:** มูลค่าสูงมากในระบบ `Tech` ต่ำหรือท่าขนาดใหญ่ที่เชื่อมต่อไกล<br>**2) Main Story Key:** ชิ้นส่วนสำคัญในการซ่อมสถานีถ่ายทอดสัญญาณที่เงียบหาย<br>**3) Open Cap Bus:** คราฟต์ตัวคุมเสถียรภาพ Overcap (`Quantum Overclock Bus`)<br>**4) Faction Allegiance:** มอบให้ฝ่ายที่เลือกในบทสรุปเพื่อเปลี่ยนสมดุลทั้ง Sector |

#### ตระกูลที่ 4: Bio-Life & Colony Supplies (`BIO`)

| ID | ชื่อ (EN / TH) | Tier | $P_{\text{base}}$ | Cargo / Mass | $T_{\text{req}}$ | ทางเลือกการใช้งาน 4 ทาง (Multi-Path Options) |
|---|---|---|---|---|---|---|
| `BIO_T0` | **Hydro-Ration Pack** (เสบียงน้ำและโภชนาการ) | 0 | `18 Cr` | `1 u` (`5 t`) | 1 | **1) Arbitrage:** ขนจาก `LifeRate` สูง (`GBZB-575` 0.9) ไปอาณานิคม `LifeRate` ต่ำ (`Z-10` 0.4)<br>**2) สกัดยา:** แปรรูป `2:1` เป็น `Cryo-Med Gel`<br>**3) Crew Sustenance:** กดใช้ฟื้นฟูความล้าของนักบิน ลด Penalty ระหว่างเดินทางยาวต่อเนื่อง<br>**4) สัญญาบรรเทาทุกข์:** เพิ่มความไว้ใจกับ Faction ที่ Outpost เร็วกว่าสินค้าทั่วไป `1.5×` |
| `BIO_T1` | **Cryo-Med Gel** (เจลการแพทย์แช่แข็ง) | 1 | `55 Cr` | `1 u` (`5 t`) | 2 | **1) Early Arbitrage:** ขนจาก A (`45.15 Cr`) ไปขาย `Z-10` (`100.97 Cr`) กำไรกว่า **2.24×**<br>**2) คราฟต์ Life-Support:** สร้าง `Pilot Thermal Buffer` (เพิ่ม `ThermalTolerance` ตอน Overcap)<br>**3) กลั่น Purity $\pi$:** เพิ่มมูลค่าขายหรือเพิ่มโบนัสค่า Tolerance เมื่อคราฟต์<br>**4) Emergency Med-Run:** สัญญาด่วนที่ให้โบนัสเวลาเทียบท่า |
| `BIO_T2` | **Bio-Dome Catalyst** (ตัวเร่งชีวภาพโดมอาณานิคม) | 2 | `165 Cr` | `1 u` (`5 t`) | 4 | **1) Arbitrage:** ราคาพุ่งสูงที่สถานี `StationOnGround = true` ในระบบ `LifeRate < 0.5`<br>**2) Economic Terraforming:** ส่งเติมให้ Outpost เล็กๆ เพื่อเพิ่ม `LifeRate` เชิงเศรษฐศาสตร์/ความต้องการท้องถิ่น<br>**3) กลั่นชีวภาพ:** แปรรูปเป็น `Xenobiotic Serum`<br>**4) สัญญาวิจัย:** ส่งมอบให้สถานีวิทยาศาสตร์แลกแบบพิมพ์โมดูล |
| `BIO_T3` | **Xenobiotic Serum** (เซรั่มซีโนไบโอติก) | 3 | `480 Cr` | `1 u` (`5 t`) | 6 | **1) ขายตลาด High-Sec Core:** ระบบประชากรหนาแน่นจ่ายราคาสูงลิบ<br>**2) Pilot Augment:** ใช้เพิ่มเพดาน Soft-Parameter (`ThermalTolerance` & `PilotTuning`) ถาวร<br>**3) แลกเปลี่ยน Shadow Broker:** ใช้แลกข้อมูลพิกัดซาก Rare และ Blueprint Prototype<br>**4) Event Hedging:** เก็บเก็งกำไรเมื่อเกิดเหตุการณ์ `Bio-Shortage` |

#### ตระกูลที่ 5: Anomaly & Relay Artifacts (`ANO`)

| ID | ชื่อ (EN / TH) | Tier | $P_{\text{base}}$ | Cargo / Mass | $T_{\text{req}}$ | ทางเลือกการใช้งาน 4 ทาง (Multi-Path Options) |
|---|---|---|---|---|---|---|
| `ANO_T0` | **Signal Report** (รายงานสัญญาณ) | 0 | `45 Cr` | `0 u` (`0 t`) | 1 | **1) ขายทันที:** `45 Cr` (เดโม) / ขายระบบวิจัย (`FBQZ-441` จ่าย `92.70 Cr`!)<br>**2) เลือกผู้รับ:** ส่งให้เจ้าหน้าที่/ผู้ว่าจ้างเพื่อเปิดเควสต์สำรวจต่อเนื่อง<br>**3) รวมข้อมูล:** ใช้ `3` รายงานถอดรหัสหาพิกัด `MiningSite` หรือซากที่มี Purity สูง<br>**4) Route Memory:** ใช้วิเคราะห์เส้นทางเพื่อเพิ่ม `RouteMemory` ลด `Warp Spool` `-5%` ในระบบนั้น |
| `ANO_T1` | **Encrypted Blackbox** (กล่องดำเข้ารหัส) | 1 | `120 Cr` | `0 u` (`0 t`) | 2 | **1) Zero-Mass Arbitrage:** เก็บจากซาก Low-Sec วิ่งเข้า `FBQZ-441` ขาย `247.21 Cr` โดยไม่กินระวาง!<br>**2) ทางเลือกเนื้อเรื่อง:** ส่งเจ้าหน้าที่ (เงินเยอะ) vs ส่งญาติลูกเรือ/Shadow Broker (เปิดผู้ว่าจ้างลับ)<br>**3) Reverse-Engineer:** ถอดรหัสใน Workshop เป็น Blueprint Fragment<br>**4) Off-Ledger Contract:** แลกใบผ่านทางในเขต Null-Sec |
| `ANO_T2` | **Resonant Shard** (ผลึกเรโซแนนซ์ความถี่) | 2 | `310 Cr` | `1 u` (`5 t`) | 5 | **1) ขายศูนย์วิจัย:** ขายให้สถานี `Tech >= 6, Factions >= 3`<br>**2) Purity Overcap $\pi \to 2.0$:** ใช้เป็น Catalyst ลับในการดัน Purity ของ `ELC` / `MAT` เกิน `1.5` ถึง `2.0`<br>**3) Ghost Relay Scan:** ติดตั้งชั่วคราวเพื่อสแกนหาสถานีร้างที่ไม่มีบนแผนที่<br>**4) ตลาดมืด Null-Sec:** แลกเปลี่ยนเป็นอุปกรณ์เถื่อน |
| `ANO_T3` | **Precursor Relay Core** (แกนถ่ายทอดโบราณ) | 3 | `880 Cr` | `2 u` (`10 t`) | 8 | **1) ประมูล Faction:** ทำกำไรมหาศาลระดับ End-game<br>**2) Relay Network Finale:** ใช้ซ่อม/ปลุก Ancient Relay Gate ในเนื้อเรื่องหลัก<br>**3) Open Cap Stabilizer:** คราฟต์โมดูลควบคุม Overcap ระดับ `250%+` โดยไม่ระเบิด<br>**4) Deep-Rim Key:** เปิดพิกัด Sector นอกระยะ (`D > 300`) ใน `galaxies.json` |

---

### 1.3 ตารางสูตรคราฟต์ การแปรรูป และ Overcap Purity Refining

#### กฎสมการการแปรรูปและ Purity Overcap ($\pi \in [1.0, 2.0]$)
- **การแปรรูปมาตรฐาน ($\pi = 1.00$):** ใช้วัตถุดิบระดับก่อนหน้า $2\;\text{หน่วย} \to 1\;\text{หน่วย}$ พร้อมค่าแรงช่างฐาน $\text{Fee}_{\text{std}} = 0.25 \cdot P_{\text{base}}(\text{Output})$
- **การกลั่น/อัด Purity Overcap ($\pi \in (1.0, 2.0]$):** ต้องอัดความหนาแน่นวัตถุดิบเพิ่มและจ่ายค่าพลังงานความร้อนในเวิร์กช็อปสูงขึ้นแบบไม่เชิงเส้น:
  $$\text{InputQty}(\pi) = \lceil 2 \cdot \pi \rceil, \qquad \text{CraftFee}(\pi) = \text{Fee}_{\text{std}} \cdot \pi^2$$
  *(สำหรับ $\pi = 1.50$: ใช้ $\lceil 2 \times 1.50 \rceil = 3$ หน่วย และจ่ายค่ากลั่น $2.25 \times \text{Fee}_{\text{std}}$ พร้อมสร้างความร้อน Workshop Heat Surge; สำหรับ $\pi = 2.00$ ต้องใช้ `4` หน่วย + `4.0 × Fee_std` + Catalyst `ANO_T2`)*
- **ผลตอบแทนของ Purity $\pi$:**
  $$\text{SaleValue}(\pi) = \text{SellPrice}(i, s, t) \cdot \pi^{1.35}, \qquad \text{CraftedStat}(\pi) = \text{Stat}_{\text{base}} \cdot \big(1 + 0.6 \cdot (\pi - 1)\big)$$

> **Anti-Exploit Check (ทำไมผู้เล่นถึง "ปั๊มเงินในท่าเดียว" ไม่ได้):**  
> ที่ Station A (`GBZB-575`), ต้นทุนการกลั่น `Stabilized Warp Cells` ($\pi = 1.50$) คือ $3 \times 10.15 + 12 \times 2.25 = 57.45\;\text{Cr}$ แต่ราคาขายคืนที่ Station A หลังคูณ $\pi^{1.35} = 1.7287$ ได้เพียง $28.44 \times 1.7287 = 49.16\;\text{Cr}$ (**ขาดทุน $-8.29\;\text{Cr/หน่วย}$!**) ดังนั้น **Overcap Purity $\pi$ จะสร้างกำไรระเบิดเฉพาะเมื่อนำไปจับคู่กับ Cross-System Arbitrage หรือใช้คราฟต์โมดูลประสิทธิภาพสูงเท่านั้น!**

#### ตารางสูตรคราฟต์และกำไรสุทธิ (Input → Output → Net Margin vs Opportunity Cost)

| สูตร / การแปลงรูป | วัตถุดิบขาเข้า (Input) | ค่าแรงช่าง (Fee) | ผลลัพธ์ (Output) | ต้นทุนรวม (อ้างอิงราคาตลาดฐาน/A) | มูลค่าตลาด Output vs Opportunity Cost |
|---|---|---|---|---|---|
| **1. Basic Scanner Mk.I** *(Tier 0)* | `2x Scrap Metal` + `1x Sensor Core` | `100 Cr` | `Basic Scanner Mk.I` (`1 Slot`) | `100 + 2(10) + 40 = 160 Cr` *(หรือเก็บซากเองจ่ายแค่ `100 Cr`)* | ซื้อขาด `180 Cr` (**ประหยัด 20–80 Cr**), เสีย Opportunity Cost ขายซาก `60 Cr` แต่ปลดล็อกรายได้ `Signal Report +45 Cr/เที่ยว` ทันที |
| **2. Refined Alloy Plate** ($\pi = 1.0$) | `2x Scrap Metal` | `9.50 Cr` | `1x MAT_T1` ($\pi=1.0$) | ที่ A: `2(6.50) + 9.50 = 22.50 Cr`<br>ที่ Z-10: `2(11.87) + 9.50 = 33.24 Cr` | ขายที่ `FBQZ-441` ได้ **`117.94 Cr`** (`Net +84.70` จาก Z-10) เทียบขาย `2x Scrap` ที่ Z-10 ได้แค่ `20.22 Cr` |
| **3. Refined Alloy Plate** ($\pi = 1.5$) | `3x Scrap Metal` | `21.38 Cr` | `1x MAT_T1` ($\pi=1.5$) | ที่ Z-10: `3(11.87) + 21.38 = 56.99 Cr` | ขายที่ `FBQZ-441` ได้ **`203.88 Cr`** (`Net +146.89/ช่อง` vs ขาย Z-10 ได้แค่ `66.42 Cr`) |
| **4. Stabilized Warp Cells** ($\pi = 1.0$) | `2x Cryo-Gas` | `12.00 Cr` | `1x GAS_T1` (`100 Cells`) | ที่ A: `2(10.15) + 12.00 = 32.30 Cr` | ใช้เติมยานเองคุ้มค่าเทียบค่าน้ำมันที่ Z-10 (`154.63 Cr`) ประหยัด **`122.33 Cr`** หรือขาย Z-10 ได้ `131.72 Cr` |
| **5. Stabilized Warp Cells** ($\pi = 1.5$) | `3x Cryo-Gas` | `27.00 Cr` | `1x GAS_T1` ($\pi=1.5$) | ที่ A: `3(10.15) + 27.00 = 57.45 Cr` | ขายที่ A ขาดทุน (`49.16 Cr`), แต่ขายที่ Z-10 ได้ **`227.71 Cr`** (**`Net +170.26 Cr/ช่อง`**) |
| **6. Cargo Rack Mk.I** *(โมดูล +2 Cap)* | `2x MAT_T1` + `1x ELC_T0` | `65.00 Cr` | `Cargo Rack Mk.I` (`+2 Cap, +5t`) | ฐาน: `2(38) + 40 + 65 = 181.00 Cr` | เพิ่มพื้นที่ขนจาก `3 → 5 ช่อง` (+66.7% รายได้ต่อเที่ยว); คืนทุนภายใน **1 เที่ยว Arbitrage** (`A -> Z-10`) |
| **7. Cryo-Med Gel** ($\pi = 1.0$) | `2x Hydro-Ration` | `13.75 Cr` | `1x BIO_T1` ($\pi=1.0$) | ที่ A: `2(14.78) + 13.75 = 43.31 Cr` | ขาย Z-10 ได้ **`100.97 Cr`** (`+57.66 Cr`) vs ขาย `2x BIO_T0` ที่ Z-10 (`66.10 Cr`) แถมประหยัดพื้นที่ cargo ลงครึ่งหนึ่ง (`1` ช่องแทน `2`)! |
| **8. Deep Scanner Mk.II** ($\pi = 1.5$) | `2x ELC_T1` ($\pi=1.5$) + `1x MAT_T1` + `1x ANO_T1` | `140.00 Cr` | `Deep Scanner Mk.II` (`+30% Stat`) | ฐาน: `~495 Cr` | `SensorRange` และ `ScanBandwidth` เพิ่มขึ้น **`1 + 0.6(1.5 - 1) = 1.30×`** โดยไม่กินสล็อตเพิ่ม |
| **9. Titanium Composite** ($\pi = 1.0$) | `2x MAT_T1` + `1x GAS_T0` | `28.75 Cr` | `1x MAT_T2` ($\pi=1.0$) | ฐาน: `2(38) + 16 + 28.75 = 120.75 Cr` | ขายที่ `FBQZ-441` ได้ **`356.92 Cr`** (`Net +236.17 Cr`) ถ้าใช้วัตถุดิบซื้อจาก A/Z-10 |

---

## 2. เครื่องยนต์กำหนดราคาเชิงระบบจาก `galaxies.json` (Procedural Pricing Engine)

เพื่อให้นักบินผู้ช่างสังเกตสามารถ "อ่านตลาดจากแผนที่ดาว" ได้จริงทั้ง 1,000 ระบบและ 2,358 สถานี ราคาทุกชนิดต้องถูกคำนวณอย่างมีเหตุผลและคาดเดาได้เชิงระบบจากฟิลด์จริงใน `galaxies.json` โดยไม่สุ่มมั่ว

### 2.1 สมการหลัก (Canonical Dynamic Station Pricing)

ราคาดุลยภาพกลาง $P(i, s, t)$ ของสินค้า $i$ ที่สถานี $s$ ณ เวลา/รอบ $t$ และราคาซื้อ-ขายจริงที่ท่า:

$$P(i, s, t) = P_{\text{base}}(i) \cdot A_{\text{prod}}(i, s) \cdot R_{\text{sec}}(i, S_g) \cdot \left(\frac{D_{\text{demand}}(i, s, t)}{S_{\text{supply}}(i, s, t)}\right)^{\gamma_i} \cdot E_{\text{event}}(g, t)$$

$$R_{\text{sec}}(i, S_g) = 1 + \alpha_i \cdot \max(0,\, 0.8 - S_g)$$

$$\text{BuyPrice}(i, s, t) = P(i, s, t) \cdot (1 + \tau_s), \qquad \text{SellPrice}(i, s, t) = P(i, s, t) \cdot (1 - \tau_s)$$

*(หมายเหตุ: ผู้เล่นซื้อสินค้าจากสถานีด้วย $\text{BuyPrice}$ และขายสินค้าให้สถานีด้วย $\text{SellPrice}$)*

### 2.2 การแปลงค่า Field จริงจาก `galaxies.json` เป็นพารามิเตอร์ตลาด

กำหนดตัวแปรอินพุตจาก `GalaxyData`, `StarData`, `PlanetData`, และ `StationData`:
- $S_g \in [-1.0, +1.0]$ = `GalaxyData.SecurityLevel`
- $M_g \in \mathbb{Z}_{\ge 0}$ = `GalaxyData.Star.MiningSites.Count`
- $Z_s \in \{1, 2, 3\}$ = `StationData.Size`
- $F_s \in \{1, 2, 3, 4\}$ = `StationData.Factions`
- $T_s \in [1, 9]$ = `StationData.Technology`
- $\text{IsGas}_p \in \{0, 1\}$ = (`PlanetData.PlanetType == "Gas"` ? `1` : `0`)
- $L_p \in [0.0, 1.0]$ = `PlanetData.LifeRate`
- $\text{HasRing}_p \in \{0, 1\}$ = (`PlanetData.Ring` ? `1` : `0`)
- $\text{OnGround}_p \in \{0, 1\}$ = (`PlanetData.StationOnGround` ? `1` : `0`)

#### (1) อัตราภาษี/ส่วนต่างท่า $\tau_s$ (Station Tariff & Spread)
สถานีที่มีหลาย Faction แข่งขันกัน ($F_s$ สูง) และมีขนาดใหญ่ ($Z_s$ สูง) จะมีสภาพคล่องสูงและเก็บค่าต๋งต่ำ ส่วนเขตอันตราย ($S_g < 0$) จะบวกค่าความเสี่ยงนายหน้า:
$$\tau_s = \operatorname{clamp}\!\big(0.08 - 0.010 \cdot (F_s - 1) - 0.008 \cdot (Z_s - 1) + 0.025 \cdot \max(0,\, -S_g),\; 0.03,\; 0.12\big)$$

- **Station A (`GBZB-575` Lantern Dock, $Z_s=3, F_s=4, S_g=+0.8$):** $\tau_A = 0.08 - 0.030 - 0.016 + 0 = \mathbf{0.034}$ (`3.4%`)
- **Station B (`GBZB-575` Rimside Dock, $Z_s=3, F_s=1, S_g=+0.8$):** $\tau_B = 0.08 - 0 - 0.016 + 0 = \mathbf{0.064}$ (`6.4%`) — *ท่าเดียวกับ A แต่มี Faction เดียว จึงซื้อขายแพงกว่า A เล็กน้อย!*
- **Outpost Z-10 (`TNWZ-441` P3 S1, $Z_s=1, F_s=2, S_g=-0.4$):** $\tau_{Z10} = 0.08 - 0.010 - 0 + 0.010 = \mathbf{0.080}$ (`8.0%`)
- **High-Tech (`FBQZ-441` P4 S0, $Z_s=3, F_s=3, S_g=-0.6$):** $\tau_{\text{FBQZ}} = 0.08 - 0.020 - 0.016 + 0.015 = \mathbf{0.059}$ (`5.9%`)

#### (2) สูตรแปลงค่า $A_{\text{prod}}(i, s)$, ฐานอุปทาน $S_0(i, s)$ และฐานอุปสงค์ $D_0(i, s)$ แยกตามตระกูล

| ตระกูล | ค่าความถนัดผลิต $A_{\text{prod}}(i, s)$ *(ต่ำ = ผลิตเองได้ถูก, สูง = ต้องนำเข้า)* | ฐานอุปทานเริ่มต้น $S_0(i, s)$ | ฐานอุปสงค์เริ่มต้น $D_0(i, s)$ |
|---|---|---|---|
| **`MAT`** | $\operatorname{clamp}(1.25 - 0.08 M_g - 0.10 \cdot \text{HasRing}_p + 0.05 T_s,\; 0.65,\; 1.75)$ | $60 + 25 M_g + 30 \cdot \text{HasRing}_p$ | $60 + 20 Z_s + 15 T_s$ |
| **`GAS`** | $\operatorname{clamp}(1.30 - 0.45 \cdot \text{IsGas}_p + 0.04 T_s - 0.05 Z_s,\; 0.65,\; 1.70)$ | $50 + 140 \cdot \text{IsGas}_p + 15 Z_s$ | $80 + 25 Z_s + 12 T_s + 25 \cdot \text{OnGround}_p$ |
| **`ELC`** | $\operatorname{clamp}(1.15 - 0.09 (T_s - T_{\text{req}}(i)),\; 0.65,\; 1.65)$ | $50 + 25 \cdot \max(0,\, T_s - T_{\text{req}}(i) + 1)$ | $70 + 20 Z_s + 10 F_s + 15 \cdot \max(0,\, T_{\text{req}}(i) - T_s)$ |
| **`BIO`** | $\operatorname{clamp}(1.45 - 0.65 L_p + 0.15 \cdot \text{OnGround}_p,\; 0.70,\; 1.75)$ | $40 + 160 L_p$ | $60 + 30 Z_s + 50(1 - L_p) + 30 \cdot \text{OnGround}_p$ |
| **`ANO`** | $\operatorname{clamp}(1.10 + 0.20 S_g + 0.05 T_s,\; 0.75,\; 1.60)$ | $40 + 35(1 - S_g) + 10 M_g$ | $50 + 18 T_s + 15 F_s$ |

*(ค่า $E_{\text{event}}(g, t)$ มีค่าปกติ `1.00` และแปรผันใน $[0.75, 1.50]$ เมื่อเกิด World Event เช่น Solar Storm ขาดแคลน `GAS` หรือ Piracy Surge ที่ `ELC` พุ่ง)*

---

### 2.3 กฎ Supply Shock, Price Decay / Saturation และ Mean Reversion

เพื่อป้องกันผู้เล่นวิ่งขายของชนิดเดิมซ้ำๆ ที่ท่าเดียวจนทำลายความท้าทาย เกมใช้กลไกพลวัต 3 ชั้น:

1. **Batch Slippage (แรงกระแทกการขายล็อตใหญ่ทันที):**
   เมื่อผู้เล่นขายจำนวน $Q$ หน่วยในธุรกรรมเดียว หาก $Q > 3$ หน่วย ระบบจะคำนวณราคาเฉลี่ยด้วยจุดกึ่งกลาง $S_{\text{eff}} = S_{\text{supply}} + 0.5 \cdot Q$ และบันทึก $S_{\text{supply}}(t^+) = S_{\text{supply}}(t) + Q$ ทันที ทำให้สถานีเล็ก ($S_0 \approx 65$) ราคาตกไวกว่าท่าใหญ่ ($S_0 \approx 235$) อย่างเป็นธรรมชาติ
2. **Route Saturation Penalty (การอิ่มตัวเมื่อเทขายซ้ำ):**
   - ถ้า $S_{\text{supply}}(i, s, t) > 1.35 \cdot S_0(i, s)$ ต่อเนื่อง ระบบจะลดอัตราส่วนความต้องการลงชั่วคราว และติดป้ายในหน้า Ledger ว่า `MARKET SATURATED (-15%..35% Demand)`
   - สำหรับผู้เล่นที่ขายสินค้าเดิมซ้ำติดกัน $\ge 3$ เที่ยวที่ท่าเดิม โดยไม่สลับเส้นทาง $D_{\text{demand}}$ จะลดลงชั่วคราว $-10\%$ ต่อรอบ (เพดานต่ำสุด $0.60 \cdot D_0$)
3. **Supply Shock (ช็อกจากการซื้อกว้าน/กู้ภัย):**
   - เมื่อผู้เล่นซื้อเหมาจน $S_{\text{supply}} < 0.40 \cdot S_0$ ราคาซื้อจะดีดตัวตาม $(D/S)^{\gamma_i}$ และสถานีจะสร้าง **Urgent Procurement Contract** สำหรับสินค้านั้นขึ้นมาแทน (เปลี่ยนวิกฤตขาดแคลนเป็นโอกาสรับจ้างขน!)
4. **Mean Reversion Recovery Rate (การฟื้นตัวกลับสู่สมดุล):**
   สถานีจะค่อยๆ ดูดซับสต็อกส่วนเกินและผลิตเติมส่วนที่ขาดกลับสู่ $S_0, D_0$ ทั้งตาม **จำนวน Jump ($\Delta J$)** และ **เวลาในเกม ($\Delta t_{\text{hr}}$)**:
   $$S_{\text{supply}}(i, s, t + \Delta J) = S_0(i, s) + \big(S_{\text{supply}}(i, s, t) - S_0(i, s)\big) \cdot e^{-\lambda_{\text{jump}}(Z_s, F_s) \cdot \Delta J}$$
   $$\lambda_{\text{jump}}(Z_s, F_s) = 0.12 \cdot Z_s + 0.04 \cdot F_s, \qquad \lambda_{\text{hr}}(Z_s, F_s) = 0.25 \cdot \lambda_{\text{jump}}(Z_s, F_s)$$
   - **Station A (`Z=3, F=4`):** $\lambda_{\text{jump}} = 0.52$ → ฟื้นตัว **~40.5% ต่อ Jump** (ท่าใหญ่หมุนเวียนสินค้าเร็ว)
   - **Outpost Z-10 (`Z=1, F=2`):** $\lambda_{\text{jump}} = 0.20$ → ฟื้นตัวเพียง **~18.1% ต่อ Jump**! หากผู้เล่นขน `GAS`/`BIO` ไปเทขายที่ Z-10 จนล้นตลาด ผู้เล่นถูกจูงใจให้ออกไปสำรวจ Outpost ใหม่ใน 1,000 ระบบดาวแทนการวิ่งวนอยู่จุดเดียว

---

### 2.4 ตารางราคาอ้างอิงจริงจาก `galaxies.json` (3 สถานีแกนหลัก)

ค่าที่คำนวณจริงจากสมการหัวข้อ 2.1–2.2 โดยตั้งต้น $S=S_0, D=D_0, E_{\text{event}}=1.0$:

| สินค้า (ID) | $P_{\text{base}}$ | Station A: `GBZB-575` ($\tau=3.4\%$) <br> `Buy` / `Sell` (`P`) | Outpost Z-10: `TNWZ-441` ($\tau=8.0\%$) <br> `Buy` / `Sell` (`P`) | High-Tech: `FBQZ-441` ($\tau=5.9\%$) <br> `Buy` / `Sell` (`P`) | เส้นทาง Arbitrage เด่น (Gross Multiplier) |
|---|---|---|---|---|---|
| `GAS_T0` **Cryo-Gas** | `16` | **`10.15`** / `9.48` (`9.81`) | `51.54` / **`43.91`** (`47.72`) | `57.39` / **`50.99`** (`54.19`) | `A → Z-10` (**4.33×**) / `A → FBQZ` (**5.02×**) |
| `GAS_T1` **Warp Cells** | `48` | **`30.44`** / `28.44` (`29.44`) | `154.63` / **`131.72`** (`143.17`) | `172.16` / **`152.98`** (`162.57`) | `A → Z-10` (**4.33×**) / `A → FBQZ` (**5.03×**) |
| `BIO_T0` **Hydro-Ration** | `18` | **`14.78`** / `13.80` (`14.29`) | `38.79` / **`33.05`** (`35.92`) | `28.02` / `24.90` (`26.46`) | `A → Z-10` (**2.24×**) |
| `BIO_T1` **Cryo-Med Gel** | `55` | **`45.15`** / `42.18` (`43.67`) | `118.53` / **`100.97`** (`109.75`) | `85.63` / `76.09` (`80.86`) | `A → Z-10` (**2.24×**) |
| `MAT_T0` **Scrap Metal** | `10` | **`6.50`** / `6.08` (`6.29`) | **`11.87`** / `10.11` (`10.99`) | `34.93` / **`31.04`** (`32.98`) | `Z-10 → FBQZ` (**2.61×**) / `A → FBQZ` (**4.78×**) |
| `MAT_T1` **Refined Alloy** | `38` | **`24.72`** / `23.09` (`23.90`) | **`45.10`** / `38.42` (`41.76`) | `132.73` / **`117.94`** (`125.33`) | `Z-10 → FBQZ` (**2.62×**) / `A → FBQZ` (**4.77×**) |
| `MAT_T2` **Titanium Comp.** | `115` | **`74.80`** / `69.88` (`72.34`) | **`136.49`** / `116.27` (`126.38`) | `401.68` / **`356.92`** (`379.30`) | `Z-10 → FBQZ` (**2.62×**) / `A → FBQZ` (**4.77×**) |
| `ELC_T0` **Sensor Core** | `40` | `68.74` / **`64.22`** (`66.48`) | `53.80` / `45.83` (`49.82`) | **`33.54`** / `29.80` (`31.67`) | `FBQZ → A` (**1.91×**) |
| `ELC_T1` **Nav-Logic** | `95` | `243.79` / **`227.76`** (`235.78`) | `190.65` / `162.40` (`176.53`) | **`108.40`** / `96.32` (`102.36`) | `FBQZ → A` (**2.10×**) |
| `ELC_T2` **Quantum Trans.** | `260` | `806.70` / **`753.65`** (`780.17`) | `807.25` / `687.66` (`747.45`) | **`423.81`** / `376.59` (`400.20`) | `FBQZ → A` (**1.78×**, `+329.84 Cr/u`) |
| `ANO_T0` **Signal Report** | `45` | `66.67` / `62.28` (`64.48`) | `64.91` / `55.29` (`60.10`) | `104.33` / **`92.70`** (`98.52`) | `0 Cargo` Data → ขายที่ `FBQZ` (**+92.70 Cr**) |
| `ANO_T1` **Blackbox** | `120` | `177.78` / `166.09` (`171.94`) | `173.09` / `147.45` (`160.27`) | `278.21` / **`247.21`** (`262.71`) | `0 Cargo` Data → ขายที่ `FBQZ` (**+247.21 Cr**) |

---

## 3. กรณีศึกษาตัวเลขจริง: เส้นทาง Station A (`GBZB-575`) → Outpost Z-10 (`TNWZ-441`) → High-Tech (`FBQZ-441`)

### 3.1 พิกัดจริงจาก `galaxies.json`, ระยะทาง 3D และสมการเชื้อเพลิงวาร์ป

- **Origin `GBZB-575` (Index 0):** $\text{Pos} = (8.830953,\, -4.691938,\, 20.87922)$, $S_g = +0.8$, $M_g = 6$, Planet 3 (`Gas`, $L_p = 0.9$) → Station A `Lantern Dock` ($Z_s=3, F_s=4, T_s=1$)
- **Frontier `TNWZ-441` (Index 10, Sector Z-10):** $\text{Pos} = (-4.503766,\, 14.307903,\, -27.065678)$, $S_g = -0.4$, $M_g = 4$, Planet 3 (`None`, $L_p = 0.4$, `StationOnGround = true`) → Station 1 `Outpost Z-10` ($Z_s=1, F_s=2, T_s=3$)
- **Null-Sec High-Tech `FBQZ-441` (Index 2):** $\text{Pos} = (4.162776,\, 9.092376,\, 20.4656)$, $S_g = -0.6$, $M_g = 1$ *(ขาดแคลนแร่ดิบ!)*, Planet 4 (`None`, $L_p = 0.8$, `StationOnGround = true`) → Station 0 ($Z_s=3, F_s=3, T_s=7$)

**ระยะทางวาร์ป 3 มิติ ($D_{AB}$):**
- **Leg 1 ($A \to Z\text{-}10$):** $D_{A,Z10} = \sqrt{(-4.5038 - 8.8310)^2 + (14.3079 - (-4.6919))^2 + (-27.0657 - 20.8792)^2} = \mathbf{53.27\;\text{map units}}$
- **Leg 2 ($Z\text{-}10 \to \text{FBQZ}$):** $D_{Z10,\text{FBQZ}} = \sqrt{(4.1628 - (-4.5038))^2 + (9.0924 - 14.3079)^2 + (20.4656 - (-27.0657))^2} = \mathbf{48.60\;\text{map units}}$
- **Leg 3 ($\text{FBQZ} \to A$):** $D_{\text{FBQZ},A} = \sqrt{(8.8310 - 4.1628)^2 + (-4.6919 - 9.0924)^2 + (20.8792 - 20.4656)^2} = \mathbf{14.56\;\text{map units}}$

**พารามิเตอร์เชื้อเพลิงวาร์ปและราคาปั๊มสถานี:**
- $F_{\text{base}} = 1.0\;\text{Cells / map unit}$, Standard Drive $\eta_{\text{drive}} = 1.0$, $M_{\text{dry}} = 100\;\text{t}$
- ราคาเชื้อเพลิงต่อ `1 Warp Cell` ผูกตรงกับราคาซื้อ `Stabilized Warp Cells` (`GAS_T1`, $100\;\text{Cells/unit}$) ของแต่ละสถานี:
  - Station A (`GBZB-575`): **`0.3044 Cr/Cell`**
  - Outpost Z-10 (`TNWZ-441`): **`1.5463 Cr/Cell`** *(แพงกว่า Station A ถึง 5.08 เท่า!)*
  - High-Tech (`FBQZ-441`): **`1.7216 Cr/Cell`**

---

### 3.2 (ก) การเล่นตามกรอบปกติ: สัญญาในระบบ A ↔ B (`GBZB-575`)

- **ยานและทุนเริ่มต้น:** `StandardShip` ($M_{\text{dry}} = 100\;\text{t}$, `CargoCap = 3`, $M_{\text{modules}} = 0\;\text{t}$), เงินทุนเริ่มต้น `40 Cr`
- **กลไก:** รับพัสดุสัญญา (`1 Contract Slot`, กินพื้นที่ cargo `0` หน่วย) บินภายในระบบ `GBZB-575` จาก **Station A (ท่าโคมไฟ)** ↔ **Station B (ท่าริมวง)**
- **ผลลัพธ์:**
  - เที่ยวที่ 1 (A → B): รับ **`+70.00 Cr`** (ยอดรวม `110 Cr`) *(หากแวะเก็บซาก `2 Scrap + 1 Sensor Core` นำมาคราฟต์ `Basic Scanner Mk.I` จ่าย `100 Cr` เหลือ `10 Cr`)*
  - เที่ยวที่ 2 (B → A): รับ **`+70.00 Cr`** (ยอดรวม `180 Cr` ซื้อเครื่องสแกนได้พอดี)
  - หลังติดเครื่องสแกน: สัญญา A ↔ B (`+70 Cr`) + `Signal Report` (`+45 Cr`) = **`+70.00` ถึง `+115.00 Cr / เที่ยว`**
- **ข้อดี / ข้อจำกัด:** ปลอดภัย 100% (`SecurityLevel = +0.8`), ไม่เสีย `Warp Fuel`, แต่เพดานรายได้โตช้าและต้องวิ่งวนหลายรอบเพื่อเก็บเงินซื้อโมดูลหรือยานใหม่

---

### 3.3 (ข-เบื้องต้น) ก้าวแรกของการค้นพบนอกกรอบด้วย `StandardShip` 3 ช่อง (`A → Z-10`)

สมมติผู้เล่นเพิ่งผ่าน Prologue (มีเงินทุน ~`155 Cr` บน `StandardShip` เดิม `CargoCap = 3`, $M_{\text{modules}} = 0\;\text{t}$) แล้วสังเกตบนแผนที่ดาวว่า `TNWZ-441` (`Outpost Z-10`) เป็น **Low-Sec ดาวหินที่มี `LifeRate` ต่ำ (`0.4`)** จึงลองซื้อ **`3x Cryo-Med Gel` (`BIO_T1`)** จาก Station A (`LifeRate = 0.9`) เสี่ยงบินข้ามระบบไปขายเองโดยไม่มีเควสต์บอก:
1. **ต้นทุนซื้อสินค้าที่ Station A:** $3 \times 45.15 = \mathbf{135.45\;\text{Cr}}$
2. **มวลและเชื้อเพลิงวาร์ป:** $M_{\text{total}} = 100 + 0 + (3 \times 5) = 115\;\text{t} \implies \mu = \frac{100}{115} = 0.8696$
   $$F_{\text{warp}} = 1.0 \times 53.27 \times (0.8696)^{-0.65} \times 1.0 = \mathbf{58.34\;\text{Cells}}$$
   ค่าเชื้อเพลิงที่เติมจาก Station A = $58.34 \times 0.3044 = \mathbf{17.76\;\text{Cr}}$ *(รวมทุนจ่าย `153.21 Cr`)*
3. **ขายที่ Outpost Z-10:** $3 \times 100.97 = \mathbf{302.91\;\text{Cr}}$
4. **กำไรสุทธิหลังหักต้นทุน+น้ำมัน:** $302.91 - 135.45 - 17.76 = \mathbf{+149.70\;\text{Cr}}$ ใน **1 Jump เดียว** (**2.14×** ของการวิ่ง A ↔ B!) พร้อมปลดล็อก First Discovery Callout

---

### 3.4 (ข) เส้นทางสามเหลี่ยม Arbitrage เต็มรูปแบบ — โหลดปกติ ($\rho_{\text{cargo}} = 1.00$, $\pi = 1.00$)

**โครงสร้างยานอ้างอิง:** `StandardShip` ติดตั้ง `Cargo Rack Mk.I` (`CargoCap = 5 Units`, $M_{\text{dry}} = 100\;\text{t}$, $M_{\text{modules}} = 5\;\text{t}$). บรรทุกเต็มพิกัดปกติ **`5/5 Units`** ($M_{\text{cargo}} = 25\;\text{t}$, $M_{\text{total}} = 130\;\text{t}$, $\mu = \frac{100}{130} = \mathbf{0.7692}$, $\mu^{-0.65} = 1.1859$, Spool Multiplier $= 1.00\times$).

1. **Leg 1: Station A (`GBZB-575`) → Outpost Z-10 (`TNWZ-441`), $D = 53.27$**
   - **สินค้า:** `5x Stabilized Warp Cells` (`GAS_T1`) — *อาศัยความได้เปรียบ `Gas Giant` ของ A ส่งไปยังดาวหิน Z-10*
   - ซื้อที่ A ($\tau_A = 3.4\%$): $5 \times 30.44 = \mathbf{152.20\;\text{Cr}}$
   - Warp Fuel: $F_{\text{warp}} = 1.0 \times 53.27 \times (0.7692)^{-0.65} = \mathbf{63.18\;\text{Cells}} \times 0.3044 = \mathbf{19.23\;\text{Cr}}$
   - ขายที่ Z-10 ($\tau_{Z10} = 8.0\%$): $5 \times 131.72 = \mathbf{658.60\;\text{Cr}}$
   - **กำไรสุทธิ Leg 1:** $658.60 - 152.20 - 19.23 = \mathbf{+487.17\;\text{Cr}}$
2. **Leg 2: Outpost Z-10 (`TNWZ-441`) → High-Tech (`FBQZ-441`), $D = 48.60$**
   - **สินค้า:** `5x Refined Alloy Plate` (`MAT_T1`) — *อาศัยที่ `FBQZ-441` มี `MiningSites = 1` ขาดแคลนแร่หนักมาก*
   - ซื้อที่ Z-10 ($\tau_{Z10} = 8.0\%$): $5 \times 45.10 = \mathbf{225.50\;\text{Cr}}$
   - Warp Fuel (เติมที่ปั๊ม Z-10): $F_{\text{warp}} = 1.0 \times 48.60 \times (0.7692)^{-0.65} = \mathbf{57.64\;\text{Cells}} \times 1.5463 = \mathbf{89.13\;\text{Cr}}$
   - ขายที่ `FBQZ-441` ($\tau_{\text{FBQZ}} = 5.9\%$): $5 \times 117.94 = \mathbf{589.70\;\text{Cr}}$
   - **กำไรสุทธิ Leg 2:** $589.70 - 225.50 - 89.13 = \mathbf{+275.07\;\text{Cr}}$
3. **Leg 3: High-Tech (`FBQZ-441`) → Station A (`GBZB-575`), $D = 14.56$**
   - **สินค้า:** `5x Nav-Logic Circuit` (`ELC_T1`) — *ขนเทคโนโลยีจาก `Tech 7` กลับมาขายใน `Tech 1`*
   - ซื้อที่ `FBQZ-441` ($\tau_{\text{FBQZ}} = 5.9\%$): $5 \times 108.40 = \mathbf{542.00\;\text{Cr}}$
   - Warp Fuel (เติมที่ `FBQZ-441`): $F_{\text{warp}} = 1.0 \times 14.56 \times (0.7692)^{-0.65} = \mathbf{17.27\;\text{Cells}} \times 1.7216 = \mathbf{29.73\;\text{Cr}}$
   - ขายที่ Station A ($\tau_A = 3.4\%$): $5 \times 227.76 = \mathbf{1,138.80\;\text{Cr}}$
   - **กำไรสุทธิ Leg 3:** $1,138.80 - 542.00 - 29.73 = \mathbf{+567.07\;\text{Cr}}$

- **รวมกำไรสุทธิทั้งสามเหลี่ยม (ข):** $487.17 + 275.07 + 567.07 = \mathbf{+1,329.31\;\text{Cr}}$ (**เฉลี่ย `+443.10 Cr / Jump`**, สูงกว่าสัญญา A ↔ B ถึง **6.33 เท่า**)

---

### 3.5 (ค) กรณีจัดเต็ม: Cargo Overcap ($\rho_{\text{cargo}} = 1.40$) + Purity Overcap ($\pi = 1.50$)

ผู้เล่นยกระดับการเสี่ยงโดยยัดสินค้า **`7/5 Units`** ($\rho_{\text{cargo}} = 7/5 = \mathbf{1.40}$, $\Delta\rho_{\text{cargo}} = \mathbf{0.40}$) และใช้ Workshop กลั่น Purity $\pi = 1.50$ ($\text{Sale Mult} = 1.50^{1.35} = \mathbf{1.7287}$) สำหรับสินค้าแปรรูปใน Leg 1 และ Leg 2:

**ค่าฟิสิกส์เมื่อ Cargo Overcap ($\rho_{\text{cargo}} = 1.40$):**
- **มวลบรรทุกถ่วงน้ำหนัก:** 5 ช่องปกติ ($5 \times 5 = 25\;\text{t}$) + 2 ช่องเกิน ($2 \times 5 \times 1.6 = 16\;\text{t}$) $= \mathbf{41\;\text{t}}$
- **มวลรวมและอัตราส่วนมวล:** $M_{\text{total}} = 100 + 5 + 41 = \mathbf{146\;\text{t}}$, $\mu = \frac{100}{146} = \mathbf{0.6849}$ ($\mu^{-0.65} = 1.2788$)
- **เวลาชาร์จวาร์ป (Warp Spool Penalty):** $\times (1 + 1.8 \cdot 0.40) = \mathbf{1.72\times}$ *(เสี่ยงต่อการถูกดักปล้นใน Low/Null-Sec ระหว่างรอ Spool!)* และต้องระวังแรง G ขณะเลี้ยว

1. **Leg 1 Overcap (`A → Z-10`, $D = 53.27$): `7x Stabilized Warp Cells` ($\pi = 1.50$)**
   - กลั่นเองที่ Station A: ใช้ `3x Cryo-Gas` (`3 × 10.15 = 30.45`) + ค่ากลั่น Overcap (`12 × 2.25 = 27.00`) = `57.45 Cr/u` $\implies$ ต้นทุน 7 หน่วย = **`402.15 Cr`**
   - Warp Fuel: $F_{\text{warp}} = 1.0 \times 53.27 \times (0.6849)^{-0.65} = \mathbf{68.13\;\text{Cells}} \times 0.3044 = \mathbf{20.74\;\text{Cr}}$
   - ขายที่ Z-10 ($\pi = 1.50$): ราคาต่อหน่วย $131.72 \times 1.7287 = 227.71\;\text{Cr}$ $\implies 7 \times 227.71 = \mathbf{1,593.97\;\text{Cr}}$
   - **กำไรสุทธิ Leg 1:** $1,593.97 - 402.15 - 20.74 = \mathbf{+1,171.08\;\text{Cr}}$
2. **Leg 2 Overcap (`Z-10 → FBQZ-441`, $D = 48.60$): `7x Refined Alloy Plate` ($\pi = 1.50$)**
   - กลั่นเองที่ Outpost Z-10: ใช้ `3x Scrap Metal` (`3 × 11.87 = 35.61`) + ค่ากลั่น Overcap (`9.50 × 2.25 = 21.38`) = `56.99 Cr/u` $\implies$ ต้นทุน 7 หน่วย = **`398.93 Cr`**
   - Warp Fuel (เติมที่ Z-10): $F_{\text{warp}} = 1.0 \times 48.60 \times (0.6849)^{-0.65} = \mathbf{62.15\;\text{Cells}} \times 1.5463 = \mathbf{96.10\;\text{Cr}}$
   - ขายที่ `FBQZ-441` ($\pi = 1.50$): ราคาต่อหน่วย $117.94 \times 1.7287 = 203.88\;\text{Cr}$ $\implies 7 \times 203.88 = \mathbf{1,427.16\;\text{Cr}}$
   - **กำไรสุทธิ Leg 2:** $1,427.16 - 398.93 - 96.10 = \mathbf{+932.13\;\text{Cr}}$
3. **Leg 3 Overcap (`FBQZ-441 → A`, $D = 14.56$): `7x Nav-Logic Circuit` ($\pi = 1.00$ ซื้อตรง)**
   - ซื้อที่ `FBQZ-441`: $7 \times 108.40 = \mathbf{758.80\;\text{Cr}}$
   - Warp Fuel (เติมที่ `FBQZ-441`): $F_{\text{warp}} = 1.0 \times 14.56 \times (0.6849)^{-0.65} = \mathbf{18.62\;\text{Cells}} \times 1.7216 = \mathbf{32.06\;\text{Cr}}$
   - ขายที่ Station A: $7 \times 227.76 = \mathbf{1,594.32\;\text{Cr}}$
   - **กำไรสุทธิ Leg 3:** $1,594.32 - 758.80 - 32.06 = \mathbf{+803.46\;\text{Cr}}$

- **รวมกำไรสุทธิทั้งสามเหลี่ยม (ค):** $1,171.08 + 932.13 + 803.46 = \mathbf{+2,906.67\;\text{Cr}}$ (**เฉลี่ย `+968.89 Cr / Jump`**, มากกว่าโหลดปกติ **2.19×** และมากกว่า A ↔ B ถึง **13.84×**)

> **Pro Tip — Fuel Arbitrage:** ใน Leg 2 (ทั้งกรณี ข และ ค) ผู้เล่นต้องจ่ายค่าน้ำมันที่ Z-10 แพงถึง `89.13–96.10 Cr` หากผู้เล่นแอบนำ `1x Stabilized Warp Cells` (`100 Cells`) ที่ซื้อจาก Station A ในราคาแค่ `30.44 Cr` ติดตัวมาเติมเองก่อนวาร์ปเข้า Null-Sec จะช่วยประหยัดค่าเชื้อเพลิงได้ทันที **`58.69–65.66 Cr`**!

---

### 3.6 ตารางเปรียบเทียบสรุปผลทั้ง 4 กรณี

| ตัวชี้วัด | (ก) วิ่งปกติ `A ↔ B` (3 เที่ยว) | (ข-เบื้องต้น) `StandardShip` 3 ช่อง (`A → Z-10`) | (ข) สามเหลี่ยม Arbitrage (`5/5`, $\rho=1.0, \pi=1.0$) | (ค) Overcap Triangle (`7/5`, $\rho=1.4, \pi=1.5$) |
|---|---|---|---|---|
| **Mass Ratio ($\mu$)** | `1.0000` (พัสดุ 0 t) | `0.8696` (`115 t`) | `0.7692` (`130 t`) | `0.6849` (`146 t` weighted) |
| **Warp Fuel รวม** | `0 Cells` (`0 Cr`) | `58.34 Cells` (`17.76 Cr`) | `138.09 Cells` (`138.09 Cr`) | `148.90 Cells` (`148.90 Cr`) |
| **Warp Spool / Risk** | `1.00×` · High-Sec `+0.8` | `1.00×` · Low-Sec `-0.4` | `1.00×` · Low/Null-Sec | **`1.72×`** · Hull Stress + Null-Sec Ambush |
| **ต้นทุนสินค้า + ค่ากลั่น** | `0 Cr` | `135.45 Cr` | `919.70 Cr` | `1,559.88 Cr` |
| **รายได้ขายรวม** | `+210.00 Cr` | `302.91 Cr` | `2,387.10 Cr` | `4,615.45 Cr` |
| **กำไรสุทธิ (Net Profit)** | **`+210.00 Cr`** | **`+149.70 Cr`** | **`+1,329.31 Cr`** | **`+2,906.67 Cr`** |
| **กำไรเฉลี่ย / เที่ยว (Jump)** | **`+70.00 Cr`** (`1.00×`) | **`+149.70 Cr`** (`2.14×`) | **`+443.10 Cr`** (`6.33×`) | **`+968.89 Cr`** (`13.84×`) |

---

### 3.7 Auto-Route Trade Corridor & Fuel-Stop Economics (เส้นทาง `GBZB-575` → `TNWZ-441`)

เมื่อนำระบบ **EVE-Style Auto-Route** (`MaxJumpRange` ฐาน $R_{\text{jump,base}} = 35.0\;\text{map units}$, $R_{\text{jump,eff}} = R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}})$) มาจับคู่กับข้อมูลจริงใน `galaxies.json` เส้นทางค้าขาย `GBZB-575` (`Station A`, $S_g = +0.8$) → `TNWZ-441` (`Outpost Z-10`, $S_g = -0.4$, $D_{A,Z10} = 53.27$) จะแตกออกเป็น **3 ทางเลือกเชิงกลยุทธ์ที่สมดุลระหว่างเวลา เชื้อเพลิง และความเสี่ยง:**

| โปรไฟล์เส้นทาง | เงื่อนไขระยะกระโดด ($R_{\text{jump,eff}}$) | ลำดับระบบดาวจริง (`galaxies.json`) | จำนวน Hop & ระยะรวม | เชื้อเพลิง ($\mu = 0.7692$, Cap `5/5`) | เศรษฐศาสตร์และความเสี่ยง |
|---|---|---|---|---|---|
| **1. `Shortest` ($\lambda_{\text{safe}} = 0$)** | `35.0` (`StandardShip`) | `GBZB-575[0, +0.8]` → `LPJZ-330[4, -0.8]` → `TNWZ-441[10, -0.4]` | **2 Hops** (`31.07 + 24.07 = 55.14 u`) | **`65.39 Cells`** (`19.91 Cr` @ A) | ตัดผ่าน **Null-Sec `LPJZ-330` ($S_g = -0.8$)** เสี่ยงถูกดักปล้นสูง (**ไม่ควรเปิด `[V]` Autopilot**) แต่กินเชื้อเพลิงเพิ่มจาก Direct แค่ `+1.87` base units และทำกำไรต่อนาทีสูงสุด |
| **1b. `Overcap Re-Plot` ($\rho_c = 1.50$)** | `31.06` (`S3` $\mu = 0.7874$) | `GBZB-575[0]` → `FBQZ-441[2, -0.6]` → `LPJZ-330[4, -0.8]` → `TNWZ-441[10]` | **3 Hops** (`14.56 + 29.20 + 24.07 = 67.82 u`) | **`79.22 Cells`** *(ที่ $\mu=0.7874$)* | เมื่อยัด Cargo Overcap จน $R_{\text{jump,eff}} = 31.06 < 31.07$ ระบบจะ **re-plot อัตโนมัติ** อ้อมผ่าน `FBQZ-441` เพื่อลดระยะต่อก้าว แลกกับต้องใช้เชื้อเพลิงเพิ่มและผ่านจุดเสี่ยง `2` แห่ง |
| **2. `Prefer Safe` ($\lambda_{\text{safe}} = 8.0$)** | `35.0` (`StandardShip`) | `GBZB-575[0, +0.8]` → `TIQX-101[17, +0.6]` → `VQCU-140[19, +0.3]` → `YJCT-632[9, +0.1]` → `TNWZ-441[10, -0.4]` | **4 Hops** (`15.39 + 30.16 + 15.67 + 17.06 = 78.28 u`) | **`92.84 Cells`** (`28.26 Cr` @ A, **+47%** เทียบ Direct) | เลี่ยง Null-Sec `-0.8` ทั้งหมด ปลอดภัยสำหรับ **`[V]` Autopilot** และสินค้าแพง • **ข้อควรระวัง:** `VQCU-140[19]` และ `YJCT-632[9]` **มี `0 Stations`** จึงต้องเติมให้เต็มที่ `GBZB-575` หรือแวะ **`TIQX-101[17]` (4 Stations)** รวมถึงพก `Stabilized Warp Cells` สำรอง |
| **3. `Long-Range Direct`** | $\ge 55.0$ (`Warp Drive Mk.II` / `Nav-Logic`) | `GBZB-575[0]` → `TNWZ-441[10]` *(กระโดดตรง 1 ก้าว)* | **1 Hop** (`53.27 u`) | **`63.18 Cells`** (`19.23 Cr` @ A) | **ตรงกับตัวเลขกรณีศึกษา (ข)/(ค) ในหัวข้อ 3.4–3.5 ทุกประการ** ประหยัดเวลาและไม่ต้องแวะจุดอันตรายระหว่างทาง |

**Multi-Waypoint Queue & Loop Route สำหรับการค้าแบบวนรอบ:**
- ใน `GalaxyMap` ผู้เล่นสามารถกด `Set Destination` ที่ `Outpost Z-10`, กด `Shift+Click (Add Waypoint)` ที่ `FBQZ-441`, แล้วเปิด **`Loop Route`** กลับสู่ `GBZB-575` (พร้อมบันทึกใน `5 Saved Route Slots`) เพื่อผูกวงจรสามเหลี่ยม `A -> Z-10 -> FBQZ-441 -> A` ให้ทำงานต่อเนื่องใน `SystemView`
- เมื่อเข้าสู่ `SystemView` HUD จะแสดงแถบ **Route Strip** มุมซ้ายบนและกรอบ **Outgoing Warp Vector Bracket** ที่ขอบจอ ผู้เล่นเพียงกด **`[J]` Chain-Jump** ต่อเนื่องทุกครั้งที่ถึงระบบคั่นกลาง หรือเปิด **`[V]` Autopilot** ในช่วง High/Mid-Sec โดยไม่ต้องสลับกลับไปเปิด `GalaxyMap` ซ้ำๆ ลดเวลาต่อรอบ Triangle และเพิ่ม **`Cr/minute`** ของการเล่น Loop ค้าขายอย่างชัดเจน

---

## 4. การออกแบบ "Feel-Good Money Flow" และสมดุล Sink–Faucet

การหาเงินในเกม Simulation จะไม่น่าเบื่อแบบงานส่งของซ้ำซาก ถ้าตัวเลขที่ไหลเข้ากระเป๋าบอกผู้เล่นได้ว่า **"ความฉลาดและความกล้าของฉันคุ้มค่าแค่ไหน"**

### 4.1 5 เสาหลักทางจิตวิทยาความฟินตอนทำกำไร

1. **Payout Breakdown (แจกแจงที่มาของกำไรแบบเห็นเนื้อ):**
   ทุกครั้งที่กดขายหรือส่งมอบที่ท่า หน้าต่างธุรกรรมจะไม่โชว์แค่ตัวเลขสุทธิบรรทัดเดียว แต่แตกยอดให้เห็นเป็นขั้น (Animated Rolling Ticker 0.6 วินาที):
   - `Base Market Value` → `+ Arbitrage Spread` → `+ Purity Bonus (π^1.35)` → `+ Security Risk Premium` → `- Dock Tariff (τ_s)` → **`NET PROFIT`**
2. **Profit Margin Highlight (ไฮไลต์ส่วนต่างกำไรทันที):**
   แสดงเทียบราคาทุนเฉลี่ยที่ซื้อมา (`Avg Cost Basis`) กับราคาขายปัจจุบันของท่าเป็นแถบสี: กำไร `< 15%` แสดงสีขาวเทาปกติ, `15%–75%` แสดงสีเขียว Emerald, `> 100%` แสดงแถบสีม่วง Accent (`#8B6CFF`) พร้อมเปอร์เซ็นต์ ROI เช่น `+333% ROI`
3. **Arbitrage Multiplier Callouts (ป้ายประกาศความสำเร็จจากการสังเกตเอง):**
   เมื่อผู้เล่นขายสินค้าข้ามระบบที่มีส่วนต่างราคา $\ge 2.0\times$ (เช่น นำ `Cryo-Gas` จาก `GBZB-575` มาขายที่ `Outpost Z-10` ที่ **4.33×**) ระบบจะขึ้น Badge พิเศษ **`ARBITRAGE ×4.33 · SELF-DISCOVERED ROUTE`** และบันทึกเส้นทางนี้ลงใน Trade Ledger ส่วนตัวเพื่อให้ผู้เล่นรู้สึกภูมิใจว่า "ฉันอ่านเกมขาดเองโดยไม่มีไกด์จับมือทำ"
4. **Transaction Ledger Feedback & Recipe Impact Preview:**
   - อิงแนวคิดจาก [GameplayDesign.md](../GameplayDesign.md) (หน้า 3): ก่อนกดขายหรือถลุงทุกครั้ง UI จะเตือนผลกระทบต่อเป้าหมายที่ปักหมุดไว้ (เช่น *«ขาย 2 ชิ้น · +201.94 Cr · สูตร Cargo Rack Mk.I จะขาด Refined Alloy 1 ชิ้น»*)
   - หลังยืนยันทำรายการ ยอดเครดิตหลักหมุนขึ้นพร้อมเสียง Confirm Chord ที่โทนเสียงใสขึ้นตามระดับกำไร (`Tier 0 Chime` vs `High-Margin Resonance`)
5. **Risk–Reward Relief (ความโล่งใจเมื่อรอดเข้าท่าสำเร็จ):**
   หลังวิ่งผ่าน Low/Null-Sec หรือเข้าโหมด Cargo Overcap ($\rho = 1.40$) ที่มีเสียง Spool หอนและแถบเตือนความร้อน/Signature ตอนเทียบท่าสำเร็จ ระบบจะคายแรงกดดันทันทีด้วยเอฟเฟกต์ *"Docking Clamps Engaged — Cargo Secured"* ก่อนเปิดหน้าต่างขายของที่เต็มไปด้วยตัวเลขกำไรสีสด สร้างวงจร **Tension → Relief → Euphoria** ที่ทำให้ผู้เล่นอยากออกบินรอบถัดไปทันที

### 4.2 สมดุล Sink–Faucet ตั้งแต่ Tier 0 ถึง Open Cap (ป้องกันเงินเฟ้อ)

| ระยะเกม | แหล่งเงินเข้าหลัก (Faucets) | แหล่งดูดเงินออกที่มีความหมาย (Sinks) | กลไกกันเงินเฟ้อ (Anti-Inflation Valve) |
|---|---|---|---|
| **Tier 0 Prologue** (`40 → 300 Cr`) | สัญญา A ↔ B (`+70 Cr`), กู้ซาก (`60 Cr`), `Signal Report` (`+45 Cr`) | `Basic Scanner Mk.I` (`180` / `100 Cr`), เติมถังวาร์ปเตรียมออกนอกระบบ | รายได้ซากเริ่มต้นเก็บได้ครั้งเดียว; การซื้ออุปกรณ์ชิ้นแรกดูดเงินเกือบหมดกระเป๋า |
| **Early–Mid Game** (`300 → 15,000 Cr`) | Arbitrage ข้ามระบบ (`+150–1,300 Cr`), สัญญา Blackbox, ขุดแร่ | ซื้อ/คราฟต์โมดูล (`Cargo Rack`, `Deep Scanner`, `Heat Sink`), ค่าน้ำมันปลายทางแพง, ค่ากลั่น Purity $\pi$, ค่าซ่อม Hull จาก Overcap | **Route Saturation & Mean Reversion** บังคับให้เปลี่ยนเส้นทาง; ภาษี $\tau_s$ สูงในท่าเล็ก; ค่าเชื้อเพลิง $\mu^{-0.65}$ กินส่วนต่างเมื่อบรรทุกหนัก |
| **Late Game & Open Cap** (`15,000+ Cr`) | Cargo/Purity Overcap ($\rho > 1.5$, $\pi \to 2.0$), สัญญา Relay/Null-Sec, `ANO_T3` | ยานใหม่ราคาสูง, การอัปเกรด Open Cap (`250%+` Overcap Stabilizer), ค่าบำรุงรักษาโมดูล Overdrive (`Wear & Tear`), การลงทุนพัฒนา Outpost (`Supply-Chain Awakening`) | ต้นทุนค่ากลั่น $\propto \pi^2$ และความเสี่ยงเสีย Batch/ความเสียหายตัวถังสูงขึ้นแบบทวีคูณเมื่อดัน Overcap เกิน $150\%$; เงินถูกดูดเข้าโครงการระดับ Sector และ Ambition Charter |

### 4.3 ความเชื่อมโยงกับเอกสาร GDD อื่น (Cross-Reference)

- **ค่ามวล ความร้อน และ Overcap Curves:** อ้างอิงนิยามตัวแปรและสมการฟิสิกส์เต็มจาก [01_Attributes_Formulas_And_Overcap.md](01_Attributes_Formulas_And_Overcap.md)
- **Discovery Rules, Supply-Chain Awakening & Ambition Charters:** อ้างอิงการนำกำไรและทรัพยากรไปปลดล็อก Shadow Broker, ภารกิจลับ และเป้าหมายจบเกมจาก [03_CoreLoops_Goals_And_Discovery.md](03_CoreLoops_Goals_And_Discovery.md)
- **โครงสร้าง Data Schema (`ResourceDefinition`, `StationMarketState`) และ UI Ledger:** อ้างอิงการวางสถาปัตยกรรมใน `AstralDeep.Data` และหน้าต่าง Floating UI จาก [04_Technical_Parameters_And_UI_Flow.md](04_Technical_Parameters_And_UI_Flow.md)
