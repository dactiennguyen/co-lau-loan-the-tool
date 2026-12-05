"""review/usage-*.png: the new frames 9-sliced at their real drawn sizes inside a mock window (2 px per game unit), with
the game font, the existing illustrations and ui/x1 buttons, to judge them in use. Not the game's exact layout."""
from PIL import Image, ImageDraw, ImageFont
from common import *

OUT = GIFT + 'out/'; Z = 2
FONT = GA + 'fonts/ttf/barmene_bold.ttf'
B = {  # 9-slice borders of the new PNGs (PNG px)
    'gift_card': (44, 44, 44, 44), 'gift_card_on': (44, 44, 44, 44), 'gift_card_done': (44, 44, 44, 44),
    'gift_card_label': (40, 40, 0, 0), 'gift_card_label_on': (40, 40, 0, 0), 'gift_card_label_done': (40, 40, 0, 0),
    'gift_label_gold': (40, 40, 0, 0), 'gift_label_blue': (40, 40, 0, 0), 'gift_column_red': (56, 56, 56, 56),
    'gift_price_tab': (52, 52, 0, 0), 'iap_card': (40, 40, 92, 40), 'iap_card_hot': (40, 40, 92, 40), 'iap_card_off': (40, 40, 92, 40),
    'iap_ribbon': (22, 40, 0, 0), 'iap_bonus': (28, 28, 0, 0), 'gift_row': (36, 36, 36, 36), 'gift_row_dim': (36, 36, 36, 36),
    'gift_input': (30, 30, 30, 30), 'gift_cal_cell': (24, 24, 24, 24), 'gift_cal_missed': (24, 24, 24, 24), 'gift_cal_today': (24, 24, 24, 24),
    'gift_bar_track': (26, 26, 0, 0), 'gift_bar_fill': (20, 20, 0, 0),
}

def sprite(name, w, h):
    im = Image.open(OUT + name + '.png').convert('RGBA')
    b = B[name]
    if b[2] + b[3] == 0:            # horizontal-only slice: scale the whole height, then slice
        k = h * Z / im.height
        im = im.resize((max(1, round(im.width * k)), round(h * Z)), Image.LANCZOS); b = tuple(round(x * k) for x in b[:2]) + (0, 0)
    return nine(im, b, (round(w * Z), round(h * Z)))

def x1s(name, w, h, border):
    return nine(x1(name), border, (round(w), round(h))).resize((round(w * Z), round(h * Z)), Image.LANCZOS)

class Mock:
    def __init__(s, w, h, title):
        s.im = Image.new('RGBA', (w * Z, h * Z), (38, 50, 72, 255))
        s.im.alpha_composite(x1s('panel_dialog_white', w - 8, h - 8, (20, 20, 44, 20)), (4 * Z, 4 * Z))
        s.d = ImageDraw.Draw(s.im); s.text(w / 2, 22, title, 18, (255, 255, 255), stroke=(30, 70, 130))
    def put(s, im, x, y): s.im.alpha_composite(im, (round(x * Z), round(y * Z)))
    def text(s, cx, cy, t, size, fill, stroke=None):
        f = ImageFont.truetype(FONT, round(size * Z))
        s.d.text((cx * Z, cy * Z), t, font=f, fill=fill, anchor='mm', stroke_width=(2 if stroke else 0), stroke_fill=stroke)
    def art(s, path, x, y, w, h):
        a = Image.open(GA + path + '.png').convert('RGBA'); a.thumbnail((round(w * Z), round(h * Z)), Image.LANCZOS)
        s.put(a, x + (w - a.width / Z) / 2, y + (h - a.height / Z) / 2)

def online():
    m = Mock(640, 300, 'Quà Online')
    m.put(sprite('gift_label_gold', 161, 30), 24, 52); m.text(24 + 80, 67, 'Quà thăng cấp:', 15, (120, 50, 0))
    for i, (st, lv) in enumerate([('gift_card_done', 21), ('gift_card_on', 30), ('gift_card', 40), ('gift_card', 51)]):
        x = 24 + i * 150; y = 92
        m.put(sprite(st, 141, 196), x, y)
        lab = {'gift_card': 'gift_card_label', 'gift_card_on': 'gift_card_label_on', 'gift_card_done': 'gift_card_label_done'}[st]
        m.put(sprite(lab, 120, 22), x + 10.5, y + 8); m.text(x + 70.5, y + 19, 'Lv.%d' % lv, 14, (255, 255, 255), stroke=(60, 60, 60) if 'done' in st else (40, 80, 140) if st == 'gift_card' else (150, 90, 0))
        m.art('items/' + 'icons/1', x + 46, y + 80, 48, 48) if False else None
        m.put(x1s('slot_frame_gold', 47, 47, (6, 6, 6, 6)), x + 47, y + 80)
        if 'done' in st: m.art('unclassified/cal_check', x + 110, y + 166, 24, 24)
    return m.im

