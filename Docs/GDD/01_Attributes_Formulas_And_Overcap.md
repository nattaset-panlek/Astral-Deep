# 01 — Attributes, Bidirectional Formulas & Overcap Systems

> **โปรเจกต์:** Astral Deep RENEW  
> **บทบาทเอกสาร:** คัมภีร์ตัวเลขพารามิเตอร์ยาน สมการแปลงค่าแบบไปมาได้ (Bidirectional Conversions) และระบบ Overcap กลางเกมถึงระดับ Open Cap  
> **เอกสารอ้างอิงที่เชื่อมโยง (Read-Only):** [GameplayDesign.md](../GameplayDesign.md) · [Architecture.md](../Architecture.md) · [ShipStats.cs](../../Assets/AstralDeep/Ships/Scripts/ShipStats.cs) · [Ship.cs](../../Assets/AstralDeep/Ships/Scripts/Ship.cs) · [DistanceUnits.cs](../../Assets/AstralDeep/Core/Scripts/DistanceUnits.cs)

---

## 0. ขอบเขต หน่วยมาตรฐาน และค่าคงที่อ้างอิง (Shared Design Backbone)

1. **หน่วยมาตรฐาน (`DistanceUnits.cs`):** $1\ \text{Unity unit} = 1\ \text{metre (m)}$ ระยะทาง $< 1000\ \text{m}$ แสดงเป็น `m` และ $\ge 1000\ \text{m}$ แสดงเป็น `km` ในระดับแผนที่กาแล็กซี (`GalaxyMap`) ใช้หน่วยพิกัด map units จาก `galaxies.json`
2. **สถาปัตยกรรม 2 โหมด (`Architecture.md`):** `GalaxyMap` และ `SystemView` แยกอิสระผ่าน `GameModeManager` ใน `AstralDeep.Core` ค่าสถานะยานใน `AstralDeep.Ships` ไม่ผูกกับ UI หรือ Input โดยตรง
3. **ระบบดาวอ้างอิงจาก `galaxies.json` (1,000 ระบบดาว, 2,358 สถานี):**
   - **Origin `GBZB-575` (Index 0):** พิกัด $(8.83, -4.69, 20.88)$, $S_g = +0.8$ (High-Sec), $6\ \text{MiningSites}$, Planet 3 (`Gas`, `LifeRate = 0.9`) มี **Station A — Lantern Dock** (ท่าโคมไฟ: `Size=3, Factions=4, Tech=1`) และ **Station B — Rimside Dock** (ท่าริมวง: `Size=3, Factions=1, Tech=2`)
   - **Frontier `TNWZ-441` (Index 10, Sector Z-10):** พิกัด $(-4.50, 14.31, -27.07)$, $S_g = -0.4$ (Low-Sec), $4\ \text{MiningSites}$, ระยะ 3 มิติจาก A $D_{A,Z10} = 53.27\ \text{map units}$, Planet 3 Station 1 = **Outpost Z-10** (`Size=1, Factions=2, Tech=3`)
   - **Null-Sec High-Tech `FBQZ-441` (Index 2):** พิกัด $(4.16, 9.09, 20.47)$, $S_g = -0.6$ (Null-Sec), $1\ \text{MiningSite}$, ระยะจาก A $D_{A,\text{FBQZ}} = 14.56\ \text{map units}$, Planet 4 Station 0 (`Size=3, Factions=3, Tech=7`)
4. **Tier 0 Prologue Baseline (`GameplayDesign.md`):**
   - `StartingCredits = 40 Cr`, สัญญาขนส่งในระบบ A $\leftrightarrow$ B = `+70 Cr`
   - ไอเท็ม Tier 0: `Scrap Metal` (`10 Cr`, `1 cargo`), `Sensor Core` (`40 Cr`, `1 cargo`), `Signal Report` (`45 Cr`, `0 cargo`), `Basic Scanner Mk.I` (ซื้อ `180 Cr` หรือประกอบ `100 Cr + 2 Scrap Metal + 1 Sensor Core`)

---

## 1. พจนานุกรม Attribute & Parameter ฉบับสมบูรณ์

ทุกพารามิเตอร์แบ่งเป็น 3 กลุ่มหลัก โดยกลุ่มแรกเชื่อมตรงกับ `ShipStats.cs` ใน `AstralDeep.Ships` ส่วนกลุ่มที่ 2–3 เป็นชั้นขยายที่อ่านจาก `ShipRuntimeState` และข้อมูลนักบิน

### 1.1 Ship Hull & Flight Attributes (โครงสร้างและการบิน)

| รหัสตัวแปร (Code / Formula) | ชื่อใน `ShipStats.cs` / Runtime | หน่วย | ค่าตั้งต้น `StandardShip` | เพดานปกติ $\rightarrow$ Open Cap | บทบาทและพฤติกรรมในระบบ |
|---|---|---|---|---|---|
| `MaxSpeed` ($v_{\text{base}}$) | `ShipStats._maxSpeed` | `m/s` | `300` | `300 – 700` $\rightarrow$ `1,200+` | ความเร็วสูงสุดที่ `Throttle = 1.0` (`TargetSpeed = Throttle * MaxSpeed` ใน `Ship.cs`) |
| `Acceleration` ($a_{\text{base}}$) | `ShipStats._acceleration` | `m/s²` | `30` | `30 – 84` $\rightarrow$ `180+` | อัตราเร่ง/ชะลอเข้าหา `TargetSpeed` ถูกลดทอนด้วยอัตราส่วนมวล $\mu^{0.85}$ |
| `TurnRate` ($\omega_{\text{base}}$) | `ShipStats._turnRate` | `deg/s` | `20` ($\approx 0.3491\ \text{rad/s}$) | `20 – 40` $\rightarrow$ `70+` | อัตราหมุนเลี้ยวเชิงมุม ใช้คำนวณวงเลี้ยวและวงโคจร ถูกลดทอนด้วย $\mu^{0.70}$ |
| `TurnAcceleration` / **Agility** ($\alpha_{\text{base}}$) | `ShipStats._turnAcceleration` | `deg/s²` | `8` (S-02 `4.5`, S-03 `14`) | `4 – 14` $\rightarrow$ `25+` | ความคล่องตัว: ยานค่อย ๆ เร่งและผ่อนการหันจนถึง `TurnRate` ค่าสูงเลี้ยวเข้าทิศและเล็งวาร์ปได้ไว หันได้แม้จอดนิ่ง (ยังไม่คูณ $\mu$) |
| `MaxOrderRadius` ($R_{\text{order}}$) | `ShipStats._maxOrderRadius` | `m` | `10,000` | `10 – 25 km` $\rightarrow$ `50 km+` | รัศมีไกลสุดต่อหนึ่งคำสั่ง Move Order (`A` $\rightarrow$ เลื่อนเมาส์) |
| `OrbitRadius` ($R_{\text{orbit,base}}$) | `ShipStats._orbitRadius` | `m` | `1,000` | `600 – 2,000` (ปรับอัตโนมัติ) | ระยะวนรอบเป้าหมายใน `ArrivalMode.Orbit` (`Ship.cs` ขยายอัตโนมัติหากแคบกว่าวงเลี้ยว) |
| `CruiseSpeed` / `CruiseAcceleration` / `CruiseTurnRate` / `CruiseChargeTime` | `ShipStats._cruise*` | `m/s` / `m/s²` / `°/s` / `s` | `20,000` / `2,000` / `5` / `3` | ตามยาน | เกียร์เดินทางระหว่างบินปกติกับ Warp กด `[C]` ดู [Implement_SystemScaleAndWarp.md §14](../Implement_SystemScaleAndWarp.md) |
| `DryMass` ($M_{\text{dry}}$) | `ShipHullData.DryMass` | `t` (ตัน) | `100` | `80 – 250` (ตามตัวถัง) | มวลโครงสร้างเปล่าของยาน เป็นตัวตั้งต้นของ Mass Ratio $\mu = M_{\text{dry}} / M_{\text{total}}$ |
| `CargoCap` ($C_{\text{cap}}$) | `ShipHullData.CargoCap` | `Units` (`5 t/unit` nominal) | `3 Units` (`15 t`) | `3 – 16` $\rightarrow$ `40+` | ห้องบรรทุกสินค้าหลัก (ใช้ได้เกิน 100% ผ่าน Cargo Overcap) |
| `ContractSlot` | `ShipInventory.ContractSlots` | `Slots` | `1 Slot` (แยกต่างหาก) | `1 – 3` | ช่องพัสดุภารกิจตาม `GameplayDesign.md` ไม่กินพื้นที่ `CargoCap` |
| `DataBufferSlots` | `ShipInventory.DataBufferSlots` | `Slots` (`0 t`) | `5 Slots` | `5 – 20` $\rightarrow$ `50+` | ช่องเก็บข้อมูลดิจิทัล เช่น `Signal Report` และ `Relay Clue` มีมวล `0 t` |
| `WarpFuelCap` ($F_{\text{cap}}$) | `ShipStatsExt.WarpFuelCap` | `Cells` | `100 Cells` | `100 – 300` $\rightarrow$ `800+` | ความจุเชื้อเพลิงสำหรับการ Jump ข้ามระบบดาวใน `GalaxyMap` |
| `MaxJumpRange` ($R_{\text{jump,base}}$) | `ShipStats._maxJumpRange` | `map units` | `35.0` | `35.0 – 55.0` $\rightarrow$ `75.0+` | ระยะกระโดดสูงสุดต่อ 1 Hop บน `GalaxyMap` ถูกลดทอนด้วย $\mu^{0.50}$ และขยายด้วยโมดูลนำทาง $\beta_{\text{nav}}$ |

