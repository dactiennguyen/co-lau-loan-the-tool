"""trail_scale.py <tỉ lệ cũ>: vệt đã tô cho roi cỡ cũ (trail/x13: trail_<i>.png + throw.json) -> vệt cho cỡ hiện tại (frames.py
EXTRA). Roi cỡ mới = roi cũ thu theo EXTRA / cũ quanh khe tay A_i(Gs) (cùng đường cong theo u), nên vệt thu cùng phép,
khỏi tô lại. Ra sheet/trail_<i>.png, ghi lại mask_off trong sheet/throw.json."""
import sys, json, math
from PIL import Image
OLD = float(sys.argv[1])
src = open('scripts/frames.py').read()
EXTRA = float(src.split('\nEXTRA = ')[1].split()[0])
ns = {}; exec(open('scripts/fit.py').read().split('EXTRA =')[0], ns)
_, Gs = ns['anchors'](Image.open('tien_f0.png'))
TIP0, STUB0 = (1, 80.8), (169, 31.5)
SMEAR = {3: ((25, 212), (194, 162)), 4: ((30, 150), (199, 103))}
def sim(tip, stub):     # như frames.py
    vs = (STUB0[0] - TIP0[0], STUB0[1] - TIP0[1]); vt = (stub[0] - tip[0], stub[1] - tip[1])
    k = math.hypot(*vt) / math.hypot(*vs); ang = math.atan2(vt[1], vt[0]) - math.atan2(vs[1], vs[0])
    a, b, d, e = k * math.cos(ang), -k * math.sin(ang), k * math.sin(ang), k * math.cos(ang)
    return (a, b, tip[0] - a * TIP0[0] - b * TIP0[1], d, e, tip[1] - d * TIP0[0] - e * TIP0[1])
old = {int(k): v for k, v in json.load(open('trail/x13/throw.json')).items()}
info = {int(k): v for k, v in json.load(open('sheet/throw.json')).items()}
f = EXTRA / OLD
for i in (3, 4):
    A = sim(*SMEAR[i]); Q = (A[0] * Gs[0] + A[1] * Gs[1] + A[2], A[3] * Gs[0] + A[4] * Gs[1] + A[5])
    t = Image.open(f'trail/x13/trail_{i}.png').convert('RGBA'); ox, oy = old[i]['mask_off']
    nx, ny = Q[0] + (ox - Q[0]) * f, Q[1] + (oy - Q[1]) * f            # góc mới (thực)
    X, Y = math.floor(nx), math.floor(ny)
    W, H = math.ceil(t.width * f) + 2, math.ceil(t.height * f) + 2
    big = 4   # dựng 4× rồi thu: dời phần lẻ cho đúng
    T = t.resize((round(t.width * f * big), round(t.height * f * big)), Image.LANCZOS)
    c = Image.new('RGBA', (W * big, H * big)); c.alpha_composite(T, (round((nx - X) * big), round((ny - Y) * big)))
    c = c.resize((W, H), Image.LANCZOS); bb = c.getbbox(); c = c.crop(bb)
    c.save(f'sheet/trail_{i}.png'); info[i]['mask_off'] = [X + bb[0], Y + bb[1]]
    print(i, 'Q', [round(v, 1) for v in Q], 'cũ', old[i]['mask_off'], '-> mới', info[i]['mask_off'], c.size)
json.dump(info, open('sheet/throw.json', 'w'))
