#!/usr/bin/env python3
"""Kim Thiềm 9312: vẽ lại đủ 52 khung động tác theo dáng đứng D chủ game duyệt 12/12 tối (ai/kim_thiem/r5/d: ảnh Codex
lớn draw/out.png + khung xong stand_1x.png 88×71). Bố cục khung lấy y tấm chờ ai/kim_thiem/out_emotes/pet_9312.png (52
khung, kiểu cũ): cùng số khung, thứ tự, trạng thái, nhịp, `lift`; chỉ x, y, w, h, ax, ay và `size` đổi.

Cách làm như Hồ ly 9319 (newpet5.py), khác ở:
- chỗ giữ = khung cũ phóng ×K (K = bbox dáng đứng mới / bbox dáng đứng cũ ≈ 1,15) quanh neo, nên neo cũng ×K;
  khung chỉ đổi mặt / cổ họng / thêm hiệu ứng thì chỗ giữ là chính ảnh D + hiệu ứng (mảng rời) của khung cũ;
- hoàn thiện ở ẢNH TO như dáng đứng D (kim5.cmd_final): ô Codex phóng về đúng độ phân giải ảnh D (P_D điểm ảnh to cho một
  điểm tấm ×2), nét trong tối (V < 0,42) nới MinFilter 5, viền ngoài = alpha nới 10 điểm màu nâu ấm (92, 44, 18) mờ 1,5,
  rồi thu MỘT lần (Lanczos premultiplied) + A.clean_edge. Không pet_art.ink sau khi thu (viền loang lổ, gần đen), không
  tô mảng / ép bảng màu; màu mỗi khung chỉ kéo nhẹ theo dáng đứng (v3.match_bands 0,8–1,25), điểm hồng / tím (đào,
  lưỡi, tim, mắt) giữ màu Codex (match_gold);
- khung khoá (chớp mắt, phồng họng, nói, khóc nhẹ, thả tim, choáng, cảnh giác, giận, đuổi ruồi) = dáng đứng + đúng phần
  Codex đổi trong ô (lock_inside: chỉ trong lòng dáng đứng + hiệu ứng rời, viền ngoài dáng đứng giữ nguyên); khóc 2–3, ăn 2–3 lấy nguyên ô Codex (cùng lưới với khóc 1 / ăn 1, ô khoá phủ
  cả con nên lock_onto không còn chỗ để dóng, lệch -8,-8 ra bóng đôi);
- ngủ: một dáng ngủ Codex + chữ zZ tím của khung cũ (hiệu ứng chung của game, giữ từng điểm, vị trí ×K quanh neo);
  khung 19, 23 (mắt cười sau bắt ruồi / bắt xu) dùng lại khung 4 (khung cũ cũng giống hệt nhau về hình).

  grids | run <N>[:lần] … | build | board
Thư mục: ai/kim_thiem/r5/anim (lưới, lần chạy, frames/), ra ai/kim_thiem/r5/out (pet_9312.png + .pet.bytes +
frame_keys.json, check/*.gif), bảng ai/kim_thiem/r5/anim_board.png + frames_x3.png.
"""
import json
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

import motions as M
import newpet as N
import pet_art as A
import stand3 as S3
import v2
import v3

KEY = 'kim_thiem'
BASE = N.AI / KEY / 'r5'
VDIR = BASE / 'd'
WORK = BASE / 'anim'
OUT = BASE / 'out'
OLD = N.AI / KEY / 'out_emotes'
SIDE, GAP, MARGIN, PADC = N.SIDE, N.GAP, N.MARGIN, 48
R2 = dict(ring=10, ring_col=(92, 44, 18), line_v=0.42, line_grow=5)    # như kim5.R2 (dáng đứng D)

COIN = 'the big gold coin with the square hole stays held in its mouth exactly like the original'
EYES = (0.18, -0.08, 1.02, 0.42)
FACE = (-0.05, -0.1, 1.08, 0.62)
BUB = (-0.05, -0.75, 1.6, 0.62)
HEART = (-0.2, -0.9, 1.2, 0.62)
WALK_DANCE = {k: v + f'; {COIN}' for k, v in M.WALK_DANCE.items()}
WALK_GREET = {k: v + f'; {COIN}' for k, v in M.WALK_GREET.items()}

