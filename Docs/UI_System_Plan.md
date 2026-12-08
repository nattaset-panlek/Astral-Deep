# แผนระบบ UI ในเกม (UI Core)

> สถานะ: เริ่มใช้งานโมดูล `AstralDeep.UI` ใน UI.1 ตามคำตอบ Q1–Q10 ด้านล่าง
> Task: `SYS-UI` / `UI.0` ใน [tasks.md](../tasks.md)
> ดีไซน์อ้างอิง: [Design/UI/DESIGN.md](../Design/UI/DESIGN.md), [Design/UI/BRIEF.md](../Design/UI/BRIEF.md) (Window rules v2) และ [UI_Integration_Readiness.md](UI_Integration_Readiness.md)

**Agent ที่รับงานต่อ:** อ่าน [UI_Agent_Handoff.md](UI_Agent_Handoff.md) ก่อน (ภาพรวม กฎเหล็ก งานทีละขั้นพร้อมโครงโค้ด checklist และความผิดพลาดที่พบบ่อย)
**ถ้าทำต่อจากเอกสารนี้:** อ่านหัวข้อ 9 (คำถาม) ก่อน ถ้าผู้ใช้ยังไม่ตอบ ให้ใช้ค่าที่ "แนะนำ" ไว้ แล้วทำตามหัวข้อ 8 (ลำดับงาน) ทีละขั้น

---

## 1. เป้าหมาย

ระบบ UI กลางที่ทุกหน้าจอใช้ร่วมกัน มี 4 ส่วน

1. **Window**: หน้าต่างลอย ลากได้ ปรับขนาดได้ ปุ่มมีแค่ − (ย่อเหลือ title bar) กับ × และไม่มี maximize ทุกหน้าต่างสร้างจาก base class เดียว เปิดด้วย `Open(object data)` ปิดด้วย `Close()`
2. **Modal และ Context menu**: เป็นของกลาง อยู่เหนือ window
3. **HUD**: ไอคอนกับตัวหนังสือที่วาดทับฉาก (marker บนวัตถุ และตัวบอกการควบคุมข้างยาน) อยู่ **ใต้** window เสมอ ไม่ล็อกจอ และโผล่ตาม context เท่านั้น
4. **Palette**: sprite ทุกตัวเป็นสีขาวแล้ว tint ด้วยสี สีทั้งหมดมาจาก config (ScriptableObject) ตอน edit mock ต้องเห็นสีตาม Figma ส่วนตอนรันต้องอ่านสีจาก config เสมอ

---

## 2. วิเคราะห์ Pale Vertica (`F:\GameProject\Pale Vertica\Assets\Script\CoreSystem\UI\Manager`)

### 2.1 มีอะไรบ้าง

| ไฟล์ | หน้าที่ |
|---|---|
| `UIBaseView` | base ของทุกหน้า: `OnLoad(object)` (ครั้งแรก), `OnOpen(object)`, `OnClose()`, `CloseSelf()`, ลากจาก header, clamp ในจอ |
| `UIWindow : UIBaseView` | เพิ่ม UnityEvent `onLoad/onOpen/onClose` |
| `UIModal : UIBaseView` | `CloseOnOverlayClick`, `CloseOnEscape` |
| `UIManager` | singleton (`Instance` + `FindAnyObjectByType`), `Open(name, data)`, `Open<T>`, `Toggle`, `Close`, `CloseTopModal`, `CloseAll`, modal stack, overlay, `IsPointerOverUI()`, Esc, hotkey ของแต่ละหน้า |
| `UIWindowRegistrySO` + `UIWindowEntry` | SO รายการ `WindowName → Prefab, Type (Window/Modal), DestroyOnClose, Keys (KeyCode)` และสร้าง prefab ตอนเปิดครั้งแรก |
| `UIGlobalModal`, `UIBuilder`, `UIDocument`, `UIElementFactory` ฯลฯ | สร้าง UI ด้วยโค้ด (builder) พร้อม resize handle, skin light/dark |
| `UITheme`, `UIModalSkin` | สีแบบ light/dark เป็น class ธรรมดา (ไม่ใช่ token) |
| `UISignal` | event ต่อหน้า (by name) |
| `UIFollowTarget` | UI เกาะ Transform ในโลก (คล้าย HUD marker) |

### 2.2 เอามาใช้ (ดี)

- lifecycle **`OnLoad` (ครั้งแรก) → `OnOpen(object data)` → `OnClose()`** ส่งข้อมูลอะไรก็ได้เข้าไปตอนเปิด
- แยก **Window กับ Modal** โดยมี modal stack
- **Registry SO** ที่จับคู่หน้ากับ prefab แล้วสร้างเมื่อเปิดครั้งแรก (lazy) และเลือกได้ว่าจะ `DestroyOnClose` ไหม
- `IsPointerOverUI()`: SystemView ต้องใช้ เพื่อไม่ให้คลิกบนหน้าต่างไปสั่งยาน
- เปิดแล้วเลื่อนขึ้นบนสุด (`SetAsLastSibling`), ลากจาก header, clamp ในจอ
- resize handle (แนวคิดจาก `UIModalResizeHandle`)
- `UIFollowTarget` เป็นต้นแบบของ HUD marker

