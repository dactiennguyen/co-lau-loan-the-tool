"""Ghép nhân vật từ tấm .meta v3 (docs/app/character-sprites.md) để xem đồ: compose(lớp, động tác, bước, tỉ lệ) -> RGBA khung 168 × 162 + lề 60."""
import struct
from pathlib import Path
from PIL import Image
G = Path('/Volumes/D/TEST/co-lau-loan-the/games/Assets/GameAssets/characters')
M = 60
_cache = {}
EXTRA = []   # thư mục tấm mới (gear_sheet.py), tìm trước thư mục game

def meta(n):
    if n in _cache: return _cache[n]
    d = next((e for e in EXTRA if (e / f'{n}.png').exists()), None) or (G if (G / f'{n}.png').exists() else G.parent / 'weapons')
    b = (d / f'{n + 99}.meta.bytes').read_bytes()
    o = 0
    def r(fmt):
        nonlocal o
        v = struct.unpack_from('>' + fmt, b, o); o += struct.calcsize('>' + fmt); return v
    ver, = r('B'); assert ver == 3, (n, ver)
    sid, w, h, kind = r('IHHB')
    nf, = r('H'); frames = [r('HHHH') for _ in range(nf)]
    na, = r('B'); acts = []
    for _ in range(na):
        idx, fw, fh, k = r('BHHB'); acts.append([r('Hhh') for _ in range(k)])
    img = Image.open(d / f'{n}.png').convert('RGBA')
    _cache[n] = (frames, acts, img, kind)
    return _cache[n]

def compose(layers, action=0, step=0, scale=1):
    out = Image.new('RGBA', (168 + 2 * M, 162 + 2 * M))
    for n in layers:
        frames, acts, img, _ = meta(n)
        st = acts[action][min(step, len(acts[action]) - 1)]
        f, dx, dy = st
        x, y, w, h = frames[f]
        if w == 0: continue
        out.alpha_composite(img.crop((x, y, x + w, y + h)), (dx + M, dy + M))
    if scale != 1: out = out.resize((out.width * scale, out.height * scale), Image.NEAREST)
    return out
