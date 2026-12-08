---
name: blender-station-part
description: Build Astral Deep RENEW modular station parts (PART_* from Docs/Art/Station_Modular_Parts_Kit.md) as low-poly game meshes with the Blender CLI (headless Python), export FBX with Socket_* empties to Unity, and verify sockets in Unity. Use for "สร้าง PART_...", station part/kitbash/modular station model, Blender CLI modelling, low-poly station mesh, socket/flange FBX work. Triggers: "PART_", "Blender", "โมเดลสถานี", "ชิ้นส่วนสถานี", "low poly", "flange", "socket".
---

# Astral Deep: Blender station parts (low-poly)

สร้างชิ้นส่วนสถานีด้วยโค้ด Python แบบ headless (ไม่เปิด UI ของ Blender) **ตัวสคริปต์คือ source ของโมเดล** ส่วน FBX เป็นแค่ไฟล์ build

## Paths

| อะไร | ที่อยู่ |
|---|---|
| Blender 5.3 | `F:\SteamLibrary\steamapps\common\Blender\blender.exe` |
| Spec (ขนาด, pivot, sockets) | `Docs/Art/Station_Modular_Parts_Kit.md` (JSON ใน §7 คือแหล่งตัวเลขจริง) |
| ภาพ reference | `Assets/AstralDeep/Model/Station/ImageRef/<PART>.jpg` |
| Kit กลาง (ใช้ร่วมทุกชิ้น) | `Tools/Blender/station_kit.py` |
| สคริปต์ต่อชิ้น | `Tools/Blender/parts/<PART>.py` (ดู `PART_ARM_JUNCTION_T.py` เป็นต้นแบบ) |
| Output FBX | `Assets/Addressable/Stations/<PART>.fbx` |
| สคริปต์ตรวจใน Unity | `Tools/Blender/check_part_in_unity.cs` |

ห้ามเซฟ `.blend` ไว้ใน `Assets/` (Unity จะพยายาม import ผ่าน Blender) และห้ามแก้ FBX ด้วยมือ ให้แก้สคริปต์แล้วรันใหม่

## Workflow

ค่าเริ่มต้นคือ **ทำทีละ part ต่อ 1 รอบ** แล้วหยุดถาม (ผู้ใช้คุม token) ยกเว้นผู้ใช้สั่งให้ทำยาวรวดเดียว (2026-12-06 สั่งทำ 10 ชิ้นที่เหลือรวด แล้วตรวจทีหลัง)
ถ้าทำหลายชิ้น ให้ประหยัดด้วย: ดูภาพ ref ทั้งหมดเป็น contact sheet ใบเดียว (`python Tools/Blender/contact_sheet.py <out.png> 4 <img...>`) แล้ว build ทั้งหมดใน loop เดียว ตรวจ Unity ครั้งเดียว และส่ง sheet ของ preview ให้ผู้ใช้ตรวจ

**สคริปต์ part ใหม่ให้ใช้ `kit.build_part(name, SOCKETS, build, size, max_tris, target, distance)`** (ดู `PART_ARM_TRUSS.py`) ซึ่งจะสร้าง flange จาก SOCKETS, ใส่ empty, assert bounds/tri, render และ export ให้เอง สคริปต์จึงเขียนแค่ `build(bm)` ส่วนสคริปต์ 4 ตัวแรก (JUNCTION/HUB/SPINE/RING) ยังเป็นแบบเก่า แต่ใช้ได้

Build ทั้งหมด:
```powershell
$b="F:\SteamLibrary\steamapps\common\Blender\blender.exe"; $o="<abs>\Assets\Addressable\Stations"; $s="<scratchpad>"; Get-ChildItem "Tools\Blender\parts\*.py" | % { & $b -b --factory-startup --python $_.FullName -- "$o\$($_.BaseName).fbx" "$s\$($_.BaseName).png" 2>&1 | Select-String "station_kit\].*tris|Error|Traceback|assert" }
```

ประกอบสถานีเพื่อดู preview (ไม่เขียนลง `Assets/`): สูตรอยู่ใน `RECIPES` ของ `Tools/Blender/assemble_station.py` (snap ตาม socket แล้ว render แบบสีสุ่มต่อชิ้น)
```powershell
& "F:\SteamLibrary\steamapps\common\Blender\blender.exe" -b --factory-startup --python "Tools\Blender\assemble_station.py" -- "<abs>\Assets\Addressable\Stations" "<scratchpad>" [OUTPOST_Z10 MINING_FOUNDRY]
```
หลัง import FBX เข้า Blender แกนของ socket จะเปลี่ยน: normal = แกน **+Z** ของ empty และ up = แกน +Y (importer เติมการหมุน X 90° ให้) ดังนั้นการ snap ต้อง flip 180° รอบแกน Y ห้าม flip รอบ Z

