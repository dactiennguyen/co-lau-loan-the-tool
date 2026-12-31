"""Dựng tấm quái mới từ ảnh Codex (docs/remake/mob-art.md mục 3, skill mob-art).

Cách làm: mỗi lần gọi Codex là MỘT lưới ô trên nền magenta. Ô đầu là quái mới đã chốt (để Codex giữ đúng nhân vật), các ô sau
là quái khuôn ở những dáng cần vẽ. Codex vẽ lại cả lưới; `cut` cắt từng ô về đúng toạ độ hộp động tác của khuôn, nên dáng,
chỗ đứng và nhịp nhún giữ như khuôn. Rồi `pack` xếp khung vào tấm mới và `write_fx` ghi `.fx` theo khuôn.

Các hàm chính:
  grid(cells, cols)                    -> (ảnh lưới ×SCALE, bố cục)   cells = [ảnh RGBA cỡ hộp động tác]
  cut(codex_png, layout, shadows)      -> [ảnh RGBA cỡ hộp + lề, gốc (−PAD, −PAD)]: bỏ magenta, bỏ bóng Codex, rêu, khử viền,
                                          viền đậm lại, đặt bóng của khung khuôn xuống dưới
  breathe(img, px)                     -> bước thở 2 của dáng đứng: nén nửa trên px điểm ảnh, chân giữ nguyên
  pack(frames, width)                  -> (tấm, [hộp x, y, w, h])
  write_fx(fx) / parse                 -> bytes .fx (khớp từng byte với 172 tấm gốc: `python3 mob_build.py roundtrip`)
  check(img) / report(imgs)            -> số đo style như mob_sheets.measure, kèm khoảng của quái gốc và cờ lệch"""
import colorsys
import json
import math
import os
import statistics as st
import struct
import sys
from pathlib import Path

from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent / 'map-art'))
import mob_sheets as M  # noqa: E402
import postfix as P  # noqa: E402

PAD, GAP, SCALE = 24, 24, 2           # lề quanh hộp trong ô, khe magenta giữa các ô, phóng lưới trước khi đưa Codex
MAGENTA = (255, 0, 255, 255)
SHADOW = (35, 18, 28, 255)            # bóng dưới chân: elip ĐẶC, màu trung vị của 85 tấm gốc (đo 05/12, V ~0.13), mép mềm

# Khoảng đích (lo, hi, trung vị) cho cờ lệch: quanh p25–p75 của 86 quái gốc, nới một chút (mob_sheets.py stats). p10–p90 thật
# rộng hơn nhiều (viền V 0.17–0.79, thân V 0.46–0.93, thân S 0.23–0.87) vì có quái đen, quái trắng: đích là phần lõi của style.
RANGES = dict(edge_v=(0.20, 0.60, 0.40), edge_s=(0.60, 1.00, 0.83), fill_v=(0.56, 0.83, 0.69), fill_s=(0.40, 0.72, 0.54),
              dark=(0.02, 0.18, 0.09), colours=(800, 2500, 1425))


# ---------- lưới cho Codex ----------

