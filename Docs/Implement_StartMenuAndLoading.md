# Implement: หน้า Start + Loading กลาง + ฐานเมนู UI + ฐาน Save

> สถานะ: **แผนเท่านั้น ยังไม่มีโค้ด** (เขียน 2026-12-07 ตรวจชื่อคลาสและไฟล์กับโค้ดวันเดียวกัน)
> ผู้อ่าน: dev agent ที่รับงานไปทำต่อ ทำทีละขั้นตามหัวข้อ 9 จบขั้นแล้วหยุดรายงาน
> ดีไซน์: [Design/UI/DESIGN.md](../Design/UI/DESIGN.md) หัวข้อ 06 Start, ภาพใน `Design/UI/Exports/Start/`
> ต่อยอดจาก: [UI_System_Plan.md](UI_System_Plan.md), [UI_Agent_Handoff.md](UI_Agent_Handoff.md), [GDD/04](GDD/04_Technical_Parameters_And_UI_Flow.md), [GDD/05](GDD/05_Runtime_World_Sim_And_Modular_Architecture.md)

---

## 1. อ่านก่อนเริ่ม

### 1.1 ข้อที่แทนเอกสารเดิม

| เอกสารเดิมเขียนว่า | ให้ทำแบบนี้แทน |
|---|---|
| Handoff กฎ 8, UI.3, CodingStandards §11, CLAUDE.md: รัน **Build Main Scene** | **ห้ามรัน** ผู้ใช้ปรับค่าใน `Main.unity` ด้วยมือไว้ การ build ใหม่จะทับหมด ให้เขียน script เล็กครั้งเดียวที่เพิ่มเฉพาะของใหม่ แล้วรันด้วย `unity command script eval --file` ตอนไม่ได้ Play |
| UI_System_Plan Q8, Handoff UI.4: Esc ไม่ปิด window | ผู้ใช้เปลี่ยนแล้ว (2026-12-07): **Esc ปิดทีละอย่าง ถ้าไม่เหลืออะไรให้ปิดจึงเปิด Game menu** ดู 7.5 |
| Handoff UI.4: `_input.ExitSystem` | ชื่อนี้ไม่มีแล้ว ปุ่ม Esc คือ `_input.Cancel` ใน `SystemViewInput` |
| GDD/04, GDD/05, tasks.md: `GBZB-575`, Lantern Dock, คีย์ `0:3:0` | **ไม่มีใน `galaxies.json` ปัจจุบัน** ดู 1.2 |

ข้อห้ามอื่น: ห้ามเขียนไฟล์ใน `Model/Ship/Materials`, ห้ามเขียนทับ `Design/UI/AstralDeepUI.figcraft` (เปิดอยู่ในโปรแกรมของผู้ใช้), ห้าม singleton, static ที่เปลี่ยนค่าได้, tag และ `GameObject.Find`

### 1.2 ชื่อสถานที่ในดีไซน์เป็นข้อมูลตัวอย่าง

ข้อมูลจริง: ระบบ index 0 คือ `YVWD-493` และมีสถานีเดียวคือ `Station YVWD-493 2-0` (คีย์ `0:2:0` = ระบบ:ดาวเคราะห์:สถานี)

- ทุกป้ายที่เป็นสถานที่ ให้อ่านจาก `GalaxyData.Name` และ `StationData.Name` ห้ามพิมพ์ชื่อลงโค้ดหรือ prefab
- จุดเริ่มเกมเลือกด้วยกฎ: ระบบ index 0, สถานีแรกที่เจอ
- test ห้ามอ้าง `GBZB-575` หรือชื่อระบบอื่นใน GDD

### 1.3 ขอบเขต

**ทำ:** loading กลาง, ฐาน UI (palette, layer, page, window, modal), หน้า Start ทั้ง 12 หน้า, settings, save ขั้นต่ำ

**ไม่ทำ:** ระบบโลกที่เดินเอง (หัวข้อ 10), docking, ตลาด, ระบบ jump, Credits, ย้าย HUD การบินเดิมมาใช้ palette

---

## 2. ของที่มีและของที่ขาด

| เรื่อง | ตอนนี้ | งานนี้ |
|---|---|---|
| เริ่มเกม | `GameModeManager.Awake` อ่าน JSON 5.4 MB และสร้าง marker 1,000 อันก่อนเฟรมแรก แล้ว `Start` เข้า SystemView ทันที | แบ่งเป็นขั้นหลังหน้า loading แล้วเข้าเมนู |
| Loading | ไม่มี | `LoadingService` ใน Core + `LoadingOverlay` ใน UI |
| ฐาน UI | มีแค่ `UI/Scripts/Hud/` (KeyHint, FlightStatus ฯลฯ) **ยังไม่มี `UIRoot`, `WindowUI`, palette** | UI.2 ถึง UI.5 บวก `PageUI` |
| ผู้เล่นอยู่ระบบไหน | ใช้ `_startGalaxyIndex` ใน Inspector แทนตำแหน่งผู้เล่น | ย้ายไป `GameSessionState` |
| ยาน | `SystemViewMode._shipPrefab` ลำเดียว สร้างครั้งเดียวแล้วใช้ตลอด | เลือกจาก session และสร้างใหม่เมื่อเปลี่ยน pilot |
| Settings | แผงเล็กใน `MoveOrderHud` (On input / Always) ไม่จำค่า | หน้าต่าง Settings กลางแทนแผงนี้ |
| Save | ไม่มี | `SavePersistenceService` ขั้นต่ำ |

---

## 3. โครงรวม

```
AstralDeep.Core      LoadingService, GameSessionState, SavePersistenceService, GameSettings   (ไม่รู้จัก uGUI)
AstralDeep.Data      PlayerSaveState, PlayerRuntimeData (ข้อมูลล้วน)
AstralDeep.Ships     + ShipCatalog (SO)
AstralDeep.UI        UIRoot, PageUI, WindowUI, ModalUI, LoadingOverlay, SettingsWindow, GameMenuWindow   -> Core
AstralDeep.MainMenu  MainMenuMode, MainMenuPage, NewGameWindow, LoadGameWindow                -> Core, Data, UI, Ships   (ใหม่)
```

