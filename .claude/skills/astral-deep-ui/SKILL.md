---
name: astral-deep-ui
description: Astral Deep RENEW UI design system and workflow - window menus, flight HUD, game symbols, currency, components (Window template, Context menu, Button, Currency) in FigCraft, and handoff to Unity. Use for any Astral Deep UI/HUD/window/menu/icon/component/mockup work, design review, or a figcraft://node link in this project. Triggers: "UI Astral Deep", "HUD", "window menu", "context menu", "component", "icon/สัญลักษณ์", "ออกแบบ UI เกม", "หน้าสถานี", "แผงซาก". Load the global `figcraft` skill too for the tool details.
---

# Astral Deep RENEW: UI Design

ใช้คู่กับ skill `figcraft` (วิธีสั่ง CLI/MCP) skill นี้คือ **ระบบดีไซน์ + กติกาของผู้ใช้ + วิธี build และลงไฟล์**

## อ่านก่อนเริ่ม

- `Design/UI/BRIEF.md` หัวข้อ "Window rules v2" = กติกาที่ผู้ใช้สั่ง (ล่าสุดชนะ) และ `Design/UI/DESIGN.md` = token/ขนาด
- `Docs/GameplayDesign.md` §6 = ตัวเลขและข้อความตัวอย่าง ห้ามคิดเอง (ถ้าจำเป็นต้องสมมติ บอกผู้ใช้ว่าเป็น placeholder)

## กติกาผู้ใช้ (ห้ามละเมิดจนกว่าผู้ใช้สั่งเปลี่ยน)

1. **ห้ามเส้นข้าง / เส้นใต้** บน window หรือ UI element ใด ๆ (ไม่มี stroke ขอบ, ไม่มี underline tab, ไม่มีแถบ accent ด้านซ้าย/บน) แยกพื้นผิวด้วย **โทนสี** เท่านั้น
2. **ห้าม "AI element"**: pill, ไอคอนในกรอบมน, ตัวเลขใหญ่โชว์ (hero number), ข้อความอธิบายเล็ก ๆ ใต้ทุกอย่าง, chip/badge รก, จุด grip
3. **ห้าม emoji** สีต้องไม่ดู AI: accent สีเดียว `#8B6CFF` (ผู้ใช้จะเปลี่ยนเองภายหลัง) coral `#E07A6A` เฉพาะเหตุผลที่ทำไม่ได้
4. **ไอคอนเฉพาะที่จำเป็น**: tree, ช่องไอเทม, สัญลักษณ์วัตถุในอวกาศ, ปุ่มควบคุมหน้าต่าง
   - **ปุ่มกด = ไอคอน Key + คำกริยา เสมอ** (`hint("G", "Exit warp")`, แบบ B Tone ผู้ใช้เลือก 2026-12-07) ห้ามเขียนเป็น text `[G] Exit warp`
5. **มีหน่วยแล้วไม่ต้องมี label**: `230 m` ไม่ใช่ "Distance: 230 m"
6. **ห้ามซ้ำซ้อน**: เงิน = เครื่องหมายเครดิต + ตัวเลข (component `Currency` / `money(70)`) ไม่ใช่ `[icon] 70 Credits` และไม่ใช้ `cr`
7. **มุมเหลี่ยม** (ผู้ใช้ยืนยันแล้ว ไม่ chamfer ไม่โค้ง) **ไม่มี drop shadow** บน window/menu/panel
8. **HUD ไม่รก**: ขณะบินไม่มีอะไรติดจอ มีแค่สัญลักษณ์บนวัตถุ + เป้าที่ติดตาม 1 อัน UI โผล่ข้างวัตถุเมื่อเลือกหรืออยู่ในระยะเท่านั้น
9. **Window** ลากได้ (title bar) ปรับขนาดได้ (ขอบ) ปุ่มมีแค่ − (ย่อเหลือ title bar) และ × ไม่มี maximize
10. ภาษา UI = **อังกฤษ** ชื่อท่า: Lantern Dock (ท่าโคมไฟ), Rimside Dock (ท่าริมวง)
11. ลำดับงาน: ออกแบบแล้วลงไฟล์ live ให้ผู้ใช้เห็นเลย → ผู้ใช้อนุมัติ → ทำ component ห้ามเพิ่มของที่ไม่ได้ขอ

## ระบบดีไซน์ (โค้ดคือความจริง: `Design/UI/build/ui2.py`)

