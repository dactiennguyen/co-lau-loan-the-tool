#!/usr/bin/env python3
"""Hồ ly 9319 bản chủ game duyệt 12/12 tối: vòng 5 B (cáo cam 3 đuôi, trăng vàng), ai/ho_ly/r5/b/ (draw/out.png lớn +
stand_1x.png). Bộ động tác đủ như vòng 3 (newpet.py: cùng lưới, khung, nhịp, .pet), NHƯNG giữ cách tô đã duyệt: chuyển
mềm, bóng, má hồng — KHÔNG v3.cel / MEDIANCUT / to_palette. Màu từng khung chỉ chỉnh nhẹ theo dáng đứng (v3.match_bands:
hệ số S, V từng dải sắc, giữ chuyển màu).

Dùng lại newpet.py, chỉ đổi: thư mục (ai/ho_ly/r5/anim, r5/out, r5/icon), mô tả thú, prompt lưới (chuyển mềm thay cel),
ô 1 lấy draw/out.png (ảnh Codex lớn), bước hoàn thiện khung (không ép bảng màu), bảng cỡ thật ghi ai/stand3/r5/.

  grids | run <N>[:lần] … | build | board | icon_in | icon_run <lần>… | icon_cut <lần>…
"""
import json
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

from PIL import Image, ImageChops, ImageFilter

import newpet as N
import pet_art as A
import pet_icon as PI
import v2
import v3
import motions as M

KEY = 'ho_ly'
AI = N.AI
BASE = AI / KEY / 'r5'
VDIR = BASE / 'b'
WORK = BASE / 'anim'
OUT = BASE / 'out'
ICON = BASE / 'icon'

N.PETS[KEY] = dict(
    id=9319, v='r5/b', name='Ho Ly, the little orange fox spirit with three tails',
    parts=('the big head with the tall pointed ears and their cream inner ears, the cream muzzle and fluffy cream chest '
           'ruff, the small gold crescent-moon mark on the forehead, the big amber eyes, the pink blush, all THREE big '
           'fluffy orange tails with their cream tips, the orange body and the four short legs'),
    tail='the three tails', tails_are='the three tails are',
    tail_zone=(-0.06, -0.12, 0.6, 0.8), t2_zone=(-0.06, -0.3, 0.6, 0.62),
    attack=('a round ball of bright orange-gold fox-fire (a soft flame shape with a light yellow centre) shooting out in '
            'front of it to the right, about as big as its head, with two small sparkles'),
    food='a small round pink peach with a green leaf')
N.PICK.pop(KEY, None)

# lưới đủ lớn (bài học vòng 5): đòn đánh bớt lề phải (lưới cũ phủ cả khung, S 1,55), treo tách lưới riêng (S 1,96)
_frames_of = N.frames_of


def frames_of(p):
    fr = _frames_of(p)
    fr['a2'] = (fr['a2'][0], fr['a2'][1], dict(room=(0.1, 0.35, 0.15, 0.05)))
    fr['a3'] = (fr['a3'][0], fr['a3'][1], dict(room=(0.1, 0.4, 0.2, 0.05)))
    # đuôi: t1 bỏ mẩu đuôi Codex vẽ thừa dưới đuôi (ô thấp như t2); t3 đuôi hạ xuống thò khỏi ô cũ, bị xén phẳng -> ô rộng
    fr['t1'] = (fr['t1'][0], fr['t1'][1], dict(lock=('stand', (-0.06, -0.3, 0.6, 1.05)), thin=True))
    fr['t2'] = (fr['t2'][0], fr['t2'][1], dict(lock=('stand', (-0.06, -0.3, 0.6, 1.05)), thin=True))
    fr['t3'] = (fr['t3'][0], fr['t3'][1], dict(lock=('stand', (-0.35, -0.12, 0.6, 1.0))))
    return fr


N.frames_of = frames_of
N.GROUPS[4] = ['rise', 'warn']
N.GROUPS.append(['hang'])

N.PROMPT = N.PROMPT.replace(
    'the same colours, the same flat cel shading (two or three flat tones per area with crisp boundaries, one small '
    'white highlight), the same dark coloured outline.',
    'the same colours, the same SMOOTH SOFT GRADIENT shading (darker below, lighter on top, softly blended, never flat '
    'cel bands), the same glossy white highlights, the same pink blush, the same thick smooth dark-brown outline.')
N.PROMPT = N.PROMPT.replace('No grain, no noise, no blur, no airbrush, no soft glow, no specks.',
                            'Smooth soft gradients exactly like the original; no grain, no noise, no blur, no specks.')