ส่วนที่ต่างจาก spec โดยตั้งใจ:
- `UTIL_RADIATOR`: X กว้าง 12 แทน 4 เพราะ collar `SOCK_CAP_12` กว้าง 12 m (ตัวปีกกว้าง 4)
- `DOCK_PAD_S/M`: ไม่มีขอบกันชนหรือแผงกันไอพ่นที่อยู่เหนือดาดฟ้า เพราะ bounds จำกัดให้ผิวดาดฟ้าเป็นจุดสูงสุด
- `UTIL_CARGO_VAULT`: มีตู้ 8 ใบ (ข้างละ 2×2 ตาม ref) ไม่ใช่ 6 ใบตาม prompt

ลำดับงานและสถานะ (อัปเดตทุกครั้งที่ทำเสร็จ):
`[x] ARM_JUNCTION_T` · `[x] CORE_HUB_S` · `[x] CORE_SPINE` · `[x] CORE_RING_SEG` · `[x] ARM_TRUSS` · `[x] DOCK_PAD_S` · `[x] DOCK_PAD_M` · `[x] DOCK_CLAMP_L` · `[x] DOCK_HANGAR_L` · `[x] UTIL_FUEL_SILO` · `[x] UTIL_REFINERY` · `[x] UTIL_CARGO_VAULT` · `[x] UTIL_RADIATOR` · `[x] UTIL_SPIRE_COMMS` · `[x] ORB_NADIR_PYLON` · `[x] FLEET_DRIVE_BLOCK`

1. อ่านเฉพาะ block ของ part นั้นใน §7 JSON (ใช้ Grep `-A 12` ไม่ต้องอ่านทั้งไฟล์ spec) แล้วดูภาพ ref
2. คัดลอกสคริปต์ที่ใกล้เคียงที่สุดใน `parts/` (กล่องที่มี flange: `PART_CORE_HUB_S.py`) เป็น `parts/<PART>.py` แล้วสร้างรูปทรงด้วย helper จาก kit
3. Build + render preview:
   ```powershell
   & "F:\SteamLibrary\steamapps\common\Blender\blender.exe" -b --factory-startup --python "Tools\Blender\parts\<PART>.py" -- "<abs>\Assets\Addressable\Stations\<PART>.fbx" "<scratchpad>\<PART>.png"
   ```
   สคริปต์จะพิมพ์ `[station_kit] ... tris=... size_unity=(...)` และ assert งบ tri กับ bounds
4. ดูภาพ preview เทียบกับ ref (Read ไฟล์ png)
5. ตรวจใน Unity (Editor ต้องเปิดอยู่) สคริปต์จะ Refresh และตรวจ FBX ทุกไฟล์ในโฟลเดอร์ Parts ให้เอง ไม่ต้องแก้อะไร
   ```powershell
   unity command script eval --file "Tools\Blender\check_part_in_unity.cs" --timeout 120 --result-only
   unity command console get --json | Select-String -Pattern 'consoleErrors\\?"?:\s*\d+' -AllMatches | % { $_.Matches.Value }
   ```
   ต้องได้ root rot 0 / scale 1, bounds ตรง spec, `Socket_*` ทุกตัว **pos ตรง JSON และ `fwd` = normal** และ `consoleErrors: 0`
   (อย่า dump `console get` ทั้งก้อน เพราะจะมี warning ของ `ST-ORB-*.fbx` ปนมาเยอะ เปลือง token)
6. ลงบันทึกใน Audit Log ท้าย `tasks.md` (กฎของ CLAUDE.md)

## กฎของ kit (ห้ามละเมิด)