# khung (chỉ số khung cũ) -> (chỗ giữ, chữ, tuỳ chọn). Chỗ giữ: 'self' = ảnh D + hiệu ứng rời của khung cũ, 'old' = khung
# cũ ×K, 'oldbody' = khung cũ ×K bỏ hiệu ứng rời. Tuỳ chọn: lock=(khung gốc, ô phần bbox khung gốc), at='ground' (đáy thân
# về đất như dáng đứng, mặc định) / 'ph' (đáy bbox như chỗ giữ: nhảy, bay, hop nhấc) / 'top' (đỉnh như chỗ giữ: treo)
FR = {
    1: ('self', ('the same sitting pose as the original; breathing: the cream throat under the chin puffed out big and '
                 'round like a balloon, the coin pushed a little forward'), dict(lock=(0, (0.15, 0.3, 1.1, 1.02)))),
    2: ('self', ('the same sitting pose as the original; breathing: the cream throat under the chin only slightly puffed '
                 'out'), dict(lock=(0, (0.15, 0.3, 1.1, 1.02)))),
    3: ('self', ('the same sitting pose as the original; a blink: both eyes HALF closed, the golden eyelids cover the top '
                 'half of each violet eye'), dict(lock=(0, EYES))),
    4: ('self', ('the same sitting pose as the original; a blink: both eyes fully closed, each eye a happy curved dark '
                 'line (like ^)'), dict(lock=(0, EYES))),
    17: ('self', ('the same sitting pose as the original, eyes looking at a tiny fly buzzing beside its head to the '
                  'right (the fly: a small dark body with two white wings)'), dict(lock=(0, (0.15, -0.45, 1.75, 0.5)))),
    18: ('self', ('the same sitting pose as the original; its long pink sticky tongue shoots out from the corner of the '
                  'mouth beside the coin, curving up to the right, catching the tiny fly on its round tip; ' + COIN),
         dict(lock=(0, (0.4, -0.45, 1.8, 0.9)))),
    5: ('old', ('hopping to the RIGHT, step 1: crouched low and squashed wide on the ground, ready to jump, like the '
                f'placeholder; {COIN}'), {}),
    6: ('old', ('hopping to the RIGHT, step 2: pushing off, the body stretched up and leaning forward, the back leg '
                f'pushing the ground, front feet lifted, like the placeholder; {COIN}'), dict(at='ph')),
    7: ('old', ('hopping to the RIGHT, step 3: in the air, the body stretched long and leaning forward, front feet reaching '
                f'forward, back leg trailing behind, like the placeholder; {COIN}'), dict(at='ph')),
    8: ('old', ('hopping to the RIGHT, step 4: landing, the body a little squashed, front feet touching down, like the '
                f'placeholder; {COIN}'), {}),
    9: ('oldbody', ('asleep: sitting low and relaxed like the placeholder, the head lowered a little, eyes closed as '
                    f'peaceful curved lines, a calm smile; {COIN}; NO bubble, NO letters'), {}),
    13: ('old', f'jumping up: the body stretched tall, the legs hanging below, like the placeholder; {COIN}', dict(at='ph')),
    14: ('old', ('floating in the air like the placeholder: both front legs spread out wide to the sides, the back legs '
                 f'dangling, a happy face; {COIN}'), dict(at='ph')),
    15: ('old', ('floating in the air like the cell before, the front legs a little lower, legs slightly different, like '
                 f'the placeholder; {COIN}'), dict(at='ph')),
    16: ('old', ('seen from BEHIND, hanging and climbing exactly like the placeholder: the back of the round golden head '
                 'with the two round eye domes on top, the golden back, the red cord seen from behind, both front legs '
                 'raised up holding on, the back legs dangling; no face and no coin visible'), dict(at='top')),
    20: ('old', ('tossing its coin, like the placeholder: the head tilted up, the mouth wide open (pink inside), eyes '
                 'looking up, the big gold coin with the square hole flying just above its head'), {}),
    21: ('old', ('the same tossing toad, mouth wide open, looking up, the coin higher above its head spinning, seen '
                 'edge-on as a thin gold oval, like the placeholder'), {}),
    22: ('old', ('the same tossing toad, mouth wide open, looking up, the coin coming back down just above its head, like '
                 'the placeholder'), {}),
    24: ('self', f'the same sitting pose as the original, eyes bright looking up a little as if listening; {COIN}',
         dict(lock=(0, FACE))),
    25: ('self', ('talking: the same sitting pose as the original, eyebrows raised, a small round white speech bubble '
                  f'with three dark dots beside the top-right of its head; {COIN}'), dict(lock=(0, BUB))),
    26: ('self', ('talking: the same sitting pose as the original, eyes bright, the white speech bubble with three dots '
                  f'a little bigger; {COIN}'), dict(lock=(0, BUB))),
    27: ('old', ('sad and crying like the placeholder: worried eyebrows, both eyes squeezed shut, big streams of light-blue '
                 f'tears running down both cheeks; {COIN}'), {}),
    28: ('old', ('the same crying toad as the cell before; only the tears change: more light-blue tear drops flying out '
                 f'to both sides; {COIN}'), {}),
    29: ('old', ('the same crying toad as the cell before; only the tears change: tear drops falling down and small '
                 f'splashes on the ground beside it; {COIN}'), {}),
    30: ('self', ('the same sitting pose as the original, sniffling: worried eyebrows, eyes open and watery with one '
                  f'small light-blue tear drop at each eye; {COIN}'), dict(lock=(0, FACE))),
    31: ('self', ('the same sitting pose as the original, blushing pink cheeks, eyes happily closed, one small pink '
                  f'heart floating above the head; {COIN}'), dict(lock=(0, HEART))),
    32: ('self', ('the same sitting pose as the original, blushing, eyes happily closed, two small pink hearts floating '
                  f'above the head; {COIN}'), dict(lock=(0, HEART))),
    33: ('self', ('the same sitting pose as the original, blushing strongly, both eyes turned into pink hearts, three '
                  f'small pink hearts floating above the head; {COIN}'), dict(lock=(0, HEART))),
    34: ('self', ('the same sitting pose as the original, blushing lightly, happy half-closed eyes, two small pink hearts '
                  f'floating higher above the head; {COIN}'), dict(lock=(0, HEART))),
    35: ('old', ('eating like the placeholder: sitting, holding a small round pink peach with a green leaf in its front '
                 'feet in front of its chest, eyes closed happily, the coin pushed to the side of its mouth'), {}),
    36: ('old', 'the same eating toad as the cell before, chewing with puffed cheeks, a bite taken out of the peach',
         {}),
    37: ('old', 'the same eating toad as the cell before, chewing, a few tiny crumbs falling from the peach',
         {}),
    38: ('old', ('standing up tall on its back legs like the placeholder, the front feet raised, chest out, eyes bright, '
                  f'a proud face; {COIN}'), {}),
    39: ('self', ('dazed: the same sitting pose as the original, one eye shut, the other eye a white-and-dark spiral, a '
                  'big pale-blue sweat drop beside the head, two small yellow five-point stars above the head; '
                  f'{COIN}'), dict(lock=(0, (-0.2, -0.75, 1.2, 0.62)))),
    40: ('old', ('crouching low and wide like the placeholder, growling: angry slanted eyebrows, narrowed eyes glaring to '
                 f'the RIGHT, cheeks puffed out; {COIN}'), {}),
    41: ('self', ('the same sitting pose as the original with a confident smug look: eyes half closed, eyebrows raised, '
                  f'one small gold four-point sparkle beside the head; {COIN}'), dict(lock=(0, (-0.05, -0.5, 1.4, 0.62)))),
    42: ('self', ('furious: the same sitting pose as the original, angry slanted eyebrows, angry eyes, red puffed cheeks, '
                  f'two small puffs of white steam shooting up from the top of the head; {COIN}'),
         dict(lock=(0, (-0.2, -0.75, 1.2, 0.62)))),
    43: ('old', ('ATTACK wind-up: crouched low and squashed wide, leaning back to the LEFT, determined narrowed eyes '
                 f'looking to the RIGHT, like the placeholder; {COIN}'), {}),
    44: ('old', ('ATTACK: lunging forward to the RIGHT close above the ground, its long pink sticky tongue whipping out to '
                 'the right from under the coin, as long as its body, with a small gold four-point sparkle at the round '
                 'tip, like the placeholder'), {}),
    45: ('old', ('ATTACK hit: the same lunge, the tongue at full length to the right, a burst of small shiny gold coins '
                 'and gold sparkles at its tip, like the placeholder'), {}),
    46: ('old', WALK_DANCE['d1'], {}),
    47: ('old', WALK_DANCE['d2'], dict(at='ph')),
    48: ('old', WALK_DANCE['d3'], {}),
    49: ('old', WALK_GREET['g1'], {}),
    50: ('old', WALK_GREET['g2'], {}),
    51: ('old', WALK_GREET['g3'], {}),
}
FR['16b'] = FR[16]                                  # treo: vẽ hai ô để chọn
GROUPS = [[1, 2, 3], [4, 17, 18], [5, 6, 7], [8, 13, 9], [14, 15, 38], [16, '16b'], [20, 21, 22], [24, 25, 26],
          [27, 28, 29], [30, 31, 32], [33, 34, 39], [41, 42, 40], [35, 36, 37], [46, 47, 48], [49, 50, 51], [43, 44, 45]]
