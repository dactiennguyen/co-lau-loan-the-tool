"""Khe tay của vũ khí 151 ở khung leo thang (docs/remake/gear-151-art.md): hình gốc chừa một khe giữa cán và mẩu đuôi cho nắm tay,
nhưng lúc leo thang nhân vật quay lưng, không có tay che khe nên cán trông bị đứt. join() dời mẩu đuôi sát vào cán.

frames.py của món gọi grip.join(i, ảnh, góc) ngay sau khi dựng khung i (trước clean151, nên viền được tô liền). Nay chỉ Nhật Nguyệt
Luân dùng: các món cán kiếm có cán liền sẵn (haft.py, yen_nguyet/scripts/shaft.py).

Món có cán liền không có khe sẵn: hold() khoét cán theo nắm tay của từng dáng để tay nằm
trước cán, và cho đuôi cán khuất sau đầu ở các dáng đuôi chĩa về phía mặt."""
from PIL import Image, ImageChops, ImageFilter

import compose as C

SOLID = 60          # alpha từ mức này là có hình (dưới đó là mép mềm)

# món (thư mục trong ai/) -> {khung: mẩu đuôi dời (x, y) điểm ảnh tấm}
JOIN = {
    'nhat_nguyet_luan': {11: (-14, 2)},
}

FACE = 60300
HATS = (98000, 95100, 99200, 94900, 94300)      # nón 101 và 151: chỗ nào quá nửa số nón che thì coi là đầu


def pieces(alpha):
    """Các mảnh liền nhau (8 hướng) của ảnh alpha, mảnh to trước."""
    w, h = alpha.size
    px, seen, out = alpha.load(), bytearray(w * h), []
    for y in range(h):
        for x in range(w):
            if seen[y * w + x] or px[x, y] < SOLID:
                continue
            seen[y * w + x] = 1
            stack, points = [(x, y)], []
            while stack:
                cx, cy = stack.pop()
                points.append((cx, cy))
                for nx in range(max(0, cx - 1), min(w, cx + 2)):
                    for ny in range(max(0, cy - 1), min(h, cy + 2)):
                        if not seen[ny * w + nx] and px[nx, ny] >= SOLID:
                            seen[ny * w + nx] = 1
                            stack.append((nx, ny))
            out.append(points)
    return sorted(out, key=len, reverse=True)


def mask(size, points):
    m = Image.new('L', size)
    px = m.load()
    for p in points:
        px[p] = 255
    return m


def join(key, frame, image, corner):
    """Khung của frames.py (ảnh, góc so với khung khuôn) với mẩu đuôi đã dời; khung không có trong JOIN thì trả nguyên."""
    move = JOIN.get(key, {}).get(frame)
    if move is None:
        return image, corner
    head, stub = pieces(image.getchannel('A'))[:2]
    # mép mềm quanh mẩu đuôi đi theo nó, trừ phần sát cán
    near = ImageChops.subtract(mask(image.size, stub).filter(ImageFilter.MaxFilter(5)), mask(image.size, head).filter(ImageFilter.MaxFilter(3)))
    near = ImageChops.lighter(near, mask(image.size, stub))
    clear = Image.new('RGBA', image.size)
    tail, rest = Image.composite(image, clear, near), Image.composite(clear, image, near)
    dx, dy = move
    left, top = min(0, dx), min(0, dy)
    out = Image.new('RGBA', (image.width + abs(dx), image.height + abs(dy)))
    out.alpha_composite(tail, (dx - left, dy - top))
    out.alpha_composite(rest, (-left, -top))
    box = out.getbbox()
    return out.crop(box), (corner[0] + left + box[0], corner[1] + top + box[1])


def first_step(template, frame):
    """(động tác, bước, dx, dy) đầu tiên dùng khung này của khuôn."""
    return next((a, s, st[1], st[2]) for a, steps in enumerate(C.meta(template)[1]) for s, st in enumerate(steps) if st[0] == frame)


