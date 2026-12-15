"""redo_pose.py: vẽ lại MỘT dáng của tấm cải trang bằng Codex rồi ghép vào lưới pose.py cũ, để posesheet.py dựng lại tấm.
Dùng khi một khung không khớp vũ khí (vũ khí vẽ đè lên cải trang, ô 4 của sqbh.a). Ví dụ 2.0 (vung kiếm, fi 8): dáng cũ
nhìn thẳng, tay thấp, chuôi kiếm (Tiên Kiếm phủ x 66–145, y 17–104 của khung 168×162) đè lên mặt. Cải trang gốc: mặt quay
trái nằm bên trái chuôi, tay giơ cạnh đầu nắm cán ở khoảng (92, 54).
  prep  <key> <fi>                     -> ai/<key>/pose/r<fi>/grid_in.png + grid_prompt.txt (ô 1 = mẫu như lưới cũ, ô 2 = chấm
                                          đỏ chỗ nắm tay, chấm xanh tâm mặt; toạ độ tính từ chân + tâm thân dưới của khung mẫu)
  codex <key> <fi> <run>               -> ai/<key>/pose/r<fi>/codex_<run>.png
  tpl <key> <fi>                       -> ai/<key>/pose/r<fi>t/: ô 2 = khung fi của cải trang gốc làm mẫu dáng tay chân + vòng đỏ
  guide <key> <fi> <tấm>               -> ai/<key>/pose/r<fi>g/: ô 2 = khung fi của tấm pose/out hiện có làm dáng thô
  codex/merge ... [r<fi>g]             -> dùng thư mục dáng thô thay cho r<fi>
  merge <key> <fi> <run> <old> <new>   -> lưới chứa fi: codex_<old>.png thay ô của fi bằng hình mới (thu theo tỉ lệ ô mẫu)
                                          -> codex_<new>.png; rồi posesheet.py với <nhóm>=<new>, edge_aa.py, icon.py, install.py
Đã làm 2.0 (13/12): chấm (prep) và nghiêng thân (guide) đều hỏng (chủ game: tay chân lúc vung kiếm chưa đúng: người đổ về
trước thay vì lấy đà). Cách được: tpl (dáng tay chân của khung vung kiếm gốc + vòng đỏ ở khe cán) → Codex → merge ... 2 11 r8t;
posesheet KEEP_HEAD + NUDGE 2.0 cho nắm tay vào khe cán. Bản nháp ở /Volumes/D/TEST/costume-art-drafts/r3/redo20/.
Sau đó cùng cách cho mọi khung tay phải không nắm cán (TARGET 10–26: nhảy, rơi, bị đánh, ngã, lướt; samurai thêm 2.2,
4.0, 4.2; đứng trận 6.x cán liền khối nên chỗ nắm đo bằng mắt): tpl → codex 1 r<fi>t → merge nối tiếp trong cùng lưới; lưới trung gian ở costume-art-drafts/r3/redo_grip/.
Ninja khung đứng: Codex chỉ hạ tay phải (ai/ninja_c_s/pose/arm0), dán lại riêng vùng tay vào g0 → codex_3.
  /usr/bin/python3 redo_pose.py prep pirate_c_s 8"""
import json, os, subprocess, sys
from PIL import Image, ImageDraw
from cmeta import meta, SRC, frame_img
from post import TPL, key as keybg
from sheet import lower_cx, components_keep

HERE = os.path.dirname(os.path.abspath(__file__))
# chỗ nắm tay và tâm mặt muốn có trong khung 168×162 (đo trên cải trang gốc 140200 + vũ khí 89900/89100), theo fi
HELD = ("the RIGHT hand (the sword hand, the arm on the far side of the body) is a closed fist, empty, as if gripping a handle, "
        "centred exactly in the RED RING; the whole fist, the wrist and the cuff are drawn IN FRONT of everything, clearly "
        "visible: hair, scarf, headband ribbons, sashes and coat tails pass behind the arm and never cover the hand")
