"""Vẽ một quái mới từ đầu tới tấm, theo khuôn (docs/remake/mob-art.md mục 3; skill mob-art). Mỗi quái một thư mục ai/<khoá>,
khai báo trong ai/<bộ>.py (SPECS: n, base, name, desc, trail). Các bước:

  python3 mob_job.py stand <bộ> <khoá>      ai/<khoá>/stand_in.png + stand_lay.json + stand_prompt.txt  (dáng đứng khuôn ×3)
     -> codex: stand_in.png -> stand_out.png
  python3 mob_job.py standcut <bộ> <khoá>   stand.png (cắt + hậu kỳ như mọi khung) + in số đo
  python3 mob_job.py grids <bộ> <khoá>      battle_in/walk_in .png/.json + prompt_battle/prompt_walk.txt (ô 1 = stand.png)
     -> codex: battle_in.png -> codex_battle.png, walk_in.png -> codex_walk.png
  python3 mob_job.py build <bộ> <khoá> [n] [thư mục]   tấm trận + tấm đi bộ + .fx, bảng số đo (mặc định n của SPECS, ai/<khoá>/out)

Dáng cần vẽ lấy thẳng từ .fx của khuôn: mỗi khung khác nhau của động tác 1–4 là một ô; bước đứng sau bước 0 là `breathe`;
khung trùng (ngã = đau, ngã = đứng) dùng lại. Đi bộ: 8 dáng then chốt rải đều vòng của khuôn, bước i dùng dáng gần nhất trước nó."""
import importlib
import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402

WALK_KEYS = 8


def pad_for(base):
    """Lề ô lưới cho khuôn: khung khuôn thò ra ngoài hộp động tác bao nhiêu (cáo 100350: 50, gấu 100290: 100) + 16,
    ít nhất B.PAD. Lề thiếu thì Codex thấy khuôn bị cắt và vẽ quái mới bị cắt theo."""
    worst = 0
    for walk in (False, True):
        _, fx = M.load(base, walk)
        for a in fx['acts'][:5]:
            for st in a['steps']:
                for fi, dx, dy in st:
                    _, _, w, h = fx['frames'][fi]
                    worst = max(worst, -dx, -dy, dx + w - a['w'], dy + h - a['h'])
    return max(B.PAD, worst + 16)


def pose_pad(im, fx, a, s, pad):
    """Như mob_sheets.pose nhưng không kẹp dx, dy âm: ảnh cỡ hộp + 2·pad, gốc hộp ở (pad, pad)."""
    act = fx['acts'][a]
    c = Image.new('RGBA', (act['w'] + 2 * pad, act['h'] + 2 * pad), (0, 0, 0, 0))
    for fi, dx, dy in act['steps'][s]:
        x, y, w, h = fx['frames'][fi]
        c.alpha_composite(im.crop((x, y, x + w, y + h)), (dx + pad, dy + pad))
    return c


def box(img, pad):
    """Phần trong hộp của ảnh có lề pad (cho base_shadow)."""
    return img.crop((pad, pad, img.width - pad, img.height - pad))


def repad(img, old, new):
    out = Image.new('RGBA', (img.width + 2 * (new - old), img.height + 2 * (new - old)), (0, 0, 0, 0))
    out.alpha_composite(img, (new - old, new - old))
    return out


def spec(bundle, key):
    mod = importlib.import_module(f'ai.{bundle}')
    s = dict(mod.SPECS[key])
    s['dir'] = HERE / 'ai' / key
    s['dir'].mkdir(parents=True, exist_ok=True)
    return s


