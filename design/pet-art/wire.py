"""Gắn thú mới vào game (docs/remake/pet-art.md mục Gắn vào game). Chỉ thêm / sửa đúng dòng của thú mới, chạy lại được.

/usr/bin/python3 wire.py            xem sẽ đổi gì
/usr/bin/python3 wire.py --write    ghi
/usr/bin/python3 wire.py --write --icons --only=9319   chỉ gắn một thú (Hồ Ly 12/12); 21/12: --only=9320,9321,9322,9323
/usr/bin/python3 wire.py --write --icons   ghi cả icon túi (ai/icons/i343–i345.png, pet_icon.py) — chưa gắn, chờ duyệt

- games/Assets/GameAssets/pets-wings/pet_<id>.png + .pet.bytes (+ .meta chép từ pet_9302, GUID mới cố định = md5 đường dẫn)
- games/Assets/Games/Content/CharacterExtraArt.asset: thêm mục pets id <id> (ảnh + json theo GUID)
- data/items.json: `graphic` của món có sẵn (627 Linh Điểu, 630 Thần Long) hoặc thêm món mới (733 Kim Thiềm)
- game-server/data/world.toml: `equip` ô pet của món (pet = mã hình, hai dòng %), món mới thêm khối [[item]]
- --icons: games/Assets/GameAssets/items/i<icon>.png (+ .meta chép từ i239, GUID = md5 'items/i<icon>.png') và
  `icon` của món trong data/items.json (đang mượn 239 của Chồn)
Sau đó: npm run export:items (ItemCatalog.txt; với --icons cả ItemArt.asset có icon mới) và kiểm diff chỉ có dòng của
món này.
"""
import hashlib
import json
import re
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PW = ROOT / 'games/Assets/GameAssets/pets-wings'
EXTRA = ROOT / 'games/Assets/Games/Content/CharacterExtraArt.asset'
ITEMS = ROOT / 'data/items.json'
IT = ROOT / 'games/Assets/GameAssets/items'
WORLD = ROOT / 'game-server/data/world.toml'

# mã hình, khoá thư mục ai/, món, tên món, chỉ số (người dùng đặt 05/12, đã có trên main)
# icon: icon túi riêng (341/342 giữ cho cánh); trước khi gắn icon thì món mượn 239 (Chồn)
WIRE = [
    dict(id=9310, key='linh_dieu', item=627, name='Thú cưng Linh Điểu', equip='attack_pct = 2, hp_pct = 2, exp_pct = 3',
         icon=343),
    dict(id=9311, key='than_long', item=630, name='Thú cưng Thần Long', equip='attack_pct = 3, hp_pct = 2, pierce = 2',
         icon=344),
    dict(id=9312, key='kim_thiem', item=733, name='Thú cưng Kim Thiềm', equip='hp_pct = 3, defense_pct = 2, block = 1', new=True,
         desc='Thú cưng đồng hành, tăng sinh lực, phòng thủ và cản đòn.', icon=345),
    # 12/12: Hồ Ly, bản vòng 5 B chủ game duyệt (newpet5.py); chỉ số project đặt, sửa được trong admin
    dict(id=9319, key='ho_ly', out='ho_ly/r5/out', icon_src='ho_ly/r5/icon/icon_1.png', item=798,
         name='Thú cưng Hồ Ly', equip='attack_pct = 2, hp_pct = 2, crit = 2', new=True,
         desc='Thú cưng đồng hành, tăng sức tấn công, sinh lực và chí mạng.', icon=410),
    # Bốn thú 21/12 (newpet7.py), hình và chỉ số chủ game duyệt
    dict(id=9320, key='tho_ngoc', out='tho_ngoc/r2/out', icon_src='tho_ngoc/r2/icon/icon.png', item=833, name='Thú cưng Thỏ Ngọc',
         equip='hp_pct = 2, exp_pct = 3, block = 1', new=True, desc='Thú cưng đồng hành, tăng sinh lực, kinh nghiệm và cản đòn.', icon=451),
    dict(id=9321, key='ky_lan', out='ky_lan/r2/out', icon_src='ky_lan/r2/icon/icon.png', item=834, name='Thú cưng Kỳ Lân',
         equip='attack_pct = 3, hp_pct = 2, crit = 2', new=True, desc='Thú cưng đồng hành, tăng sức tấn công, sinh lực và chí mạng.', icon=452),
    dict(id=9322, key='meo_may', out='meo_may/r2/out', icon_src='meo_may/r2/icon/icon.png', item=835, name='Thú cưng Mèo Mây',
         equip='attack_pct = 2, crit = 2, pierce = 2', new=True, desc='Thú cưng đồng hành, tăng sức tấn công, chí mạng và xuyên giáp.', icon=453),
    dict(id=9323, key='gau_truc', out='gau_truc/r2/out', icon_src='gau_truc/r2/icon/icon.png', item=836, name='Thú cưng Gấu Trúc',
         equip='hp_pct = 3, defense_pct = 2, absorb = 2', new=True, desc='Thú cưng đồng hành, tăng sinh lực, phòng thủ và hấp thu sát thương.', icon=454),
]


def guid(path):
    return hashlib.md5(path.encode()).hexdigest()