> **หมายเหตุการเชื่อม `Ship.cs`:** ใน `Ship.cs` เวอร์ชันปัจจุบันมีค่าคงที่ `ArriveDistance = 1f`, `UnreachableTolerance = 0.95f`, `OrbitTurnMargin = 1.2f` และ `OrbitCorrection = 2f` โดยเมื่อ `ArrivalMode == ArrivalMode.Orbit` ยานจะวนรอบที่ระยะ $\max(\text{OrbitRadius}, \text{TurnRadius} \times 1.2)$ ที่ค่าใหม่ของ `StandardShip` ตัวเปล่า ($v=300, \omega=20^\circ/\text{s}$) ได้ $\text{TurnRadius} = 300 / 0.3491 = 859.4\ \text{m}$ และ $859.4 \times 1.2 = 1031.3\ \text{m}$ วงโคจรเต็มความเร็วจึงกว้างกว่า `1,000 m` เล็กน้อย
>
> **Rebalance 2026-12-06:** ค่าบินชุดนี้ปรับให้เข้ากับระบบดาวสเกลจริง (km / AU) เหตุผลและการคำนวณอยู่ที่ [Implement_SystemScaleAndWarp.md §13](../Implement_SystemScaleAndWarp.md) ค่าบินใส่ใน `ShipStats.cs` และ `StandardShip.prefab` แล้ว ส่วน μ และ `G_hull` รอ `M.1.1`–`M.1.2`

### 1.2 Reactor, Thermal, Sensor & Defense Attributes (พลังงาน ความร้อน และอำพราง)

| รหัสตัวแปร (Code / Formula) | ชื่อพารามิเตอร์ | หน่วย | ค่าตั้งต้น `StandardShip` | ความหมายและผลกระทบ |
|---|---|---|---|---|
| `ReactorOutput` ($P_{\text{cap}}$) | กำลังผลิตเตาปฏิกรณ์ | `MW` | `100 MW` | เพดานพลังงานปกติก่อนเข้าสู่โหมด Reactor Overclock ($\rho_{\text{reactor}} > 1.0$) |
| `PowerDraw` ($P_{\text{draw}}$) | การใช้พลังงานรวม | `MW` | `72 MW` (ฐานระบบ + ขับเคลื่อน) | ผลรวมพลังงานที่ระบบขับเคลื่อน โมดูล และเซนเซอร์ดึงใช้ ณ ขณะนั้น ($\rho_{\text{reactor}} = P_{\text{draw}} / P_{\text{cap}}$) |
| `ThermalCap` ($H_{\text{cap}}$) | ความจุความร้อนสะสม | `HU` (Heat Units) | `100 HU` | ขีดจำกัดความร้อนก่อนเกิด `Thermal Runaway` และการตัดระบบฉุกเฉิน |
| `CoolingRate` ($\dot{C}_{\text{base}}$) | อัตราการระบายความร้อน | `HU/s` | `6 HU/s` | ความเร็วในการระบายความร้อนออกสู่อวกาศ (ปรับเพิ่ม/ลดตาม `Power Allocation` ของ Cooling) |
| `CurrentHeat` ($H$) | ความร้อนสะสมปัจจุบัน | `HU` | `0 HU` (เทียบท่า) | อัปเดตทุกเฟรม: $\Delta H = (\dot{H}_{\text{gen}} - \dot{C}_{\text{eff}}) \Delta t$ โดยฐานสร้างความร้อนขณะบินคือ $H_{\text{base}} = 4.5\ \text{HU/s}$ |
| `BaseSignature` ($\sigma_{\text{base}}$) | หน้าตัดสัญญาณพื้นฐาน | `m` | `25 m` | ขนาด Signature พื้นฐานของตัวถัง ยิ่งสูงยิ่งถูกสแกน/ตรวจพบจากระยะไกลใน Low/Null-Sec |
| `SensorRange` ($R_{\text{scan}}$) | ระยะตรวจจับ/สแกน | `m` | `80 m` (Passive) / `180 m` (ติด `Basic Scanner Mk.I`) | ระยะสูงสุดที่สามารถล็อกและสแกนสัญญาณอ่อนหรือวิเคราะห์ซากได้ |
| `ScanBandwidth` ($B_{\text{scan}}$) | แบนด์วิดท์สแกน | `MU/s` (Data Units/s) | `10 MU/s` (ฐาน) / `25 MU/s` (Mk.I) | ความเร็วในการถอดรหัสสัญญาณ (เช่น สัญญาณขนาด `100 MU` ใช้เวลา `4 s` กับ `Basic Scanner Mk.I`) |
| `HullIntegrity` ($HP_{\text{hull}}$) | ความทนทานโครงสร้าง | `HP` | `100 HP` | ค่าความแข็งแรงตัวถัง ลดลงจากแรงเครียด High-G Overcap, Thermal Critical Damage หรืออันตรายในฉาก |
| `ShieldCap` ($HP_{\text{shield}}$) | ความจุเกราะพลังงาน | `SP` | `40 SP` | เกราะรับแรงกระแทก/รังสีดาวฤกษ์ ฟื้นฟูได้โดยใช้พลังงานจาก Reactor (ปิดได้เมื่อทำ Cold-Drift Stealth) |

### 1.3 Pilot Soft-Parameters (พารามิเตอร์ทักษะนักบินแบบ Soft Scaling)

ค่าพารามิเตอร์ฝั่งนักบินไม่ได้เป็น "RPG Stat ที่มาทับฟิสิกส์ยาน" แต่เป็น **ตัวลดแรงเสียดทานและขยายช่วงปลอดภัย (Margin & Precision Modifiers)** ที่เติบโตจากการเล่นจริง (มี Hard/Soft Cap เพื่อไม่ให้ทำลายสมดุลอุปกรณ์):

| รหัสตัวแปร | ชื่อไทย | ช่วงค่า | วิธีเพิ่มค่าในเกมเพลย์ | ผลทางคณิตศาสตร์ต่อระบบยานและเศรษฐกิจ |
|---|---|---|---|---|
| `PilotTuning` ($\kappa_{\text{tune}}$) | ความชำนาญปรับจูน | `0.00 – 0.30` | บิน Manual Orbit / Throttle Control / ประกอบและจูนโมดูล | เพิ่มประสิทธิภาพการแปลงกำลังขับเสริม: $\beta_{\text{tune}} = \kappa_{\text{tune}} \cdot 0.50$ (สูงสุด `+15%` acceleration/turn response) และลดความคลาดเคลื่อนวงโคจร |
| `ThermalTolerance` ($\kappa_{\text{therm}}$) | ความนิ่งใต้ความร้อน | `0.00 – 0.40` | บินเข้าใกล้ Thermal Warning (70–95%) แล้วระบายได้สำเร็จโดยไม่ Trip | ลดผลกระทบการสูญเสียสมรรถนะช่วงร้อนจัดและชะลอ Thermal Damage: $H_{\text{crit,eff}} = H_{\text{cap}} \cdot (1 + 0.25 \cdot \kappa_{\text{therm}})$ (สูงสุดเลื่อนจุดตัดได้ถึง `+10%`) |
| `RouteMemory` ($\kappa_{\text{route}}$) | ความจำเส้นทางวาร์ป | `0.00 – 0.35` | บิน Jump ซ้ำระหว่างคู่ระบบดาว (เช่น `GBZB-575` $\leftrightarrow$ `TNWZ-441`) | ลด `Warp Spool Time` และประหยัดเชื้อเพลิงต่อเส้นทางที่เคยบันทึก: $\eta_{\text{route}} = 1 - 0.30 \cdot \kappa_{\text{route}}$ (ประหยัด Fuel สูงสุด `10.5%` บนเส้นทางที่คุ้นเคย) |
| `SalvagePrecision` ($\kappa_{\text{salv}}$) | ความประณีตกู้ซาก | `0.00 – 0.50` | กู้ซากและสแกนสัญญาณอย่างแม่นยำโดยไม่ชนเศษซาก | เพิ่มโอกาสได้วัตถุดิบ Purity สูง ($\Delta\pi_{\text{find}} = +0.15 \cdot \kappa_{\text{salv}}$) และลดเวลาตัดแยกซากลง $(1 - 0.40 \cdot \kappa_{\text{salv}})$ |
| `TradeAffinity` ($\kappa_{\text{trade}}$) | เครดิตความไว้วางใจการค้า | `0.00 – 0.40` | ส่งสัญญาตรงเวลา ค้าขายสม่ำเสมอ หรือเปิดเส้นทาง Arbitrage | ลดภาษีท่า $\tau_s$ ลงได้สูงสุด $25\%$: $\tau_{s,\text{eff}} = \tau_s \cdot (1 - 0.625 \cdot \kappa_{\text{trade}})$ และเปิดสัญญา Shadow / High-Margin ไวขึ้น |

