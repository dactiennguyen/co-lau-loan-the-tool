#!/usr/bin/env python3
"""Bộ động tác 45 khung / 19 trạng thái cho bốn thú chủ game chọn (stand7.py): Thỏ Ngọc 9320 (E), Kỳ Lân 9321 (G), Mèo Mây
9322 (D), Gấu Trúc 9323 (D). Khung, nhịp, trạng thái chép y Hồ Ly 9319 (ai/ho_ly/r5/out).

- Lưới Codex 2×2: ô 1 = ảnh lớn đã duyệt, ba ô còn lại = chỗ giữ (khung Hồ Ly cùng tên, hoặc chính dáng đứng khi chỉ đổi mặt).
- Bộ đầu (r1/anim) vẽ trước khi có điểm nhấn màu: lưới nào đã có thì chỉ nhờ Codex thêm điểm nhấn (retouch), còn thiếu mới vẽ mới.
- Thỏ và Gấu đứng yên thì ngồi ôm đồ; lưới đi, nhảy, treo, ngủ, đánh dùng ảnh lớn bốn chân (r2/walk/pick.png).
- Hoàn thiện ở ảnh to như dáng đứng (kim5: nét trong + viền ngoài, thu một lần), màu giữ như Codex.
- Chớp mắt chỉ đổi vùng mắt trên dáng đứng; khung chỉ đổi mặt, đuôi hay tai thì dóng vị trí theo dáng đứng, không ghép.

  walk <khoá ngồi>… | grids <khoá>… | run <khoá>:<lưới>[:lần]… | fix <khoá>:<lưới>[:lượt]… | build <khoá>… | icon <khoá>…
"""
import json
import math
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import kim5_anim as K
import motions as M
import newpet as N
import pet_art as A
import pet_icon as PI
import stand7 as T
import v2

AI = N.AI
SIDE, GAP, MARGIN, PADC = N.SIDE, N.GAP, N.MARGIN, 60
FOX = AI / 'ho_ly/r5/out'
JOBS = 14                       # số lượt Codex chạy cùng lúc (chỉ chờ mạng, không nặng máy)

PETS = {
    'tho_ngoc': dict(
        id=9320, v='e', sit=True, name='Tho Ngoc, the little white moon rabbit',
        parts='the big round white head, the two long floppy ears with pink insides, the big ruby-red eyes with lashes, the pink nose and '
              'blush, the white body, the round fluffy tail and the white paws',
        hold='the round golden mooncake held against the chest with both front paws', eyes=(0.36, 0.14, 0.92, 0.46),
        face=(0.30, 0.10, 0.94, 0.52), hands=(0.28, 0.12, 0.98, 0.80),
        sway='the ear on the LEFT side of the picture', sway_zone=(-0.30, -0.12, 0.33, 0.86), tail='the two long ears',
        attack='throwing a round glowing pale-gold FULL MOON disc (about as big as half of its head, with a soft yellow rim) that flies out '
               'in front of it to the right',
        food='the mooncake', eat='bites into the mooncake'),
    'ky_lan': dict(
        id=9321, v='g', sit=False, name='Ky Lan, the little white unicorn foal',
        parts='the big white head with the short spiral golden horn, the small ears with pink insides, the violet eyes with lashes, the pink '
              'blush, the wavy sky-blue to lavender mane with its fringe, the big wavy sky-blue to lavender tail, the white body and the four '
              'short legs with golden hooves',
        eyes=(0.56, 0.32, 1.0, 0.56), face=(0.50, 0.28, 1.04, 0.70),
        sway='the big wavy tail', sway_zone=(-0.22, -0.05, 0.36, 1.04), tail='the big wavy tail',
        attack='a short bright beam of sky-blue and lavender starlight shooting out of the tip of its golden horn to the right, ending in one '
               'four-point star',
        food='a small round red apple with a green leaf',
        warn='crouching low like the placeholder with its head lowered and the horn pointing forward, a stubborn pout: angry slanted eyes, cheeks '
             'puffed, mouth CLOSED, two tiny puffs of white steam at the nose. NO teeth, NO fangs; the muzzle stays small and round like in cell 1'),
    'meo_may': dict(
        id=9322, v='d', sit=False, name='Meo May, the little cream long-haired cat',
        parts='the big round fluffy cream head with the caramel-brown face mask, the caramel-brown pointed ears with pink insides, the sapphire-blue eyes with '
              'lashes, the pink blush, the fluffy cream cheeks and chest, the cream body, the four short '
              'legs with brown paws and the ONE very big plump fluffy caramel-brown tail',
        eyes=(0.54, 0.30, 1.0, 0.58), face=(0.48, 0.26, 1.04, 0.70),
        sway='the big fluffy tail', sway_zone=(-0.22, -0.25, 0.42, 0.94), tail='the big fluffy tail',
        attack='a claw swipe: THREE curved parallel sky-blue slash arcs (thick clean crescent shapes with a white centre) in front of it to '
               'the right',
        food='a small silver-blue fish'),
    'gau_truc': dict(
        id=9323, v='d', sit=True, name='Gau Truc, the little giant panda',
        parts='the very big round white head, the two round black ears, the black teardrop eye patches, the big brown eyes, the small nose, the '
              'pink blush, the white belly, the black arms with the black band over the shoulders and the black legs',
        hold='the short bright-green bamboo stalk with two leaves held in both paws', eyes=(0.22, 0.22, 1.0, 0.52),
        face=(0.18, 0.18, 1.0, 0.58), hands=(0.15, 0.20, 1.10, 0.92),
        sway='the bamboo stalk and the two paws holding it', sway_zone=(0.22, 0.52, 1.25, 0.90), tail='the tiny white tail',
        attack='a big curved bright-GREEN swoosh (one thick clean crescent shape with a light centre, like a bamboo stick strike) in front of it '
               'to the right, with two small green bamboo leaves',
        food='the bamboo stalk', eat='bites the leaves of the bamboo stalk'),
}
# điểm nhấn màu của mẫu chủ game chọn (stand7.ACCENTS)
ACCENTS = {
    'tho_ngoc': 'ONE big ROSE-PINK peony flower with a gold centre and two green leaves at the root of the ear on the LEFT side of the picture; the '
                'jade-green ribbon around the neck with ONE small round gold bell; the soft peach-pink tint on the lower third of both ears',
    # (mẫu G thêm phần thân, chân ở BODY)
    'ky_lan': 'the crown of three flowers (rose-pink, warm yellow, white) with two green leaves at the base of the horn; the ends of the mane and '
              'of the tail turning from lavender to vivid ROSE PINK; the rose-pink ribbon around the neck with ONE small gold bell',
    'meo_may': 'the big SCARLET-RED ribbon bow at the neck with ONE round gold bell in its middle (it REPLACES the blue bow); the tail tip in golden '
               'cream with two clean soft bands; the small GOLD crescent on the forehead; ears, face mask, paws and tail in warm caramel-chocolate '
               'brown instead of violet-brown',
    'gau_truc': 'the RED scarf wrapped around the neck, knotted at the side with a short end and ONE round gold bell; the small cherry-red flower with '
                'a gold centre on the ear on the LEFT side of the picture; bamboo, where there is one, in brighter green',
}
OLD_RUN = {'ky_lan': {11: 2}, 'meo_may': {11: 2}}               # lượt đã chọn của bộ chưa có điểm nhấn (r1/anim)
EXTRA_LINE = {('ky_lan', 2): 'The BOTTOM-RIGHT figure also gets a new mouth: CLOSED, a stubborn pout with puffed cheeks and two tiny white steam '
                             'puffs at the nose; NO teeth, NO fangs, the muzzle small and round like in the top-left cell.'}
