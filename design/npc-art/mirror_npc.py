"""Xem NPC mới trong game: chỉ trên bản sao Unity /Volumes/D/TEST/unity-mirror-maps, không bao giờ chạy Unity trong games/.

  python3 mirror_npc.py <thư mục ra> [khoá ...]      mặc định cả 8

Tạm trong bản sao (rồi trả lại như games/, cmp):
  - Assets/GameAssets/npcs/: n.png, (n+1).png, (n+9).fx.bytes + .meta (wire.meta_for) của từng NPC (xoá sau khi chụp);
  - Assets/Games/Content/MapEntityArt.asset: thêm các tấm đó;
  - Assets/Games/Resources/MapEntities.json: NPC 171–178 trỏ tấm mới;
  - Assets/Games/Editor/UiMock.MapPlaces.cs: NPC 171–178 ở M16/M17 đúng chỗ world.toml;
  - Assets/Games/Editor/UiMock.Npc.cs: npc-talk:<id> tìm cả NPC của MorePlaces (map M16/M17), không chỉ M1.
Chụp: npc-world quanh từng nhóm NPC + npc-talk:<id> (hộp thoại có chân dung) cho từng NPC.
Ra: <thư mục>/*.png + mock.txt + unity.log; ghép ai/mirror/board_<khoá>.png (map | hộp thoại)."""
import json
import shutil
import subprocess
import sys
import time
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
MIRROR = Path('/Volumes/D/TEST/unity-mirror-maps')
UNITY = '/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity'
sys.path.insert(0, str(HERE))
import wire  # noqa: E402
from npcs import SPECS  # noqa: E402

# chỗ trong game-server/data/world.toml (map, x, y), đơn vị server; gói Map gửi feet() = (x + 16, y + 32) như M1Places của mock
PLACES = {171: ('M16', 192, 800), 172: ('M16', 4064, 160), 173: ('M16', 2336, 768), 174: ('M16', 2208, 768),
          175: ('M17', 160, 800), 176: ('M17', 2048, 576), 177: ('M17', 4640, 704), 178: ('M17', 4512, 704)}
FEET = (16, 32)
TOUCHED = ['Assets/Games/Content/MapEntityArt.asset', 'Assets/Games/Resources/MapEntities.json',
           'Assets/Games/Editor/UiMock.MapPlaces.cs', 'Assets/Games/Editor/UiMock.Npc.cs']


def busy():
    return subprocess.run(['pgrep', '-f', 'Unity.*unity-mirror-maps'], capture_output=True).returncode == 0


