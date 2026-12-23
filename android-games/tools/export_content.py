"""Xuất dữ liệu và hình của game cho app Cẩm nang (android-games/README.md).

  python3.13 android-games/tools/export_content.py           mọi thứ
  python3.13 android-games/tools/export_content.py text      chỉ chữ và dữ liệu (nhanh, khi chỉ sửa content/*.json)

Chỉ đọc data/, game-server/data/, games/Assets/GameAssets/; chỉ ghi app/src/main/assets/{data,img}."""
import json
import re
import shutil
import struct
import sys
import tomllib
from collections import defaultdict, deque
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parent
ART = ROOT / 'games/Assets/GameAssets'
OUT = HERE / 'app/src/main/assets'
DATA, IMG = OUT / 'data', OUT / 'img'
CELL, UNIT = 96, 32                      # ô gạch: 96 px trên tấm, 32 đơn vị trên bản đồ
WIDEST = 3744                            # bề ngang lớn nhất của ảnh bản đồ (dưới 4096: cỡ lớn nhất nhiều máy vẽ được)
SERVER_ITEM = {10001: 1, 10002: 2}       # món trùng mã bộ mẫu của server (docs/rules/items.md#dùng-vật-phẩm)
ELEMENT = {1: 'Hỏa', 2: 'Lôi', 4: 'Thủy'}
EVENT_MAPS = (24, 26, 27, 29)
LN_GATE, LN_FLOORS = 15, range(18, 24)
NOT_ON_WORLD_MAP = (25, *LN_FLOORS, *EVENT_MAPS)      # Bản đồ thế giới trong game không có các nơi này
USELESS_GAP = 20                         # cao hơn quái quá chừng này cấp thì thắng không được gì


def load(path):
    return json.loads((ROOT / path).read_text())


def save(im, path, quality=88):
    path.parent.mkdir(parents=True, exist_ok=True)
    im.save(path, 'WEBP', quality=quality, method=4)


# ---------- hình ----------

def fx(path):
    """Tấm .fx: (khung trên tấm, các mảnh của bước đầu động tác đầu, rộng, cao). Định dạng: design/mob-art/mob_sheets.py."""
    b, o = path.read_bytes(), 0

    def r(f):
        nonlocal o
        v = struct.unpack_from('>' + f, b, o)
        o += struct.calcsize('>' + f)
        return v
    n = r('BiHHBH')[5]
    frames = [r('HHHH') for _ in range(n)]
    r('B')
    _, w, h, *_ = r('BHHBBHB')
    return frames, [r('Hhh') for _ in range(r('B')[0])], w, h


def stand(sheet, meta):
    """Dáng đứng, cắt sát hình."""
    im = Image.open(sheet).convert('RGBA')
    frames, parts, w, h = fx(meta)
    c = Image.new('RGBA', (w + 64, h + 64))
    for k, dx, dy in parts:
        x, y, fw, fh = frames[k]
        c.alpha_composite(im.crop((x, y, x + fw, y + fh)), (max(0, dx), max(0, dy)))
    return c.crop(c.getbbox())


def mob_image(n):
    save(stand(ART / f'mobs/{n}.png', ART / f'mobs/{n + 9}.fx.bytes'), IMG / f'mob/{n}.webp')
    walk = stand(ART / f'mobs/{n + 8}.png', ART / f'mobs/{n + 8}.fx.bytes')
    save(walk, IMG / f'mob/{n}w.webp')


def npc_image(n):
    save(stand(ART / f'npcs/{n}.png', ART / f'npcs/{n + 9}.fx.bytes'), IMG / f'npc/{n}.webp')


def layout(m):
    b = (ROOT / f'game-server/data/maps/M{m}.bin').read_bytes()
    assert b[:4] == b'CLMP', m
    tiles, far, near, rows, cols = struct.unpack_from('>5H', b, 5)
    return tiles, far, near, rows, cols, b[15:15 + rows * cols]


def map_size(m):
    *_, rows, cols, _ = layout(m)
    k = min(1.0, WIDEST / (cols * UNIT))
    return round(cols * UNIT * k), round(rows * UNIT * k)


