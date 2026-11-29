#!/usr/bin/env python3
"""Zoom the same region of a game screenshot and a Unity mock side by side, and sample pixels along a line.

    zoom.py GAME.png MOCK.png X,Y,W,H OUT.png [--zoom 3] [--offset auto|N] [--col X | --row Y]

X,Y,W,H are in mock pixels (the game area). `--offset auto` finds the phone's black cutout on the left of
GAME (93 px on the 2400x1080 test phone) and shifts the game crop by it. `--col X` / `--row Y` print the
RGB of both images along that column / row inside the box (every 2 px): use it to measure border
thickness, bar heights and colours ("game bar 73 px vs mock 46 px" -> scale the 9-slice multiplier).
"""
import argparse
from PIL import Image


def left_bar(im, threshold=10):
    g = im.convert("L")
    px = g.load()
    w, h = g.size
    x = 0
    while x < w - 1 and all(px[x, y] < threshold for y in range(0, h, max(1, h // 60))):
        x += 1
    return x


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("game")
    ap.add_argument("mock")
    ap.add_argument("box")
    ap.add_argument("out")
    ap.add_argument("--zoom", type=int, default=3)
    ap.add_argument("--offset", default="auto")
    ap.add_argument("--col", type=int)
    ap.add_argument("--row", type=int)
    a = ap.parse_args()
    g = Image.open(a.game).convert("RGB")
    m = Image.open(a.mock).convert("RGB")
    dx = left_bar(g) if a.offset == "auto" else int(a.offset)
    x, y, w, h = map(int, a.box.split(","))
    gc = g.crop((x + dx, y, x + dx + w, y + h))
    mc = m.crop((x, y, x + w, y + h))
    z = a.zoom
    out = Image.new("RGB", (w * z * 2 + 8, h * z), (255, 0, 255))
    out.paste(gc.resize((w * z, h * z), Image.NEAREST), (0, 0))
    out.paste(mc.resize((w * z, h * z), Image.NEAREST), (w * z + 8, 0))
    out.save(a.out)
    print(f"wrote {a.out} (left: game, shifted {dx} px; right: mock)")
    if a.col is not None:
        for yy in range(y, y + h, 2):
            print(f"y={yy}", g.getpixel((a.col + dx, yy)), m.getpixel((a.col, yy)))
    if a.row is not None:
        for xx in range(x, x + w, 2):
            print(f"x={xx}", g.getpixel((xx + dx, a.row)), m.getpixel((xx, a.row)))


if __name__ == "__main__":
    main()
