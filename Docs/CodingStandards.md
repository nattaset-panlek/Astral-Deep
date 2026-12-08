# Astral Deep RENEW: กฎการเขียนโค้ด

ใช้กับโค้ด C# ทุกไฟล์ใน `Assets/Scripts/` ถ้ากฎข้อไหนไม่เหมาะกับงานจริง ให้แก้ที่เอกสารนี้ก่อน แล้วค่อยเขียนโค้ดแบบใหม่

ภาพรวมระบบอยู่ใน [Architecture.md](Architecture.md)

---

## 1. โฟลเดอร์และ Assembly

```
Assets/
  Scripts/<Module>/  สคริปต์และ .asmdef ของแต่ละ module
    Core/            เปลี่ยนโหมด และของที่ทุกโหมดใช้ร่วมกัน (เช่น OrbitCamera)
    Data/            คลาสข้อมูลจาก JSON และ GalaxyDatabase
    GalaxyMap/       โหมดแผนที่
    SystemView/      โหมดในระบบดาว
    Ships/           คลาสแม่ของยาน (Ship) และยานแต่ละแบบ ไม่อ่าน input ไม่รู้ว่าใครขับ
    UI/              ชุด UI กลางที่ทั้งสองโหมดใช้ร่วมกัน
    MainMenu/ Sandbox/
    Editor/          เครื่องมือใน Editor (ไม่ถูก build ลงเกม)
    Tests/           EditMode tests
  Resources/UI/      prefab UI ทั้งหมด: Core/ Pages/ Windows/ Modals/ Items/ Hud/
  Addressable/       เนื้อหาที่เกมโหลด: Data/*.json, Models, Ships, Skins, Textures
  AstralDeep/        scene และ art (Materials, Textures, Models, Shaders, Fonts, Settings, prefab ที่ไม่ใช่ UI)
```

- **1 module = 1 โฟลเดอร์ = 1 `.asmdef`** ชื่อ assembly คือ `AstralDeep.<Module>` เช่น `AstralDeep.GalaxyMap`
- สคริปต์ห้ามอยู่นอก `Assets/Scripts/` · ใน module แยกโฟลเดอร์ย่อยตามหน้าที่ · prefab UI ใหม่ไว้ใน `Assets/Resources/UI/<ชนิด>/` · JSON ไว้ใน `Assets/Addressable/Data/`
- **ห้าม** `GalaxyMap` และ `SystemView` อ้างถึงกัน ถ้าต้องใช้ของร่วมกัน ให้เก็บชุด UI กลางใน `AstralDeep.UI` และเก็บ logic หรือข้อมูลร่วมใน `Core` หรือ `Data`

| Assembly | อ้างถึงได้ |
|---|---|
| `AstralDeep.Data` | - |
| `AstralDeep.Core` | Data, Input System |
| `AstralDeep.UI` | Core, UnityEngine.UI, Unity.TextMeshPro, Input System |
| `AstralDeep.GalaxyMap` | Core, Data, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro |
| `AstralDeep.Ships` | - |
| `AstralDeep.SystemView` | Core, Data, Ships, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro, Unity.Mathematics |
| `AstralDeep.Editor` | Core, Data, Ships, GalaxyMap, SystemView, AstralDeep.UI, Input System, UnityEngine.UI, Unity.TextMeshPro, URP/Core Runtime (เฉพาะ Editor) |
| `AstralDeep.Tests.EditMode` | Core, Data, Ships, SystemView, AstralDeep.UI, UnityEngine.UI, Unity.TextMeshPro, Unity.Mathematics, Unity Test Runner (เฉพาะ Editor) |

## 2. ไฟล์และ namespace

- **1 ไฟล์ = 1 type** และชื่อไฟล์ต้องตรงกับชื่อ type (Unity บังคับสำหรับ MonoBehaviour)
- namespace ตรงกับ assembly: `AstralDeep.Core`, `AstralDeep.Data`, `AstralDeep.GalaxyMap`, `AstralDeep.SystemView`
- `using` เรียง `System` ก่อน แล้วตามด้วย `UnityEngine` แล้วจึงเป็น namespace ของเกม

## 3. การตั้งชื่อ

