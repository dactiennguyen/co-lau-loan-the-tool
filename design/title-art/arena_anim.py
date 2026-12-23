"""arena_anim.py [1 2 3 4]: the four titles of the arena, 72 ticks of 40 ms, on one fighting stage (parts: arena_parts.py).
1 VÔ SONG: the two swords fly up, turn once and come down crossed behind the war drum, which booms.
2 Á QUÂN: the spears push, the silver gong swings and rings three times, the letters ride on its waves.
3 QUÝ QUÂN: the shield jumps off the stage, turns once and slams down between the axes.
4 LÔI ĐÀI: two fists draw back and meet, the star bursts and the flames shoot up."""
import sys
from pack import Title
from parts import *

N, CX = 72, 150
FOOT = 143                                                   # lowest step of the stage
SMALL, BIG = 152, 208


def arch(n):
    """Letters of the small line on an arch: the outer ones lean out and sit lower; a short line bends less, or the line below hides its feet."""
    turn_, down = (7, .28) if n > 7 else (5, .1)
    return [(-u * turn_, -down * u * u) for u in (2 * i / (n - 1) - 1 for i in range(n))]


def tumble(n):
    """Letters of the big line, each turned a little the other way than its neighbour."""
    return [*((4, 0), (-3, .05), (3, 0), (-3, .04), (3, .01), (-3, .04))[:n - 1], (-4, 0)]


def rim(pic, r):
    """The drawing with its dark outline made r sheet pixels thicker: parts drawn smaller than their neighbours lose theirs."""
    a = np.asarray(pic)
    pad = round(r * S) + 2
    big = Image.new('RGBA', (pic.width + 2 * pad, pic.height + 2 * pad))
    big.paste(pic, (pad, pad))
    al = np.asarray(big.getchannel('A'))
    edge = nd.binary_erosion(a[..., 3] > 200, iterations=2) ^ nd.binary_erosion(a[..., 3] > 200, iterations=5)
    ink = np.median(a[..., :3][edge], 0)
    out = Image.new('RGBA', big.size, tuple(int(v) for v in ink) + (0,))
    out.putalpha(grow(Image.fromarray(al), r))
    out.alpha_composite(big)
    return out


def shade(w, h, power=.42):
    """Soft contact shadow on the floor."""
    o = Image.new('L', (round((w + 8) * S), round((h + 8) * S)))
    ImageDraw.Draw(o).ellipse((4 * S, 4 * S, (w + 4) * S, (h + 4) * S), fill=round(255 * power))
    p = Image.new('RGBA', o.size, (20, 6, 10, 0))
    p.putalpha(o.filter(ImageFilter.GaussianBlur(1.4 * S)))
    return p


