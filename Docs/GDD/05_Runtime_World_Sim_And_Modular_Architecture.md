# 05 · Runtime World Simulation, Pull-Based Core & Pluggable Modular Architecture

> **สถานะเอกสาร:** GDD Module 05 — วิศวกรรมสถาปัตยกรรม Runtime World Simulation & Build-Order Roadmap  
> **เอกสารอ้างอิงหลัก:** [Architecture.md](../Architecture.md) · [CodingStandards.md](../CodingStandards.md) · [04_Technical_Parameters_And_UI_Flow.md](04_Technical_Parameters_And_UI_Flow.md) · [tasks.md](../../tasks.md)

---

## 1. ทำไมไม่ให้ Script A ไปแก้ Script B / Script C โดยตรง (Unidirectional Data Flow)

ในโปรเจกต์เกมอวกาศที่มีหลายระบบทำงานร่วมกัน (การบิน, ตลาด 2,358 สถานี, สัญญา, คราฟต์, การค้นพบลับ, NPC/โจรสลัด) หากปล่อยให้ **Script A** (เช่น ปุ่มกดในหน้าร้านค้า หรือ Trigger ในฉากบิน) เข้าไปแก้ตัวแปรหรือเรียก Method ข้ามไปมาระหว่าง **Script B** และ **Script C** โดยตรง จะเกิดความพัง 3 ประการทันที:

1. **Spaghetti Coupling & Cyclic Dependency:** ร้านค้า (`Shop`) ต้องรู้จักทั้ง `Wallet`, `Cargo`, `QuestManager`, และ `ShipStats` ทำให้ดึง Assembly มาอ้างถึงกันมั่วจนละเมิดกฎ `.asmdef` Acyclic DAG ของ [Architecture.md](../Architecture.md) (`GalaxyMap` กับ `SystemView` ห้ามรู้จักกันตรงๆ และ `AstralDeep.Ships` ห้ามมี Internal Reference)
2. **Untestable Systems:** ไม่สามารถเปิด Play Mode เพื่อทดสอบระบบร้านค้า (`SYS-B`) หรือระบบภารกิจ (`SYS-C`) แบบแยกเดี่ยวได้ เพราะต้องรอให้ระบบอื่นทั้งหมดรันอยู่ในฉากด้วย
3. **Scene-Destroy Data Loss:** เนื่องจาก `SystemViewMode` จะลบ `GameObject` ของระบบดาวเก่าทิ้งทั้งหมดทุกครั้งที่ผู้เล่น Jump ออกจากระบบ (`Exit()`) หากสถานะของ NPC, ตลาด หรือจุดขุดแร่ถูกเก็บไว้บน `MonoBehaviour` ในฉาก ข้อมูลทั้งหมดจะสูญหายหรือรีเซ็ตทันทีที่ออกจากระบบดาว

### แนวทางแก้: Unidirectional Pull-Based Data Flow

*Astral Deep RENEW* บังคับสถาปัตยกรรมทางเดียว (**Pull State, Push Commands**) ผ่านศูนย์กลางใน `AstralDeep.Data` และ `AstralDeep.Core`:

- **Presenters Read (Pull):** `SystemView`, `GalaxyMap`, และ UI Floating Windows ทำหน้าที่เป็น **View/Presenter** ที่ **Pull (อ่าน)** ข้อมูลจาก `PlayerRuntimeData` และ `RuntimeWorldData` มาสร้างฉาก 3D และอัปเดตหน้าจอเท่านั้น ห้ามถือเป็น Source of Truth เอง
- **Presenters Push (Commands):** เมื่อผู้เล่นกดซื้อของ, รับงาน, สั่ง Warp `[J]`, หรือยิงเลเซอร์สแกน Presenter จะส่ง **Command** (เช่น `BuyCargoCommand`, `AdvanceRouteHopCommand`, `AcceptContractCommand`) เข้าสู่ `Core` เพื่อให้ Logic กลางตรวจสอบความถูกต้องและอัปเดต State เพียงจุดเดียว

