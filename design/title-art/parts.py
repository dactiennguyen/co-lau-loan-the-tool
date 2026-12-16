"""parts.py: shared pieces of the animations: placing big drawings as sheet-size sprites, letters, heat, light sweep, flashes."""
import math
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from cut import art, fit, objects
from scipy import ndimage as nd
from letters import COLOURS, OUTLINE, S, grow, line, shrink
from prompts import H
from tone import tone

GRADE = {}                                                   # keyword arguments of `tone` for every drawing put on the stage; a title may change it


class Stage:
    """Places drawings (S times the sheet size) on the frame and keeps them as sprites of a Title."""

    def __init__(self, title):
        self.t, self.w, self.h = title, *title.size

    def put(self, pic, cx, y, anchor='middle', alpha=1.0, squash=(1, 1)):
        """Sprite of `pic` with its centre x and top / middle / bottom y at sheet pixels; `squash` scales width and height."""
        if 'raw' not in pic.info:                            # light (flashes, sparkles, lit eyes) keeps its own colours; bursts and flames keep their white core
            pic = tone(pic, **GRADE, **({'shine': 0, 'warm': 0} if 'effect' in pic.info else {}))
        if squash != (1, 1):
            pic = pic.resize((round(pic.width * squash[0]), round(pic.height * squash[1])), Image.LANCZOS)
        m = 60                                               # room around: parts may leave the frame, `headroom` is added later
        big = Image.new('RGBA', ((self.w + 2 * m) * S, (self.h + 2 * m) * S))
        top = y * S - (pic.height if anchor == 'bottom' else pic.height / 2 if anchor == 'middle' else 0)
        big.paste(pic, (round((cx + m) * S - pic.width / 2), round(top + m * S)))
        box = big.getbbox()
        assert not box or 0 < box[0] and 0 < box[1] and box[2] < big.width and box[3] < big.height, 'drawing cut off at the edge of the stage'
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

    def word(self, text, height, colour, cx, foot, dance=None):
        return Word(self, text, height, colour, cx, foot, dance)


class Word:
    def __init__(self, stage, text, height, colour, cx, foot, dance=None):
        self.stage, self.text, self.height, self.dance = stage, text, height, dance
        self.pic, self.mask = line(text, height, colour, dance=dance)
        box = line('H', height, colour)[1].getbbox()
        self.x, self.y = cx * S - self.pic.width / 2, foot * S - box[3]
        self.base = self.on(self.pic)
        self.cuts = self.mask.info['cuts']
        self.ink = [int(COLOURS[colour][4][i:i + 2], 16) for i in (0, 2, 4)]

    def on(self, pic, alpha=1.0):
        big = Image.new('RGBA', (self.stage.w * S, self.stage.h * S))
        big.paste(pic, (round(self.x), round(self.y)))
        return self.stage.small(big, alpha)

    def letters(self, colour, levels):
        """[(centre x of the letter, [sprite for every level])]: the letter faces in another colour, over the base."""
        hot, _ = line(self.text, self.height, colour, dance=self.dance)
        out = []
        if self.dance:
            for own in self.mask.info['own']:
                p = hot.copy()
                p.putalpha(own)
                box = own.getbbox()
                out.append(((self.x + (box[0] + box[2]) / 2) / S, [self.on(p, a) for a in levels]))
            return out
        for x0, x1 in zip(self.cuts, self.cuts[1:]):
            m = Image.new('L', self.mask.size)
            m.paste(self.mask.crop((x0, 0, x1, self.mask.height)), (x0, 0))
            p = hot.copy()
            p.putalpha(m)
            out.append(((self.x + (x0 + x1) / 2) / S, [self.on(p, a) for a in levels]))
        return out

    def halves(self, test):
        """Two sprites of the whole word, cut along a line: test(x, y) in sheet pixels is true on the first side."""
        a = np.asarray(self.pic)
        y, x = np.mgrid[:a.shape[0], :a.shape[1]]
        one = test((x + self.x) / S, (y + self.y) / S)
        out = []
        for m in (one, ~one):
            q = a.copy()
            q[..., 3] = q[..., 3] * m
            out.append(self.on(Image.fromarray(q, 'RGBA')))
        return out

    def loose(self):
        """[(centre x, dark part, face part)] for every letter, so that letters can hop one by one. Draw all dark parts first."""
        p = np.asarray(self.pic).copy()
        face = p.copy()
        face[..., 3] = np.asarray(self.mask)
        out = []
        if self.dance:
            masks = [(np.asarray(m), sum(m.getbbox()[::2]) / 2) for m in self.mask.info['own']]
        else:
            masks = []
        for c in () if self.dance else zip(self.cuts, self.cuts[1:]):
            if not np.asarray(self.mask)[:, c[0]:c[1]].any():
                continue
            lo = 0 if c[0] == self.cuts[0] else c[0]
            hi = p.shape[1] if c[1] == self.cuts[-1] else c[1]
            own = np.zeros(p.shape[:2], np.uint8)
            own[:, lo:hi] = face[:, lo:hi, 3]
            masks.append((own, (c[0] + c[1]) / 2))
        for own, mid in masks:
            # the outline is grown around this letter alone: a slice of the outline of the word leaves spikes when the letter hops
            edge = np.asarray(shrink(grow(Image.fromarray(own), OUTLINE + 1.5), 1.5))
            edge = np.where(nd.binary_fill_holes(edge > 127), 255, edge)
            dark = p.copy()
            dark[..., :3] = self.ink
            dark[..., 3] = np.minimum(edge, p[..., 3])
            lit = face.copy()
            lit[..., 3] = own
            out.append(((self.x + mid) / S, self.on(Image.fromarray(dark, 'RGBA')), self.on(Image.fromarray(lit, 'RGBA'))))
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


