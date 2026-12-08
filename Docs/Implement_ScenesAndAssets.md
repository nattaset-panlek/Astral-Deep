# แผน: แยกฉาก Boot / MainMenu / Game, Overlay และการโหลดด้วย Addressables

สถานะ: **ผู้ใช้อนุมัติแล้ว** (2026-12-07) รวมการลบ `MainSceneBuilder`

## 1. ทำไม

- มีของที่ต้องอยู่ข้ามฉาก (Core, Overlay, UI) แต่ตอนนี้ทุกอย่างอยู่ใน `Main.unity` ฉากเดียว
- กำลังจะมีของที่โหลดตามต้องการ เช่น พาร์ทสถานีจาก StationForge ต้องจัดโครงและลำดับการโหลดก่อน
- ตอนนี้ยังจัดทัน: ยังไม่มี save, ยังไม่มี main menu

## 2. ขอบเขต

**ทำ**
- ฉาก `Boot`, `MainMenu`, `Game` และการเปลี่ยนฉากผ่านหน้า loading
- `[Overlay]` แยกจาก `[UI]` มี API ให้ส่ง overlay สำคัญขึ้นมา
- Addressables แบบไฟล์ในเครื่อง และ `AssetScope` ที่คืน (release) ให้เอง

**ยังไม่ทำ**
- โหลดจาก server, DLC, mod
- หน้า Main menu จริง (ST-6), save (ST-4)
- คิวจัดลำดับการโหลดระหว่างเล่น (ทำตอนมีสถานีให้โหลดจริง)
- หน้าแจ้งข้อผิดพลาดตอนโหลด (ยังไม่มีดีไซน์)

**ถือว่าล้มเหลวถ้า**
- ค่าที่ปรับไว้ใน `Main.unity` หายหรือเปลี่ยน
- ต้องใช้ singleton, static ที่เปลี่ยนค่าได้, `DontDestroyOnLoad` หรือ `GameObject.Find`
- ออกจากเกมแล้ว asset ที่โหลดผ่าน Addressables ยังค้าง

## 3. ข้อจำกัด

- กฎใน `CLAUDE.md` และ `CodingStandards.md` ยังใช้ทั้งหมด
- `Core` ห้ามอ้าง `UI` · `GalaxyMap` กับ `SystemView` ห้ามอ้างกัน
- ห้ามรัน Build Main Scene · ห้ามเขียนไฟล์ใน `Model/Ship/Materials`

## 4. ทางเลือกที่พิจารณา

| ทาง | ข้อดี | ข้อเสีย |
|---|---|---|
| **ก. Boot + MainMenu + Game** (ผู้ใช้เลือก) | ฉากชัด, ออกจากเกมแล้วสถานะเที่ยวบินหายไปพร้อมฉาก, M ยังสลับทันที | ต้องย้ายของจาก `Main.unity` |
| ข. ฉากต่อโหมด | แยกขาดที่สุด | ต้องเปิดค้างสองฉากเพื่อให้ M ทันที และต้องย้ายสถานะยานออกนอกฉาก |
| ค. ฉากเดียว + prefab | ย้ายน้อย | ไม่ได้ความชัดระดับฉาก ค่าแสงและ skybox ต้องจัดเอง |

## 5. ฉาก

```
Boot      (index 0, ไม่ถูกปิดเลย)
  [Core]      GameModeManager (Loading, asset scope; ข้อมูลกาแล็กซีมีเฉพาะตอนอยู่ในเกม)
  [UI]        UIRoot: Page / Window / Modal / Popup
  [Overlay]   OverlayHost + LoadingOverlay
  EventSystem

MainMenu  (โหลดซ้อน)  กล้องและพื้นหลังเมนู เนื้อหาจริงมาใน ST-6
Game      (โหลดซ้อน)  [GalaxyMap], [SystemView], Directional Light, Global Volume, skybox
```

- เปิดพร้อมกันได้แค่ `Boot` + ฉากเนื้อหาหนึ่งฉาก
- `Game` เป็น active scene ตอนเล่น เพราะ skybox และค่าแสงมาจาก active scene
- สลับแผนที่ (M) เกิดใน `Game` ไม่ผ่านหน้า loading เหมือนเดิม

### 5.1 ส่ง `[UI]` ข้ามฉาก

reference ข้าม object ในฉากปัจจุบันมี 4 จุด:

