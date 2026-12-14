"""posesheet.py <key> <new_id> [grid=run ...]: cắt dáng riêng (pose.py) -> ai/<key>/pose/out/<id>.png + .meta.bytes
Cỡ: cả lưới theo hình mẫu ô 1 (cao = refH/2 ở cỡ tấm). Chỗ đặt: chân + tâm thân dưới khớp khung gốc cùng số (giữ quỹ đạo nhảy/thở)."""
import sys, json, os
from PIL import Image
from cmeta import *
from post import TPL, key as keybg
from sheet import components_keep, lower_cx
from crisp import crisp, outer_ring
from stab import DARK, head_template, head_fix, breathe, lean
LEAN = {(2, 1): 10, (2, 2): 7}  # dáng chém đổ người về trước (độ), thay cho vặn người Codex vẽ yếu
# khung giữ đầu Codex vẽ (đầu quay trái, đầu mẫu khung đứng không khớp): 2.0 vung kiếm vẽ lại bằng redo_pose.py tpl
KEEP_HEAD = {(2, 0)}
# riêng từng bộ: khung vẽ lại bằng tpl đã có dáng chém của gốc (người đổ, đầu cúi): giữ đầu Codex, không LEAN
KEEP_OWN = {'samurai_c_s': {(2, 2)}}
# dời khung (điểm tấm) cho nắm tay vào đúng khe cán vũ khí (đo bằng mắt trên lưới 10 điểm, khe cán 2.0 = (90.5, 57.5))
NUDGE = {'pirate_c_s': {(2, 0): (-14, -4)}, 'ninja_c_s': {(2, 0): (0, 5)}, 'samurai_c_s': {(2, 0): (-6, 4)}}
# (đường cắt đầu ở cổ áo dưới cằm, eo, ngực) trên khung đứng đã cắt bbox, đo bằng mắt trên lưới hàng 10 điểm (13/12)
STAB = {'pirate_c_s': (126, 150, 128), 'ninja_c_s': (112, 140, 120), 'samurai_c_s': (116, 140, 118)}

def edge_dark(im):
    """điểm mép nửa trong suốt sau tách nền = viền tối pha nền: lấy đúng màu viền, bỏ ánh nền (quầng tím / xanh lá)."""
    px = im.load(); W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if 0 < a < 255: px[x, y] = DARK + (a,)
    return im
key, nid = sys.argv[1], int(sys.argv[2])
pick = {int(a.split('=')[0]): int(a.split('=')[1]) for a in sys.argv[3:]}
sheet, bg = TPL[key]; m = meta(sheet); src = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, COLS = L['CW'], L['CH'], L['COLS']
frames = []
for g, fis in enumerate(L['grids']):
    im = keybg(Image.open(f'ai/{key}/pose/g{g}/codex_{pick.get(g, 1)}.png'), bg, 60, 150); im = edge_dark(im)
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
    h, hoff = head_template(f0, chin)
    for a, steps in enumerate(A):
        if a in (5, 7, 8, 9): continue  # quay lưng, mặt nhăn, lướt (1 khung, dò đầu sai): giữ
        for s_, (fi, dx, dy) in enumerate(steps):
            if fi == fi0 or (a == 0 and s_ == 1) or (a, s_) in KEEP_HEAD or (a, s_) in KEEP_OWN.get(key, ()): continue
            j = byfi[fi]; _, fr, xs, ys = frames[j]
            r = head_fix(fr, h, hoff, rect=a in (0, 1, 6, 9))
            if r is None: print(f'  act {a}.{s_} giữ đầu cũ (không khớp)'); continue
            nf, ox, oy, v, hb = r; xs, ys = xs + ox, ys + oy
            if (a, s_) in LEAN:
                nf, lx, ly = lean(nf, hb[1] + hb[3] + (waist - chin), LEAN[a, s_]); xs, ys = xs + lx, ys + ly
            frames[j] = (fi, nf, xs, ys); print(f'  act {a}.{s_} đầu mẫu, lệch {v:.0f}' + (f', đổ {LEAN[a, s_]}°' if (a, s_) in LEAN else ''))
    fi1, dx1, dy1 = A[0][1]; up = 3
    frames[byfi[fi1]] = (fi1, breathe(f0, waist, chest, up), dx0 + x0 - dx1, dy0 + y0 - up - dy1)
byfi = {t[0]: i for i, t in enumerate(frames)}
for (a, s_), (nx, ny) in NUDGE.get(key, {}).items():
    fi = m['acts'][a][s_][0]; j = byfi[fi]; f_, fr, x0, y0 = frames[j]; frames[j] = (f_, fr, x0 + nx, y0 + ny)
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
