# คู่มือสำหรับ Agent ที่รับงาน UI ต่อ

> ใช้คู่กับ [UI_System_Plan.md](UI_System_Plan.md) แผนบอกว่า **จะสร้างอะไร** ส่วนเอกสารนี้บอก **คิดแบบไหน, ทำทีละขั้นอย่างไร และอะไรห้ามทำ**
> เขียนให้ agent ที่ไม่เคยเห็นโปรเจกต์นี้ทำตามได้ทีละบรรทัด ถ้าเอกสารนี้ไม่ได้บอก ให้ **หยุดแล้วถามผู้ใช้** อย่าเดาเอง
> ผู้ใช้สื่อสารภาษาไทย ให้ตอบเป็นภาษาไทย ส่วนโค้ดและ comment ในโค้ดเป็นภาษาอังกฤษ

---

## 0. ก่อนเริ่มทุกครั้ง (ห้ามข้าม)

1. อ่าน `CLAUDE.md`, `Docs/CodingStandards.md` และ `tasks.md` หัวข้อ 1–2 (protocol การบันทึกเวลา)
2. อ่าน `Docs/UI_System_Plan.md` หัวข้อ 9 ดูว่าผู้ใช้ตอบคำถามไหนแล้ว
   - ข้อที่ยังไม่ตอบ ให้ใช้ค่าในคอลัมน์ "แนะนำ" และจดใน `tasks.md` ว่า "ใช้ค่าแนะนำของ Qx"
   - **ยกเว้น Q10 (ไฟล์ฟอนต์)** ห้ามดาวน์โหลดเอง ถ้ายังไม่มีไฟล์ ให้ใช้ฟอนต์ TMP ตัวเริ่มต้นไปก่อน แล้วจดไว้ว่า "รอฟอนต์"
3. ดูว่า Unity Editor เปิดอยู่ไหม: `unity command editor status` ต้องได้ `"status":"ready"`
4. ใน `tasks.md` ให้เปลี่ยนขั้นที่จะทำ (เช่น `UI.2`) เป็น `[/]` พร้อม `StartedAt: YYYY-MM-DD HH:mm (UTC+7) · Agent: <ชื่อ>`
   - ดูเวลา UTC+7 ด้วย `TZ=UTC-7 date "+%Y-%m-%d %H:%M"` (ใน Git Bash ต้องเขียน `UTC-7` จริง ๆ ไม่ใช่ `UTC+7`)
5. ทำ **ทีละขั้น** (UI.1 แล้ว UI.2 …) ห้ามทำหลายขั้นพร้อมกัน และห้ามข้ามขั้น

---

## 1. ภาพรวมในหัว (Mental model)

### 1.1 จอเกมคือแผ่นใสซ้อนกัน 5 ชั้น

```
 ชั้นบนสุด  ┌─────────────────────────────────────────┐
  400       │ Overlay   : จอดำตอนเปลี่ยนโหมด (อนาคต)   │
  300       │ Popup     : Context menu, Tooltip        │  <- [UI] (ใช้ร่วมกันทุกโหมด)
  200       │ Modal     : กล่องถาม/ยืนยัน + ตัวกันคลิกใส │
  100       │ Window    : หน้าต่างลอย (Overview, Settings)│
            ├─────────────────────────────────────────┤
    0       │ HUD       : marker บนดาว, ตัวบอก throttle  │  <- อยู่ใต้ Content ของแต่ละโหมด
            ├─────────────────────────────────────────┤
 ล่างสุด    │ ฉาก 3D (อวกาศ ดาว ยาน)                     │
            └─────────────────────────────────────────┘
```

- **ตัวเลข = `Canvas.sortingOrder`** ยิ่งมากยิ่งอยู่บน ค่าเก็บเป็นค่าคงที่ใน `UILayer` ที่เดียว ห้ามพิมพ์ตัวเลขเองที่อื่น
- **HUD ไม่เคยบังหน้าต่าง** HUD มี sortingOrder 0 ส่วนหน้าต่างเริ่มที่ 100
- **HUD ไม่กันคลิก** ผู้เล่นต้องคลิกผ่าน HUD ไปสั่งยานได้ (`raycastTarget = false`)

### 1.2 ใครคุยกับใคร (ทิศทางลูกศรสำคัญที่สุด)

```
        ┌────────── Core / Data (ความจริงของเกม) ──────────┐
        │  ข้อมูลยาน ดาว เงิน ...                         │
        └───────▲──────────────────────────┬───────────────┘
   คำสั่ง (Warp, Approach)                   │ snapshot (อ่านอย่างเดียว)
                │                          ▼
        ┌───────┴──── Mode (SystemViewMode / GalaxyMapMode) ────┐
        │  อ่าน input ทั้งหมด, ถือ reference ของ UIRoot             │
        │  เปิดหน้าต่าง: ui.Open<OverviewWindow>(snapshot)         │
        │  ฟัง event จากหน้าต่าง แล้วส่งคำสั่งเข้า Core               │
        └───────┬──────────────────────────▲──────────────────────┘
                │ Open(data) / Refresh(data) │ event (WarpRequested)
                ▼                          │
        ┌───────────── หน้าต่าง (OverviewWindow : WindowUI) ────────┐
        │  แสดง data อย่างเดียว ไม่รู้จัก Ship, PlayerPilot          │
        └───────────────────────────────────────────────────────────┘
```

