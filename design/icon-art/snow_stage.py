"""Người tuyết lớn dần của cửa sổ sự kiện Noel: ui/snow_stage_0 ... 4, 256x256 nền trong suốt.

  python3.13 snow_stage.py prep        raw/noel_stage/in.png (người tuyết đã chọn cho icon) + prompt.txt
  ./run.sh noel_stage 1 noel_stage 2
  python3.13 snow_stage.py cut LẦN     out/noel_stage/LẦN_1..5.png + board_LẦN.png
  python3.13 icon.py install noel_stage LẦN N ui/snow_stage_{N-1}

Cả năm hình trên một tấm, thu cùng một tỉ lệ, cùng đường đất, cùng tâm (tâm quả cầu dưới)."""
import sys
import numpy as np
from PIL import Image
import icon
from icon import HERE, KEYS, OBJECT_STYLE

JOB, N, GROUND, TOP = 'noel_stage', 256, 246, 8
RAW, OUT = HERE / 'raw' / JOB, HERE / 'out' / JOB


def prep():
    RAW.mkdir(parents=True, exist_ok=True)
    c = Image.new('RGBA', icon.SHEET, KEYS['green'] + (255,))
    man = icon.pieces('noel_1', 2)[0]
    man = man.resize((round(man.width * 440 / man.height), 440), Image.LANCZOS)
    c.alpha_composite(man, (1280 - man.width // 2, 990 - 440))
    c.convert('RGB').save(RAW / 'in.png')
    (RAW / 'prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png shows one snowman icon of a 2D mobile RPG in the lower right cell, on a flat green #00FF00 background. It is the reference for the hand: outline, colours, hat, scarf, face. Keep it as it is.

Draw a NEW sheet on a regular grid of 3 columns and 2 rows, filled row by row from the top left: the SAME snowman being built in five steps. Cells 1 to 5 hold the steps, cell 6 is the reference. All five steps are drawn in exactly the same scale, seen straight from the front, centred in their cell, standing on the same ground line of their row (about 45 px above the bottom of the cell). Put one step on top of the other and they match: the bottom snowball has exactly the same size, shape and place in steps 2, 3, 4 and 5.

1. a low heap of loose white snow, about 250 px wide and 95 px high, made of three or four soft lumps, nothing else;
2. one big packed snowball, about 220 px wide, with a narrow strip of loose snow at its foot;
3. the same big snowball and strip of snow, with a second, smaller snowball (about 160 px wide) set on top of it;
4. the same two snowballs, now with a third ball as the head (about 125 px wide): two black coal eyes, an orange carrot nose, a small smile of black coal dots, three black coal buttons on the middle and lower ball, and two brown twig arms from the middle ball, raised a little;
5. exactly step 4, now also wearing a red Santa hat with a white fur band and a white ball at its tip folded to the right, and a thick red scarf around the neck with one end hanging in front. Finished and happy. From the ground to the top of the hat about 420 px.

{OBJECT_STYLE}

THESE POINTS WIN OVER STYLE:
- outline equally thick in all five steps and on the reference, about 7 px;
- snow is truly white at the upper left with ONE soft blue-grey shadow at the lower right of each ball; no hard shine, no sparkles, no texture;
- nothing else: no ground, no trees, no falling snow, no shadow on the ground, no text, no numbers, no frames.

The background is flat green #00FF00 everywhere else, also in every gap. Nothing in the pictures has that colour.
""")


def cut(run):
    im = Image.open(RAW / f'out_{run}.png').convert('RGB')
    a = icon.key_out(np.asarray(im), np.array(KEYS['green']))
    lab, n = icon.nd.label(icon.nd.binary_dilation(a[..., 3] > 128, iterations=6))
    cells = {}
    for i, (cy, cx) in enumerate(icon.nd.center_of_mass(lab > 0, lab, range(1, n + 1)), 1):
        cells.setdefault(int(cy * 2 // im.height) * 3 + int(cx * 3 // im.width), []).append(i)
    pics = []
    for c in range(5):
        b = a.copy()
        b[~np.isin(lab, cells[c]), 3] = 0
        m = b[..., 3] > 100
        ys, xs = np.where(m)
        foot = m[ys.max() - 60:ys.max() + 1].any(0).nonzero()[0]      # centre = the bottom ball, not arms or hat
        pics.append((icon.image(b), ys.min(), ys.max(), (foot.min() + foot.max()) / 2, xs.max() - xs.min() + 1))
        print(c, 'cao', ys.max() - ys.min() + 1, 'rộng', pics[-1][4], 'chân rộng', foot.max() - foot.min() + 1, 'tâm', round(pics[-1][3]), 'đất', ys.max())
    k = (GROUND - TOP) / (pics[4][2] - pics[4][1] + 1)
    half = N / 2 / k
    OUT.mkdir(parents=True, exist_ok=True)
    board = Image.new('RGB', (N * 5 + 60, N * 2 + 130), (244, 236, 214))
    for i, (pic, _, y1, cx, _) in enumerate(pics, 1):
        bottom = y1 + 1 + (N - GROUND) / k
        box = (round(cx - half), round(bottom - N / k), round(cx + half), round(bottom))
        o = Image.new('RGBA', (box[2] - box[0], box[3] - box[1]))
        o.paste(pic.crop(box), (0, 0))
        o = icon.grade(icon.shrink(o, N, N))
        o.save(OUT / f'{run}_{i}.png')
        al = np.asarray(o)[..., 3]
        print(i, 'bbox', o.getbbox(), 'mép chạm khung', bool(al[0].any() or al[-1].any() or al[:, 0].any() or al[:, -1].any()))
        board.paste(o, ((i - 1) * (N + 10) + 10, 10), o)
        s = o.resize((96, 96), Image.LANCZOS)
        board.paste(s, ((i - 1) * 110 + 10, N + 30), s)
    Image.new('RGB', (board.width, 2), (200, 60, 60)).save(OUT / '_line.png')
    board.paste(Image.open(OUT / '_line.png'), (0, 10 + GROUND))
    (OUT / '_line.png').unlink()
    board.save(OUT / f'board_{run}.png', dpi=(144, 144))


if __name__ == '__main__':
    prep() if sys.argv[1] == 'prep' else cut(sys.argv[2])
