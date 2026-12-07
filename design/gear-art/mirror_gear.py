"""Xem bộ đồ mới trong Unity mà không động vào games/ (cùng cách design/mob-art/mirror_check.sh):
đồng bộ mirror từ games/, TẠM thay tấm 101 khuôn bằng tấm mới cùng số (sửa số tấm trong .meta), thay ảnh quầng/độ gần và JSON
wfx của vũ khí khuôn trong CharacterFxArt.asset, chạy UiMock (world:… mặc đồ khuôn, +plus/+wel cho hiệu ứng), rồi đồng bộ lại
để mirror về như games/.

  python3 mirror_gear.py <bộ> <thư mục ảnh ra> [màn ...]
      màn mặc định: nam và nữ đứng ở M24 với +15 lửa, +16 băng, +6 sét, và M1.
"""
import json
import os
import struct
import subprocess
import sys
from pathlib import Path

from sets import SETS

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
SRC = ROOT / 'games'
MIRROR = Path(os.environ.get('CLLT_MOCK_PROJECT', ROOT / 'scratchpad/unity-mock/games'))
UNITY = os.environ.get('UNITY', '/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity')
NEW_OF = {'ao_nam': 74400, 'ao_nu': 78400, 'non_nam': 94400, 'non_nu': 98400, 'vu_khi': 89400}


def sync():
    # Path() bỏ dấu "/" cuối -> rsync chép lồng thư mục (Assets/Games/Games, 06/12): ghép chuỗi giữ "/"
    for d, extra in (('Assets/Games', ['--delete']), ('Assets/GameAssets', []), ('Packages', []), ('ProjectSettings', [])):
        subprocess.run(['rsync', '-a', *extra, f'{SRC / d}/', f'{MIRROR / d}/'], check=True)


def swap(key):
    out = HERE / 'ai' / key / 'sheet' / 'out'
    chars = MIRROR / 'Assets/GameAssets/characters'
    base = SETS[key]['stand_base']
    tpl = {'non_nam': base['nam'][0], 'ao_nam': base['nam'][1], 'vu_khi': base['nam'][2], 'non_nu': base['nu'][0], 'ao_nu': base['nu'][1]}
    for layer, new in NEW_OF.items():
        old = tpl[layer]
        (chars / f'{old}.png').write_bytes((out / f'{new}.png').read_bytes())
        b = bytearray((out / f'{new + 99}.meta.bytes').read_bytes())
        struct.pack_into('>I', b, 1, old)          # số tấm trong .meta = số khuôn
        (chars / f'{old + 99}.meta.bytes').write_bytes(bytes(b))
        print('thay', old, '<-', new)
    # wfx của vũ khí khuôn
    wold, wnew = tpl['vu_khi'], NEW_OF['vu_khi']
    wfx = HERE / 'ai' / key / 'wfx'
    vfx = MIRROR / 'Assets/GameAssets/vfx/world'
    for page in ('glow', 'near'):
        (vfx / f'wfx_{wold + 99}_{page}.png').write_bytes((wfx / f'wfx_{wnew + 99}_{page}.png').read_bytes())
    d = json.loads((wfx / f'wfx_{wnew + 99}.json').read_text())
    d['weapon'], d['pageId'] = str(wold + 99), wold
    for el in ('fire', 'lightning', 'frost'):
        d['elements'][el]['page'] = f'wfx_{wold + 99}_{el}.png'
    js = json.dumps(d, separators=(',', ':'), ensure_ascii=False).replace('\\', '\\\\').replace('"', '\\"')
    asset = MIRROR / 'Assets/Games/Content/CharacterFxArt.asset'
    lines = asset.read_text().split('\n')
    for i, ln in enumerate(lines):
        if ln == f'  - id: {wold + 99}':
            assert lines[i + 1].startswith('    json: "')
            lines[i + 1] = f'    json: "{js}"'
            break
    else:
        raise SystemExit(f'không thấy wfx {wold + 99} trong CharacterFxArt.asset')
    asset.write_text('\n'.join(lines))
    print('thay wfx', wold + 99)
    return tpl


def screens(tpl):
    male = f"+weapon={tpl['vu_khi']}+hat={tpl['non_nam']}+cloth={tpl['ao_nam']}+gender=0+face=1+haircolor=1"
    female = f"+weapon={tpl['vu_khi']}+hat={tpl['non_nu']}+cloth={tpl['ao_nu']}+gender=1+face=1+haircolor=1"
    s = []
    for who in (male, female):
        for plus, wel in ((15, 1), (16, 4), (6, 2)):
            s.append(f'world:M24+tag=0{who}+plus={plus}+wel={wel}')
        s.append(f'world:M1+x=520+y=600{who}')
    return s


def main():
    key, out = sys.argv[1], Path(sys.argv[2]).resolve()
    out.mkdir(parents=True, exist_ok=True)
    if (MIRROR / 'Temp/UnityLockfile').exists() and subprocess.run(['pgrep', '-f', f'projectPath.*{MIRROR}'], capture_output=True).returncode == 0:
        raise SystemExit(f'mirror đang mở: {MIRROR}')
    sync()
    try:
        tpl = swap(key)
        sc = sys.argv[3:] or screens(tpl)
        env = dict(os.environ, CLLT_MOCK_OUT=str(out), CLLT_MOCK_SCREENS=','.join(sc), CLLT_MAPS_DIR=str(ROOT / 'game-server/data/maps'))
        r = subprocess.run([UNITY, '-batchmode', '-projectPath', str(MIRROR), '-executeMethod', 'Games.EditorTools.UiMock.Batch',
                            '-logFile', str(out / 'unity.log')], env=env)
        print('Unity thoát', r.returncode)
        if (out / 'mock.txt').exists():
            print((out / 'mock.txt').read_text())
    finally:
        sync()
        print('mirror đã trả về như games/')


if __name__ == '__main__':
    main()
