"""Quái tỷ thí chuỗi nhiệm vụ 63–80 (mob 306–309 trong game-server/data/world.toml): mỗi con là đúng người của một NPC đã
duyệt (design/npc-art/ai/<npc>, docs/remake/npc-art.md bản 2) nhưng vẽ kiểu quái (nhìn trái, viền màu dày, bóng elip đặc,
dáng thủ thế của khuôn). Dáng đứng: `mob_job.py stand` (bố cục) rồi `npcstrip` (NPC đứng + chân dung + khuôn tô xám + ô
trống) -> Codex -> `stripcut` -> `standcut`. Khuôn chỉ cho dáng, nhịp, hộp: không sửa đè nhân vật khuôn (người dùng 06/12).

Nhịp đòn: 100660 = [0, 1, 2, 3] (giơ, chém có vệt to, chém tiếp có vệt nhỏ, thu về); 101060 = [3, 3, 0, 0, 1, 1, 2, 2]
(bước 3 vung ra sau có tia sáng, bước 0 chém có vệt to, 1 theo đà, 2 thu về) -> `cell_text` riêng, chữ mặc định gán vệt
cho bước cuối."""

POSE_100660 = ('feet apart in a low, battle-ready stance, holding {w} LOW across his front, pointing down-forward to the '
               'LEFT with its far end near the ground in front of his feet, the near end at his right hip, exactly where '
               'the grey guide holds its big sword')
# bản 1 "legs apart": Hàn Quang, Hắc Sơn đứng dạng chân rộng hơn bóng 101060 (elip 75 px), chân thò ra ngoài bóng -> chân
# khép như khuôn
POSE_101060 = ('a calm battle-ready stance with the feet only a little apart, exactly as close together as the grey '
               'guide\'s feet (do NOT spread the legs wide), both feet standing inside the shadow, holding {w} LOW across his front with both hands, pointing '
               'down-forward to the LEFT with its far end a little above the ground in front of his feet, the near end '
               'by his right hip, exactly where the grey guide holds its long glaive')

CT_100660 = {
    (1, 0): 'attack, first frame (wind-up): {w} raised high over his shoulder ready to strike, determined face',
    (1, 1): 'attack, second frame: the strike itself, {w} swung down in a big arc; draw the same size and shape of slash '
            'trail as the placeholder in {trail}, fading to transparent at its tail',
    (1, 2): 'attack, third frame: follow-through, {w} low and forward, body leaning forward; draw the same small slash '
            'trail as the placeholder in {trail}, fading to transparent',
    (1, 3): 'attack, last frame: recovering, {w} coming back toward the standing pose',
}
CT_101060 = {
    (1, 3): 'attack, first frame (wind-up): lunging forward, {w} swept back low behind him like the placeholder, with the '
            'same small white-gold spark and short speed streaks as the placeholder',
    (1, 0): 'attack, second frame: the strike itself, {w} swung in a big arc; draw the same size and shape of slash trail '
            'as the placeholder in {trail}, fading to transparent at its tail',
    (1, 1): 'attack, third frame: follow-through, {w} low and forward, body leaning forward',
    (1, 2): 'attack, last frame: recovering, {w} coming back toward the standing pose',
}


# bóng 101060 lục sẫm; ở các bước chém chuôi / lưỡi đao nằm ngang hàng bóng: tìm elip theo màu (mob_build.base_shadow)
SHADOW_101060 = (28, 39, 29)
# 100660: đao bản to nằm trên mép trái bóng ở dáng đứng / đòn / đi bộ: luật hai đầu tối kéo elip ra tận mũi đao, tách hai elip
# (một dưới mũi giáo mới); lao tới chọn nhầm elip nhỏ dưới đuôi đao -> cũng tìm theo màu (36, 31, 27)
SHADOW_100660 = (37, 32, 27)


def _ct(table, w):
    return {k: v.replace('{w}', w) for k, v in table.items()}


SHARPEN = (1, 60, 4)            # mob_job.cmd_build: lưới Codex mềm hơn khuôn (nét đứng 67 so 76), người dùng 06/12 "AI thì mờ";
                                # ngưỡng 4 (bản đầu (1, 40, 2)): không kéo sạn mảng phẳng lên sau clean_lines