- ฟอนต์ **Bai Jamjuree** 12 caption · 13 body · 15 ชื่อ · 18 หัว info (Unity ต้องมีไฟล์ TTF นี้, OFL)
- โทน: win `#141417` · title bar `#1A1A1E` · side index `#111114` · field `#0C0C0E` · header ตาราง `#18181C` · slot `#1D1D22` · ปุ่มรอง `#26262C` · ink `#E9E9EC` · mute `#9A9AA4` · dim `#5E5E68` · selected = accent 22% (`#8B6CFF38`)
- บล็อก: tree (▸/▾ + `(count)`), table (header โทน, แถวเลือก tint), item slot 72 px (จำนวนมุมขวาล่าง ชื่อด้านล่าง), context menu (แบ่งกลุ่มด้วยช่องว่าง ไม่ใช่เส้น), ปุ่มสี่เหลี่ยมแบน (primary = accent)
- **สัญลักษณ์เกม**: รูปทรง = ประเภท · chevron = ยาน · วงกลม = ดาว/วัตถุท้องฟ้า · สี่เหลี่ยม = โครงสร้าง/ท่า · ข้าวหลามตัด = วัตถุ (สัญญาณ ซาก กล่อง waypoint) วาดบน grid 16 เส้น 1.25 ไอเทมบน grid 32 เส้น 1.5 ปกติสีกลาง เลือก/ติดตาม = accent เพิ่มสัญลักษณ์ใหม่ที่ `SYM`/`ITEM` ใน ui2.py และหน้า Symbols
- **เงิน**: `money(amount)` = เครื่องหมาย `credit` (ตัว C เหลี่ยมมีขีดบนล่าง, ตัวเลือก A ผู้ใช้เลือกแล้ว) + ตัวเลข

## Components (หน้า 02 Components, สร้างจาก `build/components.py`; symbol mains หน้า 01 จาก `symbols.py`)

ทุกหน้าจอสร้างจาก instance: helper ใน ui2 (`window` `button` `money` `menu` `slot` `tabs` `search` `sym`) คืน pseudo-node `inst(...)` แล้ว `emit.py` แปลงเป็น `instance.create` + override (`node.find` ชื่อ layer แล้ว `node.set`) + เนื้อหาใน slot ref ของ main เป็น global (`sym_<kind>`, `C_Window`, `C_Button` ...) หน้า 01/02 จึงต้องสร้างก่อน (ลำดับ `PAGES`) `node.find` จับชื่อแบบ substring ให้ระบุ `type` เมื่อชื่อซ้อนกัน (Title/TitleBar)

| Component | ใช้ยังไง |
|---|---|
| **Window** (set: `State=Focused / Minimized`) | template ของทุก window menu: instance แล้วตั้ง property `Title`, ปรับ width/height ได้อิสระ (title bar/เนื้อหายืดตาม), ใส่เนื้อหาใน slot `Content` (`instance.slotInsert`), `State=Minimized` = เหลือ title bar |
| **Context menu** | slot `Items` รับ instance ของ Menu item / Menu separator |
| **Menu item** (`State=Default / Hover / Disabled`) | property `Label` |
| **Menu separator** | ช่องว่าง 6 px (ไม่ใช่เส้น) |
| **Button** (`State=Primary / Secondary / Disabled`) | property `Label` |
| **Currency** | property `Amount` |
| **Key** (`State=Default / Pressed / Disabled`) | `Label`, กว้างตามข้อความ |
| **Mouse** (`Button=Left / Middle / Right`) | `key("LMB")` |
| **Price button** | `Label` + `Amount` (disabled = override สี dim) |
| **Tab** (`State=Active / Default`) | `Label` |
| **Search** | ปรับ width |
| **Item slot** (`State=Default / Selected`) | `Qty`, `Name`, `Icon` (instance swap → symbol main) |
| **Loading** (`Size=16 / 48 / 96`) | ขยับเอง หน้าที่วางต้องมี `motion.timeline` (`LOADING_LOOP`) |
| **Menu entry** (`State=Default / Hover`) | `Label`, `Note` (ว่างได้) |
| **Text field** (`State=Default / Focused`) | `Value` |
| **Dropdown** | `Value` |
| **Slider** | `Value` + override ความกว้างของ layer `Level` (0–234) ที่จับเลื่อนตามเอง |
| **Ship card** (`State=Default / Selected`) | `Name`, `Role`, `Cruise`, `Warp`, slot `Picture` |
| **Symbol/<kind>** (หน้า 01) | สีเปลี่ยนด้วย override layer `Glyph`, resize = path ขยาย stroke คงที่, `transform.scale` = ขยายทั้งคู่ |

