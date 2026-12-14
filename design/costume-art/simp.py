"""simp.py <key> <design_n>: dựng ai/<key>_s/ để Codex vẽ lại hình mẫu đứng gọn hơn (chủ game 13/12: nét vẫn mờ ở cỡ thật).
grid_in.png = ai/<key>/codex_<n>.png; ref.png = 2 cải trang gốc 140200 + 140300 khung đứng phóng to làm mẫu mức chi tiết."""
import sys, os, shutil
from PIL import Image
from cmeta import *
from post import TPL
key, dn = sys.argv[1], int(sys.argv[2]); sheet, bg = TPL[key]; D = f'ai/{key}_s'
os.makedirs(D, exist_ok=True); shutil.copy(f'ai/{key}/codex_{dn}.png', f'{D}/grid_in.png')
ref = Image.new('RGBA', (1024, 1024), bg + (255,))
for i, n in enumerate((140200, 140300)):
    m = meta(n); im = Image.open(SRC / f'{n}.dat.png').convert('RGBA'); f = frame_img(im, m['frames'][m['acts'][0][0][0]])
    f = f.crop(f.getbbox()); s = 860 / f.height; f = f.resize((round(f.width * s), 860), Image.LANCZOS)
    ref.alpha_composite(f, (i * 512 + (512 - f.width) // 2, 1024 - 60 - 860))
ref.convert('RGB').save(f'{D}/ref.png')
bgname = 'flat green #00FF00' if bg == (0, 255, 0) else 'flat magenta #FF00FF'
open(f'{D}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a full-body chibi COSTUME character (standing) for a 2D side-view mobile RPG, on a {bgname} background. ref.png shows two ORIGINAL costume sprites from the same game, enlarged: they look sharp and clean in the game because they use big simple shapes, a big head and very few small details.

REDRAW the character of grid_in.png as a clean small-game sprite with the SAME level of simplicity as ref.png. Keep its identity: the same costume pieces, the same colours, the same hat / hood shape, the same face features (eye patch, mask, glowing eyes, scar), the same standing pose facing the same way, the same position and total height on the canvas. Change only how it is drawn:
- Big head like ref.png: the head (with the hair, without the hat) about 40-45 % of the figure height; short simple body and limbs; big clear eyes.
- Big clean shapes. REMOVE every tiny detail: no chains, no small buttons or studs, no stitching, no thin stripes, no small jewels, no fine hair strands, no small tears. Hair = 5-7 big smooth locks. An emblem becomes one bold simple shape. At most 2-3 big folds per piece of cloth; long cloth parts (coat tails, scarf, haori) become a few big smooth pointed shapes.
- One thick, smooth, even dark outline (about 12 px at this size) around the whole figure and every big part, a dark shade of each part's colour; inner lines thick too (about 5 px) and only where big parts meet.
- Shading like ref.png: each shape has 2-3 soft tones and one clean highlight; smooth, no texture.
- Everything must still read clearly when the image is shrunk to 1/5 of its size.
NO grain, NO noise, NO blur, NO specks, NO smoke, NO particles, NO weapon, no ground shadow, no text. Keep the {bgname} background everywhere outside the figure.
""")
print(D)
