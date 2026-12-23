#!/usr/bin/env python3
"""Sinh docs/rules/item-catalog.md: đủ 731 món của bảng it1 (data/items.json), ý nghĩa, cách dùng, nơi có, và server
đã có / dùng được chưa (đọc data/world.toml).

Nguồn ý nghĩa: tools/item-meanings.json (mô tả của game, Cẩm nang captures/game-assets-137/cam-nang.json, tài liệu
điều tra docs/app/events/); mục "Cách dùng trong client" (CLIENT_ACTIONS dưới) đọc tĩnh từ binary 1.1.2.

    python3 game-server/tools/items-catalog.py
"""
import json
import re
import tomllib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = Path(__file__).resolve().parent
SERVER = TOOLS.parent
OUT = SERVER / 'docs/rules/item-catalog.md'
SERVER_ID = {1: 10001, 2: 10002, 3: 10003, 4: 10004}
EQUIP = {0, 1, 2, 3, 8, 9}
STAT_VI = {'attack': 'tấn công', 'defense': 'phòng thủ', 'hp': 'sinh lực', 'power': 'cường lực', 'inner': 'nội lực',
           'agility': 'thân pháp', 'vitality': 'thể lực', 'crit': 'chí mạng', 'accuracy': 'chính xác',
           'evasion': 'né tránh'}
GENDER = {0: 'nam', 1: 'nữ', 2: ''}
# Tiền của bản làm lại ở dạng món: 40 Xu, 42 Kim. Món 41 (và bản trùng 44) là loại tiền thứ ba của game gốc, bản làm lại
# đã bỏ: dữ liệu gốc (data/items.json, tools/item-*.json) vẫn ghi tên gốc của nó, trang sinh ra gọi là "tiền khoá".
MONEY = (40, 42)
OLD_MONEY = 41
OLD_MONEY_NAME = 'Xu khóa'
CURRENCY = {0: 'Xu', 2: 'Kim'}


def legacy(text: str) -> str:
    """Tên loại tiền đã bỏ của game gốc thành "tiền khoá" (dòng đầu trang giải thích)."""
    return text.replace(OLD_MONEY_NAME, 'tiền khoá')

# Đọc tĩnh từ binary client 1.1.2 (captures/apk-1.1.2-vc9: libgdx-flashds.so và jadx), 30/11.
CLIENT_ACTIONS = """## Cách dùng trong client

Popup "Chi tiết vật phẩm" của game gốc (`com.g.l.sqe`, tạo ở `com.g.e.sqca` @0x2a1dd1c) chỉ rẽ nhánh theo **loại** món
và độ bền, không có nhánh theo mã món: mọi món không phải trang bị đều đi qua **Sử dụng** (`c2s/84`) và server quyết định
kết quả. Chữ giải thích công dụng là mô tả `desc` của bảng `it1`. [Code]

| Món | Nút (`com.g.l.sqe.a()` @0x3224238) |
|---|---|
| Đang mặc | Cởi ra; thêm Sửa chữa khi đã mòn (độ bền tối đa ≥ 1, hiện tại < tối đa) và số búa cần > 0 |
| Trong túi, loại 0–9 trừ 7 (trang bị) | Trang bị, Sửa chữa (cùng điều kiện), Vứt bỏ |
| Trong túi, loại 7 (danh hiệu) | Sử dụng, Vứt bỏ; ô trang bị 7 (danh hiệu đang đeo) mở Sổ danh hiệu thay cho popup |
| Trong túi, loại 29 (trứng, rương) | Mở, Vứt bỏ |
| Trong túi, loại 10, 20–24 (đá, bình, búa, vật phẩm khác, Tăng Kinh Nghiệm, tẩy điểm) | Sử dụng, Vứt bỏ |

| Nút | Hỏi lại | Gói (`com.g.l.sqe.a(int)` @0x3228b84, hàm dựng gói `com.mh.sqnh`) |
|---|---|---|
| Sử dụng | không | `c2s/84` i32 ô |
| Trang bị | chỉ khi món chưa khoá: "Sau khi sử dụng, X sẽ bị khóa. Bạn có muốn sử dụng không?" | `c2s/1186` u8 0, i32 ô |
| Cởi ra | không | `c2s/1186` u8 1, i32 ô trang bị |
| Vứt bỏ | "Bạn có chắc là muốn vứt bỏ X này không?" | `c2s/1186` u8 2, i32 ô |
| Sửa chữa | "Bạn có chắc là muốn sửa chữa X này không? Cần m búa.", rồi "Đang sửa chữa..." chờ 15 s | `c2s/48` u8 nơi (0 đang mặc, 1 trong túi), i32 ô |
| Mở (trứng, rương) | theo bảng phí `s2c/1272` (`i16 n; n × {i32 mã; i32 phí; u8 tiền}`, 1 Xu, 0 tiền khoá): phí 0 hay món không có trong bảng thì gửi ngay; đủ tiền thì hỏi "Đập 1 X mất N ‹tiền›. Bạn có muốn đập không?", chờ 10 s ("Máy chủ chưa phản hồi. Vui lòng thử lại!"); thiếu tiền khoá: báo không đủ để đập trứng; thiếu Xu: "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không" | `c2s/51` i32 ô (`com.g.l.sqa.a` @0x321d238) |
| Sổ danh hiệu | | `c2s/1273`: u8 0 tải sổ, u8 1 + i32 đeo, u8 2 tháo (`com.mh.ae.sqc`) |

Phí đập trứng theo mẫu `s2c/1272` đã bắt (docs/app/events/04-push.md): Trứng Gà 500, Trứng Linh Điểu 2.000 tiền khoá
(bản làm lại: Xu), Trứng Thần Ưng 5.000 Xu, Trứng Phượng Hoàng 15.000 Xu, mã 12 35.000 Xu. Chưa biết (chỉ chạy thật mới thấy): server
làm gì với `c2s/84` cho từng mã món, nội dung `s2c/1272` hiện tại, món nào hiện trong túi đồ trong trận (`c2s/44`)."""