- `AstralDeep.MainMenu` เป็น asmdef ใหม่ที่ `Assets/AstralDeep/MainMenu/` เพราะเมนูเป็นโหมดหนึ่ง: อ่าน input และรู้จัก save จึงอยู่ใน `AstralDeep.UI` ไม่ได้ และไม่อ้างถึง GalaxyMap กับ SystemView
- เพิ่ม `GameModeId.MainMenu` **ต่อท้าย enum** เพราะ `Main.unity` เก็บ `_startMode` เป็นตัวเลข (SystemView = 1) แทรกกลางแล้วค่าจะเลื่อน
- เพิ่ม asmdef ใหม่ในตารางของ Architecture.md §3 และ CodingStandards.md §1

```
เปิดเกม ─> Boot (โลโก้ + ไอคอน) ─> Main menu ─┬─ Continue / Load / New game ─> Loading (แถบ) ─> SystemView
                                              └─ Settings, Quit
Inspector: Start Mode = SystemView ─> Boot ─> SystemView ทันที (ทางลัดของ dev, ไม่เขียน save)
```

---

## 4. Loading กลาง

### 4.1 ตัดสินใจ: overlay prefab ไม่ใช่ซีนคั่น

`Main.unity` อยู่ตลอดและถือ `[Core]` กับ `[UI]` หน้า loading เป็น prefab บน layer `Overlay` (400) ของ `[UI]`

- ซีนคั่นต้องโหลดแบบ Single ซึ่งทำลาย `[Core]` และ reference ทั้งหมด แล้วต้องใช้ singleton หรือ `DontDestroyOnLoad` มาแก้
- โหลดซีนได้ แต่ใช้ **Additive เท่านั้น**

แบ่งสองชิ้น: Core ทำงานและเก็บสถานะ ส่วน UI อ่านสถานะไปวาด (pull) Core จึงไม่ต้องรู้จัก UI

### 4.2 API (`Core/Scripts/Loading/`)

```csharp
public enum LoadScreenKind
{
    Boot,       // wordmark + icon 48, before the menu (Start/0)
    Progress,   // icon 96 + names + bar (Start/11)
    Waiting,    // icon 96 + names, length unknown
}

/// One piece of work. Weight is its share of the bar, relative to the other steps.
public sealed class LoadStep
{
    public LoadStep(string name, float weight, Func<Action<float>, Task> run);   // report 0..1

    public static LoadStep Do(string name, float weight, Action work);           // main thread, e.g. build a system
    public static LoadStep Background(string name, float weight, Action work);   // Task.Run, no Unity API inside
    public static LoadStep AddScene(string sceneName, float weight);             // additive
    public static LoadStep RemoveScene(string sceneName, float weight);
}

public sealed class LoadRequest
{
    public LoadRequest(LoadScreenKind kind, string title, string subtitle, params LoadStep[] steps);
}

public sealed class LoadingService      // plain C#, owned by GameModeManager as manager.Loading
{
    public LoadingService(Func<Task> nextFrame, Func<float> deltaTime);          // injected so EditMode tests can drive it

    public bool IsLoading { get; }
    public LoadRequest Current { get; }
    public float Progress { get; }      // 0..1, never goes back
    public float Cover { get; }         // 0 = game visible, 1 = fully covered

    public Task<bool> RunAsync(LoadRequest request);   // false: refused or a step failed
}
```

ตัวอย่าง ใช้แบบเดียวกันทุกงาน:

```csharp
// into a star system
await manager.Loading.RunAsync(new LoadRequest(LoadScreenKind.Progress, stationName, galaxyName,
    LoadStep.Do("Leave", 0.1f, ExitCurrentMode),
    LoadStep.Do("Enter system", 1f, () => Enter(GameModeId.SystemView, context))));

// a scene plus the data it needs
await manager.Loading.RunAsync(new LoadRequest(LoadScreenKind.Progress, title, subtitle,
    LoadStep.AddScene("SomeScene", 1f),
    LoadStep.Background("Read data", 0.5f, ReadData)));
```

### 4.3 ลำดับใน `RunAsync`

1. ถ้า `IsLoading` อยู่แล้ว: `LogError` แล้วคืน `false` ไม่ต่อคิว (กันกดปุ่มสองครั้ง)
2. `Cover` 0→1 ใน 0.2 วินาที ยกเว้น `Boot` ที่เริ่มที่ 1 ทันที
3. **รอ 1 เฟรม** ให้หน้า loading ถูกวาดก่อนเริ่มงานหนัก ถ้าไม่รอ ผู้เล่นจะเห็นจอเดิมค้าง
4. ทำ step ตามลำดับ และรอ 1 เฟรมระหว่าง step เพื่อให้แถบขยับ
5. `Progress` = 1 ถ้าแสดงไม่ถึง 0.6 วินาทีให้รอจนครบ กันจอแวบ
6. รอ 2 เฟรม ให้เฟรมแรกของฉากใหม่ (ที่มักกระตุก) เกิดหลังฉาก
7. `Cover` 1→0 ใน 0.4 วินาที แล้ว `IsLoading` = false

**รายละเอียดที่พลาดง่าย**
- ใช้เวลาแบบ unscaled และจำกัด delta ไม่เกิน 0.05 วินาทีต่อเฟรม เฟรมหลังงานหนักมี delta ใหญ่ ถ้าไม่จำกัด fade จะหายไปในเฟรมเดียว
- `LoadSceneAsync.progress` หยุดที่ 0.9 ก่อน activate ให้หารด้วย 0.9
- `nextFrame` ตัวจริงคือ `async () => await Awaitable.NextFrameAsync(destroyCancellationToken)` (`Awaitable` ไม่ใช่ `Task` ต้องห่อแบบนี้) เมื่อหยุด Play กลาง loading จะได้ `OperationCanceledException` ให้จบเงียบ ๆ
- step ที่ throw: `LogException`, ไม่ทำ step ที่เหลือ, คืน `false` ผู้เรียกเป็นคนเลือกว่าจะไปไหน `StartGame` ให้กลับ Main menu
- `async void` ใช้ได้เฉพาะจุดเข้าใน `GameModeManager` ซึ่งต้องมี try/catch

### 4.4 เมื่อไหร่ใช้หน้า loading

