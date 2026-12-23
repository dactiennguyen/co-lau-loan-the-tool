"""Chụp cả bộ quái mới trong game (mirror Unity) một lượt, kèm Gà Điên gốc để so: mỗi con được chép đè tạm lên Gà Điên
(100000, đổi số tấm trong .fx) rồi gọi mirror_check.sh (màn đánh: đứng, lao/chém, đau; map M1), cuối cùng ghép ảnh so sánh.
Mỗi con ~20 s. Không bao giờ chạy Unity trong games/; mirror_check.sh tự trả tấm Gà Điên gốc.
  python3 mirror_set.py <thư mục ra> [khoá ...]       mặc định mọi con trong WIRE của wire.py
Ra: <thư mục>/<khoá>/*.png, ghép đứng: so_dung_*.png (đứng | bị chém), so_lao_*.png (4 bước quái đánh, sát người chơi)."""
import shutil
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import wire  # noqa: E402

GAME_MOBS = HERE.parents[1] / 'games' / 'Assets' / 'GameAssets' / 'mobs'
SCREENS = ('battle,battle-mobattack:2,battle-mobattack:5,battle-mobattack:8,battle-mobattack:14,battle-attack:14,'
           'world:M1+x=400+y=640')
STAND = (['battle', 'battle-attack_14'], (1600, 560, 2300, 960), 0.45)     # vùng quái đứng (ảnh 2307×1080)
LUNGE = (['battle-mobattack_2', 'battle-mobattack_5', 'battle-mobattack_8', 'battle-mobattack_14'], (400, 620, 1100, 1000), 0.4)


def sheets():
    """khoá -> số tấm trận, theo WIRE"""
    return {k: n for rows in wire.WIRE.values() for k, n, *_ in rows}


def stage(key, n, d):
    o = HERE / 'ai' / key / 'out'
    d.mkdir(parents=True, exist_ok=True)
    for src, dst, sheet in ((f'{n}.png', '100000.png', None), (f'{n + 9}.fx.bytes', '100009.fx.bytes', 100000),
                            (f'{n + 8}.png', '100008.png', None), (f'{n + 8}.fx.bytes', '100008.fx.bytes', 100008)):
        if sheet is None:
            shutil.copy(o / src, d / dst)
        else:
            b = bytearray((o / src).read_bytes())
            b[1:5] = struct.pack('>i', sheet)                      # số tấm nằm ở byte 1–4 (.fx, mob_sheets.parse)
            (d / dst).write_bytes(b)


def board(out, keys, shots, box, sc, name):
    rows = []
    for k in keys:
        ims = [Image.open(out / k / f'{s}.png').convert('RGB').crop(box) for s in shots]
        ims = [i.resize((int(i.width * sc), int(i.height * sc))) for i in ims]
        r = Image.new('RGB', (sum(i.width + 6 for i in ims), ims[0].height), 'white')
        x = 0
        for i in ims:
            r.paste(i, (x, 0))
            x += i.width + 6
        rows.append(r)
    for p in range(0, len(rows), 8):
        part = rows[p:p + 8]
        o = Image.new('RGB', (max(r.width for r in part), sum(r.height + 6 for r in part)), 'white')
        y = 0
        for r in part:
            o.paste(r, (0, y))
            y += r.height + 6
        o.save(out / f'{name}_{p // 8 + 1}.png')


def main(out, keys):
    out = Path(out).resolve()
    all_ = sheets()
    keys = keys or list(all_)
    tmp = Path(tempfile.mkdtemp())
    env = dict(__import__('os').environ, SCREENS=SCREENS)
    for k in ['ga_dien'] + keys:
        src = GAME_MOBS
        if k != 'ga_dien':
            src = tmp / k
            stage(k, all_[k], src)
        r = subprocess.run(['bash', str(HERE / 'mirror_check.sh'), str(src), str(out / k)], env=env, capture_output=True, text=True)
        print(k, 'ok' if 'ALL SCREENS CAPTURED' in r.stdout else 'LỖI, xem ' + str(out / k / 'unity.log'))
    shutil.rmtree(tmp)
    done = [k for k in ['ga_dien'] + keys if (out / k / 'battle.png').exists()]
    board(out, done, *STAND, 'so_dung')
    board(out, done, *LUNGE, 'so_lao')


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
