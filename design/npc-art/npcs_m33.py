"""NPC mới cho M33 Vạn Độc Trạch (đầm lầy độc + rừng tre, cấp 230), cùng cách M30/M31 (npcs_m31.py, docs/remake/npc-art.md)
và style chung (.claude/skills/art-style). Khai báo riêng, gộp vào npcs.SPECS bởi m30.py.

Map phiến đá xám ngả rêu, nước xanh rêu, tre, nấm tím, nên NPC lấy màu nổi trên nền xanh xám (tránh xanh lá): già bản Nhà
Sàn chàm + đỏ thổ cẩm, lang y Dược Lư trắng ngà + đỏ san hô, người giữ miếu Xà Thần vàng nghệ, trại tỷ thí (cặp tỷ thí)
lam đậm + vàng và đỏ + đen.
Mục như npcs.py: n, base (khuôn cỡ, nhịp, .fx), refs (3 NPC gốc khác vai, mẫu nét), tall, key (nền Codex), desc, line."""
from npcs_m30 import PLAIN

SPECS_M33 = {
    # ---------- Nhà Sàn: giao nhiệm vụ ----------
    'gia_ban': dict(
        n=110660, base=110120, h=180, refs=(110160, 110290, 110010), name='Già Bản Mộc Thủy', key='green',
        tall='about as tall as the middle reference',
        role='the wise, kindly old headman of the stilt-house village at the edge of the poison swamp, who gives the player '
             'missions',
        desc=('a lean, kindly OLD village headman with a warm smile, gentle narrow eyes, a long WHITE beard and white '
              'eyebrows drawn as ONE smooth shape each, a wrapped DEEP INDIGO cloth turban. A long deep INDIGO tunic with a '
              'broad RED brocade band down the front and on the cuffs (a few big simple diamond shapes, not tiny pattern), '
              'a plain red sash, loose black trousers, straw sandals. He leans on a tall knotted BAMBOO walking stick in his '
              'right hand; a small brown gourd hangs at his belt; his left hand is raised in a welcoming gesture. ' + PLAIN),
        line='very dark indigo and dark red-brown',
    ),
    # ---------- Dược Lư: thầy thuốc ----------
    'to_diep': dict(
        n=110670, base=110170, refs=(110160, 110080, 110370), name='Lang Y Tô Diệp', key='magenta',
        tall='about as tall as the left reference',
        role='a calm, clever young woman herbal doctor who makes antidotes for the swamp poison',
        desc=('a calm, clever YOUNG WOMAN herbal doctor with a gentle smile and bright eyes, black hair in a neat low bun '
              'held by a plain wooden hairpin with a small coral-red bead. A long IVORY-WHITE robe with wide sleeves, a '
              'broad CORAL-RED collar band and sash, a short coral-red apron with one big pocket, brown cloth shoes. A '
              'woven bamboo herb basket on her back with a few big simple leaves and one root sticking out. She holds a '
              'small white porcelain medicine bottle with a red stopper up in one hand and a bundle of herbs in the other. '
              + PLAIN),
        line='very dark red-brown and dark grey',
    ),
    # ---------- Miếu Xà Thần: người giữ miếu ----------
    'thu_mieu': dict(
        n=110680, base=110060, h=170, refs=(110050, 110230, 110300), name='Thủ Miếu Lão Xà', key='magenta',
        tall='about as tall as the left reference',
        role='a strange, mysterious old shrine keeper of the Serpent God shrine, who knows the old legends of the swamp',
        desc=('a short, slightly hunched OLD shrine keeper with a mysterious knowing grin, one eye half closed, a bald head '
              'with a thin white ponytail at the back drawn as one shape, a short white goatee. A loose SAFFRON-YELLOW robe '
              'with a broad dark brown collar band and wide sleeves, a dark brown sash, a string of big round wooden prayer '
              'beads around his neck, dark brown cloth shoes. A small snake-shaped bronze bracelet on his wrist. He holds a '
              'small round paper LANTERN (warm orange, a short dark wooden handle) CLOSE in front of his chest, inside his '
              'own outline, and a short incense stick bundle in the other hand. Nothing sticks out sideways. ' + PLAIN),
        line='very dark brown and dark orange-brown',
    ),
    # ---------- trại tỷ thí: lam đậm + vàng, đỏ + đen ----------
    'truc_phong': dict(
        n=110690, base=110340, refs=(110060, 110290, 110120), name='Kiếm Khách Trúc Phong', key='magenta',
        tall='about as tall as the left reference (without the weapon)',
        role='a cool, proud young swordsman of the bamboo forest who tests travellers in duels at the swamp camp',
        desc=('a cool, proud YOUNG swordsman with a confident smirk, sharp eyes, long black hair in a high ponytail with a '
              'gold ring and a navy ribbon. A wide conical BAMBOO HAT hanging behind his back on a cord. A fitted DEEP NAVY '
              'BLUE martial jacket with a broad GOLD collar band and gold cuffs, a gold sash, navy trousers, navy leg wraps, '
              'black boots. He holds a long straight sword upright beside him in its BAMBOO-GREEN scabbard (gold fittings, '
              'a short gold tassel), the hilt above his shoulder, the other hand on his hip. ' + PLAIN),
        line='very dark navy and dark brown',
    ),
    'trai_chu': dict(
        n=110700, base=110330, refs=(110370, 110300, 110050), name='Thủy Trại Chủ Hắc Ngạc', key='green',
        tall='about as tall as the left reference',
        role='a tough, loud chief of the swamp duel camp, one of several identical camp guards',
        desc=('a tough, burly camp chief with a bold grin, a thick short black beard drawn as ONE shape, bushy eyebrows, a '
              'scar across one cheek. A round dark iron helmet with a gold rim and a short red plume. Armour of a few BIG '
              'smooth DARK BRONZE-BROWN leather plates shaped like crocodile back plates with gold edges (no scales), a deep '
              'RED cloth skirt in two panels and a red scarf, black boots with gold caps. He holds a tall heavy GUANDAO '
              'glaive upright in his right hand (black shaft, a broad curved steel blade with a gold rim and a small red '
              'tassel), the blade above his helmet; his left hand on his belt with a gold buckle. ' + PLAIN),
        line='very dark brown-black and dark red-brown',
    ),
}

IDS_M33 = {190: 'gia_ban', 191: 'to_diep', 192: 'thu_mieu', 193: 'truc_phong', 194: 'trai_chu'}
