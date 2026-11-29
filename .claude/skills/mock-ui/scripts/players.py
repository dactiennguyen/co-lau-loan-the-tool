#!/usr/bin/env python3
"""What real players look like: parse every s2c/1167 (player appears) record in captures/**/*.jsonl.

    players.py [--max-level N] [--gender M|F] [--tally | --colours]

Per player: level, gender (by face sheet group), gear graphics [hat, outfit, weapon] (0 = slot empty, the
game then draws the default outfit 79800 male / 79900 female and the wooden sword 89900, as read from
com.mh.sqbr in the native code with native.py), face and hair sheets. Use it before
claiming what a character "wears": e.g. players of level 1-4 all have gear [0, 0, 0].
`--tally` counts gear per gender and slot instead of listing players. `--colours` prints the hair and skin
colour tables (server index -> ARGB, "keep" = the source palette = no recolour): the option lists of the
character creation screen.
Run from the repo root with /usr/bin/python3 (no extra packages).
"""
import argparse
import collections
import glob
import json
import struct

FEMALE_FACES = {60000, 60100, 60200, 60800, 60900}


class R:
    def __init__(self, b): self.b, self.o = b, 0
    def u8(self): v = self.b[self.o]; self.o += 1; return v
    def u16(self): v = struct.unpack_from('>H', self.b, self.o)[0]; self.o += 2; return v
    def i32(self): v = struct.unpack_from('>i', self.b, self.o)[0]; self.o += 4; return v
    def raw(self): n = self.i32(); v = self.b[self.o:self.o + n]; self.o += n; return v
    def str(self): return self.raw().decode('utf-8', 'replace')


COLOURS = {}


def appearance(r):
    head = [r.i32(), r.i32(), r.i32()]          # [3, hairSheet, 0]
    r.u8(); r.raw(); hair_index = r.i32(); hair_palette = r.raw()   # source palette, then chosen index + palette
    face = r.i32(); r.u8()
    [r.i32() for _ in range(10)]                # 2 x [faceIndex, 12, 1, 2, 3]
    body = r.i32()
    assert body == 99000, body
    skins = [(r.i32(), r.raw()) for _ in range(r.u8())]   # skin: source palette, then chosen index + palette
    COLOURS.setdefault('hair', {}).setdefault(hair_index, set()).add(hair_palette)
    if len(skins) > 1:
        COLOURS.setdefault('skin', {}).setdefault(skins[1][0], set()).add(skins[1][1])
    return head[1], face


def record(r, new):
    r.u8(); name = r.str(); r.i32(); r.str(); r.u8(); r.u8()
    ints = [r.i32() for _ in range(5)]          # ints[0] = level
    r.u16(); r.i32(); r.i32()
    gear = [r.i32() for _ in range(6)]          # [hat, outfit, weapon, ...]
    if new: r.u8(); r.u8()                      # 1.1.x adds two bytes
    hair, face = appearance(r)
    return name, ints[0], gear[:3], hair, face


def load():
    seen = {}
    for f in glob.glob('captures/**/*.jsonl', recursive=True):
        for line in open(f, errors='replace'):
            if '"op":1167' not in line.replace(' ', ''):
                continue
            try:
                d = json.loads(line)
            except ValueError:
                continue
            if d.get('kind') != 's2c' or d.get('op') != 1167 or not d.get('hex'):
                continue
            b = bytes.fromhex(d['hex'])
            for new in (True, False):
                try:
                    name, level, gear, hair, face = record(R(b), new)
                    seen[name] = (level, 'F' if face in FEMALE_FACES else 'M', gear, hair, face, f)
                    break
                except Exception:
                    pass
    return seen


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--max-level', type=int, default=999)
    ap.add_argument('--gender', choices=['M', 'F'])
    ap.add_argument('--tally', action='store_true')
    ap.add_argument('--colours', action='store_true')
    a = ap.parse_args()
    rows = [(lv, n, g, gear, hair, face, f) for n, (lv, g, gear, hair, face, f) in load().items()
            if lv <= a.max_level and (a.gender is None or g == a.gender)]
    rows.sort()
    print(f'{len(rows)} players')
    if a.colours:
        for kind in ('hair', 'skin'):
            print(kind)
            for index in sorted(COLOURS.get(kind, {})):
                pals = COLOURS[kind][index]
                print(f'  {index:>2}', ', '.join(p.hex() if len(p) == 4 else f'keep({len(p) // 4})' for p in pals))
        return
    if a.tally:
        t = collections.defaultdict(collections.Counter)
        for lv, n, g, gear, hair, face, f in rows:
            for slot, v in zip(('hat', 'outfit', 'weapon'), gear):
                t[(g, slot)][v] += 1
        for k in sorted(t):
            print(k, t[k].most_common(10))
        return
    for lv, n, g, gear, hair, face, f in rows:
        print(f'lv{lv:>3} {g} {n:<16} gear={gear} hair={hair} face={face}  ({f.split("/")[1]})')


if __name__ == '__main__':
    main()
