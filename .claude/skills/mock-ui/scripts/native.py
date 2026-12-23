#!/usr/bin/env python3
"""Read constants out of the game's protected native code (libgdx-flashds.so, arm64).

The protector (native0) compiles most Java method bodies to arm64 in libgdx-flashds.so; jadx only shows
`native` stubs. The compiled functions keep readable symbols, e.g.
`native_jvm::classes::__ngen_com_mh_sqda_90::__ngen_native_a6(...)` = a method `a` of class com.mh.sqda,
and integer constants are still loaded with MOVZ/MOVK. That is enough to answer "which sheet / size / id
does this method use".

    native.py find  SO VALUE [VALUE...]     where each value is loaded, and in which Java method
    native.py consts SO PATTERN [--min N --max N]   constants loaded inside functions whose symbol matches PATTERN
    native.py dis   SO ADDRESS [--count N]  disassemble around an address (needs r2)
    native.py methods SO CLASS              compiled methods of a class (com.mh.sqda or com_mh_sqda), address, size

Examples (1.1.1 lib: captures/apk-1.1.1/arm64/lib/arm64-v8a/libgdx-flashds.so):
    native.py find $SO 79899 89999      -> com.mh.sqda.a(sqeq[]x6), com.mh.sqbr.a28 ...  (default outfit / sword)
    native.py consts $SO com_mh_sqda_90 --min 1000 --max 500000
    native.py dis $SO 0x84f0b4          -> mov w21,0x1381b ; cmp w8,1 ; orr w21,w21,0x64  (79899 or 79999 by gender)

Sheet files are named N.png with metadata (N+99).meta, and the code usually refers to the meta number
(79899 = sheet 79800). Small constants (< 1000) are mostly offsets, and values around 4000-30000 are often
string-pool offsets: read the disassembly before trusting a number. Symbols come from `r2 -c isj` (cached
next to this script's temp dir). For the build on the phone, pull split_config.arm64_v8a.apk with adb and
unzip lib/arm64-v8a/libgdx-flashds.so (read-only, no game interaction).
"""
import argparse
import bisect
import hashlib
import json
import os
import re
import struct
import subprocess
import tempfile


def words(data, start=0, size=None):
    size = len(data) - start if size is None else size
    size -= size % 4
    return struct.unpack_from('<%dI' % (size // 4), data, start)


def loads(ws, base):
    """(address, value, register) for every MOVZ (+ following MOVK lsl 16 on the same register)."""
    out = []
    for i, w in enumerate(ws):
        if (w & 0x7FE00000) != 0x52800000 or ((w >> 21) & 3) != 0:
            continue
        rd, v = w & 31, (w >> 5) & 0xFFFF
        for w2 in ws[i + 1:i + 4]:
            if (w2 & 0x7FE00000) == 0x72A00000 and (w2 & 31) == rd:
                v |= ((w2 >> 5) & 0xFFFF) << 16
                break
        out.append((base + i * 4, v, rd))
    return out


def symbols(so):
    key = hashlib.sha1((os.path.abspath(so) + str(os.path.getsize(so))).encode()).hexdigest()[:12]
    cache = os.path.join(tempfile.gettempdir(), f'native-syms-{key}.json')
    if not os.path.exists(cache):
        raw = subprocess.run(['r2', '-q', '-c', 'isj', so], capture_output=True, text=True, check=True).stdout
        with open(cache, 'w') as f:
            f.write(raw)
    d = json.load(open(cache))
    syms = sorted((s['vaddr'], s.get('size', 0), s.get('demname') or s.get('name', ''))
                  for s in d if s.get('type') == 'FUNC' and s.get('vaddr'))
    return syms


def java_name(sym):
    m = re.search(r'__ngen_(com_[a-z0-9_]+?)_\d+::__ngen_native_([A-Za-z0-9_]+?)\d*\(', sym)
    if not m:
        return sym[:100]
    return m.group(1).replace('_', '.') + '.' + m.group(2) + '()'


def owner(syms, addrs, a):
    i = bisect.bisect_right(addrs, a) - 1
    if i < 0:
        return '?'
    v, size, name = syms[i]
    return f'{java_name(name)}  [{hex(v)}]' if size == 0 or a < v + size else '?'


def main():
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest='cmd', required=True)
    f = sub.add_parser('find'); f.add_argument('so'); f.add_argument('values', nargs='+', type=lambda x: int(x, 0))
    c = sub.add_parser('consts'); c.add_argument('so'); c.add_argument('pattern')
    c.add_argument('--min', type=int, default=1000); c.add_argument('--max', type=int, default=10_000_000)
    d = sub.add_parser('dis'); d.add_argument('so'); d.add_argument('address', type=lambda x: int(x, 0))
    d.add_argument('--count', type=int, default=30)
    m = sub.add_parser('methods'); m.add_argument('so'); m.add_argument('cls')
    a = ap.parse_args()

    if a.cmd == 'dis':
        out = subprocess.run(['r2', '-q', '-a', 'arm', '-b', '64', '-c', f's {a.address - 0x30}; pd {a.count}', a.so],
                             capture_output=True, text=True).stdout
        print(re.sub(r'\x1b\[[0-9;]*m', '', out))
        return

    data = open(a.so, 'rb').read()
    syms = symbols(a.so)
    addrs = [s[0] for s in syms]
    if a.cmd == 'methods':
        key = '__ngen_' + a.cls.replace('.', '_') + '_'
        for v0, size, name in syms:
            if key in name:
                sig = name[name.find('::__ngen_native_') + 16:] if '::__ngen_native_' in name else name
                print(f'{hex(v0)}  {size:>6}  {sig[:110]}')
        return
    if a.cmd == 'find':
        want = set(a.values)
        for addr, v, rd in loads(words(data), 0):
            if v in want:
                print(f'{v:>8}  {hex(addr)}  {owner(syms, addrs, addr)}')
    else:
        rx = re.compile(a.pattern)
        for v0, size, name in syms:
            if not size or not rx.search(name):
                continue
            vals = sorted({v for _, v, _ in loads(words(data, v0, size), v0) if a.min <= v <= a.max})
            print(java_name(name), hex(v0), vals)


if __name__ == '__main__':
    main()