def battle_plan(base):
    """[(động tác, bước)] các ô cần vẽ (ô 0 = đứng bước 0) và bản đồ mọi bước -> ('cell', i) hay ('breathe', px)."""
    im, fx = M.load(base)
    acts = fx['acts'][:5]
    key = lambda a, s: tuple(p[0] for p in acts[a]['steps'][s])
    cells = [(0, 0)]
    seen = {key(0, 0): 0}
    steps = {}
    n0 = len(acts[0]['steps'])
    for s in range(n0):
        steps[(0, s)] = ('cell', 0) if s == 0 or key(0, s) == key(0, 0) else ('breathe', max(1, round(2 * s / max(1, n0 - 1))))
    stand_keys = {key(0, s): (0, s) for s in range(n0)}
    for a in range(1, len(acts)):
        for s in range(len(acts[a]['steps'])):
            k = key(a, s)
            if k in stand_keys:
                steps[(a, s)] = steps[stand_keys[k]]
                continue
            comp = [c for c in seen if len(c) > 1 and len(k) == 1 and k[0] in c]
            if comp:
                # khung đơn đã có trong một khung ghép (dơi 100230: lao tới = 4 bóng dơi 4,5,6,7 cạnh nhau, rồi 5, 6, 7 đứng
                # riêng): tách từ hình Codex vẽ của khung ghép, không cho Codex vẽ riêng (ô rộng 660 px chỉ có một con dơi
                # nhỏ: Codex bỏ trống cả 3 ô, hai lần chạy)
                steps[(a, s)] = ('sub', (seen[comp[0]], k[0], a, s))
                continue
            if k not in seen:
                seen[k] = len(cells)
                cells.append((a, s))
            steps[(a, s)] = ('cell', seen[k])
    return cells, steps


def walk_plan(base):
    _, wfx = M.load(base, walk=True)
    n = len(wfx['acts'][0]['steps'])
    keys = sorted({round(i * n / WALK_KEYS) % n for i in range(WALK_KEYS)})
    # mỗi bước dùng key liền trước hay liền sau, cái nào bóng hình (alpha trong hộp động tác) giống bước đó của khuôn hơn.
    # Trước 06/12 luôn lấy key liền trước: Đào Tiên nhảy (100050) lên đỉnh muộn 2 bước so với khuôn
    import preview as PV
    wim = M.load(base, walk=True)[0]
    sil = [PV.frame(wim, wfx, 0, i).getchannel('A').point(lambda v: 255 if v > 128 else 0) for i in range(n)]
    def diff(i, k):
        from PIL import ImageChops
        return sum(ImageChops.difference(sil[i], sil[k]).histogram()[255:])
    use = []
    for i in range(n):
        prev = max(j for j, k in enumerate(keys) if k <= i)
        nxt = (prev + 1) % len(keys)
        if use and use[-1] == nxt:                  # đã sang key sau thì không quay lại (Thiên Đăng 2, 1, 2 giật)
            use.append(nxt)
        else:
            use.append(prev if i == keys[prev] or diff(i, keys[prev]) <= diff(i, keys[nxt]) else nxt)
    return keys, use


