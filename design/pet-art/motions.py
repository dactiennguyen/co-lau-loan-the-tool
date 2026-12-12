#!/usr/bin/env python3
"""Động tác mới cho thú đang có (12/12): emote đủ bộ cho Kim Thiềm 9312 và hai động tác `dance` (lên cấp), `greet` (vừa
gọi thú) cho cả sáu thú 9300–9302, 9310–9312. Hợp đồng `.pet`: docs/remake/pet-art.md mục 7.

Luật chủ game: KHÔNG đổi hình gốc. Tấm đang có trong games/ (chỉ đọc) giữ từng điểm; khung mới nối xuống dưới tấm,
.pet thêm khung + trạng thái; khung cuối của dance/greet/attack là chính khung 0 (đứng) nên không vẽ lại.
Mỗi khung mới là cùng con thú đổi dáng:
- lưới Codex 2×2, ô 1 = ảnh gốc (9310/9311: v4/master.png đã tô mảng; thú khác: khung đứng phóng to), 3 ô = chỗ giữ;
- khung "khoá" (chỉ đổi mặt + hiệu ứng: nói, khóc, thả tim…) = khung đứng + đúng phần Codex đổi trong một ô (lock);
- màu ép về đúng bảng màu của dáng đứng (to_palette), hiệu ứng lệch xa giữ màu riêng;
- kiểm từng khung: độ trùng dáng với khung đứng, màu thân (S, V trung vị) so với khung đứng.

  grids <mã>          ai/<thư mục>/motions/g<N>_in.png + lay + prompt
  run   <mã> [N...]   Codex (tối đa 3 tiến trình), lượt chạy ở scratchpad, ảnh chọn chép về motions/g<N>.png
  build <mã>          motions/frames/*.png, tấm + .pet ở out_motions/ (Kim Thiềm: out_emotes/), GIF, dải khung, số đo
  board               ai/motions_board.png: khung mới ở cỡ thật trên ảnh chụp điện thoại 2400×1080
"""
import json
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import pet_art as A
import v2
import v3

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RUNS = Path(os.environ.get('MOTION_RUNS', '/private/tmp/claude-501/s/661231800589/scratchpad/pm/runs'))
SIDE, GAP, MARGIN = 1254, 36, 8
PADC = 40           # lề thêm của khung chung: Codex hay dời hình khỏi ô, cắt vào khung chung to cho khỏi xén

# ---------- chữ cho từng khung ----------

WALK_DANCE = {
    'd1': ('DANCE step 1: a happy little squat, the body a bit lower, both front paws raised up beside the head, eyes '
           'closed in a big happy smile (upturned curved lines), mouth open laughing, feet on the ground'),
    'd2': ('DANCE step 2: a happy hop straight up into the air, the whole pet lifted above the ground line exactly where the '
           'placeholder is, front paws thrown up high, legs tucked, eyes closed happily, mouth open, two small gold '
           'four-point sparkles beside it'),
    'd3': ('DANCE step 3: landed and swaying, the body tilted to the right, one front paw raised waving, a big happy grin, '
           'one small gold four-point sparkle, feet on the ground'),
}
WALK_GREET = {
    'g1': ('GREETING step 1: sitting up a little taller, the front paw nearest the viewer raised high waving hello, eyes '
           'bright and open, a friendly open-mouth smile, feet on the ground'),
    'g2': ('GREETING step 2: the same, the raised paw bent the other way (waving), eyes closed happily, feet on the ground'),
    'g3': ('GREETING step 3: a small polite bow: the head and the upper body dipped forward and down toward the right, eyes '
           'closed, a gentle smile, feet on the ground'),
}
FLY_DANCE = {
    'd1': ('DANCE step 1: hovering, both wings raised high above the body, eyes closed in a big happy smile (upturned '
           'curved lines), mouth open laughing'),
    'd2': ('DANCE step 2: a happy twirl in the air: the body tilted to the left as if spinning, wings spread wide, eyes '
           'closed happily, two small gold four-point sparkles beside it'),
    'd3': ('DANCE step 3: the body tilted to the right, wings swept down, a big happy grin, one small gold four-point '
           'sparkle'),
}
FLY_GREET = {
    'g1': ('GREETING step 1: hovering, the wing nearest the viewer raised high waving hello, the other wing as in the '
           'original, bright open eyes and a friendly smile'),
    'g2': 'GREETING step 2: the same, the raised wing bent the other way (waving), eyes closed happily',
    'g3': ('GREETING step 3: a small polite bow in the air: the head dipped forward and down, both wings folded in front '
           'of the chest, eyes closed, a gentle smile'),
}
SLIME_DANCE = {
    'd1': ('DANCE step 1: the slime squashed low and wide in a happy bounce, eyes closed in a big happy smile (upturned '
           'curved lines), mouth open laughing, bottom on the ground'),
    'd2': ('DANCE step 2: a happy hop straight up into the air, the slime stretched tall and narrow, lifted above the '
           'ground line exactly where the placeholder is, eyes closed happily, mouth open, two small gold four-point '
           'sparkles beside it'),
    'd3': ('DANCE step 3: landed, the slime leaning and wobbling to the right, a big happy grin, one small gold '
           'four-point sparkle, bottom on the ground'),
}
SLIME_GREET = {
    'g1': ('GREETING step 1: the slime stretched a little taller with a small round nub of slime raised on its top-right '
           'like a little hand waving hello, eyes bright and open, a friendly open-mouth smile'),
    'g2': 'GREETING step 2: the same, the little slime nub bent the other way (waving), eyes closed happily',
    'g3': ('GREETING step 3: a small polite bow: the top of the slime dipped forward to the right, eyes closed, a gentle '
           'smile, bottom on the ground'),
}

