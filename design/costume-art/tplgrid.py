"""tplgrid.py <key> <design_n>: 27 dáng của bộ cải trang mới, vẽ thẳng theo cách đã được duyệt cho 3 bộ đầu (16/12) thay vì pose.py
rồi sửa từng khung: mỗi ô là khung cùng số của cải trang gốc (tấm mẫu TPL) làm mẫu dáng tay chân, có vòng đỏ ở khe cán vũ khí
(redo_pose.TARGET, RUN_GRIP) để tay phải nắm đúng chỗ vũ khí vẽ đè; 6 bước chạy chung một lưới, 4 bước leo chung một lưới
(5.3 = 5.1 gốc lật ngang). Ra ai/<key>/pose/g0..g4/grid_in.png + grid_prompt.txt + layout.json, cùng dạng pose.py, nên
codex_pose.sh và posesheet.py dùng được như cũ. Chạy: ./codex_pose.sh <key> <g> <n>, rồi posesheet.py <key> <tấm> 0=n ...
Khung 0.1 (thở) posesheet dựng từ 0.0 (STAB), không vẽ."""
import json
import os
import sys
from PIL import Image, ImageDraw
from cmeta import SRC, meta, frame_img
from post import TPL
from sheet import lower_cx
from redo_pose import TARGET, RUN_GRIP, HELD

CW, CH, COLS, ROWS, GROUND = 384, 512, 4, 2, 470
STAND = {0: dict(grip=(122, 124), guide="standing idle, relaxed, the sword hand low at the right hip, the other arm hanging loose",
                 extra="The face looks toward the LEFT like cell 1.")}
T = {**STAND, **TARGET}
# chi tiết sau lưng mà mặt trước chỉ thấy một góc (22/12: Titan leo thang mất ống xả)
BACK = {'robot_6c': "Seen from behind, OUR character wears on the upper back a white armoured backpack plate with gold trim, and from it TWO short thick RED exhaust pipes with gold rims stick straight up side by side (the same red pipes that peek out behind the right shoulder in cell 1), clearly visible between the shoulders, their open gold tops just under the back of the helmet. The orange furnace core is on the chest only and is NOT seen from behind."}
GRIDS = [('run', [2, 3, 4, 5, 6, 7]), ('tpl', [8, 9, 10, 11, 12, 13]), ('tpl', [14, 15, 16, 24, 25, 26]),
         ('tpl', [0, 21, 22, 23]), ('climb', [17, 18, 19, 20])]

key, dn = sys.argv[1], sys.argv[2]
sheet, bg = TPL[key]
bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
m = meta(sheet)
img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
ref = Image.open(f'ai/{key}/key_{dn}.png')
ref = ref.crop(hb(ref))
f0 = Image.open(f'ai/{key}/f0_{dn}.png')
fb = hb(f0)
H2 = (fb[3] - fb[1]) * 2
ref = ref.resize((round(ref.width * H2 / ref.height), H2), Image.LANCZOS)
assert ref.width <= CW - 8, ref.size
b0 = hb(frame_img(img, m['frames'][m['acts'][0][0][0]]))
k = (H2 / 2) / (b0[3] - b0[1])
s = 2
step = {f_: (dx, dy) for steps in m['acts'] for f_, dx, dy in steps}

HEAD = f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a {COLS}x{ROWS} grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (top left) contains our full-body chibi COSTUME character from a 2D side-view mobile RPG, standing: the design reference. Keep cell 1 exactly as it is."""
TAIL = f"""Rendering EXACTLY like cell 1: big clean shapes, one smooth even dark outline around every big part, inner lines only where big parts meet, soft shading and one clean highlight per shape. Do NOT add any detail that cell 1 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO motion lines, NO weapon, no ground shadow, no grid lines, no text, no numbers. Every figure stays fully inside its own cell. Keep the flat {bgname} background everywhere outside the figures, also in the small gaps between arm, body and cloth."""


def guided(out, c, fi, flip=False, ring=True):
    """khung fi của gốc vào ô c: nắm tay gốc trùng vòng đỏ (toạ độ tính từ chân + tâm thân dưới như posesheet đặt khung)."""
    x0, y0 = (c % COLS) * CW, (c // COLS) * CH
    fr = frame_img(img, m['frames'][fi])
    if flip:
        fr = fr.transpose(Image.FLIP_LEFT_RIGHT)
    if not ring:
        fr = fr.crop(hb(fr))
        fr = fr.resize((round(fr.width * s * k), round(fr.height * s * k)), Image.LANCZOS)
        out.alpha_composite(fr, (x0 + (CW - fr.width) // 2, y0 + GROUND - fr.height))
        return
    st = step[fi]
    tcx, tby = lower_cx(fr)
    fx, fy = st[0] + tcx, st[1] + tby
    g = T[fi]['grip'] if fi in T else RUN_GRIP[fi]
    rg = (round(x0 + CW // 2 + (g[0] - fx) * s), round(y0 + GROUND + (g[1] - fy) * s))
    big = fr.resize((round(fr.width * s * k), round(fr.height * s * k)), Image.LANCZOS)
    out.alpha_composite(big, (round(rg[0] - (g[0] - st[0]) * s * k), round(rg[1] - (g[1] - st[1]) * s * k)))
    ImageDraw.Draw(out).ellipse((rg[0] - 9, rg[1] - 9, rg[0] + 9, rg[1] + 9), outline=(255, 0, 0, 255), width=3)


lay = dict(CW=CW, CH=CH, COLS=COLS, GROUND=GROUND, refH=H2, grids=[])
for gi, (kind, fis) in enumerate(GRIDS):
    d = f'ai/{key}/pose/g{gi}'
    os.makedirs(d, exist_ok=True)
    out = Image.new('RGBA', (COLS * CW, ROWS * CH), bg + (255,))
    out.alpha_composite(ref, ((CW - ref.width) // 2, GROUND - ref.height))
    n = len(fis)
    empty = [c + 1 for c in range(n + 1, COLS * ROWS)]
    empty_txt = f" Cells {', '.join(map(str, empty))} stay empty." if empty else ''
    if kind == 'run':
        for j, fi in enumerate(fis):
            guided(out, j + 1, fi)
        body = f"""{empty_txt}