def grid(cells, cols, scale=SCALE, padded=False, pad=PAD):
    """padded=False: cells cỡ hộp, đặt trong ô có lề PAD. padded=True: cells đã có lề `pad` (mob_job.pose_pad, không kẹp dx
    âm, lề đủ chứa phần khung khuôn thò ra ngoài hộp: cáo 50 px, gấu 100 px). Bố cục ghi lại `pad` cho cut."""
    extra = 0 if padded else 2 * PAD
    cw = max(c.width for c in cells) + extra
    ch = max(c.height for c in cells) + extra
    rows = (len(cells) + cols - 1) // cols
    W, H = cols * cw + (cols + 1) * GAP, rows * ch + (rows + 1) * GAP
    img = Image.new('RGBA', (W, H), MAGENTA)
    lay = dict(size=(W, H), cells=[], pad=pad if padded else PAD)
    for i, c in enumerate(cells):
        x = GAP + (i % cols) * (cw + GAP)
        y = GAP + (i // cols) * (ch + GAP)
        if padded:
            ox, oy = x, y + ch - c.height                 # đáy ô: đáy chân thẳng hàng
            img.alpha_composite(c, (ox, oy))
            lay['cells'].append(dict(cell=(x, y, cw, ch), box=(ox + pad, oy + pad, c.width - 2 * pad, c.height - 2 * pad)))
        else:
            ox, oy = x + PAD, y + ch - PAD - c.height
            img.alpha_composite(c, (ox, oy))
            lay['cells'].append(dict(cell=(x, y, cw, ch), box=(ox, oy, c.width, c.height)))
    return img.resize((W * scale, H * scale), Image.LANCZOS).convert('RGB'), lay


# ---------- hậu kỳ một ô ----------

def _shadow_kind(r, g, b):
    """Màu elip bóng Codex ở 1/4 đáy (đo trên Heo Rừng Hồi, Sơn Dương 05/12):
    'always' = xám trung tính tối (S < 0.12, V < 0.4) hay nâu tía đậm chép bóng khuôn (sắc 0.85–0.965, S >= 0.45,
               V < 0.45): xoá cả khi sát thân, nhưng CHỈ trong vùng elip bóng (`ell` của strip_shadow) — chùy đá, giáp
               xám của Khỉ Đá cũng xám trung tính. Viền nâu đỏ của thân có sắc 0.97–0.03 nên không dính.
    'far'    = tối ám hồng tím S thấp (sắc 0.75–0.98, S < 0.45, V < 0.45): không tính là sáng, xoá khi xa thân (móng xám
               xanh của Sơn Dương có bóng đổ màu này, sát thân nên được giữ).
    None     = không phải màu bóng."""
    import colorsys
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    if (v < 0.4 and s < 0.12) or (v < 0.45 and 0.85 < h < 0.965 and s >= 0.45):
        return 'always'
    if v < 0.45 and 0.75 < h < 0.98 and s < 0.45:
        return 'far'
    return None


def shadow_colour(pose):
    """Màu bóng của chính khung khuôn (trung vị các điểm tối ở 16 hàng đáy), nếu nó có màu riêng: khuôn 101010 bóng ô liu
    (72, 72, 48), báo 100440 (72, 64, 56). Codex chép màu đó; `_shadow_kind` không nhận ra. Bóng đen/tím sẫm như số đông
    (max < 60, gồm cả nâu tím sẫm của cáo, heo) -> None, đã có luật 'always'."""
    px = pose.load()
    W, H = pose.size
    bb = pose.getbbox()
    if not bb:
        return None
    cs = [px[x, y][:3] for y in range(max(0, bb[3] - 16), bb[3]) for x in range(W)
          if px[x, y][3] > 200 and max(px[x, y][:3]) < 90]
    if len(cs) < 30:
        return None
    med = tuple(sorted(c[i] for c in cs)[len(cs) // 2] for i in range(3))
    if max(med) < 60:
        return None
    # bóng xám trung tính (tấm đi bộ của heo 100010, cáo 100350: (61, 59, 58)) -> None: luật 'always' trong elip đã lo, còn
    # luật cùng sắc ở đây với màu trung tính thì ăn cả móng xám xanh, chân tối (thử 05/12: Sơn Dương, Heo hỏng chân)
    return med if colorsys.rgb_to_hsv(*(c / 255 for c in med))[1] >= 0.15 else None


def _like_shadow(r, g, b, like):
    """Cùng sắc với bóng riêng của khuôn (hue ±0.08, S ±0.15) và tối (V ≤ 0.45): cả mảng bóng Codex chép lẫn viền sẫm hơn
    của nó (Ngọc Sư: bóng (74, 72, 53), viền (56, 56, 38))."""
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    lh, ls, _ = colorsys.rgb_to_hsv(like[0] / 255, like[1] / 255, like[2] / 255)
    dh = min(abs(h - lh), 1 - abs(h - lh))
    return v <= 0.45 and abs(s - ls) <= 0.15 and dh <= 0.08


# bề ngang vùng tìm bóng Codex cùng màu bóng khuôn, × elip đã nới: Báo Gấm đi bộ, Codex vẽ bóng rộng hơn, phần chìa ra ngoài
# (khối nâu xám bên trái, vạch dọc mặt đất nối các vòng sương) còn sót khi chỉ tìm trong elip
LIKE_WIDE = 1.5


def strip_shadow(im, zone=0.25, near=4, ell=None, like=None, tint=True, dark_far=True, keep_ink=False):
    """Xoá bóng Codex vẽ (đen đặc, mép lẫn magenta). Ở 1/4 đáy hình: điểm tối (V < 0.3) hay còn ám magenta mà KHÔNG nằm trong
    `near` px quanh một điểm sáng đặc (thân, chân) là bóng -> trong suốt. Viền tối của bàn chân sát mảng sáng nên được giữ.
    Màu bóng Codex (`_shadow_kind`) không tính là sáng; loại 'always' bị xoá kể cả khi sát thân. Thiếu bước này còn hàng
    gạch xám đứt quãng quanh chân và nét xám dưới bụng (Heo Rừng Hồi, Sơn Dương bản đầu). `ell` = (cx, cy, rx, ry) vùng
    elip bóng (của khuôn, đã nới) trong toạ độ ảnh: 'always' chỉ áp trong đó; không có `ell` thì như 'far'. `like` = màu
    bóng riêng của khuôn (`shadow_colour`): điểm cùng sắc (`_like_shadow`) trong elip nới cao lên 2,5 lần cũng là 'always'
    (Ngọc Sư: Codex chép bóng ô liu cao hơn elip của ta).
    `tint=False` (quái màu đỏ thẫm / tím, nền đã tách bằng `key_tight`): bỏ phép thử "còn ám magenta" (min(r, b) − g > 25),
    vì lưỡi đao đỏ rượu (128, 0, 64) của Vệ Xích Hóa Ma bị coi là mép magenta và bị xoá cả lưỡi.
    `dark_far=False` (quái nhiều mảng đen: quần, áo choàng, lưỡi đao xám thép của Vệ Xích Hóa Ma): luật "điểm tối xa điểm
    sáng" chỉ áp trong elip bóng `ell`; không thì cả mảng đen ở 1/4 đáy hình bị coi là bóng và bị xoá.
    Bóng thật đặt lại sau bằng `base_shadow` của quái khuôn."""
    from PIL import ImageFilter
    W, H = im.size
    bb = im.getbbox()
    if not bb:
        return im
    y0 = bb[3] - int((bb[3] - bb[1]) * zone)
    px = im.load()
    def in_tall(x, y, wide=1.0):
        """elip bóng khuôn nới lên trên tới 3,5 ry (bóng Codex chép từ khuôn có bóng màu riêng cao hơn elip của ta); `wide`
        nới thêm bề ngang"""
        return ell is not None and ((x - ell[0]) / (wide * ell[2])) ** 2 + ((y - (ell[1] - 1.25 * ell[3])) / (2.25 * ell[3])) ** 2 <= 1

    big = set()
    if like is not None and ell is not None:
        # chỉ mảng cùng sắc bóng LIỀN KHỐI LỚN (>= 15 % diện tích elip) là bóng Codex chép; mảng nhỏ là đồ vật xám
        # (đồng xu bạc của Báo Gấm cùng sắc với bóng khuôn 100440)
        cand = {(x, y) for y in range(y0, H) for x in range(W)
                if px[x, y][3] > 0 and in_tall(x, y, LIKE_WIDE) and _like_shadow(*px[x, y][:3], like)}
        seen = set()
        for p0 in cand:
            if p0 in seen:
                continue
            comp, todo = [], [p0]
            seen.add(p0)
            while todo:
                q = todo.pop()
                comp.append(q)
                for n in ((q[0] + 1, q[1]), (q[0] - 1, q[1]), (q[0], q[1] + 1), (q[0], q[1] - 1)):
                    if n in cand and n not in seen:
                        seen.add(n)
                        todo.append(n)
            if len(comp) >= 0.15 * 3.1416 * ell[2] * ell[3]:
                big.update(comp)

    def kind_at(x, y, r, g, b):
        """'always' chỉ có hiệu lực trong elip bóng; ngoài đó xám tối là tô bóng của chùy, giáp (Khỉ Đá) -> như thân."""
        k = _shadow_kind(r, g, b)
        if keep_ink and k == 'always':
            # viền đen dày (boss lang thang 18/12): đen trung tính sát bàn chân là viền, chỉ xoá khi xa mảng sáng hơn `near`
            k = 'far'
        if (x, y) in big:
            return 'like'
        if k == 'always' and not (ell is not None and ((x - ell[0]) / ell[2]) ** 2 + ((y - ell[1]) / ell[3]) ** 2 <= 1):
            return None
        return k

    light = Image.new('L', (W, H), 0)
    lp = light.load()
    for y in range(bb[1], H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a > 200 and max(r, g, b) >= 0.3 * 255 and not (tint and min(r, b) - g > 25) and not kind_at(x, y, r, g, b):
                lp[x, y] = 255
    light = light.filter(ImageFilter.MaxFilter(2 * near + 1))
    lp = light.load()
    gone = Image.new('L', (W, H), 0)
    gp = gone.load()
    for y in range(y0, H):
        for x in range(W):
            r, g, b, a = px[x, y]
            kind = kind_at(x, y, r, g, b) if a else None
            far_ok = dark_far or ell is None or ((x - ell[0]) / ell[2]) ** 2 + ((y - ell[1]) / ell[3]) ** 2 <= 1
            if a and (kind in ('always', 'like') or far_ok and lp[x, y] == 0 and (kind or max(r, g, b) < 0.3 * 255 or tint and min(r, b) - g > 25)):
                px[x, y] = (0, 0, 0, 0)
                if kind == 'like':
                    gp[x, y] = 255
    if like is not None and gone.getbbox():
        # mép bóng Codex (vòng xám sáng + vòng tối, trộn magenta) che nhau khỏi luật trên: bóng đã xoá thì còn lại vòng elip
        # mảnh (Ngọc Sư). Xoá điểm ít màu (S < 0.35, V < 0.55: bạc, sương sáng giữ lại), điểm mờ xám (S < 0.2, alpha < 200) hay hồng tím
        # tối trong 15 px quanh chỗ đã xoá.
        gp = gone.filter(ImageFilter.MaxFilter(31)).load()
        for y in range(y0, H):
            for x in range(W):
                r, g, b, a = px[x, y]
                if not a or not gp[x, y]:
                    continue
                h, s_, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                if (s_ < 0.35 and v < 0.55) or (s_ < 0.2 and a < 200) or _like_shadow(r, g, b, like) \
                        or (v < 0.5 and (h >= 0.85 or h <= 0.02)):
                    px[x, y] = (0, 0, 0, 0)
    return im


def ground_lines(im, y0, y1, thick=6, x0=0, x1=None):
    """Vạch tối mảnh nằm ngang trên mặt đất (mép bóng Codex vẽ rộng hơn bóng khuôn, Báo Gấm đi bộ: vạch tím nâu nối các
    vòng sương, dày 5–6 px kể cả mép xám): trong hàng y0..y1, điểm tối (V < 0.4) hay xám (S < 0.4, V < 0.7) mà cột của nó chỉ đặc ≤ `thick` px liền (trên và dưới là nền) thì
    xoá. Chân, móng nối lên thân nên cột dài; vòng sương sáng màu. Chỉ trong bề ngang elip bóng x0..x1: vệt lao của Heo
    Hơi kéo dài ra sau quá bóng, vạch đất Codex nằm giữa các chân."""
    W, H = im.size
    px = im.load()
    drop = []
    for y in range(max(0, y0), min(H, y1)):
        for x in range(max(0, x0), min(W, W if x1 is None else x1)):
            r, g, b, a = px[x, y]
            if a < 40:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if not (v < 0.4 or s < 0.4 and v < 0.7):            # mép xám của vạch cũng xoá; vòng sương gần trắng giữ
                continue
            up = 0
            while y - up - 1 >= 0 and px[x, y - up - 1][3] >= 40 and up <= thick:
                up += 1
            dn = 0
            while y + dn + 1 < H and px[x, y + dn + 1][3] >= 40 and dn <= thick:
                dn += 1
            if up + dn + 1 <= thick:
                drop.append((x, y))
    for x, y in drop:
        px[x, y] = (0, 0, 0, 0)
    return len(drop)


def loose_bits(im, y0, y1, max_px=80, x0=0, x1=None):
    """Sau ground_lines: mảng rời (mọi màu, nối 8 hướng, alpha ≥ 40) nhỏ hơn max_px chạm dải y0..y1 và không phải mảng lớn
    nhất, nằm trọn trong dải và trong bề ngang bóng x0..x1 -> xoá. Báo Gấm đi bộ: vòng sương Codex vẽ dính vạch mặt đất, xoá vạch xong còn lại mẩu vụn. Chỉ chạy khi
    ground_lines có xoá (lấp lánh, giọt mồ hôi của quái khác không bị đụng)."""
    W, H = im.size
    xe = W if x1 is None else x1
    px = im.load()
    seen, comps = set(), []
    for y in range(H):
        for x in range(W):
            if (x, y) in seen or px[x, y][3] < 40:
                continue
            comp, todo = [], [(x, y)]
            seen.add((x, y))
            while todo:
                q = todo.pop()
                comp.append(q)
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        n = (q[0] + dx, q[1] + dy)
                        if 0 <= n[0] < W and 0 <= n[1] < H and n not in seen and px[n][3] >= 40:
                            seen.add(n)
                            todo.append(n)
            comps.append(comp)
    if not comps:
        return 0
    biggest = max(comps, key=len)
    n = 0
    for c in comps:
        if c is biggest or len(c) >= max_px or not all(y0 <= y < y1 and x0 <= x < xe for x, y in c):
            continue
        for q in c:
            px[q] = (0, 0, 0, 0)
        n += len(c)
    return n


def base_feet_colour(pose):
    """Màu bóng của khung: trung vị các điểm đặc ở 3 hàng đáy; None nếu đáy không tối (không có bóng)."""
    px = pose.load()
    bb = pose.getchannel('A').point(lambda v: 255 if v >= 160 else 0).getbbox()
    if not bb:
        return None
    cs = [px[x, y][:3] for y in range(max(0, bb[3] - 3), bb[3]) for x in range(pose.width) if px[x, y][3] >= 200]
    if not cs:
        return None
    sc = tuple(sorted(c[i] for c in cs)[len(cs) // 2] for i in range(3))
    return None if max(sc) >= 110 else sc


def base_feet(pose, thr=45):
    """Hàng thấp nhất có điểm thân của khung (toạ độ hộp), None nếu không có. Màu bóng = trung vị các điểm đặc ở 3 hàng đáy
    (bóng gốc có tấm đen tím (35, 18, 28), có tấm màu riêng tới (72, 72, 48)); điểm thân = đặc (alpha ≥ 160) và khác màu
    bóng > 45 (tổng lệch 3 kênh). Ngưỡng sáng cố định không dùng được: max ≥ 50 tính bóng màu riêng là chân (thân mới dời
    xuống che kín bóng: Rắn Lục, Tiên Hạc 06/12), max ≥ 90 bỏ mất dép tối của Khỉ Đá. feet_gap.py dùng cùng hàm.
    thr: 45 cho khung gốc (mép bóng gốc chuyển màu); khung mới có bóng đúng một màu SHADOW thì feet_gap dùng 12, vì viền chân
    tối (Ngọc Sư (31, 25, 12)) cách SHADOW < 45 nên bị đọc là bóng, chân đọc cao hơn thật 3–4 px."""
    px = pose.load()
    W, H = pose.size
    bb = pose.getchannel('A').point(lambda v: 255 if v >= 160 else 0).getbbox()
    if not bb:
        return None
    cs = [px[x, y][:3] for y in range(max(0, bb[3] - 3), bb[3]) for x in range(W) if px[x, y][3] >= 200]
    if not cs:
        return bb[3] - 1
    sc = tuple(sorted(c[i] for c in cs)[len(cs) // 2] for i in range(3))
    if max(sc) >= 110:                                   # đáy không phải bóng (quái không bóng): đáy hình là chân
        return bb[3] - 1
    for y in range(bb[3] - 1, -1, -1):
        if any(px[x, y][3] >= 160 and sum(abs(px[x, y][i] - sc[i]) for i in range(3)) > thr for x in range(W)):
            return y
    return None


def base_shadow(pose, runs=False):
    """Bóng dưới chân theo khung khuôn (cỡ hộp động tác). Lấy CHỖ và CỠ elip bóng của khuôn (16 hàng đáy mà hai đầu là điểm
    tối, tức bóng thò ra ngoài chân), tô elip đặc màu SHADOW như số đông quái gốc, mép khử răng cưa (vẽ ×4 rồi thu).
    Trả (lớp bóng, y mặt đất = tâm elip, bóng rời thân?). Bóng rời thân (lao tới, nhảy) khi có hàng trống ngay trên bóng.
    runs=True (`shadow_runs` trong SPECS): hàng bóng = hàng có một dải tối liền ≥ 12 px, lấy dải rộng nhất, thay vì hai đầu hàng
    đều tối. Khuôn 101050: lưỡi đao thò thấp hơn / ra ngoài bóng ở 3/4 bước chém, luật hai đầu bắt nhầm mũi đao (elip 25 px
    dưới mũi đao) hay không thấy bóng."""
    from PIL import ImageDraw
    px = pose.load()
    W, H = pose.size
    bb = pose.getbbox()
    rgb = isinstance(runs, (tuple, list))
    rows = []
    for y in range(bb[3] - 1, bb[3] - (41 if runs else 17), -1):  # bóng gốc cao 8–14 px: chỉ xét 16 hàng đáy (runs: 40,
        # mũi đao có thể thấp hơn bóng tới ~25 px)
        xs = [x for x in range(W) if px[x, y][3] > 40]
        if not xs:
            continue
        if runs:
            best, cur = None, None
            for x in range(W):
                p = px[x, y]
                # tối, ngả xám trung tính (bóng 101050 ~ (25, 30, 25)); viền lưỡi đao xanh tím (32, 32, 64) không tính.
                # runs = màu (r, g, b): chỉ điểm gần màu bóng khuôn (101060: bóng lục sẫm (28, 39, 29), viền nâu (45, 37, 22)
                # của chuôi đao nằm ngang hàng bóng, luật tối chung nối hai thứ thành một dải)
                if p[3] > 40 and (sum(abs(p[i] - runs[i]) for i in range(3)) < 40 if rgb else
                                  max(p[:3]) < 90 and p[2] - max(p[0], p[1]) < 16):
                    cur = (cur[0], x) if cur else (x, x)
                    if best is None or cur[1] - cur[0] > best[1] - best[0]:
                        best = cur
                else:
                    cur = None
            if best and best[1] - best[0] + 1 >= 12:
                rows.append((y, best[0], best[1]))
            elif rows:
                break
            continue
        l, r = px[xs[0], y], px[xs[-1], y]
        if max(l[:3]) < 90 and max(r[:3]) < 90:
            rows.append((y, xs[0], xs[-1]))
        elif rows:
            break
    out = Image.new('RGBA', pose.size, (0, 0, 0, 0))
    if not rows:
        return out, None, False
    top = min(y for y, _, _ in rows)
    bottom = max(y for y, _, _ in rows)
    x0, x1 = min(l for _, l, _ in rows), max(r for _, _, r in rows)
    h = min(max(bottom - top + 1, 8), 14)
    gap = any(all(px[x, y][3] <= 40 for x in range(W)) for y in range(max(0, top - 12), top))
    # khung ghép nhiều bóng rời (dơi 100230: lao tới = 4 con dơi, mỗi con một elip): tách theo dải cột trống (≥ 3 cột không
    # có điểm nào trong các hàng bóng), mỗi dải một elip; một elip từ mép trái tới mép phải thành thanh tối dài dưới cả 4 con
    occ = [any(px[x, y][3] > 40 for y in range(top, bottom + 1)) for x in range(W)]
    runs, start, empty = [], None, 0
    for x in range(x0, x1 + 1):
        if occ[x]:
            if start is None:
                start = x
            last, empty = x, 0
        elif start is not None:
            empty += 1
            if empty >= 3:
                runs.append((start, last))
                start, empty = None, 0
    if start is not None:
        runs.append((start, last))
    big = Image.new('RGBA', (W * 4, H * 4), SHADOW[:3] + (0,))
    for a, b in runs or [(x0, x1)]:
        ImageDraw.Draw(big).ellipse((a * 4, (bottom - h + 1) * 4, b * 4 + 3, bottom * 4 + 3), fill=SHADOW)
    out = big.resize((W, H), Image.LANCZOS)
    return out, bottom - h // 2, gap


def outline(im, width=2, k=0.6, vmin=0.22):
    """Viền ngoài đậm lại như gốc: điểm đặc trong `width` px quanh nền trong suốt -> V × k (không dưới vmin), S × 1.1.
    Lưới Codex nhiều ô vẽ mỗi hình nhỏ, thu về cỡ thật thì viền trộn với màu thân, đo ra V 0.55–0.65 (gốc 0.28–0.53)."""
    from PIL import ImageFilter
    W, H = im.size
    hole = im.getchannel('A').point(lambda v: 255 if v < 100 else 0).filter(ImageFilter.MaxFilter(2 * width + 1))
    hp, px = hole.load(), im.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a < 100 or not hp[x, y]:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            rr, gg, bb = colorsys.hsv_to_rgb(h, min(1, s * 1.1), max(min(v, vmin), v * k))
            px[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return im


def ink_to_hue(im, skip=None, vmax=0.24, smax=0.45, r=4, v_ink=0.3, s_min=0.62):
    """Nét đen tuyền / xám than (V <= vmax, S <= smax) -> sắc của mảng sáng gần nhất trong r px, V v_ink, S >= s_min.
    Quái gốc viền đỏ thẫm, lục thẫm, chàm thẫm theo màu bên trong, không đen (Codex hay vẽ mực đen: đo viền V 0.09–0.17).
    skip: mặt nạ bóng (own_shadow_mask) không đổi."""
    W, H = im.size
    px = im.load()
    sp = skip.load() if skip is not None else None
    src = im.copy().load()
    hsv = {}
    def get(x, y):
        k = (x, y)
        if k not in hsv:
            q = src[x, y]
            hsv[k] = colorsys.rgb_to_hsv(q[0] / 255, q[1] / 255, q[2] / 255) + (q[3],)
        return hsv[k]
    ring = sorted(((dx, dy) for dx in range(-r, r + 1) for dy in range(-r, r + 1) if 0 < dx * dx + dy * dy <= r * r),
                  key=lambda d: d[0] * d[0] + d[1] * d[1])
    for y in range(H):
        for x in range(W):
            if src[x, y][3] < 100 or (sp is not None and sp[x, y] > 128):
                continue
            h, s, v, a = get(x, y)
            if v > vmax or (s > smax and v > 0.18):    # mực nâu đen V thấp thì S đo được cao (Hà Bá: (40, 25, 20)) -> vẫn là mực
                continue
            for dx, dy in ring:
                xx, yy = x + dx, y + dy
                if 0 <= xx < W and 0 <= yy < H:
                    h2, s2, v2, a2 = get(xx, yy)
                    if a2 > 160 and v2 > 0.4 and s2 > 0.25 and not (sp is not None and sp[xx, yy] > 128):
                        vv = max(v, min(v_ink, v + 0.12))
                        rr, gg, bb = colorsys.hsv_to_rgb(h2, max(s_min, min(1, s2 * 1.1)), vv)
                        px[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), src[x, y][3])
                        break
    return im


def outline_lit(im, thin=1.0, thick=3.0, k=0.6, vmin=0.22, light=(-0.7071, -0.7071)):
    """Viền như vẽ tay của gốc: dày theo hướng sáng (sáng từ trên-trái). Mỗi điểm đặc lấy hướng ra nền gần nhất (pháp tuyến
    n); bề dày w = trung bình thin..thick theo n·light (mặt trước / đỉnh: thin, lưng / bụng: thick); điểm cách nền ≤ w thì
    V × k (không dưới vmin), S × 1.25 (nét mảnh hơn nên dải đo viền lẫn thân: × 1.1 như outline() đo ra S 0.56); S thấp thì nâng tới
    0.6 (tối đa × 2): viền gốc luôn có màu (S trung vị 0.83), Báo Gấm ra viền xám nâu S 0.51. Đo trên 10 dáng đứng gốc: viền trái/trên giữa 2 px, 20–35 % chỉ 1 px;
    viền phải giữa 3 px. outline() cũ tô đều 2 px quanh hình -> nét đậm như nhau khắp nơi (chỉ 2–7 % mảnh)."""
    import math
    from PIL import ImageFilter
    W, H = im.size
    R = int(math.ceil(thick))
    alpha = im.getchannel('A')
    hole = alpha.point(lambda v: 255 if v < 100 else 0)
    band = hole.filter(ImageFilter.MaxFilter(2 * R + 1)).load()
    hp, px = hole.load(), im.load()
    offs = sorted(((dx, dy) for dy in range(-R, R + 1) for dx in range(-R, R + 1) if (dx or dy) and dx * dx + dy * dy <= (R + .5) ** 2),
                  key=lambda o: o[0] * o[0] + o[1] * o[1])
    lx, ly = light
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a < 100 or not band[x, y]:
                continue
            # pháp tuyến = trung bình các hướng tới điểm nền ở khoảng cách nhỏ nhất (bớt răng cưa của một điểm lẻ)
            best, sx, sy = None, 0.0, 0.0
            for dx, dy in offs:
                d2 = dx * dx + dy * dy
                if best is not None and d2 > best + 1:
                    break
                xx, yy = x + dx, y + dy
                if xx < 0 or yy < 0 or xx >= W or yy >= H or hp[xx, yy]:
                    if best is None:
                        best = d2
                    sx += dx / math.sqrt(d2)
                    sy += dy / math.sqrt(d2)
            if best is None:
                continue
            nl = math.hypot(sx, sy) or 1.0
            dot = (sx * lx + sy * ly) / nl                      # 1 = mặt hướng về nguồn sáng
            w = thin + (thick - thin) * (1 - dot) / 2
            if math.sqrt(best) > w + 1e-6:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            rr, gg, bb = colorsys.hsv_to_rgb(h, min(1, max(s * 1.25, min(0.6, s * 2))), max(min(v, vmin), v * k))
            px[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return im


def colour_ink(im, f=1.0, light=(-0.7071, -0.7071), body=0.19, lit=0.80):
    """Nét như tay hoạ sĩ gốc tô (Heo Mọi, Gà Điên, Sơn Tặc): mỗi nét mang sắc tối của mảng nó viền (thân vàng viền nâu cam, bờm tím
    viền tím, trắng viền xám lam), không một màu gần đen cho cả con. Chạy trên ảnh Codex TRƯỚC khi thu nhỏ (f = tỉ lệ ảnh / cỡ cuối) và
    chuyển liên tục theo độ đậm của nét, nên mép giữ khử răng cưa; `outline_lit` tô theo ngưỡng cứng sau khi thu nhỏ làm nét lấm tấm
    bậc thang. Viền ngoài phía sáng nhạt đi (`lit`) cho nét mảnh, phía bụng / lưng giữ đủ đậm.
    Mảng tối dày hơn một nét (con ngươi, mũi, khăn chàm) giữ nguyên."""
    W, H = im.size
    src = im.copy().load()
    val = Image.new('L', im.size)
    val.putdata([max(q[:3]) if q[3] >= 128 else 255 for q in im.getdata()])
    thick = max(3, 2 * round(1.7 * f) + 1)                        # nét Codex dày tới ~3 px ở cỡ cuối
    dark = val.point(lambda v: 255 if v < 105 else 0)
    solid = dark.filter(ImageFilter.MinFilter(thick)).filter(ImageFilter.MaxFilter(thick + 2)).load()
    vp = val.load()
    R = max(3, round(3.6 * f))
    offs = sorted(((dx, dy) for dy in range(-R, R + 1) for dx in range(-R, R + 1) if (dx or dy) and dx * dx + dy * dy <= R * R),
                  key=lambda o: o[0] * o[0] + o[1] * o[1])
    px = im.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = src[x, y]
            if a < 8 or solid[x, y]:
                continue
            v0 = max(r, g, b)
            if v0 > 190:
                continue
            fill, n, sx, sy = [0, 0, 0], 0, 0.0, 0.0
            for dx, dy in offs:
                xx, yy = x + dx, y + dy
                if not (0 <= xx < W and 0 <= yy < H) or src[xx, yy][3] < 60:
                    d = dx * dx + dy * dy
                    sx += dx / d
                    sy += dy / d
                elif n < 8 and src[xx, yy][3] >= 250 and vp[xx, yy] > max(118, v0 + 28):
                    for i in range(3):
                        fill[i] += src[xx, yy][i]
                    n += 1
            m = math.hypot(sx, sy)
            k = min(r, b) - g
            if m > 0.4 and k > 0 or k > 14 and 275 < colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0] * 360 < 340:
                r, b = r - k, b - k                               # ám hồng của nền tách: sát nền, hoặc kẹt trong khe (tay - đai)
                px[x, y] = (r, g, b, a)
            if n < 3 or m <= 0.4 and 70 < v0 and max(r, g, b) - min(r, g, b) > 0.5 * v0:
                continue                                          # nét trong đã có màu (lông mày nâu đỏ Cá Nóc): giữ
            h, s, v = colorsys.rgb_to_hsv(*(c / n / 255 for c in fill))
            if s < 0.13:
                if m <= 0.4:                                      # lòng trắng mắt, răng: nét bên trong giữ mực của Codex
                    continue
                ih, is_, iv = 0.62, 0.32, 0.28                    # trắng, thép: xám lam
            else:
                ih, is_, iv = h, min(0.95, s * 0.9 + 0.27), body + 0.13 * v
                if 0.06 < h < 0.18:
                    ih = h - 0.45 * (h - 0.045)                   # vàng, kem: viền ngả nâu cam như gốc, không ô liu
            t = min(1.0, max(0.0, (v - v0 / 255) / max(0.12, v - 0.20)))
            w = min(1.0, max(0.0, (t - 0.34) / 0.30))
            if not w:
                continue
            if m > 0.8:                                           # viền ngoài: phía sáng nhạt hơn
                dot = max(0.0, (sx * light[0] + sy * light[1]) / m)
                t *= 1 - (1 - lit) * dot
            ink = colorsys.hsv_to_rgb(ih, is_, iv)
            px[x, y] = tuple(round(c0 * (1 - w) + (fc / n * (1 - t) + ic * 255 * t) * w)
                             for c0, fc, ic in zip((r, g, b), fill, ink)) + (a,)
    return im


def _ink(q, a, vmin=0.22):
    """màu viền q với alpha a; V không dưới vmin (viền gốc có màu, không đen sì: V 0,20–0,60)."""
    h, s, v = colorsys.rgb_to_hsv(q[0] / 255, q[1] / 255, q[2] / 255)
    if v >= vmin:
        return (q[0], q[1], q[2], a)
    r, g, b = colorsys.hsv_to_rgb(h, s, vmin)
    return (int(r * 255), int(g * 255), int(b * 255), a)


def fringe_ink(im, r=2):
    """Điểm mép nửa trong suốt lấy màu điểm đặc tối nhất trong r px (mép khử răng cưa của gốc là màu viền). Codex + key để lại
    mép xám sáng ngoài nét viền -> viền trông đứt quãng (lưỡi kiếm bạc Hàn Quang, 06/12)."""
    W, H = im.size
    px = im.load()
    out = {}
    for y in range(H):
        for x in range(W):
            p = px[x, y]
            if not 0 < p[3] < 250:
                continue
            best = None
            for yy in range(max(0, y - r), min(H, y + r + 1)):
                for xx in range(max(0, x - r), min(W, x + r + 1)):
                    q = px[xx, yy]
                    if q[3] >= 250 and (best is None or max(q[:3]) < max(best[:3])):
                        best = q
            if best is not None and max(best[:3]) < max(p[:3]):
                out[(x, y)] = _ink(best, p[3])
    for k, c in out.items():
        px[k] = c
    return len(out)


def rim_ink(im, r=3, vdark=0.30):
    """Nối nét viền đứt: điểm đặc sát nền (4 hướng) còn sáng mà hai bên dọc mép (r px) đều có điểm viền tối -> lấy màu điểm tối
    nhất đó. Mép sáng liền một dải (mặt trước được chiếu sáng) không đổi."""
    W, H = im.size
    px = im.load()

    def solid(x, y):
        return 0 <= x < W and 0 <= y < H and px[x, y][3] >= 100
    rim = {(x, y): max(px[x, y][:3]) / 255 for y in range(H) for x in range(W)
           if px[x, y][3] >= 100 and not all(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))}
    out = {}
    for (x, y), v in rim.items():
        if v <= vdark:
            continue
        darks = [(dx, dy) for dy in range(-r, r + 1) for dx in range(-r, r + 1)
                 if (dx or dy) and rim.get((x + dx, y + dy), 1) <= vdark]
        if not any(a[0] * b[0] + a[1] * b[1] < 0 for a in darks for b in darks):
            continue
        dx, dy = min(darks, key=lambda d: rim[(x + d[0], y + d[1])])
        out[(x, y)] = _ink(px[x + dx, y + dy], px[x, y][3])
    for k, c in out.items():
        px[k] = c
    return len(out)


GRAIN_MAX = 4.7     # sạn (|L − mờ 1 px| trên điểm phẳng) p90 của tấm gốc; trung vị 2,7


def grain(im):
    """Độ sạn: trung bình |L − mờ 1 px| trên điểm đặc phẳng (gradient của ảnh mờ 2 px < 4), như số đo độ nét của tài liệu."""
    from PIL import ImageFilter
    L = im.convert('L')
    b, c, l, a = L.filter(ImageFilter.GaussianBlur(1)).load(), L.filter(ImageFilter.GaussianBlur(2)).load(), L.load(), im.getchannel('A').load()
    W, H = im.size
    g = []
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            if min(a[x, y], a[x + 1, y], a[x - 1, y], a[x, y + 1], a[x, y - 1]) < 250:
                continue
            if max(abs(c[x + 1, y] - c[x - 1, y]), abs(c[x, y + 1] - c[x, y - 1])) < 4:
                g.append(abs(l[x, y] - b[x, y]))
    return sum(g) / len(g) if g else 0.0


def smooth_flat(im, flat=10, size=3):
    """Lốm đốm kiểu rải điểm trên mảng tô (Ngọc Thố: tai, mặt, sạn 8,4): thay điểm đặc ở vùng phẳng (gradient ảnh mờ 2 px
    < flat) bằng trung vị size×size; nét và mép (gradient lớn, alpha < 250) giữ nguyên. Sạn 8,4 -> 4,6."""
    from PIL import ImageFilter
    c = im.convert('L').filter(ImageFilter.GaussianBlur(2)).load()
    mp, px, a = im.filter(ImageFilter.MedianFilter(size)).load(), im.load(), im.getchannel('A').load()
    W, H = im.size
    upd = []
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            if min(a[x, y], a[x + 1, y], a[x - 1, y], a[x, y + 1], a[x, y - 1]) < 250:
                continue
            if max(abs(c[x + 1, y] - c[x - 1, y]), abs(c[x, y + 1] - c[x, y - 1])) < flat:
                upd.append((x, y, mp[x, y][:3] + (px[x, y][3],)))
    for x, y, v in upd:
        px[x, y] = v
    return im


def calm_greens(im):
    """Xanh chanh (AI hay ra) -> xanh rêu ngả vàng, bớt chói, như cỏ cây của quái gốc."""
    px = im.load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a < 120:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 0.17 < h < 0.36 and s > 0.35:
                rr, gg, bb = colorsys.hsv_to_rgb(0.2 + (h - 0.17) * 0.4, s * 0.8, v * 0.86)
                px[x, y] = (int(rr * 255), int(gg * 255), int(bb * 255), a)
    return im


def adjust(im, s_mul=1.0, v_gamma=1.0, v_mul=1.0, keep_edge=0):
    """Một đường cong cho cả hình (nhân S, gamma V, nhân V vùng sáng), cùng hệ số cho mọi khung của một quái: kéo thân về
    khoảng đích mà không làm vỡ mảng (khác match theo thứ hạng). v_mul < 1 hạ thân quá sáng: chỉ điểm V ≥ 0.5 (dốc dần từ
    0.3), giữ nét tối và chấm bóng trắng (S < 0.15, V > 0.9). keep_edge = 1: dải 2 px sát nền (dải outline() làm thành
    viền) chỉ hạ S nửa mức: hạ cả thì viền nhạt (S 0.56–0.60, gốc ≥ 0.6), giữ hẳn thì quá đậm (0.97–1.00)."""
    if s_mul == 1.0 and v_gamma == 1.0 and v_mul == 1.0:
        return im
    px = im.load()
    W, H = im.size
    hp = None
    if keep_edge and s_mul < 1.0:
        from PIL import ImageFilter
        hp = im.getchannel('A').point(lambda v: 255 if v < 100 else 0).filter(ImageFilter.MaxFilter(5)).load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            k = s_mul if v >= 0.5 else 1 + (s_mul - 1) * max(0.0, (v - 0.3) / 0.2)   # nét tối (viền) giữ độ đậm màu như gốc
            if hp is not None and hp[x, y]:
                k = (1 + s_mul) / 2                     # giữ hẳn S thì viền đo ra 0.97–1.00 (gốc 0.83): nửa đường
            v2 = v ** v_gamma
            if v_mul != 1.0 and not (s < 0.15 and v > 0.9):
                v2 *= v_mul if v >= 0.5 else 1 + (v_mul - 1) * max(0.0, (v - 0.3) / 0.2)
            rr, gg, bb = colorsys.hsv_to_rgb(h, min(1, s * k), v2)
            px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
    return im


def fill_holes(im, max_px, big=0):
    """Lấp lỗ trong suốt kín (không chạm mép ảnh) nhỏ hơn max_px bằng màu trung bình các điểm đặc kề bên, từ ngoài vào.
    Lỗ nhỏ trong thân là vết thừa của bước tách magenta (lông lốm đốm, sương tím); nếu để lại, outline() tô viền quanh
    lỗ thành ô vuông tối có chấm sáng giữa (Gấu Ngựa, Sơn Dương). Tấm trận gốc gần như không có lỗ (0–3 lỗ một tấm).
    Khe thật (vòng thân rắn, giữa hai chân) lớn hơn max_px nên được giữ. Lỗ tới `big` px cũng được lấp nếu cả viền cùng
    một sắc (lỗ thủng giữa mảng lông, Gấu Ngựa: Codex tô magenta vào lông); khe thật giáp nhiều màu (lưỡi + nanh, chân +
    bóng) nên được giữ. Trả số điểm đã lấp."""
    import colorsys
    px = im.load()
    W, H = im.size
    seen, filled = set(), 0
    for y in range(H):
        for x in range(W):
            if (x, y) in seen or px[x, y][3] >= 128:
                continue
            comp, todo, edge = [], [(x, y)], False
            seen.add((x, y))
            while todo:
                cx, cy = todo.pop()
                comp.append((cx, cy))
                if cx in (0, W - 1) or cy in (0, H - 1):
                    edge = True
                for q in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and px[q][3] < 128:
                        seen.add(q)
                        todo.append(q)
            if edge or len(comp) > max(max_px, big):
                continue
            left = set(comp)
            if len(comp) > max_px:
                rim = {q for cx, cy in comp for q in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1))
                       if q not in left and px[q][3] >= 128}
                hs = [colorsys.rgb_to_hsv(*(c / 255 for c in px[q][:3])) for q in rim]
                hue = sorted(h for h, s, v in hs if s > 0.2)
                if not rim or len(hue) < 0.8 * len(rim):
                    continue
                mid = hue[len(hue) // 2]
                if sum(1 for h in hue if min(abs(h - mid), 1 - abs(h - mid)) < 0.06) < 0.85 * len(hue):
                    continue
            while left:
                ring = []
                for cx, cy in left:
                    nb = [px[cx + dx, cy + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                          if (dx or dy) and (cx + dx, cy + dy) not in left and px[cx + dx, cy + dy][3] >= 128]
                    if nb:
                        ring.append(((cx, cy), tuple(sum(c[i] for c in nb) // len(nb) for i in range(3)) + (255,)))
                if not ring:
                    break
                for p, c in ring:
                    px[p] = c
                    left.discard(p)
                filled += len(ring)
    return filled


def _luma(p):
    return (p[0] * 299 + p[1] * 587 + p[2] * 114) // 1000


def surface_blur(im, r=2, T=36, it=3):
    """Làm mịn giữ nét: mỗi điểm đặc = trung bình các điểm đặc trong (2r+1)² nặng 1 − |ΔL| / T (lệch sáng ≥ T không tính).
    Sạn / đốm Codex (râu lấm tấm Hắc Sơn, tóc loang Hàn Quang) tan thành mảng đậm → nhạt mượt; nét (lệch > T) giữ."""
    W, H = im.size
    for _ in range(it):
        src = im.copy().load()
        px = im.load()
        for y in range(H):
            for x in range(W):
                p = src[x, y]
                if p[3] < 250:
                    continue
                L = _luma(p)
                sr = sg = sb = sw = 0.0
                for yy in range(max(0, y - r), min(H, y + r + 1)):
                    for xx in range(max(0, x - r), min(W, x + r + 1)):
                        q = src[xx, yy]
                        if q[3] < 250:
                            continue
                        w = 1 - abs(_luma(q) - L) / T
                        if w > 0:
                            sr += q[0] * w
                            sg += q[1] * w
                            sb += q[2] * w
                            sw += w
                px[x, y] = (round(sr / sw), round(sg / sw), round(sb / sw), p[3])
    return im


def smooth_alpha(im, k=4, blur=2.5):
    """Bo viền ngoài: alpha phóng k lần, mờ, cắt 128, thu về (khử răng cưa) -> bóng hình không gợn. Điểm mới hiện ra lấy màu
    điểm đặc tối nhất kề bên (màu viền)."""
    W, H = im.size
    a = im.getchannel('A')
    na = a.resize((W * k, H * k), Image.BICUBIC).filter(ImageFilter.GaussianBlur(blur)).point(
        lambda v: 255 if v >= 128 else 0).resize((W, H), Image.BOX)
    px, ap, nap = im.load(), a.load(), na.load()
    need = [(x, y) for y in range(H) for x in range(W) if nap[x, y] and ap[x, y] < 128]
    for _ in range(4):
        left = []
        for x, y in need:
            best = None
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                xx, yy = x + dx, y + dy
                if 0 <= xx < W and 0 <= yy < H and px[xx, yy][3] >= 128 and (best is None or max(px[xx, yy][:3]) < max(best[:3])):
                    best = px[xx, yy]
            if best is None:
                left.append((x, y))
            else:
                px[x, y] = best[:3] + (255,)
        need = left
    im.putalpha(na)
    return im


def reink(im, thin=1.5, thick=3.0, k=0.5, vmin=0.2, vmax=0.45, smin=0.6, light=(-0.7071, -0.7071)):
    """Vẽ lại viền ngoài liền một nét: dải viền dày theo hướng sáng như outline_lit (trước/trên thin, lưng/bụng thick), màu =
    trung vị màu thân trong 4 px phía trong, tối đi (V × k trong vmin..vmax, S ≥ smin), rồi trung bình 3×3 dọc dải. Viền cũ lấy
    màu chính điểm đó nên đứt quãng chỗ điểm sáng (lưỡi kiếm, tóc Hàn Quang); viền mới đổi màu êm theo màu thân như gốc."""
    W, H = im.size
    R = int(math.ceil(thick))
    a = im.load()
    offs = sorted(((dx, dy) for dy in range(-R, R + 1) for dx in range(-R, R + 1) if (dx or dy) and dx * dx + dy * dy <= (R + .5) ** 2),
                  key=lambda o: o[0] * o[0] + o[1] * o[1])
    ring = set()
    for y in range(H):
        for x in range(W):
            if a[x, y][3] < 100:
                continue
            best, sx, sy = None, 0.0, 0.0
            for dx, dy in offs:
                d2 = dx * dx + dy * dy
                if best is not None and d2 > best + 1:
                    break
                xx, yy = x + dx, y + dy
                if xx < 0 or yy < 0 or xx >= W or yy >= H or a[xx, yy][3] < 100:
                    if best is None:
                        best = d2
                    sx += dx / math.sqrt(d2)
                    sy += dy / math.sqrt(d2)
            if best is None:
                continue
            dot = (sx * light[0] + sy * light[1]) / (math.hypot(sx, sy) or 1.0)
            if math.sqrt(best) <= thin + (thick - thin) * (1 - dot) / 2 + 1e-6:
                ring.add((x, y))
    src = im.copy().load()
    ink = {}
    for (x, y) in ring:
        cs = [src[xx, yy] for yy in range(max(0, y - 4), min(H, y + 5)) for xx in range(max(0, x - 4), min(W, x + 5))
              if (xx - x) ** 2 + (yy - y) ** 2 <= 20 and (xx, yy) not in ring and src[xx, yy][3] >= 250] or [src[x, y]]
        c = tuple(sorted(q[i] for q in cs)[len(cs) // 2] for i in range(3))
        h, s, v = colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)
        r, g, b = colorsys.hsv_to_rgb(h, min(1.0, max(s * 1.25, smin if s > 0.08 else s * 2)), min(vmax, max(vmin, v * k)))
        ink[(x, y)] = (r * 255, g * 255, b * 255)
    for (x, y) in ink:
        ns = [ink[(x + dx, y + dy)] for dy in (-1, 0, 1) for dx in (-1, 0, 1) if (x + dx, y + dy) in ink]
        a[x, y] = tuple(round(sum(q[i] for q in ns) / len(ns)) for i in range(3)) + (src[x, y][3],)
    return im


def inner_specks(im, max_px=8, dl=28):
    """Chấm nhỏ khác hẳn xung quanh nằm trong thân (Codex rắc chấm đen lên quần giáp Hắc Sơn): mảng ≤ max_px điểm, sáng lệch
    trung vị 7×7 quá dl, không chạm nền -> lấy màu trung vị. Nét dài (mắt, viền trong) lớn hơn max_px nên giữ."""
    W, H = im.size
    px = im.load()
    med = im.filter(ImageFilter.MedianFilter(7)).load()
    odd = set()
    for y in range(H):
        for x in range(W):
            p = px[x, y]
            if p[3] >= 250 and abs(_luma(p) - _luma(med[x, y])) > dl:
                odd.add((x, y))
    seen, n = set(), 0
    for s0 in odd:
        if s0 in seen:
            continue
        comp, stack, edge = [], [s0], False
        seen.add(s0)
        while stack:
            x, y = stack.pop()
            comp.append((x, y))
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                q = (x + dx, y + dy)
                if not (0 <= q[0] < W and 0 <= q[1] < H) or px[q][3] < 250:
                    edge = True
                elif q in odd and q not in seen:
                    seen.add(q)
                    stack.append(q)
        if len(comp) <= max_px and not edge:
            for q in comp:
                px[q] = med[q][:3] + (px[q][3],)
            n += 1
    return n


def clean_lines(im, T=36, it=3, shade=None):
    """Dọn nét giữ nguyên hình (người dùng 06/12: AI = viền gợn, sạn, mờ; vẽ tay = viền liền, mảng đậm → nhạt mượt): tách bóng
    (màu đáy khung ±12), `inner_specks`, `surface_blur`, `smooth_alpha`, `reink`, `fringe_ink`, ghép lại. Vùng nửa trong suốt (vệt chém, vệt
    lao: alpha 20–235, nới 3 px) giữ nguyên điểm cũ. Khung, hộp, chân, bóng không dời.
    shade: màu bóng đã biết; không có thì lấy màu đáy khung (sai khi mũi kiếm thấp hơn chân: Hắc Viêm Ma bị khoét ô vuông trên áo, 21/12)."""
    W, H = im.size
    # lỗ nửa trong suốt trong thân (vệt tốc độ Codex trên quần Hắc Sơn: alpha 191–239, trên nền game thành chấm sáng): đóng
    # alpha 5×5; điểm đóng lại đặc hẳn (≥ 250) -> alpha 255, màu trung vị 5×5. Vệt chém không có đặc bao quanh nên giữ
    a = im.getchannel('A')
    closed = a.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5)).load()
    ap, px = a.load(), im.load()
    med = im.filter(ImageFilter.MedianFilter(5)).load()
    for y in range(H):
        for x in range(W):
            if 60 <= ap[x, y] < 250 and closed[x, y] >= 250:    # khe trong suốt thật (alpha 0, giữa hai chân) giữ
                px[x, y] = med[x, y][:3] + (255,)
    orig = im.copy()
    sc = shade or base_feet_colour(im)
    sh = Image.new('RGBA', im.size, (0, 0, 0, 0))
    fig = im.copy()
    if sc:
        px, sp, fp = im.load(), sh.load(), fig.load()
        for y in range(int(H * 0.6), H):
            for x in range(W):
                p = px[x, y]
                if p[3] and sum(abs(p[i] - sc[i]) for i in range(3)) <= 12:
                    sp[x, y] = p
                    fp[x, y] = (0, 0, 0, 0)
    inner_specks(fig)
    surface_blur(fig, T=T, it=it)
    smooth_alpha(fig)
    reink(fig)
    fringe_ink(fig)
    sh.alpha_composite(fig)
    # lỗ mới trong thân: điểm màu bóng ở chân / quần tối được tách sang lớp bóng, smooth_alpha khoét mép quanh chỗ đó thành
    # alpha 191–239 (chấm sáng trên quần Hắc Sơn) -> dưới cùng là điểm cũ ở phần thân cách nền ≥ 2 px (bo viền ngoài vẫn có hiệu lực)
    core = orig.getchannel('A').point(lambda v: 255 if v >= 250 else 0).filter(ImageFilter.MinFilter(5))
    under = Image.new('RGBA', im.size, (0, 0, 0, 0))
    under.paste(orig, (0, 0), core)
    under.alpha_composite(sh)
    sh = under
    soft = orig.getchannel('A').point(lambda v: 255 if 20 < v < 235 else 0)
    soft = soft.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(7))   # bỏ mép AA 1 px, nới vùng vệt 3 px
    sh.paste(orig, (0, 0), soft)
    im.paste(sh)
    return im


def despeck(im, max_px=40, vmax=0.35):
    """Xóa mảng tối nhỏ rời khỏi thân và bóng (vết thừa Codex dưới bụng, quanh chân). Giữ mảng lớn nhất, mảng sáng (lấp lánh
    của vệt chém) và mọi mảng >= max_px. Trả số điểm đã xóa."""
    px = im.load()
    W, H = im.size
    seen, comps = set(), []
    for y in range(H):
        for x in range(W):
            if (x, y) in seen or px[x, y][3] <= 20:
                continue
            comp, todo = [], [(x, y)]
            seen.add((x, y))
            while todo:
                cx, cy = todo.pop()
                comp.append((cx, cy))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        q = (cx + dx, cy + dy)
                        if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and px[q][3] > 20:
                            seen.add(q)
                            todo.append(q)
            comps.append(comp)
    if not comps:
        return 0
    comps.sort(key=len, reverse=True)
    gone = 0
    for comp in comps[1:]:
        if len(comp) >= max_px:
            continue
        v = sum(max(px[p][:3]) for p in comp) / len(comp) / 255
        if v < vmax:
            for p in comp:
                px[p] = (0, 0, 0, 0)
            gone += len(comp)
    return gone


def deepen_darks(im, k, knee=0.35):
    """Ngược lift_darks: điểm bên trong (cách nền > 2 px) có V < knee tối thêm k·(knee − V), nét trong và con ngươi đậm lên,
    viền ngoài giữ nguyên. Hồ Tiên đi bộ: vùng tối 1,8 % (gốc ≥ 2 %) vì tấm đi đã hạ sáng chung."""
    from PIL import ImageFilter
    if k <= 0:
        return im
    hole = im.getchannel('A').point(lambda v: 255 if v < 128 else 0).filter(ImageFilter.MaxFilter(5))
    hp, px = hole.load(), im.load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a < 230 or hp[x, y]:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 0.16 <= v < knee:                         # < 0,16: bóng đặc (V 0,14) và nét đã tối, giữ màu bóng gốc
                rr, gg, bb = colorsys.hsv_to_rgb(h, s, max(0.0, v - k * (knee - v)))
                px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
    return im


def fit_sheet(imgs, name='', scale_s=True, lift_v=True):
    """Kéo cả một tấm (cùng một hệ số cho mọi khung, không nhấp nháy giữa các bước) vào khoảng của quái gốc khi khung lệch
    nhẹ: thân V > 0,83 -> nhân V vùng sáng về 0,82 (Đào Tiên 0,84); thân S < 0,40 -> nhân S về 0,42 (Báo Gấm 0,39); vùng
    tối < 2 % -> deepen_darks (Hồ Tiên đi bộ); viền S < 0,60 -> nhân S dải sát nền về 0,63. Bỏ qua khung vệt chém (thân V cao hơn trung vị tấm > 0,04: vệt trắng làm sáng,
    nhạt số đo; quái gốc cũng thế). Trả các hệ số đã dùng."""
    import statistics
    ms = [measure_img(im) for im in imgs]
    med = statistics.median(m['fill_v'] for m in ms)
    core = [(im, m) for im, m in zip(imgs, ms) if m['fill_v'] <= med + 0.04] or list(zip(imgs, ms))
    v_hi = max(m['fill_v'] for _, m in core)
    s_lo = min(m['fill_s'] for _, m in core)
    vm = round(0.82 / v_hi, 3) if v_hi > RANGES['fill_v'][1] else 1.0
    # scale_s=False (`fit_s` False trong SPECS): con trắng bạc + tóc đen chàm (Thiên Tướng Hàn Quang, thân S 0,34 vì bạc,
    # trắng chiếm nhiều): nhân S ×1,28 làm tóc chàm và bóng xám của giáp bạc thành tím
    sm = round(0.42 / s_lo, 3) if s_lo < RANGES['fill_s'][0] and scale_s else 1.0
    # thân V < 0,56 -> gamma sáng lên về 0,57 (Vệ Xích Hóa Ma, bước chém theo đà 0,55: giáp đen chiếm nhiều). 06/12 không con
    # nào trước đó có khung dưới 0,56 (thấp nhất Gấu Ngựa 0,573) nên luật này không đổi các tấm cũ
    v_lo = min(m['fill_v'] for _, m in core)
    vg = round(math.log(0.57) / math.log(v_lo), 3) if v_lo < RANGES['fill_v'][0] and vm == 1.0 and lift_v else 1.0
    if vm != 1.0 or sm != 1.0 or vg != 1.0:
        for im in imgs:
            adjust(im, sm, vg, vm)
    e_lo = min(measure_img(im)['edge_s'] for im, _ in core)
    em = round(0.63 / e_lo, 3) if e_lo < RANGES['edge_s'][0] else 1.0
    if em != 1.0:                                      # viền nhạt (Báo Gấm, Sơn Dương 0,58): đậm màu dải 2 px sát nền
        from PIL import ImageFilter
        for im in imgs:
            hp = im.getchannel('A').point(lambda v: 255 if v < 128 else 0).filter(ImageFilter.MaxFilter(5)).load()
            px = im.load()
            for y in range(im.height):
                for x in range(im.width):
                    r, g, b, a = px[x, y]
                    if a < 128 or not hp[x, y]:
                        continue
                    h, s_, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                    rr, gg, bb = colorsys.hsv_to_rgb(h, min(1.0, s_ * em), v)
                    px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
    k = 0.0
    lo = min(measure_img(im)['dark'] for im, _ in core)
    while lo < RANGES['dark'][0] + 0.003 and k < 1.0:
        k += 0.25
        lo = min(measure_img(deepen_darks(im.copy(), k))['dark'] for im, _ in core)
    if k:
        for im in imgs:
            deepen_darks(im, k)
    if vm != 1.0 or sm != 1.0 or vg != 1.0 or k or em != 1.0:
        print(f'chỉnh cả tấm {name}: S ×{sm}, V sáng ×{vm}, V gamma {vg}, S viền ×{em}, đậm vùng tối k {k}')
    return sm, vm, em, k


def lift_darks(im, k, knee=0.3, keep_shadow=False):
    """Nâng vùng tối bên trong (V < knee, cách nền trong suốt > 2 px) về phía knee theo tỉ lệ k; viền ngoài giữ nguyên.
    AI hay tô sọc, nếp quá đậm: rắn Codex 18–19 % vùng tối, rắn gốc 12–15 %."""
    from PIL import ImageFilter
    if k <= 0:
        return im
    hole = im.getchannel('A').point(lambda v: 255 if v < 128 else 0).filter(ImageFilter.MaxFilter(5))
    hp, px = hole.load(), im.load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a < 230 or hp[x, y]:
                continue
            if keep_shadow and abs(r - SHADOW[0]) + abs(g - SHADOW[1]) + abs(b - SHADOW[2]) <= 12:
                continue                    # bóng đặt lại (base_shadow) giữ đúng màu SHADOW: nâng cả bóng thì lòng bóng
                                            # (46, 23, 36) khác mép (38, 18, 29), feet_gap đọc mép bóng là chân (Vệ Xích).
                                            # Mới bật cho Vệ Xích; các con cũ dựng lại thì so feet.png trước khi bật chung
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if v < knee:
                rr, gg, bb = colorsys.hsv_to_rgb(h, s, v + (knee - v) * k)
                px[x, y] = (int(rr * 255 + .5), int(gg * 255 + .5), int(bb * 255 + .5), a)
    return im


# S thân đích của dáng đứng. Trước là 0.66 (trần khoảng gốc): người dùng 05/12 thấy bộ M16 (S 0.66–0.70) "màu chưa ok,
# cho nhẹ nhàng hơn"; 0.48 = dưới trung vị gốc 0.54 một chút, dịu mà vẫn tươi (đo trên cùng các dáng đứng, đã so với gốc).
SOFT_S = 0.48


def adjust_for(r):
    """Hệ số adjust từ số đo dáng đứng (measure_img): S thân > SOFT_S + 0.04 -> về SOFT_S; V thân < 0.56 -> về 0.58; V thân
    > 0.83 -> nhân vùng sáng về 0.80 (Codex hay vẽ thân quá sáng khi tả màu tươi: M16 0.88–0.98)."""
    import math
    s_mul = SOFT_S / r['fill_s'] if r['fill_s'] > SOFT_S + 0.04 else 1.0
    v_gamma = math.log(0.58) / math.log(r['fill_v']) if r['fill_v'] < 0.56 else 1.0
    v_mul = round(0.80 / r['fill_v'], 3) if r['fill_v'] > 0.83 else 1.0
    if s_mul < 1.0:                                     # phần tử 4 = keep_edge của adjust
        return round(s_mul, 3), round(v_gamma, 3), v_mul, 1
    if v_mul != 1.0:
        return round(s_mul, 3), round(v_gamma, 3), v_mul
    return round(s_mul, 3), round(v_gamma, 3)


def _figure_bbox(im):
    """Hộp các điểm không phải magenta (ảnh RGB của Codex)."""
    mask = Image.new('L', im.size, 0)
    mp, p = mask.load(), im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b = p[x, y][:3]
            if not (r > 180 and g < 110 and b > 180):
                mp[x, y] = 255
    return mask.getbbox()


def fix_aspect(codex_png, in_png, lay, paint=None):
    """Codex đôi khi trả khung khác tỉ lệ ảnh vào (Họa Mi đi bộ: vào 660x666 -> ra 1100x1430): mỗi hình vẫn giữ tỉ lệ (phóng
    đều s) nhưng các ô bị giãn khác nhau theo hai trục. Dựng lại ảnh đúng tỉ lệ ở cỡ s × lưới: s đo từ ô 0 (dáng đứng đã
    duyệt, Codex được dặn giữ nguyên), mỗi hình đặt lại vào ô của nó giữ tâm ngang và đáy tương đối trong ô (chân được
    `cut` dời về mặt đất của khuôn sau đó). Trả None nếu tỉ lệ đã đúng.
    paint: tấm cùng bố cục (bản đã xoá bóng) được nắn theo đúng số đo của `codex_png`, để hai tấm vẫn chồng khít."""
    out = Image.open(codex_png).convert('RGB')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) <= 0.03:
        return None
    inp = Image.open(in_png).convert('RGB')
    si = inp.width / W

    def cell_img(im, c, sx, sy):
        x, y, cw, ch = c['cell']
        return im.crop((round(x * sx), round(y * sy), round((x + cw) * sx), round((y + ch) * sy)))

    a = _figure_bbox(cell_img(inp, lay['cells'][0], si, si))
    b = _figure_bbox(cell_img(out, lay['cells'][0], fx, fy))
    s = ((b[2] - b[0]) / ((a[2] - a[0]) / si) + (b[3] - b[1]) / ((a[3] - a[1]) / si)) / 2
    new = Image.new('RGB', (round(W * s), round(H * s)), (255, 0, 255))
    if paint:
        paint = Image.open(paint).convert('RGB').resize(out.size, Image.LANCZOS)
    for c in lay['cells']:
        x, y, cw, ch = c['cell']
        src = cell_img(out, c, fx, fy)
        bb = _figure_bbox(src)
        if not bb:
            continue
        fig = (cell_img(paint, c, fx, fy) if paint else src).crop(bb)
        nx = round(x * s + (bb[0] + bb[2]) / 2 / src.width * cw * s - fig.width / 2)
        ny = round(y * s + bb[3] / src.height * ch * s - fig.height)
        nx = max(round(x * s), min(nx, round((x + cw) * s) - fig.width))
        ny = max(round(y * s), min(ny, round((y + ch) * s) - fig.height))
        new.paste(fig, (nx, ny))
    print(f'nắn tỉ lệ {Path(codex_png).name}: {out.width}x{out.height} -> {new.width}x{new.height} (hình phóng {s:.2f}×)')
    return new


def key_tight(im, tol=24, depth=4):
    """Tách nền magenta cho quái có màu tím / đỏ thẫm gần magenta (Vệ Xích Hóa Ma). P.key xoá mọi điểm min(r, b) − g > 150
    (r, b > 180) ở bất cứ đâu và giảm alpha mọi điểm > 40: ăn mất lưỡi đao đỏ thẫm, mắt và khe giáp tím phát sáng. Ở đây:
    nền = điểm cách màu nền (trung vị mép ảnh) ≤ tol mỗi kênh (cả khe kín giữa tay và cán đao); rồi loang từ nền qua các điểm
    còn ám magenta mạnh (mép khử răng cưa); điểm tím bên trong không nối với nền thì giữ; cuối cùng P.key chỉ khử ám 2 px sát nền."""
    from PIL import ImageFilter
    im = im.convert('RGBA')
    px = im.load()
    W, H = im.size
    border = sorted([px[x, 0][:3] for x in range(W)] + [px[x, H - 1][:3] for x in range(W)]
                    + [px[0, y][:3] for y in range(H)] + [px[W - 1, y][:3] for y in range(H)])
    bg = tuple(sorted(c[i] for c in border)[len(border) // 2] for i in range(3))
    ring = []
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if abs(r - bg[0]) <= tol and abs(g - bg[1]) <= tol and abs(b - bg[2]) <= tol:
                px[x, y] = (0, 0, 0, 0)
                ring.append((x, y))
    # loang tối đa `depth` px (mép khử răng cưa ở ảnh Codex cỡ ×2–3 dày 2–4 px): loang không giới hạn chui theo vết nứt tím
    # sáng chạm mép lưỡi đao vào giữa lưỡi, đục lỗ thủng (Vệ Xích Hóa Ma, lưới trận)
    for _ in range(depth):
        nxt = []
        for x, y in ring:
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= nx < W and 0 <= ny < H:
                    r, g, b, a = px[nx, ny]
                    if a and min(r, b) - g > 150 and r > 180 and b > 180:
                        px[nx, ny] = (0, 0, 0, 0)
                        nxt.append((nx, ny))
        ring = nxt
    # mép: như vòng thứ hai của P.key(edges_only=True), chỉ điểm trong 2 px quanh nền: giảm alpha + khử ám magenta. Không gọi
    # P.key: vòng đầu của nó xoá MỌI điểm min(r, b) − g > 150 (cả khi edges_only), tức mống mắt, trâm, vết nứt tím sáng
    # (255, 87, 255) thành lỗ thủng
    bgm = im.getchannel('A').point(lambda v: 255 if v == 0 else 0).filter(ImageFilter.MaxFilter(5)).load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if not a or not bgm[x, y]:
                continue
            m = min(r, b) - g
            if m > 40:
                al = max(0, min(255, int(255 * (1 - (m - 40) / 140))))
                r2 = min(r, g + (r - min(r, b)) + 30)
                b2 = min(b, g + 30)
                px[x, y] = (r2 if r > b else r, g, b2, al)
    return im


def fit_shadow(im, want=None, zone=0.4, step=3, floor=None, vmax=90):
    """Elip bóng Codex vẽ trong ảnh đã tách nền (toạ độ ảnh, cx, cy, rx, ry) và màu của nó, None nếu không thấy. Màu = màu tối phẳng
    (hàng xóm lệch < 8) nhiều nhất ở phần đáy, tính theo bề rộng; elip = elip chứa nhiều điểm màu đó nhất mà không trùm lên nền trong
    suốt (chân đè lên bóng không sao). Khác `base_shadow` (lấy theo khuôn): bàn chân Codex vẽ nằm đúng trong bóng này.
    want = (cx, đáy, rx) của bóng khuôn: chỉ nhận elip có đáy lệch ≤ 0,55 rx, tâm lệch ≤ 0,7 rx (quần đen, lưỡi đao tối cũng là mảng
    tối phẳng: Xích Ma Tướng, Vệ Xích, Hắc Viêm Ma bị lấy nhầm). Chỉ nhận khi điểm bóng thấy được ≥ 25 % diện tích elip.
    floor = đáy hình (px ảnh) khi không có `want`: chỉ nhận elip có đáy cách đó ≤ max(8, 0,3 rx); không thì thân than phẳng ở giữa
    người cũng thành bóng, `lift_shadow` khoét thủng tay (Vạn Độc Xà Vương: ô vung đòn, khuôn 191050 không có bóng).
    vmax: màu bóng phải tối hơn mức này; thân than có mặt dưới tối (53, 50, 66) cũng phẳng, bị lấy làm màu bóng thì gỡ mất đáy
    cuộn đuôi (Xà Vương bị đánh: bóng thật ~(15, 7, 12))."""
    W, H = im.size
    bb = im.getchannel('A').point(lambda v: 255 if v > 200 else 0).getbbox()
    if not bb:
        return None
    px = im.load()
    y0 = bb[3] - int((bb[3] - bb[1]) * zone)
    flat = {}
    for y in range(y0, bb[3] - 1, 2):
        for x in range(bb[0], bb[2] - 2, 2):
            p, q, r = px[x, y], px[x + 2, y], px[x, y + 1]
            if p[3] > 240 and max(p[:3]) < vmax and q[3] > 240 and r[3] > 240 \
                    and max(abs(p[i] - q[i]) for i in range(3)) < 8 and max(abs(p[i] - r[i]) for i in range(3)) < 8:
                k = tuple(c // 14 for c in p[:3])
                flat.setdefault(k, []).append((x, y, p[:3]))
    best = None
    for k in sorted(flat, key=lambda k: -len(flat[k]))[:4]:
        near = [v for kk, vs in flat.items() if all(abs(kk[i] - k[i]) <= 1 for i in range(3)) for v in vs]
        col = tuple(sorted(v[2][i] for v in near)[len(near) // 2] for i in range(3))
        # lưới thưa `step` px: 1 = màu bóng, 2 = nền, 0 = thân
        gw, gh = W // step, (H - y0) // step + 1
        g = [[0] * gw for _ in range(gh)]
        for j in range(gh):
            for i in range(gw):
                x, y = i * step, y0 + j * step
                if y >= H or px[x, y][3] < 128:
                    g[j][i] = 2
                elif max(abs(px[x, y][n] - col[n]) for n in range(3)) <= 24:
                    g[j][i] = 1
        c1 = [[0] for _ in range(gh)]
        c2 = [[0] for _ in range(gh)]
        for j in range(gh):
            for i in range(gw):
                c1[j].append(c1[j][-1] + (g[j][i] == 1))
                c2[j].append(c2[j][-1] + (g[j][i] == 2))

        def score(e):
            cx, cy, rx, ry = e
            if rx < 6 or ry < 1.5 or ry > rx * 0.3:
                return -1e9
            if want and (abs((y0 + (cy + ry) * step) - want[1]) > max(0.55 * want[2], 8) or abs(cx * step - want[0]) > 0.7 * want[2]
                         or not 0.55 * want[2] < rx * step < 1.7 * want[2]):
                return -1e9
            if floor is not None and not want and y0 + (cy + ry) * step < floor - max(8, 0.3 * rx * step):
                return -1e9
            s = 0
            for j in range(int(cy - ry), int(cy + ry) + 1):
                d = 1 - ((j - cy) / ry) ** 2
                if d <= 0:
                    continue
                if j < 0 or j >= gh:
                    s -= 8
                    continue
                w = rx * d ** 0.5
                a, b = max(0, int(cx - w + .5)), min(gw, int(cx + w + .5) + 1)
                if b > a:
                    s += c1[j][b] - c1[j][a] - 1.2 * (c2[j][b] - c2[j][a])
            return s
        starts = [[want[0] / step, (want[1] - y0) / step - ry + d, want[2] / step, float(ry)] for ry in (2, 4, 6) for d in (-3, 0, 3)] if want else []
        for j in range(gh - 1, -1, -1):
            xs = [i for i in range(gw) if g[j][i] == 1]
            if len(xs) >= 5:
                starts += [[(xs[0] + xs[-1]) / 2, j - ry, max(6.0, (xs[-1] - xs[0]) / 2), float(ry)] for ry in (2, 4, 6)]
        for e in starts:
            if score(e) > -1e8:
                sc = score(e)
                for d in (4, 2, 1, 0.5):
                    go = True
                    while go:
                        go = False
                        for n in range(4):
                            for sg in (-d, d):
                                f = list(e)
                                f[n] += sg
                                v = score(f)
                                if v > sc:
                                    e, sc, go = f, v, True
                if best is None or sc > best[0]:
                    best = (sc, e, col)
    if best is None or best[0] < 0.25 * 3.14 * best[1][2] * best[1][3]:
        return None
    _, (cx, cy, rx, ry), col = best
    return (cx * step, y0 + cy * step, rx * step, ry * step), col


def lift_shadow(im, ell, col, grow=5):
    """Gỡ bóng Codex: trong elip (nới `grow` px) điểm gần màu bóng -> trong suốt; ở vành elip cả điểm bóng trộn nền hồng. Bóng mới vẽ
    lại đúng chỗ đó nên viền chân trùng màu bóng bị gỡ cũng không thấy. Ngoài elip (vành nới), điểm tối nối thẳng lên thân
    (> 2,5 `grow` px đặc liền phía trên) là giày, móng cùng màu bóng -> giữ (Phán Quan)."""
    W, H = im.size
    px = im.load()
    cx, cy, rx, ry = ell
    drop = []
    for x in range(max(0, int(cx - rx - 2 * grow)), min(W, int(cx + rx + 2 * grow) + 2)):
        run = 0
        for y in range(max(0, int(cy - ry - 6 * grow)), min(H, int(cy + ry + grow) + 2)):
            r, g, b, a = px[x, y]
            dark = max(abs(r - col[0]), abs(g - col[1]), abs(b - col[2])) <= 30
            run = run + 1 if a >= 128 and not dark else 0 if a < 128 else run
            if not a or ((x - cx) / (rx + 2 * grow)) ** 2 + ((y - cy) / (ry + grow)) ** 2 > 1:
                continue
            inside = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1
            rim = ((x - cx) / max(1, rx - grow)) ** 2 + ((y - cy) / max(1, ry - grow)) ** 2 >= 1
            if not inside and run > 2.5 * grow:
                continue
            if dark or rim and (a < 255 and max(r, g, b) < 170 or min(r, b) - g > 12 and g < col[1] + 26 and max(r, g, b) < 215):
                drop.append((x, y))
    for q in drop:
        px[q] = (0, 0, 0, 0)
    return im


def drop_crumbs(im, ell, max_px, dark_px):
    """Mẩu rời quanh bóng: tối (V < 0,35: vành bóng Codex còn sót) nhỏ hơn dark_px, màu khác (sương Codex rắc cạnh bàn chân
    Báo Gấm) nhỏ hơn max_px. Chỉ mảng nằm trọn trong vùng quanh elip."""
    W, H = im.size
    px = im.load()
    cx, cy, rx, ry = ell
    x0, x1 = max(0, int(cx - 1.4 * rx)), min(W, int(cx + 1.4 * rx) + 1)
    y0, y1 = max(0, int(cy - 2 * ry - 0.35 * rx)), min(H, int(cy + 3 * ry) + 2)
    seen = set()
    for y in range(y0, y1):
        for x in range(x0, x1):
            if (x, y) in seen or px[x, y][3] < 40:
                continue
            comp, todo, far = [], [(x, y)], False
            seen.add((x, y))
            while todo:
                q = todo.pop()
                comp.append(q)
                for n in ((q[0] + 1, q[1]), (q[0] - 1, q[1]), (q[0], q[1] + 1), (q[0], q[1] - 1)):
                    if not (0 <= n[0] < W and 0 <= n[1] < H) or px[n][3] < 40:
                        continue
                    if not (x0 <= n[0] < x1 and y0 <= n[1] < y1):
                        far = True
                    elif n not in seen:
                        seen.add(n)
                        todo.append(n)
            if far:
                continue
            v = sum(max(px[q][:3]) for q in comp) / len(comp)
            if len(comp) < (dark_px if v < 90 else max_px):
                for q in comp:
                    px[q] = (0, 0, 0, 0)
    return im


def key_matte(im, tol=30, ring=3, solid=5):
    """Tách nền hồng giữ màu hồng, tím bên trong (21/12: Ngọc Thố hồng bị `P.key` khoét thành mảng tím bầm, mây hồng Tiên Hạc bị
    gặm). Nền = điểm gần màu nền; chỉ `ring` px sát nền được gỡ trộn: màu thật f lấy từ điểm đặc gần nhất nằm sâu hơn vành,
    alpha = vị trí của điểm trên đoạn nền -> f. Nét mảnh không có lõi (vệt tốc độ) gỡ như trước (bỏ phần ám hồng). Mảng còn gần
    như hồng nền nằm trong thân (Codex để lọt nền) -> lấp bằng màu quanh nó."""
    im = im.convert('RGBA')
    px = im.load()
    W, H = im.size
    edge = [px[x, y][:3] for x in range(0, W, 3) for y in (0, H - 1)] + [px[x, y][:3] for y in range(0, H, 3) for x in (0, W - 1)]
    bg = tuple(sorted(c[i] for c in edge)[len(edge) // 2] for i in range(3))
    if not (bg[0] > 200 and bg[2] > 200 and bg[1] < 90):
        bg = (255, 0, 255)
    dist = [[99] * W for _ in range(H)]
    front = []
    for y in range(H):
        for x in range(W):
            c = px[x, y]
            if max(abs(c[i] - bg[i]) for i in range(3)) <= tol:
                dist[y][x] = 0
                front.append((x, y))
    for d in range(1, ring + solid + 1):
        nxt = []
        for x, y in front:
            for n in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= n[0] < W and 0 <= n[1] < H and dist[n[1]][n[0]] == 99:
                    dist[n[1]][n[0]] = d
                    nxt.append(n)
        front = nxt
    src = im.copy().load()
    offs = sorted(((dx, dy) for dx in range(-solid, solid + 1) for dy in range(-solid, solid + 1) if dx * dx + dy * dy <= solid * solid),
                  key=lambda o: o[0] * o[0] + o[1] * o[1])
    leak = set()
    for y in range(H):
        for x in range(W):
            d = dist[y][x]
            r, g, b, _ = src[x, y]
            if d == 0:
                px[x, y] = (0, 0, 0, 0)
            elif d <= ring:
                if min(r, b) - g <= 12:                         # không ám hồng: thân thật
                    continue
                f = None
                for dx, dy in offs:
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and ring < dist[yy][xx]:
                        f = src[xx, yy]
                        break
                if f is not None:
                    v = [f[i] - bg[i] for i in range(3)]
                    n2 = sum(c * c for c in v) or 1
                    k = max(0.0, min(1.0, sum((src[x, y][i] - bg[i]) * v[i] for i in range(3)) / n2))
                    err = max(abs(src[x, y][i] - (bg[i] + k * v[i])) for i in range(3))
                    if err < 45:
                        px[x, y] = (f[0], f[1], f[2], round(255 * k)) if k < 0.97 else (r, g, b, 255)
                        continue
                m = min(r, b) - g
                if m > 40:                                      # nét mảnh: bỏ phần nền trộn vào
                    k = max(0.0, 1 - (m - 40) / 170)
                    out = [min(255, max(0, round((src[x, y][i] - (1 - k) * bg[i]) / max(k, 0.25)))) for i in range(3)]
                    px[x, y] = (*out, round(255 * k))
            elif min(r, b) - g > 105 and r > 150 and b > 140:
                leak.add((x, y))
    while leak:
        ringp = []
        for x, y in leak:
            nb = [px[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                  if (x + dx, y + dy) not in leak and 0 <= x + dx < W and 0 <= y + dy < H and px[x + dx, y + dy][3] > 200]
            if nb:
                ringp.append(((x, y), tuple(sum(c[i] for c in nb) // len(nb) for i in range(3)) + (255,)))
        if not ringp:
            break
        for q, c in ringp:
            px[q] = c
            leak.discard(q)
    return im


def shift_hue(im, lo, hi, dh, ks, kv=1.0):
    """Sắc trong khoảng lo..hi (độ): xoay dh độ, S × ks, V × kv (Ngọc Thố: hồng phong lan gắt -> hồng dịu; con không có tím: ám nền
    còn sót -> xám)."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a or lo >= 235 and min(r, b) <= g:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if lo <= h * 360 <= hi:
                w = min(1.0, (h * 360 - lo) / 8, (hi - h * 360) / 8)
                rr, gg, bb = colorsys.hsv_to_rgb((h + dh * w / 360) % 1, s * (1 + (ks - 1) * w), min(1, v * (1 + (kv - 1) * w)))
                px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return im


def cap_white(im, cap):
    """Trắng tinh (S < 0,08, V > cap) nén về cap: ngực, râu trắng tinh nổi hơn mọi mảng khác trên nền map (Hải Âu Tặc, Ngư Long
    Vương). Phần trên cap giữ 30 % nên vệt bóng nhỏ vẫn sáng nhất."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < 0.08 and v > cap:
                rr, gg, bb = colorsys.hsv_to_rgb(h, s, cap + (v - cap) * 0.3)
                px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return im


def close_shadow(im, reach=8, vmax=60):
    """Lỗ 1–2 điểm trong elip bóng (đốm nền lọt qua bóng, Cá Nóc Gai): điểm trong suốt ở 14 hàng đáy có bóng cả hai bên trong
    `reach` điểm cùng hàng thì tô màu bóng. Trả số điểm đã tô."""
    px = im.load()
    bb = im.getbbox()
    n = 0
    if not bb:
        return n
    dark = lambda q: q[3] > 200 and max(q[:3]) < vmax  # noqa: E731
    for y in range(max(bb[1], bb[3] - 14), bb[3]):
        row = [px[x, y] for x in range(im.width)]
        for x in range(bb[0] + 1, bb[2] - 1):
            if row[x][3] >= 200:
                continue
            left = next((q for q in reversed(row[max(0, x - reach):x]) if dark(q)), None)
            right = next((q for q in row[x + 1:x + 1 + reach] if dark(q)), None)
            if left and right:
                px[x, y] = left
                n += 1
    return n


def shadow_layer(size, ell):
    from PIL import ImageDraw
    big = Image.new('L', (size[0] * 4, size[1] * 4), 0)
    cx, cy, rx, ry = ell
    ImageDraw.Draw(big).ellipse(((cx - rx) * 4, (cy - ry) * 4, (cx + rx) * 4, (cy + ry) * 4), fill=255)
    out = Image.new('RGBA', size, SHADOW)
    out.putalpha(big.resize(size, Image.LANCZOS))
    return out


def flood_shadow(im, ell, f, band=3, navy=False):
    """Gỡ bóng Codex từ elip mồi (`shadow_ells.json`, đo bằng `shadow_arc.py`): loang theo đúng màu bóng (lệch ≤ 16) trong dải từ đỉnh elip
    - `band` tới đáy + 3 px cỡ cuối, rồi gỡ vành trộn nền hồng sát nó. Quần, giày tối khác màu bóng không bị đụng. Trả elip của vùng
    đã gỡ (bóng Codex vẽ nghiêng, không tròn vẫn ra đúng bề ngang)."""
    W, H = im.size
    px = im.load()
    cx, cy, rx, ry = ell
    inside = [(x, y) for y in range(max(0, int(cy - ry)), min(H, int(cy + ry) + 1)) for x in range(max(0, int(cx - rx)), min(W, int(cx + rx) + 1))
              if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1 and px[x, y][3] > 200 and max(px[x, y][:3]) < 90]
    if len(inside) < 12:
        return ell
    col = tuple(sorted(px[q][i] for q in inside)[len(inside) // 2] for i in range(3))
    near = lambda q: px[q][3] > 60 and max(abs(px[q][i] - col[i]) for i in range(3)) <= 16
    if navy:                                                     # Sói Tuyết: Codex tô thêm một dải xanh chàm trên bóng
        same = near
        near = lambda q: same(q) or px[q][3] > 60 and max(px[q][:2]) < 60 and px[q][2] < 150
    y0, y1 = max(0, int(cy - ry - band * f)), min(H - 1, int(cy + ry + 7 * f))
    todo = [q for q in inside if near(q)]
    gone = set(todo)
    while todo:
        q = todo.pop()
        for n in ((q[0] + 1, q[1]), (q[0] - 1, q[1]), (q[0], q[1] + 1), (q[0], q[1] - 1)):
            if n not in gone and 0 <= n[0] < W and y0 <= n[1] <= y1 and near(n):
                gone.add(n)
                todo.append(n)
    core = [q for q in gone if sum((q[0], q[1] + d) in gone for d in (-2, -1, 1, 2)) >= 2]   # bỏ nét viền chân 1–2 px khi đo bề ngang
    front = list(gone)
    for _ in range(max(2, round(2.2 * f))):                      # vành bóng trộn nền hồng
        nxt = []
        for q in front:
            for n in ((q[0] + 1, q[1]), (q[0] - 1, q[1]), (q[0], q[1] + 1), (q[0], q[1] - 1)):
                if n in gone or not (0 <= n[0] < W and 0 <= n[1] < H) or not px[n][3]:
                    continue
                r, g, b, a = px[n]
                if a < 255 and max(r, g, b) < 170 or min(r, b) - g > 12 and g < col[1] + 26 and max(r, g, b) < 215 \
                        or n[1] > cy and max(r, g, b) < max(col) + 14 and ((n[0] - cx) / rx) ** 2 + ((n[1] - cy) / ry) ** 2 > 0.75:
                    gone.add(n)
                    nxt.append(n)
        front = nxt
    for q in gone:
        px[q] = (0, 0, 0, 0)
    if len(core) < 12:
        return ell
    xs, ys = sorted(q[0] for q in core), sorted(q[1] for q in core)
    l, r = xs[len(xs) // 200], xs[-1 - len(xs) // 200] + 1
    l, r = min(l, cx - rx), max(r, cx + rx)
    bt = max(ys[-1 - len(ys) // 200] + 1, cy + ry)
    return (l + r) / 2, bt - ry, (r - l) / 2, ry


def pieces(im, on):
    """Các mảng liền (4 hướng) của điểm thoả on(alpha)."""
    W, H = im.size
    px = im.load()
    seen = [[False] * W for _ in range(H)]
    for y in range(H):
        for x in range(W):
            if seen[y][x] or not on(px[x, y][3]):
                continue
            seen[y][x] = True
            todo, comp = [(x, y)], []
            while todo:
                q = todo.pop()
                comp.append(q)
                for n in ((q[0] + 1, q[1]), (q[0] - 1, q[1]), (q[0], q[1] + 1), (q[0], q[1] - 1)):
                    if 0 <= n[0] < W and 0 <= n[1] < H and not seen[n[1]][n[0]] and on(px[n][3]):
                        seen[n[1]][n[0]] = True
                        todo.append(n)
            yield comp


def fill_gap(im, ell, most=170):
    """Khe nền kín còn hở giữa vạt áo / chân và bóng (Vệ Xích: vạch trắng giữa hai ống quần) -> màu bóng."""
    W, H = im.size
    px = im.load()
    for comp in list(pieces(im, lambda a: a < 200)):
        if len(comp) <= most and all(0 < x < W - 1 and 0 < y < H - 1 for x, y in comp) \
                and all(ell[1] - ell[3] - 14 < y < ell[1] + ell[3] + 2 for _, y in comp):
            for q in comp:
                px[q] = SHADOW if len(SHADOW) == 4 else SHADOW + (255,)


def drop_neighbour(im):
    """`bleed` lấy cả rìa ô bên: mẩu nhỏ dính mép tấm cắt là hình của ô bên -> bỏ."""
    W, H = im.size
    px = im.load()
    comps = list(pieces(im, lambda a: a > 40))
    big = max(map(len, comps), default=0)
    for comp in comps:
        if len(comp) < 0.05 * big and any(x in (0, W - 1) or y in (0, H - 1) for x, y in comp):
            for q in comp:
                px[q] = (0, 0, 0, 0)


def shadow_gone(raw, clean):
    """Elip bóng = chỗ tấm gốc tối mà tấm đã xoá bóng (`codex_*_ns.png`: Codex xoá bóng, giữ nguyên quái) là nền hồng. Chính xác cả
    khi quần, vạt áo đen dính vào bóng, chỗ `fit_shadow` đoán nhầm (Vệ Xích, Xích Ma Tướng 21/12)."""
    raw, clean = raw.convert('RGB'), clean.convert('RGB')
    W, H = raw.size
    a, b = raw.load(), clean.load()
    m = [[max(a[x, y]) < 105 and min(b[x, y][0], b[x, y][2]) - b[x, y][1] > 130 for x in range(W)] for y in range(H)]
    seen = [[False] * W for _ in range(H)]
    comps = []
    for y in range(H):
        for x in range(W):
            if m[y][x] and not seen[y][x]:
                seen[y][x] = True
                stack, pts = [(x, y)], []
                while stack:
                    c = stack.pop()
                    pts.append(c)
                    for n in ((c[0] + 1, c[1]), (c[0] - 1, c[1]), (c[0], c[1] + 1), (c[0], c[1] - 1)):
                        if 0 <= n[0] < W and 0 <= n[1] < H and m[n[1]][n[0]] and not seen[n[1]][n[0]]:
                            seen[n[1]][n[0]] = True
                            stack.append(n)
                if len(pts) >= 25:
                    comps.append((len(pts), min(q[0] for q in pts), min(q[1] for q in pts), max(q[0] for q in pts), max(q[1] for q in pts)))
    if not comps:
        return None
    big = max(comps)
    if big[0] < W * H * 0.0008:
        return None
    # chân chia bóng thành nhiều mảng: gộp các mảng cùng dải ngang với mảng to nhất
    same = [c for c in comps if c[2] <= big[4] and c[4] >= big[2] and c[0] >= big[0] * 0.04]
    l, tp, r, bt = min(c[1] for c in same), min(c[2] for c in same), max(c[3] for c in same) + 1, max(c[4] for c in same) + 1
    if r - l < 3 * (bt - tp) * 0.8:                              # không phải elip dẹt
        return None
    return (l + r) / 2, (tp + bt) / 2, (r - l) / 2, (bt - tp) / 2


def base_shadow_boxes(shadows, runs):
    """Hộp bóng khuôn của mọi ô; ô không thấy bóng hay thấy lệch hẳn (vũ khí che, mũi giáo thấp hơn bóng: rộng < 60 % trung vị) -> None."""
    bbs = []
    for s in shadows:
        layer = base_shadow(s, runs)[0] if s is not None else None
        bbs.append(layer.getbbox() if layer is not None else None)
    ws = sorted(b[2] - b[0] for b in bbs if b)
    med = ws[len(ws) // 2] if ws else 0
    return [b if b and b[2] - b[0] >= 0.6 * med else None for b in bbs]


def cut(codex_png, lay, shadows=None, greens=True, line=True, tone=(1.0, 1.0), ground_up=10, ground_thick=6, ell_grow=(1.3, 6, 3),
        key_edges=False, shadow_runs=False, dark_body=False, no_green=False, ink_edges=False, full_key=(), shadow_near=4, keep_ink=False, sink=0, own_shadow=False, ink_hue=False, crumbs=0,
        shadow_h=14, matte=False, hue=None, bleed=0, clean=None, ells=None, shadow_band=3, navy=False, level=False, shadow_floor=False,
        white=None, soft_ink=False, shadow_out=False):
    """Trả mỗi ô về cỡ hộp + lề PAD (toạ độ gốc của hộp là (PAD, PAD)). Codex giữ bố cục ảnh vào nên ô i ở đúng chỗ ô i ×
    (rộng ra / rộng vào). shadows[i] = khung khuôn của ô i (cỡ hộp): bóng Codex bị xoá, bóng của khuôn đặt xuống dưới."""
    PAD = lay.get('pad', globals()['PAD'])                      # lề của bố cục (cũ: 24)
    out = Image.open(codex_png).convert('RGBA')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) > 0.03:                                 # Codex đổi tỉ lệ khung: cắt theo từng trục sẽ làm bẹp/giãn quái
        raise ValueError(f'{codex_png}: Codex đổi tỉ lệ khung ({out.width}x{out.height} so với {W}x{H}); chạy lại Codex')
    if min(fx, fy) < 1.0:
        print(f'cảnh báo: {codex_png} nhỏ hơn tấm ({fx:.2f}×), khung bị phóng to nên mềm hơn')
    fit = own_shadow == 'fit'                                    # bóng lấy theo chính hình Codex vẽ (fit_shadow), 21/12
    boxes = base_shadow_boxes(shadows, shadow_runs) if fit and shadows else None
    bottoms = [b[3] if b else None for b in boxes or ()]
    known = sorted(b for b in bottoms if b)
    if level and known and known[-1] - known[0] > 4:              # đi bộ: bóng quái gốc nằm yên một mức; mũi quạt, mũi kiếm che bóng
        bottoms = [known[len(known) // 4]] * len(bottoms)        # bị đọc thành đáy bóng, cả con nhảy 12–24 px (Mặt Tuồng, Hắc Viêm Ma, 21/12)
    raw = None
    if clean:                                                    # tấm Codex đã xoá bóng (cùng bố cục); `codex_png` chỉ còn để tìm bóng
        raw = out
        out = Image.open(clean).convert('RGBA')
        if out.size != raw.size:
            out = out.resize(raw.size, Image.LANCZOS)
    side = Path(str(codex_png) + '.shadow.json')
    drawn = json.load(open(side)) if shadow_out and side.exists() else None     # shadow_key.py ghi
    res = []
    last_oy = None
    for c in lay['cells']:
        x, y, cw, ch = c['cell']
        bx, by, bw, bh = c['box']
        x0, y0 = bx - PAD, by - PAD
        w, h = bw + 2 * PAD, bh + 2 * PAD
        x0, y0 = max(x0, x - bleed), max(y0, y - bleed)            # bleed: Codex vẽ lấn sang khe / ô bên (cầu gai Xích Ma Tướng)
        x0, y0 = max(x0, 0), max(y0, 0)
        w, h = min(w, x + cw + bleed - x0, W - x0), min(h, y + ch + bleed - y0, H - y0)
        crop = (round(x0 * fx), round(y0 * fy), round((x0 + w) * fx), round((y0 + h) * fy))
        part = out.crop(crop)
        gone = shadow_gone(raw.crop(crop), part) if clean else None
        # key_edges: quái màu tím / đỏ thẫm gần magenta (Vệ Xích Hóa Ma: lưỡi đao đỏ thẫm, khe giáp tím) chỉ khử ám magenta ở
        # 2 px sát nền; key thường giảm alpha mọi điểm min(r, b) − g > 40 nên ăn mất cả lưỡi đao và mắt tím
        # full_key: ô có vệt chém nửa trong suốt trên nền magenta: key_tight để nguyên ám magenta trong vệt -> vệt xám trắng
        # thành hồng cánh sen (Tàn Binh, 06/12); P.key gỡ màu nền ra khỏi điểm trộn
        part = key_matte(part) if matte and len(res) not in full_key else key_tight(part) if key_edges and len(res) not in full_key else P.key(part)
        if len(res) in full_key:                # ám tím hồng còn lại trong vệt (sắc 270–335°, đỏ thẫm thân ≥ 340° không đụng) -> xám
            pp = part.load()
            for yy in range(part.height):
                for xx in range(part.width):
                    r_, g_, b_, a_ = pp[xx, yy]
                    if a_ and min(r_, b_) > g_ + 8:
                        h_, s_, v_ = colorsys.rgb_to_hsv(r_ / 255, g_ / 255, b_ / 255)
                        if 270 <= h_ * 360 <= 335:
                            rr, gg, bb = colorsys.hsv_to_rgb(h_, s_ * 0.25, v_)
                            pp[xx, yy] = (int(rr * 255), int(gg * 255), int(bb * 255), a_)
        if hue:
            for h_ in hue:
                if h_[2] or h_[3] < 0.5:                         # hạ độ rực (0,5–1) làm sau cùng: làm ở đây thì khe tối trong thân
                    shift_hue(part, *h_)                         # thành ổ trống, `outline_lit` vẽ viền quanh nó (Hắc Viêm Ma: ô vuông đen)
        ell = None
        if fit:
            sb = boxes[len(res)] if boxes else None
            want = None
            if sb:
                ox0, oy0 = x0 - (bx - PAD), y0 - (by - PAD)
                want = (((sb[0] + sb[2]) / 2 + PAD - ox0) * fx, (sb[3] + PAD - oy0) * fy, (sb[2] - sb[0]) / 2 * fx)
            if clean:                                            # tấm sạch: không gỡ gì; ô nào không đọc được bóng thì đặt dưới chân
                feet = part.getchannel('A').point(lambda v: 255 if v > 160 else 0).getbbox()[3]
                if ells and ells[len(res)]:                      # số đo sẵn đều giữa các bước; chênh hai tấm dính bụi, lưỡi đao hoặc
                    e = ells[len(res)]                           # chỉ còn nửa bóng (Vệ Xích đi: rộng 104–208 px, bóng nháy, 21/12)
                    gone = ((e[0] + x - x0) * fx, (e[1] + y - y0) * fy, e[2] * fx, max(e[3], 5) * fy)
                if not gone and want:
                    gone = (want[0], feet - 5 * fy, want[2], 5 * fy)
                    print('bóng đặt theo khuôn: ô', len(res))
                if gone:
                    ell = (gone[0] / fx, gone[1] / fy, gone[2] / fx + 0.5, min(gone[3] / fy + 0.5, shadow_h / 2))
                drop_crumbs(part, ell, crumbs * fx * fy, 0) if ell and crumbs else None
                found = None
            elif drawn:                                          # shadow_key.py đã đo và xoá bóng: khỏi đoán (quần chàm Sa Ngư bị nhầm)
                e, k_, ky = drawn['ells'][len(res)], W / drawn['size'][0], H / drawn['size'][1]    # lưới Codex lệch tỉ lệ vài % (cáo M31)
                if e:
                    ell = (e[0] * k_ - x0, e[1] * ky - y0, e[2] * k_, min(max(e[3] * ky, 4), 10))     # con to: bóng cao hơn 14
                found = None
            elif ells and ells[len(res)]:
                e = ells[len(res)]
                ell = flood_shadow(part, ((e[0] + x - x0) * fx, (e[1] + y - y0) * fy, e[2] * fx, e[3] * fy), fx, shadow_band, navy)
                drop_crumbs(part, ell, crumbs * fx * fy, 120 * fx * fy)
                ell = (ell[0] / fx, ell[1] / fy, ell[2] / fx + 0.5, min(max(ell[3] / fy, 4) + 0.5, shadow_h / 2))
                found = None
            else:
                floor = None
                if shadow_floor and not want:                    # ô khuôn không có bóng: bóng Codex phải nằm ở đáy hình
                    fb = part.getchannel('A').point(lambda v: 255 if v > 200 else 0).getbbox()
                    floor = fb[3] if fb else None
                found = fit_shadow(part, want, floor=floor, vmax=40 if shadow_floor else 90)
            if found:
                ell = found[0]
                lift_shadow(part, *found, grow=round(4 * fx))
                drop_crumbs(part, ell, crumbs * fx * fy, 120 * fx * fy)
                ell = (ell[0] / fx, ell[1] / fy, ell[2] / fx + 0.5, min(ell[3] / fy + 0.5, shadow_h / 2))
            elif not ell:
                print('không thấy bóng Codex: ô', len(res))
        if shadows and not clean and not shadow_out and (not own_shadow or fit and not ell):   # shadow_out: shadow_key.py đã xoá
            old_ell = None
            if shadows[len(res)] is not None:
                sb = base_shadow(shadows[len(res)], shadow_runs)[0].getbbox()      # elip bóng khuôn, toạ độ hộp (ghép ở (PAD, PAD))
                if sb:
                    ox0, oy0 = x0 - (bx - PAD), y0 - (by - PAD)
                    rx, ry = (sb[2] - sb[0]) / 2, (sb[3] - sb[1]) / 2
                    old_ell = (((sb[0] + sb[2]) / 2 + PAD - ox0) * fx, ((sb[1] + sb[3]) / 2 + PAD - oy0) * fy,
                           (rx * ell_grow[0] + ell_grow[1]) * fx, (ry + ell_grow[2]) * fy)  # Codex vẽ bóng lệch, to nhỏ khác
                    # khuôn chút ít; ell_grow nhỏ hơn khi đồ vật tối chạm đất cạnh chân (chùy Khỉ Đá: (1, 0, 0), nới mặc định ăn mép chùy)
            # shadow_near: viền đen dày của bàn chân sát bóng Codex (boss lang thang 18/12: Codex vẽ viền ~8 px ở ×3) bị coi là
            # bóng vì cách mảng sáng hơn 4 px -> ngón cụt, móng rời; nới khoảng này cho con có viền dày
            strip_shadow(part, near=shadow_near, ell=old_ell,
                         like=shadow_colour(shadows[len(res)]) if shadows[len(res)] is not None else None,
                         tint=not key_edges, dark_far=not dark_body, keep_ink=keep_ink)
        smask = own_shadow_mask(part) if own_shadow and not fit else None   # đánh dấu bóng Codex khi còn đen đặc, trước khi chỉnh tông
        fill_holes(part, int(6 * fx * fy), int(40 * fx * fy))   # lỗ < 6 px ở cỡ cuối; tới 40 px nếu viền một sắc
        if greens:
            calm_greens(part)
        if soft_ink:
            colour_ink(part, fx)
        part = part.resize((w, h), Image.LANCZOS)
        if smask is not None:
            smask = smask.resize((w, h), Image.BILINEAR)
        if not soft_ink:                              # defringe trộn màu thân vào từng điểm mép: viền liền thành chấm chấm
            P.defringe(part, purple=key_edges)        # key_edges: điểm tím / đỏ thẫm bên trong là màu thật, không phải viền hồng
        fill_holes(part, 6, 40)                          # lỗ mới sinh ra khi thu nhỏ / defringe
        if no_green:                                     # con không có màu lục (Vệ Xích Hóa Ma, dải mẫu nền lục): lỗ áo choàng
            pp = part.load()                             # Codex tô lục sẫm (30, 42, 8) -> bỏ sắc lục, còn tối trung tính
            for yy in range(part.height):
                for xx in range(part.width):
                    r_, g_, b_, a_ = pp[xx, yy]
                    if a_ and g_ > max(r_, b_) + 4:
                        pp[xx, yy] = (r_, max(r_, b_), b_, a_)
        if grain(part) > GRAIN_MAX:                      # Codex rải điểm trên mảng tô: làm mịn vùng phẳng, giữ nét
            smooth_flat(part)
        adjust(part, *tone)
        if ink_hue:                             # nét mực đen của Codex -> sắc tối của mảng bên cạnh như viền gốc (boss lang thang 18/12)
            ink_to_hue(part, smask)
        if ell:                                 # thân đè lên bóng TRƯỚC khi tô viền: bàn chân không bị viền thêm một nét ở chỗ chạm bóng
            fig, part = part, shadow_layer(part.size, ell)
            part.alpha_composite(fig)
        if line and not soft_ink:
            outline_lit(part, 1.5, 3.0)         # bề dày theo hướng sáng như gốc (outline() đều 2 px: đậm khắp nơi)
        if ink_edges:                           # viền đứt + mép xám sáng (con bạc trắng): nối nét, mép khử răng cưa màu viền
            rim_ink(part)
            fringe_ink(part)
        if ell:                                 # bóng về đúng một màu
            pp, fp, lp = part.load(), fig.load(), shadow_layer(part.size, ell).load()
            for yy in range(part.height):
                for xx in range(part.width):
                    if lp[xx, yy][3] and fp[xx, yy][3] < 128:
                        k_ = fp[xx, yy][3] / 255
                        pp[xx, yy] = tuple(round(SHADOW[i] * (1 - k_) + pp[xx, yy][i] * k_) for i in range(3)) + (max(lp[xx, yy][3], fp[xx, yy][3]),)
        if shadows:
            despeck(part)                       # trước khi ghép bóng: vết bóng Codex chỉ chạm bóng mới thì vẫn là mảng rời
            if key_edges:                       # bỏ phép thử ám magenta nên mép bóng Codex tím sẫm còn sót thành vạch rời (Vệ Xích
                despeck(part, vmax=0.6)         # Hóa Ma: dưới mũi đao); giữ đốm sáng (lấp lánh vệt chém)
        for h_ in hue or ():
            if not h_[2] and h_[3] >= 0.5:
                shift_hue(part, *h_)
        if white:
            cap_white(part, white)
        if ell and ells and not clean:                 # tấm đã xoá bóng: khe giữa hai chân là khe thật
            fill_gap(part, ell)
        if bleed:
            drop_neighbour(part)
        full = Image.new('RGBA', (bw + 2 * PAD, bh + 2 * PAD), (0, 0, 0, 0))
        ox, oy = x0 - (bx - PAD), y0 - (by - PAD)
        if fit and ell:
            # đáy bóng mới trùng đáy bóng khuôn; khuôn không đọc được bóng -> giữ mức dời của ô trước (cùng tỉ lệ Codex)
            b = bottoms[len(res)] if bottoms else None
            if b:
                last_oy = (b - 1 + PAD) - round(ell[1] + ell[3] - 1) - oy
            oy += last_oy or 0
        elif own_shadow and not fit and shadows and shadows[len(res)] is not None:
            # own_shadow: giữ elip bóng đen đặc Codex vẽ (bàn chân đặt trong bóng như quái gốc). Gỡ bóng ăn mất chân màu than
            # (Hỏa Lang Vương 18/12: ngón rời, vạch đen ngang chân). Chỉ đổi màu bóng sang SHADOW và đặt đáy bóng trùng đáy
            # bóng khuôn.
            own_shadow_tint(part, smask)
            layer = base_shadow(shadows[len(res)], shadow_runs)[0]
            lb = layer.getbbox()
            if lb:
                pb = part.getchannel('A').point(lambda v: 255 if v > 160 else 0).getbbox()
                oy += (lb[3] - 1 + PAD) - (pb[3] - 1 + oy)
        elif fit and drawn and drawn.get('strips', {}).get(str(len(res))):       # dải nhiều hình: mỗi hình một elip Codex vẽ
            k_ = W / drawn['size'][0]
            for e in drawn['strips'][str(len(res))]:
                full.alpha_composite(shadow_layer(full.size, (e[0] * k_ - x0 + ox, e[1] * k_ - y0 + oy, e[2] * k_, max(e[3] * k_, 4))))
        elif shadows and shadows[len(res)] is not None:
            layer, ground, gap = base_shadow(shadows[len(res)], shadow_runs)
            if shadow_out and drawn and drawn['ells'][len(res)]:
                e, lb = drawn['ells'][len(res)], layer.getbbox()
                k_ = W / drawn['size'][0]
                rx_, cx_ = e[2] * k_, e[0] * k_ - bx                          # toạ độ hộp
                if lb and lb[2] - lb[0] > 2.3 * rx_:                         # khuôn phình bóng khi lấy đà (Cá Nóc: rộng gấp rưỡi thân)
                    sh = layer.crop(lb).resize((round(2 * rx_), lb[3] - lb[1]), Image.LANCZOS)
                    layer = Image.new('RGBA', layer.size, (0, 0, 0, 0))
                    layer.paste(sh, (round(cx_ - rx_), lb[1]))
            if ground is not None and not gap:
                # dời cả hình cho đáy chân xuống ngang đáy chân khuôn ở bước đó, không cao hơn tâm elip, không thấp hơn đáy
                # bóng. Quái gốc: đi bộ chân cách đáy bóng 5–11 px (trung vị 7), dáng đứng trận chân chạm đúng đáy bóng (0 px).
                # Trước 06/12 ghim vào tâm elip: chân mới cao hơn khuôn 3–7 px (Gấu Ngựa, Họa Mi, Tiên Hạc), nhìn như đứng
                # trên bóng; bản 06/12 đầu còn chặn ở đáy bóng − 3: dáng đứng trận vẫn cao hơn gốc 3–6 px (Ngọc Sư, Ngọc Thố)
                feet = part.getchannel('A').point(lambda v: 255 if v > 160 else 0).getbbox()[3] - 1 + oy - PAD
                bottom = layer.getbbox()[3] - 1 if layer.getbbox() else ground
                bf = base_feet(shadows[len(res)])
                feet_of = lambda: part.getchannel('A').point(lambda v: 255 if v > 160 else 0).getbbox()[3] - 1 + oy - PAD
                if shadow_runs and layer.getbbox():
                    # mũi đao thấp hơn chân (khuôn 101050, bước chém theo đà): đo chân chỉ trong các cột của elip bóng, cả
                    # khung khuôn lẫn hình mới; không thì đáy mũi đao bị coi là chân, chân lơ lửng trên bóng 5–12 px
                    lb = layer.getbbox()
                    bcol = shadows[len(res)].crop((lb[0], 0, lb[2], shadows[len(res)].height))
                    bf = base_feet(bcol)
                    cols = (max(0, lb[0] + PAD - ox), max(1, min(part.width, lb[2] + PAD - ox)))

                    def feet_of():
                        pbb = part.crop((cols[0], 0, cols[1], part.height)).getchannel('A').point(
                            lambda v: 255 if v > 160 else 0).getbbox()
                        return (pbb[3] if pbb else part.getchannel('A').getbbox()[3]) - 1 + oy - PAD
                    feet = feet_of()
                target = ground if bf is None else max(ground, min(bf, bottom))
                # sink: hạ thêm cả hình (px tấm) khi con mới đứng dạng chân rộng hơn khuôn, chân ngoài chỉ chạm mép trên elip
                # (Hỏa Lang Vương 18/12 trên bóng 101030)
                oy += target - feet + sink
            sb = layer.getbbox()
            # dải dọn: ground_up px trên mép bóng tới đáy bóng (Báo Gấm 30: vòng sương Codex vẽ quanh bàn chân, cắt xong còn móc
            # trắng, vạch xám cao hơn bóng ~20 px); mặc định 10 để không đụng vệt lao ngang thân (Heo Rừng Hồi). ground_thick:
            # outline_lit chạy trước nên vạch đã dày thêm viền (Báo Gấm 7–10 px, mặc định 6)
            if sb and not shadow_out and ground_lines(part, sb[1] + PAD - oy - ground_up, sb[3] + PAD - oy, ground_thick,
                                   x0=sb[0] + PAD - ox, x1=sb[2] + PAD - ox):
                loose_bits(part, sb[1] + PAD - oy - ground_up, sb[3] + PAD - oy, x0=sb[0] + PAD - ox, x1=sb[2] + PAD - ox)  # mẩu vòng sương bị vạch cắt vụn
                if ground is not None and not gap:
                    # đo lại chân sau khi dọn: vạch đất Codex thấp hơn chân đã bị tính là chân, dọn xong chân hụt lên 2–4 px
                    # (Ngọc Sư đứng, Hồ Tiên đi, 06/12)
                    oy += target + sink - feet_of()
            full.alpha_composite(layer, (PAD, PAD))
        full.alpha_composite(part, (ox, oy))
        res.append(full)
    return res


def own_shadow_mask(im, zone=0.3, vmax=0.15):
    """Bóng Codex ở ảnh thô: điểm đen gần trung tính ở 30 % đáy hình (cả viền đen bàn chân chạm bóng)."""
    m = Image.new('L', im.size, 0)
    bb = im.getbbox()
    if not bb:
        return m
    px, mp = im.load(), m.load()
    y0 = bb[3] - int((bb[3] - bb[1]) * zone)
    for y in range(y0, bb[3]):
        for x in range(bb[0], bb[2]):
            r, g, b, a = px[x, y]
            if a > 128 and max(r, g, b) <= vmax * 255 and max(r, g, b) - min(r, g, b) < 20:
                mp[x, y] = 255
    # chỉ giữ điểm trong elip bóng: hàng tối rộng nhất = tâm, đáy điểm tối = đáy elip. Chân xa màu than phía trên elip
    # không bị tô thành bóng (Hỏa Lang Vương đi bộ 18/12: chân sau xa đứt khúc)
    rows = {}
    for y in range(y0, bb[3]):
        xs = [x for x in range(bb[0], bb[2]) if mp[x, y]]
        if xs:
            rows[y] = (len(xs), xs[0], xs[-1])
    if not rows:
        return m
    ym = max(rows, key=lambda y: rows[y][2] - rows[y][1])   # bề rộng mép–mép: chân che nửa trên elip, đếm điểm thì tâm tụt xuống
    yb = max(rows)
    cx, rx = (rows[ym][1] + rows[ym][2]) / 2, (rows[ym][2] - rows[ym][1]) / 2 + 2
    ry = max(yb - ym, 2) + 2
    for y, (_, x0, x1) in rows.items():
        for x in range(x0, x1 + 1):
            if mp[x, y] and ((x - cx) / rx) ** 2 + ((y - ym) / ry) ** 2 > 1:
                mp[x, y] = 0
    return m


def own_shadow_tint(im, mask, grow=2.5):
    """Tô bóng: elip đo lại trên mask (cỡ cuối: hàng rộng nhất = tâm, đáy = đáy elip), nới `grow` px; mọi điểm tối, ít màu
    trong elip -> SHADOW (cả viền outline_lit quanh bóng và chấm sạn Codex trong bóng). Vuốt, ngón sáng giữ nguyên."""
    mp = mask.load()
    rows = {}
    for y in range(mask.height):
        xs = [x for x in range(mask.width) if mp[x, y] > 128]
        if xs:
            rows[y] = (len(xs), xs[0], xs[-1])
    if not rows:
        return
    ym = max(rows, key=lambda y: rows[y][2] - rows[y][1])   # bề rộng mép–mép: chân che nửa trên elip, đếm điểm thì tâm tụt xuống
    yb = max(rows)
    cx, rx = (rows[ym][1] + rows[ym][2]) / 2, (rows[ym][2] - rows[ym][1]) / 2 + grow
    wide = rows[ym][2] - rows[ym][1]
    ytop = min(y for y in rows if rows[y][2] - rows[y][1] >= 0.3 * wide)
    ry = max(yb - ym, ym - ytop, 2) + grow
    px = im.load()
    for y in range(max(0, int(ym - ry)), min(im.height, int(ym + ry) + 2)):
        for x in range(max(0, int(cx - rx)), min(im.width, int(cx + rx) + 2)):
            if ((x - cx) / rx) ** 2 + ((y - ym) / ry) ** 2 > 1:
                continue
            r, g, b, a = px[x, y]
            if a and max(r, g, b) < 0.45 * 255 and max(r, g, b) - min(r, g, b) < 60:
                px[x, y] = (*SHADOW[:3], a)


def breathe(img, px=2):
    """Bước thở: nửa trên thân (trên 60 % chiều cao hình) nén xuống px điểm ảnh, chân và bóng giữ nguyên (khuôn: khung 2 thấp
    hơn khung 1 đúng 2 px)."""
    bb = img.getbbox()
    cut_y = bb[1] + int((bb[3] - bb[1]) * 0.6)
    top = img.crop((0, bb[1], img.width, cut_y))
    top = top.resize((img.width, top.height - px), Image.LANCZOS)
    out = Image.new('RGBA', img.size, (0, 0, 0, 0))
    out.alpha_composite(img.crop((0, cut_y, img.width, img.height)), (0, cut_y))
    out.alpha_composite(top, (0, bb[1] + px))
    return out


# ---------- tấm và .fx ----------

def trim(img, pad=PAD):
    """Cắt sát hình; trả (khung, dx, dy) với dx, dy là vị trí trong hộp động tác (ảnh cut có lề `pad`)."""
    bb = img.getbbox()
    return img.crop(bb), bb[0] - pad, bb[1] - pad


def pack(frames, width=512):
    x = y = rowh = 0
    boxes = []
    for f in frames:
        if x + f.width > width:
            x, y, rowh = 0, y + rowh + 2, 0
        boxes.append((x, y, f.width, f.height))
        x += f.width + 2
        rowh = max(rowh, f.height)
    sheet = Image.new('RGBA', (width, y + rowh), (0, 0, 0, 0))
    for f, (bx, by, _, _) in zip(frames, boxes):
        sheet.paste(f, (bx, by))
    return sheet, boxes


def write_fx(fx):
    b = bytearray()
    b += struct.pack('>BiHHBH', 2, fx['sheet'], fx['w'], fx['h'], 0, len(fx['frames']))
    for f in fx['frames']:
        b += struct.pack('>HHHH', *f)
    b += struct.pack('>B', len(fx['acts']))
    for a in fx['acts']:
        b += struct.pack('>BHHBBHB', a['id'], a['w'], a['h'], a['anchor'], a['loop'], a['extra'], len(a['steps']))
        for s in a['steps']:
            b += struct.pack('>B', len(s))
            for p in s:
                b += struct.pack('>Hhh', *p)
        b += struct.pack('>H', len(a['ticks']))
        b += struct.pack('>' + 'h' * len(a['ticks']), *a['ticks'])
    return bytes(b)


def roundtrip():
    """Đọc rồi ghi lại cả 172 tấm gốc, so từng byte."""
    n = 0
    for f in sorted(os.listdir(M.MOBS)):
        if f.endswith('.fx.bytes'):
            raw = (M.MOBS / f).read_bytes()
            fx = M.parse(M.MOBS / f)
            # `parse` bỏ byte 0 và byte sau h; write_fx ghi lại 2 và 0 như mọi tấm gốc
            assert write_fx(fx) == raw, f
            n += 1
    print('khớp từng byte', n, 'tấm')


# ---------- kiểm style ----------

def measure_img(c):
    px = c.load()
    w, h = c.size
    bb = c.getbbox()
    edge, inner = [], []
    ring = ((2, 0), (-2, 0), (0, 2), (0, -2), (1, 0), (-1, 0), (0, 1), (0, -1))
    for j in range(h):
        for i in range(w):
            p = px[i, j]
            if p[3] < 230:
                continue
            hsv = colorsys.rgb_to_hsv(*(q / 255 for q in p[:3]))
            if any(px[min(w - 1, max(0, i + di)), min(h - 1, max(0, j + dj))][3] < 128 for di, dj in ring):
                if j < bb[1] + (bb[3] - bb[1]) * 0.75:
                    edge.append(hsv)
            else:
                inner.append(hsv)
    solid = [p for p in c.getdata() if p[3] > 230]
    sb = c.crop((0, bb[3] - max(3, (bb[3] - bb[1]) * 6 // 100), w, bb[3]))
    shadow = [p[3] for p in sb.getdata() if p[3] > 20 and max(p[:3]) < 90]
    return dict(size=(bb[2] - bb[0], bb[3] - bb[1]),
                edge_v=st.median(v for *_, v in edge), edge_s=st.median(s for _, s, _ in edge),
                fill_v=st.median(v for *_, v in inner), fill_s=st.median(s for _, s, _ in inner),
                dark=sum(1 for *_, v in inner if v < 0.25) / len(inner),
                colours=len({(p[0] >> 3, p[1] >> 3, p[2] >> 3) for p in solid}),
                shadow_alpha=st.median(shadow) if shadow else 0)


def report(named, colours_max=None):
    """named = [(tên, ảnh)]. In số đo; cột cuối là các số nằm ngoài khoảng quái gốc (RANGES). colours_max: trần số màu theo
    quái khuôn (quái to có nhiều màu hơn: gấu 100290 có 3108), mặc định RANGES."""
    print('khung            cỡ       viền V  S   | thân V  S   | tối  | màu  | bóng a | lệch')
    bad = 0
    ranges = dict(RANGES)
    if colours_max:
        ranges['colours'] = (RANGES['colours'][0], max(RANGES['colours'][1], colours_max), RANGES['colours'][2])
    for name, im in named:
        r = measure_img(im)
        off = [k for k, (lo, hi, _) in ranges.items() if not lo <= r[k] <= hi]
        if r['shadow_alpha'] and r['shadow_alpha'] < 200:           # bóng gốc đặc (alpha trung vị 254)
            off.append('shadow_alpha')
        bad += bool(off)
        print(f"{name:16} {r['size'][0]:3}x{r['size'][1]:<3}  {r['edge_v']:.2f} {r['edge_s']:.2f} | {r['fill_v']:.2f} {r['fill_s']:.2f} | "
              f"{r['dark']:.2f} | {r['colours']:4} | {r['shadow_alpha']:5.0f}  | {' '.join(off) or 'ok'}")
    return bad


if __name__ == '__main__':
    if sys.argv[1:] == ['roundtrip']:
        roundtrip()
    else:
        print(__doc__)
