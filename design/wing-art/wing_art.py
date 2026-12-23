"""Cánh mới theo cánh gốc của game (docs/remake/wing-pet-art.md mục 6). Khai báo ở wings.py.

  python3 wing_art.py base                     số đo 130000, 130100 (4 bức vẽ mỗi tấm) + ai/base/*.png
  python3 wing_art.py drawin|drawcut <khoá> <i>...|drawpick <khoá> <i>   dáng mới (draw_first): khung 0 trước, chọn rồi lưới
  python3 wing_art.py inputs <khoá>            ai/<khoá>/grid_in.png + grid_lay.json + grid_prompt.txt (4 bức vẽ của khuôn ×3)
     -> codex (codex_run.sh): grid_in.png -> ai/<khoá>/codex_<i>.png (2–3 lần)
  python3 wing_art.py cut <khoá> <i> [<i>...]  cắt từng lần chạy -> ai/<khoá>/cand_<i>/f<khung>.png + số đo
  python3 wing_art.py pick <khoá> f0=<i> f2=<i> f4=<i> f5=<i>   chọn bức vẽ cho từng khung -> ai/<khoá>/pick.json
  python3 wing_art.py build <khoá>             ai/<khoá>/out/<tấm>.png + <tấm+99>.fx.bytes + số đo
  python3 wing_art.py check [khoá...]          ai/check/: tấm so 1× và 3× (mới cạnh khuôn), ghép lên nhân vật mọi động tác/bước, hai hướng
  python3 wing_art.py iconin <khoá>            ai/icons/<khoá>_in.png (hình icon gốc ×2 trên magenta) + _ref.png + _prompt.txt
     -> codex (codex_icon.sh, một lần một lúc): -> ai/icons/codex_<khoá>_<i>.png
  python3 wing_art.py iconcut <khoá> <i>...    icon 96×96 trên khung ô trống -> ai/icons/icon_<khoá>_<i>.png + icons_<khoá>_3x.png
  ./mirror_check.sh <ra> <khoá ô 130000> [khoá ô 130100]   chụp trong bản sao Unity, trả tệp gốc, cmp; mirror_board.py <ra>
  python3 wire.py [--write [--world]]          gắn vào game (chưa chạy)

Cánh dùng .fx v2 của quái (mob_sheets.parse / mob_build.write_fx). Mỗi tấm 6 khung, 4 bức vẽ: khung 1 = lật khung 0, khung 3
= lật khung 2. Cánh mới giữ đúng chỗ khung trên tấm, cỡ khung và .fx của khuôn (chỉ đổi mã tấm), nên khớp lưng ở mọi động tác
như khuôn. Khung 6–11 = 3 dáng giữa vỗ mượt (flap_mid.py, tự sinh bằng cách xoay, không vẽ): load() bỏ đi, build thêm lại. Hậu kỳ: bỏ magenta, thu nhỏ BOX về cỡ thật, căn vào bóng hình khuôn (dịch tìm chồng nhiều nhất), cắt trong khung,
mép bán trong suốt lấy màu điểm đặc gần nhất (như pet_art.edge_colour), làm mịn vùng sạn. Khi build: viền ngoài vẽ lại thành
một dải trơn đều (outline_clean), vì nét Codex thu về cỡ tấm chỉ còn 1,5–2 px, chỗ mỏng chỗ đứt.
"""
import colorsys
import json
import statistics as st
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PW = ROOT / 'games' / 'Assets' / 'GameAssets' / 'pets-wings'
CH = ROOT / 'games' / 'Assets' / 'GameAssets' / 'characters'
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / 'design' / 'mob-art'))
sys.path.insert(0, str(ROOT / 'design' / 'map-art'))
sys.path.insert(0, str(ROOT / 'design' / 'pet-art'))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402
import postfix as P  # noqa: E402
import flap_mid as FM  # noqa: E402
from wings import SPECS  # noqa: E402

DRAWN = (0, 2, 4, 5)        # bức vẽ; khung 1 = lật 0, khung 3 = lật 2
MIRROR = {1: 0, 3: 2}
PAD = 20                    # lề quanh khung trong ô lưới (tấm ×2)
SCALE = 3
GREY = (205, 205, 205, 255)
MAG = (255, 0, 255, 255)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 13)


# ---------- đọc ----------

def load(n):
    # tấm trong game đã có dáng giữa vỗ mượt (flap_mid.py); khuôn để vẽ là 6 khung như game gốc
    fx = FM.strip(M.parse(PW / f'{n + 99}.fx.bytes'))
    return Image.open(PW / f'{n}.png').convert('RGBA').crop((0, 0, fx['w'], fx['h'])), fx


def load_out(key):
    s = SPECS[key]
    d = HERE / 'ai' / key / 'out'
    return Image.open(d / f"{s['sheet']}.png").convert('RGBA'), M.parse(d / f"{s['sheet'] + 99}.fx.bytes")


def frame(im, fx, i):
    x, y, w, h = fx['frames'][i]
    return im.crop((x, y, x + w, y + h))


# ---------- số đo ----------

def measure(img):
    """Viền = điểm đặc (α ≥ 230) cách nền (α < 128) ≤ 2 px; trong = còn lại. Dày viền: quét 4 hướng từ nền vào, đếm điểm tối
    hơn nửa đường V viền–thân. Tông = số màu 5 bit phủ ≥ 0,5 % hình (đại diện số tông); mép mềm = điểm 0 < α < 255 / điểm viền."""
    px = img.load()
    W, H = img.size
    ring = ((2, 0), (-2, 0), (0, 2), (0, -2), (1, 0), (-1, 0), (0, 1), (0, -1))
    edge, inner, ecol = [], [], []
    soft = 0
    for y in range(H):
        for x in range(W):
            p = px[x, y]
            if 0 < p[3] < 255:
                soft += 1
            if p[3] < 230:
                continue
            hsv = colorsys.rgb_to_hsv(*(q / 255 for q in p[:3]))
            if any(not (0 <= x + dx < W and 0 <= y + dy < H) or px[x + dx, y + dy][3] < 128 for dx, dy in ring):
                edge.append(hsv)
                ecol.append(p[:3])
            else:
                inner.append(hsv)
    solid = [p for p in img.getdata() if p[3] > 230]
    hist = {}
    for p in solid:
        k = (p[0] >> 3, p[1] >> 3, p[2] >> 3)
        hist[k] = hist.get(k, 0) + 1
    q = lambda v, f: sorted(v)[int(f * (len(v) - 1))]
    ev = st.median(v for *_, v in edge)
    fv = [v for *_, v in inner]
    fs = [s for _, s, _ in inner]
    thr = (ev + st.median(fv)) / 2
    V = lambda p: max(p[:3]) / 255
    dark_line = ev < st.median(fv)

    def run(seq):
        n, started = 0, False
        for x, y in seq:
            p = px[x, y]
            if p[3] < 128:
                if started:
                    break
                continue
            started = True
            if (V(p) < thr) == dark_line:
                n += 1
            else:
                break
        return n if started else None
    th = []
    for seqs in ([[(x, y) for x in range(W)] for y in range(H)], [[(x, y) for x in range(W - 1, -1, -1)] for y in range(H)],
                 [[(x, y) for y in range(H)] for x in range(W)], [[(x, y) for y in range(H - 1, -1, -1)] for x in range(W)]):
        th += [t for t in (run(s) for s in seqs) if t]
    return dict(
        edge_v=ev, edge_s=st.median(s for _, s, _ in edge),
        edge_rgb=tuple(int(st.median(c[i] for c in ecol)) for i in range(3)),
        fill_v=st.median(fv), fill_v25=q(fv, .25), fill_v75=q(fv, .75),
        fill_s=st.median(fs), fill_s25=q(fs, .25), fill_s75=q(fs, .75),
        dark=sum(1 for v in fv if v < 0.25) / len(fv),
        white=sum(1 for _, s, v in inner if v > 0.92 and s < 0.18) / len(inner),
        colours=len(hist), tones=sum(1 for c in hist.values() if c >= 0.005 * len(solid)),
        line_px=st.median(th) if th else 0, line_1px=sum(1 for t in th if t == 1) / max(1, len(th)),
        grain=B.grain(img), soft=soft / max(1, len(edge)), size=img.getbbox(),
    )


