#!/usr/bin/env python3
"""Thú mới 12/12, chỉ dáng đứng. Vòng 1: Kim Quy 9315 a/b/c (Thần Ưng, Phượng Hoàng bị bỏ: game đã có chim Linh Điểu;
bản nháp ở /Volumes/D/TEST/gear-art-drafts/pet-birds-1212). Vòng 2: Nghê 9316, Voi chiến 9317, Ngựa sắt Gióng 9318,
Hồ ly 9319 (mã tạm), mỗi con a/b, khuôn Chồn 9300.

Cách làm như Thần Long / Linh Điểu đã duyệt (v3.py, art-style "Sprite nhỏ"):
  1. Codex vẽ dáng đứng trên khung đứng của khuôn ×3 (ai/<khoá>/stand_in.png, pet_art.py stand): ai/<khoá>/<v>/prompt.txt
     -> ai/<khoá>/<v>/stand/stand_out.png
  2. Codex đồ lại sạch (giữ y hình, bỏ vân nhỏ): ai/<khoá>/trace_prompt.txt -> ai/<khoá>/<v>/trace/out.png
  3. v3.cel tô mảng (trung vị, MEDIANCUT n tông, mode) -> ai/<khoá>/<v>/master.png
  4. thu về cỡ khung (Lanczos premultiplied như v3), tô viền ngoài + sạch mép -> ai/<khoá>/<v>/stand_1x.png (điểm tấm ×2)

  prompts                          ghi prompt.txt từng bản + trace_prompt.txt
  final <khoá>/<v> [n] [keep]      bước 3–4 (n mặc định 32)
  boards                           bảng cỡ thật trên ảnh chụp điện thoại + tấm 1:1 các master
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import pet_art as A
import v2
import v3

HERE = Path(__file__).resolve().parent
AI = HERE / 'ai'
ROOT = HERE.parents[1]
STYLE = (ROOT / '.claude/skills/art-style/style_prompt.txt').read_text().strip()

STAND = """Use the image generation tool in EDIT mode on stand_in.png (in the current directory) and save the result as stand_out.png in the current directory (copy the generated file there without resizing or cropping it).

stand_in.png is one sprite of an old companion pet from a 2D chibi mobile game, on a flat magenta #FF00FF background. Use it ONLY for the silhouette size, the pose, the position and the facing; do NOT copy its rendering style or its design. Replace the subject with THE NEW PET described below:
- the same overall size, position and facing (turned to the RIGHT, three-quarter view); {pose}
- chibi proportions: a BIG round head, big shiny eyes (a dark iris with one big and one small white catchlight), a small body; cute, appealing and a little proud, a premium collectible pet;
- this pet is shown in the game only about {px} pixels wide, so it is built from FEW BIG, clearly separated shapes that still read at that size; the richness comes from big layered shapes (feather layers, shell plates, gold trim), NOT from tiny strokes, dots, scales or texture;
- one bold, smooth, continuous outline around the whole pet in a DARK SHADE OF THE LOCAL FILL COLOUR (never pure black, never grey), thinner inner lines;
- because the sprite is small, every colour is shaded with 2–3 crisp flat tones (base, shadow, one small highlight) instead of soft airbrush gradients; light from the top-left;
- nothing thin or loose sticking out of the silhouette, nothing hanging, no sparkles, particles or effects around the pet;
- no shadow, no ground, flat magenta #FF00FF everywhere outside the pet; do NOT use magenta or hot pink anywhere inside the pet (small soft pink cheeks are fine).

{style}

THE NEW PET: {desc}
"""

TRACE = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas size, the flat magenta #FF00FF background and the position and size of the pet.

in.png is the finished standing sprite of a pet for a 2D chibi mobile game, on a flat magenta #FF00FF background. Redraw it as THE SAME picture, a clean trace of it: exactly the same character design, the same silhouette, the same pose, the same size and position, the same colours, and EVERY part kept with the same shape and number ({parts}). Do NOT add, remove or restyle any part. Only clean up the rendering so it reads at a very small size:
- one bold, smooth, even, continuous outline around the whole pet in a dark shade of the local colour (never pure black), thinner inner lines of the same kind; no broken, doubled, wobbly or jagged lines;
- every colour area shaded with 2–3 crisp FLAT tones with clean sharp boundaries (cel shading) and one small white highlight per big shape; no airbrush, no soft blur;
- remove fine texture: no tiny feather strokes, no scale dots, no speckles, no grain, no noise, no sparkles or particles around the pet;
- flat magenta #FF00FF everywhere outside the pet, no shadow.
"""