def light(pic):
    """Marks a picture that `Stage.put` must not grade."""
    pic.info['raw'] = True
    return pic


def eyes(stage, pic, cx, y, anchor, test, box, colour, levels, squash=(1, 1), veil=1.0, spread=2.6):
    """Glow over the eyes of a drawing: `test`(r, g, b) finds the eye pixels inside `box` (fractions of the picture).
    veil < 1 lets a big lit part (a gem) keep its drawing under the glow; spread = width of the halo."""
    a = np.asarray(pic).astype(int)
    h, w = a.shape[:2]
    m = test(*(a[..., i] for i in range(3))) & (a[..., 3] > 200)
    yy, xx = np.mgrid[:h, :w]
    m &= (xx > box[0] * w) & (xx < box[2] * w) & (yy > box[1] * h) & (yy < box[3] * h)
    m = Image.fromarray(np.uint8(m) * 255)
    out = []
    for core, halo in levels:
        glow = np.asarray(m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(spread * S))).astype(float) * halo
        mid = np.asarray(m.filter(ImageFilter.GaussianBlur(.5 * S))).astype(float) * core
        al = np.maximum(np.clip(glow, 0, 235) * (1 - (1 - veil) * np.asarray(m) / 255), mid)
        k = (mid / np.maximum(al, 1))[..., None]
        p = np.dstack([np.array(colour) * (1 - k) + 255 * k, al])
        out.append(stage.put(light(Image.fromarray(np.uint8(np.clip(p, 0, 255)), 'RGBA')), cx, y, anchor, squash=squash))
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
    return light(o.rotate(angle, Image.BICUBIC, expand=True))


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
    return light(o)


