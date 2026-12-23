#!/usr/bin/env python3
"""Thú mới chọn theo tiêu chí đẹp: Thỏ Ngọc 9320, Kỳ Lân 9321, Mèo Mây 9322, Gấu Trúc 9323. Dáng đứng, mỗi con ba mẫu a/b/c.
Cách vẽ như Hồ Ly 9319 (stand5.py) và Kim Thiềm 9312 bản D (kim5.py): Codex vẽ TO, viền và nét trong làm ở ảnh to,
thu MỘT lần. in.png = Hồ Ly bản lớn (cách tô, cỡ, hướng); ref.png = Chồn / Dơi / Slime gốc.

  accents                                    thêm điểm nhấn màu cho bốn mẫu chủ game chọn: mẫu d, e sửa từ ảnh đã chọn
  inputs | final <khoá>/<v> | boards | body | accent_run <khoá>/<v>… | accent_board  -> ai/<khoá>/r1/<v>/{draw/out.png, stand_1x.png}, ai/stand7/
"""
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import kim5 as K
import pet_art as A
import stand3 as S
import stand5 as F
import v2

AI = S.AI
HERE = Path(__file__).resolve().parent
BROWN = (92, 44, 18)
# khoá: (tên trên bảng, khung đích ở tấm ×2, màu viền ngoài)
PETS = {
    'tho_ngoc': ('Tho Ngoc 9320', (96, 104), BROWN),
    'ky_lan': ('Ky Lan 9321', (112, 108), (52, 44, 98)),
    'meo_may': ('Meo May 9322', (112, 100), (62, 40, 92)),
    'gau_truc': ('Gau Truc 9323', (100, 96), (42, 32, 40)),
}
RING, LINE_V, LINE_GROW = 9, 0.42, 5

PROMPT = """Use the image generation tool with in.png and ref.png (both in the current directory) as reference images, draw ONE NEW pet, and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

in.png is an APPROVED pet of a 2D chibi mobile RPG (an orange fox) on a flat magenta #FF00FF background. The new pet belongs to the same set: copy its RENDERING (soft shading, line style, glossy highlights, eye style, pink blush), its facing (to the RIGHT, three-quarter view, standing on the ground) and its size on the canvas. It is a DIFFERENT ANIMAL: do not copy the fox's body, ears, tails, face markings or colours.

ref.png shows three ORIGINAL pets of the same game (a brown weasel, a dark bat, a green slime). The new pet must look drawn by the same artist:
- very FEW colours: one main colour plus one light colour, and one small accent;
- BIG simple shapes; no gems, no filigree, no patterns, no small ornaments besides the one accessory described below;
- SMOOTH soft gradient shading inside every shape (darker at the bottom, lighter on top), NOT flat cel bands, plus one or two clean glossy white highlights;
- soft pink blush on the cheeks; big expressive shiny eyes with a white catchlight; a face with character;
- chibi proportions: the head is about half of the whole pet, short sturdy legs.

LINE QUALITY IS THE MOST IMPORTANT THING:
- a clean, smooth silhouette that is recognised at once when the picture is shrunk to about 110 pixels wide;
- ONE outline of perfectly even thickness all the way around (about 1.5% of the pet width), {ink}, smooth crisp curves, never wobbly, never pure black;
- a few CLEAR, crisp, tapered inner lines, only where shapes meet and for a few fur tufts, hooves or toes;
- no texture, no noise, no small dots, no thin hairs.

Nothing thin or loose sticking out, no sparkles, no effects, no text. The whole pet is inside the canvas with a margin. Flat magenta #FF00FF everywhere outside the pet, no shadow, no ground; no magenta or hot pink inside the pet except the soft blush.

THE PET: {desc}
"""

UNI = ('a chibi baby UNICORN, elegant and adorable: a big head with one short smooth spiral golden horn on the forehead, small perky ears, '
       'big shiny eyes with long lashes, a slim little body on four short legs with golden hooves. Coat: ONE main colour, {coat}. {look} ')
CAT = ('a chibi fluffy long-haired CAT, very pretty and soft: a big round head with small pointed ears, plump furry cheeks, a tiny nose and a '
       'little cat smile, a small body on four short paws and ONE very big plump fluffy tail held up behind the body, almost as big as the body. '
       'Coat: ONE main colour, {coat}. {look} ')
