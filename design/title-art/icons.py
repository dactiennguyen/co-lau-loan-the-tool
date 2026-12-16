"""icons.py: the bag icons of the sixteen titles, 96 x 96, laid out as the originals (i246-i269, i332-i335): purple card, a small emblem,
two words in one colour below. Emblems are cut from art/, the layout is that of design/icon-art/title.py, the letters those of the title.

python3.13 icons.py      -> out/icon/<sheet id>.png, out/icon/board.png (next to four originals)
"""
import sys
from pathlib import Path
from PIL import Image, ImageOps
from refs import original
from cut import art, objects
from tone import tone

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'icon-art'))
import letters  # noqa: E402
import title  # noqa: E402


def word(text, width, height, colour):
    """One word at most `width` x `height` icon pixels with its outline, 8 times the size: what title.line gives, in the letters of the
    title itself (the hook of Ơ and Ư is drawn apart, title.line loses it between two letters)."""
    p, _ = letters.line(text, 40, colour, outline=5.4, fat=.028)
    p = p.crop(p.getchannel('A').point(lambda v: 255 * (v > 20)).getbbox())
    k = min(height * 8 / p.height, width * 8 / p.width)
    wide = min(width * 8, round(p.width * k * 1.15))         # short words are set wide, as in the originals
    return p.resize((wide, round(p.height * k)), Image.LANCZOS)


title.line = word
title.COLOURS = {k: k for k in letters.COLOURS}
# sheet: (job, which cut piece, colour, two words)
ICONS = {
    9400: ('chua_te_a', 1, 'lua', 'LUYỆN', 'NGỤC'), 9401: ('chien_than_b', 1, 'vang', 'CHIẾN', 'THẦN'),
    9402: ('diet_quy_a', 1, 'tim', 'DIỆT', 'QUỶ'), 9403: ('doc_co_b', 1, 'xanh', 'ĐỘC', 'CÔ'),
    9404: ('dai_gia_b', 1, 'vang', 'ĐẠI', 'GIA'), 9405: ('phu_kha_b', 1, 'ngoc', 'PHÚ', 'KHẢ'),
    9406: ('phuc_ho_a', 0, 'bang', 'PHỤC', 'HỔ'), 9407: ('tho_san_a', 1, 'la', 'THỢ', 'SĂN'),
    9408: ('nhat_thong_b', 1, 'do', 'GIANG', 'SƠN'), 9409: ('minh_chu_a', 1, 'tim', 'MINH', 'CHỦ'),
    9410: ('than_ren_a', 1, 'lua', 'THẦN', 'RÈN'), 9411: ('thien_cong_a', 2, 'vang', 'BẢO', 'KHÍ'),
    9412: ('dai_1p', None, 'vang', 'VÔ', 'SONG'), 9413: ('dai_2p', None, 'bang', 'Á', 'QUÂN'),
    9414: ('dai_3p', None, 'dong', 'QUÝ', 'QUÂN'), 9415: ('dai_4p', None, 'lua', 'LÔI', 'ĐÀI')}
# the arena: pieces of the stage put together, back to front: (cut piece, turn, middle x, middle y, mirrored)
ARENA = {
    9412: [(2, 42, -190, -70, 0), (2, -42, 190, -70, 1), (3, 0, 0, 0, 0), (4, 0, 0, -215, 0)],
    9413: [(2, 42, -190, -90, 0), (2, -42, 190, -90, 1), (4, 0, 0, 40, 0), (3, 0, 0, 0, 0)],
    9414: [(2, 36, -170, -60, 0), (2, -36, 170, -60, 1), (3, 0, 0, 0, 0)],
    9415: [(3, 0, 0, -20, 0), (0, 0, -215, 10, 0), (2, 0, 215, 10, 0)]}
SIZE = {(9412, 4): .62, (9413, 4): .72, (9413, 3): 1.0, (9415, 3): 1.15}


def put_together(n, pieces):
    full = Image.new('RGBA', (1600, 1400))
    for i, turn, x, y, mirrored in ARENA[n]:
        p = ImageOps.mirror(pieces[i]) if mirrored else pieces[i]
        k = SIZE.get((n, i), 1)
        p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS).rotate(turn, Image.BICUBIC, expand=True)
        full.alpha_composite(p, (800 + x - p.width // 2, 700 + y - p.height // 2))
    return full.crop(full.getbbox())


def icon(n):
    job, i, colour, *words = ICONS[n]
    em = put_together(n, objects(art(job))) if i is None else objects(art(job))[i]
    if n == 9411:                                            # the pot with its lid on
        lid = objects(art(job))[3]
        full = Image.new('RGBA', (em.width, em.height + 150))
        full.alpha_composite(lid, ((em.width - lid.width) // 2, 0))
        full.alpha_composite(em, (0, 150))
        em = full
    grade = {'hue': {(185, 270): (-6, 1.3, 1.3)}, 'gain': 1.12, 'warm': 0} if n == 9413 else {}    # the same steel as in arena_anim.py
    return title.badge(colour, words, tone(em, **grade))


if __name__ == '__main__':
    out = HERE / 'out/icon'
    out.mkdir(parents=True, exist_ok=True)
    pics = []
    for n in ICONS:
        p = icon(n)
        p.save(out / f'{n}.png')
        pics.append(p)
    old = [Image.open(original(f'items/i{k}.png')).convert('RGBA') for k in (332, 335, 250, 262)]
    board = Image.new('RGB', (10 * 104, 2 * 104), (240, 235, 220))
    for i, p in enumerate(old + pics):
        board.paste(p, (i % 10 * 104 + 4, i // 10 * 104 + 4), p)
    board.resize((board.width * 2, board.height * 2), Image.NEAREST).save(out / 'board.png', dpi=(144, 144))