```mermaid
flowchart LR
    subgraph DataCore["AstralDeep.Data + AstralDeep.Core (Single Source of Truth)"]
        PRD["PlayerRuntimeData\n(Profile, Wallet, Cargo, Loadout, NavRoute, Contracts, Charters, Discovery)"]
        RWD["RuntimeWorldData\n(WorldClock + Dictionary of RuntimeSystemState)"]
        SCHED["WorldSimulationScheduler\n(Tier 1 Active / Tier 2 Warm / Tier 3 Cold)"]
        CMD["Core Command Bus\n(Validate & Mutate State)"]
        CMD --> PRD
        CMD --> RWD
        SCHED --> RWD
    end

    subgraph Presenters["Presenters & Simulation Views (Stateless / Disposable)"]
        GMAP["AstralDeep.GalaxyMap\n(Beacon, RoutePolyline, SearchBar, Tooltip)"]
        SVIEW["AstralDeep.SystemView\n(SolarSystemBuilder, RouteStrip, StationUI, NPC Views)"]
        SHIPS["AstralDeep.Ships\n(Pure Ship.Tick via ShipFlightSnapshot Bridge)"]
    end

    PRD -- "Pull (Read-Only)" --> GMAP
    RWD -- "Pull (Read-Only / Lazy Catch-Up)" --> GMAP
    PRD -- "Pull (Read-Only)" --> SVIEW
    RWD -- "Pull (Active System Tier 1)" --> SVIEW
    SVIEW -- "Bridge Snapshot" --> SHIPS
    GMAP -- "Push Commands (PlotRoute, EnterSystem)" --> CMD
    SVIEW -- "Push Commands (Dock, Trade, Craft, Jump [J])" --> CMD
```

---

## 2. โครงสร้าง `PlayerRuntimeData` และ `RuntimeWorldData` (`AstralDeep.Data`)

### 2.1 `PlayerRuntimeData` (สถานะฝั่งผู้เล่นทั้งหมด)

| Sub-State Object | ข้อมูลสำคัญที่เก็บ | ระบบที่ใช้ร่วมกัน (Consumers) |
|---|---|---|
| **`PilotProfile`** | `PilotName`, `ShipName`, `ReputationByFaction`, `FoundingSupplierStations`, `GlobalJumpTick` | `SYS-A` (Dock), `SYS-B` (Tariff $\tau_s$), `SYS-C` (Charters) |
| **`PlayerWallet`** | `Credits` (เริ่ม `40f`), `DebtTab` (จาก Anti-Softlock), `CumulativeArbitrageProfit`, `CompletedTxIds` (กันจ่ายซ้ำ) | `SYS-B` (Trade), `SYS-C` (Contracts), `SYS-D` (Craft/Repair) |
| **`CargoHoldState`** | `CargoCap` (เริ่ม `3` หน่วย), `CargoStacks[]` (`ItemId`, `Qty`, `Purity` $\pi$), `DataBufferSlots[]` (`SignalReport`), `ActiveContractSlot` | `SYS-B` (Cargo), `SYS-C` (Delivery), `SYS-D` (Craft), `SYS-E` (Salvage) |
| **`ShipLoadoutData`** | `ShipPrefabId`, `InstalledModules[]`, `WarpFuelCells`, `HullIntegrity`, `PowerAllocation` (`Thruster/Sensor/Cooling`), `IsOpenCapUnlocked` | `SYS-M` (Flight/Jump), `SYS-D` (Outfitting/Overcap), `SYS-E` (Scanner) |
| **`NavRouteState`** | `CurrentGalaxyIndex`, `CurrentStationKey`, `Waypoints[]`, `CurrentHopIndex`, `RoutePreference` (`Shortest`/`PreferSafe`/`PreferLessSecure`), `SavedRoutes[5]` | `SYS-M` (Auto-Route `[J]`/`[V]`), `GalaxyMap`, `WorldSimulationScheduler` |
| **`ActiveContracts` & `CharterProgress`** | `ActiveContract` (จำกัด 1 ช่อง), `ActiveCharterId`, `CharterActStages[4]`, `CompletedChartersMask`, `FinaleChoiceId` | `SYS-C` (Quests & Endings), `SYS-A` (Terminal UI) |
| **`DiscoveryRegistry`** | `VisitedGalaxyIndices`, `DiscoveredNodeIds`, `ShadowBrokerUnlocked`, `KnownPrototypeRecipes[]`, `UnchartedCoordBookmarks[]` | `SYS-E` (6 Untaught Discoveries), `GalaxyMap` (Coordinate Search) |