### 2.3 ต้องปรับ (ขัดกติกาโปรเจกต์นี้หรือขัดดีไซน์)

| Pale Vertica | ปัญหา | Astral Deep |
|---|---|---|
| `UIManager.Instance` singleton + `FindAnyObjectByType` | ผิด CodingStandards §6 (ห้าม singleton และห้าม static state) | `UIRoot` อยู่ในฉาก `MainSceneBuilder` ผูก reference ให้โหมดผ่าน Inspector |
| `static event OnEscapeUnhandled`, `static Func OpenRedirect` | static state ที่เปลี่ยนค่าได้ | ไม่มี ใช้ลำดับ Esc แบบ chain (ข้อ 6.4) |
| `UIManager.Update` อ่าน `Keyboard.current` และ hotkey ใน `UIWindowEntry` เป็น `KeyCode` | ผิด §7 (มีแค่โหมดที่อ่าน input) | โหมดอ่าน input แล้วเรียก `ui.Open<T>()` หรือ `ui.TryConsumeBack()` |
| เรียกหน้าด้วย string name | พิมพ์ผิดแล้วไม่ error ตอน compile | `Open<TWindow>(data)` ใช้ type เป็น key |
| `OnEnable → ResetPosition()` | หน้าต่างเด้งกลับที่เดิมทุกครั้งที่เปิด | จำตำแหน่งและขนาดเดิมไว้แบบ EVE |
| modal overlay เป็นฉากมืดที่คลิกแล้วปิด | BRIEF ห้ามใช้ scrim | ใช้ blocker โปร่งใสที่กันคลิกทะลุอย่างเดียว |
| `UITheme`/`UIModalSkin` light/dark เขียนสีในโค้ด | เปลี่ยนสีทั้งเกมจาก config ไม่ได้ | `UIPalette` SO + component `PaletteTint` (ข้อ 5) |
| `UIBuilder`/`UIDocument` สร้าง UI ด้วยโค้ด | ใหญ่ (~4,800 บรรทัด) และไม่ตรงกับดีไซน์จาก Figma | prefab template ที่ทำตาม component ใน FigCraft |
| `UIWindow` ใช้ UnityEvent | ซ่อนการเชื่อมไว้ใน Inspector | override เมธอดใน subclass และใช้ C# event |
| ไม่มี minimise | ดีไซน์มี − | `WindowUI.Minimise()` ย่อเหลือ title bar |

---

## 3. โมดูลและการอ้างอิง (ตอบคำถามที่ 1 ใน Readiness)

**แนะนำ: สร้าง asmdef ใหม่ `AstralDeep.UI`** แทนการใส่ไว้ใน `Core`

- `Core` เป็น logic ล้วน ๆ (เปลี่ยนโหมด กล้อง และข้อมูลในอนาคต) จึงไม่ควรผูกกับ uGUI/TMP
- GalaxyMap และ SystemView อ้างถึง UI ได้ทั้งคู่ และยังห้ามอ้างถึงกันเหมือนเดิม

```
AstralDeep.Data   (ไม่อ้างใคร)
AstralDeep.Core   -> Data, InputSystem
AstralDeep.UI     -> Core, UnityEngine.UI, Unity.TextMeshPro, Unity.InputSystem
AstralDeep.GalaxyMap  -> Core, Data, UI
AstralDeep.SystemView -> Core, Data, Ships, UI
AstralDeep.Editor, AstralDeep.Tests.EditMode -> + UI, Unity.TextMeshPro
```

**กติกาแบ่งของ**
- ใน `AstralDeep.UI` มีแต่ **kit กลาง** ที่ไม่รู้จักข้อมูลเกม ได้แก่ base class, window chrome, context menu, palette, layer, HUD primitive และ widget
- **หน้าจอที่ใช้ข้อมูลเกม** อยู่ในโมดูลเจ้าของข้อมูลและสืบทอดจาก base ของ UI เช่น `OverviewWindow : WindowUI` อยู่ใน `SystemView/Scripts/UI/`
- UI ไม่แก้ state ของ gameplay เอง window รับ **snapshot** ผ่าน `Open(data)` และ `Refresh(data)` แล้ว **ยิง event คำสั่ง** (เช่น `WarpRequested(targetId)`) ให้ presenter ในโหมดส่งต่อเข้า `Core` (ตาม tasks.md §1.1)

ตาราง asmdef อัปเดตใน Architecture.md §3 และ CodingStandards.md §1 แล้วใน UI.1

---

## 4. Folder structure

สร้างแล้ว (โฟลเดอร์ว่าง ให้ Unity สร้าง `.meta` เอง) แยกโฟลเดอร์ย่อยตามชนิดไฟล์ตาม CodingStandards §1

