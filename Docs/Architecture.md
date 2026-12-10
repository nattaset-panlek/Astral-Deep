# Astral Deep RENEW: ภาพรวมเกมและโครงสร้างระบบ

> เอกสารนี้บอกว่าเกมแบ่งเป็นระบบอะไรบ้าง และแต่ละระบบอยู่ตรงไหนในโค้ด
> กฎการเขียนโค้ดอยู่ใน [CodingStandards.md](CodingStandards.md)
> สถานะ: refactor ขั้นที่ 0 ถึง 4 เสร็จแล้ว (2026-12-06) ส่วนที่ยังไม่ตัดสินใจอยู่ในหัวข้อ 9

---

## 1. เกมนี้คืออะไร

เกมบินยานในอวกาศ แบ่งการเล่นเป็น 2 โหมด

| โหมด | ชื่อในโค้ด | หน้าที่ | เป็นเกมเพลย์หลักไหม |
|---|---|---|---|
| แผนที่กาแล็กซี | `GalaxyMap` | ดูภาพรวมกาแล็กซีและเลือกระบบดาวที่จะเปิดดู | ไม่ใช่ (ทำหน้าที่เป็น **แผนที่**) |
| ภายในระบบดาว | `SystemView` (Inside Galaxy Render) | เริ่มเกมที่ระบบปัจจุบันของผู้เล่น ใช้บินยานหรือเปิดดูระบบอื่น | **ใช่** |

```
[SystemView: Flight] -- M --> [GalaxyMap] -- เลือก + F --> [SystemView: Preview]
[SystemView: Flight] <-- M / Esc -- [GalaxyMap] <-- M / Esc -- [SystemView: Preview]
```

Preview = ดูระบบอื่นโดยไม่มียานผู้เล่น (ตอนนี้ดูได้ทุกระบบ): เห็นไอคอนวัตถุทั้งหมด, คลิกซ้ายแสดงชื่อ, คลิกขวาที่ไอคอนมีแค่ Focus, X = เห็นทั้งระบบ, Esc ปิดเมนูก่อนแล้วจึงกลับแผนที่ เป้า จุดล็อก และซูมของบ้านถูกเก็บไว้และคืนเมื่อกลับ (`SystemViewMode._homeView`) ไอคอนที่ทับกันเรียงเป็นคอลัมน์ตามลำดับคงที่ (`MarkerStacks`)

---

### 1.1 ภาพเกมที่ตกลงกัน (2026-12-07)

> ทิศทางของเกมตามที่ผู้ใช้อธิบาย โค้ดยังเป็นแบบ 2 โหมดตามข้างบน

- เข้าเกมแล้ว **ผู้เล่นอยู่ในระบบดาวหนึ่งเสมอ** ไม่ว่าจะเกิดอะไรขึ้น ระบบไหนมาจากข้อมูลของผู้เล่น (save)
- ข้อมูลกาแล็กซีมาก่อน แล้วจึงมีระบบดาวที่ผู้เล่นอยู่
- ข้อมูลกาแล็กซีเป็น database กลางใน `Core` **โหลดตอนเข้าเกม และค้างไว้ตลอดการเล่น save นั้น** กลับเมนูแล้วปล่อย
- ตอนนี้ใช้ไฟล์เดียว (`galaxies.json`) เป็น **แม่แบบ** ว่าแผนที่หน้าตาอย่างไร ข้อมูลที่เปลี่ยนระหว่างเล่นสร้างต่อจากแม่แบบนี้ (ดู `tasks.md` §3.1 และ `0.4.1` เรื่องเก็บเฉพาะส่วนที่ต่าง)
- กด M คือเปิดดูแผนที่ การเลือกตำแหน่งคือการอ่านข้อมูล แผนที่ไม่ต้องแสดงหรือทำงานตลอดเวลา

**คำศัพท์:** ในโค้ด `galaxy` / `GalaxyIndex` / `Galaxies` หนึ่งรายการคือ **ระบบดาวหนึ่งระบบ** ส่วน "กาแล็กซี" ในเอกสารข้อนี้หมายถึงแผนที่ทั้งหมด (ทั้งไฟล์) ยังไม่เปลี่ยนชื่อในโค้ด

---

## 2. หลักการออกแบบ