WALK_POSE = ('standing on four short stubby legs exactly where the weasel stands, the same width and height, the body '
             'low and horizontal, the head on the RIGHT side looking at the viewer;')
# vòng 2: thêm cho lượt đồ lại của 4 con mới (nét mảnh vỡ thành chấm ở cỡ thật: bài học Phượng Hoàng vòng 1)
TRACE_EXTRA = ('- no thin hairlines anywhere: where two shapes meet, ONE clean outline separates them; thin gold edges become '
               'one even gold band; small marks become either a clear flat shape or nothing.\n')

TURTLE = ('Kim Quy, a baby golden SPIRIT TURTLE of the Ho Guom legend of Vietnam, as a cute chibi pet: a BIG round head '
          'with big shiny eyes, soft pink cheeks and a small happy smile, a big high round domed shell, four short '
          'stubby legs with small round toes, a tiny stub tail. The shell is built from a FEW BIG plates (one big '
          'central plate with a ring of about six plates around it) drawn as flat lighter and darker shapes, with a '
          'thick polished gold rim along its lower edge. ')
NGHE = ('Nghe, the Vietnamese GUARDIAN BEAST (a "nghe", the lion-dog that guards Vietnamese temples and village gates), as '
        'a cute chibi pet: a BIG round head with a broad smiling muzzle, big shiny eyes and small round ears, a sturdy '
        'little body on four short legs with round paws. Its mane, the tufts on its elbows and its tail are made of a FEW '
        'BIG CURLY LOCKS, each lock ONE clean flat shape ending in a round spiral curl, like the carved curls of a temple '
        'nghe (NOT fur strands, NO hair strokes). ')
VOI = ('Voi Chien, a baby WAR ELEPHANT of the Hai Ba Trung legend of Vietnam, as a cute chibi pet: a BIG round head with '
       'big round ears, big shiny eyes, a SHORT trunk curled UP in front of the face (not hanging down), two tiny ivory '
       'tusks, a round little body on four thick short legs with round toenails, a tiny tail. On its back lies a small '
       'ceremonial SADDLE CLOTH: a fitted blanket lying flat on the back with a gold border band (no tassels, nothing '
       'hanging); a small gold plate on the forehead. ')
NGUA = ('Ngua Sat Giong, the IRON HORSE of Saint Giong (Thanh Giong) of Vietnamese legend, as a cute chibi pet foal: a '
        'BIG head with big shiny eyes and a brave little smile, a short sturdy body on four short legs with round hooves, '
        'standing proudly. Its body looks like polished metal: smooth big flat-shaded areas with one bright highlight, no '
        'scratches, no rivets. Its MANE and its TAIL are FIRE: a few big clean flame tongues (three or four flames along '
        'the mane, three flames in the tail), each one flat orange-to-yellow shape with a dark-red outline, attached '
        'firmly to the neck and the rump (not floating, no sparks). A small gold plate on the forehead. ')
FOX = ('Ho Ly, a FOX SPIRIT of Vietnamese folk myth, as a cute chibi pet fox: a BIG round head with big pointed ears, big '
       'shiny eyes and a sly happy smile, a small slim body on four short legs. It has {n} big FLUFFY TAILS fanned out '
       'upward behind its body; each tail is ONE clean, smooth, plump flat shape with a lighter tip (NOT a mass of fur '
       'strands, NO hair strokes), the tails overlapping neatly like a fan. ')

