#!/usr/bin/env python3
"""Kim Thiềm 9312 vẽ lại cho nét (12/12 tối, chủ game: "vẽ lại vì nó mờ quá"). Cách vẽ như Hồ ly vòng 5 (stand5.py):
Codex vẽ TO với Chồn / Dơi / Slime gốc làm mẫu cách tô, rồi thu MỘT lần về cỡ khung + viền ngoài. Giữ thiết kế: cóc
vàng ba chân, đồng xu lỗ vuông ngậm ở miệng, dây đỏ quanh cổ. Thư mục ai/kim_thiem/r5/<v>.

  inputs | final <v> | board
"""
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import pet_art as A
import stand3 as S
import stand5 as F
import v2

KEY = 'kim_thiem'
D = S.AI / KEY / 'r5'
SIDE = F.SIDE
TARGET = (80, 66)      # khung đứng cũ 76×62 (≈ Slime 76×64); thêm chút chỗ cho viền dày hơn
# vòng 2 (d, e, f; chủ game: "nét chưa đẹp"): prompt ưu tiên nét (bóng trơn không u, viền đều, vài nét trong rõ), hình
# to hơn chút, viền ngoài mỏng hơn màu nâu ấm (viền H trung bình của thân vàng ra nâu ô liu gần đen)
R2 = dict(target=(88, 72), ring=10, ring_col=(92, 44, 18), line_v=0.42, line_grow=5)
# vòng 2 hoàn thiện ở ẢNH TO rồi mới thu: viền ngoài = alpha nới `ring` điểm (mềm) màu nâu ấm, nét trong tối (V < line_v)
# nới `line_grow` để thu nhỏ không mất. Thử 12/12: pet_art.ink sau khi thu (cách Hồ ly) làm viền vàng loang lổ, gần đen.
VS = 'abcdef'

BASE = ('Kim Thiem, the lucky three-legged golden money toad of Asian legend, as a cute chibi pet: a big round plump '
        'toad body sitting low, a wide happy mouth, big round shiny eyes on top of the head, soft pink blush. In its '
        'mouth it holds ONE big round gold coin with a square hole in the middle (the coin hangs from the mouth, '
        'bitten at its top edge). ')
DESC = {
    # a: như bản cũ (dây đỏ + 3 xu nhỏ), chỉ vẽ sạch, sáng
    'a': BASE + ('Skin: ONE main colour, a warm bright GOLDEN YELLOW (clean gold, lighter lemon-gold on top, deeper '
                 'amber-gold at the bottom), cream-yellow belly, a few big soft round warts shown only as soft lighter '
                 'bumps (no dark dots). A simple red cord around the neck with three small round gold coins hanging on '
                 'it. Dark violet eyes.'),
    # b: bỏ 3 xu nhỏ trên dây (ở cỡ thật thành chấm), xu miệng to hơn
    'b': BASE + ('Skin: ONE main colour, a warm bright GOLDEN YELLOW (clean gold, lighter on top, deeper amber-gold at '
                 'the bottom), a big cream belly, smooth skin with only two or three big soft bumps on the back. A plain '
                 'smooth red cord around the neck, nothing hanging on it. The mouth coin is BIG and bright, about a '
                 'third of the body width. Dark violet eyes.'),
    # c: vàng cam ấm hơn, mắt to hơn, đường nét chắc như Chồn
    'c': BASE + ('Skin: ONE main colour, a rich warm ORANGE-GOLD (like polished gold with a warm orange shade at the '
                 'bottom), a light cream-yellow belly, smooth skin with two or three big soft bumps. A simple red cord '
                 'around the neck with ONE small gold coin hanging at the front. VERY big round shiny dark eyes like the '
                 'slime, thick dark-brown outline like the weasel.'),
}


