"""Gift icon (Phúc lợi tabs Online / Nạp đầu, drawn 36 units, PNG 128x128): Codex raw/icon_*/out.png -> key, crop,
fit 128x128 (bottom-centred, 3 px margin), coloured outline + hue fix like the frames; review/icon.png with numbers.
python3.13 icon.py [pick]   (pick = icon_fc_a | icon_fc_b; writes out/gift_ic_tri_an.png)"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from common import *
from fx import *
from measure import measure

def build(job, outline_v=0.40):
    im = crop(key2(Image.open(GIFT + 'raw/%s/out.png' % job)))
    k = min(122 / im.width, 122 / im.height)
    im = resize(im, (round(im.width * k), round(im.height * k)))
    cv = Image.new('RGBA', (128, 128), (0, 0, 0, 0))
    cv.alpha_composite(im, ((128 - im.width) // 2, 128 - 3 - im.height))
    cv = edge_hue(cv, width=2, inner=(3, 5), r=3)
    m = measure(cv, 128 / 36)
    if m['outline_V_med'] > outline_v + 0.06:
        cv = outline(cv, outline_v, width=2, warm_hue=None)[0]
    return snap_alpha(cv)

def at36(im): return im.resize((36, 36), Image.LANCZOS)
def up(im, k): return im.resize((im.width * k, im.height * k), Image.NEAREST)

if __name__ == '__main__':
    cands = {j: build(j) for j in ('icon_fc_a', 'icon_fc_b', 'icon_i22')}
    for j, im in cands.items(): im.save(GIFT + 'review/rejected/%s.png' % j if j == 'icon_i22' else GIFT + 'review/%s.png' % j)
    pick = sys.argv[1] if len(sys.argv) > 1 else None
    if pick: cands[pick].save(GIFT + 'out/gift_ic_tri_an.png')
    src = x1('icon_quick_first_charge'); box = src.crop((10, 6, 54, 58))
    old = Image.open(GA + 'ui/gift_ic_tri_an.png').convert('RGBA') if not pick else None
    others = [Image.open(GA + 'ui/%s.png' % n).convert('RGBA') for n in ('gift_ic_diem_danh', 'gift_ic_ma_qua')]
    font = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 14)
    out = Image.new('RGBA', (1500, 760), (236, 243, 250, 255)); d = ImageDraw.Draw(out)
    x = 10
    items = [(up(src, 3), 'x1/icon_quick_first_charge 3x (source)')]
    for j, im in cands.items(): items.append((up(at36(im), 3), '%s at 36 units, 3x' % j))
    for im, cap in items:
        d.text((x, 6), cap, fill='black', font=font); out.alpha_composite(im, (x, 26)); x += max(im.width, 230) + 20
    # tab mock: x1 tab 112x68 drawn at 2x with icon 36 + label, next to the other tab icons
    y = 220; x = 10
    tab = nine(x1('tab'), (16, 16, 16, 16), (112, 68)).resize((224, 136), Image.LANCZOS)
    tab_on = nine(x1('tab_active'), (16, 16, 16, 16), (124, 76)).resize((248, 152), Image.LANCZOS)
    ff = ImageFont.truetype(GA + 'fonts/ttf/barmene_bold.ttf', 28)
    for row, (j, im) in enumerate([(j, im) for j, im in cands.items()] + ([('old AI', Image.open(GA + 'ui/gift_ic_tri_an.png').convert('RGBA'))] if True else [])):
        x = 10; d.text((x, y + row * 130 + 50), j, fill='black', font=font); x = 120
        for t, (ic, lab) in enumerate([(im, 'Online'), (others[0], 'Điểm danh'), (others[1], 'Giftcode'), (im, 'Nạp đầu')]):
            bg = tab_on if t == 0 else tab
            out.alpha_composite(bg.resize((224, 120)), (x, y + row * 130))
            out.alpha_composite(ic.resize((72, 72), Image.LANCZOS), (x + 76, y + row * 130 + 6))
            d.text((x + 112, y + row * 130 + 96), lab, font=ff, fill='white', anchor='mm', stroke_width=2, stroke_fill=(40, 70, 120))
            x += 240
    out.save(GIFT + 'review/icon.png')
    for j, im in cands.items(): print(j, measure(at36(im), 1))
    print('source fc (64px disc, 36/64 scale)', measure(src.resize((36, 36), Image.LANCZOS), 1))