```
Assets/AstralDeep/UI/                     + AstralDeep.UI.asmdef (ขั้น 1)
  Scripts/
    Core/          UIRoot, UILayer, UIView, WindowUI, WindowUI<T>, ModalUI, ModalUI<T>,
                   UIViewRegistry, WindowStack, ViewHandle(?)
    Window/        WindowChrome (title bar, −, ×), WindowDragArea, WindowResizeHandle, WindowLayoutMemory
    ContextMenu/   ContextMenuUI, ContextMenuEntry, ContextMenuItemView
    Hud/           HudCanvas, HudMarker, HudMarkerPool, HudFollow, HudFade
    Palette/       UIPalette (SO), UIColorToken, PaletteTint, IPaletteSource
    Widgets/       UIButton, UITab, ItemSlot, CurrencyLabel, SearchField, TreeRow, TableRow
  Prefabs/
    Window/        Window.prefab (template + Content slot)
    Modal/         Modal.prefab
    ContextMenu/   ContextMenu.prefab, MenuItem.prefab
    Hud/           Marker.prefab, ControlReadout.prefab
    Widgets/       Button, Tab, ItemSlot, Currency, Search
    UIRoot.prefab  ([UI] พร้อม canvas ทุก layer)
  Textures/
    Base/          สี่เหลี่ยมขาว และ resize grip (สีขาว)
    Symbols/       สัญลักษณ์ 16-grid สีขาว (1 ไฟล์ต่อ 1 สัญลักษณ์)
    Icons/         ไอคอนไอเทม 32-grid สีขาว
  Fonts/           Bai Jamjuree (.ttf) + TMP Font Asset
  Settings/        UIPalette_Default.asset, UIViewRegistry.asset

Assets/AstralDeep/SystemView/Scripts/UI/   หน้าจอของ SystemView เช่น OverviewWindow, StationWindow, presenter
Assets/AstralDeep/SystemView/Prefabs/UI/
Assets/AstralDeep/GalaxyMap/Scripts/UI/    หน้าจอของแผนที่ เช่น tooltip ระบบดาว, ค้นหา, route
Assets/AstralDeep/GalaxyMap/Prefabs/UI/
Assets/AstralDeep/Editor/UI/               (ใน AstralDeep.Editor เดิม) PaletteTintEditor, เมนู Create Window, ตัวอัปเดตสีเมื่อแก้ palette
Assets/AstralDeep/Tests/EditMode/UI/       (ใน AstralDeep.Tests.EditMode เดิม) tests ของ WindowStack, palette, back chain
```

---

## 5. Palette: สีขาว + token + edit mode vs runtime

### 5.1 ของที่มี

- **`UIColorToken` (enum)**: `Win, Head, Side, Field, Row, Slot, Btn, Ink, Mute, Dim, Accent, Selection, Coral`
- **`UIPalette : ScriptableObject`**: เก็บสีของแต่ละ token ค่าเริ่มต้นคือค่าจาก DESIGN.md

  | token | ค่า | | token | ค่า |
  |---|---|---|---|---|
  | `Win` | `#141417` | | `Ink` | `#E9E9EC` |
  | `Head` | `#1A1A1E` | | `Mute` | `#9A9AA4` |
  | `Side` | `#111114` | | `Dim` | `#5E5E68` |
  | `Field` | `#0C0C0E` | | `Accent` | `#8B6CFF` |
  | `Row` | `#18181C` | | `Coral` | `#E07A6A` (ใช้เฉพาะเหตุผลที่ทำไม่ได้) |
  | `Slot` | `#1D1D22` | | `Selection` | = `Accent` ที่ alpha `SelectionAlpha` (0.22) |
  | `Btn` | `#26262C` | | | |

  `Selection` **คำนวณจาก Accent** ไม่ได้เก็บแยก เปลี่ยน accent แล้ว selection จะตามไปเอง
  มี `Resolve(token)` และ instance event `Changed` (ยิงจาก `OnValidate` ใช้ตอนปรับสดใน Play mode)
- **`PaletteTint` (component)**: `[ExecuteAlways]` ใส่บน `Graphic` ใดก็ได้ (`Image`, `TMP_Text`, `RawImage`) field: `_token`, `_alpha` (ตัวคูณ, ค่าเริ่ม 1)
  - widget ที่มีหลายสถานะ (เช่น Button Primary/Secondary/Disabled) จะเปลี่ยน `token` ของ `PaletteTint` เอง ไม่เขียนสีตรง
- **sprite ทุกตัวเป็นสีขาว**: พื้นสี่เหลี่ยมใช้ `Image` แบบไม่กำหนด sprite และปรับสีผ่าน token รูปทรงที่ต้องใช้ sprite ให้ใช้ sprite ขาวร่วมกันและเลือก `Image.Type` ตามงาน เช่น `Sliced` เมื่อ sprite มี border สัญลักษณ์และไอคอนใช้ไฟล์โปร่งใสสีขาวแล้ว tint

### 5.2 กลไก edit mode vs runtime