def pose_in():
    """Khung đứng hiện tại (cũng là dáng chủ game đã duyệt), phóng to giữa khung 1024, chân cách đáy 12%."""
    fig = S.frame0(9312)
    k = min(SIDE * 0.8 / fig.width, SIDE * 0.66 / fig.height)
    fig = fig.convert('RGBa').resize((round(fig.width * k), round(fig.height * k)), Image.LANCZOS).convert('RGBA')
    o = Image.new('RGBA', (SIDE, SIDE), (255, 0, 255, 255))
    o.alpha_composite(fig, ((SIDE - fig.width) // 2, round(SIDE * 0.88) - fig.height))
    return o.convert('RGB')


def cmd_inputs():
    D.mkdir(parents=True, exist_ok=True)
    F.ref_sheet().save(D / 'ref.png')
    pose_in().save(D / 'in.png')
    for v, desc in DESC.items():
        (D / v / 'draw').mkdir(parents=True, exist_ok=True)
        (D / v / 'prompt.txt').write_text(F.PROMPT.format(desc=desc))
        for n in ('in.png', 'ref.png'):
            (D / v / 'draw' / n).write_bytes((D / n).read_bytes())
    print('ok', D)


def big_ring(fig, r, col):
    pad = Image.new('RGBA', (fig.width + 4 * r, fig.height + 4 * r), (0, 0, 0, 0))
    pad.alpha_composite(fig, (2 * r, 2 * r))
    a = pad.getchannel('A').point(lambda x: 255 if x >= 128 else 0)
    ring = Image.new('RGBA', pad.size, col + (0,))
    ring.putalpha(a.filter(ImageFilter.MaxFilter(2 * r + 1)).filter(ImageFilter.GaussianBlur(1.5)))
    ring.alpha_composite(pad)
    return ring


def big_lines(fig, thr, grow):
    dark = fig.convert('RGB').convert('L').point(lambda x: 255 if x < thr * 255 else 0)
    dark = ImageChops.multiply(dark, fig.getchannel('A').point(lambda x: 255 if x > 200 else 0))
    m = ImageChops.multiply(dark.filter(ImageFilter.MaxFilter(grow)).filter(ImageFilter.GaussianBlur(1)),
                            fig.getchannel('A'))
    out = Image.composite(fig.filter(ImageFilter.MinFilter(grow)), fig, m)
    out.putalpha(fig.getchannel('A'))
    return out


def cmd_final(v):
    w = D / v
    out = Image.open(w / 'draw' / 'out.png').convert('RGBA')
    part = A.P.key(out, edges_only=True)
    A.B.fill_holes(part, 60, 400)
    part.putalpha(part.getchannel('A').point(lambda x: 0 if x < 60 else x))
    part = A.main_part(part)
    fig = part.crop(v2.bbox(part, 128))
    A.spec(KEY)
    tw, th = TARGET
    if v >= 'd':
        fig = big_ring(big_lines(fig, R2['line_v'], R2['line_grow']), R2['ring'], R2['ring_col'])
        fig = fig.crop(v2.bbox(fig))
        tw, th = R2['target']
        k = min(tw / fig.width, th / fig.height)
        small = v2.down(fig, (round(fig.width * k), round(fig.height * k)))
        pad = Image.new('RGBA', (small.width + 4, small.height + 4), (0, 0, 0, 0))
        pad.alpha_composite(small, (2, 2))
        A.clean_edge(pad)
        pad.crop(v2.bbox(pad)).save(w / 'stand_1x.png')
        print(f'{v}: Codex {out.size}, hình {fig.size} -> {pad.crop(v2.bbox(pad)).size} (×{k:.3f}, viền + nét ở ảnh to)')
        return
    k = min(tw / fig.width, th / fig.height)
    small = v2.down(fig, (round(fig.width * k), round(fig.height * k)))
    pad = Image.new('RGBA', (small.width + 8, small.height + 8), (0, 0, 0, 0))
    pad.alpha_composite(small, (4, 4))
    inner, A.INK_INNER[0] = A.INK_INNER[0], False
    try:
        A.ink(pad)
    finally:
        A.INK_INNER[0] = inner
    A.clean_edge(pad)
    pad = pad.crop(v2.bbox(pad))
    pad.save(w / 'stand_1x.png')
    print(f'{v}: Codex {out.size}, hình {fig.size} -> {pad.size} (×{k:.3f})')


def cmd_board():
    """Cỡ thật trên ảnh điện thoại (1 điểm tấm = 1 điểm màn hình) + bảng ×3: Kim Thiềm cũ, Chồn, Slime, bản mới."""
    vs = [v for v in (sys.argv[2] if len(sys.argv) > 2 else VS) if (D / v / 'stand_1x.png').exists()]
    news = {v: Image.open(D / v / 'stand_1x.png').convert('RGBA') for v in vs}
    old, chon, slime = S.frame0(9312), S.frame0(9300), S.frame0(9302)
    bg = Image.open(S.SHOT).convert('RGBA')
    dr = ImageDraw.Draw(bg)
    S.place(bg, dr, chon, 900, False, 'Chon')
    S.place(bg, dr, old, 1040, False, 'Kim Thiem', 'now')
    x = 1450
    for v in vs:
        S.place(bg, dr, news[v], x, False, f'NEW {v.upper()}')
        x += 135 if len(vs) <= 3 else 100
    S.place(bg, dr, slime, x + 20, False, 'Slime')
    S.note(dr, f'Kim Thiem redraw - real phone size (1 sheet px = {S.PHONE:g} screen px)')
    bg.convert('RGB').save(D / 'board.png', dpi=(144, 144))

    row = [('Kim Thiem now', old), ('Chon', chon), ('Slime', slime)] + [(f'NEW {v.upper()}', news[v]) for v in vs]
    Z = 3
    cw = max(i.width for _, i in row) * Z + 24
    ch = max(i.height for _, i in row) * Z + 44
    z = Image.new('RGBA', (len(row) * cw, ch), (128, 128, 128, 255))
    zd = ImageDraw.Draw(z)
    for i, (t, im) in enumerate(row):
        z.alpha_composite(im.resize((im.width * Z, im.height * Z), Image.NEAREST), (i * cw + 12, ch - 6 - im.height * Z))
        S.label(zd, i * cw + cw // 2, 4, t)
    z.convert('RGB').save(D / 'zoom3.png', dpi=(144, 144))
    print('đã ghi', D / 'board.png', D / 'zoom3.png')


if __name__ == '__main__':
    {'inputs': lambda: cmd_inputs(), 'final': lambda: cmd_final(sys.argv[2]), 'board': lambda: cmd_board()}[sys.argv[1]]()
