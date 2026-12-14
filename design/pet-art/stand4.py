#!/usr/bin/env python3
"""Vòng 4 (12/12): Hồ ly 9319 và Ngựa sắt Gióng 9318 vẽ lại "đẹp hơn, nhiều màu" (chủ game thích vũ khí nhiều màu:
Nhật Nguyệt Luân, Nhuyễn Tiên). Chỉ dáng đứng, 3 bản a/b/c mỗi con, trong ai/<khoá>/r4/<v>/. Bản vòng 2 B giữ nguyên.

  1. Codex sửa từ bản B vòng 2 đã chọn (ai/<khoá>/b/trace/out.png): cùng loài, dáng, cỡ, chỗ đứng, đổi màu nhiều tông +
     chi tiết trong mảng -> r4/<v>/stand/stand_out.png
  2. Codex đồ lại sạch (giữ màu, bỏ vân nhỏ) -> r4/<v>/trace/out.png
  3. v3.cel n tông lớn hơn (mặc định 56) + keep (màu nhỏ riêng: ngọc, má, từng đuôi) -> r4/<v>/master.png
  4. thu về cỡ khung như stand3.cmd_final -> r4/<v>/stand_1x.png

  prompts | final <khoá>/<v> [n] [keep] [src: trace|stand] | boards
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

import pet_art as A
import stand3 as S
import v2
import v3

AI = S.AI
KEYS = ['ho_ly', 'ngua_giong']

REDRAW = """Use the image generation tool in EDIT mode on stand_in.png (in the current directory) and save the result as stand_out.png in the current directory (copy the generated file there without resizing or cropping it).

stand_in.png is the standing sprite of the companion pet "{name}" of a 2D chibi mobile RPG, on a flat magenta #FF00FF background. The game owner likes it but wants it PRETTIER and with MANY COLOURS (like his favourite weapons, where every blade or every segment has its own colour). Redraw it as a richer, more beautiful, multi-coloured version of THE SAME PET:
- keep the same species and character, the same pose, facing (to the RIGHT, three-quarter view), size and position on the canvas, and the same parts ({parts}); the silhouette stays clean and compact;
- NEW COLOUR DESIGN: {colours}
- the detail lives INSIDE the big shapes: each shape layered with 3 crisp flat tones (dark, mid, light) and one small white highlight, thin gold filigree trim along the edges of plates and bands, simple inner patterns (swirls, cloud curls) painted flat inside the shapes; every colour bright, clean and saturated, never muddy, never grey;
- this pet is shown in the game only about 110 pixels wide, so every colour area must stay a clear readable patch at that size: no tiny dots, no texture, no hair strokes, no speckles, no thin hairlines, nothing thin or loose sticking out, nothing hanging, no sparkles or effects around the pet;
- one bold, smooth, continuous outline around the whole pet in a DARK SHADE OF THE LOCAL FILL COLOUR (never pure black, never grey), thinner inner lines of the same kind;
- no shadow, no ground, flat magenta #FF00FF everywhere outside the pet; do NOT use magenta or hot pink anywhere inside the pet (small soft peach-pink cheeks are fine).

{style}
"""

TRACE = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas size, the flat magenta #FF00FF background and the position and size of the pet.

in.png is the finished standing sprite of a pet for a 2D chibi mobile game, on a flat magenta #FF00FF background. Redraw it as THE SAME picture, a clean trace of it: exactly the same character design, the same silhouette, the same pose, the same size and position, EXACTLY THE SAME COLOURS in the same places (every differently coloured part keeps its own colour), and EVERY part kept with the same shape and number ({parts}). Do NOT add, remove, recolour or restyle any part. Only clean up the rendering so it reads at a very small size:
- one bold, smooth, even, continuous outline around the whole pet in a dark shade of the local colour (never pure black), thinner inner lines of the same kind; no broken, doubled, wobbly or jagged lines;
- every colour area shaded with 2–3 crisp FLAT tones with clean sharp boundaries (cel shading) and one small white highlight per big shape; no airbrush, no soft blur;
- gold trim and inner patterns stay, drawn as clean even flat bands and shapes;
- remove fine texture: no tiny strokes, no dots, no speckles, no grain, no noise, no sparkles or particles around the pet;
""" + S.TRACE_EXTRA + """- flat magenta #FF00FF everywhere outside the pet, no shadow.
"""