```
              Graphic.color (serialize ลง prefab/scene)
                    ^                          ^
   Edit mode:       |                          |   Runtime:
   PaletteTint เขียนสีจาก "palette ที่ใช้ preview"   UIRoot.ApplyPalette(palette config)
   (ค่าเริ่ม = UIPalette_Default = สี Figma)        เขียนทับทุก PaletteTint ทุกครั้ง
```

1. **Edit mode**: `PaletteTint` หา palette จาก `GetComponentInParent<IPaletteSource>()` (คือ `UIRoot`) ถ้าไม่เจอ เช่นตอนเปิด prefab เดี่ยว ๆ จะใช้ palette preview ของ editor (หาโดยโค้ด `#if UNITY_EDITOR` ใน Editor asmdef ซึ่งชี้ไปที่ `UIPalette_Default`) แล้วเขียนสีลง `Graphic.color`
   - สีจึงถูก **serialize ลง prefab** prefab ที่เปิดเดี่ยว ๆ หรือถูกถอด `PaletteTint` ออก ก็ยังเห็นสี Figma ไม่ใช่ขาวล้วน
   - **เขียนเฉพาะตอนสีต่างจากเดิม** เพื่อไม่ให้ `OnValidate` ทำให้ prefab/scene dirty ทุกครั้ง
2. **Runtime**: `UIRoot` ถือ `[SerializeField] UIPalette _palette` (config ที่ใช้จริง)
   - ตอน `Awake` เรียก `ApplyPalette` ให้ทุก `PaletteTint` ใต้ตัวเอง
   - window ที่สร้างทีหลังได้สีตอน instantiate
   - `SetPalette(p)` เปลี่ยนทั้งเกมได้ทันที (เช่นจาก Settings หรือ theme)
   - HUD canvas ของแต่ละโหมดได้ palette ผ่าน `UIRoot` ที่โหมดถือ reference อยู่
3. **แก้ asset palette ใน editor**: ตัวอัปเดตใน `Editor/UI` จะ tint ใหม่ทุก `PaletteTint` ในฉากหรือ prefab stage ที่เปิดอยู่
4. **ห้าม static ที่เปลี่ยนค่าได้**: ไม่มี `UIPalette.Current` แบบ static ทุกอย่างผ่าน reference

กฎเสริม: สีใน UI ต้องมาจาก token เท่านั้น ห้ามเขียน `new Color(...)` ใน script ของหน้าจอ (ตรวจด้วย EditMode test ที่สแกน prefab ว่าทุก `Graphic` มี `PaletteTint`)

---

## 6. Window / Modal / Context menu API

### 6.1 Base class

```csharp
namespace AstralDeep.UI
{
    // base ของทุกหน้า
    public abstract class UIView : MonoBehaviour
    {
        public bool IsOpen { get; }
        public event Action<UIView> Opened, Closed;

        public void Open(object data = null);   // เปิดครั้งแรกเรียก OnInitialize ก่อน แล้วตามด้วย OnOpen(data)
        public void Close();                    // OnClose แล้วซ่อน (หรือ destroy ถ้า entry ตั้งไว้)
        public void Refresh(object data);       // ส่ง snapshot ใหม่ขณะเปิดอยู่ โดยไม่ต้องปิดแล้วเปิดใหม่

        protected virtual void OnInitialize() { }
        protected virtual void OnOpen(object data) { }
        protected virtual void OnRefresh(object data) => OnOpen(data);
        protected virtual void OnClose() { }
    }

    // หน้าต่างลอย: chrome (title, −, ×), ลาก, resize, minimise, focus
    public abstract class WindowUI : UIView
    {
        public string Title { get; set; }
        public bool IsMinimised { get; }
        public void Minimise();  public void Restore();  public void Focus();
        // [SerializeField] _minSize, _defaultSize, _rememberLayout, _closeOnModeExit
    }

    // ตัวช่วยแบบ typed: ได้ data เป็น type ที่ถูกต้อง ไม่ต้อง cast เอง
    public abstract class WindowUI<TData> : WindowUI
    {
        protected sealed override void OnOpen(object data) => OnOpen((TData)data);
        protected abstract void OnOpen(TData data);
    }

    // หน้าต่างที่ล็อก input ส่วนอื่น: blocker โปร่งใส, Esc ปิด, ส่งผลกลับ
    public abstract class ModalUI : UIView
    {
        // [SerializeField] _closeOnBack = true
        protected void Complete(object result);   // ปิดแล้วส่งผลให้ callback ของคนเปิด
    }
    public abstract class ModalUI<TData, TResult> : ModalUI { }
}
```

**Template สร้างหน้าใหม่**: เมนู Editor `Astral Deep/UI/Create Window...` ถามชื่อและโมดูล แล้วสร้าง
1. `XxxWindow.cs : WindowUI<XxxData>` ที่มี region ตาม CodingStandards
2. prefab variant ของ `Window.prefab` (Content slot ว่าง)
3. entry ใน `UIViewRegistry`

### 6.2 UIRoot (ตัวจัดการ ไม่ใช่ singleton)