| เหตุการณ์ | ใช้ |
|---|---|
| เปิดเกม | `Boot` |
| New game, Continue, Load, กลับ Main menu, jump ข้ามระบบ (อนาคต) | `Progress` |
| โหลดซีนหรือข้อมูลที่ต้องรอ | `Progress` หรือ `Waiting` ถ้าไม่รู้ความยาว |
| กด M เปิด/ปิดแผนที่ | **ไม่ใช้** marker สร้างไว้แล้ว เปิดได้ทันที |
| F บนแผนที่เพื่อดูระบบอื่น | วัดเวลา `SolarSystemBuilder.Build` ก่อน ใช้เมื่อเกิน 250 ms |
| autosave, ปุ่มกำลังทำงาน, หน้าต่างรอข้อมูล | ไอคอน `Loading` ขนาด 16/48 ในที่นั้น ไม่คลุมจอ (Start/12) |

`SolarSystemBuilder.Build` ทำงานรวดเดียว ระหว่างนั้นไอคอนจะหยุดขยับ ถ้าวัดแล้วค้างเกิน 250 ms ให้แบ่งสร้างทีละดาวและรายงาน progress ถ้าไม่ถึงให้คงไว้แบบเดิม

### 4.5 `LoadingOverlay` (`UI/Scripts/Loading/`)

- `[SerializeField] GameModeManager _manager` อ่าน `_manager.Loading` ใน `LateUpdate`: `CanvasGroup.alpha = Cover`, `blocksRaycasts = IsLoading`, ใส่ชื่อ และความกว้างแถบ
- พื้นทึบสีดำเต็มจอ ปิดจอใน `Awake` (เฟรมแรกไม่เห็นฉากว่าง) ส่วนใน prefab โปร่งใส เพื่อไม่ให้บังหน้า Game ตอนแก้ฉาก
- ขนาดตามดีไซน์ (1920×1080):
  - Boot: wordmark x 160 y 320, ไอคอน 48 ที่ x 160 y 430 ตำแหน่งโลโก้ตรงกับเมนู โลโก้จึงไม่ขยับตอนเข้าเมนู
  - Progress: ไอคอน 96 กลางจอ y 440, กลุ่มข้อความกว้าง 360 ที่ y 600, title ซ้าย (15 SemiBold, Ink), subtitle ขวา (15 Medium, Mute), แถบสูง 4 พื้นขาว 18% เนื้อ Accent
  - ไม่มีรูปยาน
- `LoadingPulse` ขยับไอคอนจาก `Time.unscaledTime` ไม่ใช้ Animator
  - วงรอบ 1.6 วินาที: 1.2 วินาทีแรก ping ขยาย 0.3→2 (ease-out) และจาง 1→0 (linear), อีก 0.4 วินาทีพัก
  - เส้นนอก (Ink) และจุดกลาง (Accent) อยู่นิ่ง
- sprite ที่ต้องส่งออกจาก FigCraft component `Loading` เป็น PNG ขาวแยกชิ้น: `Loading_outline`, `Loading_dot`, `Loading_ping` (รูปทรงอยู่ใน `loading_main()` ของ `Design/UI/build/components.py`)
- ที่ทำจริงใน ST-3: sprite ไอคอนวาดจากรูปทรงเดียวกันด้วยสคริปต์, โลโก้ส่งออก 3x จาก node `Wordmark` ของไฟล์ดีไซน์, ฟอนต์มีแค่ Regular (SemiBold/Medium รอ ST-5), พื้นแถบเป็นสีทึบ `#2E2E2E` แทนขาว 18%

---

## 5. `GameModeManager`: boot และ session

- `Awake`: ตรวจ `_galaxyJson`, สร้าง `LoadingService`, โหลด settings, เก็บรายชื่อโหมด แล้วเรียก `Exit()` ทุกโหมด (เรียกก่อน `Initialize` ได้ ทั้งสองโหมดเดิมเช็ก null แล้ว)
- `Start`: `RunAsync(Boot)`
  1. อ่าน `_galaxyJson.text` บน main thread แล้ว parse ด้วย `LoadStep.Background`
  2. `Initialize(this)` ทีละโหมด โหมดละ step
  3. เข้า `_startMode`
- `Database` จะเป็น null จนขั้น 1 เสร็จ ตอนนี้มีแค่สองโหมดที่ใช้ และใช้หลัง `Initialize` จึงปลอดภัย
- boot ล้มเหลว: log แล้วค้างที่หน้าโลโก้ เพราะไม่มีข้อมูลก็เล่นต่อไม่ได้ และยังไม่มีดีไซน์หน้าแจ้งข้อผิดพลาด

API ใหม่:

```csharp
public LoadingService Loading { get; }
public GameSessionState Session { get; }        // null in the menu
public SavePersistenceService Saves { get; }
public SettingsStore Settings { get; }

public void StartGame(PlayerSaveState save);    // New game, Continue, Load
public event Action Saving;                     // the owner of live state writes it into Session before the file is written
public bool SaveGame();                         // false: not a persistent session, or the write failed
public void ReturnToMenu();                     // SaveGame, then loads the menu
public void Quit();                             // Application.Quit; OnApplicationQuit saves
```

- `EnterSystem` และ `ResumeFlight` เปลี่ยนจาก `_startGalaxyIndex` ไปใช้ `Session.Player.Route.CurrentGalaxyIndex`
- `_startGalaxyIndex` เหลือหน้าที่เดียว: ระบบเริ่มของทางลัด dev ซึ่งสร้าง session ที่ `IsPersistent = false`
- `SwitchTo` ยังสลับทันทีเหมือนเดิม (ใช้กับ M)

### `SystemViewMode` ที่ต้องแก้

`_ship` ถูกสร้างครั้งเดียวตลอดโปรแกรม ถ้าไม่แก้ การ Load pilot คนที่สองจะได้ยานของคนแรก

