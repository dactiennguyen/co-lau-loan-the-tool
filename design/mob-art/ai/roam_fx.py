"""Ô hiệu ứng (động tác 5–7) cho boss lang thang (18/12): Codex vẽ lại hiệu ứng của khuôn theo vũ khí của con mới.

  python3 ai/roam_fx.py prep <khoá>     ai/<khoá>/g_fx_{a,b}/in.png + prompt.txt (ô 1 = dáng đứng để lấy màu, ô sau = hiệu ứng khuôn)
  python3 ai/roam_fx.py cut <khoá> <png> ai/<khoá>/fx/<i>.png (cỡ tấm, nền trong) + fx_board.png
  python3 ai/roam_fx.py apply <khoá> [thư mục out]   chép thêm các ô vào tấm trận + động tác 5–7 vào .fx (chạy SAU mỗi build)

Khuôn: Hổ Tinh 100180 động tác 5 = khung 5 (vệt) → 6 (xoáy), 6 = khung 7 (nổ đỏ); 100220 động tác 5 = khung 6 (gai) → 7 → 8
(trăng khuyết), 6 = khung 4 (vòng nổ, cũng là bước 3 của đòn vung -> dùng lại khung vòng nước đã có của Hà Bá).
Game làm lại vẽ động tác 5 bay từ quái tới người chơi, 6 nổ ở người chơi (khác game gốc, 18/12).
"""
import copy
import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402

CELL, K = 420, 3            # ô vuông 420 px ảnh vào; hiệu ứng phóng ×3
FX = {
    'chan_tinh': dict(base=100180, frames=[5, 6, 7], text=[
        'Cell 2: the start of the axe swing: three thin curved speed streaks in BRONZE-GOLD and cream white, tapered at both ends, '
        'same shape and direction as the placeholder.',
        'Cell 3: a big flying crescent AXE-WIND slash: a thick curved bronze-orange arc with a sharp cream-white leading edge and '
        '2–3 thin speed streaks around it, same size and direction as the placeholder (it flies toward the player on the left).',
        'Cell 4: the impact burst when the axe hits: a spiky burst ring in red-orange with a dark red-brown outline and a few cream '
        'yellow rays, hollow centre, same size as the placeholder.']),
    'ha_ba': dict(base=100220, frames=[6, 7, 8], text=[
        'Cell 2: three small curved WATER spikes in a vertical column: white cores, light cyan-blue bodies, dark teal outline, '
        'a few small separate water drops, same shape and place as the placeholder.',
        'Cell 3: a flying crescent WATER WAVE blade standing upright: bright white foam on the outer edge, turquoise-blue body, '
        '2–3 sharp little wave crests on the inner side, dark teal outline, same size and direction as the placeholder.',
        'Cell 4: the same water crescent one moment later (same size and direction), with the foam and highlights moved slightly '
        'so it reads as moving.']),
    # M33 Vạn Độc Trạch: hai khuôn có đòn ném. Cá sấu hệ Thủy thay cầu lửa 100100 bằng cầu nước độc; quái bùn thay
    # vệt vàng + sét 100470 bằng cục bùn bay + bùn bắn tung.
    'ngac_dam': dict(base=100100, frames=[5, 6, 7, 8], text=[
        'Cell 2: a flying ball of POISON SWAMP WATER flying to the LEFT: a round head of murky teal-green water with a white foam '
        'rim on its left side and a tapered tail of 3–4 water streaks trailing to the right, dark teal outline; keep the flat '
        'dark shadow ellipse under it exactly where the placeholder has it.',
        'Cell 3: the same water ball one moment later (same size, direction and shadow), streaks moved slightly.',
        'Cell 4: the splash when it hits: a ring of 10–14 separate teal-green water drops and small curved splash crescents '
        'flying outward around an empty centre, a small white-teal splat in the middle, dark teal outline.',
        'Cell 5: the splash one moment later: the drops smaller and spread wider in a bigger ring, same style.']),
    'ne_thuy_quai': dict(base=100470, frames=[6, 7], text=[
        'Cell 2: a flying MUD BLOB flying to the LEFT: a round head of wet brown mud (light tan top, mid brown, dark brown shade) '
        'with a tapered tail of 3–4 mud streaks and two small mud drops trailing to the right, dark brown outline.',
        'Cell 3: the mud SPLASH when it hits, filling the placeholder area: a burst of 8–12 separate brown mud splats and drops '
        'flying outward and downward, a few thick mud drips, one or two small green reed bits, dark brown outline; no lightning.']),
    # M34 Bích Hải Đảo: Bạch Tuộc Mực cùng khuôn ném 100470, phun cục mực xanh than.
    'bach_tuoc': dict(base=100470, frames=[6, 7], text=[
        'Cell 2: a flying INK BLOB flying to the LEFT: a round head of thick dark NAVY ink (navy #2F3E66 body, darker #1F2944 '
        'shade, one small slate-blue patch on top, matte, no shine) with a tapered tail of 3–4 ink streaks and two small ink '
        'drops trailing to the right, dark navy outline.',
        'Cell 3: the ink SPLASH when it hits, filling the placeholder area: a burst of 8–12 separate navy ink splats and drops '
        'flying outward and downward, a few thick ink drips, dark navy outline; no lightning, nothing purple.']),
}