1. **แต่ละโหมดเป็นระบบแยก (module)** เปิดหรือปิดโหมดหนึ่งแล้วอีกโหมดต้องไม่พัง
2. **สองโหมดห้ามเรียกกันตรงๆ** ให้คุยกันผ่าน `GameModeManager` ใน `Core` เท่านั้น และ assembly definition บังคับกฎนี้ตอน compile
3. **ข้อมูลอยู่ที่เดียว** อ่าน JSON ครั้งเดียวแล้วเก็บใน `GalaxyDatabase` ทั้งสองโหมดอ่านจากตรงนี้
4. **แต่ละโหมดมีของของตัวเองครบ** ได้แก่ root, กล้อง, action map และ UI
5. **ทดสอบแยกได้** ที่ `[Core]` ให้ตั้ง Start Mode เป็น `SystemView` แล้วเลือก Start Galaxy Index ก็จะเข้าระบบดาวได้ตรงๆ โดยไม่ผ่านแผนที่

---

## 3. โครงสร้างระบบ

```
                 +-------------------+
                 |       Core        |  GameModeManager, IGameMode, OrbitCamera
                 +-------------------+
                    ^             ^
        +-----------+             +------------+
        |              +-------+               |
        |              | Data  |  GalaxyDatabase (อ่าน galaxies.json)
        |              +-------+               |
  +-------------+                      +---------------+
  |  GalaxyMap  |  ห้ามอ้างถึงกันตรงๆ     |  SystemView   |
  +-------------+                      +---------------+
```

| Assembly | อ้างถึงได้ |
|---|---|
| `AstralDeep.Data` | - |
| `AstralDeep.Core` | Data, Input System, Unity.Addressables, Unity.ResourceManager |
| `AstralDeep.UI` | Core, UnityEngine.UI, Unity.TextMeshPro, Input System |
| `AstralDeep.MainMenu` | Core, Data, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro |
| `AstralDeep.GalaxyMap` | Core, Data, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro |
| `AstralDeep.Ships` | - |
| `AstralDeep.SystemView` | Core, Data, Ships, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro, Unity.Mathematics, Unity.Addressables (ใช้ type เป็นคีย์) |
| `AstralDeep.Editor` | Core, Data, Ships, GalaxyMap, SystemView, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro, URP/Core Runtime, Unity.Addressables(.Editor) (เฉพาะ Editor) |
| `AstralDeep.Tests.EditMode` | Core, Data, Ships, SystemView, AstralDeep.UI, UnityEngine.UI, Unity.TextMeshPro, Unity.Mathematics, Unity Test Runner (เฉพาะ Editor) |

### 3.1 Core

| Class | หน้าที่ |
|---|---|
| `GameModeManager` | อยู่ในฉาก `Boot` เปิดปิดฉากเนื้อหา (`OpenSceneAsync`, event `SceneLoaded`) อ่าน JSON ตอนเข้า `Game` สั่ง `Exit()` โหมดเก่าแล้ว `Enter()` โหมดใหม่ มี `EnterSystem(index)` และ `ExitToMap()` ถือ `Loading`, `Session` (pilot ที่เล่นอยู่ มีเฉพาะในฉาก `Game`) และ `Saves` · `StartGame(save)`, `SaveGame()`, `ReturnToMenu()` · `Start Scene = Game` คือทางลัด dev ที่ไม่เขียนไฟล์ |
| `ContentScene`, `EditorBootLoader` | ชื่อฉากเนื้อหา (`MainMenu`, `Game`) และตัวโหลด `Boot` ให้เมื่อกด Play จากฉากเนื้อหา (เฉพาะ Editor) |
| `LoadingService`, `LoadStep`, `LoadRequest`, `LoadScreenKind` | loading กลาง: ทำ step ทีละขั้นตามน้ำหนัก เก็บ `Progress` และ `Cover` ให้ UI อ่านไปวาด Core ไม่วาดเอง (ดู `Implement_StartMenuAndLoading.md` §4) |
| `IGameMode` | สัญญาของทุกโหมด: `Initialize(manager)`, `Enter(context)`, `Exit()` |
| `ModeContext` | ข้อมูลที่ส่งตอนเปลี่ยนโหมด (`GalaxyIndex`) |
| `GameModeId` | `GalaxyMap`, `SystemView` |
| `OrbitCamera` | กล้องหมุนรอบจุด pivot ใช้ได้ทั้งสองโหมด ไม่อ่าน input เอง โหมดเป็นคนเรียก `Tick(command)` |
| `DistanceUnits` | หน่วยระยะมาตรฐานของเกม: **1 Unity unit = 1 เมตร** และ `Format()` แปลงเป็นข้อความ เช่น "52 m", "1.2 km", "3.4 AU" |
| `OrbitCameraInput`, `OrbitCameraCommand` | action ของกล้อง (WASD, Q/E, คลิกขวา, ล้อเมาส์) ที่ใส่เข้าไปใน action map ของแต่ละโหมด |