- จำ session ที่ใช้สร้างยาน ถ้า `Enter` (ที่ไม่ใช่ preview) ได้ session อื่น ให้ทำลายยานเดิมแล้วล้าง state ของเที่ยวบิน: `_space`, `_warp`, `_lockedPoint`, `_landingIndex`, `_isTracking`, `_turnBackPoint`, `_isReturning`
- prefab ยานมาจาก `ShipCatalog` ด้วย `Session.Player.Loadout.ShipPrefabId` ส่วน `_shipPrefab` เป็นค่าสำรองของทางลัด dev
- จุดเกิด: ถ้ามี `ShipPosition` (8.1) ให้ตั้ง `_space.Origin` เป็นค่านั้น วางยานที่จุด 0 และหยุดนิ่ง ถ้าไม่มีแต่มี `CurrentStationKey` ให้เกิดที่ `LandingRadius` ของสถานีและหันไปทางดาวแม่ เพราะสถานียังไม่มีโมเดล ถ้าไม่มีทั้งคู่ให้ใช้จุดเกิดเดิม ป้ายที่เมนูบอกว่าตื่นที่ไหนจะได้ตรงกับที่เกิดจริง

---

## 6. ฐานเมนู UI

ทำตาม UI_System_Plan §5–7 และโครงโค้ดใน Handoff UI.2 ถึง UI.5 ต่างจากเดิมแค่นี้

### 6.1 เพิ่ม `PageUI`

| ชนิด | คือ | ตัวอย่าง | พฤติกรรม |
|---|---|---|---|
| **Page** (ใหม่) | หน้าเต็มจอ | Main menu, หน้าสถานีตอนเทียบท่า | เปิดได้ทีละหน้า เปิดหน้าใหม่แล้วหน้าเดิมปิด ไม่มี title bar ลากไม่ได้ |
| **Window** | หน้าต่างลอย | New game, Load game, Settings, Inventory | หลายใบซ้อนกันได้ |
| **Modal** | ถามให้ตอบก่อน | ลบ save | ล็อกส่วนอื่น ไม่มีพื้นดำโปร่ง ใช้โทน `Btn` ให้เด่น |

- `public abstract class PageUI : UIView` เปิดด้วย `UIRoot.Open<T>` เหมือนชนิดอื่น
- เพิ่ม `UILayer.Page = 50` (Hud 0, **Page 50**, Window 100, Modal 200, Popup 300, Overlay 400)

### 6.2 `[UI]` ในฉาก

- ทำเป็น `UI/Prefabs/UIRoot.prefab` มี canvas 5 ชั้น (Page ถึง Overlay) แล้ววาง instance ใน `Main.unity` ด้วย patch script ซึ่งผูก `_ui` ให้ทุกโหมดและ `_manager` ให้ `LoadingOverlay`
- แก้ `MainSceneBuilder` ให้สร้างของเดียวกันได้ด้วย แต่ไม่ต้องรัน
- `SystemViewMode`: Esc เรียก `_ui.TryConsumeBack()` ก่อนทำอย่างอื่น และคลิกในโลกเช็ก `_ui.IsPointerOverUI`

### 6.3 ตัดออกจากรอบนี้

resize 8 จุด, จำตำแหน่งหน้าต่าง, เมนู Create Window, context menu กลาง ให้ทำเมื่อมีหน้าต่างแรกที่ต้องใช้ หน้าต่างของ Start มีขนาดคงที่ ต้องมีแค่ลาก, −, ×, focus

### 6.4 Widget ที่ต้องมี

ตาม component ใน FigCraft: `Button` (Primary, Secondary, Disabled, Busy), `Tab`, `Menu entry`, `Text field`, `Dropdown`, `Slider`, `Ship card`, `Currency`, แถวตาราง และ `Loading` (16/48/96) ใช้ `TMP_InputField`, `TMP_Dropdown`, `Slider` ของ Unity แล้วแต่งหน้าตา ไม่เขียนระบบเอง

- รายการที่กางออกของ Dropdown ยังไม่มีดีไซน์: ใช้พื้น `Field`, แถวแบบเดียวกับ context menu, แถวที่เลือกใช้ `Selection`
- ฟอนต์: ตอนนี้มีแค่ Regular ดีไซน์ใช้ Medium (500) และ SemiBold (600) ให้นำเข้า `BaiJamjuree-Medium.ttf` และ `BaiJamjuree-SemiBold.ttf` ที่ติดตั้งในเครื่องแล้ว
- โปรเจกต์ผสมสีแบบ linear สีโปร่งใสจึงสว่างกว่าใน FigCraft (ดูหมายเหตุที่ `FlightHudStyle.KeyFace`) ให้เทียบ `Selection` และพื้นแถบ loading กับภาพจริง

---

## 7. หน้า Start

ขนาดและข้อความทั้งหมดอยู่ใน `Design/UI/build/start.py` ภาพใน `Exports/Start/` **พื้นหลังโปร่งใส** ให้ดูบนพื้นดำ

### 7.1 `MainMenuMode`

- root `[MainMenu]` มีลูก `Content` เหมือนโหมดอื่น ใน Content มี **กล้องพื้นดำหนึ่งตัว** เพราะกล้องอื่นอยู่ใน Content ของโหมดที่ปิดไป
- `MainMenuInput` มีแค่ `Cancel` (Esc): ปิด modal ก่อน แล้วปิดหน้าต่างที่เปิดอยู่ ในเมนูไม่มีคำสั่งยานให้ชน จึงปิดหน้าต่างด้วย Esc ได้
- ลูกศรและ Enter ใช้ navigation ของ EventSystem รายการแรกถูกเลือกไว้ตอนเปิด
- หน้าต่างยิง event แล้ว `MainMenuMode` เป็นคนเรียก `GameModeManager`

### 7.2 รายการหน้า

