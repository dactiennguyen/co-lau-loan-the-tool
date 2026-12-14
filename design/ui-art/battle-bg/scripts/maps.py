"""Bảng ảnh một khung nhìn của từng map (nền xa + gạch), để chọn cảnh nền trận. maps.py <thư mục ra>"""
import sys, struct, re
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
ROOT = Path(__file__).resolve().parents[4]
G = ROOT/'games/Assets/GameAssets/maps'; B = ROOT/'game-server/data/maps'
OUT = Path(sys.argv[1]); OUT.mkdir(exist_ok=True); C = 96
toml = (ROOT/'game-server/data/world.toml').read_text()
names = {int(a): n for a, n in re.findall(r'\[\[map\]\]\s*\nid = (\d+)\s*\nname = "([^"]+)"', toml)}
def pic(i):
    p = G/f'{i}.png'
    return Image.open(p).convert('RGBA') if p.exists() else None
thumbs = []
for f in sorted(B.glob('M*.bin'), key=lambda p: int(p.stem[1:])):
    b = f.read_bytes(); ts, far, near, rows, cols = struct.unpack_from('>5H', b, 5)
    mid = int(f.stem[1:]); sh = pic(ts); VW, VH = min(cols*C, 2136), min(rows*C, 1200)
    n = rows*cols
    # cửa sổ có nhiều ô vẽ nhất
    best = max(((sum(1 for r in range(max(0, r0), min(rows, r0+VH//C)) for c in range(c0, c0+VW//C) if b[15+r*cols+c]) , -abs(c0-cols//2), r0, c0)
                for r0 in {max(0, rows-VH//C-1), max(0, rows-VH//C-3), 0} for c0 in range(0, max(1, cols-VW//C+1), 4)))
    _, _, r0, c0 = best
    im = Image.new('RGBA', (VW, VH), (120, 190, 230, 255))
    for k, i in enumerate((far, near)):
        p = pic(i)
        if not p: print(f.stem, 'thiếu', i); continue
        s = VH/p.height if k == 0 else 2
        s = VH/p.height
        p = p.resize((round(p.width*s), round(p.height*s)))
        for x in range(0, VW, p.width): im.alpha_composite(p, (x, VH-p.height))
    per = sh.width//C
    for r in range(r0, min(rows, r0+VH//C+1)):
        for c in range(c0, min(cols, c0+VW//C+1)):
            t = b[15+r*cols+c]
            if t:
                i = t-1; im.alpha_composite(sh.crop(((i%per)*C, (i//per)*C, (i%per+1)*C, (i//per+1)*C)), ((c-c0)*C, (r-r0)*C)) if (c-c0)*C < VW and (r-r0)*C < VH else None
    im = im.convert('RGB'); im.save(OUT/f'{f.stem}.png')
    thumbs.append((f'{f.stem} {names.get(mid, "?")} (ts {ts}, nền {far}/{near})', im))
font = ImageFont.truetype(str(ROOT/'games/Assets/GameAssets/fonts/ttf/barmene_bold.ttf'), 20)
TW, TH = 480, 270
for part in range(0, len(thumbs), 12):
    t = thumbs[part:part+12]; sheet = Image.new('RGB', (3*(TW+8), -(-len(t)//3)*(TH+32)), 'white'); d = ImageDraw.Draw(sheet)
    for i, (n, im) in enumerate(t):
        x, y = i%3*(TW+8), i//3*(TH+32); im = im.copy(); im.thumbnail((TW, TH)); sheet.paste(im, (x, y+28)); d.text((x+4, y+2), n, font=font, fill='black')
    sheet.save(OUT/f'board{part//12+1}.png')