### 3.1.1 UI (ชุดกลาง)

| Class | หน้าที่ |
|---|---|
| `UIRoot` | object `[UI]` ในฉาก `Boot` มี canvas ชั้น Page 50, Window 100, Modal 200, Popup 300 เปิด/ปิด view ตาม type, `TryConsumeBack()`, `IsPointerOverUI(จุดบนจอ)` นับ `[Overlay]` ด้วย |
| `IUIConsumer`, `UISceneBinder` | `[UI]` อยู่คนละฉากกับโหมด `UISceneBinder` ฟัง `SceneLoaded` แล้วส่ง `UIRoot` ให้ทุก `IUIConsumer` ของฉากนั้น |
| `OverlayHost` | object `[Overlay]` ใน `Boot` (canvas 400) `Show(prefab, priority)` คืน handle ให้ `Dispose` หน้า loading อยู่บนสุดเสมอ |
| `UIView` → `PageUI`, `WindowUI(<T>)`, `ModalUI` | base ของทุกหน้า page เปิดได้ทีละหน้า modal กันคลิกส่วนอื่น |
| `GameMenuWindow`, `SettingsWindow`, `WindowDragArea` | Esc ใน SystemView ตอนไม่มีอะไรให้ยกเลิกจะเปิด Game menu (หยุดเวลา) Settings มีหมวด Interface (Ship readout: On input / Always ยังไม่ save) หน้าต่างลากจาก title bar และ title bar ไม่หลุดจอ |
| `LoadingOverlay`, `LoadingPulse` | หน้า loading ใน `[Overlay]` อ่าน `GameModeManager.Loading` มาวาด: Boot = โลโก้ + ไอคอน, Progress = ไอคอน + ชื่อ + แถบ, Waiting = ไม่มีแถบ |
| `WindowStack`, `UIViewRegistry` | ลำดับซ้อน และรายการ prefab ของแต่ละ view (`UI/Settings/UIViewRegistry`) |
| `UIPalette`, `PaletteTint`, `UIColorToken` | สีทั้งหมดมาจาก `UI/Settings/UIPalette_Default` |
### 3.2 Data

| Class | หน้าที่ |
|---|---|
| `GalaxyData` → `StarData` → `PlanetData` → `MoonData`, `StationData` และ `StarData` → `MiningSiteData`, `NebulaData` | คลาสข้อมูลตาม JSON (ชื่อใน JSON เช่น `_Spheres` จับคู่ด้วย `[JsonProperty]`) |
| `GalaxyDatabase` | `FromJson(text)`, `Get(index)`, `Count` |

ข้อมูลมี **1,000 กาแล็กซี** ใน JSON ค่า `Z` คือความสูง ซึ่ง `GalaxyData.MapPosition` แปลงให้เป็น `(X, Z, Y)` แล้ว

### 3.3 GalaxyMap (โหมดแผนที่)

