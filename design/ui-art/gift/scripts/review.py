"""Review sheets: review/<frame>.png (source vs new at 3x drawn size + numbers + 9-sliced at real sizes on a game-like
background), review/all.png, and the numbers table for report.md (review/metrics.json)."""
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from common import *
from measure import measure

OUT = GIFT + 'out/'; REV = GIFT + 'review/'
BG = (38, 50, 72, 255)          # dark blue-grey like the game's dimmed world behind windows
PANEL = (236, 243, 250, 255)    # panel_plain inner (window body the frames sit on)
try: FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial.ttf', 14)
except Exception: FONT = ImageFont.load_default()

# frame: (png names, job for the source, border px, drawn sizes [(w,h)], old AI asset)
F = {
    'card':   (['gift_card', 'gift_card_on', 'gift_card_done'], 'card', (44, 44, 44, 44), [(141, 196), (124, 172), (126, 176), (132, 182)], 'ui/gift_card_on'),
    'label':  (['gift_card_label', 'gift_card_label_on', 'gift_card_label_done'], 'label', (40, 40, 0, 0), [(120, 22), (100, 22), (92, 22)], None),
    'header': (['gift_label_gold', 'gift_label_blue'], 'header', (40, 40, 0, 0), [(161, 30), (228, 29), (230, 32)], 'ui/gift_label_gold'),
    'column': (['gift_column_red'], 'column', (56, 56, 56, 56), [(246, 359), (228, 150)], 'ui/gift_column_red'),
    'price':  (['gift_price_tab'], 'price', (52, 52, 0, 0), [(188, 43), (150, 40)], 'ui/gift_price_tab'),
    'iapcard': (['iap_card', 'iap_card_hot', 'iap_card_off'], 'iapcard', (40, 40, 92, 40), [(142, 320), (140, 290), (140, 272)], 'unclassified/iap_card'),
    'ribbon': (['iap_ribbon'], 'ribbon', (22, 40, 0, 0), [(66, 22), (80, 24)], 'unclassified/iap_ribbon'),
    'bonus':  (['iap_bonus'], 'bonus', (28, 28, 0, 0), [(104, 26), (70, 26)], 'unclassified/iap_bonus'),
    'row':    (['gift_row', 'gift_row_dim'], 'row2', (36, 36, 36, 36), [(472, 72), (430, 72)], 'ui/gift_row'),
    'input':  (['gift_input'], 'input', (30, 30, 30, 30), [(330, 54), (344, 54)], 'ui/gift_input'),
    'cell':   (['gift_cal_cell', 'gift_cal_missed'], 'cell2', (24, 24, 24, 24), [(46, 46), (50, 50), (54, 54)], 'ui/gift_cal_cell'),
    'today':  (['gift_cal_today'], 'today', (24, 24, 24, 24), [(46, 46), (50, 50), (54, 54)], 'ui/gift_cal_today'),
    'track':  (['gift_bar_track'], 'track', (26, 26, 0, 0), [(300, 20), (400, 26)], 'ui/gift_bar_track'),
    'fill':   (['gift_bar_fill'], 'fill', (20, 20, 0, 0), [(394, 20), (120, 20), (294, 14)], 'ui/gift_bar_fill'),
}

def up(im, k): return im.resize((im.width * k, im.height * k), Image.NEAREST)

def drawn(png, border, size, zoom=2):
    """Unity 9-slice of a 2x PNG drawn at `size` game units, shown at `zoom` px per unit."""
    k = zoom / 2
    tmp = nine(png, border, (round(size[0] * 2), round(size[1] * 2)))
    return tmp.resize((round(size[0] * zoom), round(size[1] * zoom)), Image.LANCZOS) if k != 1 else tmp

def at_drawn(png, size):
    return png.resize(size, Image.LANCZOS)

