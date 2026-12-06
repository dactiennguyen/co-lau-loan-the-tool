"""Thú cưng mới (docs/remake/pet-art.md). Mỗi con: mã (9300–9399, chưa dùng), thú khuôn (dáng, nhịp, neo), tên, tả tiếng Anh
cho Codex, trạng thái giữ lại của khuôn, lưới Codex (mã khung của khuôn; ô 0 luôn là dáng đứng đã duyệt = khung 0),
khung khoá theo khung khác (chỉ vẽ lại phần khuôn đổi: mắt chớp, đuôi vẫy, bong bóng ngủ, chữ zZ) và chữ cho từng ô."""

SPECS = {
    'linh_dieu': dict(
        id=9310, base=9301, name='Linh Điểu', prompt_name='Linh Dieu, the spirit bird',
        # bản 3 (05/12, người dùng: bản 2 "ít nét quá… ít đẹp"): chim linh kiểu phượng nhỏ, nhiều nét như Dơi
        desc=('Linh Dieu, a small round chibi SPIRIT bird, a tiny phoenix-like "linh" bird (not a sparrow, not an owl). '
              'Colours: warm crimson-red plumage with GOLD accents and a small TEAL accent; a cream-gold face and breast '
              'with a pattern of small scale-like feathers on the breast; a head crest of three curved plumes with gold '
              'tips; layered wings with visible covert feathers, secondaries and long primaries with gold edges; a long '
              'ornate tail of three flowing plumes curling down behind and below the body, each ending in a teal-and-gold '
              'eye spot; a small gold beak and short gold legs; pink cheeks.'),
        ref_detail='wing membrane ribs, the inner ear lines, the fur tuft strokes and the belly patch edge',
        detail_lines=('feather edges on the wings (coverts, secondaries, long primaries), small scale-feather arcs on the '
                      'breast, quill lines on the crest and the tail plumes, the eye spots on the tail tips'),
        eye='the same simple round eyes as the bat in stand_in.png: a dark round iris with ONE white catchlight, no sparkles',
        line='very dark maroon (almost black)',
        sharp=(1, 60, 2),  # BOX thu nhỏ làm nhoè nét trong nhỏ (người dùng: không nét mờ)
        grain_max=7.0,  # Dơi 4,4–11,7, trung vị 7,7
        s_max=0.64,     # Dơi thân S 0,38–0,42; bản 2 (0,50) bị chê nhạt, người dùng muốn đỏ + vàng có điểm nhấn
        pose=('the wings exactly where the bat\'s wings are, with the same span and the same angle, the body as big as '
              'the bat\'s body and in the same place, the tail plumes hanging below the body inside the wing span;'),
        # 9301 Dơi: bỏ echo (sóng âm của dơi) và mọi emote
        states=['stand0', 'blink', 'sleep', 'move'],
        grids=[[1, 2, 3, 4, 5], [9, 10, 11, 12, 13, 14, 15, 16]],
        lock={4: 1, 5: 2},
        # ngủ 10–12 = khung 9 (Codex có vẽ zZ ở ô 10–12, lấy zZ của Dơi cho đúng nhịp)
        same={10: 9, 11: 9, 12: 9},
        # chữ zZ tím của Dơi (ô x 150–218, y 55–105 trên khung khuôn) dán cạnh đầu chim
        zz=dict(frames=[9, 10, 11, 12], box=(150, 55, 218, 105), gap=2, eye=0.45),
        # đầu chim (ô quanh neo, px khung chung) đứng yên khi vỗ cánh như đầu Dơi; tổ chim ngồi đúng đáy giá gỗ của Dơi
        head_box=(-28, -100, 26, -45), head_align=[1, 2, 3], sit=[9],
        ground=False,
        text={
            1: 'hovering in the air, wings flapping: copy the wing position of the placeholder',
            2: 'hovering in the air, wings flapping: copy the wing position of the placeholder',
            3: 'hovering in the air, wings flapping: copy the wing position of the placeholder',
            4: 'the same hovering pose as {cell:1}, eyes half closed in a blink',
            5: 'the same hovering pose as {cell:2}, eyes fully closed in a blink (curved lines)',
            9: ('asleep on the ground: the bird sits curled up inside a small round straw nest that stands where the '
                'placeholder\'s wooden stand stands (same bottom line, same width), wings folded, the tail plumes curled '
                'around the nest, eyes closed as curved lines, a peaceful smile, and small purple "z Z" letters beside its head exactly like the placeholder'),
            10: 'the same sleeping bird in its nest as the previous cell, only the purple "z Z" letters change like the placeholder',
            11: 'the same sleeping bird in its nest as the previous cell, only the purple "z Z" letters change like the placeholder',
            12: 'the same sleeping bird in its nest as the previous cell, only the purple "z Z" letters change like the placeholder',
            13: 'flying to the RIGHT, body turned to the right, wings in the placeholder\'s position, tail behind',
            14: 'flying to the RIGHT, body turned to the right, wings in the placeholder\'s position, tail behind',
            15: 'flying to the RIGHT, body turned to the right, wings in the placeholder\'s position, tail behind',
            16: 'flying to the RIGHT, body turned to the right, wings in the placeholder\'s position, tail behind',
        },
    ),
    'than_long': dict(
        id=9311, base=9300, name='Thần Long', prompt_name='Than Long, the little dragon',
        # bản 3: rồng phương Đông con, vảy, vây lưng, sừng cong, bờm, râu ngắn, vuốt; xanh ngọc đậm + vàng
        desc=('Than Long, a chubby chibi baby Eastern dragon on four short legs, built like the weasel in stand_in.png: a '
              'BIG head (about half of the body), a small body, a thick tail. Rich jade-green scales with GOLD accents; a '
              'cream-gold belly made of segmented belly plates and a cream muzzle; two curved golden horns swept back; a '
              'flowing golden mane on the back of the head and neck; a row of small spiky golden dorsal fins along the back '
              'and the tail; one short curly whisker tendril on each side of the muzzle (short and readable); small claws on '
              'the feet; the tail ends in a golden flame-shaped tuft; pink cheeks; a calm, sleepy face like the weasel.'),
        ref_detail='fur strokes, the tail rings, the cheek and whisker lines and the inner ear lines',
        detail_lines=('rows of small scale arcs on the back, the head, the legs and the tail, the lines between the belly '
                      'plates, strand lines in the mane and the tail tuft, ridge lines on the horns, claw lines on the feet'),
        eye=('the same eyes as the weasel in stand_in.png: big heavy-lidded half-closed eyes with white sclera, a dark '
             'iris and one small white catchlight, the upper lid a thick dark line'),
        line='dark brown',
        sharp=(1, 60, 2),
        grain_max=5.0,  # Chồn 0,5–5,7 (người dùng: không sạn, không nhoè)
        s_max=0.66,     # Chồn thân S 0,67–0,69
        s_min=0.52,     # bản 2 xanh ngọc nhạt (0,48) bị chê "ít đẹp": xanh ngọc đậm hơn, gần Chồn
        pose='',
        states=['stand0', 'stand1', 'rest0', 'move', 'jump', 'fly', 'hang'],
        grids=[[1, 2, 17, 18, 19, 20, 21, 22, 23], [3, 4, 5, 6, 7, 8, 9, 10], [11, 12, 13, 14, 15, 16]],
        lock={1: 0, 2: 0, 3: 0, 4: 0, 5: 0, 6: 0, 7: 0, 8: 0, 9: 0, 10: 0, 12: 11, 13: 11, 14: 11, 15: 11, 16: 11},
        # vẫy đuôi 3–10: đuôi rồng nằm trong ô x < 74 của khung chung (190×160, neo 90,104)
        lock_zone={i: (0, 0, 73, 104) for i in range(3, 11)},
        lock_keep=None,  # bản 3: Codex vẽ vệt chuyển động (cung xám mờ) cạnh đuôi vẫy; chỉ giữ mảng liền lớn nhất
        # bong bóng mũi 11–15: bóng của Chồn (ô x 120–166, y 58–96 khung chung) dán lên khung 16 không bóng; Codex vẽ bóng
        # trắng đục viền tối và giọt vỡ thành chấm đen
        drops=[dict(frames=[11, 12, 13, 14, 15], clean=16, box=(120, 58, 166, 96))],
        ground=True,
        hang=[23],
        text={
            1: 'the same standing pose as {cell:0}, eyes half closed in a blink',
            2: 'the same standing pose as {cell:0}, eyes closed in a blink (curved lines)',
            3: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            4: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            5: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            6: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            7: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            8: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            9: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            10: 'the same standing pose as {cell:0}; only the tail moves: copy the placeholder\'s tail position',
            11: ('lying down asleep, curled low on the ground like the placeholder, chin on its paws, eyes closed as curved '
                 'lines, tail wrapped beside it, a small pale-blue nose bubble the same size and place as the placeholder\'s'),
            12: 'the same sleeping pose; only the nose bubble changes size like the placeholder\'s',
            13: 'the same sleeping pose; only the nose bubble changes size like the placeholder\'s',
            14: 'the same sleeping pose; only the nose bubble changes size like the placeholder\'s',
            15: 'the same sleeping pose; the bubble has just popped into tiny droplets like the placeholder',
            16: 'the same sleeping pose, no bubble, like the placeholder',
            17: 'walking to the RIGHT: copy the leg and tail positions of the placeholder exactly',
            18: 'walking to the RIGHT: copy the leg and tail positions of the placeholder exactly',
            19: 'walking to the RIGHT: copy the leg and tail positions of the placeholder exactly',
            20: 'jumping to the right, legs tucked like the placeholder',
            21: 'floating in the air with legs dangling like the placeholder',
            22: 'floating in the air with legs dangling like the placeholder',
            23: ('seen from BEHIND, hanging and climbing: the back of the big head with the golden mane and the curved horns on '
                 'top, the dorsal fins down the back, the back and tail hanging down, arms up holding on, exactly the placeholder\'s pose and size'),
        },
    ),
    'kim_thiem': dict(
        id=9312, base=9302, name='Kim Thiềm', prompt_name='Kim Thiem, the money toad',
        # bản 3: cóc ba chân ngậm tiền (thiềm thừ), mụn có bóng, bụng có vân, xu có chữ, dây tiền đỏ ở cổ
        desc=('Kim Thiem, the lucky three-legged money toad, as a small round chibi pet sitting on the ground, about the '
              'size and roundness of the slime in stand_in.png. Rich warm gold-bronze skin with a RED accent; a pale gold '
              'belly with a soft segmented belly-plate texture; round warts and spots on the back and the head, each wart '
              'with a tiny highlight; two big round bulging eyes on top of the head; a wide smiling mouth holding ONE big '
              'round gold coin with a clear square hole in the middle and small engraved characters around the hole; a red '
              'string with a few small gold coins worn around the neck like a necklace; two front legs and ONE hind leg '
              'visible (the three-legged money-toad look); pink cheeks. A cute pet, not a statue.'),
        ref_detail='clean gloss highlights and the eye construction',
        detail_lines=('outlines of the warts with tiny highlights, the spot shapes on the back, the lines of the belly '
                      'plates, the coin rim and its engraved strokes, the red string and its small coins, the toe lines'),
        eye=('the same eye construction as the slime in stand_in.png: big round eyes with a dark purple iris and two white '
             'catchlights (one big, one small), here sitting in two round bulges on top of the head'),
        line='dark brown',
        pose='sitting low and round like the slime, the same width and height;',
        # 06/12 bản nét đơn giản (prompts/simple.txt): thu nhỏ bicubic, không làm nét, không làm mịn; viền vẽ lại ở cỡ
        # cuối bằng reink.py (1–2 px như Slime) nên cắt không tô viền
        sharp=None,
        resample='bicubic',
        ink_off=True,
        grain_max=99,
        tone=(0.739, 1.0, 0.812, 1),  # màu bản 3 giữ nguyên khi đổi xu (06/12): không đo lại từ dáng đứng mới
        # grid_tone bỏ (06/12 bản nét đơn giản): lưới Codex mới đo lại theo dáng đứng mới (tone_to)
        s_max=0.68,     # Slime thân S 0,69; bản 3 vàng đồng đậm (bản 2 0,62 bị chê nhạt)
        dehole=(74, 46, 22),
        # Slime: bỏ bounce, melt và cảm xúc; thêm thè lưỡi (chỗ khung 19–21), tung đồng xu (chỗ khung 22–25)
        states=['stand0', 'blink', 'tongue', 'coin', 'sleep', 'move', 'jump', 'fly', 'hang'],
        new_states={
            'tongue': {'group': 'idle', 'role': 'variant', 'weight': 2, 'loops': 1, 'frames': [19, 20, 21], 'hold': 8},
            'coin': {'group': 'idle', 'role': 'variant', 'weight': 1, 'loops': 1, 'frames': [22, 23, 24, 25], 'hold': 4},
        },
        self_ph=[19, 20, 21, 22, 23, 24, 25],
        grids=[[1, 2, 3, 4, 19, 20, 21, 22, 23, 24, 25], [5, 6, 7, 8, 15, 16, 17, 18, 11]],
        # 06/12 bản nét đơn giản: ô lưới Codex vẽ lại cả mặt và xu, khoá theo dáng đứng ghép hai đồng xu lệch nhau ->
        # chỉ khoá ba khung tung xu (xu bay, miệng há)
        lock={22: 0, 23: 0, 24: 0},
        # ô được thay trong khung khoá (khung chung 176×160, neo 76,132): mắt khi chớp; đầu, miệng và bên phải khi thè lưỡi;
        # đầu, miệng và khoảng trên đầu khi tung xu. Thân, chân giữ đúng điểm của dáng đứng.
        # 06/12 xu treo: ô chớp mắt chỉ còn hai mắt (y ≤ 91), xu treo dưới miệng lấy hẳn từ dáng đứng
        lock_zone={3: (60, 72, 112, 91), 4: (60, 72, 112, 91),
                   **{i: (60, 40, 176, 124) for i in (19, 20, 21)},
                   **{i: (50, 0, 130, 124) for i in (22, 23, 24, 25)}},
        # ngủ 11–14: Codex vẽ một khung ngủ (11, không bóng, không chữ); bóng mũi + chữ zZ của Slime (ô x 95–150, y 55–118
        # khung chung) dán lên, dời theo mép phải mặt
        fx=[dict(frames=[11, 12, 13, 14], onto=11, box=(95, 55, 150, 118), bubble=False)],  # 06/12 bỏ bong bóng ngủ
        # nhảy đi: chân vẽ ở đất, client nâng theo lift (đơn vị ×1): ngồi thu, bật, trên không (đỉnh), đáp
        feet_down=[5, 6, 7, 8],
        lift={5: 0, 6: 5, 7: 11, 8: 3},
        ground=True,
        hang=[18],
        text={
            1: 'the same sitting toad as {cell:0}, only the pale throat sac puffed out into a big round balloon under the chin',
            2: 'the same sitting toad as {cell:0}, only the throat sac pulled in, the chin a little flatter',
            3: 'the same sitting toad as {cell:0}, the bulging eyes half closed',
            4: 'the same sitting toad as {cell:0}, the bulging eyes closed (curved lines)',
            19: ('the same sitting toad as {cell:0}, the coin still in its mouth; a small black fly with white wings hovers '
                 'just in front of its face, and a short pink tongue starts to come out from under the coin'),
            20: ('the same sitting toad as {cell:0}; its long pink tongue shoots out from under the coin, up and forward to the '
                 'right, and the small fly is stuck on the round tongue tip'),
            21: ('the same sitting toad as {cell:0}, the coin in its mouth, the tongue back in, the fly gone, eyes happily '
                 'closed (curved lines), cheeks puffed as if chewing'),
            22: ('the same sitting toad as {cell:0}, mouth open, the coin just popped out and floating a little above its '
                 'mouth'),
            23: ('the same sitting toad as {cell:0}, mouth open looking up, the coin high above its head, seen edge-on as a '
                 'thin spinning oval'),
            24: ('the same sitting toad as {cell:0}, mouth wide open, the coin falling just above its mouth'),
            25: 'the same sitting toad as {cell:0}, the coin caught back in its mouth, eyes happily closed (curved lines)',
            5: ('hopping to the RIGHT, step 1: crouched low and squashed flat, ready to jump, feet on the ground at the '
                'bottom of the cell like the placeholder'),
            6: ('hopping to the RIGHT, step 2: pushing off, the body stretched tall and leaning forward, the hind legs '
                'extended behind, feet still at the bottom of the cell'),
            7: ('hopping to the RIGHT, step 3: in the air, body stretched forward, front legs reaching forward and hind legs '
                'trailing behind; draw it at the same height as the other steps (the game lifts it)'),
            8: 'hopping to the RIGHT, step 4: landing, squashed wide and flat, front legs down, feet on the ground',
            11: ('asleep: lying flat and low on the ground, eyes closed as curved lines, the coin still in its mouth, a calm '
                 'smile; NO bubble and NO letters'),
            15: 'jumping straight up, body stretched tall, legs hanging down like the placeholder',
            16: 'falling down through the air, legs and arms dangling out to the sides like the placeholder',
            17: 'falling down through the air, legs and arms dangling out to the sides like the placeholder, slightly different',
            18: ('seen from BEHIND, clinging to a ladder: the round back of the toad with the two eye bulges on top, short '
                 'arms up holding on, legs hanging down, exactly the placeholder\'s pose and size'),
        },
    ),
}