class Arena:
    """Stage, banners and the two lines: what the four titles have in common."""

    def __init__(self, job, small, c1, big, c2, wide=196, h=36, grade=None):
        GRADE.clear()
        GRADE.update(grade or {})
        self.t = Title((300, 234))
        self.g = g = Stage(self.t)
        self.things = objects(art(job))
        floor = max(self.things, key=lambda p: p.width)
        self.things = [p for p in self.things if p is not floor]
        floor = rim(fit(floor, width=wide, scale=S), .7)
        high = floor.height / S
        self.deep = FOOT - high * .78, FOOT - high * .70          # where banners and weapons stand; where the big thing in the middle stands
        self.floor = {n: g.put(floor, CX, FOOT, 'bottom', squash=q) for n, q in {'rest': (1, 1), 'hit': (1.015, .95)}.items()}
        count = lambda s: len(s.replace(' ', ''))
        self.big = Hopping(g.word(big, h, c2, CX, BIG, tumble(count(big))))
        self.small = Hopping(g.word(small, 20, c1, CX, SMALL, arch(count(small))))
        self.shine, self.shine2 = self.big.word.sweep(12), self.small.word.sweep(9, 20)

    def banners(self, pic, ring, high, x, foot):
        """Pole and cloth apart (`ring` = lower end of the metal tip, as a fraction); the cloth waves in eight pictures."""
        a = np.asarray(pic)
        rows = (a[round(a.shape[0] * .75):round(a.shape[0] * .9), :, 3] > 128).all(0)
        x0 = int(np.nonzero(rows)[0][0])                     # left edge of the pole
        cloth, pole = a.copy(), a.copy()
        y0 = round(ring * a.shape[0])
        cloth[:, x0 + 8:] = 0
        cloth[:y0, x0 - round(a.shape[1] * .1):] = 0
        pole[y0:, :x0] = 0
        pole[:y0, :x0 - round(a.shape[1] * .1)] = 0
        z = high * S / a.shape[0]
        size = round(a.shape[1] * z), round(high * S)
        cloth, pole = (Image.fromarray(v, 'RGBA').resize(size, Image.LANCZOS) for v in (cloth, pole))
        edge, mid = x0 * z, (x0 + a.shape[1]) / 2 * z
        out = []
        for sg in (-1, 1):
            waves = []
            for i in range(8):
                c = ImageOps.mirror(cloth)
                off = cloth.width - round(edge) - 8
                w = wave(c.crop((off, 0, c.width, c.height)), 4.6, i / 8)
                pad = (w.height - c.height) // 2
                m = ImageOps.mirror(w)
                o = Image.new('RGBA', (size[0] + 2 * size[0], size[1] + 2 * pad))   # the pole stands in the middle
                at = o.width / 2 - mid
                o.paste(m, (round(at + edge) + 8 - m.width, 0))
                o.alpha_composite(pole, (round(at), pad))
                o = rim(o, .35)
                waves.append(self.g.put(o if sg < 0 else ImageOps.mirror(o), CX + sg * x, foot - high / 2))
            out.append(waves)
        return out

    def tick(self, k, pieces, front, big, small, over=None, shake=0, floor='rest', shine=56):
        """One tick: stage, then `pieces`, then the lines; everything on the stage moves with `shake`."""
        out = [p for p in pieces.get('back', ())]
        out.append((self.floor[floor], 0, shake))
        out += [p for p in pieces['on']]
        out += self.small.draw(small)
        out += self.big.draw(big, over)                      # last: the line above must not hide its accents
        if shine <= k < shine + 12:
            out.append(self.shine[k - shine])
        if shine + 3 <= k < shine + 12:
            out.append(self.shine2[k - shine - 3])
        self.t.tick(*out, *front)

    def warm(self, colour='nong'):
        return [lv for _, lv in self.big.word.letters(colour, (.3, .6, 1))]


def ring_pic(size, width, colour, dark):
    """Round wave of sound: a ring with a dark edge on both sides, `size` across."""
    n = round(size * S) + 8
    o = Image.new('RGBA', (n, n))
    d = ImageDraw.Draw(o)
    d.ellipse((2, 2, n - 3, n - 3), fill=dark + (255,))
    e = .9 * S
    d.ellipse((2 + e, 2 + e, n - 3 - e, n - 3 - e), fill=colour + (255,))
    e += width * S
    d.ellipse((2 + e, 2 + e, n - 3 - e, n - 3 - e), fill=dark + (255,))
    e += .9 * S
    hole = Image.new('L', (n, n), 255)
    ImageDraw.Draw(hole).ellipse((2 + e, 2 + e, n - 3 - e, n - 3 - e), fill=0)
    o.putalpha(ImageChops.multiply(o.getchannel('A'), hole))
    return o


def rings(g, y, sizes, colour, dark, end=FOOT - 34):
    """Sprites of one wave running outwards and fading: [(across, width, alpha)]; below y = end (stage, words) nothing of it shows."""
    out = []
    for w, b, a in sizes:
        p = ring_pic(w, b, colour, dark)
        keep = round((end - y) * S + p.height / 2)
        if keep < p.height:
            p.paste((0, 0, 0, 0), (0, max(0, keep), p.width, p.height))
        out.append(g.put(p, CX, y, alpha=a))
    return out