PANDA = ('a chibi baby GIANT PANDA, round and chubby: a very big round head, two round black ears, soft black teardrop patches around big shiny '
         'eyes, white head and belly, black arms, shoulders and legs (the black is a deep warm charcoal with a soft lighter sheen on top so the '
         'shapes and inner lines read well, never flat pure black; the white stays clean white). {look} ')
HARE = ('a chibi JADE RABBIT, the moon rabbit of the Mid-Autumn festival: {look} Fur: clean bright WHITE with a very light cool grey shade '
        'only at the bottom (white must stay white, not yellow), soft pink inner ears, a small pink nose, big ruby-red eyes. ')
DESC = {
    'tho_ngoc': {
        'a': HARE.format(look='sitting up on its hind legs, a big round head, two long upright ears (one slightly bent at the tip), a round fluffy '
                              'body and a round tail, a sweet smile.') + 'Accessory: a plain jade-green cord around the neck with ONE jade-green '
             'crescent moon pendant.',
        'b': HARE.format(look='standing on four short legs, very round body, two long ears swept back, a round tail, a lively happy smile.')
             + 'Accessory: a plain short pale-jade shawl around the neck, tied in front.',
        'c': HARE.format(look='sitting up on its hind legs, two long floppy ears hanging beside the head, chubby cheeks, holding ONE round golden '
                              'mooncake against its chest with both front paws, a delighted smile.') + 'No other accessory.',
    },
    'ky_lan': {
        'a': UNI.format(coat='a clean milky WHITE with a faint cool blue shade at the bottom',
                        look='MANE and TAIL: a few big smooth wavy locks with a soft gradient from SKY BLUE to LAVENDER, the mane falling beside the '
                             'neck and one big wavy tail. Violet eyes, a gentle smile.') + 'No accessory.',
        'b': UNI.format(coat='a soft pale SKY BLUE (lighter on top, deeper blue at the bottom) with a white muzzle and chest',
                        look='MANE and TAIL: a few big smooth WHITE cloud-like curls, a curly fringe under the horn and one big curled tail. Deep '
                             'blue eyes, a cheerful smile, one front leg lifted as if trotting.') + 'No accessory.',
        'c': UNI.format(coat='a soft LAVENDER (lighter on top, deeper violet at the bottom) with a cream muzzle and chest',
                        look='MANE and TAIL: a few big smooth locks with a soft gradient from GOLD to PEACH. Two SMALL feathered white wings folded '
                             'neatly against the body. Golden eyes, a proud sweet smile.') + 'No other accessory.',
    },
    'meo_may': {
        'a': CAT.format(coat='a soft LAVENDER-VIOLET (lighter on top, deeper violet at the bottom) with a white muzzle, chest ruff, paws and tail tip',
                        look='Big sparkling TURQUOISE eyes, a calm noble look.') + 'Accessory: ONE small round gold bell on a plain violet collar.',
        'b': CAT.format(coat='a clean silvery SKY BLUE like a cloud (lighter on top) with a white muzzle, chest ruff, paws and tail tip',
                        look='The cheeks, the chest and the tail are drawn as big soft round cloud puffs. Big golden eyes, a happy smile.')
             + 'No accessory.',
        'c': CAT.format(coat='a warm CREAM-WHITE with soft brown-violet ears, face mask, paws and tail like a Siamese or Ragdoll cat',
                        look='Big bright SAPPHIRE-BLUE eyes, a sweet curious look, the head slightly tilted.')
             + 'Accessory: ONE plain sky-blue ribbon bow at the neck.',
    },
    'gau_truc': {
        'a': PANDA.format(look='Sitting on its bottom, holding ONE short thick bright-green bamboo stalk with two leaves close to its chest, a '
                               'delighted open smile.') + 'No other accessory.',
        'b': PANDA.format(look='Standing on four short legs in a walking pose, a curious happy smile.')
             + 'Accessory: ONE plain bright red scarf around the neck.',
        'c': PANDA.format(look='Sitting on its bottom with both hind feet showing round pink-grey pads, both arms raised in a cheerful hello.')
             + 'Accessory: ONE small green bamboo leaf on top of the head.',
    },
}


def d(key, v=''):
    return AI / key / 'r1' / v if v else AI / key / 'r1'


