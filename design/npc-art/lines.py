"""Đo mật độ nét trong (inner lines) của một hình NPC, để so NPC mới với NPC gốc (người dùng 06/12: nét nhìn AI = nhiều nét
lông/râu li ti, nếp nhăn, nét vụn). Chạy ở cỡ tấm (×2 của game), khung 0.

  ink   = tỉ lệ điểm nét trong / điểm thân (thân = alpha ≥ 200, bỏ dải viền ngoài 4 px)
  segs  = số đoạn nét (mảng nét liền) trên 1000 điểm thân
  short = số đoạn nét ngắn (≤ 12 điểm: lông, râu, nếp nhăn, chấm) trên 1000 điểm thân
  edge  = tỉ lệ điểm thân có biên sáng tối gắt (FIND_EDGES trên L > 60): nét vụn, sợi, gạch bóng làm tăng
Điểm nét = tối hơn trung vị 7×7 quanh nó ≥ 22 % (độ sáng L), tức nét mực chứ không phải mảng bóng to.

  python3 lines.py originals        bảng 39 NPC gốc (khung 0) + chân dung, ra ai/lines_originals.txt
  python3 lines.py <ảnh.png> ...    số đo từng ảnh (cả tấm thì lấy bbox)"""
import sys
from pathlib import Path

from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
BAND = 4
DARK = 0.78
SHORT = 12


def line_mask(img):
    img = img.convert('RGBA')
    W, H = img.size
    a = img.getchannel('A').point(lambda v: 255 if v >= 200 else 0)
    inner = a.filter(ImageFilter.MinFilter(2 * BAND + 1))
    flat = Image.new('RGB', img.size, (128, 128, 128))
    flat.paste(img.convert('RGB'), mask=a)
    L = flat.convert('L')
    med = L.filter(ImageFilter.MedianFilter(7))
    lp, mp, ip = L.load(), med.load(), inner.load()
    body = 0
    mask = Image.new('L', img.size, 0)
    kp = mask.load()
    for y in range(H):
        for x in range(W):
            if ip[x, y]:
                body += 1
                if lp[x, y] < mp[x, y] * DARK and mp[x, y] - lp[x, y] >= 12:
                    kp[x, y] = 255
    return mask, body


def comps(mask):
    W, H = mask.size
    mp = mask.load()
    seen = bytearray(W * H)
    sizes = []
    for y in range(H):
        for x in range(W):
            if mp[x, y] and not seen[y * W + x]:
                st, n = [(x, y)], 0
                seen[y * W + x] = 1
                while st:
                    cx, cy = st.pop()
                    n += 1
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            nx, ny = cx + dx, cy + dy
                            if 0 <= nx < W and 0 <= ny < H and mp[nx, ny] and not seen[ny * W + nx]:
                                seen[ny * W + nx] = 1
                                st.append((nx, ny))
                sizes.append(n)
    return sizes


def line_stats(img):
    img = img.convert('RGBA')
    img = img.crop(img.getbbox())
    mask, body = line_mask(img)
    sizes = comps(mask)
    body = max(body, 1)
    a = img.getchannel('A').point(lambda v: 255 if v >= 200 else 0).filter(ImageFilter.MinFilter(2 * BAND + 1))
    flat = Image.new('RGB', img.size, (128, 128, 128))
    flat.paste(img.convert('RGB'), mask=img.getchannel('A').point(lambda v: 255 if v >= 200 else 0))
    e = flat.convert('L').filter(ImageFilter.FIND_EDGES).load()
    ap = a.load()
    W, H = img.size
    eb = sum(1 for y in range(1, H - 1) for x in range(1, W - 1) if ap[x, y] and e[x, y] > 60)
    return dict(ink=sum(sizes) / body, segs=1000 * len(sizes) / body,
                short=1000 * sum(1 for s in sizes if s <= SHORT) / body, edge=eb / body, body=body)


