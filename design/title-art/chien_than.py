"""chien_than.py: CHIẾN THẦN BẤT BẠI, 64 ticks of 40 ms. The two spears draw back and clash behind the helmet: impact burst and flying
shards, the wings snap open, the words jump, then a light runs through both lines."""
import math
from pack import Title
from parts import *

W, HT, N = 300, 200, 64
CX, FOOT = 150, 114                                          # the helmet stands here


def bend(pic, amount):
    """Plume swaying: rows move sideways, more towards the tip, the foot stays."""
    a = np.asarray(pic)
    h, w = a.shape[:2]
    pad = round(abs(amount) * S) + 2
    out = np.zeros((h, w + 2 * pad, 4), np.uint8)
    for y in range(h):
        dx = pad + round(amount * S * (1 - y / h) ** 1.6)
        out[y, dx:dx + w] = a[y]
    return Image.fromarray(out, 'RGBA')


def build():
    t = Title((W, HT))
    g = Stage(t)
    spear = objects(art('chien_than_b'))[0]
    wing, helm, plume = objects(art('cb_parts2'))
    k = 70 * S / helm.height                                 # one scale for the three parts
    wing, helm, plume = (p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS) for p in (wing, helm, plume))
    top = FOOT - 70

    SQ = {'rest': (1, 1), 'low': (1.02, .97), 'hit': (1.07, .92), 'up': (.965, 1.05), 'up2': (.985, 1.02)}
    blue = lambda r, g_, b: (r > 190) & (g_ > 205) & (b > 225)
    helms, lights = {}, {}
    for n, sq in SQ.items():
        helms[n] = g.put(helm, CX, FOOT, 'bottom', squash=sq)
        lights[n] = [None] + eyes(g, helm, CX, FOOT, 'bottom', blue, (.2, .5, .8, .72), (70, 190, 255), [(.5, 1.0), (.8, 1.8), (1, 3.2)], sq)
    tops = {n: FOOT - 70 * sq[1] for n, sq in SQ.items()}
    plumes = {a: g.put(bend(plume, a), CX, top + 5, 'bottom') for a in range(-6, 7)}

    # wings turn around their root, which sits behind the hinge of the helmet
    half = helm.width / S / 2
    wings = {}
    for a in range(-12, 21):
        for side in (-1, 1):
            big = Image.new('RGBA', (wing.width * 4, wing.width * 4))
            c = wing.width * 2
            big.paste(wing, (c - round(wing.width * .86), c - round(wing.height * .74)))
            big = big.rotate(-a, Image.BICUBIC, center=(c, c))
            if side > 0:
                big = ImageOps.mirror(big)
            wings[a, side] = big, (CX + side * (half - 5), FOOT - 34)
    wing_at = lambda a, side: g.put(wings[a, side][0], *wings[a, side][1])
    cache = {}

    def wing_piece(a, side):
        a = max(-12, min(20, round(a)))
        if (a, side) not in cache:
            cache[a, side] = wing_at(a, side)
        return cache[a, side]

    LEAN = 52
    s = fit(spear, height=138, scale=S)
    ux, uy = math.sin(math.radians(LEAN)), -math.cos(math.radians(LEAN))
    spears = [g.put(s.rotate(-LEAN * sg, Image.BICUBIC, expand=True), CX + 36 * sg, 70) for sg in (1, -1)]
    ghosts = [g.put(s.rotate(-LEAN * sg, Image.BICUBIC, expand=True), CX + 36 * sg, 70, alpha=.38) for sg in (1, -1)]

    # impact burst behind the helmet; its ring of shards flies apart piece by piece
    burst = grid(art('cb_burst1'), 2, 2)
    flash = {t_: g.put(fit(burst[i], width=w, scale=S), CX, 78, squash=(1, sq)) for t_, i, w, sq in
             ((39, 0, 160, 1), (40, 1, 216, .9), (41, 1, 244, .84), (42, 1, 230, .8))}
    ring_ = objects(art('cb_burst1'), 600, places=True)
    ring_ = [(x, y, p) for x, y, p in ring_ if x + p.width / 2 < 768 and y + p.height / 2 > 512]
    mx = (min(x for x, _, _ in ring_) + max(x + p.width for x, _, p in ring_)) / 2
    my = (min(y for _, y, _ in ring_) + max(y + p.height for _, y, p in ring_)) / 2
    z = 236 / (2 * (mx - min(x for x, _, _ in ring_)))
    SHRINK = (1, 1, .95, .85, .72, .58, .42, .28)
    shards = []
    for x, y, p in ring_:
        ox, oy = (x + p.width / 2 - mx) * z, (y + p.height / 2 - my) * z
        if abs(ox) < 6 and oy > 0:
            continue                                         # it would show through the gap between the two words
        shards.append((ox, oy, [g.put(fit(p, width=p.width * z * q, scale=S), CX, 76) for q in SHRINK]))
    OUT = (.9, 1.02, 1.11, 1.17, 1.21, 1.24, 1.26, 1.27)
    tips = [g.put(twinkle(q), 0, 0) for q in (12, 22, 28, 20, 10)]
    tw = [g.put(twinkle(z), CX, top + 24) for z in (9, 15, 20)]

    big = Hopping(g.word('CHIẾN THẦN', 32, 'vang', 150, 152))
    small = Hopping(g.word('BẤT BẠI', 21, 'bacxanh', 150, 183))
    shine, shine2 = big.word.sweep(13), small.word.sweep(8, 20)
    white = [big.word.letters('nong', (.8, .45))]

    for k in range(N):
        back, mid, front = [], [], []
        # spears
        pull = 0
        if 28 <= k < 36:
            e = (k - 27) / 8
            pull = -24 * (1 - (1 - e) ** 2)
        elif k in (36, 37, 38):
            pull = {36: -14, 37: 2, 38: 12}[k]
        elif 39 <= k < 50:
            pull = [12, 14, 11, 8, 4, 1, -1, -2, -1, 0, 0][k - 39]
        shake = [2, -2, 1, -1][k - 39] if 39 <= k < 43 else 0
        if k in (36, 37, 38):
            old = {36: -24, 37: -14, 38: 2}[k]
            back += [(q, sg * ux * old, uy * old) for q, sg in zip(ghosts, (1, -1))]
        back.append(flash.get(k))
        if 43 <= k < 51:
            i = k - 43
            back += [(q[i], ox * OUT[i], oy * OUT[i] + .25 * i * i) for ox, oy, q in shards]
        back += [(q, sg * ux * pull, uy * pull + shake) for q, sg in zip(spears, (1, -1))]
        # helmet, wings, plume
        sway = math.sin(2 * math.pi * k / 32)
        shape, lift, angle, tip, light = 'rest', 0, 6 * sway, 5 * math.sin(2 * math.pi * (k - 4) / 32), 1 if 8 <= k % 32 < 24 else 0
        if 28 <= k < 39:
            e = min(1, (k - 27) / 7)
            shape, lift, angle, tip, light = 'low' if k > 30 else 'rest', 1 if k > 30 else 0, angle * (1 - e) - 10 * e, tip * (1 - e), 1 if k < 32 else 2
        if 39 <= k:
            i = k - 39
            shape = ['hit', 'up', 'up', 'up2'][i] if i < 4 else 'rest'
            lift = [1, -4, -5, -3, -1, 0, 1, 1][i] if i < 8 else 0
            calm = min(1, i / 22)
            angle = angle * calm + (1 - calm) * [10, 18, 20, 17, 12, 6, 1, -2, -3, -1, 2, 4, 5, 4, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0][i]
            tip = tip * calm + (1 - calm) * 6 * math.cos(i * .75)
            light = 3 if i < 8 else 2 if i < 13 else 1 if i < 18 else light
        mid += [(wing_piece(angle, -1), 0, lift), (wing_piece(angle, 1), 0, lift)]
        mid.append((plumes[max(-6, min(6, round(tip)))], 0, lift + tops[shape] - top))
        mid += [(helms[shape], 0, lift), lights[shape][light] and (lights[shape][light], 0, lift)]
        if 6 <= k < 14:
            mid.append(tw[[0, 1, 2, 2, 2, 1, 1, 0][k - 6]])
        # words: they drop with the blow
        d1 = {39: 3, 40: 2, 41: -2, 42: -1, 43: 1}.get(k, 0)
        d2 = {40: 3, 41: 2, 42: -2, 43: -1, 44: 1}.get(k, 0)
        front += big.draw(stir(k, 1, lambda i, x: d1))
        if k in (39, 40, 41):
            lv = 0 if k < 41 else 1
            front += [(q[lv], 0, d1) for _, q in white[0]]
        if 43 <= k < 56:
            front.append((shine[k - 43], 0, d1))
        front += small.draw(stir(k, 7, lambda i, x: d2))
        if 50 <= k < 58:
            front.append(shine2[k - 50])
        for sg, s0 in ((-1, 3), (1, 15)):                    # a small glint on one point, then on the other
            if 0 <= k - s0 < 5:
                mid.append((tips[(0, 1, 3, 4, 4)[k - s0]], CX + sg * (36 + ux * 55), 70 + uy * 55))
        if 39 <= k < 44:                                     # glint on both spear points
            at = 138 / 2 - 14 + pull
            mid += [(tips[k - 39], CX + sg * (36 + ux * at), 70 + uy * at + shake) for sg in (1, -1)]
        t.tick(*back, *mid, *front)
    t.headroom(8)                                            # the plume jumps above the frame it stands in
    return t


if __name__ == '__main__':
    run(build(), 'Chiến Thần Bất Bại', 9401)
