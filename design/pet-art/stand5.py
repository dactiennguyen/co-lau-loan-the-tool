#!/usr/bin/env python3
"""Vòng 5 (12/12): chủ game chê vòng 4 (vụn màu ở cỡ thật, tô bệt nhìn AI, không hợp thú gốc). Hồ ly 9319 và Ngựa sắt
Gióng 9318 vẽ lại theo đúng cách vẽ của thú GỐC (Chồn 9300, Slime 9302, Dơi 9301): 1–2 màu chính + kem/trắng, mảng to,
gần như không chi tiết nhỏ, tô chuyển mềm trong từng mảng (tối dưới sáng trên) + 1–2 vệt bóng trắng, má hồng, viền dày
mượt màu tối của màu thân. KHÔNG v3.cel (bước gom tông làm bệt).

  1. in.png = dáng B vòng 2 phóng to (thú chiếm phần lớn khung 1024) trên nền magenta: chỉ để lấy dáng/cỡ/hướng;
     ref.png = Chồn / Dơi / Slime gốc phóng to: chuẩn cách vẽ. Codex vẽ -> ai/<khoá>/r5/<v>/draw/out.png
  2. bỏ nền (chỉ mép), xén hình, thu MỘT lần về cỡ khung (Lanczos premultiplied), viền ngoài pet_art.ink + sạch mép
     -> ai/<khoá>/r5/<v>/stand_1x.png (điểm tấm ×2, như khung gốc)

  inputs | final <khoá>/<v> | boards
"""
import sys

from PIL import Image, ImageDraw, ImageFilter

import pet_art as A
import stand3 as S
import v2

AI = S.AI
KEYS = ['ho_ly', 'ngua_giong']
SIDE = 1024

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory), with ref.png as a second reference image, and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

in.png shows a pet of a 2D chibi mobile RPG on a flat magenta #FF00FF background. Use in.png ONLY for the pose, the facing (to the RIGHT, three-quarter view), the size and the position on the canvas: the pet must stay this BIG, filling most of the canvas. Do NOT copy its rendering or its colours.

ref.png shows three ORIGINAL pets of the same game (a brown weasel, a dark bat, a green slime). The new pet must look like it was drawn by the same artist as these three. Match EXACTLY how they are drawn:
- very FEW colours: one or two main colours plus cream or white, like the weasel (brown + cream) and the slime (green);
- BIG simple shapes with almost no small details: no gems, no filigree, no patterns, no stripes of many colours, no small ornaments;
- SMOOTH soft gradient shading inside every shape (darker at the bottom, lighter on top, softly blended, painted look, NOT flat cel bands, NOT posterised), plus one or two clean glossy white highlights on the big round shapes, like the slime;
- soft pink blush on the cheeks; big expressive shiny eyes with a white catchlight;
- one thick, smooth, even outline around the whole pet in a dark shade of the body colour (like the dark brown outline of the weasel), never pure black, nothing jagged; thinner soft inner lines only where shapes overlap;
- nothing thin or loose sticking out, nothing hanging, no sparkles or effects;
- flat magenta #FF00FF everywhere outside the pet, no shadow, no ground; no magenta or hot pink inside the pet except the soft pink blush.

