#!/usr/bin/env python3
"""Thêm trạng thái `attack` (đánh cùng chủ, bản làm lại, docs/remake/pet-art.md mục 7) cho thú GỐC (Chồn 9300, Dơi 9301,
Slime 9302) mà không đụng khung cũ: tấm gốc giữ nguyên từng điểm ảnh, 4 khung mới nối xuống dưới tấm, .pet thêm khung và
trạng thái.

Hai lượt (07/12: lượt 1 ra sạn, hiệu ứng đứt; người dùng: không được đổi hình của ảnh gốc):
  grid   <mã>         lưới Codex 2×3 cỡ khung: ô 1 = dáng đứng gốc, 4 ô sau = dáng đứng làm chỗ -> codex_grid.png
  build  <mã> [png]   cắt lưới lượt 1 (mặc định codex_grid.png) -> canv_0..4.png: dáng nháp (khung chung) cho lượt 2
  grid2  <mã>         lưới 2×2 phóng to (~4–5 điểm Codex cho một điểm khung): ô 1 = dáng đứng gốc, 3 ô = nháp
                      -> g2_<i>_in.png + lay + prompt; Codex -> g2_<i>.png (chép từ g2_<i>_r1/out.png đã chọn)
  build2 <mã> [png…]  cắt lưới lượt 2, màu thân từng khung kéo về dáng đứng gốc, khung hồi = chính khung đứng gốc
                      -> ai/orig_<mã>/out/pet_<mã>.png + .pet.bytes (tấm gốc giữ từng điểm, kiểm), attack_board, GIF
"""
import json
import sys
from pathlib import Path

from PIL import Image

import pet_art as A

HERE = Path(__file__).resolve().parent

# ext: khung chung (trái, phải, trên, dưới quanh neo, tấm ×2) đủ chỗ lao sang phải và hiệu ứng
PETS = {
    9300: dict(name='the brown weasel', ground=True, ext=(66, 150, 84, 32), text=[
        'ready to pounce: crouching low, the tail raised high behind, ears back, fierce narrowed eyes looking to the RIGHT',
        'pouncing to the RIGHT: the body stretched forward in the air just above the ground, front paws reaching out '
        'with claws, the mouth open in a battle cry, a short white curved claw-slash arc in front of the paws',
        'the same pounce, landing with the front paws: a bigger white-and-gold claw-slash arc in front with two small '
        'four-point sparkles',
        'after the attack: standing again in almost the stand pose, chest out, a proud smug grin, eyes looking right',
    ]),
    9301: dict(name='the purple bat', ground=False, ext=(94, 140, 116, 20), text=[
        'ready to attack: hovering, the wings pulled back and up, the body leaning back, small fangs bared, fierce '
        'narrowed eyes looking to the RIGHT',
        'attacking: the bat dives forward to the RIGHT with the wings swept back, the mouth wide open, two purple '
        'sound-wave rings shooting out of the mouth to the right',
        'the same dive: three bigger purple sound-wave rings spreading out to the right in front of the mouth',
        'after the attack: hovering again in almost the stand pose, wings half open, a smug grin, eyes looking right',
    ]),
    9302: dict(name='the green slime', ground=True, ext=(60, 150, 84, 20), text=[
        'ready to attack: the slime squashed flat and wide, leaning back to the left, determined narrowed eyes looking '
        'to the RIGHT',
        'attacking: the slime springs forward to the RIGHT, stretched into a long teardrop shape pointing right, '
        'just above the ground, eyes fierce',
        'the slime hits: squashed against the right, a splash of small green slime droplets bursting out to the right',
        'after the attack: back to its round stand shape, a happy proud smile, one small green droplet falling',
    ]),
}

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the grid layout: every figure stays inside its own cell, at exactly the same size as in in.png, with magenta between the cells. Nothing crosses from one cell into another.

in.png is a sprite sheet of a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is the ORIGINAL artwork of the pet, {name}. Keep the top-left cell exactly as it is.

Every OTHER cell shows a copy of the same pet in the stand pose as a placeholder. Redraw each of them as THE SAME pet in a new pose (listed below): the same face, eyes, colours, shapes, proportions and the same size, so that the frames animate smoothly from the stand pose. The pet faces RIGHT. The feet stay on the same ground line as the top-left cell unless the cell says the pet is in the air.

