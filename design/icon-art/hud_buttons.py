"""The three round HUD buttons of the map (attack, jump, switch target), each with its pressed picture.

Drawn by Codex (gpt-6.3-astra) as whole buttons, 3 x 2 on flat magenta: prompts nut_tron_prompt_{p,q}.txt, in.png = the six
buttons of the HUD enlarged to 420 px. This script cuts them and writes them into the game.

  python3.13 hud_buttons.py DIR      DIR/SHEET/out.png -> games/Assets/GameAssets (same names and sizes, .meta kept)
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
from cards import GA

# sheet, button on it (from the top left), gamma inside the ring (< 1 lifts the symbol), normal + pressed picture, size, margin
BUTTONS = [
    ('q1', 4, 0.92, 'unclassified/a04', 'unclassified/a09', 200, 2),
    ('p2', 5, 0.78, 'ui/btn_jump', 'ui/btn_jump_down', 144, 1),
    ('q2', 6, 0.80, 'unclassified/a10', 'unclassified/a11', 88, 1),
]
N = 400
OUTLINE = np.array([28, 12, 10])
Y, X = np.mgrid[:N, :N]
R = np.hypot(X - (N - 1) / 2, Y - (N - 1) / 2)


def cut(sheet, number, gamma):
    im = Image.open(sheet).convert('RGB')
    a = np.asarray(im).astype(int)
    solid = ~((a[..., 0] > 150) & (a[..., 2] > 150) & (a[..., 1] < 110))
    lab, _ = nd.label(nd.binary_fill_holes(nd.binary_opening(solid, iterations=3)))
    box = [s for i, s in enumerate(nd.find_objects(lab)) if (lab[s] == i + 1).sum() > 20000]
    box.sort(key=lambda s: (s[0].start + s[0].stop > im.height, s[1].start))
    y, x = box[number - 1]
    inner = im.crop((x.start + 2, y.start + 2, x.stop - 2, y.stop - 2)).resize((N - 4, N - 4), Image.LANCZOS)
    b = Image.new('RGB', (N, N), (25, 14, 10))
    b.paste(inner, (2, 2))
    q = np.asarray(b).astype(float)
    t = np.clip((R - 193) / 2, 0, 1)[..., None]         # the outermost 5 px are outline: no magenta of the background left
    q = q * (1 - t) + OUTLINE * t
    t = np.clip((160 - R) / 8, 0, 1)[..., None]
    q = q * (1 - t) + 255 * (q / 255) ** gamma * t
    mask = Image.new('L', (N * 4, N * 4), 0)
    ImageDraw.Draw(mask).ellipse((4, 4, N * 4 - 5, N * 4 - 5), fill=255)
    out = Image.fromarray(q.round().clip(0, 255).astype(np.uint8)).convert('RGBA')
    out.putalpha(mask.resize((N, N), Image.LANCZOS))
    return out


if __name__ == '__main__':
    for sheet, number, gamma, up, down, size, margin in BUTTONS:
        b = cut(Path(sys.argv[1]) / sheet / 'out.png', number, gamma)
        out = Image.new('RGBA', (size, size))
        out.paste(b.resize((size - 2 * margin,) * 2, Image.LANCZOS), (margin, margin))
        dark = np.asarray(out).copy()
        dark[..., :3] = (dark[..., :3] * 0.5).round()   # pressed = half as bright, like the other buttons of the HUD
        for key, im in ((up, out), (down, Image.fromarray(dark))):
            path = GA / f'{key}.png'
            assert Image.open(path).size == im.size, path
            im.save(path, optimize=True)
            print(key, im.size, im.getbbox())