TARGET = {8: dict(grip=(90, 57), face=(50, 70), pose=(
    "attack wind-up, ready to swing a sword held over the shoulder: the body twisted, seen three-quarter, the head turned "
    "and looking toward the LEFT with the whole face clearly visible, the head leaning to the LEFT so the face sits on the "
    "BLUE DOT; the sword arm raised and bent with the fist (empty hand, closed as if gripping a handle) exactly on the RED "
    "DOT, right beside and slightly behind the head at ear height; the other arm forward and down for balance; knees bent, "
    "feet apart on the ground, the feet centred below the RED dot"),
    guide="an attack wind-up, about to swing a sword held over the shoulder",
    extra="The head is turned toward the LEFT with the face fully visible; the raised sword arm is bent the same way, the fist "
          "beside and behind the head."),
    # các khung còn lại: chỗ nắm = khe cán gỗ 89900 (grips.json), dáng tay chân lấy từ khung cùng số của cải trang gốc
    12: dict(grip=(125, 130), guide="the jump take-off: knees bent, about to spring up, the sword hand low at the right hip",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    13: dict(grip=(138, 113), guide="in the air during a jump: legs tucked up, the sword hand at the right hip, the sword "
             "trailing behind", extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    15: dict(grip=(154, 74), guide="falling at the top of a jump: legs dangling, the sword arm raised up behind the body at "
             "shoulder height", extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    24: dict(grip=(139, 129), guide="getting hit: recoiling backwards, wincing, the sword hand still low at the right hip",
             extra="Hurt face like the guide: eyes squeezed shut, mouth open in pain. The other (left) arm is free, placed like the guide."),
    25: dict(grip=(121.5, 139), guide="knocked down: crouching low, head bowed, the sword hand still low at the right side",
             extra="Hurt face like the guide: eyes squeezed shut, head bowed. The other (left) arm is free, placed like the guide."),
    10: dict(grip=(33, 135), guide="the end of a sword slash: lunging forward to the LEFT, the sword arm stretched forward and down",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    9: dict(grip=(41, 130), guide="the sword slash itself: a deep lunge forward to the LEFT, the upper body leaning far forward, the "
            "sword arm stretched forward and down to the left, the other arm flung out behind to the right for balance",
            extra="The head looks toward the LEFT and slightly down, the face (eyes, mask or eye patch) still visible."),
    11: dict(grip=(108, 129), guide="recovering after a slash: standing up again, the sword hand back low at the right hip",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    14: dict(grip=(150, 99), guide="rising in a jump: legs bent, the sword arm stretched out behind to the right at waist height",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    16: dict(grip=(136, 111.5), guide="landing from a jump: knees bent, the sword hand low at the right side",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    # đứng trận: cán liền một khối (không có khe), chỗ nắm = nắm tay gốc đo bằng mắt trên khung phóng ×3
    21: dict(grip=(143, 118), guide="battle stance: feet wide apart, knees bent, the sword arm stretched down and forward-right, "
             "the fist low beside the right hip", extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    22: dict(grip=(116, 122), guide="battle stance, breathing: feet wide apart, knees bent, the sword arm stretched down to the "
             "right, the fist low in front of the right hip", extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    23: dict(grip=(121, 118), guide="battle stance: feet apart, the sword arm hanging down, the fist low beside the right hip",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
    26: dict(grip=(156, 100), guide="a fast dash to the LEFT: body leaning forward, the sword arm stretched back to the right",
             extra="The face looks toward the LEFT like cell 1. The other (left) arm is free, placed like the guide."),
}


def cell_of(L, fi):
    for g, fis in enumerate(L['grids']):
        if fi in fis:
            c = fis.index(fi) + 1; return g, (c % L['COLS']) * L['CW'], (c // L['COLS']) * L['CH']
    raise SystemExit(f'fi {fi} không có trong lưới')


def prep(key, fi):
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, G = L['CW'], L['CH'], L['GROUND']
    sheet, bg = TPL[key]; g, _, _ = cell_of(L, fi)
    m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    st = next((dx, dy) for steps in m['acts'] for f_, dx, dy in steps if f_ == fi)
    tcx, tby = lower_cx(frame_img(img, m['frames'][fi])); fx, fy = st[0] + tcx, st[1] + tby
    s = 2  # điểm lưới / điểm tấm (pose.py: mẫu ô 1 cao gấp 2 khung đứng)
    T = TARGET[fi]; cx = CW + CW // 2
    pt = lambda p: (round(cx + (p[0] - fx) * s), round(G + (p[1] - fy) * s))
    d = f'ai/{key}/pose/r{fi}'; os.makedirs(d, exist_ok=True)
    src = Image.open(f'ai/{key}/pose/g{g}/grid_in.png').convert('RGB')
    out = Image.new('RGB', (2 * CW, CH), bg); out.paste(src.crop((0, 0, CW, CH)), (0, 0))
    dr = ImageDraw.Draw(out)
    for p, col in ((pt(T['grip']), (255, 0, 0)), (pt(T['face']), (0, 0, 255))):
        dr.ellipse((p[0] - 7, p[1] - 7, p[0] + 7, p[1] + 7), fill=col)
    out.save(f'{d}/grid_in.png')
    bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 2x1 grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (left) already contains a full-body chibi COSTUME character from a 2D side-view mobile RPG, standing. Keep cell 1 exactly as it is.

Cell 2 (right) contains two position markers: a RED dot and a BLUE dot. Draw the SAME character in cell 2 in this animation pose: {T['pose']}.

The markers only show positions: in the finished image there must be NO red dot and NO blue dot anywhere; paint over them. The figure must be identical in design to cell 1: same costume, every part, colours, emblems, hair, face, mask, eyes, same head size, body proportions and overall scale (standing it would be exactly as tall as cell 1). Feet stand on the ground at the same height as the feet in cell 1 (about {G} px from the top). The figure stays fully inside cell 2.

Rendering EXACTLY like cell 1, which is drawn as a simple small-game sprite: big head, big clean shapes, one thick smooth even dark outline (about 6 px at this size) around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones and one clean highlight per shape. Do NOT add any detail that cell 1 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO smoke, NO particles, NO motion lines, NO weapon in the hands, no ground shadow, no grid lines, no text, no numbers. Keep the flat {bgname} background everywhere outside the figures.
""")
    print(key, 'g', g, 'grip', pt(T['grip']), 'face', pt(T['face']))


def guide(key, fi, sheet_id):
    """ô 2 = khung fi của tấm hiện có (pose/out, ví dụ sau khi posesheet nghiêng thân bằng LEAN) phóng ×2, chân trên mặt đất:
    Codex vẽ lại sạch đúng dáng đó (xoay bằng code để lại vết đứt ở eo, nét mềm)."""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, G = L['CW'], L['CH'], L['GROUND']
    sheet, bg = TPL[key]; g, _, _ = cell_of(L, fi)
    m = meta(sheet_id, f'ai/{key}/pose/out/{sheet_id + 99}.meta.bytes')
    fr = frame_img(Image.open(f'ai/{key}/pose/out/{sheet_id}.png').convert('RGBA'), m['frames'][fi])
    fr = fr.resize((fr.width * 2, fr.height * 2), Image.LANCZOS); cx, by = lower_cx(fr)
    d = f'ai/{key}/pose/r{fi}g'; os.makedirs(d, exist_ok=True)
    src = Image.open(f'ai/{key}/pose/g{g}/grid_in.png').convert('RGB')
    out = Image.new('RGBA', (2 * CW, CH), bg + (255,)); out.paste(src.crop((0, 0, CW, CH)), (0, 0))
    out.alpha_composite(fr, (round(CW + CW // 2 - cx), G - by)); out.convert('RGB').save(f'{d}/grid_in.png')
    bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 2x1 grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (left) contains a full-body chibi COSTUME character from a 2D side-view mobile RPG, standing: the design reference. Keep cell 1 exactly as it is.

Cell 2 (right) contains a ROUGH version of the same character in an attack wind-up pose (upper body leaning forward to the LEFT, one fist raised beside the head as if holding a sword handle over the shoulder). It was made by rotating parts, so it is broken: cut and misaligned pieces at the waist, soft blurry lines. Redraw cell 2 as a clean, finished sprite: keep EXACTLY the same pose, the same position of the head, face, raised fist, other arm, legs and feet, the same silhouette and size, but make the body one natural connected figure (a smooth bend at the waist, no cuts, no gaps, no stray pieces). The head looks toward the LEFT with the face fully visible. Same design as cell 1: costume, every part, colours, emblems, hair, face, mask, eyes, head size.

Rendering EXACTLY like cell 1: big clean shapes, one thick smooth even dark outline (about 6 px at this size) around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones and one clean highlight per shape. Do NOT add any detail that cell 1 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO motion lines, NO weapon in the hands, no ground shadow, no text. Keep the flat {bgname} background everywhere outside the figures.
""")
    print(key, 'guide', d)


def tplpose(key, fi):
    """ô 2 = khung fi của cải trang GỐC làm mẫu dáng (tấm mẫu TPL của bộ), phóng theo cỡ bộ mới (cao đứng bộ mới / cao đứng
    gốc), đặt sao cho chỗ nắm tay của gốc trùng vòng đỏ (khe cán vũ khí); Codex vẽ nhân vật bộ mới đúng dáng tay chân đó.
    Dùng khi dáng riêng không cầm được vũ khí (2.0 vung kiếm: chủ game chê tay chân)."""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, G = L['CW'], L['CH'], L['GROUND']
    sheet, bg = TPL[key]; g, _, _ = cell_of(L, fi)
    m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    b0 = hb(frame_img(img, m['frames'][m['acts'][0][0][0]])); k = (L['refH'] / 2) / (b0[3] - b0[1])
    st = next((dx, dy) for steps in m['acts'] for f_, dx, dy in steps if f_ == fi)
    fr = frame_img(img, m['frames'][fi]); tcx, tby = lower_cx(fr); fx, fy = st[0] + tcx, st[1] + tby
    T = TARGET[fi]; s = 2; cx = CW + CW // 2
    ring = (round(cx + (T['grip'][0] - fx) * s), round(G + (T['grip'][1] - fy) * s))
    gl = ((T['grip'][0] - st[0]) * s * k, (T['grip'][1] - st[1]) * s * k)  # chỗ nắm tay trong khung gốc đã phóng
    big = fr.resize((round(fr.width * s * k), round(fr.height * s * k)), Image.LANCZOS)
    d = f'ai/{key}/pose/r{fi}t'; os.makedirs(d, exist_ok=True)
    src = Image.open(f'ai/{key}/pose/g{g}/grid_in.png').convert('RGB')
    out = Image.new('RGBA', (2 * CW, CH), bg + (255,)); out.paste(src.crop((0, 0, CW, CH)), (0, 0))
    out.alpha_composite(big, (round(ring[0] - gl[0]), round(ring[1] - gl[1])))
    ImageDraw.Draw(out).ellipse((ring[0] - 9, ring[1] - 9, ring[0] + 9, ring[1] + 9), outline=(255, 0, 0, 255), width=3)
    out.convert('RGB').save(f'{d}/grid_in.png')
    bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 2x1 grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (left) contains our full-body chibi COSTUME character from a 2D side-view mobile RPG, standing: the design reference. Keep cell 1 exactly as it is.

Cell 2 (right) contains a DIFFERENT character used only as a POSE GUIDE: {T['guide']} (the sword itself is drawn separately in the game, so no sword is shown). Replace it completely with OUR character from cell 1 in EXACTLY the same pose: the same body angle and twist, the same head position and tilt, the same arms, legs, knees and feet positions; {HELD}. {T['extra']} Nothing of the guide character's clothes, hat or colours may remain, and the red ring must be gone. Same design as cell 1: costume, every part, colours, emblems, hair, face, mask, eyes, head size and body proportions.

Rendering EXACTLY like cell 1: big clean shapes, one thick smooth even dark outline (about 6 px at this size) around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones and one clean highlight per shape. Do NOT add any detail that cell 1 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO motion lines, NO weapon, no ground shadow, no text. Keep the flat {bgname} background everywhere outside the figures.
""")
    print(key, 'tpl', sheet, 'k', round(k, 3), 'ring', ring)


# giáp vai samurai: chỉ MỘT miếng, luôn ở tay cầm kiếm (chủ game 16/12 "chém nhầm tay hả": lúc chém Codex để nó ở tay kia;
# cải trang gốc cũng đổi tay lúc chém nhưng hai tay giống nhau nên không lộ)
PAD_FI = (9, 10, 17, 18, 19, 20)  # chém 2.1, 2.2; leo 5.0–5.3


def padprep(key, g1, g2):
    """lưới 4×2: ô 1 mẫu, ô 2–7 = hình hiện có của PAD_FI (lấy từ g1/codex_<g1>, g2/codex_<g2>) -> ai/<key>/pose/pad/"""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH = L['CW'], L['CH']; _, bg = TPL[key]
    src = {g: Image.open(f'ai/{key}/pose/g{g}/codex_{n}.png').convert('RGB') for g, n in ((1, g1), (2, g2))}
    out = Image.new('RGB', (4 * CW, 2 * CH), bg); out.paste(src[1].crop((0, 0, CW, CH)), (0, 0))
    for j, fi in enumerate(PAD_FI):
        g, x0, y0 = cell_of(L, fi); c = j + 1
        out.paste(src[g].crop((x0, y0, x0 + CW, y0 + CH)), ((c % 4) * CW, (c // 4) * CH))
    d = f'ai/{key}/pose/pad'; os.makedirs(d, exist_ok=True); out.save(f'{d}/grid_in.png')
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 4x2 grid of cells ({CW}x{CH} px each, no lines drawn) on a flat magenta #FF00FF background: the same chibi samurai in 7 poses. Cell 8 (bottom right) is empty and stays empty. Keep EVERYTHING exactly as it is (poses, positions, sizes, faces, hats, hair, clothes, colours, outlines, background) and change ONLY the grey shoulder armour plate.

The samurai wears exactly ONE grey shoulder plate (grey metal with a light cyan stripe, as in cell 1), always on the SAME arm: his sword arm. The other shoulder is a plain white sleeve with no armour.
- Cell 1 (standing): correct, do not change.
- Cells 2 and 3 (top row, sword slash, leaning to the left): the plate sits on the shoulder / upper arm of the FRONT arm, the one that reaches forward and down to the LEFT of the picture. Remove the plate from the arm that is flung BACK to the right: that arm becomes a plain white sleeve with the blue cuff.
- Cell 4 (top right) and cells 5, 6, 7 (bottom row), climbing, seen from BEHIND: the plate sits on the shoulder / upper arm on the LEFT side of the picture in all four cells, the same size and shape each time. The arm on the RIGHT side of the picture is a plain white sleeve with the blue cuff in all four cells, no grey, no cyan marks.

Draw the plate and the repaired white sleeves in exactly the same style as cell 1: big clean shapes, thick smooth even dark outline, 2-3 soft tones. No grain, no texture, no blur, no weapon, no shadow, no text. Keep the flat magenta #FF00FF background.
""")
    print(key, 'pad', d)


def padmerge(key, run, g1, n1, g2, n2):
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH = L['CW'], L['CH']
    nim = Image.open(f'ai/{key}/pose/pad/codex_{run}.png').convert('RGB'); assert nim.size == (4 * CW, 2 * CH), nim.size
    for g, old, new in ((1, g1, n1), (2, g2, n2)):
        grid = Image.open(f'ai/{key}/pose/g{g}/codex_{old}.png').convert('RGB')
        for j, fi in enumerate(PAD_FI):
            gg, x0, y0 = cell_of(L, fi); c = j + 1
            if gg == g: grid.paste(nim.crop(((c % 4) * CW, (c // 4) * CH, (c % 4 + 1) * CW, (c // 4 + 1) * CH)), (x0, y0))
        grid.save(f'ai/{key}/pose/g{g}/codex_{new}.png'); print(key, f'g{g} {old} -> {new}')


CLIMB_FI = (17, 18, 19, 20)  # leo 5.0–5.3: game dùng 5.0 lúc bám đứng yên, lặp 5.1 → 5.2 → 5.3 lúc leo (MotionSpec.Ladder*)
CLIMB_NOTE = {'pirate_c_s': "The coat, the hat with its feather and the headband ribbon are exactly those of cell 2. Nothing yellow or golden "
              "sticks out beside the head: the only thing hanging there is the ribbon. Boots BROWN with a yellow cuff.",
              'ninja_c_s': "The hood, the yellow mark on it and the pink scarf (its ends flowing to the RIGHT) are exactly those of cell 2, "
              "the same in all four poses; the scarf never covers a hand.",
              'samurai_c_s': "He wears exactly ONE grey shoulder plate (grey metal, light cyan stripe), on the shoulder / upper arm on the LEFT "
              "side of the picture, as in cell 2, in ALL four poses, same size and shape. The arm on the RIGHT side of the picture is a plain "
              "white sleeve with the blue cuff: no grey, no cyan marks. The straw hat and the ponytail are exactly those of cell 2."}


def climbprep(key, g2, back=None):
    """4 khung leo trong MỘT lưới 4×2: ô 1 = mẫu đứng, ô 2 = hình lưng đã có (5.1 của g2/codex_<g2>, samurai lấy ô 5 của
    pad/codex_<back>: giáp vai một bên), ô 3–6 = khung leo của cải trang gốc làm mẫu dáng, ô 7–8 trống -> ai/<key>/pose/climb/.
    5.3 lấy 5.1 gốc LẬT NGANG: gốc chỉ nhích tay trái lên một chút, lật thì tay chân hai bên thay nhau rõ."""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, G = L['CW'], L['CH'], L['GROUND']
    sheet, bg = TPL[key]; m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    b0 = hb(frame_img(img, m['frames'][m['acts'][0][0][0]])); z = L['refH'] / (b0[3] - b0[1])
    old = Image.open(f'ai/{key}/pose/g2/codex_{g2}.png').convert('RGB')
    out = Image.new('RGBA', (4 * CW, 2 * CH), bg + (255,)); out.paste(old.crop((0, 0, CW, CH)), (0, 0))
    if back: bk = Image.open(f'ai/{key}/pose/pad/codex_{back}.png').convert('RGB').crop((0, CH, CW, 2 * CH))
    else: _, x0, y0 = cell_of(L, 18); bk = old.crop((x0, y0, x0 + CW, y0 + CH))
    out.paste(bk, (CW, 0))
    for j, fi in enumerate(CLIMB_FI):
        c = j + 2; x0, y0 = (c % 4) * CW, (c // 4) * CH
        fr = frame_img(img, m['frames'][18]).transpose(Image.FLIP_LEFT_RIGHT) if fi == 20 else frame_img(img, m['frames'][fi])
        fr = fr.crop(hb(fr)); fr = fr.resize((round(fr.width * z), round(fr.height * z)), Image.LANCZOS)
        out.alpha_composite(fr, (x0 + (CW - fr.width) // 2, y0 + G - fr.height))
    d = f'ai/{key}/pose/climb'; os.makedirs(d, exist_ok=True); out.convert('RGB').save(f'{d}/grid_in.png')
    bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 4x2 grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (top left) is our full-body chibi COSTUME character from a 2D side-view mobile RPG, seen from the front. Cell 2 is the SAME character seen from BEHIND: the design reference for everything else. Keep cells 1 and 2 exactly as they are. Cells 7 and 8 (the last two of the bottom row) are empty and stay empty.

Cells 3, 4 (top row, right half) and 5, 6 (bottom row, left half) contain a DIFFERENT character used only as a POSE GUIDE: climbing a ladder, seen from BEHIND (the ladder is drawn separately in the game, so it is not shown). In each of these 4 cells replace the guide completely with OUR character of cell 2, seen from behind, in EXACTLY the arm and leg pose of the guide in that cell:
- Cell 3, resting still: standing straight, BOTH arms hanging down at the sides, both fists low beside the hips, both feet together on the same ground line.
- Cell 4, climbing step: the arm on the RIGHT side of the picture reaches UP, its fist beside the head at ear height; the arm on the LEFT side is bent, its fist at shoulder height, clearly lower than the other; the foot on the RIGHT side is lifted one step, the foot on the LEFT side carries the weight.
- Cell 5, passing step: the arm on the RIGHT side has come halfway down, its fist at shoulder height; the arm on the LEFT side is low, its fist at chest height; the foot on the RIGHT side is lifted only a little.
- Cell 6, the mirror of the climbing step: the arm on the LEFT side of the picture reaches UP, its fist beside the head at ear height; the arm on the RIGHT side is bent, its fist at shoulder height, clearly lower; the foot on the LEFT side is lifted one step, the foot on the RIGHT side carries the weight.

Exactly two arms and two legs in every cell, each arm joined to its own shoulder, every fist fully visible. The lifted leg is lifted only a little, like the guide: the knee does not swing out to the side. Head, body, size and costume are IDENTICAL in cells 2 to 6 (the head is not turned or mirrored); only arms, legs and the hem of the clothes change. Nothing of the guide character's clothes, hat, hair or colours may remain. {CLIMB_NOTE[key]}

Rendering EXACTLY like cell 2: big clean shapes, one thick smooth even dark outline (about 6 px at this size) around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones and one clean highlight per shape. Do NOT add any detail that cell 2 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO motion lines, NO ladder, NO weapon, no ground shadow, no text. Every figure stays fully inside its own cell, its feet at the same height as the guide's. Keep the flat {bgname} background everywhere outside the figures, also in the small gaps between arm, body and cloth.
""")
    print(key, 'climb', sheet)


def climbmerge(key, run, old, new):
    """ô 3–6 của climb/codex_<run>.png thay 4 ô leo trong g2 (thu theo tỉ lệ ô mẫu 1)"""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, GR = L['CW'], L['CH'], L['GROUND']; _, bg = TPL[key]
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    refh = lambda im: (lambda b: b[3] - b[1])(hb(components_keep(keybg(im.crop((0, 0, CW, CH)), bg, 60, 150))))
    nim = Image.open(f'ai/{key}/pose/climb/codex_{run}.png').convert('RGB'); assert nim.size == (4 * CW, 2 * CH), nim.size
    grid = Image.open(f'ai/{key}/pose/g2/codex_{old}.png').convert('RGB'); f = refh(grid) / refh(nim)
    for j, fi in enumerate(CLIMB_FI):
        _, x0, y0 = cell_of(L, fi); c = j + 2; a, b = (c % 4) * CW, (c // 4) * CH
        cell = nim.crop((a, b, a + CW, b + CH)).resize((round(CW * f), round(CH * f)), Image.LANCZOS)
        put = Image.new('RGB', (CW, CH), bg); put.paste(cell, ((CW - cell.width) // 2, GR - round(GR * f))); grid.paste(put, (x0, y0))
    grid.save(f'ai/{key}/pose/g2/codex_{new}.png'); print(key, f'g2 {old} -> {new} x{f:.3f}')


# vẽ lại nhiều khung giữ nguyên dáng (sửa chi tiết sai, cùng một cái đầu để khỏi dán đầu mẫu): tên -> (bộ, các fi, lời dặn từng ô)
FIX = {
    'fixa': ('ninja_c_s', (12, 13, 14, 16, 21, 22, 23), {
        12: "crouching before a jump", 13: "in the air, one knee up", 14: "jumping, knees tucked, both arms stretched out to the sides",
        16: "landing on one fist, knees wide apart", 21: "battle stance, left fist across the chest", 22: "battle stance, wide legs, "
        "one open palm pushed forward to the left", 23: "battle stance, left fist in front of the chest"}),
    'fixb': ('ninja_c_s', (11, 24, 26), {
        11: "standing after a sword slash, legs apart",
        24: "getting hit: both eyes squeezed shut in pain; the grey mask with its yellow mark covers nose and mouth COMPLETELY as in cell 1: "
            "remove the red open mouth that was painted on the mask, no mouth visible; no yellow or green specks in the hair",
        26: "dashing to the left: the front leg stretched forward, the rear leg bent back. Remove the white ball on the knee: the knee is "
            "plain navy trouser cloth, and the white boot of the rear leg is complete behind it"}),
}


def fixprep(name, *picks):
    """picks: <lưới>=<n> của codex đang dùng -> ai/<key>/pose/<name>/grid_in.png (ô 1 = mẫu, ô 2.. = hình hiện có của FIX[name])"""
    key, fis, notes = FIX[name]; pick = dict(p.split('=') for p in picks); _, bg = TPL[key]
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH = L['CW'], L['CH']
    out = Image.new('RGB', (4 * CW, 2 * CH), bg); im = {}
    for j, fi in enumerate(fis):
        g, x0, y0 = cell_of(L, fi); im[g] = im.get(g) or Image.open(f'ai/{key}/pose/g{g}/codex_{pick[str(g)]}.png').convert('RGB')
        c = j + 1; out.paste(im[g].crop((x0, y0, x0 + CW, y0 + CH)), ((c % 4) * CW, (c // 4) * CH))
    out.paste(next(iter(im.values())).crop((0, 0, CW, CH)), (0, 0))
    d = f'ai/{key}/pose/{name}'; os.makedirs(d, exist_ok=True); out.save(f'{d}/grid_in.png')
    bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'; n = len(fis)
    cells = '\n'.join(f'- Cell {j + 2}: {notes[fi]}.' for j, fi in enumerate(fis))
    empty = '' if n == 7 else f' Cells {n + 2} to 8 are empty and stay empty.'
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 4x2 grid of cells ({CW}x{CH} px each, no lines drawn; cells are numbered left to right, top row first) on a flat {bgname} background: the same chibi ninja from a 2D side-view mobile RPG in different poses. Cell 1 (top left) is the design reference: keep it exactly as it is.{empty}

Redraw cells 2 to {n + 1} cleanly. Keep every pose, the position and the size of every figure, every arm, fist, leg and foot EXACTLY where they are now:
{cells}

Make these things the same in ALL cells, exactly like cell 1:
- The head: the pointed purple hood with its white edge and yellow lightning mark, the purple hair, the ear, the grey mask with the yellow mark: same shape, same size, same angle as in cell 1 (only the eyes may differ as described above).
- The trousers are DARK NAVY (like cell 1) in every cell, never purple. The boots are white-grey.
- The pink scarf has exactly THREE pointed ends flowing to the RIGHT, the same shapes as in cell 1; they pass BEHIND the arms and never cover a hand.
- Forearm guards white-grey with a yellow plate, white-grey shoulder pads, white-grey diagonal collar, yellow belt with a grey diamond buckle.

Exactly two arms and two legs in every cell. Rendering EXACTLY like cell 1: big clean shapes, one thick smooth even dark outline around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones. Do NOT add any detail that cell 1 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO motion lines, NO weapon, no ground shadow, no text. Every figure stays fully inside its own cell. Keep the flat {bgname} background everywhere outside the figures, also in the small gaps between arm, body and cloth.
""")
    print(key, name, fis)


def fixmerge(name, run, *steps):
    """steps: <lưới>=<cũ>-<mới>: ô của FIX[name] trong codex_<run>.png thay vào codex_<cũ> -> codex_<mới> (thu theo tỉ lệ ô mẫu)"""
    key, fis, _ = FIX[name]; L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, GR = L['CW'], L['CH'], L['GROUND']; _, bg = TPL[key]
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    refh = lambda im: (lambda b: b[3] - b[1])(hb(components_keep(keybg(im.crop((0, 0, CW, CH)), bg, 60, 150))))
    nim = Image.open(f'ai/{key}/pose/{name}/codex_{run}.png').convert('RGB'); assert nim.size == (4 * CW, 2 * CH), nim.size
    nh = refh(nim)
    for st in steps:
        g, on = st.split('='); old, new = on.split('-'); g = int(g)
        grid = Image.open(f'ai/{key}/pose/g{g}/codex_{old}.png').convert('RGB'); f = refh(grid) / nh
        for j, fi in enumerate(fis):
            gg, x0, y0 = cell_of(L, fi)
            if gg != g: continue
            c = j + 1; a, b = (c % 4) * CW, (c // 4) * CH
            cell = nim.crop((a, b, a + CW, b + CH)).resize((round(CW * f), round(CH * f)), Image.LANCZOS)
            put = Image.new('RGB', (CW, CH), bg); put.paste(cell, ((CW - cell.width) // 2, GR - round(GR * f))); grid.paste(put, (x0, y0))
        grid.save(f'ai/{key}/pose/g{g}/codex_{new}.png'); print(key, name, f'g{g} {old} -> {new} x{f:.3f}')


def footfix(old0, new0, old1, new1):
    """samurai chạy 1.2 (fi 4, g0) và 1.5 (fi 7, g1): Codex bỏ mất bàn chân sau. Lấy bàn chân sau của 1.1 (fi 3, g0), xoay,
    đặt SAU ống quần và tà áo như gốc (hai cải trang gốc và hai bộ kia đều ló bàn chân này)"""
    key = 'samurai_c_s'; L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH = L['CW'], L['CH']; _, bg = TPL[key]
    G = {g: Image.open(f'ai/{key}/pose/g{g}/codex_{n}.png').convert('RGB') for g, n in ((0, old0), (1, old1))}
    _, x0, y0 = cell_of(L, 3); foot = keybg(G[0].crop((x0 + FOOT_SRC[0], y0 + FOOT_SRC[1], x0 + FOOT_SRC[2], y0 + FOOT_SRC[3])), bg, 60, 150)
    foot = foot.rotate(FOOT_ROT, Image.BICUBIC, expand=True)
    for fi in (4, 7):
        g, x0, y0 = cell_of(L, fi); box = (x0, y0, x0 + CW, y0 + CH)
        put = Image.new('RGBA', (CW, CH), bg + (255,)); put.alpha_composite(foot, FOOT_AT[fi])
        put.alpha_composite(keybg(G[g].crop(box), bg, 60, 150)); G[g].paste(put.convert('RGB'), box[:2])
    G[0].save(f'ai/{key}/pose/g0/codex_{new0}.png'); G[1].save(f'ai/{key}/pose/g1/codex_{new1}.png')
    print(key, f'footfix g0 {old0} -> {new0}, g1 {old1} -> {new1}')


FOOT_SRC = (238, 367, 282, 416)  # bàn chân sau trong ô của fi 3
FOOT_ROT, FOOT_AT = -12, {4: (182, 398), 7: (182, 398)}


def codex(key, fi, run, sub=None):
    d = os.path.join(HERE, f'ai/{key}/pose/{sub or f"r{fi}"}'); r = f'{d}/run_{run}'; os.makedirs(r, exist_ok=True)
    subprocess.run(['cp', f'{d}/grid_in.png', r], check=True)
    with open(f'{d}/grid_prompt.txt') as p, open(f'{r}/codex.log', 'w') as log:
        subprocess.run(['codex', 'exec', '--skip-git-repo-check', '-s', 'workspace-write', '-C', '.', '-i', 'grid_in.png', '-'],
                       cwd=r, stdin=p, stdout=log, stderr=subprocess.STDOUT)
    if os.path.exists(f'{r}/out.png'): subprocess.run(['cp', f'{r}/out.png', f'{d}/codex_{run}.png'], check=True); print('ok', key, fi, run)
    else: print('NO IMAGE', r)


def merge(key, fi, run, old, new, sub=None):
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH = L['CW'], L['CH']
    sheet, bg = TPL[key]; g, x0, y0 = cell_of(L, fi)
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    grid = Image.open(f'ai/{key}/pose/g{g}/codex_{old}.png').convert('RGB')
    gref = components_keep(keybg(grid.crop((0, 0, CW, CH)), bg, 60, 150)); gb = hb(gref)
    nim = Image.open(f'ai/{key}/pose/{sub or f"r{fi}"}/codex_{run}.png').convert('RGB')
    assert nim.width * CH == nim.height * 2 * CW, nim.size  # Codex trả 1536×1024 cho lưới 768×512: thu về cỡ lưới
    if nim.size != (2 * CW, CH): nim = nim.resize((2 * CW, CH), Image.LANCZOS)
    nref = components_keep(keybg(nim.crop((0, 0, CW, CH)), bg, 60, 150)); nb = hb(nref)
    f = (gb[3] - gb[1]) / (nb[3] - nb[1])
    cell = nim.crop((CW, 0, 2 * CW, CH)); cell = cell.resize((round(CW * f), round(CH * f)), Image.LANCZOS)
    put = Image.new('RGB', (CW, CH), bg)
    put.paste(cell, ((CW - cell.width) // 2, L['GROUND'] - round(L['GROUND'] * f)))
    grid.paste(put, (x0, y0)); grid.save(f'ai/{key}/pose/g{g}/codex_{new}.png')
    print(key, f'g{g} codex_{old} + {sub or f"r{fi}"}/codex_{run} (x{f:.3f}) -> codex_{new}')


RUN_FI = (2, 3, 4, 5, 6, 7)  # 6 bước chạy (act 1)
RUN_GRIP = {2: (109, 100), 3: (109, 100), 4: (109, 98), 5: (109, 100), 6: (109, 100), 7: (109, 98)}  # tâm nắm tay gốc 140200/140300


# lời dặn riêng: lượt 1 Codex đổi ủng nâu thành đen và bỏ bịt mắt của cướp biển
RUN_NOTE = {'pirate_c_s': "Check these parts of OUR character in all 6 cells: the head is turned exactly as in cell 1 (three-quarter view, NOT a "
            "side profile), so BOTH the black eye patch with its cyan cross AND the cyan eye are visible, plus the red scar on the cheek; "
            "the boots are BROWN leather with a yellow cuff and a buckle, exactly the colours of the boots in cell 1, never black; the "
            "trousers are dark navy.\n\n"}


def runprep(key):
    """cả 6 bước chạy trong MỘT lưới 4×2 (ô 1 = mẫu, ô 2–7 = khung chạy của cải trang gốc + vòng đỏ ở nắm tay, ô 8 trống)
    -> ai/<key>/pose/run/: vẽ chung một lượt để 6 bước cùng dáng người, tay phải duỗi ra sau nắm cán như gốc."""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, G = L['CW'], L['CH'], L['GROUND']
    sheet, bg = TPL[key]; m = meta(sheet); img = Image.open(SRC / f'{sheet}.dat.png').convert('RGBA')
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    b0 = hb(frame_img(img, m['frames'][m['acts'][0][0][0]])); k = (L['refH'] / 2) / (b0[3] - b0[1]); s = 2
    d = f'ai/{key}/pose/run'; os.makedirs(d, exist_ok=True)
    src = Image.open(f'ai/{key}/pose/g0/grid_in.png').convert('RGB')
    out = Image.new('RGBA', (4 * CW, 2 * CH), bg + (255,)); out.paste(src.crop((0, 0, CW, CH)), (0, 0))
    for j, fi in enumerate(RUN_FI):
        c = j + 1; x0, y0 = (c % 4) * CW, (c // 4) * CH
        st = next((dx, dy) for steps in m['acts'] for f_, dx, dy in steps if f_ == fi)
        fr = frame_img(img, m['frames'][fi]); tcx, tby = lower_cx(fr); fx, fy = st[0] + tcx, st[1] + tby; g = RUN_GRIP[fi]
        ring = (round(x0 + CW // 2 + (g[0] - fx) * s), round(y0 + G + (g[1] - fy) * s))
        big = fr.resize((round(fr.width * s * k), round(fr.height * s * k)), Image.LANCZOS)
        out.alpha_composite(big, (round(ring[0] - (g[0] - st[0]) * s * k), round(ring[1] - (g[1] - st[1]) * s * k)))
        ImageDraw.Draw(out).ellipse((ring[0] - 9, ring[1] - 9, ring[0] + 9, ring[1] + 9), outline=(255, 0, 0, 255), width=3)
    out.convert('RGB').save(f'{d}/grid_in.png')
    bgname = 'pure green #00FF00' if bg == (0, 255, 0) else 'magenta #FF00FF'
    open(f'{d}/grid_prompt.txt', 'w').write(f"""Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is a 4x2 grid of cells ({CW}x{CH} px each, no lines drawn) on a flat {bgname} background. Cell 1 (top left) contains our full-body chibi COSTUME character from a 2D side-view mobile RPG, standing: the design reference. Keep cell 1 exactly as it is. Cell 8 (bottom right) stays empty.

Cells 2 to 7 contain a DIFFERENT character used only as a POSE GUIDE: the 6 steps of a run cycle toward the LEFT while carrying a sword that trails behind (the sword is drawn separately in the game, so it is not shown). In every one of these 6 cells replace the guide completely with OUR character from cell 1 in the same pose as the guide in that cell: the upper body leaning forward to the LEFT, the same leg and foot positions.

MOST IMPORTANT, the sword arm: exactly like the guide, the arm on the RIGHT side of the picture is stretched BACKWARD, away from the body, to the right: shoulder, sleeve, cuff, bare wrist and a closed fist are ALL clearly visible on flat background behind the back, the fist centred exactly in the RED RING, the arm almost horizontal, pointing slightly down. It is NOT bent, NOT in front of the body, NOT hidden behind cloth, hair or a scarf; coat tails, scarf ends, hair and sashes stay above or below this arm and never cover the arm or the fist. This arm and fist are IDENTICAL in all 6 cells. The other arm stays close to the chest, mostly hidden, like the guide.

The face looks toward the LEFT like cell 1, the head is identical in all 6 cells (same size, same tilt). Nothing of the guide character's clothes, hat or colours may remain, and the red rings must be gone. Same design as cell 1: costume, every part, colours, emblems, hair, face, mask, eyes, head size and body proportions.

{RUN_NOTE.get(key, '')}Rendering EXACTLY like cell 1: big clean shapes, one thick smooth even dark outline (about 6 px at this size) around every big part, inner lines also thick and only where big parts meet, 2-3 soft tones and one clean highlight per shape. Do NOT add any detail that cell 1 does not have. NO grain, NO noise, NO texture, NO blur, NO specks, NO motion lines, NO weapon, no ground shadow, no text. Every figure stays fully inside its own cell. Keep the flat {bgname} background everywhere outside the figures, also in the small gaps between arm, body and cloth.
""")
    print(key, 'run', sheet, 'k', round(k, 3))


def runmerge(key, run, old0, new0, old1, new1):
    """ô 2–7 của run/codex_<run>.png thay ô fi 2–6 trong g0 và fi 7 trong g1 (thu theo tỉ lệ ô mẫu)"""
    L = json.load(open(f'ai/{key}/pose/layout.json')); CW, CH, GR = L['CW'], L['CH'], L['GROUND']; _, bg = TPL[key]
    hb = lambda im: im.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
    refh = lambda im: (lambda b: b[3] - b[1])(hb(components_keep(keybg(im.crop((0, 0, CW, CH)), bg, 60, 150))))
    nim = Image.open(f'ai/{key}/pose/run/codex_{run}.png').convert('RGB'); assert nim.size == (4 * CW, 2 * CH), nim.size
    nh = refh(nim)
    for g, old, new in ((0, old0, new0), (1, old1, new1)):
        grid = Image.open(f'ai/{key}/pose/g{g}/codex_{old}.png').convert('RGB'); f = refh(grid) / nh
        for j, fi in enumerate(RUN_FI):
            gg, x0, y0 = cell_of(L, fi)
            if gg != g: continue
            c = j + 1; a, b = (c % 4) * CW, (c // 4) * CH
            cell = nim.crop((a, b, a + CW, b + CH)).resize((round(CW * f), round(CH * f)), Image.LANCZOS)
            put = Image.new('RGB', (CW, CH), bg); put.paste(cell, ((CW - cell.width) // 2, GR - round(GR * f))); grid.paste(put, (x0, y0))
        grid.save(f'ai/{key}/pose/g{g}/codex_{new}.png'); print(key, f'g{g} {old} -> {new} x{f:.3f}')


if __name__ == '__main__':
    os.chdir(HERE); a = sys.argv[1:]
    {'prep': lambda: prep(a[1], int(a[2])), 'guide': lambda: guide(a[1], int(a[2]), int(a[3])),
     'tpl': lambda: tplpose(a[1], int(a[2])),
     'runprep': lambda: runprep(a[1]), 'runmerge': lambda: runmerge(*a[1:7]),
     'padprep': lambda: padprep(*a[1:4]), 'padmerge': lambda: padmerge(*a[1:7]),
     'climbprep': lambda: climbprep(*a[1:4]), 'climbmerge': lambda: climbmerge(*a[1:5]),
     'fixprep': lambda: fixprep(*a[1:]), 'fixmerge': lambda: fixmerge(*a[1:]),
     'footfix': lambda: footfix(*a[1:5]),
     'codex': lambda: codex(a[1], int(a[2]), a[3], *a[4:5]),
     'merge': lambda: merge(a[1], int(a[2]), a[3], a[4], a[5], *a[6:7])}[a[0]]()