def head_mask(template, frame, size, corner):
    """Bóng đầu (mặt và nón, tóc) ở bước đầu tiên dùng khung này, đặt vào khung của ảnh vũ khí."""
    action, step, dx, dy = first_step(template, frame)

    def layer(n):
        frames, acts, sheet, _ = C.meta(n)
        f, x, y = acts[action][min(step, len(acts[action]) - 1)]
        u, v, w, h = frames[f]
        m = Image.new('L', size)
        m.paste(sheet.crop((u, v, u + w, v + h)).getchannel('A').point(lambda p: 255 if p >= SOLID else 0),
                (x - dx - corner[0], y - dy - corner[1]))
        return m

    votes = Image.new('L', size)
    for n in HATS:
        votes = ImageChops.add(votes, layer(n).point(lambda p: 1 if p else 0))
    return ImageChops.lighter(layer(FACE), votes.point(lambda p: 255 if p * 2 > len(HATS) else 0))


HAND = 140800       # Ninja Trảm Phong: tấm cả người duy nhất có bàn tay trần tách hẳn khỏi tay áo, cùng chỗ với tay của thân 99000
CRUMB = 40          # mẩu nhỏ hơn chừng này điểm là vụn, bỏ
REACH = 22          # nắm tay ở cách khe tay của khuôn không quá chừng này


def skin(p):
    r, g, b, a = p
    return a >= SOLID and r > 215 and 140 < g < 235 and 95 < b < 205 and r - b > 45


def fist_mask(template, frame, size, corner, near):
    """Bóng nắm tay phải (da và viền) ở bước đầu tiên dùng khung này; near = khe tay của khuôn trong toạ độ khung khuôn."""
    action, step, dx, dy = first_step(template, frame)
    frames, acts, sheet, _ = C.meta(HAND)
    f, x, y = acts[action][min(step, len(acts[action]) - 1)]
    u, v, w, h = frames[f]
    hand = sheet.crop((u, v, u + w, v + h))
    alpha = Image.new('L', hand.size)
    alpha.putdata([255 if skin(p) else 0 for p in hand.getdata()])
    cx, cy = near[0] + dx - x, near[1] + dy - y

    def away(points):
        return min((px - cx) ** 2 + (py - cy) ** 2 for px, py in points)

    blobs = [b for b in pieces(alpha) if len(b) >= 40 and away(b) <= REACH ** 2]
    fist = max(blobs, key=len)
    out = Image.new('L', size)
    # kín các nét ngón tay rồi nới ra hết đường viền
    body = mask(hand.size, fist).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(3))
    out.paste(body, (x - dx - corner[0], y - dy - corner[1]))
    return out


def keep(alpha, chosen):
    """Chỉ giữ các mảnh đã chọn cùng mép mềm quanh chúng."""
    body = mask(alpha.size, [p for piece in chosen for p in piece]).filter(ImageFilter.MaxFilter(3))
    return ImageChops.multiply(alpha, body)


def trim(alpha, fist):
    """Bỏ sợi mảnh dưới 3 điểm còn lẹm quanh nắm tay (mép cán nhô qua mép tay)."""
    solid = alpha.point(lambda v: 255 if v >= SOLID else 0)
    thick = solid.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(5))
    beside = fist.filter(ImageFilter.MaxFilter(5))
    return ImageChops.multiply(alpha, ImageChops.lighter(thick, ImageChops.invert(beside)))


def hold(template, frame, image, corner, near, to_face, fist=None):
    """Cán dài trong tay: khoét theo nắm tay (lớp vũ khí vẽ đè lên thân, có lỗ này thì tay hiện ra trước cán); to_face: đuôi cán
    chĩa về mặt thì phần nằm trên đầu khuất ra sau đầu, và chỉ giữ khúc còn dính nắm tay. fist: bóng nắm tay khác (haft.fist), mặc định là fist_mask."""
    fist = fist or fist_mask(template, frame, image.size, corner, near)
    alpha = trim(ImageChops.multiply(image.getchannel('A'), ImageChops.invert(fist)), fist)
    blade, *rest = [p for p in pieces(alpha) if len(p) >= CRUMB]
    if to_face:
        tail = mask(image.size, [p for piece in rest for p in piece]).filter(ImageFilter.MaxFilter(3))
        hidden = ImageChops.multiply(tail, head_mask(template, frame, image.size, corner))
        alpha = ImageChops.multiply(alpha, ImageChops.invert(hidden))
        beside = fist.filter(ImageFilter.MaxFilter(7)).load()
        blade, *rest = [p for p in pieces(alpha) if len(p) >= CRUMB]
        rest = [piece for piece in rest if any(beside[p] for p in piece)]
    out = image.copy()
    out.putalpha(keep(alpha, [blade, *rest]))
    box = out.getbbox()
    return out.crop(box), (corner[0] + box[0], corner[1] + box[1])
