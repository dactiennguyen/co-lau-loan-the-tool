"""Xem các bộ 151 trong bản sao Unity (không động vào games/), cùng cách mirror_gear.py: đồng bộ bản sao từ games/, TẠM
thay tấm nón + áo của bộ 101 `base` bằng tấm mới (đổi số tấm trong .meta), chụp UiMock, rồi đồng bộ lại.

  CLLT_MOCK_PROJECT=/Volumes/D/TEST/unity-mirror-maps /usr/bin/python3 set151/mirror.py <thư mục ảnh ra> [real] <bộ> [<bộ> ...]

`real`: bộ đã cài vào games/ (install_set151.py) thì không thay tạm, mặc thẳng số tấm thật.
Hai bộ chung một bộ `base` không thay tạm cùng lúc được: script tự chia thành nhiều lượt chạy Unity.
Mỗi bộ cầm vũ khí đi cùng (đã có trong games/); `wel` = hệ của hiệu ứng +16 (mặc định 4 = băng).
"""
import os
import struct
import subprocess
import sys
from pathlib import Path

from PIL import Image

import common as K  # noqa: F401
import mirror_gear as MG
from common import S


def swap(keys):
    chars = MG.MIRROR / 'Assets/GameAssets/characters'
    for k in keys:
        out = S.out_dir(k)
        for old, new in zip(S.SET151[k]['base'], S.SET151[k]['new']):
            (chars / f'{old}.png').write_bytes((out / f'{new}.png').read_bytes())
            b = bytearray((out / f'{new + 99}.meta.bytes').read_bytes())
            struct.pack_into('>I', b, 1, old)
            (chars / f'{old + 99}.meta.bytes').write_bytes(bytes(b))
            # nón khuôn kind 2 có mặt nạ tóc m<khuôn>.png (CharacterSheets.asset trỏ tới): để nguyên thì tóc mới bị tô theo
            # mặt nạ cũ. Nón mới kind 0, không mặt nạ -> thay tạm bằng mặt nạ đen cùng cỡ.
            if (chars / f'm{old}.png').exists():
                Image.new('L', Image.open(out / f'{new}.png').size, 0).save(chars / f'm{old}.png')
            print('thay', old, '<-', new)


def ids(k, real):
    return S.SET151[k]['new' if real else 'base']


def screens(keys, real):
    s = []
    for k in keys:
        st = S.SET151[k]
        i = ids(k, real)
        for g, (hat, cloth) in enumerate((i[:2], i[2:])):
            who = f"+weapon={st['weapon']}+hat={hat}+cloth={cloth}+gender={g}+face=1+haircolor=1"
            s.append(f"world:M24+tag=0{who}+plus=16+wel={st.get('wel', 4)}")
            s.append(f'world:M1+x=520+y=600{who}')
    return s


def batches(keys, real):
    """Thay tạm: mỗi lượt không có hai bộ chung tấm khuôn."""
    if real:
        return [keys]
    out = []
    for k in keys:
        for b in out:
            if not any(set(S.SET151[k]['base']) & set(S.SET151[o]['base']) for o in b):
                b.append(k)
                break
        else:
            out.append([k])
    return out


def main():
    out = Path(sys.argv[1]).resolve()
    real = 'real' in sys.argv[2:]
    keys = [a for a in sys.argv[2:] if a != 'real']
    out.mkdir(parents=True, exist_ok=True)
    if subprocess.run(['pgrep', '-f', f'projectPath.*{MG.MIRROR}'], capture_output=True).returncode == 0:
        raise SystemExit(f'mirror đang mở: {MG.MIRROR}')
    for n, part in enumerate(batches(keys, real)):
        MG.sync()
        try:
            if not real:
                swap(part)
            env = dict(os.environ, CLLT_MOCK_OUT=str(out), CLLT_MOCK_SCREENS=','.join(screens(part, real)),
                       CLLT_MAPS_DIR=str(MG.ROOT / 'game-server/data/maps'))
            r = subprocess.run([MG.UNITY, '-batchmode', '-projectPath', str(MG.MIRROR), '-executeMethod',
                                'Games.EditorTools.UiMock.Batch', '-logFile', str(out / f'unity_{n}.log')], env=env)
            print('Unity thoát', r.returncode, part)
            if (out / 'mock.txt').exists():
                print((out / 'mock.txt').read_text())
                (out / 'mock.txt').rename(out / f'mock_{n}.txt')
            crop(out, part, real)
        finally:
            MG.sync()
            print('mirror đã trả về như games/')
    board(out, keys)


def crop(out, keys, real):
    """Cắt quanh nhân vật ngay sau mỗi lượt (lượt sau có thể dùng lại cùng số tấm khuôn): <bộ>_<giới>_<M24|M1>.png."""
    for k in keys:
        i = ids(k, real)
        for g, (hat, cloth) in zip(('nam', 'nu'), (i[:2], i[2:])):
            for m, cx, cy in (('M24', 700, 590), ('M1', 1153, 580)):
                f = next(out.glob(f'world_{m}_*hat-{hat}_cloth-{cloth}_*.png'))
                Image.open(f).convert('RGB').crop((cx - 260, cy - 230, cx + 260, cy + 190)).save(out / f'{k}_{g}_{m}.png')
                f.unlink()


def board(out, keys):
    """Hàng trên M24 (+16), hàng dưới M1; mỗi bộ hai cột nam, nữ."""
    B = Image.new('RGB', (520 * 2 * len(keys), 420 * 2))
    for c, (k, g) in enumerate((k, g) for k in keys for g in ('nam', 'nu')):
        for r, m in enumerate(('M24', 'M1')):
            B.paste(Image.open(out / f'{k}_{g}_{m}.png'), (c * 520, r * 420))
    B.save(out / 'board_unity.png')
    print(out / 'board_unity.png')


if __name__ == '__main__':
    main()