กฎ 3 ข้อจากภาพนี้
1. **หน้าต่างไม่เรียก gameplay เอง** ห้าม `ship.Move()` ใน window ให้ยิง event แล้วให้ mode เป็นคนทำ
2. **หน้าต่างไม่อ่านคีย์บอร์ดเอง** ห้าม `Keyboard.current` ใน UI ทั้งหมด (ปุ่มที่คลิกด้วยเมาส์ใช้ EventSystem ได้ตามปกติ)
3. **ข้อมูลไหลลงทางเดียว** mode ส่ง snapshot ลงมา หน้าต่างส่ง event ขึ้นไป

### 1.3 สีทำงานยังไง (เรื่องที่ผู้ใช้สนใจที่สุด)

```
 รูปทุกรูปเป็นสีขาว  ──>  PaletteTint (บอกว่า "ฉันคือ token Win")
                              │
            ┌─────────────────┴──────────────────┐
     ตอน Edit (ไม่ได้กด Play)               ตอนรัน (Play / Build)
     อ่านสีจาก UIPalette_Default          UIRoot อ่านสีจาก palette ที่ตั้งไว้
     (= สี Figma) แล้วเขียนลง              แล้วเขียนทับทุก PaletteTint
     Graphic.color → บันทึกลง prefab       เปลี่ยน palette = เปลี่ยนทั้งเกม
```

- ใน Hierarchy จะเห็นสี Figma เสมอ ไม่ใช่ขาวล้วน เพราะสีถูกบันทึกลง prefab ไปแล้ว
- ตอนรันใช้สีจาก config เสมอ เพราะ `UIRoot` เขียนทับตอน `Awake`
- ห้ามเขียนสีด้วยมือใน Inspector หรือในโค้ด ให้เปลี่ยน token แทน

### 1.4 หน้าต่างหนึ่งใบประกอบด้วย

```
┌ Window (RectTransform, Image token=Win, WindowUI subclass) ─────────┐
│┌ TitleBar 30px (Image token=Head) ──────────────────────────────┐ │
││ Title (TMP, token=Ink, 13)                        [−]  [×]      │ │  <- ลากที่ title bar
│└────────────────────────────────────────────────────────────────┘ │
│┌ Content (RectTransform ว่าง) ───────────────────────────────────┐ │  <- หน้าจอแต่ละหน้าใส่ของที่นี่
││                                                                  │ │
│└──────────────────────────────────────────────────────────────────┘ │
│ ResizeHandle x8 (ขอบ 4 ด้าน + มุม 4 มุม, โปร่งใส)                  │
└─────────────────────────────────────────────────────────────────────┘
```

ไม่มีเส้นขอบ, ไม่มีเงา, มุมเหลี่ยม และไม่มีไอคอนบน title bar

### 1.5 ดีไซน์อยู่ที่ไหน (FigCraft)

ดีไซน์ทั้งหมดทำใน **FigCraft** (โปรแกรมคล้าย Figma) ก่อนทำอะไรที่ "ต้องหน้าตาเหมือนดีไซน์" ให้ดูของจริงจากที่นี่ อย่าเดาจากคำบรรยาย

| อะไร | อยู่ที่ |
|---|---|
| ไฟล์ดีไซน์ | `Design/UI/AstralDeepUI.figcraft` (หน้า 01 Symbols, 02 Components, 03 HUD, 04 Windows, 05 Station) |
| ตัวสร้างไฟล์ดีไซน์ (โค้ดคือความจริง) | `Design/UI/build/*.py` โดยเฉพาะ `ui2.py` (สี ฟอนต์ ขนาด) `components.py` และ `symbols.py` |
| รูปดีไซน์แต่ละจอ (PNG 1920×1080) | `Design/UI/Exports/{Symbols,Components,HUD,Windows,Station}/` |
| กติกาและวิธีใช้ FigCraft | skill `astral-deep-ui` (`.claude/skills/` และ `.agents/skills/`) + skill `figcraft` (วิธีสั่ง CLI/MCP) |

**รูปที่ต้องเปิดเทียบในแต่ละขั้น**

| ขั้น | รูปอ้างอิง |
|---|---|
| UI.5 Window | `Exports/Components/Components_Library.png`, `Exports/Windows/*.png` |
| UI.6 Context menu, Button, Tab | `Exports/Components/Components_Library.png`, `Exports/Windows/Windows_Overview.png` |
| UI.7 HUD | `Exports/HUD/HUD_6` ถึง `HUD_10` (ตัวบอกการควบคุม), `HUD_1` ถึง `HUD_5` (marker) |
| UI.8 Overview / Settings | `Exports/Windows/Windows_Overview.png`, `Windows_Settings.png` |
| สัญลักษณ์ | `Exports/Symbols/Symbols_Game symbols.png` |

วิธีเทียบ: ตั้ง Game view เป็น 1920×1080 แล้ววางเทียบกับรูป export ทั้งขนาด ระยะห่าง สี และฟอนต์ ถ้าต่างกัน ให้ยึดรูป (และ `ui2.py`)

**Export สัญลักษณ์เป็น PNG ขาว** (ต้องทำก่อน UI.1 spike และ UI.7)
- สัญลักษณ์แต่ละตัวเป็น main component ชื่อ `Symbol/<kind>` บนหน้า 01 Symbols (รายชื่อดูได้ใน `symbols.py` `GROUPS`)
- export ทีละตัว ขนาด 64×64 พื้นโปร่งใส สี glyph เป็น **ขาว `#FFFFFF`** (ตั้งสีขาวบน instance หรือในสำเนาไฟล์ ห้ามบันทึกทับสีใน `AstralDeepUI.figcraft`)
- ใช้ FigCraft MCP (`export` / `export_assets`) หรือ `figcraft-cli export` ตามที่ skill `figcraft` บอก ไฟล์ออกใน `Design/UI/Exports/` (FigCraft เขียนได้แค่ใต้ `Design/UI`) แล้วค่อย copy เข้า `Assets/AstralDeep/UI/Textures/Symbols/`
- ตั้งชื่อไฟล์ `Symbol_<kind>.png` และตั้ง import เป็น Sprite (2D and UI)