VARIANTS = {
    'kim_quy': {
        'a': TURTLE + ('Main colour: the shell is a rich JADE GREEN dome (darker green plates around, a lighter green central '
                       'plate) with thin gold seams, a thick gold rim, and on the central plate a simple gold bronze-drum sun '
                       '(a small star inside one ring). The head, legs and tail are warm cream-gold skin.'),
        'b': TURTLE + ('Main colour: the shell is a polished rich GOLD dome (warm gold plates shaded amber-orange, dark-bronze '
                       'seams) with a JADE-GREEN rim instead of the gold rim. The head, legs and tail are jade-teal green skin '
                       'with a cream chin. On top of the head sits a small gold crown ornament holding one round glowing '
                       'white-jade pearl (kept small and inside the silhouette).'),
        'c': TURTLE + ('Main colour: the shell is a deep TEAL-JADE (blue-green) dome with a thick gold rim; on top of the shell '
                       'lies a small gold SWORD drawn flat on the shell as a gold inlay (a simple straight blade with a small '
                       'cross-guard, fully INSIDE the shell outline, nothing sticking out), and the rim plates carry a simple '
                       'gold cloud-scroll motif. The head, legs and tail are pale gold-cream skin; a calm, wise, smiling face.'),
    },
    'nghe': {
        'a': NGHE + ('Main colour: a rich royal BLUE body (like blue-glazed temple ceramic); every curly lock of the mane, '
                     'the elbow tufts and the tail is polished GOLD; a cream muzzle and belly; a small round gold pearl '
                     'ornament on the forehead.'),
        'b': NGHE + ('Main colour: a rich VERMILION-RED lacquer body (temple red lacquer); every curly lock of the mane, the '
                     'elbow tufts and the tail is polished GOLD gilding; a cream-gold muzzle and belly; a small round '
                     'JADE-GREEN pearl ornament on the forehead.'),
    },
    'voi': {
        'a': VOI + ('Main colour: the skin is a saturated SLATE-BLUE (a blue-grey); the saddle cloth is rich CRIMSON with a '
                    'gold border band and a gold bronze-drum sun (a small star inside one ring) in its middle; a gold '
                    'forehead plate.'),
        'b': VOI + ('A royal white elephant: the skin is a warm light ivory-grey; the saddle cloth is rich ROYAL PURPLE (a '
                    'blue-violet, not pink) with a gold border band and a gold cloud-scroll in its middle; a gold forehead '
                    'plate with one small red gem.'),
    },
    'ngua_giong': {
        'a': NGUA + ('Main colour: deep warm BRONZE metal (dark copper-bronze with bright copper highlights); the flames are '
                     'bright orange and yellow; gold forehead plate.'),
        'b': NGUA + ('Main colour: dark STEEL-BLUE iron (blued iron with light-blue highlights) with a gold chest plate and '
                     'gold-edged hooves; the flames are bright orange-red and yellow.'),
    },
    'ho_ly': {
        'a': FOX.format(n='THREE') + ('Main colour: vivid saturated ORANGE fur with a cream-white chest, muzzle and tail '
                                      'tips; a small gold flame-shaped mark on the forehead and one thin gold band around '
                                      'the base of each tail.'),
        'b': FOX.format(n='FIVE') + ('Main colour: deep VIOLET-INDIGO fur (a blue-violet, not pink) with a pale-lavender '
                                     'chest, muzzle and tail tips; a small gold crescent-moon mark on the forehead and one '
                                     'thin gold band around the base of each tail.'),
    },
}
PARTS = {
    'kim_quy': 'the head, the eyes, the shell and every shell plate, the shell rim, the emblem on the shell or the head, the four legs and toes, the tail',
    'nghe': 'the head, the muzzle, the eyes and the ears, every curly lock of the mane, the elbow tufts and the tail, the forehead ornament, the four legs and paws',
    'voi': 'the head, the ears, the eyes, the curled trunk and the tusks, the saddle cloth with its border and emblem, the forehead plate, the four legs and toenails, the tail',
    'ngua_giong': 'the head, the eyes and the ears, every flame of the mane and of the tail, the metal body, the gold plates, the four legs and hooves',
    'ho_ly': 'the head, the eyes and the ears, every tail (the same number of tails), the forehead mark, the gold tail bands, the four legs and paws',
}
PX = {k: 110 for k in VARIANTS}
NEW = ['nghe', 'voi', 'ngua_giong', 'ho_ly']


def cmd_prompts():
    """Ghi prompt còn thiếu (prompt đã chạy giữ nguyên)."""
    for key, vs in VARIANTS.items():
        tp = AI / key / 'trace_prompt.txt'
        if not tp.exists():
            t = TRACE.format(parts=PARTS[key])
            tp.write_text(t.replace('- flat magenta', TRACE_EXTRA + '- flat magenta') if key in NEW else t)
        for v, desc in vs.items():
            (AI / key / v).mkdir(parents=True, exist_ok=True)
            pp = AI / key / v / 'prompt.txt'
            if not pp.exists():
                pp.write_text(STAND.format(pose=WALK_POSE, px=PX[key], style=STYLE, desc=desc))
    print('ok')


def figure_cell(key, img):
    """Ô dáng đứng của stand_lay trong ảnh Codex (đã bỏ nền), fx điểm Codex cho một điểm khung."""
    lay = json.load(open(AI / key / 'stand_lay.json'))
    fx = img.width / lay['size'][0]
    fy = img.height / lay['size'][1]
    x, y, cw, ch = lay['cells'][0]['cell']
    part = A.P.key(img.convert('RGBA').crop((round(x * fx), round(y * fy), round((x + cw) * fx), round((y + ch) * fy))),
                   edges_only=True)
    A.B.fill_holes(part, int(6 * fx * fx), int(40 * fx * fx))
    return part, (cw, ch), fx, fy