def blow(g, y, wide, paint=None, end=FOOT - 34):
    """A hit in five ticks: spark, burst, bigger burst, flying wedges, last wedges (`wide` across at the most); nothing of it below `end`."""
    hit, out = cells(art('dai_hit'), 2, 2), []
    z = wide / hit[3][0].width
    for i, k in ((0, 1.5), (1, 1), (1, 1.12), (2, 1.12), (3, 1)):
        p, dx, dy = hit[i]
        p = p.resize((round(p.width * z * k * S), round(p.height * z * k * S * .92)), Image.LANCZOS)
        p = recolour(p, paint) if paint else p
        at = y + dy * z * k * .92
        keep = round((end - at) * S + p.height / 2)
        if keep < p.height:
            p.paste((0, 0, 0, 0), (0, max(0, keep), p.width, p.height))
        out.append(g.put(p, CX + dx * z * k, at))
    return out


def fire(g, high, x, foot):
    """The six flames of both sides, (left, right); their feet stay where they are while the tongues bend."""
    six = cells(art('dai_fire'), 3, 2)
    z = high / max(p.height for p, _, _ in six)
    foot_of = lambda p: np.nonzero(np.asarray(p)[round(p.height * .9):, :, 3].max(0) > 128)[0].mean() - p.width / 2
    side = lambda sg: [g.put(q if sg < 0 else ImageOps.mirror(q), CX + sg * (x + foot_of(p) * z), foot, 'bottom')
                       for p, _, _ in six for q in (p.resize((round(p.width * z * S), round(p.height * z * S)), Image.LANCZOS),)]
    return side(-1), side(1)


def spread(k, start, power=1.0, slow=20, heights=(2, 4, -4, -6, -4, -1, 2, 1, 0)):
    """A blow that runs through a line from the middle to both ends."""
    return lambda i, x: round(hop(k, start + round(abs(x - CX) / slow), heights) * power)


def glow_run(sprites, k, start, slow=14, levels=(3, 3, 3, 2, 2, 2, 1, 1, 1)):
    def over(i, x):
        a = k - start - round(abs(x - CX) / slow)
        return [sprites[i][levels[a] - 1]] if 0 <= a < len(levels) else []
    return over