**ห้าม**
- แก้ `AstralDeepUI.figcraft` หรือ `Design/UI/build/*.py` ถ้าผู้ใช้ไม่ได้สั่ง (งานนี้ **อ่านและ export** อย่างเดียว)
- เขียน join code หรือ host ของ FigCraft live session ลงไฟล์ เอกสาร หรือ log ใด ๆ
- ยึด `kit.py` เรื่องฟอนต์และสไตล์ เพราะเป็นของรุ่นเก่า (Noto Sans Thai, มุมโค้ง) ให้ใช้ `ui2.py` และ DESIGN.md แทน

---

## 2. กฎเหล็ก (ถ้าทำผิดข้อไหน งานนั้นถือว่าไม่ผ่าน)

| # | ห้าม | ให้ทำแทน |
|---|---|---|
| 1 | `static` field/event ที่เปลี่ยนค่าได้, singleton, `Instance` | ส่ง reference ผ่าน `[SerializeField]` (ข้ามฉากใช้ `IUIConsumer`) |
| 2 | `GameObject.Find`, `FindObjectOfType`, `FindAnyObjectByType`, tag | `GetComponentInParent`/`GetComponent` หรือ reference |
| 3 | `UnityEngine.Input` หรือ `Keyboard.current` ใน `AstralDeep.UI` | mode อ่าน input แล้วเรียกเมธอดของ UI |
| 4 | UI เรียก `Ship`, `PlayerPilot`, `WarpController` | หน้าต่างยิง event แล้ว mode รับไปทำ |
| 5 | `AstralDeep.UI` อ้างถึง GalaxyMap/SystemView/Ships | UI อ้างได้แค่ Unity packages (และ Core ถ้า Q2 อนุญาต) |
| 6 | `new Color(...)` หรือ hex สีในโค้ดหน้าจอ | `PaletteTint` + `UIColorToken` |
| 7 | เส้นขอบ (Outline), เงา (Shadow), มุมโค้ง, pill, emoji, ไอคอนในกรอบมน | แยกพื้นด้วยโทนสี (`Win`/`Head`/`Side`/`Field`) |
| 8 | สร้างฉากใหม่ทับ หรือแก้ฉากเกินจุดที่งานต้องการ | เขียน patch script เล็กผ่าน `unity command script eval --file` แตะเฉพาะ object ที่ต้องแก้ |
| 9 | เขียน `.meta` เอง | ให้ Unity import (`unity command script recompile`) |
| 10 | หลาย type ในไฟล์เดียว | 1 ไฟล์ = 1 type ชื่อไฟล์ตรงกับชื่อ type |
| 11 | แก้ไฟล์ใน `F:\GameProject\Pale Vertica` | อ่านอย่างเดียว |
| 12 | ทำเกินขั้นที่ได้รับ | ทำให้ครบขั้นนั้น แล้วหยุดรายงาน |

รูปแบบคลาส: `#region` เรียงตามนี้ `Constants → Inspector → State → Properties → Events → Unity Lifecycle → Public API → Private Methods`, ใช้ `[SerializeField] private` แบบ `_camelCase`, คลาสที่ไม่ได้ออกแบบให้สืบทอดต้องเป็น `sealed` และ public member มี `/// <summary>` หนึ่งบรรทัด (ดู CodingStandards §4–5)

---

## 3. คำศัพท์

| คำ | ความหมายในโปรเจกต์นี้ |
|---|---|
| **Mode** | `GalaxyMapMode` หรือ `SystemViewMode` เป็นเจ้าของ input และ `Content` ของตัวเอง |
| **Content** | GameObject ลูกของ mode ถูกปิดทั้งก้อนตอน mode `Exit()` |
| **`[UI]`** | root ใหม่ในฉาก ถือ `UIRoot` และ canvas Window/Modal/Popup/Overlay ไม่ถูกปิดตอนเปลี่ยนโหมด |
| **View** | หน้าอะไรก็ได้ที่เปิดหรือปิดได้ (`UIView`) |
| **Window** | หน้าต่างลอย ลากได้ ปรับขนาดได้ (`WindowUI`) |
| **Modal** | หน้าที่บังคับให้ตอบก่อน และกันคลิกส่วนอื่น (`ModalUI`) |
| **Token** | ชื่อสี เช่น `Win`, `Ink`, `Accent` ไม่ใช่ค่าสี |
| **Palette** | asset ที่บอกว่าแต่ละ token เป็นสีอะไร (`UIPalette`) |
| **Snapshot** | object ข้อมูลอ่านอย่างเดียวที่ mode ส่งให้หน้าต่าง |
| **Back chain** | ลำดับว่าอะไรถูกปิดก่อนเมื่อกด Esc |

---

## 4. คำสั่งที่ใช้บ่อย

```bash
unity command editor status                      # Editor พร้อมไหม
unity command script recompile                   # compile + import โฟลเดอร์/ไฟล์ใหม่
unity command console get                        # ดู error (ดู "consoleErrors": 0 ใน groundTruth)
unity command test run --timeout 300             # รัน EditMode tests ทั้งหมด
unity command script eval --file <path>.cs      # patch ฉาก/prefab เฉพาะจุด
unity command --query <คำ> --detail compact      # หาคำสั่ง unity ที่มี
```

