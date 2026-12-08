# Handoff: Item, ยาน และ Save

เขียน 2026-12-08 · สำหรับ Agent ที่ทำระบบอื่นซึ่งใช้ของเหล่านี้ (ร้านค้า, สถานี, HUD, ขนส่ง, ต่อสู้ ฯลฯ)

อ่านก่อน: `CLAUDE.md`, `Docs/CodingStandards.md`, `tasks.md` · ดีไซน์: `GDD/04` §1.3.1-1.3.2 · แผน: `Plan_ItemAndShip.md`

## 1. สถานะ

| ใช้ได้แล้ว | ยังไม่มี |
|---|---|
| item database, ที่เก็บของ 3 แบบ, เงิน, module, ยานจากข้อมูล, เซฟ/โหลด | หน้าจอ inventory/ร้านค้า, เทียบท่า, Delivery, Storage Network, ความเสียหาย, อาวุธ |

ตรวจล่าสุดของฝั่ง item (2026-12-07 23:51): EditMode 166/166, Play ยาน 3 ลำ Console 0 error · หลังจากนั้นมีงานเมนู/Settings (`ST-7..9`) แก้โปรเจกต์ต่อ ให้รันเทสต์เองก่อนเริ่ม

**ยังไม่ได้ลองกับ Addressables ที่ build จริง** ต้อง build content ใหม่ก่อน build เกม

## 2. ไฟล์

| ที่ | มีอะไร |
|---|---|
| `Data/Item.json` | คำนิยาม item ทุกชนิด รวมยาน (ชื่อ ราคา `storage` `cargoUnits` `maxStack`) |
| `Data/Ship.json` | ต่อยาน (id เดียวกับ item): mesh, texture, สีหน้าต่าง, `hullPoints`, `flight`, `slots`, `starterModules`, `thrusters` (`position` = กลางปาก thruster ใน space ของ mesh หน่วยเมตร +Z คือหัวยาน, `width`, `height`, `length` ของเปลว) |
| `Data/Scripts/Items/`, `Ships/`, `Session/` | คลาสข้อมูลล้วน |
| `Core/Scripts/Items/` | `GameData`, `PlayerCommands`, `ItemContainer` (กฎทั้งหมดอยู่ที่นี่) |
| `Core/Scripts/Save/` | `GameSessionState`, `SavePersistenceService` |
| `Addressable/Ships/Ship_Surface.mat` | material เดียวของยานทุกลำ |
| `Addressable/Ships/Ship_Thruster.mat` | material เดียวของเปลว thruster (สี, Power, Softness) |

(path เขียนแบบเดิมก่อนจัดโฟลเดอร์ 2026-12-08: สคริปต์อยู่ `Assets/Scripts/<Module>/`, JSON อยู่ `Assets/Addressable/Data/`)

## 3. วิธีใช้ (ทางเดียว: `GameData`)

```csharp
Item def              = GameData.Database.GetItem("MAT_T0");   // ไม่มี = null
ShipDefinition ship   = GameData.Ships.Get("SHIP_S01");
PlayerCommands player = GameData.Player;                       // เฉพาะตอนอยู่ Game scene ไม่งั้น throw
```

| ต้องการ | เรียก |
|---|---|
| ให้ของ (เข้าที่ตามชนิดเอง) | `player.AddItem(id, n)` |
| cargo ลำที่ขับ / ลำอื่น | `player.Inventory` / `player.CargoOf(shipInstanceId)` |
| ของที่สถานี / ยาน สกิน blueprint | `player.Storage(stationId)` / `player.Hangar` |
| ในที่เก็บ | `All, GetItem, GetItems, Count, GetInstance, CanAdd, AddItem, RemoveItem, Move, Used, Limit` |
| เงิน | `player.Credits`, `AddCredits(n)` (n > 0), `TrySpendCredits(n)` |
| ยาน | `player.Ship`, `UseShip(instanceId)` |
| module | `ModulesOf(shipId)`, `FitModule(from, moduleId, shipId)`, `UnfitModule(shipId, moduleId, to)` |
| รู้ว่าของเปลี่ยน | `player.Changed += ...` (อย่าลืม `-=`; ตัว `PlayerCommands` อยู่ตลอด session) |

ซื้อของ: `CanAdd` ก่อน แล้วค่อย `TrySpendCredits` แล้ว `AddItem` (ตัวอย่างใน `Implement_ItemSystem.md`)

**ผลเมื่อทำไม่ได้**
- `AddItem`: ที่ไม่พอ = `null` · id ไม่มี, จำนวน ≤ 0, ใส่ผิดที่เก็บ = throw
- `RemoveItem`, `Move`, `FitModule`, `UnfitModule`, `UseShip`, `TrySpendCredits`: คืน `false` และไม่เปลี่ยนอะไร
- เงิน (`CUR_CREDIT`) ผ่าน `AddItem` ได้ instance ชั่วคราว `InstanceId = 0`

## 4. กฎที่ห้ามพัง

