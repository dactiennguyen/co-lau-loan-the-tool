"""Đưa 6 tranh thẻ Quân Lệnh (tranh.png) và 2 khung (khung.png, nền hồng) vào game. Chạy: /usr/bin/python3 install.py
Khung được kéo cao thêm ở ô cửa và phần giấy (chỗ chỉ có hai thanh dọc) cho hợp lá bài; số đo ghi ở HudTrialsSpec.CardArt."""
import hashlib, re, sys
from pathlib import Path
from PIL import Image, ImageDraw
D = Path(__file__).resolve().parent; R = D.parents[2]; GA = R / 'games/Assets/GameAssets'; OUT = GA / 'ui/trials'
sys.path.insert(0, str(D.parent / 'tower6'))
from install import key, small
CELL, EDGE, SIDE = 512, 26, 460                # ô tranh: bước, lề trắng, cạnh lấy
MID, HALF, TOP, END = (408, 1128), 306, 20, 976  # khung: tâm hai lá, nửa bề ngang, trên, dưới
STRETCH = ((200, 400, 100), (680, 840, 50))    # (từ hàng, tới hàng, cao thêm)
CARD_W, PIC, ICON = 342, 300, 64

def picture(n):
    x, y = (n - 1) % 3 * CELL + EDGE, (n - 1) // 3 * CELL + EDGE
    return Image.open(D / 'tranh.png').convert('RGB').crop((x, y, x + SIDE, y + SIDE))

def frame(mid):
    im = key(Image.open(D / 'khung.png')).crop((mid - HALF, 0, mid + HALF, END)); rows, at = [], TOP
    for a, b, more in STRETCH:
        rows += [im.crop((0, at, im.width, a)), im.crop((0, a, im.width, b)).resize((im.width, b - a + more), Image.BICUBIC)]; at = b
    rows.append(im.crop((0, at, im.width, END))); o = Image.new('RGBA', (im.width, sum(r.height for r in rows))); y = 0
    for r in rows: o.paste(r, (0, y)); y += r.height
    return small(o, CARD_W / o.width)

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
    OUT.mkdir(exist_ok=True); meta(OUT); art = {f'card_{n}': picture(n).resize((PIC, PIC), Image.LANCZOS) for n in range(1, 7)}
    art.update({f'icon_{n}': icon(n) for n in range(1, 7)})
    art['frame_1'], art['frame_2'] = frame(MID[0]), frame(MID[1])
    hud = R / 'games/Assets/Games/Content/HudArt.asset'; text = hud.read_text()
    for name, im in art.items():
        p = OUT / f'{name}.png'; im.save(p, optimize=True); g = meta(p); print(name, im.size)
        if f'key: ui/trials/{name}\n' not in text: text = text.replace('\n  heading:', f'\n  - key: ui/trials/{name}\n    sprite: {{fileID: 21300000, guid: {g}, type: 3}}\n  heading:', 1)
    hud.write_text(text)
