"""Shared helpers for the gift-frame redraw (design/ui-art/gift)."""
from PIL import Image
ROOT = '/Volumes/D/TEST/co-lau-loan-the/'
X1 = ROOT + 'games/Assets/GameAssets/ui/x1/'
GA = ROOT + 'games/Assets/GameAssets/'
GIFT = ROOT + 'design/ui-art/gift/'

def x1(name):
    return Image.open(X1 + name + '.png').convert('RGBA')

def nine(im, border, size):
    """9-slice im (border L,R,T,B px) to size (w,h) without scaling the corners."""
    L, R, T, B = border; W, H = im.size; w, h = size
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    xs = [(0, L, 0, L), (L, W - R, L, w - R), (W - R, W, w - R, w)]
    ys = [(0, T, 0, T), (T, H - B, T, h - B), (H - B, H, h - B, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 <= sx0 or sy1 <= sy0 or dx1 <= dx0 or dy1 <= dy0: continue
            piece = im.crop((sx0, sy0, sx1, sy1))
            if piece.size != (dx1 - dx0, dy1 - dy0):
                piece = piece.resize((dx1 - dx0, dy1 - dy0), Image.LANCZOS)
            out.paste(piece, (dx0, dy0))
    return out

def nine_scaled(im, border, size, scale):
    """Unity-style 9-slice where the border is drawn at `scale` (PNG px per game px)."""
    w, h = size
    tmp = nine(im, border, (max(sum(border[:2]) + 1, round(w / scale)), max(sum(border[2:]) + 1, round(h / scale))))
    return tmp.resize((w, h), Image.LANCZOS)

# frame jobs: source x1 asset, its border (L,R,T,B), drawn size (game units), s = game units per source px (title_plate 40 px tall drawn 26 high -> 0.65)
JOBS = {
    'card':    ('panel_plain',        (24, 24, 24, 24), (141, 196), 1.0),
    'label':   ('title_plate',        (24, 24, 0, 0),   (120, 26),  0.65),
    'header':  ('tab_active',         (16, 16, 16, 16), (196, 30),  0.6),
    'column':  ('panel_plain',        (24, 24, 24, 24), (246, 359), 1.25),
    'price':   ('title_plate',        (24, 24, 0, 0),   (188, 43),  1.075),
    'iapcard': ('panel_dialog_white', (20, 20, 44, 20), (146, 330), 1.0),
    'ribbon':  ('btn_red',            (16, 16, 16, 16), (66, 22),   0.45),
    'bonus':   ('tab_active',         (16, 16, 16, 16), (104, 26),  0.52),
    'row':     ('list_row_bg',        (8, 8, 8, 8),     (472, 72),  1.2),
    'input':   ('input_bg',           (10, 10, 10, 10), (330, 54),  1.38),
    'cell':    ('row_card',           (16, 16, 16, 16), (50, 50),   0.735),
    'today':   ('slot_frame_gold',    (10, 10, 10, 10), (50, 50),   1.04),
    'row2':    ('input_bg',           (10, 10, 10, 10), (472, 72),  1.85),
    'cell2':   ('row_card',           (16, 16, 16, 16), (50, 50),   0.735),
    'track':   ('slider_trough',      (8, 8, 8, 8),     (400, 26),  1.6),
    'fill':    ('slider_fill',        (5, 5, 5, 5),     (400, 20),  2.0),
}
