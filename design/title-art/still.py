"""still.py: the master emblems with their words, at S times the sheet size, and the choice boards in out/."""
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps
from cut import H, art, fit, objects
from letters import S, line
W, HT = 300, 180


def put(pic, part, cx, y, anchor='top'):
    """Centre x and top (or bottom / middle) y in sheet pixels."""
    y = y * S - (part.height if anchor == 'bottom' else part.height / 2 if anchor == 'middle' else 0)
    layer = Image.new('RGBA', pic.size)
    layer.paste(part, (round(cx * S - part.width / 2), round(y)))
    pic.alpha_composite(layer)


def words(pic, text, height, colour, cx, foot, width=None):
    """A line whose letters stand on y = foot."""
    p, m = line(text, height, colour, width)
    box = line('H', height, colour)[1].getbbox()
    put(pic, p, cx, foot - box[3] / S)


def chua_te(job, wide=126):
    fire, head = objects(art(job))
    pic = Image.new('RGBA', (W * S, HT * S))
    f = fit(fire, height=66, scale=S)
    put(pic, f, 60, 120, 'bottom')
    put(pic, ImageOps.mirror(f), 240, 120, 'bottom')
    h = fit(head, width=wide, scale=S)
    put(pic, h, 150, 94, 'bottom')
    words(pic, 'CHÚA TỂ', 21, 'tim', 150, 111)
    words(pic, 'LUYỆN NGỤC', 33, 'lua', 150, 163)
    return pic


def chien_than(job, tall=100):
    spear, shield = objects(art(job))
    pic = Image.new('RGBA', (W * S, HT * S))
    s = fit(spear, height=132, scale=S)
    for side in (1, -1):
        r = s.rotate(-52 * side, Image.BICUBIC, expand=True)
        put(pic, r, 150 + 34 * side, 58, 'middle')
    put(pic, fit(shield, height=tall, scale=S), 150, 2)
    words(pic, 'CHIẾN THẦN', 32, 'vang', 150, 137)
    words(pic, 'BẤT BẠI', 21, 'bacxanh', 150, 167)
    return pic


ALL = [('1A', chua_te, 'chua_te_a'), ('1B', chua_te, 'chua_te_b', 140), ('1C', chua_te, 'chua_te_c', 118),
       ('2A', chien_than, 'chien_than_a'), ('2B', chien_than, 'chien_than_b'), ('2C', chien_than, 'chien_than_c')]


def phone(pics):
    """Every title over the same character of a phone screenshot, at the size the phone shows it (0.91 of the sheet)."""
    shot = Image.open(H.parents[1] / 'captures/arena-2026-12-05/p79.png').convert('RGBA')
    old = shot.crop((1085, 205, 1455, 700))
    clean = shot.copy()                                      # the place of the original title, filled with the scenery next to it
    patch = shot.crop((820, 205, 1120, 388))
    mask = Image.new('L', patch.size, 0)
    ImageDraw.Draw(mask).rectangle((14, 0, 285, 175), fill=255)
    clean.paste(patch, (1120, 205), mask.filter(ImageFilter.GaussianBlur(5)))
    empty = clean.crop((1085, 205, 1455, 700))
    empty.convert('RGB').save(H / 'out/_scene.png')          # for page.py
    cells = [('Gốc', old)]
    for n, p in pics.items():
        c = empty.copy()
        t = p.resize((round(W * .91), round(HT * .91)), Image.LANCZOS)
        box = t.getchannel('A').point(lambda v: 255 * (v > 40)).getbbox()
        c.alpha_composite(t, (182 - t.width // 2, 182 - box[3]))
        cells.append((n, c))
    out = Image.new('RGB', (4 * 380 - 10, 2 * 545), (30, 34, 40))
    d = ImageDraw.Draw(out)
    for i, (n, c) in enumerate([cells[0], *cells[1:4], cells[0], *cells[4:]]):
        x, y = (i % 4) * 380, (i // 4) * 545
        out.paste(c.convert('RGB'), (x, y + 44))
        d.text((x + 8, y + 4), n, font=font(34), fill='white')
    return out


def font(size):
    return ImageFont.truetype(str(H.parents[1] / 'games/Assets/GameAssets/fonts/ttf/barmene_bold.ttf'), size)


if __name__ == '__main__':
    (H / 'out').mkdir(exist_ok=True)
    pics = {n: f(*a) for n, f, *a in ALL}
    board = Image.new('RGBA', (1860, 900), (84, 104, 88, 255))
    d = ImageDraw.Draw(board)
    for i, (n, p) in enumerate(pics.items()):
        small = p.resize((W, HT), Image.LANCZOS)
        small.save(H / f'out/still_{n}.png')
        big = p.resize((W * 2, HT * 2), Image.LANCZOS)
        x, y = 10 + (i % 3) * 620, 60 + (i // 3) * 440
        board.alpha_composite(big, (x, y))
        d.text((x + 10, y - 44), n, font=font(40), fill='white')
    phone(pics).save(H / 'out/board_phone.png', dpi=(144, 144))
    board.convert('RGB').save(H / 'out/board_big.png', dpi=(144, 144))
