# 04 — Technical Parameters, Assembly Architecture & UI/UX Flow

> **เอกสารอ้างอิงทางเทคนิคและ UX/UI (Phase A Deliverable)**  
> **โปรเจกต์:** Astral Deep RENEW · Unity C# (`.asmdef` Modular Architecture) · PC 16:9 (`1920×1080`)  
> **เอกสารต้นฉบับที่ยึดถือ:** [Architecture.md](../Architecture.md) · [CodingStandards.md](../CodingStandards.md) · [GameplayDesign.md](../GameplayDesign.md) · [DESIGN.md](../../Design/UI/DESIGN.md) · [BRIEF.md](../../Design/UI/BRIEF.md)

---

## 0. กฎเหล็กทางสถาปัตยกรรม (Technical Invariants)

ระบบเกมเพลย์ เศรษฐกิจ Overcap การค้นพบลับ และ UI ทั้งหมดต้องขยายตัวบนโครงสร้างเดิมโดย **ไม่ละเมิดกฎ 5 ข้อ** ต่อไปนี้:

1. **การแยกขาดระหว่างโหมดด้วย `.asmdef`:** `AstralDeep.GalaxyMap` และ `AstralDeep.SystemView` **ห้ามอ้างถึงกันโดยตรงเด็ดขาด** การเปลี่ยนโหมดและการแลกเปลี่ยนสถานะทั้งหมดต้องผ่าน `GameModeManager` และ `ModeContext` ใน `AstralDeep.Core` ร่วมกับ DTO ใน `AstralDeep.Data` เท่านั้น
2. **มาตรฐานหน่วยระยะเดียว (`1 Unity unit = 1 metre`):** กำหนดไว้ที่เดียวใน `AstralDeep.Core.DistanceUnits` (`MetresPerUnit = 1f`, `KilometreThreshold = 1000f`) ข้อความระยะทางทั้งหมดที่แสดงต่อผู้เล่นต้องผ่าน `DistanceUnits.Format()` ห้ามต่อ `"m"` เอง
3. **ความสุ่มเชิงกำหนด (`Deterministic System.Random`):** สิ่งที่สร้างจาก `galaxies.json` (1,000 ระบบดาว, 2,358 สถานี) ทั้งพิกัดดาว ตลาดสถานีเริ่มต้น (`StationMarketState`) และจุดค้นพบลับ (`DiscoveryNode`) ต้องใช้ `System.Random` จาก deterministic seed เท่านั้น ห้ามใช้ `UnityEngine.Random` เพื่อให้เข้าสู่ระบบเดิมหรือโหลดเซฟกี่ครั้งก็ได้โครงสร้างพื้นฐานตรงกัน 100% (ยกเว้นจุดเกิดยานต่อการเข้าแต่ละครั้งใน `SystemViewMode.SpawnShip` ที่ตั้งใจให้เปลี่ยนตำแหน่งตามบริบท)
4. **การแปลงค่าตัวเลขและข้อบังคับ C#:** ใช้ `CultureInfo.InvariantCulture` เสมอ, `1 ไฟล์ = 1 type`, ฟิลด์ Inspector ใช้ `[SerializeField] private` พร้อม Read-only Property, ห้ามใช้ `GameObject.Find` / `FindObjectOfType` ใน `Update`, และห้ามใช้ mutable static singleton/event
5. **Contextual Flight HUD & Floating Windows (`Design/UI/DESIGN.md`):** หน้าจอเป็น Overlay โปร่งใส `1920×1080` (ไม่มี scrim หรือ starfield บังฉาก 3D), Flight HUD แสดงผลเฉพาะบริบท (Contextual) ไม่รกกลางจอ, หน้าต่างสถานีเป็น Floating Windows สีเข้ม `#131316` / `#1C1C20` พร้อมสี Accent เดียว `#8B6CFF` และ Coral `#E07A6A` สำหรับเหตุผลที่คำสั่งถูกล็อกเท่านั้น

---

## 1. การแมปพารามิเตอร์ลงโครงสร้าง Unity Assembly (`AstralDeep.*`)

### 1.1 Dependency Graph & ขอบเขตการขยายแต่ละ Assembly

ตารางต่อไปนี้แสดง `.asmdef` ปัจจุบันและขอบเขตการขยายที่รักษา Dependency Graph แบบ Acyclic (DAG) ได้ 100%:

| Assembly | อ้างถึงได้ (`.asmdef references`) | หน้าที่เดิมที่มีอยู่ | ส่วนขยายสำหรับ GDD เต็มรูปแบบ |
|---|---|---|---|
| `AstralDeep.Data` | *(ไม่มี — Pure C# & Newtonsoft.Json)* | `GalaxyDatabase`, `GalaxyData`, `StarData`, `PlanetData`, `MoonData`, `StationData`, `MiningSiteData` | Definitions (`ResourceDefinition`, `ModuleDefinition`, `AmbitionCharterDefinition`, `DiscoveryRuleDefinition`), Pure Calculators (`ShipPhysicsMath`, `StationPricingMath`, `WarpJumpMath`, `DeterministicSeed`), Navigation & Pathfinding (`NavRouteState`, `RouteWaypoint`, `RoutePreference`, `NavGraphPathfinder` — Deterministic A* บน `GalaxyDatabase`), Runtime & Save DTOs (`StationMarketState`, `StationDeltaRecord`, `DiscoveryRecord`, `ContractState`, `ShipLoadoutSnapshot`, `PlayerSaveState`) |
| `AstralDeep.Ships` | *(ไม่มี — Pure Unity Simulation)* | `Ship`, `StandardShip`, `ShipStats`, `ArrivalMode` | ขยาย `ShipStats` (เพิ่ม Mass/Cargo/Reactor/Thermal/Signature/WarpFuel และ `_maxJumpRange = 35f`), เพิ่ม `ShipRuntimeState` (`EffectiveJumpRange` $R_{\text{jump,eff}}$), `OvercapState`, `ModuleSlot`, `PowerAllocationMatrix`, และขยาย `Ship.Tick()` ให้คำนวณ $\mu, a_{\text{eff}}, \omega_{\text{eff}}, R_{\text{orbit,min}}, G_{\text{overcap}}, \dot{H}_{\text{overcap}}, \text{SigMult}$ |
| `AstralDeep.Core` | `AstralDeep.Data`, `Unity.InputSystem` | `GameModeManager`, `IGameMode`, `ModeContext`, `GameModeId`, `OrbitCamera`, `DistanceUnits`, `OrbitCameraInput`, `OrbitCameraCommand` | ขยาย `ModeContext` (ส่ง `GalaxyIndex`, `TargetStationIndex`, `ArrivalKind`, `WarpFuelSpent`, `OutgoingVector`), เพิ่ม `GameSessionState` (ถือ `PlayerSaveState` และ `NavRouteState`), `SavePersistenceService`, `JumpTransitionResult`, และ **`GameModeManager.AdvanceRouteHop()`** (เปลี่ยนระบบภายใน `SystemView` โดยไม่ต้องสลับกลับไป `GalaxyMapMode`) |
| `AstralDeep.GalaxyMap` | `AstralDeep.Core`, `AstralDeep.Data`, `Unity.InputSystem`, `UnityEngine.UI` | `GalaxyMapMode`, `GalaxyMapSpawner`, `GalaxyMarker`, `GalaxySelector`, `GalaxyNameLabel`, `GalaxyMapInput` | `CurrentLocationBeacon` ("You Are Here" Beacon), `RoutePolylineRenderer` (เส้นเชื่อม Hop สีตาม Security), `CoordinateSearchBar` (ค้นหา System Code / Station Alias / พิกัด 3D `(X,Y,Z)`), `RoutePlannerPanel` (`Set Destination`, `Shift+Click Add Waypoint`, `Loop Route`, `5 Saved Route Slots`, 3 Profiles), `GalaxyTooltipPresenter`, `WarpRouteValidator`, `GalaxyDiscoveryOverlay` |
| `AstralDeep.SystemView` | `AstralDeep.Core`, `AstralDeep.Data`, `AstralDeep.Ships`, `Unity.InputSystem`, `UnityEngine.UI` | `SystemViewMode`, `SolarSystemBuilder`, `PlayerPilot`, `MoveOrderGizmo`, `MoveOrderHud`, `OrbitMotion`, `OrbitLine`, `CelestialSpin`, `SystemViewInput` | **Bridge Layer** (`ShipStateMapper` แปลง `ShipLoadoutSnapshot` $\leftrightarrow$ `Ship` / `ShipRuntimeState`), Interactables (`DockingBeacon`, `SalvageWreckNode`, `AnomalySignalNode`, `MiningSiteNode`), `RouteStripHud` (Contextual Hop Pips), `OutgoingWarpBracket` (`#8B6CFF` + `[J]` Direct Chain-Jump), `AutopilotController` (`[V]` Toggle ผ่าน `PlayerPilot`/`Ship.Move()`), `StationFloatingWindowController`, `ContextualTargetHud`, `OvercapContextGauge`, `CharterTrackerPill` |
| `AstralDeep.Editor` | ทุก Assembly (เฉพาะ Editor) | เครื่องมือสร้าง prefab/asset | ผูก Canvas Overlay, Floating Window Prefab, Contextual HUD และ Catalog Assets (SO/JSON) ด้วย patch script ลง `Boot.unity`/`Game.unity` |
| `AstralDeep.Tests.EditMode` | `Core`, `Data`, `Ships`, `SystemView` (เฉพาะ Editor) | `GalaxyDatabaseTests`, `SolarSystemBuilderTests`, `ShipTests`, `PlayerPilotTests` | เพิ่ม `ShipOvercapMathTests`, `StationPricingMathTests`, `WarpJumpMathTests`, `DeterministicSeedTests`, `SaveDeltaPersistenceTests`, `DiscoveryRuleTests` |

> **เหตุผลเชิงสถาปัตยกรรมที่ `AstralDeep.Ships` ไม่ต้องอ้างถึง `AstralDeep.Data`:**  
> ใน `.asmdef` เดิม `AstralDeep.Ships` ไม่มี dependency ภายในเลย หากบังคับให้ `Ships` รู้จัก `Data` จะเกิดการผูกมัดกับ JSON/Save Schema โดยไม่จำเป็น ดังนั้น **`AstralDeep.Data` จะเก็บเฉพาะข้อมูลบริสุทธิ์ (`ShipLoadoutSnapshot`, `InstalledModuleSnapshot`)** และ **`AstralDeep.Ships` จะเก็บ Pure Simulation (`ShipStats`, `ShipRuntimeState`, `OvercapState`)** จากนั้น **`AstralDeep.SystemView` (ซึ่งอ้างถึงทั้ง `Core`, `Data`, `Ships`) ทำหน้าที่เป็น Assembler/Mapper** โหลดสถานะจาก `GameModeManager.Session` เข้าสู่ `Ship` ตอน `SystemViewMode.Enter()` และเขียนกลับตอน `Exit()` หรือตอนกด Save ที่ท่า

### 1.2 การแมป Baseline Values & สูตรหลักลง `AstralDeep.Ships`

`ShipStats.cs` ปัจจุบันมี 5 ค่าพื้นฐาน (`_maxSpeed = 15f`, `_acceleration = 5f`, `_turnRate = 45f`, `_maxOrderRadius = 90f`, `_orbitRadius = 30f`) ให้คงฟิลด์และ Property เดิมทั้ง 5 ตัวไว้ทั้งหมดเพื่อไม่ให้ `StandardShip.prefab` และ `ShipTests.cs` เสียความเข้ากันได้ แล้วขยายฟิลด์ใน `ShipStats` ดังนี้:

| ฟิลด์ใน `ShipStats` (Inspector) | ค่า Baseline `StandardShip` | หน่วย | สูตร/บทบาทที่เชื่อมโยง |
|---|---|---|---|
| `_maxSpeed`, `_acceleration`, `_turnRate`, `_maxOrderRadius`, `_orbitRadius` | `300`, `30`, `20`, `10000`, `1000` | `m/s`, `m/s²`, `deg/s`, `m`, `m` | ค่า rebalance สเกลจริง ([Implement_SystemScaleAndWarp.md §13](../Implement_SystemScaleAndWarp.md)) เปลี่ยนใน `StandardShip.prefab` และ default ของ `ShipStats` พร้อมแก้ `ShipTests.cs` |
| `_turnAcceleration` (Agility) | `8` | `deg/s²` | อัตราเร่งของการหันยาน ตั้งต่อลำใน `Ship.json` (`turnAcceleration`): S-01 `8`, S-02 `4.5`, S-03 `14` |
| `_dryMass` (`DryMass`) | `100` | `t` (tonnes) | $M_{\text{dry}}$ ใน $\mu = M_{\text{dry}} / M_{\text{total}}$ |
| `_cargoCapacity` (`CargoCap`) | `3` | `Units` (`5 t/unit` nominal) | ฐานคำนวณ $\rho_{\text{cargo}} = \text{UsedUnits} / \text{CargoCap}$ |
| `_contractSlotCap` / `_dataBufferCap` | `1` / `5` | `Slots` (`0 t`) | ช่องภารกิจแยก + Data Buffer สำหรับ `Signal Report` (`0 t`) |
| `_reactorOutput` (`ReactorOutput`) | `100` | `MW` | กำลังผลิตฐานสำหรับ $\rho_{\text{power}} = \text{PowerDraw} / \text{ReactorOutput}$ |
| `_thermalCap` (`ThermalCap`) | `100` | `HU` | เพดานความร้อนสะสมก่อนเข้าสู่ Thermal Runaway |
| `_coolingRate` (`CoolingRate`) | `6` | `HU/s` | อัตราคายความร้อนฐานของระบบระบาย |
| `_baseSignature` (`BaseSignature`) | `25` | `m` | ระยะตรวจจับฐาน คูณด้วย $\text{SigMult} = 1 + 2.5(\Delta\rho)^2$ |
| `_warpFuelCap` (`WarpFuelCap`) | `100` | `Cells` | ถังเชื้อเพลิงวาร์ปสำหรับข้ามระบบใน `GalaxyMap` |
| `_hullGLimit` (`HullGLimit`) | `4.67` | `G` | $G_{	ext{hull}}$ ใน Hull Stress: $G_{	ext{limit}} = G_{	ext{hull}} / (1 + \Delta
ho_{	ext{cargo}})$ |
| `_maxJumpRange` (`MaxJumpRange`) | `35.0` | `map units` | ระยะกระโดดสูงสุดต่อ 1 Hop ($R_{\text{jump,base}}$): $R_{\text{jump,eff}} = R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}})$ |

