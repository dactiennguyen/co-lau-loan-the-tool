"""Icon túi của thú cưng mới (9310 Linh Điểu, 9311 Thần Long, 9312 Kim Thiềm), vẽ bằng Codex từ icon thú gốc.

Icon thú gốc (i239 Chồn, i240 Dơi, i241 Slime) là ô 96×96 khung tím (khung chung của 65 icon i210–i269, i331–i337):
viền ngoài 5 px tím, vành sáng, lòng ô gradient trắng – tím nhạt; hình thú cận cảnh to, bị lòng ô xén thẳng (cách mép 7 px).

  /usr/bin/python3 pet_icon.py frame          ai/icons/frame_empty.png (khung trống) + clip.png (lòng ô hình được vẽ)
  /usr/bin/python3 pet_icon.py in <khoá>      ai/icons/<khoá>_in.png (hình icon gốc ×2 trên magenta), _ref.png, _prompt.txt
  ./codex_icon.sh <khoá> <lần>                Codex, MỘT lần chạy một lúc -> ai/icons/codex_<khoá>_<lần>.png
  /usr/bin/python3 pet_icon.py cut <khoá> <lần>…   -> ai/icons/icon_<khoá>_<lần>.png + icons_<khoá>_3x.png / _1x.png + số đo
  /usr/bin/python3 pet_icon.py pick <khoá> <lần>   chép icon chọn thành ai/icons/i<số icon>.png (wire.py --icons dùng)
"""
import colorsys
import statistics as st
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ITEMS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'items'
D = HERE / 'ai' / 'icons'
sys.path.insert(0, str(ROOT / 'design' / 'mob-art'))
sys.path.insert(0, str(ROOT / 'design' / 'map-art'))
import mob_build as B  # noqa: E402
import postfix as P  # noqa: E402
import pet_art as A  # noqa: E402

MAG = (255, 0, 255, 255)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 14)
FRAME_ICONS = [n for n in list(range(210, 270)) + [331, 332, 333, 334, 335, 337] if n != 213]
ICON_INK_PX = (2, 3)   # icon gốc: viền ~2 px (tấm thú 3–4 px)
INSET = 7          # hình icon gốc bắt đầu ở điểm cách mép 7 px (đo i239/i240/i241: 0 điểm khác khung ở 4–6 px)

ICONS = {
    'linh_dieu': dict(id=9310, icon=343, base_icon=240, base_name='Dơi nhỏ', name='Linh Điểu',
                      base_view='the head with its big ears and both wings spread wide behind it, cut by the bottom edge',
                      new_view='the head with its crest plumes and both layered wings spread wide behind it in place of '
                               'the bat wings, cut by the bottom edge',
                      short='a crimson + gold spirit bird: three crest plumes, cream breast with a scale pattern, '
                            'layered crimson wings with gold tips, gold beak, teal-gold eye spots on the tail plumes'),
    'than_long': dict(id=9311, icon=344, base_icon=239, base_name='Chồn nhỏ', name='Thần Long',
                      base_view='the sleepy head and front body facing right, cut by the bottom and left edges',
                      new_view='the sleepy head and front body facing right, cut by the bottom and left edges',
                      short='a chibi jade-green Eastern baby dragon: two curved golden horns, flowing golden mane, '
                            'cream belly plates, short curled whiskers, sleepy half-closed eyes, gold dorsal fins',
                      # lần 1: vảy chấm li ti thành sạn, mõm dài khác mặt Chồn
                      extra='- a round chibi face with a short snout, as round as the weasel\'s face; the scales are a few '
                            'large soft shapes drawn with thin dark-green lines, never tiny dots or a dotted texture;\n'),
    'kim_thiem': dict(id=9312, icon=345, base_icon=241, base_name='Slime', name='Kim Thiềm',
                      base_view='the whole round body seen from the front, filling the icon',
                      new_view='the whole round toad seen from the front, filling the icon in the same way',
                      short='a round gold-bronze lucky money toad: big dark eyes, golden warts with small highlights, '
                            'pale belly, red string of coins around the neck, a gold coin with a square hole held in '
                            'the mouth, pink cheeks',
                      # lần 1: mắt tím của Slime, đồng xu trên miệng nhỏ như cục u
                      extra='- the eyes dark brown-black with white gloss dots as in ref.png, never purple; the gold coin '
                            'held in the mouth big and clear, round with a square hole in the middle, like in ref.png;\n'),
}


def frame_icons():
    return [Image.open(ITEMS / f'i{n}.png').convert('RGBA') for n in FRAME_ICONS]