SAME = {19: 4, 23: 4}                               # khung cũ 19, 23 giống hệt khung 4 (mắt cười)
SLEEP = (9, 10, 11, 12)                             # thân ngủ = khung 9 Codex + chữ zZ của từng khung cũ
PICK = {}                                           # khung -> (lưới, lần) lấy từ lần chạy khác; '16': '16b' chọn ô kia

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at the same size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of Kim Thiem, the little golden money toad, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is THE APPROVED ARTWORK of the pet. Keep the top-left cell as it is.

The other cells are placeholders for NEW animation frames. Some placeholders are a copy of the approved artwork; others show an OLD, rougher version of the same toad (darker brownish gold, small coins hanging on its cord) ONLY to give the pose, the position and the effects. Redraw each of them as an EXACT COPY of the approved artwork of the top-left cell, only posed and with the expression that its line below says. The character design and drawing must not change at all: the same plump round toad silhouette, the same two round eye domes on top of the head with the same big round shiny VIOLET eyes and white catchlights, the same soft pink blush, the same wide smile, the same warm bright GOLDEN ORANGE-YELLOW skin with SMOOTH SOFT GRADIENT shading (lighter warm gold on top, deeper amber at the bottom, softly blended, never flat cel bands), the same glossy white highlights, the same big pale cream belly, the same PLAIN smooth red cord around the neck with NOTHING hanging on it (never draw the small coins of the old placeholder), the same BIG bright yellow gold coin with a dark-brown rim line and a dark square hole, the same three-toed feet with short toe lines, the same thick, smooth, even warm dark-brown outline and the same few clean thin inner lines. Do NOT simplify, do NOT restyle, do NOT add or remove any part, no warts, no spots, no texture, do NOT change any colour. Keep the toad the same size as in the top-left cell, facing RIGHT like the original, and where the placeholder is (feet on the placeholder's ground line unless the line says it is in the air).
Effects named in a line (hearts, tears, sparkles, stars, sweat drop, steam puffs, speech bubble, fly, tongue, peach, coins) are clean, crisp, simple shapes with a thin outline, drawn in the same soft style.

Smooth soft gradients exactly like the approved artwork; no grain, no noise, no blur, no specks. No text or letters. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The approved artwork (keep).
{cells}
"""


def big_ring(fig, r, col):
    """Như kim5.big_ring (nới alpha r điểm vuông) nhưng nới bằng r lần MaxFilter 3 (cùng kết quả, nhanh hơn MaxFilter 2r+1)."""
    pad = Image.new('RGBA', (fig.width + 4 * r, fig.height + 4 * r), (0, 0, 0, 0))
    pad.alpha_composite(fig, (2 * r, 2 * r))
    a = pad.getchannel('A').point(lambda x: 255 if x >= 128 else 0)
    for _ in range(r):
        a = a.filter(ImageFilter.MaxFilter(3))
    ring = Image.new('RGBA', pad.size, col + (0,))
    ring.putalpha(a.filter(ImageFilter.GaussianBlur(1.5)))
    ring.alpha_composite(pad)
    return ring


def big_lines(fig, thr, grow):
    import kim5
    return kim5.big_lines(fig, thr, grow)


def keyed_big(im):
    """Tách magenta như kim5.cmd_final (không main_part: giữ hiệu ứng rời)."""
    part = A.P.key(im.convert('RGBA'), edges_only=True)
    A.B.fill_holes(part, 60, 400)
    part.putalpha(part.getchannel('A').point(lambda x: 0 if x < 60 else x))
    return part


def d_fig():
    p = WORK / 'd_fig.png'
    if not p.exists():
        part = A.main_part(keyed_big(Image.open(VDIR / 'draw' / 'out.png')))
        part.crop(v2.bbox(part, 128)).save(p)
    return Image.open(p).convert('RGBA')


def p_d():
    """Số điểm ảnh to (ảnh D) cho một điểm tấm ×2 của dáng đứng D: như kim5.cmd_final (hình + viền thu về 88×72)."""
    fig = d_fig()
    r = R2['ring']
    w, h = fig.width + 2 * r + 4, fig.height + 2 * r + 4            # bbox sau viền (nới r + mờ 1,5)
    return 1 / min(88 / w, 72 / h)


def old_sheet():
    return json.loads((OLD / 'pet_9312.pet.bytes').read_text()), Image.open(OLD / 'pet_9312.png').convert('RGBA')


class Pet:
    def __init__(self):
        self.d, self.im = old_sheet()
        self.spec = A.spec(KEY)
        st = Image.open(VDIR / 'stand_1x.png').convert('RGBA')
        self.st_img = st.crop(v2.bbox(st))
        f0, _, _ = M.crop_frame(self.d, self.im, 0)
        ob = v2.bbox(f0)
        self.k = ((self.st_img.width / (ob[2] - ob[0])) + (self.st_img.height / (ob[3] - ob[1]))) / 2
        L = R = T = B_ = 0
        for i in range(len(self.d['frames'])):
            f = self.d['frames'][i]
            ax, ay = f['ax'] * 2 * self.k, f['ay'] * 2 * self.k
            L, R = max(L, ax), max(R, f['w'] * 2 * self.k - ax)
            T, B_ = max(T, ay), max(B_, f['h'] * 2 * self.k - ay)
        self.L, self.R, self.T, self.B = round(L) + PADC, round(R) + PADC, round(T) + PADC + 20, round(B_) + PADC
        self.size = (self.L + self.R, self.T + self.B)
        self.anchor = (self.L, self.T)
        ph0 = self.ph(0)
        pb = v2.bbox(ph0, 128)
        self.stand = Image.new('RGBA', self.size, (0, 0, 0, 0))
        cx = (pb[0] + pb[2]) / 2
        self.stand.alpha_composite(self.st_img, (round(cx - self.st_img.width / 2), pb[3] - self.st_img.height))
        self.sbb = v2.bbox(self.stand)
        self.fr = FR

    def ph(self, i, body_only=False):
        """Khung cũ i ×K, neo ×K về neo chung."""
        f, ax, ay = M.crop_frame(self.d, self.im, i)
        big = v2.down(f, (round(f.width * self.k), round(f.height * self.k)))
        c = Image.new('RGBA', self.size, (0, 0, 0, 0))
        c.alpha_composite(big, (self.anchor[0] - round(ax * self.k), self.anchor[1] - round(ay * self.k)))
        return A.main_part(c, thr=40) if body_only else c

    def fx(self, i):
        """Hiệu ứng rời của khung cũ i (mảng không dính thân), ×K."""
        c = self.ph(i)
        body = A.main_part(c, thr=40)
        m = body.getchannel('A').point(lambda v: 255 if v else 0).filter(ImageFilter.MaxFilter(3))
        return Image.composite(Image.new('RGBA', c.size, (0, 0, 0, 0)), c, m)

    def src(self, k):
        return int(str(k).rstrip('b'))

    def draft(self, k):
        mode = self.fr[k][0]
        i = self.src(k)
        if mode == 'old':
            return self.ph(i)
        if mode == 'oldbody':
            return self.ph(i, True)
        c = self.stand.copy()
        c.alpha_composite(self.fx(i))
        return c

    def region(self, keys):
        boxes = [self.sbb]
        for k in keys:
            b = v2.bbox(self.draft(k))
            w, h = b[2] - b[0], b[3] - b[1]
            boxes.append((b[0] - 0.1 * w, b[1] - 0.15 * h, b[2] + 0.12 * w, b[3] + 0.04 * h))
        x0, y0 = round(min(b[0] for b in boxes)) - MARGIN, round(min(b[1] for b in boxes)) - MARGIN
        x1, y1 = round(max(b[2] for b in boxes)) + MARGIN, round(max(b[3] for b in boxes)) + MARGIN
        side = max(x1 - x0, y1 - y0)
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
        x0 = max(0, min(cx - side // 2, self.size[0] - side))
        y0 = max(0, min(cy - side // 2, self.size[1] - side))
        return (x0, y0, min(self.size[0], x0 + side), min(self.size[1], y0 + side))

    def reference(self, rgn, S, cw, ch):
        """Ảnh D lớn thu về khớp bbox dáng đứng (cỡ ô lưới)."""
        fig = d_fig()
        x0, y0, x1, y1 = self.sbb
        big = v2.down(fig, (round((x1 - x0) * S), round((y1 - y0) * S)))
        cell = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        cell.alpha_composite(big, (round((x0 - rgn[0]) * S), round((y0 - rgn[1]) * S)))
        return cell

    def cell_img(self, k, rgn, S, cw, ch):
        if self.fr[k][0] == 'self':                 # ảnh D nét + hiệu ứng khung cũ
            cell = self.reference(rgn, S, cw, ch)
            cell.alpha_composite(self.fx(self.src(k)).crop(rgn).resize((cw, ch), Image.LANCZOS))
            return cell
        return self.draft(k).crop(rgn).resize((cw, ch), Image.LANCZOS)


def cmd_grids():
    WORK.mkdir(parents=True, exist_ok=True)
    p = Pet()
    for gi, keys in enumerate(GROUPS):
        rgn = p.region(keys)
        rw, rh = rgn[2] - rgn[0], rgn[3] - rgn[1]
        S = min((SIDE - 3 * GAP) / (2 * rw), (SIDE - 3 * GAP) / (2 * rh))
        cw, ch = round(rw * S), round(rh * S)
        W = H = max(2 * cw + 3 * GAP, 2 * ch + 3 * GAP)
        g = Image.new('RGBA', (W, H), (255, 0, 255, 255))
        cells = []
        for c in range(4):
            x, y = GAP + (c % 2) * (cw + GAP), GAP + (c // 2) * (ch + GAP)
            cells.append([x, y, cw, ch])
            if c == 0:
                g.alpha_composite(p.reference(rgn, S, cw, ch), (x, y))
            elif c - 1 < len(keys):
                g.alpha_composite(p.cell_img(keys[c - 1], rgn, S, cw, ch), (x, y))
        g.convert('RGB').save(WORK / f'g{gi}_in.png')
        json.dump({'size': [W, H], 'cells': cells, 'keys': keys, 'region': list(rgn), 'S': S, 'canvas': list(p.size),
                   'anchor': list(p.anchor)}, open(WORK / f'g{gi}_lay.json', 'w'))
        lines = []
        for c, k in enumerate(keys):
            t = p.fr[k][1]
            lines.append(f'{c + 2}. {t[0].upper() + t[1:]}.')
        lines += [f'{c + 2}. Empty: plain magenta.' for c in range(len(keys), 3)]
        (WORK / f'g{gi}_prompt.txt').write_text(PROMPT.format(cells='\n'.join(lines)))
        print(f'g{gi}: {keys} vùng {rgn} S {S:.2f}')
    print(f'K {p.k:.3f}, khung chung {p.size}, neo {p.anchor}, dáng đứng {p.st_img.size}, P_D {p_d():.2f}')


def run_job(job):
    parts = job.split(':')
    gi, t = int(parts[0]), int(parts[1]) if len(parts) > 1 else 1
    run = WORK / f'run_g{gi}_r{t}'
    if not (run / 'out.png').exists():
        subprocess.run(['./codex_run.sh', str(run), str(WORK / f'g{gi}_in.png'), str(WORK / f'g{gi}_prompt.txt'),
                        'in.png'], cwd=N.HERE, capture_output=True)
    ok = (run / 'out.png').exists()
    if ok and t == 1 and not (WORK / f'g{gi}.png').exists():
        Image.open(run / 'out.png').save(WORK / f'g{gi}.png')
    return job, ok


# ---------- dựng ----------

def cut_big(png, lay, size, pd):
    """Như motions.cut_quads (phần tư ảnh quanh mỗi ô) nhưng hoàn thiện ở ảnh to như dáng đứng D: phóng phần tư về P_D
    điểm cho một điểm tấm, nét trong + viền ngoài (R2), thu một lần về cỡ tấm, clean_edge."""
    out = Image.open(png).convert('RGB')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) > 0.03:
        raise ValueError(f'{png}: Codex đổi tỉ lệ ({out.size} so với {W}x{H})')
    cells = lay['cells']
    xm = (cells[0][0] + cells[0][2] + cells[1][0]) / 2
    ym = (cells[0][1] + cells[0][3] + cells[2][1]) / 2
    rx0, ry0, rx1, ry1 = lay['region']
    kin = (rx1 - rx0) / cells[0][2]                     # điểm tấm cho một điểm ảnh vào lưới
    u = pd * kin / fx                                   # phóng ảnh Codex lên cỡ ảnh D
    r = R2['ring']
    res = []
    for c, (x, y, cw, ch) in enumerate(cells):
        qx0, qx1 = (0, xm) if c % 2 == 0 else (xm, W)
        qy0, qy1 = (0, ym) if c // 2 == 0 else (ym, H)
        part = keyed_big(out.crop((round(qx0 * fx), round(qy0 * fy), round(qx1 * fx), round(qy1 * fy))))
        if c == 0 or v2.bbox(part, 160) is None:
            res.append(None)
            continue
        big = v2.down(part, (round(part.width * u), round(part.height * u)))
        big = big_ring(big_lines(big, R2['line_v'], R2['line_grow']), r, R2['ring_col'])
        small = v2.down(big, (round(big.width / pd), round(big.height / pd)))
        cv = Image.new('RGBA', size, (0, 0, 0, 0))
        cv.alpha_composite(small, (round(rx0 + (qx0 - x) * kin - 2 * r / pd), round(ry0 + (qy0 - y) * kin - 2 * r / pd)))
        A.clean_edge(cv)
        res.append(cv)
    return res


def drop_specks(img, small=8):
    """Bỏ mảng rời < small điểm (alpha > 8)."""
    a = img.getchannel('A').load()
    px = img.load()
    W, H = img.size
    seen, n = set(), 0
    for y0 in range(H):
        for x0 in range(W):
            if a[x0, y0] > 8 and (x0, y0) not in seen:
                st, comp = [(x0, y0)], [(x0, y0)]
                seen.add((x0, y0))
                while st:
                    x, y = st.pop()
                    for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and a[q] > 8:
                            seen.add(q)
                            st.append(q)
                            comp.append(q)
                if len(comp) < small:
                    for q in comp:
                        px[q] = (0, 0, 0, 0)
                    n += 1
    return n


def lock_inside(stand, img, zone):
    """Khung khoá theo dáng đứng, chặt hơn motions.lock_onto: viền ngoài dáng đứng giữ nguyên (Codex vẽ đầu lệch 1–2 điểm
    thì lock_onto để lại mẩu viền ma mờ ngoài đầu). Lấy từ ô Codex (đã dóng như lock_onto):
    - trong lòng dáng đứng (alpha > 200 co 1 điểm: mắt xa nằm sát viền, co nhiều còn sót mẩu mắt mở), trong ô: chỗ khác dáng đứng > 40 (bỏ điểm lẻ, nới 3, mép 1);
    - hiệu ứng: mảng Codex ngoài dáng đứng (nới 2) sau khi mở 3×3 (bỏ dải viền mảnh), từ 20 điểm, không bám sát dáng
      đứng (big_parts near), nới 2 điểm; riêng mảng chạm viền (lưỡi, cuống hơi, giọt mồ hôi nối qua viền) nới 5 vào dải
      viền dáng đứng; tim / sao cách đầu vài điểm không nới vào (nới vào thì kéo theo viền đầu Codex cao hơn), trong ô."""
    zm = Image.new('L', stand.size, 0)
    ImageDraw.Draw(zm).rectangle(zone, fill=255)
    dx, dy = A.align(img, stand, zm)
    moved = A.shift(img, dx, dy)
    sa = stand.getchannel('A')
    inner = sa.point(lambda v: 255 if v > 200 else 0)
    inner = inner.filter(ImageFilter.MinFilter(3))
    ch = ImageChops.difference(moved, stand).convert('L').point(lambda v: 255 if v > 40 else 0)
    ch = ch.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MaxFilter(7))
    m_in = ImageChops.multiply(ImageChops.multiply(ch, inner), zm)
    outside = sa.point(lambda v: 255 if v > 30 else 0).filter(ImageFilter.MaxFilter(5))
    fx = ImageChops.subtract(moved.getchannel('A').point(lambda v: 255 if v > 128 else 0), outside)
    fx = fx.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    near = outside
    for _ in range(4):
        near = near.filter(ImageFilter.MaxFilter(3))
    fx = big_parts(fx, 20, near)
    fx2 = fx.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MaxFilter(3))
    fx5 = big_parts(fx, 1, touch=outside.filter(ImageFilter.MaxFilter(3))).filter(ImageFilter.MaxFilter(3))
    fx5 = fx5.filter(ImageFilter.MaxFilter(3))
    for _ in range(3):
        fx5 = fx5.filter(ImageFilter.MaxFilter(3))
    m_fx = ImageChops.multiply(ImageChops.lighter(fx2, ImageChops.multiply(fx5, outside)), zm)
    mask = ImageChops.lighter(m_in.filter(ImageFilter.GaussianBlur(1)), m_fx)
    out = Image.composite(moved, stand, mask)
    return A.main_part(out, zone=zone, keep=12), (dx, dy)


def big_parts(m, least, near=None, touch=None):
    """Mặt nạ chỉ giữ mảng liền (4 hướng) từ least điểm; có near thì bỏ mảng có > 60% điểm nằm trong near (dải viền ma
    bám sát dáng đứng khi Codex vẽ đầu cao hơn 1–2 điểm); có touch thì chỉ giữ mảng chạm touch."""
    nr = near.load() if near else None
    tc = touch.load() if touch else None
    px = m.load()
    W, H = m.size
    seen = set()
    out = Image.new('L', m.size, 0)
    op = out.load()
    for y0 in range(H):
        for x0 in range(W):
            if px[x0, y0] and (x0, y0) not in seen:
                st, comp = [(x0, y0)], [(x0, y0)]
                seen.add((x0, y0))
                while st:
                    x, y = st.pop()
                    for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and px[q]:
                            seen.add(q)
                            st.append(q)
                            comp.append(q)
                if tc and not any(tc[q] for q in comp):
                    continue
                if len(comp) >= least and not (nr and sum(1 for q in comp if nr[q]) > 0.6 * len(comp)):
                    for q in comp:
                        op[q] = 255
    return out


def match_gold(img, ref):
    """v3.match_bands, nhưng điểm hồng / tím / tím hồng (sắc 270–350°: đào, lưỡi, tim, mắt) giữ màu Codex: dải 300–330°
    của dáng đứng chỉ là má hồng, kéo theo nó làm quả đào và lưỡi xỉn tím (S×0,8)."""
    import colorsys
    src = img.copy()
    log = v3.match_bands(img, ref)
    sp, px = src.load(), img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = sp[x, y]
            if a and 0.75 <= colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0] <= 0.97:
                px[x, y] = sp[x, y]
    return log


def finish(p, k, img, built):
    log = [match_gold(img, p.stand)]
    opt = p.fr[k][2]
    if opt.get('lock'):
        base_k, frac = opt['lock']
        base = p.stand if base_k == 0 else built[base_k]
        b = v2.bbox(base, 128)
        w, h = b[2] - b[0], b[3] - b[1]
        zone = (round(b[0] + frac[0] * w), round(b[1] + frac[1] * h), round(b[0] + frac[2] * w), round(b[1] + frac[3] * h))
        img, off = lock_inside(base, img, zone) if base_k == 0 else M.lock_onto(base, img, zone)
        log.append(f'khoá theo {base_k}, dời {off}')
    elif opt.get('at') == 'top':
        dy = v2.bbox(p.draft(k), 128)[1] - v2.bbox(img, 128)[1]
        img = A.shift(img, 0, dy)
        log.append(f'đỉnh như chỗ giữ ({dy:+d})')
    elif opt.get('at') == 'ph':
        dy = v2.bbox(p.draft(k), 128)[3] - v2.bbox(A.main_part(img, thr=128), 128)[3]
        img = A.shift(img, 0, dy)
        log.append(f'đáy như chỗ giữ ({dy:+d})')
    else:
        dy = p.sbb[3] - M.body_bottom(img)
        img = A.shift(img, 0, dy)
        log.append(f'đáy về đất ({dy:+d})')
    log.append(f'bỏ {drop_specks(img)} chấm')
    return img, '; '.join(log)


def zz_letters(p, i):
    """Chữ zZ tím của khung cũ i (giữ từng điểm), đặt theo vị trí ×K quanh neo."""
    f, ax, ay = M.crop_frame(p.d, p.im, i)
    import colorsys
    let = Image.new('RGBA', f.size, (0, 0, 0, 0))
    src, dst = f.load(), let.load()
    for y in range(f.height):
        for x in range(f.width):
            r, g, b, a = src[x, y]
            if a and (0.62 < colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)[0] < 0.86):
                dst[x, y] = (r, g, b, a)
    bb = v2.bbox(let)
    out = Image.new('RGBA', p.size, (0, 0, 0, 0))
    if not bb:
        return out
    # mỗi chữ (mảng rời) đặt riêng: góc trên trái chữ ×K quanh neo, cỡ chữ giữ
    a = let.getchannel('A').point(lambda v: 255 if v else 0)
    seen = set()
    la = a.load()
    for y0 in range(let.height):
        for x0 in range(let.width):
            if la[x0, y0] and (x0, y0) not in seen:
                st, comp = [(x0, y0)], [(x0, y0)]
                seen.add((x0, y0))
                while st:
                    x, y = st.pop()
                    for dx in (-1, 0, 1):
                        for dy in (-1, 0, 1):
                            q = (x + dx, y + dy)
                            if 0 <= q[0] < let.width and 0 <= q[1] < let.height and q not in seen and la[q]:
                                seen.add(q)
                                st.append(q)
                                comp.append(q)
                if len(comp) < 8:
                    continue
                xs, ys = [q[0] for q in comp], [q[1] for q in comp]
                box = (min(xs), min(ys), max(xs) + 1, max(ys) + 1)
                piece = let.crop(box)
                cx, cy = (box[0] + box[2]) / 2 - ax, (box[1] + box[3]) / 2 - ay
                out.alpha_composite(piece, (round(p.anchor[0] + cx * p.k - piece.width / 2),
                                            round(p.anchor[1] + cy * p.k - piece.height / 2)))
    return out


def cmd_build():
    p = Pet()
    pd = p_d()
    fdir = WORK / 'frames'
    fdir.mkdir(exist_ok=True)
    built, log = {0: p.stand}, []
    for gi, keys in enumerate(GROUPS):
        png = WORK / f'g{gi}.png'
        if not png.exists():
            log.append(f'g{gi}: CHƯA CÓ ẢNH {keys}')
            continue
        lay = json.load(open(WORK / f'g{gi}_lay.json'))
        res = cut_big(png, lay, p.size, pd)
        for j, k in enumerate(keys):
            img = res[1 + j]
            pk = PICK.get(k)
            if isinstance(pk, tuple):
                img = cut_big(WORK / f'run_g{pk[0]}_r{pk[1]}' / 'out.png', lay, p.size, pd)[1 + j]
            if img is None:
                log.append(f'{k}: ô trống')
                continue
            img, how = finish(p, k, img, built)
            built[k] = img
            img.save(fdir / f'{k}.png')
            log.append(f'{str(k):4} g{gi}: trùng dáng đứng {M.iou(p.stand, img):.3f}, trùng chỗ giữ '
                       f'{M.iou(p.draft(k), img):.3f}; {M.colour_check(p.stand, img)}; chấm rời {M.specks(img)}; {how}')
    if PICK.get(16) == '16b' and '16b' in built:
        built[16] = built['16b']
    for i, j in SAME.items():
        if j in built:
            built[i] = built[j]
    if 9 in built:
        body = built[9]
        for i in SLEEP:
            img = body.copy()
            img.alpha_composite(zz_letters(p, i))
            drop_specks(img)
            built[i] = img
            img.save(fdir / f'{i}.png')
    (WORK / 'check.txt').write_text('\n'.join(log) + '\n')
    print('\n'.join(log))
    n = len(p.d['frames'])
    miss = [i for i in range(n) if i not in built]
    if miss:
        print('THIẾU khung:', miss)
        return
    ax, ay = p.anchor
    crops = [M.crop_new(built[i], ax, ay) for i in range(n)]
    import math
    width = 2 * round(math.sqrt(sum(c[0].width * c[0].height for c in crops) * 1.3) / 2)
    width = max(width, max(c[0].width for c in crops))
    width += width % 2
    sheet, boxes = A.B.pack([c[0] for c in crops], width)
    if sheet.height % 2:
        sheet = sheet.crop((0, 0, sheet.width, sheet.height + 1))
    frames = []
    for i, ((img, fax, fay), (bx, by, bw, bh)) in enumerate(zip(crops, boxes)):
        f = dict(p.d['frames'][i])
        f.update({'x': bx // 2, 'y': by // 2, 'w': bw // 2, 'h': bh // 2, 'ax': fax, 'ay': fay})
        frames.append(f)
    d = json.loads(json.dumps(p.d))
    d['frames'] = frames
    d['size'] = [sheet.width // 2, sheet.height // 2]
    OUT.mkdir(parents=True, exist_ok=True)
    sheet.save(OUT / 'pet_9312.png')
    (OUT / 'pet_9312.pet.bytes').write_bytes(A.write_pet(d))
    (OUT / 'frame_keys.json').write_text(json.dumps({str(i): (f'g{next(g for g, ks in enumerate(GROUPS) if i in ks)}'
                                                             if any(i in ks for ks in GROUPS) else
                                                             ('đứng D' if i == 0 else f'= khung {SAME.get(i, 9)}'))
                                                     for i in range(n)}, ensure_ascii=False, indent=0))
    same_states = d['states'] == p.d['states']
    print(f'pet_9312: tấm {sheet.size}, {len(frames)} khung, trạng thái giữ nguyên: {same_states}')
    review(p, d, sheet)


# ---------- xem ----------

GREY = (128, 128, 128, 255)


def canvas_of(p, d, sheet, i):
    f = d['frames'][i]
    fr = sheet.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2))
    c = Image.new('RGBA', p.size, (0, 0, 0, 0))
    c.alpha_composite(fr, (p.anchor[0] - f['ax'] * 2, p.anchor[1] - f['ay'] * 2))
    return c


def review(p, d, sheet):
    """GIF mỗi trạng thái (×1, ×3) ở out/check/, bảng ×3 mọi khung ở r5/frames_x3.png."""
    chk = OUT / 'check'
    chk.mkdir(exist_ok=True)
    allf = [canvas_of(p, d, sheet, i) for i in range(len(d['frames']))]
    bbs = [v2.bbox(f) for f in allf]
    box = (max(0, min(b[0] for b in bbs) - 6), max(0, min(b[1] for b in bbs) - 6),
           min(p.size[0], max(b[2] for b in bbs) + 6), min(p.size[1], max(b[3] for b in bbs) + 6))
    for name, s in d['states'].items():
        fr = [allf[i].crop(box) for i in s['frames']]
        dur = [M.hold_ms(d, s, i) for i in s['frames']]
        for scale, tag in ((1, '1x'), (3, '3x')):
            g = [A.on(GREY, f).resize((f.width * scale, f.height * scale), Image.NEAREST).convert('RGB') for f in fr]
            if len(g) == 1:
                st = A.on(GREY, allf[0].crop(box)).resize(g[0].size, Image.NEAREST).convert('RGB')
                g, du = [st, g[0]], [600, dur[0]]
            else:
                du = dur
            g[0].save(chk / f'{name}_{tag}.gif', save_all=True, append_images=g[1:], duration=du, loop=0)
    # bảng ×3: mỗi khung cắt sát hình + lề, cùng neo trong hàng
    Z, cols = 3, 8
    tiles = []
    for i, f in enumerate(allf):
        b = v2.bbox(f)
        t = f.crop((b[0] - 3, b[1] - 3, b[2] + 3, b[3] + 3))
        tiles.append((i, t))
    cw = max(t.width for _, t in tiles) * Z + 8
    ch = max(t.height for _, t in tiles) * Z + 22
    rows = (len(tiles) + cols - 1) // cols
    sheet3 = Image.new('RGBA', (cols * cw, rows * ch), GREY)
    dr = ImageDraw.Draw(sheet3)
    for n, (i, t) in enumerate(tiles):
        x, y = (n % cols) * cw, (n // cols) * ch
        sheet3.alpha_composite(t.resize((t.width * Z, t.height * Z), Image.NEAREST), (x + 4, y + 18))
        name = next((nm for nm, s in d['states'].items() if i in s['frames']), '')
        dr.text((x + 4, y + 3), f'{i} {name}', fill=(255, 255, 255, 255))
    sheet3.convert('RGB').save(BASE / 'frames_x3.png')
    print('đã ghi', chk, BASE / 'frames_x3.png')


def cmd_board():
    """Cỡ thật trên ảnh điện thoại (stand3.SHOT, 1 điểm tấm ×2 = 1 điểm màn hình, đất y 663): mỗi hàng là dải sân, các
    trạng thái (khung khác nhau liền nhau) trái và phải nhân vật; hàng NEW ngay trên hàng OLD (tấm chờ cũ) cùng chỗ."""
    p = Pet()
    shot = Image.open(S3.SHOT).convert('RGBA')
    BAND = (430, 700)
    band = shot.crop((0, BAND[0], 2400, BAND[1]))
    gy = S3.GROUND - BAND[0]
    font = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 18)
    sets = []
    for tag, d, sheet in (('NEW', json.loads((OUT / 'pet_9312.pet.bytes').read_text()),
                           Image.open(OUT / 'pet_9312.png').convert('RGBA')),
                          ('OLD', p.d, p.im)):
        old = tag == 'OLD'
        frames = []
        for i, f in enumerate(d['frames']):
            fr = sheet.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2))
            frames.append((fr, f['ax'] * 2, f['ay'] * 2, f.get('lift', 0) * 2))
        sets.append((tag, d, frames))
    d = sets[0][1]
    items = []
    for name, s in d['states'].items():
        uniq = [i for j, i in enumerate(s['frames']) if i not in s['frames'][:j]]
        wn = sum(max(sets[0][2][i][0].width, sets[1][2][i][0].width) + 10 for i in uniq) + 16
        items.append((name, uniq, wn))
    slots = [(20, 1100), (1440, 2390)]
    rows, cur, si, x = [], [], 0, slots[0][0]
    for it in items:
        if x + it[2] > slots[si][1]:
            si += 1
            if si == len(slots):
                rows.append(cur)
                cur, si = [], 0
            x = slots[si][0]
        cur.append((it, x))
        x += it[2]
    if cur:
        rows.append(cur)
    board = Image.new('RGBA', (2400, band.height * len(rows) * 2 + 40), (0, 0, 0, 255))
    dr = ImageDraw.Draw(board)
    for r, row in enumerate(rows):
        for si, (tag, d_, frames) in enumerate(sets):
            y0 = 40 + (2 * r + si) * band.height
            board.alpha_composite(band, (0, y0))
            for (name, uniq, _), x in row:
                dr.text((x, y0 + 8), f'{tag} {name}', font=font, fill=(255, 255, 255, 255), stroke_width=3,
                        stroke_fill=(20, 10, 0, 255))
                for i in uniq:
                    fr, ax, ay, lift = frames[i]
                    w = max(sets[0][2][i][0].width, sets[1][2][i][0].width)
                    if name == 'hang':
                        top = y0 + 40
                        board.alpha_composite(fr, (x, top))
                    else:
                        board.alpha_composite(fr, (x, y0 + gy - ay - lift))
                    x += w + 10
    dr.text((1200, 8), 'Kim Thiem 9312 redraw (D): every state, NEW row above OLD row, 1 sheet px = 1 screen px, ground '
                       f'y {S3.GROUND}', font=font, fill=(255, 255, 255, 255), stroke_width=3,
            stroke_fill=(20, 10, 0, 255), anchor='ma')
    board.convert('RGB').save(BASE / 'anim_board.png', dpi=(144, 144))
    print('đã ghi', BASE / 'anim_board.png', board.size)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'grids':
        cmd_grids()
    elif cmd == 'run':
        with ThreadPoolExecutor(3) as ex:
            for j, ok in ex.map(run_job, sys.argv[2:]):
                print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)
    elif cmd == 'build':
        cmd_build()
    elif cmd == 'board':
        cmd_board()