**การทำงานร่วมกับ `Ship.cs` ปัจจุบัน (Prototype Bridge Note):**
- ใน `Ship.cs` ปัจจุบัน `TurnRadius = CurrentSpeed / (_stats.TurnRate * Mathf.Deg2Rad)` และ `OrbitRadius = Mathf.Max(_stats.OrbitRadius, TurnRadius * 1.2f)`
- เมื่อขยายสู่ระบบสมดุลเต็มรูปแบบ ให้ `Ship.Tick()` รับค่า Effective Stats จาก `ShipRuntimeState`:
  - $M_{\text{total}} = M_{\text{dry}} + M_{\text{modules}} + M_{\text{cargo,weighted}}$ โดยที่เมื่อ $1.0 < \rho_{\text{cargo}} \le 1.50$ น้ำหนักส่วนเกิน (`ExcessUnits`) คิดเป็น `5 t × 1.6 = 8 t/unit`
  - $\mu = M_{\text{dry}} / M_{\text{total}}$
  - $a_{\text{eff}} = a_{\text{base}} \cdot \mu^{0.85} \cdot (1 + \beta_{\text{thrust}})$
  - $\omega_{\text{eff}} = \omega_{\text{base}} \cdot \mu^{0.70} \cdot (1 + \beta_{\text{rcs}})$ (หน่วย `deg/s`, แปลงเป็น `rad/s` ด้วย $\omega_{\text{eff,rad}} = \omega_{\text{eff}} \cdot \frac{\pi}{180}$)
  - $R_{\text{orbit,min}} = \max\!\left(R_{\text{orbit,base}},\ 1.2\,\frac{v}{\omega_{\text{eff,rad}}}\right)$ (ใช้แทนที่ค่าคงที่เดิมเมื่อเปิดใช้งานโหมดฟิสิกส์มวลเต็มรูปแบบ โดยคง `ShipStats.OrbitRadius` เป็นพื้นล่าง `1,000 m` ตามสเปก)
- **Overcap Mechanics ใน `OvercapState` (อัปเดตทุก `Ship.Tick`):**
  - อัตราส่วน Overcap: $\rho = \text{Current} / \text{Cap}$, ส่วนเกิน $\Delta\rho = \max(0,\ \rho - 1.0)$
  - ช่วงปกติ: $\rho \le 1.0$ | ช่วง Mid-game Overcap: $1.0 < \rho \le 1.50$ | ช่วง `Open Cap`: ขยายเพดานได้ถึง $\rho \le 2.50+$ (ควบคุมโดย `OvercapCapLimit` จาก Flag ใน `PlayerSaveState`)
  - ตัวคูณกำลังส่ง/โมดูล: $G_{\text{overcap}}(\Delta\rho) = 1 + 0.75 \cdot (\Delta\rho)^{0.80}$
  - ความร้อนส่วนเกินที่เกิดต่อวินาที: $\dot{H}_{\text{overcap}} = H_{\text{base}} \cdot \left(e^{2.4 \cdot \Delta\rho} - 1\right)$
  - ตัวคูณระยะการถูกตรวจจับ (Signature): $\text{SigMult} = 1 + 2.5 \cdot (\Delta\rho)^2$
  - ผลต่อ Warp Spool Time เมื่อบรรทุกเกิน: $T_{\text{spool,eff}} = T_{\text{spool,base}} \cdot (1 + 1.8 \cdot \Delta\rho_{\text{cargo}})$ และตรวจ Hull Stress check เมื่อเลี้ยวด้วยความเร็วเชิงมุมสูง ($G_{\text{limit}} = G_{\text{hull}} / (1 + \Delta\rho_{\text{cargo}})$, $G_{\text{hull}} = 9.33\text{G}$)

### 1.3 Data & ScriptableObject Schemas (`AstralDeep.Data`)

คลาสข้อมูลและ ScriptableObject (หรือ JSON Catalog Loader ที่แปลงเป็น immutable runtime lookup) ออกแบบตามมาตรฐาน `AstralDeep.Data`:

#### (1) `ResourceDefinition` (Catalog Definition — Read-only)
| Field | Type | Constraints / Values | คำอธิบาย |
|---|---|---|---|
| `ResourceId` | `string` | e.g. `"scrap_metal"`, `"sensor_core"`, `"signal_report"` | รหัสอ้างอิงเฉพาะ (`snake_case`) |
| `DisplayNameTh` / `DisplayNameEn` | `string` | `"เศษโลหะ"` / `"Scrap Metal"` | ชื่อแสดงผลตามภาษาที่เลือก |
| `Family` | `ResourceFamily` (enum) | `AlloyOre`, `GasIsotope`, `SensorQuantum`, `BioColony`, `AnomalyArtifact` | 1 ใน 5 ตระกูลทรัพยากรหลัก |
| `Tier` | `int` | `0..3` | ระดับความซับซ้อน (Tier 0 = Prologue) |
| `BasePrice` | `float` | `Scrap=10`, `SensorCore=40`, `SignalReport=45` | $P_{\text{base}}(i)$ (หน่วย `Cr`) |
| `UnitVolume` | `float` | `1f` (Cargo), `0f` (Data Buffer เช่น `SignalReport`) | ช่อง `CargoCap` ที่ใช้ต่อ 1 ชิ้น |
| `UnitMassTonnes` | `float` | `5f` (nominal), `0f` (Data) | มวลต่อ 1 หน่วยสำหรับคำนวณ $M_{\text{total}}$ |
| `SecuritySensitivity` ($\alpha_i$) | `float` | `[0.0f .. 2.5f]` | ความไวต่อ `SecurityLevel` ใน $R_{\text{sec}}(i, S_g) = 1 + \alpha_i \max(0, 0.8 - S_g)$ |
| `PriceElasticity` ($\gamma_i$) | `float` | `[0.5f .. 1.8f]` | ความยืดหยุ่นของราคาต่อ $(D_{\text{demand}}/S_{\text{supply}})^{\gamma_i}$ |
| `SupportsPurityOvercap` | `bool` | `true/false` | รองรับการกลั่น/บีบอัด Purity $\pi \in [1.0, 2.0]$ หรือไม่ |
| `UsagePaths` | `ResourceUsageTag[]` | `Sell`, `Arbitrage`, `Craft`, `RefineOvercap`, `Catalyst`, `FactionContract` | ทางเลือกการใช้งาน (3–4+ ทางต่อชิ้น) |