def cmd_frame():
    """Khung trống: điểm mà ≥ 85 % icon cùng khung trùng nhau (±2) lấy trung vị; lòng ô (luôn bị hình che một phần)
    khớp mặt bậc hai theo các điểm lòng ô đã biết. clip.png: lòng ô cách mép ≥ 7 px, góc bo theo khung."""
    ims = [im.load() for im in frame_icons()]
    out = Image.new('RGBA', (96, 96))
    o = out.load()
    known, inner = {}, []
    for y in range(96):
        for x in range(96):
            ps = [im[x, y] for im in ims]
            m = tuple(int(st.median(p[i] for p in ps)) for i in range(4))
            if sum(1 for p in ps if max(abs(p[i] - m[i]) for i in range(4)) <= 2) >= 0.85 * len(ps):
                known[x, y] = m
                if min(x, 95 - x, y, 95 - y) >= INSET + 1:
                    inner.append((x, y, m))
    feats = lambda x, y: (1, x, y, x * x, y * y, x * y)
    n = 6
    A = [[0.0] * (n + 3) for _ in range(n)]
    for x, y, m in inner:
        f = feats(x / 95, y / 95)
        for i in range(n):
            for j in range(n):
                A[i][j] += f[i] * f[j]
            for c in range(3):
                A[i][n + c] += f[i] * m[c]
    for i in range(n):
        piv = max(range(i, n), key=lambda r: abs(A[r][i]))
        A[i], A[piv] = A[piv], A[i]
        for r in range(n):
            if r != i:
                k = A[r][i] / A[i][i]
                A[r] = [a - k * b for a, b in zip(A[r], A[i])]
    coef = [[A[i][n + c] / A[i][i] for c in range(3)] for i in range(n)]
    fit = lambda x, y: [sum(f[i] * coef[i][c] for i in range(n)) for f in [feats(x / 95, y / 95)] for c in range(3)]
    err = st.mean(abs(fit(x, y)[c] - m[c]) for x, y, m in inner for c in range(3))
    for y in range(96):
        for x in range(96):
            o[x, y] = known.get((x, y)) or tuple(max(0, min(255, round(v))) for v in fit(x, y)) + (255,)
    D.mkdir(parents=True, exist_ok=True)
    out.save(D / 'frame_empty.png')
    # lòng ô: hợp các điểm mà icon nào đó khác khung (có hình), trong vùng cách mép ≥ 7, lấp kín theo hàng/cột
    clip = Image.new('L', (96, 96), 0)
    ImageDraw.Draw(clip).rounded_rectangle((INSET, INSET, 95 - INSET, 95 - INSET), radius=3, fill=255)
    used = Image.new('L', (96, 96), 0)
    u = used.load()
    for im in frame_icons():
        p = im.load()
        for y in range(96):
            for x in range(96):
                if max(abs(p[x, y][i] - o[x, y][i]) for i in range(3)) > 20:
                    u[x, y] = 255
    outside = ImageChops.subtract(used, clip).getbbox()
    clip.save(D / 'clip.png')
    print('khung trống: lòng ô khớp mặt bậc hai, sai số trung bình %.2f; hình icon ra ngoài lòng ô: %s' % (err, outside))


def content(n, bg):
    """Hình thú của icon gốc (khác khung trống > 14) trong lòng ô, nền magenta; kèm mask."""
    ic = Image.open(ITEMS / f'i{n}.png').convert('RGBA')
    clip = Image.open(D / 'clip.png').convert('L')
    m = ImageChops.difference(ic.convert('RGB'), bg.convert('RGB')).convert('L').point(lambda v: 255 if v > 14 else 0)
    m = m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    m = ImageChops.multiply(m, clip)
    out = Image.new('RGBA', (96, 96), MAG)
    out.paste(ic, (0, 0), m)
    return out, m


def cmd_in(key):
    s = ICONS[key]
    bg = Image.open(D / 'frame_empty.png').convert('RGBA')
    c, _ = content(s['base_icon'], bg)
    c.resize((192, 192), Image.LANCZOS).save(D / f'{key}_in.png')
    # ref: dáng đứng Codex đã chọn (độ phân giải lớn, nền magenta), thu về cạnh dài 640
    ref = Image.open(HERE / 'ai' / key / 'stand_out.png').convert('RGB')
    k = 640 / max(ref.size)
    ref.resize((round(ref.width * k), round(ref.height * k)), Image.LANCZOS).save(D / f'{key}_ref.png')
    pr = (HERE / 'prompts' / 'icon.txt').read_text()
    for f in ('name', 'base_name', 'base_view', 'new_view', 'short'):
        pr = pr.replace('{' + f + '}', s[f])
    pr = pr.replace('{extra}', s.get('extra', ''))
    (D / f'{key}_prompt.txt').write_text(pr)
    print(D / f'{key}_in.png', D / f'{key}_ref.png', D / f'{key}_prompt.txt')