ถ้า compile error: อ่าน `console get` แก้ไฟล์ที่ error ชี้ แล้วรัน `script recompile` ใหม่ ถ้าแก้ 3 รอบแล้วยังไม่หาย **ให้หยุดและรายงาน** อย่าลบไฟล์คนอื่นทิ้ง

---

## 5. งานทีละขั้น

> หลัง BOOT-1: `MainSceneBuilder`, `UIRootSetup` และ `Main.unity` เลิกใช้แล้ว ขั้นด้านล่างที่พูดถึงของเหล่านี้ ให้ใช้ patch script กับ `Boot.unity`/`Game.unity` แทน และ Play จาก `Boot.unity`

ทุกขั้นมีรูปแบบเดียวกัน: **เป้าหมาย → ไฟล์ที่สร้างหรือแก้ → โครงโค้ด → เสร็จเมื่อ**
โครงโค้ดในเอกสารนี้เป็นโครงร่าง ให้เติม region และ summary ให้ครบตามกฎ และห้ามเปลี่ยนชื่อ public API (หน้าจออื่นจะอ้างชื่อพวกนี้)

### UI.1 โมดูล `AstralDeep.UI` + spike

**เป้าหมาย:** มี assembly ว่างที่ compile ผ่าน และรู้ว่า TMP แสดงภาษาไทยได้ไหม และ SVG import ได้ไหม

1. สร้าง `Assets/AstralDeep/UI/AstralDeep.UI.asmdef`
   ```json
   {
       "name": "AstralDeep.UI",
       "rootNamespace": "AstralDeep.UI",
       "references": ["UnityEngine.UI", "Unity.TextMeshPro", "Unity.InputSystem"],
       "autoReferenced": true
   }
   ```
   (ถ้า Q2 = UI อ้าง Core ได้ ให้เพิ่ม `"AstralDeep.Core"`)
2. เพิ่ม `"AstralDeep.UI"` ใน references ของ `AstralDeep.GalaxyMap`, `AstralDeep.SystemView`, `AstralDeep.Editor` และ `AstralDeep.Tests.EditMode` (เพิ่ม `"Unity.TextMeshPro"` ใน Editor และ Tests ด้วย)
3. เพิ่มแถว `AstralDeep.UI` ในตาราง asmdef ของ `Docs/Architecture.md` §3 และ `Docs/CodingStandards.md` §1 พร้อมแถวของโมดูลอื่นที่ได้ reference ใหม่
4. **Spike ภาษาไทย:** สร้าง TMP Font Asset จากฟอนต์ที่มี (Bai Jamjuree ถ้าผู้ใช้ให้มาแล้ว) ใส่ข้อความ `ออกบิน ห้องบรรทุก ผู้เล่น ปุ่ม` แล้ว screenshot ดูว่าสระบน (◌ิ ◌ี) และวรรณยุกต์ (◌่ ◌้) ไม่ชนกัน จดผลใน `tasks.md`
5. **Spike SVG:** export สัญลักษณ์ 1 ตัวเป็น SVG จาก FigCraft (วิธีดูข้อ 1.5) ใส่ `UI/Textures/Symbols/` ดูว่า Unity import เป็น Sprite ได้ไหม จดผล ถ้าไม่ได้ให้ใช้ PNG
6. **เสร็จเมื่อ:** recompile ผ่าน, test เดิมผ่านทั้งหมด และมีผล spike 2 ข้อใน `tasks.md`

### UI.2 Palette

**ไฟล์:** `UI/Scripts/Palette/UIColorToken.cs`, `UIPalette.cs`, `IPaletteSource.cs`, `PaletteTint.cs`, `UI/Settings/UIPalette_Default.asset`, `Editor/UI/PaletteEditorRefresher.cs`, `Tests/EditMode/UI/UIPaletteTests.cs`

```csharp
public enum UIColorToken { Win, Head, Side, Field, Row, Slot, Btn, Ink, Mute, Dim, Accent, Selection, Coral }

[CreateAssetMenu(menuName = "Astral Deep/UI/Palette")]
public sealed class UIPalette : ScriptableObject
{
    // Inspector: one Color field per token EXCEPT Selection, defaults = DESIGN.md hex
    [SerializeField] private Color _win = Hex("#141417");
    // ... _head #1A1A1E, _side #111114, _field #0C0C0E, _row #18181C, _slot #1D1D22,
    //     _btn #26262C, _ink #E9E9EC, _mute #9A9AA4, _dim #5E5E68, _accent #8B6CFF, _coral #E07A6A
    [SerializeField, Range(0f, 1f)] private float _selectionAlpha = 0.22f;

    public event Action Changed;                       // instance event, not static
    public Color Resolve(UIColorToken token);          // Selection = accent with alpha _selectionAlpha
    private void OnValidate() => Changed?.Invoke();
}

public interface IPaletteSource { UIPalette Palette { get; } }

[ExecuteAlways, RequireComponent(typeof(Graphic))]
public sealed class PaletteTint : MonoBehaviour
{
    [SerializeField] private UIColorToken _token;
    [SerializeField, Range(0f, 1f)] private float _alpha = 1f;

    public UIColorToken Token { get; set; }            // setter calls Apply with last palette
    public void Apply(UIPalette palette)
    {
        Color color = palette.Resolve(_token);
        color.a *= _alpha;
        var graphic = GetComponent<Graphic>();
        if (graphic.color != color) graphic.color = color;   // only write when different (no dirty spam)
    }
    // OnEnable/OnValidate in edit mode: palette = GetComponentInParent<IPaletteSource>()?.Palette
    //   ?? EditorPreviewPalette (see below); if found -> Apply
}
```

