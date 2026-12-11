"""Build the Astral Deep Vertical Slice deck (one or two slides per section of Docs/Game_Direction_Pitch.md).

Writes deck_cmds.txt for deckcraft-cli (see README in this folder for the build commands).
Run: python Docs/Showcase/deck/build_deck.py
"""
from deck_kit import *  # noqa: F403  (helpers + palette shared with build_concept.py)

begin()
# ---------------------------------------------------------------- 0 cover
pic("station_cover", [0, 0, 960, 540])
shade_left(560)
text([M, 150, 500, 16], "XEAR INTERACTIVE", size=10, color=ACCENT, spacing=5, anim=False)
text([M, 176, 600, 70], "ASTRAL DEEP", size=54, bold=True, spacing=10)
text([M, 252, 520, 24], "Space Sim  /  Trading  /  Exploration", size=15, color=DIM)
text([M, 300, 460, 60], "ทิศทางของเกม ตอนนี้อยู่ตรงไหน และจะไปทางไหนต่อ\nเอกสารประกอบ Vertical Slice", size=16, line=1.25)
text([M, 480, 500, 16], "PRE-ALPHA  DECEMBER 2026", size=9, color=DIM, spacing=4, anim=False)

# ---------------------------------------------------------------- 1 one-liner
slide()
pic("ship_lantern", [0, 0, 960, 540])
shade_left(560)
label("01  THE GAME")
text([M, 96, 400, 130], "เป็นนักบินรับจ้างตัวเล็ก ๆ\nในกาแล็กซีที่มี 1,000 ระบบดาว", size=26, bold=True, line=1.15)
text([M, 214, 380, 100], "เริ่มจากยานมือสองกับเงิน 40 เครดิต ทุกการตัดสินใจเรื่องของที่บรรทุก เส้นทาง และความเสี่ยง คือกำไรหรือหายนะของคุณเอง", size=15, color=DIM, line=1.3)
text([M, 318, 380, 60], "ความสนุกไม่ได้มาจากการยิงกันรัว ๆ แต่มาจาก Risk-Calculated Agency: ยอมเสี่ยงแค่ไหนเพื่อกำไรเท่าไร", size=15, color=ACCENT, line=1.3)
for i, (k, v) in enumerate([("PLATFORM", "PC (Steam)"), ("ENGINE", "Unity 6 URP"), ("MODE", "เล่นคนเดียว ออฟไลน์")]):
    text([M + i * 130, 420, 120, 14], k, size=8, color=DIM, spacing=3, anim=False)
    text([M + i * 130, 438, 125, 20], v, size=13)
footer(1)

# ---------------------------------------------------------------- 2 hook: scale is real data
slide()
pic("map_route", [0, 0, 960, 540])
box([0, 0, 960, 540], fill=GROUND, transparency=0.1)
label("02  THE HOOK")
title("จักรวาลที่ใหญ่จริง และไม่ว่างเปล่า")
stats = [("1,000", "ระบบดาว", "star"), ("2,367", "สถานี", "dock"), ("3,903", "ดาวเคราะห์", "planet"), ("5,638", "ดวงจันทร์", "moon")]
for i, (n, s, k) in enumerate(stats):
    x = M + i * 212
    text([x, 132, 200, 60], n, size=44, bold=True, color=ACCENT if i == 1 else INK)
    icon(k, x, 195, 14, "dim")
    text([x + 20, 192, 180, 20], s, size=13, color=DIM)
text([M, 226, 848, 20], "สร้างจาก seed เดียวใน Galaxies.json เข้ากี่ครั้งก็หน้าตาเดิม", size=12, color=DIM)
box([M, 268, 848, 1], fill=LINE)
hook_icons = ["credit", "wreck", "search", "jump"]
hooks = [
    ("เศรษฐกิจ", "ราคาขึ้นกับความปลอดภัย เทคโนโลยี และอุปสงค์ วิ่งเส้นเดิมซ้ำราคาจะตก"),
    ("ความเสี่ยง", "Overcap ยัดเกินพิกัดได้ แลกกับยานหนัก ร้อน และถูกตรวจจับง่าย"),
    ("การค้นพบ", "6 ความลับที่เกมไม่สอน เกิดจากกฎฟิสิกส์และตลาดจริง"),
    ("ตอนจบ", "4 Charters มีฉากจบจริง แล้วเล่นต่อในเซฟเดิมด้วย Open Cap"),
]
for i, (h, b) in enumerate(hooks):
    x = M + i * 212
    icon(hook_icons[i], x, 290, 18)
    text([x + 26, 288, 170, 22], h, size=15, bold=True)
    text([x, 316, 190, 90], b, size=12.5, color=DIM, line=1.3)