NAME = {'ho_ly': 'Ho Ly, the five-tailed fox spirit', 'ngua_giong': 'Ngua Sat Giong, the iron horse of Saint Giong'}
PARTS = {
    'ho_ly': ('the head, the eyes and the ears, all FIVE tails (each tail its own colour), the forehead moon mark, the '
              'gold tail bands, the chest ruff, the four legs and paws'),
    'ngua_giong': ('the head, the eyes and the ears, every flame of the mane and of the tail, the metal body, the armour '
                   'plates with their gold trim, the chest plate with its round bronze-drum star medallion, the gems, the '
                   'four legs and hooves'),
}
VARIANTS = {
    'ho_ly': {
        'a': ('FIVE-JEWEL TAILS: the body keeps its deep violet-indigo fur with a pale-lavender chest ruff, muzzle and '
              'inner ears; each of the five tails is its OWN jewel colour, from back to front: violet, sapphire blue, '
              'jade green, coral rose, warm gold; every tail has one gold band near its base and a light cream tip. '
              'Richer face: soft peach blush on the cheeks, big violet eyes with a bright star-shaped catchlight, a gold '
              'crescent-moon mark on the forehead with a small round sapphire under it.'),
        'b': ('PASTEL RAINBOW: the body is a soft lilac-lavender fur with a white chest ruff, muzzle and inner ears '
              '(still clearly a fox, darker violet outline); the five tails are pastel rainbow colours, from back to '
              'front: lilac, sky blue, mint green, peach, lemon yellow; each tail has a gold band and a white tip. Rich '
              'face: peach blush, big deep-violet eyes with two sparkling catchlights, a gold crescent-moon mark with a '
              'tiny pink-coral gem.'),
        'c': ('FIVE ELEMENTS (ngu hanh): the body is a rich royal violet fur with a pale-lavender chest ruff and muzzle '
              'and gold-tipped ears; the five tails are the five elements, each its own saturated colour with a flat '
              'inner swirl pattern: metal (silver-white with pale blue shading), wood (jade green), water (deep sapphire '
              'blue), fire (red-orange), earth (amber gold); every tail has a gold filigree band with one small round gem '
              'and a lighter tip. Face: peach blush, big amethyst eyes with a star catchlight, a gold crescent-moon mark.'),
    },
    'ngua_giong': {
        'a': ('JADE AND GOLD ARMOUR: the body is polished steel-blue iron (blue-grey with bright light-blue highlights); '
              'jade-green armour plates on the neck, shoulders and rump, each with a gold filigree rim; a round gold '
              'chest plate with a bronze-drum (Dong Son drum) sun-star medallion in the centre; small round coloured gems '
              'set in the plates (one ruby red, one sapphire blue); gold hooves. The FIRE mane and tail are multi-colour '
              'layered flames: crimson outer flames, orange middle, gold inner, and small blue-white hot cores at the base '
              'of each flame tongue.'),
        'b': ('ROYAL GOLD ARMOUR: the body is darker gunmetal-indigo iron with cool blue highlights; ornate gold armour '
              'plates with jade-green inlaid panels along the neck and back; a big gold bronze-drum star medallion on '
              'the chest with a ruby in the centre; turquoise gems on the forehead plate and the shoulders; gold hooves '
              'with jade rings. The FIRE mane and tail: deep crimson outside, then orange, then gold, with white-hot '
              'cores, and the tips of the tail flames turning bright blue.'),
        'c': ('MAGIC FIRE: the body is bright silver-blue steel with turquoise highlights; armour plates in jade green '
              'with gold filigree and small red gems; a gold chest plate with a bronze-drum star medallion; a gold '
              'forehead plate with a round sapphire. The FIRE mane and tail are magical multi-colour flames, each flame '
              'tongue its own colour in a row: crimson, orange, gold, and at the tips violet-blue flames, every flame '
              'with a lighter inner core.'),
    },
}


def d(key, v=''):
    return AI / key / 'r4' / v if v else AI / key / 'r4'


def cmd_prompts():
    for key in KEYS:
        d(key).mkdir(parents=True, exist_ok=True)
        (d(key) / 'trace_prompt.txt').write_text(TRACE.format(parts=PARTS[key]))
        for v, colours in VARIANTS[key].items():
            d(key, v).mkdir(exist_ok=True)
            (d(key, v) / 'prompt.txt').write_text(REDRAW.format(name=NAME[key], parts=PARTS[key], colours=colours,
                                                               style=S.STYLE))
    print('ok')


