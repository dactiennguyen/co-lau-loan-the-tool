"""Người tuyết lớn dần của cửa sổ sự kiện Noel: ui/snow_stage_0 ... 4, 256x256 nền trong suốt.

  python3.13 snow_stage.py prep        raw/noel_stage3/in.png (hình bước 3 đang dùng: dáng hai khối để chép) + prompt.txt
  ./run.sh noel_stage3 1 noel_stage3 2
  python3.13 snow_stage.py clean LẦN   raw/noel_stage4/in.png = tấm noel_stage3 đã chọn + prompt vẽ sạch (bớt nét AI)
  ./run.sh noel_stage4 1 noel_stage4 2
  python3.13 snow_stage.py cut LẦN     out/noel_stage4/LẦN_1..5.png + board_LẦN.png
  python3.13 icon.py install noel_stage4 LẦN N ui/snow_stage_{N-1}

Cả năm hình trên một tấm, thu cùng một tỉ lệ, cùng đường đất, cùng tâm (tâm quả cầu dưới)."""
import sys
import numpy as np
from PIL import Image
import icon
from icon import HERE, KEYS, OBJECT_STYLE

BELLY, JOB, N, GROUND, TOP = 'noel_stage3', 'noel_stage4', 256, 246, 8
RAW, OUT = HERE / 'raw' / JOB, HERE / 'out' / JOB