# cỡ khung đứng đích (điểm tấm ×2), như Thần Long 9311 khung 0 (108×80); thú mới vòng 2 cho cao hơn chút (tai, đuôi, lửa)
TARGET = {'kim_quy': (110, 84), **{k: (112, 96) for k in NEW}}


def cmd_final(kv, n=32, keep=None):
    key, v = kv.split('/')
    s = A.spec(key)                      # đặt INK_V, INK_PX… như các thú khác
    d = AI / key / v
    src = d / 'trace' / 'out.png'
    if not src.exists():
        src = d / 'stand' / 'stand_out.png'
    m = v3.cel(Image.open(src), n, keep)
    m.save(d / 'master.png')
    part, (cw, ch), fx, fy = figure_cell(key, m)
    bb = v2.bbox(part, 128)
    fig = part.crop(bb)
    tw, th = TARGET[key]
    k = min(tw / fig.width, th / fig.height)
    small = v2.down(fig, (round(fig.width * k), round(fig.height * k)))
    pad = Image.new('RGBA', (small.width + 8, small.height + 8), (0, 0, 0, 0))
    pad.alpha_composite(small, (4, 4))
    inner, A.INK_INNER[0] = A.INK_INNER[0], False
    try:
        A.ink(pad)
    finally:
        A.INK_INNER[0] = inner
    A.clean_edge(pad)
    pad = pad.crop(v2.bbox(pad))
    pad.save(d / 'stand_1x.png')
    print(f'{kv}: nguồn {src.relative_to(d)}, Codex {fx:.2f}×{fy:.2f} điểm/điểm khung, hình {fig.size} -> {pad.size} '
          f'(×{k:.3f}, {fig.width / pad.width:.1f} điểm Codex/điểm tấm)')




# ---------- bảng ----------
PW = ROOT / 'games/Assets/GameAssets/pets-wings'
SHOT = ROOT / 'captures/arena-2026-12-05/p79.png'
GROUND = 663         # chân nhân vật và Slime trong p79 (đo 12/12)
PHONE = 1.0          # vòng 2: Slime thật trong p79 đo ~1,0 điểm màn hình cho 1 điểm tấm (vòng 1 dùng 0,9)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 22)
SMALL = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 18)
NAMES = {'kim_quy': 'Kim Quy 9315', 'nghe': 'Nghe 9316', 'voi': 'Voi chien 9317', 'ngua_giong': 'Ngua sat Giong 9318',
         'ho_ly': 'Ho ly 9319'}
REFS = [(9300, 'Chon 9300', 'goc', False), (9310, 'Linh Dieu 9310', None, True), (9311, 'Than Long 9311', None, False)]
# bản tốt nhất mỗi con cho bảng gộp (chọn sau khi xem bảng từng con)
BEST = {'nghe': 'a', 'voi': 'a', 'ngua_giong': 'b', 'ho_ly': 'b'}


def frame0(n):
    d = json.loads((PW / f'pet_{n}.pet.bytes').read_text())
    im = Image.open(PW / f'pet_{n}.png').convert('RGBA')
    f = d['frames'][d['states']['stand0']['frames'][0]]
    return im.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2))


def phone(img):
    if PHONE == 1.0:
        return img
    return img.convert('RGBa').resize((round(img.width * PHONE), round(img.height * PHONE)), Image.LANCZOS).convert('RGBA')


def label(dr, cx, y, text, font=FONT, fill=(255, 255, 255)):
    w = dr.textlength(text, font=font)
    dr.text((cx - w / 2, y), text, font=font, fill=fill, stroke_width=3, stroke_fill=(20, 10, 0))


def place(bg, dr, img, cx, fly, text, sub=None):
    p = phone(img)
    bottom = GROUND - (14 if fly else 0)          # thú bay: neo ở chân chủ − 20 đv, đáy hình ~ 7 đv trên đất
    bg.alpha_composite(p, (round(cx - p.width / 2), bottom - p.height))
    label(dr, cx, bottom - p.height - 30 - (22 if sub else 0), text)
    if sub:
        label(dr, cx, bottom - p.height - 30, sub, SMALL, (255, 230, 140))


def stand1x(key, v):
    p = AI / key / v / 'stand_1x.png'
    return Image.open(p).convert('RGBA') if p.exists() else None


def note(dr, text):
    label(dr, 1200, 960, text)