| สิ่งที่ตั้งชื่อ | รูปแบบ | ตัวอย่าง |
|---|---|---|
| class, struct, enum, method, property, event | `PascalCase` | `GalaxyMapSpawner`, `EnterSystem()` |
| interface | `I` + `PascalCase` | `IGameMode` |
| field แบบ private (รวม `[SerializeField]`) | `_camelCase` | `_orbitRadius` |
| ค่าคงที่ (`const`, `static readonly`) | `PascalCase` | `DefaultZoom` |
| parameter, ตัวแปรในเมธอด | `camelCase` | `galaxyIndex` |
| bool | ขึ้นต้นด้วย `Is`, `Has`, `Can` | `IsActive`, `HasSelection` |
| event | ชื่อเหตุการณ์แบบอดีต | `Selected`, `ModeChanged` |
| GameObject ในฉากที่เป็น root ของระบบ | `[ชื่อระบบ]` | `[Core]`, `[GalaxyMap]` |

- ใช้ภาษาอังกฤษสะกดถูกในชื่อทั้งหมด (`Galaxy` ไม่ใช่ `Glaxy`, `Inventory` ไม่ใช่ `Invetory`)
- ห้ามต่อท้ายชื่อด้วย `_` (เช่น `animator_`) และห้ามใช้ชื่อย่อที่ไม่ใช่มาตรฐาน
- ชื่อบอกหน้าที่: `GalaxySelector` ดีกว่า `MapControl`

## 4. ลำดับในคลาส และ `#region`

ทุก MonoBehaviour เรียงส่วนตามลำดับนี้ และครอบแต่ละส่วนด้วย `#region` (ข้ามส่วนที่ไม่มี)

```csharp
public sealed class Example : MonoBehaviour
{
    #region Constants
    #endregion

    #region Inspector
    [SerializeField] private float _speed = 5f;
    #endregion

    #region State
    private bool _isRunning;
    #endregion

    #region Properties
    public bool IsRunning => _isRunning;
    #endregion

    #region Events
    public event Action Started;
    #endregion

    #region Unity Lifecycle
    private void Awake() { }
    private void Update() { }
    #endregion

    #region Public API
    public void Run() { }
    #endregion

    #region Private Methods
    #endregion
}
```

คลาสข้อมูลเล็กๆ (เช่น DTO ใน `Data`) ไม่ต้องใช้ region

## 5. Inspector และ field

- field ที่ต้องตั้งค่าใน Inspector ให้ใช้ `[SerializeField] private` **ห้ามใช้ `public` field**
- ให้ภายนอกอ่านค่าผ่าน property แบบอ่านอย่างเดียว เช่น `public int Count => _count;`
- ใส่ `[Tooltip]` เมื่อชื่อ field ไม่ได้บอกหน่วยหรือความหมายชัดเจน
- ใส่ `[Min]` หรือ `[Range]` เมื่อค่ามีขอบเขต
- คลาสที่ไม่ได้ออกแบบให้สืบทอด ให้ใส่ `sealed`

## 6. การอ้างอิงระหว่างกัน

- **ห้ามใช้** `GameObject.Find`, `FindObjectOfType` หรือ `SendMessage` ใน `Update` ให้ผูกผ่าน Inspector (ข้ามฉากใช้ `IUIConsumer` หรือ `Initialize(...)`)
- ห้ามระบุชนิด object ด้วย tag หรือชื่อ ให้เช็กจาก component แทน เช่น `TryGetComponent<GalaxyMarker>()`
- ห้ามใช้ static state ที่เปลี่ยนค่าได้ (static event หรือ singleton) ให้ส่ง reference ผ่าน `Initialize(...)` · ข้อยกเว้นเดียวคือ `Core/GameData` (ทางเข้าข้อมูล item และของผู้เล่น ไม่เก็บข้อมูลเอง)
- โหมดคุยกันผ่าน `GameModeManager` เท่านั้น

## 7. Input

- ใช้ **Input System** เท่านั้น ห้ามใช้ `UnityEngine.Input`
- แต่ละโหมดมี action map ของตัวเอง (เช่น `GalaxyMapInput`) ตอน `Enter()` ให้เปิด และตอน `Exit()` ให้ปิด
- คลาสอื่นไม่อ่าน input เอง ให้โหมดอ่าน input แล้วส่งค่าต่อ เช่น `OrbitCamera.Tick(command)`

## 8. ความสุ่ม

- สิ่งที่สร้างจากข้อมูลกาแล็กซีต้องใช้ `System.Random` ที่ seed จากข้อมูล ห้ามใช้ `UnityEngine.Random` เข้าระบบดาวเดิมกี่ครั้งต้องได้ผลเหมือนเดิมทุกครั้ง
- แปลงตัวเลขจาก string ด้วย `CultureInfo.InvariantCulture` เสมอ

## 8.1 หน่วยระยะ