| จาก → ไป | หลังแยก |
|---|---|
| `GalaxyMapMode._ui` → `UIRoot` | **หลุด** ต้องส่งด้วยโค้ด |
| `SystemViewMode._ui` → `UIRoot` | **หลุด** ต้องส่งด้วยโค้ด |
| `SystemViewMode._sunLight` → Directional Light | อยู่ `Game` ด้วยกัน |
| `LoadingOverlay._manager` → `GameModeManager` | อยู่ `Boot` ด้วยกัน |

วิธีส่ง:
- `AstralDeep.UI` มี `IUIConsumer { void Bind(UIRoot ui); }` โหมดทั้งสอง implement และลบ field `_ui` ใน Inspector
- `UISceneBinder` (ใน `Boot`) ฟัง `GameModeManager.SceneLoaded` แล้วเรียก `Bind` ให้ทุก `IUIConsumer` ใน root ของฉากนั้น
- `Core` จึงไม่ต้องรู้จัก UI

### 5.2 ลำดับเปลี่ยนฉาก

`GameModeManager.OpenSceneAsync(ContentScene scene, ModeContext context)` รันผ่าน `LoadingService`:

1. ปิดจอด้วยหน้า loading
2. `Exit()` โหมดทั้งหมดแล้วลืมรายชื่อ
3. ปิดฉากเนื้อหาเดิม → `Dispose` scope ของฉาก → `Resources.UnloadUnusedAssets`
4. ถ้าจะเข้า `Game`: อ่าน `galaxies.json` แล้ว parse บน thread อื่น (ถ้าออกจาก `Game`: `Database = null`) → โหลดฉากใหม่แบบซ้อน → ตั้งเป็น active scene
5. ยก `SceneLoaded` (ผูก UI)
6. หาโหมดจาก root ของฉากใหม่ (แทน `FindObjectsByType`) → `Initialize`
7. โหมดที่ implement `ILoadsAssets { Task LoadAsync(AssetScope scope); }` โหลดของผ่าน scope ของฉาก
8. `Enter` โหมดเริ่ม (ฉากที่ไม่มีโหมด เช่น `MainMenu` ก่อน ST-6 ข้ามข้อนี้) → เปิดจอ

**ข้อมูลกาแล็กซีโหลดตอนเข้าเกม ไม่ใช่ตอนเปิดโปรแกรม** (ผู้ใช้อธิบาย 2026-12-07, `Architecture.md` §1.1) เมนูจึงห้ามพึ่ง `Database`

ถ้าขั้นไหนพลาด: log แล้วค้างที่หน้า loading (ฉากเดิมถูกปิดไปแล้ว ไม่มีอะไรให้กลับ) `LoadRequest` ต้องมีตัวเลือกให้ค้างจอเมื่อพลาด

ระหว่าง `Loading.IsLoading` โหมดไม่รับ input (ตอนนี้กด Esc ตอนเปิดเกมแล้วเมนูเปิดค้างหลังหน้า loading)

### 5.3 กด Play จากฉากไหนก็ได้

- กด Play ที่ `Boot`: โหลดฉากเริ่มตามค่าใน Inspector (`Game` จนกว่า ST-6 จะเสร็จ)
- กด Play ที่ `Game` หรือ `MainMenu`: โค้ดเฉพาะ Editor โหลด `Boot` ซ้อนเข้ามา แล้ว `GameModeManager` ใช้ฉากที่เปิดอยู่ ค่าที่ยังไม่ save จึงใช้ทดสอบได้
- ทางลัด dev เดิม (`_startMode`, `_startGalaxyIndex`) ยังใช้ได้
- โหมดห้ามใช้ service ใน `Awake` เพราะอาจตื่นก่อน `Boot`

### 5.4 เลิกฟัง event ของ `Boot`

`UIRoot`, `UIPalette` และ `GameModeManager` อยู่ยาวกว่าฉากเนื้อหา object ในฉากเนื้อหาที่ subscribe ของพวกนี้ **ต้อง unsubscribe ใน `OnDestroy`** ไม่อย่างนั้นพอปิดฉากจะเหลือ handler ชี้ object ที่ตายแล้ว
ตอนนี้ยังไม่มีจุดแบบนี้ใน `SystemView`, `GalaxyMap`, `UI/Hud` จึงเป็นกฎสำหรับโค้ดใหม่