| Class | หน้าที่ | มาจากโค้ดเดิม |
|---|---|---|
| `GalaxyMapMode` | เปิด/ปิด Content, อ่าน input แล้วส่งต่อให้กล้องและตัวเลือก, กด F เรียก `EnterSystem` | ใหม่ |
| `GalaxyRouteView` | วาดดาว เส้นเชื่อม (จาก `GalaxyLanes.json` สร้างด้วย `npm run lanes` ของ generator) และเส้นทางที่เลือก อย่างละ 1 mesh เน้นรอบระบบที่ผู้เล่นอยู่ (เส้น 1 jump ชัด ดาวและเส้นที่ไกลจางลง) · `GalaxyLanes` ใน `Data` หาเส้นทางสั้นสุด | ใหม่ |
| `GalaxyMapSpawner` | สร้าง `GalaxyMarker` 1 ตัวต่อ 1 กาแล็กซี (ไม่มีภาพและ collider · คลิกเลือกจากระยะบนจอ) | `readGalaxiesMap.ReadGalaxiesFile` |
| `GalaxyMarker` | component บน prefab ที่บอกว่าเป็นกาแล็กซีไหน (ใช้แทน tag `Glaxy`) | ใหม่ |
| `GalaxySelector` | เลือก `GalaxyMarker` ที่ใกล้เมาส์ที่สุดบนจอ | `MapControl.CheckForObjectClick` |
| `GalaxyMapHud` | ชื่อบนดาว, วงเล็บและแผงของระบบที่เลือก, เมนูคลิกขวา, ปุ่มลัด · ทุกชิ้นเป็น prefab ใน `Resources/UI/` (`Hud/GalaxyMapHud`, `GalaxyNameMark` และ variant, `GalaxySystemPanel`, `GalaxyMapMenu`) | `MapNameSelect` |
| `NavigatorWindow` | แท็บ Route / Marked / Visited และค้นหา · แถวคือ `Items/NavigatorRow` · เส้นทาง มาร์ก และประวัติแก้ผ่าน `NavCommands` (`Session.Navigation`) และอยู่ใน `NavRouteState` ของเซฟ · ระบบกระโดดต้องเรียก `NavCommands.Arrive` | ใหม่ |
| `GalaxyMapInput` | action map `GalaxyMap` | `Input.*` ใน `MapControl` |

### 3.4 SystemView (โหมดในระบบดาว: เกมเพลย์หลัก)

| Class | หน้าที่ | มาจากโค้ดเดิม |
|---|---|---|
| `SystemViewMode` | รักษายานและสถานะการบินระหว่างเปิดแผนที่ อ่าน input ส่งให้ PlayerPilot และใช้กล้องแยกระหว่างบินกับดูระบบอื่น | ใหม่ |
| `SolarSystemBuilder` | สร้างดาวฤกษ์ ดาวเคราะห์ ดวงจันทร์ และเส้นวงโคจรใน **scaled space** (ย่อ 1:1,000,000, layer `ScaledSpace`) `Sync()` วางดาวรอบกล้องทุกเฟรม เลือก texture ดาวจาก seed และวาดก้อนเมฆ Nebula ด้วยเชดเดอร์ `NebulaVolume` (จุดและรูปทรงมาจาก `Seed` ของ Nebula, สัดส่วนและสีมาจาก `NebulaLook`) | `readGalaxiesMap.CreateInsideGalaxies` |
| `SpaceObject` | คลาสแม่ของทุกอย่างที่คลิกขวาได้ในระบบดาว เก็บชื่อ ตำแหน่ง รัศมี `Parent` (โคจรรอบอะไร) และกฎการบิน ลูก: `CelestialBody` (`Star`, `Planet`, `Moon`) กับ `SpaceSite` (`Station`, `MiningSite`, `Nebula`) ดู `Implement_SystemScaleAndWarp.md` §16 | ใหม่ |
| `SystemLayout`, `CelestialKind` | แปลงข้อมูล (km, AU, องศา) เป็นตำแหน่งจริงแบบ double หน่วยเมตร ดาวฤกษ์อยู่ที่ (0,0,0) ไม่มีการสุ่ม | ใหม่ |
| `SystemSpace` | `Origin` (double) คือตำแหน่งในระบบดาวของ (0,0,0) ในฉาก `Rebase()` ย้าย origin ตามยานเมื่อห่างเกิน 5 km (floating origin) | ใหม่ |
| `WarpController` | warp ไปดาว: หันหัว → บินตาม `WarpProfile` เป็นเส้นตรง → จอดห่างผิวดาว 1,000 km + ระยะที่เลือก ระหว่าง warp ยานอยู่กับที่ แต่ `Origin` เคลื่อนแทน | ใหม่ |
| `WarpEffect`, `WarpEnvelope` | ภาพตอนวาร์ป อ่าน `WarpController` อย่างเดียว: shader เต็มจอบน scaled camera (ยานไม่โดน เพราะอยู่ overlay camera) และสั่นกล้องทั้งสองตัว ปรับได้ที่ component บน `ScaledSpaceCamera` กับ `WarpStretch.mat` | ใหม่ |
| `PlanetModel` | root ของโมเดลดาว (ผิวดาวกว้าง 1 หน่วย) ตั้ง texture/สี และซ่อน/แสดงวงแหวน | ใหม่ |
| `CelestialSpin` | หมุนรอบแกนตัวเอง (ดาวไม่โคจร อยู่นิ่งเหมือน EVE) | `planet` |
| `SystemViewInput` | action map `SystemView` | ใหม่ |
| `PlayerPilot` | "ตัวเสียบ" ของผู้เล่น: รับ `PlayerPilotCommand` แล้วสั่ง `Ship.Move()` เปลี่ยนยานได้ด้วย `Possess(ship)` / `Release()` | ใหม่ |
| `PlayerPilotCommand`, `MoveOrderPhase` | input 1 เฟรมของผู้เล่น และขั้นของการสั่งเคลื่อนที่ (None, Radius, Height) | ใหม่ |
| `OrbitOrder`, `OrbitGizmo` | การตั้งระยะ Orbit: คำนวณรัศมีจากเมาส์ และวาดวง วงใกล้สุด เส้นเข้าวง กับวงไม้บรรทัดใน scaled space (ดู `Implement_SystemScaleAndWarp.md` §15) | ใหม่ |
| `MoveOrderGizmo` | เส้นในโลก 3D: แกนวัดระยะรูปตัวบวกตามทิศโลก (+Z = เหนือ ไม่หมุนตามยาน; ตะวันตก-ตะวันออก, ใต้-เหนือ และล่าง-บนตอนหามุม) ยืดหดตามรัศมีที่ผู้เล่นลากอยู่, วงกลมแนวนอนและแนวตั้ง (เส้นทึบ), เส้นจากยานไปจุดหมายและเส้นบอกความสูง (เส้นประ) | ใหม่ |
| `MoveOrderHud` | HUD แสดงระยะและมุมข้าง waypoint และแสดง throttle กับโหมดถึงจุดหมายข้างยานเมื่อมี input | ใหม่ |