| หน้า | คลาส | สิ่งที่ต้องทำ |
|---|---|---|
| Start/0 | `LoadingOverlay` (Boot) | ดู 4.5 |
| Start/1 | `MainMenuPage` | Continue (มีชื่อที่ที่จะตื่น), New game, Load game, Settings, Quit · เลขเวอร์ชันจาก `Application.version` · รูปยานของ save ล่าสุดอยู่ด้านขวา และซ่อนเมื่อมีหน้าต่างเปิด · Quit ปิดทันที |
| Start/2 | หน้าเดียวกัน | ไม่มี save: ไม่แสดง Continue, Load game และรูปยาน |
| Start/3 | `NewGameWindow` (1052) | ชื่อ pilot + ยาน 3 ลำ + สถานีเริ่ม + 40 เครดิต · Start กดไม่ได้จนมีชื่อ |
| Start/4 | `LoadGameWindow` (860×360) | ตาราง เรียงจากบันทึกล่าสุด, เลือกแถวแรกไว้, ดับเบิลคลิก = Load |
| Start/5 | `ConfirmModal` (อยู่ใน UI ใช้ซ้ำได้) | "Delete {pilot}?" / "This can't be undone." / Keep, Delete · ลบ save สุดท้ายแล้วปิดหน้าต่างและกลับเป็น Start/2 |
| Start/6–10 | `SettingsWindow` (820×400, อยู่ใน UI เพราะใช้ในเกมด้วย) | หัวข้อ 7.4 |
| Start/11 | `LoadingOverlay` (Progress) | title = สถานี, subtitle = ระบบ ถ้าไม่มีสถานีให้ title = ระบบและเว้น subtitle |
| Start/12 | ตัวอย่างการใช้ไอคอน | ไม่ใช่หน้าจอ |

- ชื่อ pilot: ตัดช่องว่างหัวท้าย, 1–24 ตัวอักษร ชื่อซ้ำได้ เพราะไฟล์ save ใช้ id ไม่ใช้ชื่อ ให้ลองพิมพ์ภาษาไทยด้วย
- wordmark ส่งออกจาก FigCraft เป็น PNG ขาวภาพเดียว

### 7.3 รายการยาน (เปลี่ยน 2026-12-07: ใช้ `Item.json` ไม่สร้าง `ShipCatalog`)

New game แสดง `ShipItem` จาก `Item.json` (`ItemDatabase.Items.OfType<ShipItem>()`) และเขียน **id ของไอเทม** (`SHIP_S01`) ลง `Loadout.ShipId` · โหลด prefab ด้วย `ShipItem.Prefab` ผ่าน `AssetScope` (ตอนนี้ address จริงคือ `Ships/<ชื่อ prefab>.prefab` ตรงกับช่องนั้น)

- id ถูกเขียนลง save ตั้งแล้วห้ามเปลี่ยน
- ตัวเลขบนการ์ดอ่านจาก prefab: ช่องแรก (300 m/s) คือ **`Stats.MaxSpeed`** ไม่ใช่ `CruiseSpeed` (20,000) แม้ property ใน FigCraft ชื่อ Cruise ช่องที่สองคือ `Stats.WarpSpeed`
- รูป: คัดลอก `Design/UI/Renders/Ship_{Lantern,Mule,Sparrow}_crop.png` ไปไว้กับเมนู ใช้ภาพนี้ในเมนูด้วย ไม่ต้องมีกล้อง 3D

### 7.4 Settings

`GameSettings` (ข้อมูล) และ `SettingsStore` (อ่าน, เขียน, event `Changed`) อยู่ใน Core เก็บที่ `persistentDataPath/settings.json` ด้วยตัวเขียนไฟล์เดียวกับ save มีผลทันทีที่เลือก ไม่มีปุ่ม Apply ไฟล์เสียให้ใช้ค่าเริ่มต้น

| หน้า | ค่า | หมายเหตุ |
|---|---|---|
| Display | Window, Resolution, Quality, VSync, Frame limit | Resolution จาก `Screen.resolutions` (ตัดที่ซ้ำ) · Frame limit ไม่มีผลเมื่อ VSync เปิด ให้เป็น Disabled · ใน Editor เปลี่ยนความละเอียดไม่ได้ ต้องลองใน build |
| Quality | Low, Medium, High | โปรเจกต์มีแค่ `Mobile` กับ `PC` ให้ **High = `PC` เดิมโดยไม่แก้ค่า** และเพิ่ม `Low`, `Medium` จากสำเนา URP asset ของ PC ที่ลด render scale และเงา |
| Audio | Master, Music, Effects, Interface | ทำครบตามดีไซน์และเก็บค่าทั้งสี่ · Master ใช้ `AudioListener.volume` · อีกสามตัวยังไม่มีผล เพราะเกมยังไม่มีเสียงและ mixer (คำถาม 5) |
| Interface | Ship readout, Size 90–150% | Readout ต่อกับ `MoveOrderHud.SetPinned` · Size หาร reference resolution ของ CanvasScaler ทั้ง `[UI]` และ HUD ที่ 150% หน้าต่างกว้าง 1052 จะล้นจอ ต้องเลื่อนกลับเข้าจอเสมอ · `MapCanvas` ใน `Main.unity` ยังใช้ 800×600 รอบนี้ให้ข้าม canvas นี้ |
| Controls | ปุ่มของ `SystemViewInput` | ขั้นแยก ดูด้านล่าง |

**ในเกม:** เปิดจาก Game menu (7.5) แทนแผงเดิม ลบ `ToggleSettings`, `IsSettingsOpen` และแผงใน `FlightHud.prefab` แต่ต้องคงพฤติกรรมเดิมที่ยานไม่รับคำสั่งขณะเปิดแผง

**Controls (ST-9):**
- UI อ้าง SystemView ไม่ได้ ให้ Core มี `InputBindings` แต่ละโหมดลงทะเบียน action พร้อมชื่อที่แสดงตอน `Initialize` แล้ว Settings อ่านรายการจากตรงนั้น
- **ห้ามใช้ `SaveBindingOverridesAsJson`** มันจับคู่ด้วย binding id แต่ map ของเราสร้างในโค้ด id จึงสุ่มใหม่ทุกครั้งที่เปิดเกม ให้เก็บ `"map/action/ลำดับ binding" → path` แล้วใช้ `ApplyBindingOverride(index, path)`
- เปลี่ยนปุ่มด้วย `PerformInteractiveRebinding` ปิด action ก่อน และ `Dispose` ทุกครั้ง Esc ยกเลิก
- ปุ่มซ้ำ: แสดง "is already Warp" (Coral) กับ Cancel / Swap keys
- `KeyHint` ใน HUD ตอนนี้ใส่ตัวอักษรตรง ๆ ต้องเปลี่ยนให้อ่านจาก binding ไม่งั้น HUD จะบอกปุ่มเก่า

