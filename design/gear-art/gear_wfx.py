"""Hiệu ứng sáng cho vũ khí mới (docs/app/character-sprites.md#hiệu-ứng-vũ-khí): wfx_<meta mới>.json + 5 ảnh, dựng từ wfx của
vũ khí 101 làm khuôn (cùng khung, cùng (dx, dy) trừ phần dời theo hình vẽ mới, gear_sheet.py).

  python3 gear_wfx.py build <bộ> [khuôn 89100] [mới 89400]
      -> ai/<bộ>/wfx/wfx_<mới + 99>.json, _glow.png, _near.png (dựng lại từ khung mới), _fire/_lightning/_frost.png (của khuôn)
  python3 gear_wfx.py patch <bộ> <khuôn> <mới> <khung ...>   -> chỉ vá các khung đó trong ai/<bộ>/wfx (giữ ảnh hệ)
  python3 gear_wfx.py preview <bộ> [khuôn] [mới]   -> ai/<bộ>/wfx/preview.png (bậc 1–4 × lửa/sét/băng, khuôn và mới)

Công thức ảnh, đo trên wfx_89199 (06/12):
- near = 255 − 5 × khoảng cách Chebyshev tới điểm alpha ≥ 128 của khung (nới nearPad), sai lệch trung bình 0,3/255;
- glow = (alpha ≥ 128) nới MaxFilter 7, GaussianBlur 3, × 2 (nới glowPad), sai lệch trung bình 1,5/255;
- món có tay nằm trước cán (haft.HELD): cả hai ảnh bằng 0 ở nắm tay (clear_hand).
Toạ độ của khuôn: origin vòng hệ theo góc khung 0, affine đổi khung 0 -> khung i, origin smear và điểm sao theo góc khung i (điểm
ảnh tấm). Khung mới i dời o_i = (dx mới − dx khuôn, dy mới − dy khuôn) nên: origin vòng −o_0, affine c' = A·o_0 + c − o_i,
origin smear và sao −o_i.
"""
import json
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

import compose as C
import haft

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
VFX = ROOT / 'games/Assets/GameAssets/vfx/world'
ELEMENTS = ('fire', 'lightning', 'frost')
TIER_RGB = (None, 0x46B0FF, 0xC864FF, 0xFFB028, 0xFF562E)   # WeaponFxSpec.TierColors
TIER_STRENGTH = (0, 0.7, 0.8, 0.9, 1.0)
GLOW_SCALE, EDGE_MAX, KEEP_SOFT, KEEP_WIDTH = 0.8, 255, 15, 30


def source(meta):
    out = HERE / 'ai' / '_wfx_src' / f'wfx_{meta}.json'
    if not out.exists():
        out.parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(['node', '--experimental-strip-types', str(HERE / 'wfx_decode.ts'), str(VFX / f'wfx_{meta}.dat.bytes'), str(out)],
                       check=True, cwd=ROOT)
    return json.loads(out.read_text())


def installed(meta):
    """wfx_<meta> đang cài trong games/ (giải mã mỗi lần, không giữ bản chép)."""
    with tempfile.TemporaryDirectory() as tmp:
        out = Path(tmp) / 'wfx.json'
        subprocess.run(['node', '--experimental-strip-types', '--no-warnings', str(HERE / 'wfx_decode.ts'), str(VFX / f'wfx_{meta}.dat.bytes'), str(out)],
                       check=True, cwd=ROOT, stdout=subprocess.DEVNULL)
        return json.loads(out.read_text())


def chebyshev(mask, W, H):
    INF = 10 ** 9
    D = [0 if m else INF for m in mask]
    for y in range(H):
        for x in range(W):
            v = D[y * W + x]
            for dx, dy in ((-1, 0), (-1, -1), (0, -1), (1, -1)):
                xx, yy = x + dx, y + dy
                if 0 <= xx < W and 0 <= yy < H and D[yy * W + xx] + 1 < v:
                    v = D[yy * W + xx] + 1
            D[y * W + x] = v
    for y in range(H - 1, -1, -1):
        for x in range(W - 1, -1, -1):
            v = D[y * W + x]
            for dx, dy in ((1, 0), (1, 1), (0, 1), (-1, 1)):
                xx, yy = x + dx, y + dy
                if 0 <= xx < W and 0 <= yy < H and D[yy * W + xx] + 1 < v:
                    v = D[yy * W + xx] + 1
            D[y * W + x] = v
    return D


def padded_alpha(frame_img, pad):
    a = Image.new('L', (frame_img.width + 2 * pad, frame_img.height + 2 * pad))
    a.paste(frame_img.getchannel('A'), (pad, pad))
    return a


