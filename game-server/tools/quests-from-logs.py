#!/usr/bin/env python3
"""Dựng lại chuỗi nhiệm vụ chính của game gốc thành data/quests.json (ở gốc repo).

Nguồn (chỉ có trên máy, không nằm trong repo):
  - các gói s2c/39 (nhiệm vụ đang làm: tên, mô tả, mọi bước với tham số, số cần, NPC) trong captures/**/*.jsonl(.gz)
    và trong test/fixtures*.ts;
  - nhật ký của app trong cllt.db (bảng logs): "Nhiệm vụ N: tên; bước i/n: …", lời NPC ("NPC: …"), chuyển bước,
    "Đã diệt k/N", "Sát thương lên boss: k/N", "(NPC id)", "Xong nhiệm vụ X: phần thưởng".

Gói s2c/39 đúng hơn nhật ký nên được ưu tiên; nhật ký bù các bước, lời NPC và phần thưởng. Bước không thấy ở nguồn
nào ghi "kind": "unknown"; số suy ra (không đo) có "inferred": true.

    python3 game-server/tools/quests-from-logs.py [cllt.db ...]
"""
import collections as C
import gzip
import json
import re
import sqlite3
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DBS = [Path(p) for p in sys.argv[1:]] or [ROOT / 'captures/f3-2026-11-23/data/cllt.db', ROOT / 'app/cllt.db']


def parse_s2c39(b: bytes):
    """s2c/39 của APK 1.0.3–1.1.x: i32 mã; str tên; str mô tả; str loại; i32 bước; i32 tiến độ; i32 n; n × {i32 stt;
    str nội dung; i32 tham số; i32 cần; i32 NPC} (docs/app/events/10-quests.md#s2c-39). Bản 0.0.7 có thêm byte ở mỗi
    bước: không khớp thì bỏ."""
    o = 0

    def i32():
        nonlocal o
        v = struct.unpack('>i', b[o:o + 4])[0]
        o += 4
        return v

    def s():
        nonlocal o
        n = i32()
        if n < 0 or o + n > len(b):
            raise ValueError('chuỗi')
        v = b[o:o + n].decode()
        o += n
        return v

    q = {'id': i32(), 'name': s(), 'description': s(), 'type': s(), 'step': i32(), 'progress': i32(), 'steps': []}
    for _ in range(i32()):
        q['steps'].append({'i': i32(), 'text': s(), 'param': i32(), 'need': i32(), 'npc': i32()})
    if o != len(b):
        raise ValueError('thừa byte')
    return q


def packets():
    out = {}
    for f in sorted((ROOT / 'captures').rglob('*.jsonl*')):
        try:
            text = gzip.open(f, 'rt', errors='ignore').read() if f.suffix == '.gz' else f.read_text(errors='ignore')
        except OSError:
            continue
        if 's2c/39' not in text:
            continue
        for line in text.splitlines():
            if 's2c/39' not in line:
                continue
            try:
                j = json.loads(line)
                q = parse_s2c39(bytes.fromhex(j.get('payloadHex') or j.get('hex')))
                out.setdefault(q['id'], q)
            except Exception:
                pass
    for f in sorted((ROOT / 'test').glob('fixtures*.ts')):
        for _, h in re.findall(r'"s2c/39 (quest\d+)": "([0-9a-f]+)"', f.read_text()):
            try:
                q = parse_s2c39(bytes.fromhex(h))
                out.setdefault(q['id'], q)
            except Exception:
                pass
    return out


def logs():
    """Theo từng nick, theo thứ tự: bước đang làm, lời NPC, số cần, NPC, phần thưởng."""
    Q = C.defaultdict(lambda: {'names': C.Counter(), 'n': C.Counter(), 'reward': C.Counter(),
                               'steps': C.defaultdict(lambda: {k: C.Counter() for k in ('text', 'npc', 'need', 'say')})})
    name2id = {}
    for db in DBS:
        if not db.exists():
            continue
        con = sqlite3.connect(db)
        cur, last = None, None
        for user, t in con.execute("select username, text from logs where kind in ('quest','character') order by username, id"):
            if user != last:
                cur, last = None, user
            m = re.match(r'Nhiệm vụ (\d+): (.+?); bước (\d+)/(\d+): (.+)$', t, re.S)
            if m:
                q = int(m.group(1))
                Q[q]['names'][m.group(2)] += 1
                Q[q]['n'][int(m.group(4))] += 1
                name2id[m.group(2)] = q
                cur = [q, int(m.group(3))]
                Q[q]['steps'][cur[1]]['text'][m.group(5).strip()] += 1
                continue
            m = re.match(r'Xong nhiệm vụ (.+?): (.+)$', t)
            if m:
                q = name2id.get(m.group(1), cur[0] if cur else None)
                if q is not None:
                    Q[q]['reward'][m.group(2)] += 1
                cur = None
                continue
            if cur is None:
                continue
            q, st = cur
            S = Q[q]['steps'][st]
            m = re.match(r'.+\(NPC (\d+)\)$', t)
            if m and not t.startswith('NPC:'):
                S['npc'][int(m.group(1))] += 1
                continue
            m = re.match(r'NPC: (.+)$', t, re.S)
            if m:
                S['say'][m.group(1).strip()] += 1
                continue
            m = re.match(r'(?:Đã diệt|Sát thương lên boss:) (\d+)/(\d+)$', t)
            if m:
                S['need'][int(m.group(2))] += 1
                continue
            m = re.match(r'(?:Xong "(.+?)"|Server đã trả lời); bước tiếp: (.+)$', t, re.S)
            if m:
                cur = [q, st + 1]
                Q[q]['steps'][st + 1]['text'][m.group(2).strip()] += 1
    return Q


