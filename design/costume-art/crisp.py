"""crisp.py: làm nét khung cải trang sau khi thu nhỏ (chủ game 13/12: "các nét hơi bị mờ").
- alpha: >= 160 -> 255, <= 60 -> 0, giữa giữ (khử răng cưa 1 điểm); điểm mép nửa trong suốt lấy màu điểm đặc gần nhất
- màu: UnsharpMask nhẹ trên phần đặc (không đụng alpha)."""
from PIL import Image, ImageFilter

def crisp(fr, radius=1.0, percent=90, threshold=2, hi=160, lo=60):
    fr = fr.convert('RGBA')
    rgb = Image.new('RGB', fr.size, (0, 0, 0)); rgb.paste(fr.convert('RGB'), mask=fr.getchannel('A').point(lambda v: 255 if v >= hi else 0))
    # lan màu đặc ra mép để unsharp không kéo màu nền đen vào
    solid = fr.getchannel('A').point(lambda v: 255 if v >= hi else 0)
    grow = rgb
    for _ in range(3):
        g2 = grow.filter(ImageFilter.MaxFilter(3)); m = solid.filter(ImageFilter.MaxFilter(3))
        grow = Image.composite(grow, g2, solid); solid = m
    sharp = grow.filter(ImageFilter.UnsharpMask(radius, percent, threshold))
    a = fr.getchannel('A').point(lambda v: 255 if v >= hi else (0 if v <= lo else v))
    out = sharp.convert('RGBA'); out.putalpha(a)
    return out

def outer_ring(fr, k=0.32, hi=160, col=None):
    """thêm 1 điểm viền tối ngoài mép (màu = col, hoặc màu điểm đặc kề * k), cho viền dày như cải trang gốc.
    col cố định (13/12): màu kề ở mép hay lẫn ánh nền tách ra (quầng tím / xanh lá)."""
    a = fr.getchannel('A'); solid = a.point(lambda v: 255 if v >= hi else 0)
    ring = solid.filter(ImageFilter.MaxFilter(3)); px = fr.load(); out = fr.copy(); op = out.load()
    sp, rp = solid.load(), ring.load(); W, H = fr.size
    for y in range(H):
        for x in range(W):
            if rp[x, y] and not sp[x, y]:
                cs = [px[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                      if 0 <= x + dx < W and 0 <= y + dy < H and sp[x + dx, y + dy]]
                if cs and col: op[x, y] = col + (255,)
                elif cs:
                    r = sum(c[0] for c in cs) / len(cs); g = sum(c[1] for c in cs) / len(cs); b = sum(c[2] for c in cs) / len(cs)
                    op[x, y] = (int(r * k), int(g * k), int(b * k), 255)
    return out
