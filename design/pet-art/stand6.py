#!/usr/bin/env python3
"""Vòng 6 (12/12): vòng 5 "ít nét quá", vòng 4 "vụn màu". Bộ chỉnh mức nét L1/L2/L3 cho Hồ ly 9319 và Ngựa sắt Gióng
9318: giữ cách tô của vòng 5 (chuyển mềm, bóng, má hồng, ít màu, không gom tông), thêm nét trong rõ như Chồn 9300 (lông
tơ nét ngắn sẫm, tai trong, râu, ngón chân, mí + mi mắt, viền ngoài DÀY như Chồn 4 px).

  1. in.png = bản vòng 5 của con đó (dáng B vòng 2, cách tô đúng, màu đúng); ref.png = Chồn lớn (×8) + Dơi (×5):
     Codex thêm nét theo mức -> ai/<khoá>/r6/<v>/draw/out.png
  2. như stand5.final, viền ngoài 4–5 px (Chồn đo 4 px, vòng 5 ra 3 px) -> ai/<khoá>/r6/<v>/stand_1x.png

  inputs | final <khoá>/<v> | boards
"""
import sys

from PIL import Image, ImageDraw

import pet_art as A
import stand3 as S
import stand5 as F
import v2

AI = S.AI
KEYS = ['ho_ly', 'ngua_giong']

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory), with ref.png as a second reference image, and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

in.png is a pet of a 2D chibi mobile RPG on a flat magenta #FF00FF background. Its rendering is RIGHT and must be kept: the same character, pose, facing, size and position on the canvas, the same few colours, the same SMOOTH soft gradient shading (darker below, lighter on top), the same glossy white highlights and the pink blush. Do NOT flatten or posterise the colours, do NOT add new colours.

What is wrong: it has too FEW LINES and too little drawn detail; it looks plain. ref.png shows the ORIGINAL pets of the game (a brown weasel, big, and a bat). Add LINE WORK and drawn detail exactly in the way the weasel is drawn:
- a THICK, smooth dark outline around the whole pet, as thick as the weasel's dark-brown outline (clearly thicker than now), in a dark shade of the body colour, never pure black;
- crisp dark INNER STROKES: short tapered strokes that draw fur tufts and the edges of overlapping parts, like the weasel's cheek, chest, ear, back and tail tufts; inner strokes are bold enough to still read when the picture is shrunk to about 110 pixels wide (no hairlines, no scratchy texture, no noise);
- {level}
- nothing thin or loose sticking out of the silhouette, nothing hanging, no sparkles or effects, no gems, no rainbow colours;
- flat magenta #FF00FF everywhere outside the pet, no shadow, no ground.

