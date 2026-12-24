"""Icon Nạp Kim: viên Kim của game (unclassified/m-kim) vẽ lại cho nét, dấu cộng đỏ góc trên phải như ui/btn_topup.

Nguồn: Codex sửa raw/nap_kim_plus/in.png (m-kim phóng 14 lần trên nền hồng) cùng plus_ref.png (btn_topup phóng 8 lần)
theo jobs/nap_kim_cong.txt; chủ game chọn lần 1. Viên Kim giữ đúng màu m-kim: không qua grade() hay tô tay.
Nút tròn: đế vàng của btn_topup, lòng nút bớt vàng (độ màu × 0,5, tối đi 5) theo ý chủ game.

  python3.13 nap_kim.py            out/nap_kim_plus/i-donate.png (menu 88) + btn_donate.png (nút tròn HUD 88)
  python3.13 nap_kim.py install    như trên + chép đè unclassified/i-donate, ui/btn_donate trong games/ (giữ .meta)
"""
import shutil
import sys

import numpy as np
from PIL import Image
from skimage import color

import icon
from cards import GA, disc, image

RUN = 1
CHROMA, DARKER = 0.5, 5
OUT = icon.HERE / 'out' / 'nap_kim_plus'


def picture():
    rgb = np.asarray(Image.open(icon.HERE / 'raw' / 'nap_kim_plus' / f'out_{RUN}.png').convert('RGB'))
    p = image(icon.key_out(rgb, np.array(icon.KEYS['magenta'])))
    return p.crop(p.getchannel('A').point(lambda v: 255 * (v > 40)).getbbox())


def centred(p, w, h, dy=0):
    k = min(w / p.width, h / p.height)
    q = icon.shrink(p, round(p.width * k), round(p.height * k))
    out = Image.new('RGBA', (88, 88))
    out.alpha_composite(q, ((88 - q.width) // 2, (88 - q.height) // 2 + dy))
    return out


def calm_disc():
    """Đế vàng của btn_topup, lòng nút (trong vành) bớt rực; vành giữ nguyên như các nút HUD khác."""
    a = disc('gold')
    y, x = np.mgrid[:88, :88]
    w = np.clip((0.74 - np.hypot(x - 43.5, y - 43.5) / 44) / 0.06, 0, 1)[..., None]
    lab = color.rgb2lab(a[..., :3] / 255)
    calm = lab * [1, CHROMA, CHROMA] - [DARKER, 0, 0]
    a[..., :3] = np.clip(color.lab2rgb(lab * (1 - w) + calm * w), 0, 1) * 255
    return image(a)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    p = picture()
    centred(p, 80, 80).save(OUT / 'i-donate.png')
    btn = calm_disc()
    btn.alpha_composite(centred(p, 58, 54, 1))
    btn.save(OUT / 'btn_donate.png')
    if 'install' in sys.argv:
        shutil.copyfile(OUT / 'i-donate.png', GA / 'unclassified/i-donate.png')
        shutil.copyfile(OUT / 'btn_donate.png', GA / 'ui/btn_donate.png')
