# ยานจากข้อมูล: Mesh + Material เดียว + Ship.json (ทำแล้ว)

2026-12-07 · อนุมัติและเขียนแล้ว · material กลางคือ `Assets/Addressable/Ships/Ship_Surface.mat` · prefab และ material เดิมยังอยู่ แต่เกมไม่โหลดแล้ว

## ของที่มีตอนนี้ (ตรวจใน Unity แล้ว)

- prefab ยานทั้ง 3 ลำ = mesh 1 ก้อน, submesh 1, material 1, ไม่มี collider, transform ปกติ + `StandardShip` ที่เก็บ stat
- material 3 ไฟล์ใช้ shader `AstralDeep/ShipSurface` ค่าต่างกันแค่ `_WindowColor` และ texture
- **ยังไม่มี stat Hull / เลือด**

จึงเปลี่ยนเป็นโหลด mesh ได้โดยไม่เสียอะไร

## โครงใหม่

| ที่ | เก็บ |
|---|---|
| `Item.json` | ชื่อ ราคา tier ของยาน (เหมือน item อื่น) |
| `Data/Ship.json` (ใหม่) | ต่อยาน ผูกด้วย id เดียวกัน: mesh, texture, สีหน้าต่าง, `hullPoints`, stat การบิน 12 ค่า (ย้ายจาก prefab ค่าเดิม), ช่อง module, module เริ่มต้น |
| material กลาง 1 ไฟล์ (ใหม่) | คัดลอกค่าจากของเดิม · ตอนเล่นใส่ `Base`, `Skin1`, `Skin2`, `Glow` และสีหน้าต่างบนสำเนา |
| `ItemInstance` ของยาน | สภาพของลำนั้น: `HullPoints` ที่เหลือ, `Modules` |

เปลี่ยนยาน = โหลด mesh และ texture ของลำใหม่ แล้วใส่ stat จาก `Ship.json`

- `hullPoints`: S01 = 100 (GDD) · S02, S03 ใส่ 100 เป็น draft · ยังไม่มีอะไรทำให้เลือดลด
- ใช้ชื่อ `hullPoints` เพราะ `Item.json` มีช่อง `hull` เป็นรหัสตัวถัง (`S01`) อยู่แล้ว
- material 3 ไฟล์และ prefab เดิม **ไม่แก้ ไม่ลบ** จนกว่าจะยืนยันว่ายานใหม่หน้าตาตรง

## Module เก็บอย่างไร

```json
{ "InstanceId": 1, "ItemId": "SHIP_S01", "Quantity": 1, "HullPoints": 100,
  "Modules": [ { "InstanceId": 4, "ItemId": "MOD_SCANNER_MK1", "Quantity": 1 } ] }
```

เก็บ `ItemInstance` ของ module (ในนั้นมี `ItemId`) ไม่ใช่ string เปล่า เพื่อให้ค่าเฉพาะชิ้น เช่น purity ของ module ที่คราฟต์ ไม่หายตอนติดตั้ง

## ID เป็น string ดีไหม

- `ItemId` (คำนิยาม) เป็น string: อ่านออกในไฟล์และเซฟ เพิ่มหรือสลับลำดับใน JSON ได้โดยเซฟไม่พัง ความเร็วต่างกันไม่มีผลที่ขนาดนี้
- ข้อเสีย: เปลี่ยนชื่อ id แล้วเซฟเก่าหาไม่เจอ (ห้ามเปลี่ยน id) · พิมพ์ผิดรู้ตอนรัน (มีเทสต์เช็กว่า id ที่อ้างถึงมีจริง)
- `InstanceId` (ของแต่ละชิ้น) เป็น int เหมือนเดิม

## ต้องแก้

`ShipStats` (รับค่าจากข้อมูล), `SystemViewMode` (ประกอบยานจาก mesh), `ShipItem`, `ShipPaint`, `ShipSkinSync`, `ShipPrefabBuilder` (เลิกใช้), เทสต์