def stats(img, clip):
    """Số đo hình trong lòng ô: viền (điểm hình kề điểm nền nằm trong lòng ô, bỏ chỗ bị khung xén) V/S + dày (điểm
    V < 0,32 liền nhau từ nền vào, 4 hướng), thân (B.measure_img), sạn."""
    px, cp = img.load(), clip.load()
    W, H = img.size
    solid = lambda x, y: 0 <= x < W and 0 <= y < H and px[x, y][3] >= 200
    open_bg = lambda x, y: 0 <= x < W and 0 <= y < H and cp[x, y] and px[x, y][3] < 200
    vs, ss = [], []
    runs = []
    for y in range(H):
        for x in range(W):
            if not solid(x, y):
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                if open_bg(x + dx, y + dy):
                    # icon gốc có quầng sáng 1–2 px ngoài nét viền: lấy điểm tối nhất trong 4 px đầu tính từ nền
                    seq = [(x - dx * i, y - dy * i) for i in range(4) if solid(x - dx * i, y - dy * i)]
                    hsv = [colorsys.rgb_to_hsv(*(q / 255 for q in px[q2][:3])) for q2 in seq]
                    h, sat, v = min(hsv, key=lambda c: c[2])
                    vs.append(v)
                    ss.append(sat)
                    n, i = 0, next((j for j, c in enumerate(hsv) if c[2] < 0.32), None)
                    if i is not None:
                        xx, yy = x - dx * i, y - dy * i
                        while solid(xx, yy) and colorsys.rgb_to_hsv(*(q / 255 for q in px[xx, yy][:3]))[2] < 0.32:
                            n, xx, yy = n + 1, xx - dx, yy - dy
                        runs.append(n)
    r = B.measure_img(img)
    return dict(edge_v=st.median(vs) if vs else 0, edge_s=st.median(ss) if ss else 0, px=st.median(runs) if runs else 0,
                fill_v=r['fill_v'], fill_s=r['fill_s'], dark=r['dark'], colours=r['colours'], grain=B.grain(img))


HEAD = 'icon          viền V  S   dày | thân V  S   | tối  | màu | sạn'


def row(name, r):
    return (f"{name:12}  {r['edge_v']:.2f} {r['edge_s']:.2f} {r['px']:3.0f} | {r['fill_v']:.2f} {r['fill_s']:.2f} | "
            f"{r['dark']:.2f} | {r['colours']:3} | {r['grain']:.2f}")


def cmd_cut(key, runs):
    """Mỗi lần chạy: bỏ magenta, thu BOX cả ảnh về 96 (ảnh Codex là bản sửa của icon_in, cùng bố cục), xén theo lòng ô,
    đặt lên khung trống -> icon_<khoá>_<lần>.png; bảng ×3 và ×1 cạnh icon gốc; số đo cạnh icon gốc."""
    s = ICONS[key]
    bg = Image.open(D / 'frame_empty.png').convert('RGBA')
    clip = Image.open(D / 'clip.png').convert('L')
    orig = Image.open(ITEMS / f"i{s['base_icon']}.png").convert('RGBA')
    oc, om = content(s['base_icon'], bg)
    oc.putalpha(om)
    print(HEAD)
    ro = stats(oc, clip)
    base_grain = ro['grain']
    print(row(f"gốc i{s['base_icon']}", ro))
    tiles = [(f"gốc i{s['base_icon']}", orig)]
    for run in runs:
        out = Image.open(D / f'codex_{key}_{run}.png').convert('RGBA')
        keyed = P.key(out)
        B.fill_holes(keyed, 40, 400)
        small = keyed.resize((96, 96), Image.BOX)
        a = small.getchannel('A').filter(ImageFilter.GaussianBlur(0.5))
        a = a.point(lambda v: 0 if v < 40 else 255 if v > 220 else round((v - 40) * 255 / 180))
        small.putalpha(a)
        solid_colour(small)
        # màu: Codex tô icon tươi và sáng hơn tấm thú (Linh Điểu lần 1: thân V 0,91 S 0,78, tấm 0,72 / 0,64; icon gốc
        # V 0,49–0,61): kéo thân về số đo khung 0 của tấm mới; nét: viền + nét trong tối đậm cùng màu thân như tấm (ink)
        tgt = sheet_fill(s['id'])
        r = B.measure_img(small)
        sm = min(1.0, tgt['fill_s'] / r['fill_s'])
        vm = min(1.0, round(tgt['fill_v'] / r['fill_v'], 3))
        B.adjust(small, sm, 1.0, vm, 1)
        # sạn: làm mịn mảng phẳng tới mức icon gốc (+1), tối đa 3 lần, trước khi tô nét
        for _ in range(3):
            if B.grain(small) <= base_grain + 1:
                break
            B.smooth_flat(small)
        A.INK_PX = ICON_INK_PX
        A.ink(small)
        small.putalpha(ImageChops.multiply(small.getchannel('A'), clip))
        ic = bg.copy()
        ic.alpha_composite(small)
        ic.save(D / f'icon_{key}_{run}.png')
        print(row(f'lần {run}', stats(small, clip)))
        tiles.append((f'lần {run}', ic))
    c = Image.new('RGBA', (len(tiles) * 300, 320), (255, 255, 255, 255))
    dr = ImageDraw.Draw(c)
    for i, (label, t) in enumerate(tiles):
        c.alpha_composite(t.resize((288, 288), Image.NEAREST), (i * 300, 26))
        dr.text((i * 300 + 4, 4), label, fill=(0, 0, 0, 255), font=FONT)
    c.save(D / f'icons_{key}_3x.png')
    c1 = Image.new('RGBA', (len(tiles) * 110, 110), (60, 60, 60, 255))
    for i, (_, t) in enumerate(tiles):
        c1.alpha_composite(t, (i * 110 + 7, 7))
    c1.save(D / f'icons_{key}_1x.png')
    print(D / f'icons_{key}_3x.png')


