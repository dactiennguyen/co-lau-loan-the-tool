"""Đưa 12 tranh thẻ Quân Lệnh (tranh.png, tranh2.png), 3 khung và mặt sau (khung.png, nền hồng) vào game. Chạy: /usr/bin/python3 install.py
Số đo của lá ghi ở HudTrialsSpec.CardArt."""
import hashlib, re, sys
from pathlib import Path
from PIL import Image, ImageDraw
D = Path(__file__).resolve().parent; R = D.parents[2]; GA = R / 'games/Assets/GameAssets'; OUT = GA / 'ui/trials'
sys.path.insert(0, str(D.parent / 'tower6'))
from install import key, small
CELL, EDGE, SIDE = 512, 26, 460                # ô tranh: bước, lề trắng, cạnh lấy
CARDS, TOP, END = ((34, 380), (410, 756), (786, 1131), (1163, 1507)), 202, 823   # khung.png: ba khung theo bậc rồi mặt sau; bề ngang từng lá, hàng trên, hàng dưới
CARD, PIC, ICON = (342, 618), 300, 64

def picture(n):
    sheet, n = divmod(n - 1, 6); x, y = n % 3 * CELL + EDGE, n // 3 * CELL + EDGE
    return Image.open(D / ('tranh.png', 'tranh2.png')[sheet]).convert('RGB').crop((x, y, x + SIDE, y + SIDE))

def card(at):
    x, to = CARDS[at]; im = key(Image.open(D / 'khung.png')).crop((x, TOP, to, END))
    return im.convert('RGBa').resize(CARD, Image.LANCZOS).convert('RGBA')

def icon(n):
    """Tranh thu nhỏ, góc bo, viền nâu đen."""
    k, s = 4, ICON * 4; im = picture(n).resize((s, s), Image.LANCZOS).convert('RGBA'); m = Image.new('L', (s, s), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, s - 1, s - 1), 12 * k, fill=255); ImageDraw.Draw(im).rounded_rectangle((0, 0, s - 1, s - 1), 12 * k, outline=(42, 21, 16, 255), width=4 * k)
    im.putalpha(m); return small(im, 1 / k)

def meta(path):
    rel = path.relative_to(R / 'games').as_posix(); guid = hashlib.md5(rel.encode()).hexdigest(); to = Path(str(path) + '.meta')
    src = GA / 'ui' / ('tower.meta' if path.is_dir() else 'tower/brick.png.meta')
    if not to.exists(): to.write_text(re.sub(r'guid: \w+', 'guid: ' + guid, src.read_text(), count=1))
    return guid

if __name__ == '__main__':
    OUT.mkdir(exist_ok=True); meta(OUT); art = {f'card_{n}': picture(n).resize((PIC, PIC), Image.LANCZOS) for n in range(1, 13)}
    art.update({f'icon_{n}': icon(n) for n in range(1, 13)})
    art.update({f'frame_{i}': card(i - 1) for i in (1, 2, 3)}); art['back'] = card(3)
    hud = R / 'games/Assets/Games/Content/HudArt.asset'; text = hud.read_text()
    for name, im in art.items():
        p = OUT / f'{name}.png'; im.save(p, optimize=True); g = meta(p); print(name, im.size)
        if f'key: ui/trials/{name}\n' not in text: text = text.replace('\n  heading:', f'\n  - key: ui/trials/{name}\n    sprite: {{fileID: 21300000, guid: {g}, type: 3}}\n  heading:', 1)
    hud.write_text(text)
