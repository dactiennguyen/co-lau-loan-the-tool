"""Nhà cho M16 Thiên Môn. Mỗi nhà là tổ hợp mới ghép từ mảnh của 2–3 nhà gốc khác nhau
(mái nhà này, thân nhà kia, cột, đèn, tượng, biển), không nhà nào là nguyên một nhà gốc đổi màu.
Chạy sau build_layouts.py và recolor_m16_m17.py:
  python3 design/map-art/houses_m16.py
Thêm ô vào cuối out/18.png, đặt nhà vào out/M16.bin, ghi out/houses16.png (từng nhà, nền hồng).
Xem docs/remake/map-art.md#3-vẽ-nhà."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from kitbash import (OUT, Canvas, Image, build, clear, crop, cut_at, flip, grab, line, outline, preview, rc,
                     sign)

# Bảng màu Thiên Môn: mái vàng, gỗ đỏ son, tường trắng ngà, đá trắng ánh tím (như bậc đá tileset 18).
GOLD = ('tint', 43, 0.85, 0.45, 1.12, 0.06)
GOLD_ROOF = ('tint', 41, 1.0, 0.5, 1.1, 0.07)        # mái ngói tím/xanh -> ngói vàng
BRIGHT_GOLD = ('tint', 43, 0.9, 0.35, 1.45, 0.1)       # mái xanh ô liu tối -> vàng (cần tăng sáng)
IVORY = ('rot', 5, 0.35, 1.05, 0.1)
IVORY_SOFT = ('rot', 5, 0.6, 1.0, 0.0)                 # tường vốn đã sáng: chỉ bớt vàng, giữ độ sáng
IVORY_STONE = ('tint', 38, 0.55, 0.0, 1.0, 0.0)        # đá ô liu -> đá ngà
CLOUD_STONE = ('tint', 268, 0.45, 0.07, 1.22, 0.02)
STATUE_STONE = ('tint', 268, 0.4, 0.05, 1.08, 0.0)
DARK_STONE = ('tint', 268, 0.5, 0.06, 1.05, 0.0)
CRIMSON = ('rot', -22, 1.1, 0.92, 0.0)
BROWN_TRIM = ('tint', 28, 0.8, 0.45, 0.6, 0.0)         # viền mái xanh ngọc -> gỗ nâu
GRASS = ('rot', -55, 1.0, 1.0, 0.0)                    # cỏ xanh ngọc -> xanh lục như cỏ M16
grey = lambda h, s, v: s < 0.2

# Đường cắt (đo trên ảnh grab, xem docs): y >= ranh thuộc phần dưới.
DINH_ROOF = [(0, 160), (14, 160), (50, 154), (430, 154), (466, 160), (480, 160)]   # đáy mái Đình
H7_ROOF = 108          # đáy mái nhà tròn tileset 7
PAGODA_EAVE = 316      # đáy mái dưới chùa tileset 6
MOON_ROOF = 188        # đáy mái dưới lầu cổng vòm tileset 2 (cột 290–580)
ARCH7_ROOF = 160       # đáy mái lớn cổng vòm tileset 7


def pole():
    return crop(2, (960, 864, 1056, 1056))      # cột tre treo đèn lồng tileset 2


def gate16():
    """Tam quan hai tầng: đền tileset 2 (giữ cửa chạm, cửa lưới) + tầng trên chùa tileset 6,
    hai tượng đá, hai cột đèn đá, biển THIÊN MÔN."""
    temple = rc(grab('M10', 5, 7, 68, 72), [
        (None, 25, 55, lambda h, s, v: s > 0.4 and v > 0.45, ('rot', 3, 1.08, 1.1, 0.02)),
        (None, None, None, lambda h, s, v: s < 0.16, CLOUD_STONE),
        (None, 15, 50, lambda h, s, v: s < 0.38 and v > 0.5, IVORY)])
    upper = grab('M6', 8, 12, 41, 44).crop((45, 48, 345, 241))
    cut = clear(upper, [(0, 300, 192, 193)])
    outline(upper, cut)
    upper = rc(upper, [(None, 50, 110, lambda h, s, v: s > 0.18, GOLD),
                       (None, 20, 50, lambda h, s, v: s < 0.45 and v > 0.45, IVORY)])
    statue = rc(grab('M10', 5, 7, 66, 66), [(None, 35, 95, lambda h, s, v: s < 0.5, STATUE_STONE),
                                             (None, None, None, grey, STATUE_STONE)])
    lamp = rc(crop(2, (480, 672, 576, 1056)), [(None, None, None, lambda h, s, v: s < 0.25, DARK_STONE)])
    flowers = grab('M10', 7, 7, 67, 67)
    c = Canvas(9, 5)
    c.bottom(lamp, 0).bottom(statue, 96).bottom(flowers, 96 + 40)
    c.put(upper, 192 + 240 - 150, 480 - 288 + 36 - 193)
    c.bottom(temple, 192)
    c.put(sign('THIÊN MÔN', 150), 192 + 240 - 75, 480 - 288 + 112)
    c.bottom(flip(statue), 7 * 96).bottom(flip(lamp), 8 * 96).bottom(flip(flowers), 7 * 96 - 40)
    return c.im


def hall16():
    """Chính điện: mái hai tầng của Đình tileset 1 trên thân nhà tròn tileset 7 (đèn lồng, cửa chạm),
    biển CHÍNH ĐIỆN, hai cột tre đèn lồng tileset 2."""
    roof, _, cut, _ = cut_at(grab('M1', 5, 7, 8, 12), line(480, DINH_ROOF))
    outline(roof, cut)
    rc(roof, [(None, 335, 20, lambda h, s, v: v > 0.2, GOLD_ROOF),
              (None, 140, 200, None, BROWN_TRIM)])
    _, body, _, _ = cut_at(grab('M14', 9, 11, 33, 37), [H7_ROOF] * 480)
    rc(body, [(None, 150, 200, lambda h, s, v: s > 0.2, GOLD),
              (None, 20, 50, lambda h, s, v: s < 0.5 and v > 0.55, IVORY_SOFT)])
    c = Canvas(7, 4)
    top = 384 - (288 - H7_ROOF) - 141      # đáy mái Đình (y 154) phủ 13 pixel đầu thân, che hàng đầu kèo
    c.put(body, 96, 384 - 288)
    c.put(roof, 96, top)
    c.put(sign('CHÍNH ĐIỆN', 128, 17), 96 + 240 - 64, 384 - 180 + 2)
    c.bottom(pole(), 0).bottom(flip(pole()), 6 * 96)
    return c.im


def library16():
    """Tàng Kinh Các: mái vàng quả cầu, cột đỏ, bệ đá của đền tileset 2, giữa là thân tầng dưới chùa
    tileset 6 (cửa đỏ, đèn lồng, hoa văn chữ triện); cột kéo cao thêm EXT pixel cho vừa thân chùa."""
    t = rc(grab('M10', 5, 7, 68, 72), [
        (None, 25, 55, lambda h, s, v: s > 0.4 and v > 0.45, ('rot', 3, 1.08, 1.1, 0.02)),
        (None, None, None, lambda h, s, v: s < 0.16, CLOUD_STONE)])
    clear(t, [(86, 394, 133, 258)])          # giữ mép tường gỗ hai bên, bỏ cửa lưới và cửa giữa
    EXT = 37
    tall = Image.new('RGBA', (480, 288 + EXT))
    tall.alpha_composite(t.crop((0, 0, 480, 133)), (0, 0))
    # kéo giãn dải cột theo chiều dọc (cột hơi nghiêng nên lặp đoạn sẽ gãy khúc)
    tall.alpha_composite(t.crop((0, 133, 480, 258)).resize((480, 125 + EXT), Image.LANCZOS), (0, 133))
    tall.alpha_composite(t.crop((0, 258, 480, 288)), (0, 258 + EXT))
    _, body, _, cut = cut_at(grab('M6', 8, 12, 41, 44), [PAGODA_EAVE] * 384)
    outline(body, cut)
    clear(body, [(0, 38, 0, 480), (348, 384, 0, 480)])                     # bỏ cỏ hai bên
    body = rc(body.crop((0, PAGODA_EAVE, 384, 478)), [
        (None, 60, 110, lambda h, s, v: s > 0.2, GOLD),
        (None, 25, 55, lambda h, s, v: s < 0.45 and v > 0.45, IVORY)])
    y0 = 384 - 288 - EXT
    c = Canvas(5, 4)
    c.put(tall, 0, y0)
    c.put(body, 47, y0 + 133)
    c.put(tall.crop((0, 0, 480, 133)), 0, y0)                               # mái phủ lên đỉnh thân
    c.put(sign('TÀNG KINH CÁC', 150, 15), 240 - 75, y0 + 133 - 4)
    return c.im


def moon16():
    """Lầu Nguyệt: vòm và cầu đá lan can của lầu tileset 2, mái là hai tầng mái của cổng vòm tileset 7,
    biển LẦU NGUYỆT trên mặt cầu."""
    _, base, _, cut = cut_at(grab('M10', 16, 19, 119, 127), [0] * 290 + [MOON_ROOF] * 290 + [0] * 284)
    outline(base, cut)
    roof, _, cut, _ = cut_at(grab('M14', 7, 9, 66, 69), [ARCH7_ROOF] * 384)
    outline(roof, cut)
    rc(roof, [(None, 0, 25, lambda h, s, v: s > 0.3, CRIMSON),
              (None, 40, 95, None, IVORY_STONE)])
    c = Canvas(9, 4)
    c.put(base, 0, 0)
    c.put(roof, 432 - 195, MOON_ROOF + 4 - ARCH7_ROOF)
    c.put(sign('LẦU NGUYỆT', 130, 16), 432 - 65, 338)
    return c.im


def cloud16():
    """Cổng Vân: thân cổng vòm tileset 7 (cả hai mái nhỏ hai bên), trên là mái hai tầng của lầu tileset 2."""
    roof, _, cut, _ = cut_at(grab('M10', 16, 19, 119, 127), [0] * 290 + [MOON_ROOF] * 290 + [0] * 284)
    outline(roof, cut)
    roof = rc(roof.crop((290, 0, 580, MOON_ROOF)), [(None, 48, 110, lambda h, s, v: s > 0.18, BRIGHT_GOLD)])
    _, body, _, cut = cut_at(grab('M14', 7, 9, 66, 69), [ARCH7_ROOF] * 384)
    outline(body, cut)
    rc(body, [(None, 0, 25, lambda h, s, v: s > 0.3, CRIMSON),
              (None, 40, 95, lambda h, s, v: s < 0.5, IVORY_STONE),
              (None, 150, 200, None, GRASS)])
    c = Canvas(4, 4)
    c.put(body, 0, 96)
    c.put(roof, 195 - 144, 96 + 165 - MOON_ROOF)
    return c.im


if __name__ == '__main__':
    OUT.mkdir(exist_ok=True)
    m16 = {'gate': gate16(), 'hall': hall16(), 'library': library16(), 'moon': moon16(), 'cloud': cloud16()}
    preview(list(m16.values()), OUT / 'houses16.png')
    # (nhà, hàng đáy = hàng ngay trên mặt đất, cột trái)
    build('M16', 18, m16, [('gate', 25, 8), ('hall', 25, 28), ('moon', 25, 65), ('library', 12, 66),
                           ('library', 25, 147), ('cloud', 25, 122)], 11, (672, 1344))