#### (2) `ModuleDefinition` (Catalog Definition — Read-only)
| Field | Type | Constraints / Values | คำอธิบาย |
|---|---|---|---|
| `ModuleId` | `string` | e.g. `"basic_scanner_mk1"` | รหัสโมดูล |
| `SlotType` | `ModuleSlotType` (enum) | `sensor`, `thruster`, `warpDrive`, `reactor`, `cooling`, `cargo`, `utility`, `weapon` | ประเภทช่องติดตั้งบนยาน (ค่าใน `Item.json`, ดู §1.3.1) |
| `Tier` | `int` | `0..3` | ระดับโมดูล |
| `BuyPrice` | `float` | `180f` สำหรับ `Basic Scanner Mk.I` | ราคาซื้อขาดที่สถานี (`Cr`) |
| `CraftCreditsCost` | `float` | `100f` สำหรับ `Basic Scanner Mk.I` | ค่าช่างประกอบ (`Cr`) |
| `CraftIngredients` | `IngredientEntry[]` | `[{scrap_metal, 2}, {sensor_core, 1}]` | วัตถุดิบสำหรับประกอบ |
| `MassTonnes` | `float` | `>= 0f` | $M_{\text{modules}}$ ที่เพิ่มให้ยาน |
| `PowerDrawMw` | `float` | `>= 0f` | พลังงานที่ใช้ (MW) เทียบกับ `ReactorOutput` |
| `HeatPerSecondBase` | `float` | `>= 0f` | $H_{\text{base}}$ เมื่อทำงานหรือ Overcap |
| `StatModifiers` | `StatModifierBlock` | `BetaThrust`, `BetaRcs`, `SensorRange`, `ScanBandwidth`, `EtaDrive`, `CargoBonus`, `CoolingBonus` | ค่าปรับแต่งสมรรถนะยาน (และคูณด้วย $1 + 0.6(\pi - 1)$ เมื่อคราฟต์ด้วย Purity $\pi > 1.0$) |
| `UnlocksCommands` | `ShipCommandTag[]` | e.g. `[ScanWeakSignal]` | คำสั่งบริบทที่ปลดล็อกเมื่อติดโมดูลนี้ |

#### (3) `AmbitionCharterDefinition` (Goal & Ending Spec)
| Field | Type | Constraints / Values | คำอธิบาย |
|---|---|---|---|
| `CharterId` | `string` | `"relay_architect"`, `"meridian_mogul"`, `"abyssal_cartographer"`, `"sovereign_outfitter"` | 1 ใน 4 สายเป้าหมายหลักที่ผู้เล่นเลือกได้ |
| `PrerequisiteFlags` | `string[]` | e.g. `["tier0_scanner_installed"]` | เงื่อนไขเปิดให้เลือกหลังจบ Tier 0 |
| `Acts` | `CharterActStage[3]` | `Act 1`, `Act 2`, `Act 3` | ลำดับขั้นตอนที่มี Goal Predicate ชัดเจน (ไม่สะเปะสะปะ) |
| `FinaleCondition` | `CharterFinalePredicate` | Thresholds / Milestones / Choice ID | เงื่อนไขจบสายและปิดฉากรับเครดิต |
| `GrantsOpenCapOnClear` | `bool` | `true` | ปลดล็อกโหมด `Open Cap` (`250%+`) เมื่อจบ Charter |
| `LegacyRewardBlueprintId` | `string` | Blueprint ID | แบบพิมพ์พิเศษติดตัวเมื่อเล่นต่อใน `Open Cap` |

#### (4) `DiscoveryRuleDefinition` (Zero-Tutorial Reward Trigger)
| Field | Type | Constraints / Values | คำอธิบาย |
|---|---|---|---|
| `RuleId` | `string` | e.g. `"arbitrage_shadow_broker"`, `"cold_drift_stealth"`, `"ghost_relay_resonance"`, `"z10_awakening"` | รหัสกฎการค้นพบลับ |
| `TriggerKind` | `DiscoveryTriggerKind` (enum) | `MarginThreshold`, `StealthSignatureBelow`, `OrbitAngleResonance`, `PurityMixCraft`, `CoronaHeatSkim`, `SupplyInjection` | ประเภทเงื่อนไขเชิงระบบ (ไม่มี Tutorial ชี้ตรง) |
| `RequiredMinMarginRatio` / `TargetThreshold` | `float` | ตัวเลขเกณฑ์เชิงฟิสิกส์/เศรษฐกิจ | เช่น Margin ต่อเที่ยวเกินเกณฑ์ซ้ำ 2 ครั้ง, Signature ต่ำกว่า threshold ขณะอยู่ใกล้ศัตรู, หรือเติม Supply Outpost `Size=1` |
| `DeterministicPlacementRule` | `PlacementRuleSpec` | Filter จาก `SecurityLevel`, `Technology`, `PlanetType`, `MiningSites` | กฎวาง Node ลับลงบนระบบดาวจาก Seed โดยไม่ฮาร์ดโค้ดทุกพิกัด |
| `RewardPayload` | `DiscoveryReward` | Blueprint / Log Entry / Shadow Contact / Outpost Tier-Up | สิ่งที่ปลดล็อกและบันทึกลง Discovery Log |

#### (5) `StationMarketState` (Runtime Computed State — Not All Saved!)
| Field | Type | Formula / Source | คำอธิบาย |
|---|---|---|---|
| `StationKey` | `string` | `"{galaxyIndex}:{planetIndex}:{stationIndex}"` | Composite ID ของสถานีใน `galaxies.json` (1 ใน 2,358 แห่ง) |
| `BaselineProduction` ($A_{\text{prod}}$) | `float` | คำนวณจาก `Technology` ($T_s$), `Size` ($Z_s$), `PlanetType`, `LifeRate`, `MiningSites.Count` | ตัวคูณความสามารถผลิตฐาน |
| `BaselineDemand` / `BaselineSupply` | `float` | Seeded `System.Random` จาก `StationKey` + System Traits | อุปสงค์/อุปทานฐาน ณ เวลา $t=0$ |
| `StationTaxRate` ($\tau_s$) | `float` | คำนวณจาก `SecurityLevel` ($S_g$) และ `Factions` ($F_s$) | ภาษี/ส่วนต่างซื้อขาย: $\text{Buy} = P(1+\tau_s)$, $\text{Sell} = P(1-\tau_s)$ |
| `SupplyDelta` / `DemandDelta` | `float` | มาจาก `StationDeltaRecord` ใน Save (ค่าเริ่มต้น `0`) | ผลสะสมจากการค้าของผู้เล่น + Mean Reversion |
| `EventMultiplier` ($E_{\text{event}}$) | `float` | `1.0f` หรือจาก Event Seed ของรอบ Jump | ตัวคูณเหตุการณ์ชั่วคราว |
| `LastUpdatedJumpTick` | `int` | จาก `StationDeltaRecord` | ใช้คำนวณ Mean Reversion แบบ Lazy Evaluation |

#### (6) `PlayerSaveState` (Delta-Only Save File Schema)
| Field | Type | Purpose |
|---|---|---|
| `SaveVersion` | `int` | เวอร์ชันสำหรับ Migration |
| `LastSavedUtcIso` | `string` | เวลาบันทึกล่าสุด (`CultureInfo.InvariantCulture`) แสดงที่หน้าสถานีตาม `GameplayDesign.md` |
| `PilotName` / `ShipName` | `string` | ชื่อนักบินและยานมือสอง |
| `CurrentGalaxyIndex` / `CurrentStationKey` | `int` / `string` | ระบบและท่าที่เทียบล่าสุด (เริ่มต้น `0` / `"0:3:0"` = `GBZB-575` Lantern Dock) |
| `Credits` | `float` | เงินคงเหลือ (`40f` ตอนเริ่ม) |
| `ShipLoadout` | `ShipLoadoutSnapshot` | `ShipPrefabId`, `WarpFuelCells`, `HullIntegrity`, `InstalledModules[]` (พร้อม Purity $\pi$ ที่คราฟต์), `CargoStacks[]` (ItemId, Qty, Purity $\pi$), `DataReports[]` |
| `IsOpenCapUnlocked` / `MaxOvercapRatio` | `bool` / `float` | `false / 1.50f` ในเกมหลัก, `true / 2.50f+` เมื่อปลดล็อก `Open Cap` |
| `ActiveContract` | `ContractState` | สัญญาปัจจุบัน (จำกัด 1 ช่องภารกิจหลัก + ข้อมูลปลายทาง) |
| `ActiveCharterId` / `CharterStages` | `string` / `Dictionary<string, int>` | ความคืบหน้าของ Ambition Charter ทั้ง 4 สาย |
| `VisitedGalaxyIndices` | `HashSet<int>` | รายการระบบที่เคยเข้าไปแล้ว (ใช้คุมการแสดงข้อมูลใน `GalaxyMap`) |
| `DiscoveredNodeIds` / `UnlockedBlueprints` | `HashSet<string>` | รายการความลับและแบบพิมพ์ที่ค้นพบแล้ว |
| `LootedSalvageNodeIds` / `CompletedTxIds` | `HashSet<string>` | ป้องกันการเก็บซากหรือรับค่าจ้างจาก ID เดิมซ้ำ (`Idempotency`) |
| `StationDeltas` | `Dictionary<string, StationDeltaRecord>` | **Delta Only:** เก็บเฉพาะสถานีที่ผู้เล่นเคยซื้อ-ขาย หรือเปลี่ยนระดับ Awakening (ไม่ต้องเก็บครบ 2,358 แห่ง) |
| `ActiveRoute` | `NavRouteState` | แผนการเดินทาง Multi-Hop ปัจจุบัน (`Waypoints[]`, `CurrentHopIndex`, `Preference`, `IsLoopRoute`, `TotalEstimatedFuel`) |
| `SavedRoutes` | `List<NavRouteState>` | ช่องบันทึกเส้นทางโปรดสูงสุด `5 Saved Route Slots` (เช่น Triangle `A -> Z-10 -> FBQZ -> A`) |
| `GlobalJumpTick` | `int` | ตัวนับจำนวนครั้งที่ Warp ข้ามระบบ เพื่อคำนวณ Mean Reversion ของตลาด |