### 3.5 Ships (ยาน)

| Class | หน้าที่ |
|---|---|
| `Ship` | คลาสแม่ (abstract) ของยานทุกแบบ บินไปข้างหน้าด้วยความเร็วตาม `Throttle` (0 = หยุด, 1 = `MaxSpeed`) เร่ง/ชะลอด้วย `Acceleration` มี `Move(Vector3)` ให้เลี้ยวไปหาจุดนั้นด้วย `TurnRate` ถึงแล้วทำตาม `ArrivalMode` มี `StartCruise()` / `StopCruise()` เป็นเกียร์เดินทางเร็ว (กฎใน `Implement_SystemScaleAndWarp.md` §14) |
| `ArrivalMode` | `FlyThrough` ผ่านจุดแล้วบินตรงต่อ (จุดที่อยู่ในวงเลี้ยวจะถูกยกเลิก) หรือ `Orbit` วนรอบจุดในแนวนอนที่ระยะ `OrbitRadius` จนกว่าจะได้คำสั่งใหม่ |
| `CollisionAvoidance` | (SystemView) คำนวณทิศโค้งหลบดาวและสถานี `SystemViewMode` ส่งเข้า `Ship.SteerOverride` ยานไม่หยุดเอง |
| `ShipStats` | attribute ของยาน (หน่วยเมตร): `MaxSpeed`, `Acceleration`, `TurnRate`, `TurnAcceleration` (Agility), `MaxOrderRadius`, `OrbitRadius` (ถ้าแคบกว่าวงเลี้ยวจะขยายให้อัตโนมัติ), `Cruise*`, `Warp*` ตั้งใน prefab ของยานแต่ละแบบ |
| `WarpProfile` | คณิตศาสตร์ warp แบบปิด: เร่ง e^(a·t) → ล่องตัว → ชะลอ e^(-b·t) จอดตรงระยะพอดีทุก frame rate ค่าจาก `ShipStats.WarpSpeed` (AU/s), `WarpAcceleration`, `WarpDeceleration` |
| `StandardShip` | ยานแบบแรก prefab `Ships/Prefabs/StandardShip` เป็นกล่องม็อกอัพ |