def checkin():
    m = Mock(640, 380, 'Điểm Danh')
    m.put(sprite('gift_card_on', 126, 176), 30, 56); m.put(sprite('gift_card_label_on', 100, 22), 43, 64); m.text(93, 75, 'Ngày 30', 14, (255, 255, 255), stroke=(150, 90, 0))
    m.art('unclassified/checkin_chest', 66, 110, 55, 53)
    m.put(sprite('gift_label_gold', 230, 32), 300, 54); m.text(415, 70, 'Quà hôm nay', 16, (120, 50, 0))
    m.put(sprite('gift_label_blue', 228, 29), 300, 96); m.text(414, 110.5, 'Danh sách mã quà', 16, (255, 255, 255), stroke=(30, 70, 130))
    m.put(sprite('gift_bar_track', 400, 26), 200, 150)
    m.put(sprite('gift_bar_fill', 400 * 9 / 28, 20), 203, 153); m.text(400, 163, '9 / 28 ngày', 14, (255, 255, 255), stroke=(30, 30, 60))
    m.put(sprite('gift_bar_track', 300, 20), 200, 190); m.put(sprite('gift_bar_fill', 120, 14), 203, 193)
    for i in range(7):
        st = 'gift_cal_missed' if i < 3 else 'gift_cal_today' if i == 5 else 'gift_cal_cell'
        x = 40 + i * 60; m.put(sprite(st, 54, 54), x, 250); m.text(x + 12, 261, str(16 + i), 12, (90, 90, 90) if 'missed' in st else (40, 60, 100))
        if i in (3, 4): m.art('unclassified/cal_check', x + 20, 270, 30, 30)
    for i in range(3):
        st = ['gift_cal_missed', 'gift_cal_cell', 'gift_cal_today'][i]; m.put(sprite(st, 46, 46), 470 + i * 52, 254)
    return m.im

def firstcharge():
    m = Mock(640, 440, 'Quà Nạp Đầu')
    for i, p in enumerate(['20K', '50K']):
        x = 40 + i * 290; y = 70
        m.put(sprite('gift_column_red', 246, 359), x, y)
        m.put(sprite('gift_price_tab', 188, 43), x + 29, y - 23.4); m.text(x + 123, y - 2, p, 18, (120, 50, 0))
        m.put(x1s('slot_frame_gold', 47, 47, (6, 6, 6, 6)), x + 72, y + 130); m.put(x1s('slot_frame_gold', 47, 47, (6, 6, 6, 6)), x + 126, y + 130)
        m.put(x1s('btn_yellow', 140.5, 34, (16, 16, 16, 16)), x + 52.6, y + 298.6); m.text(x + 123, y + 315, 'Nạp', 16, (255, 255, 255), stroke=(140, 80, 0))
    return m.im

def topup():
    m = Mock(640, 420, 'Nạp Lượng')
    for i, (st, ribbon) in enumerate([('iap_card', False), ('iap_card_hot', True), ('iap_card_off', False), ('iap_card', True)]):
        x = 24 + i * 154; y = 60; h = 332 if i < 3 else 290
        m.put(sprite(st, 142, h), x, y)
        m.text(x + 71, y + 22, 'Gói %d' % (i + 1), 15, (255, 255, 255), stroke=(60, 60, 60) if 'off' in st else (150, 90, 0) if 'hot' in st else (30, 70, 130))
        m.art('unclassified/iap_pile_%d' % (i + 1), x + 3, y + 50, 136, 110)
        m.text(x + 71, y + 180, '%d' % [16, 40, 80, 160][i], 18, (90, 60, 30))
        m.put(sprite('iap_bonus', 80, 26), x + 31, y + 200); m.text(x + 71, y + 213, '+10%', 14, (120, 50, 0))
        m.put(x1s('btn_yellow', 122, 43, (16, 16, 16, 16)), x + 10, y + h - 60); m.text(x + 71, y + h - 38.5, '20.000 đ', 15, (255, 255, 255), stroke=(140, 80, 0))
        if ribbon: m.put(sprite('iap_ribbon', 66, 22.5), x - 6, y - 6); m.text(x + 22, y + 5, 'HOT', 12, (255, 255, 255), stroke=(120, 20, 20))
    return m.im

def giftcode():
    m = Mock(640, 300, 'Giftcode')
    m.put(sprite('gift_input', 330, 54), 30, 70); m.text(195, 97, 'Nhập mã tại đây', 16, (120, 140, 170))
    m.put(sprite('gift_row', 472, 72), 30, 140); m.text(110, 160, 'MAQUAMAU1', 18, (30, 60, 110)); m.text(470, 176, 'Có thể nhập', 14, (30, 110, 40))
    m.put(sprite('gift_row_dim', 472, 72), 30, 220); m.text(110, 240, 'MAQUAMAU2', 18, (130, 130, 130)); m.text(470, 256, 'Đã nhập', 14, (130, 130, 130))
    return m.im

if __name__ == '__main__':
    for n, f in [('online', online), ('checkin', checkin), ('firstcharge', firstcharge), ('topup', topup), ('giftcode', giftcode)]:
        f().save(GIFT + 'review/usage-%s.png' % n)