### 1.3.1 Item, Inventory และช่อง Module (โครงที่ใช้จริง)

คำนิยามของทุกอย่างที่ผู้เล่นมีได้ รวมทั้ง**ยาน** อยู่ใน `Assets/AstralDeep/Data/Item.json` ไฟล์เดียว (ไม่ใช้ ScriptableObject) ถ้าชื่อ field ในตาราง §1.3 ไม่ตรงกับไฟล์ ให้ยึดไฟล์

**ใช้ได้แล้ว**
- `GameData.Database.GetItem(id)` คำนิยาม item · `GameData.Ships.Get(id)` ข้อมูลยาน · `GameData.Player` ของของผู้เล่น
- `AddItem` ได้ `ItemInstance { InstanceId, ItemId, Quantity }` · เงินเข้า wallet · ยาน/สกิน/blueprint เข้า `Hangar` · ที่เหลือเข้า cargo ของยานที่ขับ
- ที่เก็บ: `Inventory` (cargo ลำที่ขับ), `CargoOf(shipInstanceId)`, `Storage(stationId)`, `Hangar` · ทุกที่ใช้ `AddItem / CanAdd / GetItem / RemoveItem / Move` เหมือนกัน
- เงิน: `Credits`, `AddCredits`, `TrySpendCredits` · event `Changed`
- module: `FitModule`, `UnfitModule`, `ModulesOf` · เก็บใน `ItemInstance` ของยาน
- ยาน: โมเดล texture stat การบิน และ `hullPoints` มาจาก `Data/Ship.json` ใช้ material เดียว · `ItemInstance` ของยานเก็บเลือดที่เหลือ · เปลี่ยนยานแล้วโมเดลเปลี่ยนเมื่อโหลดฉากครั้งถัดไป
- ความจุ cargo มาจาก module ช่อง `cargo` บรรทุกเกินได้ 150%

**ช่อง module** (รวมชุดเดิมของ GDD กับของ `Item.json`)

| ช่อง | ชื่อเดิมใน GDD | ตัวอย่าง module | S01-S03 (draft) |
|---|---|---|---|
| `sensor` | `Scanner` | Basic Scanner Mk.I | 1 |
| `thruster` | `Thruster` | - | 1 |
| `warpDrive` | `WarpDrive` | Warp Drive Mk.II | 1 |
| `reactor` | `Reactor` | - | 1 |
| `cooling` | `Cooling` | Heat Sink | 1 |
| `cargo` | `CargoRack` | Cargo Rack Mk.I | 1 |
| `utility` | `Special` | Thermal Baffle (โล่/เป้าลวงอยู่ช่องนี้) | 1 |
| `weapon` | - | ยังไม่มี | 1 |

`weapon` ใช้ป้องกันตัว · ตอนนี้มีแค่ช่อง ระบบยิงและความเสียหายยังไม่ได้ออกแบบ

จำนวนช่องของแต่ละยานอยู่ใน `Ship.json` · module ที่ติดตั้งแล้วไม่นับ cargo · effect อื่นนอกจาก `cargoCap` ยังไม่มีผลกับยาน

### 1.3.2 ที่เก็บของและการขนส่ง (ที่เก็บ 2 แบบมีโค้ดแล้ว การขนส่งยังไม่ได้ทำ)

**ที่เก็บของมี 2 แบบ**

| | Station Storage | Cargo Hold |
|---|---|---|
| อยู่ที่ | สถานี แยกกันทุกสถานี | ยาน แยกกันทุกลำ |
| ความจุ | ไม่จำกัด | ตาม module `cargo` ของยานลำนั้น |
| เอาของ | ต้องกลับไปสถานีนั้น หรือสั่งส่ง | ตามยานไป |

- ยานแต่ละลำมี module เริ่มต้นต่างกัน ความจุจึงต่างกัน
- ช่วงเริ่มเกม ของใน storage ไม่ตามผู้เล่น

**การขนส่ง**

| | Delivery | Storage Network |
|---|---|---|
| วิธี | ยาน NPC ขนจากสถานี A ไป B | jump cargo มาให้ |
| เวลา | ตามระยะทาง | เร็วกว่า |
| ค่าบริการ | ถูกกว่า | แพงกว่า |
| การรับ | ของเข้า storage ของสถานี B | ต้องบินออกไปรับเอง |

**ข้อเสนอ (ยังไม่ยืนยัน)**
- เวลาขนส่งนับเฉพาะเวลาที่เล่น ปิดเกมแล้วไม่เดิน
- ของของ Storage Network โผล่ในระบบดาวที่ผู้เล่นอยู่ เก็บเข้า cargo hold ได้เท่าที่ยานรับไหว
- ยานที่ไม่ได้ขับจอดอยู่ที่สถานีที่ทิ้งไว้ สลับยานได้เมื่ออยู่สถานีเดียวกัน
- ความจุมาจาก module `cargo` อย่างเดียว: ยานเริ่มต้นได้ Cargo Hold ความจุ 3 และ Cargo Rack Mk.I แทนที่เป็น 5 · บรรทุกเกินได้ 150% ตามเดิม

### 1.4 Mermaid Diagram: Assembly Dependency & Cross-Mode Data Flow

```mermaid
flowchart LR
    subgraph Data["AstralDeep.Data (No Internal Deps)"]
        JSON["galaxies.json\n(1,000 Systems / 2,358 Stations)"] --> DB["GalaxyDatabase"]
        MATH["Pure Math + NavGraphPathfinder\n(A* R_jump_eff, Pricing, WarpJump)"]
        SAVE["PlayerSaveState\n(StationDeltas + ActiveRoute + 5 SavedRoutes)"]
    end

    subgraph Ships["AstralDeep.Ships (No Internal Deps)"]
        STATS["ShipStats\n(DryMass, CargoCap, Reactor, Thermal, Sig, WarpFuel, MaxJumpRange=35)"]
        RUNTIME["ShipRuntimeState + OvercapState\n(mu, a_eff, omega_eff, R_jump_eff, G_overcap, H_dot, SigMult)"]
        SHIP["Ship.Tick() / StandardShip"]
        STATS --> SHIP
        RUNTIME --> SHIP
    end

    subgraph Core["AstralDeep.Core (Refs: Data)"]
        GMM["GameModeManager\n(EnterSystem / ExitToMap / AdvanceRouteHop)"]
        CTX["ModeContext\n(GalaxyIndex, TargetStation, OutgoingVector)"]
        SESS["GameSessionState (NavRouteState) + SavePersistence"]
        GMM --> CTX
        GMM --> SESS
    end

    subgraph GMap["AstralDeep.GalaxyMap (Refs: Core, Data)"]
        GMMODE["GalaxyMapMode + CurrentLocationBeacon"]
        ROUTEUI["CoordinateSearchBar + RoutePlannerPanel\n+ RoutePolylineRenderer (3 Profiles)"]
        TOOLTIP["GalaxyTooltipPresenter + WarpRouteValidator"]
    end

    subgraph SView["AstralDeep.SystemView (Refs: Core, Data, Ships)"]
        SVMODE["SystemViewMode\n(Bridge Mapper: Save <-> Ship)"]
        BUILDER["SolarSystemBuilder\n(Seeded System + Discovery Nodes)"]
        PILOT["PlayerPilot + AutopilotController [V] + MoveOrderGizmo"]
        UI["RouteStripHud + OutgoingWarpBracket [J]\n+ StationFloatingWindow + OvercapGauge"]
    end

    Data --> Core
    Core --> GMap
    Data --> GMap
    Core --> SView
    Data --> SView
    Ships --> SView
    GMap -- "EnterSystem / Jump" --> GMM
    SView -- "ExitToMap / Save" --> GMM
```

---

## 2. State Machine ของ Flow การเล่น & Save Persistence

### 2.1 End-to-End Gameplay State Machine

วงจรการเล่นทั้งหมดขับเคลื่อนด้วย State Machine ที่มีจุดสลับโหมดชัดเจนระหว่าง `SystemView` (เกมเพลย์หลัก) และ `GalaxyMap` (แผนที่นำร่องและคำนวณเชื้อเพลิงวาร์ป):