HEAD = 'bức vẽ        | viền V  S   màu            | trong V (p25–p75)  S (p25–p75)   | tối  trắng | màu  tông | dày 1px | sạn | mép mềm'


def row(name, r):
    return (f"{name:13} | {r['edge_v']:.2f} {r['edge_s']:.2f} {str(r['edge_rgb']):15}| {r['fill_v']:.2f} ({r['fill_v25']:.2f}–{r['fill_v75']:.2f}) "
            f"{r['fill_s']:.2f} ({r['fill_s25']:.2f}–{r['fill_s75']:.2f}) | {r['dark']:.2f} {r['white']:.2f} | {r['colours']:4} {r['tones']:3} | "
            f"{r['line_px']:.0f} {r['line_1px'] * 100:3.0f}% | {r['grain']:.2f} | {r['soft']:.2f}")


def cmd_base():
    out = HERE / 'ai' / 'base'
    out.mkdir(parents=True, exist_ok=True)
    print(HEAD)
    for n in (130000, 130100):
        im, fx = load(n)
        for i in range(6):
            f = frame(im, fx, i)
            f.save(out / f'{n}_f{i}.png')
            print(row(f'{n} f{i}', measure(f)))
        for a, b in MIRROR.items():
            fa, fb = frame(im, fx, a), frame(im, fx, b).transpose(Image.FLIP_LEFT_RIGHT)
            diff = sum(1 for p, q in zip(fa.getdata(), fb.getdata()) if p != q)
            print(f'  {n}: khung {a} khác lật khung {b} ở {diff} điểm / {fa.width * fa.height}')


# ---------- lưới cho Codex ----------

