"""Bước 3 đồ 151 (docs/remake/gear-151-art.md mục 4): vẽ lại một lớp (áo, nón, vũ khí) trên tấm 101 làm khuôn.

  python3 gear_sheet.py gridin <bộ> <lớp>          lớp = ao_nam | ao_nu | non_nam | non_nu | vu_khi
      -> ai/<bộ>/sheet/<lớp>/g<i>/grid_in.png (4×4 ô 256: ô 1 dáng đứng đã duyệt, ô 2 icon, còn lại khung khuôn ×S) + prompt
      -> codex: ./codex_run.sh <bộ>/sheet/<lớp>/g<i> <lần>
  python3 gear_sheet.py freshin <bộ> <lớp>
      vẽ tấm mới cỡ lớn ngay lượt đầu (bộ 2 trở đi): ô 0 dáng đứng + icon, khung khuôn ×2–2,6 -> g<i>/; cắt: cut <bộ> <lớp> <lần>
  python3 gear_sheet.py bigin <bộ> <lớp>
      lượt vẽ lại ở cỡ lớn cho nét sắc, đều (xem bigin) -> ai/<bộ>/sheet/<lớp>/big/g<i>/; cắt: cut <bộ> <lớp> <lần> big
  python3 gear_sheet.py cut <bộ> <lớp> <lần> [g<i>=<lần> ...] [big]
      cắt ô về cỡ thật, giữ (khung, dx, dy) của khuôn (dời dx/dy theo phần vẽ tràn), đóng tấm + .meta v3
      -> ai/<bộ>/sheet/out/<số tấm>.png + <số tấm + 99>.meta.bytes, bảng board_<lớp>_<lần>.png (10 động tác, 101 và mới)
"""
import json
import struct
import sys
from pathlib import Path

from PIL import Image, ImageDraw

import compose as C
import gear_art as A
from sets import SETS

HERE = A.HERE
CELL, COLS = 256, 4
S = 1.45                       # khung khuôn phóng trong ô (khung to nhất 162 px -> 235)
PER = COLS * COLS - 2          # khung mỗi lưới (ô 1, 2 là mẫu)
# lớp -> (giới, chỉ số trong stand_base, icon, số tấm mới, tả lớp cho prompt)
LAYERS = {
    'ao_nam': ('nam', 1, 'ao_nam', 74400, 'armour layer (torso armour, shoulder pieces, belt, legs and boots, scarf)',
               'ivory-white plates with gold trims, square gold seal plate with a deep-blue gem, deep royal-blue cloth and scarf, '
               'gold toe caps. Old shoulder pieces -> new shoulder pieces, old scarf -> new deep-blue scarf, old black plates -> '
               'new ivory-white plates, old boots -> new boots'),
    'ao_nu': ('nu', 1, 'ao_nu', 78400, 'armour layer (torso armour, shoulder pieces, belt, skirt, legs and boots, sashes)',
              'ivory-white plates with gold trims and small gold wing tips on the shoulders, square gold seal brooch with a '
              'deep-blue gem, gold belt, layered white and deep-blue skirt panels, deep royal-blue sashes, white boots with gold '
              'knee guards. Old shoulder pieces -> new shoulder pieces, old sashes or ribbons -> new deep-blue sashes, old dark '
              'plates -> new ivory-white plates, old boots -> new boots'),
    'non_nam': ('nam', 0, 'non_nam', 94400, 'headpiece layer (the hair together with the crown on it)',
                'the crown with three tall pointed ivory-white blades with deep-blue inner panels and gold rims, a square gold '
                'seal plate with a round deep-blue gem at the front, swept gold side flares. Only the old crown changes into the '
                'new crown (seen from the same side in each frame); the HAIR in each frame stays exactly as it is'),
    'non_nu': ('nu', 0, 'non_nu', 98400, 'headpiece layer (the hair and pigtails together with the tiara on it)',
               'the tiara: a curved gold band with ivory-white raised panels edged in deep blue, a square gold seal plate with a '
               'round deep-blue gem at the front, gold feather wings swept back. Only the old crown and its red horn pieces '
               'change into the new tiara (seen from the same side in each frame); the HAIR and pigtails stay exactly as they are'),
    'vu_khi': ('nam', 2, 'vu_khi', 89400, 'weapon layer (the great sword, in some frames with its slash trail)',
               'a broad ivory-white blade with a deep royal-blue inlay band holding small gold diamonds, a gold winged guard '
               'around a square gold seal block with a round deep-blue gem, a deep-blue grip with gold bands, a gold pommel with a '
               'short crimson tassel. Old blade -> new blade with the SAME length, width and angle; old round guard -> new winged '
               'guard; old slash trails -> the same trail shapes in pale blue and white'),
}