def sheet(frame):
    names, job, border, sizes, old = F[frame]
    src, sb, (w, h), s = JOBS[job]
    ref = nine(x1(src), sb, (round(w / s), round(h / s)))
    pngs = [Image.open(OUT + n + '.png').convert('RGBA') for n in names]
    blocks = []                       # (image, caption, bg)
    blocks.append((up(ref, 3), 'ui/x1/%s (source, 9-sliced, 3x)' % src, PANEL))
    for n, p in zip(names, pngs):
        blocks.append((up(at_drawn(p, (round(p.width / 2), round(p.height / 2))), 3), n + ' at drawn size, 3x', PANEL))
    if old:
        o = Image.open(GA + old + '.png').convert('RGBA')
        blocks.append((o.resize((round(o.width * 1.5), round(o.height * 1.5)), Image.LANCZOS), 'old AI: ' + old + ' (1.5x)', PANEL))
    rows = [blocks]
    for p, n in zip(pngs, names):
        rows.append([(drawn(p, border, sz), '%s %dx%d (2x)' % (n, *sz), BG) for sz in sizes])
    # metrics: both at drawn scale (1 px = 1 game unit)
    mr = measure(ref, 1)
    ms = {n: measure(at_drawn(p, (round(p.width / 2), round(p.height / 2))), 1) for n, p in zip(names, pngs)}
    ms2 = {n: measure(p, 2) for n, p in zip(names, pngs)}
    W = max(sum(b[0].width + 24 for b in r) for r in rows) + 24
    H = sum(max(b[0].height for b in r) + 40 for r in rows) + 30 + 18 * (2 + len(names))
    out = Image.new('RGBA', (max(W, 900), H), (30, 34, 44, 255)); d = ImageDraw.Draw(out)
    y = 10
    for r in rows:
        x = 12; rh = max(b[0].height for b in r)
        for im, cap, bg in r:
            box = Image.new('RGBA', (im.width + 12, im.height + 12), bg); box.alpha_composite(im, (6, 6))
            out.alpha_composite(box, (x, y + 18)); d.text((x, y), cap, fill='white', font=FONT); x += im.width + 24
        y += rh + 40
    keys = ['outline_V_min', 'outline_V_med', 'dark5_V', 'grain_lap_med', 'grain_lap_p90', 'noise_flat_med', 'noise_flat_p90', 'hue_p10', 'hue_p90', 'S_med', 'V_med', 'rim_dark_px', 'mirror_diff']
    d.text((12, y), 'metric        ' + '  '.join(keys), fill='white', font=FONT); y += 18
    d.text((12, y), 'source %-18s' % src + '  '.join(str(mr[k]) for k in keys), fill=(170, 220, 255), font=FONT); y += 18
    for n in names:
        d.text((12, y), 'new    %-18s' % n + '  '.join(str(ms[n][k]) for k in keys), fill=(255, 230, 150), font=FONT); y += 18
    out.save(REV + frame + '.png')
    return dict(source=src, source_metrics=mr, new=ms, new_2x=ms2)

def all_sheet(frames=None):
    """review/all.png: per frame the ui/x1 source (at drawn size, 2x) then every new PNG (native 2x), on the window panel colour."""
    frames = frames or list(F)
    rows = []
    for f in frames:
        names, job, border, sizes, old = F[f]
        src, sb, (w, h), s = JOBS[job]
        ref = nine(x1(src), sb, (round(w / s), round(h / s)))
        items = [(up(ref, 2), 'x1/' + src)]
        for n in names:
            items.append((Image.open(OUT + n + '.png').convert('RGBA'), n))
        rows.append((f, items))
    W = max(sum(i.width + 20 for i, _ in it) for _, it in rows) + 140
    H = sum(max(i.height for i, _ in it) + 34 for _, it in rows) + 10
    out = Image.new('RGBA', (W, H), PANEL); d = ImageDraw.Draw(out)
    y = 8
    for f, it in rows:
        x = 130; d.text((8, y + 20), f, fill=(20, 40, 80), font=FONT)
        for im, cap in it:
            d.text((x, y), cap, fill=(60, 60, 60), font=FONT); out.alpha_composite(im, (x, y + 18)); x += im.width + 20
        y += max(i.height for i, _ in it) + 34
    bgd = Image.new('RGBA', out.size, BG); bgd.alpha_composite(out)
    out.save(REV + 'all.png')

if __name__ == '__main__':
    import sys
    allm = {}
    for f in (sys.argv[1:] or F): allm[f] = sheet(f)
    all_sheet()
    old = {}
    try: old = json.load(open(REV + 'metrics.json'))
    except Exception: pass
    old.update(allm); json.dump(old, open(REV + 'metrics.json', 'w'), indent=1)
    for f, m in allm.items():
        print(f, 'SRC', m['source_metrics']); [print('   ', n, v) for n, v in m['new'].items()]