กติกา: ของที่ซ้ำ = instance ของ component เสมอ ห้าม copy layer ตั้งชื่อ variant แบบ `Property=Value` เพิ่ม component ใหม่ด้วย `variant_set()` / `place()` ใน components.py

## Build และลงไฟล์ดีไซน์

```powershell
python Design\UI\build\build.py                 # สร้างทุกหน้า → build\out\AstralDeepUI.figcraft + PNG ใน Design\UI\Exports (ไม่แตะไฟล์ที่ผู้ใช้แก้)
python Design\UI\build\build.py --only <module>  # ทีละโมดูล → build\out\<module>\ (ใช้ตรวจเร็ว)
python Design\UI\build\live.py open              # เปิดไฟล์ดีไซน์ในหน้าต่างที่ script ต่อได้ (ต้องไม่มี FigCraft บานอื่นเปิดอยู่)
python Design\UI\build\live.py add "Start/" "HUD/11"   # ใส่เฉพาะเฟรมที่ชื่อขึ้นต้นแบบนี้ลงหน้าของมัน เซฟ แล้วตรวจจากดิสก์ (--replace = แทนเฟรมเดิม)
python Design\UI\build\live.py inspect           # หน้าและเฟรมในไฟล์ดีไซน์
```

- ตัว build/live/emit เป็นของกลางใช้หลายโปรเจกต์: `D:\Game Project\Tools\Figma-Custom-MCPigcraft_kit` (ที่อื่นตั้ง env `FIGMA_CUSTOM_MCP`) แก้ความสามารถทั่วไปที่นั่น ห้ามใส่ชื่อ/สีของ Astral Deep ลงไป
- `live.py snapshot` แล้วภายหลัง `live.py diff` = ดูว่าผู้ใช้แก้อะไรด้วยมือ (เช็กก่อน `--replace`)
- อ่านไฟล์ดีไซน์ให้ประหยัด token: ใช้ `mcp__FigCraftKit__describe` / `find` / `diff` (ถ้ามี) แทน `mcp__figcraft__inspect_document` / `get_node` ส่วนการลงงานยังใช้ `live.py add` (ผูก instance กับ main ในไฟล์ให้)
- โมดูล: `symbols.py` (01 Symbols) · `components.py` (02 Components) · `hud.py` `status.py` (03 HUD) · `windows2.py` (04 Windows) · `station.py` (05 Station) · `start.py` (06 Start: เมนูหลัก, New/Load game, Settings, Loading) · `galaxy.py` (07 Galaxy map: แผนที่ + Navigator บนภาพแคปจริง) ลงทะเบียนใน `modules`/`pages` ของ `PROJECT` ใน build.py; `--only <module>` ดึงหน้า 01/02 มาด้วยเสมอ
- ภาพยานจริง 3 ลำ (Lantern, Mule, Sparrow): `Renders/Ship_<ชื่อ>_crop.png` ตัดจาก concept sheet ของผู้ใช้ด้วย `crop_renders.py` ไม่ต้องเปิด Unity
- "icon object" ของผู้ใช้ = กลุ่ม **Objects** ในหน้า 01 Symbols (signal, wreck, container, waypoint) ไม่ใช่โมเดล 3D; ไอคอนที่ขยับได้: ใส่ `"motion"` บน node (ดู `loading_main` ใน components.py; instance ขยับตาม main แต่หน้าที่วางต้องมี `motion.timeline` ของตัวเอง): เวลาเป็น ms, `Position` เทียบ parent, `Scale`/`Rotation` หมุนรอบกลาง layer, timeline มีหน้าละอัน อย่าทำ spinner วงแหวน
- ภาพยาน mock: Unity เมนู `Astral Deep/Render Ship Mock` (`Assets/AstralDeep/Editor/ShipMockRenderer.cs`, batch: `-executeMethod AstralDeep.Editor.ShipMockRenderer.RenderFromCommandLine`) → `Design/UI/Renders/` แล้ว `python Design/UI/build/crop_renders.py` ตัดขอบตาม alpha (`*_crop.png`) ใส่ในเฟรมด้วย `image(path, w, h)` ของ emit.py
- โมดูลหน้าจอ export `SCREENS = [(page, fn)]` คืนเฟรม 1920×1080 **โปร่งใส** (`screen()`), โมดูล component export `COMMANDS = [(page, fn)]` คืน step ดิบ (มี `as`/`$ref`)
- `add` ไม่แตะเฟรมอื่น และผูก instance กับ main ที่มีในไฟล์ตามชื่อ (เพิ่ม component ใหม่ → เพิ่มใน `COMPONENTS` ของ build.py) ถ้าแก้ตัว main เอง `add` ไม่อัปเดตให้ ต้องแก้ main ในไฟล์ด้วย
- `--replace` สร้างเฟรมใหม่ทับทั้งเฟรม: เช็กก่อนว่าผู้ใช้ไม่ได้แก้เฟรมนั้นด้วยมือ
- **ไฟล์ดีไซน์ไฟล์เดียวคือ `Design/UI/AstralDeepUI.figcraft`** (ผู้ใช้เลือก 2026-12-07) ผู้ใช้แก้ไฟล์นี้ด้วยมือ ห้าม build ทับ `CODE NAME_Deep Astral` เป็นไฟล์เก่า ไม่ต้องลงงานแล้ว
- งานยังไม่เสร็จจนกว่า `live.py add` พิมพ์ `saved file matches: True` (หรือ `live session matches: True` แล้วผู้ใช้กด Ctrl+S)
- ผู้ใช้ส่งลิงก์ `figcraft://join` มา: ตั้ง env `FIGCRAFT_HOST` (host:port ในลิงก์) และ `FIGCRAFT_JOIN_CODE` แล้วใช้ `live.py add` ตามปกติ ห้ามเขียน code ลงไฟล์
- ถ้า `live.py` บอกว่าต่อหน้าต่างไม่ได้: ให้ผู้ใช้เซฟแล้วปิด FigCraft จากนั้น `live.py open` (หรือผู้ใช้เปิดสวิตช์ AI agents ใน ArtCraft Launcher เอง ยังไม่ได้ทดสอบ) อย่าปิดหน้าต่างของผู้ใช้ ใช้ `--not-open` เฉพาะเมื่อเช็กแล้วว่าไม่มีแท็บเปิดไฟล์นี้
- `mcp__figcraft__*` ที่ขึ้น `Backend: headless` แก้เอกสารที่ไม่มีหน้าต่าง ผู้ใช้ไม่เห็น ใช้ `live.py` ลงงานแทน ลิงก์ `figcraft://node/<id>`: `figcraft-cli export <ไฟล์> --node <id>`
- ตรวจงาน: วาง PNG ที่ export บนพื้นมืดแล้วเปิดดูก่อนส่ง อย่า render ผ่าน `unity command script eval` (เคยค้างจน Editor ไม่ตอบ)
- ไฟล์ JSON ต้อง UTF-8 ไม่มี BOM

