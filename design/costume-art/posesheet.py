"""posesheet.py <key> <new_id> [grid=run ...]: cắt dáng riêng (pose.py) -> ai/<key>/pose/out/<id>.png + .meta.bytes
Cỡ: cả lưới theo hình mẫu ô 1 (cao = refH/2 ở cỡ tấm). Chỗ đặt: chân + tâm thân dưới khớp khung gốc cùng số (giữ quỹ đạo nhảy/thở)."""
import sys, json, os
from PIL import Image
from cmeta import *
from post import TPL, key as keybg
from sheet import components_keep, lower_cx
from crisp import crisp, outer_ring
from recolour import is_cyan, recolour
from stab import DARK, head_template, head_fix, breathe, lean
from touch import touch, OFF
LEAN = {(2, 1): 10, (2, 2): 7}  # dáng chém đổ người về trước (độ); 3 bộ hiện nay vẽ lại cả hai khung (KEEP_OWN) nên không dùng
# khung giữ đầu Codex vẽ (đầu quay trái, đầu mẫu khung đứng không khớp): 2.0 vung kiếm vẽ lại bằng redo_pose.py tpl
KEEP_HEAD = {(2, 0)}
# riêng từng bộ: khung vẽ lại bằng tpl / runprep đã đúng dáng của gốc (người đổ, đầu cúi): giữ đầu Codex, không LEAN (dán đầu
# mẫu còn để sót mép lông mũ, dải khăn cũ thành viền đôi)
RUN = {(1, s) for s in range(6)}
KEEP_OWN = {'samurai_c_s': {(2, 1), (2, 2), (2, 3), (3, 0), (3, 1), (4, 0), (4, 1), (4, 2), (6, 0), (6, 1), (6, 2)} | RUN, 'pirate_c_s': {(2, 1), (2, 2), (4, 0), (4, 1)} | RUN, 'ninja_c_s': {(2, 1), (2, 2), (2, 3), (3, 0), (3, 1), (4, 0), (4, 1), (4, 2), (6, 0), (6, 1), (6, 2)} | RUN}
# khung dán đầu mẫu mà đầu cũ còn ló: clean = xoá hẳn đầu cũ phía trên, shift = dời đầu mẫu che cằm cũ (stab.py head_fix)
HEAD_OPT = {'pirate_c_s': {(3, 0): dict(clean=30), (6, 2): dict(clean=30), (6, 1): dict(shift=(0, 2))}}
# dời khung (điểm tấm) cho nắm tay vào đúng khe cán vũ khí (đo bằng gripcheck.py)
NUDGE = {
    'pirate_c_s': {(2, 0): (-14, -2), (4, 1): (0, -3), (6, 1): (-4, 0), **{(1, i): (-13, 3 if i == 3 else 2) for i in range(6)}},
    'ninja_c_s': {(2, 0): (0, 5), (0, 0): (6, 0), (0, 1): (6, 0), (2, 2): (4, 0), (4, 1): (0, -4), (6, 1): (4, 0),
                  (6, 2): (4, 0), (7, 0): (6, 0)},
    # 22/12 đo bằng màu nắm tay (sắt xám / da) quanh khe cán 89900, nhìn lại ở bảng phóng ×3
    'robot_6c': {**{(1, i): (-15, 3) for i in range(6)}, (2, 1): (8, 0), (6, 0): (-7, 0), (8, 0): (5, 0), (9, 0): (-6, 3)},
    'dragon_3': {(0, 0): (7, 0), (0, 1): (7, 0), (2, 1): (12, 2), (2, 2): (9, 0), (2, 3): (7, 2), (3, 0): (10, 0), (3, 1): (10, 3),
                 (4, 0): (8, 0), (4, 1): (9, 0), (4, 2): (8, 0), (8, 0): (7, 3), (9, 0): (8, 0)},
    'samurai_c_s': {(2, 0): (-6, 4), (2, 2): (8, 0), (3, 0): (4, 2), (3, 1): (6, 0), (8, 0): (3, 0),
                    **{(1, i): (-9 if i in (2, 5) else -6, 1) for i in range(6)}}}
# (đường cắt đầu ở cổ áo dưới cằm, eo, ngực) trên khung đứng đã cắt bbox, đo bằng mắt trên lưới hàng 10 điểm (13/12)
STAB = {'pirate_c_s': (126, 150, 128), 'ninja_c_s': (112, 140, 120), 'samurai_c_s': (116, 140, 118), 'robot_6c': (120, 150, 128), 'dragon_3': (120, 150, 128)}
# bộ vẽ bằng tplgrid.py (22/12): mọi khung đã theo dáng gốc, giữ nguyên đầu Codex; lưới không có 0.1, posesheet dựng từ 0.0
TPLGRID = {'robot_6c', 'dragon_3'}

def edge_dark(im):
    """điểm mép nửa trong suốt sau tách nền = viền tối pha nền: lấy đúng màu viền, bỏ ánh nền (quầng tím / xanh lá)."""
    px = im.load(); W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if 0 < a < 255: px[x, y] = DARK + (a,)
    return im
def despill(im, bg):
    """ánh nền lọt vào điểm đặc (khe giữa tay, khăn, mép): nền xanh lá -> bớt G về mức R/B; nền hồng -> bớt R, B về mức G."""
    px = im.load(); W, H = im.size; green = bg == (0, 255, 0)
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if not a: continue
            if green:
                if g > 1.2 * max(r, b) + 4: px[x, y] = (r, max(r, b), b, a)
            elif r > 1.3 * g + 6 and b > 1.3 * g + 6 and 0.6 < r / b < 1.67: px[x, y] = (g, g, g, a)
    return im


