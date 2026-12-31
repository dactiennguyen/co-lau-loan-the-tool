"""Khung tháp 12 tầng (bản B chủ game chọn) nhưng rộng hơn, tường cao hơn mái."""
from PIL import Image, ImageDraw
W, H, BASE, P = 1536, 1280, 1232, 97
if __name__ == '__main__':
    im = Image.new('RGB', (W, H), (255, 0, 255)); d = ImageDraw.Draw(im); L = (60, 40, 30); c = W // 2
    d.rectangle([c - 640, BASE, c + 640, H - 8], fill=(160, 160, 160), outline=L, width=5)
    for i in range(12):
        y1 = BASE - i * P; y0 = y1 - P; w = 560 - i * 26
        d.rectangle([c - w + 34, y0 + 30, c + w - 34, y1], fill=(222, 212, 190), outline=L, width=5)
        d.ellipse([c - 62, y0 + 38, c + 62, y1 - 4], fill=(200, 120, 90), outline=L, width=4)
        d.polygon([(c - w, y0 + 20), (c - w + 50, y0), (c + w - 50, y0), (c + w, y0 + 20), (c + w - 26, y0 + 36), (c - w + 26, y0 + 36)], fill=(130, 165, 110), outline=L, width=5)
    d.polygon([(c - 200, BASE - 12 * P + 4), (c, 14), (c + 200, BASE - 12 * P + 4)], fill=(230, 180, 60), outline=L, width=5); im.save('guide.png')