## ตรวจงานก่อนบอกว่าเสร็จ

- เปิดดู PNG จริง (composite บนพื้นเข้มเพราะเฟรมโปร่งใส) ทุกหน้าที่แก้: ข้อความไม่ล้น ไม่มีเส้น/เงา/pill หลุดมา
- `live.py inspect` หลัง add: ชื่อเฟรมครบ ไม่มีของเก่าค้าง
- ตรวจกติกาผู้ใช้ 1–11 ทีละข้อกับงานใหม่

## ส่งต่อเข้า Unity

UI ในเกมเป็น uGUI Screen Space และ layout อยู่ใน prefab ที่แก้ได้เท่านั้น (`Docs/CodingStandards.md` §12 ห้ามสร้างหรือจัด UI จากโค้ด) FigCraft เป็นแบบร่าง ไม่ generate prefab

1. สัญลักษณ์: export SVG ทีละ layer แล้วย้ายเข้า `Assets/AstralDeep/<Module>/` ของโหมดที่ใช้ (GalaxyMap กับ SystemView ห้ามอ้างถึงกัน)
2. สี/ขนาด/ระยะ: จาก ui2.py `C` และ DESIGN.md ใส่ใน prefab ของหน้านั้น ตาม `Docs/CodingStandards.md`
   - ปุ่มกดในเกม = `Assets/Resources/UI/Hud/KeyHint.prefab` แล้วเรียก `KeyHint.Show("G", "Exit warp")` (เมาส์: `KeyHint.LeftMouse`) · สถานะการบิน = `FlightStatusView`
   - Unity ผสมสีแบบ linear: สีขาวโปร่ง 18% จะสว่างกว่าใน FigCraft มาก ให้ใช้สีทึบที่ได้ผลเท่ากัน (ดู `FlightHudStyle.KeyFace`)
3. ชื่อ layer ที่โค้ดผูกข้อมูล = ชื่อ field ใน C# (เช่น `DistanceLabel`)
4. แก้โค้ด Unity ตาม CLAUDE.md แล้วแก้ prefab ด้วย script เล็กผ่าน `unity command script eval --file` (ห้ามรัน Build Main Scene: ผู้ใช้ปรับค่าใน Main.unity เองแล้ว)
