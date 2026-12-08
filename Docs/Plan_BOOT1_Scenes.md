# BOOT-1 แยกฉาก Boot / MainMenu / Game: Implementation Plan

> **For agentic workers:** ใช้ superpowers:executing-plans ทำทีละ task ตามช่อง `- [ ]`

**Goal:** เกมเริ่มจาก `Boot` โหลด `MainMenu` หรือ `Game` ซ้อนเข้ามาผ่านหน้า loading โดย `[Core]`, `[UI]`, `[Overlay]` อยู่ตลอด

**Architecture:** `GameModeManager` เป็นคนเปิดปิดฉากเนื้อหาผ่าน `LoadingService` และยก event ให้ฝั่ง UI ผูก `UIRoot` เข้าโหมด `Core` ไม่รู้จัก UI

**Tech Stack:** Unity 6000.4.8f1, URP, Input System, NUnit EditMode, `unity` CLI

**Spec:** `Docs/Implement_ScenesAndAssets.md` §5, §6, §8

## Global Constraints

- ห้าม singleton, static ที่เปลี่ยนค่าได้, `DontDestroyOnLoad`, `GameObject.Find`
- `Core` ห้ามอ้าง `UI` · `GalaxyMap` กับ `SystemView` ห้ามอ้างกัน
- ห้ามเขียนไฟล์ใน `Model/Ship/Materials` · ห้ามเขียนทับไฟล์ `.figcraft`
- ค่าที่ผู้ใช้ปรับในฉากต้องไม่เปลี่ยน
- หนึ่ง type ต่อไฟล์, `#region` ตามลำดับ, public มี `/// <summary>` หนึ่งบรรทัด
- โปรเจกต์ไม่ใช่ git repo จึงไม่มีขั้น commit สำรองไฟล์ที่จะแก้ไว้ใน scratchpad
- ก่อนเริ่ม: ลง `BOOT-1` เป็น `[/]` ใน `tasks.md` · ทุก task จบด้วย recompile ผ่านและ EditMode ผ่านทั้งหมด

## Review Focus

1. กด Play จาก `Game` ที่เปิดอยู่ใน Editor: ต้องเล่นได้เหมือนกดจาก `Boot` (Task 5)
2. สั่งเปลี่ยนฉากซ้ำขณะกำลังโหลด: ครั้งที่สองถูกปฏิเสธ ฉากไม่ซ้อนกันสองชุด (Task 2)
3. ออกจาก `Game` ขณะเมนู Esc เปิดอยู่: เวลาต้องกลับมาเดิน หน้าต่างต้องปิด (Task 5)
4. เปิดฉากที่ไม่อยู่ใน Build Settings: ค้างหน้า loading พร้อม error ที่บอกชื่อฉาก (Task 2)
5. เปลี่ยน palette หลังปิด `Game`: ไม่มี error (Task 5)
6. เข้า `Game` รอบที่สอง: อ่านกาแล็กซีใหม่ได้ และมี marker บนแผนที่ชุดเดียว (Task 5)

---

### Task 0: เก็บค่าก่อนแก้

**Files:** scratchpad เท่านั้น

- [ ] สำรอง `Scenes/Main.unity`, `UI/Prefabs/UIRoot.prefab`
- [ ] เขียน eval script `dump.cs`: ทุก component ของทุก root ในฉากที่โหลดอยู่ พิมพ์ `<path>/<Type>.<property>=<value>` (reference พิมพ์ชื่อ asset หรือ path ของ object) เก็บเป็น `before.txt`
- [ ] Play `Main.unity` จับภาพ Game view หลังหน้า loading หาย เป็น `before.png`

### Task 1: ลบ `MainSceneBuilder`

**Files:**
- Delete: `Editor/MainSceneBuilder.cs`, `Editor/UI/UIRootSetup.cs` (+ `.meta`)
- Create: `Editor/FlightHudPreviewMenu.cs`
- Modify: `Editor/UI/LoadingOverlayBuilder.cs` (สร้าง prefab อย่างเดียว ไม่ซ้อนเข้า `UIRoot.prefab`)

**Produces:** `LoadingOverlayBuilder.Build()` สร้าง `UI/Prefabs/Loading/LoadingOverlay.prefab` ถ้ายังไม่มี

- [ ] ย้ายเมนู `Astral Deep/Preview Flight HUD Targets` (ทั้งคู่ รวม validate) ไป `FlightHudPreviewMenu` โดยหา `SystemViewMode` จาก root ของ active scene เหมือนเดิม
- [ ] grep `MainSceneBuilder|UIRootSetup` ในไฟล์ `.cs` ต้องไม่เหลือผู้ใช้ แล้วลบสองไฟล์ (asset ที่ builder เคยสร้างยังอยู่ครบ ไม่ลบ)
- [ ] recompile + test ผ่าน

### Task 2: `Core` เปิดปิดฉาก