CLEAN = (36, 3)                 # mob_build.clean_lines(T, lượt): dọn nét giữ nguyên hình (người dùng 06/12, bản 2)

SPECS = {
    'linh_thien_mon': dict(
        # mob 306, cấp 158, Thiên Môn; NPC 174 (110430)
        n=102150, sharpen=SHARPEN, clean=CLEAN, base=100660, npc='linh_thien_mon', strip_key='magenta', h=178,
        name='Lính Thiên Môn', prompt_name='Linh Thien Mon (Heavenly Gate Guard)',
        desc='a young, disciplined heavenly gate guard with a serious round face, no beard. A simple round WHITE helmet '
             'with a gold rim and a small jade knob on top, cheek guards. A white tabard over his chest with ONE big simple '
             'gold gate emblem, a gold belt, jade-green sleeves and jade-green trousers, brown boots. He fights with a tall '
             'spear with a silver spear head and a small triangular jade-green pennant flag just under the spear head.',
        line='very dark jade green around green, dark olive-brown around gold and white, dark brown around skin',
        pose=POSE_100660.replace('{w}', 'his tall spear with both hands, the spear head and the jade pennant'),
        trail='pale jade green and white with a few small gold sparkles',
        cell_text=_ct(CT_100660, 'the spear'),
        shadow_runs=SHADOW_100660, shadow_grow=(24, 0),     # chân trái dạng rộng hơn khuôn (mob_job.grow_shadow)
        ink_edges=True,
        grid_note='The spear is one long straight wooden shaft with a silver head and a small jade-green triangular '
                  'pennant just under the head, the same in every cell.'),
    'han_quang': dict(
        # mob 307, cấp 159, Thiên Môn; NPC 173 (110420)
        n=102160, sharpen=SHARPEN, clean=CLEAN, base=101060, npc='han_quang', strip_key='magenta', h=180,
        name='Thiên Tướng Hàn Quang', prompt_name='Thien Tuong Han Quang (Heavenly General Han Quang)',
        desc='a proud, alert YOUNG heavenly general, slim, with a confident slight frown and sharp eyes, no beard. Long dark '
             'navy-black hair tied in a HIGH PONYTAIL with a small silver crown ring, the ponytail one big smooth swooping '
             'shape behind him, one bang over his forehead. Light SILVER-BLUE armour: a smooth sky-blue chest plate, silver '
             'shoulder plates shaped like simple clouds, a long sky-blue scarf flowing behind his neck, white trousers, '
             'silver boots. His weapon is a long straight silver sword with a simple silver guard.',
        line='very dark navy blue',
        pose=POSE_101060.replace('{w}', 'his long straight silver sword, the blade'),
        trail='icy sky blue and white silver with a few small white sparkles',
        cell_text=_ct(CT_101060, 'the sword'),
        shadow_runs=SHADOW_101060, shadow_grow=(22, 22),    # đứng dạng chân rộng hơn bóng 101060 (elip 65 px)
        fit_s=False, fit_v=False,               # bạc trắng + tóc chàm: S ×1,28 / gamma làm tóc, bóng giáp tím
        # key + thu nhỏ làm nét chàm mảnh quanh lưỡi kiếm, giáp bạc đứt quãng, mép khử răng cưa xám sáng nằm ngoài nét
        # (người dùng 06/12: AI = viền gợn) -> mob_build.rim_ink + fringe_ink
        ink_edges=True, sat_coloured=(1.5, 0.3, (170, 250))),  # chỉ xanh: thân S 0,33 -> 0,4
    'tan_binh': dict(
        # mob 308, cấp 181, Mẫu Sơn; NPC 178 (110470)
        n=102170, sharpen=SHARPEN, clean=CLEAN, base=100660, npc='tan_binh', strip_key='green', h=176,
        name='Tàn Binh Vệ Xích', prompt_name='Tan Binh Ve Xich (Ve Xich Remnant Soldier)',
        desc='a thin, tired young remnant soldier with a gloomy, wary face and droopy eyes, now fighting desperately. A '
             'dented round CRIMSON helmet tilted on his head, a white bandage around his head under it, his left arm in a '
             'white cloth sling across his chest. A faded crimson tunic with a torn hem (2-3 simple notches), a black chest '
             'plate with one crack, a frayed black sash, grey wrapped legs, straw sandals. His weapon is a BROKEN wooden '
             'spear shaft (no head, a splintered end), held in his right hand only.',
        line='very dark crimson around red, dark brown around wood and skin, dark blue-grey around black',
        pose=POSE_100660.replace('{w}', 'the broken spear shaft in his RIGHT hand only (the left arm stays in its sling), '
                                        'the splintered end'),
        # bản 1 "dusty pale crimson and light grey": Codex vẽ vệt hồng cánh sen (gần nền magenta) -> xám trắng như vệt đao 100660
        trail='pale silver grey and white like a dusty wind swoosh, with a thin brick-red inner edge (no pink, no magenta)',
        cell_text=_ct(CT_100660, 'the broken spear shaft (right hand only, the left arm stays in its sling)'),
        shadow_runs=SHADOW_100660, shadow_grow=(28, 0),
        grid_note='His left arm always stays in the white sling across his chest; he holds the broken spear shaft with his '
                  'right hand only. The crimson parts are a deep brick crimson, never magenta or pink, and nothing in the '
                  'character may be the magenta background colour.',
        key_edges=True, keep_sat=True, keep_shadow=True, ink_edges=True,
        full_key=(2, 3)),           # ô vệt chém (100660: ô 2, 3): key đầy đủ, không thì vệt xám ám magenta thành hồng
    'hac_son': dict(
        # mob 309, cấp 182, Mẫu Sơn; NPC 177 (110460)
        n=102180, sharpen=(1.5, 80, 4), clean=(44, 4), base=101060, npc='hac_son', strip_key='green', h=182,
        name='Phó Tướng Hắc Sơn', prompt_name='Pho Tuong Hac Son (Lieutenant Hac Son)',
        desc='a big, burly, menacing lieutenant with NO helmet: a SHAVED head with a short black topknot, a black EYEPATCH '
             'over one eye, a heavy scowl, a dark stubble jaw drawn as one flat darker skin tone (no hairs). BLACK armour of '
             'a few big plates with CRIMSON edges, big round black shoulder plates, a broad crimson sash, black trousers, '
             'heavy black boots. His weapon is a big heavy spiked iron club (one simple club shape with a few blunt '
             'spikes) on a dark wooden handle.',
        line='very dark crimson around red, dark blue-grey around black, dark brown around skin',
        pose=POSE_101060.replace('{w}', 'his big spiked iron club, the club head'),
        trail='dark crimson and warm orange fading to transparent, with a few small orange sparks',
        cell_text=_ct(CT_101060, 'the spiked club'),
        grid_note='COLOUR RULES for this character: the crimson parts are a deep brick crimson, never magenta or pink, and '
                  'NOTHING in the character may be the magenta background colour. The black armour plates, trousers and '
                  'the iron club stay solid dark charcoal. No glow and no haze.',
        shadow_runs=SHADOW_101060,
        fill_v=0.45,              # giáp đen như NPC: thân V 0,45 như quái gốc tối 100750 / 100780, không 0,58 (giáp xám)
        fit_v=False,              # fit_sheet kéo V thân về 0,56+ (gamma 0,55–0,65): giáp đen lại thành xám, vùng tối 1 %
        # giáp đen tương phản thấp: làm nét mạnh 1 lượt rồi dọn mạnh hơn (đo trên dáng đứng: nét 75 / khuôn 80, sạn 2,95 / 3,53,
        # đoạn ngắn 4,9 / 6,8); dọn (36, 3) rồi làm nét 2 lượt: chấm tối trên giáp, đoạn ngắn 12,5
        sharpen_passes=1,
        key_edges=True, keep_sat=True, dark_body=True, no_green=True, keep_shadow=True, ink_edges=True),
}
