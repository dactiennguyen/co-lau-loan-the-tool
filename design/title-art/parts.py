"""parts.py: shared pieces of the animations: placing big drawings as sheet-size sprites, letters, heat, light sweep, flashes."""
import math
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from cut import art, fit, objects
from letters import S, line
from prompts import H


class Stage:
    """Places drawings (S times the sheet size) on the frame and keeps them as sprites of a Title."""

    def __init__(self, title):
        self.t, self.w, self.h = title, *title.size

    def put(self, pic, cx, y, anchor='middle', alpha=1.0, squash=(1, 1)):
        """Sprite of `pic` with its centre x and top / middle / bottom y at sheet pixels; `squash` scales width and height."""
        if squash != (1, 1):
            pic = pic.resize((round(pic.width * squash[0]), round(pic.height * squash[1])), Image.LANCZOS)
        m = 8                                                # room around, so that parts may leave the frame a little
        big = Image.new('RGBA', ((self.w + 2 * m) * S, (self.h + 2 * m) * S))
        top = y * S - (pic.height if anchor == 'bottom' else pic.height / 2 if anchor == 'middle' else 0)
        big.paste(pic, (round((cx + m) * S - pic.width / 2), round(top + m * S)))
        return self.small(big, alpha, (-m, -m))

    def small(self, big, alpha=1.0, at=(0, 0)):
        a = np.asarray(big).astype(np.float32)               # premultiplied, so the dark outline does not bleed into the rim
        a[..., :3] *= a[..., 3:] / 255
        chans = [Image.fromarray(a[..., i]).resize((big.width // S, big.height // S), Image.LANCZOS) for i in range(4)]
        a = np.dstack([np.asarray(c) for c in chans])
        al = np.clip(a[..., 3:], 0, 255)
        rgb = np.where(al > 0, a[..., :3] * 255 / np.maximum(al, 1), 0)
        out = Image.fromarray(np.uint8(np.clip(np.dstack([rgb, al * alpha]), 0, 255).round()), 'RGBA')
        return self.t.sprite(out, at)

    def word(self, text, height, colour, cx, foot):
        return Word(self, text, height, colour, cx, foot)


class Word:
    def __init__(self, stage, text, height, colour, cx, foot):
        self.stage, self.text, self.height = stage, text, height
        self.pic, self.mask = line(text, height, colour)
        box = line('H', height, colour)[1].getbbox()
        self.x, self.y = cx * S - self.pic.width / 2, foot * S - box[3]
        self.base = self.on(self.pic)
        self.cuts = self.mask.info['cuts']

    def on(self, pic, alpha=1.0):
        big = Image.new('RGBA', (self.stage.w * S, self.stage.h * S))
        big.paste(pic, (round(self.x), round(self.y)))
        return self.stage.small(big, alpha)

    def letters(self, colour, levels):
        """[(centre x of the letter, [sprite for every level])]: the letter faces in another colour, over the base."""
        hot, _ = line(self.text, self.height, colour)
        out = []
        for x0, x1 in zip(self.cuts, self.cuts[1:]):
            m = Image.new('L', self.mask.size)
            m.paste(self.mask.crop((x0, 0, x1, self.mask.height)), (x0, 0))
            p = hot.copy()
            p.putalpha(m)
            out.append(((self.x + (x0 + x1) / 2) / S, [self.on(p, a) for a in levels]))
        return out

    def sweep(self, steps, width=26, strength=.95):
        """Sprites of a slanted band of light that crosses the letter faces from left to right in `steps` ticks."""
        a = np.asarray(self.mask).astype(float)
        y, x = np.mgrid[:a.shape[0], :a.shape[1]]
        run = x + y * .45
        lo, hi = run[a > 128].min() - width * S / 2, run[a > 128].max() + width * S / 2
        out = []
        for i in range(steps):
            c = lo + (hi - lo) * (i + .5) / steps
            b = np.clip(1 - np.abs(run - c) / (width * S / 2), 0, 1) ** .8
            p = np.zeros((*a.shape, 4))
            p[..., :3] = (255, 255, 240)
            p[..., 3] = a * b * strength
            out.append(self.on(Image.fromarray(np.uint8(p), 'RGBA')))
        return out


def eyes(stage, pic, cx, y, anchor, test, box, colour, levels, squash=(1, 1)):
    """Glow over the eyes of a drawing: `test`(r, g, b) finds the eye pixels inside `box` (fractions of the picture)."""
    a = np.asarray(pic).astype(int)
    h, w = a.shape[:2]
    m = test(*(a[..., i] for i in range(3))) & (a[..., 3] > 200)
    yy, xx = np.mgrid[:h, :w]
    m &= (xx > box[0] * w) & (xx < box[2] * w) & (yy > box[1] * h) & (yy < box[3] * h)
    m = Image.fromarray(np.uint8(m) * 255)
    out = []
    for core, halo in levels:
        glow = np.asarray(m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(2.6 * S))).astype(float) * halo
        mid = np.asarray(m.filter(ImageFilter.GaussianBlur(.5 * S))).astype(float) * core
        al = np.maximum(np.clip(glow, 0, 235), mid)
        k = (mid / np.maximum(al, 1))[..., None]
        p = np.dstack([np.array(colour) * (1 - k) + 255 * k, al])
        out.append(stage.put(Image.fromarray(np.uint8(np.clip(p, 0, 255)), 'RGBA'), cx, y, anchor, squash=squash))
    return out


def drop(length, width, angle, colours=((196, 70, 8), (255, 196, 40), (255, 250, 210))):
    """One spark: a pointed drop that flies towards `angle` (degrees, 0 = right, 90 = up)."""
    L_, W_ = round(length * S), round(width * S)
    o = Image.new('RGBA', (L_, W_))
    d = ImageDraw.Draw(o)
    for k, c in zip((1, .66, .3), colours):
        w, l = W_ * k, L_ * (.5 + .5 * k)
        d.polygon([(L_ - l, W_ / 2), (L_ - w / 2 - (W_ - w) / 2, (W_ - w) / 2), (L_ - w / 2 - (W_ - w) / 2, (W_ + w) / 2)], fill=c + (255,))
        d.ellipse((L_ - w - (W_ - w) / 2, (W_ - w) / 2, L_ - (W_ - w) / 2, (W_ + w) / 2), fill=c + (255,))
    return o.rotate(angle, Image.BICUBIC, expand=True)


def twinkle(size):
    """Four-point sparkle."""
    n = round(size * S)
    o = Image.new('RGBA', (n, n))
    d = ImageDraw.Draw(o)
    for k, c in ((1, (255, 255, 255, 120)), (.8, (255, 255, 255, 255))):
        pts = []
        for i in range(8):
            r = n / 2 * k * (1 if i % 2 == 0 else .16)
            pts.append((n / 2 + r * math.cos(math.pi * i / 4), n / 2 + r * math.sin(math.pi * i / 4)))
        d.polygon(pts, fill=c)
    return o


def grid(path, cols, rows):
    """Cells of a Codex grid in reading order, every cell trimmed around all the objects in it."""
    parts = objects(path, 600, places=True)
    full = Image.open(path)
    cells = [[] for _ in range(cols * rows)]
    for x, y, p in parts:
        cells[int((y + p.height / 2) * rows / full.height) * cols + int((x + p.width / 2) * cols / full.width)].append((x, y, p))
    out = []
    for c in cells:
        x0, y0 = min(x for x, _, _ in c), min(y for _, y, _ in c)
        o = Image.new('RGBA', (max(x + p.width for x, _, p in c) - x0, max(y + p.height for _, y, p in c) - y0))
        for x, y, p in c:
            o.alpha_composite(p, (x - x0, y - y0))
        out.append(o)
    return out
