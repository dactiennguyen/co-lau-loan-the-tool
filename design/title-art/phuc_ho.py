"""phuc_ho.py: PHỤC HỔ ANH HÙNG, 70 ticks of 40 ms. The white tiger crouches, leaps at the viewer with a roar, its claws rip through the
words and ice spikes burst out behind them; the letters freeze white and thaw."""
from pack import Title
from parts import *

N, CX, CHIN = 70, 150, 119


def build():
    t = Title((300, 210))
    g = Stage(t)
    head, ice = objects(art('phuc_ho_a'))
    roar = objects(art('ph_roar1'))[0]
    k = 116 * S / head.width
    roar = roar.resize((round(roar.width * 116 * S / roar.width), round(roar.height * 116 * S / roar.width)), Image.LANCZOS)
    head = head.resize((round(head.width * k), round(head.height * k)), Image.LANCZOS)
    top = CHIN - head.height / S
    cyan = lambda r, g_, b: (b > 225) & (g_ > 170) & (r < 120)
    BOX = (.2, .42, .8, .62)
    SQ = {'rest': (1, 1), 'in': (1.008, .988), 'low': (1.03, .95), 'low2': (1.045, .925)}
    shut = {n: g.put(head, CX, CHIN, 'bottom', squash=q) for n, q in SQ.items()}
    eye = {n: [None] + eyes(g, head, CX, CHIN, 'bottom', cyan, BOX, (40, 190, 255), [(.4, .9), (.75, 1.8), (1, 2.8)], q) for n, q in SQ.items()}
    OPEN = {'s': (1.0, 1.0), 'm': (1.1, 1.1), 'l': (1.17, 1.17), 'l2': (1.2, 1.16)}
    wide = {n: g.put(roar, CX, top, 'top', squash=q) for n, q in OPEN.items()}
    glare = {n: eyes(g, roar, CX, top, 'top', cyan, (.2, .33, .8, .52), (40, 190, 255), [(1, 2.6)], q)[0] for n, q in OPEN.items()}
    side = [[g.put(fit(p, height=h, scale=S), x, 133, 'bottom') for h in (58, 62, 67)] for p, x in ((ImageOps.mirror(ice), 47), (ice, 253))]

    claw = cells(art('ph_claw1'), 2, 2)
    z = 1 / claw[1][0].width * 212
    claws = [g.put(fit(p, width=p.width * z * q, scale=S), CX + ox * z, 124 + oy * z, alpha=al) for (p, ox, oy), q, al in
             zip(claw, (1, 1, 1, 1), (1, 1, 1, 1))]
    spikes = grid(art('ph_ice2'), 2, 2)
    u = 286 / spikes[1].width
    rise = {38: (0, .9, 1), 39: (1, .8, .62), 40: (1, .97, .84), 41: (1, 1, .8), 42: (1, 1, .78), 43: (1, 1, .78), 44: (1, 1, .78), 45: (1, 1, .78),
            46: (2, 1, .78), 47: (2, 1.02, .78), 48: (2, 1.03, .76)}
    wall = {}
    for k_, (i, kx, ky) in rise.items():
        p = spikes[i]
        wall[k_] = g.put(p.resize((round(p.width * u * kx * S), round(p.height * u * ky * S)), Image.LANCZOS), CX, 150, 'bottom')
    splinters = objects(art('ph_ice2'), 600, places=True)
    W2, H2 = 768, 512
    splinters = [(x + p.width / 2 - 1.5 * W2, y + p.height / 2 - 1.5 * H2, p) for x, y, p in splinters if x + p.width / 2 > W2 and y + p.height / 2 > H2]
    fly = [(ox * u * .86, oy * u * .7, [g.put(fit(p, width=max(2, p.width * u * q), scale=S), CX, 110) for q in (1, .95, .85, .7, .52, .34)])
           for ox, oy, p in splinters]
    tw = [g.put(twinkle(z_), CX, 100) for z_ in (8, 14, 19, 13, 7)]

    big = Hopping(g.word('PHỤC HỔ', 34, 'bang', CX, 156))
    low = Hopping(g.word('ANH HÙNG', 21, 'vang', CX, 195))
    LEVELS = (.25, .5, .75, 1)
    cold = [lv for _, lv in big.word.letters('trang', LEVELS)]
    HEAT = [4, 4, 4, 3, 4, 3, 3, 3, 2, 2, 2, 1, 1, 1]
    shine, shine2 = big.word.sweep(11), low.word.sweep(9, 20)

    for k in range(N):
        back, mid, front = [], [], []
        grow_ = 0 if not 39 <= k < 56 else 2 if 40 <= k < 50 else 1
        back += [(side[0][grow_], -2 if grow_ == 2 else 0, 0), (side[1][grow_], 2 if grow_ == 2 else 0, 0)]
        back.append(wall.get(k))
        if 49 <= k < 55:
            i = k - 49
            back += [(q[i], ox * (1 + .07 * i), oy * (1 + .05 * i) + .9 * i * i) for ox, oy, q in fly if abs(ox * (1 + .07 * i)) < 138]
        if k < 24 or k >= 58:
            pose = 'in' if k % 24 in range(7, 17) and k < 24 else 'rest'
            dy = {58: 4, 59: 3, 60: 1}.get(k, 0)
            lv = 2 if 58 <= k < 62 else 1 if 6 <= k < 20 or 62 <= k < 66 else 0
            mid += [(shut[pose], 0, dy), eye[pose][lv] and (eye[pose][lv], 0, dy)]
        elif k < 33:
            pose = 'low' if k < 26 or k > 31 else 'low2'
            dx = (1, -1)[k % 2] if 28 <= k < 32 else 0       # the shoulders wiggle like a cat before it jumps
            lv = 1 if k < 26 else 2 if k < 29 else 3
            mid += [(shut[pose], dx, 2), (eye[pose][lv], dx, 2)]
        else:
            size = 's' if k in (33, 56, 57) else 'm' if k in (34, 54, 55) else 'l' if k % 2 else 'l2'
            up = {33: 8, 34: 17, 35: 23, 36: 25, 54: 14, 55: 11, 56: 6, 57: 1}.get(k, 22)
            dx = [0, 1, 0, -1][k % 4] if 36 <= k < 52 else 0
            mid += [(wide[size], dx, -up), (glare[size], dx, -up)]
        hit = lambda i, x: hop(k, 37 + round((290 - x) / 60), (2, 4, 1, -2, -1, 0))
        ice_ = lambda i, x: [cold[i][HEAT[a] - 1]] if 0 <= (a := k - 38 - round((290 - x) / 60)) < len(HEAT) else []
        front += big.draw(stir(k, 1, hit), ice_)
        front += low.draw(stir(k, 7, lambda i, x: hop(k, 39 + round((240 - x) / 45), (2, 3, 1, -1, 0))))
        if 36 <= k < 43:
            front.append((claws[[0, 1, 1, 1, 2, 2, 3][k - 36]], 0, 0))
        if 57 <= k < 68:
            front.append(shine[k - 57])
        if 60 <= k < 69:
            front.append(shine2[k - 60])
        for x0, y0, s in ((54, 84, 3), (247, 80, 12), (CX, top + 14, 18), (42, 100, 60), (258, 96, 63)):
            if 0 <= k - s < 5:
                front.append((tw[k - s], x0 - CX, y0 - 100))
        t.tick(*back, *mid, *front)
    t.headroom(14)
    return t


if __name__ == '__main__':
    run(build(), 'Phục Hổ Anh Hùng', 9406)
