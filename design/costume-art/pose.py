"""pose.py <key> <design_n>: động tác RIÊNG (không chép khung app cũ), cùng 10 động tác / 27 khung như .meta gốc.
Lưới 4x2 (ô 384x512): ô 0 = bản thiết kế đứng (mẫu trang phục + cỡ + mặt đất), ô 1..7 = dáng mới."""
import sys, os, json
from PIL import Image
from post import TPL
POSES = [
 # 0 đứng (2 bước)
 "idle stance: standing relaxed and confident, feet shoulder-width apart, weight on the back leg, one hand resting near the belt, the other arm loose",
 "idle stance, breathing in: exactly the same as the previous idle stance but the chest and shoulders raised very slightly and the cloth parts moved a little",
 # 1 chạy (6 bước), chạy sang trái
 "run cycle 1/6 (running toward the LEFT): front (left) leg reaching forward, heel touching the ground, back leg pushing off, body leaning forward, arms swinging opposite to the legs",
 "run cycle 2/6: body lowest, front leg bent taking the weight, back leg lifting behind, arms passing the body",
 "run cycle 3/6: body highest, back leg passing forward under the body, front leg pushing off behind, arms swapped",
 "run cycle 4/6: the other leg reaching forward to the LEFT, heel touching, mirrored leg positions of step 1",
 "run cycle 5/6: body lowest again, the other leg bent taking the weight, the trailing foot lifting behind",
 "run cycle 6/6: body highest, legs passing each other, about to start step 1 again",
 # 2 chém (4 bước)
 "attack 1/4 wind-up: body twisting back to the right, the front arm drawn back high behind the head as if holding a blade (empty hand), knees bent",
 "attack 2/4 strike: a powerful diagonal swing toward the LEFT, the arm sweeping down in front, big step forward with the front leg, body leaning in",
 "attack 3/4 follow-through: low forward lunge, the striking arm extended low and forward to the left, the other arm back for balance, cloth parts flying back",
 "attack 4/4 recover: rising back up from the lunge, arm coming back to the side, ready stance",
 # 3 nhảy (2 bước)
 "jump take-off: deep crouch, both knees bent, arms swung back, about to spring up",
 "jump rising: body stretched upward in the air, one knee pulled up, the other leg straight down, arms raised forward/up, cloth parts trailing down",
 # 4 ở đỉnh / rơi (3 bước)
 "airborne at the top of a jump: legs tucked together under the body, arms spread out to the sides for balance",
 "falling: arms raised up and out, legs slightly apart and stretched down, cloth parts and hair blown UPWARD",
 "landing: knees bent absorbing the landing, one hand down near the knee, looking forward",
 # 5 leo thang (4 bước), nhìn từ SAU LƯNG
 "climbing a ladder, seen FROM BEHIND (back view, face not visible): right arm reaching high up, left arm at shoulder height, left knee raised, right leg straight",
 "climbing, from behind: both arms at shoulder height, both feet level",
 "climbing, from behind: left arm reaching high up, right arm at shoulder height, right knee raised, left leg straight",
 "climbing, from behind: both arms at shoulder height, both feet level, body shifted slightly to the other side",
 # 6 thế võ trong trận (3 bước)
 "battle stance: side-on fighting stance facing LEFT, front arm raised forward guarding, back fist at the hip, knees bent",
 "battle strike: explosive open-palm thrust toward the LEFT with the front arm fully extended, long step forward, back arm pulled back",
 "battle stance returning: pulling the arm back into the guard, weight shifting back",
 # 7 bị đánh, 8 ngã/thủ, 9 lao
 "hit / hurt: knocked backward to the RIGHT, head thrown back, eyes squeezed shut in pain, arms flung out, one foot lifted",
 "knocked down low: crouched on one knee, one arm raised over the head to protect, head ducked",
 "dash: a fast forward dash toward the LEFT, body almost horizontal leaning forward, front leg stretched far forward, back leg extended behind, arms swept back, cloth parts streaming behind",
]
assert len(POSES) == 27
GROUPS = [list(range(0, 7)), list(range(7, 14)), list(range(14, 21)), list(range(21, 27))]
CW, CH, COLS, ROWS, GROUND = 384, 512, 4, 2, 470
key, dn = sys.argv[1], sys.argv[2]
sheet, bg = TPL[key]
bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
# mẫu: bản thiết kế đã tách nền, thu về đúng 2x của khung f0 (cao = cao f0 * 2)
ref = Image.open(f'ai/{key}/key_{dn}.png'); ref = ref.crop(ref.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox())
f0 = Image.open(f'ai/{key}/f0_{dn}.png'); fb = f0.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
H2 = (fb[3] - fb[1]) * 2; ref = ref.resize((round(ref.width * H2 / ref.height), H2), Image.LANCZOS)
assert ref.width <= CW - 8, ref.size
lay = dict(CW=CW, CH=CH, COLS=COLS, GROUND=GROUND, refH=H2, grids=[])
for g, frames in enumerate(GROUPS):
    d = f'ai/{key}/pose/g{g}'; os.makedirs(d, exist_ok=True)
    c = Image.new('RGBA', (COLS * CW, ROWS * CH), bg + (255,))
    c.alpha_composite(ref, ((CW - ref.width) // 2, GROUND - ref.height))
    c.convert('RGB').save(f'{d}/grid_in.png')
    lines = '\n'.join(f'- Cell {j + 2} (row {(j + 1) // COLS + 1}, column {(j + 1) % COLS + 1}): {POSES[fi]}.' for j, fi in enumerate(frames))
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a {COLS}x{ROWS} grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (top-left) already contains a full-body chibi COSTUME character from a 2D side-view mobile RPG, standing. Keep cell 1 exactly as it is.

Fill the other cells with the SAME character in new animation poses, one figure per cell, listed below. Every figure must be identical in design to cell 1: same costume, every part, colours, emblems, hair, face, mask, glowing eyes, same head size, body proportions and overall scale (a standing figure would be exactly as tall as cell 1). The character faces and moves toward the LEFT of the image unless the pose says otherwise. Feet on the ground stand at the same height as the feet in cell 1 (about {GROUND} px from the top of each cell); airborne poses float higher in their cell. Each figure stays fully inside its own cell, centred horizontally, with nothing crossing into another cell. Long cloth parts (coat tails, scarf, ribbons, ponytail) follow the motion naturally but keep their shape and size. Animation poses must read clearly at small size: strong, simple silhouettes, clear limb positions.

{lines}

Rendering EXACTLY like cell 1, which is drawn as a simple small-game sprite: big head, big clean shapes, one thick smooth even dark outline (about 6 px at this size) around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones and one clean highlight per shape. Do NOT add any detail that cell 1 does not have: no chains, no small buttons, no stitching, no thin stripes, no fine hair strands, no small tears. NO grain, NO noise, NO texture, NO blur, NO specks, NO smoke, NO particles, NO motion lines, NO weapon in the hands, no ground shadow, no grid lines, no text, no numbers. Keep the flat {bgname} background everywhere outside the figures.
""")
    lay['grids'].append(frames)
json.dump(lay, open(f'ai/{key}/pose/layout.json', 'w'))
print(key, 'ok', ref.size)
