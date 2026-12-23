#!/usr/bin/env python3
"""Put a real game screenshot and a Unity mock of the same screen side by side.

    compare.py GAME.png MOCK.png OUT.png [--crop auto|none|x,y,w,h] [--width 1400]

Output: three rows at the same scale - game, mock, and a 50/50 overlay (misplaced elements show as ghosts),
each labelled. `--crop auto` (default) trims the black notch/cutout bars of the phone screenshot, so a
2400x1080 shot becomes the 2307x1080 game area that UiMock renders by default.
Needs Pillow (macOS /usr/bin/python3 has it).
"""
import argparse
from PIL import Image, ImageDraw, ImageFont


def trim_black(im, threshold=10):
    g = im.convert("L")
    w, h = g.size
    px = g.load()
    def dark_col(x):
        return all(px[x, y] < threshold for y in range(0, h, max(1, h // 60)))
    def dark_row(y):
        return all(px[x, y] < threshold for x in range(0, w, max(1, w // 60)))
    left = 0
    while left < w - 1 and dark_col(left): left += 1
    right = w
    while right > left + 1 and dark_col(right - 1): right -= 1
    top = 0
    while top < h - 1 and dark_row(top): top += 1
    bottom = h
    while bottom > top + 1 and dark_row(bottom - 1): bottom -= 1
    return im.crop((left, top, right, bottom)), (left, top, right - left, bottom - top)


BAR = 40


def label(im, text):
    """Image with a black caption bar above it (so the label never hides a corner of the screen)."""
    out = Image.new("RGB", (im.width, im.height + BAR), (0, 0, 0))
    out.paste(im, (0, BAR))
    d = ImageDraw.Draw(out)
    try:
        font = ImageFont.truetype("/System/Library/Fonts/Supplemental/Arial.ttf", 26)
    except OSError:
        font = ImageFont.load_default()
    d.text((8, 6), text, fill=(255, 255, 0), font=font)
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("game")
    ap.add_argument("mock")
    ap.add_argument("out")
    ap.add_argument("--crop", default="auto")
    ap.add_argument("--width", type=int, default=1400)
    a = ap.parse_args()

    game = Image.open(a.game).convert("RGB")
    if a.crop == "auto":
        game, box = trim_black(game)
        print("game area", box)
    elif a.crop != "none":
        x, y, w, h = map(int, a.crop.split(","))
        game = game.crop((x, y, x + w, y + h))
    mock = Image.open(a.mock).convert("RGB")

    W = a.width
    H = round(W * game.height / game.width)
    if abs(mock.width / mock.height - game.width / game.height) > 0.02:
        print(f"warning: aspect differs (game {game.width}x{game.height}, mock {mock.width}x{mock.height}); mock stretched")
    g = game.resize((W, H), Image.LANCZOS)
    m = mock.resize((W, H), Image.LANCZOS)
    overlay = Image.blend(g, m, 0.5)
    rows = [label(g, "game: " + a.game.split("/")[-1]), label(m, "mock: " + a.mock.split("/")[-1]), label(overlay, "overlay 50/50")]
    sheet = Image.new("RGB", (W, (H + BAR) * 3), (0, 0, 0))
    for i, r in enumerate(rows):
        sheet.paste(r, (0, i * (H + BAR)))
    sheet.save(a.out)
    print("wrote", a.out)


if __name__ == "__main__":
    main()