def cells(path, cols, rows):
    """Cells of a Codex grid in reading order: (all the objects of the cell in one picture, offset of its middle from the cell middle)."""
    parts = objects(path, 600, places=True)
    full = Image.open(path)
    cw, ch = full.width / cols, full.height / rows
    found = [[] for _ in range(cols * rows)]
    for x, y, p in parts:
        found[int((y + p.height / 2) / ch) * cols + int((x + p.width / 2) / cw)].append((x, y, p))
    out = []
    for i, c in enumerate(found):
        x0, y0 = min(x for x, _, _ in c), min(y for _, y, _ in c)
        o = Image.new('RGBA', (max(x + p.width for x, _, p in c) - x0, max(y + p.height for _, y, p in c) - y0))
        for x, y, p in c:
            o.alpha_composite(p, (x - x0, y - y0))
        o.info['effect'] = True
        out.append((o, x0 + o.width / 2 - (i % cols + .5) * cw, y0 + o.height / 2 - (i // cols + .5) * ch))
    return out


def grid(path, cols, rows):
    """The same pictures without their places."""
    return [p for p, _, _ in cells(path, cols, rows)]


def turn(pic, angle, pivot=(.5, .5), flip=False):
    """`pic` rotated (degrees, counter-clockwise) around a point given in fractions; the pivot is the middle of the result."""
    r = math.ceil(math.hypot(max(pivot[0], 1 - pivot[0]) * pic.width, max(pivot[1], 1 - pivot[1]) * pic.height)) + 4
    o = Image.new('RGBA', (2 * r, 2 * r))
    o.paste(pic, (round(r - pivot[0] * pic.width), round(r - pivot[1] * pic.height)))
    if angle:
        o = o.rotate(angle, Image.BICUBIC)
    return ImageOps.mirror(o) if flip else o


def recolour(pic, stops):
    """Maps the brightness of a drawing on a ramp of colours, dark to light: [(0..1, 'rrggbb'), ...]."""
    a = np.asarray(pic).astype(float)
    t = (a[..., :3] * (.35, .5, .15)).sum(-1) / 255
    c = [[int(h[i:i + 2], 16) for i in (0, 2, 4)] for _, h in stops]
    rgb = np.dstack([np.interp(t, [p for p, _ in stops], [v[i] for v in c]) for i in range(3)])
    return Image.fromarray(np.uint8(np.dstack([rgb, a[..., 3]])), 'RGBA')


def tint(pic, colour, amount):
    """Mixes a drawing with one colour (a flash, or heat)."""
    a = np.asarray(tone(pic, **GRADE)).astype(float)
    a[..., :3] = a[..., :3] * (1 - amount) + np.array(colour) * amount
    return light(Image.fromarray(np.uint8(a), 'RGBA'))


def wave(pic, amount, phase, foot='left', n=1.0):
    """Cloth: columns (or rows with foot='top') move across, growing from the fixed side."""
    a = np.asarray(pic if foot == 'left' else pic.transpose(Image.ROTATE_90))
    h, w = a.shape[:2]
    pad = round(abs(amount) * S) + 2
    out = np.zeros((h + 2 * pad, w, 4), np.uint8)
    for x in range(w):
        u = x / w
        dy = pad + round(amount * S * u ** 1.1 * math.sin(2 * math.pi * (n * u - phase)))
        out[dy:dy + h, x] = a[:, x]
    o = Image.fromarray(out, 'RGBA')
    return o if foot == 'left' else o.transpose(Image.ROTATE_270)


def run(title, name, n):
    """Pack a title, read it back and compare every tick with what was built, and measure the seam of the loop."""
    from refs import frames
    gap = title.size[1] - max(y + title.sprites[i].height for i, _, y in title.ticks[0])
    title.size = title.size[0], title.size[1] - gap + 1      # at rest every title stands on the foot of its frame, above the name
    top = min(y for tick in title.ticks for _, _, y in tick)
    if top < 0:
        title.headroom(-top)
    (H / 'out/sheet').mkdir(parents=True, exist_ok=True)
    size, pieces, steps = title.save(H / 'out/sheet', n)
    built = [title.frame(k) for k in range(len(title.ticks))]
    for k, (one, two) in enumerate(zip(built, frames(n, H / 'out/sheet')[0], strict=True)):
        assert not np.any(np.asarray(one)[..., 3] != np.asarray(two)[..., 3]), f'{name}: tick {k} differs from the sheet'
        assert np.abs(np.asarray(one).astype(int) - np.asarray(two)).max() < 2, f'{name}: tick {k} differs from the sheet'
    flat = [np.asarray(Image.alpha_composite(Image.new('RGBA', f.size, (84, 104, 88, 255)), f)).astype(int) for f in built]
    move = [np.abs(x - y).mean() for x, y in zip(flat, flat[1:] + flat[:1])]
    low = max([0] + [y + title.sprites[i].height - title.size[1] for tick in title.ticks for i, _, y in tick])
    assert low <= 8, f'{name}: {low} pixels below the frame, on the name of the player'
    side = max([0] + [max(-x, x + title.sprites[i].width - title.size[0]) for tick in title.ticks for i, x, _ in tick])
    kb = (H / f'out/sheet/{n}.png').stat().st_size // 1024
    print(f'{n} {name}: khung {title.size[0]} x {title.size[1]}, {len(title.ticks)} nhịp, tấm {size[0]} x {size[1]} ({kb} KB), {pieces} mảnh, {steps} bước, '
          f'tối đa {max(map(len, title.ticks))} mảnh một nhịp, thò hai bên {side}, dưới {low}, nối vòng {move[-1]:.2f} (giữa {np.median(move):.2f}, lớn nhất {max(move):.2f})')


def at(k, *points):
    """Value at tick k of a line through (tick, value) points; constant before the first and after the last."""
    return float(np.interp(k, [p[0] for p in points], [p[1] for p in points]))


def hop(k, start, heights=(-3, -5, -4, -1, 2, 1, 0)):
    """Offset of something that was hit at tick `start`: up, down, at rest."""
    return heights[k - start] if 0 <= k - start < len(heights) else 0


def stir(k, start, hit=None, step=16):
    """Offsets of the calm part of the loop: one wave runs through the line from left to right (the originals never stand still).
    `hit`(i, x), the motion of the show, comes first."""
    return lambda i, x: (hit(i, x) if hit else 0) or hop(k, start + round((x - 30) / step), (-1, -3, -5, -5, -3, -1, 1, 0))


def embers(stage, colours=None):
    """Sprites for `rise`: drops that get smaller on their way up."""
    c = colours or ((196, 70, 8), (255, 196, 40), (255, 250, 210))
    return [stage.put(drop(l, w, 90, c), 150, 100) for l, w in ((13, 7.4), (11, 6.2), (8.5, 5), (6, 3.8))]


def rise(k, sprites, births, n, life=18):
    """Pieces of slowly rising embers: births = (start tick, x, y, drift); they may run over the end of the loop of n ticks."""
    out = []
    for t0, x, y, drift in births:
        age = (k - t0) % n
        if age < life:
            out.append((sprites[min(3, age * 4 // life)], x - 150 + drift * age + 2 * math.sin(age / 2.5 + x), y - 100 - 2.6 * age))
    return out


class Hopping:
    """A word whose letters can hop one by one; while nobody hops the whole word is drawn as one piece."""

    def __init__(self, word):
        self.word, self.parts = word, word.loose()
        self.x = [x for x, _, _ in self.parts]

    def draw(self, dy, over=None, dx=None):
        """dy(i, x) -> offset of letter i; over(i, x) -> extra pieces on that letter (heat, colour)."""
        ys = [round(dy(i, x)) for i, x in enumerate(self.x)]
        xs = [round(dx(i, x)) if dx else 0 for i, x in enumerate(self.x)]
        if not any(ys) and not any(xs):
            out = [self.word.base]
        else:
            out = [(p[1], a, b) for p, a, b in zip(self.parts, xs, ys)] + [(p[2], a, b) for p, a, b in zip(self.parts, xs, ys)]
        for i, x in enumerate(self.x):
            for q in (over(i, x) if over else ()):
                if q:
                    out.append((q, xs[i], ys[i]))
        return out


def coin(pic, size, angle, thick=.17):
    """The Ken coin turned by `angle` degrees around its upright axis, with a thick golden edge (small coins need a thicker one:
    edge-on they would look like a stick)."""
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    d = round(size * S)
    face = pic.resize((max(2, round(d * max(abs(c), .04))), d), Image.LANCZOS)
    t = round(thick * d * abs(s))
    o = Image.new('RGBA', (face.width + t, d))
    a = face.getchannel('A')
    rim = round(.035 * d)
    inner = a.resize((max(1, face.width - 2 * rim if face.width > 3 * rim else face.width // 2), d - 2 * rim), Image.LANCZOS)
    shade = Image.fromarray(np.uint8(np.linspace((255, 214, 70), (190, 96, 8), d)[:, None, :].repeat(inner.width, 1)), 'RGB')
    ahead = c * s >= 0                                       # which side of the edge shows
    for x in range(0, t + 1, 2):
        o.paste((70, 22, 4, 255), (x, 0), a)
    for x in range(0, t + 1, 2):
        strip = shade.crop((0, rim, inner.width, rim + inner.height))
        if x // 2 % 10 < 2:
            strip = Image.eval(strip, lambda v: round(v * .72))
        o.paste(strip, (min(x + rim, o.width - inner.width), rim), inner)
    o.paste(face, (t if ahead else 0, 0), a)
    return o
