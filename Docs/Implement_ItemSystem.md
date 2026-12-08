# ระบบ Item และ Inventory (ทำแล้ว)

2026-12-07 · อนุมัติและเขียนแล้ว · แผนต่อ `Plan_ItemAndShip.md` · ต่อจาก `Handoff_Item_And_Content.md` §3 · ตรงกับ `tasks.md` 0.1.1, 0.1.2

> **เปลี่ยนแล้วใน `ITEM-SYS-2`:** ที่เก็บแยกเป็น cargo ต่อยาน / storage ต่อสถานี / hangar และความจุมาจาก module · ยึด `GDD/04` §1.3.1 เป็นปัจจุบัน

## วิธีใช้ทำร้านค้า

```csharp
PlayerCommands player = GameData.Player;
ItemContainer station = player.Storage(stationId);      // stationId = ข้อความที่ระบุสถานีได้ไม่ซ้ำ
int price = (int)GameData.Database.GetItem(id).BasePrice;

// ซื้อเข้ายาน: เช็กที่ว่างก่อนจ่าย
if (player.Inventory.CanAdd(id, n) && player.TrySpendCredits(price * n))
    player.Inventory.AddItem(id, n);

// ขายจากยาน
if (player.Inventory.RemoveItem(instanceId, n))
    player.AddCredits(price * n);
```

ซื้อยานใช้ `player.Hangar` · ราคา 0 อย่าเรียก `AddCredits`

## 1. เป้าหมาย

เรียกข้อมูล item และของของผู้เล่นได้จากจุดเดียว เพื่อเอาไปแสดงและใช้ต่อ

```csharp
Item def               = GameData.Database.GetItem("MAT_T0");      // คำนิยาม (อยู่ใน RAM)
ItemInstance got       = GameData.Player.AddItem("MAT_T0", 3);     // ไม่ใส่จำนวน = 1
ItemInstance first     = GameData.Player.Inventory.GetItem("MAT_T0");
bool removed           = GameData.Player.Inventory.RemoveItem(got.InstanceId, 2);
```

ไม่ทำรอบนี้: หน้าจอ, ซื้อขาย, ใช้/ติดตั้ง item, crafting, `Purity` / `AverageCost` (เพิ่มทีหลังได้ เซฟเก่าได้ค่าเริ่มต้น), จำกัดช่อง contract และ data

## 2. ทางเลือก

| ทาง | ข้อดี | ข้อเสีย |
|---|---|---|
| **ก. `GameData` เป็นทางเข้า static ที่ไม่เก็บข้อมูลผู้เล่นเอง (เลือก)** | เรียกได้ตามที่ต้องการ ข้อมูลผู้เล่นยังอยู่ใน `GameSessionState` ที่เซฟอยู่แล้ว | ใช้ได้หลัง Boot เท่านั้น |
| ข. Singleton MonoBehaviour เก็บของเอง | เขียนง่าย | ของซ้ำกับระบบเซฟ ต้องคอย sync |
| ค. ส่ง database/inventory ให้ทุกระบบทาง constructor | เทสต์ง่ายสุด | ไม่ได้รูปแบบการเรียกที่ต้องการ |

## 3. ชิ้นส่วน

| ชิ้น | โมดูล | หน้าที่ |
|---|---|---|
| `Item` และชนิดย่อย (มีแล้ว) | Data | คำนิยาม อ่านอย่างเดียว ห้ามแก้ค่าตอนเล่น |
| `ItemDatabase.GetItem(id)` (เพิ่ม) | Data | หาจาก dictionary · ไม่มี id = `null` · id ซ้ำในไฟล์ = error ตอนโหลด |
| `ItemInstance` (ใหม่) | Data | `InstanceId` (int), `ItemId`, `Quantity` |
| `Inventory` (ใหม่) | Data | `List<ItemInstance>` + `NextInstanceId` อยู่ใน `PlayerRuntimeData` เซฟไปกับผู้เล่น |
| `PlayerCommands` (ใหม่) | Core | สิ่งที่ `GameData.Player` คืน: `AddItem`, `Credits`, `Inventory` และกฎทั้งหมด |
| `GameData` (ใหม่) | Core | `Database`, `Player` |

