"""than_ren.py: THẦN RÈN, 90 ticks of 40 ms. The hammer strikes the glowing blade three times; with every blow sparks fly and the steel letters
get hotter from the middle outwards, after the third they are white-hot and cool back to steel."""
from pack import Title
from parts import *

N, CX, FOOT = 90, 150, 136


def build():
    t = Title((300, 192))
    g = Stage(t)
    things = objects(art('than_ren_a'))
    anvil = max(things, key=lambda p: p.width)
    hammer = min((p for p in things if p is not anvil), key=lambda p: abs(p.height / p.width - 2.6))
    anvil = fit(anvil, width=126, scale=S)
    high = anvil.height / S
    SQ = {'rest': (1, 1), 'hit': (1.02, .97), 'big': (1.045, .93), 'up': (.985, 1.02)}
    body = {n: g.put(anvil, CX, FOOT, 'bottom', squash=q) for n, q in SQ.items()}
    # the blade lies on top: its own glow, from dull orange to white
    a = np.asarray(anvil).astype(int)
    m = (a[..., 0] > 200) & (a[..., 1] > 60) & (a[..., 2] < 130) & (a[..., 3] > 200)
    m[round(a.shape[0] * .125):] = False
    m = Image.fromarray(np.uint8(m) * 255)
    heat_ = []
    for core, halo in ((.25, .5), (.5, 1), (.95, 2)):
        glow = np.asarray(m.filter(ImageFilter.GaussianBlur(4 * S))).astype(float) * halo
        mid = np.asarray(m.filter(ImageFilter.GaussianBlur(.5 * S))).astype(float) * core
        al = np.maximum(np.clip(glow, 0, 220), mid)
        q = (mid / np.maximum(al, 1))[..., None]
        p = np.dstack([np.array((255, 150, 30)) * (1 - q) + np.array((255, 255, 225)) * q, al])
        heat_.append(g.put(Image.fromarray(np.uint8(np.clip(p, 0, 255)), 'RGBA'), CX, FOOT, 'bottom'))
    iron = FOOT - high + 2                                   # top of the blade

    L = 86
    h = fit(hammer, height=L, scale=S)
    face = h.width / S / 2                                   # half the head: from the handle to the striking face
    REACH = L * .80                                          # from the hand to the middle of the head
    cache = {}

    def strike(angle, hx, hy, alpha=1.0, hot=0):
        """Hammer held at (hx, hy); angle 0 = handle level, head on the left; positive = head up."""
        key = round(angle / 2) * 2, alpha, hot
        if key not in cache:
            p = tint(h, (255, 220, 150), hot) if hot else h
            cache[key] = g.put(turn(p, 90 - key[0], (.5, .985)), 150, 100, alpha=alpha)
        return cache[key], hx - 150, hy - 100
    DOWN = (0, CX + REACH, iron - face + 1)
    UP = (58, CX + REACH + 16, iron + 8)

    flames = grid(art('ct_flames2'), 3, 2)
    full = max(f.height for f in flames)
    tall = lambda f, height: f.resize((round(f.width * height * S / full), round(f.height * height * S / full)), Image.LANCZOS)
    fire = [[[g.put(p if sg < 0 else ImageOps.mirror(p), x, 143, 'bottom') for p in (tall(f, 66 * q) for f in flames)] for sg, x in ((-1, 50), (1, 250))]
            for q in (1, 1.2)]

    spark = cells(art('tr_spark1'), 2, 2)
    w0 = spark[1][0].width
    burst = {}
    for n, (i, w) in {'a': (0, 70), 'b': (1, 104), 'c': (1, 120), 'A': (0, 116), 'B': (1, 190), 'C': (1, 232), 'D': (1, 244)}.items():
        burst[n] = g.put(fit(spark[i][0], width=w, scale=S), CX, iron + 5, 'bottom', squash=(1, .86))
    drops = []
    for j in range(11):                                      # single sparks: they fly away from the blow and fall
        ang = 8 + 16.4 * j
        ox, oy = math.cos(math.radians(ang)), -math.sin(math.radians(ang))
        drops.append((ox, oy, [g.put(drop(l, w, ang, ((170, 20, 6), (255, 140, 20), (255, 244, 150))), 150, 100)
                               for l, w in ((19, 9), (17, 8.4), (14, 7.4), (11, 6), (8, 4.6), (5, 3.4))]))

    word = Hopping(g.word('THẦN RÈN', 38, 'thep', CX, 180))
    LEVELS = (.25, .5, .75, 1)
    red = [lv for _, lv in word.word.letters('lua', LEVELS)]
    white = [lv for _, lv in word.word.letters('nong', (.3, .6, 1))]
    shine = word.word.sweep(11)
    BLOWS = [(24, 1), (35, 1), (48, 2)]

    def pose(k):
        pts = []
        for b, p in BLOWS:
            lift = 8 if p == 1 else 10
            pts += [(b - lift, 0), (b - 3, .78 if p == 1 else 1), (b - 1.5, .8 if p == 1 else 1.06), (b, 0)]
        pts += [(50, .12), (52, 0)]
        u = at(k, (0, 0), *sorted(pts))
        return [d + (v - d) * u for d, v in zip(DOWN, UP)], u

    def warm(k, d):
        """How hot a letter is at distance d from the middle: 0..1 red, 1..2 white."""
        v = 0
        for (b, p), top in zip(BLOWS, (.55, .85, 2.0)):
            age = k - b - d / 16
            if age >= 0:
                v = max(v, top * max(0, 1 - max(0, age - (3 if p == 1 else 6)) / (26 if p == 1 else 16)))
        return v

    glint = embers(g, ((170, 20, 6), (255, 140, 20), (255, 244, 150)))
    CALM = [(66, 112, iron, -.5), (70, 186, iron, .5), (74, 150, iron - 4, .2), (78, 96, iron + 2, -.3), (82, 204, iron + 2, .3), (86, 128, iron, -.2),
            (0, 176, iron, .4), (4, 108, iron, -.4), (9, 194, iron, .2), (13, 138, iron, .3)]

    for k in range(N):
        back, mid, front = [], [], []
        up = 1 if any(0 <= k - b < (6 if p == 1 else 12) for b, p in BLOWS) else 0
        back += [fire[up][0][k // 3 % 6], fire[up][1][(k // 3 + 3) % 6]]
        shape, dy, glow = 'rest', 0, 0
        for b, p in BLOWS:
            age = k - b
            if 0 <= age < 5:
                shape = ('big' if p == 2 else 'hit', 'big' if p == 2 else 'hit', 'up', 'rest', 'rest')[age]
            if 0 <= age < (6 if p == 1 else 12):
                glow = 3 if age < (3 if p == 1 else 6) else 2
            elif glow == 0 and 0 <= age < 22:
                glow = 1
        mid.append((body[shape], 0, dy))
        if glow and shape == 'rest':
            mid.append(heat_[glow - 1])
        elif glow == 0 and k % 30 < 15:
            mid.append(heat_[0])
        (ang, hx, hy), u = pose(k)
        old = pose(k - 1)[0] if k else None
        fell = any(k == b for b, _ in BLOWS)
        if fell:
            mid.append(strike(ang + 26, hx + 6, hy - 2, .35))
        sink = 2 if shape == 'big' else 1 if shape == 'hit' else 0
        for b, p in BLOWS:
            age = k - b
            if 0 <= age < 4:
                n = ('abc', 'ABCD')[p - 1]
                if age < len(n):
                    back.append(burst[n[age]])
            first = 3 if p == 1 else 4
            if first - 1 <= age < first + (9 if p == 1 else 13):
                i = age - first + 2
                for j, (ox, oy, q) in enumerate(drops):
                    if p == 1 and j % 2:
                        continue
                    reach = (1 - .86 ** (i + 2)) * (82 if p == 1 else 128) * (.88 + .12 * (j % 3))
                    x, y = ox * reach * 1.12, oy * reach * .66 + .34 * i * i
                    if abs(x) < 138 and iron + y < 150:
                        back.append((q[min(5, i * 6 // (11 if p == 1 else 15))], x, iron + y - 100))
        mid.append(strike(ang, hx, hy + sink, 1.0, .35 if fell else 0))
        back += rise(k, glint, CALM, N)

        def over(i, x):
            v = warm(k, abs(x - CX))
            out = []
            if v > .12:
                out.append(red[i][min(3, int(v * 4 - .01) if v < 1 else 3)])
            if v > 1.15:
                out.append(white[i][0 if v < 1.45 else 1 if v < 1.75 else 2])
            return out
        hit = lambda i, x: sum(hop(k, b + round(abs(x - CX) / 34), (2, 3, -2, -2, 1, 0)) * (1 if p == 1 else 1.6) for b, p in BLOWS)
        front += word.draw(stir(k, 0, hit, 22), over)
        if 76 <= k < 87:
            front.append(shine[k - 76])
        t.tick(*back, *mid, *front)
    t.headroom(24)
    return t


if __name__ == '__main__':
    run(build(), 'Thần Rèn', 9410)