### 2.2 `RuntimeWorldData` และ 4 Sections ต่อระบบดาว

`RuntimeWorldData` เก็บ `WorldClock` (`WorldTime` เป็นวินาทีจำลองสะสม, `GlobalJumpTick`) และ `Dictionary<int, RuntimeSystemState>` (อ้างอิงตาม `GalaxyData.Index` `0..999` จาก `galaxies.json`) โดยแต่ละ `RuntimeSystemState` แบ่งเป็น **4 Sections อิสระ**:

```csharp
RuntimeSystemState (GalaxyIndex, SystemSeed, LastSimulatedTime, CurrentSimTier)
 ├── 1. StationMarketSection   -> StationMarketState[] (Supply/Demand Deltas, SupplyHealth, AwakenedFlags)
 ├── 2. NpcAndEnemySection     -> NpcTrafficSeed + List<SimulatedAgentState> (ตำแหน่ง/เส้นทาง/HP/Alert โดยไม่มี GameObject)
 ├── 3. AnomalyAndSalvageSection -> WreckNodes[], GhostRelayWindowState, LootedNodeIds
 └── 4. MiningSection          -> MiningSiteYields[], PurityDistribution (pi in [1.0, 2.0]), DepletionTimers
```

- **จุดสำคัญของ `NpcAndEnemySection`:** แต่ละระบบมี `Seed` ย่อยของตัวเอง (`FNV-1a(SystemSeed, "NPC")`) ทำให้เมื่อผู้เล่นบินเข้า Low-Sec `TNWZ-441` (`S_g = -0.4`) หรือ Null-Sec `FBQZ-441` (`S_g = -0.6`) ระบบสามารถสร้างและจำลอง AI Patrol/Trader ในระดับ Data (`Position`, `Velocity`, `SensorRange`, `AlertState`) ได้แม้ในขณะที่ผู้เล่นไม่ได้อยู่ในระบบนั้น

---

## 3. 3-Tier Simulation Lifecycle (`WorldSimulationScheduler` ใน `AstralDeep.Core`)

เพื่อให้จักรวาลขนาด `1,000` ระบบดาว และ `2,358` สถานี รู้สึก "มีชีวิตตลอดเวลา" บน PC โดยไม่กิน CPU จนเฟรมตก (`60 FPS` target) `WorldSimulationScheduler` จัดการทุก Star System ด้วยวงจร 3 ระดับ:

```mermaid
stateDiagram-v2
    [*] --> Tier3_Cold: "เริ่มต้นเกมจาก galaxies.json (0 Hz)"
    Tier3_Cold --> Tier1_Active: "ผู้เล่น Jump เข้าสู่ระบบ (Lazy Catch-Up Δt ก่อน Spawn 3D)"
    Tier3_Cold --> Tier2_Warm: "ถูกรวมอยู่ใน Active Auto-Route หรือ Neighbor Sector"
    Tier1_Active --> Tier2_Warm: "ผู้เล่น Jump ออก (Destroy 3D Scene -> คง State ใน RAM)"
    Tier2_Warm --> Tier1_Active: "ผู้เล่น Jump กลับเข้ามา (Spawn 3D จาก State ล่าสุดทันที)"
    Tier2_Warm --> Tier3_Cold: "หลุดจาก Warm Window (บันทึก Delta ถ้าเปลี่ยน แล้วปลดจาก Tick)"
```

### 3.1 รายละเอียดการทำงานทั้ง 3 Tier