def vo_song():
    A = Arena('dai_1p', 'ĐẤU TRƯỜNG', 'kem', 'VÔ SONG', 'vang')
    g = A.g
    flag, sword, drum, bow = A.things
    back_, DF = A.deep
    flags = A.banners(flag, .235, 84, 76, back_)
    drum = fit(drum, width=80, scale=S)
    high = drum.height / S
    SQ = {'rest': (1, 1), 'hit': (1.05, .93), 'up': (.97, 1.04), 'soft': (1.02, .975)}
    body = {n: g.put(drum, CX, DF, 'bottom', squash=q) for n, q in SQ.items()}
    under = g.put(shade(88, 8), CX, DF - 2)
    top = DF - high
    skin = DF - high * .56                                   # middle of the drum head
    # silk bow on the rim: its two tails swing
    bow = fit(bow, width=44, scale=S)
    bows = {a: g.put(tails(bow, a), CX, top - 13, 'top') for a in range(-5, 6)}

    blade = fit(sword, height=112, scale=S)
    cache = {}

    def cut(turned, sg, dx, dy, alpha=1.0):
        key = round(turned / 6) * 6 % 360, sg, alpha
        if key not in cache:
            cache[key] = g.put(turn(blade, key[0], (.5, .5), flip=sg > 0), CX, 100, alpha=alpha)
        return cache[key], sg * dx, dy - 100
    REST = 43                                                # lean of the crossed swords
    SX, SY = 32, 57                                          # middle of the sword from the axis

    beat = rings(g, skin, ((90, 5, 1), (118, 6, 1), (146, 5.4, .85), (170, 4.4, .5), (186, 3, .22)), (255, 222, 96), (126, 52, 6))
    soft = rings(g, skin, ((88, 3.6, .8), (104, 3.2, .6), (118, 2.6, .3)), (255, 222, 96), (126, 52, 6))
    boom = blow(g, skin, 236)
    hot = A.warm()
    tw = [g.put(twinkle(q), CX, 100) for q in (8, 15, 21, 14, 7)]
    HIT = 41

    for k in range(N):
        back, on, front = [], [], []
        age = k - HIT
        shake = {0: 3, 1: -2, 2: 2, 3: -1}.get(age, 0)
        # swords: dip, fly up turning once outwards, come down
        if 22 <= k < 27:
            e = (k - 21) / 5
            lean, dx, dy, spin = REST, SX + 2 * e, SY + 5 * math.sin(e * math.pi / 2), 0
        elif 27 <= k < HIT:
            e = (k - 26) / (HIT - 26)
            lift = math.sin(math.pi * min(1, e) ** .82)
            spin = 360 * (3 * e * e - 2 * e ** 3)
            lean, dx, dy = REST, SX + 30 * lift, SY + 5 * (1 - e) - 44 * lift
        else:
            spin, dx, lean = 0, SX, REST + (hop(k, HIT, (-8, -5, 3, 4, 2, -2, -1, 1, 0)) if age >= 0 else 0)
            dy = SY + (hop(k, HIT, (5, 4, 1, -1, 0)) if age >= 0 else 0)
        swords = [cut(lean + spin, sg, dx, dy + (shake if k >= HIT else 0)) for sg in (-1, 1)]
        ghosts = []
        if 33 <= k <= HIT:
            e = (k - 27) / (HIT - 26)
            lift = math.sin(math.pi * min(1, e) ** .82)
            sp = 360 * (3 * e * e - 2 * e ** 3)
            ghosts = [cut(REST + sp, sg, SX + 30 * lift, SY + 5 * (1 - e) - 44 * lift, .3) for sg in (-1, 1)]
        pace = k / 3 + (at(k, (HIT, 0), (HIT + 24, 8)) if k >= HIT else 0)
        for i, w in enumerate(flags):
            on.append((w[int(pace + 3 * i) % 8], 0, shake))
        if 0 <= age < 5:
            back.append(boom[age])
        shape, dy, sway = 'rest', 0, 2.2 * math.sin(2 * math.pi * k / 36)
        for b in (8, 14):                                    # two quiet beats before the show
            if 0 <= k - b < 4:
                shape = ('soft', 'soft', 'up', 'rest')[k - b]
            if 0 <= k - b < 3:
                back.append(soft[k - b])
        if 0 <= age < 7:
            shape, dy = ('hit', 'hit', 'up', 'up', 'soft', 'rest', 'rest')[age], (3, 2, -5, -4, 0, 1, 0)[age]
        for b in (HIT, HIT + 6):
            if 0 <= k - b < 5:
                back.append(beat[k - b])
        if age >= 0:
            sway = sway * min(1, age / 24) + 5 * math.cos(age * .8) * max(0, 1 - age / 24)
        on += ghosts + swords
        on.append((under, 0, shake))
        on.append((body[shape], 0, dy + (shake if not dy else 0)))
        head = DF - high * SQ[shape][1]
        on.append((bows[max(-5, min(5, round(sway)))], 0, dy + head - top + {1: -3, 2: -5, 3: -4, 4: -1}.get(age, 0)))
        for x_, y_, s0 in ((CX - 66, 21, 4), (CX + 66, 21, 18)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x_ - CX, y_ - 100))
        A.tick(k, dict(back=back, on=on), front, stir(k, 0, spread(k, HIT), 22), stir(k, 3, spread(k, HIT, .7)),
               glow_run(hot, k, HIT + 2), shake, 'hit' if 0 <= age < 2 else 'rest')
    return A.t


def tails(pic, amount):
    """Silk bow: what hangs below the knot swings to one side, more towards the tips."""
    a = np.asarray(pic)
    h, w = a.shape[:2]
    pad = 6 * S
    out = np.zeros((h, w + 2 * pad, 4), np.uint8)
    for y in range(h):
        dx = pad + round(amount * S * max(0, y / h - .42) ** 1.4 * 1.9)
        out[y, dx:dx + w] = a[y]
    return Image.fromarray(out, 'RGBA')


