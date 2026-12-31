"""Quái M34 Bích Hải Đảo (cấp 252–268): bờ biển, đảo đá sau M33; biển xanh, đá san hô hoá thạch xám kem, dừa, phi lao
(design/map-art/ai/m34/README.md). Cùng cách tô M33 đã duyệt (mờ ba tông, ai/m33.py STYLE), mỗi con một màu chính riêng.
Chủ game chê ốc, vỏ sò, sao biển, san hô trên map ("nhìn sida"): không con nào mang những thứ đó, không hà bám.
Thứ tự = trái sang phải trên map (cấp tăng dần).
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (chỉ mượn dáng và nhịp), desc = tả cho
Codex. Không tím, không hồng (nền Codex là magenta, tím hồng bị key ăn thành lỗ)."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from m31 import CLEAN, CLEAN_HARD, SHARPEN, _SHADOW  # noqa: E402
from m33 import RED_S, STYLE, _LIMBS, _NOVIOLET, _RICH  # noqa: E402

_NOSHELL = (' No seashells, no snails, no starfish, no coral, no barnacles anywhere on the character.')

SPECS = {
    'hai_au': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        n=102520, base=100190, name='Hải Âu Tặc', prompt_name='Hai Au Tac (Seagull Bandit)',
        desc='a chibi seagull bandit standing like the bird in the picture: a round plump body of clean WHITE feathers '
             '(cool light grey shadow, no feather texture), big wings of SLATE BLUE-GREY with dark charcoal tips held '
             'like the wings in the picture, a big bright YELLOW hooked beak with a small orange-red spot, bright yellow-orange '
             'webbed feet, big fierce amber anime eyes with a cocky squint, a RED bandana tied on its head with two short '
             'knot tails, one small plain gold ring earring.' + _RICH + _NOVIOLET + _NOSHELL,
        trail='white and pale yellow with small feathers'),
    'rai_ca': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        n=102530, base=100380, name='Rái Cá Xiên Cá', prompt_name='Rai Ca (Otter Fisher Warrior)',
        desc='a chibi river otter warrior standing like the fox warrior in the picture: smooth warm CHESTNUT-BROWN fur (one '
             'smooth gradient, no fur strands), a big pale cream face, muzzle and belly, round small ears, long white '
             'whiskers, big round dark-brown anime eyes with a brave grin, a thick tapering brown tail, a short sleeveless '
             'vest of SEA-GREEN cloth with a plain gold rim, a bright ORANGE scarf, holding a long bamboo fishing spear with '
             'a three-point steel tip in the same hand, place and angle as the sword in the picture.'
             + _RICH + _NOVIOLET + _NOSHELL,
        trail='sea green and white with small water drops'),
    'bach_tuoc': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        soft_s=RED_S,
        n=102540, base=100470, name='Bạch Tuộc Mực', prompt_name='Bach Tuoc Muc (Ink Octopus Brute)',
        desc='a big chibi octopus brute standing like the brawler in the picture: a huge round head-body of smooth bright '
             'ORANGE-RED (deep red-orange at the bottom, warm orange on top, matte, no texture), big angry golden anime '
             'eyes under a heavy brow, a small pursed mouth, two thick tentacles curled into big round "fists" where the '
             'picture has fists, the other tentacles as its legs standing where the picture has legs, a few big round '
             'pale cream suckers under the tentacles, a plain gold band on each "fist" tentacle, a dark navy sailor '
             'headscarf.' + _RICH + _NOVIOLET + _NOSHELL + _SHADOW,
        trail='dark navy ink with small ink drops'),
    'sua_dien': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        n=102550, base=100230, name='Sứa Điện', prompt_name='Sua Dien (Thunder Jellyfish)',
        desc='a chibi thunder jellyfish floating like the flying creature in the picture: ONE big round dome bell of smooth '
             'opaque bright SKY-BLUE (deeper blue at the rim, light aqua on top, matte, NOT see-through) with a cute angry '
             'face on the front (big round golden anime eyes, a small fanged mouth), a wavy lighter frill around the rim, '
             'four short wavy tentacles of bright LEMON-YELLOW with a zigzag lightning shape at their ends hanging below '
             'the bell, a plain gold band around the bell rim.' + _RICH + _NOVIOLET + _NOSHELL,
        trail='lemon yellow lightning and sky blue with small sparks'),
    'ca_noc': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        soft_s=0.62,            # vàng nghệ ở S 0,48 thành ô liu
        n=102560, base=100110, name='Cá Nóc Gai', prompt_name='Ca Noc Gai (Puffer Fish Imp)',
        desc='a chibi puffer fish puffed up round, sitting on the ground like the blob creature in the picture: a perfectly '
             'round body of smooth GOLDEN-YELLOW (warm amber shadow on the lower right, matte) with a few big round '
             'BROWN spots on the back, a big pale cream belly, about ten short thick cream-white cone spikes around the '
             'body, small bright RED-ORANGE fins on the sides and a small red-orange tail fin, big round angry blue-green '
             'anime eyes with puffed cheeks and a small pouting mouth, a plain gold ring on its tail.'
             + _RICH + _NOVIOLET + _NOSHELL,
        trail='golden yellow and red-orange with small spikes'),
    'sa_ngu': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        own_shadow='fit', shadow_floor=True,     # thiếu shadow_floor thì fit_shadow lấy quần xám than làm bóng
        scale=0.8,              # khuôn gấu 100290 to: không thu thì to hơn con canh Dạ Xoa, gần bằng boss
        n=102570, base=100290, name='Sa Ngư Đao Khách', prompt_name='Sa Ngu Dao Khach (Hammerhead Shark Swordsman)',
        desc='a chibi hammerhead shark swordsman standing like the bear warrior in the picture: a HAMMERHEAD shark head '
             '(the wide flat head with one big fierce yellow anime eye on each end, a wide toothy grin with white '
             'triangle teeth), smooth matte SLATE BLUE-GREY skin with a clean WHITE belly and throat, a tall dorsal fin on '
             'the back, a short fin on each forearm, a sleeveless DEEP RED martial vest with a plain gold rim and a red '
             'sash, dark grey baggy trousers, holding a big curved steel sabre (scimitar) with a gold guard in the same '
             'hand, place and angle as the sword in the picture.' + _RICH + _NOVIOLET + _NOSHELL + _SHADOW,
        trail='steel white and red with small sparks'),
    'da_xoa': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        own_shadow='fit',
        soft_s=0.62,            # tóc lửa đỏ ở S 0,48 thành hồng
        n=102580, base=100480, name='Dạ Xoa Long Cung', prompt_name='Da Xoa Long Cung (Dragon Palace Yaksha Guard)',
        desc='a big chibi yaksha guard of the sea dragon palace standing like the guard in the picture: smooth matte '
             'JADE-GREEN skin, a fierce face with big round golden anime eyes, thick brows, two small white tusks and a '
             'wide grin, a wild mane of FLAME-RED hair drawn as a few big clean shapes, two short gold horns, armour of '
             'a few BIG smooth GOLD plates (chest, shoulders, belt) with one plain rim each, a DEEP BLUE cloth skirt, '
             'gold wrist bands, holding a long halberd (dark wood shaft, a broad crescent steel blade with a gold collar) '
             'in the same hand, place and angle as the staff in the picture.' + _RICH + _NOVIOLET + _NOSHELL + _SHADOW,
        trail='jade green and gold with small sparks'),
    'ngu_long': dict(
        own_shadow='fit', matte=True, shadow_floor=True,
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        # boss nhiệm vụ cuối M34, cấp 268: cá chép hoá rồng giữ cổng Long Cung bị khí đen làm mê. Cỡ boss như Vạn Độc Xà
        # Vương: khuôn 191050 = 101050 ×1,25 (mob_sheets.SCALED), đứng cầm vũ khí.
        n=102590, base=191050, name='Ngư Long Vương', prompt_name='Ngu Long Vuong (Carp Dragon King)',
        walk_scale=0.97, keep_shadow=True, soft_s=RED_S,
        desc='"Ngu Long Vuong", a carp-dragon king standing like the warrior in the picture (a chibi warrior, big head, '
             'stocky body): a big CARP-DRAGON head of smooth matte bright RED-ORANGE with a few big clean overlapping '
             'scale plates on the forehead and cheeks (no tiny scale texture), two short gold antler horns, long flowing '
             'WHITE whiskers and a white beard drawn as a few big smooth shapes, big fierce golden anime eyes, golden '
             'fin-shaped ears, a red-orange muscular body with a pale cream belly in wide segments, a GOLD chest plate and '
             'shoulder plates with one plain rim each, a DEEP SEA-BLUE cloth skirt, a broad gold-edged carp tail fin '
             'behind, holding a huge guandao glaive (dark red shaft, a broad curved steel blade with a gold dragon-fin '
             'back edge) in the same place and angle as the weapon in the picture. No medallion, no rune, no emblem. '
             'Main colours: red-orange, gold, white, deep sea blue.' + _NOVIOLET + _NOSHELL,
        trail='white water and gold fading to transparent, with a few small gold sparks'),
}

# Dáng đứng đã qua lượt tô tay (prompts/stand_tay.txt): các ô khác phải tô cùng kiểu, không quay về ba tông mờ của STYLE.
_HAND = ('\n\nHAND-PAINTED LOOK: the top-left cell is hand-painted with a brush pen: a dark ink outline whose weight varies '
         'a little, and exactly TWO flat tones per part (base and one shadow shape with a clear edge), no gradient, no '
         'airbrush, no gloss, gold is a warm ochre. Paint every other cell in exactly this way and with these exact colours.')
for _s in SPECS.values():
    _s['grid_note'] = _LIMBS + _HAND

# Soát kỹ sau lượt tô tay (ai/m34_review_mau.md): vàng còn chói V 0,96–0,98 (vàng đất của bảng tô tay #DDA63F là V 0,87), trắng
# tinh ở ngực, râu. `hue` (sắc 30–52°: xoay, S ×, V ×) và `white` (nén trắng về V) chạy trong mob_build.cut nên mọi khung ăn cùng.
_OCHRE = {'hai_au': (0.92, 0.90), 'bach_tuoc': (0.85, 0.92), 'sa_ngu': (0.80, 0.88), 'da_xoa': (1.0, 0.89),
          'ngu_long': (1.0, 0.89)}
for _k, (_ks, _kv) in _OCHRE.items():
    SPECS[_k]['hue'] = [(30, 52, -3, _ks, _kv)]
for _k in ('hai_au', 'sa_ngu', 'ngu_long'):
    SPECS[_k]['white'] = 0.92
# Lưới trận: Codex vẽ tay ném của Bạch Tuộc màu xanh ngọc (câu "poison TEAL-GREEN" của _NOVIOLET) -> mực xanh than; vệt chém
# của Ngư Long Vương tím nhạt -> xanh nước biển (không tím trên quái mới).
SPECS['bach_tuoc']['hue'] += [(130, 185, 64, 0.68, 0.57)]
SPECS['ngu_long']['hue'] += [(238, 292, -42, 0.8, 1.0)]
# Sa Ngư: viền tô tay #232B38 đo V 0,13 (gốc 0,20–0,60): nét đen -> sắc tối của mảng cạnh
SPECS['sa_ngu']['ink_hue'] = True

# Chủ game xem dáng đứng bản 1 (30/12): "ok rồi nhưng nhận xét hết màu sắc ... làm như vẽ tay". Nhận xét màu ở
# ai/m34_review_mau.md; lượt tô tay (prompts/stand_tay.txt, cách "tô tay" của skill icon-art) với bảng màu từng con dưới đây.
TAY = {
    'hai_au': 'feathers clean white #EEF1F0, shadow #B9C3C9; wings slate blue-grey #5F7F98, shadow #3E566C, wing tips '
              'charcoal #353B45; beak and feet ochre yellow #E3AE3C, shadow #B07A2A, the beak spot brick red; bandana brick '
              'red #C2473A, shadow #8A2F2A; earring ochre gold; outline #2A2F3A.',
    'rai_ca': 'fur chestnut #9A6440, shadow #6B4129; face, muzzle and belly cream #EAD7B0, shadow #C2A57A; vest sea green '
              '#4F8F7A, shadow #33604F, rim ochre gold; scarf brick red #C2473A, shadow #8A2F2A (not orange); spear shaft '
              'bamboo #C9A55A, shadow #8F7238, tip steel; outline #3A2418.',
    'bach_tuoc': 'body red-orange #D0603F, shadow #9A3C2E, one small lighter patch #E68A5E on top of the head; suckers '
                 'flat cream #EBCFA8 with shadow #C9A77C; headscarf navy #2F3E66, shadow #1F2944; bands ochre gold; '
                 'outline #4A2420.',
    'sua_dien': 'bell sky blue #5FA8D6, shadow #3D78A8, light patch #9BCBE6 (opaque, not glass); rim frill #8CC3E3 with '
                'shadow #5C93BD; tentacles ochre yellow #E8C547, shadow #B08A2C (not neon lemon); band ochre gold; outline '
                '#24324A.',
    'ca_noc': 'body golden yellow #E2B548, shadow #A97A2E; spots brown #8A5A34; belly cream #EEDFB8, shadow #C4AE80; spikes '
              'cream #F1E6CC, shadow #C9B48C; fins and tail brick orange #D9693F, shadow #A0452C; eyes steel blue; outline '
              '#4A3220.',
    'sa_ngu': 'skin slate blue-grey #6E8099, shadow #485A72; belly and throat clean white #EEF1F0, shadow #B9C3C9; vest brick '
              'red #B8423A, shadow #7E2C2A, rim ochre gold; trousers charcoal #4A4A55, shadow #2F2F38; sabre steel #A9B3BC, '
              'shadow #6E7884, guard ochre gold; eyes ochre yellow; outline #232B38.',
    'da_xoa': 'skin jade green #6E9E55, shadow #466C3A; hair brick red #C9473A, shadow #8E2F2B; horns, armour and bands ochre '
              'gold #DDA63F, shadow #A86F2C; skirt steel blue #3F6D9E, shadow #2A4B72 (not royal blue); halberd shaft wood '
              '#7B4430, blade steel; outline #24331F.',
    'ngu_long': 'head and body red-orange #C9503A, shadow #8E3229, scale plates outlined in the shadow colour; belly cream '
                '#EAD7B0, shadow #C2A57A; whiskers and beard clean white #EEF1F0, shadow #B9C3C9; horns, fins, armour ochre '
                'gold #DDA63F, shadow #A86F2C; skirt deep sea blue #3F6D9E, shadow #2A4B72; glaive shaft dark red #7E2C2A, '
                'blade steel; outline #3A1A16.',
}

# Lượt sửa có đích sau khi soát kỹ (ai/m34_review_mau.md, "Soát kỹ sau lượt tô tay"): prompts/stand_fix.txt trên ảnh tô tay
# (run_tay1/out.png). Chỉ nêu chỗ sai, phần khác giữ nguyên.
FIX = {
    'sa_ngu': '- The outline is doubled around the head, the dorsal fin, the arm fins, the arms and the sabre: a thin second dark '
              'line runs outside the main outline with a light gap between them. Remove that outer thin line and the light gap '
              'so there is ONE single outline everywhere.\n'
              '- The feet: give each foot three short clear toes with a clean outline; remove the small light blue specks at the '
              'toe tips.',
    'sua_dien': '- Remove the big soft glossy light streak on the upper left of the dome: the dome is flat sky blue with one '
                'clearly shaped darker shadow on the right and bottom, at most one small flat lighter patch.\n'
                '- The four lightning tentacles must not be copies: give them different lengths and different zigzag shapes '
                '(one short with one bend, one long with three bends, one curving left, one curving right), each with a clean '
                'outline.',
    'bach_tuoc': '- Remove the soft glossy light band on the forehead and the top of the head: the head is flat red-orange with '
                 'one clearly shaped darker shadow on the right and bottom and at most one small flat lighter patch on the top '
                 'left.\n- The gold bands on the fists: matt ochre gold #DDA63F with shadow #A86F2C, not bright yellow.',
    'rai_ca': '- The three whiskers on the left side float in the air apart from the face: remove them, or make them start at '
              'the muzzle so they clearly grow from the face.\n'
              '- Remove the small dark specks near the tip of the tail and between the feet.\n'
              '- Remove the soft glossy highlight on top of the head: flat brown with one clearly shaped shadow.',
    'da_xoa': '- The lower end of the halberd shaft stops just above the blue skirt and is drawn IN FRONT of the body, so it looks '
              'like it goes through him. Make the shaft pass BEHIND the skirt and the near leg, and show its lower end with a '
              'small round metal end cap behind the far leg near the ground.',
    'ngu_long': '- The hands are white cartoon gloves: make them scaly red-orange dragon hands with four fingers and small cream '
                'claws, holding the glaive shaft exactly where the gloves hold it.\n'
                '- The soft gradient on the cheeks and chin: flat red-orange with one clearly shaped shadow.',
}
SPECS['ca_noc']['hue'] = [(334, 357, 50, 0.7, 1.0)]       # đầu gai ám hồng (khung bị đánh) -> kem như các gai khác
SPECS['ca_noc']['shadow_fill'] = True                      # đốm nền 1–2 điểm lọt ở mép elip bóng

# Nét như người vẽ: bỏ `clean` (reink tô lại viền một độ dày) và `sharpen`, chỉ làm phẳng vết loang trong mảng màu (`flat`).
for _s in SPECS.values():
    for _o in ('clean', 'sharpen', 'ink_hue'):
        _s.pop(_o, None)
    _s['flat'] = (2, 22, 2)
    _s['soft_ink'] = True                                 # viền liền, mỗi mảng một màu nét riêng như quái cấp thấp (mob_build.colour_ink)
SPECS['da_xoa']['fit_v'] = False                          # kéo V cả tấm làm tóc đỏ bạc màu

# Tô lại 31/12 (chủ game duyệt: "màu sắc như kia là tôi ưng"): mảng đậm và hoa văn trên thân đã nằm trong ảnh Codex, nên bản dựng
# giữ nguyên màu (`raw_tone`), bỏ mọi đường chỉnh màu của các lượt trước.
for _s in SPECS.values():
    _s['raw_tone'] = True
    for _o in ('hue', 'white', 'soft_s'):
        _s.pop(_o, None)
# Ảnh nguồn đã qua match_stand.py (mọi lưới cùng màu với dáng đứng) và shadow_key.py (bóng xoá sẵn, elip ghi kèm).
for _s in SPECS.values():
    _s['shadow_out'] = True
SPECS['bach_tuoc']['own_shadow'] = 'fit'                # khuôn 100470 đi bộ: bóng lệch sang phải so với chân
SPECS['bach_tuoc']['walk_scale'] = 0.95                # Codex vẽ dáng đi cao hơn khuôn: đỉnh khăn chạm trần khung