```csharp
public sealed class UIRoot : MonoBehaviour, IPaletteSource
{
    public UIPalette Palette { get; }
    public void SetPalette(UIPalette palette);

    public T Open<T>(object data = null) where T : UIView;     // หา prefab จาก registry, สร้างเมื่อเปิดครั้งแรก, ใส่ใน layer ที่ถูก
    public void Close<T>() where T : UIView;
    public bool IsOpen<T>() where T : UIView;
    public T Toggle<T>(object data = null) where T : UIView;
    public void OpenModal<T>(object data, Action<object> onResult) where T : ModalUI;

    public ContextMenuUI ContextMenu { get; }
    public bool IsPointerOverUI { get; }                // โหมดเช็กก่อนรับคลิกในโลก
    public bool TryConsumeBack();                       // ลำดับ Esc (ข้อ 6.4)
    public void CloseOwnedBy(object owner);             // ปิดหน้าต่างของโหมดตอน Exit
}
```

- `UIViewRegistry` (SO): รายการ prefab มี `AllowMultiple` (เช่น Item info เปิดได้หลายใบแบบ EVE), `DestroyOnClose` และ `Layer`
- ใช้ **type เป็น key** แทน string
- `WindowStack` เป็น class C# ธรรมดา (ไม่ใช่ MonoBehaviour) จัดลำดับ focus และ z-order จึงทดสอบใน EditMode ได้

**ที่ทำแล้วใน ST-2 และต่างจากโครงข้างบน**
- `IsPointerOverUI(Vector2 screenPoint)` เป็น method เพราะ UI ห้ามอ่านเมาส์เอง โหมดส่งจุดที่อ่านได้เข้ามา
- `TryConsumeBack()` จัดการแค่ modal (modal ที่ปิดด้วย Esc ไม่ได้ก็ยังกัน Esc ไว้) window ปิดด้วย Esc ตามลำดับใน `Implement_StartMenuAndLoading.md` §7.5 ซึ่งทำใน ST-8
- ยังไม่มี `ContextMenu`, `OpenModal(..., onResult)`, ส่วน chrome ของ window (ST-5)
- มี `PageUI` และชั้น `Page = 50` เพิ่ม

### 6.3 Window behaviour (ตาม DESIGN.md)

- **Title bar 30 px**: title ชิดซ้าย, ปุ่ม − และ × ชิดขวา ไม่มีไอคอนบน header และไม่มี maximize
- **ลาก** จาก title bar และ clamp ให้ title bar อยู่ในจอเสมอ
- **Resize** จากขอบและมุม (8 จุด) มี min size ต่อหน้า
- **− Minimise** ย่อเหลือ title bar (ซ่อน Content) และคงขนาดเดิมไว้สำหรับ Restore กด − อีกครั้งเพื่อคืน
- **Focus**: คลิกตรงไหนของหน้าต่างก็ได้ หน้าต่างจะขึ้นบนสุดใน Window canvas
  - การแสดงว่า focus อยู่ที่ไหน: ดูคำถาม Q7 เพราะ v2 ห้ามใช้ shadow/stroke
- **จำตำแหน่งและขนาด** ต่อชนิดหน้าต่าง (ในช่วงที่เกมเปิดอยู่ ส่วนการเก็บข้าม session ดู Q6)
- มุมเหลี่ยม, ไม่มี stroke, ไม่มี shadow แยกพื้นด้วยโทนสี (`Win`/`Head`/`Side`/`Field`)

### 6.4 Esc / Back chain และ input

UI **ไม่อ่าน keyboard เอง** (CodingStandards §7) โหมดเป็นคนอ่าน Esc แล้วเรียก

```
mode อ่าน Esc  ->  ui.TryConsumeBack()
                     1. ปิด context menu ถ้าเปิดอยู่            -> true
                     2. ปิด modal บนสุด (ถ้า _closeOnBack)      -> true
                     3. ปิด window ที่ focus อยู่ (ดู Q8)        -> true
                   false -> โหมดทำ Esc เดิม (ยกเลิกคำสั่ง / ออกไปแผนที่)
```

- คลิกในโลก (A-order, เลือกวัตถุ): โหมดเช็ก `ui.IsPointerOverUI` ก่อนทุกครั้ง
- การคลิกปุ่ม ลาก และ scroll ใน UI ใช้ EventSystem + `InputSystemUIInputModule` ที่มีอยู่แล้ว (ไม่ต้องอ่าน input เพิ่ม)
- hotkey เปิดหน้าต่าง (เช่น Overview) อยู่ใน action map ของโหมด แล้วโหมดเรียก `ui.Toggle<OverviewWindow>(snapshot)`

### 6.5 Context menu (ส่วนกลาง)

```csharp
ui.ContextMenu.Show(screenPosition, new[]
{
    ContextMenuEntry.Item("Approach", onApproach),
    ContextMenuEntry.Item("Warp to", onWarp, isEnabled: canWarp, disabledReason: "Heat 92%"),
    ContextMenuEntry.Separator(),          // ช่องว่าง 6 px ไม่ใช่เส้น
    ContextMenuEntry.Item("Show info", onInfo),
});
```