- `Database` โหลด `Data/Item.json` ครั้งเดียวตอน Boot แล้วปล่อย TextAsset (เหลือแต่ object ใน RAM)
- `Player` ใช้ได้เฉพาะตอนมี session (ใน Game scene) นอกนั้น throw พร้อมข้อความบอกเหตุ
- `GameData.Player.Inventory` เป็นตัวคำสั่งใน Core ที่ครอบ `Inventory` ที่เซฟ ระบบอื่นไม่แก้ list ตรงๆ
- `SystemViewMode` เลิก parse `Item.json` เอง เปลี่ยนไปใช้ `GameData.Database`

## 4. กฎ

**AddItem(itemId, quantity = 1)**
- id ไม่มี หรือ quantity ≤ 0: throw (บั๊กของคนเรียก)
- storage `wallet`: บวกเข้า `Wallet.Credits` (int) คืน instance ชั่วคราว `InstanceId = 0` ไม่เก็บใน inventory
- ซ้อน stack ที่ `ItemId` เดียวกันจนเต็ม `MaxStack` (0 = ไม่จำกัด) ส่วนเกินเปิด stack ใหม่
- คืน stack สุดท้ายที่ได้รับของ ที่เหลือหาด้วย `GetItems(itemId)`
- storage `cargo` เกินเพดาน: คืน `null` และไม่เพิ่มอะไรเลย

**เพดาน cargo** (GDD 01 §3.2: overload ได้ถึง 150% ช่วง mid-game)
- ผลรวม `CargoUnits × Quantity` ≤ `cargoCap × 1.5`
- เพิ่มช่อง `cargoCap` ใน item ชนิด ship · ยานเริ่มต้น 3 (ตาม GDD) · ยานอื่นใส่ 3 และติด `draft` · ไม่รู้ยานใช้ 3
- โมดูลที่ติดตั้งแล้วจะไม่นับใน cargo (GDD แยก mass ของ module กับ cargo)

**Inventory**
- `GetItem(itemId)`: stack แรกของ id นั้น หรือ `null`
- `GetItems(itemId)`, `Count(itemId)`, `GetInstance(instanceId)`, `All`
- `RemoveItem(instanceId, quantity = 1)`: ไม่มี หรือของไม่พอ = `false` ไม่เปลี่ยนอะไร · เหลือ 0 ลบ instance
- `InstanceId` เริ่มที่ 1 ไม่ใช้ซ้ำ

**เซฟ:** ไม่ต้องขึ้น version เซฟเก่าได้ inventory ว่าง · `SavePersistenceService.Read` เพิ่มเช็ก `Inventory` ไม่เป็น null

**ยาน** (เพิ่มระหว่างเขียน)
- ยานเป็น item · `Player.Ship`, `Player.UseShip(instanceId)` · ลบลำที่ขับอยู่ไม่ได้
- `ShipLoadoutData` เก็บ `ShipId` (item) และ `ShipInstanceId` (ลำไหน)
- ผู้เล่นที่มีเซฟได้ยานตาม `ShipId` (ไม่มีใช้ `SHIP_S01`) และบินด้วย prefab ของ item นั้น
- ทางลัดนักพัฒนา (Start Scene = Game) ไม่ได้ยานให้ ใช้ยานที่ตั้งในฉากเหมือนเดิม

## 5. เทสต์ (EditMode)

stack และล้น `MaxStack`, cargo เต็ม, id ไม่มี, ลบเกินจำนวน, เงินเข้า wallet, เซฟแล้วอ่านกลับ (`InstanceId` เดิม), เซฟเก่าไม่มี inventory
จากนั้น recompile, test run, Play `Scenes/Main.unity` Console 0 error

## 6. ให้คนเขียนตัดสินเอง

ชื่อไฟล์ย่อย, รูปแบบข้อความ error