def cells_layout(fx):
    """2 × 2 ô, mỗi ô = khung khuôn + lề PAD, ×SCALE. Trả (cỡ, [(khung, ô x, y, w, h)])."""
    boxes = [fx['frames'][i] for i in DRAWN]
    cw = max(b[2] for b in boxes) + 2 * PAD
    chs = max(b[3] for b in boxes) + 2 * PAD
    # khung ảnh Codex trả về là 1:1, 3:2 hoặc 2:3: nới ô cho lưới đúng tỉ lệ gần nhất, để ảnh ra không bị đổi tỉ lệ
    ratio = min((1.0, 1.5, 2 / 3), key=lambda r: abs(r - cw / chs))
    if cw / chs < ratio:
        cw = round(chs * ratio)
    else:
        chs = round(cw / ratio)
    cells = []
    for k, i in enumerate(DRAWN):
        cells.append(dict(frame=i, cell=((k % 2) * cw, (k // 2) * chs, cw, chs)))
    return (2 * cw, 2 * chs), cells


def cmd_inputs(key):
    s = SPECS[key]
    d = HERE / 'ai' / key
    d.mkdir(parents=True, exist_ok=True)
    im, fx = load(s['base'])
    size, cells = cells_layout(fx)
    g = Image.new('RGBA', size, MAG)
    for c in cells:
        x, y, cw, ch = c['cell']
        f = frame(im, fx, c['frame'])
        c['at'] = (x + (cw - f.width) // 2, y + (ch - f.height) // 2)
        g.alpha_composite(f, c['at'])
    g = g.resize((size[0] * SCALE, size[1] * SCALE), Image.LANCZOS)
    if s.get('draw_first'):
        # ô 0 = bức vẽ khung 0 đã chọn (drawpick): dáng mới, các ô khác giữ khuôn làm chỗ giữ dáng
        x, y, cw, ch = cells[0]['cell']
        g.paste(Image.open(d / 'cell0.png').convert('RGBA').resize((cw * SCALE, ch * SCALE), Image.LANCZOS), (x * SCALE, y * SCALE))
    g.save(d / 'grid_in.png')
    json.dump(dict(size=size, cells=cells), open(d / 'grid_lay.json', 'w'))
    prompt = (HERE / 'prompts' / s.get('grid_prompt', 'grid.txt')).read_text()
    for k in ('name', 'desc', 'line', 'base_name', 'base_look'):
        prompt = prompt.replace('{' + k + '}', s.get(k, ''))
    (d / 'grid_prompt.txt').write_text(prompt)
    print(d / 'grid_in.png', g.size)


def cmd_drawin(key):
    """Bước 1 khi vẽ dáng mới (draw_first): ô 0 của lưới (khung 0 của khuôn trong ô, như grid_in) đặt giữa nền vuông ×3
    -> ai/<khoá>/draw_in.png + draw_prompt.txt. Codex vẽ dáng mới cùng chỗ, cùng gốc; drawcut lấy lại đúng ô."""
    s = SPECS[key]
    d = HERE / 'ai' / key
    d.mkdir(parents=True, exist_ok=True)
    im, fx = load(s['base'])
    size, cells = cells_layout(fx)
    x, y, cw, ch = cells[0]['cell']
    f = frame(im, fx, 0)
    S = max(cw, ch)
    ox, oy = (S - cw) // 2, (S - ch) // 2
    c = Image.new('RGBA', (S, S), MAG)
    c.alpha_composite(f, (ox + (cw - f.width) // 2, oy + (ch - f.height) // 2))
    c.resize((S * SCALE, S * SCALE), Image.LANCZOS).save(d / 'draw_in.png')
    json.dump(dict(S=S, off=(ox, oy), cell=(cw, ch)), open(d / 'draw_lay.json', 'w'))
    pr = (HERE / 'prompts' / 'draw.txt').read_text()
    for k in ('name', 'desc', 'line', 'base_name', 'root'):
        pr = pr.replace('{' + k + '}', s.get(k, ''))
    (d / 'draw_prompt.txt').write_text(pr)
    print(d / 'draw_in.png')


def cmd_drawcut(key, runs):
    """Các lần Codex bước 1 -> ô ×3 (draw_<i>_cell.png) + bảng ×3 cạnh khuôn và Phượng Hoàng (cùng cỡ tấm)."""
    s = SPECS[key]
    d = HERE / 'ai' / key
    lay = json.load(open(d / 'draw_lay.json'))
    S, (ox, oy), (cw, ch) = lay['S'], lay['off'], lay['cell']
    tiles = []
    im, fx = load(s['base'])
    tiles.append(('khuôn', frame(im, fx, 0)))
    for r in runs:
        out = Image.open(d / f'codex_draw_{r}.png').convert('RGBA').resize((S * SCALE, S * SCALE), Image.LANCZOS)
        cell = out.crop((ox * SCALE, oy * SCALE, (ox + cw) * SCALE, (oy + ch) * SCALE))
        cell.save(d / f'draw_{r}_cell.png')
        t = P.key(cell).resize((cw, ch), Image.BOX)
        main_part(t)
        clean_edge(t)
        tiles.append((f'lần {r}', t.crop(t.getbbox())))
    k = 3
    W = sum(t.width * k + 20 for _, t in tiles)
    H = max(t.height * k for _, t in tiles) + 30
    c = Image.new('RGBA', (W, H), GREY)
    dr = ImageDraw.Draw(c)
    x = 0
    for label, t in tiles:
        c.alpha_composite(t.resize((t.width * k, t.height * k), Image.NEAREST), (x, 26))
        dr.text((x + 4, 4), label, fill=(0, 0, 0, 255), font=FONT)
        x += t.width * k + 20
    c.save(d / f"draws_{'_'.join(map(str, runs))}.png")
    print(d / f"draws_{'_'.join(map(str, runs))}.png")


def cmd_drawpick(key, run):
    d = HERE / 'ai' / key
    Image.open(d / f'draw_{run}_cell.png').save(d / 'cell0.png')
    print('ô 0 =', d / f'draw_{run}_cell.png')


# ---------- hậu kỳ ----------

def edge_colour(im, r=3):
    W, H = im.size
    src, px = im.copy().load(), im.load()
    ring = sorted(((dx, dy) for dx in range(-r, r + 1) for dy in range(-r, r + 1) if dx or dy), key=lambda p: p[0] ** 2 + p[1] ** 2)
    for y in range(H):
        for x in range(W):
            c = src[x, y]
            if 0 < c[3] < 255:
                for dx, dy in ring:
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and src[xx, yy][3] == 255:
                        q = src[xx, yy]
                        px[x, y] = (q[0], q[1], q[2], c[3])
                        break
    return im


def clean_edge(im, blur=0.8, lo=30, hi=235):
    """Mép mềm như khuôn: cánh gốc khử răng cưa trên ~2 px (α 105 → 241 → 255, đo 130000/130100), mép Codex thu nhỏ chỉ
    1 px. Alpha mờ `blur` px rồi nắn dốc lo..hi; điểm mép lấy màu điểm đặc gần nhất."""
    a = im.getchannel('A').filter(ImageFilter.GaussianBlur(blur))
    a = a.point(lambda v: 0 if v < lo else 255 if v > hi else round((v - lo) * 255 / (hi - lo)))
    im.putalpha(a)
    return edge_colour(im)


def main_part(img, min_px=30):
    """Bỏ mảng rời nhỏ (vụn magenta, chấm)."""
    a = img.getchannel('A').point(lambda v: 255 if v > 60 else 0)
    W, H = img.size
    ap = a.load()
    seen = set()
    keep = Image.new('L', img.size, 0)
    kp = keep.load()
    for y in range(H):
        for x in range(W):
            if ap[x, y] and (x, y) not in seen:
                comp, stack = [], [(x, y)]
                seen.add((x, y))
                while stack:
                    cx, cy = stack.pop()
                    comp.append((cx, cy))
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < W and 0 <= ny < H and ap[nx, ny] and (nx, ny) not in seen:
                            seen.add((nx, ny))
                            stack.append((nx, ny))
                if len(comp) >= min_px:
                    for q in comp:
                        kp[q] = 255
    keep = keep.filter(ImageFilter.MaxFilter(3))
    img.putalpha(Image.composite(img.getchannel('A'), Image.new('L', img.size, 0), keep))
    return img


def best_shift(new, ref, r=14):
    """Dịch (dx, dy) để bóng hình mới chồng bóng hình khuôn nhiều nhất (IoU), thô 2 px rồi tinh 1 px."""
    sm = lambda im: im.getchannel('A').point(lambda v: 1 if v > 128 else 0)
    a, b = sm(new), sm(ref)
    W, H = a.size
    ad = list(a.getdata())
    bd = b.load()
    pts = [(i % W, i // W) for i, v in enumerate(ad) if v]
    nb = sum(b.getdata())

    def iou(dx, dy):
        inter = sum(1 for x, y in pts if 0 <= x + dx < W and 0 <= y + dy < H and bd[x + dx, y + dy])
        return inter / (len(pts) + nb - inter)
    best = max(((iou(dx, dy), dx, dy) for dx in range(-r, r + 1, 2) for dy in range(-r, r + 1, 2)))
    best = max(((iou(dx, dy), dx, dy) for dx in range(best[1] - 1, best[1] + 2) for dy in range(best[2] - 1, best[2] + 2)))
    return best


def hue_fix(img, h0, h1, vmax, s_mul, v_mul, h_to):
    """Kéo một dải sắc về màu đã duyệt: điểm có sắc trong [h0, h1] (0–1), V <= vmax và S > 0,3 -> S × s_mul, V × v_mul, sắc = h_to.
    Dùng khi Codex vẽ mảng tối ngả theo nền magenta (viền mận của bướm Điệp Vương ra tím hồng rực)."""
    img = img.copy()
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, sat, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if h0 <= h <= h1 and v <= vmax and sat > 0.3:
                r2, g2, b2 = colorsys.hsv_to_rgb(h_to, sat * s_mul, v * v_mul)
                px[x, y] = (round(r2 * 255), round(g2 * 255), round(b2 * 255), a)
    return img


def cut(key, run):
    """Một lần chạy Codex -> 4 bức vẽ cỡ khung khuôn."""
    s = SPECS[key]
    d = HERE / 'ai' / key
    lay = json.load(open(d / 'grid_lay.json'))
    out = Image.open(d / f'codex_{run}.png').convert('RGBA')
    W, H = lay['size']
    fx_, fy_ = out.width / W, out.height / H
    if abs(fx_ / fy_ - 1) > 0.03:
        raise ValueError(f'codex_{run}.png đổi tỉ lệ: {out.size} so với {W}x{H}')
    im, fx = load(s['base'])
    res = {}
    for c in lay['cells']:
        x, y, cw, ch = c['cell']
        part = out.crop((round(x * fx_), round(y * fy_), round((x + cw) * fx_), round((y + ch) * fy_)))
        # key_tight: cánh có màu hồng tím gần magenta (Tinh Hà) — P.key xoá cả đầu lông hồng; key_tight chỉ xoá nền nối mép
        keyed = B.key_tight(part) if s.get('key_tight') else P.key(part)
        if s.get('hue_fix'):
            keyed = hue_fix(keyed, *s['hue_fix'])

        def prep(k):
            """Ô Codex (đã bỏ magenta) -> cỡ ô × k, đặt giữa ô, làm sạch như nhau. Thu nhỏ BOX từ ảnh Codex gốc."""
            w, h = round(cw * k), round(ch * k)
            t = keyed.resize((w, h), Image.BOX)
            main_part(t)
            B.fill_holes(t, 6, 40)
            if B.grain(t) > s.get('grain_max', 3.0):
                B.smooth_flat(t)
            clean_edge(t)
            o = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
            o.paste(t, ((cw - w) // 2, (ch - h) // 2))
            return o
        # căn vào bóng hình khuôn trong ô; Codex hay vẽ to hơn khuôn vài %: chạm mép khung thì thu nhỏ đều (2 % mỗi lần, tới
        # 0,86) cho vừa khung có lề 1 px, để .fx giữ nguyên cỡ khung và toạ độ của khuôn
        ref = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        ref.alpha_composite(frame(im, fx, c['frame']), tuple(c['at'][i] - c['cell'][i] for i in (0, 1)))
        ax, ay = c['at'][0] - x, c['at'][1] - y
        fw, fh = fx['frames'][c['frame']][2:]
        k = 1.0
        while True:
            src = prep(k)
            sc, dx, dy = best_shift(src, ref) if s.get('align', True) else (0.0, 0, 0)
            moved = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
            moved.paste(src, (dx, dy))
            bb = moved.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox()
            fits = bb[0] >= ax + 1 and bb[1] >= ay + 1 and bb[2] <= ax + fw - 1 and bb[3] <= ay + fh - 1
            if fits or k < s.get('min_k', 0.87):   # min_k: dáng khác khuôn (bướm) cần thu nhiều hơn mới gọn trong khung
                break
            k = round(k - 0.02, 2)
        f = moved.crop((ax, ay, ax + fw, ay + fh))
        lost = 1 - sum(1 for p in f.getdata() if p[3] > 128) / max(1, sum(1 for p in moved.getdata() if p[3] > 128))
        sc = (sc, k)
        res[c['frame']] = (f, sc, (dx, dy), lost)
    return res


def fill_frame(keyed, fw, fh, grain_max=3.0, anchor='left'):
    """Dáng mới (không căn theo bóng hình khuôn được): hình Codex (đã bỏ magenta, độ phân giải cao) thu BOX cho vừa khít khung
    khuôn có lề 1 px, như mọi khung gốc (hình gốc chạm đủ 4 cạnh khung). Gốc cánh ở trái: sát mép trái, giữa theo chiều dọc."""
    bb = keyed.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    part = keyed.crop(bb)
    k = min((fw - 2) / part.width, (fh - 2) / part.height)
    w, h = max(1, round(part.width * k)), max(1, round(part.height * k))
    t = part.resize((w, h), Image.BOX)
    main_part(t)
    B.fill_holes(t, 6, 40)
    if B.grain(t) > grain_max:
        B.smooth_flat(t)
    clean_edge(t)
    o = Image.new('RGBA', (fw, fh), (0, 0, 0, 0))
    x = 1 if anchor == 'left' else (fw - w) // 2
    o.paste(t, (x, (fh - h) // 2))
    return o


def cmd_derive(key, f4run, poses):
    """Dáng mới: khung 0, 2, 5 từ CÙNG một bức vẽ (cell0.png, Codex ×3) xoay quanh tâm theo góc trục chính của khuôn
    (130100: khung 2 = khung 0 xoay −2°, rộng hơn; khung 5 = khung 0 xoay +30°, cánh dựng), khung 4 (xếp, thấy mặt sau) từ
    ô của lưới Codex lần f4run. Mọi khung vừa khít khung khuôn (fill_frame). -> cand_D/f*.png"""
    s = SPECS[key]
    d = HERE / 'ai' / key
    im, fx = load(s['base'])
    hi = P.key(Image.open(d / 'cell0.png').convert('RGBA'))
    cd = d / 'cand_D'
    cd.mkdir(exist_ok=True)
    print(HEAD)
    for i, (rot, sx) in poses.items():
        t = hi
        if sx != 1.0:
            t = t.resize((round(t.width * sx), t.height), Image.LANCZOS)
        if rot:
            t = t.rotate(rot, resample=Image.BICUBIC, expand=True)
        fw, fh = fx['frames'][i][2:]
        f = fill_frame(t, fw, fh, s.get('grain_max', 3.0))
        f.save(cd / f'f{i}.png')
        print(row(f'D f{i} ({rot}°)', measure(f)))
    lay = json.load(open(d / 'grid_lay.json'))
    out = Image.open(d / f'codex_{f4run}.png').convert('RGBA')
    W, H = lay['size']
    c = next(c for c in lay['cells'] if c['frame'] == 4)
    x, y, cw, ch = c['cell']
    kx, ky = out.width / W, out.height / H
    part = P.key(out.crop((round(x * kx), round(y * ky), round((x + cw) * kx), round((y + ch) * ky))))
    fw, fh = fx['frames'][4][2:]
    f = fill_frame(part, fw, fh, s.get('grain_max', 3.0))
    f.save(cd / 'f4.png')
    print(row(f'D f4 (lưới {f4run})', measure(f)))
    side_by_side(key, ['D'])


def cmd_posein(key, fi):
    """Dáng một khung từ bức vẽ đã duyệt: tấm 3:2, ô trái = cell0.png (mẫu, giữ nguyên), ô phải = khung fi của khuôn
    (chỗ giữ dáng) -> ai/<khoá>/pose<fi>_in.png + pose<fi>_lay.json + pose<fi>_prompt.txt."""
    s = SPECS[key]
    d = HERE / 'ai' / key
    im, fx = load(s['base'])
    ref = Image.open(d / 'cell0.png').convert('RGBA')
    C = ref.width
    f = frame(im, fx, fi)
    k = min(C * 0.8 / f.width, C * 0.8 / f.height)
    ph = f.resize((round(f.width * k), round(f.height * k)), Image.LANCZOS)
    W, H = 2 * C, round(2 * C * 2 / 3)
    c = Image.new('RGBA', (W, H), MAG)
    y0 = (H - C) // 2
    c.alpha_composite(ref, (0, y0))
    px, py = C + (C - ph.width) // 2, y0 + (C - ph.height) // 2
    c.alpha_composite(ph, (px, py))
    c.save(d / f'pose{fi}_in.png')
    json.dump(dict(size=(W, H), box=(px, py, ph.width, ph.height), k=k), open(d / f'pose{fi}_lay.json', 'w'))
    pr = (HERE / 'prompts' / 'pose.txt').read_text()
    for kk in ('name', 'desc', 'line', 'base_name'):
        pr = pr.replace('{' + kk + '}', s.get(kk, ''))
    (d / f'pose{fi}_prompt.txt').write_text(pr)
    print(d / f'pose{fi}_in.png')


def cmd_posecut(key, fi, runs):
    """Các lần Codex dáng -> cand_P<lần>/f<fi>.png (vừa khung khuôn) + cands_P*.png (các khung khác lấy cand_D)."""
    s = SPECS[key]
    d = HERE / 'ai' / key
    im, fx = load(s['base'])
    lay = json.load(open(d / f'pose{fi}_lay.json'))
    W, H = lay['size']
    print(HEAD)
    for r in runs:
        out = Image.open(d / f'codex_pose{fi}_{r}.png').convert('RGBA')
        kx, ky = out.width / W, out.height / H
        part = P.key(out.crop((round(W / 2 * kx), 0, out.width, out.height)))
        fw, fh = fx['frames'][fi][2:]
        f = fill_frame(part, fw, fh, s.get('grain_max', 3.0))
        cd = d / f'cand_P{r}'
        cd.mkdir(exist_ok=True)
        for i in DRAWN:
            src = f if i == fi else Image.open(d / 'cand_D' / f'f{i}.png')
            src.save(cd / f'f{i}.png')
        print(row(f'P{r} f{fi}', measure(f)))
    side_by_side(key, ['D'] + [f'P{r}' for r in runs])


def cmd_cut(key, runs):
    d = HERE / 'ai' / key
    s = SPECS[key]
    im, fx = load(s['base'])
    print(HEAD)
    for i in DRAWN:
        print(row(f"khuôn f{i}", measure(frame(im, fx, i))))
    for run in runs:
        res = cut(key, run)
        cd = d / f'cand_{run}'
        cd.mkdir(exist_ok=True)
        for i, (f, sc, sh, lost) in res.items():
            f.save(cd / f'f{i}.png')
            print(row(f'{run} f{i}', measure(f)), f'| IoU {sc[0]:.2f} thu {sc[1]:.2f} dịch {sh} mất {lost * 100:.1f}%')
    side_by_side(key, runs)


def side_by_side(key, runs, k=3):
    """Khuôn | các lần chạy, từng bức vẽ, ×k trên nền xám."""
    d = HERE / 'ai' / key
    s = SPECS[key]
    im, fx = load(s['base'])
    rows = []
    for i in DRAWN:
        r = [frame(im, fx, i)] + [Image.open(d / f'cand_{run}' / f'f{i}.png') for run in runs]
        rows.append(r)
    cw = max(f.width for r in rows for f in r) * k + 10
    rh = [max(f.height for f in r) * k + 10 for r in rows]
    c = Image.new('RGBA', (cw * (len(runs) + 1), sum(rh) + 20), GREY)
    dr = ImageDraw.Draw(c)
    dr.text((4, 2), 'khuôn ' + ' | '.join([str(s['base'])] + [f'lần {r}' for r in runs]), fill=(0, 0, 0, 255), font=FONT)
    y = 20
    for r, h in zip(rows, rh):
        for j, f in enumerate(r):
            c.alpha_composite(f.resize((f.width * k, f.height * k), Image.NEAREST), (j * cw + 5, y + 5))
        y += h
    c.save(d / f"cands_{'_'.join(map(str, runs))}.png")


def cmd_pick(key, picks):
    d = HERE / 'ai' / key
    p = {k: v for k, v in (a.split('=') for a in picks)}
    json.dump(p, open(d / 'pick.json', 'w'))
    print(p)


def chamfer(mask):
    """Khoảng cách (chamfer 3-4, /3 ≈ điểm ảnh) từ mỗi điểm trong mặt nạ tới nền gần nhất."""
    W, H = mask.size
    m = mask.load()
    INF = 10 ** 6
    d = [[0 if not m[x, y] else INF for x in range(W)] for y in range(H)]
    for y in range(H):
        r, up = d[y], d[y - 1] if y else None
        for x in range(W):
            if r[x]:
                v = r[x]
                if x:
                    v = min(v, r[x - 1] + 3)
                if up:
                    v = min(v, up[x] + 3, up[x - 1] + 4 if x else INF, up[x + 1] + 4 if x + 1 < W else INF)
                else:
                    v = min(v, 3)               # mép ảnh coi như nền
                r[x] = v
    for y in range(H - 1, -1, -1):
        r, dn = d[y], d[y + 1] if y + 1 < H else None
        for x in range(W - 1, -1, -1):
            if r[x]:
                v = r[x]
                if x + 1 < W:
                    v = min(v, r[x + 1] + 3)
                if dn:
                    v = min(v, dn[x] + 3, dn[x - 1] + 4 if x else INF, dn[x + 1] + 4 if x + 1 < W else INF)
                r[x] = v
    return d


def outline_clean(im, colour, width=2.4, adapt=None, ss=4, smooth=0.6, aa=0.45):
    """Viền ngoài vẽ lại thành một dải trơn đều như cánh gốc (130000: dày 3 px, 0 % chỗ 1 px, V 0,75 đều): nét Codex thu
    về cỡ tấm chỉ còn 1,5–2 px, chỗ mỏng chỗ đứt, mép răng cưa. Làm ở ×ss: bóng hình làm trơn (mờ smooth px rồi cắt
    ngưỡng), dải = điểm cách nền ≤ width px, rồi thu BOX về ×1: viền và mép khử răng cưa như vẽ vector. Màu viền = colour;
    adapt (0..1) = tỉ lệ S của viền cạnh thân trắng / nhạt (130000: 0,3 cạnh lông trắng, đủ màu cạnh lông xanh)."""
    W, H = im.size
    a = im.getchannel('A').resize((W * ss, H * ss), Image.LANCZOS)
    hi = a.filter(ImageFilter.GaussianBlur(smooth * ss)).point(lambda v: 255 if v >= 128 else 0)
    dist = chamfer(hi)
    lim = width * ss * 3
    band = Image.new('L', hi.size, 0)
    bp, hp = band.load(), hi.load()
    for y in range(H * ss):
        row = dist[y]
        for x in range(W * ss):
            if hp[x, y] and row[x] <= lim:
                bp[x, y] = 255
    # mép mềm ~2 px như gốc (α 105 → 241 → 255): mờ thêm aa px trước khi thu
    cov = hi.filter(ImageFilter.GaussianBlur(aa * ss)).resize((W, H), Image.BOX)
    bcov = band.resize((W, H), Image.BOX)
    edge_colour(im)                               # điểm mép bán trong suốt: màu điểm đặc gần nhất
    # màu thân quanh viền: trung bình các điểm thân (ngoài dải viền) trong ~5 px
    inner = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    ip, px0 = inner.load(), im.load()
    deep = hi.resize((W, H), Image.BOX).load()
    bl = bcov.load()
    for y in range(H):
        for x in range(W):
            if deep[x, y] == 255 and bl[x, y] == 0:
                ip[x, y] = px0[x, y][:3] + (255,)
    field = inner.filter(ImageFilter.BoxBlur(5)).load()
    ch, cs, cv = colorsys.rgb_to_hsv(*(c / 255 for c in colour))
    px, cp, bc = im.load(), cov.load(), bcov.load()
    for y in range(H):
        for x in range(W):
            al = cp[x, y]
            if not al:
                px[x, y] = (0, 0, 0, 0)
                continue
            t = min(1.0, bc[x, y] / al)
            oc = colour
            if adapt and t:
                f = field[x, y]
                ls = colorsys.rgb_to_hsv(*(c / 255 for c in f[:3]))[1] if f[3] else 1.0
                # viền gốc: cạnh thân trắng (S ≤ 0,1) là xám ngả màu cánh (S 0,2–0,35, V 0,62–0,78), cạnh thân màu
                # (S ≥ 0,45) là màu viền đậm (S 0,7, V 0,77): pha theo S thân quanh đó
                k = max(0.0, min(1.0, (ls - 0.1) / 0.35))
                rr, gg, bb = colorsys.hsv_to_rgb(ch, cs * (adapt + (1 - adapt) * k), cv * (0.95 + 0.05 * k))
                oc = (rr * 255, gg * 255, bb * 255)
            r, g, b, _ = px[x, y]
            px[x, y] = (round(r + (oc[0] - r) * t), round(g + (oc[1] - g) * t), round(b + (oc[2] - b) * t), al)
    return im


def cmd_build(key):
    s = SPECS[key]
    d = HERE / 'ai' / key
    pick = json.load(open(d / 'pick.json'))
    im, fx = load(s['base'])
    sheet = Image.new('RGBA', im.size, (0, 0, 0, 0))
    frames = {}
    for i in DRAWN:
        f = Image.open(d / f"cand_{pick[f'f{i}']}" / f'f{i}.png').convert('RGBA')
        if s.get('tone'):
            B.adjust(f, *s['tone'])
        if s.get('outline'):
            outline_clean(f, *s['outline'])
        frames[i] = f
    for a, b in MIRROR.items():
        frames[a] = frames[b].transpose(Image.FLIP_LEFT_RIGHT)
    for i, f in frames.items():
        x, y, w, h = fx['frames'][i]
        sheet.paste(f.crop((0, 0, w, h)), (x, y))
    out = d / 'out'
    out.mkdir(exist_ok=True)
    nfx = dict(fx, sheet=s['sheet'])
    if s.get('shift'):   # dời từng động tác (dx, dy) khi dáng mới nằm khác khối với khuôn trên lưng
        nfx['acts'] = [dict(a, steps=[[(f, x + s['shift'].get(a['id'], (0, 0))[0], y + s['shift'].get(a['id'], (0, 0))[1])
                                        for f, x, y in st] for st in a['steps']]) for a in fx['acts']]
        print('dời', s['shift'], [a['steps'] for a in nfx['acts']])
    sheet, nfx, info = FM.add(sheet, nfx)   # dáng giữa vỗ mượt, như mọi cánh trong game
    print('dáng giữa: xoay %+.3f° khớp %.3f' % (info[1], info[0]))
    sheet.save(out / f"{s['sheet']}.png")
    (out / f"{s['sheet'] + 99}.fx.bytes").write_bytes(B.write_fx(nfx))
    assert M.parse(out / f"{s['sheet'] + 99}.fx.bytes")['frames'][:FM.BASE_FRAMES] == fx['frames']
    print(HEAD)
    for i in range(6):
        print(row(f"khuôn f{i}", measure(frame(im, fx, i))))
    for i in range(6):
        print(row(f"{s['sheet']} f{i}", measure(frames[i])))
    print('ghi', out)


def cmd_slot(key, slot, dest):
    """Chép cánh mới vào ô của một cánh gốc (bản sao Unity): <ô>.png + <ô+99>.fx.bytes, mã tấm trong .fx = ô."""
    s = SPECS[key]
    slot = int(slot)
    d = HERE / 'ai' / key / 'out'
    Image.open(d / f"{s['sheet']}.png").save(Path(dest) / f'{slot}.png')
    fx = M.parse(d / f"{s['sheet'] + 99}.fx.bytes")
    (Path(dest) / f'{slot + 99}.fx.bytes').write_bytes(B.write_fx(dict(fx, sheet=slot)))
    print(key, '->', dest, slot)


# ---------- icon túi ----------

ITEMS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'items'
FRAME_ICONS = (163, 164, 188, 189, 190, 191, 192, 193, 209)     # cùng khung ô xanh xám (wing-pet-art.md mục 1)
HALO = (250, 226, 52)       # vành vàng quanh hình của i163/i164 (đo: 2 px đặc + 1 px mờ ra nền)


def icon_frame():
    """Khung ô trống 96×96: điểm mà ≥ 7/9 icon cùng khung trùng nhau (±2) lấy trung vị; lòng ô (bị hình che ở mọi icon)
    lấy mặt bậc hai khớp theo các điểm lòng ô đã biết (gradient trắng – tím nhạt, sai số ~2)."""
    ims = [Image.open(ITEMS / f'i{n}.png').convert('RGBA').load() for n in FRAME_ICONS]
    out = Image.new('RGBA', (96, 96))
    o = out.load()
    known, inner = {}, []
    for y in range(96):
        for x in range(96):
            ps = [im[x, y] for im in ims]
            m = tuple(int(st.median(p[i] for p in ps)) for i in range(4))
            if sum(1 for p in ps if max(abs(p[i] - m[i]) for i in range(4)) <= 2) >= 7:
                known[x, y] = m
                if min(x, 95 - x, y, 95 - y) >= 7:
                    inner.append((x, y, m))
    # bình phương tối thiểu: c = a0 + a1 x + a2 y + a3 x² + a4 y² + a5 xy, từng kênh
    feats = lambda x, y: (1, x, y, x * x, y * y, x * y)
    n = 6
    ata = [[0.0] * n for _ in range(n)]
    atb = [[0.0] * 3 for _ in range(n)]
    for x, y, m in inner:
        f = feats(x / 95, y / 95)
        for i in range(n):
            for j in range(n):
                ata[i][j] += f[i] * f[j]
            for c in range(3):
                atb[i][c] += f[i] * m[c]
    # giải Gauss
    A = [ata[i][:] + atb[i][:] for i in range(n)]
    for i in range(n):
        piv = max(range(i, n), key=lambda r: abs(A[r][i]))
        A[i], A[piv] = A[piv], A[i]
        for r in range(n):
            if r != i:
                k = A[r][i] / A[i][i]
                A[r] = [a - k * b for a, b in zip(A[r], A[i])]
    coef = [[A[i][n + c] / A[i][i] for c in range(3)] for i in range(n)]
    fit = lambda x, y: [sum(f[i] * coef[i][c] for i in range(n)) for c in range(3) for f in [feats(x / 95, y / 95)]]
    err = st.mean(abs(fit(x, y)[c] - m[c]) for x, y, m in inner for c in range(3))
    for y in range(96):
        for x in range(96):
            if (x, y) in known:
                o[x, y] = known[x, y]
            else:
                f = feats(x / 95, y / 95)
                o[x, y] = tuple(max(0, min(255, round(sum(f[i] * coef[i][c] for i in range(n))))) for c in range(3)) + (255,)
    return out, err


def icon_content(n, bg):
    """Hình món của icon gốc (khác khung trống > 14) trên nền magenta."""
    from PIL import ImageChops
    ic = Image.open(ITEMS / f'i{n}.png').convert('RGBA')
    m = ImageChops.difference(ic.convert('RGB'), bg.convert('RGB')).convert('L').point(lambda v: 255 if v > 14 else 0)
    m = m.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MinFilter(3))
    out = Image.new('RGBA', (96, 96), MAG)
    out.paste(ic, (0, 0), m)
    return out, m


def cmd_iconin(key):
    """ai/icons/<khoá>_in.png (hình icon gốc ×2 trên magenta), <khoá>_ref.png (khung 2 của tấm mới ×2), prompt."""
    s = SPECS[key]
    d = HERE / 'ai' / 'icons'
    d.mkdir(parents=True, exist_ok=True)
    bg, err = icon_frame()
    bg.save(d / 'frame_empty.png')
    print('khung trống: lòng ô khớp mặt bậc hai, sai số trung bình', round(err, 2))
    c, _ = icon_content(s['icon_base'], bg)
    c.resize((192, 192), Image.LANCZOS).save(d / f'{key}_in.png')
    im, fx = load_out(key)
    f = frame(im, fx, s.get('icon_frame', 2))
    ref = Image.new('RGBA', (f.width * 2 + 40, f.height * 2 + 40), MAG)
    ref.alpha_composite(f.resize((f.width * 2, f.height * 2), Image.LANCZOS), (20, 20))
    ref.save(d / f'{key}_ref.png')
    pr = (HERE / 'prompts' / 'icon.txt').read_text()
    for k in ('name', 'base_name', 'short'):
        pr = pr.replace('{' + k + '}', s[k])
    (d / f'{key}_prompt.txt').write_text(pr)
    print(d / f'{key}_in.png', d / f'{key}_ref.png')


def cmd_iconcut(key, runs):
    """Mỗi lần chạy: bỏ magenta, thu BOX về 96, đặt lên khung trống -> ai/icons/icon_<khoá>_<lần>.png; bảng ×3 cạnh icon gốc."""
    s = SPECS[key]
    d = HERE / 'ai' / 'icons'
    bg = Image.open(d / 'frame_empty.png').convert('RGBA')
    orig = Image.open(ITEMS / f"i{s['icon_base']}.png").convert('RGBA')
    _, om = icon_content(s['icon_base'], bg)
    obox = om.getbbox()
    tiles = [('gốc i%d' % s['icon_base'], orig)]
    print(HEAD)
    oc, _ = icon_content(s['icon_base'], bg)
    oc.putalpha(om)
    print(row(f"i{s['icon_base']}", measure(oc)))
    for run in runs:
        out = Image.open(d / f'codex_{key}_{run}.png').convert('RGBA')
        keyed = P.key(out)
        bb = keyed.getchannel('A').point(lambda v: 255 if v > 128 else 0).getbbox()
        # cỡ như hình gốc: cạnh dài của hình mới = cạnh dài của hình gốc, tâm như gốc
        part = keyed.crop(bb)
        k = max(obox[2] - obox[0], obox[3] - obox[1]) / max(part.size)
        w, h = round(part.width * k), round(part.height * k)
        small = part.resize((w, h), Image.BOX)
        clean_edge(small, blur=0.5, lo=40, hi=220)
        # vành vàng Codex vàng chanh đậm (S 0,95): đưa về màu vành của i163/i164 (250, 226, 52), chỉ dải 4 px sát nền
        hole = small.getchannel('A').point(lambda v: 255 if v < 100 else 0).filter(ImageFilter.MaxFilter(9)).load()
        sp = small.load()
        for yy in range(small.height):
            for xx in range(small.width):
                r_, g_, b_, a_ = sp[xx, yy]
                if a_ and hole[xx, yy]:
                    hh, ss_, vv = colorsys.rgb_to_hsv(r_ / 255, g_ / 255, b_ / 255)
                    if 0.11 < hh < 0.19 and ss_ > 0.6 and vv > 0.8:
                        sp[xx, yy] = HALO + (a_,)
        ic = bg.copy()
        cx, cy = (obox[0] + obox[2]) / 2, (obox[1] + obox[3]) / 2
        ic.alpha_composite(small, (round(cx - w / 2), round(cy - h / 2)))
        ic.save(d / f'icon_{key}_{run}.png')
        print(row(f'{key} {run}', measure(small)))
        tiles.append((f'lần {run}', ic))
    c = Image.new('RGBA', (len(tiles) * 300, 320), (255, 255, 255, 255))
    dr = ImageDraw.Draw(c)
    for i, (label, t) in enumerate(tiles):
        c.alpha_composite(t.resize((288, 288), Image.NEAREST), (i * 300, 26))
        dr.text((i * 300 + 4, 4), label, fill=(0, 0, 0, 255), font=FONT)
    c.save(d / f"icons_{key}_3x.png")
    c1 = Image.new('RGBA', (len(tiles) * 110, 110), (60, 60, 60, 255))
    for i, (_, t) in enumerate(tiles):
        c1.alpha_composite(t, (i * 110 + 7, 7))
    c1.save(d / f"icons_{key}_1x.png")


# ---------- ghép lên nhân vật ----------

HERO = (99000, 78000, 60000, 50000, 89900)
MARGIN = 80


def hero_layers():
    import contact as PC        # design/pet-art/contact.py: parse_meta của .meta v3
    return [(Image.open(CH / f'{s}.png').convert('RGBA'), PC.parse_meta(CH / f'{s + 99}.meta.bytes')) for s in HERO]


def composite(layers, wing, action, wstep, bstep, flip):
    """Khung 168×162 + lề MARGIN: cánh (mọi mảnh của bước), rồi 5 lớp nhân vật; lật = lật cả khung."""
    c = Image.new('RGBA', (168 + 2 * MARGIN, 162 + 2 * MARGIN), (0, 0, 0, 0))
    if wing:
        im, fx = wing
        for fi, dx, dy in fx['acts'][action]['steps'][wstep]:
            c.alpha_composite(frame(im, fx, fi), (MARGIN + dx, MARGIN + dy))
    for im, meta in layers:
        steps = meta['acts'][action]
        fi, dx, dy = steps[min(bstep, len(steps) - 1)]
        x, y, w, h = meta['frames'][fi]
        if w and h:
            c.alpha_composite(im.crop((x, y, x + w, y + h)), (MARGIN + dx, MARGIN + dy))
    return c.transpose(Image.FLIP_LEFT_RIGHT) if flip else c


def cmd_check(keys):
    out = HERE / 'ai' / 'check'
    out.mkdir(parents=True, exist_ok=True)
    layers = hero_layers()
    keys = keys or list(SPECS)
    # 1. tấm so 1× và 3×: từng bức vẽ (6 khung) khuôn trên, mới dưới
    for key in keys:
        s = SPECS[key]
        bim, bfx = load(s['base'])
        nim, nfx = load_out(key)
        for k in (1, 3):
            rows = [[frame(bim, bfx, i) for i in range(6)], [frame(nim, nfx, i) for i in range(6)]]
            # 1× = cỡ trong game: tấm ×2 vẽ ở 0,5, rồi phóng ×2 không nội suy cho dễ nhìn
            if k == 1:
                rows = [[f.resize((f.width // 2, f.height // 2), Image.LANCZOS).resize((f.width // 2 * 2, f.height // 2 * 2), Image.NEAREST)
                         for f in r] for r in rows]
            else:
                rows = [[f.resize((f.width * k, f.height * k), Image.NEAREST) for f in r] for r in rows]
            W = sum(max(r[i].width for r in rows) + 12 for i in range(6)) + 12
            Hh = sum(max(f.height for f in r) + 26 for r in rows)
            c = Image.new('RGBA', (W, Hh), GREY)
            dr = ImageDraw.Draw(c)
            y = 0
            for label, r in zip((f"{s['base']} {s['base_name']} (khuôn)", f"{s['sheet']} {s['name']} (mới)"), rows):
                dr.text((6, y + 4), label, fill=(0, 0, 0, 255), font=FONT)
                x = 12
                for i, f in enumerate(r):
                    c.alpha_composite(f, (x, y + 22))
                    x += max(rr[i].width for rr in rows) + 12
                y += max(f.height for f in r) + 26
            c.save(out / f"sheet_{key}_{k}x.png")
    # 2. ghép lên nhân vật: hàng = cánh (khuôn, mới…), cột = động tác 0 (2 bước), 1 (2 bước, thân chạy bước 0/3),
    #    2 (2 bước, thân chém bước 0/2), mỗi cột hai hướng
    sets = []
    for key in keys:
        s = SPECS[key]
        sets += [(f"{s['base']} khuôn", load(s['base'])), (f"{s['sheet']} {s['name']}", load_out(key))]
    combos = [(0, 0, 0), (0, 1, 1), (1, 0, 0), (1, 1, 3), (2, 0, 0), (2, 1, 2)]
    cw, ch = 168 + 2 * MARGIN, 162 + 2 * MARGIN
    for k, suffix in ((1, '3x'), (2, '1x')):
        cells = []
        for label, wing in sets:
            r = []
            for flip in (False, True):
                for a, ws, bs in combos:
                    img = composite(layers, wing, a, ws, bs, flip)
                    r.append(img)
            cells.append((label, r))
        if k == 1:      # cỡ tấm ×2 = 3/2 cỡ màn ... hiển thị như tấm (×1 tấm = ×2 màn)
            cells = [(l, [im.crop((0, 0, cw, ch - 40)) for im in r]) for l, r in cells]
            scale = 1.5
        else:           # cỡ game: ×0,5 rồi ×2 không nội suy
            cells = [(l, [im.crop((0, 0, cw, ch - 40)) for im in r]) for l, r in cells]
            scale = None
        w0, h0 = cells[0][1][0].size
        if scale:
            w1, h1 = int(w0 * scale), int(h0 * scale)
        else:
            w1, h1 = w0 // 2 * 2, h0 // 2 * 2
        c = Image.new('RGBA', (len(combos) * 2 * w1 + 140, len(cells) * (h1 + 6) + 30), GREY)
        dr = ImageDraw.Draw(c)
        for j, (a, ws, bs) in enumerate(combos * 2):
            dr.text((140 + j * w1 + 4, 4), f"đt {a} bước {ws}{' lật' if j >= len(combos) else ''}", fill=(0, 0, 0, 255), font=FONT)
        for i, (label, r) in enumerate(cells):
            y = 26 + i * (h1 + 6)
            dr.text((4, y + h1 // 2), label, fill=(0, 0, 0, 255), font=FONT)
            for j, im in enumerate(r):
                if scale:
                    im = im.resize((w1, h1), Image.LANCZOS)
                else:
                    im = im.resize((w0 // 2, h0 // 2), Image.LANCZOS).resize((w1, h1), Image.NEAREST)
                bgc = Image.new('RGBA', im.size, (225, 225, 225, 255) if (i // 2) % 2 == 0 else (215, 222, 232, 255))
                bgc.alpha_composite(im)
                c.alpha_composite(bgc, (140 + j * w1, y))
        c.save(out / f'on_character_{suffix}.png')
    print('ghi', out)


if __name__ == '__main__':
    cmd, *args = sys.argv[1:] or ['']
    if cmd == 'base':
        cmd_base()
    elif cmd == 'drawin':
        cmd_drawin(args[0])
    elif cmd == 'drawcut':
        cmd_drawcut(args[0], [int(a) for a in args[1:]])
    elif cmd == 'drawpick':
        cmd_drawpick(args[0], int(args[1]))
    elif cmd == 'derive':
        cmd_derive(args[0], int(args[1]), {0: (0, 1.0), 2: (-2, 1.06), 5: (30, 1.0)})
    elif cmd == 'posein':
        cmd_posein(args[0], int(args[1]))
    elif cmd == 'posecut':
        cmd_posecut(args[0], int(args[1]), [int(a) for a in args[2:]])
    elif cmd == 'inputs':
        cmd_inputs(args[0])
    elif cmd == 'cut':
        cmd_cut(args[0], [int(a) for a in args[1:]])
    elif cmd == 'pick':
        cmd_pick(args[0], args[1:])
    elif cmd == 'build':
        cmd_build(args[0])
    elif cmd == 'check':
        cmd_check(args)
    elif cmd == 'iconin':
        cmd_iconin(args[0])
    elif cmd == 'iconcut':
        cmd_iconcut(args[0], [int(a) for a in args[1:]])
    elif cmd == 'slot':
        cmd_slot(*args)
    else:
        print(__doc__)