def sheet_fill(n):
    """Số đo thân khung 0 của tấm mới (ai/<khoá>/out/pet_<mã>.png)."""
    key = next(k for k, s in ICONS.items() if s['id'] == n)
    d, im, _ = A.frames_of(str(HERE / 'ai' / key / 'out' / f'pet_{n}.png'), str(HERE / 'ai' / key / 'out' / f'pet_{n}.pet.bytes'))
    return B.measure_img(A.figure(A.frames_of_sheet(d, im, 0)))


def solid_colour(im, r=2):
    """Điểm bán trong suốt ở mép lấy màu điểm đặc gần nhất (không viền hồng magenta)."""
    W, H = im.size
    src, px = im.copy().load(), im.load()
    for y in range(H):
        for x in range(W):
            a = src[x, y][3]
            if 0 < a < 250:
                best = None
                for d in range(1, r + 1):
                    for yy in range(max(0, y - d), min(H, y + d + 1)):
                        for xx in range(max(0, x - d), min(W, x + d + 1)):
                            if src[xx, yy][3] >= 250:
                                dd = (xx - x) ** 2 + (yy - y) ** 2
                                if best is None or dd < best[0]:
                                    best = (dd, src[xx, yy])
                    if best:
                        break
                if best:
                    px[x, y] = best[1][:3] + (a,)


def cmd_pick(key, run):
    s = ICONS[key]
    src = D / f'icon_{key}_{run}.png'
    dst = D / f"i{s['icon']}.png"
    Image.open(src).save(dst)
    print(dst)


def cmd_board():
    """Bảng ba icon đã chọn cạnh ba icon gốc, ×3 và ×1."""
    pairs = []
    for key, s in ICONS.items():
        pairs.append((f"i{s['base_icon']} gốc", ITEMS / f"i{s['base_icon']}.png"))
        pairs.append((f"i{s['icon']} {s['name']}", D / f"i{s['icon']}.png"))
    c = Image.new('RGBA', (len(pairs) * 300, 320), (255, 255, 255, 255))
    dr = ImageDraw.Draw(c)
    c1 = Image.new('RGBA', (len(pairs) * 110, 110), (60, 60, 60, 255))
    for i, (label, p) in enumerate(pairs):
        t = Image.open(p).convert('RGBA')
        c.alpha_composite(t.resize((288, 288), Image.NEAREST), (i * 300, 26))
        dr.text((i * 300 + 4, 4), label, fill=(0, 0, 0, 255), font=FONT)
        c1.alpha_composite(t, (i * 110 + 7, 7))
    c.save(D / 'icons_all_3x.png')
    c1.save(D / 'icons_all_1x.png')
    print(D / 'icons_all_3x.png', D / 'icons_all_1x.png')


if __name__ == '__main__':
    cmd, args = (sys.argv[1] if len(sys.argv) > 1 else ''), sys.argv[2:]
    if cmd == 'frame':
        cmd_frame()
    elif cmd == 'in':
        cmd_in(args[0])
    elif cmd == 'cut':
        cmd_cut(args[0], [int(a) for a in args[1:]])
    elif cmd == 'pick':
        cmd_pick(args[0], int(args[1]))
    elif cmd == 'board':
        cmd_board()
    else:
        print(__doc__)
