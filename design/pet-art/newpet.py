#!/usr/bin/env python3
"""Bộ động tác đủ cho thú mới chủ game chọn 12/12 (vòng 3): Nghê 9316 (nghe/a), Ngựa sắt Gióng 9318 (ngua_giong/b),
Hồ ly 9319 (ho_ly/b). Mã là mã tạm. Khuôn: Chồn 9300 / Thần Long 9311 (cùng số khung, nhịp, neo, emote).

Luật chủ game: dáng đứng đã chọn (ai/<khoá>/<bản>/master.png, tô mảng) là thiết kế, KHÔNG vẽ lại, không đơn giản hoá.
Cách làm như v3/v4 (Thần Long) và motions.py:
- lưới Codex 2×2: ô 1 = master, 3 ô = chỗ giữ (khung Thần Long 9311 cùng số, chỉ lấy dáng; khung chỉ đổi mặt / đuôi
  thì chỗ giữ là chính dáng đứng của thú mới);
- khung khoá (chớp mắt, đuôi đung đưa, nói, khóc, thả tim, ăn) = khung gốc + đúng phần Codex đổi trong ô (lock_onto);
- màu ép về bảng màu master (v3.to_palette), viền ngoài tô lại (v3.finish), đáy về mặt đất;
- kiểm từng khung: độ trùng dáng với dáng đứng, màu thân (colour_check), chấm rời (specks);
- ngủ: một dáng ngủ Codex + chữ zZ tím vẽ bằng font (không để Codex vẽ chữ).

  grids <khoá>          ai/<khoá>/anim/g<N>_in.png + lay + prompt
  run <khoá>:<N>[:lần] …  Codex (tối đa 3 cùng lúc), ai/<khoá>/anim/run_g<N>_r<lần>/, ảnh chọn chép về anim/g<N>.png
  build <khoá>          ai/<khoá>/out/pet_<mã>.png + .pet.bytes, anim/frames/, anim/check.txt, GIF ở out/check/
  board <khoá>…         ai/stand3/anim_board_<khoá>.png (cỡ thật 1,0 trên ảnh chụp p79)
  icon_in <khoá> / icon_cut <khoá> <lần>…   icon túi ở ai/<khoá>/icon/
"""
import json
import math
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

import pet_art as A
import v2
import v3
import motions as M

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
AI = HERE / 'ai'
TL_DIR = AI / 'than_long' / 'out_motions'          # Thần Long 9311 có cả dance/greet (55 khung)
SIDE, GAP, MARGIN, PADC = 1254, 36, 8, 60

PETS = {
    'nghe': dict(id=9316, v='a', name='Nghe, the little blue guardian lion-dog',
                 parts='the round head with the broad cream muzzle, the small round ears, every golden curly lock of the '
                       'mane, the golden elbow curls, the big golden spiral tail, the small gold pearl on the forehead, the '
                       'royal-blue body and the four short legs with round paws',
                 tail='the big golden spiral tail', tails_are='the big golden spiral tail is',
                 tail_zone=(-0.06, -0.12, 0.42, 0.75), t2_zone=(-0.06, -0.3, 0.42, 0.6),   # t2: bỏ mẩu vàng dưới đuôi
                 attack=('a short burst of bright golden light and three small gold four-point sparkles in front of its '
                         'open mouth to the right (a guardian roar)'),
                 food='a small round pink peach with a green leaf'),
    'ngua_giong': dict(id=9318, v='b', name='Ngua Sat Giong, the little iron horse of Saint Giong',
                       parts='the big head with the gold head plate, the eyes and ears, every orange-red flame of the mane '
                             'and of the tail, the steel-blue iron body with the gold chest armour, the four short legs with '
                             'gold-edged hooves',
                       tail='the flame mane and the flame tail', tails_are='the flames of the mane and of the tail are',
                       tail_zone=(-0.06, -0.15, 0.75, 0.65), t2_zone=(-0.06, -0.3, 0.75, 0.56),
                       attack=('a short burst of orange-red fire puffing out of its nostrils in front of the face to the '
                               'right, about half the body long, with two small yellow sparks'),
                       food='a small bundle of golden rice stalks'),
    'ho_ly': dict(id=9319, v='b', name='Ho Ly, the little violet fox spirit with five tails',
                  parts='the big head with the tall pointed ears, the pale-lavender muzzle and chest, the gold crescent-moon '
                        'mark on the forehead, all FIVE fluffy violet tails with their lavender tips and gold bands, the '
                        'violet body and the four short legs',
                  tail='the five tails', tails_are='the five tails are',
                  tail_zone=(-0.06, -0.12, 0.6, 0.8), t2_zone=(-0.06, -0.3, 0.6, 0.62),
                  attack=('a round ball of blue-violet fox-fire (a flat flame shape with a light centre) shooting out in '
                          'front of it to the right, about as big as its head, with two small sparkles'),
                  food='a small round pink peach with a green leaf'),
}