def a_quan():
    A = Arena('dai_2p', 'ĐẤU TRƯỜNG', 'xanh', 'Á QUÂN', 'bacxanh', grade={'hue': {(185, 270): (-6, 1.3, 1.3)}, 'gain': 1.12, 'warm': 0})   # steel: brighter and bluer, no brown
    g = A.g
    flag, spear, gate, gong = A.things
    back_, GF = A.deep
    flags = A.banners(flag, .21, 80, 74, back_)
    gate = rim(fit(gate, width=96, scale=S), .4)
    frame_ = g.put(gate, CX, GF, 'bottom')
    under = g.put(shade(98, 7), CX, GF - 2)
    top = GF - gate.height / S
    hang = top + 23                                          # beam the ropes hang from
    gong = tint(fit(gong, width=50, scale=S), (236, 243, 255), .3)
    disc = {}

    def bell(angle, size, light=0):
        """The gong on its ropes: it swings sideways around the beam and, pushed from behind, comes towards the viewer."""
        key = round(angle * 2) / 2, round(size, 2), light
        if key not in disc:
            p = tint(gong, (255, 255, 255), light) if light else gong
            p = p.resize((round(p.width * key[1]), round(p.height * key[1])), Image.LANCZOS)
            disc[key] = g.put(turn(p, key[0], (.5, .04)), CX, hang)
        return disc[key]
    mid = hang + gong.height / S * .56
    shaft = fit(spear, height=118, scale=S)
    shaft = shaft.crop((0, 0, shaft.width, round(shaft.height * .8)))   # the foot is behind the gong
    cache = {}
    LEAN = 46
    ux, uy = math.sin(math.radians(LEAN)), -math.cos(math.radians(LEAN))

    def lance(sg, push, alpha=1.0):
        key = sg, alpha
        if key not in cache:
            cache[key] = g.put(turn(shaft, LEAN, (.5, .5), flip=sg > 0), CX + sg * 40, mid - 25, alpha=alpha)
        return cache[key], sg * ux * push, uy * push
    wave_ = rings(g, mid, ((62, 4, 1), (88, 5, 1), (114, 5.6, .95), (138, 5.2, .75), (160, 4.4, .5), (178, 3.4, .28), (190, 2.6, .12)), (214, 238, 255), (22, 60, 138))
    silver = [(0, '0c1f4c'), (.3, '2d5fae'), (.62, '9cc6ee'), (.85, 'eef7ff'), (1, 'ffffff')]
    boom = blow(g, mid, 214, silver)
    tw = [g.put(twinkle(q), CX, 100) for q in (8, 15, 21, 14, 7)]
    hot = A.warm('trang')
    HITS = ((26, .55), (34, .75), (44, 1.0))

    for k in range(N):
        back, on, front = [], [], []
        ang, size, push, light, shake = 1.6 * math.sin(2 * math.pi * k / 36), 1.0, 0.0, 0, 0
        for b, p in HITS:
            age = k - b
            if -4 <= age < 0:                                # the spears draw back ...
                push = (-4, -9, -12, -6)[age + 4] * p
            if 0 <= age < 7:                                 # ... and push from behind
                push = (9, 8, 5, 2, 0, -1, 0)[age] * p
            if 0 <= age < 8:
                size = 1 + (.13, .17, .12, .04, -.03, -.04, -.02, 0)[age] * p
                light = (.55, .3, .12, 0, 0, 0, 0, 0)[age] * (1 if p == 1 else .6)
            last = min([c for c, _ in HITS if c > b], default=b + 24)
            if 0 <= age and k < last:
                ang = ang * min(1, age / 22) + 5.5 * p * math.sin(age * 1.5) * max(0, 1 - age / 22)
            if 0 <= age < 7:
                back.append(wave_[age])
            if p == 1 and 0 <= age - 4 < 7:
                back.append(wave_[age - 4])
            if p == 1 and 0 <= age < 5:
                back.append(boom[age])
                shake = (2, -2, 1, 0, 0)[age]
        pace = k / 3 + (at(k, (44, 0), (68, 8)) if k >= 44 else 0)
        for i, w in enumerate(flags):
            on.append((w[int(pace + 3 * i) % 8], 0, shake))
        on += [lance(sg, push) for sg in (-1, 1)]
        on += [(under, 0, shake), (frame_, 0, shake), (bell(ang, size, round(light, 2)), 0, shake)]

        def ride(power, slow):
            """The sound runs outwards under the letters: every strike lifts them once, the last one highest."""
            def f(i, x):
                best = 0
                for b, p in HITS:
                    v = hop(k, b + 1 + round(abs(x - CX) / slow), (-1, -3, -5, -6, -4, -1, 2, 2, 1, 0)) * p * power
                    best = v if abs(v) > abs(best) else best
                return best
            return f
        for x_, y_, s0 in ((CX - 78, mid - 61, 4), (CX + 78, mid - 61, 14), (CX - 8, mid - 8, 62)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x_ - CX, y_ - 100))
        A.tick(k, dict(back=back, on=on), front, stir(k, 0, ride(1, 12), 22), stir(k, 3, ride(.7, 12)), glow_run(hot, k, 46), shake, shine=57)
    return A.t