def near_map(frame_img, pad):
    a = padded_alpha(frame_img, pad)
    W, H = a.size
    D = chebyshev([v >= 128 for v in a.getdata()], W, H)
    out = Image.new('L', (W, H))
    out.putdata([max(0, 255 - 5 * d) for d in D])
    return out


def glow_map(frame_img, pad):
    m = padded_alpha(frame_img, pad).point(lambda v: 255 if v >= 128 else 0)
    return m.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(3)).point(lambda v: min(255, v * 2))


def pack(sizes, width):
    pos, x, y, row = [], 1, 1, 0
    for w, h in sizes:
        if x + w + 1 > width:
            x, y, row = 1, y + row + 1, 0
        pos.append((x, y))
        x += w + 1
        row = max(row, h)
    return pos, y + row + 1


def clear_hand(field, key, i, pad, o):
    """Tay nằm trước cán: bỏ quầng / độ gần ở nắm tay, không thì hiệu ứng (vẽ đè lên thân) che mất bàn tay và cán lại trông đứt."""
    ox, oy = o.get(i, (0, 0))
    fist = haft.fist_of(key, i, field.size, (ox - pad, oy - pad))
    if fist is None:
        return field
    return ImageChops.multiply(field, ImageChops.invert(fist.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(1))))


def offsets(old, new):
    """khung -> (ox, oy): góc khung mới so với góc khung khuôn (cùng bước của cùng động tác)."""
    _, oa, _, _ = C.meta(old)
    _, na, _, _ = C.meta(new)
    o = {}
    for sa, sb in zip(oa, na):
        for (f, dx, dy), (f2, dx2, dy2) in zip(sa, sb):
            assert f == f2
            d = (dx2 - dx, dy2 - dy)
            assert o.setdefault(f, d) == d, (f, o[f], d)
    return o


def page(ims, width):
    """Xếp các ô L thành một trang -> (trang, rect từng ô)."""
    pos, h = pack([im.size for im in ims], width)
    out = Image.new('L', (width, h))
    for im, p in zip(ims, pos):
        out.paste(im, p)
    return out, [[p[0], p[1], im.width, im.height] for im, p in zip(ims, pos)]


def fixes(key):
    """khung -> affine thay cho affine của khuôn (frames.py của món dùng cùng file)."""
    f = HERE / 'ai' / key / 'affine_fix.json'
    return {int(i): A for i, A in json.loads(f.read_text())['affine'].items()} if f.exists() else {}


def placement(key, src, o):
    """Từng khung: affine khung 0 -> khung i và các điểm sao +16, đổi từ toạ độ khung khuôn sang khung mới."""
    fixed, o0, out = fixes(key), o.get(0, (0, 0)), []
    stars = [(p['x'] - o0[0], p['y'] - o0[1]) for p in src['subs'][0].get('flash') or []]
    for i, s in enumerate(src['subs']):
        oi = o.get(i, (0, 0))
        affine, flash = fixed.get(i, s.get('affine')), json.loads(json.dumps(s.get('flash')))
        if affine:
            a, b, c, d, e, f = affine
            affine = [a, b, round(a * o0[0] + b * o0[1] + c - oi[0], 5), d, e, round(d * o0[0] + e * o0[1] + f - oi[1], 5)]
        if i in fixed and flash:                     # affine riêng: sao đi theo affine đó từ khung 0, không theo khung của khuôn
            a, b, c, d, e, f = affine
            for (x, y), p in zip(stars, flash):
                p['x'], p['y'] = round(a * x + b * y + c, 2), round(d * x + e * y + f, 2)
        else:
            for p in flash or []:
                p['x'], p['y'] = round(p['x'] - oi[0], 2), round(p['y'] - oi[1], 2)
        out.append((affine, flash))
    return out