# room: chỗ thêm quanh hình đứng cho dáng mới (trái, phải, trên, dưới; phần của rộng/cao hình đứng)
# draft: khung tấm cũ làm chỗ giữ (mặc định 0 = đứng) dời (dx, dy) phần rộng/cao; air: không ghép đáy về đất
# lock: ô (x0, y0, x1, y1) phần của hình đứng: khung = hình đứng + phần Codex đổi trong ô
WALK_FR = {
    'd1': dict(room=(0.1, 0.1, 0.25, 0.02)),
    'd2': dict(room=(0.1, 0.1, 0.6, 0.02), dy=-0.35, hop=0.28),
    'd3': dict(room=(0.1, 0.2, 0.25, 0.02)),
    'g1': dict(room=(0.1, 0.15, 0.3, 0.02)),
    'g2': dict(room=(0.1, 0.15, 0.3, 0.02)),
    'g3': dict(room=(0.1, 0.2, 0.1, 0.02)),
}
FLY_FR = {k: dict(room=(0.12, 0.12, 0.18, 0.1), air=True) for k in ('d1', 'd2', 'd3', 'g1', 'g2', 'g3')}

DANCE_STATE = {'group': 'emote', 'on': ['player_level_up'], 'chance': 1, 'cooldown': 250, 'loops': [2, 3],
               'frames': ['d1', 'd2', 'd3', 0], 'hold': 4}
GREET_STATE = {'group': 'emote', 'on': ['pet_summon'], 'chance': 1, 'cooldown': 750,
               'frames': ['g1', 'g2', 'g1', 'g2', 'g3', 0], 'hold': 5}

# Kim Thiềm: bộ emote của Chồn 9300 (on/chance/cooldown/loops/hold chép của Chồn), love 4 khung thay 6
KT_COIN = 'the big gold coin stays hanging from its lower lip'
KT_TEXT = {
    'c1': f'talking: the same sitting toad, eyes bright looking up a little as if listening, mouth closed; {KT_COIN}',
    'c2': (f'talking: the same sitting toad, one corner of the wide mouth open as it speaks, eyebrows raised, a small '
           f'round white speech bubble with three dark dots beside the top-right of its head; {KT_COIN}'),
    'c3': (f'talking: the same sitting toad, the mouth corner small and round, eyes bright, the small white speech '
           f'bubble with three dots a little bigger; {KT_COIN}'),
    'cr1': (f'sad and crying: worried eyebrows, both eyes squeezed shut, big streams of light-blue tears running down '
            f'both cheeks, mouth corners turned down; {KT_COIN}'),
    'cr2': f'the same crying toad, the tear streams change: more light-blue drops flying out to the sides; {KT_COIN}',
    'cr3': (f'the same crying toad, light-blue tear drops falling and small splashes on the ground beside it; '
            f'{KT_COIN}'),
    'cr4': f'the same crying toad, fewer tear drops, sniffling; {KT_COIN}',
    'l1': f'blushing pink cheeks, eyes happily closed, one small pink heart floating above the head; {KT_COIN}',
    'l2': f'blushing, eyes happily closed, two small pink hearts floating above the head; {KT_COIN}',
    'l3': (f'blushing strongly, both eyes turned into pink hearts, three small pink hearts floating above the head; '
           f'{KT_COIN}'),
    'l4': f'blushing lightly, happy half-closed eyes, two small pink hearts floating higher above; {KT_COIN}',
    'e1': ('eating: sitting, holding a small round pink peach with a green leaf in its front feet in front of its chest, '
           'eyes closed happily, the coin pushed to the side of its mouth'),
    'e2': 'the same eating toad, chewing with puffed cheeks, a bite taken out of the peach',
    'e3': 'the same eating toad, chewing, a few tiny crumbs falling from the peach',
    'rise': (f'standing up tall on its hind leg like the placeholder, the front feet raised, chest out, eyes bright, a '
             f'proud face; {KT_COIN}'),
    'stun': (f'dazed: a dark grey bruise patch over one eye, that eye shut, the other eye a white-and-dark spiral, a big '
             f'pale-blue sweat drop above the head, two small yellow stars circling the head; {KT_COIN}'),
    'warn': (f'crouching low and wide, growling: angry slanted eyebrows, narrowed eyes glaring to the RIGHT, cheeks '
             f'puffed out; {KT_COIN}'),
    'alert': (f'sitting up proudly with a confident smug grin, eyes half closed, eyebrows raised, one small gold '
              f'four-point sparkle beside the head; {KT_COIN}'),
    'angry': (f'furious: angry slanted eyebrows, angry white eyes, red puffed cheeks, two small puffs of white steam '
              f'shooting up from the top of the head; {KT_COIN}'),
    'a1': (f'ATTACK wind-up: crouched low and squashed wide, leaning back to the LEFT, determined narrowed eyes looking '
           f'to the RIGHT; {KT_COIN}'),
    'a2': ('ATTACK: lunging forward to the RIGHT close above the ground, its long pink sticky tongue whipping out to the '
           'right from under the coin, as long as its body, with a small gold four-point sparkle at the round tip'),
    'a3': ('ATTACK hit: the same lunge, the tongue at full length to the right, a burst of small shiny gold coins and '
           'gold sparkles exploding at its tip'),
}
KT_FR = {
    'c1': dict(lock=(-0.05, -0.05, 1.05, 0.62), room=(0.1, 0.1, 0.1, 0.02)),
    'c2': dict(lock=(-0.05, -0.6, 1.5, 0.62), room=(0.1, 0.55, 0.6, 0.02)),
    'c3': dict(lock=(-0.05, -0.6, 1.5, 0.62), room=(0.1, 0.55, 0.6, 0.02)),
    # khóc: Codex vẽ cả con nhỏ hơn chút (mắt nhắm, má phồng); khoá theo hình đứng ra hai đồng xu chồng nhau, nên lấy
    # nguyên khung Codex, chỉ ghép đáy về đất
    **{k: dict(room=(0.35, 0.35, 0.1, 0.06)) for k in ('cr1', 'cr2', 'cr3', 'cr4')},
    **{k: dict(lock=(-0.15, -0.8, 1.15, 0.62), room=(0.15, 0.15, 0.8, 0.02)) for k in ('l1', 'l2', 'l3', 'l4')},
    **{k: dict(room=(0.1, 0.15, 0.15, 0.02)) for k in ('e1', 'e2', 'e3')},
    'rise': dict(draft=13, room=(0.1, 0.1, 0.45, 0.02)),
    'stun': dict(lock=(-0.15, -0.6, 1.15, 0.62), room=(0.15, 0.15, 0.6, 0.02)),
    'warn': dict(room=(0.15, 0.15, 0.05, 0.02)),
    'alert': dict(lock=(-0.05, -0.4, 1.35, 0.62), room=(0.1, 0.35, 0.4, 0.02)),
    'angry': dict(lock=(-0.15, -0.6, 1.15, 0.62), room=(0.15, 0.15, 0.6, 0.02)),
    'a1': dict(room=(0.25, 0.1, 0.05, 0.02)),
    'a2': dict(room=(0.1, 1.2, 0.1, 0.02)),
    'a3': dict(room=(0.1, 1.3, 0.3, 0.1)),
}
KT_STATES = {
    'chat': {'group': 'emote', 'on': ['player_chat', 'idle_flavor'], 'chance': 0.3, 'cooldown': 750, 'loops': [2, 3],
             'frames': ['c1', 'c2', 'c3'], 'hold': 5},
    'cry': {'group': 'emote', 'on': ['player_dead', 'idle_flavor'], 'chance': 0.2, 'cooldown': 1500, 'loops': [2, 3],
            'frames': ['cr1', 'cr2', 'cr3', 'cr4'], 'hold': 5},
    'love': {'group': 'emote', 'on': ['pet_summon', 'player_level_up', 'idle_flavor'], 'chance': 0.3, 'cooldown': 750,
             'frames': ['l1', 'l2', 'l3', 'l4'], 'hold': 5},
    'eat': {'group': 'emote', 'on': ['pet_fed', 'idle_flavor'], 'chance': 0.3, 'cooldown': 750, 'loops': [2, 3],
            'frames': ['e1', 'e2', 'e3'], 'hold': 6},
    'rise': {'group': 'emote', 'on': ['pet_summon', 'idle_flavor'], 'chance': 0.3, 'cooldown': 750, 'frames': ['rise'],
             'hold': [20, 30]},
    'stunned': {'group': 'emote', 'on': ['player_hit', 'idle_flavor'], 'chance': 0.35, 'cooldown': 250,
                'frames': ['stun'], 'hold': [20, 30]},
    'warn': {'group': 'emote', 'on': ['player_hit', 'idle_flavor'], 'chance': 0.35, 'cooldown': 250, 'frames': ['warn'],
             'hold': [20, 30]},
    'alert': {'group': 'emote', 'on': ['player_level_up', 'idle_flavor'], 'chance': 0.3, 'cooldown': 750,
              'frames': ['alert'], 'hold': [20, 30]},
    'angry': {'group': 'emote', 'on': ['player_hit', 'idle_flavor'], 'chance': 0.35, 'cooldown': 250,
              'frames': ['angry'], 'hold': [20, 30]},
    'attack': {'group': 'emote', 'on': ['owner_attack'], 'frames': ['a1', 'a2', 'a3', 0], 'hold': 3},
}