| Tier | ขอบเขตระบบดาว | ความถี่ Simulation | การจัดการ GameObject (RAM/Draw Call) | กิจกรรมที่ทำงานจริงใน Tier นี้ |
|---|---|---|---|---|
| **Tier 1: Active Foreground** | **1 ระบบดาว** ที่ผู้เล่นกำลังบินอยู่ (เช่น `GBZB-575` หรือ `TNWZ-441`) | **Every Frame (`Update` / `FixedUpdate`)** | `SystemView` (Presenter) **Pull** ข้อมูลมาสร้างฉาก 3D, ดาว, สถานี, ซาก และ NPC Views ครบชุด | ฟิสิกส์การบิน (`Ship.Tick`), `CurrentHeat`/`SigMult`, Orbit/Approach, Scan, Salvage, Dock, และ Combat/Stealth Detection |
| **Tier 2: Warm Background** | **~5–15 ระบบดาว** (ระบบที่เพิ่งจากมา + ระบบบน Active Auto-Route เช่น 4 Hops `Prefer Safe` หรือ 2 Hops `Shortest` + ระบบใกล้เคียง) | **Data-Only `0.5–1.0 Hz`** (Staggered ข้ามเฟรม เช่น รอบละ 1–2 ระบบ) | **Destroy 3D GameObjects ทั้งหมดทันทีที่ออก** (ประหยัด RAM และ GPU 100%) | NPC Trader เดินทางระหว่างสถานี, Patrol ขยับพิกัดใน `NpcAndEnemySection`, Market ค่อยๆ ฟื้นตัวและประมวลผล `Supply-Chain Awakening` ต่อเนื่อง |
| **Tier 3: Cold Dormant** | **~980+ ระบบดาวที่เหลือ** | **`0 Hz`** (ไม่เสีย CPU Tick เลย) | ไม่มีทั้ง GameObject และไม่จำลองรายเฟรม | ใช้ Deterministic `Seed` + **`Lazy Timestamp Catch-Up`**: เมื่อผู้เล่นเปิด Tooltip ใน `GalaxyMap` หรือ Jump เข้ามา ระบบจะคำนวณ $\Delta t = \text{WorldTime} - \text{LastSimulatedTime}$ และ Jump Mean Reversion ทันทีในครั้งเดียว |

> **ตัวอย่างการเดินทาง `A -> B`:**  
> 1. ผู้เล่นอยู่ที่ระบบ `A` (`GBZB-575`) -> ระบบ `A` รันที่ `Tier 1`, `SystemView` Pull ข้อมูลมาเรนเดอร์ยานและสถานี  
> 2. ผู้เล่นกด `[J]` Chain-Jump ไประบบ `B` (`LPJZ-330` หรือ `TNWZ-441`) -> `SystemViewMode` ล้างฉาก 3D ของ `A` ทิ้งทันที และลดขั้น `A` เป็น `Tier 2 (Warm 0.5–1.0 Hz)` ส่วน `B` ถูกเลื่อนจาก `Tier 3/2` ขึ้นมาเป็น `Tier 1` (ทำ Lazy Catch-Up $\Delta t$ แล้ว Spawn ฉาก 3D ของ `B` จาก State ล่าสุด)  
> 3. ระหว่างผู้เล่นค้าขายอยู่ใน `B` เศรษฐกิจและ NPC ใน `A` ยังขยับต่อแบบ Data-Only ดังนั้นเมื่อบินกลับมา `A` โลกจึงไม่หยุดนิ่งแช่แข็ง!

---

## 4. ลำดับการพัฒนาแบบแยกส่วน (`SYS-M` -> `SYS-0` -> `SYS-A..F` สลับลำดับได้)

เพื่อป้องกันปัญหา "ต้องสร้างทุกอย่างเสร็จพร้อมกันถึงจะเล่นได้" Roadmap ใน [tasks.md](../../tasks.md) แบ่งการสร้างเป็น 3 คลื่น โดยทุกระบบย่อยต้องเดินตาม **4-Step Delivery Cadence** (`1. Data Structs -> 2. Core/Sim Logic + EditMode Tests -> 3. Scene/UI Presenter -> 4. Playable End-to-End DoD`):

