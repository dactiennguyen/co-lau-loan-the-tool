"""Độ khớp của áo 151 với thân: đo phần thân 99000 lộ ra ngoài áo, và phủ kín vệt lộ mỏng khi dựng tấm.

  /opt/homebrew/bin/python3.13 set151/fit.py [<bộ> <nam|nu>]      -> mỗi khung: điểm lộ, chỗ lộ sâu nhất (điểm game)

Áo 151 kín cả tay, chân, giày: dưới cằm chỉ được lộ cổ. Game vẽ thân → mặt → nón → áo, nên áo lệch thân một chút là viền
da trần hiện ra cạnh ống tay, găng, giày. Khi dựng (build.py): áo qua `wear` = `stretch` nắn hình giãn theo mép thân +
`plug` lấp khe bằng vải tối của bộ; nón qua `cover` kéo màu tóc ra phủ viền da đầu. Lộ sâu hơn REACH điểm là tay / chân áo
sai dáng, phải vẽ lại (armfix_grid.py ... worn).
Cần numpy, scipy."""
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd

import common as K
from common import C, S

RIM = 8         # viền da đầu lộ: cách mép ngoài đầu tối đa 8 điểm (tóc màu đều nên phủ sâu hơn áo được)
FACE_GAP = 16   # ... và cách mắt mũi ít nhất 16 điểm
ARM_UP = {(2, 1), (2, 2)}   # bước chém giơ tay ngang gáy: chỉ phủ phần trên tầm mắt, dưới đó là tay
FIST_UP = {(6, 0)}       # nắm tay giơ trước cổ: dưới cằm là ngón tay, không phải cổ
NAPE = 14       # chém: từ mép gáy vào 14 điểm đã là gốc tay
CHIN = 7        # nắn áo: sát mặt 7 điểm vẫn là cổ, gáy; kéo áo lên đó thì vai áo nhọn lên cằm
SKIN_GAP = 2    # đo và lấp khe: chỉ chừa 2 điểm sát mặt
NECK = 9        # dưới cằm bao nhiêu điểm vẫn là cổ
EDGE = 2.4      # `cover`: bề dày viền cũ của nón (điểm game) bị thay màu khi nón nới ra
DEEP = 18       # lấp khe: sâu tối đa 18 điểm (bàn tay áo vẽ ngắn hơn tay thân)
ARM = 22        # vùng đầu thật chứa được vòng tròn bán kính 22 điểm; phần mảnh hơn là tay giơ cạnh đầu
REACH = 7       # nắn áo theo thân: chỗ lộ sâu tối đa 7 điểm
OVER = 0.4      # ... và trùm quá mép thân 0,4 điểm
SOFT = 3.0      # ... độ mượt của phép nắn (điểm game)
CALM = 8        # ... phần áo cách chỗ lộ hơn 8 điểm giữ nguyên
ROUNDS = 5
# vải tối của từng bộ (găng, quần), để lấp khe
CLOTH = {'a': (19, 36, 78), 'hoa_phuong': (112, 14, 22), 'da_lien': (62, 28, 86), 'lac_hong': (74, 38, 14),
         'nhat_nguyet': (44, 38, 46), 'au_co': (100, 18, 44)}
NO_BLUE = {'lac_hong', 'nhat_nguyet', 'au_co'}      # bộ không có màu lam: màu lam trong áo là vệt màu khoá vùng mặt
SKIN_L = 215    # độ sáng da của thân 99000, ứng với màu vải nguyên
HEAD_H = 77     # thân 99000 quay lưng (không có mặt để đo): từ đỉnh đầu tới chân gáy dưới tóc


def alpha(n, a, st, t=60):
    return np.asarray(C.compose([n], a, st).getchannel('A')) > t


