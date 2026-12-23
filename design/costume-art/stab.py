"""stab.py: sửa động tác cải trang bằng code (13/12, Codex hết lượt; chủ game: "b tự check và sửa giúp tôi").
- head_fix: mọi khung nhìn nghiêng dùng chung cái đầu của khung đứng (đầu Codex vẽ lại từng khung bị rung, đổi cỡ):
  tìm vị trí/độ nghiêng/cỡ khớp nhất của đầu mẫu trong khung, xoá đầu cũ quanh đó, dán đầu mẫu, mép cằm hoà 4 hàng.
- breathe: khung thở = khung đứng, phần trên eo nhô lên `up` điểm (dồn dần từ eo lên ngực), như game gốc.
Không numpy: so khớp bằng ImageChops + ImageStat."""
from PIL import Image, ImageChops, ImageStat, ImageFilter
GREY = (70, 74, 88)
DARK = (24, 20, 26)


def flat(fr):
    b = Image.new('RGBA', fr.size, GREY + (255,)); b.alpha_composite(fr); return b.convert('RGB')


def head_template(f0, chin, soft=0, tint=None, tail=0):
    """tint + tail: lấy thêm `tail` hàng dưới cằm, chỉ giữ dải khăn (điểm màu tint bên phải đầu + viền tối quanh nó).
    đầu mẫu = khung đứng cắt ở hàng cằm (toạ độ trong f0 đã cắt bbox); 4 hàng cuối mờ dần để hoà vào cổ."""
    h = f0.crop((0, 0, f0.width, chin + tail)).copy()
    if tail:
        px = h.load(); x0 = round(0.66 * h.width); keep = set()
        for y in range(chin - 4, h.height):
            for x in range(x0, h.width):
                if tint(px[x, y]): keep |= {(x + i, y + j) for i in range(-4, 5) for j in range(-4, 5)}
        for y in range(chin, h.height):
            for x in range(h.width):
                if not ((x, y) in keep and (tint(px[x, y]) or max(px[x, y][:3]) < 110)): px[x, y] = (0, 0, 0, 0)
    a = h.getchannel('A'); px = a.load()
    for y in range(max(0, chin - soft), chin):
        k = (chin - y) / (soft + 1)
        for x in range(h.width): px[x, y] = int(px[x, y] * k)
    h.putalpha(a); bb = h.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    return h.crop(bb), bb[:2]


def xform(h, s, r):
    w, hh = h.size
    t = h.resize((max(1, round(w * s)), max(1, round(hh * s))), Image.BICUBIC) if s != 1 else h
    if r: t = t.rotate(r, resample=Image.BICUBIC, expand=True)
    return t


def score(T_rgb, t, x, y):
    """lệch màu trung bình trên phần đặc của đầu mẫu đặt ở (x, y) trong khung (đã phủ nền xám)."""
    m = t.getchannel('A').point(lambda v: 255 if v > 128 else 0)
    box = (x, y, x + t.width, y + t.height)
    if box[0] < 0 or box[1] < 0 or box[2] > T_rgb.width or box[3] > T_rgb.height: return 1e9
    d = ImageChops.difference(T_rgb.crop(box), flat(t))
    st = ImageStat.Stat(d, mask=m); return sum(st.mean)


def find_head(T, h, guess, rng=18):
    """tìm (s, r, x, y) khớp nhất; guess = (x, y) góc trái trên dự đoán. Thô (bước 3, s/r thưa) rồi mịn."""
    T_rgb = flat(T); best = (1e9, None)
    for s in (0.94, 1.0, 1.06):
        for r in (-12, -6, 0, 6, 12):
            t = xform(h, s, r); cx = guess[0] - (t.width - h.width) // 2; cy = guess[1] - (t.height - h.height) // 2
            for dy in range(-rng, rng + 1, 3):
                for dx in range(-rng, rng + 1, 3):
                    v = score(T_rgb, t, cx + dx, cy + dy)
                    if v < best[0]: best = (v, (s, r, cx + dx, cy + dy))
    v, (s0, r0, x0, y0) = best
    for s in (s0 - 0.03, s0, s0 + 0.03):
        for r in (r0 - 3, r0 - 1.5, r0, r0 + 1.5, r0 + 3):
            t = xform(h, s, r)
            base_x = x0 - (t.width - xform(h, s0, r0).width) // 2; base_y = y0 - (t.height - xform(h, s0, r0).height) // 2
            for dy in range(-3, 4):
                for dx in range(-3, 4):
                    vv = score(T_rgb, t, base_x + dx, base_y + dy)
                    if vv < best[0]: best = (vv, (s, r, base_x + dx, base_y + dy))
    return best