ยานไม่อ่าน input และไม่รู้ว่าใครขับ ผู้เล่น (หรือ AI ในอนาคต) เป็นแค่คนเรียก `Move()` จึงสลับยานได้ง่าย

---

## 4. การทำงานตอนเปลี่ยนโหมด

**เริ่มเกม** (ดู `Implement_ScenesAndAssets.md` §5.2)
1. `Boot` รัน load แบบ `Boot` เพื่อเปิด Start Scene (`Game` จนกว่า ST-6 จะเสร็จ) ถ้ามีฉากเนื้อหาเปิดอยู่แล้ว (กด Play จาก `Game`/`MainMenu`) ใช้ฉากนั้น
2. เข้า `Game`: อ่าน JSON (parse บน thread อื่น) → โหลดฉากซ้อน → ตั้งเป็น active scene → `SceneLoaded` (ผูก UI) → `Initialize()` ทุกโหมด → เริ่มใน SystemView ที่ Start Galaxy Index
3. ออกจาก `Game`: `Exit()` ทุกโหมด → ปิดฉาก → `Database = null`
4. ถ้าขั้นไหนพังจะ log แล้วค้างที่หน้า loading
5. ระหว่าง `Loading.IsLoading` โหมดไม่รับ input · object ในฉากเนื้อหาที่ subscribe `UIRoot`, `UIPalette` หรือ `GameModeManager` ต้อง unsubscribe ใน `OnDestroy`

**SystemView → แผนที่:** กด M เพื่อเปิด GalaxyMap ระบบหยุดจำลองยานระหว่างเปิดแผนที่และเก็บยานกับคำสั่งเดิมไว้

**แผนที่ → ดูระบบที่เลือก:** คลิกเลือกระบบดาวแล้วกด F ถ้าเลือกตำแหน่งปัจจุบันจะกลับไปบิน ถ้าเลือกระบบอื่นจะเปิดดูจาก SystemView โดยยานอยู่ที่เดิม กด M หรือ Esc เพื่อกลับไปแผนที่

**แผนที่ → บินต่อ:** กด M หรือ Esc เพื่อกลับไปยังยาน

---

## 5. ปุ่มควบคุม

ใช้ Input System แต่ละโหมดมี action map ที่สร้างในโค้ด จะเปิดเฉพาะตอนโหมดนั้นทำงาน

| Action map | ปุ่ม |
|---|---|
| `GalaxyMap` | WASD/ลูกศร เลื่อน (เร็วขึ้นตามระยะซูม), คลิกกลางค้างลากแผนที่, Q/E ขึ้นลง, คลิกขวาค้างหมุน, ล้อเมาส์ซูม, คลิกซ้ายเลือก, F เปิดดูระบบ, M กลับไปบิน, N เปิด/ปิด Navigator, คลิกขวาสั้นๆ ที่ดาวหรือแถว = เมนู, Esc ปิดทีละชั้น (modal → เมนู → ที่เลือก → แผนที่) |
| `SystemView` | ลากคลิกขวาหมุนกล้อง และใช้ล้อเมาส์ซูมจากข้างยานถึงมุมมองทั้งระบบ คลิกขวาที่ marker เปิด Approach / Orbit / Warp to / Focus **กดล้อเมาส์ลาก** เลื่อนกล้องออกจากยาน **X** กลับมาที่ยาน **O** ตั้งระยะ Orbit ของพิกัดที่ล็อกไว้หรือเป้าที่เลือก **C** Cruise คลิกซ้ายด้านนอกหรือ Esc ปิดเมนู คลิกขวาที่พื้นที่ว่างมี Stop ship หรือ Exit warp ระหว่างวาร์ป **A** วางคำสั่งบินโดยไม่จำกัดรัศมีเดิม คลิกซ้ายล็อกระยะและยืนยันปลายทาง **W/S** ปรับ throttle **Tab** สลับโหมดเมื่อถึงจุดหมาย **G** เริ่ม Warp หรือออกจาก Warp ที่ตำแหน่งปัจจุบัน **[ / ]** เลือกเป้า **1–4** เลือกระยะจอด **M** เปิดแผนที่ |

---

## 6. โครงสร้างโฟลเดอร์