RENDERING: copy the drawing style of the top-left cell EXACTLY, it is the original artist's work: the same outline (thickness and colour), the same smooth cel shading, the same white gloss highlights, the same amount of detail. Do not restyle, do not add new patterns, gold trim or ornaments to the pet. Effects (slash arcs, sound waves, droplets, sparkles) are clean flat shapes with a thin outline in the same style. NO grain, NO noise, NO texture, NO blur, NO specks. No text. No shadow on the ground.

THE CELLS, left to right, top to bottom:
1. The original pet (keep exactly).
{cells}
"""


def setup(n):
    p = PETS[n]
    d, im, k = A.load(n)
    ext = p['ext']
    out = HERE / 'ai' / f'orig_{n}'
    out.mkdir(parents=True, exist_ok=True)
    return p, d, im, k, ext, out


def cmd_grid(n):
    p, d, im, k, ext, out = setup(n)
    stand = A.base_canvas(d, im, k, 0, ext)
    stand.save(out / 'stand.png')
    cells = [stand] + [stand.copy() for _ in p['text']]
    g, lay = A.grid(cells, 3)
    lay['frames'] = list(range(len(cells)))
    g.save(out / 'grid_in.png')
    json.dump(lay, open(out / 'grid_lay.json', 'w'))
    lines = '\n'.join(f'{j + 2}. {t[0].upper() + t[1:]}.' for j, t in enumerate(p['text']))
    (out / 'grid_prompt.txt').write_text(PROMPT.format(name=p['name'], cells=lines + '\nAny cell after these: plain magenta, empty.'))
    print(f'{out}/grid_in.png {g.size}, {len(cells)} ô')


def cmd_build(n, png=None):
    p, d, im, k, ext, out = setup(n)
    A.CUT_SHARP[0] = (1, 60, 2)
    A.CUT_GRAIN[0] = 6.0
    png = Path(png) if png else out / 'codex_grid.png'
    lay = json.load(open(out / 'grid_lay.json'))
    stand = Image.open(out / 'stand.png').convert('RGBA')
    raw0 = A.cut(png, dict(lay, cells=lay['cells'][:1]), (1.0, 1.0, 1.0, 1))[0]
    tone = A.tone_to(stand, raw0, (1.0, 1.0, 1.0, 1))
    res = A.cut(png, lay, tone)
    print('tone', tone)
    ax, ay = A.anchor_of(ext)
    new = []
    for j, img in enumerate(res[1:]):
        if p['ground'] and j in (0, 2, 3):               # khung chạm đất: đáy hình ngang đáy dáng đứng gốc
            img = A.shift(img, 0, A.bottom(stand) - A.bottom(img))
        bb = img.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
        x0, y0 = bb[0] - (bb[0] - ax) % 2, bb[1] - (bb[1] - ay) % 2
        x1, y1 = bb[2] + (bb[2] - x0) % 2, bb[3] + (bb[3] - y0) % 2
        new.append((img.crop((x0, y0, x1, y1)), (ax - x0) // 2, (ay - y0) // 2))
    finish(n, p, d, im, ext, out, stand, new, drafts=True)


def crop_new(img, ax, ay):
    bb = img.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    x0, y0 = bb[0] - (bb[0] - ax) % 2, bb[1] - (bb[1] - ay) % 2
    x1, y1 = bb[2] + (bb[2] - x0) % 2, bb[3] + (bb[3] - y0) % 2
    return img.crop((x0, y0, x1, y1)), (ax - x0) // 2, (ay - y0) // 2


def finish(n, p, d, im, ext, out, stand, new, drafts=False):
    ax, ay = A.anchor_of(ext)
    # nối 4 khung xuống dưới tấm gốc (chẵn điểm, tấm ×2)
    W = max(im.width, sum(f[0].width for f in new) + 2 * len(new))
    H = im.height + 2 + max(f[0].height for f in new)
    W += W % 2
    H += H % 2
    sheet = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    sheet.paste(im, (0, 0))
    nd = json.loads(json.dumps(d))
    x = 0
    first = len(nd['frames'])
    for img, fax, fay in new:
        y = im.height + 2
        sheet.alpha_composite(img, (x, y))
        nd['frames'].append({'x': x // 2, 'y': y // 2, 'w': img.width // 2, 'h': img.height // 2, 'ax': fax, 'ay': fay})
        x += img.width + 2
    nd['size'] = [W // 2, H // 2]
    nd['states']['attack'] = {'group': 'emote', 'on': ['owner_attack'], 'frames': list(range(first, first + len(new))),
                              'hold': 3}
    o = out / 'out'
    o.mkdir(exist_ok=True)
    sheet.save(o / f'pet_{n}.png')
    (o / f'pet_{n}.pet.bytes').write_bytes(A.write_pet(nd))
    # khung cũ giống từng điểm
    same = all(sheet.crop(c).tobytes() == im.crop(c).tobytes() for c in [(0, 0, im.width, im.height)])
    print(f'pet_{n}: tấm {sheet.size}, {len(nd["frames"])} khung, khung cũ giữ nguyên: {same}')
    A.report([(f'attack {j}', img) for j, (img, _, _) in enumerate(new)] + [('đứng gốc', stand)])
    # bảng xem: dáng đứng + 4 khung, ×2, cùng neo
    C = A.canvas_size(ext)
    board = Image.new('RGBA', (C[0] * 5 * 2, C[1] * 2), A.GREY)
    frames = [stand] + [A.shift(Image.new('RGBA', C, (0, 0, 0, 0)), 0, 0) for _ in new]
    for j, (img, fax, fay) in enumerate(new):
        frames[j + 1].alpha_composite(img, (ax - fax * 2, ay - fay * 2))
    for j, f in enumerate(frames):
        board.alpha_composite(A.on(A.GREY, f).resize((C[0] * 2, C[1] * 2), Image.NEAREST), (j * C[0] * 2, 0))
    board.save(out / 'attack_board.png')
    if drafts:                              # khung chung (0 = đứng gốc, 1–4 nháp lượt 1) làm dáng cho grid2/build2
        for j, f in enumerate(frames):
            f.save(out / f'canv_{j}.png')
    gif = [A.on(A.GREY, f).resize((C[0] * 2, C[1] * 2), Image.NEAREST).convert('RGB') for f in frames]
    gif[0].save(out / 'attack.gif', save_all=True, append_images=gif[1:] + [gif[0]], duration=[400, 120, 120, 120, 200, 400], loop=0)
    print('đã ghi', out / 'attack_board.png', out / 'attack.gif')


GRID2_PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at exactly the same position and size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is the ORIGINAL artwork of the pet (an enlarged copy of a small sprite, so it is a little soft): keep the top-left cell as it is.

The other cells are rough, low-resolution drafts of the pet's attack animation. Redraw each draft as a CRISP, clean, high-resolution drawing of the same pet, in the drawing style of the top-left cell (the original artist's Flash vector style: the same outline colour and thickness, smooth cel shading, white gloss highlights, the same face, colours and proportions, the same amount of detail; no new patterns or ornaments). Copy from the draft only the pose, the expression, the position and size in the cell, and the effect, redrawn as clean solid flat shapes with a thin outline: {fx}.

Edges sharp and clean like vector art. NO grain, NO noise, NO texture, NO blur, NO specks, NO dotted or broken lines. No text. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The original pet (keep).
{cells}
"""
FX = {9300: 'white-and-gold claw-slash arcs and four-point gold sparkles, solid and unbroken',
      9301: 'purple sound-wave rings, solid smooth purple rings with a thin darker outline',
      9302: 'green slime droplets, solid glossy drops'}