- มีตัวเดียว อยู่ใน Popup layer และขยับให้อยู่ในจอ
- ปิดเมื่อคลิกนอกเมนู, เลือกรายการ หรือ Esc (ผ่าน back chain)
- รายการที่ใช้ไม่ได้ใช้ `Dim` และเหตุผลใช้ `Coral`

---

## 7. Layer และ HUD

### 7.1 ลำดับชั้น (Canvas sort order, ค่าคงที่ใน `UILayer`)

| Layer | sortingOrder | อยู่ที่ไหน | Raycast |
|---|---|---|---|
| `Hud` | 0 | canvas ของแต่ละโหมด ใต้ `Content` ของโหมด (ปิดเองตอน Exit) | ปิด ยกเว้น marker ที่คลิกเลือกได้ (ดู Q5) |
| `Window` | 100 | `[UI]` (ใช้ร่วมกันทุกโหมด) | เปิด |
| `Modal` | 200 | `[UI]` + blocker โปร่งใส | เปิด |
| `Popup` | 300 | `[UI]`: context menu, tooltip | เปิด |
| `Overlay` | 400 | `[UI]`: fade ตอนเปลี่ยนโหมด/loading (ในอนาคต) | ตามงาน |

- ทุก canvas เป็น Screen Space Overlay ที่ CanvasScaler 1920×1080 (match 0.5)
- ฉากมี root `[UI]` (สร้างโดย `MainSceneBuilder` ตาม §11) ส่วน `MapCanvas` และ `OrderCanvas` เดิมจะกลายเป็น HUD canvas ของแต่ละโหมดที่ใช้ `UILayer.Hud`
- **นโยบาย**: หน้าต่างที่โหมดเปิด (owner = โหมด) ถูกปิดตอนโหมด `Exit()` ด้วย `ui.CloseOwnedBy(this)` ส่วนหน้าต่างกลาง (Settings) อยู่ข้ามโหมดได้

### 7.2 HUD primitives (`UI/Scripts/Hud`)

| Class | หน้าที่ |
|---|---|
| `HudCanvas` | อยู่บน HUD canvas ของโหมด รับ palette จาก `UIRoot` และถือ pool ของ marker |
| `HudMarker` | สัญลักษณ์ + ชื่อ + ระยะ เกาะตำแหน่งในโลก (`Transform` หรือ `Func<Vector3>`) ด้วย **กล้องที่ส่งให้** ซ่อนเมื่ออยู่หลังกล้องหรือนอกจอ |
| `HudFollow` | panel เกาะข้างวัตถุหรือยาน (offset เป็นพิกเซล) ใช้กับตัวบอกการควบคุมและแผงข้างวัตถุที่เลือก |
| `HudFade` | โผล่เมื่อได้ input, ค้าง 2 วินาทีหลังเปลี่ยนครั้งสุดท้าย แล้วจางใน 0.4 วินาที (CanvasGroup) และมีโหมด Pinned (ตาม Settings) |

- ดาวอยู่ใน **scaled space** (layer `ScaledSpace` ย่อ 1:1,000,000) marker ของดาวต้อง project ด้วย `ScaledSpaceCamera` ส่วนยานใช้ `SystemCamera` ตัวเรียกจึงต้องส่งกล้องที่ถูกเข้ามา
- HUD แสดงข้อมูลอย่างเดียว ข้อมูลมาจาก presenter ในโหมด (เช่น `MoveOrderHud` เรียก `readout.Show(speed, target)`)

### 7.3 Text และ Symbols

- **Text: แนะนำ TextMeshPro** + Bai Jamjuree (12/13/15/18) คมกว่าเมื่อย่อขยาย และ uGUI 2.0 ใน Unity 6 มี TMP อยู่แล้ว
  - ความเสี่ยง: ข้อความภาษาไทย (สระบน/ล่าง วรรณยุกต์) กับ TMP ทดสอบกับ Bai Jamjuree Regular ใน UI.1 แล้ว ตัวอย่างมี glyph ครบ แต่บางคู่ที่มีสระบนซ้อนวรรณยุกต์ยังชนกัน
- **Symbols**: `Packages/manifest.json` มี `com.unity.modules.vectorgraphics` อยู่แล้ว ที่ Readiness เขียนว่า "SVG ต้องเพิ่ม package" จึงอาจไม่จริงแล้ว
  - UI.1 ทดสอบ Symbol/dock จาก FigCraft แล้ว SVG ค่าเริ่มต้นนำเข้าเป็น VectorImage และเมื่อตั้งเป็น TexturedSprite จะใช้เป็น Sprite ขนาด 64×64 ใน uGUI Image ได้
  - ใช้ **PNG ขาว 64 px ต่อสัญลักษณ์** เป็นค่าเริ่มต้น และมี SVG เป็นทางเลือกที่ผ่าน spike สำหรับ Dock
  - ส่งออกสัญลักษณ์แยกทีละตัวตามหัวข้อ 1.5 ในคู่มือ มีตัวอย่าง `Symbol_dock.png` แล้ว

