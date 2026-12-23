"""Codex raw/<job>/out.png -> out/<name>.png (+ state variants). python3.13 process.py [job ...]
Steps: key magenta -> decontaminate edge colours -> crop -> resize to 2x drawn size -> one global tone curve
(+ dark-line lift to the source's darkest outline) -> clean 9-slice bands (+ mirror) -> snap alpha -> variants by
colour maps learned from the original artist's own state pairs (tab -> tab_active, row_card -> row_card_selected/dim)."""
import sys, json
import numpy as np
from PIL import Image
from common import *
from fx import *
from measure import measure

# name: (job, size_2x, border L,R,T,B (PNG px), tone dict, mirror)
# OUTLINE: target outline V (median of the outermost game unit) taken from the original that has that colour
OUTLINE = {'card': 0.50, 'label': 0.63, 'header': 0.54, 'column': 0.54, 'price': 0.54, 'iapcard': 0.50, 'ribbon': 0.25,
           'bonus': 0.54, 'row': 0.87, 'row2': 0.83, 'today': 0.80, 'cell2': 0.80, 'input': 0.83, 'cell': 0.85, 'track': 0.34, 'fill': 0.29}
CFG = {
    'card':    ('card',    (282, 392), (44, 44, 44, 44), dict(), True),
    'label':   ('label',   (240, 52),  (40, 40, 0, 0),   dict(), True),
    'header':  ('header',  (322, 60),  (40, 40, 0, 0),   dict(), True),
    'column':  ('column',  (492, 718), (56, 56, 56, 56), dict(sat=0.84, gamma=1.0), True),
    'price':   ('price',   (376, 86),  (52, 52, 0, 0),   dict(sat=0.9), True),
    'iapcard': ('iapcard', (292, 660), (40, 40, 92, 40), dict(), True),
    'ribbon':  ('ribbon',  (132, 44),  (22, 40, 0, 0),   dict(), False),
    'bonus':   ('bonus',   (208, 52),  (28, 28, 0, 0),   dict(), True),
    'row':     ('row',     (944, 144), (36, 36, 36, 36), dict(), True),
    'input':   ('input',   (660, 108), (30, 30, 30, 30), dict(), True),
    'cell':    ('cell',    (100, 100), (24, 24, 24, 24), dict(), True),
    'row2':    ('row2',    (944, 144), (36, 36, 36, 36), dict(sat=0.85, gamma=1.0), True),
    'today':   ('today',   (100, 100), (24, 24, 24, 24), dict(sat=0.95, gamma=1.0), True),
    'cell2':   ('cell2',   (100, 100), (24, 24, 24, 24), dict(), True),
    'track':   ('track',   (600, 52),  (26, 26, 0, 0),   dict(), True),
    'fill':    ('fill',    (600, 40),  (20, 20, 0, 0),   dict(), True),
}

# outline hue for gold rims (orange-brown like tab_active / slider_fill) and blue hue squeeze toward the x1 blue (208-211)
WARM = {'price': 36, 'header': 36, 'bonus': 36, 'column': 34, 'today': 36, 'fill': 20, 'track': 36}
PULL_BLUE = (210, 0.35, 185, 265)
BLUE_JOBS = {'card', 'label', 'iapcard', 'row2', 'input', 'cell2'}
PULL_GOLD = (43, 0.5, 20, 75)          # tab_active hue 39-47; Codex lemon rims (55-60) read neon
GOLD_JOBS = {'price', 'header', 'bonus', 'column', 'today'}

def source_ref(job):
    src, border, (w, h), s = JOBS[job]
    return nine(x1(src), border, (round(w / s), round(h / s))), 1 / s

def auto_tone(im, ref, strength=0.7):
    a, b = measure(im, 2), measure(ref, 1)
    ks = 1 + (min(1.0, b['S_med'] / max(0.01, a['S_med'])) - 1) * strength if a['S_med'] > 0.05 else 1.0
    g = np.log(max(0.05, b['V_med'])) / np.log(max(0.05, a['V_med'])) if a['V_med'] < 0.995 else 1.0
    return dict(sat=float(ks), gamma=float(np.clip(1 + (g - 1) * strength, 0.85, 1.2)))

