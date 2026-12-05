"""Xem tấm quái như game vẽ: mỗi bước dán khung ở (dx, dy) trong hộp động tác (không cắt khi dx, dy âm), có khung hộp và vạch
đáy hộp (mặt đất của neo 36). So với quái khuôn cùng hàng. Ảnh động theo bảng nhịp 40 ms.
python3 preview.py <thư mục tấm mới> <tấm mới> <tấm khuôn> <thư mục ra>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw
sys.path.insert(0, str(Path(__file__).resolve().parent))
import mob_sheets as M

MARGIN = 110


def frame(im, fx, a, s):
    act = fx['acts'][a]
    c = Image.new('RGBA', (act['w'] + 2 * MARGIN, act['h'] + 2 * MARGIN), (0, 0, 0, 0))
    for fi, dx, dy in act['steps'][s]:
        x, y, w, h = fx['frames'][fi]
        c.alpha_composite(im.crop((x, y, x + w, y + h)), (dx + MARGIN, dy + MARGIN))
    return c


def board(sheets, walk):
    """sheets = [(ảnh, fx)]; mỗi hàng một tấm, mỗi cột một bước."""
    rows = []
    for im, fx in sheets:
        cells = []
        acts = fx['acts'][:1] if walk else fx['acts']
        for a, act in enumerate(acts):
            for s in range(len(act['steps'])):
                if walk and s >= 12:
                    break
                f = frame(im, fx, a, s)
                bg = Image.new('RGBA', f.size, (215, 215, 215, 255))
                d = ImageDraw.Draw(bg)
                d.rectangle((MARGIN, MARGIN, MARGIN + act['w'] - 1, MARGIN + act['h'] - 1), outline=(150, 150, 220, 255))
                d.line((0, MARGIN + act['h'] - 1, f.width, MARGIN + act['h'] - 1), fill=(220, 60, 60, 255))
                bg.alpha_composite(f)
                cells.append(bg)
        rows.append(cells)
    W = max(sum(c.width + 4 for c in r) for r in rows)
    H = sum(max(c.height for c in r) + 4 for r in rows)
    out = Image.new('RGBA', (W, H), (255, 255, 255, 255))
    y = 0
    for r in rows:
        x = 0
        for c in r:
            out.alpha_composite(c, (x, y))
            x += c.width + 4
        y += max(c.height for c in r) + 4
    return out


def gif(im, fx, a, path, loops=3):
    act = fx['acts'][a]
    ticks = act['ticks'] or [0]
    frames = []
    for t in ticks * loops:
        f = Image.new('RGBA', (act['w'] + 2 * MARGIN, act['h'] + 2 * MARGIN), (215, 215, 215, 255))
        if t >= 0:
            f.alpha_composite(frame(im, fx, a, t))
        frames.append(f.convert('P', palette=Image.ADAPTIVE))
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=40, loop=0, disposal=2)


def feet(ims, fxs, rows=60, cols=4):
    """Đáy mọi khung (rows hàng cuối, ×2, nền xám) cả tấm trận và tấm đi: soi vết bóng Codex sót (gạch xám, chấm tối), móng
    bị ăn, bóng lệch. Khung trận trước, khung đi sau."""
    tiles = []
    for im, fx in zip(ims, fxs):
        for x, y, w, h in fx['frames']:
            f = im.crop((x, y + max(0, h - rows), x + w, y + h))
            f = f.resize((f.width * 2, f.height * 2), Image.NEAREST)
            bg = Image.new('RGBA', f.size, (200, 200, 200, 255))
            bg.alpha_composite(f)
            tiles.append(bg)
    cw, ch = max(t.width for t in tiles) + 8, max(t.height for t in tiles) + 8
    out = Image.new('RGBA', (cw * cols, ch * ((len(tiles) + cols - 1) // cols)), (255, 255, 255, 255))
    for i, t in enumerate(tiles):
        out.paste(t, ((i % cols) * cw, (i // cols) * ch))
    return out


if __name__ == '__main__':
    d, n, base, out = Path(sys.argv[1]), int(sys.argv[2]), int(sys.argv[3]), Path(sys.argv[4])
    out.mkdir(parents=True, exist_ok=True)
    new = [M.parse(d / f'{n + 9}.fx.bytes'), M.parse(d / f'{n + 8}.fx.bytes')]
    nim = [Image.open(d / f'{n}.png').convert('RGBA'), Image.open(d / f'{n + 8}.png').convert('RGBA')]
    for walk in (0, 1):
        bim, bfx = M.load(base, bool(walk))
        board([(bim, bfx), (nim[walk], new[walk])], walk).save(out / ('board_walk.png' if walk else 'board_battle.png'))
    for a in range(len(new[0]['acts'])):
        gif(nim[0], new[0], a, out / f'battle_{a}.gif')
    gif(nim[1], new[1], 0, out / 'walk.gif', 1)
    feet(nim, new).save(out / 'feet.png')