def neutral(img):
    """Hiệu ứng khuôn tím/vàng trên magenta khó đọc: làm thành hình xám đặc (giữ sáng tối) để Codex chỉ lấy dáng."""
    out = Image.new('RGBA', img.size, (0, 0, 0, 0))
    src, dst = img.load(), out.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = src[x, y]
            if a > 40:
                v = int(60 + 0.6 * (r + g + b) / 3)
                dst[x, y] = (v, v, v, 255)
    return out


def layout(k):
    s = FX[k]
    im, fx = M.load(s['base'])
    stand = Image.open(HERE / k / 'stand.png')
    stand = stand.crop(stand.getbbox())
    f = min((CELL - 40) / stand.width, (CELL - 40) / stand.height)
    imgs, ks = [stand.resize((round(stand.width * f), round(stand.height * f)), Image.LANCZOS)], [f]
    for fi in s['frames']:
        x, y, w, h = fx['frames'][fi]
        k = min(K, (CELL - 30) / w, (CELL - 30) / h)          # xoáy Hổ Tinh 160 px: ×3 tràn ô
        imgs.append(neutral(im.crop((x, y, x + w, y + h))).resize((round(w * k), round(h * k)), Image.LANCZOS))
        ks.append(k)
    cols, gap = 2, 30
    rows = (len(imgs) + cols - 1) // cols                    # 4 khung hiệu ứng (cá sấu 100100) -> lưới 2×3
    W, H = cols * CELL + (cols + 1) * gap, rows * CELL + (rows + 1) * gap
    g = Image.new('RGBA', (W, H), B.MAGENTA)
    boxes = []
    for i, c in enumerate(imgs):
        cx, cy = gap + (i % cols) * (CELL + gap), gap + (i // cols) * (CELL + gap)
        ox, oy = cx + (CELL - c.width) // 2, cy + (CELL - c.height) // 2
        g.alpha_composite(c, (ox, oy))
        boxes.append(dict(cell=(cx, cy, CELL, CELL), box=(ox, oy, c.width, c.height), k=ks[i]))
    return g, dict(size=(W, H), cells=boxes)


def cmd_prep(k):
    g, lay = layout(k)
    s = FX[k]
    head = (HERE / k / 'g_fx_prompt_head.txt')
    text = ('Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in '
            'the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas, the '
            'flat magenta #FF00FF background and the grid of square cells: every drawing stays inside its own cell at the same place and size, '
            'magenta between the cells.\n\n'
            'in.png is a sheet of battle EFFECTS for a 2D chibi fantasy mobile game (original hand-drawn Flash look). The TOP-LEFT '
            'cell is the finished monster (keep it exactly; it is only the colour reference: its weapon colours are the effect '
            'colours). Every OTHER cell is a grey placeholder SHAPE of an old effect: redraw each one as a finished, coloured '
            'effect with the same silhouette, size, position and direction:\n' + '\n'.join(s['text']) + '\n\n'
            'STYLE: clean Flash vector effect art like the original game: smooth tapered shapes, a bold clean outline in a dark '
            'shade of the effect colour (never black), smooth 2–3 tone fills, one crisp white highlight edge. Fully opaque '
            'shapes on the flat magenta (no glow halo, no soft fade into the background, no blur, no grain, no smoke, no '
            'sparkles that are not in the placeholder). NO character, NO weapon, NO text in the effect cells.\n')
    if head.exists():
        text = head.read_text() + '\n' + text
    for r in 'ab':
        d = HERE / k / f'g_fx_{r}'
        d.mkdir(exist_ok=True)
        g.convert('RGB').save(d / 'in.png')
        (d / 'prompt.txt').write_text(text)
    json.dump(lay, open(HERE / k / 'fx_lay.json', 'w'))
    print(k, 'g_fx_a/b in.png', g.size)


def unkey(img):
    """magenta -> trong suốt, mép pha magenta lấy lại màu (như cắt lưới)."""
    img = img.convert('RGBA')
    p = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, _ = p[x, y]
            m = min(r, b) - g                       # độ "magenta"
            if m > 150 and r > 180 and b > 180:
                p[x, y] = (0, 0, 0, 0)
            elif m > 40 and r > 120 and b > 120:
                t = (m - 40) / 110                  # tỉ lệ magenta pha vào
                a = max(0.0, 1 - t)
                if a < 0.08:
                    p[x, y] = (0, 0, 0, 0)
                    continue
                un = lambda c, bg: max(0, min(255, round((c - bg * (1 - a)) / a)))
                p[x, y] = (un(r, 255), un(g, 0), un(b, 255), round(255 * a))
    return img


def cmd_cut(k, png):
    lay = json.load(open(HERE / k / 'fx_lay.json'))
    out = Image.open(png).convert('RGB')
    f = out.width / lay['size'][0]
    d = HERE / k / 'fx'
    d.mkdir(exist_ok=True)
    tiles = []
    for i, c in enumerate(lay['cells'][1:]):
        cx, cy, cw, ch = c['cell']
        ox, oy, _, _ = c['box']
        crop = out.crop(tuple(round(v * f) for v in (cx + 6, cy + 6, cx + cw - 6, cy + ch - 6)))
        sc = c['k']
        crop = unkey(crop).resize((round((cw - 12) / sc), round((ch - 12) / sc)), Image.LANCZOS)
        bb = crop.getchannel('A').point(lambda v: 255 if v > 24 else 0).getbbox()
        fr = crop.crop(bb)
        # chỗ khung khuôn trong ô (đơn vị tấm): (ox - cx - 6) / k
        off = (bb[0] - (ox - cx - 6) / sc, bb[1] - (oy - cy - 6) / sc)
        fr.save(d / f'{i}.png')
        json.dump(dict(off=off), open(d / f'{i}.json', 'w'))
        tiles.append(fr)
    W = sum(t.width for t in tiles) + 20 * (len(tiles) + 1)
    H = max(t.height for t in tiles) + 40
    board = Image.new('RGBA', (W, H), (60, 90, 60, 255))
    x = 20
    for t in tiles:
        board.alpha_composite(t, (x, 20))
        x += t.width + 20
    board = board.resize((W * 3, H * 3), Image.NEAREST)
    board.save(HERE / k / 'fx_board.png')
    print(k, [t.size for t in tiles], '->', d)


def cmd_apply(k, out, n=None):
    s = FX[k]
    if n is None:
        sys.path.insert(0, str(HERE))
        from roam import SPECS
        n = SPECS[k]['n']
    _, bfx = M.load(s['base'])
    sheet = Image.open(out / f'{n}.png')
    nfx = M.parse(out / f'{n + 9}.fx.bytes')
    assert len(nfx['acts']) == 5, 'tấm đã có động tác 5–7: build lại trước'
    frames = [sheet.crop((x, y, x + w, y + h)) for x, y, w, h in nfx['frames']]
    new = {}
    for i, fi in enumerate(s['frames']):
        img = Image.open(HERE / k / 'fx' / f'{i}.png')
        off = json.load(open(HERE / k / 'fx' / f'{i}.json'))['off']
        new[fi] = (len(frames), off)
        frames.append(img)
    packed, boxes = B.pack(frames)
    nfx.update(w=packed.width, h=packed.height, frames=boxes)
    for a in bfx['acts'][5:]:
        a = copy.deepcopy(a)
        steps = []
        for st in a['steps']:
            parts = []
            for fi, dx, dy in st:
                if fi in new:
                    j, (ox, oy) = new[fi]
                    parts.append((j, round(dx + ox), round(dy + oy)))
                else:   # khung thân/vòng nổ của đòn vung dùng lại (100220 động tác 6 = khung 4 = bước 3 của động tác 1)
                    src = next((bs, ns) for bs, ns in zip(bfx['acts'][1]['steps'], nfx['acts'][1]['steps'])
                               if bs[0][0] == fi)
                    (_, bdx, bdy), (nj, ndx, ndy) = src[0][0], src[1][0]
                    parts.append((nj, dx + ndx - bdx, dy + ndy - bdy))
            steps.append(parts)
        a['steps'] = steps
        nfx['acts'].append(a)
    # Đòn ném (FighterMotion.Throw) nổ động tác 6 ở người chơi; bước vung chỉ có khung nổ (100220: động tác 1 bước 3 = vòng
    # bọt, không thân) làm quái biến mất và vòng bọt hiện hai lần. Bước đó lấy lại thân của bước trước.
    burst = {fi for st in nfx['acts'][6]['steps'] for fi, _, _ in st}
    sw = nfx['acts'][1]['steps']
    for i in range(1, len(sw)):
        if sw[i] and all(fi in burst for fi, _, _ in sw[i]):
            sw[i] = list(sw[i - 1])
            print(k, 'động tác 1 bước', i, 'chỉ có khung nổ: dùng thân bước', i - 1)
    packed.save(out / f'{n}.png')
    (out / f'{n + 9}.fx.bytes').write_bytes(B.write_fx(nfx))
    print(k, 'thêm động tác', [a['id'] for a in nfx['acts'][5:]], 'tấm', packed.size)


if __name__ == '__main__':
    cmd, key = sys.argv[1:3]
    if cmd == 'prep':
        cmd_prep(key)
    elif cmd == 'cut':
        cmd_cut(key, sys.argv[3])
    elif cmd == 'apply':
        cmd_apply(key, Path(sys.argv[3]) if len(sys.argv) > 3 else HERE / key / 'out',
                  int(sys.argv[4]) if len(sys.argv) > 4 else None)