**Files:**
- Create: `Core/Scripts/ContentScene.cs`, `Core/Scripts/EditorBootLoader.cs`
- Modify: `Core/Scripts/GameModeManager.cs`, `Core/Scripts/Loading/LoadRequest.cs`, `LoadingService.cs`
- Test: `Tests/EditMode/LoadingServiceTests.cs`

**Produces:**
```csharp
public enum ContentScene { MainMenu, Game }           // ชื่อฉาก = ชื่อค่า
public bool LoadRequest.KeepsCoverOnFailure { get; set; }
// GameModeManager
public event Action<Scene> SceneLoaded;               // หลังโหลดและ SetActiveScene ก่อน Initialize โหมด
public ContentScene? CurrentScene { get; }
public Task<bool> OpenSceneAsync(ContentScene scene, ModeContext context);
```

- [ ] เทสต์ `A_failing_transition_stays_covered`: request แบบ `Progress`, `KeepsCoverOnFailure = true`, step โยน `InvalidOperationException("boom")` → `LogAssert.Expect`, ผลเป็น `false`, `Cover == 1`, `IsLoading == true` · รันให้เห็นว่าไม่ผ่าน
- [ ] ทำ `KeepsCoverOnFailure` ใน `LoadingService` (เงื่อนไขเดียวกับ `Boot`) · เทสต์ผ่าน
- [ ] `GameModeManager`: เพิ่ม `[SerializeField] ContentScene _startScene = ContentScene.Game` · `Awake` ไม่หาโหมดแล้ว · ลำดับของ `OpenSceneAsync` ตาม spec §5.2 ใช้ `LoadStep.RemoveScene` / `AddScene` · โหมดหาจาก `scene.GetRootGameObjects()` ด้วย `GetComponentsInChildren<IGameMode>(true)` แล้ว `Exit()` ทันที · reset `_current`, `_lastGalaxyIndex` เมื่อปิดฉาก · `KeepsCoverOnFailure = true`
- [ ] Boot **ไม่อ่านกาแล็กซี** มีแค่ขั้นเปิด `_startScene` · การเข้า `Game` ทำตามลำดับ: อ่าน `_galaxyJson.text` → parse ด้วย `LoadStep.Background` → add scene → `SceneLoaded` → หาโหมด → `Initialize` → `Enter` · ออกจาก `Game` ให้ `Database = null`
- [ ] ถ้ามีฉากเนื้อหาโหลดอยู่แล้ว (กด Play จาก `Game`) ใช้ฉากนั้น ไม่โหลดซ้ำ แต่ผ่านขั้นเดียวกัน (ยังต้องอ่านกาแล็กซี)
- [ ] `EditorBootLoader` (`#if UNITY_EDITOR`, `RuntimeInitializeOnLoadMethod(AfterSceneLoad)`): ถ้า active scene ชื่อ `Game` หรือ `MainMenu` และ `Boot` ยังไม่โหลด ให้ `LoadScene("Boot", Additive)`
- [ ] recompile + test ผ่าน (ยัง Play ไม่ได้จนจบ Task 5)

### Task 3: ส่ง `[UI]` เข้าโหมด และกัน input ตอนโหลด

**Files:**
- Create: `UI/Scripts/Core/IUIConsumer.cs`, `UI/Scripts/Core/UISceneBinder.cs`
- Modify: `GalaxyMap/Scripts/GalaxyMapMode.cs`, `SystemView/Scripts/SystemViewMode.cs`
- Test: `Tests/EditMode/UI/UISceneBinderTests.cs`

**Produces:**
```csharp
public interface IUIConsumer { void Bind(UIRoot ui); }
// UISceneBinder: [SerializeField] GameModeManager _manager; [SerializeField] UIRoot _ui;
public static void Bind(IEnumerable<GameObject> roots, UIRoot ui);   // รวม object ที่ปิดอยู่
```

- [ ] เทสต์ `Every_consumer_under_the_roots_gets_the_ui`: root สองอัน มี consumer ปลอมหนึ่งตัวที่ลูกซึ่ง inactive → ได้ `ui` ทั้งคู่ (class ปลอมซ้อนใน static class เหมือน `TestViews`) · ไม่ผ่าน → implement → ผ่าน
- [ ] `UISceneBinder` subscribe `SceneLoaded` ใน `OnEnable` ยกเลิกใน `OnDisable`
- [ ] โหมดทั้งสอง implement `IUIConsumer` และเปลี่ยน `_ui` เป็น field ธรรมดา (ไม่ serialize)
- [ ] `Update` ของทั้งสองโหมด return เมื่อ `_manager.Loading.IsLoading` · `SystemViewMode.LateUpdate` ส่ง camera input เป็น default ช่วงนั้น

### Task 4: `[Overlay]`

