"""letters.py: the two lines of a title, set by code in the game font (Codex misspells Vietnamese accents).

line(text, height, colour, width=None) -> (picture, mask of the letter faces), both at S times the sheet size.
Look read off 9264, 9288, 9291: fat rounded letters, three-tone gradient, darker foot, white gloss on the upper left, thick dark outline.
"""
import unicodedata
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
from pathlib import Path
FONT = str(Path(__file__).resolve().parents[2] / 'games/Assets/GameAssets/fonts/ttf/barmene_bold.ttf')
S = 8
OUTLINE = 4.2
# top, middle, bottom of the face, foot (bevel), outline
COLOURS = {
    'lua': ('ffd23a', 'ff7a1a', 'e81e14', '8e0a0a', '2c0606'), 'camvang': ('fff0a0', 'ffc22a', 'f08a10', '9a4406', '2c0f04'),
    'vang': ('fff6a8', 'ffd42a', 'f3a00c', 'a35a04', '2e1503'), 'bacxanh': ('ffffff', 'cfe6ff', '7fb2f0', '2f5fa8', '0a1838'),
    'tim': ('f3dcff', 'c07bff', '7a2fe0', '4a128f', '1c0736'), 'nong': ('ffffff', 'fff6b0', 'ffcf3a', 'ff8a14', '5c1404'),
    'do': ('ffb08a', 'f23a2a', 'b80d12', '6e0510', '2a0408'), 'ngoc': ('d8ffe0', '35d98a', '0a9a63', '04603f', '04261c'),
    'bang': ('ffffff', 'c4f1ff', '52bdf5', '1c6fc4', '08204a'), 'la': ('e8ff9a', '6fd32c', '1f8f24', '0c5a1c', '08250c'),
    'xuong': ('fffdf0', 'f5e2b4', 'd0a868', '86592a', '2b1609'), 'thep': ('f4f8ff', 'a9bbd6', '5f7699', '33435f', '111a2c'),
    'trang': ('ffffff', 'ffffff', 'e6f6ff', 'a9d6ff', '0a1838'), 'dat': ('fff3b0', 'ffcf3a', 'd98a12', '8a4e06', '2c1604'),
    'dong': ('ffe9c8', 'f7a35c', 'c2591e', '702a0a', '2a0e04'), 'xanh': ('a8ecff', '3fb4ff', '1668e6', '0b3590', '08122e')}
rgb = lambda h: np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def blur(m, r):
    return m.filter(ImageFilter.GaussianBlur(r * S))


def grow(m, r):
    """Mask grown by r sheet pixels with round corners and a smooth edge."""
    a = np.asarray(m) > 127
    from scipy import ndimage as nd
    d = nd.distance_transform_edt(~a)
    return Image.fromarray(np.uint8(np.clip(r * S - d + .5, 0, 1) * 255))


def shrink(m, r):
    from scipy import ndimage as nd
    d = nd.distance_transform_edt(np.asarray(m) > 127)
    return Image.fromarray(np.uint8(np.clip(d - r * S + .5, 0, 1) * 255))


HORN = '\u031b'
plain = lambda ch: unicodedata.normalize('NFC', unicodedata.normalize('NFD', ch).replace(HORN, ''))
horned = lambda ch: HORN in unicodedata.normalize('NFD', ch)


def horn(font, ch, size, at, height, weight):
    """The horn of Ư and Ơ, too thin in the font to survive the rounding: drawn bigger, at the upper right of the fat letter."""
    from scipy import ndimage as nd
    low = 'Ư' if unicodedata.normalize('NFD', ch)[0] in 'Uu' else 'Ơ'
    two = []
    for c in (low, plain(low)):
        m = Image.new('L', size)
        ImageDraw.Draw(m).text(at, c, font=font, fill=255)
        two.append(np.asarray(m) > 127)
    h = two[0] & ~nd.binary_dilation(two[1], iterations=2)
    lab, n = nd.label(h)
    h = lab == 1 + int(np.argmax(nd.sum(h, lab, range(1, n + 1))))
    y, x = np.nonzero(h)
    k = 1.55
    part = Image.fromarray(np.uint8(h[y.min():y.max() + 1, x.min():x.max() + 1]) * 255)
    part = part.resize((round(part.width * k), round(part.height * k * .92)), Image.LANCZOS)
    out = Image.new('L', size)
    out.paste(part, (round(x.min() + weight * .55), round(y.max() + weight * .6 - part.height)))
    return grow(out, weight / S * .62)


def glyph(font, ch, size, at, height, weight):
    """One fat letter with rounded corners; its accents move away from the body so they stay readable at game size."""
    from scipy import ndimage as nd
    g = Image.new('L', size)
    ImageDraw.Draw(g).text(at, plain(ch), font=font, fill=255)
    lab, n = nd.label(np.asarray(g) > 127)
    if not n:
        return g
    area = nd.sum(np.ones_like(lab), lab, range(1, n + 1))
    body = int(np.argmax(area)) + 1
    ys = {i + 1: c[0] for i, c in enumerate(nd.center_of_mass(np.ones_like(lab), lab, range(1, n + 1)))}
    out = Image.new('L', size)
    step = height * S
    above = sorted((i for i in ys if i != body and ys[i] < ys[body]), key=lambda i: -ys[i])
    for i in ys:
        part = Image.fromarray(np.uint8(lab == i) * 255)
        if i == body:
            r = .06 * height                                 # round the corners, then fatten
            part = grow(grow(shrink(part, r), r), weight / S)
        else:
            move = .10 * step if ys[i] > ys[body] else -(.105 + .06 * above.index(i)) * step
            part = ImageChops.offset(grow(part, weight / S * 1.1), 0, round(move))
        out = ImageChops.lighter(out, part)
    return ImageChops.lighter(out, horn(font, ch, size, at, height, weight)) if horned(ch) else out