---

## 2. ระบบแปลงค่าพารามิเตอร์ไปมาได้ (Bidirectional & Chained Conversions)

ระบบตัวเลขของ *Astral Deep RENEW* ออกแบบให้ค่าสถานะทุกตัว **"แลกเปลี่ยนกันได้" (Trade-off & Conversion)** ไม่มีค่าใดยืนเดี่ยว ทำให้ผู้เล่นแต่งยานหรือปรับ Power Matrix หน้างานเพื่อแก้ปัญหาได้หลายวิธี

### 2.1 Mass $\leftrightarrow$ Flight Dynamics & Galactic Jump (สมการมวลและการบินแบบไปกลับ)

#### ทิศทางไปหน้า (Forward: มวล $\rightarrow$ สมรรถนะการบินและเชื้อเพลิงวาร์ป)

$$M_{\text{total}} = M_{\text{dry}} + M_{\text{modules}} + M_{\text{cargo,eff}}$$

$$\mu = \frac{M_{\text{dry}}}{M_{\text{total}}} \in (0, 1]$$

โดยเมื่อบรรทุกปกติ ($\rho_{\text{cargo}} \le 1.0$) จะได้ $M_{\text{cargo,eff}} = M_{\text{cargo,raw}}$ และเมื่อบรรทุกเกินเพดาน ($1.0 < \rho_{\text{cargo}}$) น้ำหนักส่วนเกินจะถูกคูณตัวถ่วงโครงสร้าง $\times 1.6$:

$$M_{\text{cargo,eff}} = C_{\text{cap}} \cdot 5 + \max(0,\, U_{\text{cargo}} - C_{\text{cap}}) \cdot 5 \cdot 1.6$$

สมรรถนะการขับเคลื่อนและระยะวงโคจรที่เปลี่ยนตาม $\mu$:

$$a_{\text{eff}} = a_{\text{base}} \cdot \mu^{0.85} \cdot (1 + \beta_{\text{thrust}})$$

$$\omega_{\text{eff}} = \omega_{\text{base}} \cdot \mu^{0.70} \cdot (1 + \beta_{\text{rcs}})$$

$$R_{\text{orbit,min}} = \max\!\left(R_{\text{orbit,base}},\; 1.2\,\frac{v}{\omega_{\text{eff,rad}}}\right) \qquad \text{โดยที่ } \omega_{\text{eff,rad}} = \omega_{\text{eff}} \cdot \frac{\pi}{180}$$

> **หมายเหตุการเชื่อมโยงสมการ Canonical กับโค้ด `Ship.cs`:**
> - **สูตรเดียวกับโค้ด:** $R_{\text{orbit,min}} = \max(R_{\text{orbit,base}}, 1.2\,v / \omega_{\text{eff,rad}})$ (สูตรเดิม $v^2/\omega$ หน่วยไม่ใช่เมตร เลิกใช้) ถ้าเปิด Throttle เต็ม $v = 300\ \text{m/s}$ ยานเปล่าวนที่ $1031.3\ \text{m}$ ยานบรรทุกหนักจะบานออกอีก ($1219.2\ \text{m}$ ที่ S3) ผู้เล่นที่อยากวนแคบสุด `1,000 m` ต้องลดความเร็วด้วย `W/S` ลงที่ $v_{\text{safe}} \le R_{\text{orbit,base}} \cdot \omega_{\text{eff,rad}} / 1.2$ ($\approx 290.9\ \text{m/s}$ สำหรับ `StandardShip` ตัวเปล่า)
> - ใน **โค้ดปัจจุบัน** `TurnRadius = CurrentSpeed / (TurnRate * Mathf.Deg2Rad)` และ `OrbitRadius = Mathf.Max(_stats.OrbitRadius, TurnRadius * 1.2f)` ตรงกับสูตรข้างบนแล้ว ที่เหลือคือใส่ $\mu$ ลงใน $\omega_{\text{eff}}$ (`M.1.2`)

สำหรับ **การกระโดดข้ามระบบดาว (Galactic Jump) และ EVE-Style Multi-Hop Auto-Route** จากระบบ $A$ ไป $B$:

$$D_{AB} = \sqrt{(X_B - X_A)^2 + (Y_B - Y_A)^2 + (Z_B - Z_A)^2}$$

$$R_{\text{jump,eff}} = R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}})$$

$$F_{\text{warp}} = F_{\text{base}} \cdot D_{AB} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}}$$

$$F_{\text{route}} = \sum_{k=1}^{N_{\text{hops}}} F_{\text{base}} \cdot D_{u_{k-1}, u_k} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}} \cdot \eta_{\text{route}}(u_{k-1}, u_k)$$

โดยกำหนดค่ามาตรฐานของ `StandardShip` คือ $R_{\text{jump,base}} = 35.0\ \text{map units}$, $F_{\text{base}} = 1.00\ \text{Cells/map unit}$ และ $\eta_{\text{drive}} = 1.00$ (สามารถลด $\eta_{\text{drive}}$ ด้วยโมดูล Drive Efficiency และ $\eta_{\text{route}}$ จาก `RouteMemory`)

**น้ำหนักเส้นทาง (Edge Weight $W_{uv}$) สำหรับ Auto-Route 3 โปรไฟล์** (เชื่อมต่อเฉพาะคู่ระบบดาวที่มี $D_{uv} \le R_{\text{jump,eff}}$):
1. **`Shortest` (สั้นสุด — ผ่าน Null/Low-Sec ได้):**
   $$W_{uv} = D_{uv}$$
   *(ตัวอย่าง `GBZB-575[0]` $\rightarrow$ `TNWZ-441[10]` ที่ $R_{\text{jump,eff}} = 35.0$: `2 Hops = 55.14 map units` ผ่าน `LPJZ-330[4, S=-0.8]`)*
2. **`Prefer Safe` (เน้นปลอดภัย — หลีกเลี่ยงระบบ $S_v < 0.5$):**
   $$W_{uv} = D_{uv} \cdot \left(1 + 8.0 \cdot \max(0,\ 0.5 - S_v)^2\right)$$
   *(ตัวอย่าง `GBZB-575[0]` $\rightarrow$ `TNWZ-441[10]` ที่ $R_{\text{jump,eff}} = 35.0$: `4 Hops = 78.28 map units` ผ่าน `TIQX-101[17, +0.6] -> VQCU-140[19, +0.3] -> YJCT-632[9, +0.1]`)*
3. **`Prefer Less Secure` (เส้นทางนอกกรอบ — เน้นระบบลับ/Low-Null-Sec $S_v < 0.2$):**
   $$W_{uv} = D_{uv} \cdot \left(1 + 6.0 \cdot \max(0,\ S_v - 0.2)^2\right)$$

**พารามิเตอร์โหมดบินข้ามระบบ (`Chain Jump [J]` vs `Autopilot [V]`):**
- **Direct Chain-Jump `[J]` (Manual):** นักบินกด `[J]` ใน `SystemView` เพื่อชาร์จวาร์ปตรงสู่ระบบถัดไปในคิวโดยไม่ต้องเปิด `GalaxyMap` ซ้ำ (`100% MaxSpeed`, Spool มาตรฐาน, ออก Warp ที่ขอบจุดหมายปกติ, เปิด Overcap ได้)
- **Autopilot `[V]` (Automated Cruise):** บินที่ `80% MaxSpeed`, เพิ่ม **Spool Buffer `+2.5 s`** ต่อ Hop, จุดออกจาก Warp ห่างจาก Warp Vector/สถานี **`10 km`** (ต้องบินเข้าหาต่อ), **ล็อก `Reactor Overcap` ($\rho_{\text{reactor}} \le 1.0$)** เพื่อความปลอดภัย, และ **ตัดการทำงานอัตโนมัติพร้อมเสียงเตือน** ทันทีเมื่อเกิด `ThermalCrisis >= 90%` หรือถูก `Warp Scramble` (ทำให้การเปิด Autopilot ทะลุ Null-Sec เสี่ยงต่อการถูกซุ่มโจมตีคล้าย Gate Camp)

#### ทิศทางย้อนกลับ (Inverse: งบเชื้อเพลิง/เป้าหมายความคล่องตัว $\rightarrow$ มวลบรรทุกสูงสุดที่รับได้)

1. **หามวลรวมสูงสุดที่ยังกระโดดถึงปลายทางด้วยเชื้อเพลิงคงเหลือ $F_{\text{avail}}$:**
   $$\mu_{\min} = \left(\frac{F_{\text{base}} \cdot D_{AB} \cdot \eta_{\text{drive}}}{F_{\text{avail}}}\right)^{\frac{1}{0.65}} \implies M_{\text{cargo,max}} = M_{\text{dry}}\!\left(\frac{1}{\mu_{\min}} - 1\right) - M_{\text{modules}}$$
   *ตัวอย่าง:* `StandardShip` เหลือเชื้อเพลิง $56.0\ \text{Cells}$ ต้องการ Jump จาก `GBZB-575` ไป `TNWZ-441` ($D_{A,Z10} = 53.2719$) จะได้ $\mu_{\min} = (53.2719 / 56.0)^{1 / 0.65} = 0.9260 \implies M_{\text{total,max}} = 107.99\ \text{t}$ หรือบรรทุกได้ไม่เกิน `7.99 t` (`1.60 Units`) — ผู้เล่นจึงต้องตัดสินใจทิ้งของ ขายบางส่วน หรือเติมเชื้อเพลิง
