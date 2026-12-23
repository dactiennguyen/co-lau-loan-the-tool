"""haft.py <món ...>: cán liền một cây và chỗ nắm tay của vũ khí 151 cán ngắn (docs/remake/gear-151-art.md).

Hình gốc chừa khe giữa cán và mẩu đuôi cho nắm tay, nhưng nắm tay thật nằm lệch khe 8-17 điểm về phía lưỡi. Với mỗi món:
- f0.png + off.txt: dựng lại từ master.png, khe lấp bằng cột màu của chính cán (nằm dưới khâu và mẩu đuôi), độ dài giữ nguyên;
- affine_fix.json: mỗi khung dời cho giữa cán (GRIP) trùng tâm nắm tay; "hand" = điểm đó trên khung 0, frames.py khoét tay ở đấy.
master.png không đổi vì icon.py vẽ từ nó. Chạy xong thì chạy frames.py của món."""
import json
import math
import os
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw

import compose as C
import grip

HERE = Path(__file__).resolve().parent
TPL = 89100
HAND0 = (167.5, 32)          # khe tay của khuôn trên khung 0
SMEAR, BACK = (3, 4), 10     # vung (liền vệt chém) và leo thang: giữ chỗ của khuôn
SWING = {3: (192, 163), 4: (197, 103)}      # khe tay của khuôn ở hai khung vung (khuôn không có affine cho chúng)

# Găng áo 151 lệch khỏi nắm tay trần của thân ở vài khung (đo trên 11 áo): khung -> dời (x, y) điểm ảnh tấm
NUDGE = {0: (4, 3), 1: (1, 3), 2: (1, 9), 5: (4, -2), 6: (4, 5), 7: (1, 3), 8: (2, 2), 9: (5, 0), 11: (4, 0), 12: (3, 1), 13: (4, 5), 15: (2, 3)}
# Đứng có cánh: găng Âu Cơ ngắn hơn các áo khác, bớt chừng này hàng ở đáy chỗ khoét cho cán liền ngay dưới nắm tay
SHORT = {7: 3}
# Giơ lên trước khi chém: găng mỗi áo một chỗ, nên chỉ khoét nơi quá nửa số áo có găng; sau găng là mặt và tóc, không có vạt áo
RAISED, RAISED_REACH = 2, 10
TOPS = (74400, 74700, 74800, 74900, 75000, 75200, 78400, 78700, 78800, 78900, 79000)

# món -> cột màu lấy ở bên trái và bên phải khe, đoạn lấp, giữa chỗ nắm (x trên master.png)
HAFT = {
    'phan_quan_but': dict(left=1105, right=1262, fill=(1130, 1262), grip=1160),
    'bao_lien_dang': dict(left=1015, right=1240, fill=(1050, 1230), grip=1108),
    'nhuyen_tien': dict(left=456, right=456, fill=(466, 492), grip=450),
    'kiem_rong': dict(left=950, right=950, fill=(985, 1040), grip=932),
}

HELD = (*HAFT, 'yen_nguyet')    # món có tay nằm trước cán (đại đao dựng cán bằng scripts/shaft.py)


def column(m, x, axis):
    """Khúc liền của cột x quanh trục cán, cả mép mềm -> (y đầu, ảnh 1 điểm ngang)."""
    a = m.getchannel('A').load()
    top = low = axis
    while a[x, top - 1]:
        top -= 1
    while a[x, low + 1]:
        low += 1
    return top, m.crop((x, top, x + 1, low + 1))


def joined(m, spec):
    """master có cán liền: khúc lấp nằm dưới hình gốc."""
    body = grip.mask(m.size, max(grip.pieces(m.getchannel('A').crop((spec['fill'][1] - 1, 0, m.width, m.height))), key=len))
    box = body.getbbox()
    axis = (box[1] + box[3]) // 2
    (y0, a), (y1, b) = column(m, spec['left'], axis), column(m, spec['right'], axis)
    out, (x0, x1) = Image.new('RGBA', m.size), spec['fill']
    for x in range(x0, x1):
        t = (x - x0) / (x1 - x0)
        h = round(a.height + (b.height - a.height) * t)
        strip = Image.blend(a.resize((1, h), Image.BILINEAR), b.resize((1, h), Image.BILINEAR), t)
        out.paste(strip, (x, round(y0 + (y1 - y0) * t)))
    out.alpha_composite(m)
    return out, (spec['grip'], (y0 + y0 + a.height - 1) / 2)


def fit_of(folder):
    """Phép đồng dạng master.png -> khung 0 của khuôn, như fit.py (neo ở khe tay)."""
    ns = {}
    exec((folder / 'scripts/fit.py').read_text().split('tien = Image.open')[0], ns)
    tip, gap = ns['anchors'](Image.open(folder / 'tien_f0.png'))
    tip2, gap2 = ns['anchors'](Image.open(folder / 'master.png'))
    vs, vb = (gap[0] - tip[0], gap[1] - tip[1]), (gap2[0] - tip2[0], gap2[1] - tip2[1])
    k, t = math.hypot(*vs) / math.hypot(*vb), math.atan2(vs[1], vs[0]) - math.atan2(vb[1], vb[0])
    a, d = k * math.cos(t), k * math.sin(t)
    return a, -d, gap[0] - a * gap2[0] + d * gap2[1], d, a, gap[1] - d * gap2[0] - a * gap2[1]


