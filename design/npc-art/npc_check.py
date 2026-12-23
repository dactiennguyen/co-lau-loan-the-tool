"""Kiểm NPC mới cạnh NPC gốc (docs/remake/npc-art.md mục Kiểm).

  python3 npc_check.py board <khoá>      ai/<khoá>/check/board.png: khuôn | mới ở ×3 và ×1, chân dung khuôn | mới ×1 và ×2
                                         ai/<khoá>/check/idle.gif: thở (khung 0/1 theo bảng nhịp, 1 nhịp = 40 ms) khuôn | mới, ×2
  python3 npc_check.py contact           ai/contact_1x.png, ai/contact_3x.png: 8 NPC mới (đứng + chân dung) cạnh 3 NPC gốc
  python3 npc_check.py numbers           bảng số đo (viền, màu, dày nét, sạn, mật độ nét trong) mới cạnh khuôn và mẫu nét, ra
                                         ai/numbers.txt
  python3 npc_check.py lines             ai/lines_3x_m16.png, ai/lines_3x_m17.png: NPC gốc 110120, 110170, 110320 rồi 4 NPC mới
                                         mỗi map, ×3 (NEAREST), đứng trên, chân dung dưới: để xét nét"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import npc_art as N  # noqa: E402
from npcs import SPECS  # noqa: E402

BGC = (150, 172, 150, 255)
REFS = (110120, 110170, 110320)       # NPC gốc đặt cạnh trong ảnh tổng: lão nhân, tướng giáp, già làng


def new_sheet(key):
    s = N.spec(key)
    out = s['dir'] / 'out'
    im = Image.open(out / f"{s['n']}.png").convert('RGBA')
    fx = N.M.parse(out / f"{s['n'] + 9}.fx.bytes")
    por = out / f"{s['n'] + 1}.png"
    return s, im, fx, Image.open(por).convert('RGBA') if por.exists() else None


def placed(im, fx, i, pad=6):
    """Bước i trong hộp động tác như game đặt (neo trên-trái, dx, dy), chừa lề."""
    act = fx['acts'][0]
    f, dx, dy = N.frame(im, fx, i)
    W = max(act['w'], dx + f.width) - min(0, dx) + 2 * pad
    H = max(act['h'], dy + f.height) - min(0, dy) + 2 * pad
    c = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    c.alpha_composite(f, (dx - min(0, dx) + pad, dy - min(0, dy) + pad))
    return c


def on_bg(img, k=1, resample=Image.NEAREST):
    c = Image.new('RGBA', img.size, BGC)
    c.alpha_composite(img)
    return c.resize((img.width * k, img.height * k), resample) if k != 1 else c


def row(images, gap=16, bottom=True):
    W = sum(i.width for i in images) + gap * (len(images) - 1)
    H = max(i.height for i in images)
    out = Image.new('RGBA', (W, H), BGC)
    x = 0
    for i in images:
        out.alpha_composite(i, (x, H - i.height if bottom else 0))
        x += i.width + gap
    return out


def board(key):
    s, nim, nfx, npor = new_sheet(key)
    bim, bfx = N.load_npc(s['base'])
    b0, n0 = N.frame(bim, bfx, 0)[0], N.frame(nim, nfx, 0)[0]
    top = row([on_bg(b0, 3), on_bg(n0, 3), on_bg(b0), on_bg(n0)])
    parts = [on_bg(N.portrait_of(s['base']))]
    if npor:
        parts += [on_bg(npor), on_bg(npor, 2, Image.LANCZOS)]
    bot = row(parts)
    out = Image.new('RGBA', (max(top.width, bot.width), top.height + bot.height + 20), BGC)
    out.alpha_composite(top, (0, 0))
    out.alpha_composite(bot, (0, top.height + 20))
    d = s['dir'] / 'check'
    d.mkdir(exist_ok=True)
    out.save(d / 'board.png')
    # thở: khuôn | mới, cùng đáy
    ticks = nfx['acts'][0]['ticks']
    frames = []
    for t in ticks:
        a, b = placed(bim, bfx, t), placed(nim, nfx, t)
        H = max(a.height, b.height)
        c = Image.new('RGBA', (a.width + b.width + 20, H), BGC)
        c.alpha_composite(a, (0, H - a.height))
        c.alpha_composite(b, (a.width + 20, H - b.height))
        frames.append(c.resize((c.width * 2, c.height * 2), Image.NEAREST).convert('RGB'))
    frames[0].save(d / 'idle.gif', save_all=True, append_images=frames[1:], duration=40 * 1, loop=0)
    print(d / 'board.png', d / 'idle.gif')


def contact():
    cols = []
    for n in REFS:
        bim, bfx = N.load_npc(n)
        cols.append((str(n), N.frame(bim, bfx, 0)[0], N.portrait_of(n)))
    for key in SPECS:
        try:
            s, nim, nfx, npor = new_sheet(key)
        except FileNotFoundError:
            continue
        cols.append((f"{s['n']}", N.frame(nim, nfx, 0)[0], npor))
    for k, name in ((1, 'contact_1x.png'), (3, 'contact_3x.png')):
        st_h = max(c[1].height for c in cols) * k
        po_h = max((c[2].height for c in cols if c[2]), default=0) * k
        W = sum(max(c[1].width, c[2].width if c[2] else 0) * k + 12 * k for c in cols)
        out = Image.new('RGBA', (W, st_h + po_h + 30 * k), BGC)
        d = ImageDraw.Draw(out)
        x = 0
        for label, f, p in cols:
            w = max(f.width, p.width if p else 0) * k
            out.alpha_composite(f.resize((f.width * k, f.height * k), Image.NEAREST), (x + (w - f.width * k) // 2, st_h - f.height * k + 12 * k))
            if p:
                out.alpha_composite(p.resize((p.width * k, p.height * k), Image.NEAREST), (x + (w - p.width * k) // 2, st_h + 24 * k))
            d.text((x + 2, 2), label, fill=(0, 0, 0, 255))
            x += w + 12 * k
        out.save(HERE / 'ai' / name)
        print(HERE / 'ai' / name, out.size)


def numbers():
    lines = []
    for key in SPECS:
        try:
            s, nim, nfx, npor = new_sheet(key)
        except FileNotFoundError:
            continue
        bim, bfx = N.load_npc(s['base'])
        lines.append(f"== {s['name']} ({s['n']}; khuôn cỡ {s['base']}, mẫu nét {', '.join(map(str, s['refs']))})")
        b0, n0 = N.frame(bim, bfx, 0)[0], N.frame(nim, nfx, 0)[0]
        lines.append(N.stats_line(f"khuôn {s['base']}", b0))
        for r in s['refs']:
            rim, rfx = N.load_npc(r)
            rf = N.frame(rim, rfx, 0)[0]
            lines.append(N.stats_line(f"mẫu {r}", rf))
        lines.append(N.stats_line(f"MỚI {s['n']}", n0))
        lines.append(N.stats_line(f"khuôn cd {s['base'] + 1}", N.portrait_of(s['base'])))
        if npor:
            lines.append(N.stats_line(f"MỚI cd {s['n'] + 1}", npor))
    lines.append('Mật độ nét 39 NPC gốc (lines.py originals): ' + ' ; '.join(
        l for l in (HERE / 'ai' / 'lines_originals.txt').read_text().splitlines()[-4:]) if (HERE / 'ai' / 'lines_originals.txt').exists() else '')
    txt = '\n'.join(lines)
    (HERE / 'ai' / 'numbers.txt').write_text(txt + '\n')
    print(txt)


def lineboards():
    groups = {'m16': ('bach_van', 'mac_uy', 'han_quang', 'linh_thien_mon'), 'm17': ('gia_lang', 'a_suong', 'hac_son', 'tan_binh')}
    k = 3
    for g, keys in groups.items():
        cols = []
        for n in REFS:
            bim, bfx = N.load_npc(n)
            cols.append((f'gốc {n}', N.frame(bim, bfx, 0)[0], N.portrait_of(n)))
        for key in keys:
            try:
                s, nim, nfx, npor = new_sheet(key)
            except FileNotFoundError:
                continue
            cols.append((f"MỚI {s['n']}", N.frame(nim, nfx, 0)[0], npor))
        st_h = max(c[1].height for c in cols) * k
        po_h = max((c[2].height for c in cols if c[2]), default=0) * k
        W = sum(max(c[1].width, c[2].width if c[2] else 0) * k + 30 for c in cols)
        out = Image.new('RGBA', (W, st_h + po_h + 60), BGC)
        d = ImageDraw.Draw(out)
        x = 0
        for label, f, p in cols:
            w = max(f.width, p.width if p else 0) * k
            out.alpha_composite(f.resize((f.width * k, f.height * k), Image.NEAREST), (x + (w - f.width * k) // 2, st_h - f.height * k + 20))
            if p:
                out.alpha_composite(p.resize((p.width * k, p.height * k), Image.NEAREST), (x + (w - p.width * k) // 2, st_h + 50))
            d.text((x + 4, 4), label, fill=(0, 0, 0, 255))
            x += w + 30
        out.save(HERE / 'ai' / f'lines_3x_{g}.png')
        print(HERE / 'ai' / f'lines_3x_{g}.png', out.size)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'board':
        for k in sys.argv[2:] or list(SPECS):
            board(k)
    elif cmd == 'contact':
        contact()
    elif cmd == 'numbers':
        numbers()
    elif cmd == 'lines':
        lineboards()
    else:
        raise SystemExit(__doc__)
