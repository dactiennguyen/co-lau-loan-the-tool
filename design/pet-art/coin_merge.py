"""Ghép chỗ đổi của một lượt Codex vào ảnh Codex cũ (ảnh lớn, trước hậu kỳ): chỉ lấy vùng khác nhiều (xu ngậm dời xuống),
ngoài vùng đó giữ đúng điểm ảnh cũ, nên hậu kỳ (pet_art.py build, cùng tone) cho lại đúng khung cũ trừ quanh miệng.

  /usr/bin/python3 coin_merge.py <ảnh cũ> <ảnh Codex mới> <ảnh ra> [ngưỡng=40] [diện tích tối thiểu=1500] [nới=29] [mép=5] [hộp x0,y0,x1,y1;...]

Mặt nạ = |mới − cũ| làm mờ 4 px > ngưỡng, bỏ mảng nhỏ hơn diện tích tối thiểu, (nếu có hộp) chỉ giữ mảng có tâm trong
một hộp, nới (cỡ MaxFilter, 29 = 14 px; Kim Thiềm: dáng đứng 15 + mép 3, lưới vẽ nhỏ hơn ~2,5 lần 9 + mép 2), mép mềm. In hộp từng mảng giữ / bỏ, ghi thêm <ảnh ra>_mask.png."""
import sys

from PIL import Image, ImageChops, ImageFilter


def blobs(mask):
    """Các mảng liền (4 hướng) của mặt nạ L: [(diện tích, hộp, danh sách điểm)]."""
    W, H = mask.size
    p = mask.load()
    seen = bytearray(W * H)
    out = []
    for y in range(H):
        for x in range(W):
            if p[x, y] and not seen[y * W + x]:
                st, pts = [(x, y)], []
                seen[y * W + x] = 1
                while st:
                    cx, cy = st.pop()
                    pts.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < W and 0 <= ny < H and p[nx, ny] and not seen[ny * W + nx]:
                            seen[ny * W + nx] = 1
                            st.append((nx, ny))
                xs, ys = [q[0] for q in pts], [q[1] for q in pts]
                out.append((len(pts), (min(xs), min(ys), max(xs) + 1, max(ys) + 1), pts))
    return out


def main(old_p, new_p, out_p, thr=40, min_area=1500, grow=29, feather=5, boxes=''):
    old, new = Image.open(old_p).convert('RGBA'), Image.open(new_p).convert('RGBA')
    if old.size != new.size:
        raise SystemExit(f'cỡ khác: {old.size} {new.size}')
    d = ImageChops.difference(old.convert('RGB'), new.convert('RGB')).convert('L').filter(ImageFilter.GaussianBlur(4))
    m = d.point(lambda v: 255 if v > int(thr) else 0)
    bx = [tuple(int(v) for v in b.split(',')) for b in boxes.split(';') if b]
    keep = Image.new('L', old.size, 0)
    kp = keep.load()
    for area, box, pts in blobs(m):
        cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
        ok = area >= int(min_area) and (not bx or any(b[0] <= cx < b[2] and b[1] <= cy < b[3] for b in bx))
        if area >= 200:
            print('giữ' if ok else 'bỏ', area, box)
        if ok:
            for q in pts:
                kp[q] = 255
    keep = keep.filter(ImageFilter.MaxFilter(int(grow))).filter(ImageFilter.GaussianBlur(float(feather)))
    Image.composite(new, old, keep).save(out_p)
    keep.save(out_p[:-4] + '_mask.png')
    print(out_p, keep.getbbox())


if __name__ == '__main__':
    main(*sys.argv[1:9])
