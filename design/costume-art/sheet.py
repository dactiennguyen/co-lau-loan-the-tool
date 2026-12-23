"""sheet.py <key> <new_sheet_id> [grid=run ...]: cắt 27 khung từ lưới Codex -> ai/<key>/sheet/out/<id>.png + <id+99>.meta.bytes
grid=run chọn lượt Codex cho từng lưới (mặc định 1), ví dụ 2=3 dùng g2/codex_3.png."""
import sys, json, os
from collections import deque
from PIL import Image
from cmeta import *
from post import TPL, key as keybg

def components_keep(im, frac=0.03):
    """bỏ đốm: giữ các mảng có diện tích >= frac * mảng lớn nhất"""
    w, h = im.size; a = im.getchannel('A').load(); lab = [0] * (w * h); comps = []
    for y in range(h):
        for x in range(w):
            i = y * w + x
            if lab[i] or a[x, y] <= 30: continue
            q = deque([i]); lab[i] = len(comps) + 1; px = []
            while q:
                j = q.popleft(); px.append(j); jx, jy = j % w, j // w
                for nx, ny in ((jx + 1, jy), (jx - 1, jy), (jx, jy + 1), (jx, jy - 1)):
                    if 0 <= nx < w and 0 <= ny < h:
                        k = ny * w + nx
                        if not lab[k] and a[nx, ny] > 30: lab[k] = lab[i]; q.append(k)
            comps.append(px)
    big = max(len(c) for c in comps); keep = set()
    for ci, c in enumerate(comps):
        if len(c) >= frac * big: keep.add(ci + 1)
    o = im.copy(); op = o.load()
    for y in range(h):
        for x in range(w):
            l = lab[y * w + x]
            if a[x, y] and l not in keep: op[x, y] = (0, 0, 0, 0)
    return o

def lower_cx(im, part=0.35):
    bb = im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    y0 = bb[3] - int((bb[3] - bb[1]) * part); a = im.getchannel('A').load(); sx = n = 0
    for y in range(y0, bb[3]):
        for x in range(bb[0], bb[2]):
            if a[x, y] > 60: sx += x; n += 1
    return sx / n, bb[3]

def build(key, new_id, pick):
    sheet, bg = TPL[key]; m = meta(sheet); src = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    L = json.load(open(f'ai/{key}/sheet/layout.json')); S = L['S']; CW, CH = L['CW'], L['CH']
    grids = {}; frames = []
    for c in L['cells']:
        g = c['grid']
        if g not in grids:
            run = pick.get(g, 1); grids[g] = keybg(Image.open(f'ai/{key}/sheet/g{g}/codex_{run}.png'), bg)
            assert grids[g].size == (3 * CW, 2 * CH), grids[g].size
        j = L['cells'].index(c) - [x['grid'] for x in L['cells']].index(g)
        cx0, cy0 = (j % 3) * CW, (j // 3) * CH
        cell = components_keep(grids[g].crop((cx0, cy0, cx0 + CW, cy0 + CH)))
        # cell-local -> toạ độ khung gốc: (x - (ox - cx0)) / S
        sm = cell.resize((round(CW / S), round(CH / S)), Image.LANCZOS)
        offx, offy = (c['ox'] - cx0) / S, (c['oy'] - cy0) / S
        tf = frame_img(src, m['frames'][c['frame']])
        tcx, tby = lower_cx(tf); ncx, nby = lower_cx(sm)
        sx = max(-12, min(12, (tcx + offx) - ncx)); sy = max(-12, min(12, (tby + offy) - nby))
        # khung mới ở toạ độ khung gốc: điểm (0,0) của khung gốc = (offx - sx, offy - sy) trên sm
        bb = sm.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
        fr = sm.crop(bb)
        x0 = round(bb[0] - offx + sx); y0 = round(bb[1] - offy + sy)
        frames.append((c['frame'], fr, x0, y0))
    frames.sort(key=lambda t: t[0])
    # khung Codex vẽ to/nhỏ lệch: co về tỉ lệ cao trung vị (so với khung gốc), giữ chân đúng chỗ
    th = {i: frame_img(src, m['frames'][i]).getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox() for i in range(len(m['frames']))}
    ratio = {fi: fr.height / (th[fi][3] - th[fi][1]) for fi, fr, x0, y0 in frames}
    med = sorted(ratio.values())[len(ratio) // 2]
    fixed = []
    for fi, fr, x0, y0 in frames:
        r = ratio[fi] / med
        if abs(r - 1) > 0.07:
            k = 1 / r; nw, nh = round(fr.width * k), round(fr.height * k)
            cx = x0 + fr.width / 2; by = y0 + fr.height
            fr = fr.resize((nw, nh), Image.LANCZOS); x0 = round(cx - nw / 2); y0 = round(by - nh)
            print('  co khung', fi, f'{r:.2f}')
        fixed.append((fi, fr, x0, y0))
    frames = fixed
    # xếp kệ vào tấm rộng 2048
    W = 2048; x = y = rowh = 0; rects = []
    for fi, fr, x0, y0 in frames:
        if x + fr.width > W: x = 0; y += rowh + 2; rowh = 0
        rects.append((x, y, fr.width, fr.height)); x += fr.width + 2; rowh = max(rowh, fr.height)
    H = y + rowh; out = Image.new('RGBA', (W, H))
    for (fi, fr, x0, y0), r in zip(frames, rects): out.alpha_composite(fr, r[:2])
    nm = dict(m); nm['sheet'] = new_id; nm['w'], nm['h'] = W, H; nm['frames'] = rects
    sh = {fi: (x0, y0) for fi, fr, x0, y0 in frames}
    nm['acts'] = [[(f, dx + sh[f][0], dy + sh[f][1]) for f, dx, dy in steps] for steps in m['acts']]
    os.makedirs(f'ai/{key}/sheet/out', exist_ok=True)
    out.save(f'ai/{key}/sheet/out/{new_id}.png'); write_meta(nm, f'ai/{key}/sheet/out/{new_id + 99}.meta.bytes')
    print(key, new_id, out.size)

if __name__ == '__main__':
    pick = {int(a.split('=')[0]): int(a.split('=')[1]) for a in sys.argv[3:]}
    build(sys.argv[1], int(sys.argv[2]), pick)
