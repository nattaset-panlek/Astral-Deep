# แผน: ประกอบสถานีจากพาร์ทใน Unity

สถานะ: 2026-12-08 ขั้น 0–3 และ 5 เสร็จ (โหลด ประกอบ และคืน asset) · ยังไม่มี docking, collider, LOD, texture ที่วาดเอง · ข้อ 3 ใน "ต้องตัดสินใจ" ยังค้าง

## สิ่งที่มีแล้ว

- 16 FBX พร้อม `Socket_*` / `DockPoint_*` ใน `Assets/Addressable/Stations/`
- ข้อมูลพาร์ท `Tools/StationForge/data/catalog.json` (พิกัด Unity อยู่แล้ว)
- ไฟล์สถานี `*.station.json` (ฟอร์แมตอยู่ใน `Tools/StationForge/README.md`) และ preset 5 แบบใน `data/layouts/`
- `galaxies.json` มีสถานีราว 2,367 แห่ง มี `Size` 1/2/3 (= S/M/L) แต่ยังไม่มีธีมและ seed ของสถานี

## แนวทางที่เลือก: Unity ประกอบอย่างเดียว ไม่ต้อง generate

StationForge export พรีเซ็ตที่จัดไว้และแบบที่เครื่องมือสร้างลงในคลังเดียวกัน Unity เลือกจากพรีเซ็ตที่จัดไว้ทั้งห้าแบบแล้วประกอบตามข้อมูลของแบบนั้น

- ภาพในเกมตรงกับที่เห็นใน tool แน่นอน
- ไม่ต้อง port generator กับระบบชนกันเป็น C#
- เลือกด้วย `System.Random(seed)` ได้ตรงตามกฎใน CLAUDE.md

ลำดับเลือกแบบของสถานีหนึ่งแห่ง:

1. **ขนาดสถานี**: เลือกกลุ่ม S, M หรือ L จาก `Size` ในข้อมูลกาแล็กซี
2. **พรีเซ็ต**: ใช้ seed ของสถานีเลือกหนึ่งแบบในกลุ่มขนาดที่ตรงกันด้วย `StationAssembly.Select` แล้วใช้ node, ซ็อกเก็ต และมุมหมุนของแบบนั้น

## โมดูลและขั้นตอน

| ขั้น | อยู่ที่ | งาน | ตรวจด้วย |
|---|---|---|---|
| 0 ✅ | `Tools/StationForge` | ปุ่ม **Export pool…** เขียนไฟล์เดียว `export/station_pool.json` (พาร์ท 16 + preset 5 + สุ่ม 240 = 4 ธีม × S/M/L × 20) | vitest: ทุกสถานีผ่านการตรวจชน, export ซ้ำได้ไฟล์เดิม |
| 1 ✅ | `AstralDeep.Data` | DTO `StationLayout`, `StationPartDef`, ตัวอ่าน JSON, ตาราง override | EditMode: อ่าน preset ทั้ง 5 ได้ |
| 2 ✅ | `AstralDeep.Core` | `StationResolver`: layout → ตำแหน่ง/มุมของทุกพาร์ท (แปลจาก `core/snap.ts` และ `resolve`) | EditMode: เทียบตำแหน่งกับค่าที่ dump จาก StationForge |
| 3 ✅ | `AstralDeep.Core` | `StationAssembly.Select` เลือกพรีเซ็ตจากขนาดและ seed | EditMode: เลือกเฉพาะพรีเซ็ตในกลุ่มขนาดและ seed เดิมได้ผลเดิม |
| 4 — | ไม่ต้องทำ | address ของพาร์ทคือชื่อไฟล์ (`Stations/PART_*.fbx`) จึงไม่ต้องมีตาราง | |
| 5 ✅ | `AstralDeep.SystemView` | `StationView`: สร้าง GameObject ใต้จุด `Station` เมื่อเข้าใกล้ ลบเมื่อออกไกล | Play ใน `Main.unity` Console ไม่มี error |
| 6 | ภายหลัง | ใช้ `DockPoint_*` และ landing box สำหรับจอดยาน, collider, LOD | แยกเป็นงานใหม่ (`SYS-A`) |

Unity อ่าน `presets` จาก TextAsset ตัวเดียวและเลือกตามลำดับในกลุ่มขนาด การสลับลำดับหรือเปลี่ยนจำนวนพรีเซ็ตในกลุ่มอาจเปลี่ยนแบบของสถานีเดิมในกาแล็กซี

กติกา: `SystemView` ดึง snapshot จาก `Data`/`Core` เท่านั้น ห้าม `GameObject.Find`
ประสิทธิภาพ: สถานีใหญ่ราว 47 ชิ้น ควรสร้างเฉพาะที่อยู่ใกล้ แล้วค่อยพิจารณา combine mesh เมื่อวัดแล้วว่าช้า
Material: ผู้ใช้ตั้งเอง ตัวสร้าง asset ห้ามเขียนทับ

## ต้องตัดสินใจ

1. ~~คลังไฟล์ หรือ generate สดในเกม?~~ **ตัดสินแล้ว: คลังไฟล์** (2026-12-07)
2. **ธีมของสถานี**: พรีเซ็ตที่เลือกเป็นตัวกำหนดธีมและรูปทรง
3. **สถานีไหนใช้ preset ตายตัว?** เช่น สถานีเริ่มเกม, Z-10, Lantern Dock
4. ~~ขนาดในฉาก~~ **ใช้ 1 unit = 1 m ตามโมเดล**

## ที่ทำจริง (2026-12-08)

- seed ของสถานี = `planet.Seed * 486187739 + station.Index + 1` ดาวที่มีหลายสถานีจึงได้แบบต่างกัน
- `SystemView/StationStreamer`: โหลดเมื่อยานอยู่ใน 200 km หรือเป็นเป้า warp, แสดงเมื่อใกล้กว่า 40 km, คืน asset เมื่อไกลเกิน 300 km หรือเปลี่ยนระบบ
- ยังไม่มี override ให้สถานีเฉพาะจุดใช้ preset ตายตัว
- FBX ทั้ง 16 พาร์ทผูกกับ `Station_Hull` และ `Station_Trim` ผ่าน Model Importer ทั้งสอง Material ใช้ `Station_BaseColor.png` ร่วมกันผ่าน UV0 และเรนเดอร์แบบทึบด้วย `SystemView/Shaders/StationSurface.shader`
- ใน Material Inspector ใส่สกิน RGBA ที่ส่วน **Skin 1** และ **Skin 2** ใช้ UV0 เดียวกับ Base Map แต่ละชั้นปรับ **Opacity** และ **Wear** ของตัวเองได้ ส่วน **Base Wear** และ **Wear Relief** ใช้มาสก์ขาวดำ `Station_EdgeWear.png` ผ่าน UV1 หลัง export พาร์ทใหม่ให้ bake atlas ด้วย `Tools/Blender/bake_station_wear.py`
- `Assets/AstralDeep/Scenes/_NotInBuild/Sandbox.unity` มีพรีเซ็ตทั้งห้าเป็น Model Prefab Instances ใต้ `Station Presets` สำหรับตรวจผิวใน Edit Mode
