"""Hậu kỳ ảnh Codex của Luyện Ngục 5/6 thành tileset 22/23 và nền 10065/10066 (cách làm của ai/m16/scripts/terrain.py).
Job (thư mục có out.png của Codex): <job>/<map>_terrain (hàng ô 1–4 của tileset 5), <map>_props (vật nhiều ô ghép
lại, props.py), <map>_bg (nền 10045).
- Đất và vật: thu về cỡ gốc, alpha lấy đúng từ ô gốc, pixel magenta lọt vào thì lấy màu pixel bên cạnh.
- Đất: dải 12 px ở mép mỗi ô vẽ lại qua bảng màu gốc→mới học từ chính ảnh, nên mép nào khớp ở gốc thì vẫn khớp.
- Tượng cổng (ô 47–68) chép nguyên từ tileset 5: mọi tầng cùng một cổng.
- Nền: thu về 2100 × 1200, nối mép trái-phải để lặp ngang.
- Dịu màu (calm): Codex tô rực hơn gốc nhiều (độ bão hoà giữa ~0,9 so với 0,55 của tileset 5), chủ game thấy chói,
  nên nhân độ bão hoà và nén vùng sáng bằng một đường cong cho cả ảnh (không theo từng pixel, mảng phẳng vẫn phẳng).
Chạy: python3 cells.py <thư mục job> <m22|m23>  → ai/ln56/<ts>.png, ai/ln56/<nền>.png"""
import sys
from collections import defaultdict
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import props  # noqa: E402

ROOT = Path(__file__).resolve().parents[5]
G = ROOT / 'games/Assets/GameAssets/maps'
HERE = Path(__file__).resolve().parents[1]
CODE = {'m22': (22, 10065), 'm23': (23, 10066)}
STATUE = [(6, 4, 10, 5), (0, 5, 10, 6), (0, 6, 8, 7)]   # ô 47–68 (cột0, hàng0, cột1, hàng1) trên tileset
BAND = 12
# (nhân bão hoà, ngưỡng sáng, hệ số nén trên ngưỡng) cho đất+vật và cho nền, theo từng tầng.
CALM = {'m22': ((0.62, 0.70, 0.5), (0.66, 0.45, 0.5)),
        'm23': ((0.78, 0.70, 0.5), (0.74, 0.45, 0.5))}


def mag(c):
    r, g, b = c[:3]
    return min(r, b) - g > 60


def skin(orig, new):
    """Ảnh mới (RGB, cùng cỡ) lên alpha của ảnh gốc; pixel magenta lấy màu gần nhất không magenta."""
    po, pn = orig.load(), new.load()
    W, H = orig.size
    res = Image.new('RGBA', (W, H))
    pr = res.load()
    for y in range(H):
        for x in range(W):
            a = po[x, y][3]
            if not a:
                continue
            c = pn[x, y]
            if mag(c):
                best = None
                for d in range(1, 10):
                    for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d), (d, d), (-d, -d), (d, -d), (-d, d)):
                        xx, yy = x + dx, y + dy
                        if 0 <= xx < W and 0 <= yy < H and po[xx, yy][3] and not mag(pn[xx, yy]):
                            best = pn[xx, yy]
                            break
                    if best:
                        break
                c = best or (90, 40, 50)
            pr[x, y] = (c[0], c[1], c[2], a)
    return res