---

### 7.4 SystemView HUD เป็นงาน UI แรก

เริ่มเกมใน SystemView ตามคำสั่งผู้ใช้ กด M เพื่อเปิด GalaxyMap และ F บนแผนที่เพื่อเปิดดูระบบที่เลือก การเปิดดูระบบอื่นเก็บยานไว้ที่ระบบปัจจุบัน

UI.7 ใช้การควบคุมยานจริงกับ HUD/1 และ HUD/6–10 กด Esc ขณะไม่มีคำสั่งค้างเพื่อเปิด Game menu แล้วเลือก Settings → Interface เพื่อสลับ On input หรือ Always เมนู Editor **Astral Deep → Preview Flight HUD Targets** ใน Play Mode เปิดตัวอย่างเพื่อทดสอบเฟรม HUD/2–5 ด้วยตำแหน่งในฉากและข้อมูลทดสอบ ข้อมูลเหล่านี้ใช้ทดสอบ HUD ระหว่างรอระบบสแกน เก็บกู้ และเทียบท่า

HUD ของ SystemView แก้ได้จาก `Assets/AstralDeep/SystemView/Prefabs/UI/FlightHud.prefab` และ Main Scene Builder จะวาง prefab instance ใต้ `[SystemView]/Content` โดยผูกกล้องจากฉาก ใน Prefab Mode เปิด GameObject ของสถานะที่ต้องการดูชั่วคราวแล้วปรับ RectTransform, Graphic หรือ Layout Group ของชิ้นนั้นได้ ส่วน Script ดูแลข้อมูล ตำแหน่งบนจอ และสถานะเปิด–ปิดระหว่าง Play

Prompt สำหรับการวางคำสั่งบินอยู่ที่ `Move Order/Order Prompt` แยก Key, Lock และ Fly เป็นลูกของ Horizontal Layout Group ระยะห่าง 8 px และ padding ซ้าย 10 ขวา 12 บน–ล่าง 6 px ตาม FigCraft

มุมมองซูมไกลใน SystemView ใช้สัญลักษณ์ยานและเป้าหมายบน Flight HUD โดยซ่อนสัญลักษณ์ยานเมื่อซูมใกล้ Marker ของดาว ดาวเคราะห์ ดวงจันทร์ สถานี และจุดทำเหมืองใช้ตำแหน่งจากข้อมูลระบบ คลิกขวาสั้น ๆ เปิด Flight Context Menu ส่วนการลากคลิกขวาหมุนกล้อง แก้ layout ของเมนูได้ใน FlightHud.prefab และแก้ขนาด marker ได้ใน SystemTargetMarker.prefab

## 8. ลำดับงาน (ทำทีละขั้น ทุกขั้นทำตาม protocol ใน tasks.md)

UI Core **ไม่มี data prerequisite** จึงทำคู่ขนานกับ `SYS-M` ได้
ลูกค้ารายแรก: `M.1.3` (MoveOrderHud v_safe), `M.2.3` (brackets + tracked marker), `M.3.3` (gauge/coral alert) ใช้ HUD ส่วน `SYS-A.3` (Station window) ใช้ WindowUI

| ขั้น | งาน | ไฟล์หลัก | ตรวจ |
|---|---|---|---|
| `UI.0` | แผน + โฟลเดอร์ (**เอกสารนี้**) | `Docs/UI_System_Plan.md`, `Assets/AstralDeep/UI/**` | recompile, console |
| `UI.1` | asmdef `AstralDeep.UI` + อัปเดตตาราง asmdef ใน Architecture/CodingStandards + spike: TMP ภาษาไทย และ SVG import | `AstralDeep.UI.asmdef`, `Fonts/` | compile |
| `UI.2` | Palette: `UIColorToken`, `UIPalette`, `PaletteTint`, `IPaletteSource`, `UIPalette_Default.asset`, ตัวอัปเดตใน editor | `Scripts/Palette/*`, `Editor/UI/*` | test: Resolve, Selection = accent×0.22, ไม่ dirty ถ้าสีเท่าเดิม |
| `UI.3` | `UIRoot` + `UILayer` + canvas ทุก layer + `UIRoot.prefab` + `MainSceneBuilder` สร้าง `[UI]` และผูกให้โหมด | `Scripts/Core/*`, `MainSceneBuilder.cs` | Play: ไม่มี error |
| `UI.4` | `UIView`, `WindowUI(<T>)`, `ModalUI`, `UIViewRegistry`, `WindowStack`, back chain | `Scripts/Core/*` | test: WindowStack (focus, close order, back chain) |
| `UI.5` | Window chrome: title, −, ×, ลาก, resize, minimise, จำ layout + `Window.prefab` + เมนู Create Window | `Scripts/Window/*`, `Prefabs/Window/*` | Play: หน้าต่างทดสอบ |
| `UI.6` | Context menu + Button/Tab widget | `Scripts/ContextMenu/*`, `Scripts/Widgets/*` | Play |
| `UI.7` | HUD: `HudCanvas`, `HudMarker`, `HudFollow`, `HudFade` แล้วย้าย `MoveOrderHud` + `GalaxyNameLabel` มาใช้ TMP + palette | `Scripts/Hud/*`, SystemView/GalaxyMap | Play: ตัวบอกการควบคุมข้างยาน |
| `UI.8` | หน้าจอจริงหน้าแรก: Overview (ส่วนดาว + context menu Warp to) ใน SystemView และ Settings (รอ Q2) | `SystemView/Scripts/UI/*` | Play |