THE PET: {desc}
"""

FOX = 'Ho Ly, a chibi fox spirit with {tails} tails, as in in.png.'
LEVEL = {
    'ho_ly': {
        1: ('DETAIL LEVEL 1, the same amount of detail as the weasel: a jagged fur edge where the cream chest ruff meets the '
            'body colour, an inner-ear shape, a few short fur-tuft strokes on the cheeks, the chest and the tails, three '
            'whiskers on the muzzle, toe lines on the paws, eyes with a clear upper eyelid line and two or three lashes, '
            'an expressive sly smile with character.'),
        2: ('DETAIL LEVEL 2, a bit more than the weasel: everything of the weasel (jagged cream ruff edge, inner ears '
            'with a fur tuft, whiskers, toe lines, eyelids and lashes, fur-tuft strokes on cheeks, chest and back) plus '
            'each tail split into two or three big fur locks by bold inner strokes, a fluffy tuft on the top of the head '
            'and a fur tuft at each elbow; a sly confident expression with character.'),
        3: ('DETAIL LEVEL 3, rich but clean: everything of level 2, plus every tail drawn as layered fur locks (three or '
            'four big locks each, separated by bold inner strokes) with a jagged cream tip, the chest ruff drawn as '
            'layered fluffy locks, the gold moon mark on the forehead decorated with a small simple curl on each side '
            '(gold only), fur-tuft strokes along the back and the legs; a lively sly expression. Every detail is a bold '
            'clear shape or stroke, never fine texture.'),
    },
    'ngua_giong': {
        1: ('DETAIL LEVEL 1, the same amount of detail as the weasel: each flame of the mane and the tail has one inner '
            'flame line, a clear jaw and cheek line, an inner-ear shape, nostrils, eyes with a clear upper eyelid line '
            'and lashes, a line at each knee and where the hooves begin, a shaped forelock; a brave determined '
            'expression with character.'),
        2: ('DETAIL LEVEL 2, a bit more than the weasel: everything of level 1 plus the mane and the tail drawn as '
            'layered flame tongues (each with one or two inner flame lines and a yellow core), one or two simple '
            'engraved lines on the gold forehead plate, a seam line where the steel plates of the neck and the body '
            'meet, hooves with a gold band; a brave proud expression.'),
        3: ('DETAIL LEVEL 3, rich but clean: everything of level 2, plus layered flame tongues with two inner flame lines '
            'each, the gold plate with a simple engraved curl pattern, the steel body with clear plate seams and a few '
            'round rivet heads at the shoulder and hip joints, bright steel highlights along the edges, a shaped mane '
            'base, hooves with a gold band; a heroic proud expression. Every detail is a bold clear shape or stroke, '
            'never fine texture.'),
    },
}
# bản: (bản vòng 5 làm in.png, mức, nhãn)
VARIANTS = {
    'ho_ly': {'l1': ('b', 1, 'L1 orange'), 'l2': ('b', 2, 'L2 orange'), 'l3': ('a', 3, 'L3 violet'),
              'l3o': ('b', 3, 'L3 orange')},
    'ngua_giong': {'l1': ('a', 1, 'L1'), 'l2': ('a', 2, 'L2'), 'l3': ('a', 3, 'L3')},
}
DESC = {'ho_ly': {'a': FOX.format(tails='five'), 'b': FOX.format(tails='three')},
        'ngua_giong': {'a': 'Ngua Sat Giong, the chibi iron horse of Saint Giong with a fire mane and tail and a gold '
                            'forehead plate, as in in.png.'}}


def d(key, v=''):
    return AI / key / 'r6' / v if v else AI / key / 'r6'


def ref_sheet():
    chon = S.frame0(9300)
    bat = S.frame0(9301)
    ims = [chon.convert('RGBa').resize((chon.width * 8, chon.height * 8), Image.LANCZOS).convert('RGBA'),
           bat.convert('RGBa').resize((bat.width * 5, bat.height * 5), Image.LANCZOS).convert('RGBA')]
    W = sum(i.width for i in ims) + 180
    H = max(i.height for i in ims) + 120
    o = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    x = 60
    for i in ims:
        o.alpha_composite(i, (x, H - 60 - i.height))
        x += i.width + 60
    return o.convert('RGB')


def cmd_inputs():
    ref = ref_sheet()
    for key, vs in VARIANTS.items():
        d(key).mkdir(parents=True, exist_ok=True)
        ref.save(d(key) / 'ref.png')
        for v, (src, lv, _) in vs.items():
            w = d(key, v)
            w.mkdir(exist_ok=True)
            Image.open(F.d(key, src) / 'draw' / 'out.png').convert('RGB').save(w / 'in.png')
            (w / 'prompt.txt').write_text(PROMPT.format(level=LEVEL[key][lv], desc=DESC[key][src]))
    print('ok', ref.size)


def cmd_final(kv):
    key, v = kv.split('/')
    w = d(key, v)
    out = Image.open(w / 'draw' / 'out.png').convert('RGBA')
    part = A.P.key(out, edges_only=True)
    A.B.fill_holes(part, 60, 400)
    part.putalpha(part.getchannel('A').point(lambda x: 0 if x < 60 else x))
    part = A.main_part(part)
    fig = part.crop(v2.bbox(part, 128))
    A.spec(key)
    tw, th = S.TARGET[key]
    k = min(tw / fig.width, th / fig.height)
    small = v2.down(fig, (round(fig.width * k), round(fig.height * k)))
    pad = Image.new('RGBA', (small.width + 10, small.height + 10), (0, 0, 0, 0))
    pad.alpha_composite(small, (5, 5))
    inner, A.INK_INNER[0] = A.INK_INNER[0], False
    px, A.INK_PX = A.INK_PX, (4, 5)          # viền dày như Chồn (đo 4 px)
    try:
        A.ink(pad)
    finally:
        A.INK_INNER[0] = inner
        A.INK_PX = px
    A.clean_edge(pad)
    pad = pad.crop(v2.bbox(pad))
    pad.save(w / 'stand_1x.png')
    print(f'{kv}: Codex {out.size}, hình {fig.size} -> {pad.size}; {A.ink_line(v, pad)}')


def s1(key, v):
    p = d(key, v) / 'stand_1x.png'
    return Image.open(p).convert('RGBA') if p.exists() else None


def cmd_boards():
    out = AI / 'stand3' / 'r6'
    out.mkdir(exist_ok=True)
    chon, slime = S.frame0(9300), S.frame0(9302)
    for key, vs in VARIANTS.items():
        bg = Image.open(S.SHOT).convert('RGBA')
        dr = ImageDraw.Draw(bg)
        S.place(bg, dr, chon, 740, False, 'Chon 9300')
        S.place(bg, dr, F.s1(key, 'b' if key == 'ho_ly' else 'a'), 880, False, 'R5', 'too plain')
        S.place(bg, dr, F.s1(key, 'a') if key == 'ho_ly' else slime, 1010, False, 'R5' if key == 'ho_ly' else 'Slime')
        xs = [1430, 1590, 1750, 1910] if len(vs) == 4 else [1450, 1630, 1810]
        for x, (v, (_, _, lab)) in zip(xs, vs.items()):
            im = s1(key, v)
            if im:
                S.place(bg, dr, im, x, False, lab.split()[0], ' '.join(lab.split()[1:]) or None)
        S.place(bg, dr, chon, 2100, False, 'Chon')
        S.note(dr, f'{S.NAMES[key]}  round 6  -  detail levels L1 (= Chon) / L2 / L3 vs R5 and Chon, real phone size '
                   f'(1 sheet px = {S.PHONE:g} screen px)')
        bg.convert('RGB').save(out / f'board_{key}.png', dpi=(144, 144))
    rows = []
    for key, vs in VARIANTS.items():
        row = [('Chon 9300', chon)]
        row += [('R5 ' + v.upper(), F.s1(key, v)) for v in (('b', 'a') if key == 'ho_ly' else ('a',))]
        row += [(lab, s1(key, v)) for v, (_, _, lab) in vs.items() if s1(key, v)]
        rows.append((key, row))
    Z = 3
    cw = max(i.width for _, r in rows for _, i in r) * Z + 24
    ch = max(i.height for _, r in rows for _, i in r) * Z + 44
    z = Image.new('RGBA', (max(len(r) for _, r in rows) * cw, len(rows) * ch), (128, 128, 128, 255))
    zd = ImageDraw.Draw(z)
    for ri, (key, row) in enumerate(rows):
        for ci, (t, im) in enumerate(row):
            x, y = ci * cw, ri * ch
            z.alpha_composite(im.resize((im.width * Z, im.height * Z), Image.NEAREST), (x + 12, y + ch - 6 - im.height * Z))
            S.label(zd, x + cw // 2, y + 4, t if t.startswith('Chon') else f'{S.NAMES[key].rsplit(" ", 1)[0]} {t}')
    z.convert('RGB').save(out / 'zoom3_vs_chon.png', dpi=(144, 144))
    # 1:1 (không phóng) để xem nét còn đọc được ở cỡ thật
    ims = [chon] + [i for _, r in rows for _, i in r[1:]]
    o = Image.new('RGBA', (sum(i.width + 12 for i in ims) + 12, max(i.height for i in ims) + 24), (128, 128, 128, 255))
    x = 12
    for i in ims:
        o.alpha_composite(i, (x, o.height - 12 - i.height))
        x += i.width + 12
    o.convert('RGB').save(out / 'all_1to1.png', dpi=(144, 144))
    print('đã ghi', out)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'inputs':
        cmd_inputs()
    elif cmd == 'final':
        cmd_final(sys.argv[2])
    elif cmd == 'boards':
        cmd_boards()