# khung mới: (khung Thần Long làm chỗ giữ hay 'stand', chữ, tuỳ chọn). Tuỳ chọn: lock=(khung gốc, ô phần của bbox khung
# gốc), air=độ cao đáy trên đất (điểm tấm), top=True (khung treo: đỉnh như chỗ giữ), room=(trái, phải, trên, dưới)
EYES = (0.45, -0.02, 1.04, 0.62)
FACE = (0.35, -0.75, 1.75, 0.75)


def frames_of(p):
    t, ta = p['tail'], p['tails_are']
    return {
        'b1': ('stand', 'the same standing pose as the original, eyes half closed in a blink', dict(lock=('stand', EYES))),
        'b2': ('stand', 'the same standing pose as the original, eyes fully closed in a blink (two curved lines)',
               dict(lock=('stand', EYES))),
        't1': ('stand', f'the same standing pose as the original; only {t} sway: {ta} swung a little UP and forward',
               dict(lock=('stand', p['tail_zone']))),
        't2': ('stand', f'the same standing pose as the original; only {t} sway: {ta} swung further UP and forward; '
                        f'{t} keep exactly the same shape, size, colours and pattern as the original, only rotated at '
                        'the root; nothing new drawn below or behind the body',
               dict(lock=('stand', p.get('t2_zone', p['tail_zone'])))),
        't3': ('stand', f'the same standing pose as the original; only {t} sway: {ta} swung DOWN and back; '
                        f'{t} keep exactly the same shape, size, colours and pattern as the original, only rotated at '
                        'the root; nothing new drawn below or behind the body',
               dict(lock=('stand', p['tail_zone']))),
        'sl': (16, ('lying down asleep, curled low on the ground like the placeholder, chin resting on its front paws, '
                    f'eyes closed as curved lines, a peaceful smile, {t} curled around beside it; NO bubble, NO letters'),
               {}),
        'm1': (17, 'walking to the RIGHT: copy the leg positions of the placeholder exactly', {}),
        'm2': (18, 'walking to the RIGHT: copy the leg positions of the placeholder exactly', {}),
        'm3': (19, 'walking to the RIGHT: copy the leg positions of the placeholder exactly', {}),
        'jump': (20, 'jumping to the right, legs tucked under the body like the placeholder', {}),
        'f1': (21, 'floating in the air with the legs dangling like the placeholder', {}),
        'f2': (22, 'floating in the air with the legs dangling like the placeholder, slightly different', {}),
        'hang': (23, ('seen from BEHIND, hanging and climbing: the back of the head and the ears on top, the back and '
                      f'{t} hanging down, the front legs up holding on, exactly the placeholder\'s pose and size'),
                 dict(top=True)),
        'c1': (24, 'sitting like the placeholder, mouth closed, looking up a little as if listening', {}),
        'c2': (24, 'the same sitting pose as the cell before, mouth open talking, eyebrows raised',
               dict(lock=('c1', FACE))),
        'c3': (24, 'the same sitting pose as the cell before, mouth small and round as it speaks',
               dict(lock=('c1', FACE))),
        'cr1': (27, ('sad and crying like the placeholder: worried brows, eyes squeezed shut, streams of light-blue tears '
                     'running down, a few light-blue tear drops'), dict(room=(0.25, 0.25, 0.1, 0.05))),
        'cr2': (27, 'the same crying pose as the cell before; only the tears change: more light-blue drops flying out',
                dict(lock=('cr1', (0.4, -0.3, 1.3, 1.08)), room=(0.25, 0.25, 0.1, 0.05))),
        'cr3': (27, 'the same crying pose as the cell before; only the tears change: drops falling down to the ground',
                dict(lock=('cr1', (0.4, -0.3, 1.3, 1.08)), room=(0.25, 0.25, 0.1, 0.05))),
        'l1': (31, ('sitting like the placeholder, blushing pink cheeks, eyes happily closed, one small pink heart '
                    'floating above the head'), dict(room=(0.1, 0.1, 0.7, 0.02))),
        'l2': (31, 'the same pose as the cell before, blushing, two small pink hearts floating higher above the head',
               dict(lock=('l1', (-0.2, -1.0, 1.3, 0.7)), room=(0.1, 0.1, 0.7, 0.02))),
        'l3': (31, ('the same pose as the cell before, blushing strongly, the eyes turned into pink hearts, three small '
                    'pink hearts floating above the head'),
               dict(lock=('l1', (-0.2, -1.0, 1.3, 0.7)), room=(0.1, 0.1, 0.7, 0.02))),
        'e1': (37, f'lying low on its belly eating like the placeholder, holding {p["food"]} in its front paws, eyes '
                   'closed happily', {}),
        'e2': (37, f'the same eating pose as the cell before, chewing with puffed cheeks, a bite taken out of the food',
               dict(lock=('e1', (0.3, -0.4, 1.4, 1.08)))),
        'e3': (37, 'the same eating pose as the cell before, chewing, a few tiny crumbs falling',
               dict(lock=('e1', (0.3, -0.4, 1.4, 1.08)))),
        'rise': (44, 'standing up on its hind legs like the placeholder, front paws up, calm proud face',
                 dict(room=(0.1, 0.1, 0.4, 0.02))),
        'stun': (45, ('dazed like the placeholder: one eye shut, the other a white-and-dark spiral, mouth open, a big '
                      'pale-blue sweat drop above the head, two small yellow stars circling the head'),
                 dict(room=(0.1, 0.1, 0.5, 0.02))),
        'warn': (46, 'crouching low and growling like the placeholder: angry slanted eyes, mouth open showing small teeth',
                 {}),
        'alert': (47, ('sitting like the placeholder with a confident grin, eyes half closed, ears up, one small gold '
                       'four-point sparkle beside the head'), dict(room=(0.1, 0.2, 0.3, 0.02))),
        'angry': (48, ('furious like the placeholder: angry slanted eyes, mouth wide open, two small puffs of white steam '
                       'above the head'), dict(room=(0.1, 0.1, 0.5, 0.02))),
        'a1': (40, ('ATTACK wind-up: the same pet crouches low on all four legs, body pulled back to the LEFT, head down, '
                    'eyes narrowed and determined, ready to pounce to the RIGHT'), dict(room=(0.25, 0.1, 0.05, 0.02))),
        'a2': (41, f'ATTACK: the pet lunges to the RIGHT, body stretched forward, front paws out, mouth open, '
                   f'{p["attack"]}', dict(room=(0.1, 0.9, 0.15, 0.05))),
        'a3': (42, ('ATTACK follow-through: the same lunge, the effect in front of it bigger and fading at the edges '
                    'into a few small sparkles'), dict(room=(0.1, 1.0, 0.2, 0.05))),
        'd1': (49, M.WALK_DANCE['d1'], dict(room=(0.1, 0.1, 0.25, 0.02))),
        'd2': (50, M.WALK_DANCE['d2'], dict(air=20, room=(0.1, 0.15, 0.6, 0.02))),
        'd3': (51, M.WALK_DANCE['d3'], dict(room=(0.1, 0.2, 0.25, 0.02))),
        'g1': (52, M.WALK_GREET['g1'], dict(room=(0.1, 0.15, 0.3, 0.02))),
        'g2': (53, M.WALK_GREET['g2'], dict(room=(0.1, 0.15, 0.3, 0.02))),
        'g3': (54, M.WALK_GREET['g3'], dict(room=(0.1, 0.2, 0.1, 0.02))),
    }


