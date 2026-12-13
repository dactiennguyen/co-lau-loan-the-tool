"""Đọc .meta v3 của tấm cải trang 1.2.1 (140x99) và ghép khung."""
import struct
from pathlib import Path
from PIL import Image
SRC = Path('/Volumes/D/TEST/co-lau-loan-the/captures/apk-1.2.1-vc11/assets/decoded')

def meta(n, path=None):
    b = Path(path or SRC / f'{n + 99}.meta.raw').read_bytes()
    p = [0]
    def r(fmt):
        v = struct.unpack_from('>' + fmt, b, p[0]); p[0] += struct.calcsize('>' + fmt); return v
    ver, = r('B'); sheet, = r('I'); w, h = r('HH'); kind, = r('B'); n_, = r('H')
    frames = [r('HHHH') for _ in range(n_)]
    na, = r('B'); acts = []; hdr = []
    for _ in range(na):
        order, fw, fh, k = r('BHHB'); hdr.append((order, fw, fh))
        acts.append([r('Hhh') for _ in range(k)])
    assert p[0] == len(b), (p[0], len(b))
    return dict(ver=ver, sheet=sheet, w=w, h=h, kind=kind, frames=frames, acts=acts, hdr=hdr)

def frame_img(sheet_img, fr):
    x, y, w, h = fr
    return sheet_img.crop((x, y, x + w, y + h))

def pose(n, a, s, img=None, m=None):
    m = m or meta(n); img = img or Image.open(SRC / f'{n}.dat.png').convert('RGBA')
    fi, dx, dy = m['acts'][a][s]
    c = Image.new('RGBA', (168, 162))
    if m['frames'][fi][2]:
        c.alpha_composite(frame_img(img, m['frames'][fi]), (dx, dy))
    return c

if __name__ == '__main__':
    import sys
    for n in map(int, sys.argv[1:]):
        m = meta(n)
        print(n, m['w'], m['h'], 'kind', m['kind'], 'frames', len(m['frames']))
        print('  sizes', [f[2:] for f in m['frames']])
        for i, a in enumerate(m['acts']): print('  act', i, a)

def write_meta(m, path):
    out = struct.pack('>BIHHBH', 3, m['sheet'], m['w'], m['h'], m['kind'], len(m['frames']))
    for f in m['frames']: out += struct.pack('>HHHH', *f)
    out += struct.pack('>B', len(m['acts']))
    for (order, fw, fh), steps in zip(m['hdr'], m['acts']):
        out += struct.pack('>BHHB', order, fw, fh, len(steps))
        for s in steps: out += struct.pack('>Hhh', *s)
    Path(path).write_bytes(out)
