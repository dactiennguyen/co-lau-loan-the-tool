"""Build raw/<job>/in.png (original x1 asset 9-sliced to the new frame's proportions, enlarged, on magenta) + prompt.txt.
python3 prep.py [job ...]"""
import sys, os
from PIL import Image
from common import *

def canvas_for(w, h):
    a = w / h
    return (1536, 1024) if a > 1.3 else (1024, 1536) if a < 0.77 else (1024, 1024)

for job in (sys.argv[1:] or JOBS):
    src, border, (w, h), s = JOBS[job]
    im = x1(src)
    base = nine(im, border, (round(w / s), round(h / s)))          # original pixels, original line weight
    cw, ch = canvas_for(w, h)
    k = min(7.0, 0.78 * cw / base.width, 0.78 * ch / base.height)
    big = base.resize((round(base.width * k), round(base.height * k)), Image.LANCZOS)
    cv = Image.new('RGBA', (cw, ch), (255, 0, 255, 255))
    cv.alpha_composite(big, ((cw - big.width) // 2, (ch - big.height) // 2))
    d = GIFT + 'raw/' + job; os.makedirs(d, exist_ok=True)
    cv.convert('RGB').save(d + '/in.png')
    with open(d + '/prompt.txt', 'w') as f:
        f.write(open(GIFT + 'prompts/common.txt').read() + open(GIFT + 'prompts/' + job + '.txt').read())
    print(job, src, base.size, 'x%.2f' % k, cv.size)