def ink_text(key):
    return {'ky_lan': 'very dark indigo-violet', 'meo_may': 'very dark violet-brown', 'gau_truc': 'very dark warm brown-black'}.get(
        key, 'warm dark brown (like the fox)')


def cmd_inputs():
    ref = F.ref_sheet()
    fox = Image.open(AI / 'ho_ly/r5/b/draw/out.png').convert('RGB')
    for key, vs in DESC.items():
        for v, desc in vs.items():
            w = d(key, v) / 'draw'
            if (w / 'out.png').exists():
                continue
            w.mkdir(parents=True, exist_ok=True)
            ref.save(w / 'ref.png')
            fox.save(w / 'in.png')
            (w / 'prompt.txt').write_text(PROMPT.format(desc=desc, ink=ink_text(key)))
    print('ok')


def open_holes(raw, part):
    """Khe hở kín (giữa bờm và đuôi, giữa chân): bước tách nền chỉ ăn từ mép ảnh nên khe còn màu nền; làm trong suốt."""
    r, g, b = raw.convert('RGB').split()
    m = ImageChops.multiply(ImageChops.multiply(r.point(lambda v: 255 if v > 225 else 0), b.point(lambda v: 255 if v > 225 else 0)),
                            g.point(lambda v: 255 if v < 45 else 0))          # chặt: bờm hồng và lòng tai hồng không phải nền
    m = m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MaxFilter(5))
    part.putalpha(ImageChops.subtract(part.getchannel('A'), m))


def cmd_final(kv):
    key, v = kv.split('/')
    w = d(key, v)
    out = Image.open(w / 'draw' / 'out.png').convert('RGBA')
    part = A.P.key(out, edges_only=True)
    A.B.fill_holes(part, 60, 400)
    part.putalpha(part.getchannel('A').point(lambda x: 0 if x < 60 else x))
    open_holes(out, part)
    part = A.main_part(part)
    fig = part.crop(v2.bbox(part, 128))
    fig.save(w / 'big.png')      # ảnh Codex đã bỏ nền: chỉ để xem to
    A.spec('kim_thiem')
    _, (tw, th), ring = PETS[key]
    fig = K.big_ring(K.big_lines(fig, LINE_V, LINE_GROW), RING, ring)
    fig = fig.crop(v2.bbox(fig))
    k = min(tw / fig.width, th / fig.height)
    small = v2.down(fig, (round(fig.width * k), round(fig.height * k)))
    pad = Image.new('RGBA', (small.width + 4, small.height + 4), (0, 0, 0, 0))
    pad.alpha_composite(small, (2, 2))
    A.clean_edge(pad)
    pad = pad.crop(v2.bbox(pad))
    pad.save(w / 'stand_1x.png')
    print(f'{kv}: Codex {out.size}, hình {fig.size} -> {pad.size} (×{k:.3f})')


def s1(key, v):
    p = d(key, v) / 'stand_1x.png'
    return Image.open(p).convert('RGBA') if p.exists() else None