2. **หา $\beta_{\text{thrust}}$ ที่ต้องเร่งชดเชยเมื่อบรรทุกหนักเพื่อรักษา $a_{\text{eff}} = a_{\text{base}}$:**
   $$\beta_{\text{thrust,req}} = \mu^{-0.85} - 1$$
   *ตัวอย่าง:* เมื่อบรรทุกเต็ม 3/3 ($\mu = 0.8696$) ต้องเร่งพลังขับเสริม $\beta_{\text{thrust,req}} = 0.8696^{-0.85} - 1 = +12.61\%$ เพื่อชดเชยน้ำหนัก

---

### 2.2 Power $\leftrightarrow$ Heat $\leftrightarrow$ Signature $\leftrightarrow$ Scanner Efficiency Chain

ลูกโซ่พลังงาน–ความร้อน–การอำพราง–สแกนเนอร์ เชื่อมต่อกันแบบ Real-time ทุกวินาที:

1. **อัตราสร้างความร้อนรวม (Total Heat Generation):**
   $$\dot{H}_{\text{gen}} = \dot{H}_{\text{base}} \cdot (0.35 + 0.65 \cdot \text{Throttle}^2) + \dot{H}_{\text{modules}} + \dot{H}_{\text{overcap}}(\Delta\rho)$$
   โดยเมื่ออยู่ในสภาวะ Overcap ($\Delta\rho = \max(0, \rho_{\text{reactor}} - 1.0) > 0$):
   $$\dot{H}_{\text{overcap}} = H_{\text{base}} \cdot \left(e^{2.4 \cdot \Delta\rho} - 1\right)$$

2. **สมดุลความร้อนและประสิทธิภาพการระบาย (Thermal Net & Cooling):**
   $$\dot{H}_{\text{net}} = \dot{H}_{\text{gen}} - \dot{C}_{\text{base}} \cdot M_{\text{cool}}(w_C)$$
   เมื่อ $w_C$ คือสัดส่วนพลังงานที่ป้อนให้ระบบระบายความร้อน (ดูหัวข้อ 2.4)

3. **ระยะการถูกตรวจจับ (Effective Signature & Detection Range):**
   ความร้อนสะสม ($\theta = H / H_{\text{cap}}$), กำลังขับเคลื่อนที่เปิดอยู่ ($\text{Throttle}$), การเปิด Active Scanner ($S_{\text{active}} \in \{0, 1\}$), และตัวคูณ Overcap รวมกันเป็น Signature ที่ศัตรู/โจร/ด่านตรวจจับได้:
   $$\sigma_{\text{eff}} = \sigma_{\text{base}} \cdot \left(1 + 0.80\,\theta^{1.5} + 0.45\,\text{Throttle}^2 + 0.60\,S_{\text{active}}\right) \cdot \text{SigMult}(\Delta\rho)$$
   $$\text{SigMult}(\Delta\rho) = 1 + 2.5 \cdot (\Delta\rho)^2$$
   ระยะที่ผู้สังเกตการณ์ (ที่มีกำลังสแกน $R_{\text{obs,scan}}$) จะมองเห็นยานของเรา:
   $$R_{\text{detect}} = R_{\text{obs,scan}} \cdot \left(\frac{\sigma_{\text{eff}}}{\sigma_{\text{ref}}}\right)^{0.75}, \qquad \sigma_{\text{ref}} = 25\ \text{m}$$
   *ผลเชิงกลยุทธ์:* หากผู้เล่นทำ **Cold-Drift Stealth** (ดับเครื่อง `Throttle = 0`, ปิด Active Scanner, ปรับ Cooling สูงเพื่อลด $\theta \rightarrow 0$) จะได้ $\sigma_{\text{eff}} = 25\ \text{m}$ แต่ถ้าเปิด **Reactor Overcap $\rho = 1.50$** พร้อมบินเต็มกำลังและยิงสแกนเนอร์เมื่อความร้อน $80\%$ จะได้ $\sigma_{\text{eff}} = 25 \times (1 + 0.572 + 0.45 + 0.60) \times 1.625 = 106.5\ \text{m}$ ($\approx 4.26\times$ สว่างจ้าเป็นประภาคาร!)

4. **ประสิทธิภาพสแกนเนอร์ย้อนกลับ (Power/Heat $\rightarrow$ Scanner):**
   $$R_{\text{scan,eff}} = R_{\text{scan,base}} \cdot M_{\text{scan}}(w_S) \cdot \left(1 - 0.25 \cdot \max(0, \theta - 0.75) / 0.25\right)$$
   $$B_{\text{scan,eff}} = B_{\text{scan,base}} \cdot M_{\text{scan}}(w_S) \cdot G_{\text{overcap}}(\Delta\rho_{\text{scan}})$$
   หากเครื่องร้อนจัด ($\theta > 0.75$) สัญญาณรบกวนความร้อน (Thermal Noise) จะบีบระยะสแกนลดลงสูงสุด `25%` เพื่อบังคับให้ผู้เล่นจัดการความร้อนก่อนสแกนข้อมูลละเอียด

---

### 2.3 Cargo Capacity $\leftrightarrow$ Thrust Reserve $\leftrightarrow$ Warp Spool Time

การบรรทุกสินค้าไม่เพียงลด $\mu$ แต่ยังดึงพลังงานสำรองจากระบบขับเคลื่อนและยืดเวลาชาร์จวาร์ป (`Warp Spool Time`) เมื่อต้องหนีภัยใน Low/Null-Sec:

$$t_{\text{spool}} = t_{\text{spool,base}} \cdot \left(1 + 1.8 \cdot \Delta\rho_{\text{cargo}}\right) \cdot \mu^{-0.35} \cdot \left(\frac{1}{M_{\text{thr}}(w_T)}\right)^{0.40}$$

โดยกำหนด $t_{\text{spool,base}} = 4.0\ \text{s}$ และ $\Delta\rho_{\text{cargo}} = \max(0, \rho_{\text{cargo}} - 1.0)$:
- **สมดุลปกติ (Cargo 3/3, $\Delta\rho_c = 0, \mu = 0.8696, w_T = 0.40$):** $t_{\text{spool}} = 4.0 \times 1.0 \times 1.0502 \times 1.0 = 4.20\ \text{s}$
- **Cargo Overcap (4.5/3, $\Delta\rho_c = 0.50, \mu = 0.7874, w_T = 0.40$):** $t_{\text{spool}} = 4.0 \times 1.90 \times 1.0872 \times 1.0 = 8.26\ \text{s}$ (เกือบ 2 เท่า! เสี่ยงถูกดักปล้นระหว่างรอวาร์ป)
- **การแก้เกมแบบ Bidirectional:** นักบินสามารถ (ก) ดึงพลังงานทั้งหมดมาที่ Thruster/Warp Capacitor ($w_T = 0.80 \Rightarrow M_{\text{thr}} = 1.5692 \Rightarrow t_{\text{spool}} = 6.90\ \text{s}$), (ข) กด `Engine Overburn` ($\Delta\rho = 0.35$) ยอมร้อนเพื่อหนี, หรือ (ค) กด **Emergency Jettison** ทิ้งของส่วนเกิน $\Delta\rho_{\text{cargo}} \rightarrow 0$ เพื่อตัดเวลา Spool ลงทันทีครึ่งหนึ่ง!

---

### 2.4 Real-Time Power Allocation Matrix (เมทริกซ์ผันพลังงาน 3 บัส)

ผู้เล่นสามารถโยกพลังงานเตาปฏิกรณ์ข้าม 3 บัสได้ตลอดเวลาขณะบิน (`Thruster` $w_T$, `Sensor` $w_S$, `Cooling` $w_C$) โดยผลรวม $\rho_{\text{reactor}} = w_T + w_S + w_C$:
- ค่ามาตรฐานสมดุล (Baseline): $(w_{T,0}, w_{S,0}, w_{C,0}) = (0.40,\ 0.30,\ 0.30)$ รวม $= 1.00$
- ตัวคูณประสิทธิภาพของแต่ละบัส (Normalize ให้ค่าฐาน = `1.00` ด้วยเลขชี้กำลังแบบ Diminishing Returns $0.65$):

$$M_{\text{thr}}(w_T) = \left(\frac{w_T}{0.40}\right)^{0.65}, \qquad M_{\text{scan}}(w_S) = \left(\frac{w_S}{0.30}\right)^{0.65}, \qquad M_{\text{cool}}(w_C) = \left(\frac{w_C}{0.30}\right)^{0.65}$$

โดย $\beta_{\text{thrust}}$ จากการผันพลังงาน $= M_{\text{thr}}(w_T) - 1$ (สามารถติดลบเมื่อลด $w_T$ เพื่อประหยัดความร้อน)