```mermaid
stateDiagram-v2
    [*] --> DockedAtStation: New Game (GBZB-575 Lantern Dock A, 40 Cr)

    state SystemView_Loop {
        DockedAtStation --> FlightNormal: กดปุ่ม "ออกบิน" / Undock
        FlightNormal --> OrderTargeting: กด A (Radius -> Click -> Height -> Click)
        OrderTargeting --> FlightNormal: ยืนยันจุดหมาย หรือ Esc ยกเลิก
        FlightNormal --> ContextualInteract: อยู่ในระยะเป้าหมาย (Dock / Salvage / Scan)
        ContextualInteract --> DockedAtStation: [E] Dock & Auto-Save Delta
        ContextualInteract --> FlightNormal: เก็บกู้ซาก / สแกนสัญญาณเสร็จ

        FlightNormal --> OvercapWarning: rho > 1.0 (Reactor / Engine / Cargo Overcap)
        OvercapWarning --> FlightNormal: ลดโหลด / ปิด Overdrive (rho <= 1.0)
        OvercapWarning --> ThermalCrisis: CurrentHeat >= 0.90 * ThermalCap
        ThermalCrisis --> OvercapWarning: Emergency Venting / Cooling / Cut Throttle
        FlightNormal --> ChainJumpHop: กด [J] / Autopilot [V] ที่ Outgoing Vector (มี ActiveRoute)
        ChainJumpHop --> FlightNormal: AdvanceRouteHop() -> Rebuild Next System (Zero Map Toggle)
        ThermalCrisis --> EmergencyRecovery: Overheat Hull Failure (กู้กลับท่าใกล้สุด + เสียค่าซ่อม)
        EmergencyRecovery --> DockedAtStation: จ่ายค่าซ่อม / บันทึกสถานะ
    }

    FlightNormal --> GalaxyMapNav: กด Esc (ขณะไม่มี Order ค้าง) -> ExitToMap()
    OvercapWarning --> GalaxyMapNav: กด Esc -> ExitToMap() (ตรวจ Warp Spool Penalty)

    state GalaxyMap_Jump {
        GalaxyMapNav --> RoutePreview: คลิกเลือกระบบดาว (คำนวณ D_AB & F_warp)
        RoutePreview --> GalaxyJumpExecute: กด F (WarpFuel >= F_warp & Heat < 0.85 * ThermalCap)
        RoutePreview --> GalaxyMapNav: เชื้อเพลิงไม่พอ หรือ Heat >= 85% (แสดง Coral Reason)
        GalaxyJumpExecute --> SystemViewEntry: หัก F_warp, GlobalJumpTick++, EnterSystem()
    }

    SystemViewEntry --> FlightNormal: Build System + Spawn Near Entry Point

    DockedAtStation --> CharterFinaleModal: เงื่อนไข Ambition Charter Act 3 ครบ
    CharterFinaleModal --> CreditsAndOpenCapToggle: เลือกรับฉากจบ & เปิดโหมด Open Cap
    CreditsAndOpenCapToggle --> DockedAtStation: MaxOvercapRatio = 2.50+ (เล่นต่อเซฟเดิม)
```

#### ตาราง Transition Rules & Guard Conditions

| Transition | Trigger | Guard Condition | Side-Effects / State Update |
|---|---|---|---|
| `DockedAtStation -> FlightNormal` | คลิกปุ่ม `"ออกบิน"` บน Floating Window Footer | มีจุดเทียบพร้อมใช้งาน (Undock อนุญาตเสมอ แม้ Cargo Overcap $\le 1.50$) | ซ่อน Floating Window, เปิด `SystemViewInput`, ยานเคลื่อนออกจากจุดเทียบใน `ArrivalMode.FlyThrough` |
| `FlightNormal -> ContextualInteract` | ระยะถึงเป้า $\le$ Interact Radius | เป้าตรงตามเงื่อนไข (`Dock`: ทุกยาน, `Salvage`: มีช่องหรือดูได้, `Scan`: ติดตั้ง Scanner + อยู่ในระยะ) | แสดง Contextual Brackets + Prompt Pill (`[E]`, `[F]`, `[R]`) ข้างวัตถุ |
| `ContextualInteract -> DockedAtStation` | กด `E` หรือคลิก Prompt Pill `[E] Dock` | ความเร็วเข้าเทียบไม่เกินเกณฑ์ปลอดภัย หรือระยะ $\le$ Dock Radius | `ShipStateMapper` ซิงก์ `ShipRuntimeState` $\to$ `PlayerSaveState`, **Save Delta ลงไฟล์**, เปิด `StationFloatingWindow` |
| `FlightNormal -> OvercapWarning` | เปิด Overdrive / เร่งเกิน 100% / บรรทุกเกิน `CargoCap` | $1.0 < \rho \le \text{MaxOvercapRatio}$ (`1.50` ปกติ, `2.50+` ใน Open Cap) | เปิด Contextual Overcap Meter ข้างยาน, คำนวณ $G_{\text{overcap}}, \dot{H}_{\text{overcap}}, \text{SigMult}$ |
| `OvercapWarning -> ThermalCrisis` | `CurrentHeat >= 0.90 * ThermalCap` | ความร้อนสะสมสูงกว่าอัตราระบาย `CoolingRate` | แสดงแถบ Coral `#E07A6A` เตือนข้างยาน (`Critical Overheat`), โดน Burn Damage `0–2.0 HP/s`, เมื่อถึง `100%` เกิด `Thermal Trip` |
| `FlightNormal -> GalaxyMapNav` | กด `Esc` ขณะ `PlayerPilot.IsOrdering == false` | ไม่อยู่ในหน้าต่างล็อกบังคับ | `SystemViewMode.Exit()` ลบฉากระบบ, `GameModeManager.ExitToMap()` เปิด `GalaxyMapMode` |
| `RoutePreview -> SystemViewEntry` | กด `F` บนระบบปลายทางที่เลือก หรือบันทึก `ActiveRoute` | `WarpFuel >= F_hop` และ `CurrentHeat < 0.85 * ThermalCap` (Warp Safety Lock ที่ `85%`) | คำนวณเส้นทาง A* ตาม `R_jump,eff` (ถ้า Cargo Overcap จน `R_jump,eff` หด ระบบ Re-plot อัตโนมัติ), หัก $F_{\text{warp}}$, `GlobalJumpTick++`, เรียก `EnterSystem(nextHop)` |
| `FlightNormal -> ChainJumpHop -> FlightNormal` | กด `[J]` Direct Chain-Jump หรือเปิด `Autopilot [V]` ใน `SystemView` | `ActiveRoute.HasNextHop`, `WarpFuel >= F_nextHop`, `Heat < 85%` (โหมด `[V]` ล็อก $\rho_r \le 1.0$) | **ไม่ต้องสลับกลับไป `GalaxyMap`:** หัก $F_{\text{warp}}$ ของ Hop ถัดไป, `GlobalJumpTick++`, เรียก `GameModeManager.AdvanceRouteHop()` โหลดระบบถัดไปตรงๆ (ถ้าถึงปลายทางสุดท้าย สลับเป้าไปหาสถานีปลายทางให้อัตโนมัติ) |
| `DockedAtStation -> CharterFinaleModal` | เงื่อนไข Charter ครบตอนเทียบท่า | `ActiveCharterId` ผ่านครบทั้ง 3 Acts + Finale Condition | แสดงสรุปความสำเร็จของ Charter + ทางเลือกจบเรื่องและปุ่ม `Open Cap` |
| `CharterFinaleModal -> CreditsAndOpenCapToggle` | กดยืนยันเปิด `Open Cap` | ผ่าน Charter อย่างน้อย 1 สาย (หรือปลดล็อกเงื่อนไขลับ Early Open Cap) | ตั้ง `IsOpenCapUnlocked = true`, ขยายเพดาน $\rho$ เป็น `2.50+`, มอบ Legacy Blueprint แล้วกลับสู่ท่าในเซฟเดิม |

### 2.2 กฎ Deterministic Seeded Generation จาก `galaxies.json`

เนื่องจาก `galaxies.json` มี **1,000 ระบบดาว และ 2,358 สถานี** การสร้างข้อมูลทั้งจักรวาลล่วงหน้าแล้วเซฟทั้งหมดจะสิ้นเปลืองพื้นที่และเวลา I/O โดยไม่จำเป็น ระบบจึงใช้หลัก **Generate-on-Demand from Seed + Save Delta Only**:

1. **Deterministic Seed Derivation (`DeterministicSeed` ใน `AstralDeep.Data`):**
   - ห้ามใช้ `string.GetHashCode()` (ค่าเปลี่ยนได้ระหว่าง Platform/Runtime) ให้ใช้ **FNV-1a 32-bit Hash** บน string ที่จัดรูปแบบด้วย `CultureInfo.InvariantCulture`:
     - System Seed: $S_{\text{sys}} = \text{ParseOrHash}(g.\text{Seed},\ g.\text{Index})$ (เหมือนใน `SolarSystemBuilder.GetSeed`)
     - Station Market Seed: $S_{\text{mkt}} = \text{FNV1a}(\text{"MKT"} + g.\text{Index} + \text{":"} + p.\text{Index} + \text{":"} + s.\text{Index} + \text{":"} + S_{\text{sys}})$
     - Discovery Node Seed: $S_{\text{disc}} = \text{FNV1a}(\text{"DISC"} + g.\text{Index} + \text{":"} + S_{\text{sys}})$
2. **การสร้าง `StationMarketState` Baseline ณ เวลา $t = 0$ (ไม่ต้องเก็บใน Save):**
   - ใช้ข้อมูลจริงจาก `GalaxyData` (`SecurityLevel` $S_g \in [-1, 1]$), `StarData.MiningSites.Count`, `PlanetData` (`PlanetType`, `LifeRate`, `Ring`, `StationOnGround`), `StationData` (`Size` $Z_s \in [1, 3]$, `Technology` $T_s \in [1, 9]$, `Factions` $F_s \in [1, 4]$):
     - คำนวณ $A_{\text{prod}}(i, s)$: สถานีใกล้ Gas Giant (`PlanetType == "Gas"`) ได้ตัวคูณผลิต Gas Isotope สูง (ราคาถูกลง), ดาวที่ `LifeRate > 0.5` ผลิต Bio-Colony ได้มาก, ระบบที่มี `MiningSites.Count >= 4` ผลิต Alloy/Ore มาก (ส่วนระบบขาดแคลนแร่อย่าง `FBQZ-441` ที่มี `MiningSite = 1` และ `Tech = 7` จะมี $D_{\text{demand}}$ แร่ดิบสูงมาก)
     - คำนวณ $R_{\text{sec}}(i, S_g) = 1 + \alpha_i \cdot \max(0, 0.8 - S_g)$ (ทำให้ Low-Sec อย่าง `TNWZ-441` ที่ $S_g = -0.4$ และ Null-Sec อย่าง `FBQZ-441` ที่ $S_g = -0.6$ มีมูลค่าสินค้าความเสี่ยงสูงกว่า `GBZB-575` ที่ $S_g = +0.8$)
     - คำนวณภาษี/Margin ท่า $\tau_s$: แปรผกผันกับ `Factions` $F_s$ (หลาย Faction แข่งขันกันทำให้ค่าธรรมเนียมลดลง) และแปรผันตาม `SecurityLevel` (High-Sec มีภาษีมาตรฐานชัดเจน, Outpost ชายขอบ `Size=1` มีค่าบริการเฉพาะทาง)
   - ค่าที่คำนวณได้จาก Seed คือสถานะ ณ `GlobalJumpTick = 0` จึง **ไม่ถูกเขียนลงไฟล์เซฟ** จนกว่าผู้เล่นจะเข้าไปเปลี่ยนแปลงตลาดที่สถานีนั้น