- **คิดเป็นพิกัด Unity เสมอ** ให้ส่งทุกตำแหน่งและทิศผ่าน `kit.u(x, y, z)` (หน่วยเมตร, +Y ขึ้น, +Z หน้า) ซึ่ง map เป็น Blender `(-x, -z, y)` ค่านี้ **ตรวจกับการ import ใน Unity แล้ว** อย่าเปลี่ยน `u()` หรือ `export_fbx()` แยกกัน เพราะสองตัวนี้ต้องคู่กัน
- Pivot = origin ของโลก `(0,0,0)` ให้วางรูปทรงรอบ pivot ตาม spec โดยไม่ต้องย้าย origin ทีหลัง
- **Flange ทุกตัวต้องเรียก `kit.flange(bm, kit.u(pos), kit.u(normal), across=12|24)`** (`SOCK_ARM_12`/`SOCK_CAP_12` = 12, `SOCK_CORE_24` = 24) หน้าประกบจะอยู่ที่ตำแหน่ง socket พอดี และหน้าแบนตรงแกน ทุกชิ้นจึงประกบกันได้เหมือนกันหมด ห้ามปั้น flange เองในสคริปต์ของ part
- ความสูงที่ flange ยื่นพ้นตัวถัง = **1.4 m × across/12** (ARM_12 ยื่น 1.4, CORE_24 ยื่น 2.8) ดังนั้นตัวถังด้านนั้นต้องมีครึ่งความยาวเท่ากับ socket − ค่ายื่น เช่น hub 40 m มีตัวถัง `(18.6, 17.2, 18.6)` ถ้าตัวถังเกินค่านี้ flange จะจมจนดูแบน แต่ bounds ยังถูก
- ใช้ `base_depth` (ส่วนที่จมลงในตัวถัง) มากกว่าค่ายื่นเสมอ (ใช้ 3.5 ได้กับทุกขนาด) เพื่อไม่ให้เห็นช่องว่าง
- Bounds ต้องตรง spec ใส่ `assert` ในสคริปต์ทุกครั้ง (`kit.report()` คืน size เป็นลำดับ Unity `(x, y, z)`)
- Helper รูปทรงใน kit: `chamfered_box` (กล่องลบมุม), `oct_prism(across, start, end, caps)` (แท่งแปดเหลี่ยมตามแกนไหนก็ได้ ใช้ `caps=False` ถ้าปลายมี flange ปิดอยู่), `box(center, size, yaw_deg)` (คาน/ซี่โครง 12 tris), `beam(a, b, w)` (คานสี่เหลี่ยมระหว่าง 2 จุด เช่น strut, กรง), `sphere(center, r)` (ถังทรงกลม 80 tris), `extrude_outline(pts2d, axis, a0, a1, pts2d_end)` + `cham_rect()` (แผ่น/ดาดฟ้า/โครงรูปทรงอิสระ, เรียวได้), `loop`/`bridge`/`cap` (เปลือกกลวง เช่น hangar), `oct_sweep(across, points, caps)` (ท่อแปดเหลี่ยมโค้งตามจุด ไม่บิด ใช้กับวงแหวน/ท่อน้ำยา; ตัวอย่างใน `PART_CORE_RING_SEG.py`) ถ้ารูปทรงไหนใช้ซ้ำได้ 2 part ขึ้นไป ให้เพิ่ม helper ใน kit
- Preview: ให้ `target` = จุดกึ่งกลางของชิ้น (พิกัด Unity) และ `distance` ≈ 3 เท่าของด้านที่ยาวที่สุด (ring 132 m ใช้ 400)
- ไฟล์ที่มีภาษาไทย (SKILL.md, tasks.md) ให้แก้ด้วย Edit tool เท่านั้น ห้ามใช้ PowerShell `Get-Content`/`Set-Content` อ่านแล้วเขียนกลับ เพราะ PS 5.1 จะอ่านเป็น ANSI แล้วทำให้ภาษาไทยเพี้ยน
- Sockets ใช้ `kit.add_socket(obj, name, pos, normal)` ใช้ชื่อตาม JSON ทุกตัว (รวม `DockPoint_*`) ใน Unity `transform.forward` จะเท่ากับ normal

## ขอบเขตงาน

ทำแค่ **mesh กับรูปทรง** (รวม sockets และ export) เท่านั้น ผู้ใช้ทำ texture, normal map และ material เอง ห้ามเสนอหรือทำงานส่วนนั้น ส่วน UV จาก `smart_project` เป็นแค่ placeholder

## งบ polygon (ประหยัดสำหรับเกม)

ผู้เล่นมองสถานีจากระยะไกล ไม่ต้องลงรายละเอียดสำหรับมองใกล้

- ชิ้นเล็ก/กลาง (≤ 40 m) **< 1k tris** ส่วนชิ้นใหญ่ (hangar, ring, carrier) **< 3k tris** ใส่ assert ในสคริปต์ทุกครั้ง
- Bevel/chamfer แค่ 1 segment ห้ามใช้ subdivision และห้ามใช้ boolean ให้ชิ้นส่วนสอดทะลุกันได้ (ไม่ต้องปิดหน้าที่ซ่อนอยู่ข้างใน)
- รายละเอียดเล็ก เช่น เส้นแผ่น panel, น็อต, greeble ให้ใส่ใน texture/normal map ทีหลัง ห้ามทำเป็น geometry
- วงกลม/ทรงกระบอกใช้ 8 ด้าน (octagon) ตามภาษาดีไซน์ของ kit และใช้ไม่เกิน 12–16 ด้านเฉพาะทรงกลมใหญ่จริงๆ
- Flat shading (ไม่ใช้ smooth) ให้มี material แค่ 1–2 slot (`Station_Hull`, `Station_Trim`) และใช้ UV จาก `smart_project` อัตโนมัติ

## Blender headless gotchas

- สร้าง mesh ด้วย **bmesh** (`create_cube`, `create_circle`, `bevel`, `faces.new`) ห้ามใช้ `bpy.ops.mesh.*` เพราะจะพังเรื่อง context เมื่อรันแบบ `-b` (ยกเว้น `uv.smart_project` ที่ kit ห่อไว้ให้แล้ว)
- Preview ใช้ `BLENDER_WORKBENCH` (เสถียร ไม่ต้องใช้ GPU)
- อ่าน args หลัง `--` ด้วย `kit.script_args()`

**Material ใน Unity:** ชื่อ material ใน Blender ต้องเป็น `Station_Hull` / `Station_Trim` เท่านั้น พาร์ทใหม่ต้อง remap สองชื่อนี้ใน import settings (แท็บ Materials) ไปที่ `Assets/Addressable/Stations/Materials/` และเพิ่ม FBX เข้ากลุ่ม Addressables `Stations`
