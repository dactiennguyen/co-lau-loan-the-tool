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
        "centred exactly in the RED RING")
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


if __name__ == '__main__':
    os.chdir(HERE); a = sys.argv[1:]
    {'prep': lambda: prep(a[1], int(a[2])), 'guide': lambda: guide(a[1], int(a[2]), int(a[3])),
     'tpl': lambda: tplpose(a[1], int(a[2])),
     'codex': lambda: codex(a[1], int(a[2]), a[3], *a[4:5]),
     'merge': lambda: merge(a[1], int(a[2]), a[3], a[4], a[5], *a[6:7])}[a[0]]()