3. **การสร้าง Hidden Discovery Nodes แบบ Deterministic:**
   - ใน `SystemViewMode.Enter()` หลังจาก `SolarSystemBuilder.Build(galaxy)` สร้างดาวฤกษ์ ดาวเคราะห์ และจุดขุดแร่จาก `galaxy` seed แล้ว:
   - ระบบ `DiscoveryNodeGenerator` จะใช้ `System.Random(S_disc)` สุ่มวาง Node ลับ (เช่น **Ghost Relay Resonance** ที่มุม Orbit เฉพาะรอบดาวเคราะห์/สถานี, **Silent Wreck Clusters** นอกระนาบ Ecliptic `y != 0`, หรือ **Corona Skim Pocket** ใกล้รัศมีดาวฤกษ์)
   - กฎพิเศษสำหรับ **Tier 0 Prologue (`GBZB-575`, Index 0):** `Lantern Dock (A)`, `Rimside Dock (B)`, และพื้นที่ซากแรก (`2 Scrap Metal + 1 Sensor Core` + `Weak Signal`) ถูกกำหนดตำแหน่งอ้างอิงที่แน่นอนเทียบกับ Planet 3 (`Gas, LifeRate=0.9`) เพื่อให้การเล่นเดโม 8–20 นาทีแรกมีความเสถียร 100% ก่อนเปิดสู่ระบบสุ่มเชิงกำหนดในอีก 999 ระบบที่เหลือ

### 2.3 Delta-Only Save Persistence & Mean Reversion

1. **หลักการ Delta-Only Storage:**
   - จากสถานีทั้งหมด **2,358 แห่ง** ไฟล์เซฟ (`save_slot_X.json`) จะเก็บเฉพาะ `StationDeltas` ของสถานีที่ผู้เล่นเคยซื้อ-ขาย หรือทำการ "Supply-Chain Awakening" (เช่น เติมสินค้าจน Outpost `Size=1` อย่าง `Z-10` ยกระดับบริการ) เท่านั้น
   - หากผู้เล่นเดินทางไป 40 ระบบและค้าขายจริงใน 25 สถานี `StationDeltas` จะมีเพียง 25 รายการ (ขนาดไฟล์รวม `< 30 KB`)
2. **Lazy Mean Reversion เมื่อโหลดหรือเข้าสถานี:**
   - เมื่อเปิดดู Station Ledger หรือเข้าเทียบสถานี `s` ที่เคยมี `StationDeltaRecord` ณ `LastUpdatedJumpTick`:
     $$\Delta t = \max(0,\ \text{GlobalJumpTick} - \text{record.LastUpdatedJumpTick})$$
     $$\text{Delta}_{\text{now}} = \text{Delta}_{\text{old}} \cdot (1 - r_{\text{revert}})^{\Delta t}$$
   - ถ้า $|\text{Delta}_{\text{now}}| < \epsilon_{\text{prune}}$ (เช่น $< 0.01$) ระบบจะลบ `StationDeltaRecord` ของสถานีนั้นทิ้งออกจาก `StationDeltas` อัตโนมัติ ทำให้ไฟล์เซฟสะอาดอยู่เสมอ
3. **Save Triggers & Idempotency:**
   - บันทึกอัตโนมัติ (Atomic Write: เขียนไฟล์ `.tmp` แล้ว `File.Replace` / `File.Move`) ทุกครั้งที่: (1) เทียบท่า (`Dock`), (2) ยืนยันธุรกรรมซื้อ/ขาย/ประกอบ (`TransactionConfirm`), (3) สำเร็จการ Jump (`GalaxyJumpExecute`), (4) ปลดล็อก Charter/Discovery สำคัญ
   - ทุกการเก็บซาก (`LootedSalvageNodeIds`) และการรับรางวัลสัญญา/รายงาน (`CompletedTxIds`) มี ID เฉพาะตัว ทำให้การกดซ้ำหรือออกแล้วเข้า `SystemView` ใหม่ไม่สร้างรายได้ซ้ำซ้อน

---

## 3. UI & UX Flow Spec (ต่อยอดจาก `Design/UI/DESIGN.md`)

### 3.1 การยึด Design Tokens จาก `Design/UI/DESIGN.md`

องค์ประกอบ UI ทั้งหมดใน `AstralDeep.GalaxyMap` และ `AstralDeep.SystemView` (Unity uGUI Screen Space Overlay, base `1920×1080`) ต้องใช้ Token ชุดเดียวกันทั้งหมด:

| Token Category | Token Values (จาก `Design/UI/DESIGN.md`) | การใช้งานในระบบเกม |
|---|---|---|
| **Primary Accent** | `#8B6CFF` (Selected Row: `#8B6CFF29` @ 16% alpha) | ปุ่ม Primary Action, Tracked Marker (เพชรสีม่วง), Progress Pips, Overcap โซนใช้งาน (100–150%), เส้น Highlight เป้าหมาย |
| **Neutrals** | Panel `#131316` (opaque), Card/Footer `#1C1C20`, Tile/Rule `#26262B`, Rule2 `#34343A`, Ink `#F4F4F5`, Mute `#9C9CA6`, Dim `#5C5C66` | พื้นหลัง Floating Window, การ์ดรายการ, เส้นแบ่ง, ข้อความหลัก/รอง |
| **Blocked / Danger** | Coral `#E07A6A` | **สงวนไว้เฉพาะ** ข้อความสั้น 1 บรรทัดที่บอกเหตุผลว่าคำสั่งถูกล็อก และคำเตือน Thermal/Hull Critical เท่านั้น |
| **Typography** | `Noto Sans Thai`, Tabular Figures, ขนาด `13 / 16 / 20 / 26 / 34 / 56` | ใช้ตัวเลขความกว้างคงที่ (Tabular) ทุกตารางราคา ระยะทาง เครดิต และเปอร์เซ็นต์ Overcap เพื่อไม่ให้ตัวเลขสั่นเวลาอัปเดต |
| **Shape & Radii** | Window `24 px`, Card `16 px`, Tile `10 px`, Buttons/Chips/Tabs = `Pill` | คงภาษาภาพ SaaS/Instrument ที่สะอาดตา ไม่ใส่ขอบนีออนเรืองแสง |

### 3.2 Floating Window Architecture สำหรับสถานี (`StationFloatingWindow`)

เมื่อยานเทียบท่า (`DockedAtStation`) หน้าจอจะไม่ตัดฉากเป็นพื้นหลังทึบเต็มจอ แต่เปิด **Floating Window** เหนือฉากอวกาศ (`1920×1080` transparent overlay):

- **Title Bar (Drag Handle — ไม่มี Header Icon):** เรียงจากซ้ายไปขวา: `[Grip ⋮⋮]` + `[Dock Name เช่น Lantern Dock (A)]` + `[Tabs: งาน | ร้าน/ช่าง | ห้องบรรทุก | บันทึก]` (Tab ที่เลือกใช้พื้นหลัง Neutral Fill) + `[Cargo x/y · Credits Cr]` + `[− Minimise]` `[× Close]` (ปุ่มทรง Pill 32 px ไม่มีปุ่ม Maximise)
- **Minimised State:** ย่อเป็น Pill กว้าง `420 px` แสดง `"Lantern Dock · ร้าน/ช่าง"` พร้อมปุ่ม `⧉ Restore` และ `× Close` จอดที่มุมซ้ายล่าง (ห่างขอบ `24 px`) ทำให้ผู้เล่นมองฉากระบบดาวหรือเช็กตำแหน่งรอบท่าได้ตลอดเวลา
- **Body & Footer Bar:** เนื้อหา 2 คอลัมน์ (`List | Detail`, ความกว้างหน้าต่างขั้นต่ำ `720 px`, ปรับขนาดจากมุมขวาล่าง), ด้านล่างเป็น Footer Bar สี `#1C1C20` (`panel2`) ด้านขวาสุดวางปุ่ม Secondary `"ออกบิน"` และปุ่ม Primary `#8B6CFF` (เช่น `"รับงาน"`, `"ประกอบและติดตั้ง"`, `"ขายที่เลือก"`)
- **Focus States:** หน้าต่างที่ Active ใช้ขอบ `rule2` (`#34343A`) และเงา `0/24/64 @ 70%`; หน้าต่างรองใช้ขอบ `rule` (`#26262B`), เงา `0/10/32 @ 38%`, ชื่อสี `mute`, และความทึบ `80%`
- **Input Isolation:** พื้นที่ UI Window ทั้งหมดต้องบล็อก Raycast ไม่ให้คลิกทะลุไปสั่ง `PlayerPilot` หรือ `GalaxySelector` ด้านหลัง

### 3.3 Arbitrage & Price Delta UI (Station Ledger & GalaxyMap Tooltip — ไม่สปอยล์ Discovery)

หลักการสำคัญคือ **"ให้ข้อมูลดิบที่คมชัด แต่ไม่เฉลยคำตอบแทนผู้เล่น"** เพื่อรักษาความฟินของการค้นพบเส้นทาง Arbitrage ด้วยตัวเอง:

