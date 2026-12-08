"""Bảng duyệt 5 NPC M31 (npcs_m31.py), ở cỡ thật như trên điện thoại (art-style: duyệt ở cỡ thật, không bảng phóng to).

  python3 design/map-art/m31_ai.py && python3 design/npc-art/m31_board.py
  -> design/npc-art/ai/m31/review_world.png: M31 (out/M31_full.png, đơn vị client = 1,5 × server) quanh từng NPC, phóng 2 như
     màn 2400×1080 (1 điểm tấm ≈ 1 điểm màn hình), NPC đứng ở chân (x + 16, y + 32) của world.toml; cột trái có NPC gốc 110170
     cạnh Lý Viêm để so cỡ
  -> design/npc-art/ai/m31/review_talk.png: dáng đứng (khung 0 và 1) và chân dung hộp thoại của 5 NPC, cỡ tấm
Ảnh lưu dpi 144: Preview ở 100 % hiện 1 điểm ảnh = 1 điểm màn hình Retina."""
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import npcs  # noqa: E402
from npcs_m31 import IDS_M31, SPECS_M31  # noqa: E402

npcs.SPECS.update(SPECS_M31)
import npc_art as N  # noqa: E402

OUT = HERE / 'ai' / 'm31'
CPS = 1.5      # client / server
ZOOM = 2       # client -> điểm màn hình (tấm NPC ×2 nên 1 điểm tấm = 1 điểm màn)


def world_npcs():
    txt = (ROOT / 'game-server' / 'data' / 'world.toml').read_text()
    got = {}
    for blk in txt.split('[[npc]]')[1:]:
        f = dict(re.findall(r'^(\w+) = (\d+)$', blk.split('\n\n')[0], re.M))
        if int(f.get('map', 0)) == 31:
            got[int(f['id'])] = (int(f['x']), int(f['y']))
    return got


def sprite(n, src=None):
    """Khung 0 của tấm n và điểm chân (trong khung): chân lệch đáy hộp như build (foot_off), hộp căn giữa chỗ NPC."""
    im, fx = (Image.open(src / f'{n}.png').convert('RGBA'), N.M.parse(src / f'{n + 9}.fx.bytes')) if src else N.load_npc(n)
    f, dx, dy = N.frame(im, fx, 0)
    act = fx['acts'][0]
    return f, act['w'] / 2 - dx, act['h'] - dy


def world_board():
    full = Image.open(ROOT / 'design' / 'map-art' / 'out' / 'M31_full.png').convert('RGBA')
    pos = world_npcs()
    VW, VH = 1200, 540             # vùng client của một màn
    shots = []
    for nid, key in IDS_M31.items():
        if nid == 188:
            continue            # cùng màn với 187
        x, y = pos[nid]
        fxp, fyp = (x + 16) * CPS, (y + 32) * CPS
        cx = int(min(max(0, fxp - VW / 2), full.width - VW))
        cy = int(min(max(0, fyp - VH * 0.62), full.height - VH))
        view = full.crop((cx, cy, cx + VW, cy + VH)).resize((VW * ZOOM, VH * ZOOM), Image.LANCZOS)
        people = [(SPECS_M31[key]['n'], N.spec(key)['dir'] / 'out', fxp, nid)]
        if nid == 184:
            people.append((110170, None, fxp - 120, 0))
        if nid == 187:
            other = 188
            ox, _ = pos[other]
            people.append((SPECS_M31[IDS_M31[other]]['n'], N.spec(IDS_M31[other])['dir'] / 'out', (ox + 16) * CPS, other))
        d = ImageDraw.Draw(view)
        for n, src, px, label in people:
            f, ax, ay = sprite(n, src)
            sx, sy = (px - cx) * ZOOM, (fyp - cy) * ZOOM
            view.alpha_composite(f, (round(sx - ax), round(sy - ay)))
            d.text((round(sx - 30), round(sy + 8)), f'{label or "goc"} {n}', fill=(255, 255, 255, 255))
        d.text((10, 10), f'M31 NPC {nid} {key} x={x} y={y}', fill=(255, 255, 255, 255))
        shots.append(view)
    cols = 2
    W, H = shots[0].size
    sheet = Image.new('RGBA', (W * cols, H * ((len(shots) + cols - 1) // cols)), (0, 0, 0, 255))
    for i, s in enumerate(shots):
        sheet.alpha_composite(s, ((i % cols) * W, (i // cols) * H))
    OUT.mkdir(parents=True, exist_ok=True)
    sheet.convert('RGB').save(OUT / 'review_world.png', dpi=(144, 144))
    print(OUT / 'review_world.png', sheet.size)


def talk_board():
    bg = (150, 172, 150, 255)
    cols = []
    for nid, key in IDS_M31.items():
        s = N.spec(key)
        out = s['dir'] / 'out'
        im = Image.open(out / f"{s['n']}.png").convert('RGBA')
        fx = N.M.parse(out / f"{s['n'] + 9}.fx.bytes")
        f0, f1 = N.frame(im, fx, 0)[0], N.frame(im, fx, 1)[0]
        por = Image.open(out / f"{s['n'] + 1}.png").convert('RGBA')
        cols.append((f'{nid} {key}', f0, f1, por))
    top = max(max(c[1].height, c[2].height) for c in cols)
    ph = max(c[3].height for c in cols)
    W = sum(max(c[1].width + c[2].width + 10, c[3].width) + 30 for c in cols)
    img = Image.new('RGBA', (W, top + ph + 60), bg)
    d = ImageDraw.Draw(img)
    x = 10
    for label, f0, f1, por in cols:
        w = max(f0.width + f1.width + 10, por.width)
        img.alpha_composite(f0, (x, 20 + top - f0.height))
        img.alpha_composite(f1, (x + f0.width + 10, 20 + top - f1.height))
        img.alpha_composite(por, (x, 40 + top))
        d.text((x, 4), label, fill=(0, 0, 0, 255))
        x += w + 30
    img.convert('RGB').save(OUT / 'review_talk.png', dpi=(144, 144))
    print(OUT / 'review_talk.png', img.size)


if __name__ == '__main__':
    world_board()
    talk_board()