def head_fix(fr, h, hoff, tint=None, tail=0, thr=999, pad=40, clean=0, shift=(0, 0)):
    """fr: khung (cắt bbox). h: đầu mẫu; hoff: góc đầu mẫu trong f0. Trả (khung mới, dời x, dời y, điểm) hoặc None.
    clean: xoá hẳn đầu cũ từ đỉnh tới `clean` hàng trên cằm (khung không có tay giơ cao); shift: dời đầu mẫu thêm (x, y)."""
    T = Image.new('RGBA', (fr.width + 2 * pad, fr.height + 2 * pad)); T.alpha_composite(fr, (pad, pad))
    guess = (pad + (fr.width - h.width) // 2 + 4, pad + hoff[1])
    v, (s, r, x, y) = find_head(T, h, guess)
    if v > thr: return None
    t = xform(h, s, r); x, y = x + shift[0], y + shift[1]
    # không xoá cả đầu cũ: cổ áo và tay giơ nằm cùng hàng sẽ đứt. Chỉ xoá mép màu riêng của đầu (tint: lông mũ, dải khăn)
    # và viền tối quanh nó ở phần trên cằm, không thì ló ra ngoài đầu mới thành viền đôi
    cy = y + t.height - tail
    if tint:
        px = T.load(); m = Image.new('L', T.size); mp = m.load()
        right = x + round(0.7 * t.width)  # gần cằm: bên trái là cổ áo cùng màu, chỉ xoá dải khăn bên phải
        for v_ in range(0, min(T.height, cy + tail)):
            for u in range(right if v_ > cy - 34 else 0, T.width):
                if tint(px[u, v_]): mp[u, v_] = 255
        for (u, v_) in [(u, v_) for v_ in range(T.height) for u in range(T.width) if mp[u, v_]]:
            px[u, v_] = (0, 0, 0, 0)
        g = m.filter(ImageFilter.MaxFilter(13)).load()
        for v_ in range(0, min(T.height, cy + tail)):
            for u in range(right if v_ > cy - 34 else 0, T.width):
                if g[u, v_] and px[u, v_][3] and (max(px[u, v_][:3]) < 110 or px[u, v_][3] < 200): px[u, v_] = (0, 0, 0, 0)
    if clean: T.paste((0, 0, 0, 0), (0, 0, T.width, max(0, cy - clean)))
    # mảnh đầu cũ còn sót, không dính thân: bỏ
    T = drop_islands(T)
    T.alpha_composite(t, (x, y))
    bb = T.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    return T.crop(bb), bb[0] - pad, bb[1] - pad, v, (x - bb[0], y - bb[1], t.width, t.height - tail)


def drop_islands(im, frac=0.02):
    a = im.getchannel('A').point(lambda v: 255 if v > 40 else 0); W, H = a.size; px = a.load(); seen = set(); comps = []
    for y0 in range(H):
        for x0 in range(W):
            if px[x0, y0] and (x0, y0) not in seen:
                st = [(x0, y0)]; seen.add((x0, y0)); c = []
                while st:
                    x, y = st.pop(); c.append((x, y))
                    for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if 0 <= nx < W and 0 <= ny < H and px[nx, ny] and (nx, ny) not in seen: seen.add((nx, ny)); st.append((nx, ny))
                comps.append(c)
    if not comps: return im
    big = max(len(c) for c in comps); out = im.copy(); op = out.load()
    for c in comps:
        if len(c) < big * frac:
            for x, y in c: op[x, y] = (0, 0, 0, 0)
    return out


def breathe(f0, waist, chest, up=3):
    """khung thở: chân giữ nguyên, phần trên eo nhô lên dần (0 ở eo -> `up` ở ngực, giữ `up` phía trên ngực).
    Chép nguyên hàng (không nội suy) nên nét giữ sắc; hàng giãn ra lặp hàng ngay trên."""
    W, H = f0.size
    def sh(y):
        if y >= waist: return 0
        if y <= chest: return up
        return round(up * (waist - y) / (waist - chest))
    m = [y + up - sh(y) for y in range(H)]  # hàng nguồn y -> hàng đích (khung cao H + up)
    out = Image.new('RGBA', (W, H + up)); y = 0
    for d in range(H + up):
        while y + 1 < H and m[y + 1] <= d: y += 1
        if m[y] <= d: out.paste(f0.crop((0, y, W, y + 1)), (0, d))
    return out


def lean(fr, pivot_y, ang, band=10, Z=4):
    """dáng chém: thân trên (trên hàng eo pivot_y) đổ người về trước `ang` độ quanh giữa eo (nhìn trái -> đỉnh sang
    trái). Xoay ở cỡ x4 rồi thu LANCZOS, làm nét lại; dải `band` hàng của khung cũ dưới eo lấp khe ở lưng."""
    from crisp import crisp
    W, H = fr.size; a = fr.getchannel('A').point(lambda v: 255 if v > 128 else 0)
    row = a.crop((0, pivot_y, W, pivot_y + 1)).getbbox(); px = (row[0] + row[2]) / 2 if row else W / 2
    pad = 40; up = Image.new('RGBA', (W + 2 * pad, H + 2 * pad)); up.alpha_composite(fr.crop((0, 0, W, pivot_y)), (pad, pad))
    big = up.resize((up.width * Z, up.height * Z), Image.LANCZOS)
    big = big.rotate(ang, resample=Image.BICUBIC, center=((px + pad) * Z, (pivot_y + pad) * Z))
    rot = crisp(big.resize(up.size, Image.LANCZOS))
    ap = rot.load()
    for y in range(rot.height):
        for x in range(rot.width):
            r, g, b, al = ap[x, y]
            if 0 < al < 255: ap[x, y] = DARK + (al,)
    out = Image.new('RGBA', up.size)
    out.alpha_composite(fr.crop((0, max(0, pivot_y - band), W, H)), (pad, pad + max(0, pivot_y - band)))
    out.alpha_composite(rot)
    bb = out.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    return out.crop(bb), bb[0] - pad, bb[1] - pad