1. **ใน Station Ledger (Tab ร้าน/ช่าง และ ห้องบรรทุก):**
   - แต่ละแถวสินค้าแสดง: ชื่อสินค้า, ราคาขาย/ซื้อท้องถิ่น (Tabular), และ **Price Index เทียบค่าฐาน $P_{\text{base}}(i)$** เป็นตัวเลขสั้นๆ เช่น `112 Cr (+40%)` หรือ `8 Cr (-20%)`
   - แสดง Tag โครงสร้างระบบของท่าปัจจุบัน 1 บรรทัด: `Sec +0.8 · Tech 1 · Size 3 · Mining 6` เพื่อให้ผู้เล่นเชื่อมโยงได้ว่า "ท่านี้แร่เยอะ/Tech ต่ำ ของพื้นฐานเลยถูก"
   - **การจำจดราคาที่เคยเทียบท่า (Visited Ledger Memory):** เฉพาะระบบ/สถานีที่ผู้เล่น **เคยเทียบท่าแล้ว** เท่านั้น จึงจะกดสลับดูคอลัมน์เปรียบเทียบราคาสุดท้ายที่เคยบันทึกไว้ได้ (พร้อม Timestamp `เมื่อ X Jumps ก่อน`) — ไม่ดึงราคา Real-time จากระบบที่ไม่เคยไป
2. **ใน GalaxyMap Tooltip (เมื่อชี้หรือคลิกระบบดาวใน `GalaxySelector`):**
   - แสดงเฉพาะข้อมูลสาธารณะของระบบนั้น (ไม่สปอยล์ Discovery Node ลับ และไม่บอกกำไรสุทธิล่วงหน้า):
     - ชื่อระบบ & Sector (`TNWZ-441`)
     - ระดับความปลอดภัย (`S_g = -0.4 · Low-Sec`)
     - จำนวนสถานี (`Size / Tech / Fac`), ชนิดดาว (`Gas / Ring / LifeRate`), และจำนวน `MiningSites`
     - ระยะทาง 3D และเชื้อเพลิงที่ต้องใช้จริง ณ น้ำหนักยานปัจจุบัน (`F_base = 1.0 Cells/unit`): `D = 53.27 · Fuel 58.3/100 Cells` (ถ้า Fuel ไม่พอ บรรทัดล่างขึ้น Coral `#E07A6A`: `"Warp fuel short by 8.3 cells"`)

### 3.4 Contextual Flight HUD & Overcap / Thermal / Signature Warnings

เพื่อรักษา Flight HUD ให้โล่งสะอาดตาม `DESIGN.md` (ศูนย์กลางจอ ~60–70% ว่างเปล่าสำหรับฉากอวกาศและ `MoveOrderGizmo`):

1. **Default State (ขณะบินปกติ):**
   - แสดงเพียง **1 Tracked Marker** เป็นรูปเพชร Accent `#8B6CFF`, ชื่อเป้าหมาย และระยะทางจาก `DistanceUnits.Format()` (เช่น `Rimside Dock · 420 m`)
   - คง `MoveOrderHud` (แสดงระยะ/มุมตอนกด `A` สั่งบิน และ Speed/Arrival Mode มุมซ้ายล่าง)
2. **Contextual Target Brackets & Prompt Pill:**
   - ปรากฏ **ข้างวัตถุเป้าหมายในโลก 3D (Screen-space projected)** เฉพาะเมื่อถูกเลือกหรือยานบินเข้าระยะโต้ตอบ:
     - วาดวงเล็บมุม (`[  ]`) ล้อมเป้า + Tag 1 คำ + Pill คำสั่ง Accent `#8B6CFF` เช่น `[E] เทียบท่า`, `[F] กู้ซาก`, `[R] สแกนสัญญาณ`
     - หากคำสั่งใช้ไม่ได้ (เช่น ยังไม่มีเครื่องสแกน หรือห้องบรรทุกเต็ม 3/3) ปุ่ม Pill เปลี่ยนเป็นสถานะปิดใช้งานพร้อมข้อความ Coral `#E07A6A` 1 บรรทัดใต้ Tag เช่น `"Requires Basic Scanner Mk.I"` หรือ `"Cargo full (3/3)"`
3. **Contextual Overcap Meter (`100% -> 150% -> Open Cap 250%`) & Heat/Signature Warning:**
   - **Auto-Hide When Nominal:** เมื่อยานอยู่ในช่วงปกติ ($\rho \le 1.0$ และความร้อน $< 40\%$) **ไม่แสดงเกจรกจอ**
   - **Appear on Demand:** ทันทีที่ผู้เล่นเปิด Overdrive, เกิด Cargo Overcap ($\rho_{\text{cargo}} > 1.0$), หรือความร้อนสะสม $\ge 40\%$:
     - ปรากฏ **Micro-Arc / Linear Pill Gauge** ขนาดกะทัดรัดข้างตัวยาน (Screen-space offset) แบ่งสเกลชัดเจน:
       - `0% – 100%`: Neutral `#9C9CA6` (โซนปลอดภัย)
       - `100% – 150%`: Accent `#8B6CFF` (Mid-game Overcap — แสดงตัวคูณสดเช่น `×1.27 Out` และ `Heat +4.2/s`)
       - `150% – 250%+`: เฉพาะเมื่อ `IsOpenCapUnlocked == true` สเกลจะขยายอัตโนมัติพร้อมเครื่องหมายแบ่ง `150%` และ `250%`
     - **Heat & Signature Warning (Contextual Coral Alert):**
       - เมื่อความร้อนถึง `70%–84%` (`Thermal Caution`) แสดงป้ายอำพัน, ที่ `85%+` ล็อกปุ่มวาร์ป (`"Warp locked — heat >= 85%"`), และที่ `90%+` (`Thermal Crisis`) แสดง Pill เตือนสี Coral `#E07A6A` ข้างเกจ เช่น `"HEAT 92% · [X] Vent"` (และตัด Autopilot `[V]` ทันที)
       - เมื่อ Signature พุ่งสูงจาก $\text{SigMult} = 1 + 2.5(\Delta\rho)^2$ จนเข้าใกล้ระยะตรวจจับของภัยคุกคามใน Low/Null-Sec: แสดง Tag เตือนข้างเป้าศัตรู/โซนอันตรายว่า `"Sig 62 m — Detected"` (เทียบกับตอน Cold-Drift ที่ Tag หายไป)

### 3.5 Feel-Good Money Breakdown & Minimal Charter / Discovery Log

1. **Feel-Good Money Breakdown ใน Transaction Footer (ซ้ายของปุ่ม Confirm):**
   - ทุกการส่งงาน ขายซาก หรือส่งรายงาน จะไม่ขึ้นแค่เลขรวมก้อนเดียว แต่แยก Breakdown แบบ Tabular อ่านจบใน 1 วินาทีเพื่อให้ผู้เล่นรับรู้คุณค่าของการตัดสินใจ:
     ```text
     Base 40 Cr  +  Purity ×1.73 (+29 Cr)  −  Tax 5% (−3 Cr)   →   +66 Cr  (ยอดใหม่ 176 Cr)
     ```
     *(ตัวอย่าง: ขาย `Sensor Core` ฐาน `40 Cr` ที่ $\pi = 1.50 \Rightarrow 40 \times 1.5^{1.35} = 69.15\text{ Cr}$ หักภาษีท่า 5% สุทธิ `65.69 ≈ +66 Cr`)*
   - หากเป็นการค้า Arbitrage ข้ามระบบที่มีกำไรต่อหน่วยสูงกว่า Baseline $\ge 40\%$ ให้ติด Chip สี Accent `#8B6CFF` สั้นๆ ข้างยอดสุทธิว่า `Arbitrage +48%`
   - **Impact Preview ก่อนขาย (ตาม `GameplayDesign.md §3`):** หากของที่เลือกขายอยู่ในสูตรที่ผู้เล่นกด "ติดตามเป้าหมาย" ไว้ Footer จะขึ้นแถวเตือนสั้นๆ สี Coral `#E07A6A` เช่น `"ขายแกน 1 ชิ้น · สูตรเครื่องสแกนจะขาดแกน 1 ชิ้น"`
2. **Minimal Ambition Charter Tracker & Discovery Log:**
   - **ขณะบิน:** ไม่เปิดหน้าต่าง Quest Log ยาวๆ ใช้เพียง **1 Tracked Objective Pill** รวมกับ Tracked Marker หรือมุมซ้ายบนขนาดเล็ก แสดงชื่อ Charter และ Progress Pips (`● ● ○`) เท่านั้น
   - **ใน Tab บันทึกของ Station Floating Window:**
     - แบ่ง 2 ส่วนบนหน้าเดียว: (ซ้าย) **Ambition Charter** แสดง Act ปัจจุบัน, เป้าหมายถัดไป 1 ประโยค, และสวิตช์เลือก/เปลี่ยน Charter; (ขวา) **Discovery Log** บันทึกเฉพาะเบาะแส รายงาน และความลับที่ **ค้นพบแล้วจริง** เท่านั้น (**ห้าม**แสดงช่อง `??? (0/6)` เพื่อไม่ให้สปอยล์ความลับที่ผู้เล่นยังไม่รู้ว่ามีอยู่)

### 3.6 Mermaid Diagram: UI Window & Contextual HUD State Flow

