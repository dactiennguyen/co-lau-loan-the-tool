"""Gắn hai cánh mới vào game (docs/remake/wing-pet-art.md mục 6). Chỉ thêm đúng dòng / tệp của cánh mới, chạy lại được.

/usr/bin/python3 wire.py                 xem sẽ đổi gì
/usr/bin/python3 wire.py --write         ghi ảnh, .fx, icon (+ .meta), CharacterExtraArt.asset, data/items.json
/usr/bin/python3 wire.py --write --world  ghi thêm khối [[item]] vào game-server/data/world.toml (cần người dùng duyệt)

- games/Assets/GameAssets/pets-wings/<tấm>.png + <tấm+99>.fx.bytes (+ .meta chép từ 130000, GUID cố định = md5 đường dẫn)
- games/Assets/GameAssets/items/i<icon>.png (+ .meta chép từ i163, GUID = md5 đường dẫn)
- CharacterExtraArt.asset: thêm effects id <tấm+99> (ảnh + fx theo GUID), sau 130199
- data/items.json: món mới loại 4 (như 393 Cánh Tiên: cấp 101, độ bền 300, 5 búa, cả hai giới)
- data/icons/i<icon>.webp cho admin (cwebp)
- world.toml (--world): equip ô wing, cấp 51 như mọi cánh; 3 dòng chỉ số tự bốc theo [gear.wing], chung mọi cánh
Sau đó: thêm số món vào WINGS trong src/cli/export-item-art.ts (ItemCatalog ghi cấp 51 như server), npm run export:items
(ItemCatalog.txt + ItemArt.asset có icon mới), sửa số món kiểm trong game-server/crates/core/src/data/tests.rs,
test/items.test.ts, app/core/src/items.rs, games/Assets/Games/Tests/EditMode/ItemCatalogTests.cs, cargo test -p game-core. Phát hành: deploy server + Game publish cùng lúc.
"""
import hashlib
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PW = ROOT / 'games/Assets/GameAssets/pets-wings'
IT = ROOT / 'games/Assets/GameAssets/items'
EXTRA = ROOT / 'games/Assets/Games/Content/CharacterExtraArt.asset'
ITEMS = ROOT / 'data/items.json'
WORLD = ROOT / 'game-server/data/world.toml'

WIRE = [
    dict(key='phuong', sheet=130200, item=734, icon=341, name='Cánh Phượng Hoàng'),
    dict(key='thanhlong', sheet=130300, item=735, icon=342, name='Cánh Thanh Long'),
    dict(key='tinhha', sheet=130400, item=736, icon=346, name='Cánh Tinh Hà'),   # 07/12, phong cách art-style
    dict(key='lienhoa', sheet=130500, item=841, icon=459, name='Cánh Liên Hoa'),   # 22/12, ý tưởng astra v5
    dict(key='diepvuong', sheet=130600, item=842, icon=460, name='Cánh Điệp Vương'),
]


def guid(path):
    return hashlib.md5(path.encode()).hexdigest()


def meta_from(src, g):
    return re.sub(r'guid: [0-9a-f]{32}', f'guid: {g}', src.read_text(), count=1)


def main(write, world_too):
    changes = []
    items_text = ITEMS.read_text(encoding='utf-8')
    extra = EXTRA.read_text(encoding='utf-8')
    world = WORLD.read_text(encoding='utf-8')
    only = [a.split('=',1)[1] for a in sys.argv if a.startswith('--only=')]
    for w in WIRE:
        if only and w['key'] not in only:
            continue
        n, fxn = w['sheet'], w['sheet'] + 99
        out = HERE / 'ai' / w['key'] / 'out'
        files = [(out / f'{n}.png', PW / f'{n}.png', PW / '130000.png.meta', f'pets-wings/{n}.png'),
                 (out / f'{fxn}.fx.bytes', PW / f'{fxn}.fx.bytes', PW / '130099.fx.bytes.meta', f'pets-wings/{fxn}.fx.bytes'),
                 (HERE / 'ai' / 'icons' / f"i{w['icon']}.png", IT / f"i{w['icon']}.png", IT / 'i163.png.meta', f"items/i{w['icon']}.png")]
        for src, dst, meta, gpath in files:
            g = guid(gpath)
            if write:
                shutil.copyfile(src, dst)
                Path(str(dst) + '.meta').write_text(meta_from(meta, g))
            changes.append(f'{dst.relative_to(ROOT)} (+ .meta guid {g})')
        webp = ROOT / 'data' / 'icons' / f"i{w['icon']}.webp"   # icon cho admin, như design/icon-art/icon.py install
        if write:
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(IT / f"i{w['icon']}.png"), '-o', str(webp)],
                           check=True)
        changes.append(str(webp.relative_to(ROOT)))
        if f'  - id: {fxn}\n' not in extra:
            entry = (f'  - id: {fxn}\n'
                     f'    image: {{fileID: 2800000, guid: {guid(f"pets-wings/{n}.png")}, type: 3}}\n'
                     f'    fx: {{fileID: 4900000, guid: {guid(f"pets-wings/{fxn}.fx.bytes")}, type: 3}}\n')
            last = list(re.finditer(r'  - id: 1300\d\d\n    image: .*\n    fx: .*\n|  - id: 1301\d\d\n    image: .*\n    fx: .*\n'
                                    r'|  - id: 130[2-9]\d\d\n    image: .*\n    fx: .*\n', extra))[-1]
            extra = extra[:last.end()] + entry + extra[last.end():]
            changes.append(f'CharacterExtraArt.asset: thêm effects id {fxn}')
        if not re.search(r'^  \{"id":%d,' % w['item'], items_text, re.M):
            last = list(re.finditer(r'^  \{"id":\d+,.*\}$', items_text, re.M))[-1]
            line = '  ' + json.dumps({'id': w['item'], 'name': w['name'], 'desc': '', 'type': 4, 'icon': w['icon'], 'graphic': n,
                                      'elementBits': 7, 'level': 101, 'gender': 2, 'stack': 1, 'e': 1, 'durability': 300, 'g': 5},
                                     ensure_ascii=False, separators=(',', ':'))
            items_text = items_text[:last.end()] + ',\n' + line + items_text[last.end():]
            changes.append(f'items.json: thêm món {w["item"]} {w["name"]} (icon {w["icon"]}, graphic {n})')
        block = (f'\n[[item]]\nid = {w["item"]}\nname = "{w["name"]}"\n'
                 f'equip = {{ slot = "wing", level = 51, graphic = {n}, durability = 300, hammers = 5 }}\n')
        if f'\nid = {w["item"]}\nname' not in world:
            if world_too:
                # sau khối [[item]] cánh cuối cùng (mọi cánh đeo từ cấp 51, docs/rules/items.md)
                anchor = list(re.finditer(r'\[\[item\]\]\nid = \d+\nname = "[^"]*"\nequip = \{ slot = "wing".*\n', world))[-1]
                world = world[:anchor.end()] + block + world[anchor.end():]
                changes.append(f'world.toml: thêm món {w["item"]}')
            else:
                changes.append(f'world.toml (chưa ghi, cần --world):{block}')
    if write:
        ITEMS.write_text(items_text, encoding='utf-8')
        EXTRA.write_text(extra, encoding='utf-8')
        if world_too:
            WORLD.write_text(world, encoding='utf-8')
    print('\n'.join(changes))
    print('đã ghi' if write else '(chưa ghi: thêm --write)')


if __name__ == '__main__':
    main('--write' in sys.argv, '--world' in sys.argv)