### 7.5 Game menu: Esc ระหว่างเล่น (ผู้ใช้สั่ง 2026-12-07)

ดีไซน์: `Exports/Windows/Windows_Game menu.png` และ `..., saved.png` (โค้ด `game_menu()` ใน `Design/UI/build/windows2.py`) หน้าต่าง 320 กลางจอ ใช้ `Menu entry` เดียวกับหน้าแรก

| รายการ | กดแล้ว |
|---|---|
| Resume | ปิดเมนู เหมือนกด Esc หรือ × |
| Save game | `SaveGame()` ทับไฟล์ของ pilot คนนี้ เมนูยังเปิดอยู่ ข้อความขวาคือเวลาที่บันทึกล่าสุด กดแล้วเป็น `Saved` ถ้าเขียนไม่ได้เป็น `Can't save` สี Coral |
| Settings | เปิด `SettingsWindow` ทับเมนู ปิดแล้วกลับมาที่เมนู |
| Main menu | `ReturnToMenu()` บันทึกก่อน ไม่ถามยืนยัน |
| Quit | `Quit()` บันทึกก่อน ไม่ถามยืนยัน |

**ลำดับ Esc** กดหนึ่งครั้งทำข้อแรกที่ตรง:
1. context menu หรือ modal → ปิด
2. กำลังวางคำสั่งบินหรือวงโคจร → ยกเลิก
3. วัตถุที่เลือกหรือแผงข้างวัตถุ (`FlightContextHud.Cancel`) → ปิด
4. window ที่ focus → ปิด ทีละใบ (รวม Settings และ Game menu)
5. ไม่เหลืออะไร → เปิด Game menu

- ตอนดูระบบอื่นจากแผนที่ (preview) Esc ยังกลับแผนที่เหมือนเดิม ในแผนที่ ตอนนี้ Esc ผูกกับ `CloseMap` (กลับไปบิน) อยู่แล้ว ให้แยก Esc เป็น `Cancel` ใน `GalaxyMapInput` ที่ทำข้อ 1, 4, 5
- ระหว่าง warp ตอนนี้ Esc ไม่ทำอะไร (ยกเลิก warp ใช้ G) ให้เปิดเมนูได้
- **เกมหยุด** ขณะเมนูหรือ Settings ที่เปิดจากเมนูเปิดอยู่: `Time.timeScale = 0` และโหมดไม่อ่านปุ่มอื่นนอกจาก Esc ต้องคืนเป็น 1 ทุกทางออก รวมตอนกลับ Main menu
- ทำ `GameMenuPresenter` หนึ่งตัวใน `[UI]` (ถือ `_ui` และ `_manager`) รับ event จากหน้าต่าง คุมการหยุดเกม และให้ทั้งสองโหมดเรียก `Open()` จะได้ไม่เขียนซ้ำสองที่
- `SystemViewMode` รับ event `Saving` แล้วเขียนตำแหน่งยานลง session ใช้ได้แม้เปิดเมนูจากแผนที่ เพราะยานยังอยู่
- ทางลัด dev (`IsPersistent = false`): Save game เป็น Disabled

---

## 8. Data และ Save

ขั้นนี้คือส่วนเล็กที่สุดของ `SYS-0.1` และ `SYS-0.4` ที่หน้า Start ต้องใช้ ใช้ชื่อคลาสตาม tasks.md เพื่อให้ระบบอื่นต่อได้

### 8.1 โครงข้อมูล (`Data/Scripts/Session/`)

```csharp
public sealed class PlayerSaveState
{
    public int SaveVersion;             // 1
    public string SaveId;               // Guid "N", also the file name
    public string LastSavedUtcIso;      // InvariantCulture, "o"
    public double PlayedSeconds;
    public PlayerRuntimeData Player;
    // later: World (section 10)
}

public sealed class PlayerRuntimeData
{
    public PilotProfile Profile;        // PilotName
    public PlayerWallet Wallet;         // Credits (int)
    public ShipLoadoutData Loadout;     // ShipId = item id in Item.json (SHIP_S01)
    public NavRouteState Route;         // CurrentGalaxyIndex, CurrentStationKey, ShipPosition, ShipRotation
}
```

(ย่อเพื่อให้อ่านง่าย ของจริง 1 ไฟล์ = 1 type และใช้ property ตาม CodingStandards)

- ใส่เฉพาะ field ที่ใช้ตอนนี้ ระบบใหม่เพิ่ม field หรือ section ของตัวเอง save เก่าที่ไม่มี field นั้นจะได้ค่าเริ่มต้น จึงไม่ต้องขึ้น `SaveVersion` ให้ขึ้นเฉพาะเมื่อเปลี่ยนชื่อ ลบ หรือเปลี่ยนความหมายของ field
- GDD/04 เขียน save แบบแบนชั้นเดียว ที่นี่แบ่งเป็น section เพื่อให้แต่ละระบบดูแลส่วนของตัวเอง
- เก็บ id และตัวเลข ไม่เก็บชื่อระบบหรือค่าที่คำนวณใหม่ได้จาก `galaxies.json`
- **ข้อเสนอ (2026-12-07 ยังไม่ยืนยัน):** กาแล็กซีโหลดตอนเข้าเกมแล้ว เมนูจึงอ่านชื่อจาก database ไม่ได้ ให้ save จำ **ป้ายสถานที่** (ชื่อสถานีและระบบ) ไว้แสดงใน Continue / Load / หน้า loading เขียนใหม่ทุกครั้งที่ save โดย id ยังเป็นความจริง และเก็บ **id ของแม่แบบกาแล็กซี** (ภายหลังอาจเป็น seed) เพื่อไม่ให้ save เก่าพังถ้ามีการสร้างแผนที่ต่อ save
- `ShipPosition` เป็น `double[3]` หน่วยเมตรในระบบดาว (ค่าจาก `SystemSpace.ToSystem`) และ `ShipRotation` เป็น `float[4]` ทั้งคู่เป็น null ได้ ไม่ใช้ `double3` เพราะ Data ไม่อ้าง package อื่น ค่าที่อ่านมาต้องมีจำนวนครบและไม่เป็น NaN/Infinity ไม่งั้นให้ถือเป็น null
- `GameSessionState` (Core) ถือ `PlayerSaveState` ที่เล่นอยู่ และนับ `PlayedSeconds` เฉพาะตอนอยู่ในเกม