def stage(ids):
    npcs_dir = MIRROR / 'Assets/GameAssets/npcs'
    added = []
    for nid in ids:
        key = wire.IDS[nid]
        out = HERE / 'ai' / key / 'out'
        for f in wire.files(key):
            shutil.copy(out / f, npcs_dir / f)
            (npcs_dir / f'{f}.meta').write_text(wire.meta_for(f))
            added += [npcs_dir / f, npcs_dir / f'{f}.meta']
    # MapEntityArt.asset: thêm tấm (png + fx cho n, png cho n+1)
    asset = MIRROR / TOUCHED[0]
    text = asset.read_text()
    lines = []
    for nid in ids:
        n = SPECS[wire.IDS[nid]]['n']
        g = lambda f: wire.meta_for(f).split('\n')[1].split(': ')[1]
        lines += [f'  - id: {n}', f'    image: {{fileID: 2800000, guid: {g(f"{n}.png")}, type: 3}}',
                  f'    fx: {{fileID: 4900000, guid: {g(f"{n + 9}.fx.bytes")}, type: 3}}',
                  f'  - id: {n + 1}', f'    image: {{fileID: 2800000, guid: {g(f"{n + 1}.png")}, type: 3}}', '    fx: {fileID: 0}']
    asset.write_text(text.rstrip('\n') + '\n' + '\n'.join(lines) + '\n')
    # MapEntities.json
    mj = MIRROR / TOUCHED[1]
    d = json.loads(mj.read_text())
    for nid in ids:
        s = SPECS[wire.IDS[nid]]
        for npc in d['npcs']:
            if npc['id'] == nid:
                npc['sheet'], npc['portrait'] = s['n'], s['n'] + 1
                break
        else:
            d['npcs'].append(dict(id=nid, name=s['name'], sheet=s['n'], portrait=s['n'] + 1, text='Xin chào', options=['OK'],
                                  measured=False))
    mj.write_text(json.dumps(d, ensure_ascii=False, indent=1))
    # UiMock.MapPlaces.cs: NPC ở M16/M17
    mp = MIRROR / TOUCHED[2]
    src = mp.read_text()
    add = ''
    for code in ('M16', 'M17'):
        items = ', '.join(f'(MapPlace.Npc, {nid}u, "{SPECS[wire.IDS[nid]]["name"]}", {x + FEET[0]}, {y + FEET[1]})'
                          for nid, (c, x, y) in PLACES.items() if c == code and nid in ids)
        if items:
            add += f'            {{ "{code}", new[] {{ {items} }} }},\n'
    anchor = '        static void AddMorePlaces'
    src = src.replace('        };\n\n' + anchor, add + '        };\n\n' + anchor)
    assert add in src, 'UiMock.MapPlaces.cs: không chèn được'
    mp.write_text(src)
    # UiMock.Npc.cs: npc-talk tìm cả MorePlaces
    nc = MIRROR / TOUCHED[3]
    src = nc.read_text()
    old = ('            (int type, uint id, string name, int x, int y) place = M1Places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == id);\n'
           '            if (place.id == 0) throw new ArgumentException("M1 không có NPC " + id);\n'
           '            int cx = Math.Max(0, (int)(place.x * MapSpec.ClientPerServer) - 480), cy = 604;\n'
           '            await WorldAt(app, auth, $"M1+cx={cx}+cy={cy}+x={place.x + 40}+y={place.y}+gender=1");')
    new = ('            (int type, uint id, string name, int x, int y) place = M1Places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == id);\n'
           '            string code = "M1"; int cy = 604;\n'
           '            if (place.id == 0) foreach (var kv in MorePlaces) { var hit = kv.Value.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == id); if (hit.id != 0) { place = hit; code = kv.Key; cy = Math.Max(0, (int)(place.y * MapSpec.ClientPerServer) - 420); } }\n'
           '            if (place.id == 0) throw new ArgumentException("không có NPC " + id);\n'
           '            int cx = Math.Max(0, (int)(place.x * MapSpec.ClientPerServer) - 480);\n'
           '            await WorldAt(app, auth, $"{code}+cx={cx}+cy={cy}+x={place.x + 40}+y={place.y}+gender=1");')
    assert old in src, 'UiMock.Npc.cs: đổi mã gốc, sửa mirror_npc.py'
    nc.write_text(src.replace(old, new))
    return added


def restore(added):
    for p in added:
        p.unlink(missing_ok=True)
    for rel in TOUCHED:
        shutil.copy(ROOT / 'games' / rel, MIRROR / rel)
    bad = [rel for rel in TOUCHED if (ROOT / 'games' / rel).read_bytes() != (MIRROR / rel).read_bytes()]
    left = [str(p) for p in added if p.exists()]
    print('trả bản sao:', 'cmp khớp games/' if not bad and not left else f'LỖI {bad} {left}')


def main(out, keys):
    out = Path(out).resolve()
    out.mkdir(parents=True, exist_ok=True)
    ids = [nid for nid, k in wire.IDS.items() if not keys or k in keys]
    while busy():
        print('Unity đang mở bản sao, chờ…')
        time.sleep(20)
    for rel in TOUCHED:
        if (ROOT / 'games' / rel).read_bytes() != (MIRROR / rel).read_bytes():
            raise SystemExit(f'bản sao {rel} khác games/ trước khi chụp (agent khác đang dùng?), dừng')
    screens = []
    for nid in ids:
        code, x, y = PLACES[nid]
        x, y = x + FEET[0], y + FEET[1]
        cx, cy = max(0, int(x * 1.5) - 600), max(0, int(y * 1.5) - 380)
        screens += [f'npc-world:{code}+cx={cx}+cy={cy}+x={x + 60}+y={y}+gender=1', f'npc-talk:{nid}']
    added = stage(ids)
    try:
        env = dict(__import__('os').environ, CLLT_MAPS_DIR=str(ROOT / 'game-server/data/maps'), CLLT_MOCK_OUT=str(out),
                   CLLT_MOCK_SCREENS=','.join(screens))
        subprocess.run([UNITY, '-batchmode', '-projectPath', str(MIRROR), '-executeMethod', 'Games.EditorTools.UiMock.Batch',
                        '-logFile', str(out / 'unity.log')], env=env, cwd=MIRROR)
    finally:
        restore(added)
    print((out / 'mock.txt').read_text() if (out / 'mock.txt').exists() else 'không có mock.txt, xem unity.log')


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2:])
