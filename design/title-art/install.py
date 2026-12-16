"""install.py ROOT: put the sixteen titles into a checkout of the repo (run build.sh and icons.py first). Can be run again.

- games/Assets/GameAssets/vfx/battle/<sheet>.png, .fx.bytes and games/Assets/GameAssets/items/i<icon>.png, .meta copied from 9400 and i416 with
  a fixed GUID (md5 of the path); data/icons/i<icon>.webp for the admin
- Content/CharacterExtraArt.asset: the sheets (the title above the head and the picture of the title book both read this list)
- data/items.json: items of type 7; game-server/data/world.toml: [[item]] and the title card ([[arena.titles]])
Then: npm run export:items (ItemCatalog.txt, ItemArt.asset) and check that the diff has only these lines.

The four titles of the arena (9412-9415) keep the item numbers of the original ones they replaced (723-726, and 737 = the seven-day card of
726), because players, mails, shops and admin settings already hold those numbers; the other twelve are 804-815, in the order of the sheets.
Names of rows that world.toml already has are not touched: change them by hand. Item numbers 799-803 and icons 411-415 belong to the costumes.
"""
import hashlib
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
DAYS = 30
# more cards of a title: item -> (sheet, name, description)
MORE = {737: (9415, 'Dũng Sĩ Lôi Đài (7 ngày)', 'Thưởng tuần hạng 4–10 Đấu Trường xếp hạng. Dùng để đeo danh hiệu Dũng Sĩ Lôi Đài 7 ngày.')}
# sheet: (item, icon, name, description)
TITLES = {
    9400: (804, 416, 'Chúa Tể Luyện Ngục', 'Danh hiệu dành cho kẻ làm chủ Luyện Ngục.'),
    9401: (805, 417, 'Chiến Thần Bất Bại', 'Danh hiệu dành cho người trăm trận không thua.'),
    9402: (806, 418, 'Diệt Quỷ Sư', 'Danh hiệu dành cho người diệt quỷ ở Luyện Ngục.'),
    9403: (807, 419, 'Độc Cô Cầu Bại', 'Danh hiệu dành cho cao thủ một mình một kiếm, cầu một lần thua.'),
    9404: (808, 420, 'Đại Gia Anh Hùng', 'Danh hiệu dành cho bậc hào phóng của Anh Hùng Loạn Thế.'),
    9405: (809, 421, 'Phú Khả Địch Quốc', 'Danh hiệu dành cho người giàu sánh ngang một nước.'),
    9406: (810, 422, 'Phục Hổ Anh Hùng', 'Danh hiệu dành cho người hàng phục Bạch Hổ.'),
    9407: (811, 423, 'Thợ Săn Ma Thú', 'Danh hiệu dành cho người săn hạ muôn loài ma thú.'),
    9408: (812, 424, 'Nhất Thống Giang Sơn', 'Danh hiệu dành cho người thu cả giang sơn về một mối.'),
    9409: (813, 425, 'Minh Chủ Võ Lâm', 'Danh hiệu dành cho người được cả võ lâm tôn làm minh chủ.'),
    9410: (814, 426, 'Thần Rèn', 'Danh hiệu dành cho bậc thầy rèn trang bị.'),
    9411: (815, 427, 'Thiên Công Bảo Khí', 'Danh hiệu dành cho người chế tạo bảo khí trời ban.'),
    9412: (723, 428, 'Đấu Trường Vô Song', 'Danh hiệu dành cho người đạt hạng 1 Đấu Trường trong tuần. Hạn 7 ngày.'),
    9413: (724, 429, 'Đấu Trường Á Quân', 'Danh hiệu dành cho người đạt hạng 2 Đấu Trường trong tuần. Hạn 7 ngày.'),
    9414: (725, 430, 'Đấu Trường Quý Quân', 'Danh hiệu dành cho người đạt hạng 3 Đấu Trường trong tuần. Hạn 7 ngày.'),
    9415: (726, 431, 'Dũng Sĩ Lôi Đài', 'Danh hiệu đổi ở Cửa hàng Lôi Đài. Dùng thẻ thì đeo 30 ngày.')}


def guid(path):
    return hashlib.md5(path.encode()).hexdigest()


def put(src, folder, name, meta):
    """A file and its .meta; returns the GUID."""
    shutil.copyfile(src, folder / name)
    g = guid(f'{folder.name}/{name}')
    (folder / f'{name}.meta').write_text(re.sub(r'^guid: .*$', f'guid: {g}', (folder / meta).read_text(), count=1, flags=re.M))
    return g


def main(root):
    assets = root / 'games/Assets/GameAssets'
    extra, items, world = (root / p for p in ('games/Assets/Games/Content/CharacterExtraArt.asset', 'data/items.json', 'game-server/data/world.toml'))
    e, t, w = extra.read_text(), items.read_text(), world.read_text()
    cards = []
    for n, (item, icon, name, desc) in TITLES.items():
        image = put(HERE / f'out/sheet/{n}.png', assets / 'vfx/battle', f'{n}.png', '9400.png.meta')
        fx = put(HERE / f'out/sheet/{n}.fx.bytes', assets / 'vfx/battle', f'{n}.fx.bytes', '9400.fx.bytes.meta')
        put(HERE / f'out/icon/{n}.png', assets / 'items', f'i{icon}.png', 'i416.png.meta')
        subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', HERE / f'out/icon/{n}.png', '-o', root / f'data/icons/i{icon}.webp'], check=True)
        if f'  - id: {n}\n' not in e:
            e = e.replace('  pets:\n', f'  - id: {n}\n    image: {{fileID: 2800000, guid: {image}, type: 3}}\n'
                                       f'    fx: {{fileID: 4900000, guid: {fx}, type: 3}}\n  pets:\n', 1)
        for id, label, text in [(item, name, desc)] + [(i, m[1], m[2]) for i, m in MORE.items() if m[0] == n]:
            row = json.dumps(dict(id=id, name=label, desc=text, type=7, icon=icon, graphic=n, elementBits=0, level=1, gender=2, stack=1, e=0,
                                  durability=0, g=0), ensure_ascii=False, separators=(',', ':'))
            old = re.search(r'^  \{"id":%d,.*?\}(?=,?$)' % id, t, re.M)
            if old:
                t = t[:old.start()] + '  ' + row + t[old.end():]
            else:
                at = [m for m in re.finditer(r'^  \{"id":(\d+),.*\}(?=,?$)', t, re.M) if int(m[1]) < id][-1].end()
                t = t[:at] + ',\n  ' + row + t[at:]
        if f'[[item]]\nid = {item}\n' not in w:
            cards.append((item, name))
    if cards:
        at = w.index('# ---- Đấu Trường: hết ----')
        w = w[:at] + ('# 804–815: 12 danh hiệu ngoài Đấu Trường (docs/remake/title-art.md), thẻ 30 ngày [project đặt]; chưa có nguồn phát.\n'
                      + ''.join(f'[[arena.titles]]\nitem = {i}\ntitle = {i}\ndays = {DAYS}\n\n' for i, _ in cards)) + w[at:]
        m = re.search(r'\[\[item\]\]\nid = 737\nname = .*\n\n', w)
        w = w[:m.end()] + ('# Danh hiệu mới (docs/remake/title-art.md): dùng thẻ thì đeo danh hiệu cùng mã.\n'
                           + ''.join(f'[[item]]\nid = {i}\nname = "{name}"\n\n' for i, name in cards)) + w[m.end():]
    extra.write_text(e), items.write_text(t), world.write_text(w)


if __name__ == '__main__':
    main(Path(sys.argv[1]).resolve())