| โหมดยุทธวิธี (Preset) | $(w_T,\ w_S,\ w_C)$ | $\rho_{\text{reactor}}$ | $M_{\text{thr}}$ (แรงขับ) | $M_{\text{scan}}$ (สแกน) | $M_{\text{cool}}$ (ระบาย) | $\dot{H}_{\text{overcap}}$ / $\text{SigMult}$ | สถานการณ์ที่ควรใช้ |
|---|---|---|---|---|---|---|---|
| **Balanced Cruise** | `(0.40, 0.30, 0.30)` | `1.00` | `1.00x` | `1.00x` | `1.00x` | `0.00` / `1.00x` | บินส่งของทั่วไปใน High-Sec |
| **Cold-Drift Stealth** | `(0.10, 0.35, 0.55)` | `1.00` | `0.41x` | `1.11x` | `1.48x` | `0.00` / `1.00x` | ลอบผ่าน Low/Null-Sec ลดความร้อนและ Signature ต่ำสุด |
| **Deep-Scan Lock** | `(0.20, 0.60, 0.20)` | `1.00` | `0.64x` | `1.57x` | `0.77x` | `0.00` / `1.00x` | วน `Orbit` สแกนซาก/สัญญาณลึกลับให้ถอดรหัสเร็วขึ้น `57%` |
| **Interceptor Burn** | `(0.70, 0.10, 0.20)` | `1.00` | `1.44x` | `0.49x` | `0.77x` | `0.00` / `1.00x` | เร่งหนีหรือไล่ตามเป้าโดยไม่เข้า Overcap |
| **Overcap Sprint (Mid)** | `(0.70, 0.25, 0.40)` | `1.35` | `1.44x` (+Overcap) | `0.89x` | `1.21x` | `+5.92 HU/s` / `1.31x` | เร่งเครื่องฝ่าวงล้อมช่วงสั้น 20–25 วินาที |

---

### 2.5 ตาราง Soft-Cap และ Diminishing Returns (สมดุลการเติบโตของค่าสถานะ)

เพื่อไม่ให้การสแต็กโมดูลหรืออัปเกรดระดับปลายเกมทำให้ฟิสิกส์แตก (เช่น เลี้ยวฉับพลันจนหลุดกรอบ หรือ Stealth จนล่องหน 0 เมตร) ค่าโบนัสสะสมจากโมดูลจะผ่านฟังก์ชัน **Soft-Cap** ก่อนนำไปใช้งานจริง:

| พารามิเตอร์ | จุดเริ่ม Soft-Cap | สูตร Diminishing Returns ($\text{raw} \rightarrow \text{eff}$) | เพดานทางกายภาพ / Open Cap | เหตุผลทางดีไซน์ |
|---|---|---|---|---|
| **Speed Bonus** ($\Delta v_{\text{mod}}$) | `+60%` (`480 m/s` on `StandardShip`) | $\Delta v_{\text{eff}} = \Delta v_{\text{cap}} \cdot \left(1 - e^{-\Delta v_{\text{raw}} / \Delta v_{\text{cap}}}\right),\ \Delta v_{\text{cap}} = 1.80$ | `+180%` (Open Cap: `+300%`) | ยานเร็วขึ้นชัดเจนทุกครั้งที่อัปเกรด แต่ไม่เร็วเกินกว่า `MaxOrderRadius` และกล้องจะตามทัน |
| **Signature Stealth Reduction** | `-40%` ($\sigma = 15\ \text{m}$) | $\sigma_{\text{min,eff}} = \sigma_{\text{base}} \cdot \max\!\left(0.25,\ \frac{1}{1 + \sum R_{\text{stealth}}}\right)$ | ไม่ต่ำกว่า `25%` ของ $\sigma_{\text{base}}$ (`6.25 m`) | ป้องกันยานล่องหนสมบูรณ์ 100% การซ่อนตัวยังต้องอาศัยการคุมความร้อนและระยะห่างจริง |
| **Cooling Multiplier** | `2.5x` (`15 HU/s`) | $\dot{C}_{\text{eff}} = \dot{C}_{\text{base}} \cdot \left(1 + \frac{3.5 \cdot B_{\text{cool}}}{B_{\text{cool}} + 2.5}\right)$ | `4.5x` (ปกติ) / ปลดล็อก Cryo-Loop ใน Open Cap | แม้แต่งสายเย็นจัดก็ยังเปิด Overcap ทิ้งไว้ถาวรไม่ได้ใน Mid-game ต้องสลับจังหวะระบาย |
| **Sensor Range** | `300 m` | $R_{\text{scan,eff}} = R_{\text{base}} + 420 \cdot \ln(1 + \text{Bonus}_{R})$ | `~900 m` (Open Cap: `2.0 km+`) | ให้คุณค่ากับการขยับยานเข้าไปสแกนและใช้ `Orbit` แทนการจอดนิ่งสแกนทั้งระบบดาว |
| **Armor / Shield Mitigation** | `50%` Damage Reduction | $\text{DR} = \frac{A_{\text{armor}}}{A_{\text{armor}} + 100}$ | เข้าใกล้ `80%` แบบ Asymptotic | ไม่มีวันเป็นอมตะ 100% ความประมาทยังมีราคาต้องจ่าย |

---

## 3. ระบบ Overcap ระหว่างเล่น (Ship Overcap & Resource Purity Overcap)

### 3.1 Unified Overcap Curve (เส้นโค้งกลางเกม vs Open Cap)

กำหนดอัตราส่วนเกินเพดาน $\rho = \frac{\text{Current}}{\text{Cap}}$ และส่วนเกิน $\Delta\rho = \max(0,\ \rho - 1.0)$:

- **ช่วง Normal ($\rho \le 1.00$):** $\Delta\rho = 0$, ทำงานเสถียร ไม่มีภาระความร้อนหรือ Signature ส่วนเกิน
- **ช่วง Mid-Game Overcap ($1.00 < \rho \le 1.50$, $\Delta\rho \in (0, 0.50]$):** ฮาร์ดแวร์มาตรฐานมี Safety Limiter จำกัดไม่ให้ดึงเกิน `150%` เพื่อแลกกำไร/ความรอดเฉพาะหน้าแบบคำนวณได้
- **ช่วง Open Cap ($1.50 < \rho \le 2.50+$, $\Delta\rho \in (0.50, 1.50+]$):** ปลดล็อกหลังจากจบ Ambition Charter อย่างน้อย 1 สาย (หรือปลดล็อกล่วงหน้าด้วยชิ้นส่วน Prototype) ถอด Safety Limiter ออก ผลผลิตสูงมากแต่ความร้อนทวีคูณแบบ Exponential!

สมการหลักทั้ง 3 ของ Unified Overcap Curve:

$$G_{\text{overcap}}(\Delta\rho) = 1 + 0.75 \cdot (\Delta\rho)^{0.80}$$

$$\dot{H}_{\text{overcap}}(\Delta\rho) = H_{\text{base}} \cdot \left(e^{2.4 \cdot \Delta\rho} - 1\right)$$

$$\text{SigMult}(\Delta\rho) = 1 + 2.5 \cdot (\Delta\rho)^2$$

| ช่วงระดับ | $\rho$ | $\Delta\rho$ | $G_{\text{overcap}}$ (ตัวคูณผลผลิต) | $\dot{H}_{\text{overcap}}$ (ที่ $H_{\text{base}}=4.5$) | $\dot{H}_{\text{total}}$ (`HU/s`) | $\text{SigMult}$ | เวลาถึง `ThermalCap = 100 HU` (เทียบ `Cooling 6 HU/s`) |
|---|---|---|---|---|---|---|---|
| **Normal** | `1.00` | `0.00` | `1.0000x` | `+0.00 HU/s` | `4.50` | `1.0000x` | ไม่สะสมความร้อน (`Net = -1.50 HU/s`) |
| **Mid-Game Mild** | `1.15` | `0.15` | `1.1644x` (`+16.4%`) | `+1.95 HU/s` | `6.45` | `1.0563x` | `222.2 s` (`Net = +0.45 HU/s`) |
| **Mid-Game Standard** | `1.25` | `0.25` | `1.2474x` (`+24.7%`) | `+3.70 HU/s` | `8.20` | `1.1563x` | `45.5 s` (`Net = +2.20 HU/s`) |
| **Mid-Game High** | `1.35` | `0.35` | `1.3238x` (`+32.4%`) | `+5.92 HU/s` | `10.42` | `1.3063x` | `22.6 s` (`Net = +4.42 HU/s`) |
| **Mid-Game Cap** | `1.50` | `0.50` | `1.4308x` (`+43.1%`) | `+10.44 HU/s` | `14.94` | `1.6250x` | `11.2 s` (`Net = +8.94 HU/s`) |
| **Open Cap I** | `1.80` | `0.80` | `1.6274x` (`+62.7%`) | `+26.19 HU/s` | `30.69` | `2.6000x` | `4.05 s` (ต้องใช้โมดูล Cooling เสริม!) |
| **Open Cap II** | `2.20` | `1.20` | `1.8678x` (`+86.8%`) | `+75.66 HU/s` | `80.16` | `4.6000x` | `1.35 s` (ต้องใช้ Cryo-Loop + ThermalCap สูง) |
| **Open Cap Extreme** | `2.50` | `1.50` | `2.0374x` (`+103.7%`) | `+160.19 HU/s` | `164.69` | `6.6250x` | `0.63 s` (Burst ชั่วเสี้ยววินาที / Prototype) |

---

### 3.2 Ship Overcap ทั้ง 4 รูปแบบ