def at(A, p):
    return A[0] * p[0] + A[1] * p[1] + A[2], A[3] * p[0] + A[4] * p[1] + A[5]


def fist(frame, size, corner, near):
    """Bóng nắm tay để khoét cán, đặt trong khung ảnh có góc corner."""
    dx, dy = NUDGE.get(frame, (0, 0))
    out = ImageChops.offset(grip.fist_mask(TPL, frame, size, corner, near), dx, dy)
    out = ImageChops.multiply(out, ImageChops.offset(out, 0, -SHORT.get(frame, 0)))
    if frame != RAISED:
        return out
    action, step, x0, y0 = grip.first_step(TPL, frame)
    votes = Image.new('L', size)
    for n in TOPS:
        frames, acts, sheet, _ = C.meta(n)
        f, x, y = acts[action][min(step, len(acts[action]) - 1)]
        u, v, w, h = frames[f]
        glove = Image.new('L', size)
        glove.paste(sheet.crop((u, v, u + w, v + h)).getchannel('A').point(lambda p: 1 if p >= grip.SOLID else 0), (x - x0 - corner[0], y - y0 - corner[1]))
        votes = ImageChops.add(votes, glove)
    cx, cy = middle(out)
    disc = Image.new('L', size)
    ImageDraw.Draw(disc).ellipse((cx - RAISED_REACH, cy - RAISED_REACH, cx + RAISED_REACH, cy + RAISED_REACH), fill=255)
    return ImageChops.multiply(votes.point(lambda p: 255 if p * 2 > len(TOPS) else 0), disc)


def fist_of(key, frame, size, corner):
    """Bóng nắm tay của món ở khung này, cho gear_wfx bỏ quầng và ảnh hệ khỏi bàn tay; None nếu khung không thấy tay cầm."""
    note = HERE / 'ai' / key / 'affine_fix.json'
    if frame == BACK or key not in HELD:
        return None
    fix = json.loads(note.read_text())
    near = SWING.get(frame)
    if near is None:
        A = fix['affine'].get(str(frame)) or json.loads((HERE / 'ai/_wfx_src/wfx_89199.json').read_text())['subs'][frame]['affine']
        near = fix.get('near', {}).get(str(frame)) or at(A, fix.get('hand', HAND0))   # near: khung đã xoay (Đại Đao 7, 8, 9)
    return fist(frame, size, corner, near)


def middle(mask):
    points = grip.pieces(mask)[0]
    return tuple(sum(p[k] for p in points) / len(points) for k in (0, 1))


def fist_centre(frame, near):
    """Tâm nắm tay trong toạ độ khung khuôn."""
    pad = 60
    _, _, w, h = C.meta(TPL)[0][frame]
    x, y = middle(grip.fist_mask(TPL, frame, (w + 2 * pad, h + 2 * pad), (-pad, -pad), near))
    dx, dy = NUDGE.get(frame, (0, 0))
    return x - pad + dx, y - pad + dy


def make(key):
    folder, spec = HERE / 'ai' / key, HAFT[key]
    whole, held = joined(Image.open(folder / 'master.png').convert('RGBA'), spec)
    whole.save(folder / 'master_whole.png')
    subprocess.run([sys.executable, 'scripts/fit.py', 'whole'], check=True, cwd=folder, env={**os.environ, 'ANCHOR': 'master.png'})
    (folder / 'f0_whole.png').replace(folder / 'f0.png')
    (folder / 'off_whole.txt').replace(folder / 'off.txt')
    (folder / 'board.png').unlink()
    (folder / 'master_whole.png').unlink()
    hand, fixed = at(fit_of(folder), held), {}
    for i, sub in enumerate(json.loads((HERE / 'ai/_wfx_src/wfx_89199.json').read_text())['subs']):
        if i in SMEAR or i == BACK:
            continue
        A = sub['affine']
        fist, now = fist_centre(i, at(A, HAND0)), at(A, hand)
        dx, dy = fist[0] - now[0], fist[1] - now[1]
        fixed[i] = [A[0], A[1], round(A[2] + dx, 5), A[3], A[4], round(A[5] + dy, 5)]
        print(f'{key} khung {i}: dời ({dx:.1f}, {dy:.1f})')
    note = 'haft.py sinh ra: mỗi khung dời cho giữa cán trùng tâm nắm tay; hand = giữa cán trên khung 0. frames.py và gear_wfx cùng đọc.'
    (folder / 'affine_fix.json').write_text(json.dumps({'_': note, 'hand': [round(v, 2) for v in hand], 'affine': fixed},
                                                       ensure_ascii=False, indent=1) + '\n')


if __name__ == '__main__':
    for name in sys.argv[1:] or HAFT:
        make(name)