GROUPS = [['b1', 'b2', 't1'], ['t2', 't3', 'sl'], ['m1', 'm2', 'm3'], ['jump', 'f1', 'f2'], ['hang', 'rise', 'warn'],
          ['c1', 'c2', 'c3'], ['cr1', 'cr2', 'cr3'], ['l1', 'l2', 'l3'], ['e1', 'e2', 'e3'], ['stun', 'alert', 'angry'],
          ['a1', 'a2', 'a3'], ['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]
ZZ = ['z0', 'z1', 'z2', 'z3', 'z4', 'z5']        # ngủ: dáng ngủ + chữ zZ (6 khung như rest0 của Chồn)


def tl_states():
    d = json.loads((TL_DIR / 'pet_9311.pet.bytes').read_text())
    S = json.loads(json.dumps(d['states']))
    S['stand0']['frames'] = [0, 'b1', 'b2']
    S['stand1']['frames'] = ['t1', 't2', 't2', 't1', 0, 't3', 't3', 0]
    S['rest0']['frames'] = ZZ
    S['move']['frames'] = ['m1', 'm2', 'm3']
    S['jump']['frames'] = ['jump']
    S['fly']['frames'] = ['f1', 'f2']
    S['hang']['frames'] = ['hang']
    S['chat']['frames'] = ['c1', 'c2', 'c3']
    S['cry']['frames'] = ['cr1', 'cr2', 'cr3', 'cr2']
    S['love']['frames'] = ['l1', 'l2', 'l3', 'l3', 'l2', 'l1']
    S['eat']['frames'] = ['e1', 'e2', 'e3']
    S['rise']['frames'] = ['rise']
    S['stunned']['frames'] = ['stun']
    S['warn']['frames'] = ['warn']
    S['alert']['frames'] = ['alert']
    S['angry']['frames'] = ['angry']
    S['attack']['frames'] = ['a1', 'a2', 'a3', 0]
    S['dance']['frames'] = ['d1', 'd2', 'd3', 0]
    S['greet']['frames'] = ['g1', 'g2', 'g1', 'g2', 'g3', 0]
    return d, S


PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at the same size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is THE ORIGINAL ARTWORK of the pet. Keep the top-left cell as it is.

The other cells are placeholders for NEW animation frames. Some placeholders show a copy of the pet; others show a DIFFERENT placeholder animal (a little green dragon) only to give the pose. Redraw each of them as an EXACT COPY of the original artwork of the top-left cell, only posed and with the expression that its line below says. The character design must not change at all: the same silhouette proportions, the same head, face and eyes, {parts}, the same number and shape of every part, the same colours, the same flat cel shading (two or three flat tones per area with crisp boundaries, one small white highlight), the same dark coloured outline. Do NOT simplify, do NOT restyle, do NOT add or remove any part, do NOT add clothes, ornaments or patterns, do NOT change any colour, NEVER draw the dragon's horns, whiskers, mane or tail. Keep the pet the same size as in the top-left cell, facing RIGHT like the original, and where the placeholder is (feet on the placeholder's ground line unless the line says it is in the air).
Effects named in a line (hearts, tears, sparkles, stars, sweat drop, steam puffs, food, fire, light) are clean, crisp, flat shapes with a thin outline.

No grain, no noise, no blur, no airbrush, no soft glow, no specks. No text or letters. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The original artwork (keep).
{cells}
"""


def crop_frame(d, im, i):
    f = d['frames'][i]
    return im.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2)), f['ax'] * 2, f['ay'] * 2


class Pet:
    def __init__(self, key):
        self.key = key
        self.c = PETS[key]
        self.id = self.c['id']
        self.spec = A.spec(key)                     # INK_V, INK_PX… như thú khác
        self.spec['master'] = True                  # v3.finish: không calm_greens / tone.json
        self.vdir = AI / key / self.c['v']
        self.work = AI / key / 'anim'
        self.work.mkdir(parents=True, exist_ok=True)
        self.out = AI / key / 'out'
        self.fr = frames_of(self.c)
        self.tl, self.tlim = json.loads((TL_DIR / 'pet_9311.pet.bytes').read_text()), \
            Image.open(TL_DIR / 'pet_9311.png').convert('RGBA')
        st = Image.open(self.vdir / 'stand_1x.png').convert('RGBA')
        st = st.crop(v2.bbox(st))
        self.st_img = st
        # khung chung: mọi khung Thần Long quanh neo + dáng đứng mới + lề
        L = R = T = B_ = 0
        for i in range(len(self.tl['frames'])):
            _, ax, ay = crop_frame(self.tl, self.tlim, i)
            f = self.tl['frames'][i]
            L, R = max(L, ax), max(R, f['w'] * 2 - ax)
            T, B_ = max(T, ay), max(B_, f['h'] * 2 - ay)
        sax, say = round(st.width * 0.48), st.height
        L, R, T = max(L, sax), max(R, st.width - sax), max(T, say)
        self.L, self.R, self.T, self.B = L + PADC, R + PADC + 40, T + PADC + 40, B_ + PADC
        self.size = (self.L + self.R, self.T + self.B)
        self.anchor = (self.L, self.T)
        self.stand = Image.new('RGBA', self.size, (0, 0, 0, 0))
        self.stand.alpha_composite(st, (self.anchor[0] - sax, self.anchor[1] - say))
        self.sbb = v2.bbox(self.stand)
        self.sw, self.sh = self.sbb[2] - self.sbb[0], self.sbb[3] - self.sbb[1]

    def tl_place(self, i):
        f, ax, ay = crop_frame(self.tl, self.tlim, i)
        c = Image.new('RGBA', self.size, (0, 0, 0, 0))
        c.alpha_composite(f, (self.anchor[0] - ax, self.anchor[1] - ay))
        return c

    def draft(self, k):
        src = self.fr[k][0]
        return self.stand.copy() if src == 'stand' else self.tl_place(src)

    def region(self, keys):
        boxes = [self.sbb]
        for k in keys:
            b = v2.bbox(self.draft(k))
            r = self.fr[k][2].get('room', (0.12, 0.12, 0.15, 0.03))
            w, h = b[2] - b[0], b[3] - b[1]
            boxes.append((b[0] - r[0] * w, b[1] - r[2] * h, b[2] + r[1] * w, b[3] + r[3] * h))
        x0, y0 = round(min(b[0] for b in boxes)) - MARGIN, round(min(b[1] for b in boxes)) - MARGIN
        x1, y1 = round(max(b[2] for b in boxes)) + MARGIN, round(max(b[3] for b in boxes)) + MARGIN
        side = max(x1 - x0, y1 - y0)
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
        x0 = max(0, min(cx - side // 2, self.size[0] - side))
        y0 = max(0, min(cy - side // 2, self.size[1] - side))
        return (x0, y0, min(self.size[0], x0 + side), min(self.size[1], y0 + side))

    def reference(self, rgn, S, cw, ch):
        """Ô 1: master (tô mảng, độ phân giải Codex) đặt khớp bbox dáng đứng."""
        m = Image.open(self.vdir / 'master.png')
        part = A.P.key(m.convert('RGBA'), edges_only=True)
        fig = part.crop(v2.bbox(part, 128))
        x0, y0, x1, y1 = self.sbb
        big = v2.down(fig, (round((x1 - x0) * S), round((y1 - y0) * S)))
        cell = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        cell.alpha_composite(big, (round((x0 - rgn[0]) * S), round((y0 - rgn[1]) * S)))
        return cell


def cmd_grids(key):
    p = Pet(key)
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
                g.alpha_composite(p.draft(keys[c - 1]).crop(rgn).resize((cw, ch), Image.LANCZOS), (x, y))
        g.convert('RGB').save(p.work / f'g{gi}_in.png')
        json.dump({'size': [W, H], 'cells': cells, 'keys': keys, 'region': list(rgn), 'S': S, 'canvas': list(p.size),
                   'anchor': list(p.anchor)}, open(p.work / f'g{gi}_lay.json', 'w'))
        lines = []
        for c, k in enumerate(keys):
            t = p.fr[k][1]
            lines.append(f'{c + 2}. {t[0].upper() + t[1:]}.')
        lines += [f'{c + 2}. Empty: plain magenta.' for c in range(len(keys), 3)]
        (p.work / f'g{gi}_prompt.txt').write_text(PROMPT.format(name=p.c['name'], parts=p.c['parts'],
                                                                cells='\n'.join(lines)))
    print(f'{key}: {len(GROUPS)} lưới, khung chung {p.size}, neo {p.anchor}, dáng đứng {p.st_img.size}')


def run_job(job):
    parts = job.split(':')
    key, gi, t = parts[0], int(parts[1]), int(parts[2]) if len(parts) > 2 else 1
    work = AI / key / 'anim'
    run = work / f'run_g{gi}_r{t}'
    if not (run / 'out.png').exists():
        subprocess.run(['./codex_run.sh', str(run), str(work / f'g{gi}_in.png'), str(work / f'g{gi}_prompt.txt'),
                        'in.png'], cwd=HERE, capture_output=True)
    ok = (run / 'out.png').exists()
    if ok and t == 1 and not (work / f'g{gi}.png').exists():
        Image.open(run / 'out.png').save(work / f'g{gi}.png')
    return job, ok


# ---------- dựng ----------

def master_palette(p):
    m = Image.open(p.vdir / 'master.png').convert('RGB')
    cols = [c for _, c in sorted(m.getcolors(1 << 20), reverse=True) if c != (255, 0, 255)][:40]
    flat = [v for c in cols + [cols[0]] * (256 - len(cols)) for v in c]
    pal = Image.new('P', (1, 1))
    pal.putpalette(flat)
    return pal


def zz_frames(sleep):
    """Sáu khung ngủ: dáng ngủ + chữ z tím bay lên (ba chữ lệch pha), vẽ bằng font, viền tím than."""
    font_path = '/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf'
    bb = v2.bbox(sleep, 128)
    x0, y0 = bb[2] - round((bb[2] - bb[0]) * 0.18), bb[1] - 2
    out = []
    for t in range(6):
        img = sleep.copy()
        dr = ImageDraw.Draw(img)
        for k in range(3):
            age = (t - 2 * k) % 6
            if age > 4:
                continue
            size = 12 + age * 3
            f = ImageFont.truetype(font_path, size)
            ch = 'z' if age < 2 else 'Z'
            dr.text((x0 + age * 5, y0 - age * 9 - size), ch, font=f, fill=(176, 112, 236, 255), stroke_width=2,
                    stroke_fill=(62, 22, 104, 255))
        out.append(img)
    return out


def finish(p, k, img, pal, built):
    log = []
    v3.finish(p.spec, img)
    log.append(v3.match_bands(img, p.stand))
    img = v3.to_palette(img, pal, tol=26)
    opt = p.fr[k][2]
    if opt.get('lock'):
        base_k, frac = opt['lock']
        base = p.stand if base_k == 'stand' else built[base_k]
        b = v2.bbox(base, 128)
        w, h = b[2] - b[0], b[3] - b[1]
        zone = (round(b[0] + frac[0] * w), round(b[1] + frac[1] * h), round(b[0] + frac[2] * w), round(b[1] + frac[3] * h))
        img, off = M.lock_onto(base, img, zone)
        log.append(f'khoá theo {base_k}, dời {off}')
    elif opt.get('top'):
        ref = p.draft(k)
        dy = v2.bbox(ref, 128)[1] - v2.bbox(img, 128)[1]
        img = A.shift(img, 0, dy)
        log.append(f'đỉnh như chỗ giữ ({dy:+d})')
    else:
        dy = p.sbb[3] - opt.get('air', 0) - M.body_bottom(img)
        img = A.shift(img, 0, dy)
        log.append(f'đáy về đất{" - " + str(opt["air"]) if opt.get("air") else ""} ({dy:+d})')
    return img, '; '.join(log)


# ô lấy từ lần chạy khác (khoá -> khung -> lần); g<N>.png là lần mặc định của lưới
PICK = {
    'nghe': {'t2': 1, 'sl': 1},          # lần 2 của g1: t3 giữ đuôi xoắn; t2/sl lần 1 sạch hơn
    'ho_ly': {'t2': 1, 'sl': 1},         # t2 lần 2 xén phẳng ngọn đuôi; sl lần 2 lấm tấm
}


def cmd_build(key):
    p = Pet(key)
    pal = master_palette(p)
    fdir = p.work / 'frames'
    fdir.mkdir(exist_ok=True)
    built, log = {}, []
    for gi, keys in enumerate(GROUPS):
        png = p.work / f'g{gi}.png'
        if not png.exists():
            log.append(f'g{gi}: CHƯA CÓ ẢNH {keys}')
            continue
        lay = json.load(open(p.work / f'g{gi}_lay.json'))
        try:
            res = M.cut_quads(png, lay, p.size, lay['region'])
        except ValueError as e:
            log.append(f'g{gi}: BỎ ({e})')
            continue
        for k, img in zip(keys, res[1:]):
            t = PICK.get(key, {}).get(k)
            if t:                                   # ô này lấy từ lần chạy khác của cùng lưới
                img = M.cut_quads(p.work / f'run_g{gi}_r{t}' / 'out.png', lay, p.size, lay['region'])[1 + keys.index(k)]
            if v2.bbox(img, 160) is None:
                log.append(f'{k}: ô trống')
                continue
            img, how = finish(p, k, img, pal, built)
            built[k] = img
            img.save(fdir / f'{k}.png')
            log.append(f'{k:5} g{gi}: trùng dáng đứng {M.iou(p.stand, img):.3f}, trùng chỗ giữ {M.iou(p.draft(k), img):.3f}; '
                       f'{M.colour_check(p.stand, img)}; chấm rời {M.specks(img)}; {how}')
    if 'sl' in built:
        for k, img in zip(ZZ, zz_frames(built['sl'])):
            built[k] = img
            img.save(fdir / f'{k}.png')
    (p.work / 'check.txt').write_text('\n'.join(log) + '\n')
    print('\n'.join(log))
    d0, S = tl_states()
    states = {n: s for n, s in S.items() if all(f == 0 or f in built for f in s['frames'])}
    miss = [n for n in S if n not in states]
    if miss:
        print('THIẾU khung, bỏ trạng thái:', miss)
    order = [0]
    for s in states.values():
        for f in s['frames']:
            if f not in order:
                order.append(f)
    imgs = {0: p.stand, **built}
    ax, ay = p.anchor
    crops = [M.crop_new(imgs[k], ax, ay) for k in order]
    width = 2 * round(math.sqrt(sum(c[0].width * c[0].height for c in crops) * 1.3) / 2)
    width = max(width, max(c[0].width for c in crops))
    width += width % 2
    sheet, boxes = A.B.pack([c[0] for c in crops], width)
    if sheet.height % 2:
        sheet = sheet.crop((0, 0, sheet.width, sheet.height + 1))
    idx = {k: i for i, k in enumerate(order)}
    frames = []
    for k, (img, fax, fay), (bx, by, bw, bh) in zip(order, crops, boxes):
        f = {'x': bx // 2, 'y': by // 2, 'w': bw // 2, 'h': bh // 2, 'ax': fax, 'ay': fay}
        if k == 0:
            f['hold'] = d0['frames'][0]['hold']
        frames.append(f)
    st_out = {}
    for n, s in states.items():
        s = json.loads(json.dumps(s))
        s['frames'] = [idx[f] for f in s['frames']]
        st_out[n] = s
    d = {'format': d0['format'], 'id': p.id, 'type': 'walk', 'size': [sheet.width // 2, sheet.height // 2],
         'idle': d0['idle'], 'states': st_out, 'frames': frames}
    p.out.mkdir(exist_ok=True)
    sheet.save(p.out / f'pet_{p.id}.png')
    (p.out / f'pet_{p.id}.pet.bytes').write_bytes(A.write_pet(d))
    (p.out / 'frame_keys.json').write_text(json.dumps(order))
    print(f'pet_{p.id}: tấm {sheet.size}, {len(frames)} khung, {len(st_out)} trạng thái')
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
    chk = p.out / 'check'
    chk.mkdir(exist_ok=True)
    allf = [canvas_of(p, d, sheet, i) for i in range(len(d['frames']))]
    bbs = [v2.bbox(f) for f in allf]
    box = (max(0, min(b[0] for b in bbs) - 6), max(0, min(b[1] for b in bbs) - 6),
           min(p.size[0], max(b[2] for b in bbs) + 6), min(p.size[1], max(b[3] for b in bbs) + 6))
    strips = []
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
        uniq = [i for j, i in enumerate(s['frames']) if i not in s['frames'][:j]]
        cw, ch = box[2] - box[0], box[3] - box[1]
        strip = Image.new('RGBA', (max(cw * len(uniq), 200), ch + 14), GREY)
        for j, i in enumerate(uniq):
            strip.alpha_composite(allf[i].crop(box), (j * cw, 14))
        ImageDraw.Draw(strip).text((3, 1), f'{p.id} {name}: {s["frames"]}', fill=(255, 255, 255, 255))
        strips.append(strip)
    W = max(s.width for s in strips)
    allb = Image.new('RGBA', (W, sum(s.height for s in strips)), GREY)
    y = 0
    for s in strips:
        allb.alpha_composite(s, (0, y))
        y += s.height
    allb.save(chk / 'strips_1x.png')
    allb.resize((allb.width * 3, allb.height * 3), Image.NEAREST).save(chk / 'strips_3x.png')
    print('đã ghi', chk)


SHOT = ROOT / 'captures' / 'arena-2026-12-05' / 'p79.png'
BAND = (420, 700)
GROUND = 663
SCALE = 1.0          # Slime thật trong p79: 1 điểm tấm ≈ 1,0 điểm màn hình
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', 18)


def cmd_board(keys):
    """Mỗi thú một bảng: mỗi hàng là dải sân Đấu Trường của p79 (y 420–700, nhân vật ở giữa), các trạng thái xếp trái
    (x 20–1110) và phải (x 1440–2390) nhân vật, mọi khung khác nhau của trạng thái liền nhau, chân ở mặt đất y 663."""
    shot = Image.open(SHOT).convert('RGBA')
    band = shot.crop((0, BAND[0], 2400, BAND[1]))
    gy = GROUND - BAND[0]
    out = AI / 'stand3'
    for key in keys:
        p = Pet(key)
        d = json.loads((p.out / f'pet_{p.id}.pet.bytes').read_text())
        sheet = Image.open(p.out / f'pet_{p.id}.png').convert('RGBA')
        allf = [canvas_of(p, d, sheet, i) for i in range(len(d['frames']))]
        items = []
        for name, s in d['states'].items():
            uniq = [i for j, i in enumerate(s['frames']) if i not in s['frames'][:j]]
            ws = []
            for i in uniq:
                b = v2.bbox(allf[i])
                ws.append(b[2] - b[0])
            items.append((name, uniq, sum(ws) + 14 * len(ws) + 10))
        slots = [(20, 1110), (1440, 2390)]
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
        board = Image.new('RGBA', (2400, band.height * len(rows)), (0, 0, 0, 255))
        for r, row in enumerate(rows):
            y0 = r * band.height
            board.alpha_composite(band, (0, y0))
            dr = ImageDraw.Draw(board)
            for (name, uniq, _), x in row:
                M_label = f'{name}'
                dr.text((x, y0 + gy - 150), M_label, font=FONT, fill=(255, 255, 255, 255), stroke_width=3,
                        stroke_fill=(20, 10, 0, 255))
                for i in uniq:
                    fr = allf[i]
                    b = v2.bbox(fr)
                    dy = gy - p.anchor[1]
                    if name == 'hang':              # treo: đỉnh dưới chữ, không thò khỏi dải
                        dy = gy - 125 - b[1]
                    board.alpha_composite(fr, (x - b[0], y0 + dy))
                    x += b[2] - b[0] + 14
        ImageDraw.Draw(board).text((1180, 6), f'{key} {p.id}: every state (distinct frames), 1 sheet px = {SCALE:g} '
                                   f'screen px, ground y {GROUND}', font=FONT, fill=(255, 255, 255, 255),
                                   stroke_width=3, stroke_fill=(20, 10, 0, 255), anchor='ma')
        board.convert('RGB').save(out / f'anim_board_{key}.png', dpi=(144, 144))
        print('đã ghi', out / f'anim_board_{key}.png', board.size)


# ---------- icon túi (như pet_icon.py, ghi vào ai/<khoá>/icon/) ----------

import pet_icon as PI  # noqa: E402

ICON = {
    'nghe': dict(name='Nghe', short='a chibi royal-blue guardian lion-dog: broad cream muzzle, golden curly mane locks, '
                                    'golden spiral tail, small gold pearl on the forehead, big shiny eyes'),
    'ngua_giong': dict(name='Ngua Sat Giong', short='a chibi steel-blue iron horse foal: gold head plate and gold chest '
                                                    'armour, a mane of big orange-red flames, big shiny eyes'),
    'ho_ly': dict(name='Ho Ly', short='a chibi violet fox spirit: tall pointed ears, pale-lavender muzzle and chest, gold '
                                      'crescent-moon mark on the forehead, five fluffy violet tails with lavender tips'),
}


def cmd_icon_in(key):
    p = PETS[key]
    s = ICON[key]
    d = AI / key / 'icon'
    d.mkdir(parents=True, exist_ok=True)
    bg = Image.open(PI.D / 'frame_empty.png').convert('RGBA')
    c, _ = PI.content(239, bg)
    c.resize((192, 192), Image.LANCZOS).save(d / 'icon_in.png')
    ref = Image.open(AI / key / p['v'] / 'master.png').convert('RGB')
    part = A.P.key(ref.convert('RGBA'), edges_only=True)
    bb = v2.bbox(part, 128)
    ref = ref.crop((max(0, bb[0] - 40), max(0, bb[1] - 40), min(ref.width, bb[2] + 40), min(ref.height, bb[3] + 40)))
    k = 640 / max(ref.size)
    ref.resize((round(ref.width * k), round(ref.height * k)), Image.LANCZOS).save(d / 'ref.png')
    pr = (HERE / 'prompts' / 'icon.txt').read_text()
    fill = dict(name=s['name'], base_name='Chon nho (the little weasel)',
                base_view='the sleepy head and front body facing right, cut by the bottom and left edges',
                new_view='the head and front body facing right, cut by the bottom and left edges',
                short=s['short'],
                extra='- flat cel shading like ref.png (two or three flat tones per area), never airbrushed;\n')
    for f, v in fill.items():
        pr = pr.replace('{' + f + '}', v)
    pr = pr.replace('{extra}', fill['extra'])
    (d / 'prompt.txt').write_text(pr)
    print(d)


def run_icon(job):
    key, t = job.split(':')
    d = AI / key / 'icon'
    run = d / f'run_{t}'
    run.mkdir(exist_ok=True)
    for f in ('icon_in.png', 'ref.png'):
        Image.open(d / f).save(run / f)
    if not (run / 'out.png').exists():
        with open(d / 'prompt.txt') as fh:
            subprocess.run(['codex', 'exec', '--skip-git-repo-check', '-s', 'workspace-write', '-C', '.', '-i',
                            'icon_in.png', '-i', 'ref.png', '-'], cwd=run, stdin=fh, capture_output=True)
    return job, (run / 'out.png').exists()


def cmd_icon_cut(key, runs):
    """Như pet_icon.cmd_cut: bỏ magenta, BOX về 96, màu thân về khung 0 của tấm mới, làm mịn, viền ink 2–3 px, xén
    theo lòng ô, đặt lên khung trống -> ai/<khoá>/icon/icon_<lần>.png; bảng ×3 và ×1 cạnh icon gốc i239."""
    from PIL import ImageFilter
    p = PETS[key]
    d = AI / key / 'icon'
    bg = Image.open(PI.D / 'frame_empty.png').convert('RGBA')
    clip = Image.open(PI.D / 'clip.png').convert('L')
    oc, om = PI.content(239, bg)
    oc.putalpha(om)
    base_grain = PI.stats(oc, clip)['grain']
    sheet = Image.open(AI / key / 'out' / f'pet_{p["id"]}.png').convert('RGBA')
    dd = json.loads((AI / key / 'out' / f'pet_{p["id"]}.pet.bytes').read_text())
    tgt = A.B.measure_img(A.figure(A.frames_of_sheet(dd, sheet, 0)))
    tiles = [('i239 goc', Image.open(PI.ITEMS / 'i239.png').convert('RGBA'))]
    print(PI.HEAD)
    print(PI.row('goc i239', PI.stats(oc, clip)))
    for run in runs:
        out = Image.open(d / f'run_{run}' / 'out.png').convert('RGBA')
        keyed = A.P.key(out, edges_only=key == 'ho_ly')   # lông tím gần magenta: chỉ khử ám ở mép
        A.B.fill_holes(keyed, 40, 400)
        small = keyed.resize((96, 96), Image.BOX)
        a = small.getchannel('A').filter(ImageFilter.GaussianBlur(0.5))
        a = a.point(lambda v: 0 if v < 40 else 255 if v > 220 else round((v - 40) * 255 / 180))
        small.putalpha(a)
        PI.solid_colour(small)
        r = A.B.measure_img(small)
        A.B.adjust(small, min(1.0, tgt['fill_s'] / r['fill_s']), 1.0, min(1.0, round(tgt['fill_v'] / r['fill_v'], 3)), 1)
        for _ in range(3):
            if A.B.grain(small) <= base_grain + 1:
                break
            A.B.smooth_flat(small)
        old = A.INK_PX
        A.INK_PX = PI.ICON_INK_PX
        A.ink(small)
        A.INK_PX = old
        small.putalpha(ImageChops.multiply(small.getchannel('A'), clip))
        ic = bg.copy()
        ic.alpha_composite(small)
        ic.save(d / f'icon_{run}.png')
        print(PI.row(f'lan {run}', PI.stats(small, clip)))
        tiles.append((f'lan {run}', ic))
    c = Image.new('RGBA', (len(tiles) * 300, 320), (255, 255, 255, 255))
    dr = ImageDraw.Draw(c)
    for i, (label, t) in enumerate(tiles):
        c.alpha_composite(t.resize((288, 288), Image.NEAREST), (i * 300, 26))
        dr.text((i * 300 + 4, 4), label, fill=(0, 0, 0, 255), font=PI.FONT)
    c.save(d / 'icons_3x.png')
    c1 = Image.new('RGBA', (len(tiles) * 110, 110), (60, 60, 60, 255))
    for i, (_, t) in enumerate(tiles):
        c1.alpha_composite(t, (i * 110 + 7, 7))
    c1.save(d / 'icons_1x.png', dpi=(144, 144))
    print(d / 'icons_3x.png')


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'grids':
        cmd_grids(sys.argv[2])
    elif cmd == 'run':
        with ThreadPoolExecutor(3) as ex:
            for j, ok in ex.map(run_job, sys.argv[2:]):
                print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)
    elif cmd == 'build':
        cmd_build(sys.argv[2])
    elif cmd == 'board':
        cmd_board(sys.argv[2:])
    elif cmd == 'icon_in':
        cmd_icon_in(sys.argv[2])
    elif cmd == 'icon_run':
        with ThreadPoolExecutor(3) as ex:
            for j, ok in ex.map(run_icon, sys.argv[2:]):
                print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)
    elif cmd == 'icon_cut':
        cmd_icon_cut(sys.argv[2], sys.argv[3:])