def cell(v) -> str:
    return str(v).replace('|', '\\|').replace('\n', ' ').strip()



ICON = {'do': '✅ Đã đo', 'part': '🟡 Đo một phần', 'class': '🟡 Khoảng của loại', 'doc': '📖 Có tài liệu',
        'desc': '📝 Chỉ có mô tả', 'none': '❓ Chưa điều tra'}


def feature_map(features) -> dict[int, list[dict]]:
    """Mã game -> các dòng tính năng; khoá như "423", "627–630", "642, 720–722, 730", "nhóm Cánh (393–398)"."""
    out = {}
    for key, grp in features.items():
        if key.startswith('_'):
            continue
        for a, b in re.findall(r'(\d+)(?:\s*[–-]\s*(\d+))?', key):
            lo, hi = int(a), int(b or a)
            if hi - lo > 60:
                continue
            for i in range(lo, hi + 1):
                out.setdefault(i, []).extend(grp.get('features', []))
    return out


def investigation(g, meanings, feats, obs) -> tuple[str, str]:
    """(mã tình trạng, ghi chú) của một món còn dùng."""
    gid = g['id']
    if g['type'] in EQUIP:
        o = obs.get(str(gid))
        if o and o.get('kind') == 'instance':
            return 'do', f'chỉ số đo trên {o["samples"]} món thật'
        if o and o.get('kind') == 'upgraded':
            return 'part', f'chỉ thấy {o["samples"]} lần ở dạng đã cường hoá (+{", +".join(map(str, o["plus"]))}), chưa có số +0'
        if o:
            return 'do', 'khoảng chỉ số đo ở cửa hàng'
        if g['level'] in (1, 21, 51):
            return 'class', 'chưa thấy món này; khoảng chỉ số đo của loại và bậc'
        return 'none', 'chưa có số đo nào (bậc 101 chưa có khoảng)'
    if gid in MONEY:
        return 'do', 'tiền'
    if gid == OLD_MONEY:
        return 'do', 'tiền của game gốc, bản làm lại đã bỏ'
    labels = [meanings.get(str(gid), {}).get('label', '')] + [f.get('label', '') for f in feats.get(gid, [])]
    missing = [f.get('what', '') for f in feats.get(gid, []) if 'chưa' in (f.get('value', '') + f.get('what', '')).lower()]
    note = ('còn thiếu: ' + '; '.join(missing)) if missing else ''
    if any('[Đo]' in x for x in labels):
        return ('part' if missing else 'do'), note
    if any(x in ('[Cẩm nang]', '[Code]') for x in labels):
        return 'doc', note
    if any('[Mô tả game]' in x for x in labels) or g['desc']:
        return 'desc', note
    return 'none', note


def dead(it) -> bool:
    return 'ngừng dùng' in (it['name'] + ' ' + it['desc']).lower()