### 8.2 `SavePersistenceService` (`Core/Scripts/Save/`)

```csharp
public SavePersistenceService(string folder);               // tests pass a temp folder
public IReadOnlyList<PlayerSaveState> LoadAll();            // newest first, skips unreadable files
public void Save(PlayerSaveState state);
public void Delete(string saveId);
```

- ที่เก็บ: `persistentDataPath/Saves/<SaveId>.json` หนึ่งไฟล์ต่อ pilot
- เขียนแบบไม่พังกลางทาง: เขียน `.tmp` → `File.Replace(tmp, target, bak)` ครั้งแรกยังไม่มี target ให้ใช้ `File.Move`
- อ่าน: ไฟล์หลักเสียให้ลอง `.bak` ถ้าเสียทั้งคู่หรือ `SaveVersion` ใหม่กว่าเกม ให้ข้ามและ `LogWarning` **ห้ามลบไฟล์**
- ตรวจค่าหลังอ่าน: index ระบบต้องมีจริง, ยานต้องอยู่ใน catalog, คีย์สถานีต้องหาเจอ ไม่งั้นเหลือแค่ระบบ ส่วนที่ต้องใช้ catalog ตรวจใน `MainMenuMode` เพราะ Core ไม่รู้จัก Ships
- `Delete` ลบทั้ง `.json`, `.bak`, `.tmp` และรับเฉพาะ id ที่เป็น Guid
- เขียนแบบ sync บน main thread ไฟล์ตอนนี้ไม่ถึง 1 KB ย้ายไป background เมื่อวัดแล้วเกิน 5 ms

### 8.3 บันทึกเมื่อไหร่

| ตอนนี้ | เมื่อระบบนั้นเสร็จ (tasks 0.4.3) |
|---|---|
| สร้าง pilot ใหม่, **Save game ในเมนู**, `ReturnToMenu`, ปิดเกม (`OnApplicationQuit`) | เทียบท่า, ซื้อขาย, jump, ปลด charter |

- เก็บตำแหน่งยานในระบบด้วย ผู้เล่นที่กด Save กลางอวกาศต้องกลับมาที่เดิม ไม่เก็บความเร็ว, warp และคำสั่งที่ค้าง โหลดแล้วยานหยุดนิ่ง
- ป้ายสถานที่ (Continue, Load, loading): เทียบท่าอยู่ใช้ชื่อสถานี กลางอวกาศใช้ชื่อระบบ เมื่อยานออกจากจุดเริ่มให้ล้าง `CurrentStationKey` ตอนบันทึก ถ้าห่างสถานีเกิน 10 km
- session ที่ `IsPersistent = false` (ทางลัด dev) ไม่เขียนไฟล์
- ป้าย "Saving" ยังไม่มีตำแหน่งในดีไซน์ ทำพร้อมระบบเทียบท่า

---

## 9. ลำดับงาน

ทุกขั้น: ทำตาม protocol ใน tasks.md, recompile ผ่าน, EditMode ผ่านทั้งหมด, Play `Main.unity` ไม่มี error แล้วบอกผู้ใช้เป็นขั้นตอนทดสอบสั้น ๆ มีเลขข้อ พร้อมสิ่งที่ต้องตอบกลับ

| ขั้น | งาน | ต้องมีก่อน | Test | เสร็จเมื่อ |
|---|---|---|---|---|
| **ST-1** | `LoadingService`, `LoadStep`, `LoadRequest` และ boot แบบแบ่งขั้นใน `GameModeManager` (ยังเริ่มที่ SystemView) | – | progress ตามน้ำหนักและไม่ถอย, เรียกซ้อนถูกปฏิเสธ, step พังแล้วคืน false และเปิดจอคืน, เวลาขั้นต่ำ, delta ใหญ่ไม่ข้าม fade | เกมเริ่มและสลับ M/F ได้เหมือนเดิม |
| **ST-2** | UI.2, UI.3, UI.4 + `PageUI` + `UIRoot.prefab` + patch `Main.unity` | – | ตาม Handoff + เปิด page ใหม่แล้ว page เดิมปิด | `[UI]` อยู่ในฉาก, ค่าที่ปรับมือใน `Main.unity` ไม่เปลี่ยน (เทียบไฟล์ก่อนและหลัง), Esc และคลิกทำงานเหมือนเดิม |
| **ST-3** | `LoadingOverlay`, `LoadingPulse`, sprite | ST-1, 2 | pulse ที่ 0, 0.6, 1.2, 1.5 วินาที | เปิดเกมเห็นโลโก้กับไอคอนตั้งแต่เฟรมแรก แล้ว fade เข้าเกม |
| **ST-4** | ข้อมูล session, `SavePersistenceService`, `GameSessionState`, ย้ายตำแหน่งผู้เล่นออกจาก `_startGalaxyIndex` | ST-1 | เขียนแล้วอ่านได้เท่าเดิม, เขียนครั้งแรกและครั้งที่สอง, ไฟล์หลักเสียใช้ `.bak`, เวอร์ชันใหม่กว่าถูกข้ามและไฟล์ยังอยู่, ลบแล้วไม่เหลือไฟล์, id ที่ไม่ใช่ Guid ถูกปฏิเสธ | ทางลัด dev เล่นได้และไม่สร้างไฟล์ |
| **ST-5** | หน้าต่าง (ลาก, −, ×, focus), `ConfirmModal`, widget, ฟอนต์ | ST-2 | – | หน้าต่างทดสอบทำงานครบ แล้วลบออก |
| **ST-6** | `AstralDeep.MainMenu`, `MainMenuPage`, `NewGameWindow`, รายการยานจาก `Item.json` (7.3), แก้ยานและจุดเกิดใน `SystemViewMode` ท้ายขั้นตั้ง `_startMode` เป็น MainMenu ใน `Main.unity` | ST-3, 4, 5 | หาสถานีจากคีย์, กฎสถานีเริ่ม, ชื่อ pilot | New game ได้ทั้ง 3 ลำ, ปิดแล้วเปิดใหม่ Continue ได้ยานและที่เดิม, เริ่ม pilot อีกคนแล้วไม่ได้ยานของคนก่อน |
| **ST-7** | `LoadGameWindow` และลบ save | ST-6 | รูปแบบเวลาเล่นและวันที่ | โหลดและลบได้, ลบหมดแล้วเป็น Start/2 |
| **ST-8** | `GameSettings`, `SettingsWindow` (Display, Audio, Interface) แทนแผงเดิม และ Game menu (7.5) | ST-6 | ค่าไปกลับไฟล์, ไฟล์เสียใช้ค่าเริ่มต้น, ลำดับ Esc, ตำแหน่งยานไปกลับไฟล์ | ค่าอยู่หลังปิดเกม ใช้ได้ทั้งในเมนูและตอนบิน, กด Esc ได้ตามลำดับ, Save กลางอวกาศแล้วกลับ Main menu กด Continue ได้ยานที่จุดเดิม, เกมเดินต่อหลังปิดเมนู |
| **ST-9** | Controls | ST-8 | override อยู่รอดเมื่อสร้าง map ใหม่, ปุ่มซ้ำ, สลับปุ่ม, reset | เปลี่ยน Warp เป็นปุ่มอื่นแล้ว HUD แสดงปุ่มใหม่ |