- **palette preview ตอน edit:** ใน `PaletteTint` ให้มี `#if UNITY_EDITOR` ที่โหลด `Assets/AstralDeep/UI/Settings/UIPalette_Default.asset` ด้วย `UnityEditor.AssetDatabase.LoadAssetAtPath` (ห้ามเก็บใน static field ที่เปลี่ยนค่า ให้โหลดใหม่ทุกครั้ง หรือ cache ใน field ของ instance)
- **`PaletteEditorRefresher`** (Editor): เมื่อ `UIPalette_Default` ถูกแก้ ให้หา `PaletteTint` ทุกตัวในฉากและ prefab stage ที่เปิดอยู่ แล้วเรียก `Apply` (ใน editor ใช้ `Object.FindObjectsByType` ได้ เพราะเป็นเครื่องมือ editor ไม่ใช่ gameplay)
- สร้าง asset: `unity command` หรือเขียน editor script สั้น ๆ ที่ `ScriptableObject.CreateInstance<UIPalette>()` แล้ว `AssetDatabase.CreateAsset`

**Tests (อย่างน้อย):**
- `Resolve(Win)` == `#141417`
- `Resolve(Selection)` มี rgb เท่ากับ accent และ alpha 0.22
- เปลี่ยน accent แล้ว `Selection` เปลี่ยนตาม
- `Apply` สองครั้งด้วยสีเดิมไม่เปลี่ยน `graphic.color` (ใช้ GameObject + Image ใน test)

**เสร็จเมื่อ:** test ผ่าน และใส่ `Image` + `PaletteTint(token=Accent)` ในฉากแล้วเห็นสีม่วง `#8B6CFF` ทันทีโดยไม่ต้องกด Play

### UI.3 `UIRoot` + layer + ฉาก

**ไฟล์:** `UI/Scripts/Core/UILayer.cs`, `UIRoot.cs`, แก้ `Editor/MainSceneBuilder.cs`

```csharp
public static class UILayer   // constants only = allowed
{
    public const int Hud = 0, Window = 100, Modal = 200, Popup = 300, Overlay = 400;
    public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
}

public sealed class UIRoot : MonoBehaviour, IPaletteSource
{
    [SerializeField] private UIPalette _palette;
    [SerializeField] private RectTransform _windowLayer, _modalLayer, _popupLayer, _overlayLayer;
    public UIPalette Palette => _palette;
    public void SetPalette(UIPalette palette);        // store + ApplyPalette(transform) + raise PaletteChanged
    public void ApplyPalette(Transform root);         // GetComponentsInChildren<PaletteTint>(true) -> Apply
    public event Action<UIPalette> PaletteChanged;    // HUD canvases of modes listen to this
    private void Awake() => ApplyPalette(transform);
}
```

**MainSceneBuilder:** เพิ่ม `CreateUIRoot()` แล้วเรียกก่อน `CreateGalaxyMap()`
- สร้าง GameObject `[UI]` + `UIRoot`
- ลูก 4 ตัว: `WindowLayer`, `ModalLayer`, `PopupLayer`, `OverlayLayer`
  - แต่ละตัวเป็น Canvas แบบ ScreenSpaceOverlay ตั้ง `sortingOrder` จาก `UILayer`
  - มี `CanvasScaler` (ScaleWithScreenSize, 1920×1080, match 0.5) และ `GraphicRaycaster`
- ผูก `_palette` = `UIPalette_Default`
- ส่ง `UIRoot` ให้ทั้งสองโหมด: เพิ่ม `[SerializeField] private UIRoot _ui;` ใน `GalaxyMapMode` และ `SystemViewMode` แล้วใช้ `SetReference(mode, "_ui", uiRoot)` (helper มีอยู่แล้วในไฟล์นั้น)
- canvas HUD เดิม (`MapCanvas`, `OrderCanvas`) ให้ตั้ง `sortingOrder = UILayer.Hud` และ `CanvasScaler` ตามข้างบนด้วย

**เสร็จเมื่อ:** Build Main Scene แล้ว Hierarchy มี `[UI]` + canvas 4 ชั้นตามลำดับ, กด Play แล้ว Console ไม่มี error และเปลี่ยนโหมดไปมาได้เหมือนเดิม

### UI.4 View base, registry, WindowStack, back chain

**ไฟล์:** `UI/Scripts/Core/UIView.cs`, `WindowUI.cs`, `WindowUI{T}.cs` (ชื่อไฟล์ `WindowUIOfT.cs` ถ้า Unity บ่นเรื่องชื่อ), `ModalUI.cs`, `UIViewRegistry.cs`, `UIViewEntry.cs`, `WindowStack.cs`, `Tests/EditMode/UI/WindowStackTests.cs`

```csharp
public abstract class UIView : MonoBehaviour
{
    private bool _isInitialized;
    public bool IsOpen => gameObject.activeSelf;
    public object Owner { get; internal set; }        // the mode that opened it (for CloseOwnedBy)
    public event Action<UIView> Opened, Closed;

    public void Open(object data = null)
    {
        if (!_isInitialized) { _isInitialized = true; OnInitialize(); }
        gameObject.SetActive(true);
        OnOpen(data);
        Opened?.Invoke(this);
    }
    public void Refresh(object data) { if (IsOpen) OnRefresh(data); }
    public void Close()
    {
        if (!IsOpen) return;
        OnClose();
        gameObject.SetActive(false);
        Closed?.Invoke(this);
    }
    protected virtual void OnInitialize() { }
    protected virtual void OnOpen(object data) { }
    protected virtual void OnRefresh(object data) => OnOpen(data);
    protected virtual void OnClose() { }
}

public abstract class WindowUI<TData> : WindowUI
{
    protected sealed override void OnOpen(object data) => OnOpen((TData)data);
    protected abstract void OnOpen(TData data);
}
```