def main(write, icons=False, only=None):
    changes = []
    items_text = ITEMS.read_text(encoding='utf-8')
    world = WORLD.read_text(encoding='utf-8')
    extra = EXTRA.read_text(encoding='utf-8')
    for w in WIRE:
        n = w['id']
        if only and n not in only:
            continue
        out = HERE / 'ai' / w.get('out', w['key'] + '/out')
        # ảnh + .meta
        for ext, base_meta in (('png', 'pet_9302.png.meta'), ('pet.bytes', 'pet_9302.pet.bytes.meta')):
            dst = PW / f'pet_{n}.{ext}'
            g = guid(f'pets-wings/pet_{n}.{ext}')
            meta = re.sub(r'guid: [0-9a-f]{32}', f'guid: {g}', (PW / base_meta).read_text(), count=1)
            if write:
                shutil.copyfile(out / f'pet_{n}.{ext}', dst)
                (PW / f'pet_{n}.{ext}.meta').write_text(meta)
            changes.append(f'{dst.relative_to(ROOT)} (+ .meta guid {g})')
        # icon túi (chỉ khi --icons)
        if icons:
            ic = w['icon']
            g = guid(f'items/i{ic}.png')
            meta = re.sub(r'guid: [0-9a-f]{32}', f'guid: {g}', (IT / 'i239.png.meta').read_text(), count=1)
            if write:
                shutil.copyfile(HERE / 'ai' / w.get('icon_src', f'icons/i{ic}.png'), IT / f'i{ic}.png')
                (IT / f'i{ic}.png.meta').write_text(meta)
            changes.append(f'{(IT / f"i{ic}.png").relative_to(ROOT)} (+ .meta guid {g})')
        # CharacterExtraArt
        if f'  - id: {n}\n' not in extra:
            entry = (f'  - id: {n}\n'
                     f'    image: {{fileID: 2800000, guid: {guid(f"pets-wings/pet_{n}.png")}, type: 3}}\n'
                     f'    json: {{fileID: 4900000, guid: {guid(f"pets-wings/pet_{n}.pet.bytes")}, type: 3}}\n')
            m = re.search(r'(  - id: 93\d\d\n    image: .*\n    json: .*\n)(?!  - id: 93)', extra)
            extra = extra[:m.end()] + entry + extra[m.end():]
            changes.append(f'CharacterExtraArt.asset: thêm pets id {n}')
        # items.json (dòng một món mỗi dòng)
        line_re = re.compile(r'^  \{"id":%d,.*$' % w['item'], re.M)
        if w.get('new'):
            if not line_re.search(items_text):
                last = list(re.finditer(r'^  \{"id":\d+,.*\}$', items_text, re.M))[-1]
                line = ('  ' + json.dumps({'id': w['item'], 'name': w['name'], 'desc': w['desc'], 'type': 5,
                                           'icon': w['icon'] if icons else 239,
                                           'graphic': n, 'elementBits': 7, 'level': 1, 'gender': 2, 'stack': 1, 'e': 0,
                                           'durability': 0, 'g': 0}, ensure_ascii=False, separators=(',', ':')))
                items_text = items_text[:last.end()] + ',\n' + line + items_text[last.end():]
                changes.append(f'items.json: thêm món {w["item"]} {w["name"]}')
        else:
            m = line_re.search(items_text)
            new = m.group(0).replace('"graphic":-1', f'"graphic":{n}')
            if new != m.group(0):
                items_text = items_text[:m.start()] + new + items_text[m.end():]
                changes.append(f'items.json: món {w["item"]} graphic {n}')
        if icons:
            m = line_re.search(items_text)
            new = re.sub(r'"icon":\d+', f'"icon":{w["icon"]}', m.group(0), count=1)
            if new != m.group(0):
                items_text = items_text[:m.start()] + new + items_text[m.end():]
                changes.append(f'items.json: món {w["item"]} icon {w["icon"]}')
        # world.toml
        equip = f'equip = {{ slot = "pet", level = 1, pet = {n}, {w["equip"]}, fixed = true, durability = 0 }}'
        if w.get('new'):
            if f'\nid = {w["item"]}\n' not in world:
                pets = re.compile(r'\[\[item\]\]\nid = (?:425|733|798|83[3-6])\n.*\n.*\n')
                anchor = list(pets.finditer(world))[-1]
                block = f'\n[[item]]\nid = {w["item"]}\nname = "{w["name"]}"\n{equip}\n'
                world = world[:anchor.end()] + block + world[anchor.end():]
                changes.append(f'world.toml: thêm món {w["item"]}')
        else:
            m = re.search(r'\[\[item\]\]\nid = %d\nname = "[^"]*"\n' % w['item'], world)
            if m and not world[m.end():].startswith('equip'):
                world = world[:m.end()] + equip + '\n' + world[m.end():]
                changes.append(f'world.toml: món {w["item"]} {equip}')
    if write:
        ITEMS.write_text(items_text, encoding='utf-8')
        WORLD.write_text(world, encoding='utf-8')
        EXTRA.write_text(extra, encoding='utf-8')
    print('\n'.join(changes))
    print('đã ghi' if write else '(chưa ghi: thêm --write)')


if __name__ == '__main__':
    # --only 9319[,…]: chỉ gắn các mã này (thú cũ đã gắn, không chép lại)
    only = {int(v) for a in sys.argv if a.startswith('--only=') for v in a[7:].split(',')}
    main('--write' in sys.argv, '--icons' in sys.argv, only or None)