def build(key, old=89100, new=89400):
    C.EXTRA = [HERE / 'ai' / key / 'sheet' / 'out']
    src = source(old + 99)
    frames, acts, img, _ = C.meta(new)
    o = offsets(old, new)
    gp, npad = src['glowPad'], src['nearPad']
    crops = [img.crop((x, y, x + w, y + h)) for x, y, w, h in frames]
    glows = [clear_hand(glow_map(c, gp), key, i, gp, o) for i, c in enumerate(crops)]
    nears = [clear_hand(near_map(c, npad), key, i, npad, o) for i, c in enumerate(crops)]
    out = HERE / 'ai' / key / 'wfx'
    out.mkdir(parents=True, exist_ok=True)
    meta = new + 99
    rects = {}
    for name, ims, width in (('glow', glows, 768), ('near', nears, 1200)):
        sheet, rects[name] = page(ims, width)
        sheet.save(out / f'wfx_{meta}_{name}.png')
    d = json.loads(json.dumps(src))
    d['weapon'], d['pageId'] = meta, new
    o0 = o.get(0, (0, 0))
    for i, (s, (affine, flash)) in enumerate(zip(d['subs'], placement(key, src, o))):
        s['glow'], s['near'] = rects['glow'][i], rects['near'][i]
        if affine:
            s['affine'] = affine
        if flash is not None:
            s['flash'] = flash
    for el in ELEMENTS:
        e = d['elements'][el]
        e['page'] = f'wfx_{meta}_{el}.png'
        for tier in e['loop'].values():
            for fr in tier:
                fr['origin'] = [round(fr['origin'][0] - o0[0], 2), round(fr['origin'][1] - o0[1], 2)]
        for fi, by_tier in e.get('smear', {}).items():
            oi = o.get(int(fi), (0, 0))
            for fr in by_tier.values():
                if fr:
                    fr['origin'] = [round(fr['origin'][0] - oi[0], 2), round(fr['origin'][1] - oi[1], 2)]
        shutil.copy(VFX / f'wfx_{old + 99}_{el}.png', out / f'wfx_{meta}_{el}.png')
    (out / f'wfx_{meta}.json').write_text(json.dumps(d, ensure_ascii=False))
    print(out / f'wfx_{meta}.json', 'khung dời:', {k: v for k, v in sorted(o.items())})


def patch(key, old, new, changed):
    """Chỉ dựng lại quầng, độ gần, affine và sao của các khung <changed>; ảnh hệ và mọi khung khác giữ nguyên từng điểm. Dùng khi
    sửa vài khung của món đã có ảnh hệ chỉnh tay (build + wfx_elements làm lại từ khuôn sẽ mất phần chỉnh đó). Đọc tấm và wfx đang
cài trong games/ làm gốc, nên chạy lệnh này trước khi chép tấm mới vào."""
    out, meta = HERE / 'ai' / key / 'wfx', new + 99
    d = installed(meta)
    was = offsets(old, new)                          # tấm đang cài
    C._cache.pop(new)
    C.EXTRA = [HERE / 'ai' / key / 'sheet' / 'out']
    now = offsets(old, new)
    frames, _, img, _ = C.meta(new)
    for name, make, pad, width in (('glow', glow_map, d['glowPad'], 768), ('near', near_map, d['nearPad'], 1200)):
        before, cells = Image.open(VFX / f'wfx_{meta}_{name}.png').convert('L'), []
        for i, (x, y, w, h) in enumerate(frames):
            u, v, cw, ch = d['subs'][i][name]
            cells.append(clear_hand(make(img.crop((x, y, x + w, y + h)), pad), key, i, pad, now) if i in changed
                         else before.crop((u, v, u + cw, v + ch)))
        sheet, rects = page(cells, width)
        sheet.save(out / f'wfx_{meta}_{name}.png')
        for s, r in zip(d['subs'], rects):
            s[name] = r
    places = placement(key, source(old + 99), now)
    for i, (affine, flash) in enumerate(places):
        s = d['subs'][i]
        if i in changed:
            if s['mode'] != 'smear' and affine:
                s['affine'] = affine
            if flash is not None:
                s['flash'] = flash
        elif s['mode'] != 'smear':
            assert s.get('affine') == affine, f'khung {i} cũng đổi chỗ: thêm vào danh sách'

    def follow(fr, i):                               # góc khung mới dời bao nhiêu thì ô hệ dời ngược bấy nhiêu
        (x, y), (x2, y2) = was.get(i, (0, 0)), now.get(i, (0, 0))
        fr['origin'] = [round(fr['origin'][0] + x - x2, 2), round(fr['origin'][1] + y - y2, 2)]

    for e in d['elements'].values():
        for tier in e['loop'].values():
            for fr in tier:
                follow(fr, 0)
        for i, by_tier in e.get('smear', {}).items():
            for fr in filter(None, by_tier.values()):
                follow(fr, int(i))
    (out / f'wfx_{meta}.json').write_text(json.dumps(d, ensure_ascii=False))
    print(out / f'wfx_{meta}.json', 'vá khung', sorted(changed))


# ---- xem trước (mô phỏng WeaponFxView: quầng thường dưới vũ khí, vòng hệ cộng sáng × keep theo ảnh độ gần) ----

def _load(meta, folder):
    d = json.loads((folder / f'wfx_{meta}.json').read_text()) if folder else source(meta)
    pages = {n: Image.open((folder or VFX) / f'wfx_{meta}_{n}.png') for n in ('glow', 'near') + ELEMENTS}
    return d, pages