key, nid = sys.argv[1], int(sys.argv[2])
pick = {int(a.split('=')[0]): int(a.split('=')[1]) for a in sys.argv[3:]}
sheet, bg = TPL[key]; m = meta(sheet); src = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, COLS = L['CW'], L['CH'], L['COLS']
frames = []
for g, fis in enumerate(L['grids']):
    im = keybg(Image.open(f'ai/{key}/pose/g{g}/codex_{pick.get(g, 1)}.png'), bg, 60, 150); im = edge_dark(despill(im, bg))
    assert im.size == (COLS * CW, 2 * CH), im.size
    ref = components_keep(im.crop((0, 0, CW, CH))); rb = ref.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    f = (L['refH'] / 2) / (rb[3] - rb[1])
    for j, fi in enumerate(fis):
        c = j + 1; x0, y0 = (c % COLS) * CW, (c // COLS) * CH
        cell = components_keep(im.crop((x0, y0, x0 + CW, y0 + CH)))
        bb = cell.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
        fr = cell.crop(bb); fr = fr.resize((max(1, round(fr.width * f)), max(1, round(fr.height * f))), Image.LANCZOS)
        fr = outer_ring(crisp(fr), col=DARK); fr = fr.crop(fr.getbbox())
        tf = frame_img(src, m['frames'][fi]); tcx, tby = lower_cx(tf); ncx, nby = lower_cx(fr)
        frames.append((fi, fr, round(tcx - ncx), round(tby - nby)))
    print(f'g{g} scale {f:.3f}')
frames.sort(key=lambda t: t[0])
if key in STAB:
    chin, waist, chest = STAB[key]; A = m['acts']; byfi = {t[0]: i for i, t in enumerate(frames)}
    fi0, dx0, dy0 = A[0][0]; _, f0, x0, y0 = frames[byfi[fi0]]
    tk = dict(tint=is_cyan, tail=10) if key == 'pirate_c_s' else {}; h, hoff = head_template(f0, chin, **tk)
    for a, steps in enumerate(A):
        if a in (5, 7, 8, 9) or key in TPLGRID: continue  # quay lưng, mặt nhăn, lướt (1 khung, dò đầu sai): giữ
        for s_, (fi, dx, dy) in enumerate(steps):
            if fi == fi0 or (a == 0 and s_ == 1) or (a, s_) in KEEP_HEAD or (a, s_) in KEEP_OWN.get(key, ()): continue
            j = byfi[fi]; _, fr, xs, ys = frames[j]
            r = head_fix(fr, h, hoff, **tk, **HEAD_OPT.get(key, {}).get((a, s_), {}))
            if r is None: print(f'  act {a}.{s_} giữ đầu cũ (không khớp)'); continue
            nf, ox, oy, v, hb = r; xs, ys = xs + ox, ys + oy
            if (a, s_) in LEAN:
                nf, lx, ly = lean(nf, hb[1] + hb[3] + (waist - chin), LEAN[a, s_]); xs, ys = xs + lx, ys + ly
            frames[j] = (fi, nf, xs, ys); print(f'  act {a}.{s_} đầu mẫu, lệch {v:.0f}' + (f', đổ {LEAN[a, s_]}°' if (a, s_) in LEAN else ''))
    fi1, dx1, dy1 = A[0][1]; up = 3
    nf1 = (fi1, breathe(f0, waist, chest, up), dx0 + x0 - dx1, dy0 + y0 - up - dy1)
    if fi1 in byfi: frames[byfi[fi1]] = nf1
    else: frames.append(nf1); frames.sort(key=lambda t: t[0])
byfi = {t[0]: i for i, t in enumerate(frames)}
for (a, s_), (nx, ny) in NUDGE.get(key, {}).items():
    fi = m['acts'][a][s_][0]; j = byfi[fi]; f_, fr, x0, y0 = frames[j]; frames[j] = (f_, fr, x0 + nx, y0 + ny)
if key == 'pirate_c_s': frames = [(fi, recolour(fr), x0, y0) for fi, fr, x0, y0 in frames]
def canvas(a, s_):
    fi, dx, dy = m['acts'][a][s_]; _, fr, x0, y0 = frames[byfi[fi]]; t = Image.new('RGBA', (500, 500)); t.alpha_composite(fr, (dx + x0 + OFF, dy + y0 + OFF)); return t
def store(a, s_, t):
    fi, dx, dy = m['acts'][a][s_]; bb = t.getbbox(); frames[byfi[fi]] = (fi, t.crop(bb), bb[0] - OFF - dx, bb[1] - OFF - dy)
touch(key, canvas, store)
W = 2048; x = y = rowh = 0; rects = []
for fi, fr, x0, y0 in frames:
    if x + fr.width > W: x = 0; y += rowh + 2; rowh = 0
    rects.append((x, y, fr.width, fr.height)); x += fr.width + 2; rowh = max(rowh, fr.height)
out = Image.new('RGBA', (W, y + rowh))
for (fi, fr, x0, y0), r in zip(frames, rects): out.alpha_composite(fr, r[:2])
nm = dict(m); nm['sheet'] = nid; nm['w'], nm['h'] = out.size; nm['frames'] = rects
sh = {fi: (x0, y0) for fi, fr, x0, y0 in frames}
nm['acts'] = [[(fi, dx + sh[fi][0], dy + sh[fi][1]) for fi, dx, dy in steps] for steps in m['acts']]
os.makedirs(f'ai/{key}/pose/out', exist_ok=True)
out.save(f'ai/{key}/pose/out/{nid}.png'); write_meta(nm, f'ai/{key}/pose/out/{nid + 99}.meta.bytes')
print(key, nid, out.size)