def skin(v, g, a, st, chin=SKIN_GAP):
    """Phần thân áo phải che ở bước (a, st): thân 99000 trừ đầu, cổ, mặt và nón của bộ. Ảnh bool cỡ C.compose."""
    from armfix_grid import head_mask
    b = alpha(99000, a, st)
    hat = alpha(S.SET151[v]['new'][0 if g == 'nam' else 2], a, st)
    m = head_mask(g, a, st)
    if m is None:       # quay lưng: đầu là HEAD_H điểm trên cùng, cổ là dải giữa hẹp dưới nó
        ys = np.where(b.any(1))[0]
        head = np.zeros_like(b)
        head[:ys[0] + HEAD_H] = True
        head &= b
        mid = np.where(b[ys[0]:ys[0] + 40].any(0))[0].mean()
    else:
        head = np.asarray(m) > 0
        mid = None
    if m is None or (a, st) in ARM_UP:      # tay giơ ngang đầu dính vào vùng đầu: tay cũng phải có áo
        k = ARM
        yy, xx = np.ogrid[-k:k + 1, -k:k + 1]
        core = nd.binary_opening(np.pad(head, k + 1), structure=xx * xx + yy * yy <= k * k)[k + 1:-k - 1, k + 1:-k - 1]
        if m is not None:                   # phía mặt (bên trái) giữ nguyên má, cằm
            core[:, :np.where(alpha(K.BODY[g][1], a, st).any(0))[0].max()] = True
        else:                               # giữa hai mép đầu là gáy dưới tóc, không phải tay
            xs = np.where(core.any(0))[0]
            core[:, xs.min() + 4:xs.max() - 3] = True
        head = head & core
    low = np.where(head.any(1))[0][-1]
    xs = np.where(head[max(0, low - 6):low + 1].any(0))[0]
    cx = mid if mid is not None else xs.mean()
    neck = np.zeros_like(b)
    neck[max(0, low - 8):low + NECK + 1, max(0, int(cx - 14)):int(cx + 15)] = True
    if (a, st) in FIST_UP:
        neck[:] = False
    if m is None:       # quay lưng: chỉ nới xuống gáy, không nới ngang sang bàn tay giơ cạnh đầu
        near = nd.binary_dilation(head, structure=np.ones((7, 1)))
    else:
        near = nd.binary_dilation(head, iterations=CHIN)
        if chin < CHIN:         # thêm dải da sát đầu nếu liền tay, vai (trong 3 điểm); viền má, cằm thì không
            arm = nd.binary_dilation(b & ~near & ~neck, iterations=3)
            near &= ~(arm & ~nd.binary_dilation(head, iterations=chin))
    if (a, st) in ARM_UP:       # sau gáy, dưới tầm mắt là tay (trên đó là da đầu, việc của `rim`)
        f = np.where(alpha(K.BODY[g][1], a, st).any(1))[0]
        near[f.min() + 4:, np.where(head.any(0))[0].max() - NAPE:] = False
    want = b & ~near & ~neck & ~hat
    if m is not None:       # mẩu cằm, má rời khỏi thân ở phía mặt (lúc chạy): không phải áo
        f = np.where(alpha(K.BODY[g][1], a, st).any(0))[0]
        lab, n = nd.label(want)
        for i in range(1, n + 1):
            xs = np.where(lab == i)[1]
            if len(xs) < 90 and xs.max() < f.max():
                want[lab == i] = False
    return want


def shift(i, j, r=12):
    """Thân 99000 dời bao nhiêu điểm từ bước i = (động tác, bước) sang bước j cùng dáng: độ dời trùng bóng nhiều nhất."""
    p, q = alpha(99000, *i), alpha(99000, *j)
    return max(((x, y) for x in range(-r, r + 1) for y in range(-r, r + 1)),
               key=lambda d: int((np.roll(p, (d[1], d[0]), (0, 1)) & q).sum()))


def bare(v, g, a, st, ao=None):
    """Điểm thân lộ ra ngoài áo (bool)."""
    ao = ao or S.SET151[v]['new'][1 if g == 'nam' else 3]
    return skin(v, g, a, st) & ~alpha(ao, a, st, 110)


def rim(g, a, st, hat):
    """Viền da đầu lộ sát mép ngoài của đầu (sau gáy, đỉnh đầu), cách xa mặt: chỗ nón (`hat`: bóng nón, cỡ C.compose)
    phải phủ. Má, tai trước, trán là da thật nên chừa lại."""
    from armfix_grid import head_mask
    b, f, m = alpha(99000, a, st, 110), alpha(K.BODY[g][1], a, st), head_mask(g, a, st)
    if m is None or not f.any():        # quay lưng: nón che kín đầu
        return np.zeros_like(b)
    m = np.asarray(m) > 0
    head = m & ~nd.binary_dilation(b & ~m, iterations=8)      # chừa chỗ vai, tay giáp đầu
    ys, xs = np.where(f)
    yy, xx = np.indices(b.shape)        # nhân vật nhìn trái: gáy ở bên phải mặt, đỉnh đầu ở trên mặt
    back = (xx > xs.max()) | (yy < ys.min())
    if (a, st) in ARM_UP:
        back &= yy < ys.min() + 4
    near = nd.distance_transform_edt(nd.binary_fill_holes(b | hat)) <= RIM
    near &= nd.distance_transform_edt(~f) > FACE_GAP
    return b & head & back & near & ~hat