Cells 2 to 7 contain a DIFFERENT character used only as a POSE GUIDE: the 6 steps of a run cycle toward the LEFT while carrying a sword that trails behind (the sword is drawn separately in the game, so it is not shown). In every one of these 6 cells replace the guide completely with OUR character from cell 1 in the same pose as the guide in that cell: the upper body leaning forward to the LEFT, the same leg and foot positions, both feet drawn in every cell.

MOST IMPORTANT, the sword arm: exactly like the guide, the arm on the RIGHT side of the picture is stretched BACKWARD, away from the body, to the right: shoulder, arm, wrist and a closed fist are ALL clearly visible on flat background behind the back, the fist centred exactly in the RED RING, the arm almost horizontal, pointing slightly down. It is NOT bent, NOT in front of the body, NOT hidden behind cloth, hair or a cape; capes, hair and cloth stay above or below this arm and never cover the arm or the fist. This arm and fist are IDENTICAL in all 6 cells. The other arm stays close to the chest, mostly hidden, like the guide.

The face looks toward the LEFT like cell 1, the head is identical in all 6 cells (same size, same tilt). Nothing of the guide character's clothes, hat or colours may remain, and the red rings must be gone. Same design as cell 1: costume, every part, colours, emblems, hair, face, eyes, head size and body proportions."""
    elif kind == 'climb':
        for j, fi in enumerate(fis):
            guided(out, j + 1, 18 if fi == 20 else fi, flip=fi == 20, ring=False)
        body = f"""{empty_txt}

Cells 2 to 5 contain a DIFFERENT character used only as a POSE GUIDE: climbing a ladder, seen from BEHIND (the ladder is drawn separately in the game, so it is not shown). In each of these 4 cells replace the guide completely with OUR character of cell 1 seen from BEHIND (back view: the back of the head, hair, helmet, cape and armour from behind, the face not visible), in EXACTLY the arm and leg pose of the guide in that cell:{(' ' + BACK[key]) if key in BACK else ''}
- Cell 2, resting still: standing straight, BOTH arms hanging down at the sides, both fists low beside the hips, both feet together on the same ground line.
- Cell 3, climbing step: the arm on the RIGHT side of the picture reaches UP, its fist beside the head at ear height; the arm on the LEFT side is bent, its fist at shoulder height, clearly lower than the other; the foot on the RIGHT side is lifted one step, the foot on the LEFT side carries the weight.
- Cell 4, passing step: the arm on the RIGHT side has come halfway down, its fist at shoulder height; the arm on the LEFT side is low, its fist at chest height; the foot on the RIGHT side is lifted only a little.
- Cell 5, the mirror of the climbing step: the arm on the LEFT side of the picture reaches UP, its fist beside the head at ear height; the arm on the RIGHT side is bent, its fist at shoulder height, clearly lower; the foot on the LEFT side is lifted one step, the foot on the RIGHT side carries the weight.

Exactly two arms and two legs in every cell, each arm joined to its own shoulder, every fist fully visible. The lifted leg is lifted only a little, like the guide. Head, body, size and costume are IDENTICAL in cells 2 to 5; only arms, legs and the hem of the clothes change. Nothing of the guide character's clothes, hat, hair or colours may remain."""
    else:
        lines = []
        for j, fi in enumerate(fis):
            guided(out, j + 1, fi)
            lines.append(f"- Cell {j + 2}: {T[fi]['guide']}. {T[fi]['extra']}")
        body = f"""{empty_txt}

Cells 2 to {n + 1} each contain a DIFFERENT character used only as a POSE GUIDE (the sword is drawn separately in the game, so no sword is shown). In every one of these cells replace the guide completely with OUR character from cell 1 in EXACTLY the same pose as the guide in that cell: the same body angle and twist, the same head position and tilt, the same arms, legs, knees and feet positions; {HELD}.
{chr(10).join(lines)}

Nothing of the guide character's clothes, hat or colours may remain, and the red rings must be gone. Same design as cell 1 in every cell: costume, every part, colours, emblems, hair, face, eyes, head size and body proportions."""
    out.convert('RGB').save(f'{d}/grid_in.png')
    open(f'{d}/grid_prompt.txt', 'w').write(f'{HEAD}{body}\n\n{TAIL}\n')
    lay['grids'].append(fis)
# khung 0.1 (thở): posesheet dựng từ 0.0 (STAB); vẫn cần một ô trong lưới: dùng ô của 0.0
lay['grids'][3] = [0, 21, 22, 23]
json.dump(lay, open(f'ai/{key}/pose/layout.json', 'w'))
print(key, 'k', round(k, 3), 'ref', ref.size)