GROUPS = [[1, 2, 3], [4]]


def cmd_grid2(n):
    import v2
    p, d, im, k, ext, out = setup(n)
    canv = [Image.open(out / f'canv_{j}.png').convert('RGBA') for j in range(5)]
    size = canv[0].size
    for gi, fr in enumerate(GROUPS):
        boxes = [v2.bbox(canv[0])] + [v2.bbox(canv[j]) for j in fr]
        M = v2.MARGIN
        rx0, ry0 = max(0, min(b[0] for b in boxes) - M), max(0, min(b[1] for b in boxes) - M)
        rx1, ry1 = min(size[0], max(b[2] for b in boxes) + M), min(size[1], max(b[3] for b in boxes) + M)
        rw, rh = rx1 - rx0, ry1 - ry0
        S = min((v2.SIDE - 3 * v2.GAP) / (2 * rw), (v2.SIDE - 3 * v2.GAP) / (2 * rh))
        cw, ch = round(rw * S), round(rh * S)
        W, H = 2 * cw + 3 * v2.GAP, 2 * ch + 3 * v2.GAP
        g = Image.new('RGBA', (W, H), (255, 0, 255, 255))
        cells = []
        for c in range(4):
            x, y = v2.GAP + (c % 2) * (cw + v2.GAP), v2.GAP + (c // 2) * (ch + v2.GAP)
            cells.append([x, y, cw, ch])
            src = canv[0] if c == 0 else (canv[fr[c - 1]] if c - 1 < len(fr) else None)
            if src is not None:
                g.alpha_composite(src.crop((rx0, ry0, rx1, ry1)).resize((cw, ch), Image.LANCZOS), (x, y))
        g.convert('RGB').save(out / f'g2_{gi}_in.png')
        json.dump({'size': [W, H], 'cells': cells, 'frames': fr, 'region': [rx0, ry0, rx1, ry1]}, open(out / f'g2_{gi}_lay.json', 'w'))
        lines = [f'{c + 2}. {p["text"][j - 1][0].upper() + p["text"][j - 1][1:]}.' for c, j in enumerate(fr)]
        lines += [f'{c + 2}. Empty: plain magenta.' for c in range(len(fr), 3)]
        (out / f'g2_{gi}_prompt.txt').write_text(GRID2_PROMPT.format(name=p['name'], fx=FX[n], cells='\n'.join(lines)))
    print(f'orig_{n}: {len(GROUPS)} lưới mới')


def cmd_build2(n, picks):
    """picks: một ảnh Codex cho mỗi lưới g2_<i> (mặc định g2_<i>.png, không có thì g2_<i>_r1/out.png)."""
    import v2
    import v3
    p, d, im, k, ext, out = setup(n)
    stand = Image.open(out / 'stand.png').convert('RGBA')
    canv = [Image.open(out / f'canv_{j}.png').convert('RGBA') for j in range(5)]
    ref = v2.mean_rgb(canv[0])
    ax, ay = A.anchor_of(ext)
    newc = {}
    for gi, fr in enumerate(GROUPS):
        lay = json.load(open(out / f'g2_{gi}_lay.json'))
        png = Path(picks[gi]) if gi < len(picks) and picks[gi] else out / f'g2_{gi}.png'
        if not png.exists():
            png = out / f'g2_{gi}_r1' / 'out.png'
        res = v2.cut_grid(png, lay, canv[0].size)
        gn = tuple(max(0.88, min(1.12, a / b)) for a, b in zip(ref, v2.mean_rgb(res[0])))
        print(f'g2_{gi}: {png.relative_to(out)}, màu × {tuple(round(v, 3) for v in gn)}')
        for j, img in zip(fr, res[1:]):
            v2.gain(img, gn)
            ob, nb = v2.bbox(canv[j], 160), v2.bbox(img, 160)
            newc[j] = A.shift(img, 0, ob[3] - nb[3])
    # 07/12 người dùng: "ko được đổi hình của ảnh gốc": màu thân từng khung kéo về đúng màu thân dáng đứng gốc (Chồn vẽ
    # lại sáng hơn ~11%), khung hồi (4) là chính khung đứng gốc thay vì bản Codex vẽ lại (Dơi lệch dáng, trùng 0,79)
    for j in (1, 2, 3):
        print(f'  khung {j}: màu thân {v3.match_body(newc[j], canv[0], vlim=(0.9, 1.1))}')   # Slime 0,83 thì tối quá
    newc[4] = canv[0].copy()
    new = [crop_new(newc[j], ax, ay) for j in range(1, 5)]
    finish(n, p, d, im, ext, out, stand, new)


if __name__ == '__main__':
    cmd, n = sys.argv[1], int(sys.argv[2])
    if cmd == 'grid':
        cmd_grid(n)
    elif cmd == 'build':
        cmd_build(n, sys.argv[3] if len(sys.argv) > 3 else None)
    elif cmd == 'grid2':
        cmd_grid2(n)
    elif cmd == 'build2':
        cmd_build2(n, sys.argv[3:])
