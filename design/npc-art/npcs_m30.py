"""NPC mới cho M30 Tuyết Lĩnh (chuỗi nhiệm vụ 81–88, vẽ 08/12), cùng cách bản 2 (docs/remake/npc-art.md) và style chung
(.claude/skills/art-style). Khai báo riêng, gộp vào npcs.SPECS bởi m30.py (không sửa npcs.py của M16/M17).

Cốt truyện: khí đen của Thiên Ấn bay lên phương bắc, đánh thức Hàn Băng Long dưới Băng Môn, Tuyết Lĩnh đóng băng.
Hai phe nhìn là nhận ra: đồn biên của Tạ Băng đỏ son + lông trắng + vàng (ấm giữa tuyết); trại biên ải của Đô Úy Bạch Phong
(cặp tỷ thí) lam băng + bạc + lông trắng. Dân núi: sư cô xám trắng khăn vàng nghệ, thợ săn lông cáo cam + áo xanh rêu.
Mục như npcs.py: n, base (khuôn cỡ, nhịp, .fx), refs (3 NPC gốc khác vai, mẫu nét), tall, key (nền Codex), desc, line."""

PLAIN = ('Keep it SIMPLE like a clean card character: a few big smooth shapes, 2-3 soft tones per shape, at most 1-2 inner '
         'lines per fold, hair and fur as a few big smooth shapes (no strands, no fur hairs, no wrinkles, no scales)')

SPECS_M30 = {
    # ---------- đồn biên: đỏ son, lông trắng, vàng ----------
    'ta_bang': dict(
        n=110480, base=110170, pick='stand1',  # chỉ chạy 1 bản (bản 2 dừng để đỡ Codex), chân dung portrait1
        refs=(110150, 110060, 110280), name='Đồn Trưởng Tạ Băng', key='green',
        tall='about as tall as the left reference (without the weapon)',
        role='the steady, weary but warm-hearted commander of a snowbound frontier post who gives the player his missions',
        desc=('a sturdy MIDDLE-AGED frontier commander with a calm, determined face, a short neat black beard along the jaw '
              'drawn as ONE simple shape, thick eyebrows, a little snow on his shoulders. A round iron-grey helmet with a '
              'thick WHITE FUR brim and a small gold knob on top. Lamellar armour drawn as a few BIG smooth plates (no '
              'scales) in dark steel with gold edges, a big WHITE FUR collar, a long VERMILION-RED cloak falling behind him '
              'with a little white snow on its top edge, a gold belt buckle shaped like a sun disc, dark trousers, fur-topped '
              'boots. He holds a tall HALBERD (dark wooden shaft, one broad crescent blade and a spike, a small red tassel) '
              'upright beside him, the blade above his helmet. ' + PLAIN),
        line='very dark red-brown and dark steel grey',
    ),
    # ---------- dân núi ----------
    'tinh_tuyet': dict(
        n=110490, base=110040, h=160, pick='stand3',  # stand1: mũ trùm xám nhìn như khăn hijab, cao 181 -> bỏ
        refs=(110010, 110160, 110370), name='Sư Cô Tịnh Tuyết', key='magenta',
        tall='a little shorter than the middle reference',
        role='a gentle young Buddhist nun who keeps the snowbound Hàn Sơn temple alive with prayer and lamp-light',
        desc=('a gentle YOUNG Buddhist nun with a kind, serene face, big soft eyes, rosy cheeks. A smooth round SHAVED head (Vietnamese Buddhist nun, no hair, no hood, '
              'no headscarf), drawn as one clean skin shape with a soft highlight. A long PALE GREY-WHITE robe in two big layers, a thick warm '
              'SAFFRON-YELLOW knitted scarf wrapped around her neck, its two ends hanging in front, a string of big brown '
              'PRAYER BEADS around her neck. She holds a small GOLD temple lantern with a warm glowing light in front of her '
              'with both hands. Simple grey cloth shoes. ' + PLAIN),
        line='very dark warm grey and dark brown',
    ),
    'lac_ho': dict(
        n=110500, base=110020, h=162, pick='stand1',  # chân dung portrait1
        refs=(110370, 110050, 110100), name='Thợ Săn Lạc Hồ', key='magenta',
        tall='a little shorter than the left reference',
        role='a tough, cheerful old mountain hunter who knows every path of the snow mountain',
        desc=('a short, tough, cheerful OLD hunter with a broad grin, round red nose, bushy white eyebrows and a short white '
              'moustache drawn as ONE simple shape each. A big round FOX-FUR HAT in bright ORANGE fur with a white tip and a '
              'fox tail hanging at the back. A thick MOSS-GREEN padded hunting coat with a broad white fur collar and a '
              'brown leather belt with a small gold buckle, a rolled grey wolf pelt over one shoulder, brown fur boots. A '
              'big wooden hunting BOW slung across his back and a quiver of arrows; he holds a short walking stick. '
              + PLAIN),
        line='very dark brown and dark moss green',
    ),
    # ---------- trại biên ải: lam băng, bạc, lông trắng ----------
    'bach_phong': dict(
        n=110510, base=110340, pick='stand1',  # stand2 thấy tóc dài, ít vàng; chân dung portrait1
        refs=(110060, 110290, 110120), name='Đô Úy Bạch Phong', key='magenta',
        tall='about as tall as the left reference (without the weapon)',
        role='a stern, proud young frontier officer who only lets the strong pass to the summit and is ready to duel',
        desc=('a STERN young officer with a SHORT-cropped black hair, a narrow serious face, sharp eyes under straight '
              'eyebrows, a small scar over one eyebrow, no beard, mouth set firm. A light SILVER-WHITE helmet with a tall '
              'white horsetail plume and a gold front plate, armour of a few BIG smooth silver-white plates with gold edges, '
              'a thick white fur mantle on his shoulders, a long DEEP ICE-BLUE (cobalt) cape, an ice-blue cloth skirt in '
              'two panels, silver boots. He holds a long SPEAR upright (silver shaft, a long leaf-shaped blade, a white '
              'tassel under the blade), the blade above his helmet. ' + PLAIN),
        line='very dark navy blue',
    ),
    'ho_quan': dict(
        n=110520, base=110330, pick='stand1',  # stand2 béo, mất viền vàng; chân dung portrait1
        refs=(110370, 110290, 110050), name='Hộ Quân Tuyết Lĩnh', key='magenta',
        tall='about as tall as the left reference',
        role='a sturdy, cold but loyal frontier guard of the snow pass, one of several identical soldiers',
        desc=('a sturdy, round-faced frontier soldier with rosy cold cheeks and a determined look, no beard. A round '
              'ICE-BLUE padded cap with a white fur brim and ear flaps tied under his chin. A thick QUILTED ICE-BLUE '
              'winter coat (a few big puffy panels) with a white fur collar and a silver chest plate, a brown belt, '
              'grey padded trousers, fur boots. A big ROUND wooden SHIELD on his left arm painted ice-blue with ONE simple '
              'gold bronze-drum sun star in the middle, a spear held upright in his right hand, the spear head above his '
              'cap. ' + PLAIN),
        line='very dark navy blue and dark brown',
    ),
}

IDS_M30 = {179: 'ta_bang', 180: 'tinh_tuyet', 181: 'lac_ho', 182: 'bach_phong', 183: 'ho_quan'}