`Sandbox.unity` ไม่ใช้ `[Core]` หรือ `[UI]` จึงไม่ถูกแตะ และกด Play ที่ฉากนี้ไม่โหลด `Boot`

## 6. Overlay

แยกออกจาก `UIRoot.prefab` เป็น `[Overlay]` มี canvas ของตัวเอง (sorting 400)

```csharp
public sealed class OverlayHost : MonoBehaviour, IPaletteSource
{
    // ตัวที่ priority สูงกว่าอยู่บน; Dispose = เอาออก
    public IDisposable Show(GameObject prefab, int priority);
}
```

- หน้า loading วางอยู่ในนั้นเลย (ต้องมีตั้งแต่เฟรมแรก) และอยู่บนสุดเสมอ
- ผู้เรียกถือ handle ไว้ `Dispose` เมื่อเลิกใช้ ไม่เปิดปิด GameObject ของคนอื่นเอง
- ของที่จะใช้ในอนาคต (ยืนยันออกเกม, แจ้งปัญหาสำคัญ) ยังไม่ทำ
- `UIRoot.IsPointerOverUI` ต้องนับ `[Overlay]` ด้วย และ `OverlayHost` รับสีจาก `UIRoot.PaletteChanged`
- ลบ `OverlayLayer` ออกจาก `UIRoot`

## 7. การโหลด asset

### 7.1 ลำดับความสำคัญ

| ชั้น | โหลดตอน | อยู่หลังหน้า loading | ตัวอย่าง | คืนเมื่อ |
|---|---|---|---|---|
| Boot | เปิดเกม | ใช่ | ของที่เมนูต้องใช้ | ปิดเกม |
| Scene | เข้าฉาก | ใช่ | ยานผู้เล่น | ปิดฉาก |
| On demand | ระหว่างเล่น | ไม่ | พาร์ทสถานีเมื่อบินเข้าใกล้ | บินออกไกล |

หน้า loading, ฟอนต์ และ `[UI]` ใช้ reference ตรง ไม่ผ่าน Addressables เพราะต้องมีก่อนทุกอย่าง ไม่เพิ่มของใหม่ใน `Resources/`

### 7.2 `AssetScope` (ใน `Core`)

```csharp
public sealed class AssetScope : IDisposable
{
    // key = address (string) หรือ AssetReference.RuntimeKey
    public Task<T> LoadAsync<T>(object key) where T : UnityEngine.Object;
    public AssetScope CreateChild();   // ปิดแม่แล้วลูกปิดด้วย
    public int Count { get; }          // ที่ยังถืออยู่ รวมลูก
    public void Dispose();             // คืนทั้งหมด เรียกซ้ำได้
}
```

กฎ:
- โหลดสำเร็จ → จดไว้ คืนตอน `Dispose`
- โหลดเสร็จหลัง scope ปิดแล้ว → คืนทันที แล้วโยน `OperationCanceledException`
- โหลดพลาด → คืน handle แล้วโยน exception
- สร้าง object ด้วย `Instantiate` ตามปกติ **ต้อง destroy object ก่อน** `Dispose` scope
- โค้ดอื่นห้าม**เรียก** `Addressables.*` หรือ `AssetReference.LoadAssetAsync` (ใช้ type เป็นคีย์ได้) มีเทสต์สแกนไฟล์ `.cs` บังคับ
- เบื้องหลังคือ `IAssetProvider` ตัวจริงใช้ Addressables ตัวปลอมใช้ในเทสต์

### 7.3 ตั้งค่า Addressables

- ลงแล้ว `com.unity.addressables` 5.0.0 (BOOT-2) · `Core` อ้าง `Unity.Addressables`, `Unity.ResourceManager` และ `SystemView` อ้าง `Unity.Addressables` (อัปเดตตาราง assembly ใน `Architecture.md` §3)
- ทุกกลุ่มเป็น Local · ตอนนี้มีกลุ่ม `Ships` กลุ่มเดียว (address `Ships/Ship_S01_Lantern`) · กลุ่ม Shared และ StationParts ค่อยสร้างเมื่อมีของใส่ (ถ้ายานหลายกลุ่มใช้ texture เดียวกันต้องทำ Shared ไม่งั้นถูกคัดลอกซ้ำ)
- ทุกการโหลดผ่าน `Core/Scripts/AssetLoading/` · `GameModeManager.HeldAssets` = จำนวนโหลดที่ยังไม่คืน (ต้องเป็น 0 เมื่ออยู่ `MainMenu`)
- ตอนพัฒนาใช้ Play Mode Script แบบ Asset Database ก่อน build ตัวเกมต้อง build คอนเทนต์ก่อน
- ผู้ใช้รายแรก: **ยานผู้เล่น** (`SystemViewMode._shipPrefab` เปลี่ยนเป็น `AssetReferenceGameObject` ใช้เป็นคีย์ แล้วโหลดผ่าน scope ใน `ILoadsAssets`) material ยานถูกดึงตามเป็น dependency ไม่มีการแก้ไฟล์ material
- พาร์ทสถานี: ใช้ address = part id แทนตาราง asset ในขั้น 4 ของ `Implement_StationAssembly.md`