N.PROMPT = N.PROMPT.replace('Effects named in a line (hearts, tears, sparkles, stars, sweat drop, steam puffs, food, fire, '
                            'light) are clean, crisp, flat shapes with a thin outline.',
                            'Effects named in a line (hearts, tears, sparkles, stars, sweat drop, steam puffs, food, fire, '
                            'light) are clean, crisp shapes with a thin outline, drawn in the same soft style.')
assert 'SMOOTH SOFT GRADIENT' in N.PROMPT and 'exactly like the original' in N.PROMPT


class Pet(N.Pet):
    def __init__(self, key):
        super().__init__(key)
        self.work = WORK
        self.work.mkdir(parents=True, exist_ok=True)
        self.out = OUT

    def reference(self, rgn, S, cw, ch):
        """Ô 1: ảnh Codex lớn đã duyệt (draw/out.png), thu về khớp bbox dáng đứng."""
        m = Image.open(VDIR / 'draw' / 'out.png').convert('RGBA')
        part = A.main_part(A.P.key(m, edges_only=True))
        fig = part.crop(v2.bbox(part, 128))
        x0, y0, x1, y1 = self.sbb
        big = v2.down(fig, (round((x1 - x0) * S), round((y1 - y0) * S)))
        cell = Image.new('RGBA', (cw, ch), (0, 0, 0, 0))
        cell.alpha_composite(big, (round((x0 - rgn[0]) * S), round((y0 - rgn[1]) * S)))
        return cell


def finish(p, k, img, pal, built):
    """Như newpet.finish, bỏ ép bảng màu: viền ngoài + sạch mép (v3.finish), màu chỉnh nhẹ theo dáng đứng."""
    log = []
    v3.finish(p.spec, img)
    log.append(v3.match_bands(img, p.stand))
    opt = p.fr[k][2]
    if opt.get('lock'):
        base_k, frac = opt['lock']
        base = p.stand if base_k == 'stand' else built[base_k]
        b = v2.bbox(base, 128)
        w, h = b[2] - b[0], b[3] - b[1]
        zone = (round(b[0] + frac[0] * w), round(b[1] + frac[1] * h), round(b[0] + frac[2] * w), round(b[1] + frac[3] * h))
        img, off = M.lock_onto(base, img, zone)
        log.append(f'khoá theo {base_k}, dời {off}')
        if opt.get('thin'):
            log.append(f'bỏ mẩu mảnh {drop_thin(img, base, zone)} điểm')
    elif opt.get('top'):
        dy = v2.bbox(p.draft(k), 128)[1] - v2.bbox(img, 128)[1]
        img = A.shift(img, 0, dy)
        log.append(f'đỉnh như chỗ giữ ({dy:+d})')
    else:
        dy = p.sbb[3] - opt.get('air', 0) - M.body_bottom(img)
        img = A.shift(img, 0, dy)
        log.append(f'đáy về đất{" - " + str(opt["air"]) if opt.get("air") else ""} ({dy:+d})')
    if k == 'stun':
        img = redraw_ring(img)
        log.append('vẽ lại vòng choáng')
    return img, '; '.join(log)