text([M, 440, 848, 40], "สำหรับแฟนเกมอวกาศเชิงจำลองและการค้า ที่อยากเล่นคนเดียว ไม่ผูกกับเกมออนไลน์ และไม่ต้องรอหลายร้อยชั่วโมงก่อนจะสนุก", size=13, color=INK, line=1.3)
footer(2)

# ---------------------------------------------------------------- 3 pillars
slide()
label("03  DESIGN PILLARS")
title("หกข้อที่ทุกระบบต้องตอบให้ได้")
pillars = [
    ("ทุกตัวเลขมีความหมาย", "มวลยานคุมอัตราเร่ง การเลี้ยว ระยะจัมป์ และเชื้อเพลิง ผู้เล่นเห็นผลก่อนตัดสินใจ"),
    ("เงินต้องรู้สึกดี", "ทุกการขายบอกที่มาของกำไรชัด ๆ พร้อมป้ายอย่าง ARBITRAGE x4.33"),
    ("นอกกรอบ เสี่ยงกว่า แต่คุ้มกว่า", "งานบอร์ดปลอดภัยแต่ได้น้อย การค้าข้ามเขตอันตรายได้มากกว่าหลายเท่า"),
    ("ค้นพบเอง ไม่มีใครชี้", "รางวัลที่ดีที่สุดซ่อนอยู่ในกฎของโลก ไม่ใช่ในเควสต์"),
    ("ของชิ้นเดียว หลายทางเลือก", "ขายเลย ขนไปขายที่อื่น กลั่นให้บริสุทธิ์ขึ้น หรือประกอบเป็นโมดูล"),
    ("จบได้ แต่ไม่ต้องหยุด", "มีเป้าหมายใหญ่ชัดเจน จบแล้วจักรวาลยังเปิดกว้างต่อ"),
]
for i, (h, b) in enumerate(pillars):
    x, y = M + (i % 3) * 288, 150 + (i // 3) * 170
    box([x, y, 264, 1], fill=LINE)
    text([x, y + 16, 40, 30], f"{i + 1:02d}", size=22, bold=True, color=DIM)
    text([x, y + 54, 260, 24], h, size=16, bold=True)
    text([x, y + 84, 250, 70], b, size=12.5, color=DIM, line=1.3)
footer(3)

# ---------------------------------------------------------------- 4 core loop
slide()
label("04  CORE LOOP")
title("หนึ่งเที่ยวบิน คือหนึ่งการตัดสินใจ")
steps = [("ที่สถานี", "ดูงาน ราคา อุปกรณ์"), ("จัดของ", "เลือกเส้นทางบนแผนที่"), ("บิน + จัมป์", "ข้ามระบบดาว"),
         ("ระหว่างทาง", "เก็บซาก สแกนสัญญาณ"), ("เทียบท่า", "ส่งงาน ขาย ประกอบ"), ("อัปเกรดยาน", "เปิดงานและเส้นทางใหม่")]
step_icons = ["dock", "parts", "jump", "wreck", "credit", "ship"]
for i, (h, b) in enumerate(steps):
    x = M + i * 144
    box([x, 140, 128, 84], fill=None, line=INK if i == 0 else LINE, preset="roundRect")
    icon(step_icons[i], x + 12, 154, 15)
    text([x + 33, 152, 92, 22], h, size=14, bold=True)
    text([x + 12, 178, 110, 40], b, size=11, color=DIM, line=1.2)
    if i < len(steps) - 1:
        box([x + 130, 181, 12, 2], fill=ACCENT)
text([M, 232, 848, 16], "แล้ววนกลับไปที่สถานี กับยานที่ดีขึ้นและเส้นทางที่ไกลขึ้น", size=11, color=DIM)
loops = [("MICRO", "30 วินาที ถึง 3 นาที", "บินเข้าหาเป้า คุมความเร็ว ความร้อน เทียบท่าให้รอด", "ตึงแล้วโล่ง"),
         ("MESO", "10 ถึง 25 นาที", "วางแผนหลายจัมป์ จัดของ ขายทำกำไร คราฟต์", "อีกเที่ยวเดียว"),
         ("MACRO", "2 ถึง 12 ชั่วโมง", "ขยายจากเขตปลอดภัยสู่เขตไร้กฎหมาย ไล่ตาม Charter", "ความภูมิใจ")]
for i, (k, t, d, f) in enumerate(loops):
    y = 290 + i * 66
    box([M, y, 848, 1], fill=LINE)
    text([M, y + 16, 90, 18], k, size=11, color=ACCENT, spacing=3)
    text([M + 100, y + 14, 160, 20], t, size=14, bold=True)
    text([M + 270, y + 14, 420, 40], d, size=13, color=DIM)
    text([M + 700, y + 14, 148, 20], f, size=14, align="right")
footer(4)

# ---------------------------------------------------------------- 4b profit ladder (design targets)
slide()
label("04  CORE LOOP  /  DESIGN TARGET")
title("ยิ่งเข้าใจกฎของโลก ยิ่งได้มาก")
text([M, 112, 520, 20], "กำไรต่อเที่ยวเทียบกับงานขนส่งปลอดภัย (ตัวเลขเป้าหมายจากการออกแบบ ยังไม่ได้วัดในเกม)", size=12, color=DIM)
ladder = [(1, "1x", "ชั่วโมงแรก", "รับงานขนส่งปลอดภัย ได้ 70 เครดิตต่อเที่ยว"),
          (2, "2x", "เริ่มสังเกต", "ของชิ้นเดียวกัน สถานีชายขอบขายได้แพงกว่า บินไปขายเอง"),
          (6, "6x", "เก่งขึ้น", "สามเหลี่ยมการค้าข้าม 3 ระบบ"),
          (14, "14x", "กล้าเสี่ยง", "Overcap + กลั่น Purity ผ่านเขตอันตราย แต่ยานหนัก ร้อน และโจรเห็นง่าย")]
base_y, unit = 470, 22
for i, (v, n, h, b) in enumerate(ladder):
    x = M + i * 212
    hgt = v * unit
    box([x, base_y - hgt, 56, hgt], fill=ACCENT if i == 3 else None, line=None if i == 3 else DIM)
    text([x, base_y - hgt - 40, 120, 36], n, size=28, bold=True, color=ACCENT if i == 3 else INK)
    text([x + 68, base_y - 96, 140, 20], h, size=14, bold=True)
    text([x + 68, base_y - 72, 136, 80], b, size=11, color=DIM, line=1.25)
box([M, base_y, 848, 1], fill=LINE)
footer(5)

# ---------------------------------------------------------------- 5a features: playable
slide()
label("05  KEY FEATURES  /  PLAYABLE NOW")
title("กาแล็กซีที่มีเหตุผล การบินที่รู้สึกถึงสเกล")
pic("map_select", [M, 130, 414, 233])
pic("orbit_order", [M + 434, 130, 414, 233])
icon("star", M, 380, 16)
text([M + 24, 378, 380, 22], "แผนที่กาแล็กซี", size=15, bold=True)
text([M, 404, 400, 60], "1,000 ระบบดาว แบ่งเขต High-Sec, Mid, Low และ Null-Sec เลือกจุดหมายแล้ววางเส้นทางหลายจัมป์ได้", size=12.5, color=DIM, line=1.3)
icon("orbit", M + 434, 380, 16)
text([M + 458, 378, 380, 22], "บินในระบบดาวด้วยสเกลจริง", size=15, bold=True)
text([M + 434, 404, 400, 60], "ยานไม่กี่ร้อยเมตร ดาวเคราะห์หลายพันกิโลเมตร สั่งบิน สั่งโคจร วาร์ปในระบบ และจัมป์ข้ามระบบ", size=12.5, color=DIM, line=1.3)
footer(6)

# ---------------------------------------------------------------- 5b features: designed
slide()
label("05  KEY FEATURES  /  DESIGNED, NEXT TO BUILD")
title("ระบบที่ออกแบบเสร็จแล้ว รอเข้าเกม")
feats = [("เศรษฐกิจ", "5 ตระกูล x 4 ระดับ = 20 ทรัพยากร", "ราคาตามความปลอดภัยและอุปสงค์ ขายเยอะราคาตกแล้วฟื้นตามเวลา Purity กลั่นให้บริสุทธิ์ขึ้น ขายแพงขึ้น"),
         ("Overcap", "100% ถึง 150%", "ยัดของ เร่งเครื่อง อัดพลังงานเกินพิกัด แลกกับความร้อน การถูกตรวจจับ และจัมป์ช้าลง ทุกอย่างเห็นเป็นตัวเลขก่อน"),
         ("Power Allocation", "เครื่องยนต์ / เซนเซอร์ / ระบายความร้อน", "โยกพลังงานได้ตลอด น้ำหนักบรรทุกเปลี่ยนการบินจริง ยานเต็มเลี้ยวกว้างและเร่งช้า"),
         ("6 ความลับที่เกมไม่สอน", "เกิดจากกฎ ไม่ใช่เควสต์", "เช่น บินเฉียดดวงอาทิตย์เติมเชื้อเพลิงฟรี หรือช่วยสถานีที่ขาดแคลนจนโตเป็นฐานของเรา")]
feat_icons = ["credit", "parts", "core", "search"]
for i, (h, s, b) in enumerate(feats):
    x, y = M + (i % 2) * 434, 140 + (i // 2) * 170
    box([x, y, 414, 1], fill=LINE)
    icon(feat_icons[i], x, y + 18, 20)
    text([x + 30, y + 16, 370, 24], h, size=18, bold=True)
    text([x, y + 46, 400, 20], s, size=12, color=ACCENT)
    text([x, y + 72, 400, 70], b, size=12.5, color=DIM, line=1.3)
footer(7)

# ---------------------------------------------------------------- 5c charters
slide()
pic("planet_gas", [0, 0, 960, 540], fx=0.6)
box([0, 0, 960, 540], fill=GROUND, transparency=0.25)
label("05  KEY FEATURES  /  AMBITION CHARTERS")
title("สี่เส้นทางเป้าหมาย จบได้จริง แล้วเล่นต่อ")
charters = [("THE RELAY ARCHITECT", "เรื่องหลัก", "ปลุกเครือข่ายสถานีถ่ายทอดสัญญาณที่เงียบหาย แล้วเลือกว่าฝ่ายไหนจะครองเส้นทาง"),
            ("THE MERIDIAN MOGUL", "เจ้าพ่อการค้า", "สร้างเครือข่ายการค้าที่มั่นคง มูลค่า 50,000+ เครดิต"),
            ("THE ABYSSAL CARTOGRAPHER", "นักสำรวจนอกแผนที่", "ส่งมอบแผนที่ความผิดปกติที่เปิดทางลัดใหม่ของกาแล็กซี"),
            ("THE SOVEREIGN OUTFITTER", "ช่างประกอบยานระดับตำนาน", "ประกอบแกนเตาปฏิกรณ์ที่ทำลายขีดจำกัด")]
charter_icons = ["relay", "credit", "planet", "parts"]
for i, (n, r, e) in enumerate(charters):
    y = 140 + i * 78
    box([M, y, 560, 1], fill=LINE)
    icon(charter_icons[i], M, y + 15, 16)
    text([M + 24, y + 14, 280, 18], n, size=11, bold=True, spacing=2)
    text([M + 24, y + 36, 200, 20], r, size=13, color=DIM)
    text([M + 262, y + 14, 300, 50], e, size=12.5, line=1.25)
text([M, 460, 560, 20], "สลับ Charter ได้ไม่เสียความคืบหน้า ของที่ได้ติดตัวไปเล่นต่อใน Open Cap (250%+)", size=12, color=DIM)
footer(8)

# ---------------------------------------------------------------- 6 look & feel
slide()
label("06  LOOK & FEEL")
title("อวกาศที่สวยแต่เหงา")
pic("ringed_planet", [M, 120, 420, 340], fx=0.62)
pic("nebula", [M + 432, 120, 202, 164])
pic("warp", [M + 646, 120, 202, 164])
pic("rift", [M + 432, 296, 202, 164], fx=0.6)
pic("station_close", [M + 646, 296, 202, 164], fx=0.6)
caps = [([M, 466, 420], "ดาวเคราะห์ วงแหวน และดวงจันทร์ ในทุกระบบ"),
        ([M + 432, 466, 202], "เนบิวลาแบบ Volumetric"),
        ([M + 646, 466, 202], "วาร์ป: เส้นแสงฟ้าพุ่งตรง")]
for (x, y, w), s in caps:
    text([x, y, w, 18], s, size=11, color=DIM)
text([M, 486, 848, 18], "UI โทนมืด เน้นข้อมูล ม่วง #8B6CFF เป็นสีหลัก รองรับภาษาไทยเต็มรูปแบบ  /  ดนตรี: เปียโนบรรยากาศกว้างใหญ่ ผสมเสียงสังเคราะห์", size=11, color=DIM)
footer(9)

# ---------------------------------------------------------------- 7 current state
slide()
pic("ship_mule", [0, 0, 960, 540])
shade_left(640)
label("07  CURRENT STATE")
title("ตอนนี้ทำถึงไหนแล้ว", w=520)
cols = [("เล่นได้แล้วในเกม", INK, ["ฐานข้อมูลกาแล็กซี 1,000 ระบบ / 2,367 สถานี แบบ deterministic",
                                   "แผนที่กาแล็กซี เลือกจุดหมาย HUD นำทาง",
                                   "บินในระบบสเกลจริง วาร์ป และจัมป์ข้ามระบบ (ปุ่ม J)",
                                   "ดาวเคราะห์ เนบิวลา skybox",
                                   "ยานเริ่มต้น 3 ลำ + shader ผิวยาน",
                                   "สถานีประกอบชิ้นส่วน + เครื่องมือ StationForge",
                                   "ระบบ UI กลาง หน้าต่างลอย ฟอนต์ไทย"]),
        ("กำลังทำ", ACCENT, ["ไอเทม คลังของ และการเทียบท่า",
                             "ลูปแรกของ Vertical Slice"])]
y = 124
for h, col, items in cols:
    text([M, y, 500, 20], h, size=13, bold=True, color=col)
    y += 26
    for it in items:
        text([M + 14, y, 500, 20], it, size=12.5, color=DIM)
        box([M, y + 8, 5, 5], fill=col)
        y += 24
    y += 14
text([M, y, 500, 40], "ออกแบบเสร็จ เอกสารพร้อม: สูตรยานและ Overcap, ตลาด, ทรัพยากร 20 ชนิด, 6 ความลับ, 4 Charters, เซฟ, จำลองโลกเบื้องหลัง 3 ระดับ", size=11.5, color=DIM, line=1.3)
footer(10)

# ---------------------------------------------------------------- vertical slice
slide()
pic("station_close", [0, 0, 960, 540], fx=0.6)
box([0, 0, 960, 540], fill=GROUND, transparency=0.25)
label("VERTICAL SLICE  /  M1")
title("ลูปแรกครบวงจร ในระบบดาวเริ่มต้น")
vs = ["รับงาน", "บิน", "เก็บซาก", "เทียบท่า", "ขาย / ประกอบเครื่องสแกน", "สแกนสัญญาณ", "พบเบาะแสเรื่องหลัก"]
vs_icons = ["report", "ship", "wreck", "dock", "scanner", "signal", "relay"]
widths = [92, 70, 96, 100, 190, 120, 160]
x = M
for i, (s, w) in enumerate(zip(vs, widths)):
    box([x, 140, w - 10, 66], fill=GROUND, transparency=0.3, line=ACCENT if i == len(vs) - 1 else DIM, preset="roundRect")
    icon(vs_icons[i], x + (w - 10) / 2 - 9, 150, 18, "accent" if i == len(vs) - 1 else "ink")
    text([x, 176, w - 10, 20], s, size=12.5, bold=True, align="center")
    x += w
goals = [("1 ระบบดาว", "2 สถานี"), ("~8 นาที", "ส่งงานแรกได้เอง"), ("~20 นาที", "เห็นความสามารถใหม่")]
for i, (n, s) in enumerate(goals):
    gx = M + i * 220
    text([gx, 330, 210, 50], n, size=34, bold=True, color=ACCENT if i == 1 else INK)
    text([gx, 382, 210, 20], s, size=13, color=DIM)
text([M, 430, 640, 40], "เกณฑ์ผ่าน: คนที่ไม่เคยเล่นเล่นจบลูปนี้ได้เองโดยไม่มีใครบอก", size=14)
footer(11)

# ---------------------------------------------------------------- 8 roadmap
slide()
label("08  ROADMAP")
title("จาก Vertical Slice สู่ 1.0")
road = [("M1", "Vertical Slice", "ลูปแรกครบ 1 ระบบ 2 สถานี"),
        ("M2", "เศรษฐกิจ + การเดินทาง", "ราคาตามสถานี เส้นทางอัตโนมัติ 3 แบบ เซฟ"),
        ("M3", "ความลึก", "Overcap, Purity, 6 ความลับ, 4 Charters"),
        ("DEMO", "Steam Next Fest", "เดโมฟรี เก็บ Wishlist และ feedback"),
        ("EA", "Early Access", "ครบ 1 Charter + ระบบหลักทั้งหมด"),
        ("1.0", "เปิดตัวเต็ม", "4 Charters + Open Cap + ขัดเกลา")]
box([M, 200, 848, 2], fill=LINE)
for i, (k, h, b) in enumerate(road):
    x = M + i * 144
    now = i == 0
    box([x, 194, 14, 14], fill=ACCENT if now else GROUND, line=ACCENT if now else DIM, preset="ellipse")
    text([x, 160, 130, 20], k, size=12, bold=True, spacing=2, color=ACCENT if now else DIM)
    text([x, 226, 132, 44], h, size=14, bold=True, line=1.15)
    text([x, 272, 128, 80], b, size=11.5, color=DIM, line=1.3)
text([M, 160 - 26, 100, 14], "NOW", size=8, color=ACCENT, spacing=3)
text([M, 380, 848, 60], "M1 วัดผลที่: คนใหม่เล่นจบเองได้  M2 วัดผลที่: วิ่งการค้าข้ามระบบได้จริงและกำไรตรงตามที่ออกแบบ  M3 วัดผลที่: เล่นจนจบ Charter แล้วเข้า Open Cap ได้", size=12, color=DIM, line=1.4)
footer(12)

# ---------------------------------------------------------------- 9 why us
slide()
pic("ship_sparrow", [0, 0, 960, 540])
shade_left(600)
label("09  WHY US")
title("ส่วนที่ยากที่สุด ผ่านไปแล้ว", w=460)
why = [("ทำมาแล้วกว่า 2 ปี", "สเกลจักรวาลใน Unity, Floating Origin, ดาวเคราะห์ procedural, เนบิวลา volumetric"),
       ("สถาปัตยกรรมแบบโมดูล", "แต่ละระบบแยกกัน เพิ่มเนื้อหาได้เร็วโดยไม่พังของเดิม มี automated tests"),
       ("เครื่องมือของตัวเอง", "StationForge และ Blender pipeline ให้ทีมเล็กสร้างเนื้อหาจำนวนมากได้"),
       ("ออกแบบด้วยตัวเลขจริง", "สมดุลทุกส่วนคำนวณไว้ล่วงหน้าและทดสอบได้ ไม่ใช่เดา")]
for i, (h, b) in enumerate(why):
    y = 134 + i * 86
    box([M, y, 440, 1], fill=LINE)
    text([M, y + 14, 440, 22], h, size=16, bold=True)
    text([M, y + 42, 430, 40], b, size=12.5, color=DIM, line=1.3)
footer(13)

# ---------------------------------------------------------------- 10 close
slide()
pic("rift", [0, 0, 960, 540], fx=0.6)
shade_left(700)
label("10  SUMMARY")
text([M, 170, 560, 100], "จักรวาลกว้างใหญ่\nที่ผู้เล่นคนเดียวเป็นเจ้าของได้", size=34, bold=True, line=1.15)
text([M, 280, 460, 90], "เริ่มจากศูนย์ เรียนรู้กฎของโลกด้วยตัวเอง แล้วใช้ความฉลาดและความกล้าเสี่ยงสร้างเส้นทางของตัวเอง ทุกเที่ยวบินคือการตัดสินใจ", size=15, color=DIM, line=1.35)
text([M, 450, 400, 30], "ASTRAL DEEP", size=20, bold=True, spacing=8)
text([M, 480, 400, 16], "XEAR INTERACTIVE", size=9, color=ACCENT, spacing=5, anim=False)

save("deck_cmds.txt")