def cmd_boards():
    out = AI / 'stand3'
    out.mkdir(exist_ok=True)
    for key in VARIANTS:
        bg = Image.open(SHOT).convert('RGBA')
        dr = ImageDraw.Draw(bg)
        for x, (n, t, sub, fly) in zip([720, 870, 1030], REFS):
            place(bg, dr, frame0(n), x, fly, t, sub)
        vs = list(VARIANTS[key])
        xs = [1480, 1640, 1800] if len(vs) == 3 else [1500, 1690]
        for x, v in zip(xs, vs):
            im = stand1x(key, v)
            if im:
                place(bg, dr, im, x, False, v.upper(), NAMES[key].rsplit(' ', 1)[0])
        note(dr, f'{NAMES[key]}  -  ' + ' / '.join(v.upper() for v in vs) +
             f'  at real phone size (1 sheet px = {PHONE:g} screen px), next to the hero and Chon / Linh Dieu / Than Long')
        bg.convert('RGB').save(out / f'board_{key}.png', dpi=(144, 144))
    # bảng gộp: bản tốt nhất mỗi con mới + Kim Quy a/b/c, một hàng cạnh nhân vật và các thú đã có
    bg = Image.open(SHOT).convert('RGBA')
    dr = ImageDraw.Draw(bg)
    for x, (n, t, sub, fly) in zip([720, 860, 1010], REFS):
        place(bg, dr, frame0(n), x, fly, t, sub)
    row = [(k, BEST[k]) for k in NEW] + [('kim_quy', v) for v in 'abc']
    short = {'nghe': 'Nghe', 'voi': 'Voi', 'ngua_giong': 'Ngua Giong', 'ho_ly': 'Ho ly', 'kim_quy': 'Kim Quy'}
    for i, (k, v) in enumerate(row):
        im = stand1x(k, v)
        if im:
            cx = 1470 + i * 132
            bg.alpha_composite(im, (round(cx - im.width / 2), GROUND - im.height))
            y = GROUND - im.height - 26 - (22 if i % 2 else 0)     # nhãn so le cho khỏi chồng
            label(dr, cx, y, f'{short[k]} {v.upper()}', SMALL)
    note(dr, f'New pets (best variant) + Kim Quy A/B/C at real phone size (1 sheet px = {PHONE:g} screen px)')
    bg.convert('RGB').save(out / 'board_all.png', dpi=(144, 144))
    # tấm 1:1 các master của 4 con mới (vùng hình, không phóng)
    tiles = []
    for key in NEW:
        for v in VARIANTS[key]:
            p = AI / key / v / 'master.png'
            if not p.exists():
                continue
            m = Image.open(p).convert('RGB')
            part = A.P.key(m.convert('RGBA'), edges_only=True)
            bb = v2.bbox(part, 128)
            bb = (max(0, bb[0] - 20), max(0, bb[1] - 20), min(m.width, bb[2] + 20), min(m.height, bb[3] + 20))
            tiles.append((f'{NAMES[key]} {v.upper()}', m.crop(bb)))
    if tiles:
        cols = 2
        cw = max(t.width for _, t in tiles)
        ch = max(t.height for _, t in tiles) + 34
        rows = (len(tiles) + cols - 1) // cols
        sheet = Image.new('RGB', (cols * cw, rows * ch), (255, 0, 255))
        sd = ImageDraw.Draw(sheet)
        for i, (t, im) in enumerate(tiles):
            x, y = (i % cols) * cw, (i // cols) * ch
            sheet.paste(im, (x + (cw - im.width) // 2, y + 34))
            label(sd, x + cw // 2, y + 4, t)
        sheet.save(out / 'masters_1to1.png', dpi=(144, 144))
    # tự kiểm: các stand_1x ×3 NEAREST trên nền xám (không đưa chủ game)
    ims = [(f'{k} {v}', stand1x(k, v)) for k in NEW for v in VARIANTS[k] if stand1x(k, v)]
    if ims:
        Z = 3
        cw = max(i.width for _, i in ims) * Z + 20
        ch = max(i.height for _, i in ims) * Z + 40
        z = Image.new('RGBA', (4 * cw, ((len(ims) + 3) // 4) * ch), (128, 128, 128, 255))
        zd = ImageDraw.Draw(z)
        for i, (t, im) in enumerate(ims):
            x, y = (i % 4) * cw, (i // 4) * ch
            z.alpha_composite(im.resize((im.width * Z, im.height * Z), Image.NEAREST), (x + 10, y + 34))
            label(zd, x + cw // 2, y + 4, t)
        z.convert('RGB').save(out / 'check_zoom3.png')
    print('đã ghi', out)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'prompts':
        cmd_prompts()
    elif cmd == 'final':
        cmd_final(sys.argv[2], *(int(a) for a in sys.argv[3:]))
    elif cmd == 'boards':
        cmd_boards()
