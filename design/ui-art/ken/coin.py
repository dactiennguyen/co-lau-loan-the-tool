"""Icon Ken dựng từ chính đồng Xu của hoạ sĩ game (m-xu 48 × 47): giữ vành, viền và bóng của tấm gốc, đổi bạc sang
vàng theo dải màu của m-gold, thay mặt trong (dấu X) bằng chữ K dập nổi cùng kiểu (mép sáng trên-trái, mép tối
dưới-phải). Không qua AI. coin.py -> out/coin_<font>.png (48 × 47) + out/coin_board.png."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageChops, ImageFilter

HERE = Path(__file__).parent
ASSETS = HERE.parents[2] / 'games/Assets/GameAssets/unclassified'
S = 8                                   # vẽ mặt trong ở 8× rồi thu về
CX, CY, DISC = 23.5, 23.0, 14.4         # tâm và bán kính mặt trong của m-xu (đo: vạch trong ở r 15–16,5)
# độ sáng -> màu vàng (các mốc đo trên m-gold)
RAMP = [(0, (20, 4, 0)), (13, (30, 7, 0)), (35, (67, 25, 4)), (90, (140, 74, 8)), (138, (204, 128, 18)),
        (164, (232, 157, 23)), (205, (254, 213, 38)), (243, (255, 246, 160)), (255, (255, 252, 210))]
FONTS = {'black': ('Arial Black.ttf', 24.5), 'rounded': ('Arial Rounded Bold.ttf', 26.5), 'bold': ('Arial Bold.ttf', 26.5)}   # tệp, cỡ chữ (điểm ảnh icon)
DISC_LIGHT, DISC_DARK = (240, 170, 30), (206, 124, 14)      # mặt trong: sáng trên-trái -> tối dưới-phải
K_BODY, K_LIGHT, K_DARK = (255, 228, 92), (255, 251, 200), (104, 46, 2)


def gold(im):
    a = np.asarray(im.convert('RGBA')).astype(np.float32)
    lum = (a[..., :3] * [0.299, 0.587, 0.114]).sum(2)
    xs = [p[0] for p in RAMP]
    out = np.dstack([np.interp(lum, xs, [p[1][c] for p in RAMP]) for c in range(3)] + [a[..., 3]])
    return Image.fromarray(out.astype(np.uint8), 'RGBA')


def shift(mask, dx, dy):
    return ImageChops.offset(mask, dx, dy)


def face(font_file, size, w, h):
    """Mặt trong + chữ K ở S×, nền trong suốt."""
    W, H = w * S, h * S
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    cx, cy = (CX + 0.5) * S, (CY + 0.5) * S
    r = np.hypot(xx - cx, yy - cy)
    t = np.clip(((xx - cx) + (yy - cy)) / (2 * DISC * S) * 0.9 + 0.5, 0, 1)[..., None]     # 0 trên-trái, 1 dưới-phải
    col = np.array(DISC_LIGHT) * (1 - t) + np.array(DISC_DARK) * t
    alpha = np.clip(DISC * S - r + 0.5, 0, 1) * 255
    img = Image.fromarray(np.dstack([col, alpha]).astype(np.uint8), 'RGBA')
    font = ImageFont.truetype('/System/Library/Fonts/Supplemental/' + font_file, round(size * S))
    m = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(m)
    bb = d.textbbox((0, 0), 'K', font=font)
    d.text((cx - (bb[0] + bb[2]) / 2 + 0.25 * S, cy - (bb[1] + bb[3]) / 2), 'K', font=font, fill=255)
    e = round(1.1 * S)                                     # bề dày mép ≈ 1 điểm ảnh của icon
    dark = ImageChops.subtract(shift(m, e, e), m)           # bóng đổ dưới-phải, ngoài chữ
    light = ImageChops.subtract(m, shift(m, e, e))          # mép sáng trên-trái, trong chữ
    for mask, c in ((dark, K_DARK), (m, K_BODY), (light, K_LIGHT)):
        img.paste(Image.new('RGBA', (W, H), c + (255,)), (0, 0), ImageChops.multiply(mask, img.getchannel('A')))
    return img


def coin(font_file, size):
    base = gold(Image.open(ASSETS / 'm-xu.png'))
    f = face(font_file, size, *base.size).resize(base.size, Image.LANCZOS)
    base.alpha_composite(f)
    return base


def main():
    out = HERE / 'out'
    out.mkdir(exist_ok=True)
    xu = Image.open(ASSETS / 'm-xu.png').convert('RGBA')
    old = Image.open(ASSETS / 'm-gold.png').convert('RGBA')
    ai = Image.open(out / 'ken_01.png')
    ai = ai.resize((round(ai.width * 47 / ai.height), 47), Image.LANCZOS)
    items = [('Xu (goc)', xu), ('Luong (goc)', old), ('So 1 cu (AI)', ai)]
    for k, (f, size) in FONTS.items():
        c = coin(f, size)
        c.save(out / f'coin_{k}.png')
        items.append((f'Ken moi: {k}', c))
    font = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 26)
    cw = 330
    b = Image.new('RGBA', (cw * len(items) + 20, 560), (52, 44, 40, 255))
    d = ImageDraw.Draw(b)
    for i, (name, im) in enumerate(items):
        x = 20 + i * cw
        d.text((x, 14), name, font=font, fill=(255, 230, 170))
        big = im.resize((im.width * 6, im.height * 6), Image.NEAREST)
        d.rounded_rectangle((x, 56, x + cw - 20, 56 + 300), 14, fill=(245, 236, 214, 255))
        b.alpha_composite(big, (x + (cw - 20 - big.width) // 2, 56 + (300 - big.height) // 2))
        d.rounded_rectangle((x, 380, x + cw - 20, 380 + 150), 12, fill=(92, 62, 40, 255))      # cỡ thật trong game
        b.alpha_composite(xu, (x + 14, 392)); d.text((x + 72, 400), '12.500', font=font, fill=(255, 255, 255))
        b.alpha_composite(im, (x + 14 + (48 - im.width) // 2, 392 + 70 + (47 - im.height) // 2))
        d.text((x + 72, 470), '1.280', font=font, fill=(255, 230, 120))
        d.rounded_rectangle((x + 200, 392, x + cw - 34, 392 + 126), 10, fill=(245, 236, 214, 255))
        b.alpha_composite(im, (x + 200 + (cw - 34 - 200 - im.width) // 2, 392 + (126 - im.height) // 2))
    b.convert('RGB').save(out / 'coin_board.png', dpi=(144, 144))
    print('ok')


if __name__ == '__main__':
    main()