def drop_levels(world) -> dict[int, list[tuple[int, int]]]:
    """Cấp quái rơi từng món: dòng (`rolls`) và nhóm trong rương (`chests`, kể cả nhóm trỏ tới `[[item_group]]` và nhóm `entries`).
    Dòng hay nhóm `gear_level` không có danh sách mã nên chưa tính."""
    groups = {g['key']: g['items'] for g in world.get('item_group', [])}
    out = {}
    for b in world.get('drop_band', []):
        picks = list(b.get('rolls', []))
        for c in b.get('chests', []):
            picks += c['groups']
        for r in picks:
            if 'entries' in r:
                items = [e['item'] for e in r['entries']]
            else:
                items = groups.get(r['item_group'], []) if 'item_group' in r else r.get('items', [])
            for i in set(items):
                out.setdefault(i, []).append((b['min_level'], b['max_level']))
    return out


def span(bands) -> str:
    bands = sorted(bands)
    lo, hi, parts = bands[0][0], bands[0][1], []
    for a, b in bands[1:]:
        if a == hi + 1:
            hi = b
        else:
            parts.append(f'{lo}–{hi}')
            lo, hi = a, b
    parts.append(f'{lo}–{hi}')
    return ', '.join(parts)


# Món của Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục, Linh thú: số trong code (`SmithRules::default`, docs/rules/smith.md#chế-tạo).
LINH_CHAU = {18, 19, 20}
HELL_RINGS = {375, 402, 405, 408}
SPIRIT = {717: 'Khai Linh', 718: 'Tẩy Linh'}


def server_status(sid, item, drops, welfare_ids, shop_ids, opens=None, lucky=None) -> str:
    if item is None:
        return 'chưa có'
    used = []
    if opens and sid in opens:
        o = opens[sid]
        cost = f'{o["fee"]:,} {CURRENCY[o["currency"]]}'.replace(',', '.') if o['fee'] else 'không phí'
        need = f', cần cấp {o["level"]}' if o.get('level') else ''
        gear = ', ra trang bị' if any('gear' in g for g in o['gifts']) else ''
        used.append(f'đập được ({cost}{need}{gear})')
    if lucky and sid == lucky:
        used.append('lật hình may mắn')
    if 'equip' in item:
        used.append('mặc được')
    if 'use' in item:
        used.append('dùng được')
    if item.get('repair'):
        used.append('sửa đồ')
    if item.get('stone'):
        used.append('Pháp sư (đá)')
    if item.get('charm'):
        used.append(f'Pháp sư (bùa tới +{item["charm"]})')
    if item.get('transmute'):
        used.append('Pháp sư (chuyển hoá)')
    if sid in LINH_CHAU:
        used.append('Pháp sư (đổi hệ)')
    if sid in HELL_RINGS:
        used.append('Pháp sư (ghép nhẫn Luyện Ngục)')
    if sid in SPIRIT:
        used.append(f'Pháp sư (Linh thú: {SPIRIT[sid]})')
    src = []
    if sid in drops:
        src.append(f'rơi ở quái cấp {span(drops[sid])}')
    if sid in welfare_ids:
        src.append('quà Phúc lợi')
    if sid in shop_ids:
        src.append('bán ở NPC')
    status = ', '.join(used) if used else 'có dữ liệu, chưa dùng được'
    return status + (f' ({"; ".join(src)})' if src else '')


