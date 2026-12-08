# Handoff: โครงสร้าง Item, เนื้อหา Addressable และ Inventory

> งาน item/ยาน/save ดู `Handoff_Item_Ship_Save.md` (ใหม่กว่า) · ไฟล์นี้เหลือใช้เฉพาะ §2 จัดโฟลเดอร์เนื้อหา

เขียน 2026-12-07 · ผู้ใช้สั่งพักเรื่องนี้ไว้ก่อน (ไปทำเมนู)

## 1. ที่ทำเสร็จแล้ว (EditMode 149/149, Play จาก content ที่ build: สกินขึ้น, ค้าง 3→0→3, Console 0 error)

- `Assets/AstralDeep/Data/Item.json`: `families`, `items`, `recipes` · ช่องกลางของทุกไอเทม (ชื่อ ราคา tier ที่เก็บ น้ำหนัก stack) + ก้อนข้อมูลชื่อเดียวกับ `type` · `"draft": true` = ค่าที่ยังไม่มีใน GDD
- `Data/Scripts/Items/`: `Item` (abstract) → `CurrencyItem`, `ResourceItem`, `ConsumableItem`, `ModuleItem`, `BlueprintItem`, `CollectableItem`, `QuestItem`, `ShipItem`, `AppearanceItem` (`Kind` = Base/Skin) · `ItemDatabase` อ่าน/เขียน JSON โดยไม่ทิ้งช่องที่ไม่รู้จัก
- สกิน: `ship_skins.json` เลิกใช้ ชื่อและราคาอยู่ใน `Item.json` · `Editor/ShipSkinSync.cs` + `ShipSkinWatcher.cs` เติมไอเทม `appearance` เองเมื่อวางรูป
- ตอนเล่น: `SystemViewMode._shipSkin` (เช่น `S01/Sample`, ว่าง = หน้าตาเดิม) โหลดผ่าน `AssetScope`
- ยังไม่มีระบบเกมอื่นอ่าน `Item.json`

### โครงไฟล์ตอนนี้ (แยกตามชนิดไฟล์ ผู้ใช้ไม่ต้องการแบบนี้)

```
Assets/Addressable/{Ships,Models,Textures,Skins}/   (ติ๊ก addressable ระดับโฟลเดอร์ กลุ่ม "Ships")
Assets/AstralDeep/Data/Item.json                    (ติ๊กเป็นไฟล์ address Data/Item.json)
Assets/AstralDeep/Model/Ship/Materials/             (material ที่ผู้ใช้ตั้งมือ)
```

## 2. ค้าง ก: จัดเนื้อหาแยกตามยาน

> 2026-12-09: prefab ยานและ `ShipPrefabBuilder` ถูกลบแล้ว (`SHIP-CLEANUP`) ต้องปรับแผนข้อนี้ก่อนลงมือ

ผู้ใช้สั่ง: "เก็บ Addressable ให้ถูกต้องตามโครงสร้างก่อน แล้วจะให้ระบบอ่านข้อมูลเอา" โครงของผู้ใช้คือ `Ship { Model, Texture { Skin, Base } }`

```
Assets/Addressable/
  Data/Item.json
  Ships/S01_Lantern/          ← ติ๊ก addressable ทีละยาน, กลุ่มแบบ Pack Separately
          Ship_S01_Lantern.prefab
          Model/     SHIP_S01_Lantern.fbx
          Material/  S01_Lantern.mat
          Texture/Base/          Base, Decoration, PanelSeams, Glow
          Texture/Skin/<ชื่อ>/    เฉพาะไฟล์ที่เปลี่ยน
  Ships/S02_Mule/, Ships/S03_Sparrow/
  Shared/Wear_Scuffs.png
```

**สถานะ: ยังไม่ได้ย้าย** คำสั่งย้ายถูก permission classifier ของ Claude Code บล็อก (Destructive or Unwanted Actions) ต้องให้ผู้ใช้อนุญาตก่อน อย่าหาทางเลี่ยง · เรื่อง material: เสนอผู้ใช้ว่า "ย้ายอย่างเดียว ไม่แก้ค่าข้างใน" ควรขอคำยืนยันตรงๆ เพราะเคยสั่งไม่ให้เขียนโฟลเดอร์นั้น

ย้ายด้วย `AssetDatabase.MoveAsset` (GUID เดิม reference ไม่หลุด) แล้วเทียบ md5 ก่อนหลัง จากนั้นแก้:
- `Item.json`: `ship.hull`, `ship.prefab`, `appearance.ship` เป็นชื่อโฟลเดอร์ (`S01_Lantern`) · **id ของไอเทมคงเดิม**
- `AppearanceItem.AddressOf` (Base → `Texture/Base`, Skin → `Texture/Skin/<variant>`), `ItemDatabase` (ต้นทาง id ของไอเทมใหม่)
- `SystemViewMode` (เช็กว่า prefab = `Ship_<ship>`), `ShipPrefabBuilder` (path), `ShipSkinSync` (สแกน `Ships/*/Texture` และติ๊กโฟลเดอร์ยานใหม่เอง ต้องเพิ่ม `Unity.Addressables.Editor` ใน Editor asmdef), `ShipSkinWatcher`, `ItemDatabaseTests`
- build content แล้ว Play แบบ Use Existing Build จากนั้นสลับกลับ Asset Database
- อัปเดต `Implement_ScenesAndAssets.md` §13 (ตอนนี้ยังเขียนโครงเก่าและ `ship_skins.json`), `Architecture.md` §6, บันทึกความจำเรื่อง material

## 3. ค้าง ข: `ItemInstance` และ Inventory

**ทำแล้ว 2026-12-07** ดู `Implement_ItemSystem.md` และ `Plan_ItemAndShip.md` ข้อความข้างล่างเป็นข้อเสนอเดิม

ผู้ใช้สั่ง: ต้องมี `ItemInstance` = ของที่เกิดขึ้นหลังมีการ Give / Add เข้า inventory · `Item` คือคำนิยาม ห้ามแก้ค่าบนมันตอนเล่น

ข้อเสนอ (ยังไม่อนุมัติ):
- `ItemInstance { InstanceId, ItemId, Quantity, Purity (π 1.0–2.0), AverageCost }` อยู่ใน `AstralDeep.Data` เป็นข้อมูลล้วน save ได้ · อ้างคำนิยามด้วย `ItemId`
- ที่เก็บตาม `Item.Storage`: wallet (ตัวเลขเดียว), cargo (จำกัดด้วย `CargoUnits`), data, hangar (ยานและหน้าตา), knowledge (blueprint), contract
- ซ้อน stack เมื่อ `ItemId` และ `Purity` เท่ากัน ไม่เกิน `MaxStack` (0 = ไม่จำกัด)
- คำสั่งอยู่ฝั่ง Core (`Give`, `Remove`, `TrySpendCredits`) ระบบอื่นอ่าน snapshot ไม่แก้ตรง (กฎใน `CLAUDE.md`)
- ตรงกับ `tasks.md` `0.1.1`, `0.1.2` (`PlayerWallet`, `CargoHoldState`, `ShipLoadoutData`) และแผน save ใน `Implement_StartMenuAndLoading.md` (ST-4)
- เทสต์ขั้นต่ำ: stack, เต็มช่อง, ของไม่มี id, เงินไม่พอ, save แล้วอ่านกลับ

ต้องถามผู้ใช้: cargo เกินความจุได้ไหม (GDD มี Overcap) · โมดูลที่ติดตั้งอยู่นับใน cargo ไหม
