"""chua_te.py: CHÚA TỂ LUYỆN NGỤC, 72 ticks of 40 ms. The demon ducks, rears up and spits fire; the fire runs along the letters from
the middle to both ends and the letters glow, then cool down."""
import math
from pack import Title
from parts import *

W, HT, N = 300, 200, 72
WIDE = 118                                                   # width of the head


def build():
    t = Title((W, HT))
    g = Stage(t)
    _, head = objects(art('chua_te_a'))
    roar = objects(art('ct_open1'))[0]
    head, roar = fit(head, width=WIDE, scale=S), fit(roar, width=WIDE, scale=S)
    chin = 113
    top = chin - head.height / S
    yellow = lambda r, g_, b: (r > 215) & (g_ > 190) & (b < 120)
    EYE = (.2, .42, .8, .62)
    shut = g.put(head, 150, chin, 'bottom')
    duck = g.put(head, 150, chin, 'bottom', squash=(1.03, .955))
    glow = [(0, .0), (.25, .7), (.5, 1.3), (.85, 2.2)]
    eye = [None] + eyes(g, head, 150, chin, 'bottom', yellow, EYE, (255, 170, 30), glow[1:])
    eye_duck = [None] + eyes(g, head, 150, chin, 'bottom', yellow, EYE, (255, 170, 30), glow[1:], (1.03, .955))
    full_ = g.put(head, 150, chin, 'bottom', squash=(1.015, .98))  # breathing out
    open_ = g.put(roar, 150, top, 'top')
    stretch = g.put(roar, 150, top, 'top', squash=(.975, 1.04))
    eye_open = eyes(g, roar, 150, top, 'top', yellow, (.2, .3, .8, .5), (255, 190, 40), [(.7, 2.2), (1, 3)])

    # fire: six frames, both sides; small ones that run behind the big word
    flames = grid(art('ct_flames2'), 3, 2)
    full = max(f.height for f in flames)                     # one scale for the whole loop: `height` is that of the tallest frame
    tall = lambda f, height: f.resize((round(f.width * height * S / full), round(f.height * height * S / full)), Image.LANCZOS)
    left = [[g.put(tall(flames[i], 70 * k), 58, 141, 'bottom') for i in range(6)] for k in (1, 1.14, 1.3)]
    right = [[g.put(ImageOps.mirror(tall(flames[i], 70 * k)), 242, 141, 'bottom') for i in range(6)] for k in (1, 1.14, 1.3)]
    LIFE = [(1, .45), (2, .7), (0, .88), (1, 1), (4, .95), (2, .8), (3, .75), (3, .55), (3, .35)]
    runner = [[g.put(p if s > 0 else ImageOps.mirror(p), 150, 162, 'bottom') for p in (tall(flames[i], 72 * k) for i, k in LIFE)]
              for s in (1, -1)]

    # breath out of the mouth, in front of the chin and behind the words
    breath = grid(art('ct_breath2'), 2, 2)
    unit = 226 / breath[2].width * S                         # the splash is 226 wide
    mouth, ground = 88, 152
    throat = {}                                              # in front of the chin: the spurt out of the mouth
    for k, (kx, foot) in {39: (.55, 116), 40: (.8, 138), 41: (.95, 150), 42: (1, ground), 43: (.95, ground), 44: (1, ground),
                          45: (.92, ground), 46: (.8, ground), 47: (.6, ground)}.items():
        p = breath[0].resize((round(breath[0].width * unit * kx), (foot - mouth) * S), Image.LANCZOS)
        throat[k] = g.put(p, 150, mouth, 'top')
    splash = {}                                              # behind the head: the fire that rolls out to both sides
    for k, (i, kx, ky) in {41: (1, .7, .5), 42: (1, 1, .6), 43: (2, .72, .66), 44: (2, .86, .72), 45: (2, .96, .76), 46: (2, 1.02, .78),
                           47: (2, 1.06, .78)}.items():
        p = breath[i].resize((round(breath[i].width * unit * kx), round(breath[i].height * unit * ky)), Image.LANCZOS)
        splash[k] = g.put(p, 150, ground, 'bottom')
    wave = breath[3]
    halves = [wave.crop((0, 0, wave.width // 2, wave.height)), wave.crop((wave.width // 2, 0, wave.width, wave.height))]
    rolls = {}
    for k, (d, s, al) in {48: (58, .95, 1), 49: (68, .95, 1), 50: (78, .9, 1), 51: (88, .8, 1), 52: (98, .62, 1), 53: (106, .4, 1)}.items():
        rolls[k] = [g.put(h.resize((round(h.width * unit * s), round(h.height * unit * s)), Image.LANCZOS), 150 + sg * d, ground, 'bottom', al)
                    for h, sg in zip(halves, (-1, 1))]

    big = Hopping(g.word('LUYỆN NGỤC', 33, 'lua', 150, 183))
    small = Hopping(g.word('CHÚA TỂ', 21, 'tim', 150, 131))
    LEVELS = (.18, .38, .58, .78, .92, 1)
    hot = [lv for _, lv in big.word.letters('nong', LEVELS)]
    HEAT = [2, 4, 5, 6, 6, 6, 6, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1]
    ember = [g.put(drop(l, w, 90), 150, 100) for l, w in ((15, 8), (12, 6.6), (9, 5), (6, 3.6))]
    EMBERS = [(62, 47, .5), (96, 50, -.4), (128, 48, .3), (176, 49, -.3), (206, 47, .4), (240, 51, -.5), (44, 53, .3), (258, 54, -.2)]

    glint = embers(g)
    CALM = [(60, 46, 92, .3), (67, 254, 94, -.3), (1, 66, 90, -.4), (7, 236, 88, .4), (13, 42, 94, .4), (19, 250, 92, -.2), (25, 60, 90, .2), (30, 240, 92, .3)]

    for k in range(N):
        back, front = [], []
        # side fire: calm, then swelling before the roar and when the running fire reaches it
        puff = 2 if 39 <= k <= 43 or 54 <= k <= 59 else 1 if 34 <= k <= 46 or 52 <= k <= 63 else 0
        f = k // 3 % 6 if not 36 <= k < 60 else k // 2 % 6
        back += [left[puff][f], right[puff][(f + 3) % 6]]
        back += [splash.get(k), *rolls.get(k, [])]
        # head
        breathe = [1, 1, 1, 2, 2, 2, 2, 1, 1, 1][k // 3 % 10] if k < 30 else 0
        if k < 30:
            back += [full_ if 9 <= k < 24 else shut, eye[breathe]]
        elif k < 38:
            dy = [1, 1, 2, 2, 3, 3, 3, 2][k - 30]
            lv = [1, 2, 2, 3, 3, 3, 3, 3][k - 30]
            back += [((shut if k < 32 else duck), 0, dy), ((eye if k < 32 else eye_duck)[lv], 0, dy)]
        elif k < 56:
            up = {38: 8, 39: 19, 40: 22, 41: 20, 54: 18, 55: 9}.get(k, 19 + k % 2)
            dx = [0, 1, 0, -1][k % 4] if 41 <= k < 53 else 0
            back += [((stretch if k in (39, 40) else open_), dx, -up), (eye_open[k // 2 % 2] if k < 54 else eye_open[0], dx, -up)]
        else:
            dy = {56: -2, 57: 3, 58: 3, 59: 2, 60: 1}.get(k, 0)
            lv = 3 if k < 60 else 2 if k < 65 else 1
            on = k in (57, 58)
            back += [((duck if on else shut), 0, dy), ((eye_duck if on else eye)[lv], 0, dy)]
        # breath and the fire that runs behind the big word
        back.append(throat.get(k))
        for n, d in enumerate((14, 38, 62, 86, 108)):
            age = k - (44 + 2 * n)
            if 0 <= age < len(LIFE):
                back += [(runner[0][age], -d, 0), (runner[1][age], d, 0)]
        # letters
        near = lambda x: round(44 + abs(x - 150) / 12)       # the running fire is behind this letter
        front += small.draw(stir(k, 8, lambda i, x: hop(k, 41 + round(abs(x - 150) / 20), (-1, -3, -3, -1, 1, 0))))
        front += big.draw(stir(k, 1, lambda i, x: hop(k, near(x), (-1, -3, -4, -2, 1, 1, 0))),
                          lambda i, x: [hot[i][HEAT[a] - 1]] if 0 <= (a := k - near(x)) < len(HEAT) else [])
        front += rise(k, glint, CALM, N)
        for x, t0, drift in EMBERS:
            age = k - t0
            if 0 <= age < 16:
                size = 0 if age < 3 else 1 if age < 8 else 2 if age < 12 else 3
                front.append((ember[size], x - 150 + drift * age + 2 * math.sin(age / 2 + x), 48 - 4.2 * age + .06 * age * age))
        t.tick(*back, *front)
    return t


if __name__ == '__main__':
    run(build(), 'Chúa Tể Luyện Ngục', 9400)