def GAPS(glyphs, font):
    """(right edge, left edge) around every gap between two letters; a blank belongs to no letter."""
    ink = [(x + font.getbbox(c)[0], x + font.getbbox(c)[2]) for c, x in glyphs if c != ' ']
    return [(a[1], b[0]) for a, b in zip(ink, ink[1:])]


def lean(g, angle, rise):
    """One letter turned by `angle` degrees around its own middle and moved up by `rise` picture pixels."""
    box = g.getbbox()
    if not box or not (angle or rise):
        return g
    mid = ((box[0] + box[2]) / 2, (box[1] + box[3]) / 2)
    return g.rotate(angle, Image.BICUBIC, center=mid, translate=(0, -round(rise)))


def line(text, height, colour, width=None, outline=OUTLINE, fat=0.045, dance=None):
    """`height` = height of a capital letter without accents, in sheet pixels; `width` squeezes or widens the line (outline included).
    `dance` = (degrees, height in letter heights) of every letter in turn, blanks not counted: hand-set letters like 9291 instead of a ruler-straight line."""
    probe = ImageFont.truetype(FONT, 400)
    cap = probe.getbbox('H')
    k = height * S / ((cap[3] - cap[1]) * (1 + 2 * fat))
    font = ImageFont.truetype(FONT, round(400 * k))
    weight = round(height * S * fat)
    x, glyphs = 0, []
    for ch in text:                                          # letters set one by one with a little more room for the fat edge
        glyphs.append((ch, x))
        x += font.getlength(ch) + (weight * 1.5 if ch != ' ' else 0) + (weight * 2.6 if horned(ch) else 0)
    pad = round((outline + 2) * S) + 2 * weight              # T, V and Đ reach out to the left
    up = round(height * S * .75)                             # accents
    down = round(height * S * .45)
    base = font.getbbox('H')
    size = round(x) + 2 * pad, base[3] - base[1] + up + down + 2 * pad
    m = Image.new('L', size)
    moves, own = iter(dance or ()), []
    for ch, gx in glyphs:
        g = glyph(font, ch, size, (pad + gx, pad + up - base[1]), height, weight)
        angle, rise = next(moves, (0, 0)) if ch != ' ' else (0, 0)
        g = lean(g, angle, rise * height * S)
        m = ImageChops.lighter(m, g)
        if ch != ' ':
            own.append(g)
    box = m.getbbox()
    if width:
        want = width * S - 2 * outline * S
        core = m.crop(box).resize((round(want), box[3] - box[1]), Image.LANCZOS)
        m = Image.new('L', (core.width + 2 * pad, m.height))
        m.paste(core, (pad, box[1]))
    cuts = [pad] + [pad + (x1 + x2) // 2 for x1, x2 in GAPS(glyphs, font)] + [m.width - pad]
    m.info['cuts'] = [round(c * (m.width - 2 * pad) / max(1, x) + pad * (1 - (m.width - 2 * pad) / max(1, x))) for c in cuts]
    m.info['own'] = own if dance else None                   # leaning letters reach over the cuts: every one keeps its own mask
    top, mid, low, foot, ink = map(rgb, COLOURS[colour])
    a = np.asarray(m).astype(float) / 255
    y0, y1 = pad + up - weight, pad + up + base[3] - base[1] + weight
    t = np.clip((np.arange(m.height) - y0) / (y1 - y0), 0, 1)[:, None, None]
    face = np.where(t < .5, top + (mid - top) * t * 2, mid + (low - mid) * (t * 2 - 1)) * np.ones((1, m.width, 1))
    # foot: the lower edge of every stroke is darker
    cut = ImageChops.subtract(m, ImageChops.offset(m, 0, -round(height * S * .07)))
    f = np.asarray(blur(cut, .25)).astype(float)[..., None] / 255 * .85
    face = face * (1 - f) + foot * f
    # gloss: a thin soft white band inside the upper left edge
    inner = shrink(m, height * .055)
    g = ImageChops.subtract(inner, ImageChops.offset(inner, round(height * S * .03), round(height * S * .055)))
    g = np.asarray(blur(g, .22)).astype(float)[..., None] / 255
    g *= np.clip(1.15 - t, .0, 1) * (.55 if dance else .9)   # hand-set letters are painted, not glossy
    face = face * (1 - g) + 255 * g
    out = Image.new('RGBA', m.size, tuple(int(v) for v in ink) + (0,))
    from scipy import ndimage as nd
    edge = grow(m, outline + 1.5)                            # grown further and back: no slits between the letters
    edge = np.asarray(shrink(edge, 1.5)).copy()
    hole, n = nd.label(edge < 128)
    for i, size in enumerate(nd.sum(np.ones_like(hole), hole, range(1, n + 1)), 1):
        if size < (4 * S) ** 2:
            edge[nd.binary_dilation(hole == i, iterations=3)] = 255
    out.putalpha(Image.fromarray(edge))
    out.alpha_composite(Image.fromarray(np.uint8(np.clip(np.dstack([face, a * 255]), 0, 255)), 'RGBA'))
    return out, m


if __name__ == '__main__':
    import sys
    o = Image.new('RGBA', (2600, 1500), (90, 110, 90, 255))
    for i, (t, h, c) in enumerate((('CHÚA TỂ', 20, 'camvang'), ('LUYỆN NGỤC', 33, 'lua'), ('CHIẾN THẦN', 33, 'vang'), ('BẤT BẠI', 20, 'bacxanh'))):
        p, _ = line(t, h, c)
        print(t, p.width / S, p.height / S)
        o.alpha_composite(p, (20, 20 + i * 350))
    o.save(sys.argv[1])