def dekey(big, key='green'):
    """Vệt màu khoá còn sót trong hình (key: green, magenta, blue = màu vùng mặt): thay bằng màu kề bên."""
    arr = np.array(big.convert('RGBA'))
    r, g, b, a = (arr[..., i].astype(int) for i in range(4))
    hit = {'green': (g > r + 25) & (g > b + 25), 'magenta': (np.minimum(r, b) > g + 45) & (abs(r - b) < 90),
           'blue': (b > r + 60) & (b > g + 30)}[key]
    bad = nd.binary_dilation(hit & (a > 0), iterations=2)
    ok = ~bad & (a > 200)
    _, (iy, ix) = nd.distance_transform_edt(~ok, return_indices=True)
    arr[bad, :3] = arr[iy[bad], ix[bad], :3]
    return Image.fromarray(arr, 'RGBA')


def cover(big, origin, s, want, dx, dy, depth=RIM):
    """big: hình cỡ lớn (trước clean), origin: gốc khung trong ảnh, s: tỉ lệ, want: vùng da đầu phải che (rim), bool
    cỡ C.compose. Nới hình ra phủ vệt thân lộ tới depth điểm."""
    m = Image.fromarray((want * 255).astype(np.uint8))
    m = m.resize((round(m.width * s), round(m.height * s)), Image.BICUBIC)
    pad = round((depth + 2) * s)      # thân có thể ra ngoài khung áo
    W = Image.new('RGBA', (big.width + 2 * pad, big.height + 2 * pad))
    W.alpha_composite(big, (pad, pad))
    origin = (origin[0] + pad, origin[1] + pad)
    B = Image.new('L', W.size)
    B.paste(m, (round(origin[0] - (C.M + dx) * s), round(origin[1] - (C.M + dy) * s)))
    body = np.asarray(B) > 110
    arr = np.array(W)
    art = arr[..., 3] > 128
    dist = nd.distance_transform_edt(~art)
    hole = body & ~art & (dist <= depth * s)
    hole = nd.binary_opening(hole, iterations=1)
    if hole.sum() < 6 * s * s:
        return W, origin
    e = EDGE * s
    inner = nd.distance_transform_edt(art) > e
    old_edge = art & ~inner & (nd.distance_transform_edt(~hole) <= e + 1)
    paint = hole | old_edge
    src = inner if inner.any() else art
    _, (iy, ix) = nd.distance_transform_edt(~src, return_indices=True)
    rgb = arr[..., :3].copy()
    rgb[paint] = arr[iy[paint], ix[paint], :3]
    soft = np.stack([nd.median_filter(rgb[..., c], size=5) for c in range(3)], -1)
    rgb[paint] = soft[paint]
    full = nd.binary_closing(art | hole, iterations=round(1.2 * s)) & (body | art | hole)
    add = full & ~art & ~hole
    if add.any():
        _, (iy, ix) = nd.distance_transform_edt(~(art | hole), return_indices=True)
        rgb[add] = rgb[iy[add], ix[add]]
    arr[..., :3] = rgb
    al = arr[..., 3]
    al[full & (al < 255)] = 255
    return Image.fromarray(arr, 'RGBA'), origin


def stretch(big, origin, s, want, dx, dy):
    """Nắn hình áo giãn ra theo mép thân ở chỗ thân lộ (sâu tới REACH điểm): viền và hoạ tiết giãn cùng nên không nhoè.
    Tham số như `cover`. -> (ảnh, gốc)"""
    m = Image.fromarray((want * 255).astype(np.uint8))
    m = m.resize((round(m.width * s), round(m.height * s)), Image.BICUBIC)
    pad = round((REACH + 3) * s)
    W = Image.new('RGBA', (big.width + 2 * pad, big.height + 2 * pad))
    W.alpha_composite(big, (pad, pad))
    origin = (origin[0] + pad, origin[1] + pad)
    B = Image.new('L', W.size)
    B.paste(m, (round(origin[0] - (C.M + dx) * s), round(origin[1] - (C.M + dy) * s)))
    body = nd.binary_dilation(np.asarray(B) > 110, iterations=round(OVER * s))
    src = np.asarray(W).astype(np.float32)
    src[..., :3] *= src[..., 3:4] / 255         # pha màu theo độ trong để mép không viền đen
    h, w = body.shape
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    fx, fy = np.zeros((h, w), np.float32), np.zeros((h, w), np.float32)     # điểm ra lấy màu ở (x + fx, y + fy)

    def pick(gx, gy):
        return np.stack([nd.map_coordinates(src[..., c], [yy + gy, xx + gx], order=1) for c in range(4)], -1)
    out, sig = src, SOFT * s
    for _ in range(ROUNDS):
        art = out[..., 3] > 128
        dist, (iy, ix) = nd.distance_transform_edt(~art, return_indices=True)
        hole = nd.binary_opening(body & ~art & (dist <= REACH * s))
        if hole.sum() < s * s:
            break
        edge = hole & ~nd.binary_erosion(body | art, iterations=2)          # mép thân lộ: phải thành mép áo
        edge = edge if edge.any() else hole
        still = (nd.distance_transform_edt(~hole) > CALM * s) & art         # xa chỗ lộ: giữ nguyên
        # kênh trọng số: mép lộ kéo theo, phần áo xa giữ yên; nội suy mượt ở giữa
        we = edge.astype(np.float32) * s
        ws = still.astype(np.float32) * 0.15
        den = nd.gaussian_filter(we + ws, sig) + 1e-6
        ux = nd.gaussian_filter(np.where(edge, (ix - xx), 0) * we, sig) / den
        uy = nd.gaussian_filter(np.where(edge, (iy - yy), 0) * we, sig) / den
        fade = np.clip(1.5 - nd.distance_transform_edt(~edge) / (CALM * s), 0, 1)
        ux, uy = ux * fade, uy * fade
        fx, fy = (nd.map_coordinates(fx, [yy + uy, xx + ux], order=1) + ux,
                  nd.map_coordinates(fy, [yy + uy, xx + ux], order=1) + uy)
        out = pick(fx, fy)
    al = out[..., 3:4]
    rgb = np.where(al > 0, out[..., :3] * 255 / np.maximum(al, 1e-3), 0)
    arr = np.concatenate([rgb, al], -1)
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA'), origin