def map_image(m):
    """Cả bản đồ: hai lớp nền kéo theo chiều cao rồi lặp ngang, trên là lớp gạch (design/ui-art/battle-bg/scripts/maps.py)."""
    tiles, far, near, rows, cols, grid = layout(m)
    w, h = map_size(m)
    k = w / (cols * UNIT)
    im = Image.new('RGBA', (w, h), (120, 190, 230, 255))
    for n in (far, near):
        p = ART / f'maps/{n}.png'
        if not p.exists():
            continue
        bg = Image.open(p).convert('RGBA')
        bg = bg.resize((round(bg.width * h / bg.height), h), Image.LANCZOS)
        for x in range(0, w, bg.width):
            im.alpha_composite(bg, (x, 0))
    sheet = Image.open(ART / f'maps/{tiles}.png').convert('RGBA')
    per, cell = sheet.width // CELL, {}
    # dán gạch ở cỡ gấp đôi rồi thu một lần: thu từng ô thì hở mép giữa các ô
    side = round(UNIT * k * 2)
    ground = Image.new('RGBA', (cols * side, rows * side))
    for i, t in enumerate(grid):
        if not t:
            continue
        if t not in cell:
            x, y = (t - 1) % per * CELL, (t - 1) // per * CELL
            cell[t] = sheet.crop((x, y, x + CELL, y + CELL)).resize((side, side), Image.LANCZOS)
        ground.paste(cell[t], (i % cols * side, i // cols * side))
    im.alpha_composite(ground.resize((w, h), Image.LANCZOS))
    im = im.convert('RGB')
    save(im, IMG / f'map/{m}.webp', 82)
    # ảnh nhỏ cho danh sách: khung 16:9 ở giữa phần dưới của bản đồ
    tw = min(w, round(h * 16 / 9))
    th = round(tw * 9 / 16)
    x, y = (w - tw) // 2, h - th
    save(im.crop((x, y, x + tw, y + th)).resize((480, 270), Image.LANCZOS), IMG / f'map/{m}t.webp', 84)


def ui_images():
    """Icon dùng trong bài viết: khoá như Cẩm nang của game (chess:n, element:n, art:tên)."""
    u = ART / 'unclassified'
    for n in range(9):
        p = u / f'chess_piece_{n}.png'
        im = Image.open(p).convert('RGBA')
        save(im.crop((0, 0, im.height, im.height)), IMG / f'ui/chess_{n}.webp', 95)
    im = Image.open(u / 'elementsicon.png').convert('RGBA')
    for n in range(3):
        save(im.crop((n * 46, 0, n * 46 + 46, 46)), IMG / f'ui/element_{n}.webp', 95)
    for strip, first in ((1, 1000), (2, 2000), (4, 4000)):
        im = Image.open(ART / f'skills/skill{strip}.png').convert('RGBA')
        for n in range(9):
            save(im.crop((n * 84, 0, n * 84 + 84, 84)), IMG / f'skill/{first + n}.webp', 92)


# ---------- dữ liệu ----------

def mob_groups(world):
    """Gộp các dòng [[mob]] cùng tên, hình, cấp (game khai một dòng cho mỗi bản đồ); bỏ quái không đứng ở bản đồ nào."""
    spots = defaultdict(lambda: defaultdict(list))
    roam = {s['id'] for s in world['spawn']} & {b['spawn'] for b in world['map_boss']}
    free = {b['spawn']: b['spots'] for b in world['map_boss'] if b.get('spots')}
    for s in world['spawn']:
        spots[s['mob']][s['map']] += free.get(s['id'], [[s['x'], s['y']]])
    shared = {s['mob'] for s in world['spawn'] if s['id'] in roam}
    raid, siege = world['clan_raid'], world['clan_siege']
    clan = {raid['mob'], raid['chief'], raid['warlord'], siege['soldier'], siege['general']}
    out = {}
    for m in world['mob']:
        if m['id'] not in spots:
            continue
        g = out.setdefault((m['name'], m['sprite'], m['level']), {
            'id': len(out) + 1, 'name': m['name'], 'level': m['level'], 'element': ELEMENT.get(m.get('element'), ''),
            'hp': m['hp'], 'sprite': m['sprite'], 'maps': {},
            'kind': 'clan' if m['id'] in clan else 'boss' if m.get('boss') or m['id'] in shared else 'normal'})
        for k, v in spots[m['id']].items():
            g['maps'].setdefault(k, []).extend(v)
    mobs = sorted(out.values(), key=lambda g: (g['level'], g['name']))
    for g in mobs:
        if g['kind'] != 'normal':
            g.pop('hp')                  # boss: máu chung chỉnh trong admin; quái Sứ quân: tính theo cấp từng trận
        if g['kind'] == 'clan':
            g['level'] = 0
    return mobs


def walk_from_village(portals, level, goal):
    """Đường qua cổng ngắn nhất từ Làng Thanh Khê, chỉ qua những nơi không đòi cấp cao hơn nơi đến."""
    came, queue = {1: None}, deque([1])
    while queue:
        at = queue.popleft()
        for p in portals[at]:
            to = p['to']
            if to and to not in came and level[to] <= level[goal]:
                came[to] = at
                queue.append(to)
    path = [goal] if goal in came else []
    while path and came[path[0]]:
        path.insert(0, came[path[0]])
    return path


def map_lines(k, mobs, names, portals, level):
    """Phần hướng dẫn tính được từ dữ liệu: hợp cấp nào, đi đường nào. Phần viết tay ở content/maps.json."""
    lines = []
    levels = [m['level'] for m in mobs if k in m['maps'] and m['kind'] == 'normal']
    if levels:
        low, top = min(levels) if k in LN_FLOORS else max(level[k], 1), max(levels)
        lines.append({'head': 'Hợp cấp', 'text': f'từ cấp {low} đến khoảng cấp {top}. Trên cấp {top + USELESS_GAP} thì '
                                                 f'quái ở đây không cho gì nữa.'})
    if k in LN_FLOORS:
        lines.append({'head': 'Đường đi', 'text': f'bấm nút Bản đồ, chọn Luyện Ngục, rồi vào cổng {names[k]}.'})
    elif k == LN_GATE:
        lines.append({'head': 'Đường đi', 'text': 'bấm nút Bản đồ, chọn Luyện Ngục.'})
    elif k != 1 and k not in EVENT_MAPS:
        walk = ' → '.join(names[m] for m in walk_from_village(portals, level, k))
        assert walk, k
        fast = '' if k in NOT_ON_WORLD_MAP else f'bấm nút Bản đồ, chọn {names[k]}. '
        lines.append({'head': 'Đường đi', 'text': f'{fast}{"Đi" if fast else "đi"} bộ: {walk}.'})
    return lines


def quests_by_map(world, names):
    """Nhiệm vụ chính xếp theo bản đồ đang làm. Chúng nối nhau, nên bước "Đến ..." là lúc sang bản đồ mới."""
    home = {n['id']: n['map'] for n in world['npc']}
    at, out = 1, defaultdict(list)
    for q in world['quest']:
        at = next((s['map'] for s in q['steps'] if s['kind'] == 'reach'), 2 if q['id'] == 8 else at)
        steps = []
        for s in q['steps']:
            if s['kind'] == 'level':
                continue
            # Số sát thương chỉnh được trong admin nên không ghi.
            text = re.sub(r'^Gây [\d.]+ sát thương', 'Gây đủ sát thương', s['text']).split(' (đường đi')[0]
            where = home.get(s.get('npc'), at)
            if where != at and names[where] not in text:
                text += f' ({names[where]})'
            if text not in steps:
                steps.append(text)
        out[at].append({'name': q['name'], 'level': next((s['level'] for s in q['steps'] if s['kind'] == 'level'), 0),
                        'steps': steps})
    return out


def text_data():
    world = tomllib.loads((ROOT / 'game-server/data/world.toml').read_text())
    book = load('data/items.json')
    entities = {n['id']: n for n in load('games/Assets/Games/Resources/MapEntities.json')['npcs']}
    content = json.loads((HERE / 'content/overrides.json').read_text())
    written = {int(k): v for k, v in json.loads((HERE / 'content/maps.json').read_text()).items()}

    mobs = mob_groups(world)
    region = {r['map']: r for r in world['world_map']['region']}
    quest = {q['id']: q['name'] for q in world['quest']}
    npcs, portals = defaultdict(list), defaultdict(list)
    sheets = set()
    for n in world['npc']:
        e = entities.get(n['id'], {})
        sheet = e.get('sheet') or 0
        if not (ART / f'npcs/{sheet}.png').exists():
            sheet = 0
        sheets.add(sheet)
        npcs[n['map']].append({'name': n['name'], 'x': n['x'], 'y': n['y'], 'sheet': sheet,
                               'menu': [' '.join(o['label'].split()) for o in n.get('menu', []) if o['label'] != 'Đóng']})
    names = {m['id']: m['name'] for m in world['map']}
    for p in world['portal']:
        to = p.get('to_map', 0)          # 0: cổng mở Bản đồ thế giới
        portals[p['map']].append({'to': to, 'name': names.get(to, p['name']), 'x': p['x'], 'y': p['y']})

    level = {k: region.get(k, {}).get('level', 0) for k in names}
    quests = quests_by_map(world, names)
    maps = []
    for m in world['map']:
        k = m['id']
        w, h = map_size(k)
        maps.append({'id': k, 'name': m['name'], 'w': m['width'], 'h': m['height'], 'imgW': w, 'imgH': h,
                     'level': level[k], 'quest': quest.get(region.get(k, {}).get('quest'), ''),
                     'group': 'event' if k in EVENT_MAPS else 'ln' if k in (LN_GATE, *LN_FLOORS) else 'world',
                     'note': written[k]['note'], 'quests': quests[k],
                     'lines': map_lines(k, mobs, names, portals, level) + written[k]['lines'], 'npcs': npcs[k], 'portals': portals[k]})
    maps.sort(key=lambda m: (m['level'], m['id']))

    item = {i['id']: i for i in book['items']}
    fixes = content['items']
    items = []
    for s in world['item']:
        i = item.get(SERVER_ITEM.get(s['id'], s['id']))
        if s['id'] in (1, 2, 3, 4) or not i or not (ROOT / f"data/icons/i{i['icon']}.webp").exists():
            continue                     # 1–4: bốn món mẫu của server, không có trong game
        items.append({'id': i['id'], 'name': i['name'], 'desc': fixes.get(str(i['id']), i['desc']), 'icon': i['icon'],
                      'level': s.get('equip', {}).get('level') or i['level'], 'gender': i['gender'], 'kind': content['kinds'][str(i['type'])]})
    # Không ghi hệ: hệ trong danh mục chỉ là mặc định, đồ của người chơi có thể khác.
    # Cùng tên, hình, cấp, loại (đồ ba hệ, hai giới): một dòng.
    seen = {}
    for i in items:
        g = seen.setdefault((i['name'], i['icon'], i['level'], i['kind'], i['desc']), dict(i, gender=set()))
        g['gender'].add(i['gender'])
    items = [dict(g, gender=min(g['gender']) if len(g['gender']) == 1 else 2) for g in seen.values()]

    crafts = [{'name': c['name'], 'level': c.get('level', 1), 'xu': c.get('xu', 0), 'xuKhoa': c.get('xu_khoa', False),
               'inputs': [{'name': item[i]['name'], 'icon': item[i]['icon'], 'qty': q} for i, q in c['inputs']]}
              for c in world['craft']]

    said = content['skills']
    skills = [{'id': s['id'], 'name': s['name'], 'element': ELEMENT[s['element']], 'mana': s['mp'],
               'level': s['level'][0], 'after': next((p['name'] for p in world['skill'] if p['id'] == s.get('requires')), ''),
               'desc': said[str(s['id'])]} for s in world['skill']]

    DATA.mkdir(parents=True, exist_ok=True)
    guide = json.loads((HERE / 'content/guide.json').read_text())
    tips = json.loads((HERE / 'content/tips.json').read_text())
    for name, v in dict(maps=maps, mobs=mobs, items=items, crafts=crafts, skills=skills, guide=guide, tips=tips).items():
        (DATA / f'{name}.json').write_text(json.dumps(v, ensure_ascii=False, separators=(',', ':')))
    print({k: len(v) for k, v in dict(maps=maps, mobs=mobs, items=items, crafts=crafts, skills=skills).items()},
          'bài', sum(len(t['topics']) for t in guide), 'mẹo', sum(len(g['tips']) for g in tips))
    return maps, mobs, items, sheets - {0}, guide, tips


def icons_used(guide, tips):
    found = set()

    def walk(v):
        if isinstance(v, dict):
            found.update(v[k] for k in ('icon', 'figure') if isinstance(v.get(k), str))
            for x in v.values():
                walk(x)
        elif isinstance(v, list):
            for x in v:
                walk(x)
    walk([guide, tips])
    for p in (HERE / 'app/src/main/java').rglob('*.kt'):
        found.update(re.findall(r'"((?:art|element|chess):[\w-]+)"', p.read_text()))   # icon của các nút trong app
    return found


def image_of(key):
    """Khoá icon trong bài -> file trong img/ (Icons.kt đọc cùng quy tắc)."""
    kind, name = key.split(':')
    return {'chess': f'ui/chess_{name}', 'element': f'ui/element_{name}', 'art': f'ui/{name}', 'skill': f'skill/{name}',
            'item': f'item/{name}', 'mob': f'mob/{name}', 'npc': f'npc/{name}', 'map': f'map/{name}t'}[kind] + '.webp'


def main():
    maps, mobs, items, sheets, guide, tips = text_data()
    if sys.argv[1:] != ['text']:
        shutil.rmtree(IMG, ignore_errors=True)
        (IMG / 'item').mkdir(parents=True)
        for n in {i['icon'] for i in items} | {41, 42}:
            shutil.copy(ROOT / f'data/icons/i{n}.webp', IMG / f'item/{n}.webp')
        ui_images()
        with ProcessPoolExecutor(max_workers=4) as pool:
            jobs = [pool.submit(map_image, m['id']) for m in maps]
            jobs += [pool.submit(mob_image, n) for n in {m['sprite'] for m in mobs}]
            jobs += [pool.submit(npc_image, n) for n in sheets]
            for j in jobs:
                j.result()
    for key in icons_used(guide, tips):
        path = IMG / image_of(key)
        if key.startswith('art:') and not path.exists():
            save(Image.open(ART / f'unclassified/{key[4:]}.png').convert('RGBA'), path, 92)
        assert path.exists(), f'dùng icon không có: {key}'
    size = sum(p.stat().st_size for p in OUT.rglob('*') if p.is_file())
    print(f'{size / 1e6:.1f} MB trong {OUT.relative_to(ROOT)}')


if __name__ == '__main__':
    main()