def main():
    raw = json.loads((ROOT / 'data/items.json').read_text())
    types = raw['types']
    world = tomllib.loads((SERVER / 'data/world.toml').read_text())
    items = {it['id']: it for it in world['item']}
    meanings = json.loads((TOOLS / 'item-meanings.json').read_text())
    features = json.loads((TOOLS / 'item-features.json').read_text())
    obs = json.loads((TOOLS / 'item-stats-observed.json').read_text())
    feats = feature_map(features)
    drops = drop_levels(world)
    opens = {o['item']: o for o in world.get('open', [])}
    lf = world.get('lucky_flip', {})
    lucky = lf.get('ticket', 39) if lf.get('prizes') else None
    welfare_ids = set()
    for part in ('month', 'level', 'online'):
        for m in world.get('welfare', {}).get(part, []):
            welfare_ids |= {i for i, _ in m['gift'].get('items', [])}
    for g in world.get('welfare', {}).get('day', []):
        welfare_ids |= {i for i, _ in g.get('items', [])}
    shop_ids = {row['item'] for sh in world.get('shop', []) for row in sh.get('rows', [])}

    game = raw['items']
    active = [g for g in game if not dead(g)]
    lines = [
        '# Danh mục vật phẩm',
        '',
        'Sinh bằng `tools/items-catalog.py`, đừng sửa tay. Đủ **731 món** của bảng `it1` của game gốc (bản 32, '
        '`data/items.json` ở gốc repo): '
        f'{len(active)} món còn dùng, {len(game) - len(active)} món "Ngừng dùng". Mỗi món: ý nghĩa và cách dùng trong game '
        'gốc, có được ở đâu, và server đã có / dùng được chưa (đọc `data/world.toml`).',
        '',
        '- **Tên, loại, cấp mặc, giới tính, xếp chồng, độ bền**: đúng từng món với bảng `it1` (test '
        '`items_are_the_original_games` trong `crates/core/src/data/tests.rs`). Mã trên server bằng mã game, trừ mã 1–4 '
        'trùng bộ mẫu thì 10000 + mã.',
        '- **Ý nghĩa**: `tools/item-meanings.json`, nhãn [Mô tả game] (chữ mô tả trong `it1`), [Cẩm nang] '
        '(`captures/game-assets-137/cam-nang.json`), [Đo] (gói tin, số đo), [Suy luận], [Đoán].',
        '- **Chỉ số trang bị** không có trong `it1` (server gốc bốc cho từng món): xem '
        '[items.md](items.md#chỉ-số-trang-bị). Cột chỉ số dưới đây là số cố định của món mã bốc 0 (quà, món cũ); đồ '
        'rơi và đồ mua bốc riêng theo bảng `[gear]` ([Chỉ số riêng từng món](items.md#chỉ-số-riêng-từng-món)).',
        '- **Đồ rơi**: [drops.md](drops.md).',
        '- **Danh hiệu**: bảng này là của game gốc. Từ 16/12 bản làm lại bỏ hết danh hiệu gốc, chỉ còn 16 danh hiệu riêng '
        '([title-art.md](../../../docs/remake/title-art.md#8-gắn-vào-game)).',
        '- **Tiền khoá**: game gốc có loại tiền thứ ba (món 41, bản trùng 44; tên gốc trong `data/items.json`): mua đồ '
        'ra đồ khoá giao dịch, trả phí Pháp sư, đập trứng. Bản làm lại đã bỏ, chỉ còn Xu (40) và Kim (42); mọi chỗ game '
        'gốc trả hay phát loại tiền đó nay là Xu. Trang này gọi nó là "tiền khoá", kể cả trong tên món và lời trích của '
        'game gốc.',
        '',
        '## Tóm tắt theo loại',
        '',
        '| Loại | Còn dùng | Ngừng dùng | Server có | Server dùng được |',
        '|---|---|---|---|---|',
    ]
    by_type = {}
    for g in game:
        by_type.setdefault(g['type'], []).append(g)
    usable_keys = ('equip', 'use', 'repair', 'stone', 'charm', 'transmute')
    for t in sorted(by_type):
        gs = by_type[t]
        act = [g for g in gs if not dead(g)]
        have = [g for g in act if SERVER_ID.get(g['id'], g['id']) in items or g['id'] in MONEY]
        usable = [g for g in have if g['id'] in MONEY or SERVER_ID.get(g['id'], g['id']) in opens or any(
            k in items.get(SERVER_ID.get(g['id'], g['id']), {}) and items[SERVER_ID.get(g['id'], g['id'])].get(k)
            for k in usable_keys)]
        lines.append(f'| {t} {types[str(t)]} | {len(act)} | {len(gs) - len(act)} | {len(have)} | {len(usable)} |')
    lines.append('')

    status = {g['id']: investigation(g, meanings, feats, obs) for g in active}
    lines += ['## Tình trạng điều tra', '',
              'Mỗi món còn dùng một trong các mức: ' + ', '.join(ICON.values()) + '. Tên, loại, cấp mặc, giới tính, '
              'xếp chồng, độ bền của mọi món đã đúng với bảng `it1` của game; mức dưới đây là phần **công dụng và số** '
              '(chỉ số trang bị, hiệu quả, bảng quà). "Đo" là số thấy trên game thật (gói tin, log); "tài liệu" là Cẩm '
              'nang hay code client; "mô tả" là chữ mô tả của món, chưa kiểm.', '',
              '| Loại | ' + ' | '.join(ICON.values()) + ' |', '|---|' + '---|' * len(ICON)]
    for t in sorted(by_type):
        act = [g for g in by_type[t] if not dead(g)]
        if act:
            n = {k: sum(status[g['id']][0] == k for g in act) for k in ICON}
            lines.append(f'| {t} {types[str(t)]} | ' + ' | '.join(str(n[k] or '') for k in ICON) + ' |')
    n = {k: sum(v[0] == k for v in status.values()) for k in ICON}
    lines.append('| **Tổng** | ' + ' | '.join(f'**{n[k]}**' for k in ICON) + ' |')
    lines.append('')
    for k in ('none', 'desc', 'part', 'class'):
        gs = [g for g in active if status[g['id']][0] == k]
        if gs:
            lines.append(f'**{ICON[k]}** ({len(gs)}): ' + ', '.join(
                f'{SERVER_ID.get(g["id"], g["id"])} {g["name"]}' for g in gs))
            lines.append('')
    nf = features.get('_summary', {}).get('not_found')
    if nf:
        lines += ['**Chỉ đo trên game thật mới biết:**', ''] + [f'- {cell(x)}' for x in nf] + ['']

    lines += CLIENT_ACTIONS.splitlines() + ['']

    for t in sorted(by_type):
        act = [g for g in by_type[t] if not dead(g)]
        if not act:
            continue
        lines += [f'## {t} {types[str(t)]}', '']
        if t in EQUIP:
            lines += ['| Mã | Tên | Cấp | Giới tính | Độ bền | Chỉ số trên server | Điều tra | Server |',
                      '|---|---|---|---|---|---|---|---|']
            for g in act:
                sid = SERVER_ID.get(g['id'], g['id'])
                it = items.get(sid)
                eq = (it or {}).get('equip', {})
                stats = ', '.join(f'{STAT_VI.get(k, k)} {v}' for k, v in eq.items()
                                  if k not in ('slot', 'level', 'gender', 'durability'))
                desc = f' — {g["desc"]}' if g['desc'] else ''
                lines.append(f'| {sid} | {cell(g["name"] + desc)} | {g["level"]} | {GENDER.get(g["gender"], "")} | '
                             f'{g["durability"]} | {cell(stats)} | {ICON[status[g["id"]][0]]} {cell(status[g["id"]][1])} | {cell(server_status(sid, it, drops, welfare_ids, shop_ids, opens, lucky))} |')
        else:
            lines += ['| Mã | Tên | Xếp chồng | Ý nghĩa, cách dùng | Có được ở đâu | Hệ thống | Điều tra | Server |',
                      '|---|---|---|---|---|---|---|---|']
            for g in act:
                sid = SERVER_ID.get(g['id'], g['id'])
                m = meanings.get(str(g['id']), {})
                meaning = m.get('meaning') or g['desc']
                label = m.get('label', '[Mô tả game]' if g['desc'] else '')
                if g['id'] in MONEY:
                    srv = 'tiền (ví), không phải món trong túi'
                elif g['id'] == OLD_MONEY:
                    srv = 'không có: loại tiền này đã bỏ, mọi chỗ game gốc trả hay phát nó nay là Xu'
                else:
                    srv = server_status(sid, items.get(sid), drops, welfare_ids, shop_ids, opens, lucky)
                lines.append(f'| {sid} | {cell(g["name"])} | {g["stack"]} | {cell(meaning)} {label} | '
                             f'{cell(m.get("obtain", ""))} | {cell(m.get("system", ""))} | '
                             f'{ICON[status[g["id"]][0]]} {cell(status[g["id"]][1])} | {cell(srv)} |')
        lines.append('')

    lines += ['## Tính năng chi tiết theo nhóm', '',
              'Số đo và chữ đọc từ code cho các nhóm chưa có trên server (`tools/item-features.json`). Mỗi dòng: nhãn '
              'và bằng chứng. Nhãn [Code] là đọc tĩnh từ binary client 1.1.2.', '']
    for key, grp in features.items():
        if key.startswith('_'):
            continue
        lines += [f'### {cell(key)}: {cell(grp.get("name", ""))}', '']
        for f in grp.get('features', []):
            lines.append(f'- **{cell(f.get("what", ""))}**: {cell(f.get("value", ""))} {f.get("label", "")} '
                         f'({cell(f.get("evidence", ""))})')
        lines.append('')

    lines += ['## Món ngừng dùng', '',
              'Game gốc đánh dấu "Ngừng dùng" trong tên hay mô tả; server không khai các món này.', '']
    for t in sorted(by_type):
        gone = [g for g in by_type[t] if dead(g)]
        if gone:
            lines.append(f'- **{types[str(t)]}** ({len(gone)}): ' + ', '.join(f'{g["id"]} {g["name"]}' for g in gone))
    q = meanings.get('_summary', {}).get('open_questions')
    if q:
        lines += ['', '## Câu hỏi còn mở', '']
        lines += [f'- {cell(x)}' for x in q]
    OUT.write_text(legacy('\n'.join(lines) + '\n'))
    print(f'{OUT.relative_to(SERVER)}: {len(game)} món')


if __name__ == '__main__':
    main()