### 4.1 Priority #1: `SYS-M` (Movement, Flight Physics, Approach/Orbit & Auto-Route)

ทำ **`SYS-M` เป็นอันดับแรกสุด** เพื่อให้ Core Gameplay การบินใน `SystemView` สมบูรณ์และสนุกตั้งแต่วันแรก:
- **`M.1` Flight Params & Turn-Circle Auto-Braking:** ขยาย `ShipStats` (`DryMass`, `CargoCap`, `Reactor`, `Thermal`, `Signature`, `WarpFuel`, `MaxJumpRange = 35f`) และ **เพิ่ม Hook `ShipFlightSnapshot`** (รับ `EffectiveMassRatio` $\mu$, `ThrustMod`, `RcsMod`, `OrbitRadius` จากภายนอก) เพื่อให้ `SYS-D` (Overcap) และ `SYS-F` (AI) มาเสียบต่อได้โดย **ไม่ต้องรื้อ `Ship.cs` ทีหลัง**
- **`M.2` Targetable Celestial/Station Approach + Gizmo Ticks/Compass:** คลิกเลือกดาว/สถานี/ซากเป็นเป้าหมาย Approach + เพิ่มขีดระยะและเข็มทิศ `N/E/S/W` บน `MoveOrderGizmo`
- **`M.3` Power Matrix & Thermal/Overburn/Cold-Drift:** 3-Bus Power Allocation (`Thruster/Sensor/Cooling`), Heat `85%` Warp Lock / `90%` Thermal Crisis, และ `Throttle = 0` Cold-Drift
- **`M.4` Warp Spool, Outgoing Vector & EVE Auto-Route:** `NavGraphPathfinder` (`Shortest` 2 Hops `55.14`, `Prefer Safe` 4 Hops `78.28`, Cargo Overcap Re-plot 3 Hops `67.82`), `"You Are Here"` Beacon, Coordinate Search `(X, Y, Z)`, `RouteStripHud`, `[J]` Direct Chain-Jump (`AdvanceRouteHop()`), และ `[V]` Autopilot Toggle

### 4.2 Data Spine: `SYS-0` (Core Runtime Data, 3-Tier Scheduler & `MockSessionBootstrap`)

สร้างเส้นประสาทกลางใน `AstralDeep.Data` และ `AstralDeep.Core` ที่ทำให้ระบบ `SYS-A..F` แยกขาดจากกันได้จริง:
- **`0.1` Player Runtime Data:** `PilotProfile`, `PlayerWallet`, `CargoHoldState`, `ShipLoadoutData`
- **`0.2` Seeded `RuntimeSystemState`:** Market / NPC-Enemy (`Seed` + agents) / Anomaly / Mining Sections
- **`0.3` 3-Tier `WorldSimulationScheduler`:** Active / Warm (`0.5–1.0 Hz`) / Cold (`0 Hz` + Lazy $\Delta t$)
- **`0.4` Delta Save Persistence + `MockSessionBootstrap`:** บันทึก Atomic `.tmp` เฉพาะ Delta พร้อม **`MockSessionBootstrap`** สำหรับเสกข้อมูลจำลอง (เช่น เงิน 500 Cr, ของใน Cargo, สถานีจำลอง) เพื่อให้โปรแกรมเมอร์ทดสอบ **`SYS-B` (Shop) หรือ `SYS-C` (Quests) แยกเดี่ยวใน Play Mode ได้ทันที**

### 4.3 Pluggable Systems (`SYS-A..F`): ตัวอย่าง Data Bridge และ Build-Order Independence

```mermaid
flowchart TB
    SYSM["Priority #1: SYS-M\n(Flight, Orbit, Thermal, Auto-Route [J]/[V])"] --> SYS0["Data Spine: SYS-0\n(PlayerRuntimeData + RuntimeWorldData + 3-Tier Sim + MockBootstrap)"]
    SYS0 --> SYSA["SYS-A: Station Docking & Floating Window Host"]
    SYS0 --> SYSB["SYS-B: Dynamic Market & Arbitrage (A -> Z-10)"]
    SYS0 --> SYSC["SYS-C: Contracts, 4 Charters & Open Cap"]
    SYS0 --> SYSD["SYS-D: Outfitting, Crafting & Overcap (Ship/Purity)"]
    SYS0 --> SYSE["SYS-E: Scanner, Salvage & 6 Untaught Discoveries"]
    SYS0 --> SYSF["SYS-F: Core-Driven NPC Traffic & Pirates"]
```

