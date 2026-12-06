import sys
from PIL import Image, ImageDraw, ImageFont
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'study')
os.makedirs(OUT, exist_ok=True)
os.chdir(OUT)
import compose as c
F = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Unicode.ttf', 22)
BG = (214, 214, 214, 255)
def cell(layers, a, s, sc=2, crop=True):
    im = c.compose(layers, a, s, sc)
    bg = Image.new('RGBA', im.size, BG); bg.alpha_composite(im); return bg.convert('RGB')
def board(rows, out, poses=((0,0),(1,0),(1,3),(2,0),(2,1),(2,2),(2,3)), sc=2):
    w = (168 + 120) * sc; h = (162 + 120) * sc
    B = Image.new('RGB', (w * len(poses), (h + 30) * len(rows)), (255, 255, 255))
    d = ImageDraw.Draw(B)
    for r, (label, layers) in enumerate(rows):
        d.text((6, r * (h + 30) + 4), label, fill=(0, 0, 0), font=F)
        for i, (a, s) in enumerate(poses):
            B.paste(cell(layers, a, s, sc), (i * w, r * (h + 30) + 30))
    B.save(out)
M, Fm = [99000, 60300], [99000, 60100]
sets101 = [('Tiên nam 94000/74000/89100', M + [94000, 74000, 89100]), ('Tiên nữ 98000/78000', Fm + [98000, 78000, 89100]),
           ('Ma nam 94100/74100/89000', M + [94100, 74100, 89000]), ('Ma nữ 98100/78100', Fm + [98100, 78100, 89000]),
           ('Tử Thần nam 94200/74200/89200', M + [94200, 74200, 89200]), ('Tử Thần nữ 98200/78200', Fm + [98200, 78200, 89200]),
           ('Thần Long nam 94300/74300/89300', M + [94300, 74300, 89300]), ('Thần Long nữ 98300/78300', Fm + [98300, 78300, 89300])]
board(sets101[:4], 'b101_a.png'); board(sets101[4:], 'b101_b.png')
# không vũ khí, chỉ đứng + chạy, để xem áo/mũ
board([(l.split()[0] + ' ' + l.split()[1] + ' (không vũ khí)', ls[:-1]) for l, ls in sets101], 'b101_nowpn.png',
      poses=((0,0),(0,1),(1,0),(1,2),(1,4),(3,0),(4,0),(5,0)))
sets51 = [('Đại Tướng nam 91000/71200/80600', M + [91000, 71200, 80600]), ('Đại Tướng nữ 96000/76500', Fm + [96000, 76500, 80600]),
          ('Anh Hùng nam 92400/72400/83100', M + [92400, 72400, 83100]), ('Anh Hùng nữ 97400/77400', Fm + [97400, 77400, 83100]),
          ('Long Quân nam 92000/72000/83200', M + [92000, 72000, 83200]), ('Âu Cơ nữ 97100/77100', Fm + [97100, 77100, 83200]),
          ('Ma Cà Rồng nam 91200/71700/82800', M + [91200, 71700, 82800]), ('Ma Cà Rồng nữ 96200/76600', Fm + [96200, 76600, 82800]),
          ('Quỷ nam 90900/71800/80700', M + [90900, 71800, 80700]), ('Phù Thủy nữ 96300/76700', Fm + [96300, 76700, 80700])]
board(sets51[:5], 'b51_a.png'); board(sets51[5:], 'b51_b.png')
