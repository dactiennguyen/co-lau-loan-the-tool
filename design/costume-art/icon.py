"""icon.py: icon túi 96×96 cho 3 bộ cải trang, kiểu icon cải trang gốc 1.2.1 (i390–i392, i407): đầu + cổ áo trên thẻ.
Thẻ = khung thẻ của cải trang gốc (CARD_OF) (viền 7 điểm giữ nguyên, lòng thẻ lấy màu cột x=9 từng hàng); đầu = khung đứng (act 0.0) của
tấm đã chốt, cắt dưới cằm (STAB của posesheet.py) + COLLAR hàng, thu LANCZOS cho rộng W, đáy chạm mép trong thẻ.
  /usr/bin/python3 icon.py      -> ai/<key>/icon.png"""
from PIL import Image
from cmeta import meta, frame_img
CARDS = '/Volumes/D/TEST/co-lau-loan-the/captures/apk-1.2.1-vc11/assets/decoded/i{}.dat.png'
# thẻ theo màu, mỗi bộ một thẻ như 4 cải trang gốc (13/12): cướp biển xanh lá i390, ninja be i391, samurai tím i392
CARD_OF = {'pirate_c_s': 390, 'ninja_c_s': 391, 'samurai_c_s': 392, 'robot_6c': 392, 'dragon_3': 391}  # 22/12 Titan trắng vàng: thẻ tím; Rồng đỏ lục: thẻ be
SETS = {'pirate_c_s': (140700, 126, 84), 'ninja_c_s': (140800, 112, 84), 'samurai_c_s': (140900, 116, 94),
        'robot_6c': (141000, 96, 84), 'dragon_3': (141100, 110, 88)}  # (tấm, cằm, rộng đầu)
COLLAR, W, B = 14, 84, 7

def card(n):
    c = Image.open(CARDS.format(n)).convert('RGBA'); px = c.load(); out = c.copy(); o = out.load()
    # màu lòng thẻ từng hàng: trung vị 8 điểm sát viền hai bên (hình gốc chỉ chạm một bên ở mỗi hàng), hàng lệch hẳn
    # khỏi hai hàng kề (còn dính hình) thì nội suy
    cols = []
    for y in range(96):
        ps = [px[x, y] for x in (8, 9, 10, 11, 84, 85, 86, 87)]
        cols.append(tuple(sorted(p[i] for p in ps)[len(ps) // 2] for i in range(4)))
    d = lambda a, b: max(abs(a[i] - b[i]) for i in range(3))
    for y in range(B + 1, 96 - B - 1):
        mid = tuple((cols[y - 1][i] + cols[y + 1][i]) // 2 for i in range(4))
        if d(cols[y], mid) > 10: cols[y] = mid
    for y in range(B, 96 - B):
        for x in range(B, 96 - B): o[x, y] = cols[y]
    return out

def head(key, n, chin, W):
    m = meta(n, f'ai/{key}/pose/out/{n + 99}.meta.bytes'); im = Image.open(f'ai/{key}/pose/out/{n}.png').convert('RGBA')
    f0 = frame_img(im, m['frames'][m['acts'][0][0][0]])
    h = f0.crop((0, 0, f0.width, min(f0.height, chin + COLLAR))); h = h.crop(h.getbbox())
    s = W / h.width if h.width / W > h.height / 88 else 88 / h.height
    return h.resize((round(h.width * s), round(h.height * s)), Image.LANCZOS)

import sys
for key, (n, chin, w) in SETS.items():
    if sys.argv[1:] and key not in sys.argv[1:]: continue
    c = card(CARD_OF[key]); h = head(key, n, chin, w)
    layer = Image.new('RGBA', (96, 96)); layer.alpha_composite(h, ((96 - h.width) // 2, 96 - B + 2 - h.height))
    # đầu không tràn ra ngoài viền thẻ ở đáy
    mask = Image.new('L', (96, 96), 0); mask.paste(255, (0, 0, 96, 96 - B + 2))
    # alpha_composite, không paste(mask=): paste trộn cả kênh alpha nên mép đầu thủng ~25 % (thấy nền ô túi qua vòng 1 điểm)
    layer.putalpha(Image.composite(layer.getchannel('A'), Image.new('L', (96, 96)), mask)); c.alpha_composite(layer)
    c.save(f'ai/{key}/icon.png'); print(key, h.size)