- **หลักการ Build-Order Independence:**
  - **`SYS-B` (Shop/Market)** อ่าน `PlayerWallet` + `CargoHoldState` + `StationMarketSection` และส่ง `Buy/SellCommand`
  - **`SYS-C` (Quests/Charters)** อ่าน `PilotProfile` + `PlayerWallet` + `CargoHoldState` + `CharterProgress` และส่ง `Accept/CompleteContractCommand`
  - **ทั้ง `B` และ `C` ไม่รู้จักกันเลย** (ไม่เรียกหากันตรงๆ) จุดเชื่อมคือข้อมูลใน `SYS-0.1` (`PlayerWallet`, `PilotProfile`, `CargoHoldState`) ดังนั้นทีมสามารถสร้าง **`SYS-B` ก่อน `SYS-C` หรือ `SYS-C` ก่อน `SYS-B` ก็ได้ 100%** และใช้ `MockSessionBootstrap` ยืนยันการทำงานของแต่ละตัวก่อนนำมาต่อเข้าด้วยกัน!

---

## 5. กฎ Checklist 6 สถานะและ Agent Timestamp Audit Log (`tasks.md`)

เพื่อควบคุมการทำงานของ AI / Agent ทุกตัวในโปรเจกต์ให้โปร่งใสและตรวจสอบย้อนหลังได้ [tasks.md](../../tasks.md) บังคับใช้สัญลักษณ์ Checklist 6 สถานะและกฎบันทึกเวลาดังนี้:

| Checklist | Status Tag | ความหมายและเงื่อนไขการใช้งาน | Timestamp & Metadata ที่บังคับ |
|---|---|---|---|
| `- [ ]` | **`[TODO]`** | งานที่ยังไม่เริ่มทำ | *(ยังไม่มี)* |
| `- [/]` | **`[IN_PROGRESS]`** | กำลังทำ / กำลังแก้โค้ด (ต้องเปลี่ยน **ก่อน** ลงมือแก้ไฟล์) | `StartedAt: YYYY-MM-DD HH:mm (UTC+7)` + ชื่อ Agent/Model |
| `- [?]` | **`[PENDING_REVIEW]`** | แก้ไขเสร็จแล้ว รอตรวจ compile / tests / Play Mode | `CompletedAt: YYYY-MM-DD HH:mm (UTC+7)` + สรุประบบและไฟล์ที่แก้ |
| `- [x]` | **`[DONE / PASS]`** | ตรวจผ่าน `unity command script recompile`, `unity command test run`, และ Play `Scenes/Boot.unity` ไม่มี Console error | `StartedAt`, `CompletedAt`, `VerifiedAt: YYYY-MM-DD HH:mm (UTC+7)` |
| `- [!]` | **`[FAIL / FIX_NEEDED]`** | ตรวจไม่ผ่าน หรือพบ Bug/Error ใน Unity | `VerifiedAt: YYYY-MM-DD HH:mm (UTC+7)` + อาการที่พบ |
| `- [-]` | **`[BLOCKED]`** | ติดรอ Data Prerequisite ตัวแม่ (เช่น รอ `SYS-0.1`) | ระบุรหัส Prerequisite ที่รอ |

- **Audit Trail Rule:** ทุกการเปลี่ยนสถานะจาก `[ ] -> [/] -> [?] -> [x]` (หรือ `[!]`) **ต้อง** ลงบันทึกอีก 1 แถวในตาราง **`Agent Timestamp Audit Log`** ท้ายไฟล์ [tasks.md](../../tasks.md) เสมอ เพื่อเก็บประวัติว่าใครทำอะไร เปลี่ยนไฟล์ไหน และตรวจสอบผ่านเมื่อใด