def classify(text, param, need, npc):
    """Loại bước từ chữ của bước (như bot TS, docs/app/events/10-quests.md#s2c-39)."""
    if text is None:
        return {'kind': 'unknown'}
    t = text
    if m := re.fullmatch(r'Đạt cấp độ (\d+)', t):
        return {'kind': 'level', 'level': int(m.group(1))}
    if t == 'Nâng điểm tiềm năng':
        return {'kind': 'stat'}
    if t == 'Sử dụng điểm kỹ năng':
        return {'kind': 'skill'}
    if m := re.fullmatch(r'Gây ([\d.]+) sát thương lên (.+)', t):
        return {'kind': 'damage', 'mob': m.group(2), 'amount': int(m.group(1).replace('.', '')), 'mob_type': param}
    if m := re.fullmatch(r'Tỷ thí với (.+)', t):
        return {'kind': 'duel', 'npc': npc, 'mob': m.group(1), 'mob_type': param}
    if m := re.fullmatch(r'Đánh bại (.+)', t):
        if npc is not None and npc >= 0:
            return {'kind': 'duel', 'npc': npc, 'mob': m.group(1), 'mob_type': param}
        return {'kind': 'kill', 'mob': m.group(1), 'count': need or 1, 'mob_type': param}
    if m := re.fullmatch(r'Tiêu diệt (?:(\d+) )?(.+)', t):
        return {'kind': 'kill', 'mob': m.group(2), 'count': need or int(m.group(1) or 1), 'mob_type': param}
    if m := re.fullmatch(r'(?:Trinh sát Thành|Trinh sát|Đến vùng đất|Đến) (.+)', t):
        return {'kind': 'reach', 'place': m.group(1), 'map_index': param}
    if m := re.fullmatch(r'(?:Nói chuyện với|Báo cáo với|Gặp|Bàn bạc với|Hỏi thăm) (.+?)(?: \(đường đi: .+\))?', t):
        return {'kind': 'talk', 'npc': npc, 'npc_name': m.group(1)}
    return {'kind': 'unknown'}


def reward(lines: C.Counter):
    """`exp, xu_khoa`, và các bộ đồ thưởng đã thấy (bộ nào hay gặp nhất trước)."""
    sets = C.Counter()
    exp = xu = None
    for line, n in lines.items():
        parts = [p.strip() for p in line.split(',')]
        for p in parts:
            if m := re.fullmatch(r'([\d.]+) kinh nghiệm', p):
                exp = int(m.group(1).replace('.', ''))
            elif m := re.fullmatch(r'([\d.]+) Xu khóa', p):
                xu = int(m.group(1).replace('.', ''))
        items = tuple(p for p in parts if not re.search(r'kinh nghiệm|Xu khóa', p))
        sets[items] += n
    return {'exp': exp, 'xu_khoa': xu, 'item_sets': [{'items': list(k), 'seen': v} for k, v in sets.most_common()]}


def main():
    P, L = packets(), logs()
    ids = sorted(set(P) | set(L))
    out = []
    for q in ids:
        pk, lg = P.get(q), L.get(q)
        n = len(pk['steps']) if pk else (lg['n'].most_common(1)[0][0] if lg and lg['n'] else 0)
        quest = {'id': q, 'name': pk['name'] if pk else lg['names'].most_common(1)[0][0],
                 'description': pk['description'] if pk else '', 'steps': [],
                 'source': {'s2c/39': bool(pk), 'log_lines': sum(lg['names'].values()) if lg else 0}}
        for i in range(1, n + 1):
            ps = pk['steps'][i - 1] if pk else None
            ls = lg['steps'].get(i) if lg else None
            text = ps['text'] if ps else (ls['text'].most_common(1)[0][0] if ls and ls['text'] else None)
            npc = ps['npc'] if ps else (ls['npc'].most_common(1)[0][0] if ls and ls['npc'] else None)
            need = ps['need'] if ps else (ls['need'].most_common(1)[0][0] if ls and ls['need'] else None)
            step = {'text': text, **classify(text, ps['param'] if ps else None, need, npc)}
            if ls and ls['say']:
                step['say'] = ls['say'].most_common(1)[0][0]
            out_step = {k: v for k, v in step.items() if v is not None}
            quest['steps'].append(out_step)
        if lg and lg['reward']:
            quest['reward'] = reward(lg['reward'])
        out.append(quest)
    dest = ROOT / 'data/quests.json'
    doc = {'source': 'captures/**/*.jsonl (s2c/39), test/fixtures*.ts, cllt.db logs of the app; '
                     'game-server/tools/quests-from-logs.py; docs/app/events/10-quests.md',
           'quests': out}
    dest.write_text(json.dumps(doc, ensure_ascii=False, indent=1) + '\n')
    unknown = sum(s['kind'] == 'unknown' for q in out for s in q['steps'])
    print(f'{len(out)} nhiệm vụ, {sum(len(q["steps"]) for q in out)} bước ({unknown} chưa biết) -> {dest}')


if __name__ == '__main__':
    main()
