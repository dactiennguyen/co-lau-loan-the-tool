"""Cắt lưới Codex của một lớp (nón / áo), sinh khung còn lại bằng phép biến đổi của views.py, đóng tấm + .meta v3.

  /opt/homebrew/bin/python3.13 set151/build.py <bộ> <non|ao> <nam|nu> <lần> [g2=<lần> ...]      (bộ = khoá sets.SET151)
  -> <thư mục tấm của bộ>/out/<tấm mới>.png + <tấm mới + 99>.meta.bytes, <thư mục tấm>/<lớp>_<giới>/frames/<i>.png

Khung gốc: phần Codex vẽ trong ô, đưa về toạ độ khung khuôn (ô đặt khung khuôn ở px, py, tỉ lệ s), phần vẽ tràn ra ngoài
khung khuôn được giữ, (dx, dy) của mọi bước dùng khung đó dời theo. Khung sinh: cùng hình cỡ lớn, lật / xoay / co theo
cách khung khuôn j khớp với khung khuôn gốc i, rồi mới thu về cỡ game một lần (nét không bị mềm hai lần). Mỗi khung được
clean151.clean ở cỡ lớn trước khi thu (bỏ vân vụn, viền tối), sau khi áo được nắn kín thân (fit.wear) hay nón phủ viền da đầu
(fit.cover; vì vậy dựng nón trước, áo sau); trước đây là outline.darken sau khi thu nên viền nhoè 1 điểm.
Nón: phần ôm đầu giữ nguyên, phần nhô lên (mào, lông, cánh nón) kéo về phía đầu, mạnh nhất ở hướng thẳng lên, ngang
tai thì không kéo. Mức kéo tính riêng từng khung để đỉnh nón không cao hơn đỉnh nón 101 cùng bước (94300 nam, 98300 nữ)
quá HAT_TOP_PAD, nhưng không kéo tới mức lộ thêm da đầu (bóng thân 99000 phía trên tâm mặt mà nón không che) quá
SCALP_TOL điểm so với không kéo. Thử hai vùng giữ: HAT_KEEP quanh tâm mặt (kéo tới HAT_PULL_MIN), và tới đỉnh đầu +
HEAD_PAD (chỉ nén mào, tới HEAD_PULL_MIN); lấy bản đỉnh thấp hơn. Máy chỉ nén nhẹ: mào quá cao thì cho Codex vẽ gọn lại
(armfix_grid.py ... cap), vì nén mạnh làm mào bẹp. Thu đều cả nón, hay ép khít khung nón 101, đều không được: nón 151
cao và hẹp hơn nón 101 nên tóc nhỏ hơn đầu (lộ da đầu) hoặc hình bị méo.
Lưới Codex (codex_<lần>.png) không nằm trong repo: thiếu trong thư mục lưới thì lấy ở DRAFTS cùng đường dẫn (drafts chỉ
giữ một codex_*.png, lần đã duyệt: lấy tệp đó nếu không có đúng số lần).
Cần numpy, scipy: chạy bằng /opt/homebrew/bin/python3.13.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import common as K
import clean151 as CL
import fit as F
import gear_sheet as GS  # noqa: E402
from common import C, GA, S

CS, COLS = 512, 3
DRAFTS = Path('/Volumes/D/TEST/gear-art-drafts')   # ảnh Codex để ngoài repo, cùng đường dẫn dưới ai/
GRID = (1536, 1024)
MARG = 70            # lề quanh khung khuôn (điểm ảnh game) cho phần vẽ tràn
HAT_KEEP = 40        # bán kính (điểm ảnh game) quanh tâm mặt giữ nguyên: tóc và vành nón ôm đầu
HAT_PULL_MIN = 0.35  # kéo mạnh nhất: phần nhô ra ngoài HAT_KEEP còn 35% (hướng thẳng lên)
HAT_101 = {'nam': 94300, 'nu': 98300}
HAT_TOP_PAD = 10     # đỉnh nón được cao hơn đỉnh nón 101 tối đa 10 điểm: chừa chỗ cho mào (sen, lông, cánh)
HEAD_PAD = 4         # vùng giữ thứ hai: tới đỉnh đầu + 4 điểm, chỉ nén phần mào
HEAD_PULL_MIN = 0.6  # nén mào mạnh nhất khi giữ tới đỉnh đầu (mạnh hơn thì mào bẹp)
SCALP_ABOVE = 8      # đo da đầu lộ ở phần đầu cao hơn tâm mặt quá 8 điểm (bỏ tai, má)
SCALP_TOL = 12       # cho lộ thêm tối đa 12 điểm ảnh game so với lúc không kéo


def tmask(img, f, s):
    x, y, w, h = f
    a = img.crop((x, y, x + w, y + h)).getchannel('A')
    return a.resize((round(w * s), round(h * s)), Image.BILINEAR).point(lambda v: 255 if v > 60 else 0)


UNDER_ART = {'hoa_phuong'}   # áo có ngọc cùng màu bóng thân (cyan)


def keep_edge(art, steps, keys=(), src=None, body=True, gem=250, r=3, grow=8):
    """Lưới áo `mat` / `head` (armfix_grid.py): Codex chừa đúng vùng cấm màu under3 nên mép áo chỗ đó là đường cắt trơn,
    không viền: kẻ viền r điểm (màu viền của chính áo) dọc mép đó. Ngọc trùng màu bóng thân hay màu mặt (ngọc xanh của Hỏa
    Phượng trên bóng cyan, mặt xanh lam) bị key_flood ăn thành lỗ kín: lỗ kín nhỏ hơn `gem` điểm do bước under / under2
    khoét thì trả lại điểm ảnh Codex. Vệt gần màu khoá `keys` mà key_flood không với tới (kẹt giữa áo) nằm trong vùng ô vào
    `src` (grid_in) tô màu mặt / vùng cấm, nới `grow` điểm, thì tô bằng màu áo kề bên; ngọc thật của áo và ngọc vừa trả lại giữ nguyên.
    `body`: áo không có màu nào giống bóng thân (mọi bộ trừ Hỏa Phượng) thì vệt màu khoá ở đâu trong ô cũng tô, kể cả
    lỗ vừa trả lại (đó là vệt sót chứ không phải ngọc)."""
    from scipy import ndimage as nd
    a = np.array(art)
    al = a[..., 3]
    back = np.zeros(al.shape, bool)
    if 'under' in steps:
        pre = np.array(steps['under'])
        nxt = steps.get('under3', art)
        cut = (pre[..., 3] >= 128) & (np.array(nxt)[..., 3] < 128)
        lab, n = nd.label(al < 128)
        edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]])))
        for i in range(1, n + 1):
            m = lab == i
            if i not in edge and m.sum() <= gem and cut[m].mean() > .6:
                m = nd.binary_dilation(m) & (al < pre[..., 3])
                a[m] = pre[m]
                back |= m
    if keys and src is not None:
        rgb, srgb = a[..., :3].astype(int), np.array(src)[..., :3].astype(int)
        near, zone = np.zeros(al.shape, bool), np.zeros(al.shape, bool)
        for i, k in enumerate(keys):
            near |= np.abs(rgb - np.array(k)).max(axis=2) < 70
            if i:   # bóng thân (keys[0]) phủ cả thân, ngọc thật nằm trên đó: chỉ dò vùng mặt / vùng cấm
                zone |= np.abs(srgb - np.array(k)).max(axis=2) < 40
        if body:
            zone |= np.abs(rgb - np.array(keys[0])).max(axis=2) < 70
        bad = near & (a[..., 3] >= 40) & nd.binary_dilation(zone, iterations=grow) & (~back | body)
        if bad.any():
            ok = ~near & (a[..., 3] >= 128)
            if ok.any():
                _, (iy, ix) = nd.distance_transform_edt(~ok, return_indices=True)
                a[bad, :3] = a[iy[bad], ix[bad], :3]
    if 'under3' in steps:
        hole = (np.array(steps['under3'])[..., 3] >= 128) & (al < 128)
        ring = nd.binary_dilation(hole, iterations=r) & ~hole & (a[..., 3] > 0)
        solid = a[a[..., 3] >= 200][:, :3]
        if ring.any() and len(solid):
            lum = solid.astype(int) @ [299, 587, 114]
            ink = np.median(solid[lum <= np.percentile(lum, 4)], axis=0).round().astype(np.uint8)
            a[ring, :3] = ink
    return Image.fromarray(a, 'RGBA')


def cells(k, d, run):
    """-> {khung gốc: (ảnh ô đã bỏ nền, gốc khung trong ô (fx, fy), s)}"""
    f = d / f'codex_{run}.png'
    if not f.exists():
        dr = DRAFTS / d.relative_to(K.GEAR / 'ai')
        fs = sorted(dr.glob('codex_*.png'))
        f = dr / f.name if (dr / f.name).exists() or len(fs) != 1 else fs[0]   # drafts chỉ giữ lần đã duyệt
    if not f.exists():
        print('thiếu', f)
        return {}
    cx = Image.open(f).convert('RGBA')
    if cx.size != GRID:
        cx = cx.resize(GRID, Image.LANCZOS)
    gi = next((g for g in (d / 'grid_in.png', f.parent / 'grid_in.png') if g.exists()), None)
    gi = Image.open(gi).convert('RGBA').resize(GRID, Image.NEAREST) if gi else None
    out = {}
    for L in json.loads((d / 'grid_lay.json').read_text()):
        c = L['cell']
        x0, y0 = (c % COLS) * CS, (c // COLS) * CS
        art = K.key(k, cx.crop((x0, y0, x0 + CS, y0 + CS)))
        steps = {}
        for u in ('under', 'under2', 'under3'):     # lưới armfix_grid.py: bỏ bóng thân, mặt, dải đỉnh
            if u in L:
                steps[u] = art.copy()
                art = K.key_flood(art, tuple(L[u]))
        if L.get('keep_edge'):
            art = keep_edge(art, steps, [tuple(L[u]) for u in ('under', 'under2', 'under3') if u in L],
                            gi.crop((x0, y0, x0 + CS, y0 + CS)) if gi else None, k not in UNDER_ART)
        art = GA.big_parts(art)
        out[L['frame']] = (art, (L['px'] - x0, L['py'] - y0), L['s'])
    return out


GREEN_LEFT = {('a', 'nu')}       # nón Codex còn vệt màu khoá xanh lá trong tóc đuôi ngựa
SAME = {1: 0, 5: 2, 6: 3, 7: 4}     # thân 99000: khung j cùng dáng khung i (trùng 96–99 %), chỉ khác chỗ đặt


SHIN = (50, 32)     # đoạn ống chân, tính từ gót lên (điểm game): chỉ đoạn này giãn khi thân nhích mà chân đứng yên


def legs(art, heel, s, drop):
    """Giãn đoạn ống chân SHIN thêm `drop` điểm game, phần dưới (giày) dời xuống nguyên vẹn. heel: hàng gót trong ảnh."""
    y0, y1 = (round(heel - k * s) for k in SHIN)
    add = round(drop * s)
    out = Image.new('RGBA', (art.width, art.height + add))
    out.paste(art.crop((0, 0, art.width, y0)), (0, 0))
    out.paste(art.crop((0, y0, art.width, y1)).convert('RGBa').resize((art.width, y1 - y0 + add), Image.BICUBIC)
              .convert('RGBA'), (0, y0))
    out.paste(art.crop((0, y1, art.width, art.height)), (0, y1 + add))
    return out


def shared(v, g, base, got, acts):
    """Khung vẽ lại theo thân (lưới `worn`) dùng chung cho khung thân cùng dáng: cùng hình, dời theo thân. Mỗi nửa vòng
    chạy một bản vẽ riêng thì huy hiệu, vạt áo chớp đổi. Bước thở lúc đứng: thân nhích lên mà bàn chân đứng yên (`legs`)."""
    if not base.name.split('_')[-2].startswith('ao'):
        return set()
    worn = {L['frame'] for d in base.glob('g*') for L in json.loads((d / 'grid_lay.json').read_text())
            if L.get('worn') and L['frame'] in got}
    at = {}
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            at.setdefault(j, (a, st, dx, dy))
    for j, i in SAME.items():
        if i in worn and i in got:
            art, (ox, oy), s = got[i]
            (ai, si, xi, yi), (aj, sj, xj, yj) = at[i], at[j]
            mx, my = F.shift((ai, si), (aj, sj))
            foot = [int(F.alpha(99000, *p).any(1).nonzero()[0][-1]) + 1 for p in ((ai, si), (aj, sj))]
            drop = foot[1] - foot[0] - my
            if drop > 1:
                art = legs(art, oy + (foot[0] - C.M - yi) * s, s, drop)
            got[j] = (art, (ox + s * (xj - xi - mx), oy + s * (yj - yi - my)), s)
            worn.add(j)
    return worn


def place(art, origin, s, size):
    """Hình cỡ lớn có gốc khung ở origin -> (ảnh khung cỡ game đã cắt sát, dời x, dời y)."""
    w, h = size
    ox, oy = round(MARG * s - origin[0]), round(MARG * s - origin[1])
    tmp = Image.new('RGBA', (round((w + 2 * MARG) * s), round((h + 2 * MARG) * s)))
    tmp.paste(art, (ox, oy))
    small = tmp.resize((w + 2 * MARG, h + 2 * MARG), Image.LANCZOS)
    a = small.getchannel('A').point(lambda v: 0 if v < 20 else v)
    small.putalpha(a)
    bb = small.getbbox()
    if bb is None:
        return Image.new('RGBA', (1, 1)), 0, 0
    return small.crop(bb), bb[0] - MARG, bb[1] - MARG


def derive(art, origin, s, fi, fj, img, flip, ang):
    """Hình của khung gốc i -> hình cỡ lớn của khung j + gốc khung j trong ảnh đó."""
    ti = Image.new('L', art.size)
    ti.paste(tmask(img, fi, s), (round(origin[0]), round(origin[1])))
    if flip:
        art, ti = art.transpose(Image.FLIP_LEFT_RIGHT), ti.transpose(Image.FLIP_LEFT_RIGHT)
    if ang:
        art = art.rotate(ang, expand=True, resample=Image.BICUBIC)
        ti = ti.rotate(ang, expand=True, resample=Image.BILINEAR)
    bx0, by0, bx1, by1 = ti.point(lambda v: 255 if v > 127 else 0).getbbox()
    mj = tmask(img, fj, s)
    jx0, jy0, jx1, jy1 = mj.getbbox()
    sx, sy = (jx1 - jx0) / (bx1 - bx0), (jy1 - jy0) / (by1 - by0)
    art = art.resize((max(1, round(art.width * sx)), max(1, round(art.height * sy))), Image.LANCZOS)
    return art, (bx0 * sx - jx0, by0 * sy - jy0)


def pull_top(img, p, keep, k):
    """Kéo phần ảnh ở trên tâm p, xa hơn keep, về phía p: khoảng cách ngoài keep nhân k khi thẳng lên, 1 khi ngang."""
    a = np.asarray(img.convert('RGBA'), dtype=np.float32)
    a[..., :3] *= a[..., 3:4] / 255         # pha màu theo độ trong để mép không viền đen
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    dx, dy = xx - p[0], yy - p[1]
    d = np.hypot(dx, dy)
    up = np.clip(-dy / np.maximum(d, 1e-3), 0, 1)
    kk = 1 - (1 - k) * up
    src = np.where(d > keep, keep + (d - keep) / kk, d) / np.maximum(d, 1e-3)
    sx, sy = p[0] + dx * src, p[1] + dy * src
    x0, y0 = np.floor(sx).astype(int), np.floor(sy).astype(int)
    fx, fy = (sx - x0)[..., None], (sy - y0)[..., None]

    def at(x, y):
        ok = (x >= 0) & (x < w) & (y >= 0) & (y < h)
        return np.where(ok[..., None], a[np.clip(y, 0, h - 1), np.clip(x, 0, w - 1)], 0)
    o = (at(x0, y0) * (1 - fx) * (1 - fy) + at(x0 + 1, y0) * fx * (1 - fy)
         + at(x0, y0 + 1) * (1 - fx) * fy + at(x0 + 1, y0 + 1) * fx * fy)
    al = o[..., 3:4]
    o[..., :3] = np.where(al > 0, o[..., :3] * 255 / np.maximum(al, 1e-3), 0)
    return Image.fromarray(np.clip(o, 0, 255).astype(np.uint8), 'RGBA')


def face_pivots(acts, g):
    """-> {khung: tâm mặt trong toạ độ khung đó}, lấy ở bước đầu tiên dùng khung (mặt cùng bố cục động tác với nón)."""
    ff, fa, _, _ = C.meta(K.BODY[g][1])
    out = {}
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            if j in out or a >= len(fa) or st >= len(fa[a]):
                continue
            fi, fx, fy = fa[a][st]
            w, h = ff[fi][2], ff[fi][3]
            if w:
                out[j] = (fx + w / 2 - dx, fy + h / 2 - dy)
    # khung không thấy mặt (quay lưng): tâm đầu = đỉnh thân 99000 + khoảng đỉnh đầu → tâm mặt đo ở bước đứng
    def body_top(a, st):
        bb = C.compose([99000], a, st).getbbox()
        return (bb[0] + bb[2]) / 2 - C.M, bb[1] - C.M
    j0, dx0, dy0 = acts[0][0]
    if j0 in out:
        _, t0 = body_top(0, 0)
        drop = out[j0][1] + dy0 - t0
        for a, steps in enumerate(acts):
            for st, (j, dx, dy) in enumerate(steps):
                if j not in out:
                    hx, ht = body_top(a, st)
                    out[j] = (hx - dx, ht + drop - dy)
    return out


def hat_caps(acts, g):
    """-> {khung: y cao nhất cho đỉnh nón (đỉnh nón 101 − HAT_TOP_PAD) trong toạ độ khung đó}, ở bước đầu tiên dùng khung."""
    hf, ha, _, _ = C.meta(HAT_101[g])
    out = {}
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            if j in out or a >= len(ha) or st >= len(ha[a]):
                continue
            fi, _, hy = ha[a][st]
            if hf[fi][2]:
                out[j] = hy - dy - HAT_TOP_PAD
    return out


def body_big(acts, j, big, origin, s):
    """Bóng thân 99000 (gồm đầu) ở bước đầu tiên dùng khung j, đặt vào toạ độ ảnh cỡ lớn big -> ảnh L."""
    for a, steps in enumerate(acts):
        for st, (jj, dx, dy) in enumerate(steps):
            if jj == j:
                b = C.compose([99000], a, st).getchannel('A').point(lambda t: 255 if t > 110 else 0)
                b = b.resize((round(b.width * s), round(b.height * s)), Image.NEAREST)
                out = Image.new('L', big.size)
                out.paste(b, (round(origin[0] - (C.M + dx) * s), round(origin[1] - (C.M + dy) * s)))
                return out
    return None


def scalp(big, body, y_max):
    """Số điểm thân (đầu) phía trên y_max mà nón không che."""
    h = np.asarray(big.getchannel('A')) > 100
    b = np.asarray(body) > 0
    b[int(max(0, y_max)):] = False
    return int((b & ~h).sum())


def head_top(body, x, half):
    """Đỉnh đầu (y nhỏ nhất của bóng thân) trong dải cột x ± half, hay None."""
    b = np.asarray(body) > 0
    b = b[:, max(0, int(x - half)):int(x + half)]
    ys = np.where(b.any(1))[0]
    return int(ys[0]) if len(ys) else None


def hat_pull(big, origin, s, pv, cap, body):
    """Mức kéo của khung nón: đủ để đỉnh xuống bằng y = cap (hat_caps, toạ độ khung), nhưng không kéo tới mức
    lộ thêm da đầu so với không kéo (quá SCALP_TOL điểm game). Thử hai vùng giữ nguyên: HAT_KEEP quanh tâm mặt, và
    cả phần nón ôm tới đỉnh đầu (+ HEAD_PAD) để chỉ nén mào; lấy bản có đỉnh thấp hơn.
    -> (ảnh đã kéo, mức kéo, bán kính giữ theo điểm game)"""
    p = (origin[0] + pv[0] * s, origin[1] + pv[1] * s)

    def top(im):
        return im.getchannel('A').point(lambda t: 255 if t > 20 else 0).getbbox()[1]

    now, want = p[1] - top(big), (pv[1] - cap) * s
    if now <= HAT_KEEP * s or want >= now:
        return big, 1.0, HAT_KEEP
    if body is None:
        keep = HAT_KEEP * s
        k = max(HAT_PULL_MIN, (want - keep) / (now - keep))
        return pull_top(big, p, keep, k), k, HAT_KEEP
    ymax = p[1] - SCALP_ABOVE * s
    base = scalp(big, body, ymax)
    tol = SCALP_TOL * s * s

    def fit(keep, kmin=HAT_PULL_MIN):
        if now <= keep:
            return big, 1.0
        k = max(kmin, (want - keep) / (now - keep))
        out = pull_top(big, p, keep, k)
        if scalp(out, body, ymax) <= base + tol:
            return out, k
        lo, hi, best = k, 1.0, big
        for _ in range(6):              # mức kéo nhỏ nhất (kéo mạnh nhất) chưa lộ da đầu
            mid = (lo + hi) / 2
            o = pull_top(big, p, keep, mid)
            if scalp(o, body, ymax) <= base + tol:
                hi, best = mid, o
            else:
                lo = mid
        return best, hi

    res = [fit(HAT_KEEP * s) + (HAT_KEEP,)]
    ht = head_top(body, p[0], 30 * s)
    if ht is not None and p[1] - ht + HEAD_PAD * s > HAT_KEEP * s:
        r = (p[1] - ht) / s + HEAD_PAD
        res.append(fit(r * s, HEAD_PULL_MIN) + (r,))
    return max(res, key=lambda r: top(r[0]))   # top = y nhỏ nhất: lớn hơn là đỉnh thấp hơn


def main(v, layer, g, run, over):
    C.EXTRA.append(S.out_dir(v))        # áo ướm theo nón vừa dựng của bộ, không phải nón đang cài trong game
    tpl, new = K.tpl(v, layer, g), K.new_id(v, layer, g)
    frames, acts, img, kind = C.meta(tpl)
    views = json.loads((K.VIEWS / f'{tpl}.json').read_text())['map']
    base = S.sheet_dir(v, layer, g)
    got = {}
    for d in sorted(base.glob('g*')):
        got.update(cells(v, d, over.get(d.name, run)))
    own = shared(v, g, base, got, acts)
    piv = face_pivots(acts, g) if layer == 'non' else {}
    caps = hat_caps(acts, g) if layer == 'non' else {}
    first = {}
    for a, steps in enumerate(acts):
        for st, (j, dx, dy) in enumerate(steps):
            first.setdefault(j, (a, st, dx, dy))
    fd = base / 'frames'
    fd.mkdir(exist_ok=True)
    res = {}
    for j, f in enumerate(frames):
        if not f[2]:
            continue
        i, flip, ang, _ = views[str(j)]
        if j in own:                # khung vẽ lại theo thân có hình riêng, không suy từ khung khác
            i, flip, ang = j, 0, 0
        if i not in got:
            continue
        art, origin, s = got[i]
        if i != j:
            art, origin = derive(art, origin, s, frames[i], f, img, flip, ang)
        pad = 8                     # chừa chỗ cho viền và làm mềm mép
        big = Image.new('RGBA', (art.width + 2 * pad, art.height + 2 * pad))
        big.alpha_composite(art.convert('RGBA'), (pad, pad))
        origin = (origin[0] + pad, origin[1] + pad)
        if j in piv and j in caps:  # nón: kéo phần nhô lên về phía đầu
            big, kk, kp = hat_pull(big, origin, s, piv[j], caps[j], body_big(acts, j, big, origin, s))
            print(f'  khung {j}: kéo {kk:.2f}, giữ {kp:.0f} điểm quanh tâm mặt')
        if layer == 'ao':           # áo hụt thân vài điểm: giãn ra cho kín ống tay, găng, giày
            a, st, dx, dy = first[j]
            big, origin = F.wear(v, g, big, origin, s, (a, st), dx, dy)
        else:                       # nón: phủ viền da đầu lộ sau gáy, đỉnh đầu
            a, st, dx, dy = first[j]
            if (v, g) in GREEN_LEFT:
                big = F.dekey(big)
            im, ox, oy = place(big, origin, s, (f[2], f[3]))
            hat = C.compose([99000], a, st).point(lambda t: 0)
            hat.paste(im, (C.M + dx + ox, C.M + dy + oy), im)
            big, origin = F.cover(big, origin, s, F.rim(g, a, st, np.asarray(hat.getchannel('A')) > 110), dx, dy, F.RIM)
        art = CL.clean(big, s, **CL.SHEET)
        im, ox, oy = place(art, origin, s, (f[2], f[3]))
        im.save(fd / f'{j}.png')
        res[j] = (im, ox, oy)
    ims = [res[i][0] if i in res else Image.new('RGBA', (0, 0)) for i in range(len(frames))]
    pos, h = GS.pack([im.size for im in ims])
    sheet = Image.new('RGBA', (1024, h))
    nf = []
    for im, (x, y) in zip(ims, pos):
        if im.width:
            sheet.alpha_composite(im, (x, y))
        nf.append((x, y, im.width, im.height))
    nacts = [[(fi, dx + res[fi][1], dy + res[fi][2]) if fi in res else (fi, dx, dy) for fi, dx, dy in steps] for steps in acts]
    out = S.out_dir(v)
    out.mkdir(parents=True, exist_ok=True)
    sheet.save(out / f'{new}.png')
    GS.write_meta(out / f'{new + 99}.meta.bytes', new, sheet.size, 0, nf, nacts)
    print(out / f'{new}.png', sheet.size, len(res), '/', sum(1 for f in frames if f[2]), 'khung')


if __name__ == '__main__':
    a = sys.argv[1:]
    over = dict(x.split('=') for x in a[4:])
    main(a[0], a[1], a[2], a[3], over)