def cmd_final(kv, n=56, keep=40, src='trace'):
    key, v = kv.split('/')
    w = d(key, v)
    p = w / 'trace' / 'out.png' if src == 'trace' else w / 'stand' / 'stand_out.png'
    m = v3.cel(Image.open(p), n, keep or None)
    m.save(w / 'master.png')
    part, _, fx, fy = S.figure_cell(key, m)
    A.spec(key)
    bb = v2.bbox(part, 128)
    fig = part.crop(bb)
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
    cols = len([c for c in pad.getcolors(1 << 16) if c[1][3] > 200])
    print(f'{kv}: nguồn {src}, n {n} keep {keep}, {pad.size}, {cols} màu đặc ở 1:1')


def cmd_boards():
    out = AI / 'stand3'
    sm = lambda k, v: Image.open(d(k, v) / 'stand_1x.png').convert('RGBA') if (d(k, v) / 'stand_1x.png').exists() else None
    for key in KEYS:
        bg = Image.open(S.SHOT).convert('RGBA')
        dr = ImageDraw.Draw(bg)
        for x, (n, t, sub, fly) in zip([720, 870, 1030], S.REFS):
            S.place(bg, dr, S.frame0(n), x, fly, t, sub)
        S.place(bg, dr, S.stand1x(key, 'b'), 1460, False, 'R2 B', 'previous pick')
        for x, v in zip([1630, 1790, 1950], 'abc'):
            im = sm(key, v)
            if im:
                S.place(bg, dr, im, x, False, f'R4 {v.upper()}', S.NAMES[key].rsplit(' ', 1)[0])
        S.note(dr, f'{S.NAMES[key]}  round 4  -  R2 B (previous pick) vs R4 A / B / C at real phone size '
                   f'(1 sheet px = {S.PHONE:g} screen px), next to the hero and Chon / Linh Dieu / Than Long')
        bg.convert('RGB').save(out / f'r4_board_{key}.png', dpi=(144, 144))
    # tấm 1:1 các master (vùng hình, không phóng) và ×3 tự kiểm
    tiles, ims = [], []
    for key in KEYS:
        for v in ['b'] + list('abc'):
            mp = (AI / key / 'b' / 'master.png') if v == 'b' and not tiles_has(tiles, key) else d(key, v) / 'master.png'
            tag = 'R2 B' if mp.parent.name == 'b' and mp.parent.parent.name == key else f'R4 {v.upper()}'
            if not mp.exists():
                continue
            m = Image.open(mp).convert('RGB')
            part = A.P.key(m.convert('RGBA'), edges_only=True)
            bb = v2.bbox(part, 128)
            bb = (max(0, bb[0] - 20), max(0, bb[1] - 20), min(m.width, bb[2] + 20), min(m.height, bb[3] + 20))
            tiles.append((key, f'{S.NAMES[key]} {tag}', m.crop(bb)))
            s1 = Image.open(mp.parent / 'stand_1x.png').convert('RGBA')
            ims.append((f'{key} {tag}', s1))
    cols = 4
    cw = max(t.width for _, _, t in tiles)
    ch = max(t.height for _, _, t in tiles) + 34
    rows = (len(tiles) + cols - 1) // cols
    sheet = Image.new('RGB', (cols * cw, rows * ch), (255, 0, 255))
    sd = ImageDraw.Draw(sheet)
    for i, (_, t, im) in enumerate(tiles):
        x, y = (i % cols) * cw, (i // cols) * ch
        sheet.paste(im, (x + (cw - im.width) // 2, y + 34))
        S.label(sd, x + cw // 2, y + 4, t)
    sheet.save(out / 'r4_masters_1to1.png', dpi=(144, 144))
    Z = 3
    cw = max(i.width for _, i in ims) * Z + 20
    ch = max(i.height for _, i in ims) * Z + 40
    z = Image.new('RGBA', (4 * cw, ((len(ims) + 3) // 4) * ch), (128, 128, 128, 255))
    zd = ImageDraw.Draw(z)
    for i, (t, im) in enumerate(ims):
        x, y = (i % 4) * cw, (i // 4) * ch
        z.alpha_composite(im.resize((im.width * Z, im.height * Z), Image.NEAREST), (x + 10, y + 34))
        S.label(zd, x + cw // 2, y + 4, t)
    z.convert('RGB').save(out / 'r4_check_zoom3.png')
    # 1:1 các stand_1x (cỡ thật trên điện thoại) cạnh nhau trên nền sân
    print('đã ghi', out)


def tiles_has(tiles, key):
    return any(k == key for k, _, _ in tiles)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'prompts':
        cmd_prompts()
    elif cmd == 'final':
        a = sys.argv[3:]
        cmd_final(sys.argv[2], *(int(x) for x in a[:2]), *a[2:])
    elif cmd == 'boards':
        cmd_boards()