```
Assets/Scripts/<Module>/   สคริปต์ + .asmdef: Core, Data, GalaxyMap, SystemView, Ships, UI, MainMenu, Sandbox, Editor, Tests/EditMode
Assets/Resources/UI/       prefab UI: Core/ (UIRoot, LoadingOverlay), Pages/, Windows/, Modals/, Items/, Hud/
Assets/Addressable/        เนื้อหาที่เกมโหลด: Data/ (galaxies, Item, Ship .json), Models/, Ships/, Skins/, Textures/
Assets/AstralDeep/         scene และ art
  Model/Ship/    Materials/ (ผู้ใช้ตั้งมือ), ImageRef/
  GalaxyMap/     Prefabs/GalaxyMarker, Materials/, Textures/
  SystemView/    Prefabs/ (CelestialBody = ดาวฤกษ์, RockyPlanet, GasPlanet สร้างจาก Models/), Models/, Shaders/, Materials/, Textures/
  Ships/         Prefabs/StandardShip, Models/, Shaders/
  UI/            Fonts/, Textures/, Settings/ (palette, view registry)
  Shared/        Materials/SpaceSkybox (CinematicNebula), Settings/SpaceVolumeProfile, Textures/
  Scenes/        Boot.unity, MainMenu.unity, Game.unity
                 _NotInBuild/ Sandbox.unity (แท่นทดสอบ)
Assets/_Legacy~/ โค้ดเก่าก่อน refactor (Unity ไม่ import ไม่ compile เก็บไว้อ่านเท่านั้น)
```

ฉาก (Build Settings: `Boot`, `MainMenu`, `Game`; เปิดพร้อมกันได้แค่ `Boot` + ฉากเนื้อหาหนึ่งฉาก)

`Boot.unity` (ไม่ถูกปิดเลย):

```
[Core]        GameModeManager
[UI]          UIRoot (prefab Resources/UI/Core/UIRoot), UISceneBinder
[Overlay]     OverlayHost, LoadingOverlay
EventSystem   (InputSystemUIInputModule)
```

`MainMenu.unity`: `MenuCamera` พื้นดำ (เนื้อหาจริงมาใน ST-6)

`Game.unity` (active scene ตอนเล่น เพราะ skybox และแสงมาจาก active scene):

```
Directional Light, Global Volume
[GalaxyMap]   GalaxyMapMode
  Content     MapCamera (OrbitCamera, GalaxySelector), Galaxies (GalaxyMapSpawner), GalaxyMapHud (instance ของ prefab)
[SystemView]  SystemViewMode
  Content     ScaledSpaceCamera (Base, เห็นแค่ layer ScaledSpace) + SystemCamera (OrbitCamera, Overlay ซ้อนทับ)
              SolarSystem (SolarSystemBuilder, layer ScaledSpace), MoveOrderGizmo, OrbitGizmo (layer ScaledSpace), PlayerPilot
              PlayerShip (สร้างตอนเข้าระบบ ห่างผิวดาวเคราะห์ดวงแรก 2,000 km ทิศสุ่ม หันหน้าเข้าหาดาว)
```

---

## 7. สิ่งที่เปลี่ยนจากโค้ดเดิม

