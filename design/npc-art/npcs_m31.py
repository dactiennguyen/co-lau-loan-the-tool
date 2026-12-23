"""NPC mới cho M31 Hỏa Diệm Sơn (núi lửa cấp 210), cùng cách M30 (npcs_m30.py, docs/remake/npc-art.md) và style chung
(.claude/skills/art-style). Khai báo riêng, gộp vào npcs.SPECS bởi m30.py (không sửa npcs.py của M16/M17).

Cốt truyện: khí đen cuối cùng của chuỗi Tuyết Lĩnh trốn vào lòng núi lửa. Map đá nâu đỏ, cát son, dung nham, hắc diện
thạch tím đen, nên NPC lấy màu nổi trên nền đỏ: Tiền Đồn của Lý Viêm xanh ngọc + vàng, thợ rèn nâu da + khăn lam, đạo sĩ
trắng + đỏ son, trại Hỏa Vệ (cặp tỷ thí) đen tuyền + cam lửa + vàng.
Mục như npcs.py: n, base (khuôn cỡ, nhịp, .fx), refs (3 NPC gốc khác vai, mẫu nét), tall, key (nền Codex), desc, line."""
from npcs_m30 import PLAIN

SPECS_M31 = {
    # ---------- Tiền Đồn: xanh ngọc, vàng ----------
    'ly_viem': dict(
        n=110530, base=110170, refs=(110160, 110080, 110370), name='Đồn Trưởng Lý Viêm', key='magenta',
        tall='about as tall as the left reference',
        role='the brave, quick-witted woman commander of the outpost at the foot of the volcano, who gives the player missions',
        desc=('a confident WOMAN commander in her thirties with a bright, determined face, sharp eyes, a small confident smile, '
              'black hair in ONE high smooth ponytail tied with a gold ring and a short red ribbon. A small TEAL-JADE helmet '
              'crown with a gold sun disc on the front (no plume). Armour of a few BIG smooth TEAL-JADE lacquered plates with '
              'gold edges (no scales), round gold shoulder guards, a short teal cape, a cream-white cloth skirt in two panels '
              'with a teal border, dark brown boots. Her left hand rests on the hilt of a sheathed long sword at her hip (teal '
              'scabbard, gold fittings); her right hand holds a rolled map scroll with gold ends. ' + PLAIN),
        line='very dark teal and dark brown',
    ),
    # ---------- dân núi lửa ----------
    'mac_thiet': dict(
        n=110540, base=110060, h=170, refs=(110050, 110230, 110300), name='Thợ Rèn Mạc Thiết', key='green',
        tall='about as tall as the left reference',
        role='a gruff but kind-hearted old master blacksmith who forges weapons with the heat of the volcano',
        desc=('a short, BROAD, strong OLD blacksmith with big muscular forearms, a bald head with a few grey hairs at the '
              'sides drawn as one shape, a big bushy WHITE moustache and thick white eyebrows drawn as ONE simple shape each, '
              'a round nose, a grumpy-kind face. A rolled COBALT-BLUE cloth headband around his bald head. A sleeveless '
              'cream shirt, a big thick dark-brown LEATHER APRON with a gold rivet at each corner, cobalt-blue trousers tucked '
              'into brown boots, thick leather wrist guards. He carries a BIG forging hammer (dark iron head with a gold '
              'band, wooden handle) resting on his right shoulder, and holds a pair of long iron tongs down in his left '
              'hand. ' + PLAIN),
        line='very dark brown and dark navy blue',
    ),
    'xich_tung': dict(
        n=110550, base=110120, h=180, refs=(110160, 110290, 110010), name='Đạo Sĩ Xích Tùng', key='green',
        tall='about as tall as the middle reference',
        role='a calm, wise middle-aged Taoist priest who guards the sealed entrance of the fire cave with talismans',
        desc=('a lean, calm MIDDLE-AGED Taoist priest with narrow wise eyes, a gentle half smile, a neat BLACK goatee and '
              'short moustache drawn as ONE smooth shape each, black hair in a topknot held by a small GOLD lotus crown with '
              'a gold pin. A long WHITE Taoist robe with wide sleeves, a broad VERMILION-RED collar band and red sleeve cuffs '
              'with a thin gold cloud trim, a red sash with a round gold yin-yang disc at the belt, a small brown gourd '
              'hanging at the belt, black cloth shoes. He holds a white HORSETAIL WHISK (gold handle, the tail as one smooth '
              'white shape) over his arm, and two YELLOW paper talismans with red marks in his other hand. ' + PLAIN),
        line='very dark red-brown and dark grey',
    ),
    # ---------- trại luyện võ Hỏa Vệ: đen, cam lửa, vàng ----------
    'liet_hoa': dict(
        n=110560, base=110340, refs=(110060, 110290, 110120), name='Võ Sư Liệt Hỏa', key='green',
        tall='about as tall as the left reference (without the weapon)',
        role='a fiery, proud martial-arts master of the fire guard camp who tests travellers in duels',
        desc=('a fiery, muscular YOUNG martial-arts master with a bold grin, thick angry eyebrows, no beard, black hair '
              'in a tall topknot wrapped in a FLAME-ORANGE cloth band whose two ends flutter behind his head. A sleeveless '
              'BLACK martial-arts jacket with a broad FLAME-ORANGE collar band and gold trim, a wide orange sash belt with a '
              'gold knot, black wide trousers, orange cloth leg wraps, black shoes, gold bracers on both forearms. He holds '
              'a long red-lacquered fighting STAFF upright beside him (gold bands at both ends and in the middle), its top '
              'above his head, the other fist on his hip. ' + PLAIN),
        line='very dark brown-black and dark red',
    ),
    'hoa_ve': dict(
        n=110570, base=110330, refs=(110370, 110300, 110050), name='Hỏa Vệ Thống Lĩnh', key='green',
        tall='about as tall as the left reference',
        role='a sturdy, stern captain of the fire guard soldiers of the volcano camp, one of several identical soldiers',
        desc=('a sturdy, stern soldier captain with a square jaw, a short black moustache drawn as ONE shape, strong '
              'eyebrows. A round BLACK iron helmet with a gold FLAME-SHAPED crest on the front and orange neck flaps. Armour '
              'of a few BIG smooth BLACK-PURPLE obsidian plates with gold edges (no scales), a FLAME-ORANGE cloth skirt in '
              'two panels and an orange scarf, black boots with gold caps. He holds a tall WAR AXE upright in his right hand '
              '(black shaft, one broad crescent blade of polished steel with a gold rim, a small orange tassel), the blade '
              'above his helmet; his left hand on his belt with a gold buckle. ' + PLAIN),
        line='very dark violet-black and dark red-brown',
    ),
}

IDS_M31 = {184: 'ly_viem', 185: 'mac_thiet', 186: 'xich_tung', 187: 'liet_hoa', 188: 'hoa_ve'}
