"""Codex raw/<job>/out.png -> out/<job>.jpg (1920x1080 / 1080x1920): cắt giữa đúng tỉ lệ 16:9 / 9:16 (bỏ phần Codex nối
vào dải magenta), phóng LANCZOS, báo số điểm còn màu magenta. python3.13 post.py [job ...]"""
import sys
import numpy as np
from PIL import Image
D = '/Volumes/D/TEST/co-lau-loan-the/design/ui-art/login/'
JOBS = ['splash', 'splash_portrait', 'bg_login', 'bg_login_portrait']

def post(job):
    im = Image.open(D + 'raw/' + job + '/out.png').convert('RGB')
    land = im.width > im.height
    tw, th = (1920, 1080) if land else (1080, 1920)
    if im.width / im.height > tw / th:
        w = round(im.height * tw / th); box = ((im.width - w) // 2, 0, (im.width - w) // 2 + w, im.height)
    else:
        h = round(im.width * th / tw); box = (0, (im.height - h) // 2, im.width, (im.height - h) // 2 + h)
    out = im.crop(box).resize((tw, th), Image.LANCZOS)
    a = np.asarray(out).astype(int)
    mag = ((a[..., 0] > 200) & (a[..., 2] > 200) & (a[..., 1] < 80)).sum()
    out.save(D + 'out/' + job + '.jpg', quality=92, subsampling=0)
    print(job, im.size, '->', out.size, 'magenta px', mag)

for j in sys.argv[1:] or JOBS:
    post(j)
