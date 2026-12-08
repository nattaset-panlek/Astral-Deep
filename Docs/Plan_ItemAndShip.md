# แผนพัฒนา: Item, ยาน และ Module

2026-12-07 · เฟส 1-2 ทำแล้ว ต่อไปคือร้านค้า · ฐานที่ทำแล้วอยู่ใน `Implement_ItemSystem.md`

## เปลี่ยนยานยังไง

ยานคือ item (`type: ship`) ได้มาแล้วเป็น `ItemInstance` ใน inventory

```csharp
ItemInstance mule = GameData.Player.AddItem("SHIP_S02");
GameData.Player.UseShip(mule.InstanceId);          // ลำที่ขับอยู่ = GameData.Player.Ship
var data = (ShipItem)GameData.Database.GetItem(mule.ItemId);
```

ตอนนี้โมเดลยานในฉากเปลี่ยนเมื่อโหลดฉาก Game ครั้งถัดไป การสลับทันทีอยู่ในเฟส 3

## แต่ละยานเก็บ module ยังไง (ข้อเสนอ)

**module ที่ติดตั้งแล้วย้ายจาก inventory ไปอยู่ใน `ItemInstance` ของยานลำนั้น**

```
Inventory
├─ #1 SHIP_S01   Modules: [ #4 MOD_SCANNER_MK1 ]
├─ #2 SHIP_S02   Modules: [ ]
└─ #3 MAT_T0 x3
```

- แต่ละลำจำของตัวเอง สลับยานแล้ว module ไม่หาย
- ของที่ติดตั้งแล้วไม่นับ cargo ไม่โผล่ใน `GetItem` และขายหรือลบโดยไม่ตั้งใจไม่ได้
- ทางที่ไม่เลือก: ให้ module อยู่ใน inventory แล้วจด `FittedTo` ไว้ · ทุกคำสั่งค้นหา นับ และ cargo ต้องคอยกรองออก

ช่องของยานกำหนดใน `Item.json` เช่น `"slots": { "sensor": 1, "thruster": 1, "warpDrive": 1, "reactor": 1, "cooling": 1, "cargo": 1, "utility": 1, "weapon": 1 }`

```csharp
GameData.Player.FitModule(shipInstanceId, moduleInstanceId);    // false: ไม่มีช่องว่างชนิดนั้น
GameData.Player.UnfitModule(shipInstanceId, moduleInstanceId);  // false: cargo ไม่พอรับคืน
GameData.Player.ModulesOf(shipInstanceId);
```

## เฟส

| เฟส | งาน | เสร็จเมื่อ |
|---|---|---|
| 0 ✅ | `GameData`, `ItemDatabase`, inventory, ยานเป็น item, เซฟ | ทำแล้ว |
| 1 ✅ | ช่อง module (รวม `weapon`), ติดตั้ง/ถอด, module เริ่มต้นของแต่ละยาน, event ตอนของเปลี่ยน | เทสต์: ติดตั้ง ถอด เซฟแล้วอ่านกลับ |
| 2 ✅ | แยกที่เก็บ: Cargo Hold ต่อยาน (ความจุจาก module) และ Station Storage ต่อสถานี · แทน inventory รวมที่มีตอนนี้ | เทสต์: ย้ายของระหว่างยานกับสถานี, สลับยานแล้ว cargo อยู่กับลำเดิม |
| 3 | module มีผลกับ stat ยาน, สลับยานในฉากทันที | เปลี่ยนยานแล้วเห็นโมเดลใหม่ |
| 4 | เทียบท่า และหน้าต่าง Storage / Cargo / Hangar | ทำทุกอย่างของเฟส 1-3 ได้จากจอ |
| 5 | Delivery และ Storage Network (เวลา ค่าบริการ จุดรับของ) | สั่งส่ง A → B แล้วของถึงตามเวลา |
| 6 | ซื้อขาย ราคา สัญญาขนส่ง | ซื้อถูกขายแพงข้ามสถานีได้ |
| 7 | salvage, mining, consumable, crafting, `Purity` | เก็บ → คราฟต์ → ใช้/ขาย ครบรอบ |
| 8 | การต่อสู้: อาวุธ ความเสียหาย ศัตรู (ต้องออกแบบแยก) | - |
| - | จัดโฟลเดอร์ Addressable ตามยานและสกิน (`Handoff_Item_And_Content.md` §2) ทำแทรกเมื่อไรก็ได้ | - |

ที่เก็บของและการขนส่ง: `GDD/04` §1.3.2

หมายเหตุเฟส 1: `GameData.Player` สร้าง `PlayerCommands` ใหม่ทุกครั้ง event จึงต้องย้ายไปถือไว้หนึ่งตัวต่อ session ใน `GameModeManager`

## ชนิดช่อง (ตัดสินแล้ว)

รวมชุดของ GDD กับ `Item.json` เป็น 7 ชนิด แล้วเพิ่ม `weapon` เป็นช่องที่ 8 ดู `GDD/04` §1.3.1 · จำนวนช่องของ S01-S03 ใส่ชนิดละ 1 เป็น draft