KT_DANCE = {k: v + f'; {KT_COIN}' for k, v in WALK_DANCE.items()}
KT_GREET = {k: v + f'; {KT_COIN}' for k, v in WALK_GREET.items()}

PETS = {
    9300: dict(dir='orig_9300', kind='orig', name='Chon, the little brown weasel (original game art)',
               parts='the ears, the fur tufts, the ringed tail, the paws', text={**WALK_DANCE, **WALK_GREET}, fr=WALK_FR,
               draft={'d2': 20}, groups=[['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]),
    9301: dict(dir='orig_9301', kind='orig', name='Doi, the little purple bat (original game art)',
               parts='the big ears, the wings with their ribs, the small fangs, the tiny feet', text={**FLY_DANCE, **FLY_GREET},
               fr=FLY_FR, groups=[['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]),
    9302: dict(dir='orig_9302', kind='orig', name='the little green slime (original game art)',
               parts='the glossy highlights, the eye with its catchlights', text={**SLIME_DANCE, **SLIME_GREET},
               fr=WALK_FR, draft={'d2': 15}, groups=[['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]),
    9310: dict(dir='linh_dieu', kind='v4', key='linh_dieu', name='Linh Dieu, the little spirit bird',
               parts='the three crest plumes, the layered wings, the long tail plumes with their teal eye spots, the beak, '
                     'the legs', text={**FLY_DANCE, **FLY_GREET}, fr=FLY_FR,
               groups=[['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]),
    9311: dict(dir='than_long', kind='v4', key='than_long', name='Than Long, the little dragon',
               parts='the curved golden horns, the golden mane, the dorsal fins, the curly whiskers, the tail flame tuft, the '
                     'legs and claws', text={**WALK_DANCE, **WALK_GREET}, fr=WALK_FR, draft={'d2': 20},
               groups=[['d1', 'd2', 'd3'], ['g1', 'g2', 'g3']]),
    9312: dict(dir='kim_thiem', kind='kt', key='kim_thiem', name='Kim Thiem, the little gold money toad', out='out_emotes',
               parts='the two eye bulges on top of the head, the purple eyes, the red string necklace with its small coins, the '
                     'big gold coin with a square hole hanging from its lower lip, the legs',
               text={**KT_TEXT, **KT_DANCE, **KT_GREET}, fr={**KT_FR, **WALK_FR}, draft={'d2': 13},
               states=KT_STATES,
               groups=[['c1', 'c2', 'c3'], ['cr1', 'cr2', 'cr3'], ['cr4', 'l1', 'l2'], ['l3', 'l4', 'alert'],
                       ['e1', 'e2', 'e3'], ['rise', 'warn', 'stun'], ['angry', 'd1', 'd2'], ['a1', 'a2', 'a3'],
                       ['d3', 'g1', 'g2'], ['g3']]),
}

PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the flat magenta #FF00FF background and the 2x2 grid layout: every figure stays inside its own cell, at the same size as in in.png, with magenta between the cells. Nothing crosses from one cell into another. Empty cells stay plain magenta.

in.png is a sprite sheet of {name}, a companion pet for a 2D chibi mobile game. The TOP-LEFT cell is THE ORIGINAL ARTWORK of the pet{soft}. Keep the top-left cell as it is.

The other cells are placeholders for NEW animation frames (a copy of the pet, sometimes moved). Redraw each of them as an EXACT COPY of the original artwork of the top-left cell, only posed and with the expression that its line below says. The character design must not change at all: the same silhouette proportions, the same head, face and eyes, {parts}, the same number and shape of every part, the same colours, the same flat cel shading (two or three flat tones per area with crisp boundaries, one small white highlight), the same dark coloured outline. Do NOT simplify, do NOT restyle, do NOT add or remove any part, do NOT add clothes, ornaments or patterns, do NOT change any colour. Keep the pet the same size as in the top-left cell, facing RIGHT like the original, and where the placeholder is (feet on the placeholder's ground line unless the line says it is in the air).
Effects named in a line (hearts, tears, sparkles, stars, sweat drop, steam puffs, speech bubble, food, coins, tongue) are clean, crisp, flat shapes with a thin outline.

No grain, no noise, no blur, no airbrush, no soft glow, no specks. No text or letters. No shadow on the ground.

THE CELLS (left to right, top to bottom):
1. The original artwork (keep).
{cells}
"""


# ---------- tấm đang có ----------

def sheet_of(n):
    P = ROOT / 'games' / 'Assets' / 'GameAssets' / 'pets-wings'
    d = json.loads((P / f'pet_{n}.pet.bytes').read_text())
    im = Image.open(P / f'pet_{n}.png').convert('RGBA')
    return d, im


def crop_frame(d, im, i):
    f = d['frames'][i]
    return im.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2)), f['ax'] * 2, f['ay'] * 2


class Pet:
    def __init__(self, n):
        self.n = n
        self.c = PETS[n]
        self.dir = HERE / 'ai' / self.c['dir']
        self.work = self.dir / 'motions'
        self.work.mkdir(parents=True, exist_ok=True)
        self.out = self.dir / self.c.get('out', 'out_motions')
        self.d, self.im = sheet_of(n)
        self.fr = {k: dict(self.c['fr'][k]) for k in self.c['text']}
        for k, j in self.c.get('draft', {}).items():
            self.fr[k]['draft'] = j
        f0, ax, ay = crop_frame(self.d, self.im, 0)
        bb = f0.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
        self.sw, self.sh = bb[2] - bb[0], bb[3] - bb[1]
        L = ax - bb[0]
        R = bb[2] - ax
        T = ay - bb[1]
        B_ = bb[3] - ay
        rl = max(f['room'][0] for f in self.fr.values())
        rr = max(f['room'][1] for f in self.fr.values())
        rt = max(f['room'][2] for f in self.fr.values())
        rb = max(f['room'][3] for f in self.fr.values())
        self.L = L + round(rl * self.sw) + MARGIN + PADC
        self.R = R + round(rr * self.sw) + MARGIN + PADC
        self.T = T + round(rt * self.sh) + MARGIN + PADC
        self.B = B_ + round(rb * self.sh) + MARGIN + PADC
        self.size = (self.L + self.R, self.T + self.B)
        self.anchor = (self.L, self.T)
        self.stand = self.place(0)
        self.sbb = v2.bbox(self.stand)
        self.spec = v3.spec(self.c['key']) if self.c['kind'] == 'v4' else None

    def place(self, i, dx=0, dy=0):
        f, ax, ay = crop_frame(self.d, self.im, i)
        c = Image.new('RGBA', self.size, (0, 0, 0, 0))
        c.alpha_composite(f, (self.anchor[0] - ax + dx, self.anchor[1] - ay + dy))
        return c

    def box(self, frac):
        x0, y0, x1, y1 = self.sbb
        w, h = x1 - x0, y1 - y0
        return (round(x0 + frac[0] * w), round(y0 + frac[1] * h), round(x0 + frac[2] * w), round(y0 + frac[3] * h))

    def region(self, keys):
        x0, y0, x1, y1 = self.sbb
        w, h = x1 - x0, y1 - y0
        bx = [self.sbb]
        for k in keys:
            r = self.fr[k]['room']
            bx.append((x0 - r[0] * w, y0 - r[2] * h, x1 + r[1] * w, y1 + r[3] * h))
        x0, y0 = round(min(b[0] for b in bx)) - MARGIN, round(min(b[1] for b in bx)) - MARGIN
        x1, y1 = round(max(b[2] for b in bx)) + MARGIN, round(max(b[3] for b in bx)) + MARGIN
        # vuông: ô lưới vuông, Codex rải ô đều trong ảnh vuông nên ô chữ nhật bị dời (Chồn chào xén chân)
        side = max(x1 - x0, y1 - y0)
        cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
        x0 = max(0, min(cx - side // 2, self.size[0] - side))
        y0 = max(0, min(cy - side // 2, self.size[1] - side))
        return (x0, y0, min(self.size[0], x0 + side), min(self.size[1], y0 + side))

    def draft(self, k):
        f = self.fr[k]
        dx, dy = round(f.get('dx', 0) * self.sw), round(f.get('dy', 0) * self.sh)
        j = f.get('draft', 0)
        if j:
            c = self.place(j)
            # khung nhảy: đáy hình về đáy hình đứng rồi mới dời
            c = A.shift(c, 0, self.sbb[3] - v2.bbox(c)[3])
            return A.shift(c, dx, dy)
        return self.place(0, dx, dy)

    def reference(self, rgn, S, cw, ch):
        """Ô 1: ảnh gốc to. 9310/9311: master tô mảng (v4) khớp bbox hình đứng; thú khác: khung đứng phóng to."""
        cell = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        if self.spec:
            part, _, _ = v3.src_cell(self.spec)
            fig = part.crop(v2.bbox(part))
            x0, y0, x1, y1 = self.sbb
            big = v2.down(fig, (round((x1 - x0) * S), round((y1 - y0) * S)))
            cell.alpha_composite(big, (round((x0 - rgn[0]) * S), round((y0 - rgn[1]) * S)))
        else:
            cell.alpha_composite(self.stand.crop(rgn).resize((cw, ch), Image.LANCZOS))
        return cell


# ---------- lưới ----------

def cmd_grids(n):
    p = Pet(n)
    for gi, keys in enumerate(p.c['groups']):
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
                   'anchor': list(p.anchor)},
                  open(p.work / f'g{gi}_lay.json', 'w'))
        lines = [f'{c + 2}. {p.c["text"][k][0].upper() + p.c["text"][k][1:]}.' for c, k in enumerate(keys)]
        lines += [f'{c + 2}. Empty: plain magenta.' for c in range(len(keys), 3)]
        soft = '' if p.spec else ' (an enlarged copy of a small sprite, so it is a little soft; draw the new cells crisp and clean)'
        (p.work / f'g{gi}_prompt.txt').write_text(PROMPT.format(name=p.c['name'], soft=soft, parts=p.c['parts'],
                                                                cells='\n'.join(lines)))
        print(f'{n} g{gi}: {keys} vùng {rgn} S {S:.2f}')


def cmd_run(n, which, tries=1, par=3):
    p = Pet(n)
    ng = len(p.c['groups'])
    which = which or list(range(ng))
    jobs = [(gi, t) for gi in which for t in range(1, tries + 1)]

    def one(job):
        gi, t = job
        run = RUNS / f'{n}_g{gi}_r{t}'
        if (run / 'out.png').exists():
            return gi, t, True, run
        subprocess.run(['./codex_run.sh', str(run), str(p.work / f'g{gi}_in.png'), str(p.work / f'g{gi}_prompt.txt'),
                        'in.png'], cwd=HERE, capture_output=True)
        return gi, t, (run / 'out.png').exists(), run

    with ThreadPoolExecutor(par) as ex:
        for gi, t, ok, run in ex.map(one, jobs):
            print(f'{n} g{gi} r{t}: {"có ảnh" if ok else "KHÔNG CÓ ẢNH"} {run}', flush=True)
            if ok and not (p.work / f'g{gi}.png').exists():
                Image.open(run / 'out.png').save(p.work / f'g{gi}.png')


# ---------- dựng ----------

def palette_of(imgs, n=255):
    cnt = {}
    for im in imgs:
        for c, a in zip(im.convert('RGB').getdata(), im.getchannel('A').getdata()):
            if a == 255:
                cnt[c] = cnt.get(c, 0) + 1
    cols = [c for c, _ in sorted(cnt.items(), key=lambda kv: -kv[1])][:n]
    flat = [v for c in cols + [cols[0]] * (256 - len(cols)) for v in c]
    pal = Image.new('P', (1, 1))
    pal.putpalette(flat)
    return pal


TOL = {}


def gold_to_palette(img, pal, tol=72, hue=(0.06, 0.17)):
    """Kim Thiềm: điểm thân vàng/kem (sắc 22–61°) ép hết về bảng màu dáng đứng dù lệch tới tol: bụng kem Codex chuyển
    màu mịn, tol 40 để sót điểm sáng xen điểm đã ép (lấm tấm). Lưỡi, miệng, má, tim, nước mắt khác sắc nên giữ."""
    import colorsys
    rgb = img.convert('RGB')
    q = rgb.quantize(palette=pal, dither=Image.Dither.NONE).convert('RGB')
    src, qq, px = rgb.load(), q.load(), img.load()
    for y in range(img.height):
        for x in range(img.width):
            c = px[x, y]
            if not c[3]:
                continue
            h, s_, v = colorsys.rgb_to_hsv(c[0] / 255, c[1] / 255, c[2] / 255)
            if hue[0] <= h <= hue[1] and s_ > 0.15 and v > 0.35:
                t = qq[x, y]
                if max(abs(a - b) for a, b in zip(t, c[:3])) <= tol:
                    px[x, y] = t + (c[3],)
    return img


def despeckle(img, need=6):
    """Điểm đặc không trùng màu điểm kề nào (8 hướng) mà ≥ need điểm kề cùng một màu: lấy màu đó. Nét 1 điểm vẫn có điểm
    kề cùng màu dọc nét nên giữ."""
    W, H = img.size
    src = img.copy().load()
    px = img.load()
    n = 0
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            c = src[x, y]
            if c[3] < 255:
                continue
            nb = [src[x + dx, y + dy] for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy]
            if any(q[:3] == c[:3] for q in nb):
                continue
            cnt = {}
            for q in nb:
                if q[3] == 255:
                    cnt[q[:3]] = cnt.get(q[:3], 0) + 1
            if cnt:
                best, k = max(cnt.items(), key=lambda kv: kv[1])
                if k >= need:
                    px[x, y] = best + (255,)
                    n += 1
    return n


def cut_quads(png, lay, size, region):
    """Như v2.cut_grid nhưng cắt cả phần tư ảnh quanh mỗi ô (tới giữa khe và mép ảnh): Codex hay dời hình ra khỏi ô
    (lưới ô chữ nhật: Chồn chào xén chân), phần lòi ra vẫn giữ; vị trí theo ô như cũ."""
    out = Image.open(png).convert('RGB')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) > 0.03:
        raise ValueError(f'{png}: Codex đổi tỉ lệ ({out.size} so với {W}x{H})')
    cells = lay['cells']
    xm = (cells[0][0] + cells[0][2] + cells[1][0]) / 2
    ym = (cells[0][1] + cells[0][3] + cells[2][1]) / 2
    rx0, ry0, rx1, ry1 = region
    k = (rx1 - rx0) / cells[0][2]                       # điểm khung cho một điểm ảnh vào
    res = []
    for c, (x, y, cw, ch) in enumerate(cells):
        qx0, qx1 = (0, xm) if c % 2 == 0 else (xm, W)
        qy0, qy1 = (0, ym) if c // 2 == 0 else (ym, H)
        part = out.crop((round(qx0 * fx), round(qy0 * fy), round(qx1 * fx), round(qy1 * fy)))
        part = v2.keyed(part)
        part = v2.down(part, (round((qx1 - qx0) * k), round((qy1 - qy0) * k)))
        A.clean_edge(part)
        c_ = Image.new('RGBA', size, (0, 0, 0, 0))
        c_.paste(part, (round(rx0 + (qx0 - x) * k), round(ry0 + (qy0 - y) * k)), part)   # khung trống: dán = phủ
        res.append(c_)
    return res


def lock_onto(stand, img, zone):
    """Khung khoá: hình đứng + phần Codex đổi trong ô zone (đã dời ô Codex cho khớp phần ngoài ô). Trong ô: chỗ khác hình
    đứng > 40 (bỏ điểm lẻ, nới 3 px, mép 1 px) lấy Codex; chỗ Codex là nền thì xoá; ngoài ô giữ y hình đứng."""
    zm = Image.new('L', stand.size, 0)
    ImageDraw.Draw(zm).rectangle(zone, fill=255)
    dx, dy = A.align(img, stand, zm)
    moved = A.shift(img, dx, dy)
    ch = ImageChops.difference(moved, stand).convert('L').point(lambda v: 255 if v > 40 else 0)
    ch = ch.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MaxFilter(7))
    mask = ImageChops.multiply(ch, zm).filter(ImageFilter.GaussianBlur(1))
    bare = moved.getchannel('A').point(lambda v: 255 if v < 100 else 0)
    mask = ImageChops.lighter(mask, ImageChops.multiply(bare, zm))
    out = Image.composite(moved, stand, mask)
    return A.main_part(out, zone=zone, keep=12), (dx, dy)


def solid(img, t=128):
    return img.getchannel('A').point(lambda v: 255 if v > t else 0)


def body_bottom(img):
    """Đáy của mảng liền lớn nhất (thân), để giọt nước mắt / tia lửa dưới đất không kéo thân lên."""
    m = A.main_part(img, thr=128)
    bb = v2.bbox(m, 128)
    return bb[3] if bb else None


def finish_frame(p, k, img, pal):
    c = p.c
    log = []
    if c['kind'] == 'v4':
        s = p.spec
        v3.finish(s, img)
        key = c['key']
        hue = '; '.join(v3.match_hue(img, p.stand, lo, hi) for lo, hi in v3.HUE_FIX.get(key, []))
        if key in v3.QUANT:
            log.append('; '.join(v3.match_quant(img, p.stand, lo, hi) for lo, hi in v3.QUANT[key]))
        else:
            log.append(v3.match_bands(img, p.stand))
        if hue:
            log.append('sắc ' + hue)
    else:
        gn = tuple(max(0.88, min(1.12, a / b)) for a, b in zip(v2.mean_rgb(p.stand), v2.mean_rgb(img)))
        v2.gain(img, gn)
        log.append('màu × ' + ','.join(f'{v:.2f}' for v in gn))
        log.append(v3.match_body(img, p.stand, vlim=(0.9, 1.1)))
        # từng dải sắc của hình đứng (Dơi: cánh Codex tô sáng, tươi hơn gốc) về S, V trung vị như gốc, hệ số đều trong
        # dải (khớp phân vị từng điểm ra sạn lấm tấm trên Slime nên bỏ)
        log.append(v3.match_bands(img, p.stand, lim=(0.65, 1.35)))
    # tô mảng: tol 26 để lại điểm lệch xen điểm đã ép ở mảng chuyển màu (bụng kem Kim Thiềm lấm tấm); thú không có master
    # (tấm gốc, Kim Thiềm) ép rộng hơn, hiệu ứng (nước mắt xanh, lưỡi, tim) vẫn lệch xa hơn nên giữ màu riêng
    img = v3.to_palette(img, pal, tol=26 if p.spec else TOL.get(p.n, 40))
    if c['kind'] == 'kt':
        img = gold_to_palette(img, pal)
    if c['kind'] == 'kt':                   # chấm trắng lấm tấm Codex vẽ trên bụng (trung vị làm mất lỗ vuông của xu)
        n = despeckle(img)
        log.append(f'bỏ {n} chấm lẻ')
    f = p.fr[k]
    if f.get('lock'):
        img, off = lock_onto(p.stand, img, p.box(f['lock']))
        log.append(f'khoá, dời {off}')
    elif not f.get('air') and p.n not in (9301, 9310):
        dy = p.sbb[3] - round(f.get('hop', 0) * p.sh) - body_bottom(img)
        img = A.shift(img, 0, dy)
        log.append(f'đáy về đất ({dy:+d})')
    return img, '; '.join(log)


def colour_check(stand, img):
    """Hai dải sắc 30° nhiều điểm nhất của hình đứng: trung vị S, V khung mới / hình đứng."""
    r0, r1 = v3._bin_stats(stand), v3._bin_stats(img)
    top = sorted((b for b in r0 if b != v3.BINS), key=lambda b: -r0[b][2])[:2]
    parts = []
    for b in top:
        if b in r1:
            parts.append(f'{b * 30}°: S {r1[b][0]:.2f}/{r0[b][0]:.2f} V {r1[b][1]:.2f}/{r0[b][1]:.2f}')
        else:
            parts.append(f'{b * 30}°: THIẾU')
    return 'màu ' + ', '.join(parts)


def specks(img, small=8):
    """Số mảng rời nhỏ (< small điểm, alpha > 8): chấm bẩn."""
    a = img.getchannel('A').load()
    W, H = img.size
    seen, n = set(), 0
    for y0 in range(H):
        for x0 in range(W):
            if a[x0, y0] > 8 and (x0, y0) not in seen:
                st, size = [(x0, y0)], 0
                seen.add((x0, y0))
                while st:
                    x, y = st.pop()
                    size += 1
                    for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and a[q] > 8:
                            seen.add(q)
                            st.append(q)
                n += size < small
    return n


def iou(a, b):
    a, b = solid(a), solid(b)
    u = ImageChops.lighter(a, b).histogram()[255]
    return ImageChops.multiply(a, b).histogram()[255] / u if u else 1.0


def crop_new(img, ax, ay):
    bb = img.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    x0, y0 = bb[0] - (bb[0] - ax) % 2, bb[1] - (bb[1] - ay) % 2
    x1, y1 = bb[2] + (bb[2] - x0) % 2, bb[3] + (bb[3] - y0) % 2
    return img.crop((x0, y0, x1, y1)), (ax - x0) // 2, (ay - y0) // 2


def states_of(p):
    st = dict(p.c.get('states', {}))
    st['dance'] = DANCE_STATE
    st['greet'] = GREET_STATE
    return st


def cmd_build(n):
    p = Pet(n)
    pal = v3.palette(p.spec) if p.spec else palette_of([crop_frame(p.d, p.im, i)[0]
                                                         for i in sorted(set(p.d['states']['stand0']['frames']))])
    fdir = p.work / 'frames'
    fdir.mkdir(exist_ok=True)
    new, log = {}, []
    for gi, keys in enumerate(p.c['groups']):
        png = p.work / f'g{gi}.png'
        if not png.exists():
            log.append(f'g{gi}: CHƯA CÓ ẢNH {keys}')
            continue
        lay = json.load(open(p.work / f'g{gi}_lay.json'))
        oa = lay.get('anchor', [p.anchor[0] - PADC, p.anchor[1] - PADC])   # lưới chạy trước khi có PADC
        dx, dy = p.anchor[0] - oa[0], p.anchor[1] - oa[1]
        r = lay['region']
        res = cut_quads(png, lay, p.size, [r[0] + dx, r[1] + dy, r[2] + dx, r[3] + dy])
        for k, img in zip(keys, res[1:]):
            if p.c.get('skip') and k in p.c['skip']:
                continue
            img, how = finish_frame(p, k, img, pal)
            new[k] = img
            img.save(fdir / f'{k}.png')
            col = colour_check(p.stand, img) + f'; sạn rời {specks(img)}'
            log.append(f'{k:6} g{gi}: trùng dáng {iou(p.stand, img):.3f}; {col}; {how}')
    (p.work / 'check.txt').write_text('\n'.join(log) + '\n')
    print('\n'.join(log))
    states = {name: s for name, s in states_of(p).items() if all(f == 0 or f in new for f in s['frames'])}
    missing = [name for name in states_of(p) if name not in states]
    if missing:
        print('BỎ trạng thái thiếu khung:', missing)
    used = []
    for s in states.values():
        for f in s['frames']:
            if f != 0 and f not in used:
                used.append(f)
    # nối khung mới xuống dưới tấm gốc, xếp hàng theo bề ngang tấm
    d = json.loads(json.dumps(p.d))
    im = p.im
    ax, ay = p.anchor
    crops = {k: crop_new(new[k], ax, ay) for k in used}
    W = max(im.width, max(c[0].width for c in crops.values()))
    W += W % 2
    x, y, rowh = 0, im.height + 2, 0
    pos = {}
    for k in used:
        c = crops[k][0]
        if x + c.width > W:
            x, y, rowh = 0, y + rowh + 2, 0
        pos[k] = (x, y)
        x += c.width + 2
        rowh = max(rowh, c.height)
    H = y + rowh + 2
    H += H % 2
    sheet = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    sheet.paste(im, (0, 0))
    idx = {}
    for k in used:
        c, fax, fay = crops[k]
        sheet.alpha_composite(c, pos[k])
        idx[k] = len(d['frames'])
        d['frames'].append({'x': pos[k][0] // 2, 'y': pos[k][1] // 2, 'w': c.width // 2, 'h': c.height // 2,
                            'ax': fax, 'ay': fay})
    d['size'] = [W // 2, H // 2]
    for name, s in states.items():
        s = json.loads(json.dumps(s))
        s['frames'] = [0 if f == 0 else idx[f] for f in s['frames']]
        d['states'][name] = s
    p.out.mkdir(exist_ok=True)
    sheet.save(p.out / f'pet_{n}.png')
    (p.out / f'pet_{n}.pet.bytes').write_bytes(A.write_pet(d))
    same = sheet.crop((0, 0, im.width, im.height)).tobytes() == im.tobytes()
    old_frames_same = d['frames'][:len(p.d['frames'])] == p.d['frames']
    print(f'pet_{n}: tấm {im.size} -> {sheet.size}, khung {len(p.d["frames"])} -> {len(d["frames"])}, '
          f'tấm cũ giữ từng điểm: {same}, khung cũ giữ: {old_frames_same}, trạng thái mới: {list(states)}')
    review(p, d, sheet)


# ---------- xem ----------

GREY = (128, 128, 128, 255)


def frames_canvas(p, d, sheet, i):
    f = d['frames'][i]
    fr = sheet.crop((f['x'] * 2, f['y'] * 2, (f['x'] + f['w']) * 2, (f['y'] + f['h']) * 2))
    c = Image.new('RGBA', p.size, (0, 0, 0, 0))
    c.alpha_composite(fr, (p.anchor[0] - f['ax'] * 2, p.anchor[1] - f['ay'] * 2))
    return c


def hold_ms(d, s, i):
    h = d['frames'][i].get('hold', -1)
    h = s.get('hold', 3) if h is None or (not isinstance(h, list) and h < 0) else h
    h = sum(h) / len(h) if isinstance(h, list) else h
    return max(40, round(h * 40))


def review(p, d, sheet):
    chk = p.out / 'check'
    chk.mkdir(exist_ok=True)
    new_states = [k for k in d['states'] if k not in p.d['states']]
    strips = []
    # ô xem chung cho mọi trạng thái mới: hợp khung hình của mọi khung (lề 6), để GIF/dải không thừa nền
    allf = [frames_canvas(p, d, sheet, i) for name in new_states for i in d['states'][name]['frames']]
    bbs = [v2.bbox(f) for f in allf]
    box = (max(0, min(b[0] for b in bbs) - 6), max(0, min(b[1] for b in bbs) - 6),
           min(p.size[0], max(b[2] for b in bbs) + 6), min(p.size[1], max(b[3] for b in bbs) + 6))
    for name in new_states:
        s = d['states'][name]
        fr = [frames_canvas(p, d, sheet, i).crop(box) for i in s['frames']]
        dur = [hold_ms(d, s, i) for i in s['frames']]
        for scale, tag in ((1, '1x'), (3, '3x')):
            g = [A.on(GREY, f).resize((f.width * scale, f.height * scale), Image.NEAREST).convert('RGB') for f in fr]
            if len(g) == 1:                 # một khung: chớp với dáng đứng cho thấy đổi gì
                st = A.on(GREY, p.stand.crop(box)).resize(g[0].size, Image.NEAREST).convert('RGB')
                g, dur2 = [st, g[0]], [600, dur[0]]
            else:
                dur2 = dur
            g[0].save(chk / f'{name}_{tag}.gif', save_all=True, append_images=g[1:], duration=dur2, loop=0)
        # dải: đứng + các khung (khung khác nhau, theo thứ tự trạng thái)
        uniq = [0] + [i for j, i in enumerate(s['frames']) if i != 0 and i not in s['frames'][:j]]
        cw, ch = box[2] - box[0], box[3] - box[1]
        strip = Image.new('RGBA', (max(cw * len(uniq), 150), ch + 14), GREY)
        for j, i in enumerate(uniq):
            strip.alpha_composite(frames_canvas(p, d, sheet, i).crop(box), (j * cw, 14))
        ImageDraw.Draw(strip).text((3, 1), f'{p.n} {name}: stand + {len(uniq) - 1} new', fill=(255, 255, 255, 255))
        strip.save(chk / f'{name}_strip.png')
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


# ---------- bảng cỡ thật ----------

SHOT = ROOT / 'captures' / 'arena-2026-12-05' / 'p79.png'
# Slime gốc trong p79 (x 1337–1426, cao ~70): 1 điểm tấm (×2) ≈ 1,67 điểm ảnh chụp; ảnh chụp đã đúng cỡ màn hình
GAME_K = 1.67


def cmd_board(ns):
    """Mỗi thú một bảng: mỗi hàng là dải sân Đấu Trường của ảnh chụp (y 420–700, nhân vật giữa hàng), trạng thái mới đặt
    trái và phải nhân vật ở cỡ trong game (GAME_K), chân ở mặt đất y 675; khung đầu mỗi nhóm là dáng đứng để so."""
    shot = Image.open(SHOT).convert('RGBA')
    band = shot.crop((0, 420, 2400, 700))
    GY = 664 - 420               # chân Slime gốc trong ảnh chụp ở y 662–664
    out = HERE / 'ai' / 'motions_review'
    out.mkdir(exist_ok=True)
    for n in ns:
        p = Pet(n)
        d = json.loads((p.out / f'pet_{n}.pet.bytes').read_text())
        sheet = Image.open(p.out / f'pet_{n}.png').convert('RGBA')
        names = [k for k in d['states'] if k not in p.d['states']]
        per = 1 if p.sw * GAME_K * 4 > 560 else 2          # thú rộng (Dơi, Linh Điểu): mỗi hàng một trạng thái
        rows = [names[i:i + per] for i in range(0, len(names), per)]
        board = Image.new('RGBA', (2400, band.height * len(rows)), (0, 0, 0, 255))
        lift = 24 if n in (9301, 9310) else 0
        for r, pair in enumerate(rows):
            y0 = r * band.height
            board.alpha_composite(band, (0, y0))
            dr = ImageDraw.Draw(board)
            for side, name in enumerate(pair):
                s = d['states'][name]
                uniq = [0] + [i for j, i in enumerate(s['frames']) if i != 0 and i not in s['frames'][:j]]
                wmax = max(v2.bbox(frames_canvas(p, d, sheet, i))[2] - v2.bbox(frames_canvas(p, d, sheet, i))[0]
                           for i in uniq)
                step = round(wmax * GAME_K) + 16
                x = 120 if side == 0 else 1470
                if per == 1:                    # cả hàng: đứng + khung mới trái nhân vật, phần còn lại bên phải
                    x = 120
                dr.rectangle((x - 4, y0 + 4, x + 8 * len(name) + 120, y0 + 20), fill=(0, 0, 0, 255))
                dr.text((x, y0 + 6), f'{n} {name} (first = stand)', fill=(255, 255, 255, 255))
                for i in uniq:
                    fr = frames_canvas(p, d, sheet, i)
                    big = v2.down(fr, (round(fr.width * GAME_K), round(fr.height * GAME_K)))
                    ax, ay = round(p.anchor[0] * GAME_K), round(p.anchor[1] * GAME_K)
                    cx = x + round((p.anchor[0] - p.sbb[0]) * GAME_K)
                    board.alpha_composite(big, (cx - ax, y0 + GY - ay - lift))
                    x += step
                    if per == 1 and 1000 < x + step and x < 1440:
                        x = 1460                # nhảy qua chỗ nhân vật
        board.convert('RGB').save(out / f'board_{n}.png', dpi=(144, 144))
        print('đã ghi', out / f'board_{n}.png', board.size)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'grids':
        cmd_grids(int(sys.argv[2]))
    elif cmd == 'run':
        cmd_run(int(sys.argv[2]), [int(v) for v in sys.argv[3:]])
    elif cmd == 'build':
        cmd_build(int(sys.argv[2]))
    elif cmd == 'jobs':                     # jobs 9311:0 9312:3:2 … (mã:lưới[:lần]), tối đa 3 Codex cùng lúc
        def one(j):
            parts = [int(v) for v in j.split(':')]
            n, gi, t = parts[0], parts[1], parts[2] if len(parts) > 2 else 1
            p = Pet(n)
            run = RUNS / f'{n}_g{gi}_r{t}'
            if not (run / 'out.png').exists():
                subprocess.run(['./codex_run.sh', str(run), str(p.work / f'g{gi}_in.png'), str(p.work / f'g{gi}_prompt.txt'),
                                'in.png'], cwd=HERE, capture_output=True)
            ok = (run / 'out.png').exists()
            if ok and t == 1 and not (p.work / f'g{gi}.png').exists():
                Image.open(run / 'out.png').save(p.work / f'g{gi}.png')
            return j, ok, run
        with ThreadPoolExecutor(3) as ex:
            for j, ok, run in ex.map(one, sys.argv[2:]):
                print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', run, flush=True)
    elif cmd == 'board':
        cmd_board([int(v) for v in sys.argv[2:]] or list(PETS))
