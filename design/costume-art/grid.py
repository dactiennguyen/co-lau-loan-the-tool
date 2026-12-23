"""grid.py <key> <master_n>: lưới 3x2 (6 khung gốc / lưới, x2) cho Codex -> ai/<key>/sheet/g<i>/grid_in.png, design.png, grid_prompt.txt"""
import sys, json, os
from PIL import Image
from cmeta import *
from post import TPL
S = 2.0; CW = CH = 512; COLS, ROWS = 3, 2
key, mn = sys.argv[1], sys.argv[2]
sheet, bg = TPL[key]
m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
n = len(m['frames']); per = COLS * ROWS
bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
desc = open(f'ai/{key}/desc.txt').read()
lay = []
for g in range((n + per - 1) // per):
    d = f'ai/{key}/sheet/g{g}'; os.makedirs(d, exist_ok=True)
    c = Image.new('RGBA', (COLS * CW, ROWS * CH), bg + (255,))
    for j, fi in enumerate(range(g * per, min(n, (g + 1) * per))):
        f = frame_img(img, m['frames'][fi]); f2 = f.resize((round(f.width * S), round(f.height * S)), Image.LANCZOS)
        ox = (j % COLS) * CW + (CW - f2.width) // 2; oy = (j // COLS) * CH + (CH - f2.height) // 2
        c.alpha_composite(f2, (ox, oy)); lay.append(dict(frame=fi, grid=g, ox=ox, oy=oy, w=f2.width, h=f2.height))
    c.convert('RGB').save(f'{d}/grid_in.png')
    Image.open(f'ai/{key}/codex_{mn}.png').convert('RGB').save(f'{d}/design.png')
    k = min(n, (g + 1) * per) - g * per
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Two input images are attached:
- grid_in.png: {k} frames of the animation of an ORIGINAL full-body chibi costume sprite from a 2D side-view mobile RPG, one frame per cell of a {COLS}x{ROWS} grid (cells {CW}x{CH} px), on a flat {bgname} background. Frames show standing, running, attacking, jumping, hurt and other poses; some show the character from the side or from the back.
- design.png: the NEW costume design, one standing frame.

Edit grid_in.png: redraw EVERY figure in the grid as the NEW costume from design.png. For each figure keep EXACTLY the same pose, limb positions, head tilt, facing direction, position and size in its cell, so each cell can replace the original frame of the animation. When a figure is seen from the side or the back, draw the matching side or back view of the new costume. Keep the new costume identical in every frame: same hat/hood, hair, face, mask, colours, emblems, belt, coat or scarf shapes, same proportions and outline as design.png. Long cloth parts (coat tails, scarf, ribbons) follow the motion of the pose but keep their shape and size. Every figure stays inside its own cell; nothing crosses into another cell.

The new costume: {desc}
Rendering as in design.png: one thick, smooth, even dark outline around every shape, thin inner lines, clean cel shading with smooth gradients, crisp highlights. NO grain, NO noise, NO texture, NO blur, NO specks, NO smoke, NO particles, NO weapon in the hands, no ground shadow, no grid lines, no text. Keep the flat {bgname} background everywhere outside the figures.
""")
json.dump(dict(S=S, CW=CW, CH=CH, cells=lay), open(f'ai/{key}/sheet/layout.json', 'w'), indent=1)
print(key, 'grids', g + 1)