1. **Reactor Overclock ($\rho_{\text{reactor}} > 1.0$):** จ่ายไฟเกิน `ReactorOutput` เพื่อให้ใช้งานโมดูลหลายชิ้นพร้อมกันหรือป้อนกำลังเสริมให้ทุกระบบตาม $G_{\text{overcap}}(\Delta\rho)$ แลกกับความร้อน $\dot{H}_{\text{overcap}}$ และ Signature $\text{SigMult}$
2. **Engine Overburn:** ผันพลังงาน Overclock เข้าสู่ระบบขับเคลื่อน ($\beta_{\text{thrust}} = G_{\text{overcap}} - 1$, $\beta_{\text{rcs}} = 0.5(G_{\text{overcap}} - 1)$, $v_{\text{eff}} = v_{\text{base}}(1 + 0.5(G_{\text{overcap}} - 1))$) เหมาะสำหรับเร่งหนีการสแกนหรือไล่กวดเป้าใน `SystemView`
3. **Module Slot Overdrive:** ยัดโมดูลที่ใช้ Bandwidth/Power เกินพิกัดช่องติดตั้ง (เช่น เร่ง `Basic Scanner Mk.I` เกินแบนด์วิดท์) ได้ความเร็วสแกนและระยะเพิ่มขึ้นตาม $G_{\text{overcap}}(\Delta\rho_{\text{mod}})$ แต่โมดูลจะเสื่อมสภาพเร็วขึ้น $\times(1 + 4\Delta\rho^2)$
4. **Cargo Overloading ($1.0 < \rho_{\text{cargo}} \le 1.50$ ใน Mid-Game, สูงสุด $2.50$ ใน Open Cap):**
   - บรรทุกเกินความจุห้องเก็บของ (เช่น อัด `4.5 Units` ลงใน `CargoCap = 3`) โดยยึดของส่วนเกินไว้ตามทางเดิน/จุดผูกภายนอก
   - **บทลงโทษ 3 ต่อ:**
     1. น้ำหนักส่วนเกินถูกถ่วง $\times 1.6$ ทำให้ $\mu$ ตกฮวบและเปลือง `WarpFuel` มากขึ้น
     2. `Warp Spool Time` ยาวขึ้น $\times(1 + 1.8\,\Delta\rho_{\text{cargo}})$
     3. **Hull Stress Check ในการเลี้ยวแรง (High-G Turns):** เมื่อยานเข้าโค้งที่ความเร็วสูง ค่าแรงเหวี่ยงเชิงมุม $G_{\text{turn}} = \frac{v \cdot \omega_{\text{eff,rad}}}{9.81}$ หากเกินขีดโครงสร้างขณะแบก Cargo Overcap ($G_{\text{turn}} > G_{\text{limit}} = \frac{G_{\text{hull}}}{1 + \Delta\rho_{\text{cargo}}}$, $G_{\text{hull}} = 9.33\text{G}$ บน `StandardShip`) จะเกิดความเสียหายต่อ `HullIntegrity`:
        $$\text{Damage}_{\text{stress}} = 2.5 \cdot \Delta\rho_{\text{cargo}} \cdot \max\!\left(0,\ \frac{G_{\text{turn}}}{G_{\text{limit}}} - 1\right)\ \text{HP/s}$$
        *ตัวอย่าง:* หากอัด Cargo Overcap $150\%$ ($\Delta\rho_c = 0.50 \Rightarrow G_{\text{limit}} = 6.22\text{G}$) แล้วหักเลี้ยวเต็มความเร็ว `300 m/s` ($G_{\text{turn}} = 300 \times 0.2953 / 9.81 = 9.03\text{G}$) จะโดนความเสียหาย `0.56 HP/s` — นักบินจึงต้องลดความเร็วลงที่ $\le 206.7\ \text{m/s}$ (`Throttle <= 0.69`) หรือค่อยๆ ตีวงกว้างแทน

---

### 3.3 Thermal Runaway, Emergency Venting และค่าซ่อมบำรุง (Maintenance Sink)

| ระดับความร้อน $\theta = H / H_{\text{cap}}$ | สถานะ | ผลต่อยานและ UI |
|---|---|---|
| `0% – 70%` | **Nominal** | ทำงานปกติ ไม่มีบทลงโทษ |
| `70% – 90%` | **Thermal Caution** | เตือนเสียง/สีอำพัน, `SensorRange` ลดลงเล็กน้อยตาม Thermal Noise |
| `90% – 100%` | **Critical Overheat** | **Thermal Runaway Warning:** โครงสร้างโดน Burn Damage `2.0 * (theta - 0.90) * 10 = 0–2.0 HP/s` และค่าเสื่อมโมดูล $\times 3$ |
| `> 100%` | **Thermal Trip (Shutdown)** | ระบบบังคับตัด Overcap ลงทันทีเป็นเวลา `6.0 s` (`Throttle` ล็อกที่ `0.25`, `Shield` ตก, ปล่อยความร้อนฟุ้ง) |

**ระบบระบายความร้อนฉุกเฉิน (`Emergency Venting`):**
- ผู้เล่นกดปุ่มระบายฉุกเฉินเพื่อลด `CurrentHeat` ทันที **`-50%` ของ `ThermalCap` (`-50 HU` บน `StandardShip`)** ภายใน `1.5 s`
- **ราคาที่ต้องจ่าย:** เกิด **Thermal Plume** ทำให้ `Signature` พุ่งชั่วคราว $\times 3.0$ นาน `5.0 s`, ใช้เชื้อเพลิงวาร์ป `3 Cells` (หรือ Coolant Charge 1 หน่วย) เพื่อดูดซับความร้อน, และรบกวน Shield Regeneration นาน `4.0 s`

**ผลต่อความเสียหายและค่าซ่อมบำรุง (Economic Maintenance Sink):**
ทุกวินาทีที่ใช้งานในโซน Overcap หรือ Thermal Critical จะสะสมค่า `WearCost` สำหรับจ่ายที่สถานี:

$$\text{RepairCost}_{\text{wear}} = C_{\text{hull,unit}} \cdot \Delta HP_{\text{lost}} + \sum_{\text{overcap}} 1.5\ \text{Cr/s} \cdot (\Delta\rho)^2 \cdot \Delta t$$

*ตัวอย่าง:* การเปิด Reactor Overcap $\rho = 1.35$ ($\Delta\rho = 0.35$) ต่อเนื่อง `20 s` สร้างค่าซ่อมบำรุงโมดูลเพิ่ม $1.5 \times (0.35)^2 \times 20 = 3.68\ \text{Cr}$ (น้อยมากเทียบกำไรเมื่อใช้ถูกจังหวะ แต่ถ้าแช่ Open Cap $\rho = 2.20$ นาน `20 s` จะเสียถึง $1.5 \times 1.44 \times 20 = 43.2\ \text{Cr}$ บีบให้ผู้เล่นต้องใช้ Overcap อย่างมีชั้นเชิง)

---

### 3.4 Resource Purity Overcap ($\pi \in [1.0, 2.0]$)

นอกจากการ Overcap ยานแล้ว ผู้เล่นยังสามารถ **"Overcap ทรัพยากร"** ผ่านระบบ **Overcap Refining / Molecular Compression** เพื่อบีบอัดแร่หรือชิ้นส่วนให้มีความบริสุทธิ์ $\pi \in [1.0, 2.0]$ (หรือ `100% – 200% Purity`)

#### วิธีการทำ Resource Purity Overcap
1. **Multi-Batch Purification (การหลอมรวมหลายรอบ):** ใช้ทรัพยากรตั้งต้น `2 หน่วย` ที่ $\pi = 1.00$ + ค่าพลังงาน/ค่าช่างที่สถานีที่มี $T_s \ge 2$ เพื่อกลั่นเหลือ `1 หน่วย` ที่ความบริสุทธิ์สูงขึ้น:
   $$\pi_{\text{out}} = \min\!\left(2.0,\ \pi_{\text{in}} + 0.25 \cdot \left(1 + 0.12 \cdot (T_s - 1)\right)\right)$$
   *ตัวอย่าง:* ที่ Station B (`Tech = 2`) กลั่น `Sensor Core` 1 รอบ ได้ $\pi = 1.00 + 0.25(1.12) = 1.28$ ส่วนที่ `FBQZ-441` (`Tech = 7`) กลั่น 1 รอบพุ่งถึง $\pi = 1.00 + 0.25(1.72) = 1.43$ และทำซ้ำจนแตะ $\pi = 2.00$ ได้ไวกว่ามาก
2. **Catalyst & Thermal Compression:** ใส่ตัวเร่งปฏิกิริยา (เช่น `Gas Isotopes` จากดาวเคราะห์ Gas Giant อย่าง Planet 3 ใน `GBZB-575`) เพื่อเพิ่มเพดานความสำเร็จและลดการสูญเสียมวล (Yield Loss) ลงครึ่งหนึ่ง

#### สมการผลตอบแทนของ Purity Overcap ($\pi \in [1.0, 2.0]$)

$$\text{StatBonusMult}(\pi) = 1 + 0.6 \cdot (\pi - 1)$$

$$\text{SaleValueMult}(\pi) = \pi^{1.35}$$

