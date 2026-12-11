# Astral Deep — Station Mesh Catalog

**16 Modular Parts · 16 FBX Files · 16 Unique Meshes · 5 Station Assemblies**

[Modular Parts](sheets/StationParts_01.png) · [Station Assemblies](sheets/StationAssemblies_01.png) · [JSON](station_mesh_catalog.json) · [CSV](station_mesh_catalog.csv)

| รายการ | จำนวน |
|---|---:|
| FBX Files | 16 |
| Unique Meshes | 16 |
| Modular Parts | 16 |
| Curated Station Assemblies | 5 |
| Generated Variant records | 240 |
| Generated Variant layouts ที่แตกต่างกัน | 221 |
| Variant records ที่ซ้ำ | 19 |
| LOD Meshes | 0 |
| ภาพเรนเดอร์ที่ส่งมอบ | 21 |
| เรนเดอร์ไม่สำเร็จ | 0 |

## Modular Parts

| # | Part | ประเภท | Triangles | X × Y × Z |
|---:|---|---|---:|---|
| 01 | [PART_CORE_HUB_S](renders/parts/PART_CORE_HUB_S.png) | Structural core | 784 | 40 × 40 × 40 m |
| 02 | [PART_CORE_RING_SEG](renders/parts/PART_CORE_RING_SEG.png) | Structural core | 644 | 132 × 24 × 132 m |
| 03 | [PART_CORE_SPINE](renders/parts/PART_CORE_SPINE.png) | Structural core | 768 | 24 × 60 × 24 m |
| 04 | [PART_ARM_JUNCTION_T](renders/parts/PART_ARM_JUNCTION_T.png) | Connector | 824 | 20 × 20 × 20 m |
| 05 | [PART_ARM_TRUSS](renders/parts/PART_ARM_TRUSS.png) | Connector | 712 | 12 × 12 × 40 m |
| 06 | [PART_DOCK_CLAMP_L](renders/parts/PART_DOCK_CLAMP_L.png) | Docking | 522 | 32 × 28 × 90 m |
| 07 | [PART_DOCK_HANGAR_L](renders/parts/PART_DOCK_HANGAR_L.png) | Docking | 666 | 120 × 60 × 140 m |
| 08 | [PART_DOCK_PAD_M](renders/parts/PART_DOCK_PAD_M.png) | Docking | 402 | 72 × 16 × 72 m |
| 09 | [PART_DOCK_PAD_S](renders/parts/PART_DOCK_PAD_S.png) | Docking | 402 | 40 × 12 × 40 m |
| 10 | [PART_UTIL_CARGO_VAULT](renders/parts/PART_UTIL_CARGO_VAULT.png) | Utility | 2,120 | 40 × 30 × 50 m |
| 11 | [PART_UTIL_FUEL_SILO](renders/parts/PART_UTIL_FUEL_SILO.png) | Utility | 992 | 32 × 32 × 36 m |
| 12 | [PART_UTIL_RADIATOR](renders/parts/PART_UTIL_RADIATOR.png) | Utility | 294 | 12 × 24 × 60 m |
| 13 | [PART_UTIL_REFINERY](renders/parts/PART_UTIL_REFINERY.png) | Utility | 424 | 36 × 36 × 50 m |
| 14 | [PART_UTIL_SPIRE_COMMS](renders/parts/PART_UTIL_SPIRE_COMMS.png) | Utility | 438 | 20 × 70 × 20 m |
| 15 | [PART_ORB_NADIR_PYLON](renders/parts/PART_ORB_NADIR_PYLON.png) | Orbital | 310 | 28 × 80 × 28 m |
| 16 | [PART_FLEET_DRIVE_BLOCK](renders/parts/PART_FLEET_DRIVE_BLOCK.png) | Fleet | 1,146 | 80 × 50 × 60 m |

## Station Assemblies