GROUPS = [['b1', 'b2', 't1'], ['t2', 't3'], ['sl', 'rise', 'warn'], ['m1', 'm2', 'm3'], ['jump', 'f1', 'f2'], ['hang'],
          ['c1', 'c2', 'c3'], ['cr1', 'cr2', 'cr3'], ['l1', 'l2', 'l3'], ['e1', 'e2', 'e3'], ['stun', 'alert', 'angry'],
          ['a1', 'a2', 'a3'], ['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]
WALK_GROUPS = {2, 3, 4, 5, 11, 12, 13}          # lưới dùng ảnh bốn chân của thú ngồi
ICON_BOX = (80, 76)              # cỡ con vật trên icon 96
ICON_ZOOM = {'ky_lan': (1.42, 86, 14), 'meo_may': (1.42, 88, 14)}      # thú đuôi dài: phóng cận đầu; (độ phóng, mép phải, mép trên)
DROPS = ('Redraw ONLY the loose flying tear drops beside the face: each one a clean plump light-blue teardrop, a bit bigger, solid fill with a white '
         'gloss and a complete smooth DARK-BLUE outline all around; not pale, not ragged. Keep the same number and places.')
# lượt sửa: (thú, lưới) -> việc cần sửa; Codex sửa từ lượt 1 của chính lưới đó, ra lượt 2
FIX = {
    ('gau_truc', 10): 'In the BOTTOM-RIGHT figure (furious) remove the scratchy white lines between the eyebrows: the forehead is plain white fur with '
                      'two clean dark slanted eyebrows. Nothing else changes.',
    ('tho_ngoc', 7): DROPS, ('meo_may', 7): DROPS,
    ('tho_ngoc', 11): 'Redraw ONLY the round moon disc and the small sparkles in the two bottom / right figures: the moon is a clean pale-gold disc with '
                      'soft craters and ONE smooth dark-brown outline like the rabbit has (no purple, pink or blurry rim), with a small gap between '
                      'the moon and the open mouth; the sparkles are solid gold with the same dark-brown outline.',
    ('meo_may', 11): 'Redraw ONLY the curved slash arcs and their sparkles: three clean thick crescents, solid sky-blue with a white centre and ONE '
                     'smooth complete DARK-BLUE outline each (no purple, no pink, no ragged edge); the sparkles are solid white with the same outline.',
    ('meo_may', 9): 'In the BOTTOM-RIGHT figure (chewing) redraw ONLY the little crumbs beside the half-eaten fish: two small cream-white crumbs, each with '
                    'ONE smooth dark-brown outline; NO purple, pink or red speck; the bitten end of the fish has a clean dark-brown outline. Nothing else changes.',
    ('meo_may', 10): 'In the BOTTOM-RIGHT figure (furious) the eyes are blank white: give BOTH angry eyes the big SKY-BLUE iris with a dark pupil and one '
                     'small white glint, exactly the blue of the eyes of the top-left design, cut off at the top by the slanted angry lid. Nothing else changes.',
    ('tho_ngoc', 2): 'In the BOTTOM-RIGHT figure (growling) redraw ONLY the mouth: a small angry open mouth with TWO rounded white front teeth like a '
                     'real rabbit; NO fangs. Nothing else changes.',
}
# Kỳ Lân: chủ game thấy thân và chân đơn điệu, chọn thêm mẫu G -> mọi lưới thêm phần thân và chân
BODY = ('Give every figure in the other cells the body details of the top-left design, which they do not have yet: the lower half of ALL FOUR legs '
        'fades from white to LAVENDER and then ROSE PINK just above the golden hooves, with ONE thick plain GOLD ring around each leg where the '
        'colour begins; ONE rose-pink HEART mark with a gold edge on the rump (only where the side of the rump is visible); a soft sky-blue shade '
        'along the belly. Same colours, size and place as in the top-left cell, following each pose; every visible leg gets its ring and colour.')
MORE = {7: DROPS, 2: 'Also redraw the two small steam puffs at the nose of the BOTTOM-RIGHT figure: clean white puffs with a complete smooth dark outline.',
        11: 'Also redraw the light beam from the horn and its stars and sparkles: a clean solid sky-blue beam with a white centre and a complete smooth '
            'DARK-BLUE outline (no purple, no ragged edge); the stars are solid white-blue with the same outline.'}
FIX.update({('ky_lan', g): BODY + (' ' + MORE[g] if g in MORE else '') for g in range(14)})
# sửa tiếp từ lượt 2 -> lượt 3
FIX3 = {('ky_lan', 2): 'The TOP-RIGHT figure (lying asleep) misses the body details of the top-left design: add ONE rose-pink HEART mark with a gold edge '
                       'on its rump, and on the two front legs in front of it (and the hind foot if visible) the LAVENDER to ROSE PINK colour with ONE '
                       'thick plain GOLD ring just behind the golden hooves; a soft sky-blue shade along the belly. Other figures stay as they are.',
        ('ky_lan', 7): 'In all three crying figures redraw ONLY the tear stream on the RIGHT cheek (near the muzzle): one clean smooth sky-blue stream that stays '
                       'inside the face outline and ends in a rounded tip, with a thin complete DARK-BLUE outline; the face outline behind it is unbroken. '
                       'No ragged edge, no loose dots. The flying drops stay.',
        ('ky_lan', 9): 'In the BOTTOM-RIGHT figure (chewing) redraw ONLY the leaf of the apple and the crumb: the leaf is plain bright GREEN with a smooth dark '
                       'outline, like in the BOTTOM-LEFT figure (no pink, no purple, no yellow spots); the crumb is one small solid cream dot with a dark outline.',
        ('ky_lan', 10): 'In the BOTTOM-RIGHT figure (furious) the eyes are blank white: give BOTH angry eyes the big VIOLET iris with a dark pupil and one small '
                        'white glint, exactly the violet of the eyes of the top-left design, cut off at the top by the slanted angry lid.'}
# lượt 3 -> lượt 4
FIX4 = {('ky_lan', 2): 'In the BOTTOM-LEFT figure (standing up on its hind legs) the two folded FRONT legs are plain white: colour each one from LAVENDER to '
                       'ROSE PINK just above the golden hoof, with ONE thick plain GOLD ring, like the hind legs of the same figure.'}
FIXED = {**dict.fromkeys(FIX, 2), **dict.fromkeys(FIX3, 3), **dict.fromkeys(FIX4, 4)}        # lưới -> lượt dùng để dựng


def grow(z, l=0.0, t=0.0, r=0.0, b=0.0):
    return (z[0] - l, z[1] - t, z[2] + r, z[3] + b)


def frames_of(p):
    """khung -> (chỗ giữ: 'self' hay tên khung Hồ Ly, chữ, tuỳ chọn)."""
    s, tail = p['sway'], p['tail']
    keep = 'keeps exactly the same shape, size and colours as the original, only moved at its root; nothing new drawn'
    fr = {
        'b1': ('self', 'exactly the same pose as the original, eyes half closed in a blink', dict(lock=('stand', p['eyes']))),
        'b2': ('self', 'exactly the same pose as the original, eyes fully closed in a blink (two curved lines)', dict(lock=('stand', p['eyes']))),
        't1': ('self', f'exactly the same pose as the original; only {s} is swung a little UP; it {keep}', dict(onto=('stand', p['sway_zone']))),
        't2': ('self', f'exactly the same pose as the original; only {s} is swung further UP; it {keep}', dict(onto=('stand', p['sway_zone']))),
        't3': ('self', f'exactly the same pose as the original; only {s} is swung a little DOWN and back; it {keep}',
               dict(onto=('stand', p['sway_zone']))),
        'sl': ('sl', f'lying down asleep, curled low on the ground like the placeholder, chin resting on its front paws, eyes closed as curved '
                     f'lines, a peaceful smile, {tail} resting beside it; NO bubble, NO letters', {}),
        'rise': ('rise', 'standing up on its hind legs like the placeholder, front legs up, calm proud face', dict(room=(0.1, 0.1, 0.4, 0.02))),
        'warn': ('warn', p.get('warn', 'crouching low and growling like the placeholder: angry slanted eyes, mouth open showing small teeth'), {}),
        'm1': ('m1', 'walking to the RIGHT: copy the leg positions of the placeholder exactly', {}),
        'm2': ('m2', 'walking to the RIGHT: copy the leg positions of the placeholder exactly', {}),
        'm3': ('m3', 'walking to the RIGHT: copy the leg positions of the placeholder exactly', {}),
        'jump': ('jump', 'jumping to the right, legs tucked under the body like the placeholder', {}),
        'f1': ('f1', 'floating in the air with the legs dangling like the placeholder', {}),
        'f2': ('f2', 'floating in the air with the legs dangling like the placeholder, slightly different', {}),
        'hang': ('hang', f"seen from BEHIND, hanging and climbing: the back of the head and the ears on top, the back and {tail} hanging down, the "
                         "front legs up holding on, exactly the placeholder's pose and size; no face visible", dict(top=True)),
        'c1': ('c1', 'sitting like the placeholder, mouth closed, looking up a little as if listening', {}),
        'c2': ('c1', 'the same sitting pose as cell 2, mouth open talking, eyebrows raised', dict(onto=('c1', N.FACE))),
        'c3': ('c1', 'the same sitting pose as cell 2, mouth small and round as it speaks', dict(onto=('c1', N.FACE))),
        'cr1': ('cr1', 'sad and crying like the placeholder: worried brows, eyes squeezed shut, streams of light-blue tears running down, a few '
                       'light-blue tear drops', dict(room=(0.25, 0.25, 0.1, 0.05))),
        'cr2': ('cr1', 'the same crying pose as cell 2; only the tears change: more light-blue drops flying out',
                dict(onto=('cr1', (0.4, -0.3, 1.3, 1.08)), room=(0.25, 0.25, 0.1, 0.05))),
        'cr3': ('cr1', 'the same crying pose as cell 2; only the tears change: drops falling down to the ground',
                dict(onto=('cr1', (0.4, -0.3, 1.3, 1.08)), room=(0.25, 0.25, 0.1, 0.05))),
        'l1': ('l1', 'sitting like the placeholder, blushing pink cheeks, eyes happily closed, one small red heart floating above the head',
               dict(room=(0.1, 0.1, 0.5, 0.02))),
        'l2': ('l1', 'the same pose as cell 2, blushing, two small red hearts floating higher above the head',
               dict(onto=('l1', (-0.2, -1.0, 1.3, 0.7)), room=(0.1, 0.1, 0.5, 0.02))),
        'l3': ('l1', 'the same pose as cell 2, blushing strongly, the eyes turned into red hearts, three small red hearts floating above the head',
               dict(onto=('l1', (-0.2, -1.0, 1.3, 0.7)), room=(0.1, 0.1, 0.5, 0.02))),
        'e1': ('e1', f'lying low on its belly eating like the placeholder, holding {p["food"]} in its front legs, eyes closed happily', {}),
        'e2': ('e1', 'the same eating pose as cell 2, chewing with puffed cheeks, a bite taken out of the food',
               dict(onto=('e1', (0.3, -0.4, 1.4, 1.08)))),
        'e3': ('e1', 'the same eating pose as cell 2, chewing, a few tiny crumbs falling', dict(onto=('e1', (0.3, -0.4, 1.4, 1.08)))),
        'stun': ('stun', 'dazed like the placeholder: one eye shut, the other a white-and-dark spiral, mouth open, a big pale-blue sweat drop '
                         'above the head, two small yellow stars beside the head; NO ring', dict(room=(0.1, 0.1, 0.5, 0.02))),
        'alert': ('alert', 'sitting like the placeholder with a confident grin, eyes half closed, one small gold four-point sparkle beside the '
                           'head', dict(room=(0.1, 0.2, 0.3, 0.02))),
        'angry': ('angry', 'furious like the placeholder: angry slanted eyes, mouth wide open, two small puffs of white steam above the head',
                  dict(room=(0.1, 0.1, 0.5, 0.02))),
        'a1': ('a1', 'ATTACK wind-up: the pet crouches low on all four legs, body pulled back to the LEFT, head down, eyes narrowed and determined, '
                     'ready to pounce to the RIGHT', dict(room=(0.1, 0.1, 0.05, 0.02))),
        'a2': ('a2', f'ATTACK: the pet lunges to the RIGHT, body stretched forward, front legs out, mouth open, {p["attack"]}. '
                     'The effect is short, about half as long as the body, and stays inside the cell', dict(room=(0.03, 0.05, 0.1, 0.02), reach=70)),
        'a3': ('a3', 'ATTACK follow-through: the same lunge, the same effect in front of it a little bigger and breaking up into a few small '
                     'sparkles; it stays inside the cell', dict(room=(0.03, 0.05, 0.1, 0.02), reach=70)),
        'd1': ('d1', M.WALK_DANCE['d1'], dict(room=(0.1, 0.1, 0.25, 0.02))),
        'd2': ('d2', M.WALK_DANCE['d2'], dict(air=20, room=(0.1, 0.15, 0.4, 0.02))),
        'd3': ('d3', M.WALK_DANCE['d3'], dict(room=(0.1, 0.2, 0.25, 0.02))),
        'g1': ('g1', M.WALK_GREET['g1'], dict(room=(0.1, 0.15, 0.3, 0.02))),
        'g2': ('g2', M.WALK_GREET['g2'], dict(room=(0.1, 0.15, 0.3, 0.02))),
        'g3': ('g3', M.WALK_GREET['g3'], dict(room=(0.1, 0.2, 0.1, 0.02))),
    }
    if p['sit']:
        same = f'exactly the same sitting pose as the original, still with {p["hold"]}; only the face changes: '
        f = p['face']
        up = dict(room=(0.15, 0.2, 0.45, 0.02))
        hearts = grow(f, 0.3, 0.9, 0.35)
        fr.update({
            'c1': ('self', same + 'mouth closed, looking up a little as if listening', dict(lock=('stand', f))),
            'c2': ('self', same + 'mouth open talking, eyebrows raised', dict(lock=('stand', f))),
            'c3': ('self', same + 'mouth small and round as it speaks', dict(lock=('stand', f))),
            'cr1': ('self', same + 'sad and crying: worried brows, eyes squeezed shut, mouth open wailing, two streams of light-blue tears running '
                                   'down the cheeks', dict(lock=('stand', grow(f, 0.25, 0, 0.3, 0.1)), room=(0.2, 0.25, 0.1, 0.02))),
            'cr2': ('self', same + 'the same crying face, more light-blue tear drops flying out on both sides',
                    dict(lock=('stand', grow(f, 0.25, 0, 0.3, 0.1)), room=(0.2, 0.25, 0.1, 0.02))),
            'cr3': ('self', same + 'the same crying face, big light-blue drops falling from the cheeks',
                    dict(lock=('stand', grow(f, 0.25, 0, 0.3, 0.1)), room=(0.2, 0.25, 0.1, 0.02))),
            'l1': ('self', same + 'blushing pink cheeks, eyes happily closed, one small red heart floating above the head', dict(lock=('stand', hearts), **up)),
            'l2': ('self', same + 'blushing, eyes happily closed, two small red hearts floating above the head', dict(lock=('stand', hearts), **up)),
            'l3': ('self', same + 'blushing strongly, the eyes turned into red hearts, three small red hearts floating above the head',
                   dict(lock=('stand', hearts), **up)),
            'e1': ('self', f'exactly the same sitting pose as the original; it {p["eat"]}: the food lifted to the open mouth, eyes closed happily',
                   dict(onto=('stand', p['hands']))),
            'e2': ('self', f'exactly the same sitting pose as the original, chewing with puffed cheeks, eyes closed happily, a bite missing from '
                           f'{p["food"]}', dict(onto=('stand', p['hands']))),
            'e3': ('self', f'exactly the same sitting pose as the original, chewing, eyes open and happy, a bite missing from {p["food"]}',
                   dict(onto=('stand', p['hands']))),
            'stun': ('self', same + 'dazed: one eye shut, the other a white-and-dark spiral, mouth open, a big pale-blue sweat drop above the head, two '
                                    'small yellow stars beside the head; NO ring', dict(lock=('stand', hearts), **up)),
            'alert': ('self', same + 'a confident grin, eyes half closed, one small gold four-point sparkle beside the head',
                      dict(lock=('stand', hearts), **up)),
            'angry': ('self', same + 'furious: angry slanted eyes and brows, mouth wide open, two small puffs of white steam above the head',
                      dict(lock=('stand', hearts), **up)),
        })
    return fr


PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at the same size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is THE ORIGINAL ARTWORK of the pet. Keep the top-left cell as it is.

The other cells are placeholders for NEW animation frames. Some placeholders show a copy of the pet; others show a DIFFERENT animal (an orange fox with three tails) only to give the pose. Redraw each of them as an EXACT COPY of the original artwork of the top-left cell, only posed and with the expression that its line below says. The character design must not change at all: the same silhouette proportions, the same head size, the same face and eyes, {parts}, the same number and shape of every part, the same colours, the same SMOOTH SOFT GRADIENT shading (darker below, lighter on top, softly blended, never flat cel bands), the same glossy white highlights, the same pink blush, the same thick smooth even dark outline and crisp inner lines. Do NOT simplify, do NOT restyle, do NOT add or remove any part, do NOT add clothes, ornaments or patterns, do NOT change any colour. NEVER draw anything of the fox (no orange fur, no fox ears, no three tails, no moon mark). Keep the pet the same size as in the top-left cell, facing RIGHT like the original, and where the placeholder is (feet on the placeholder's ground line unless the line says it is in the air).
Effects named in a line (hearts, tears, sparkles, stars, sweat drop, steam puffs, food, light) are clean, crisp shapes with a thin outline, drawn in the same soft style, never magenta or hot pink.

Smooth soft gradients exactly like the original; no grain, no noise, no blur, no specks. No text or letters. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The original artwork (keep).
{cells}
"""


def cut_fig(path):
    raw = Image.open(path)
    part = K.keyed_big(raw)
    T.open_holes(raw, part)
    part = A.main_part(part)
    return part.crop(v2.bbox(part, 128))


class Pet:
    def __init__(self, key):
        self.key, self.c = key, PETS[key]
        self.id = self.c['id']
        self.spec = A.spec('kim_thiem')
        self.ring = T.PETS[key][2]
        self.art, self.base = AI / key / 'r1', AI / key / 'r2'       # r1: dáng đứng các mẫu + bộ cũ chưa có điểm nhấn
        self.work, self.out, self.icon = self.base / 'anim', self.base / 'out', self.base / 'icon'
        self.work.mkdir(parents=True, exist_ok=True)
        self.fr = frames_of(self.c)
        self.fd = json.loads((FOX / 'pet_9319.pet.bytes').read_text())
        self.fim = Image.open(FOX / 'pet_9319.png').convert('RGBA')
        self.order = json.loads((FOX / 'frame_keys.json').read_text())
        self.fig = {'stand': self.big('stand', self.art / self.c['v'] / 'draw' / 'out.png')}
        st = Image.open(self.art / self.c['v'] / 'stand_1x.png').convert('RGBA')
        st = st.crop(v2.bbox(st))
        self.pd = (self.fig['stand'].height + 2 * T.RING) / st.height      # điểm ảnh to cho một điểm tấm
        dims = {'stand': st}
        walk = self.base / 'walk' / 'pick.png'
        if self.c['sit'] and walk.exists():
            self.fig['walk'] = f = self.big('walk', walk)
            k = 1 / self.pd                                     # Codex giữ cỡ đầu như ảnh ngồi: cùng tỉ lệ
            dims['walk'] = v2.down(f, (round(f.width * k), round(f.height * k)))
        L = R = Tp = B = 0
        for i, f in enumerate(self.fd['frames']):
            L, R = max(L, f['ax'] * 2), max(R, (f['w'] - f['ax']) * 2)
            Tp, B = max(Tp, f['ay'] * 2), max(B, (f['h'] - f['ay']) * 2)
        self.size = (L + R + 2 * PADC + 40, Tp + B + 2 * PADC + 60)
        self.anchor = (L + PADC, Tp + PADC + 60)
        self.img, self.box = {}, {}
        for n, im in dims.items():
            c = Image.new('RGBA', self.size, (0, 0, 0, 0))
            c.alpha_composite(im, (self.anchor[0] - round(im.width * 0.48), self.anchor[1] - im.height))
            self.img[n], self.box[n] = c, v2.bbox(c)
        self.stand, self.sbb = self.img['stand'], self.box['stand']

    def big(self, n, path):
        p = self.work / f'fig_{n}.png'
        if not p.exists() or p.stat().st_mtime < path.stat().st_mtime:
            cut_fig(path).save(p)
        return Image.open(p).convert('RGBA')

    def ref_of(self, gi):
        return 'walk' if self.c['sit'] and gi in WALK_GROUPS else 'stand'

    def draft(self, k):
        src = self.fr[k][0]
        if src == 'self':
            return self.stand.copy()
        f = self.fd['frames'][self.order.index({'sl': 'z0'}.get(src, src))]
        im = self.fim.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2))
        c = Image.new('RGBA', self.size, (0, 0, 0, 0))
        c.alpha_composite(im, (self.anchor[0] - f['ax'] * 2, self.anchor[1] - f['ay'] * 2))
        if 'reach' in self.fr[k][2]:                       # bỏ lửa của Hồ Ly, hiệu ứng mới chỉ tới `reach` điểm trước mặt
            c.paste((0, 0, 0, 0), (self.anchor[0] + 48, 0, self.size[0], self.size[1]))
        if src == 'sl':                                    # bỏ chữ zZ của khung ngủ
            c = A.main_part(c)
        return c

    def region(self, gi, keys):
        boxes = [self.box[self.ref_of(gi)]]
        rh = boxes[0][3] - boxes[0][1]
        for k in keys:
            b = v2.bbox(self.draft(k))
            r = self.fr[k][2].get('room', (0.12, 0.12, 0.15, 0.03))
            w, h = b[2] - b[0], b[3] - b[1]
            top = min(b[1], b[3] - rh) if self.fr[k][0] != 'self' else b[1]     # thú cao hơn Hồ Ly: chừa chỗ cho đầu
            boxes.append((b[0] - r[0] * w, top - r[2] * h, b[2] + r[1] * w + self.fr[k][2].get('reach', 0), b[3] + r[3] * h))
        x0, y0 = round(min(b[0] for b in boxes)) - MARGIN, round(min(b[1] for b in boxes)) - MARGIN
        x1, y1 = round(max(b[2] for b in boxes)) + MARGIN, round(max(b[3] for b in boxes)) + MARGIN
        side = min(max(x1 - x0, y1 - y0), *self.size)
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
        x0 = max(0, min(cx - side // 2, self.size[0] - side))
        y0 = max(0, min(cy - side // 2, self.size[1] - side))
        return (x0, y0, x0 + side, y0 + side)

    def reference(self, n, rgn, S, cw, ch):
        x0, y0, x1, y1 = self.box[n]
        big = v2.down(self.fig[n], (round((x1 - x0) * S), round((y1 - y0) * S)))
        cell = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        cell.alpha_composite(big, (round((x0 - rgn[0]) * S), round((y0 - rgn[1]) * S)))
        return cell


RETOUCH = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is the NEW APPROVED DESIGN; keep it as it is. The other cells are animation frames of the SAME pet drawn BEFORE its colour accents were added.

Give every figure in the other cells exactly the accents of the top-left design: {accents}.

- Same colours, same size relative to the head, same shape and same place on the body as in the top-left cell, turned and foreshortened with the pose. Seen from behind, show only what is visible from behind. EVERY figure gets ALL of its accents.
- Accents are big simple clean shapes with the same thick smooth dark outline, soft gradient and gloss as the pet.
- NOTHING else changes: keep each pose, head, face, eyes, expression, legs, outline, position, size and every effect (hearts, tears, sparkles, stars, steam, food, light) exactly as in in.png. Do not move or resize any figure.
{extra}
Nothing crosses from one cell into another. Empty cells stay plain magenta. No part of the pet uses magenta itself. No grain, no blur, no specks, no text, no shadow on the ground.
"""


def retouch(p, gi, png):
    """Lưới của bộ cũ, ô 1 thay bằng mẫu mới: Codex chỉ thêm điểm nhấn, dáng và biểu cảm giữ nguyên."""
    lay = json.loads((p.art / 'anim' / f'g{gi}_lay.json').read_text())
    W = lay['size'][0]
    g = Image.open(png).convert('RGB').resize((W, W), Image.LANCZOS).convert('RGBA')
    x, y, cw, ch = lay['cells'][0]
    g.paste((255, 0, 255, 255), (0, 0, x + cw + GAP // 2, y + ch + GAP // 2))
    g.alpha_composite(p.reference(p.ref_of(gi), lay['region'], lay['S'], cw, ch), (x, y))
    g.convert('RGB').save(p.work / f'g{gi}_in.png')
    (p.work / f'g{gi}_lay.json').write_text(json.dumps(lay))
    (p.work / f'g{gi}_prompt.txt').write_text(RETOUCH.format(name=p.c['name'], accents=ACCENTS[p.key], extra=EXTRA_LINE.get((p.key, gi), '')))


FIX_PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout.

in.png is a finished sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is the approved design. Make ONE correction and keep everything else EXACTLY as it is (poses, faces, accessories, colours, outlines, positions, sizes):
{todo}

Same rendering as the rest: soft gradients, gloss, thick smooth dark outline, crisp shapes. Nothing crosses from one cell into another. No part of the figures or effects uses magenta. No grain, no blur, no specks, no text, no shadow on the ground.
"""


def cmd_fix(jobs):
    """<khoá>:<lưới>[:lượt]…: sửa lượt trước theo FIX / FIX3 / FIX4 (ô 1 thay bằng mẫu hiện dùng) -> run_g<lưới>_r<lượt>."""
    def one(job):
        key, gi, t = (job.split(':') + ['2'])[:3]
        gi, t = int(gi), int(t)
        p = Pet(key)
        run = p.work / f'run_g{gi}_r{t}'
        if (run / 'out.png').exists():
            return job, True
        lay = json.loads((p.work / f'g{gi}_lay.json').read_text())
        W = lay['size'][0]
        g = Image.open(p.work / f'run_g{gi}_r{t - 1}' / 'out.png').convert('RGB').resize((W, W), Image.LANCZOS).convert('RGBA')
        x, y, cw, ch = lay['cells'][0]
        g.paste((255, 0, 255, 255), (0, 0, x + cw + GAP // 2, y + ch + GAP // 2))
        g.alpha_composite(p.reference(p.ref_of(gi), lay['region'], lay['S'], cw, ch), (x, y))
        src, txt = p.work / f'g{gi}_fix.png', p.work / f'g{gi}_fix.txt'
        g.convert('RGB').save(src)
        txt.write_text(FIX_PROMPT.format(name=p.c['name'], todo={2: FIX, 3: FIX3, 4: FIX4}[t][key, gi]))
        subprocess.run(['./codex_run.sh', str(run), str(src), str(txt), 'in.png'], cwd=N.HERE, capture_output=True)
        return job, (run / 'out.png').exists()
    with ThreadPoolExecutor(JOBS) as ex:
        for j, ok in ex.map(one, jobs):
            print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)


def cmd_grids(key):
    p = Pet(key)
    for gi, keys in enumerate(GROUPS):
        old = p.art / 'anim' / f"run_g{gi}_r{OLD_RUN.get(key, {}).get(gi, 1)}" / 'out.png'
        if old.exists():
            retouch(p, gi, old)
            continue
        ref, rgn = p.ref_of(gi), p.region(gi, keys)
        S = (SIDE - 3 * GAP) / (2 * (rgn[2] - rgn[0]))
        cw = ch = round((rgn[2] - rgn[0]) * S)
        W = 2 * cw + 3 * GAP
        g = Image.new('RGBA', (W, W), (255, 0, 255, 255))
        cells = []
        for c in range(4):
            x, y = GAP + (c % 2) * (cw + GAP), GAP + (c // 2) * (ch + GAP)
            cells.append([x, y, cw, ch])
            if c == 0 or (c - 1 < len(keys) and p.fr[keys[c - 1]][0] == 'self'):
                g.alpha_composite(p.reference(ref, rgn, S, cw, ch), (x, y))
            elif c - 1 < len(keys):
                g.alpha_composite(p.draft(keys[c - 1]).crop(rgn).resize((cw, ch), Image.LANCZOS), (x, y))
        g.convert('RGB').save(p.work / f'g{gi}_in.png')
        json.dump({'size': [W, W], 'cells': cells, 'keys': keys, 'region': list(rgn), 'S': S}, open(p.work / f'g{gi}_lay.json', 'w'))
        lines = [f'{c + 2}. {p.fr[k][1][0].upper() + p.fr[k][1][1:]}.' for c, k in enumerate(keys)]
        lines += [f'{c + 2}. Empty: plain magenta.' for c in range(len(keys), 3)]
        (p.work / f'g{gi}_prompt.txt').write_text(PROMPT.format(name=p.c['name'], parts=p.c['parts'] + ', and also: ' + ACCENTS[key], cells='\n'.join(lines)))
    print(f'{key}: {len(GROUPS)} lưới, khung chung {p.size}, neo {p.anchor}, đứng {p.sbb}, {p.pd:.2f} điểm to / điểm tấm')


WALK = """Use the image generation tool in EDIT mode on in.png, with ref.png as the design reference (both in the current directory), and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

in.png shows a chibi game pet standing on four legs on a flat magenta #FF00FF background. ref.png shows THE SAME pet sitting, in its NEW APPROVED DESIGN with colour accents. Add exactly these accents to the pet of in.png: {accents}. Same colours, same shapes, same size relative to the head and same place as in ref.png. It holds nothing in its paws.

Keep EXACTLY the same pose, body, head, face, eyes, size, position and rendering as in in.png; nothing else changes. Clean thick smooth outline, soft gradients. The flat magenta background stays flat magenta; no part of the pet uses magenta itself. No text, no shadow, no sparkles.
"""


def cmd_walk(key):
    """Dáng bốn chân của thú ngồi, thêm điểm nhấn theo mẫu đã chọn -> r2/walk/pick.png."""
    w = AI / key / 'r2' / 'walk'
    run = w / 'run_1'
    run.mkdir(parents=True, exist_ok=True)
    (run / 'ref.png').write_bytes((AI / key / 'r1' / PETS[key]['v'] / 'draw' / 'out.png').read_bytes())
    (w / 'prompt.txt').write_text(WALK.format(accents=ACCENTS[key]))
    subprocess.run(['./codex_run.sh', str(run), str(AI / key / 'r1/walk/pick.png'), str(w / 'prompt.txt'), 'in.png'], cwd=N.HERE, capture_output=True)
    (w / 'pick.png').write_bytes((run / 'out.png').read_bytes())
    print(key, 'xong dáng bốn chân')


def run_job(job):
    a = job.split(':')
    key, gi, t = a[0], a[1], a[2] if len(a) > 2 else '1'
    w = AI / key / 'r2' / 'anim'
    run = w / f'run_g{gi}_r{t}'
    if not (run / 'out.png').exists():
        subprocess.run(['./codex_run.sh', str(run), str(w / f'g{gi}_in.png'), str(w / f'g{gi}_prompt.txt'), 'in.png'], cwd=N.HERE,
                       capture_output=True)
    return job, (run / 'out.png').exists()


def cut_big(p, png, lay):
    """Như kim5_anim.cut_big, màu viền riêng từng thú."""
    out = Image.open(png).convert('RGB')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) > 0.03:
        raise ValueError(f'{png}: Codex đổi tỉ lệ {out.size}')
    cells = lay['cells']
    xm = (cells[0][0] + cells[0][2] + cells[1][0]) / 2
    ym = (cells[0][1] + cells[0][3] + cells[2][1]) / 2
    rx0, ry0 = lay['region'][:2]
    kin = (lay['region'][2] - rx0) / cells[0][2]
    u, r, res = p.pd * kin / fx, T.RING, []
    for c, (x, y, _, _) in enumerate(cells):
        qx0, qx1 = (0, xm) if c % 2 == 0 else (xm, W)
        qy0, qy1 = (0, ym) if c // 2 == 0 else (ym, H)
        if c == 0:
            res.append(None)
            continue
        raw = out.crop((round(qx0 * fx), round(qy0 * fy), round(qx1 * fx), round(qy1 * fy)))
        part = K.keyed_big(raw)
        T.open_holes(raw, part)
        if v2.bbox(part, 160) is None:
            res.append(None)
            continue
        big = v2.down(part, (round(part.width * u), round(part.height * u)))
        big = K.big_ring(K.big_lines(big, T.LINE_V, T.LINE_GROW), r, p.ring)
        small = v2.down(big, (round(big.width / p.pd), round(big.height / p.pd)))
        cv = Image.new('RGBA', p.size, (0, 0, 0, 0))
        X, Y = round(rx0 + (qx0 - x) * kin - 2 * r / p.pd), round(ry0 + (qy0 - y) * kin - 2 * r / p.pd)
        cx, cy = max(0, -X), max(0, -Y)
        cv.alpha_composite(small.crop((cx, cy, min(small.width, p.size[0] - X), min(small.height, p.size[1] - Y))), (X + cx, Y + cy))
        A.clean_edge(cv)
        res.append(cv)
    return res


def blink(stand, img, zone):
    """Chỉ đổi vùng mắt. Ngưỡng thấp hơn kim5_anim.lock_inside: mắt nằm trong mảng lông sẫm (Gấu Trúc) lệch màu ít, ngưỡng cũ để sót mắt mở."""
    zm = Image.new('L', stand.size, 0)
    ImageDraw.Draw(zm).rectangle(zone, fill=255)
    off = A.align(img, stand, zm)
    moved = A.shift(img, *off)
    r, g, b, _ = ImageChops.difference(moved, stand).split()
    ch = ImageChops.lighter(ImageChops.lighter(r, g), b).point(lambda v: 255 if v > 24 else 0)
    ch = ch.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MaxFilter(9))
    inner = stand.getchannel('A').point(lambda v: 255 if v > 200 else 0).filter(ImageFilter.MinFilter(3))
    mask = ImageChops.multiply(ImageChops.multiply(ch, zm), inner).filter(ImageFilter.GaussianBlur(1))
    return Image.composite(moved, stand, mask), off


def finish(p, k, img, built):
    log = []                    # Codex giữ màu sát dáng đứng; v3.match_bands làm xỉn tim, đồ ăn nên không dùng
    opt = p.fr[k][2]
    how = 'lock' if 'lock' in opt else 'onto' if 'onto' in opt else None
    if how:
        base_k, z = opt[how]
        base = p.stand if base_k == 'stand' else built[base_k]
        b = v2.bbox(base, 128)
        w, h = b[2] - b[0], b[3] - b[1]
        zone = (round(b[0] + z[0] * w), round(b[1] + z[1] * h), round(b[0] + z[2] * w), round(b[1] + z[3] * h))
        if k in ('b1', 'b2'):                              # chớp mắt: thân lấy y dáng đứng, không rung
            img, off = blink(base, img, zone)
        else:                                              # ghép từng phần để lại đường nối; tranh Codex đã khớp, chỉ dóng vị trí
            zm = Image.new('L', base.size, 0)
            ImageDraw.Draw(zm).rectangle(zone, fill=255)
            off = A.align(img, base, zm)
            img = A.shift(img, *off)
        log.append(f'{how} {base_k} dời {off}')
    elif opt.get('top'):
        img = A.shift(img, 0, v2.bbox(p.draft(k), 128)[1] - v2.bbox(img, 128)[1])
    else:
        img = A.shift(img, 0, p.sbb[3] - opt.get('air', 0) - M.body_bottom(img))
    if k in ('m2', 'm3'):       # đầu khớp m1, chỉ nhích như Hồ Ly (m2 sang phải 4 điểm): Codex vẽ lệch thêm vài điểm làm bước đi giật
        b = v2.bbox(built['m1'], 128)
        zm = Image.new('L', img.size, 0)
        ImageDraw.Draw(zm).rectangle((0, round(b[1] + 0.55 * (b[3] - b[1])), *img.size), fill=255)
        dx = A.align(img, built['m1'], zm)[0]
        img = A.shift(img, dx + (4 if k == 'm2' else 0), 0)
        log.append(f'bước đi dời {dx}')
    K.drop_specks(img)
    return img, '; '.join(log)


def cmd_build(key):
    p = Pet(key)
    fdir = p.work / 'frames'
    fdir.mkdir(exist_ok=True)
    built, log = {}, []
    for gi, keys in enumerate(GROUPS):
        lay = json.loads((p.work / f'g{gi}_lay.json').read_text())
        cache = {}
        for j, k in enumerate(keys):
            t = FIXED.get((key, gi), 1)
            png = p.work / f'run_g{gi}_r{t}' / 'out.png'
            if not png.exists():
                log.append(f'{k}: CHƯA CÓ ẢNH g{gi} lần {t}')
                continue
            if t not in cache:
                cache[t] = cut_big(p, png, lay)
            img = cache[t][1 + j]
            if img is None:
                log.append(f'{k}: ô trống')
                continue
            img, how = finish(p, k, img, built)
            built[k] = img
            img.save(fdir / f'{k}.png')
            log.append(f'{k:5} g{gi}: trùng dáng đứng {M.iou(p.stand, img):.3f}; {M.colour_check(p.stand, img)}; chấm rời {M.specks(img)}; {how}')
    if 'sl' in built:
        for k, img in zip(N.ZZ, N.zz_frames(built['sl'])):
            built[k] = img
    built[0] = p.stand
    (p.work / 'check.txt').write_text('\n'.join(log) + '\n')
    print(key, '\n' + '\n'.join(log))
    miss = [k for k in p.order if k not in built]
    board(p, built)
    if miss:
        print('THIẾU khung', miss)
        return
    ax, ay = p.anchor
    crops = [M.crop_new(built[k], ax, ay) for k in p.order]
    width = 2 * round(math.sqrt(sum(c[0].width * c[0].height for c in crops) * 1.3) / 2)
    width = max(width, max(c[0].width for c in crops))
    width += width % 2
    sheet, boxes = A.B.pack([c[0] for c in crops], width)
    if sheet.height % 2:
        sheet = sheet.crop((0, 0, sheet.width, sheet.height + 1))
    d = json.loads(json.dumps(p.fd))
    d['id'], d['size'] = p.id, [sheet.width // 2, sheet.height // 2]
    for f, (_, fax, fay), (bx, by, bw, bh) in zip(d['frames'], crops, boxes):
        f.update({'x': bx // 2, 'y': by // 2, 'w': bw // 2, 'h': bh // 2, 'ax': fax, 'ay': fay})
    p.out.mkdir(exist_ok=True)
    sheet.save(p.out / f'pet_{p.id}.png')
    (p.out / f'pet_{p.id}.pet.bytes').write_bytes(A.write_pet(d))
    (p.out / 'frame_keys.json').write_text(json.dumps(p.order))
    print(f'pet_{p.id}: tấm {sheet.size}, {len(d["frames"])} khung, {len(d["states"])} trạng thái')
    N.review(p, d, sheet)


def board(p, built):
    """Mọi khung ở ×2, có tên khung."""
    ks = [k for k in p.order if k in built]
    tiles = [built[k].crop(v2.bbox(built[k])) for k in ks]
    Z, cols = 2, 9
    cw, ch = max(t.width for t in tiles) * Z + 10, max(t.height for t in tiles) * Z + 24
    s = Image.new('RGBA', (cols * cw, (len(tiles) + cols - 1) // cols * ch), (128, 160, 140, 255))
    dr = ImageDraw.Draw(s)
    for i, (k, t) in enumerate(zip(ks, tiles)):
        x, y = i % cols * cw, i // cols * ch
        s.alpha_composite(t.resize((t.width * Z, t.height * Z), Image.NEAREST), (x + (cw - t.width * Z) // 2, y + ch - 4 - t.height * Z))
        dr.text((x + 4, y + 2), str(k), fill=(255, 255, 255, 255), font=N.FONT)
    s.convert('RGB').save(p.base / 'frames_x2.png', dpi=(144, 144))


def cmd_icon(key):
    """Icon túi dựng thẳng từ ảnh lớn đã duyệt như kim5_icon.py: viền và nét ở ảnh to, thu một lần, lên khung tím của thú cưng."""
    p = Pet(key)
    fig = K.big_lines(p.fig['stand'], T.LINE_V, T.LINE_GROW)
    BW, BH = ICON_BOX
    zoom, right, top = ICON_ZOOM.get(key, (1, 0, 0))
    k = min(BW / fig.width, BH / fig.height) * zoom
    fig = K.big_ring(fig, round(1.2 / k), p.ring)
    fig = fig.crop(v2.bbox(fig))
    k = min(BW / fig.width, BH / fig.height) * zoom
    small = v2.down(fig, (round(fig.width * k), round(fig.height * k)))
    layer = Image.new('RGBA', (96, 96), (0, 0, 0, 0))
    layer.paste(small, (right - small.width, top) if key in ICON_ZOOM else (48 - small.width // 2, 49 - small.height // 2))
    layer.putalpha(ImageChops.multiply(layer.getchannel('A'), Image.open(PI.D / 'clip.png').convert('L')))
    out = Image.open(PI.D / 'frame_empty.png').convert('RGBA')
    out.alpha_composite(layer)
    p.icon.mkdir(exist_ok=True)
    out.save(p.icon / 'icon.png')
    print(key, small.size)


if __name__ == '__main__':
    cmd, args = sys.argv[1], sys.argv[2:]
    if cmd == 'walk':
        with ThreadPoolExecutor(4) as ex:
            list(ex.map(cmd_walk, args))
    elif cmd == 'grids':
        for a in args:
            cmd_grids(a)
    elif cmd == 'run':
        with ThreadPoolExecutor(JOBS) as ex:
            for j, ok in ex.map(run_job, args):
                print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)
    elif cmd == 'build':
        for a in args:
            cmd_build(a)
    elif cmd == 'fix':
        cmd_fix(args)
    elif cmd == 'icon':
        for a in args:
            cmd_icon(a)
