"""Sói Tuyết: khăn đỏ thẫm ngả hồng bị phép tách nền magenta ăn mất (đuôi khăn dưới khoá thành vụn) -> đỏ thuần. Chạy trước khi dựng."""
from pathlib import Path

from PIL import Image

D = Path(__file__).resolve().parent
for name in ('battle', 'walk'):
    im = Image.open(D / f'codex_{name}.png').convert('RGB')
    px, n = im.load(), 0
    for y in range(im.height):
        for x in range(im.width):
            r, g, b = px[x, y]
            if r > 104 and b > g + 10 and b < r * .62 and g < r * .5:
                px[x, y] = r, g, g + 8
                n += 1
    im.save(D / f'codex_{name}.png')
    print(name, 'khăn', n)