THE PET: {desc}
"""

DESC = {
    'ho_ly': {
        'a': ('Ho Ly, a cute chibi FOX SPIRIT: a big round head with big pointed ears, big violet eyes and a sly happy '
              'smile, a small body on four short legs. Fur: ONE main colour, a soft VIOLET (blue-violet, lighter on top, '
              'deeper at the bottom), with a cream-white muzzle, chest ruff, inner ears and tail tips. FIVE big plump '
              'fluffy tails fanned up behind the body, each one simple smooth shape in the same violet with a cream tip. '
              'Only one small gold crescent-moon mark on the forehead.'),
        'b': ('Ho Ly, a cute chibi FOX SPIRIT: a big round head with big pointed ears, big amber-brown eyes and a sly '
              'happy smile, a small body on four short legs. Fur: ONE main colour, a warm ORANGE (like a real red fox, '
              'lighter golden-orange on top, deeper red-orange at the bottom), with a cream-white muzzle, chest ruff, '
              'inner ears and tail tips, dark brown paws. THREE big plump fluffy tails fanned up behind the body, each '
              'one simple smooth shape with a cream tip. Only one small gold crescent-moon mark on the forehead.'),
        'c': ('Ho Ly, a cute chibi FOX SPIRIT: a big round head with big pointed ears, big violet eyes and a sly happy '
              'smile, a small body on four short legs. Fur: ONE main colour, a soft LAVENDER-VIOLET, with a cream-white '
              'muzzle, chest ruff and inner ears. THREE very big plump fluffy tails fanned up behind the body, each one '
              'simple smooth shape in the same lavender-violet with a big cream tip. Only one small gold crescent-moon '
              'mark on the forehead.'),
    },
    'ngua_giong': {
        'a': ('Ngua Sat Giong, the iron horse of Saint Giong of Vietnamese legend, as a cute chibi foal: a big head with '
              'big brown eyes and a brave little smile, a short sturdy body on four short legs with round hooves. Body: '
              'smooth glossy STEEL-BLUE metal (blue-grey, lighter on top, darker at the bottom) with one or two big soft '
              'white gloss highlights, no rivets, no scratches. ONE simple gold armour piece: a gold plate on the '
              'forehead. The MANE and the TAIL are FIRE: a few big smooth flame tongues with a soft red -> orange -> '
              'yellow gradient (red outside, yellow at the core), attached to the neck and the rump.'),
        'b': ('Ngua Sat Giong, the iron horse of Saint Giong of Vietnamese legend, as a cute chibi foal: a big head with '
              'big brown eyes and a brave little smile, a short sturdy body on four short legs with round hooves. Body: '
              'smooth glossy STEEL-BLUE metal (blue-grey, lighter on top, darker at the bottom) with one or two big soft '
              'white gloss highlights. ONE simple gold armour piece: a plain smooth gold collar around the neck. The '
              'MANE and the TAIL are FIRE: three or four big smooth flame tongues each, soft red -> orange -> yellow '
              'gradient, attached to the neck and the rump.'),
        'c': ('Ngua Sat Giong, the iron horse of Saint Giong of Vietnamese legend, as a cute chibi foal: a big head with '
              'big dark eyes and a brave little smile, a short sturdy body on four short legs with round dark hooves. '
              'Body: smooth glossy DEEP STEEL-BLUE iron (darker navy-blue steel, lighter blue on top) with one big soft '
              'white gloss highlight on the back and one on the head. ONE simple gold armour piece: a gold plate on the '
              'forehead. The MANE is ONE big smooth flame shape and the TAIL is ONE big smooth flame shape, each a soft '
              'red -> orange -> yellow gradient.'),
    },
}


def d(key, v=''):
    return AI / key / 'r5' / v if v else AI / key / 'r5'


def ref_sheet():
    """Ba thú gốc phóng mềm (×6 Lanczos từ khung gốc ×2), nền magenta, cạnh nhau."""
    ims = []
    for n in (9300, 9301, 9302):
        f = S.frame0(n)
        ims.append(f.convert('RGBa').resize((f.width * 6, f.height * 6), Image.LANCZOS).convert('RGBA'))
    W = sum(i.width for i in ims) + 60 * 4
    H = max(i.height for i in ims) + 120
    o = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    x = 60
    for i in ims:
        o.alpha_composite(i, (x, H - 60 - i.height))
        x += i.width + 60
    return o.convert('RGB')


def pose_in(key):
    """Dáng B vòng 2 (ảnh Codex lớn đã đồ sạch), xén hình, đặt to giữa khung 1024 vuông, chân cách đáy 12%."""
    src = Image.open(AI / key / 'b' / 'trace' / 'out.png').convert('RGBA')
    part = A.P.key(src, edges_only=True)
    fig = part.crop(v2.bbox(part, 128))
    k = min(SIDE * 0.86 / fig.width, SIDE * 0.7 / fig.height)
    fig = fig.convert('RGBa').resize((round(fig.width * k), round(fig.height * k)), Image.LANCZOS).convert('RGBA')
    o = Image.new('RGBA', (SIDE, SIDE), (255, 0, 255, 255))
    o.alpha_composite(fig, ((SIDE - fig.width) // 2, round(SIDE * 0.88) - fig.height))
    return o.convert('RGB')


def cmd_inputs():
    ref = ref_sheet()
    for key in KEYS:
        d(key).mkdir(parents=True, exist_ok=True)
        ref.save(d(key) / 'ref.png')
        pose_in(key).save(d(key) / 'in.png')
        for v, desc in DESC[key].items():
            d(key, v).mkdir(exist_ok=True)
            (d(key, v) / 'prompt.txt').write_text(PROMPT.format(desc=desc))
    print('ok', ref.size)


def cmd_final(kv):
    key, v = kv.split('/')
    w = d(key, v)
    out = Image.open(w / 'draw' / 'out.png').convert('RGBA')
    part = A.P.key(out, edges_only=True)
    A.B.fill_holes(part, 60, 400)
    a = part.getchannel('A').point(lambda x: 0 if x < 60 else x)
    part.putalpha(a)
    part = A.main_part(part)
    fig = part.crop(v2.bbox(part, 128))
    A.spec(key)
    tw, th = S.TARGET[key]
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
    pad.save(w / 'stand_1x.png')
    print(f'{kv}: Codex {out.size}, hình {fig.size} -> {pad.size} (×{k:.3f})')


def s1(key, v):
    p = d(key, v) / 'stand_1x.png'
    return Image.open(p).convert('RGBA') if p.exists() else None


def cmd_boards():
    out = AI / 'stand3' / 'r5'
    out.mkdir(exist_ok=True)
    chon, dơi, slime = S.frame0(9300), S.frame0(9301), S.frame0(9302)
    for key in KEYS:
        bg = Image.open(S.SHOT).convert('RGBA')
        dr = ImageDraw.Draw(bg)
        S.place(bg, dr, S.frame0(9311), 760, False, 'Than Long 9311')
        S.place(bg, dr, S.stand1x(key, 'b'), 960, False, 'R2 B', 'previous pick')
        x = 1440
        for v in 'abc':
            im = s1(key, v)
            if not im:
                continue
            S.place(bg, dr, chon, x, False, 'Chon')
            S.place(bg, dr, im, x + 120, False, f'R5 {v.upper()}')
            S.place(bg, dr, slime, x + 225, False, 'Slime')
            x += 320
        S.note(dr, f'{S.NAMES[key]}  round 5  -  each R5 variant between original Chon and Slime, real phone size '
                   f'(1 sheet px = {S.PHONE:g} screen px)')
        bg.convert('RGB').save(out / f'board_{key}.png', dpi=(144, 144))
    # ×3 NEAREST: Chồn, Slime, R2 B, R5 a/b/c (cùng kiểu phóng như người điều phối so)
    rows = []
    for key in KEYS:
        row = [('Chon 9300', chon), ('Slime 9302', slime), ('R2 B', S.stand1x(key, 'b'))]
        row += [(f'R5 {v.upper()}', s1(key, v)) for v in 'abc' if s1(key, v)]
        rows.append((key, row))
    Z = 3
    cw = max(i.width for _, r in rows for _, i in r) * Z + 24
    ch = max(i.height for _, r in rows for _, i in r) * Z + 44
    z = Image.new('RGBA', (max(len(r) for _, r in rows) * cw, len(rows) * ch), (128, 128, 128, 255))
    zd = ImageDraw.Draw(z)
    for ri, (key, row) in enumerate(rows):
        for ci, (t, im) in enumerate(row):
            x, y = ci * cw, ri * ch
            z.alpha_composite(im.resize((im.width * Z, im.height * Z), Image.NEAREST),
                              (x + 12, y + ch - 6 - im.height * Z))
            S.label(zd, x + cw // 2, y + 4, f'{S.NAMES[key].rsplit(" ", 1)[0]} {t}' if t.startswith('R') else t)
    z.convert('RGB').save(out / 'zoom3_vs_chon.png', dpi=(144, 144))
    print('đã ghi', out)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'inputs':
        cmd_inputs()
    elif cmd == 'final':
        cmd_final(sys.argv[2])
    elif cmd == 'boards':
        cmd_boards()