- **`UIViewRegistry` (SO):** `List<UIViewEntry>` โดย entry = `UIView Prefab`, `bool AllowMultiple`, `bool DestroyOnClose` และ layer คำนวณจากชนิด (Modal → ModalLayer, Window → WindowLayer)
- **`UIRoot` เพิ่ม:** `Open<T>(object data = null, object owner = null)`, `Close<T>()`, `IsOpen<T>()`, `Toggle<T>(…)`, `CloseOwnedBy(object owner)`, `TryConsumeBack()`, `IsPointerOverUI`
  - `Open<T>`: หา entry ที่ prefab มี component `T` → ถ้ายังไม่มี instance ให้ `Instantiate` ใต้ layer ที่ถูก แล้ว `ApplyPalette(instance.transform)` → `Owner = owner` → `Open(data)` → `WindowStack.Focus`
  - `IsPointerOverUI`: ใช้ `EventSystem.current.RaycastAll` (ดูแนวจาก Pale Vertica `UIManager.IsPointerOverUI`) แต่ให้นับเฉพาะผลที่อยู่ใต้ `[UI]` (HUD ไม่นับ)
- **`WindowStack`** เป็น class C# ธรรมดา (ไม่ใช่ MonoBehaviour) จึง test ได้: `Push(view)`, `Focus(view)`, `Remove(view)`, `Top`, `TopModal`
- **`TryConsumeBack()`** (ค่าตาม Q8 ที่แนะนำ):
  ```
  if context menu open  -> close it, return true
  if a modal is open and closeOnBack -> close top modal, return true
  return false          // windows are NOT closed by Esc
  ```
- **ต่อเข้า mode:** ใน `SystemViewMode` ตรงที่อ่าน `_input.ExitSystem.WasPressedThisFrame()` ให้เช็ก `_ui.TryConsumeBack()` ก่อน ถ้าได้ `true` ให้ถือว่า Esc ถูกใช้ไปแล้ว (ไม่ยกเลิกคำสั่งและไม่ออกจากระบบดาว) และทำแบบเดียวกันใน `GalaxyMapMode` ถ้ามี Esc
- **คลิกในโลก:** ทุกที่ที่ mode ใช้คลิกซ้ายสั่งยานหรือเลือกกาแล็กซี ให้ข้ามถ้า `_ui.IsPointerOverUI`
- **ปิดตอนออกโหมด:** ใน `Exit()` ของแต่ละ mode เรียก `_ui.CloseOwnedBy(this)`

**Tests:** focus แล้วตัวนั้นเป็น `Top`, ปิดตัวบนแล้ว `Top` เป็นตัวก่อนหน้า, back chain ปิด modal ก่อน และคืน `false` เมื่อมีแต่ window

**เสร็จเมื่อ:** test ผ่าน และใน Play กด Esc ตอนไม่มี UI แล้วพฤติกรรมเดิมยังทำงาน (ยกเลิกคำสั่งหรือกลับแผนที่)

### UI.5 Window chrome + template

**ไฟล์:** `UI/Scripts/Window/WindowChrome.cs`, `WindowDragArea.cs`, `WindowResizeHandle.cs`, `WindowLayoutMemory.cs`, `UI/Prefabs/Window/Window.prefab`, `Editor/UI/WindowTemplateMenu.cs`

- **โครง prefab:** ตามรูปในข้อ 1.4 วาง element ใน prefab ที่แก้ได้ (CodingStandards §12: ไม่มี builder ที่เป็นเจ้าของ layout)
- **`WindowDragArea`** (บน TitleBar): `IBeginDragHandler`/`IDragHandler` ขยับ `WindowUI` ทั้งใบ clamp ให้ title bar อยู่ในจอ และคลิกแล้ว Focus (ดูแนวจาก `UIBaseView.OnBeginDrag/OnDrag` ของ Pale Vertica)
- **`WindowResizeHandle`**: 8 ตัว แต่ละตัวมี `Vector2Int _edge` (เช่น (1,-1) คือมุมขวาล่าง) ขยายขนาดตามเมาส์ ไม่เล็กกว่า `_minSize` และฝั่งตรงข้ามต้องอยู่ที่เดิม
- **ปุ่ม −**: `Minimise()` ซ่อน `Content` และ resize handle จำความสูงเดิม แล้วตั้งความสูง = 30 กดอีกครั้งเพื่อ `Restore()`
- **ปุ่ม ×**: `Close()`
- **คลิกที่ไหนในหน้าต่างก็ได้** → `Focus()` (ใช้ `IPointerDownHandler` บน root)
- **แสดง focus** (Q7 แนะนำ): title bar ของหน้าต่าง focus ใช้ token `Head` และ title ใช้ `Ink` ส่วนหน้าต่างอื่นใช้ `Win` และ `Mute` สลับด้วย `PaletteTint.Token`
- **`WindowLayoutMemory`**: เก็บ `Dictionary<Type, Rect>` ไว้ใน `UIRoot` (instance ไม่ใช่ static) เปิดใหม่แล้วกลับไปตำแหน่งเดิม
- **เมนู `Astral Deep/UI/Create Window...`**: รับชื่อ (เช่น `Overview`) กับโมดูล (`SystemView`/`GalaxyMap`) แล้วสร้าง
  1. `<Module>/Scripts/UI/<Name>Window.cs` จาก template ข้างล่าง
  2. prefab variant ของ `Window.prefab` ที่ `<Module>/Prefabs/UI/<Name>Window.prefab`
  3. entry ใน `UIViewRegistry`

  ```csharp
  namespace AstralDeep.<Module>
  {
      /// <summary><Name> window.</summary>
      public sealed class <Name>Window : WindowUI<<Name>WindowData>
      {
          #region Events
          // public event Action<int> SomethingRequested;   // UI -> mode, never call gameplay here
          #endregion

          #region Unity Lifecycle
          #endregion

          #region Public API
          #endregion

          #region Private Methods
          protected override void OnOpen(<Name>WindowData data)
          {
              Title = "<Name>";
              // fill Content from data only
          }
          #endregion
      }
  }
  ```