## 8. ย้ายฉาก

1. สำรอง `Main.unity` และ dump ค่าที่ serialize ของทุก component
2. `Game.unity` = สำเนาของ `Main.unity` ด้วย `AssetDatabase.CopyAsset` (ได้ GUID ใหม่ เก็บ skybox, แสง, ค่าที่ปรับมือ) แล้วเอา `[Core]`, `[UI]`, `EventSystem` ออก
3. `Boot.unity` = ฉากใหม่ ย้าย `[Core]`, `[UI]`, `EventSystem` จากสำเนาอีกชุดด้วย `MoveGameObjectToScene`
4. จับภาพ Game view หลังเปิดเกมที่จุดเดียวกันก่อนและหลังย้าย (แสง ambient และ Volume ต้องเหมือนเดิม ค่าที่ dump ตรวจเรื่องนี้ไม่ได้ ฉากเดิมไม่มี lighting ที่ bake ไว้)
5. dump หลังย้ายแล้วเทียบ ต้องต่างแค่ `_ui` ที่ลบ, overlay ที่ย้าย และ `_shipPrefab` (BOOT-2)
6. Build Settings: `Boot`, `MainMenu`, `Game` เอา `SampleScene` ออกจากรายการ (ไม่ลบไฟล์)
7. `Main.unity` เก็บไว้จนผู้ใช้ยืนยันว่า `Game` ถูกต้อง แล้วค่อยลบ

## 9. ลำดับงาน

| ขั้น | งาน | ต้องมี | ตรวจด้วย |
|---|---|---|---|
| **BOOT-1** | ฉาก 3 ฉาก, `OpenSceneAsync`, `UISceneBinder`, `OverlayHost`, กัน input ตอนโหลด | – | test: ผูก UI, ลำดับ overlay · เปิด `Game` → `MainMenu` แล้วเปลี่ยน palette ต้องไม่มี error · Play จาก `Boot` และจาก `Game` · `Game` → `MainMenu` → `Game` แล้วเล่นได้ Console 0 error · ค่าในฉากตรงกับก่อนย้าย |
| **BOOT-2** | Addressables, `AssetScope`, ยานผู้เล่น | BOOT-1 | test: คืนครบ, โหลดเสร็จหลังปิด, โหลดพลาด, กฎห้ามเรียกตรง · เข้าออก `Game` ซ้ำแล้ว **จำนวนโหลดลบจำนวนคืนที่นับใน provider ตัวจริง = 0** (ไม่ใช่ดูแค่ `Count` ของ scope เอง) · build คอนเทนต์ผ่าน |
| ต่อไป | ST-4 → ST-5 → ST-6 | BOOT-1 | ตามแผนเดิม |
| ภายหลัง | สถานีจาก StationForge ใช้ child scope ต่อสถานี | BOOT-2 | – |

## 10. เอกสารเดิมที่ถูกแทน

- `Implement_StartMenuAndLoading.md` §4.1 (overlay อยู่ใน `Main.unity`), §6.2 (`[UI]` ผูกด้วย patch script) และส่วนที่ให้ทำลายยานเดิมเมื่อเปลี่ยน pilot ใน §5 (ปิดฉาก `Game` แทน)
- `Architecture.md` หัวข้อฉาก และ `CLAUDE.md` ที่ให้ Play ใน `Scenes/Main.unity` → `Scenes/Boot.unity`
- `tasks.md` §1.2 ที่ให้ Play ใน `Main.unity`
- `Implement_StartMenuAndLoading.md` §5 ส่วนที่ให้ boot อ่านกาแล็กซี
- ถ้าลบ `MainSceneBuilder` (§11): บันทึกความจำของ agent เรื่องห้ามรัน Build Main Scene ต้องปรับตาม