def prep():
    """Bộ thứ ba: như bộ hai (mũ len, bịt tai, khăn kẻ ô, chổi, nhựa ruồi) nhưng bụng to: dáng hai khối chép từ bước 3 đang dùng
    (đầu rộng bằng 3/4 thân, thân bè ngang), giữ nguyên qua bước 3 đến 5."""
    raw = HERE / 'raw' / BELLY
    raw.mkdir(parents=True, exist_ok=True)
    c = Image.new('RGBA', icon.SHEET, KEYS['green'] + (255,))
    man = Image.open(icon.ROOT / 'games/Assets/GameAssets/ui/snow_stage_2.png').convert('RGBA')
    man = man.crop(man.getbbox())
    man = man.resize((round(man.width * 300 / man.height), 300), Image.LANCZOS)
    c.alpha_composite(man, (1280 - man.width // 2, 990 - 300))
    c.convert('RGB').save(raw / 'in.png')
    (raw / 'prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png shows, in the lower right cell on a flat green #00FF00 background, the two bare snowballs of our snowman (step 3 of a 2D mobile RPG). Copy from it the hand (outline thickness and colour, how snow is shaded) AND the exact SHAPE and PROPORTIONS of the two balls: a big fat belly, a wide pear-shaped body that is wider than it is tall, with a broad flattish bottom; on top a smaller head, a wide oval only about three quarters as wide as the body. This big belly is the point of the new drawing: keep it in every step, do not make the head bigger or the body slimmer when the face and clothes are added.

THE NEW SNOWMAN (finished look): a cute, chubby snowman with a BIG FAT BELLY, of only TWO snowballs exactly shaped like the reference: a wide oval head about three quarters as wide as the body, sitting on a big, wide, pear-shaped body that is wider than tall. Big friendly face: two round black coal eyes with a small white shine dot, rosy pink cheeks, an orange carrot nose pointing a little to the right, a wide happy smile. He wears:
- a knitted winter beanie: red, with a folded cream knitted brim band, a white-and-green knitted zigzag band around it, and a big fluffy white pompom on top; a small sprig of two green holly leaves and three red berries tucked at the left side of the hat;
- round fluffy red earmuffs on both sides of the head under the hat, joined by the hat;
- a thick knitted scarf with red and green plaid (tartan) checks wrapped around the neck, one end hanging down in front over the body, with short fringes;
- three round red buttons down the body;
- two brown twig arms; the right arm (on the viewer's left) holds an old straw broom upright beside him, the broom handle in his twig hand and the straw bristles at the TOP, lifted above the ground, not touching it; the left arm waves.

Draw a NEW sheet on a regular grid of 3 columns and 2 rows, filled row by row from the top left: the SAME snowman being built in five steps. Cells 1 to 5 hold the steps, cell 6 is the reference. All five steps are drawn in exactly the same scale, seen straight from the front, centred in their cell, standing on the same ground line of their row (about 45 px above the bottom of the cell). Put one step on top of the other and they match: the body snowball has exactly the same size, shape and place in steps 2, 3, 4 and 5, and the head has exactly the same size, shape and place in steps 3, 4 and 5 (the hat and earmuffs sit on it, they do not make it bigger).

1. a low heap of loose white snow, about 250 px wide and 95 px high, made of three or four soft lumps, nothing else;
2. only the big fat body snowball, about 300 px wide and 200 px high, with a narrow strip of loose snow at its foot;
3. the same body and strip of snow, with the head snowball (about 225 px wide and 170 px high, a wide oval) set on top, no face yet; it looks exactly like the reference, only bigger;
4. the same two balls, now with the face (eyes, cheeks, carrot nose, smile), the three red buttons, the plaid scarf and the two twig arms (both arms raised a little, no broom yet);
5. exactly step 4, same belly and same head, plus the beanie with pompom and holly, the earmuffs, and the broom in the right twig hand; the left arm waves. Finished and happy. From the ground to the top of the pompom about 470 px, all of it inside the cell with a margin.

{OBJECT_STYLE}

THESE POINTS WIN OVER STYLE:
- outline equally thick in all five steps, about 7 px, dark brown-black;
- snow is truly white at the upper left with ONE soft blue-grey shadow at the lower right of each ball; no hard shine, no sparkles, no texture;
- colour groups: white snow, red (hat, earmuffs, scarf, buttons, berries), leaf green (scarf checks, hat band, holly) in small areas, wood brown (arms, broom); nothing neon, no gold;
- nothing else: no ground, no trees, no falling snow, no snowflakes, no shadow on the ground, no text, no numbers, no frames.

The background is flat green #00FF00 everywhere else, also in every gap. Nothing in the pictures has that colour (the green of the holly and scarf is a darker leaf green #3E8E3A).
""")


def clean(run):
    """Chủ game: bản bụng to nhìn hơi AI. Vẽ sạch lại đúng tấm đã chọn: viền xanh than như cây thông, bông và bịt tai tròn trơn,
    vân len, kẻ ô và rơm to và ít; hình, cỡ, chỗ đứng giữ nguyên để cut() cắt như cũ."""
    RAW.mkdir(parents=True, exist_ok=True)
    Image.open(HERE / 'raw' / BELLY / f'out_{run}.png').convert('RGB').save(RAW / 'in.png')
    (RAW / 'prompt.txt').write_text("""Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture, the same size as in.png.

in.png is a sheet of a 2D mobile RPG on a flat green #00FF00 background: the same snowman being built in five steps, on a grid of 3 columns and 2 rows (the last cell is a reference). REDRAW THE WHOLE SHEET CLEANLY by hand, as a human illustrator inking and colouring it again. Keep EVERYTHING of the design exactly: the five steps, the same place of every step in its cell, the same ground lines, the same size and shape of every snowball (the big fat belly and the smaller oval head), the same face, hat, earmuffs, scarf, buttons, arms and broom, the same colours. Only the drawing changes:

- OUTLINE: one smooth, even, clean outline, about 6 px, in a very dark slate blue #23324A (around snow), dark red #6E1E22 around red parts, dark brown #4B2721 around wood. Never pure black. Thinner, softer inner lines. No wobble, no bumps, no jagged or hairy edges anywhere.
- The pompom and the earmuffs are smooth round balls with a clean round outline and a soft shading, NOT fluffy, NOT bumpy, no fur strands.
- The knitted hat: the cream brim is 4 to 5 broad smooth vertical ribs, the red part plain with one clean white-and-green zigzag band; no knit texture, no stitches.
- The scarf: big plaid checks, only 3 to 4 squares across its width, flat colours with soft shading; short simple fringes (4 to 5).
- The broom: 6 to 8 broad straw strands with a clean outline, one tie band; no thin hairlines.
- Holly: two simple leaves with smooth edges and three round berries.
- Snow: truly white, one soft blue-grey shadow at the lower right of each ball, no texture, no specks, no hard shine spots.
- Overall: few big clean shapes that still read when the picture is shown only 110 px tall; nothing thinner than the inner lines; no grain, no noise, no sticker gloss.

Nothing else: no ground, no falling snow, no snowflakes, no text, no frames. The background stays flat green #00FF00 everywhere else, also in every gap.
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
    {'prep': prep, 'clean': clean, 'cut': cut}[sys.argv[1]](*sys.argv[2:])