---

## 9. คำถามที่ต้องให้ผู้ใช้ตัดสินใจ

| # | คำถาม | แนะนำ |
|---|---|---|
| Q1 | UI kit อยู่ asmdef ใหม่ `AstralDeep.UI` หรือใส่ใน `Core` | **asmdef ใหม่** (Core ไม่ผูก uGUI) |
| Q2 | หน้าต่าง Settings ใช้ร่วมทุกโหมดและต้องมีที่เก็บค่า จะให้ `AstralDeep.UI` อ้าง `Core` ทางเดียว หรือให้ Settings อยู่ที่อื่น (เช่นโมดูลเล็ก `AstralDeep.Settings`) | ให้ UI **อ้าง Core ได้ทางเดียว** (Core ห้ามอ้าง UI) และใส่ที่เก็บค่าใน Core |
| Q3 | Text: uGUI `Text` เดิม หรือ TextMeshPro | **TMP** (ทำ spike ภาษาไทยก่อน) |
| Q4 | Symbols: PNG ขาว หรือ SVG (vectorgraphics module มีแล้ว) | **PNG ขาว 64 px** ก่อน แล้วค่อยเป็น SVG ถ้า spike ผ่าน |
| Q5 | marker บน HUD คลิกเลือกวัตถุได้ไหม หรือเลือกได้แค่ในฉาก 3D/Overview | คลิกได้เฉพาะ marker (ตัวอื่นใน HUD ไม่บล็อกคลิก) |
| Q6 | จำตำแหน่ง/ขนาดหน้าต่าง **ข้าม session** ด้วยไหม (ต้องมีที่เก็บค่า) | ใช่ แต่ทำหลัง Q2 |
| Q7 | หน้าต่างที่ focus แสดงต่างจากตัวอื่นยังไง (v2 ห้าม shadow/stroke) | title bar ใช้ `Head` ส่วนที่ไม่ focus ใช้ `Win`, title ที่ไม่ focus ใช้สี `Mute` |
| Q8 | Esc ปิดหน้าต่างที่ focus อยู่ด้วยไหม หรือปิดแค่ context menu และ modal | ปิดแค่ **context menu และ modal** ส่วน window ปิดด้วย × (ไม่ให้ Esc ไปชนกับการยกเลิกคำสั่งยาน) |
| Q9 | เปิดหน้าต่างชนิดเดียวกันหลายใบได้ไหม (Item info แบบ EVE) | ตั้งต่อหน้าใน registry (`AllowMultiple`) ค่าเริ่มเป็นใบเดียว |
| Q10 | ฟอนต์ Bai Jamjuree: ให้ดาวน์โหลดจาก Google Fonts (OFL) หรือผู้ใช้มีไฟล์อยู่แล้ว | ผู้ใช้ส่งไฟล์ หรืออนุญาตให้ดาวน์โหลด |

**คำตอบสำหรับ UI.1** ใช้ค่าที่แนะนำสำหรับ Q1–Q9 ส่วน Q10 ใช้ **Bai Jamjuree Regular** ให้ตรงกับ FigCraft โดยนำไฟล์ที่ติดตั้งอยู่ในเครื่องมาใช้และตั้งเป็นค่าเริ่มต้นของ TMP

### เอกสารขัดกัน (ยังไม่ได้แก้ รอผู้ใช้ยืนยัน)

`tasks.md` `SYS-A.3` เขียนตามดีไซน์รุ่นเก่า แต่ DESIGN.md (v2) ใหม่กว่า แผนนี้ยึด DESIGN.md

| เรื่อง | tasks.md SYS-A.3 | DESIGN.md v2 |
|---|---|---|
| ฟอนต์ | Noto Sans Thai | Bai Jamjuree |
| สีหน้าต่าง | `#131316` / `#1C1C20` | `#141417` / `#1A1A1E` |
| Minimise | "Minimised Pill 420 px มุมซ้ายล่าง" | ไม่มี pill ย่อเหลือ title bar ในที่เดิม |
| SYS-A Standalone | "Minimise (`420 px` pill)/Resize (`min 720 px`)" | เหมือนข้างบน |

BRIEF "User rules" ข้อ 4 ยังเขียนว่า "the focused one sits on top with a stronger shadow and stroke" ซึ่งขัดกับ v2 ข้อ 1 และ 10 (จึงเกิดคำถาม Q7)