def _inv(A):
    a, b, c, d, e, f = A
    det = a * e - b * d
    ia, ib, id_, ie = e / det, -b / det, -d / det, a / det
    return (ia, ib, -(ia * c + ib * f), id_, ie, -(id_ * c + ie * f))


def render(weapon, d, pages, fi, tier, element, scale=2, loop_frame=0):
    """khung vũ khí fi + hiệu ứng, ảnh RGBA cỡ khung nới 60 px mỗi phía."""
    frames, _, img, _ = C.meta(weapon)
    x, y, w, h = frames[fi]
    P = 60
    W, H = w + 2 * P, h + 2 * P
    out = Image.new('RGBA', (W, H), (40, 40, 48, 255))
    s = d['subs'][fi]
    gp, npad = d['glowPad'], d['nearPad']
    gx, gy, gw, gh = s['glow']
    rgb = TIER_RGB[tier]
    alpha = TIER_STRENGTH[tier] * GLOW_SCALE
    g = pages['glow'].crop((gx, gy, gx + gw, gy + gh)).point(lambda v: round(v * alpha))
    col = Image.new('RGBA', g.size, ((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255, 255))
    col.putalpha(g)
    out.alpha_composite(col, (P - gp, P - gp))
    out.alpha_composite(img.crop((x, y, x + w, y + h)), (P, P))
    el = d['elements'][element]
    if s['mode'] == 'smear':
        fr = (el.get('smear', {}).get(str(fi)) or {}).get(str(tier))
        A = (1, 0, 0, 0, 1, 0)
    else:
        fr = el['loop'][str(tier)][loop_frame]
        A = tuple(s['affine'])
    if fr:
        rx, ry, rw, rh = fr['rect']
        ox, oy = fr['origin']
        src = pages[element].convert('RGB').crop((rx, ry, rx + rw, ry + rh))
        # pixel (u, v) của src nằm ở toạ độ khung 0 (ox + u, oy + v) -> khung i qua A; ảnh ra: toạ độ khung i + P
        T = (A[0], A[1], A[0] * ox + A[1] * oy + A[2] + P, A[3], A[4], A[3] * ox + A[4] * oy + A[5] + P)
        fx = src.transform((W, H), Image.AFFINE, _inv(T), Image.BILINEAR)
        nx, ny, nw, nh = s['near']
        near = Image.new('L', (W, H))
        near.paste(pages['near'].crop((nx, ny, nx + nw, ny + nh)), (P - npad, P - npad))
        edge = EDGE_MAX - d['reach'][str(tier)] * d['nearStep']
        keep = near.point(lambda v: round(255 * max(0, min(1, (v - edge + KEEP_SOFT) / KEEP_WIDTH))))
        fx = ImageChops.multiply(fx, Image.merge('RGB', (keep, keep, keep)))
        rgbo = ImageChops.add(out.convert('RGB'), fx)
        out = rgbo.convert('RGBA')
    return out.resize((W * scale // 2, H * scale // 2), Image.LANCZOS) if scale != 2 else out


def preview(key, old=89100, new=89400):
    from PIL import ImageDraw
    C.EXTRA = [HERE / 'ai' / key / 'sheet' / 'out']
    folder = HERE / 'ai' / key / 'wfx'
    rows = []
    for weapon, meta, fld in ((old, old + 99, None), (new, new + 99, folder)):
        d, pages = _load(meta, fld)
        for el in ELEMENTS:
            cells = [render(weapon, d, pages, fi, t, el) for fi in (0, 3, 8) for t in (1, 4)]
            rows.append((f'{weapon} {el}', cells))
    cw = [max(r[1][i].width for r in rows) for i in range(len(rows[0][1]))]
    rh = [max(c.height for c in r[1]) for r in rows]
    B = Image.new('RGB', (sum(cw) + 4 * len(cw), sum(rh) + 20 * len(rows)), (20, 20, 24))
    dr = ImageDraw.Draw(B)
    y = 0
    for (label, cells), h in zip(rows, rh):
        dr.text((4, y + 2), label + '   (khung 0 bậc 1, 4 | khung 3 smear | khung 8)', fill=(255, 255, 255))
        x = 0
        for c, w in zip(cells, cw):
            B.paste(c, (x, y + 20))
            x += w + 4
        y += h + 20
    f = folder / 'preview.png'
    B.save(f)
    print(f)


if __name__ == '__main__':
    cmd, args = sys.argv[1], sys.argv[2:]
    nums = [int(a) for a in args[1:]]
    if cmd == 'build':
        build(args[0], *nums)
    elif cmd == 'patch':
        patch(args[0], nums[0], nums[1], set(nums[2:]))
    elif cmd == 'preview':
        preview(args[0], *nums)
    else:
        sys.exit(__doc__)
