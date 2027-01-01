"""Đào Tiên Tinh, chạy trước mob_job.py build, trên lưới Codex vừa trả (codex_battle.png, codex_walk.png): thân ở lưới ngả san hô, kéo về
hồng mâm xôi của dáng đứng, giữ sáng tối. Cuống, chân, má, tia va chạm giữ nguyên. Chạy lại gần như không đổi gì thêm."""
from pathlib import Path

from PIL import Image

D = Path(__file__).resolve().parent


def pinker(p):
    r, g, b = p
    if r < 110 or r > 170 and g < 110 and b > 170 or r - g < .2 * r or g < .12 * r:      # tối, nền, kem, tia đỏ tươi
        return p
    t = (b - g) / (r - g)                                   # -1 vàng, 0 đỏ, 1 hồng tím
    w = max(0, min(1, (t + .16) / .14))                     # dưới -0,16 là cam của chân, cuống
    return (r, g, max(b, round(b + (g + .2 * (r - g) - b) * w)))


for g in ('battle', 'walk'):
    f = D / f'codex_{g}.png'
    im = Image.open(f).convert('RGB')
    im.putdata([pinker(p) for p in im.getdata()])
    im.save(f)
print('dao_tien về hồng mâm xôi')