| เดิม | ตอนนี้ |
|---|---|
| `readGalaxiesMap` ทำทุกอย่างในไฟล์เดียว | แยกเป็น `GalaxyDatabase`, `GalaxyMapSpawner` และ `SolarSystemBuilder` |
| `MapControl` เรียกฟังก์ชันของอีกระบบเองตรงๆ | ส่งคำขอผ่าน `GameModeManager.EnterSystem` |
| เช็กการคลิกด้วยแท็ก `Glaxy` และชื่อ object | เช็กด้วย component `GalaxyMarker` (ลบ `EnsureGalaxyTag` แล้ว) |
| `MapNameSelect` เรียก `GameObject.Find` ทุกเฟรม | `GalaxyNameMark` ตามตำแหน่งดาวที่ได้รับมา |
| `planet` สุ่มชื่อดาวใหม่ ทับชื่อจาก JSON | ใช้ชื่อจาก JSON |
| ตำแหน่งดาวเคราะห์ใช้ `UnityEngine.Random` เข้าแต่ละครั้งไม่เหมือนเดิม | ใช้ `System.Random` จาก seed ได้ผลเหมือนเดิมทุกครั้ง (มี test) |
| `None.prefab` เป็น object เปล่า ทำให้มองไม่เห็นดาว | ใช้ `CelestialBody.prefab` (ทรงกลม) จากเกมเดิม |
| `PlanetOrbit` ความสูงเลื่อนขึ้นเรื่อยๆ ถ้าดาวฤกษ์ไม่อยู่ที่ y = 0 | `OrbitMotion` จำความสูงไว้ตั้งแต่เริ่ม |
| การเคลื่อนกล้องขึ้นกับ frame rate | ใช้หน่วยต่อวินาที |
| `planet.OnTriggerEnter` วาร์ปผู้เล่นไปที่ (0,0,0) | ตัดออก เพราะยังไม่มียาน (ทำใหม่ตอนมี `ShipController`) |
| prefab กาแล็กซีมีสคริปต์ hover ที่หายไปแล้ว | ลบออก ส่วนการไฮไลต์ตอนเอาเมาส์ชี้ยังไม่ได้ทำใหม่ (วัสดุ `GalaxyMarkerHover.mat` เก็บไว้แล้ว) |

---

## 8. ลำดับการทำงาน

| ขั้น | งาน | สถานะ |
|---|---|---|
| 0 | ตั้งค่าโปรเจกต์ (Input System, EventSystem) | เสร็จ |
| 1 | แยก `Data` | เสร็จ |
| 2 | สร้าง `Core` | เสร็จ |
| 3 | `GalaxyMap` เป็นโหมด | เสร็จ |
| 4 | `SystemView` เป็นโหมด (ยังไม่มียาน) | เสร็จ |
| 5 | action map ต่อโหมด | เสร็จ (สร้างในโค้ด ถ้าอยากให้เปลี่ยนปุ่มใน Inspector ได้ ให้ย้ายไปเป็นไฟล์ `.inputactions`) |
| 6 | ยาน (`Ship`) + `PlayerPilot` สั่งแบบ approach + กล้องตามยาน | เสร็จ (ความเร็วคงที่ ยังปรับความเร็วไม่ได้) |
| 7 | ไฮไลต์กาแล็กซีตอนเอาเมาส์ชี้ | ยังไม่ทำ |

---

## 9. คำถามที่ยังเปิดอยู่

1. ขีดแบ่งระยะ (tick) บนแกนวัดระยะ และป้ายบอกทิศ (N/E/S/W)
2. ใน SystemView ต้องแสดงอะไร: ดวงจันทร์ สถานี และจุดขุดแร่ ตอนนี้เป็นแค่ object เปล่า
3. ออกจากระบบดาวด้วยวิธีไหน: กด Esc ได้ทุกที่ หรือต้องบินออกขอบระบบ หรือกด warp
4. ยานเกิดตรงไหนเมื่อเข้าระบบดาว (ตอนนี้สุ่มรอบดาวฤกษ์ทุกครั้งที่เข้า)
5. ~~สเกลของระบบดาว~~ ตอบแล้ว: ขนาดจริง + scaled space + warp ดู [Implement_SystemScaleAndWarp.md](Implement_SystemScaleAndWarp.md)
6. วงแหวนของดาวหิน: ข้อมูลมี `Ring` แต่โมเดลดาวหินยังไม่มี mesh วงแหวน (มีแค่โมเดลดาวแก๊ส)
7. แผนที่ (M) จะเป็นหน้า UI แทนโหมด 3D ไหม (ผู้ใช้คิดว่าน่าจะได้ ยังไม่ตัดสิน)
8. ถ้าแผนที่เป็นแค่การอ่านข้อมูล การกด F ไปดูระบบอื่นใน SystemView ยังต้องมีไหม
9. ในอนาคตจะสร้างกาแล็กซีเองต่อ save (แต่ละ save แผนที่ไม่เหมือนกัน) ไหม ผู้ใช้ยังไม่แน่ใจ ตอนนี้ใช้ไฟล์เดียว
10. หน้าร้านและอู่แต่งยาน (โหลดสกินได้แล้ว ดู [Implement_ScenesAndAssets.md](Implement_ScenesAndAssets.md) §13) ยังไม่ออกแบบ