**Files:**
- Create: `UI/Scripts/Core/OverlayHost.cs`
- Modify: `UI/Scripts/Core/UIRoot.cs`
- Test: `Tests/EditMode/UI/OverlayHostTests.cs`

**Produces:**
```csharp
public sealed class OverlayHost : MonoBehaviour, IPaletteSource
{
    // [SerializeField] UIRoot _ui; [SerializeField] RectTransform _content; [SerializeField] Transform _alwaysOnTop;
    public IDisposable Show(GameObject prefab, int priority);   // priority มาก = อยู่บน
    public bool Contains(Transform target);
}
// UIRoot: ลบ OverlayLayer / _overlayLayer, เพิ่ม [SerializeField] OverlayHost _overlay
```

- [ ] เทสต์ `Higher_priority_is_drawn_above_and_loading_stays_on_top`: `Show` ด้วย 1, 5, 3 → sibling เรียง 1, 3, 5, แล้ว `_alwaysOnTop` · เทสต์ `Dispose_removes_only_its_own_overlay_and_is_safe_twice`
- [ ] implement · palette: apply ให้ของที่ `Show` และฟัง `UIRoot.PaletteChanged` (subscribe/unsubscribe ใน `OnEnable`/`OnDisable`)
- [ ] `UIRoot.IsPointerOverUI` นับ hit ที่อยู่ใต้ `_overlay` ด้วย
- [ ] recompile + test ผ่าน

### Task 5: ย้ายฉากและตรวจใน Play

**Files:**
- Create: `Scenes/Boot.unity`, `Scenes/Game.unity`, `Scenes/MainMenu.unity` (ผ่าน eval script ใน scratchpad)
- Modify: `UI/Prefabs/UIRoot.prefab` (เอา `OverlayLayer` และ overlay ที่ซ้อนอยู่ออก), Build Settings

- [ ] `AssetDatabase.CopyAsset` `Main.unity` → `Game.unity` แล้วลบ root `[Core]`, `[UI]`, `EventSystem`
- [ ] `Boot.unity`: เปิด `Main.unity` แบบซ้อน ย้าย `[Core]`, `[UI]`, `EventSystem` ด้วย `MoveGameObjectToScene` แล้วปิด `Main` โดย**ไม่ save** · เพิ่ม `[Overlay]` (Canvas sorting 400, scaler 1920×1080 match 0.5, raycaster, `OverlayHost`, `LoadingOverlay` instance) และ `UISceneBinder` บน `[UI]` · ผูก reference ทั้งหมด
- [ ] `MainMenu.unity`: กล้องพื้นดำ + `AudioListener`
- [ ] Build Settings: `Boot`, `MainMenu`, `Game` (เอา `Main`, `SampleScene` ออกจากรายการ ไม่ลบไฟล์)
- [ ] dump `Boot` + `Game` เป็น `after.txt` เทียบกับ `before.txt`: ต่างได้เฉพาะ `_ui` ของโหมด, overlay ที่ย้าย, field ใหม่
- [ ] Play จาก `Boot`: จับ `after.png` เทียบ `before.png` (แสง, skybox, HUD เหมือนเดิม) · M, F, Esc menu, คลิกขวา marker ใช้ได้ · Console 0 error
- [ ] Play จาก `Game`: ได้ผลเดียวกัน
- [ ] eval: เปิด Esc menu → `OpenSceneAsync(MainMenu)` → `timeScale == 1`, หน้าต่างปิด, `Game` ถูกปิด → `SetPalette` ไม่มี error → `OpenSceneAsync(Game)` สองครั้งติดกัน (ครั้งที่สองคืน `false`) → เล่นได้, มี `Game` ฉากเดียว, จำนวน `GalaxyMarker` เท่ากับจำนวนระบบใน `Database` · ตอนอยู่ `MainMenu` `Database` เป็น null
- [ ] eval: ฉากที่ไม่มีใน Build Settings (เอา `MainMenu` ออกชั่วคราว) → ค้างหน้า loading, error มีชื่อฉาก → ใส่คืน

### Task 6: เอกสาร

- [ ] `Architecture.md` (§3 ฉากและโฟลเดอร์), `CodingStandards.md` §11, `CLAUDE.md` (Play ที่ `Scenes/Boot.unity`, ตัดคำสั่ง Build Main Scene), `tasks.md` §1.2, `UI_Agent_Handoff.md` กฎ 8 และคำสั่ง Build Main Scene, skill `astral-deep-ui` หัวข้อ "ส่งต่อเข้า Unity"
- [ ] อัปเดตความจำ `never-run-build-main-scene` เป็นกฎ "แก้ฉากด้วย patch script"
- [ ] `tasks.md`: `BOOT-1` เป็น `[x]` พร้อมเวลาและรายการไฟล์ + audit log
- [ ] ถามผู้ใช้ว่า `Game` ถูกต้องไหม ก่อนลบ `Main.unity`
