"""Codex inputs for the gift icon: the gift box of ui/x1/icon_quick_first_charge (cropped out of its round button) and,
as an alternative, item icon i22 (Flash item gift box), each enlarged on magenta. python3.13 prep_icon.py"""
from PIL import Image
from common import *

def place(im, k, d, canvas=(1024, 1024)):
    big = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    cv = Image.new('RGBA', canvas, (255, 0, 255, 255))
    cv.alpha_composite(big, ((canvas[0] - big.width) // 2, (canvas[1] - big.height) // 2))
    cv.convert('RGB').save(GIFT + 'raw/' + d + '/in.png')

fc = x1('icon_quick_first_charge').crop((10, 6, 54, 58))     # the box + a little of the red disc around it
for d in ('icon_fc_a', 'icon_fc_b'): place(fc, 15, d)
place(Image.open(GA + 'items/i22.png').convert('RGBA'), 8, 'icon_i22')