def cmd_boards():
    out = AI / 'stand7'
    out.mkdir(exist_ok=True)
    fox, chon = S.frame0(9319), S.frame0(9300)
    # ảnh lớn: mỗi con một hàng, ba mẫu
    H, W = 420, 520
    big = Image.new('RGBA', (W * 3, (H + 50) * len(PETS)), (150, 178, 190, 255))
    dr = ImageDraw.Draw(big)
    for r, key in enumerate(PETS):
        for c, v in enumerate('abc'):
            p = d(key, v) / 'big.png'
            if not p.exists():
                continue
            im = Image.open(p).convert('RGBA')
            k = min((W - 50) / im.width, (H - 30) / im.height)
            im = v2.down(im, (round(im.width * k), round(im.height * k)))
            big.alpha_composite(im, (c * W + (W - im.width) // 2, r * (H + 50) + 40 + H - 10 - im.height))
            S.label(dr, c * W + W // 2, r * (H + 50) + 8, f'{PETS[key][0].rsplit(" ", 1)[0]}  {v.upper()}')
    big.convert('RGB').save(out / 'big.png', dpi=(144, 144))
    # cỡ thật: nền phẳng (không dùng ảnh chụp có tên người chơi), cạnh Chồn và Hồ Ly
    rows = Image.new('RGBA', (900, 150 * len(PETS)), (118, 160, 120, 255))
    dr = ImageDraw.Draw(rows)
    for r, key in enumerate(PETS):
        items = [('Chon', chon), ('Ho Ly', fox)] + [(v.upper(), s1(key, v)) for v in 'abc']
        for i, (t, im) in enumerate(items):
            if im:
                rows.alpha_composite(im, (90 + i * 175 - im.width // 2, r * 150 + 142 - im.height))
                S.label(dr, 90 + i * 175, r * 150 + 4, t, S.SMALL)
    rows.convert('RGB').save(out / 'real.png', dpi=(144, 144))
    print('đã ghi', out)


# Chủ game góp ý 21/12: "màu ít có điểm nhấn". Giữ dáng, thêm một màu nhấn đậm chiếm khoảng 1/5 hình và ít vàng kim.
PICKED = {'tho_ngoc': 'c', 'ky_lan': 'a', 'meo_may': 'c', 'gau_truc': 'a'}
ACCENTS = {
    'tho_ngoc': {
        'd': 'a short vivid RED cape-scarf tied around the neck, falling behind the back, with one smooth gold edge; ONE small jade-green round '
             'pendant hanging at the throat above the mooncake; a small GOLD crescent moon mark on the forehead; the insides of the ears a richer '
             'coral pink fading to soft violet at the tips',
        'e': 'ONE big ROSE-PINK peony flower with a gold centre and two jade-green leaves at the root of the LEFT ear; a jade-green ribbon around '
             'the neck with ONE small round gold bell; the lower third of both ears softly tinted peach-pink',
    },
    'ky_lan': {
        'd': 'the mane and the tail get a few big smooth locks of warm PINK and GOLDEN YELLOW between the sky-blue and lavender ones (a soft sunrise '
             'gradient, big clean locks); a thin GOLD collar with ONE round ruby-red gem on the chest; ONE small gold star on the rump',
        'e': 'a crown of three flowers (ROSE-PINK, WARM YELLOW, WHITE) with two green leaves at the base of the horn; the tips of the mane and of the '
             'tail turn from lavender to vivid ROSE PINK; a small gold bell on a rose-pink ribbon around the neck',
    },
    'meo_may': {
        'd': 'the ribbon bow at the neck becomes bigger and vivid SCARLET RED with ONE round gold bell in its middle; the tip of the tail (last third) '
             'turns warm golden cream with two clean soft bands; a small GOLD crescent mark on the forehead; the brown parts become a warmer, more '
             'saturated caramel-chocolate',
        'e': 'the tail fades from violet-brown at the root to TURQUOISE-BLUE at the tip with a few small white four-point stars inside; the ribbon bow '
             'at the neck is bigger, turquoise-blue with ONE round gold bell in its middle; the insides of the ears a clear pink',
    },
    'gau_truc': {
        'd': 'a vivid RED scarf wrapped around the neck, knotted at the side with a short end, with ONE round gold bell; ONE small cherry-pink flower '
             'with a gold centre at the root of the LEFT ear; the bamboo brighter green',
        'e': 'a small conical straw hat in warm GOLDEN YELLOW with a RED band, tilted on the back of the head between the ears; a short jade-TURQUOISE '
             'neckerchief tied in front; the bamboo brighter green',
    },
}
ACCENT_PROMPT = """Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

in.png is an APPROVED pet of a 2D chibi mobile RPG on a flat magenta #FF00FF background. The owner likes its shape but says the colours are too plain and nothing stands out. Keep EXACTLY the same pose, body, head, face, eyes, expression, size, position and rendering (soft gradients, gloss, thick smooth outline). Only ADD these accents:
{desc}.

Rules:
- the accents must be saturated, clean and easy to see when the pet is only 90 pixels wide: few BIG simple shapes, no thin chains, no tiny ornaments, no patterns;
- every accent has the same thick smooth dark outline and soft shading as the rest, and sits naturally on the body;
- the main colour of the pet stays about three quarters of the picture;
- nothing else changes: no new objects, no aura, no loose sparkles, no ground, no shadow, no text; the flat magenta background stays flat magenta, and no part of the pet uses magenta itself.
"""


# Lượt sau (21/12): "con kỳ lân chân người hơi đơn điệu". Sửa tiếp từ mẫu E, chỉ thêm ở thân và chân.
BODY = {'ky_lan': {
    'f': 'big soft fluffy hair tufts (feathering) around the lower part of all four legs, just above the golden hooves, in a sky-blue to rose-pink '
         'gradient like the tail, one plump tuft per leg; ONE medium GOLD star mark on the rump with two tiny ones beside it; the belly and '
         'the back of the legs shaded in soft lavender',
    'g': 'long smooth "socks": the lower half of all four legs fades from white to clear LAVENDER and then ROSE PINK just above the golden hooves, with '
         'ONE thick plain GOLD ring around each leg where the sock begins; ONE medium rose-pink heart mark with a gold edge on the rump; a soft '
         'sky-blue shade along the belly',
    'h': 'ONE small plump feathered WING folded on the flank behind the shoulder: three layers of big round feathers, white at the top, then sky-blue, '
         'the longest feathers rose-pink at the tips, a gold curl at the wing root; big soft fluffy hair tufts in a sky-blue to rose-pink gradient '
         'around the lower legs just above the golden hooves',
}}


def cmd_body():
    """Mẫu f, g, h: sửa tiếp từ mẫu E."""
    for key, vs in BODY.items():
        for v, desc in vs.items():
            w = d(key, v)
            w.mkdir(parents=True, exist_ok=True)
            t = ACCENT_PROMPT.format(desc=desc).replace('the colours are too plain and nothing stands out', 'the white body and the four legs look '
                                                        'plain and empty next to the rich head, mane and tail')
            (w / 'prompt.txt').write_text(t)


def cmd_accents():
    for key, vs in ACCENTS.items():
        for v, desc in vs.items():
            w = d(key, v)
            w.mkdir(parents=True, exist_ok=True)
            (w / 'prompt.txt').write_text(ACCENT_PROMPT.format(desc=desc))
    print(' '.join(f'{k}/{v}' for k, vs in ACCENTS.items() for v in vs))


def cmd_accent_run(kvs):
    """Chạy Codex song song cho các mẫu <khoá>/<v> còn thiếu ảnh."""
    def one(kv):
        key, v = kv.split('/')
        w = d(key, v)
        if not (w / 'draw' / 'out.png').exists():
            subprocess.run(['./codex_run.sh', str(w / 'draw'), str(d(key, 'e' if v in BODY.get(key, {}) else PICKED[key]) / 'draw' / 'out.png'), str(w / 'prompt.txt'), 'in.png'],
                           cwd=HERE, capture_output=True)
        return kv, (w / 'draw' / 'out.png').exists()
    with ThreadPoolExecutor(8) as ex:
        for kv, ok in ex.map(one, kvs):
            print(kv, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)


def cmd_accent_board():
    """Mỗi con một hàng: bản đã chọn, d, e; ảnh lớn và cỡ thật."""
    W, H = 460, 400
    s = Image.new('RGBA', (W * 3, (H + 40) * 4), (150, 178, 190, 255))
    dr = ImageDraw.Draw(s)
    for r, key in enumerate(PETS):
        for c, v in enumerate((PICKED[key], 'd', 'e')):
            p = d(key, v) / 'big.png'
            if not p.exists():
                continue
            im = Image.open(p).convert('RGBA')
            k = min((W - 130) / im.width, (H - 30) / im.height)
            im = v2.down(im, (round(im.width * k), round(im.height * k)))
            y = r * (H + 40) + 30 + H
            s.alpha_composite(im, (c * W + 8, y - im.height))
            t = s1(key, v)
            if t:
                s.alpha_composite(t, (c * W + W - t.width - 4, y - t.height))
            S.label(dr, c * W + W // 2, r * (H + 40) + 6, f'{PETS[key][0].rsplit(" ", 1)[0]}  {("CU", "1", "2")[c]}')
    s.convert('RGB').save(AI / 'stand7' / 'accents.png', dpi=(144, 144))


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'inputs':
        cmd_inputs()
    elif cmd == 'final':
        cmd_final(sys.argv[2])
    elif cmd == 'boards':
        cmd_boards()
    elif cmd == 'accents':
        cmd_accents()
    elif cmd == 'body':
        cmd_body()
    elif cmd == 'accent_run':
        cmd_accent_run(sys.argv[2:])
    elif cmd == 'accent_board':
        cmd_accent_board()
