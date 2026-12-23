"""stand.py <key> <desc.txt>: dựng ai/<key>/ để Codex vẽ hình mẫu đứng của một bộ cải trang mới, vẽ thẳng ở mức gọn của cải trang
gốc (bài học simp.py, 13/12) và cách tô của soft.py (16/12), thay vì vẽ chi tiết rồi mới gọn lại.
grid_in.png = khung đứng của tấm mẫu (ai/templates.txt) phóng to trên nền tách; ref.png = 140200 + 140600 khung đứng làm mẫu mức chi tiết
và cách tô. Chạy Codex: ./codex_ref.sh <key> <n>. Rồi post.py <key> <n> để khớp vào khung 0."""
import os
import sys
from PIL import Image
from cmeta import SRC, meta, frame_img
from post import TPL

key, desc = sys.argv[1], open(sys.argv[2]).read().strip()
FIERCE = '--fierce' in sys.argv   # chủ game 22/12: robot, viking lượt 1 "hiền quá, không có nét gì đặc sắc"
sheet, bg = TPL[key]
D = f'ai/{key}'
os.makedirs(D, exist_ok=True)


def stand(n, h):
    m = meta(n)
    f = frame_img(Image.open(SRC / f'{n}.dat.png').convert('RGBA'), m['frames'][m['acts'][0][0][0]])
    f = f.crop(f.getbbox())
    return f.resize((round(f.width * h / f.height), h), Image.LANCZOS)


g = Image.new('RGBA', (1024, 1536), bg + (255,))
f = stand(sheet, 1300)
g.alpha_composite(f, ((1024 - f.width) // 2, 1536 - 90 - f.height))
g.convert('RGB').save(f'{D}/grid_in.png')
ref = Image.new('RGBA', (1024, 1024), bg + (255,))
for i, n in enumerate((140200, 140600)):
    f = stand(n, 860)
    ref.alpha_composite(f, (i * 512 + (512 - f.width) // 2, 1024 - 60 - f.height))
ref.convert('RGB').save(f'{D}/ref.png')

bgname = 'flat green #00FF00' if bg == (0, 255, 0) else 'flat magenta #FF00FF'
FACE = ('FIERCE, EDGY, badass look, NOT cute and NOT friendly: sharp narrow angled eyes with a cold glare, heavy frowning brows, '
        'a grim mouth, a snarl or a cocky smirk; the costume has ONE bold signature feature that makes it recognisable at a glance, '
        'sharp angular armour cuts, pointed tips, a striking silhouette; a few softly glowing accents (eyes, runes or a core) are allowed, '
        'never neon tubes; long tattered cloth parts flow back in big clean pointed shapes.' if FIERCE else
        'Cool, confident face: clear eyes with a sharp highlight, straight brows, a small smile or a calm look; not a baby face.')
open(f'{D}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is the standing frame of a full-body chibi COSTUME sprite from a 2D side-view mobile RPG, drawn large on a {bgname} background. In the game a costume replaces the whole character: hair, face, clothes and shoes are all part of this one drawing. ref.png shows two ORIGINAL costume sprites of the same game, enlarged: copy their level of detail and their way of painting exactly.

Redraw grid_in.png as the NEW costume described below. Keep EXACTLY the same pose, body proportions, head size and position, facing direction (facing LEFT), feet position and overall size, so the new drawing can replace this frame. The arms hang relaxed; nothing in the hands.

NEW COSTUME:
{desc}

How to draw it (like ref.png):
- Big head: the head about 40-45 % of the figure height; short simple body and limbs. {FACE}
- Big clean shapes. No tiny details: no chains, no small buttons, rivets or studs, no stitching, no thin stripes, no small jewels, no fine hair strands, no thin dangling strings. An emblem is one bold simple shape. At most 2-3 big folds per piece of cloth; fur is a few big smooth tufts, not hairs. Everything must read clearly when the image is shrunk to 1/8 of its size.
- Outline: ONE thin, smooth dark brown-black line around the figure (a warm dark brown, never cold pure black), thinner inner lines only where big parts meet. No double outline.
- Paint: soft airbrushed shadows inside every shape (darker on one side, gently lighter on the other), warm reddish-brown shade on skin, one small soft highlight per big shape; warm antique gold or bronze, never lemon yellow; colours rich but not neon. No flat plastic fills, no vinyl gloss, no glowing neon lines.
NO grain, NO noise, NO texture, NO blur, NO specks, NO smoke, NO particles, NO weapon, no ground shadow, no text, no frame. Original design.

Keep the {bgname} background everywhere outside the character and do not use that colour anywhere on the character.
""")
print(D)