def build(name, raw='out.png', tone=None):
    job, size, border, tn, mir = CFG[name]
    im = Image.open(GIFT + 'raw/%s/%s' % (job, raw))
    im = key2(im)
    im = crop(im)
    im = resize(im, size)
    ref, unit = source_ref(job)
    t = dict(tn) if tone is None else tone
    if not t: t = auto_tone(im, ref)
    m0, mr = measure(im, 2), measure(ref, unit)
    floor = mr['outline_V_min']
    if m0['outline_V_min'] is not None and floor is not None and m0['outline_V_min'] < floor:
        t.update(floor=floor, knee=min(0.95, floor + 0.12))
    if name in BLUE_JOBS: t['pull'] = PULL_BLUE
    if name in GOLD_JOBS: t['pull'] = PULL_GOLD
    im = curve(im, **t)
    im = edge_hue(im)
    m1 = measure(im, 2)
    if m1['outline_V_med'] is not None and m1['outline_V_med'] > OUTLINE[name] + 0.06:
        im, f = outline(im, OUTLINE[name], warm_hue=WARM.get(name)); t['outline_f'] = f
    im = regularize(im, border, mirror=mir)
    im = snap_alpha(im)
    return im, t

GOLD = [('tab', 'tab_active'), ('row_card', 'row_card_selected')]
BLUE = [('tab_active', 'tab')]
GREY = [('row_card', 'row_card_dim')]

def gold(im):
    """claimable / hot / today: blue -> gold by the artist's tab -> tab_active map, then the gold outline of tab_active
    (V 0.54, hue <= 36) where the light outer bevel mapped to cream."""
    g = apply_lut(im, gold_lut())
    if measure(g, 2)['outline_V_med'] > 0.60:
        g = outline(g, 0.54, warm_hue=36)[0]
    return g

def grey(im):
    """done / missed / off: the original's disabled look = desaturated, a bit lighter (row_card -> row_card_dim)."""
    g = curve(im, sat=0.12, gamma=0.85)
    return apply_lut(g, lut_from(GREY), 0.35)

def save(im, n, log):
    """names starting with 'rejected/' go to review/rejected/ (first tries kept for the report), the rest to out/."""
    path = GIFT + ('review/' + n if n.startswith('rejected/') else 'out/' + n) + '.png'
    im.save(path); log[n] = list(im.size)

if __name__ == '__main__':
    names = sys.argv[1:] or list(CFG)
    log = {}
    for n in names:
        im, t = build(n)
        print(n, {k: (round(v, 3) if isinstance(v, float) else v) for k, v in t.items()})
        if n == 'card':
            save(im, 'gift_card', log); save(gold(im), 'gift_card_on', log); save(grey(im), 'gift_card_done', log)
        elif n == 'label':
            save(im, 'gift_card_label', log); save(gold(im), 'gift_card_label_on', log); save(grey(im), 'gift_card_label_done', log)
        elif n == 'header':
            save(im, 'gift_label_gold', log); save(apply_lut(im, lut_from(BLUE)), 'gift_label_blue', log)
        elif n == 'column':
            save(im, 'gift_column_red', log)
        elif n == 'price':
            save(im, 'gift_price_tab', log)
        elif n == 'iapcard':
            save(im, 'iap_card', log); save(gold(im), 'iap_card_hot', log); save(grey(im), 'iap_card_off', log)
        elif n == 'ribbon':
            save(im, 'iap_ribbon', log)
        elif n == 'bonus':
            save(im, 'iap_bonus', log)
        elif n == 'row':      # try 1 (list_row_bg): Codex dropped the blue, row vanished on the panel -> row2
            save(im, 'rejected/gift_row_try1', log)
        elif n == 'row2':
            save(im, 'gift_row', log); save(grey(im), 'gift_row_dim', log)
        elif n == 'today':
            save(im, 'gift_cal_today', log)
        elif n == 'cell2':
            save(im, 'gift_cal_cell', log); save(grey(im), 'gift_cal_missed', log)
        elif n == 'input':
            save(im, 'gift_input', log)
        elif n == 'cell':
            save(im, 'rejected/gift_cal_cell_try1', log); save(gold(im), 'rejected/gift_cal_today_try1', log)
        elif n == 'track':
            save(im, 'gift_bar_track', log)
        elif n == 'fill':
            save(im, 'gift_bar_fill', log)
    print(json.dumps(log))