## 11. ตัดสินแล้ว

- ลบ `MainSceneBuilder` ใน BOOT-1 (ผู้ใช้สั่ง 2026-12-07) หลังจากนี้แก้ฉากด้วย patch script เล็กๆ

## 12. ที่ผมตัดสินเอง (แก้ได้)

- ตัวเลขและชื่อ class ทั้งหมดในเอกสารนี้
- สร้าง `MainMenu.unity` เปล่าตั้งแต่ BOOT-1 เพื่อทดสอบการเปลี่ยนฉากจริง
- โหลดพลาดแล้วค้างหน้า loading จนกว่าจะมีดีไซน์หน้าแจ้งข้อผิดพลาด
- ยังไม่ย้ายดาวเคราะห์หรือ `galaxies.json` เข้า Addressables เพราะยังไม่ได้วัดว่าจำเป็น

## 13. สกินยานจากโฟลเดอร์ (`SKIN-1` · ทำแล้ว)

เป้าหมาย: ผู้ใช้วางไฟล์ลงโฟลเดอร์ แล้วเกมใส่สกินให้ยานได้ เป็นฐานของร้านค้า ตลาด และอู่แต่งยาน

ตัดสินแล้ว (2026-12-07): ผู้ใช้เพิ่มไฟล์เองก่อน build · ชื่อ ราคา สี เก็บใน **ตาราง JSON** (เลือกแทนการสร้าง asset สกินละไฟล์: แก้หลายสกินในที่เดียวง่ายกว่า แลกกับต้องกันพิมพ์ id ผิดด้วยเครื่องมือและเทสต์)

### ไฟล์
```
Model/Ship/
  S01/  SHIP_S01_Lantern.fbx
        Hull/            PanelSeams.png, Glow.png      (ของตัวยาน ไม่เปลี่ยนตามสกิน)
        Skins/Default/   Base.png, Decoration.png      (ที่ material ใช้อยู่)
        Skins/<SkinId>/  Base.png และ/หรือ Decoration.png
  S02/, S03/  โครงเดียวกัน
  Shared/     Wear_Scuffs.png
  Materials/, ImageRef/   อยู่ที่เดิม
```
- สกินใส่เฉพาะไฟล์ที่เปลี่ยน ไม่ใส่ก็ใช้ของยานเดิม · แถวใน JSON มี `files` ที่เมนู sync เขียนเอง (ห้ามแก้มือ)
- `Data/ship_skins.json`
  ```json
  { "skins": [ { "ship": "S01", "id": "RustRed", "name": "Rust Red", "price": 0, "tint": "#FFFFFF", "files": ["Decoration"] } ] }
  ```
  `tint` ย้อมสีชั้น Decoration

### การทำงาน
- เมนู `Astral Deep/Sync Ship Skins`: ไล่โฟลเดอร์ ตั้ง address `Skins/S01/RustRed/Decoration` ในกลุ่ม `Ships` และเติมแถวที่ยังไม่มีลง JSON · ไม่ทับค่าที่กรอกแล้ว · แถวที่ไม่มีโฟลเดอร์แจ้งเตือน ไม่ลบ
- ตอนเล่น: โหลด texture ผ่าน `AssetScope` ใส่บน **สำเนา** material ของยาน (ทำลายพร้อมยาน) ไม่เขียนไฟล์ใน `Model/Ship/Materials`
- เลือกสกินตอนนี้: ช่องใน `SystemViewMode` เช่น `S01/RustRed` (ว่าง = ของเดิม) จนกว่าจะมีร้านและ save · หาไม่เจอให้ log error แล้วใช้ของเดิม
- ทดสอบ: สกินตัวอย่างหนึ่งชุด (สำเนา Decoration ของ S01 + `tint` อีกสี) · เทสต์ว่าทุกแถวมีโฟลเดอร์และทุกโฟลเดอร์มีแถว · เติมแถวไม่ทับค่าเดิม · Play แล้วเห็นสีเปลี่ยน คืน asset ครบ

ยังไม่รวม: หน้าร้าน/อู่ (ต้องออกแบบ UI), เงินและของที่ซื้อแล้ว (รอ ST-4), ผู้เล่นเลือกสีเอง
