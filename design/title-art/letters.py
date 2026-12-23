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
# top, above the middle, below the middle, bottom, ink (outline), side (the thick lower edge), rim (the thin light line), metal (a wavy horizon).
# Read off the originals 9264, 9288, 9291: two full hues from top to bottom, no milky white (the owner: "nhìn nhựa nhựa").
COLOURS = {
    'lua': ('ffd02e', 'ff8d06', 'f5400e', 'd81010', '2c0404', '7a0606', 'ffedb0', 0),
    'vang': ('ffe253', 'ffcd0c', 'ec9602', 'f9c21a', '2e1002', 'a85400', 'fff8c8', 1),
    'dat': ('ffd65a', 'f4b21c', 'cd7a08', 'e8a526', '2c1202', '8a4400', 'fff2c0', 1),
    'bacxanh': ('e9f3fd', 'bcd3ec', '7c9fcc', 'a9c6e6', '07142f', '35558a', 'ffffff', 1),
    'thep': ('e6ecf4', 'b4c0d0', '74849c', '9dacc2', '0e1622', '344158', 'ffffff', 1),
    'nung': ('eef1f5', 'bcc5d2', 'f07a1c', 'd93a0a', '1c0c08', '6a1a04', 'ffffff', 1),
    'dong': ('ffc884', 'ee9340', 'bd5818', 'de8034', '2a0c02', '6a2806', 'ffeccb', 1),
    'kem': ('fff5d6', 'f9e2b0', 'e4b871', 'f0cf92', '330807', '84501f', 'ffffff', 1),
    'xuong': ('fbeec4', 'ecd59e', 'cda464', 'dcb87a', '2a1608', '6d4620', 'fffdf0', 0),
    'do': ('ff7a3c', 'ee3a20', 'cc1612', 'a40a12', '2a0306', '5c0409', 'ffc9a0', 0),
    'xanh': ('5cd4f3', '37bbf9', '0d87f2', '0560dc', '04103a', '03307f', 'b4f2ff', 0),
    'bang': ('b4efff', '6dd2f8', '2f9fe4', '1b76c8', '06193e', '0d4583', 'f2feff', 0),
    'tim': ('cf8cf8', 'a351e6', '7729c6', '5814a4', '17062b', '35096a', 'efd0ff', 0),
    'ngoc': ('82ffb8', '32d58c', '11a067', '097b50', '03211a', '04402b', 'cdfbdc', 0),
    'la': ('cbe75a', '86c42a', '45931c', '2f7414', '0a2108', '17480c', 'f4fcb8', 0),
    'trang': ('ffffff', 'ffffff', 'f2f8ff', 'e6f2ff', '0a1838', 'a9d6ff', 'ffffff', 0),
    'nong': ('ffffff', 'fff6b0', 'ffdf5a', 'ffc02a', '5c1404', 'ff8a14', 'ffffff', 0)}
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
    *ramp, ink, side, rim = map(rgb, COLOURS[colour][:7])
    metal = COLOURS[colour][7]
    a = np.asarray(m).astype(float) / 255
    y0, y1 = pad + up - weight, pad + up + base[3] - base[1] + weight
    yy, xx = np.mgrid[:m.height, :m.width]
    # metal: the horizon rises and falls through the letters, the upper half turns into the lower one at once
    hill = .045 * np.sin(xx / (height * S) * 4.1 + 1.3) + .025 * np.sin(xx / (height * S) * 9.7) if metal else 0
    t = np.clip((yy - y0) / (y1 - y0) + hill, 0, 1)
    stops = (0, .52, .57, 1) if metal else (0, .34, .7, 1)
    face = np.dstack([np.interp(t, stops, [c[i] for c in ramp]) for i in range(3)])
    soft = lambda mask, r: np.asarray(blur(mask, r)).astype(float)[..., None] / 255
    # the thick lower edge: the letter is a board seen a little from above
    front = ImageChops.offset(m, 0, -round(height * S * .065))
    under = soft(ImageChops.subtract(m, front), .12)
    face = face * (1 - under) + side * under
    # a thin light line just inside the edge of the board: strong at the top, weak at the foot
    core = ImageChops.darker(front, m)
    line_ = soft(ImageChops.subtract(shrink(core, .35), shrink(core, 1.15)), .16)
    upward = soft(ImageChops.subtract(core, ImageChops.offset(core, 0, round(height * S * .05))), .3)
    line_ = line_ * np.clip(.3 + .7 * upward, 0, 1) * (.85 if height > 25 else .7)
    face = face * (1 - line_) + rim * line_
    # one soft light on the shoulder of the strokes, in the colour of the letter
    glow = soft(ImageChops.subtract(shrink(core, height * .05), ImageChops.offset(shrink(core, height * .05), round(height * S * .02), round(height * S * .10))), .55)
    glow = glow * np.clip(.75 - t[..., None], 0, 1) * .55
    face = face * (1 - glow) + rim * glow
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
    for i, (t, h, c) in enumerate((('CHÚA TỂ', 20, 'tim'), ('LUYỆN NGỤC', 33, 'lua'), ('CHIẾN THẦN', 33, 'vang'), ('BẤT BẠI', 20, 'bacxanh'))):
        p, _ = line(t, h, c)
        print(t, p.width / S, p.height / S)
        o.alpha_composite(p, (20, 20 + i * 350))
    o.save(sys.argv[1])