- **1 Unity unit = 1 เมตร** กำหนดไว้ที่เดียวใน `Core/DistanceUnits` ระยะ ความเร็ว และ stat ทุกตัวเก็บเป็น Unity unit
- ข้อความที่ผู้เล่นเห็นต้องผ่าน `DistanceUnits.Format()` ห้ามต่อ "m" เอง
- ตัวหนังสือที่ผู้เล่นอ่านเป็น Screen Space UI ส่วนเส้นและรูปทรงในโลกเป็น World Space

## 9. Comment

- เขียน comment เฉพาะ **เหตุผล** ที่อ่านจากโค้ดไม่ออก ไม่ต้องอธิบายว่าโค้ดทำอะไร
- เมธอดหรือ property ที่เป็น `public` ให้มี `/// <summary>` หนึ่งบรรทัด
- ภาษาอังกฤษในโค้ด และภาษาไทยในเอกสาร `Docs/`
- ทางลัดที่รู้ข้อจำกัด ให้เขียนเป็น `// shortcut: <ข้อจำกัด>, <เมื่อไหร่ควรทำให้ดีขึ้น>`

## 10. Test และการตรวจ

- logic ที่ไม่ขึ้นกับฉาก (เช่น อ่าน JSON หรือสร้างระบบดาวจาก seed) ต้องมี EditMode test ใน `Tests/`
- ก่อนบอกว่างานเสร็จ ต้องผ่าน 3 อย่าง: compile ไม่มี error, test ผ่าน และกด Play ใน `Scenes/Boot.unity` แล้ว Console ไม่มี error

## 11. ฉาก

- `Scenes/Boot.unity` เก็บของที่อยู่ตลอด (`[Core]`, `[UI]`, `[Overlay]`) ส่วน `MainMenu.unity` และ `Game.unity` ถูกโหลดซ้อน
- ฉากถูกปรับค่าด้วยมือ ไม่มีตัวสร้างฉากใหม่ ถ้าต้องเพิ่มหรือผูก component ให้เขียน patch script เล็กๆ (`unity command script eval --file`) แตะเฉพาะ object ที่ต้องแก้ แล้ว save

## 12. UI (กฎบังคับ ห้ามฝ่าฝืน)

**หน้าตา UI อยู่ใน prefab ที่เปิดแก้ใน Editor ได้ โค้ดมีหน้าที่แค่ใส่ข้อมูลและรับ event**

- ทุก page, window, modal และ HUD เป็น prefab ที่วาง element, anchor, layout และ component ครบใต้ Canvas
- **ห้าม** โค้ด runtime สร้างชิ้นส่วน UI: ไม่ใช้ `new GameObject`, `AddComponent<Image / TMP_Text / Button / Slider / ScrollRect / LayoutGroup ...>` หรือ factory ที่สร้าง UI จากโค้ด
- **ห้าม** กำหนดตำแหน่งหรือขนาด UI เป็นตัวเลขในโค้ด เพื่อจัดหน้า (ของที่ต้องตามเมาส์หรือตามวัตถุในโลก ขยับตำแหน่งได้)
- ผูก element ด้วย `[SerializeField]` และผูก `onClick` ในโค้ดของ view นั้น
- ของที่จำนวนไม่คงที่ (แถว save, การ์ดยาน, แถวปุ่ม) ทำเป็น prefab ย่อยที่มี view component ของตัวเอง แล้ว `Instantiate` ใต้ container ที่มี LayoutGroup
- หลายหน้าในหน้าต่างเดียว (เช่น Settings) ให้วางครบใน prefab แล้วสลับด้วย `SetActive`
- **UI ของฉากไหน อยู่ในฉากนั้น:** หน้าหลักของฉาก (เช่น `MainMenuPage`, Flight HUD) วางบน Canvas ใน Hierarchy ของฉากเอง แล้วโหมดผูกด้วย `[SerializeField]`
- **ของระบบที่ใช้หลายฉาก** (window, modal เช่น Settings, ยืนยัน) ไม่วางค้างในฉาก เรียกผ่าน `UIRoot.Open<T>()` จาก prefab ที่ลงทะเบียนใน `UIViewRegistry` · โหมดได้ `UIRoot` ผ่าน `IUIConsumer`
- page อื่นดูเป็นกรณี ถ้าไม่ชัดให้ถามผู้ใช้
- **ห้าม** เขียน Editor builder ที่เป็นเจ้าของ layout ถ้าต้องให้ agent สร้าง prefab ให้ ใช้ script ครั้งเดียวแล้วลบทิ้ง หลังจากนั้น prefab คือต้นฉบับ

ตัวอย่างที่ถูก: `SettingsWindow` (สลับหน้าใน prefab), `LoadGameWindow` + `SaveRowView` (ของจำนวนไม่คงที่)