| ระดับความบริสุทธิ์ $\pi$ | เปอร์เซ็นต์ Purity | `StatBonusMult` เมื่อนำไปคราฟต์ | `SaleValueMult` เมื่อนำไปขาย | ตัวอย่าง: `Sensor Core` (ฐาน `40 Cr`) | ตัวอย่าง: โบนัส `ScanBandwidth` ของ `Basic Scanner Mk.I` (`25 MU/s`) |
|---|---|---|---|---|---|
| `1.00` (Standard) | `100%` | `1.0000x` (`+0.0%`) | `1.0000x` | `40.00 Cr` | `25.00 MU/s` |
| `1.25` (Refined) | `125%` | `1.1500x` (`+15.0%`) | `1.3515x` | `54.06 Cr` | `28.75 MU/s` |
| `1.50` (Compressed) | `150%` | `1.3000x` (`+30.0%`) | `1.7287x` | `69.15 Cr` | `32.50 MU/s` |
| `1.75` (Super-Pure) | `175%` | `1.4500x` (`+45.0%`) | `2.1286x` | `85.14 Cr` | `36.25 MU/s` |
| `2.00` (Max Overcap) | `200%` | `1.6000x` (`+60.0%`) | `2.5491x` | `101.96 Cr` | `40.00 MU/s` |

> **ความเชื่อมโยงกับ `02_Economy_Arbitrage_And_Resources.md`:** การกลั่นแร่หรือ `Sensor Core` ให้ถึง $\pi = 1.50\text{–}2.00$ ก่อนขนย้ายด้วยน้ำหนักเท่าเดิม (`1 Cargo Unit = 5 t`) ทำให้ "มูลค่าต่อตัน" พุ่งขึ้น `1.73x – 2.55x` โดยไม่เพิ่มภาระมวล $\mu$ หรือค่า Warp Fuel เลย!

---

## 4. ตารางตัวเลขตัวอย่างคำนวณจริง (Worked Numerical Tables)

ตารางนี้คำนวณเทียบ **5 สภาพของยาน** (4 สภาพหลักบนตัวถัง `StandardShip` + 1 สภาพเปรียบเทียบระดับ `Open Cap Tier`) โดยใช้ระยะทางจริงจาก `galaxies.json`:
- เส้นทางหลักระยะไกล: `GBZB-575` $\rightarrow$ `TNWZ-441` (**Outpost Z-10**), $D_{A,Z10} = \sqrt{(-4.50 - 8.83)^2 + (14.31 - (-4.69))^2 + (-27.07 - 20.88)^2} = \mathbf{53.2719\ \text{map units}}$ (`53.27`)
- เส้นทาง High-Tech ใกล้: `GBZB-575` $\rightarrow$ `FBQZ-441`, $D_{A,\text{FBQZ}} = \sqrt{(4.16 - 8.83)^2 + (9.09 - (-4.69))^2 + (20.47 - 20.88)^2} = \mathbf{14.5556\ \text{map units}}$ (`14.56`)
- กำหนดค่าฐานของ `StandardShip`: $M_{\text{dry}} = 100\ \text{t}$, $a_{\text{base}} = 30\ \text{m/s}^2$, $\omega_{\text{base}} = 20^\circ/\text{s}$, $v_{\text{base}} = 300\ \text{m/s}$, $R_{\text{orbit,base}} = 1,000\ \text{m}$, $G_{\text{hull}} = 9.33\text{G}$, $R_{\text{jump,base}} = 35.0\ \text{map units}$, $H_{\text{base}} = 4.5\ \text{HU/s}$, $F_{\text{base}} = 1.0\ \text{Cells/unit}$, $\eta_{\text{drive}} = 1.0$, $\eta_{\text{route}} = 1.0$ (เที่ยวแรก).

### 4.1 กำหนด Loadout และสมมติฐานแต่ละสภาพ

1. **S1 — Tier 0 `StandardShip` ตัวเปล่า (0/3):** $M_{\text{mod}} = 0\ \text{t}$, $M_{\text{cargo}} = 0\ \text{t}$, $\rho_{\text{reactor}} = 1.00$, $\rho_{\text{cargo}} = 0.00$, $\beta_{\text{thrust}} = 0$, $\beta_{\text{rcs}} = 0$, $\beta_{\text{nav}} = 0$.
2. **S2 — Tier 0 บรรทุกเต็ม (3/3):** $M_{\text{mod}} = 0\ \text{t}$, $M_{\text{cargo}} = 3 \times 5 = 15\ \text{t}$, $\rho_{\text{reactor}} = 1.00$, $\rho_{\text{cargo}} = 1.00$, $\beta_{\text{nav}} = 0$.
3. **S3 — Cargo Overcap (4.5/3, $\rho_{\text{cargo}} = 1.50$):** $M_{\text{mod}} = 0\ \text{t}$, ส่วนปกติ $15\ \text{t}$ + ส่วนเกิน $1.5 \times 5 \times 1.6 = 12\ \text{t} \Rightarrow M_{\text{cargo,eff}} = 27\ \text{t}$ (มวลจริง $22.5\ \text{t}$), $\rho_{\text{reactor}} = 1.00$, $\Delta\rho_{\text{cargo}} = 0.50$, $\beta_{\text{nav}} = 0$. *(หมายเหตุ: หากเปิด Reactor Overclock $\rho_{\text{reactor}}=1.50$ ร่วมด้วยจะได้ $G_{\text{overcap}}=1.4308, \dot{H}_{\text{overcap}}=10.44\ \text{HU/s}, \text{SigMult}=1.6250$)*
4. **S4 — Reactor Overcap ($\rho_{\text{reactor}} = 1.35$) + Engine Boost:** `StandardShip` ติด `Basic Scanner Mk.I` ($M_{\text{mod}} = 2\ \text{t}$) + บรรทุกเต็ม $3/3$ ($M_{\text{cargo}} = 15\ \text{t}$), $\Delta\rho_{\text{reactor}} = 0.35$, ผัน Overcap เป็น Engine Boost & Nav Coil Boost: $\beta_{\text{thrust}} = G_{\text{overcap}} - 1 = 0.3238$, $\beta_{\text{rcs}} = 0.5(G_{\text{overcap}} - 1) = 0.1619$, $\beta_{\text{nav}} = 0.35(G_{\text{overcap}} - 1) = 0.1133$, $v_{\text{eff}} = 300 \cdot (1 + 0.5(G_{\text{overcap}} - 1)) = 348.57\ \text{m/s}$.
5. **S5 — Open Cap Tier (Deep-Rim Hull Mk.IV, $\rho_{\text{reactor}} = 2.20$):** ตัวถัง End-Game + High-Tier Nav Rig ($M_{\text{dry}} = 160\ \text{t}$, $M_{\text{mod}} = 25\ \text{t}$, $M_{\text{cargo}} = 20\ \text{t}$, $a_{\text{base}} = 42\ \text{m/s}^2$, $\omega_{\text{base}} = 24^\circ/\text{s}$, $v_{\text{base}} = 440\ \text{m/s}$, $R_{\text{orbit,base}} = 1,200\ \text{m}$, $R_{\text{jump,base}} = 50.0\ \text{map units}$, $H_{\text{base}} = 8.0\ \text{HU/s}$, $\eta_{\text{drive}} = 0.75$), $\Delta\rho_{\text{reactor}} = 1.20$, Engine & Nav Boost: $\beta_{\text{thrust}} = G_{\text{overcap}} - 1 = 0.8678$, $\beta_{\text{rcs}} = 0.4339$, $\beta_{\text{nav}} = 0.26_{\text{rig}} + 0.35(G_{\text{overcap}} - 1) = 0.5637$, $v_{\text{eff}} = 440 \cdot (1 + 0.5(G_{\text{overcap}} - 1)) = 630.91\ \text{m/s}$.

### 4.2 ตารางเปรียบเทียบตัวเลขครบทุกพารามิเตอร์