def plug(big, origin, s, want, dx, dy, cloth, body, depth=DEEP):
    """Khe thân còn lộ sau khi nắn (giữa hai tay, hai chân, sau tà áo, bàn tay áo vẽ ngắn): lấp bằng chính hình thân `body`
    (RGBA cỡ C.compose) nhuộm màu vải tối của bộ, nên còn nét viền, ngón tay, bóng. Không đụng nét cũ."""
    at = (round(origin[0] - (C.M + dx) * s), round(origin[1] - (C.M + dy) * s))
    size = (round(body.width * s), round(body.height * s))
    B, T = Image.new('L', big.size), Image.new('RGBA', big.size)
    B.paste(Image.fromarray((want * 255).astype(np.uint8)).resize(size, Image.BICUBIC), at)
    T.paste(body.resize(size, Image.BICUBIC), at)
    lum = np.asarray(T.convert('RGB').convert('L')).astype(float)
    arr = np.array(big)
    art = arr[..., 3] > 200
    tone = np.clip(lum / SKIN_L, 0.22, 1.15)[..., None] * np.array(cloth)
    hole = (np.asarray(B) > 110) & ~art & (nd.distance_transform_edt(~art) <= depth * s)
    hole = nd.binary_dilation(nd.binary_opening(hole, iterations=1), iterations=round(OVER * s) + 1) & ~art
    arr[hole, :3] = tone[hole]      # không pha với mép mờ của hình: mép đó còn ám màu nền tách
    arr[hole, 3] = 255
    return Image.fromarray(arr, 'RGBA')


def wear(v, g, big, origin, s, pose, dx, dy):
    """Áo của bộ v ở bước pose = (động tác, bước): bỏ vệt màu khoá, nắn theo thân rồi lấp khe. -> (ảnh, gốc)"""
    if v == 'a':            # nền tách của Long Khải là xanh lá, áo không có màu lá
        big = dekey(big)
    elif v != 'da_lien':    # nền hồng; Dạ Liên có màu hồng thật
        big = dekey(big, 'magenta')
    if v in NO_BLUE:
        big = dekey(big, 'blue')
    big, origin = stretch(big, origin, s, skin(v, g, *pose, chin=CHIN), dx, dy)
    return plug(big, origin, s, skin(v, g, *pose), dx, dy, CLOTH[v], C.compose([99000], *pose)), origin


def table(v, g, ao=None):
    """-> {khung áo: (bước, điểm lộ, sâu nhất)}"""
    n = ao or S.SET151[v]['new'][1 if g == 'nam' else 3]
    out = {}
    for a, steps in enumerate(C.meta(n)[1]):
        for st, (f, _, _) in enumerate(steps):
            b = nd.binary_opening(bare(v, g, a, st, n))
            d = nd.distance_transform_edt(~alpha(n, a, st, 110))
            out[f] = (f'{a}.{st}', int(b.sum()), round(float(d[b].max()), 1) if b.any() else 0)
    return out


if __name__ == '__main__':
    if len(sys.argv) == 2:
        raise SystemExit(__doc__)
    todo = [sys.argv[1:3]] if len(sys.argv) > 2 else [(v, g) for v in S.TIER151 + S.EXTRA151 for g in ('nam', 'nu')]
    for v in {x for x, _ in todo}:
        C.EXTRA.append(S.out_dir(v))
    for v, g in todo:
        t = table(v, g)
        print(v, g, 'tổng', sum(x[1] for x in t.values()), '|', ' '.join(f'{x[0]}:{x[1]}/{x[2]:g}' for x in t.values()))