```mermaid
stateDiagram-v2
    [*] --> FlightHUD_Clean: ออกบิน (Undock)

    state FlightHUD_Clean {
        [*] --> TrackedMarkerOnly: แสดงเฉพาะ 1 Tracked Marker + MoveOrderHud
        TrackedMarkerOnly --> ContextualTargetUI: เลือกเป้า / เข้าในระยะ
        ContextualTargetUI --> TrackedMarkerOnly: ออกจากระยะ / Esc ยกเลิกเป้า
    }

    FlightHUD_Clean --> ContextualOvercapHUD: rho > 1.0 หรือ Heat >= 40%
    ContextualOvercapHUD --> FlightHUD_Clean: กลับสู่สภาวะปกติ (rho <= 1.0 & Heat < 40%)

    ContextualTargetUI --> StationWindow_Focused: กด [E] เทียบท่า
    state StationWindow_Focused {
        [*] --> Tab_Contracts: เปิด Dock Name / Tabs / Cargo & Credits / Footer
        Tab_Contracts --> Tab_ShopWorkshop: สลับ Tab ร้านและเวิร์กช็อป
        Tab_ShopWorkshop --> Tab_CargoSell: สลับ Tab ห้องบรรทุก (Impact Preview + Money Breakdown)
        Tab_CargoSell --> Tab_LogCharter: สลับ Tab บันทึก (Charter + Discovery Log)
        Tab_LogCharter --> Tab_Contracts: สลับ Tab งาน
    }

    StationWindow_Focused --> StationWindow_Minimised: กดปุ่ม [−] (ย่อเป็น 420px Pill มุมซ้ายล่าง)
    StationWindow_Minimised --> StationWindow_Focused: กดปุ่ม [⧉] Restore
    StationWindow_Focused --> FlightHUD_Clean: กดปุ่ม "ออกบิน" หรือ [×] (ถ้ากำลังบิน)
```

### 3.7 EVE-Style Auto-Route, Coordinate Plotter & Zero-Map-Toggle HUD

เพื่อแก้ปัญหาการต้องสลับเปิด-ปิด `GalaxyMap` บ่อยครั้งเมื่อเดินทางหลาย Hop ใน 1,000 ระบบดาว ระบบนำทางออกแบบให้ **วางแผนครั้งเดียวบน `GalaxyMap` แล้วบินต่อเนื่องใน `SystemView`** ภายใต้กฎ UI ของ `DESIGN.md`:

1. **`GalaxyMap` Navigation & Route Planner (`AstralDeep.GalaxyMap`):**
   - **"You Are Here" Beacon (`CurrentLocationBeacon`):** วงแหวนและหมุดสี `#8B6CFF` แสดงระบบปัจจุบันของผู้เล่นชัดเจนแม้หมุนกล้องดูภาคส่วนไกล
   - **`CoordinateSearchBar` (มุมซ้ายบนของแผนที่):** รองรับ 3 รูปแบบอินพุตในช่องเดียว:
     1. **System Code:** เช่น `TNWZ-441` หรือ `FBQZ-441`
     2. **Station Alias:** เช่น `Outpost Z-10` หรือ `Lantern Dock`
     3. **Raw 3D Coordinates `(X, Y, Z)`:** เช่น `(-4.50, 14.31, -27.07)` หรือพิกัดที่ถอดรหัสจาก Ghost Relay Triangulation เพื่อ Lock Vector สู่จุดลับที่ไม่แสดงป้ายดาว
   - **Multi-Waypoint Queue & `RoutePlannerPanel`:**
     - คลิกซ้าย `Set Destination`, กด `Shift+Click` เพื่อ `Add Waypoint`, กด `Loop Route` (สำหรับเส้นทางค้าขายวงกลม `A -> Z-10 -> FBQZ-441 -> A`), และบันทึกเก็บได้ **`5 Saved Route Slots`**
     - คำนวณเส้นทางด้วย `NavGraphPathfinder` (Deterministic A* บน `GalaxyDatabase`) ตามระยะกระโดดจริงของยาน:
       $$R_{\text{jump,eff}} = R_{\text{jump,base}} \cdot \mu^{0.50} \cdot (1 + \beta_{\text{nav}}), \qquad R_{\text{jump,base}} = 35.0\ \text{map units}$$
       *(ตัวอย่าง: `S1` = `35.00`, `S2` = `32.64`, `S3` Cargo Overcap $\rho_c=1.50 \Rightarrow 31.06$ ซึ่งจะ **Dynamic Re-plot** เส้นทางให้ทันที, `S5` Open Cap $\ge 65.0$ เชื่อม `1,000/1,000` ระบบแบบ 1-Hop)*
   - **3 Routing Profiles (`RoutePreference`)** เทียบเส้นทางจริง `GBZB-575 [0]` $\to$ `TNWZ-441 [10]`:
     - **`Shortest` ($W_{uv} = D_{uv}$):** ที่ $R=35$ ได้ **2 Hops (`55.14` map units)** `GBZB-575 [0, +0.8] -> LPJZ-330 [4, -0.8] -> TNWZ-441 [10, -0.4]` (ตัดผ่าน Null-Sec เร็วสุด; ถ้าโหลด Cargo Overcap `S3` $R=31.06$ จะ Re-plot เป็น **3 Hops (`67.82`)** `0 -> 2 (FBQZ-441) -> 4 -> 10`)
     - **`Prefer Safe` ($W_{uv} = D_{uv}(1 + 8.0 \cdot \max(0, 0.5 - S_v)^2)$):** ได้ **4 Hops (`78.28` map units)** `GBZB-575 [0, +0.8] -> TIQX-101 [17, +0.6] -> VQCU-140 [19, +0.3] -> YJCT-632 [9, +0.1] -> TNWZ-441 [10, -0.4]` (เลี่ยง Null-Sec เหมาะเปิด Autopilot)
     - **`Prefer Less Secure` ($W_{uv} = D_{uv}(1 + 6.0 \cdot \max(0, S_v - 0.2)^2)$):** เลือกผ่าน Low/Null-Sec เพื่อล่าซากและหลบสายตรวจ High-Sec
2. **Zero-Map-Toggle `SystemView` Route HUD (`DESIGN.md` Compliant):**
   - **Contextual Top-Left Route Strip (`RouteStripHud`):** แถบ Pill ขนาดเล็กเฉพาะเมื่อมี `ActiveRoute` แสดงชื่อปลายทาง + **Security-Colored Hop Pips** (`High`, `Mid`, `Low`, `Null`, `Dest`) และปุ่มย่อ/ล้างเส้นทาง
   - **Outgoing Warp Vector Bracket (`OutgoingWarpBracket`):** แสดงวงเล็บทิศทาง `#8B6CFF` ในโลก 3D ชี้ไปยังระบบ Hop ถัดไป พร้อม Prompt Pill **`[J] Jump to <System> · Fuel X Cells`** เมื่อพร้อม กด **`[J]`** เพื่อทำ **Direct Chain-Jump** ผ่าน `GameModeManager.AdvanceRouteHop()` โดย **ไม่ต้องเปิด `GalaxyMap`** และเมื่อถึง `Dest` สุดท้าย Tracked Marker จะสลับไปที่สถานีปลายทางให้อัตโนมัติ
   - **Autopilot Toggle (`[V]` — `AutopilotController`):** สั่งยานผ่าน `PlayerPilot` / `Ship.Move()` ด้วยกฎ Risk-Reward ชัดเจน: บิน Cruise ที่ **`80% MaxSpeed`**, เพิ่ม Warp Spool Buffer **`+2.5 s` ต่อ Hop**, ออกจาก Warp ห่างจาก Vector ปกติ **`10 km`** (เสี่ยงถูกดักเหมือน Gate Camp ถ้าเผลอใช้ผ่าน Null-Sec), **ล็อก `Reactor Overcap` ($\rho_{\text{reactor}} \le 1.0$)**, และ **Auto-Disengage ทันที** พร้อมเสียงเตือนเมื่อ `CurrentHeat >= 0.90 * ThermalCap` (`Thermal Crisis`) หรือถูก Warp Scramble

---

## 4. ข้อกำหนดการทดสอบและ Verification Checklist (`AstralDeep.Tests.EditMode`)

ตามกฎ `CodingStandards.md §10` Logic คำนวณและ Seeded Generation ทั้งหมดที่ไม่ขึ้นกับฉากต้องมี EditMode Tests รองรับก่อนถือว่างานเขียนโค้ดเสร็จสมบูรณ์:

| Test Suite (`Assets/AstralDeep/Tests/EditMode/`) | เป้าหมายการตรวจสอบ |
|---|---|
| `ShipOvercapMathTests.cs` | ตรวจค่า $M_{\text{total}}, \mu, a_{\text{eff}}, \omega_{\text{eff}}, R_{\text{orbit,min}}, R_{\text{jump,eff}}$ และเส้นโค้ง $G_{\text{overcap}}, \dot{H}_{\text{overcap}}, \text{SigMult}$ ที่ $\rho = 1.0, 1.35, 1.50, 2.50$ รวมถึง Cargo Overcap $\times 1.6$ weight |
| `StationPricingMathTests.cs` | ตรวจ $P(i,s,t), R_{\text{sec}}(i,S_g)$, `BuyPrice`/`SellPrice`, Purity $\times \pi^{1.35}$ และกรณีศึกษา `GBZB-575` (`A`) $\to$ `TNWZ-441` (`Z-10`) $\to$ `FBQZ-441` |
| `WarpJumpMathTests.cs` | ตรวจ $D_{AB}$ ของคู่ระบบจริง (`D(0,10)=53.27`, `D(0,2)=14.56`) และ $F_{\text{warp}} = F_{\text{base}} D_{AB} \mu^{-0.65} \eta_{\text{drive}}$ |
| `NavGraphPathfinderTests.cs` | ตรวจ A* 3 โปรไฟล์บน `galaxies.json` (`Shortest` `2 Hops = 55.14`, `Prefer Safe` `4 Hops = 78.28`, `Cargo Overcap` $\rho_c=1.50$ `3 Hops = 67.82`, `Open Cap` $\ge 65.0$ เชื่อม `1,000/1,000` ระบบ) และ `F_route` multi-hop sum |
| `DeterministicSeedTests.cs` | ตรวจ FNV-1a Seed ว่าสร้าง `StationMarketState` และ `DiscoveryNodes` ของระบบเดิมได้ผลลัพธ์เหมือนกันทุกครั้งข้ามการเรียกซ้ำ |
| `SaveDeltaPersistenceTests.cs` | ตรวจการเซฟเฉพาะ `StationDeltas` (ไม่เก็บ 2,358 สถานี), `ActiveRoute` / `5 SavedRoutes`, Lazy Mean Reversion หลังผ่าน `GlobalJumpTick`, และการกันซ้ำด้วย `CompletedTxIds` / `LootedSalvageNodeIds` |