**เสร็จเมื่อ:** สร้าง `TestWindow` ด้วยเมนู แล้วเปิดด้วยปุ่มทดสอบ (ใส่ชั่วคราวใน mode แล้วลบออกก่อนจบขั้น) ต้องลาก, resize, ย่อ, คืน, ปิด และเปิดใหม่ที่เดิมได้ทั้งหมด Console ไม่มี error

### UI.6 Context menu + widgets

**ไฟล์:** `UI/Scripts/ContextMenu/ContextMenuUI.cs`, `ContextMenuEntry.cs`, `ContextMenuItemView.cs`, `UI/Scripts/Widgets/UIButton.cs`, `UITab.cs`, prefab ของแต่ละตัว

```csharp
public readonly struct ContextMenuEntry
{
    public static ContextMenuEntry Item(string label, Action onClick, bool isEnabled = true, string disabledReason = null);
    public static ContextMenuEntry Separator();   // 6 px gap, no line
}
// UIRoot.ContextMenu.Show(Vector2 screenPosition, IReadOnlyList<ContextMenuEntry> entries); .Hide(); .IsOpen
```

- อยู่ใน `PopupLayer` มีตัวเดียว ปรับตำแหน่งให้อยู่ในจอ
- ปิดเมื่อคลิกนอกเมนู (ใช้ blocker โปร่งใสเต็มจอใต้เมนู) หรือเมื่อเลือกรายการ
- รายการ: พื้นปกติ `Win`, hover เป็น `Selection`, ข้อความ `Ink` และรายการที่ใช้ไม่ได้เป็น `Dim` + เหตุผลเป็น `Coral`
- `UIButton` State `Primary` (พื้น `Accent`, ตัวหนังสือ `Ink`), `Secondary` (`Btn`/`Ink`), `Disabled` (`Btn`/`Dim`)
- `UITab` State `Active` (`Selection`/`Ink`) และ `Default` (`Field`/`Mute`)

**เสร็จเมื่อ:** คลิกขวาในหน้าต่างทดสอบแล้วเมนูขึ้น เลือกรายการแล้ว callback ทำงาน, กด Esc แล้วเมนูปิดโดยไม่ไปยกเลิกคำสั่งยาน

### UI.7 HUD + ย้าย HUD เดิม

**ไฟล์:** `UI/Scripts/Hud/HudCanvas.cs`, `HudMarker.cs`, `HudFollow.cs`, `HudFade.cs` แล้วแก้ `SystemView/Scripts/MoveOrderHud.cs`, `GalaxyMap/Scripts/GalaxyNameLabel.cs` และ `MainSceneBuilder.cs`

- **`HudFollow`**: `SetTarget(Func<Vector3> worldPosition, Camera camera, Vector2 pixelOffset)` และใน `LateUpdate` แปลงด้วย `camera.WorldToScreenPoint` ถ้า `z < 0` (อยู่หลังกล้อง) ให้ซ่อน
- **`HudMarker`**: `HudFollow` + Image สัญลักษณ์ + TMP ชื่อ + TMP ระยะ (ข้อความระยะ mode ส่งมาเป็น string ที่ผ่าน `DistanceUnits.Format()` แล้ว UI ห้ามต่อ "m" เอง)
- **`HudFade`**: `Ping()` = โผล่ทันที, ค้าง 2 วินาทีหลัง Ping ครั้งสุดท้าย แล้วจางใน 0.4 วินาที (`CanvasGroup.alpha`, ใช้ `Time.unscaledDeltaTime`) และ `IsPinned` = ไม่จางเลย
- **กล้องที่ถูกต้อง:** ดาวอยู่ใน scaled space ให้ใช้ `ScaledSpaceCamera` ส่วนยานและจุดหมายใช้ `SystemCamera` ถ้าใช้ผิดตัว marker จะอยู่ผิดที่
- **ย้าย `MoveOrderHud`**:
  1. เปลี่ยน `Text` เป็น `TMP_Text`
  2. ทุกข้อความใส่ `PaletteTint` (ตัวเลข `Ink`, ข้อความรอง `Mute`, prompt `Accent`)
  3. readout ความเร็วและโหมดถึงจุดหมาย ย้ายจากมุมซ้ายล่างไปลอยข้างยานด้วย `HudFollow`
  4. ใส่ `HudFade` ให้ `Ping()` ทุกครั้งที่ W/S/Tab ถูกกด
  5. แถบ throttle แนวตั้ง: fill `Accent` = throttle และขีด `Ink` = ความเร็วตอนนี้ (ดู DESIGN.md "W/S throttle")
- `GalaxyNameLabel` เปลี่ยนเป็น TMP + `PaletteTint(Ink)`

**เสร็จเมื่อ:** บินแล้วกด W ตัวเลขความเร็วโผล่ข้างยาน ค้าง 2 วินาทีแล้วจาง, ไม่มีอะไรติดขอบจอ, test เดิมผ่าน และ Console ไม่มี error

### UI.8 หน้าจอจริงหน้าแรก