def quy_quan():
    A = Arena('dai_3p', 'ĐẤU TRƯỜNG', 'ngoc', 'QUÝ QUÂN', 'dong', h=34)
    g = A.g
    flag, axe, shield = A.things
    back_, SF = A.deep
    flags = A.banners(flag, .205, 80, 78, back_)
    D = 66
    disc = fit(shield, width=D, scale=S)
    MID = SF - D / 2
    faces = {}

    def plate(angle, squash=(1, 1), alpha=1.0):
        key = round(angle / 6) * 6 % 360 if squash == (1, 1) else 0, squash, alpha
        if key not in faces:
            p = turn(disc, -key[0], (.5, .5)) if key[0] else disc
            if squash == (1, 1):
                faces[key] = g.put(p, CX, MID, alpha=alpha)
            else:
                faces[key] = g.put(p, CX, SF, 'bottom', squash=squash, alpha=alpha)
        return faces[key]
    under = {w: g.put(shade(w, 8, p), CX, SF - 2) for w, p in ((66, .42), (54, .34), (42, .26), (32, .2))}
    haft = fit(axe, height=112, scale=S)
    cache = {}
    REST = 45
    PIVOT = (.74, .97)                                       # foot of the shaft

    def chop(lean, sg, dy=0):
        key = round(lean / 2) * 2, sg
        if key not in cache:
            cache[key] = g.put(turn(haft, key[0], PIVOT, flip=sg > 0), CX - sg * 24, SF - 3)
        return cache[key], 0, dy
    cloud = min(objects(art('doc_co_b'))[1:], key=lambda p: abs(p.width / p.height - 1.6))
    cloud = recolour(cloud, [(0, '4a2410'), (.3, '7a4420'), (.6, 'd9a56c'), (.85, 'f6dcae'), (1, 'fff3d6')])
    puff = [[g.put(p if sg > 0 else ImageOps.mirror(p), CX + sg * x, SF + 5 - up, 'bottom', alpha=al) for x, up, w, al in
             ((36, 0, 34, 1), (54, 0, 48, 1), (68, 1, 54, 1), (78, 2, 52, .95), (86, 3, 47, .85), (92, 5, 40, .65), (96, 7, 32, .45), (99, 9, 24, .25))
             for p in (fit(cloud, width=w, scale=S),)] for sg in (-1, 1)]
    drops = []
    for j in range(9):
        a_ = 14 + 19 * j
        ox, oy = math.cos(math.radians(a_)), -math.sin(math.radians(a_))
        drops.append((ox, oy, [g.put(drop(l, w, a_, ((120, 40, 8), (255, 160, 50), (255, 240, 180))), CX, 100) for l, w in ((16, 8), (14, 7.4), (12, 6.4), (9, 5), (6, 3.6))]))
    tw = [g.put(twinkle(q), CX, 100) for q in (8, 15, 21, 14, 7)]
    hot = A.warm()
    HIT = 42

    for k in range(N):
        back, on, front = [], [], []
        age = k - HIT
        shake = {0: 4, 1: -3, 2: 2, 3: -1}.get(age, 0)
        rock = 3 * math.sin(2 * math.pi * k / 36)            # breathing of the axes
        lean, lift, turned, squash = REST + rock * .7, 0, 0, (1, 1)
        if 21 <= k < 26:                                     # the axes press, the shield ducks
            e = (k - 20) / 5
            lean, squash = REST + rock * .7 * (1 - e) - 4 * e, ((1.02, .97) if k < 23 else (1.05, .92))
        elif 26 <= k < HIT:
            e = (k - 25) / (HIT - 25)
            lift = 50 * 4 * e * (1 - e) if e < 1 else 0
            turned = 360 * min(1, e * 1.04)
            lean = REST + 12 * math.sin(math.pi * min(1, (k - 25) / 8) / 2) - (16 * max(0, (k - 35) / 7))
        elif 0 <= age < 12:
            squash = ((1.1, .86), (1.07, .9), (.96, 1.05), (.98, 1.02), (1, 1))[min(age, 4)]
            lean = REST + (16, 20, 14, 5, -3, -5, -2, 2, 3, 1, 0, 0)[age]
        pace = k / 3 + (at(k, (HIT, 0), (HIT + 24, 8)) if k >= HIT else 0)
        for i, w in enumerate(flags):
            on.append((w[int(pace + 3 * i) % 8], 0, shake))
        if 1 <= age < 11:
            i = age - 1
            for ox, oy, q in drops:
                reach = (1 - .8 ** (i + 2)) * 112
                x, y = ox * reach, oy * reach * .72 + .5 * i * i
                if SF + y < 138:
                    back.append((q[min(4, i // 2)], x, SF + y - 100))
        on += [chop(lean, sg, shake) for sg in (-1, 1)]
        on.append((under[66 if lift < 8 else 54 if lift < 22 else 42 if lift < 38 else 32], 0, shake))
        if HIT - 4 <= k < HIT:
            e = (k - 26) / (HIT - 25)
            on.append((plate(360 * e * 1.04, alpha=.3), 0, -50 * 4 * e * (1 - e)))
        on.append((plate(turned, squash), 0, -lift + shake))
        if 0 <= age < 8:
            on += [(q[age], 0, 0) for q in puff]
        for x_, y_, s0 in ((CX - 62, MID - 34, 4), (CX + 62, MID - 34, 16), (CX - 10, MID - 12, 62)):
            if 0 <= k - s0 < 5:
                front.append((tw[k - s0], x_ - CX, y_ - 100))
        A.tick(k, dict(back=back, on=on), front, stir(k, 0, spread(k, HIT, 1.15), 22), stir(k, 3, spread(k, HIT, .8)),
               glow_run(hot, k, HIT + 2), shake, 'hit' if 0 <= age < 2 else 'rest', shine=57)
    return A.t


def dung_si():
    A = Arena('dai_4p', 'DŨNG SĨ', 'kem', 'LÔI ĐÀI', 'lua')
    g = A.g
    left, right, star = A.things
    LONG, Y = 78, A.deep[0] - 24
    left, right = (rim(fit(p, width=LONG, scale=S), .3) for p in (left, right))
    SQ = {'rest': (1, 1), 'hit': (.9, 1.1), 'fast': (1.06, .95)}
    arm = {(n, sg): g.put(p, CX + sg * (LONG * q[0] / 2 - 1), Y, squash=q) for n, q in SQ.items() for sg, p in ((-1, left), (1, right))}
    ghost = {sg: g.put(p, CX + sg * (LONG / 2 - 1), Y, alpha=.22) for sg, p in ((-1, left), (1, right))}
    under = {w: g.put(shade(w, 7, .34), CX, A.deep[1] - 2) for w in (118, 146)}
    stars = {}

    def blaze(size, angle=0, light=0):
        key = round(size, 2), round(angle / 4) * 4, light
        if key not in stars:
            p = tint(star, (255, 255, 235), light) if light else star
            stars[key] = g.put(turn(fit(p, width=104 * key[0], scale=S), key[1], (.5, .52)), CX, Y - 8)
        return stars[key]
    torch = [fire(g, 92 * q, 93, 134) for q in (1, 1.1, 1.22)]
    boom = blow(g, Y - 4, 244)
    hit = grid(art('dai_hit'), 2, 2)
    spark = [g.put(fit(hit[0], width=w, scale=S), CX, Y) for w in (74, 96)]
    hot = A.warm()
    glint = embers(g)
    CALM = [(2, 60, 70, .3), (8, 240, 66, -.3), (16, 72, 60, .2), (50, 232, 60, -.2), (56, 64, 62, .3), (62, 236, 70, -.3)]
    JAB, HIT = 24, 40                                        # a short bump first, then the real blow

    for k in range(N):
        back, on, front = [], [], []
        age = k - HIT
        shake = {0: 3, 1: -2, 2: 2, 3: -1}.get(age, 0)
        gap, shape, up = .8 + .8 * math.sin(2 * math.pi * k / 12), 'rest', 0
        size, spin, light = 1 + .03 * math.sin(2 * math.pi * k / 24), 0, 0
        if 18 <= k < JAB:
            e = (k - 17) / 6
            gap = 16 * (1 - (1 - e) ** 2) if k < JAB - 1 else 7
            size = 1 - .35 * e
        elif JAB <= k < JAB + 5:
            i = k - JAB
            gap, shape = (0, 0, 3, 6, 9)[i], ('hit', 'hit', 'rest', 'rest', 'rest')[i]
            size = (.9, .98, .9, .78, .66)[i]
        elif JAB + 5 <= k < HIT:
            e = (k - JAB - 4) / 7
            gap = 9 + 25 * (1 - (1 - min(1, e)) ** 2) if k < HIT - 3 else {HIT - 3: 28, HIT - 2: 16, HIT - 1: 5}[k]
            shape = 'rest' if k < HIT - 3 else 'fast'
            size = max(0, .6 - .6 * e)
        elif age >= 0:
            i = age
            if i < 10:
                gap, shape = (-1, 0, 5, 7, 5, 3, 2, 1, 1, 1)[i], ('hit', 'hit', 'rest')[min(i, 2)]
                size = (1.18, 1.4, 1.46, 1.38, 1.26, 1.16, 1.08, 1.03, .98, .99)[i]
                spin, light = (0, 8, 12, 12, 8, 4, 4, 0, 0, 0)[i], (.8, .4, 0)[min(i, 2)]
            up = 2 if i < 9 else 1 if i < 17 else 0
        elif k >= JAB:
            up = 1 if k < JAB + 5 else 0
        for sg, col in ((-1, 0), (1, 1)):
            back.append((torch[up][col][(k // 3 + 3 * col) % 6], 0, 0))
        back += rise(k, glint, CALM, N)
        on.append((under[118 if gap < 12 else 146], 0, shake))
        if size > .12:
            on.append((blaze(size, spin, light), 0, shake))
        if 2 <= age < 6:
            on.append((boom[min(4, age)] if age < 5 else boom[4], 0, 0))
        if k in (HIT - 2, HIT - 1, HIT, JAB - 1, JAB):
            old = {HIT - 2: 28, HIT - 1: 16, HIT: 5, JAB - 1: 15, JAB: 7}[k]
            on += [(ghost[sg], sg * old, 0) for sg in (-1, 1)]
        on += [(arm[shape, sg], sg * gap, (shake if age >= 0 else 0) + (1 if gap > 20 else 0)) for sg in (-1, 1)]
        if 0 <= age < 2:
            on.append(spark[age])

        def jolt(power):
            def f(i, x):
                a_ = hop(k, JAB + round(abs(x - CX) / 24), (1, 2, -2, -1, 1, 0))
                b_ = spread(k, HIT, power)(i, x)
                return b_ or a_ * power
            return f
        A.tick(k, dict(back=back, on=on), front, stir(k, 0, jolt(1.1), 22), stir(k, 3, jolt(.7)), glow_run(hot, k, HIT + 2), shake,
               'hit' if 0 <= age < 2 else 'rest', shine=57)
    return A.t


ALL = {1: (vo_song, 'Đấu Trường Vô Song', 9412), 2: (a_quan, 'Đấu Trường Á Quân', 9413), 3: (quy_quan, 'Đấu Trường Quý Quân', 9414), 4: (dung_si, 'Dũng Sĩ Lôi Đài', 9415)}
if __name__ == '__main__':
    for i in map(int, sys.argv[1:] or ALL):
        build, name, n = ALL[i]
        run(build(), name, n)
