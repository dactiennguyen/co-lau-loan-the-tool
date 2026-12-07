"""Logo chữ "Anh Hùng Loạn Thế" (design/ui-art/login): chữ dựng từ font thật (azuki, font của game, đủ dấu tiếng Việt),
hiệu ứng bằng code: tô vàng kim chuyển màu, viền nâu đỏ đậm, viền vàng ngoài, khối nổi, bóng đổ. Cả hai bản chỉ có chữ;
full() (thêm hoạ tiết kiếm + trống đồng do Codex vẽ, raw/emblem) bị bỏ 08/12, giữ lại để tham khảo.
python3.13 logo.py [out.png]"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
ROOT = '/Volumes/D/TEST/co-lau-loan-the/'
FONT = ROOT + 'games/Assets/GameAssets/fonts/ttf/azuki.ttf'
D = ROOT + 'design/ui-art/login/'

def mask(text, size, track=0):
    """chữ trắng trên nền đen (L), cắt sát, chừa lề cho viền."""
    f = ImageFont.truetype(FONT, size)
    pad = size // 2
    w = int(sum(f.getlength(c) for c in text) + track * (len(text) - 1)) + 2 * pad
    im = Image.new('L', (w, int(size * 2.0) + 2 * pad), 0)
    d = ImageDraw.Draw(im); x = pad
    for c in text:
        d.text((x, pad + size // 3), c, font=f, fill=255); x += f.getlength(c) + track
    return im.crop(im.getbbox()).crop((-pad, -pad, im.getbbox()[2] - im.getbbox()[0] + pad, im.getbbox()[3] - im.getbbox()[1] + pad))

def grow(m, r):
    return m.filter(ImageFilter.MaxFilter(2 * r + 1)) if r > 0 else m

def disk_grow(m, r):
    """viền tròn đều (MaxFilter vuông làm góc viền vuông)."""
    a = np.asarray(m).astype(np.float32) / 255
    H, W = a.shape; out = a.copy(); p = np.pad(a, r)
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r + r:
                out = np.maximum(out, p[r + dy:r + dy + H, r + dx:r + dx + W])
    return Image.fromarray((out * 255).astype(np.uint8))

def lerp(c0, c1, t):
    return [c0[i] + (c1[i] - c0[i]) * t for i in range(3)]

def gradient(h, stops):
    """stops: [(t, (r,g,b)), ...] dọc từ trên xuống."""
    col = np.zeros((h, 3), np.float32)
    for y in range(h):
        t = y / max(1, h - 1)
        for (t0, c0), (t1, c1) in zip(stops, stops[1:]):
            if t0 <= t <= t1:
                col[y] = lerp(c0, c1, (t - t0) / max(1e-6, t1 - t0)); break
    return col

FACES = {
    'gold': [(0, (255, 250, 205)), (0.42, (255, 214, 80)), (0.55, (240, 150, 30)), (1, (255, 205, 70))],
    'red': [(0, (255, 150, 120)), (0.42, (235, 50, 40)), (0.55, (190, 20, 25)), (1, (225, 45, 35))],
    'ivory': [(0, (255, 255, 255)), (0.45, (255, 248, 225)), (0.58, (240, 215, 160)), (1, (255, 240, 200))],
}

def word(text, size, track, face='gold'):
    m = mask(text, size, track)
    s = size / 100
    o1, o2, ext = max(2, round(7 * s)), max(1, round(4 * s)), max(2, round(9 * s))
    W, H = m.size
    P = o1 + o2 + ext + 4
    big = Image.new('L', (W + 2 * P, H + 2 * P), 0); big.paste(m, (P, P)); m = big; W, H = m.size
    fill = np.asarray(m).astype(np.float32) / 255
    dark = np.asarray(disk_grow(m, o1)).astype(np.float32) / 255           # viền nâu đỏ
    rim = np.asarray(disk_grow(m, o1 + o2)).astype(np.float32) / 255       # viền vàng ngoài
    # khối nổi: viền ngoài chồng xuống dưới ext điểm
    block = np.zeros_like(rim)
    for k in range(1, ext + 1):
        block[k:] = np.maximum(block[k:], rim[:-k])
    ys = np.nonzero(fill.max(1))[0]; top, bot = ys.min(), ys.max()
    g = np.zeros((H, 3), np.float32)
    g[top:bot + 1] = gradient(bot - top + 1, FACES[face])
    g[:top] = g[top]; g[bot + 1:] = g[bot]
    face = np.repeat(g[:, None, :], W, 1)
    # vệt sáng mép trên: chỗ chữ mà điểm phía trên (dịch 3s) là nền
    sh = max(1, round(3 * s)); up = np.zeros_like(fill); up[sh:] = fill[:-sh]
    edge = np.clip(fill - up, 0, 1)[..., None]
    face = face * (1 - 0.6 * edge) + np.array([255, 255, 240]) * 0.6 * edge
    out = np.zeros((H, W, 4), np.float32)
    def put(alpha, rgb):
        a = alpha[..., None]
        out[..., :3] = out[..., :3] * (1 - a) + np.asarray(rgb, np.float32) * a
        out[..., 3:] = np.maximum(out[..., 3:], a * 255)
    # bóng đổ mềm
    shadow = np.asarray(Image.fromarray((block * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4 * s))).astype(np.float32) / 255
    shd = np.zeros_like(shadow); k = round(4 * s); shd[k:] = shadow[:-k]
    put(shd * 0.45, (40, 10, 0))
    bcol = np.repeat(gradient(H, [(0, (150, 70, 20)), (1, (70, 25, 10))])[:, None, :], W, 1)
    a = block[..., None]; out[..., :3] = out[..., :3] * (1 - a) + bcol * a; out[..., 3] = np.maximum(out[..., 3], block * 255)
    rcol = np.repeat(gradient(H, [(0, (255, 240, 170)), (0.5, (230, 160, 50)), (1, (190, 110, 30))])[:, None, :], W, 1)
    a = rim[..., None]; out[..., :3] = out[..., :3] * (1 - a) + rcol * a; out[..., 3] = np.maximum(out[..., 3], rim * 255)
    put(dark, (95, 22, 12))
    a = fill[..., None]; out[..., :3] = out[..., :3] * (1 - a) + face * a
    return Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8), 'RGBA')

def logo(width=800):
    """hai dòng, chỉ chữ (màn đăng nhập dọc; chủ game 08/12: không hoạ tiết): ANH HÙNG đỏ to trên, LOẠN THẾ vàng nhỏ hơn dưới (chủ game 08/12)."""
    top = word('ANH HÙNG', 190, 6, 'red'); top = top.crop(top.getbbox())
    main = word('LOẠN THẾ', 125, 10); main = main.crop(main.getbbox())
    W = max(top.width, main.width) + 40
    gap = -22
    H = top.height + main.height + gap + 20
    out = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    out.alpha_composite(top, ((W - top.width) // 2, 0))
    out.alpha_composite(main, ((W - main.width) // 2, top.height + gap))
    return fit(out.crop(out.getbbox()), width)

def wide():
    """một dòng cho màn đăng nhập ngang (ô 400 × 70 trên khung)"""
    a = word('ANH HÙNG', 150, 4, 'red'); a = a.crop(a.getbbox())   # ANH HÙNG to hơn (chủ game 08/12)
    b = word('LOẠN THẾ', 100, 6); b = b.crop(b.getbbox())
    gap = -6
    out = Image.new('RGBA', (a.width + b.width + gap, max(a.height, b.height)), (0, 0, 0, 0))
    out.alpha_composite(a, (0, out.height - a.height)); out.alpha_composite(b, (a.width + gap, out.height - b.height))
    return out

def emblem():
    """raw/emblem/out.png (Codex, nền magenta) -> RGBA đã tách nền, cắt sát."""
    sys.path.insert(0, ROOT + 'design/ui-art/gift/scripts')
    import fx
    im = fx.key(Image.open(D + 'raw/emblem/out.png'))
    im = Image.fromarray(np.clip(fx.solid_fill(fx.arr(im)) + 0.5, 0, 255).astype(np.uint8), 'RGBA')
    return im.crop(im.getbbox())

def fit(im, w):
    return im.resize((w, round(im.height * w / im.width)), Image.LANCZOS)

def full(width=800, sub='red'):
    """logo đầy đủ (màn đăng nhập dọc, màn tải): hoạ tiết + ANH HÙNG trên mặt trống + LOẠN THẾ trên dải lụa."""
    e = emblem(); W, H = e.size
    top = word('ANH HÙNG', 130, 8, sub); top = fit(top.crop(top.getbbox()), round(W * 0.56))
    main = word('LOẠN THẾ', 220, 6); main = fit(main.crop(main.getbbox()), round(W * 0.78))
    out = Image.new('RGBA', (W, H + 40), (0, 0, 0, 0))
    out.alpha_composite(e, (0, 0))
    out.alpha_composite(top, ((W - top.width) // 2, round(H * 0.25)))
    out.alpha_composite(main, ((W - main.width) // 2, round(H * 0.82) - main.height // 2))
    out = out.crop(out.getbbox())
    return fit(out, width)

if __name__ == '__main__':
    im = logo(); im.save(D + 'out/logo.png'); print('logo', im.size)
    im = wide(); im.save(D + 'out/logo_wide.png'); print('logo_wide', im.size)