| พารามิเตอร์ | สูตรอ้างอิง | S1: Tier 0 ตัวเปล่า (`0/3`) | S2: บรรทุกเต็ม (`3/3`) | S3: Cargo Overcap (`4.5/3`, $\rho_c=1.5$) | S4: Reactor Overcap ($\rho_r=1.35$ + Boost) | S5: Open Cap Tier ($\rho_r=2.20$) |
|---|---|---|---|---|---|---|
| **$M_{\text{total}}$ (`t`)** | $M_{\text{dry}} + M_{\text{mod}} + M_{\text{cargo,eff}}$ | **100.00** | **115.00** | **127.00** *(raw 122.5)* | **117.00** | **205.00** |
| **$\mu$ (Mass Ratio)** | $M_{\text{dry}} / M_{\text{total}}$ | **1.0000** | **0.8696** | **0.7874** | **0.8547** | **0.7805** |
| **$v_{\text{eff}}$ (`m/s`)** | ความเร็วเป้าหมายสูงสุด | `300.00` | `300.00` | `300.00` | `348.57` | `630.91` |
| **$a_{\text{eff}}$ (`m/s²`)** | $a_{\text{base}} \cdot \mu^{0.85} \cdot (1 + \beta_{\text{thrust}})$ | **30.00** | **26.64** | **24.48** | **34.75** | **63.55** |
| **$\omega_{\text{eff}}$ (`deg/s`)** | $\omega_{\text{base}} \cdot \mu^{0.70} \cdot (1 + \beta_{\text{rcs}})$ | **20.00** | **18.14** | **16.92** | **20.82** | **28.93** |
| **$\omega_{\text{eff,rad}}$ (`rad/s`)** | $\omega_{\text{eff}} \cdot \pi / 180$ | `0.3491` | `0.3165` | `0.2953` | `0.3634` | `0.5050` |
| **$R_{\text{orbit,min}}$ (`m`)** | $\max(R_{\text{orbit,base}}, 1.2\,v_{\text{eff}} / \omega_{\text{eff,rad}})$ | **1031.3** | **1137.3** | **1219.2** | **1151.1** | **1499.3** |
| **$v_{\text{safe}}$ (`m/s`)** | $R_{\text{orbit,base}} \cdot \omega_{\text{rad}} / 1.2$ (วนที่วงฐานพอดี) | `290.9` *(วง 1,000 m)* | `263.8` | `246.1` | `302.8` | `505.0` *(วง 1,200 m)* |
| **$\Delta\rho$ (Active Overcap)** | $\max(0, \rho - 1.0)$ | `0.00` | `0.00` | `0.50` *(Cargo)* / `0.00` *(Reactor)* | `0.35` *(Reactor)* | `1.20` *(Reactor)* |
| **$G_{\text{overcap}}$** | $1 + 0.75(\Delta\rho_{\text{reactor}})^{0.80}$ | **1.0000x** | **1.0000x** | **1.0000x** *(Reactor ปกติ)* | **1.3238x** | **1.8678x** |
| **$\dot{H}_{\text{overcap}}$ (`HU/s`)** | $H_{\text{base}} (e^{2.4 \Delta\rho_{\text{reactor}}} - 1)$ | **0.00** | **0.00** | **0.00** *(Total 4.50)* | **5.92** *(Total 10.42)* | **134.51** *(Total 142.51)* |
| **$\text{SigMult}$** | $1 + 2.5(\Delta\rho_{\text{reactor}})^2$ | **1.0000x** | **1.0000x** | **1.0000x** | **1.3063x** | **4.6000x** |
| **`Warp Spool` Mult** | $(1 + 1.8\Delta\rho_c) \cdot t_{\text{spool,eff}}$ | `1.00x` (`4.00 s`) | `1.00x` (`4.20 s`) | `1.90x` (`8.26 s`) | `1.00x` (`3.78 s` Boost) | `1.00x` (`3.40 s` Boost) |
| **$R_{\text{jump,eff}}$ (`map units`)** | $R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}})$ | **35.00** *(ถึง 454/1,000)* | **32.64** | **31.06** *(Re-plot 3-Hop)* | **36.02** | **69.07** *(ถึง 1,000/1,000!)* |
| **Route ไป `Z-10` (`Shortest`)** | $N_{\text{hops}}$ / ระยะรวม $D_{\text{route}}$ | `2 Hops` (`55.14 u`) | `2 Hops` (`55.14 u`) | `3 Hops` (`67.82 u`) | `2 Hops` (`55.14 u`) | `1 Hop ตรง` (`53.27 u`) |
| **$F_{\text{route}}$ ไป `Z-10` (`Shortest`)** | $\sum F_{\text{base}} D_k \mu^{-0.65} \eta_{\text{drive}}$ | **55.14 Cells** | **60.38 Cells** | **79.22 Cells** *(3-Hop)* | **61.06 Cells** | **46.94 Cells** *(1-Hop)* |
| **$F_{\text{route}}$ ไป `Z-10` (`Prefer Safe`)** | 4 Hops (`78.28 u`, $R_{\text{jump}}\le 35$) | **78.28 Cells** | **85.72 Cells** | **91.44 Cells** | **86.69 Cells** | **68.97 Cells** |
| **$F_{\text{warp}}$ ไป `Z-10` (Direct `53.27 u`)** | $F_{\text{base}} \cdot D_{A,Z10} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}}$ | **53.27 Cells** *(ต้องใช้ R≥54)* | **58.34 Cells** *(ต้องใช้ R≥54)* | **62.23 Cells** *(ต้องใช้ R≥54)* | **59.00 Cells** *(ต้องใช้ R≥54)* | **46.94 Cells** *(กระโดดถึงจริง)* |
| **$F_{\text{warp}}$ ไป `FBQZ` (`14.56 u`)** | $F_{\text{base}} \cdot D_{A,\text{FBQZ}} \cdot \mu^{-0.65} \cdot \eta_{\text{drive}}$ | **14.56 Cells** | **15.94 Cells** | **17.00 Cells** | **16.12 Cells** | **12.82 Cells** |

### 4.3 ขั้นตอนตรวจสอบการคำนวณสำคัญ (Audit Checkpoints)

- **S1 (`0/3` Auto-Route):** $R_{\text{jump,eff}} = 35.00 \times 1.0000^{0.50} = 35.00\ \text{map units}$ เชื่อมถึง `454/1,000` ระบบจาก `GBZB-575` แต่ไป `TNWZ-441` ($D=53.27$) ใน 1 Hop ไม่ถึง จึงคำนวณ `Shortest` ได้ `2 Hops = 55.14 u` (`GBZB-575[0] -> LPJZ-330[4] -> TNWZ-441[10]`, $F_{\text{route}} = 55.14\ \text{Cells}$) หรือ `Prefer Safe` `4 Hops = 78.28 u` ($78.28\ \text{Cells}$).
- **S2 (`3/3`):** $\mu = 100 / 115 = 0.869565$; $\mu^{0.85} = 0.88798 \Rightarrow a_{\text{eff}} = 30 \times 0.88798 = 26.64\ \text{m/s}^2$; $\mu^{0.70} = 0.90680 \Rightarrow \omega_{\text{eff}} = 20 \times 0.90680 = 18.14^\circ/\text{s}$; $R_{\text{jump,eff}} = 35.00 \times 0.869565^{0.50} = 32.64\ \text{map units}$; $\mu^{-0.65} = 1.09511 \Rightarrow F_{\text{route}}(\text{Shortest } 55.14) = 60.38\ \text{Cells}$ (และ Direct 1-Hop อ้างอิง `58.34 Cells`).
- **S3 (`Cargo Overcap 4.5/3`):** ส่วนเกิน $1.5\ \text{Units} = 7.5\ \text{t} \times 1.6 = 12.0\ \text{t}$, $M_{\text{total}} = 100 + 15 + 12 = 127.0\ \text{t}$, $\mu = 100 / 127 = 0.787402$, $R_{\text{jump,eff}} = 35.00 \times 0.787402^{0.50} = \mathbf{31.06\ \text{map units}}$ ทำให้ช่วงกระโดดหดลงจนระบบบังคับ Re-plot เป็น `3 Hops = 67.82 u` (`GBZB-575[0] -> FBQZ-441[2] -> LPJZ-330[4] -> TNWZ-441[10]`), $\mu^{-0.65} = 1.16806 \Rightarrow F_{\text{route}} = 67.82 \times 1.16806 = \mathbf{79.22\ \text{Cells}}$ และ Spool Time เพิ่ม $1 + 1.8(0.50) = 1.90\times$.
- **S4 (`Reactor Overcap 1.35 + Boost`):** $\Delta\rho = 0.35$, $G_{\text{overcap}} = 1 + 0.75(0.35)^{0.80} = 1 + 0.75(0.431772) = 1.3238$, $\dot{H}_{\text{overcap}} = 4.5(e^{0.84} - 1) = 4.5(2.31637 - 1) = 5.92\ \text{HU/s}$, $\text{SigMult} = 1 + 2.5(0.35)^2 = 1.3063\times$. มวลรวม `117 t` ($\mu = 0.8547$) ได้ $a_{\text{eff}} = 30 \times 0.8547^{0.85} \times 1.3238 = 34.75\ \text{m/s}^2$ และ $R_{\text{jump,eff}} = 35.0 \times 0.8547^{0.50} \times (1 + 0.1133) = \mathbf{36.02\ \text{map units}}$ (กลับมาวิ่ง `2 Hops = 55.14 u` ได้ด้วย $F_{\text{route}} = 61.06\ \text{Cells}$).
- **S5 (`Open Cap 2.20`):** $\Delta\rho = 1.20$, $G_{\text{overcap}} = 1 + 0.75(1.20)^{0.80} = 1.8678$, $\dot{H}_{\text{overcap}} = 8.0(e^{2.88} - 1) = 8.0(17.81427 - 1) = 134.51\ \text{HU/s}$, $\text{SigMult} = 1 + 2.5(1.20)^2 = 4.60\times$. ด้วย $R_{\text{jump,base}}=50.0$ และ $\beta_{\text{nav}}=0.5637$ ได้ $R_{\text{jump,eff}} = 50.0 \times 0.7805^{0.50} \times 1.5637 = \mathbf{69.07\ \text{map units}}$ ($\ge 65.0$ เชื่อมถึง `1,000/1,000` ระบบ 100% และกระโดดตรง 1 Hop `53.27` ไป `Z-10` ได้ทันทีด้วยเชื้อเพลิงเพียง $53.2719 \times 0.7805^{-0.65} \times 0.75 = \mathbf{46.94\ \text{Cells}}$).