def place(stand, target):
    """Hình đứng (cỡ hộp trận + lề) đặt vào ô cỡ `target` (cỡ hộp đi bộ + lề): đáy và tâm ngang theo hình khuôn trong ô."""
    fig = stand.crop(stand.getbbox())
    bb = target.getbbox()
    out = Image.new('RGBA', target.size, (0, 0, 0, 0))
    out.alpha_composite(fig, ((bb[0] + bb[2]) // 2 - fig.width // 2, bb[3] - fig.height))
    return out


ACTION_TEXT = {
    1: 'attack',
    2: 'dash forward to the left, body leaning forward, eyes WIDE OPEN and fierce (not closed, not "><": only the hurt '
       'pose has closed eyes), the shadow stays on the ground below',
    3: 'hurt: flinches backward with a comic pain face, eyes squeezed shut as "><" shapes, mouth open, a small sweat drop',
    4: 'knocked out: dizzy, eyes as spirals or "x x", slumping',
}


def battle_text(base, cells, trail):
    _, fx = M.load(base)
    out = []
    for i, (a, s) in enumerate(cells):
        if i == 0:
            out.append(f'{i + 1}. Finished character, standing (keep exactly).')
            continue
        if a == 1:
            n = len(fx['acts'][1]['steps'])
            last = s == n - 1
            t = (f'attack step {s + 1} of {n}' + (': the strike itself; where the placeholder has a slash or effect trail, draw '
                 f'the same size and shape of trail in {trail}, fading to transparent at its tail' if last else
                 ': wind-up, the weapon or claws raised ready to strike, determined face'))
        else:
            t = ACTION_TEXT[a]
        k = len(fx['acts'][a]['steps'][s])
        if k > 1:                                   # khung ghép (dơi 100230): mỗi bóng sau này được tách thành một khung
            t += (f'. The placeholder shows {k} copies side by side (an afterimage trail): draw {k} complete copies of the '
                  'character in exactly those places, the same size as the placeholders, each with its own shadow')
        out.append(f'{i + 1}. {t[0].upper() + t[1:]}. Copy the placeholder pose exactly.')
    return out


def prompt(s, kind, lines=None):
    head = (HERE / 'prompts' / 'common.txt').read_text().format(name=s['prompt_name'], desc=s['desc'])
    if kind == 'stand':
        return (HERE / 'prompts' / 'stand.txt').read_text().format(name=s['prompt_name'], desc=s['desc'])
    body = '\n'.join(lines)
    if kind == 'walk':
        body += ('\nCells 2 onward are frames of one walk cycle to the left: copy each placeholder\'s leg (and wing or tail) '
                 'position exactly; the head, body markings, clothes and weapon look identical from frame to frame, only '
                 'moving up and down slightly with the step.')
    return head + '\n\nTHE CELLS, left to right, top to bottom:\n' + body + '\nAny cell after these: plain magenta, empty.\n'


def cmd_stand(s):
    im, fx = M.load(s['base'])
    pad = pad_for(s['base'])
    g, lay = B.grid([pose_pad(im, fx, 0, 0, pad)], 1, scale=3, padded=True, pad=pad)
    g.save(s['dir'] / 'stand_in.png')
    json.dump(lay, open(s['dir'] / 'stand_lay.json', 'w'))
    (s['dir'] / 'stand_prompt.txt').write_text(prompt(s, 'stand'))


def tone_of(s):
    f = s['dir'] / 'tone.json'
    return tuple(json.load(open(f))) if f.exists() else (1.0, 1.0)


def cmd_standcut(s):
    """Cắt dáng đứng; nếu thân lệch khoảng đích thì tính một đường cong màu (tone.json), dùng y cho mọi khung sau."""
    im, fx = M.load(s['base'])
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    pad = lay.get('pad', B.PAD)
    args = (s['dir'] / 'stand_out.png', lay, [box(pose_pad(im, fx, 0, 0, pad), pad)])
    st = B.cut(*args)[0]
    tone = B.adjust_for(B.measure_img(st.crop(st.getbbox())))
    if tuple(tone) != (1.0, 1.0):
        st = B.cut(*args, tone=tone)[0]
        s2 = B.measure_img(st.crop(st.getbbox()))['fill_s']
        if s2 > B.SOFT_S + 0.02:            # nét tối giữ S (adjust) nên lần đầu còn dư: nhân thêm một lần
            tone = [round(tone[0] * B.SOFT_S / s2, 3)] + list(tone[1:])
            st = B.cut(*args, tone=tone)[0]
    json.dump(tone, open(s['dir'] / 'tone.json', 'w'))
    st = repad(st, pad, pad_for(s['base']))
    st.save(s['dir'] / 'stand.png')
    print('tone', tone)
    B.report([(s['key'], st.crop(st.getbbox()))])


def cmd_grids(s):
    im, fx = M.load(s['base'])
    pad = pad_for(s['base'])
    stand = Image.open(s['dir'] / 'stand.png')
    assert stand.width == fx['acts'][0]['w'] + 2 * pad, 'stand.png có lề cũ: chạy lại standcut'
    cells, _ = battle_plan(s['base'])
    imgs = [stand] + [pose_pad(im, fx, a, st, pad) for a, st in cells[1:]]
    g, lay = B.grid(imgs, 3, padded=True, pad=pad)
    if not 0.6 < g.width / g.height < 2.2:
        # ô quá rộng (dơi 100230: khung lao tới ghép 4 bóng, hộp 660 px) -> lưới 3,4:1; Codex chỉ vẽ khổ gần 3:2 nên cắt mất
        # hàng cuối (Thiên Đăng: 3 ô trống cả hai lượt). Chọn số cột cho tỉ lệ gần 1,5 nhất.
        g, lay = min((B.grid(imgs, c, padded=True, pad=pad) for c in range(1, 5)),
                     key=lambda gl: abs(gl[0].width / gl[0].height - 1.5))
    g.save(s['dir'] / 'battle_in.png')
    json.dump(lay, open(s['dir'] / 'battle_lay.json', 'w'))
    (s['dir'] / 'prompt_battle.txt').write_text(prompt(s, 'battle', battle_text(s['base'], cells, s['trail'])))
    wim, wfx = M.load(s['base'], walk=True)
    keys, _ = walk_plan(s['base'])
    wposes = [pose_pad(wim, wfx, 0, k, pad) for k in keys]
    imgs = [place(stand, wposes[0])] + wposes
    g, lay = B.grid(imgs, 3, padded=True, pad=pad)
    g.save(s['dir'] / 'walk_in.png')
    json.dump(lay, open(s['dir'] / 'walk_lay.json', 'w'))
    lines = ['1. Finished character, standing (keep exactly).'] + [f'{i + 2}. Walk frame {i + 1}.' for i in range(len(keys))]
    (s['dir'] / 'prompt_walk.txt').write_text(prompt(s, 'walk', lines))


def tone_to_stand(s, png, lay, base0, walk_bases=None):
    """Đường cong màu cho một lưới: đo ô 0 (dáng đứng Codex vẽ lại) chưa chỉnh, kéo về số đo của stand.png đã duyệt. Mỗi
    lượt Codex sáng tối khác nhau một chút; so với cùng một dáng đứng thì tấm trận và tấm đi bộ cùng màu."""
    import math
    st = Image.open(s['dir'] / 'stand.png')
    ref = B.measure_img(st.crop(st.getbbox()))
    if walk_bases:
        # lưới đi bộ: ô 0 là dáng đứng Codex giữ nguyên, các ô đi vẽ lại sáng hơn (Thiên Đăng: thân V 0,85 so 0,80) -> đo trung
        # vị các ô đi; lưới trận vẫn đo ô 0 (ô chém có vệt trắng, ô lao có vệt mờ làm lệch số đo)
        import statistics
        ms = [B.measure_img(c.crop(c.getbbox())) for c in B.cut(png, lay, walk_bases)[1:]]
        r = dict(fill_s=statistics.median(m['fill_s'] for m in ms), fill_v=statistics.median(m['fill_v'] for m in ms))
    else:
        one = dict(lay, cells=lay['cells'][:1])
        c0 = B.cut(png, one, [base0])[0]
        r = B.measure_img(c0.crop(c0.getbbox()))
    sm, g = round(ref['fill_s'] / r['fill_s'], 3), round(math.log(ref['fill_v']) / math.log(r['fill_v']), 3)
    vm = 1.0
    if g > 1.0:
        # cần tối đi: nhân vùng sáng (adjust v_mul) thay vì gamma; gamma 2,16 (Hồ Tiên: dáng đứng đã hạ sáng 0,84, Codex vẽ lại
        # sáng như cũ) làm màu trung V 0,5 -> 0,22: kiếm ngọc thành đen, Đào Tiên đi bộ gamma 1,99 viền/lá tối sì
        g, vm = 1.0, round(ref['fill_v'] / r['fill_v'], 3)
    tj = s['dir'] / 'tone.json'
    keep = tj.exists() and len(json.load(open(tj))) == 4                # dáng đứng giữ viền (keep_edge) thì lưới cũng giữ
    return (sm, g, vm, 1) if keep else (sm, g, vm) if vm != 1.0 else (sm, g)


def base_colours(base):
    im, fx = M.load(base)
    p = M.pose(im, fx, 0, 0)
    return B.measure_img(p.crop(p.getbbox()))['colours']


def codex_img(s, which, lay):
    """ảnh Codex của lưới `which` (battle/walk); nếu Codex đổi tỉ lệ khung thì nắn lại (B.fix_aspect) vào codex_<which>_nan.png."""
    p = s['dir'] / f'codex_{which}.png'
    fixed = B.fix_aspect(p, s['dir'] / f'{which}_in.png', lay)
    if fixed is None:
        return p
    q = s['dir'] / f'codex_{which}_nan.png'
    fixed.save(q)
    return q


def sub_frame(fx, cells, cut, v, pad):
    """Một bóng (khung fi) của khung ghép đã cắt, đặt vào hộp của bước (a, s). Dải cột lấy từ giữa tâm bóng trước tới giữa
    tâm bóng sau (Codex vẽ to hơn khuôn: cắt đúng bề rộng khung khuôn thì xén cánh), gồm cả bóng đổ của nó."""
    ci, fi, a, s = v
    ca, cs = cells[ci]
    parts = fx['acts'][ca]['steps'][cs]
    cx = [pdx + fx['frames'][pf][2] / 2 for pf, pdx, _ in parts]
    k = next(n for n, p in enumerate(parts) if p[0] == fi)
    _, cdx, cdy = parts[k]
    src = cut[ci]
    lo = 0 if k == 0 else round((cx[k - 1] + cx[k]) / 2) + pad
    hi = src.width if k == len(parts) - 1 else round((cx[k] + cx[k + 1]) / 2) + pad
    strip = src.crop((lo, 0, hi, src.height))
    _, dx, dy = next(p for p in fx['acts'][a]['steps'][s] if p[0] == fi)
    act = fx['acts'][a]
    out = Image.new('RGBA', (act['w'] + 2 * pad, act['h'] + 2 * pad), (0, 0, 0, 0))
    out.paste(strip, (lo + dx - cdx, dy - cdy), strip)
    return out


def step_parts(fx, cells, v):
    """Khung (khóa trong `frames`) mà một bước dùng: khung ghép -> mỗi bóng một khung riêng như tấm gốc (một khung 625 px
    rộng hơn tấm 512 px nên bị cắt mất bóng cuối)."""
    if v[0] == 'cell':
        a, s = cells[v[1]]
        parts = fx['acts'][a]['steps'][s]
        if len(parts) > 1:
            return [('sub', (v[1], p[0], a, s)) for p in parts]
    return [v]


def cmd_build(s, n, out):
    out.mkdir(parents=True, exist_ok=True)
    import copy
    im, fx = M.load(s['base'])
    cells, steps = battle_plan(s['base'])
    lay = json.load(open(s['dir'] / 'battle_lay.json'))
    pad = lay.get('pad', B.PAD)
    base_imgs = [box(pose_pad(im, fx, a, st, pad), pad) for a, st in cells]
    cb = codex_img(s, 'battle', lay)
    btone = tone_to_stand(s, cb, lay, base_imgs[0])
    cut = B.cut(cb, lay, base_imgs, tone=btone, ground_up=s.get('ground_up', 10), ground_thick=s.get('ground_thick', 6))
    frames, index = [], {}
    bkeys = {p for v in steps.values() for p in step_parts(fx, cells, v)}
    for k, v in sorted(bkeys, key=str):
        if k == 'sub':
            img = sub_frame(fx, cells, cut, v, pad)
        else:
            img = cut[v] if k == 'cell' else B.breathe(cut[0], v)
        index[(k, v)] = len(frames)
        frames.append(B.trim(img, pad))
    # vùng tối quá gốc (> 0.17) -> một hệ số nâng chung cho cả tấm trận và tấm đi bộ (tính ở dưới, áp trước khi xếp)

    wim, wfx = M.load(s['base'], walk=True)
    keys, use = walk_plan(s['base'])
    wlay = json.load(open(s['dir'] / 'walk_lay.json'))
    wpad = wlay.get('pad', B.PAD)
    wbase = [box(pose_pad(wim, wfx, 0, k, wpad), wpad) for k in [keys[0]] + keys]
    cw = codex_img(s, 'walk', wlay)
    wtone = tone_to_stand(s, cw, wlay, wbase[0], wbase)
    wcut = B.cut(cw, wlay, wbase, tone=wtone, ground_up=s.get('ground_up', 10), ground_thick=s.get('ground_thick', 6))[1:len(keys) + 1]
    wt = [B.trim(f, wpad) for f in wcut]
    B.fit_sheet([f[0] for f in frames], 'trận')        # lệch nhẹ khoảng quái gốc -> một hệ số cho cả tấm
    B.fit_sheet([t[0] for t in wt], 'đi')
    gone = [B.despeck(f[0]) for f in frames + wt]
    if any(gone):
        print('xóa chấm tối lẻ:', gone)
    worst = max(B.measure_img(f[0])['dark'] for f in frames + wt)
    k = 0.0
    while worst > 0.17 and k < 0.8:
        k += 0.2
        worst = max(B.measure_img(B.lift_darks(f[0].copy(), k))['dark'] for f in frames + wt)
    if k:
        print('nâng vùng tối k =', round(k, 1))
        for f in frames + wt:
            B.lift_darks(f[0], k)
    sheet, boxes = B.pack([f[0] for f in frames])
    nfx = copy.deepcopy(fx)
    nfx.update(sheet=n, w=sheet.width, h=sheet.height, frames=boxes)
    for a, act in enumerate(nfx['acts'][:5]):
        act['steps'] = [[(index[p], *frames[index[p]][1:]) for p in step_parts(fx, cells, steps[(a, st)])]
                        for st in range(len(act['steps']))]
    nfx['acts'] = nfx['acts'][:5]
    sheet.save(out / f'{n}.png')
    (out / f'{n + 9}.fx.bytes').write_bytes(B.write_fx(nfx))
    wsheet, wboxes = B.pack([t[0] for t in wt], 1024)
    nw = copy.deepcopy(wfx)
    nw.update(sheet=n + 8, w=wsheet.width, h=wsheet.height, frames=wboxes)
    for act in nw['acts']:
        act['steps'] = [[(use[i], *wt[use[i]][1:])] for i in range(len(act['steps']))]
    wsheet.save(out / f'{n + 8}.png')
    (out / f'{n + 8}.fx.bytes').write_bytes(B.write_fx(nw))
    print('màu so dáng đứng: trận', btone, 'đi', wtone)
    bad = B.report([(f'trận {k}{v}', f[0]) for (k, v), f in zip(sorted(bkeys, key=str), frames)]
                   + [(f'đi {i}', t[0]) for i, t in enumerate(wt)], int(base_colours(s['base']) * 1.1))
    print(s['key'], 'khung lệch:', bad)


if __name__ == '__main__':
    cmd, bundle, key = sys.argv[1:4]
    s = spec(bundle, key)
    s['key'] = key
    if cmd == 'stand':
        cmd_stand(s)
    elif cmd == 'standcut':
        cmd_standcut(s)
    elif cmd == 'grids':
        cmd_grids(s)
    elif cmd == 'build':
        n = int(sys.argv[4]) if len(sys.argv) > 4 else s['n']
        cmd_build(s, n, Path(sys.argv[5]) if len(sys.argv) > 5 else s['dir'] / 'out')
    else:
        print(__doc__)