- ST-1 และ ST-2 ไม่ขึ้นต่อกัน แต่ทำทีละขั้น เพราะทั้งคู่แตะการเริ่มเกม
- หลัง ST-6 การกด Play จะเข้าเมนูก่อน อยากเข้าการบินทันทีให้ตั้ง `[Core]` → Start Mode = SystemView
- จบแต่ละขั้นให้แก้ Architecture.md ให้ตรง โดยเฉพาะ §4 (ลำดับเริ่มเกม)
- ST-4 ทำบางส่วนของ `0.1.1`, `0.1.2`, `0.4.1`, `0.4.2` ให้จดใน tasks.md ว่าทำส่วนไหนแล้ว อย่าปิดทั้งข้อ
- `Tests.EditMode` ตั้ง `overrideReferences` ไว้ จึงใช้ Newtonsoft ตรง ๆ ไม่ได้ ให้ test ผ่าน API ของ service

---

## 10. โลกที่เดินเอง: คุยกันทีหลัง

**ยังไม่ต้องทำและยังไม่ต้องออกแบบในงานนี้** งานนี้เตรียมไว้แค่ save ที่เพิ่ม section `World` ได้โดยไฟล์เก่าไม่พัง

GDD/05 §2–3 มีแนวทางเดิมแล้ว: ระบบที่ผู้เล่นอยู่คิดทุกเฟรม, ระบบใกล้เคียงคิดช้า ๆ เป็นตัวเลขอย่างเดียว, ที่เหลือไม่คิดจนกว่าผู้เล่นจะดู แล้วคำนวณย้อนจากเวลาที่ผ่านไป แนวนี้เหมาะกับค่าที่ค่อย ๆ เปลี่ยน เช่นราคา แต่ยังไม่ตอบเรื่อง encounter ที่ต้องดำเนินไปเองตอนผู้เล่นไม่อยู่

คำถามสำหรับรอบคุย:

1. ตัวเลขไหนต้องเดินตอนผู้เล่นไม่อยู่ ราคา, แร่, กองโจร, สงคราม, คนในสถานี เลือก 3 อย่างแรกที่ผู้เล่นจะรู้สึกได้
2. encounter หนึ่งอันมีชีวิตยังไง เกิด → ลาม → จบเองได้ไหมถ้าผู้เล่นไม่ไป จบแล้วทิ้งอะไรไว้
3. ผู้เล่นรู้ข่าวจากระบบที่ไม่อยู่ได้ทางไหน
4. เวลาโลกเดินตามเวลาเล่น, จำนวน jump หรือทั้งคู่ (GDD มีทั้งสองตัว)
5. ปิดเกมแล้วโลกหยุดไหม
6. ระบบหนึ่งส่งผลถึงระบบข้าง ๆ ได้ไหม ถ้าได้ การคำนวณย้อนทีละระบบจะไม่พอ ข้อนี้กระทบโครงสร้างมากที่สุด
7. โหลด save เดิมซ้ำแล้วต้องได้เหตุการณ์เดิมไหม

---

## 11. รอผู้ใช้ตัดสินใจ

ไม่มีข้อไหนขวาง ST-1 ถึง ST-5 ถ้ายังไม่ได้คำตอบให้ใช้ค่าในคอลัมน์ขวา

| # | คำถาม | ต้องตอบก่อน | ระหว่างรอใช้ |
|---|---|---|---|
| 1 | ~~ตอนบินอยู่ กลับ Main menu ทางไหน~~ **ตอบแล้ว: Game menu ที่เปิดด้วย Esc** (7.5) | – | ก่อนถึง ST-8 ออกเกมด้วย Alt+F4 ซึ่งบันทึกให้ |
| 2 | ชื่อบริษัทใน Player Settings ยังเป็น `DefaultCompany` และเป็นส่วนหนึ่งของที่อยู่ไฟล์ save เปลี่ยนทีหลังแล้ว save เก่าจะหาไม่เจอ | ST-4 | `DefaultCompany` เดิม และบอกผู้ใช้ก่อนมี save จริง |
| 3 | GDD ใช้ GBZB-575 กับ Lantern Dock แต่ข้อมูลเกมไม่มี จะใส่ชื่อเหล่านี้ลง `galaxies.json` หรือแก้ GDD | ST-6 | ชื่อจากข้อมูลจริง |
| 4 | หน้าแจ้งเมื่อโหลดไม่สำเร็จหรือ save เสีย ยังไม่มีดีไซน์ | – | กลับเมนูและเขียนลง log |
| 5 | แถบเสียง Music, Effects, Interface ยังไม่มีผลจนกว่าเกมจะมีเสียง จะแสดงไว้เลยหรือซ่อนก่อน | ST-8 | แสดงครบตามดีไซน์ |
| 6 | กด Play ใน Editor แล้วเข้าเมนูก่อน หรือเข้าการบินทันทีเหมือนเดิม | ST-6 | เข้าเมนู สลับกลับได้ที่ `[Core]` → Start Mode |
