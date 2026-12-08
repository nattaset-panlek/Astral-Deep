# GalaxyMap

ระบบแผนที่กาแล็กซีที่แยกออกมาจาก Deep_Astral มี 2 ระบบ

1. **Map**: สร้างแผนที่กาแล็กซีจาก JSON ควบคุมกล้อง และคลิกเลือกกาแล็กซี
2. **InsideGalaxy**: กด F เพื่อสร้างระบบดาวด้านใน (ดาวฤกษ์ ดาวเคราะห์ วงโคจร)

## วิธีนำเข้าโปรเจกต์ใหม่

1. คัดลอกโฟลเดอร์ `GalaxyMap` ทั้งโฟลเดอร์ (รวมไฟล์ `.meta`) ไปไว้ใน `Assets/` ของโปรเจกต์ใหม่
2. ติดตั้ง package ใน Package Manager > Install package by name:
   - `com.unity.nuget.newtonsoft-json` (ใช้อ่าน JSON)
   - `com.unity.render-pipelines.universal` (scene ใช้ URP Volume)
   - `com.unity.inputsystem` (ปุ่มควบคุม ใช้ Input System แบบใหม่)
3. Tag `Glaxy` จะถูกเพิ่มให้อัตโนมัติโดย `Editor/EnsureGalaxyTag.cs`
4. เปิด `Scenes/GalaxyMap.unity` แล้วกด Play

## การควบคุม

| ปุ่ม | ทำอะไร |
|---|---|
| คลิกซ้ายที่กาแล็กซี | เลือก กล้องเลื่อนไปหา |
| F | เข้าไปในระบบดาวของกาแล็กซีที่เลือก |
| Esc | กลับไปแผนที่กาแล็กซี |
| W A S D | เลื่อนจุดที่กล้องมอง |
| Q / E | เลื่อนขึ้น / ลง |
| คลิกขวาค้าง + ลาก | หมุนกล้อง |
| ล้อเมาส์ | ซูม |

## โครงสร้าง

```
GalaxyMap/
  Scenes/GalaxyMap.unity      scene ตัวอย่าง (MapCamera + MapManager)
  Scripts/Map/
    readGalaxiesMap.cs        อ่าน galaxies.json, สร้างกาแล็กซี, สร้างระบบดาวด้านใน, คลาสข้อมูล JSON
    MapControl.cs             กล้อง WASD/หมุน/ซูม, คลิกเลือก, กด F
    MapNameSelect.cs          ป้ายชื่อกาแล็กซีบนจอ (UI Text) ยังไม่ได้วางใน scene
  Scripts/InsideGalaxy/
    planet.cs                 หมุนดาวรอบแกนตัวเอง
    PlanetOrbit.cs            โคจรรอบดาวฤกษ์
    CircleDrawer.cs           วาดเส้นวงโคจรด้วย LineRenderer
  Data/galaxies.json          ข้อมูลกาแล็กซี ระบบดาว ดาวเคราะห์ ดวงจันทร์ สถานี จุดขุดแร่
  Prefabs/GlaxyModel.prefab   กาแล็กซีบนแผนที่ (tag Glaxy + BoxCollider)
  Prefabs/None.prefab         object เปล่าที่ใช้สร้างดาวในระบบดาวด้านใน
  Materials/  Textures/       วัสดุและภาพที่ prefab, scene และ skybox ใช้
  Settings/CC_Map.asset       URP Volume profile ของ scene
```

## ข้อควรรู้

- ไม่ต้องลาก `target`, `GoupGalaxies` หรือ `InsideGoupGalaxies` ใส่ Inspector ถ้าเว้นว่าง โค้ดจะสร้างให้เองตอนเริ่มเกม
- ระบบดาวด้านในจะเกิดที่ตำแหน่งของ `InsideGoupGalaxies` (ค่าเริ่มต้น 0,0,0) และกด F แล้วกล้องจะย้ายไปที่นั่น
- `planet.cs` จะตั้งชื่อดาวเคราะห์ใหม่แบบสุ่ม (เช่น `ABCD-123`) ตอนเริ่ม ทำให้ชื่อจาก JSON ถูกแทนที่
- ดวงจันทร์ สถานี และจุดขุดแร่ ถูกสร้างเป็น object เปล่าแล้ว แต่ยังไม่มีโมเดลหรือการแสดงผล