| Assembly | ชื่อใน StationPool | Modules | Triangles | X × Y × Z |
|---|---|---:|---:|---|
| [FLEET_MERIDIAN](renders/assemblies/FLEET_MERIDIAN.png) | Meridian Carrier | 14 | 12,074 | 340 × 170 × 200 m |
| [HABITAT_HAVEN](renders/assemblies/HABITAT_HAVEN.png) | Haven Wheel | 36 | 30,022 | 408.01 × 210 × 344.01 m |
| [MINING_FOUNDRY](renders/assemblies/MINING_FOUNDRY.png) | Deepcore Foundry | 19 | 13,658 | 380 × 250 × 272 m |
| [OUTPOST_Z10](renders/assemblies/OUTPOST_Z10.png) | Outpost Z-10 | 13 | 7,800 | 282 × 110 × 216 m |
| [TOURISM_LANTERN](renders/assemblies/TOURISM_LANTERN.png) | Lantern Resort | 47 | 33,472 | 444.01 × 310 × 444.01 m |

## ที่มาของข้อมูล

สแกนโฟลเดอร์ Stations และ subfolders บนดิสก์เทียบกับ Unity AssetDatabase ครบ 20 ไฟล์ ได้แก่ 16 FBX, 2 Materials และ 2 Textures พบ OBJ, Prefab และ Unity Mesh .asset แยกอย่างละ 0 ไฟล์ FBX ทั้ง 16 ไฟล์มี Addressable Key ในกลุ่ม Stations

Unity โหลด Data/StationPool.json แล้วใช้ StationAssembly.Resolve จัดตำแหน่งชิ้นส่วน ทั้งห้าพรีเซ็ตเป็น Station Assemblies ที่ใช้ในเกม ส่วน 240 Generated Variants เป็นเลย์เอาต์ในคลังข้อมูลที่รายงานใน JSON แคตตาล็อกภาพส่งมอบครอบคลุม Modular Parts และพรีเซ็ต

Vertex Count มาจาก Mesh ที่ Unity import แล้ว รวม vertex ที่แยกตาม attribute ขนาดใช้ Bounding Box ของ geometry และ Pivot อ้างแกน Unity XYZ หน่วยเมตร ทั้ง 16 ชิ้นมี 2 submeshes, 2 วัสดุ และ pivot ที่ (0, 0, 0) ค่า triangle ของสถานีรวมทุก instance ที่ปรากฏ

วัสดุ Station_Hull และ Station_Trim อ้างถึง BaseColor, EdgeWear และ StationSurface.shader รายละเอียด GUID, Local File ID, Addressable Key, dependencies และการอ้าง GUID ในไฟล์ serialize อยู่ใน JSON

## การตรวจสอบ

- Blender 5.3.1 อ่าน FBX โดยตรง เทียบ Triangle Count และขนาดกับ Unity 6000.4.8f1 ทั้ง 16 ชิ้นตรงกันภายใน 0.001 เมตร ใช้มุม orthographic isometric เดียวกันทุกภาพ กล้องอยู่ทิศ (+X, +Y, +Z) โหมด Workbench Studio AA 16 samples พื้นหลัง #101418
- ตรวจ Mesh ซ้ำจาก SHA-256 ของพิกัดสามเหลี่ยมที่จัดลำดับและปัดที่ 0.00001 เมตร ตรวจเลย์เอาต์ซ้ำจาก Mesh และ transform ของแต่ละ instance ที่ความละเอียด 0.001 ต่อสมาชิกเมทริกซ์
- ตรวจภาพส่งมอบ 21 ภาพ ขนาด 1024 × 1024 px มี silhouette ครบและอยู่ห่างขอบอย่างน้อย 77 px ตรวจจำนวนการ์ดใน Contact Sheet ตรงกับ CSV และ JSON
- SHA-256 ของไฟล์ต้นฉบับและไฟล์อ้างอิง 48 ไฟล์ตรงกันก่อนและหลังเรนเดอร์ มี Asset ที่เรนเดอร์ล้มเหลว 0 รายการในชุดนี้
