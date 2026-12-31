# Vuốt hổ (tầng 7, Bạch Hổ Đoạt Phách): tách nền xanh của tranh Codex, đổi lông cam thành trắng, thu về 252 px cho 2 x 2 ô 42 đơn vị.
# Chạy bằng /usr/bin/python3: claw.py TRANH.png RA.png
import colorsys, sys
from PIL import Image
im = Image.open(sys.argv[1]).convert('RGB').resize((1024, 1024), Image.LANCZOS)
out = Image.new('RGBA', im.size)
src, dst = im.load(), out.load()
for y in range(1024):
    for x in range(1024):
        r, g, b = src[x, y]
        key = g - max(r, b)
        a = 255 if key < 40 else max(0, 255 - (key - 40) * 255 // 120)
        g = min(g, max(r, b))
        h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
        # Lông cam (rực và sáng) thành trắng lạnh, vằn nâu đỏ thành xanh đen; móng ngà giữ nguyên.
        if s > 0.55 and v > 0.7:
            t = (g / max(r, 1) - 0.35) / 0.35
            t = min(1, max(0, t))
            r, g, b = (int(p + (q - p) * t) for p, q in zip((214, 224, 238), (252, 253, 255)))
        elif v <= 0.7:
            k = v / 0.45
            r, g, b = (min(255, int(c * k)) for c in (44, 46, 74))
        dst[x, y] = (r, g, b, a)
box = out.getbbox()
out = out.crop(box).convert('RGBa').resize((252, 252), Image.LANCZOS).convert('RGBA')
out.save(sys.argv[2])