- ห้ามแก้ `ItemInstance`, list ใน `Inventory`, หรือ `Wallet` ตรงๆ ใช้คำสั่งใน Core เพิ่มคำสั่งใหม่ที่ `PlayerCommands` / `ItemContainer` พร้อมเทสต์
- `Item` / `ShipDefinition` เป็นคำนิยามที่ใช้ร่วมกัน ห้ามแก้ค่าตอนเล่น
- `ItemId` ห้ามเปลี่ยนชื่อ (เซฟอ้างอยู่) · `InstanceId` ไม่ใช้ซ้ำ
- `GameData` คือ static ตัวเดียวที่ `CodingStandards.md` ยอมให้ ห้ามเพิ่ม singleton อื่น
- `GalaxyMap` กับ `SystemView` ห้ามอ้างกัน
- ห้ามเขียนไฟล์ใน `Model/Ship/Materials/` และห้ามสร้างฉากใหม่ทับ (patch เฉพาะจุด)

## 5. Save

- ไฟล์ละ 1 นักบินที่ `Application.persistentDataPath/Saves/<SaveId>.json` มี `.bak` · ไฟล์อ่านไม่ได้จะถูกข้าม ไม่ลบ
- โครง: `PlayerSaveState → PlayerRuntimeData { Profile, Wallet, Inventory, Loadout, Route }`
- `Inventory { Items (hangar), Stations[stationId], NextInstanceId }` · ยานแต่ละลำเก็บ `HullPoints, Modules, Cargo` ใน `ItemInstance` ของมัน
- `Loadout { ShipId, ShipInstanceId }`
- **เพิ่มข้อมูลใหม่:** ใส่ property พร้อมค่าเริ่มต้นใน `PlayerRuntimeData` เซฟเก่าได้ค่าเริ่มต้นเอง · ขึ้น `CurrentVersion` เฉพาะเมื่อเปลี่ยนชื่อ ลบ หรือเปลี่ยนความหมาย · section ใหม่ให้เพิ่มเช็ก null ใน `SavePersistenceService.Read`
- เซฟด้วย `GameModeManager.SaveGame()` · ระบบที่ถือค่าสดอยู่ ให้เขียนลง `Session` ตอน event `Saving` (ตัวอย่าง `SystemViewMode.WriteShipPose`)
- เข้า Game scene ตรง (ทางลัดนักพัฒนา) ไม่เขียนเซฟ เปลี่ยนยานทดสอบที่ `GameModeManager._developerShipId` ในฉาก Boot

## 6. ยาน

- `SystemViewMode.LoadAsync` โหลด mesh/material/texture ตาม `Player.Ship` แล้ว `SpawnShip` ประกอบ GameObject + `StandardShip.Configure(stats)` ไม่ใช้ prefab แล้ว
- `UseShip` เปลี่ยนข้อมูลทันที แต่โมเดลเปลี่ยนตอนโหลด Game scene ครั้งถัดไป
- เพิ่มยานใหม่: item ชนิด `ship` ใน `Item.json` + แถวใน `Ship.json` + mesh/texture ใน `Assets/Addressable/` (`ShipDataTests` เช็กให้)
- prefab ยานเก่าใน `Addressable/Ships/` กับ `ShipPrefabBuilder` ลบแล้ว (2026-12-08) เหลือ `Ship_Surface.mat`

## 7. ช่องว่างที่งานถัดไปจะเจอ

- **id สถานี:** `Storage()` รับ string อะไรก็ได้ · มี `Route.CurrentStationKey` ("system:planet:station") ประกาศไว้แต่ยังไม่มีใครเขียนค่า ให้ใช้รูปแบบนี้ ไม่งั้นสถานีเดียวอาจมีที่เก็บ 2 ที่
- ยังไม่มีตำแหน่งจอดของยานที่ไม่ได้ขับ `UseShip` สลับได้ทุกที่
- effect ของ module มีผลแค่ `cargoCap` ค่าอื่น (sensor, warp, cooling) ยังไม่ถูกอ่าน · `massT` ยังไม่มีผลกับการบิน
- `HullPoints` ยังไม่มีอะไรลดหรือซ่อม ต้องเพิ่มคำสั่งใน `PlayerCommands`
- ราคาเป็น `double` (`BasePrice`) เงินเป็น `int` คนทำร้านค้าต้องกำหนดการปัดเอง
- `Item.json`: recipes และ `families` ยังไม่มีโค้ดอ่าน · แถว `"draft": true` คือค่าที่ผู้ใช้ยังไม่ยืนยัน

## 8. ที่ยังไม่ได้ยืนยันกับผู้ใช้

- Cargo Rack Mk.I = "ความจุ 5" (GDD เขียน +2 ผลเท่ากันบนยานเริ่มต้น)
- module เริ่มต้นของ S02/S03 และจำนวนช่องชนิดละ 1
- ข้อเสนอการขนส่งใน `GDD/04` §1.3.2 (เวลานับเฉพาะตอนเล่น, จุดรับของ, ยานจอดที่สถานี)

## 9. ตรวจก่อนบอกว่าเสร็จ

```powershell
unity command script recompile
```

```powershell
unity command test run --timeout 400
```

```powershell
unity command editor.playmode start
```

จากนั้นเช็ก Console 0 error แล้ว `unity command editor.playmode stop` · อาจมี session อื่นใช้ Editor อยู่ ถ้าเจอ Play ที่ตัวเองไม่ได้กด อย่าหยุดเอง