def layer_row(key, layer):
    """LAYERS[lớp], bộ ghi đè (số tấm mới, tả lớp, đổi phần) bằng sets layers[lớp] = (new, desc, map)."""
    g, i, icon, new, desc, mp = LAYERS[layer]
    if layer in SETS[key].get('layers', {}):
        new, desc, mp = SETS[key]['layers'][layer]
    return g, i, icon, new, desc, mp


def layer_info(key, layer):
    g, i, icon, new, desc, _ = layer_row(key, layer)
    return g, SETS[key]['stand_base'][g][i], icon, new, desc


def fit(im, box):
    k = min(box / im.width, box / im.height)
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


def gridin(key, layer):
    g, tpl, icon, new, desc = layer_info(key, layer)
    frames, acts, img, _ = C.meta(tpl)
    run = SETS[key]['stand_pick'][g]
    stand = Image.open(HERE / 'ai' / key / 'stand' / g / f'{run}.png').convert('RGBA')
    stand = stand.crop(stand.getbbox())
    ic = A.picked_icon(key, icon)
    idx = [i for i, f in enumerate(frames) if f[2]]
    sc = min(S, 244 / max(max(f[2], f[3]) for f in frames))   # khung to (kiếm 228 px) thu nhỏ hơn cho vừa ô
    for gi in range(0, len(idx), PER):
        d = HERE / 'ai' / key / 'sheet' / layer / f'g{gi // PER + 1}'
        d.mkdir(parents=True, exist_ok=True)
        G = Image.new('RGBA', (CELL * COLS, CELL * COLS), A.MAG)
        for c, im in enumerate((fit(stand, 244), fit(ic, 220))):
            G.alpha_composite(im, ((c % COLS) * CELL + (CELL - im.width) // 2, (c // COLS) * CELL + (CELL - im.height) // 2))
        lay = []
        for c, fi in enumerate(idx[gi:gi + PER], start=2):
            x, y, w, h = frames[fi]
            im = img.crop((x, y, x + w, y + h))
            im = im.resize((round(w * sc), round(h * sc)), Image.LANCZOS)
            px, py = (c % COLS) * CELL + (CELL - im.width) // 2, (c // COLS) * CELL + (CELL - im.height) // 2
            G.alpha_composite(im, (px, py))
            lay.append(dict(frame=fi, cell=c, px=px, py=py, s=sc))
        G.save(d / 'grid_in.png')
        (d / 'grid_lay.json').write_text(json.dumps(lay))
        who, him, his = A.STAND_WHO[g]
        pr = (HERE / 'prompts' / 'sheet.txt').read_text()
        for k, v in (('who', who), ('him', him), ('his', his), ('set', SETS[key]['name']), ('layer', desc),
                     ('n', str(len(lay))), ('map', layer_row(key, layer)[5])):
            pr = pr.replace('{' + k + '}', v)
        (d / 'grid_prompt.txt').write_text(pr)
        print(d / 'grid_in.png', len(lay), 'khung')


FRESH_COLS = {'vu_khi': 2}    # còn lại 3 × 3
FRESH_MAX = 2.6                # phóng tối đa (Thiên Ấn duyệt ở ×2,2–3)


def freshin(key, layer):
    """Vẽ tấm mới cỡ lớn ngay lượt đầu (bài học Thiên Ấn: vẽ nhỏ rồi phóng thì nét mềm, lệch). Lưới 3×3 (vũ khí 2×2) trên
    1024: ô 0 = dáng đứng đã duyệt (trái) + icon (góc phải trên), các ô còn lại = khung khuôn phóng ×(tới 2,6). Khung xếp theo
    cỡ, mỗi lưới một tỉ lệ (khung to như vệt chém đi riêng) chừa lề 10 % cho đồ mới to hơn đồ cũ.
    -> ai/<bộ>/sheet/<lớp>/g<i>/grid_in.png + prompt (prompts/sheet_fresh.txt); cắt: cut <bộ> <lớp> <lần>"""
    g, tpl, icon, new, desc = layer_info(key, layer)
    frames, acts, img, _ = C.meta(tpl)
    run = SETS[key]['stand_pick'][g]
    stand = Image.open(HERE / 'ai' / key / 'stand' / g / f'{run}.png').convert('RGBA')
    stand = stand.crop(stand.getbbox())
    ic = A.picked_icon(key, icon)
    cols = FRESH_COLS.get(layer, 3)
    cs = CELL * COLS // cols
    per = cols * cols - 1
    idx = sorted((i for i, f in enumerate(frames) if f[2]), key=lambda i: max(frames[i][2], frames[i][3]))
    pr0 = (HERE / 'prompts' / 'sheet_fresh.txt').read_text()
    for gi in range(0, len(idx), per):
        part = idx[gi:gi + per]
        sc = min(FRESH_MAX, cs * 0.9 / max(max(frames[i][2], frames[i][3]) for i in part))
        d = HERE / 'ai' / key / 'sheet' / layer / f'g{gi // per + 1}'
        d.mkdir(parents=True, exist_ok=True)
        G = Image.new('RGBA', (cs * cols, cs * cols), A.MAG)
        st = fit(stand, round(cs * 0.62))
        G.alpha_composite(st, (4, (cs - st.height) // 2))
        ii = fit(ic, round(cs * 0.36))
        G.alpha_composite(ii, (cs - ii.width - 4, 4))
        lay = []
        for c, fi in enumerate(part, start=1):
            x, y, w, h = frames[fi]
            im = img.crop((x, y, x + w, y + h)).resize((round(w * sc), round(h * sc)), Image.LANCZOS)
            px, py = (c % cols) * cs + (cs - im.width) // 2, (c // cols) * cs + (cs - im.height) // 2
            G.alpha_composite(im, (px, py))
            lay.append(dict(frame=fi, cell=c, px=px, py=py, s=sc, cs=cs, cols=cols))
        G.convert('RGB').save(d / 'grid_in.png')
        (d / 'grid_lay.json').write_text(json.dumps(lay))
        who, him, his = A.STAND_WHO[g]
        pr = pr0
        for k, v in (('who', who), ('set', SETS[key]['name']), ('layer', desc), ('n', str(len(lay))),
                     ('cols', f'{cols} × {cols}'), ('map', layer_row(key, layer)[5]),
                     ('extra', SETS[key].get('sheet_extra', {}).get(layer, ''))):
            pr = pr.replace('{' + k + '}', v)
        (d / 'grid_prompt.txt').write_text(pr)
        print(d / 'grid_in.png', len(lay), 'khung, ×', round(sc, 2))


CLEAN_EXTRA = {
    'non_nu': 'The small hooks hanging down beside the cheeks are small plain GOLD hooks: no blue, no red tips, no ribbons.\n',
}


def cleanin(key, layer, run, over):
    g, tpl, icon, new, desc = layer_info(key, layer)
    frames, acts, img, _ = C.meta(tpl)
    x, y, w, h = frames[acts[0][0][0]]
    ref = img.crop((x, y, x + w, y + h))
    for d in sorted((HERE / 'ai' / key / 'sheet' / layer).glob('g*')):
        lay = json.loads((d / 'grid_lay.json').read_text())
        sc = lay[0].get('s', S)
        cx = Image.open(d / f'codex_{over.get(d.name, run)}.png').convert('RGBA').resize((CELL * COLS, CELL * COLS), Image.LANCZOS)
        im = ref.resize((round(w * sc), round(h * sc)), Image.LANCZOS)
        cx.paste(A.MAG, (CELL, 0, 2 * CELL, CELL))
        cx.alpha_composite(im, (CELL + (CELL - im.width) // 2, (CELL - im.height) // 2))
        c = d / 'clean'
        c.mkdir(exist_ok=True)
        cx.convert('RGB').save(c / 'grid_in.png')
        pr = (HERE / 'prompts' / 'sheet_clean.txt').read_text()
        for k, v in (('set', SETS[key]['name']), ('layer', desc), ('extra', CLEAN_EXTRA.get(layer, ''))):
            pr = pr.replace('{' + k + '}', v)
        (c / 'grid_prompt.txt').write_text(pr)
        print(c / 'grid_in.png')


BIG_COLS = {'ao_nam': 2, 'ao_nu': 3, 'non_nam': 3, 'non_nu': 2, 'vu_khi': 2}


def bigin(key, layer):
    """Lượt vẽ lại ở cỡ lớn (06/12 người dùng: "nét cứ AI": viền gợn, dày mỏng lệch, mờ, vàng lạ). Codex vẽ mỗi khung chỉ ~1,8 lần
    cỡ game nên viền mềm, lệch theo điểm ảnh -> mỗi khung của tấm đã duyệt (chép vào big/src) phóng ~2,5–3 lần vào lưới 3×3 / 2×2,
    ô 0 = một khung 101 làm mẫu nét và màu vàng. Bố cục ghi gốc khung KHUÔN (trừ phần dời của tấm đã duyệt) nên cut giữ đúng (dx, dy).
    -> ai/<bộ>/sheet/<lớp>/big/g<i>/grid_in.png + prompt (prompts/sheet_big.txt); codex: ./codex_run.sh <bộ>/sheet/<lớp>/big/g<i> <n>"""
    g, tpl, icon, new, desc = layer_info(key, layer)
    base = HERE / 'ai' / key / 'sheet' / layer / 'big'
    src = base / 'src'
    src.mkdir(parents=True, exist_ok=True)
    out = HERE / 'ai' / key / 'sheet' / 'out'
    if not (src / f'{new}.png').exists():
        for f in (f'{new}.png', f'{new + 99}.meta.bytes'):
            (src / f).write_bytes((out / f).read_bytes())
    C.EXTRA = [src]
    C._cache.pop(new, None)
    nf, nacts, nimg, _ = C.meta(new)
    tf, tacts, timg, _ = C.meta(tpl)
    off = {}
    for st, sn in zip(tacts, nacts):
        for (f, dx, dy), (_, dx2, dy2) in zip(st, sn):
            off[f] = (dx2 - dx, dy2 - dy)
    cols = BIG_COLS[layer]
    cs = CELL * COLS // cols
    sc = min(4.0, (cs - 16) / max(max(f[2], f[3]) for f in nf if f[2]))
    x, y, w, h = tf[tacts[0][0][0]]
    ref = timg.crop((x, y, x + w, y + h))
    ref = ref.resize((round(w * sc), round(h * sc)), Image.LANCZOS)
    idx = [i for i, f in enumerate(nf) if f[2]]
    per = cols * cols - 1
    pr0 = (HERE / 'prompts' / 'sheet_big.txt').read_text()
    for gi in range(0, len(idx), per):
        d = base / f'g{gi // per + 1}'
        d.mkdir(parents=True, exist_ok=True)
        G = Image.new('RGBA', (cs * cols, cs * cols), A.MAG)
        G.alpha_composite(ref, ((cs - ref.width) // 2, (cs - ref.height) // 2))
        lay = []
        for c, fi in enumerate(idx[gi:gi + per], start=1):
            x, y, w, h = nf[fi]
            im = nimg.crop((x, y, x + w, y + h)).resize((round(w * sc), round(h * sc)), Image.LANCZOS)
            px, py = (c % cols) * cs + (cs - im.width) // 2, (c // cols) * cs + (cs - im.height) // 2
            G.alpha_composite(im, (px, py))
            ox, oy = off.get(fi, (0, 0))
            lay.append(dict(frame=fi, cell=c, px=px - ox * sc, py=py - oy * sc, s=sc, cs=cs, cols=cols))
        G.convert('RGB').save(d / 'grid_in.png')
        (d / 'grid_lay.json').write_text(json.dumps(lay))
        pr = pr0
        for k, v in (('set', SETS[key]['name']), ('layer', desc), ('n', str(len(lay))), ('cols', f'{cols} × {cols}'),
                     ('extra', CLEAN_EXTRA.get(layer, ''))):
            pr = pr.replace('{' + k + '}', v)
        (d / 'grid_prompt.txt').write_text(pr)
        print(d / 'grid_in.png', len(lay), 'khung, ×', round(sc, 2))


def cut_grid(d, run):
    """-> {khung: (ảnh RGBA cỡ thật, ox, oy)}; ox/oy = gốc ảnh so với gốc khung khuôn."""
    lay = json.loads((d / 'grid_lay.json').read_text())
    cx = Image.open(d / f'codex_{run}.png').convert('RGBA')
    cs, cols = lay[0].get('cs', CELL), lay[0].get('cols', COLS)
    s = cx.width / (cs * cols)
    keyed = A.W.P.key(cx)
    out = {}
    for e in lay:
        c = e['cell']
        x0, y0 = (c % cols) * cs, (c // cols) * cs
        cell = keyed.crop(tuple(round(v * s) for v in (x0, y0, x0 + cs, y0 + cs)))
        cell = A.big_parts(cell)
        sc = e.get('s', S)
        k = 1 / (sc * s)
        small = cell.resize((round(cell.width * k), round(cell.height * k)), Image.BOX)
        small = A.W.clean_edge(small, blur=0.5, lo=40, hi=220)
        bb = small.getbbox()
        # gốc khung khuôn trong ô (toạ độ cỡ thật)
        fx, fy = (e['px'] - x0) / sc, (e['py'] - y0) / sc
        out[e['frame']] = (small.crop(bb), round(bb[0] - fx), round(bb[1] - fy))
    return out


def pack(ims, width=1024):
    """Xếp kệ: [(w, h)] -> [(x, y)], cao tấm."""
    pos, x, y, row = [], 0, 0, 0
    for w, h in ims:
        if x + w > width:
            x, y, row = 0, y + row + 2, 0
        pos.append((x, y))
        x += w + 2
        row = max(row, h)
    return pos, y + row


def write_meta(path, sid, size, kind, frames, acts):
    b = struct.pack('>BIHHB', 3, sid, size[0], size[1], kind)
    b += struct.pack('>H', len(frames)) + b''.join(struct.pack('>HHHH', *f) for f in frames)
    b += struct.pack('>B', len(acts))
    for i, steps in enumerate(acts):
        b += struct.pack('>BHHB', i, 168, 162, len(steps)) + b''.join(struct.pack('>Hhh', *s) for s in steps)
    path.write_bytes(b)


def cut(key, layer, run, over, sub=None):
    g, tpl, icon, new, desc = layer_info(key, layer)
    frames, acts, img, kind = C.meta(tpl)
    base = HERE / 'ai' / key / 'sheet' / layer / (sub or '')
    got = {}
    for d in sorted(base.glob('g*')):
        got.update(cut_grid(d, over.get(d.name, run)))
    ims = [got[i][0] if i in got else Image.new('RGBA', (0, 0)) for i in range(len(frames))]
    pos, h = pack([im.size for im in ims])
    sheet = Image.new('RGBA', (1024, h))
    nf = []
    for im, (x, y) in zip(ims, pos):
        if im.width:
            sheet.alpha_composite(im, (x, y))
        nf.append((x, y, im.width, im.height))
    nacts = [[(fi, dx + got[fi][1], dy + got[fi][2]) if fi in got else (fi, dx, dy) for fi, dx, dy in steps] for steps in acts]
    out = HERE / 'ai' / key / 'sheet' / 'out'
    out.mkdir(parents=True, exist_ok=True)
    sheet.save(out / f'{new}.png')
    write_meta(out / f'{new + 99}.meta.bytes', new, sheet.size, kind, nf, nacts)
    print(out / f'{new}.png', sheet.size, len(got), 'khung')
    board(key, layer, run)


def board(key, layer, run):
    g, tpl, icon, new, desc = layer_info(key, layer)
    C.EXTRA = [HERE / 'ai' / key / 'sheet' / 'out']
    C._cache.pop(new, None)
    body = [99000, 60300] if g == 'nam' else [99000, 60100]
    sb = list(SETS[key]['stand_base'][g])
    i = layer_row(key, layer)[1]
    nb = sb[:i] + [new] + sb[i + 1:]
    rows = [('101 ' + str(tpl), body + sb), ('mới ' + str(new), body + nb), ('chỉ lớp mới', [new]), ('chỉ lớp 101', [tpl])]
    poses = [(a, s) for a in range(10) for s in range(len(C.meta(tpl)[1][a]))]
    sc = 2
    cw, ch = (168 + 2 * C.M) * sc, (162 + 2 * C.M) * sc
    B = Image.new('RGB', (cw * len(poses), (ch + 24) * len(rows)), (214, 214, 214))
    dr = ImageDraw.Draw(B)
    for r, (label, layers) in enumerate(rows):
        dr.text((4, r * (ch + 24) + 4), label, fill=(0, 0, 0), font=A.FONT)
        for c, (a, s) in enumerate(poses):
            im = C.compose(layers, a, s, sc)
            B.paste(im, (c * cw, r * (ch + 24) + 24), im)
            if r == 0:
                dr.text((c * cw + 60, 4), f'{a}.{s}', fill=(0, 0, 0), font=A.FONT)
    f = HERE / 'ai' / key / 'sheet' / f'board_{layer}_{run}.png'
    B.save(f)
    print(f)


if __name__ == '__main__':
    cmd, args = sys.argv[1], sys.argv[2:]
    if cmd == 'gridin':
        gridin(args[0], args[1])
    elif cmd == 'cleanin':
        over = dict(a.split('=') for a in args[3:])
        cleanin(args[0], args[1], int(args[2]), {k: int(v) for k, v in over.items()})
    elif cmd == 'freshin':
        freshin(args[0], args[1])
    elif cmd == 'bigin':
        bigin(args[0], args[1])
    elif cmd == 'cut':
        sub = 'big' if 'big' in args[3:] else None
        over = dict(a.split('=') for a in args[3:] if '=' in a)
        cut(args[0], args[1], int(args[2]), {k: int(v) for k, v in over.items()}, sub)
    else:
        sys.exit(__doc__)
