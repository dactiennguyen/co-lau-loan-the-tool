"""arena_still.py OUT.png: the arena titles standing still (emblems of arena3.py), two designs per rank, big and over a character at phone size,
next to an original and an approved title."""
import sys
from PIL import Image, ImageDraw
from cut import H, art, fit, objects
from letters import S, line
from refs import frames
from still import font, put
W, HT, CX = 300, 222, 150
SMALL, BIG = 152, 205                                         # feet of the two lines


def arch(n):
    """Letters of a small line on an arch: the outer ones lean out and sit lower; a short line bends less, or the line below hides its feet."""
    turn, drop = (7, .28) if n > 7 else (5, .1)
    return [(-u * turn, -drop * u * u) for u in (2 * i / (n - 1) - 1 for i in range(n))]


def tumble(n):
    """Letters of a big line, each turned a little the other way than its neighbour."""
    turns = ((4, 0), (-3, .05), (3, 0), (-3, .04), (3, .01), (-3, .04), (-4, 0))
    return [*turns[:n - 1], (-4, 0)]


def words(pic, text, height, colour, foot, dance):
    p, _ = line(text, height, colour, dance=dance(len(text.replace(' ', ''))))
    put(pic, p, CX, foot - line('H', height, colour)[1].getbbox()[3] / S)


def whole(job):
    """The emblem as one picture, whatever pieces it falls into on the magenta."""
    parts = objects(art(job), 300, places=True)
    out = Image.new('RGBA', (max(x + p.width for x, _, p in parts), max(y + p.height for _, y, p in parts)))
    for x, y, p in parts:
        out.alpha_composite(p, (x, y))
    return out.crop(out.getbbox())


def title(job, small, c1, big, c2, size, foot=136, h=36):
    """Emblem `size` high standing on y = foot, the lines over its foot."""
    pic = Image.new('RGBA', (W * S, HT * S))
    put(pic, fit(whole(job), height=size, scale=S), CX, foot, 'bottom')
    words(pic, small, 20, c1, SMALL if len(small) > 8 else SMALL - 4, arch)
    words(pic, big, h, c2, BIG, tumble)
    return pic


DT = 'ĐẤU TRƯỜNG'
RANKS = (('Hạng 1', DT, 'do', 'VÔ SONG', 'vang'), ('Hạng 2', DT, 'xanh', 'Á QUÂN', 'bacxanh'),
         ('Hạng 3', DT, 'ngoc', 'QUÝ QUÂN', 'dong'), ('Hạng 4–10', 'DŨNG SĨ', 'camvang', 'LÔI ĐÀI', 'lua'))
SETS = [('Mẫu A: võ sĩ thượng đài', 'vs', ((126, 140),) * 4),
        ('Mẫu B: võ đài', 'dai', ((124, 140), (126, 140), (120, 140), (120, 138)))]


def build():
    return [(name, [(r[0], title(f'{kind}_{i + 1}', *r[1:], *size, h=34 if i == 2 else 36)) for i, (r, size) in enumerate(zip(RANKS, sizes))]) for name, kind, sizes in SETS]


def board(sets):
    """Each set: big on a plain ground, below it over a character at the size the phone shows (0.91 of the sheet)."""
    scene = Image.open(H / 'out/_scene.png').convert('RGBA')
    cw = 460
    out = Image.new('RGBA', (5 * cw, 2 * 960), (84, 104, 88, 255))
    d = ImageDraw.Draw(out)
    for r, (name, row) in enumerate(sets):
        y = r * 960
        d.rectangle((0, y, out.width, y + 54), fill=(40, 52, 44))
        d.text((16, y + 6), name, font=font(36), fill=(255, 225, 90))
        old = (9291,) if r == 0 else (9406, H / 'out/sheet')
        row = [*row, ('Để so: ' + ('gốc' if r == 0 else 'đã duyệt'), frames(*old)[0][0])]
        for c, (rank, p) in enumerate(row):
            k = 1 if c == 4 else S
            x = c * cw
            d.text((x + cw // 2, y + 84), rank, font=font(30), fill='white', anchor='mm')
            big = p.resize((round(p.width / k * 1.5), round(p.height / k * 1.5)), Image.LANCZOS)
            out.alpha_composite(big, (x + (cw - big.width) // 2, y + 436 - big.height))
            s = scene.copy()
            t = p.resize((round(p.width / k * .91), round(p.height / k * .91)), Image.LANCZOS)
            box = t.getchannel('A').point(lambda v: 255 * (v > 40)).getbbox()
            t = t.crop((0, max(0, box[3] - 182), t.width, box[3]))
            s.alpha_composite(t, (182 - t.width // 2, 182 - t.height))
            out.paste(s.convert('RGB'), (x + (cw - s.width) // 2, y + 444))
    return out.convert('RGB')


if __name__ == '__main__':
    board(build()).save(sys.argv[1], dpi=(144, 144))
