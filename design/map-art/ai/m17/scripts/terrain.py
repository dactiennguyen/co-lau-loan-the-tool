"""M17 Mẫu Sơn. Ô đất Codex -> ô game: alpha từ ô gốc, magenta lọt vào thì lấy pixel bên cạnh, dải 12 px ở mép ô vẽ lại qua bảng màu
gốc→mới (mép nào khớp ở gốc thì vẫn khớp), ô 22 (hàng 4 của sheet) đổi màu qua cùng bảng. Ra terrain/terrain.png 672×384."""
from collections import defaultdict
from PIL import Image

ORIG = '/Volumes/D/TEST/co-lau-loan-the/games/Assets/GameAssets/maps/4.png'
full = Image.open(ORIG).convert('RGBA')
orig = full.crop((0, 0, 672, 288))
new = Image.open('terrain/out.png').convert('RGB').resize((672, 288), Image.LANCZOS)
po, pn = orig.load(), new.load()
W, H = new.size
res = Image.new('RGBA', (W, H))
pr = res.load()


def mag(c):
    r, g, b = c
    return min(r, b) - g > 60


for y in range(H):
    for x in range(W):
        a = po[x, y][3]
        if a == 0:
            continue
        c = pn[x, y]
        if mag(c):
            best = None
            for d in range(1, 8):
                for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d), (d, d), (-d, -d), (d, -d), (-d, d)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and not mag(pn[xx, yy]) and po[xx, yy][3] > 0:
                        best = pn[xx, yy]
                        break
                if best:
                    break
            c = best or (120, 110, 130)
        pr[x, y] = (*c, a)

lut = {sh: defaultdict(lambda: [0, 0, 0, 0]) for sh in (3, 4, 5)}
for y in range(H):
    for x in range(W):
        o = po[x, y]
        if o[3] < 250:
            continue
        n = pr[x, y]
        for sh in (3, 4, 5):
            e = lut[sh][(o[0] >> sh, o[1] >> sh, o[2] >> sh)]
            e[0] += n[0]; e[1] += n[1]; e[2] += n[2]; e[3] += 1


def f(o):
    for sh in (3, 4, 5):
        e = lut[sh].get((o[0] >> sh, o[1] >> sh, o[2] >> sh))
        if e and e[3] >= 3:
            return (e[0] // e[3], e[1] // e[3], e[2] // e[3])
    return None


BAND = 12
out = res.copy()
pt = out.load()
for y in range(H):
    for x in range(W):
        o = po[x, y]
        if o[3] == 0:
            continue
        d = min(x % 96, 95 - x % 96, y % 96, 95 - y % 96)
        if d >= BAND:
            continue
        m = f(o)
        if not m:
            continue
        w = 1.0 if d <= 2 else 1 - (d - 2) / (BAND - 2)
        n = pr[x, y]
        pt[x, y] = (int(m[0] * w + n[0] * (1 - w)), int(m[1] * w + n[1] * (1 - w)), int(m[2] * w + n[2] * (1 - w)), o[3])

sheet = Image.new('RGBA', (672, 384))
sheet.alpha_composite(out, (0, 0))
c22 = full.crop((0, 288, 96, 384))
p = c22.load()
for y in range(96):
    for x in range(96):
        o = p[x, y]
        if o[3]:
            m = f(o) or o[:3]
            p[x, y] = (*m, o[3])
sheet.alpha_composite(c22, (0, 288))
sheet.save('terrain/terrain.png')
print('terrain/terrain.png', sheet.size)


# Cỏ Codex vẽ xanh rừng quá tối (V trung vị 0.47, gốc 0.62): nâng độ sáng dải hue xanh lá bằng một đường cong gamma,
# tăng nhẹ độ bão hòa; mép dải hue chuyển mềm.
import colorsys, math
sheet = Image.open('terrain/terrain.png').convert('RGBA')
px = sheet.load()
G = math.log(0.60) / math.log(0.47)
for y in range(sheet.height):
    for x in range(sheet.width):
        r, g, b, a = px[x, y]
        if not a:
            continue
        hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        deg = hh * 360
        if 70 <= deg <= 170 and s > 0.2:
            w = min(1.0, (deg - 70) / 15, (170 - deg) / 15)
            v2 = v ** (1 + (G - 1) * w)
            s2 = min(1.0, s * (1 + 0.12 * w))
            rr, gg, bb = colorsys.hsv_to_rgb(hh, s2, v2)
            px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
sheet.save('terrain/terrain.png')
print('cỏ sáng lên')
