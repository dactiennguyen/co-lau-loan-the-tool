"""mirror.py <thư mục ảnh ra>: xem Đại Đao Yển Nguyệt trong bản sao Unity (không động vào games/), như design/gear-art/mirror_gear.py
nhưng chỉ vũ khí: TẠM thay Tiên Kiếm 89100 (tấm, .meta, quầng, độ gần, ảnh hệ, JSON wfx trong CharacterFxArt.asset) bằng 88900,
chụp đứng / chém, rồi đồng bộ lại để bản sao về như games/."""
import json, os, struct, subprocess, sys
from pathlib import Path
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
import mirror_gear as MG
HERE = Path(__file__).resolve().parents[1]
OLD, NEW = 89100, 88900
LOOK = f'+weapon={OLD}+hat=95100+cloth=75200+gender=0+face=1+haircolor=1'
ATTACK = 'M1+cx=0+cy=604+x=240+y=672'

def swap():
    chars = MG.MIRROR / 'Assets/GameAssets/characters'
    out = HERE / 'sheet/out'
    (chars / f'{OLD}.png').write_bytes((out / f'{NEW}.png').read_bytes())
    b = bytearray((out / f'{NEW + 99}.meta.bytes').read_bytes()); struct.pack_into('>I', b, 1, OLD)
    (chars / f'{OLD + 99}.meta.bytes').write_bytes(bytes(b))
    wfx, vfx = HERE / 'wfx', MG.MIRROR / 'Assets/GameAssets/vfx/world'
    for page in ('glow', 'near', 'fire', 'lightning', 'frost'):
        (vfx / f'wfx_{OLD + 99}_{page}.png').write_bytes((wfx / f'wfx_{NEW + 99}_{page}.png').read_bytes())
    d = json.loads((wfx / f'wfx_{NEW + 99}.json').read_text())
    d['weapon'], d['pageId'] = str(OLD + 99), OLD
    for el in ('fire', 'lightning', 'frost'): d['elements'][el]['page'] = f'wfx_{OLD + 99}_{el}.png'
    js = json.dumps(d, separators=(',', ':'), ensure_ascii=False).replace('\\', '\\\\').replace('"', '\\"')
    asset = MG.MIRROR / 'Assets/Games/Content/CharacterFxArt.asset'
    lines = asset.read_text().split('\n')
    i = lines.index(f'  - id: {OLD + 99}'); assert lines[i + 1].startswith('    json: "')
    lines[i + 1] = f'    json: "{js}"'; asset.write_text('\n'.join(lines))

def screens():
    s = [f'world:M24+tag=0{LOOK}']
    s += [f'world:M24+tag=0{LOOK}+plus={p}+wel={w}' for p, w in ((15, 1), (16, 4), (6, 2))]
    s += [f'world:M1+x=520+y=600{LOOK}+run=1']
    s += [f'attack:{t}:{ATTACK}{LOOK}' for t in (1, 2, 3, 4, 5, 6, 7)]
    s += [f'attack:{t}:{ATTACK}{LOOK}+plus=16+wel=1' for t in (2, 4)]
    return s

def main():
    out = Path(sys.argv[1]).resolve(); out.mkdir(parents=True, exist_ok=True)
    if (MG.MIRROR / 'Temp/UnityLockfile').exists() and subprocess.run(['pgrep', '-f', f'projectPath.*{MG.MIRROR}'], capture_output=True).returncode == 0:
        raise SystemExit(f'mirror đang mở: {MG.MIRROR}')
    MG.sync()
    try:
        swap()
        env = dict(os.environ, CLLT_MOCK_OUT=str(out), CLLT_MOCK_SCREENS=','.join(sys.argv[2:] or screens()),
                   CLLT_MAPS_DIR=str(MG.ROOT / 'game-server/data/maps'))
        r = subprocess.run([MG.UNITY, '-batchmode', '-projectPath', str(MG.MIRROR), '-executeMethod', 'Games.EditorTools.UiMock.Batch',
                            '-logFile', str(out / 'unity.log')], env=env)
        print('Unity thoát', r.returncode)
        if (out / 'mock.txt').exists(): print((out / 'mock.txt').read_text())
    finally:
        MG.sync(); print('mirror đã trả về như games/')

if __name__ == '__main__':
    main()
