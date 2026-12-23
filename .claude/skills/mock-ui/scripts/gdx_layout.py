#!/usr/bin/env python3
"""libGDX scene2d sizes as the game computes them (1.1.2, Android MSDF path).

  gdx_layout.py font  <fnt> <size> [text]   cap/descent/line, Label prefH for 1..3 lines, text width
  gdx_layout.py button <art_up_w> [art_down_w] <label_w> [pad=28] [cell_min=100] [cell_extra=24]
  gdx_layout.py dialog <inner_w> <inner_h> [pad=10] [stage_w=1068] [stage_h=500] [min=100]

Rules (proven 02/12, docs/app/battle-screen.md#hộp-đầu-hàng):
- MSDF fonts are built at 48 px; com.a.sqa.a(int) 0x6b6948 sets scale = size/48 (float32).
- BitmapFontData: capHeight = height of the first of 'MNBDCEFKAGHIJLOPQRSTUVWXYZ' − (padTop+padBottom);
  descent = min(yoffset-based bottom of glyphs) + padBottom. Label prefH = capHeight·s − 2·descent·s for one
  line, + lineHeight·s per extra line; Table rounds sizes up (ceil).
- sqd.b() 0x6c84fc (com.a.sqa fonts) = (int)(lineHeight·s·1.2); sqd.a draws text at y − 4.
- Button.getPrefWidth (jadx Button.java:212) = max(label + 9-patch pads, up art minW, down art minW).
  NinePatchDrawable min size = full texture size unless the skin calls setMinSize (only window_bg: 100×100).
- Dialog.initialize: contentTable (row 0, col 0) + buttonTable (row 1, col 0), defaults().space(6).
  Anything added with dialog.add() lands in row 1, col 1 → +6 left, +6 top (empty column/row still spaced).
- Position = Math.round((stage − size) × 0.5); libGDX y is up: top_ydown = stage_h − y − h.
"""
import re, sys, struct


def f32(v):
    return struct.unpack('<f', struct.pack('<f', v))[0]


def load_fnt(path):
    L = open(path, encoding='utf-8', errors='replace').read().splitlines()
    pad = [int(x) for x in re.search(r'padding=(\S+)', L[0]).group(1).split(',')]
    top, right, bottom, left = pad
    lh = int(re.search(r'lineHeight=(\d+)', L[1]).group(1))
    base = int(re.search(r'base=(\d+)', L[1]).group(1))
    g, desc = {}, 0
    for l in L:
        if not l.startswith('char '):
            continue
        d = {k: int(v) for k, v in re.findall(r'(\w+)=(-?\d+)', l)}
        w, h = d['width'], d['height']
        g[d['id']] = (w, h, d['xadvance'], d['xoffset'])
        if w > 0 and h > 0:
            desc = min(-(h + d['yoffset']) + base, desc)
    desc += bottom
    cap = next(g[ord(c)][1] for c in 'MNBDCEFKAGHIJLOPQRSTUVWXYZ' if ord(c) in g) - (top + bottom)
    return dict(lineHeight=lh, base=base, capHeight=cap, descent=desc, padLeft=left, padRight=right, glyphs=g)


def text_width(m, text, s):
    w = 0.0
    for ch in text:
        gl = m['glyphs'].get(ord(ch))
        if gl:
            w += gl[2] * s
    return f32(w)


def cmd_font(a):
    m = load_fnt(a[0]); size = float(a[1]); s = f32(size / 48)
    cap, desc, line = f32(m['capHeight'] * s), f32(m['descent'] * s), f32(m['lineHeight'] * s)
    print('scale=%.8f cap=%.6f descent=%.6f lineHeight=%.6f sqd.b()=%d' % (s, cap, desc, line, int(line * 1.2)))
    for n in (1, 2, 3):
        h = f32(cap - 2 * desc + (n - 1) * line)
        print('Label prefH %d line(s) = %.6f → table ceil %d' % (n, h, -(-h // 1)))
    if len(a) > 2:
        print('text width "%s" = %.4f' % (a[2], text_width(m, a[2], s)))


def cmd_button(a):
    v = [float(x) for x in a]
    up, down, label = (v[0], v[1], v[2]) if len(v) >= 3 else (v[0], 0, v[1])
    pad = v[3] if len(v) > 3 else 28
    cmin = v[4] if len(v) > 4 else 100
    extra = v[5] if len(v) > 5 else 24
    pref = max(label + pad, up, down)
    print('prefW=%.2f cell=max(%g, pref+%g)=%.2f' % (pref, cmin, extra, max(cmin, pref + extra)))


def cmd_dialog(a):
    v = [float(x) for x in a]
    iw, ih = v[0], v[1]
    pad = v[2] if len(v) > 2 else 10
    sw = v[3] if len(v) > 3 else 1068
    sh = v[4] if len(v) > 4 else 500
    mn = v[5] if len(v) > 5 else 100
    w = max(mn, pad + 6 + iw + pad); h = max(mn, pad + 6 + ih + pad)
    x = int(f32((sw - w) * 0.5) + 0.5); y = int(f32((sh - h) * 0.5) + 0.5)
    print('dialog %gx%g at x=%d y_up=%d top_ydown=%g; inner at (+%g, +%g)' % (w, h, x, y, sh - y - h, pad + 6, pad + 6))


if __name__ == '__main__':
    if len(sys.argv) < 3:
        print(__doc__); sys.exit(1)
    {'font': cmd_font, 'button': cmd_button, 'dialog': cmd_dialog}[sys.argv[1]](sys.argv[2:])