def fmt(r):
    return f"nét {r['ink'] * 100:4.1f}% đoạn {r['segs']:4.1f} ngắn {r['short']:4.1f}/1000 biên {r['edge'] * 100:4.1f}%"


def originals():
    sys.path.insert(0, str(HERE))
    import npc_art as N
    rows = []
    for f in sorted(N.NPCS.glob('*.fx.bytes')):
        n = int(f.name.split('.')[0]) - 9
        im, fx = N.load_npc(n)
        s = line_stats(N.frame(im, fx, 0)[0])
        p = line_stats(N.portrait_of(n)) if (N.NPCS / f'{n + 1}.png').exists() else None
        rows.append((n, s, p))
    lines = [f"{n}  đứng {fmt(s)}   chân dung {fmt(p) if p else '-'}" for n, s, p in rows]
    for key in ('ink', 'segs', 'short', 'edge'):
        v = sorted(s[key] for _, s, _ in rows)
        pv = sorted(p[key] for _, _, p in rows if p)
        q = lambda a, t: a[min(len(a) - 1, int(t * len(a)))]
        lines.append(f"{key:5}: đứng min {v[0]:.3f} p50 {q(v, .5):.3f} p90 {q(v, .9):.3f} max {v[-1]:.3f} | "
                     f"chân dung min {pv[0]:.3f} p50 {q(pv, .5):.3f} p90 {q(pv, .9):.3f} max {pv[-1]:.3f}")
    txt = '\n'.join(lines)
    (HERE / 'ai' / 'lines_originals.txt').write_text(txt + '\n')
    print(txt)


if __name__ == '__main__':
    if sys.argv[1] == 'originals':
        originals()
    else:
        for p in sys.argv[1:]:
            print(f'{p}: {fmt(line_stats(Image.open(p)))}')


def simplify(hi, scale=3, max_px=None, radius=None):
    """Bỏ nét vụn ở cỡ lớn (×scale): đoạn nét trong ngắn (≤ max_px điểm, mặc định ~ đoạn 6 px ở tấm) thay bằng màu trung vị
    quanh nó, tức xoá sợi tóc/râu, nếp nhăn, chấm lấm tấm mà giữ nét dài (mép áo, mắt, miệng). Trả số đoạn đã xoá."""
    max_px = max_px or 6 * scale * scale
    radius = radius or 4 * scale + 1
    assert hi.mode == 'RGBA', 'simplify sửa tại chỗ: cần ảnh RGBA'
    W, H = hi.size
    a = hi.getchannel('A').point(lambda v: 255 if v >= 200 else 0)
    inner = a.filter(ImageFilter.MinFilter(2 * BAND * scale + 1)).load()
    flat = Image.new('RGB', hi.size, (128, 128, 128))
    flat.paste(hi.convert('RGB'), mask=a)
    L = flat.convert('L')
    med = L.filter(ImageFilter.MedianFilter(radius | 1)).load()
    lp = L.load()
    mask = Image.new('L', hi.size, 0)
    mp = mask.load()
    for y in range(H):
        for x in range(W):
            if inner[x, y] and lp[x, y] < med[x, y] * DARK and med[x, y] - lp[x, y] >= 12:
                mp[x, y] = 255
    rgbmed = flat.filter(ImageFilter.MedianFilter(radius | 1)).load()
    px = hi.load()
    seen = bytearray(W * H)
    gone = 0
    for y in range(H):
        for x in range(W):
            if mp[x, y] and not seen[y * W + x]:
                st, pts = [(x, y)], []
                seen[y * W + x] = 1
                while st:
                    cx, cy = st.pop()
                    pts.append((cx, cy))
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            nx, ny = cx + dx, cy + dy
                            if 0 <= nx < W and 0 <= ny < H and mp[nx, ny] and not seen[ny * W + nx]:
                                seen[ny * W + nx] = 1
                                st.append((nx, ny))
                if len(pts) <= max_px:
                    gone += 1
                    for q in pts:
                        px[q] = rgbmed[q] + (px[q][3],)
    return gone