def seams(orig, res):
    """Dải mép ô vẽ qua bảng màu gốc→mới (trung bình theo màu gốc lượng tử 3/4/5 bit)."""
    po, pr = orig.load(), res.load()
    W, H = orig.size
    lut = {sh: defaultdict(lambda: [0, 0, 0, 0]) for sh in (3, 4, 5)}
    for y in range(H):
        for x in range(W):
            o = po[x, y]
            if o[3] < 250:
                continue
            n = pr[x, y]
            for sh in (3, 4, 5):
                e = lut[sh][(o[0] >> sh, o[1] >> sh, o[2] >> sh)]
                e[0] += n[0]
                e[1] += n[1]
                e[2] += n[2]
                e[3] += 1

    def f(o):
        for sh in (3, 4, 5):
            e = lut[sh].get((o[0] >> sh, o[1] >> sh, o[2] >> sh))
            if e and e[3] >= 3:
                return e[0] // e[3], e[1] // e[3], e[2] // e[3]
        return None

    out = res.copy()
    pt = out.load()
    for y in range(H):
        for x in range(W):
            o = po[x, y]
            if not o[3]:
                continue
            d = min(x % 96, 95 - x % 96, y % 96, 95 - y % 96)
            if d >= BAND:
                continue
            m = f(o)
            if not m:
                continue
            w = 1.0 if d <= 2 else 1 - (d - 2) / (BAND - 2)
            n = pr[x, y]
            pt[x, y] = (int(m[0] * w + n[0] * (1 - w)), int(m[1] * w + n[1] * (1 - w)),
                        int(m[2] * w + n[2] * (1 - w)), o[3])
    return out


def calm(im, ks, knee, kv, keep=()):
    """Nhân độ bão hoà với ks, độ sáng trên knee nén lại kv lần; bỏ qua các ô trong keep (tượng cổng gốc)."""
    import colorsys
    px = im.load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            if any(x0 <= x < x1 and y0 <= y < y1 for x0, y0, x1, y1 in keep):
                continue
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v > knee:
                v = knee + (v - knee) * kv
            r, g, b = colorsys.hsv_to_rgb(h, s * ks, v)
            px[x, y] = (int(r * 255 + .5), int(g * 255 + .5), int(b * 255 + .5), a)
    return im


def seamless(src, W, H, k=200):
    im = src.resize((W + k, H), Image.LANCZOS)
    out = im.crop((0, 0, W, H))
    a, b = im.crop((W, 0, W + k, H)), out.crop((0, 0, k, H))
    m = Image.linear_gradient('L').rotate(90, expand=True).resize((k, H))
    out.paste(Image.composite(b, a, m), (0, 0))
    return out


def main(jobs, m):
    ts, bg = CODE[m]
    full = Image.open(G / '5.png').convert('RGBA')
    terr_o = full.crop((0, 0, 960, 384))
    terr = skin(terr_o, Image.open(jobs / f'{m}_terrain/out.png').convert('RGB').resize((960, 384), Image.LANCZOS))
    terr = seams(terr_o, terr)
    # Vật nhiều ô: Codex vẽ cả vật trên tấm ghép (props.py), cắt lại về đúng chỗ ô trên tileset.
    pc = props.cells(jobs / f'{m}_props/out.png')
    new = Image.new('RGB', full.size, (255, 0, 255))
    for n, im in pc.items():
        new.paste(im, (((n - 1) % 10) * 96, ((n - 1) // 10) * 96))
    deco = skin(full, new)
    sheet = Image.new('RGBA', full.size)
    sheet.alpha_composite(deco.crop((0, 384, 960, 960)), (0, 384))
    sheet.alpha_composite(terr, (0, 0))
    sheet.paste(deco.crop((864, 288, 960, 384)), (864, 288))      # ô 40 (đỉnh tinh thể cao) lấy từ tấm vật
    keep = []
    for c0, r0, c1, r1 in STATUE:
        box = (c0 * 96, r0 * 96, c1 * 96, r1 * 96)
        sheet.paste(full.crop(box), box[:2])
        keep.append(box)
    (ct, cb) = CALM[m]
    calm(sheet, *ct, keep=keep).save(HERE / f'{ts}.png')
    b = seamless(Image.open(jobs / f'{m}_bg/out.png').convert('RGB'), 2100, 1200)
    calm(b.convert('RGBA'), *cb).save(HERE / f'{bg}.png')
    print(m, '→', f'{ts}.png', f'{bg}.png')


if __name__ == '__main__':
    main(Path(sys.argv[1]), sys.argv[2])