- **Overview** (`SystemView/Scripts/UI/OverviewWindow.cs`):
  - `OverviewWindowData` = list ของ (ชื่อ, `CelestialKind`, ข้อความระยะ, id)
  - `SystemViewMode` สร้าง data จาก `CelestialBody` + `SystemSpace` แล้วเรียก `Refresh` ทุก 0.5 วินาทีขณะเปิดอยู่
  - คลิกขวาที่แถวเปิด context menu `Warp to` → event `WarpRequested(id)` → mode เรียก `WarpController.TryBegin`
  - ปุ่มเปิดหน้าต่าง: เพิ่ม action ใน `SystemViewInput` (ถามผู้ใช้ว่าใช้ปุ่มอะไร) แล้ว mode เรียก `_ui.Toggle<OverviewWindow>(data, this)`
- **Settings**: รอคำตอบ Q2 ก่อน ห้ามเริ่มถ้ายังไม่ได้คำตอบ

---

## 6. หลังจบแต่ละขั้น (Checklist)

- [ ] `unity command script recompile` ได้ `up_to_date` หรือ success และไม่มี error
- [ ] `unity command test run` ผ่านทั้งหมด (จดจำนวน เช่น 41/41)
- [ ] กด Play ใน `Assets/AstralDeep/Scenes/Boot.unity` ลองสิ่งที่ทำในขั้นนั้น แล้ว `console get` ต้องได้ `consoleErrors: 0`
- [ ] เปลี่ยนโหมด GalaxyMap ↔ SystemView ไปกลับ 1 รอบแล้วไม่มี error (หน้าต่างของโหมดต้องปิดเอง)
- [ ] `grep -rn "Keyboard.current\|FindObjectOfType\|FindAnyObjectByType\|GameObject.Find\|static event" Assets/AstralDeep/UI` ต้องไม่เจออะไร
- [ ] `grep -rn "new Color(" Assets/AstralDeep/UI/Scripts Assets/AstralDeep/*/Scripts/UI` เจอได้แค่ใน `UIPalette.cs`
- [ ] ใน `tasks.md` เปลี่ยนเป็น `[?]` + `CompletedAt` + ไฟล์ที่แตะ แล้วเปลี่ยนเป็น `[x]` + `VerifiedAt` เมื่อผ่าน (หรือ `[!]` + อาการ)
- [ ] เพิ่มแถวใน `Agent Timestamp Audit Log`
- [ ] ถ้าเปลี่ยน API หรือตัดสินใจอะไรต่างจากแผน ให้แก้ `Docs/UI_System_Plan.md` ด้วย

---

## 7. ความผิดพลาดที่น่าจะเจอ

| อาการ | สาเหตุ | แก้ |
|---|---|---|
| หน้าต่างขาวล้วนใน Play | ลืม `ApplyPalette` หลัง `Instantiate` | เรียก `_ui.ApplyPalette(instance.transform)` ใน `Open<T>` |
| ฉาก/prefab ขึ้น `*` (dirty) ตลอดเวลา | `PaletteTint` เขียนสีทุกครั้ง | เขียนเฉพาะ `graphic.color != color` |
| คลิกปุ่มในหน้าต่างแล้วยานบินไปด้วย | mode ไม่เช็ก `IsPointerOverUI` | เช็กก่อนรับคลิกในโลกทุกจุด |
| กด Esc ปิดเมนูแล้วออกจากระบบดาวด้วย | mode ไม่เรียก `TryConsumeBack()` ก่อน | เรียกก่อนเสมอ ถ้าได้ `true` ให้จบ |
| HUD บังหน้าต่าง | HUD canvas ไม่ได้ตั้ง `sortingOrder` | ใช้ `UILayer.Hud` |
| HUD กันคลิก | `raycastTarget = true` บน Image/TMP ใน HUD | ตั้ง `false` ยกเว้น marker ที่ตั้งใจให้คลิก |
| marker ดาวอยู่ผิดที่ | ใช้กล้องผิดตัว | ดาวใช้ `ScaledSpaceCamera` |
| compile error "type exists in both assemblies" | ลืม namespace | ใช้ `namespace AstralDeep.UI` หรือ namespace ของโมดูล |
| `Cannot cast` ตอน `Open` | ส่ง data ผิด type ให้ `WindowUI<T>` | ส่ง type ที่หน้าต่างประกาศไว้ |
| หน้าต่างค้างตอนกลับแผนที่ | ลืม `CloseOwnedBy(this)` ใน `Exit()` | เพิ่มใน `Exit()` |
| ภาษาไทยสระลอยหรือซ้อนกัน | TMP Font Asset ไม่มี glyph หรือ font feature | จดลง `tasks.md` แล้วถามผู้ใช้ อย่าเปลี่ยนฟอนต์เอง |

---

## 8. เมื่อไหร่ต้องหยุดแล้วถามผู้ใช้

- ต้องเปลี่ยนการอ้างอิงของ asmdef ที่ไม่ได้อยู่ในแผน
- ต้องเลือกปุ่มลัด (hotkey) ใหม่
- ดีไซน์ใน `Design/UI/DESIGN.md` ไม่ได้บอกขนาด สี หรือพฤติกรรมของสิ่งที่กำลังทำ
- เอกสารสองฉบับขัดกัน (เช่น `tasks.md` SYS-A.3 กับ DESIGN.md ดูท้ายแผน) ให้ยึด DESIGN.md แล้วแจ้งผู้ใช้
- test เดิมที่ไม่เกี่ยวกับงานพัง
- แก้ compile error ครบ 3 รอบแล้วยังไม่ผ่าน

ถามทีละคำถามสั้น ๆ เป็นภาษาไทย บอกตัวเลือกพร้อมตัวที่แนะนำ