def redraw_ring(img):
    """Vòng choáng Codex vẽ mảnh màu kem; qua tách nền + viền ngoài nó thành vòng xỉn tối. Xoá vòng (mọi mảnh ngoài thân
    trừ sao vàng, giọt mồ hôi và viền sát chúng) rồi vẽ lại một vòng elip vàng kem có viền nâu, nằm sau đầu và sao."""
    from PIL import ImageDraw
    px = img.load()
    W, H = img.size
    seen, comps = set(), []
    for y in range(H):
        for x in range(W):
            if px[x, y][3] > 20 and (x, y) not in seen:
                st, pts = [(x, y)], []
                seen.add((x, y))
                while st:
                    a, b = st.pop()
                    pts.append((a, b))
                    for q in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1), (a + 1, b + 1), (a - 1, b - 1),
                              (a + 1, b - 1), (a - 1, b + 1)):
                        if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and px[q][3] > 20:
                            seen.add(q)
                            st.append(q)
                comps.append(pts)
    comps.sort(key=len, reverse=True)
    cand = set()
    for pts in comps[1:]:
        for x, y in pts:
            r, g, b, a = px[x, y]
            if (r > 200 and g > 170 and b < 110 and a > 200) or (b > r + 30 and b > 120):
                cand.add((x, y))
    keep, done = set(), set()  # chỉ cụm sao/giọt đủ to; mẩu vàng lẻ của vòng cũ bỏ
    for p0 in cand:
        if p0 in done:
            continue
        st, grp = [p0], []
        done.add(p0)
        while st:
            a, b = st.pop()
            grp.append((a, b))
            for q in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
                if q in cand and q not in done:
                    done.add(q)
                    st.append(q)
        if len(grp) >= 15:
            keep.update(grp)
    grow = set()
    for x, y in keep:
        for dx in range(-3, 4):
            for dy in range(-3, 4):
                grow.add((x + dx, y + dy))
    gone = [(x, y) for pts in comps[1:] for x, y in pts if (x, y) not in grow]
    if not gone:
        return img
    for x, y in gone:
        px[x, y] = (0, 0, 0, 0)
    xs, ys = [p[0] for p in gone], [p[1] for p in gone]
    box = (min(xs) + 2, min(ys) + 2, max(xs) - 2, max(ys) - 2)
    ring = Image.new('RGBA', img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(ring)
    d.ellipse(box, outline=(110, 58, 24, 255), width=5)
    d.ellipse((box[0] + 1, box[1] + 1, box[2] - 1, box[3] - 1), outline=(250, 226, 150, 255), width=3)
    ring.alpha_composite(img)
    return ring


def drop_thin(img, base, zone):
    """Mẩu mảnh (< 5 px) Codex vẽ thừa dưới đuôi khi đuôi vẫy: trong nửa dưới ô khoá, điểm không thuộc dáng đứng và mất
    khi mở ảnh (MinFilter 5 rồi MaxFilter 5) thì xoá. Viền của dáng đứng không đụng tới."""
    a = img.getchannel('A').point(lambda v: 255 if v > 60 else 0)
    opened = a.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))
    sa = base.getchannel('A').point(lambda v: 255 if v > 60 else 0).filter(ImageFilter.MaxFilter(3))
    x0, y0, x1, y1 = zone
    ym = y0 + (y1 - y0) // 2
    pa, po, ps = img.load(), opened.load(), sa.load()
    n = 0
    for y in range(max(0, ym), min(img.height, y1 + 6)):
        for x in range(max(0, x0 - 6), min(img.width, x1)):
            if pa[x, y][3] and not po[x, y] and not ps[x, y]:
                pa[x, y] = (0, 0, 0, 0)
                n += 1
    return n


N.Pet = Pet
N.finish = finish
N.master_palette = lambda p: None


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


def cmd_board():
    """newpet.cmd_board ghi ai/stand3/anim_board_ho_ly.png (bảng vòng 3): giữ bản cũ, bản mới chuyển vào ai/stand3/r5/."""
    old = AI / 'stand3' / f'anim_board_{KEY}.png'
    keep = AI / 'stand3' / f'.anim_board_{KEY}_r3_keep.png'
    shutil.copy2(old, keep)
    try:
        N.cmd_board([KEY])
        (AI / 'stand3' / 'r5').mkdir(exist_ok=True)
        shutil.move(old, AI / 'stand3' / 'r5' / f'anim_board_{KEY}.png')
    finally:
        shutil.move(keep, old)
    print('đã ghi', AI / 'stand3' / 'r5' / f'anim_board_{KEY}.png')


def cmd_icon_in():
    ICON.mkdir(parents=True, exist_ok=True)
    bg = Image.open(PI.D / 'frame_empty.png').convert('RGBA')
    c, _ = PI.content(239, bg)
    c.resize((192, 192), Image.LANCZOS).save(ICON / 'icon_in.png')
    ref = Image.open(VDIR / 'draw' / 'out.png').convert('RGB')
    part = A.P.key(ref.convert('RGBA'), edges_only=True)
    bb = v2.bbox(part, 128)
    ref = ref.crop((max(0, bb[0] - 40), max(0, bb[1] - 40), min(ref.width, bb[2] + 40), min(ref.height, bb[3] + 40)))
    k = 640 / max(ref.size)
    ref.resize((round(ref.width * k), round(ref.height * k)), Image.LANCZOS).save(ICON / 'ref.png')
    pr = (N.HERE / 'prompts' / 'icon.txt').read_text()
    fill = dict(name='Ho Ly', base_name='Chon nho (the little weasel)',
                base_view='the sleepy head and front body facing right, cut by the bottom and left edges',
                new_view='the head and front body facing right, cut by the bottom and left edges',
                short=('a chibi orange fox spirit: tall pointed ears with cream insides, cream muzzle and fluffy chest '
                       'ruff, a small gold crescent-moon mark on the forehead, big amber eyes, pink blush, three fluffy '
                       'orange tails with cream tips'),
                extra=('- smooth soft gradient shading with glossy highlights and a thick smooth dark-brown outline, '
                       'exactly like ref.png; never flat cel bands;\n'))
    for f, v in fill.items():
        pr = pr.replace('{' + f + '}', v)
    (ICON / 'prompt.txt').write_text(pr)
    print(ICON)


