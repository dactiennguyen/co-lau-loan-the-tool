"""Title badge (danh hiệu): 96x96 purple card, small emblem on top, one or two lines of fat outlined letters below. The
letters are set by code in a font of the game: Codex misspells Vietnamese accents. The emblem is a picture of a `danhhieu`
job, of any other cut icon, or nothing.

python3.13 title.py OUT.png COLOUR "DÒNG 1" ["DÒNG 2"] [--emblem PICTURE.png]
COLOUR: xanh tim lua vang bac dong la
"""
import sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont
from cards import GA, card, image

S = 8
# top, middle, bottom of the letters, outline; read off i246, i250, i254, i332-i334, i210
COLOURS = {
    'xanh': ('5fd0ff', '22a0ff', '0f62e0', '06121f'), 'tim': ('d58cff', 'a63cf5', '6a1cc8', '1a0726'),
    'lua': ('ffb020', 'ff5a1e', 'e01818', '280404'), 'vang': ('fff08a', 'ffcf1e', 'e08a08', '2a1204'),
    'bac': ('ffffff', 'c3cad8', '8b94a8', '15171f'), 'dong': ('ffd9a0', 'ea9448', 'a9541c', '2a0f04'),
    'la': ('d8f09a', '9bd04e', '5c9a2c', '12402c')}
hexa = lambda h: np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float)


def line(text, width, height, colours):
    """One line of letters, at most `width` x `height` icon pixels with its outline, at S times the size."""
    font = ImageFont.truetype(str(GA / 'fonts/ttf/barmene_bold.ttf'), 60 * S)
    box = ImageDraw.Draw(Image.new('L', (1, 1))).textbbox((0, 0), text, font=font, stroke_width=S)
    k = min((width - 7) * S / (box[2] - box[0]), (height - 5) * S / (box[3] - box[1]))
    font = ImageFont.truetype(str(GA / 'fonts/ttf/barmene_bold.ttf'), round(60 * S * k))
    fat = round(0.5 * S)                                      # the font is a little thin next to the originals
    box = ImageDraw.Draw(Image.new('L', (1, 1))).textbbox((0, 0), text, font=font, stroke_width=fat)
    pad = 6 * S
    size = (box[2] - box[0] + 2 * pad, box[3] - box[1] + 2 * pad)
    m = Image.new('L', size)
    ImageDraw.Draw(m).text((pad - box[0], pad - box[1]), text, font=font, fill=255, stroke_width=fat)
    top, mid, low, ink = map(hexa, colours)
    t = np.linspace(0, 1, size[1] - 2 * pad)
    t = np.pad(t, pad, mode='edge')[:, None, None]
    fill = np.where(t < 0.5, top + (mid - top) * t * 2, mid + (low - mid) * (t * 2 - 1)) * np.ones((1, size[0], 1))
    edge = ImageChops.subtract(m, ImageChops.offset(m, 0, S)).filter(ImageFilter.GaussianBlur(S / 4))     # light upper edge
    e = np.asarray(edge)[..., None] / 255 * 0.55
    fill = fill * (1 - e) + 255 * e
    out = Image.new('RGBA', size)
    around = m.filter(ImageFilter.GaussianBlur(2 * S)).point(lambda v: min(255, max(0, (v - 10) * 12)))
    out.paste(tuple(int(v) for v in ink) + (255,), (0, 0) + size, around)
    out.alpha_composite(image(np.dstack([fill, np.asarray(m).astype(float)])))
    out = out.crop(out.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox())
    wide = min(width * S, round(out.width * 1.3))             # short words are set wide, as in the originals
    return out.resize((wide, out.height), Image.LANCZOS) if wide > out.width else out


def badge(colour, lines, emblem=None):
    lay = Image.new('RGBA', (96 * S, 96 * S))
    top = 8
    if emblem:
        em = emblem.crop(emblem.getchannel('A').point(lambda v: 255 * (v > 60)).getbbox())
        k = min(78 / em.width, (34 if len(lines) > 1 else 44) / em.height) * S
        em = em.resize((round(em.width * k), round(em.height * k)), Image.LANCZOS)
        lay.alpha_composite(em, ((96 * S - em.width) // 2, top * S))
        top += em.height / S - 6                             # the letters overlap the foot of the emblem
    room = (89 - top) / len(lines) + (3 if len(lines) > 1 else 0)
    pics = [line(t, 82, room, COLOURS[colour]) for t in lines]
    overlap = 3 * S
    total = sum(p.height for p in pics) - overlap * (len(pics) - 1)
    if total > (89 - top) * S:
        k = (89 - top) * S / total
        pics = [p.resize((p.width, round(p.height * k)), Image.LANCZOS) for p in pics]
        overlap, total = overlap * k, (89 - top) * S
    y = top * S + ((89 - top) * S - total) // 2
    for p in pics:
        lay.alpha_composite(p, ((96 * S - p.width) // 2, round(y)))
        y += p.height - overlap
    out = image(card('tim'))
    out.alpha_composite(lay.resize((96, 96), Image.LANCZOS))
    return out


if __name__ == '__main__':
    a = sys.argv[1:]
    em = None
    if '--emblem' in a:
        i = a.index('--emblem')
        em = Image.open(a[i + 1]).convert('RGBA')
        a = a[:i] + a[i + 2:]
    badge(a[1], a[2:], em).save(a[0])