def run_icon(t):
    run = ICON / f'run_{t}'
    run.mkdir(exist_ok=True)
    for f in ('icon_in.png', 'ref.png'):
        Image.open(ICON / f).save(run / f)
    if not (run / 'out.png').exists():
        with open(ICON / 'prompt.txt') as fh:
            subprocess.run(['codex', 'exec', '--skip-git-repo-check', '-s', 'workspace-write', '-C', '.', '-i',
                            'icon_in.png', '-i', 'ref.png', '-'], cwd=run, stdin=fh, capture_output=True)
    return t, (run / 'out.png').exists()


def cmd_icon_cut(runs):
    """Như newpet.cmd_icon_cut nhưng không làm phẳng (smooth_flat) để giữ chuyển mềm."""
    from PIL import ImageDraw
    bg = Image.open(PI.D / 'frame_empty.png').convert('RGBA')
    clip = Image.open(PI.D / 'clip.png').convert('L')
    oc, om = PI.content(239, bg)
    oc.putalpha(om)
    tiles = [('i239 goc', Image.open(PI.ITEMS / 'i239.png').convert('RGBA'))]
    print(PI.HEAD)
    print(PI.row('goc i239', PI.stats(oc, clip)))
    for run in runs:
        out = Image.open(ICON / f'run_{run}' / 'out.png').convert('RGBA')
        keyed = A.P.key(out, edges_only=True)
        A.B.fill_holes(keyed, 40, 400)
        small = v2.down(keyed, (96, 96))
        a = small.getchannel('A').filter(ImageFilter.GaussianBlur(0.5))
        a = a.point(lambda v: 0 if v < 40 else 255 if v > 220 else round((v - 40) * 255 / 180))
        small.putalpha(a)
        PI.solid_colour(small)
        old = A.INK_PX
        A.INK_PX = PI.ICON_INK_PX
        inner, A.INK_INNER[0] = A.INK_INNER[0], False
        try:
            A.ink(small)
        finally:
            A.INK_PX = old
            A.INK_INNER[0] = inner
        small.putalpha(ImageChops.multiply(small.getchannel('A'), clip))
        ic = bg.copy()
        ic.alpha_composite(small)
        ic.save(ICON / f'icon_{run}.png')
        print(PI.row(f'lan {run}', PI.stats(small, clip)))
        tiles.append((f'lan {run}', ic))
    c = Image.new('RGBA', (len(tiles) * 300, 320), (255, 255, 255, 255))
    dr = ImageDraw.Draw(c)
    for i, (label, t) in enumerate(tiles):
        c.alpha_composite(t.resize((288, 288), Image.NEAREST), (i * 300, 26))
        dr.text((i * 300 + 4, 4), label, fill=(0, 0, 0, 255), font=PI.FONT)
    c.save(ICON / 'icons_3x.png')
    c1 = Image.new('RGBA', (len(tiles) * 110, 110), (60, 60, 60, 255))
    for i, (_, t) in enumerate(tiles):
        c1.alpha_composite(t, (i * 110 + 7, 7))
    c1.save(ICON / 'icons_1x.png', dpi=(144, 144))
    print(ICON / 'icons_3x.png')


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'grids':
        N.cmd_grids(KEY)
    elif cmd == 'run':
        with ThreadPoolExecutor(3) as ex:
            for j, ok in ex.map(run_job, sys.argv[2:]):
                print(j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)
    elif cmd == 'build':
        N.cmd_build(KEY)
    elif cmd == 'board':
        cmd_board()
    elif cmd == 'icon_in':
        cmd_icon_in()
    elif cmd == 'icon_run':
        with ThreadPoolExecutor(3) as ex:
            for j, ok in ex.map(run_icon, sys.argv[2:]):
                print('icon', j, 'có ảnh' if ok else 'KHÔNG CÓ ẢNH', flush=True)
    elif cmd == 'icon_cut':
        cmd_icon_cut(sys.argv[2:])
