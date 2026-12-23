"""Icon Noel tô lại bằng tay (SKILL icon-art mục 0, "Tô tay"): hình đã chọn ở noel_1-4 + người tuyết lớn dần -> tấm mới, chỉ đổi cách tô.

  python3.13 noel_tay.py               raw/noel_tay_a, noel_tay_b: in.png + prompt.txt; raw/noel_stage: in_tay.png + prompt_tay.txt
  ./run.sh noel_tay_a 1 noel_tay_b 1   rồi icon.py cut như mọi job; noel_stage: snow_stage.py cut LẦN"""
import json
import shutil
from PIL import Image
import icon

PAINT = """Change ONLY the way they are painted. Same cells, same size, same subject, pose and silhouette.

HOW TO PAINT, the whole point of this job. The pictures in in.png look computer-generated: airbrushed soft gradients, every edge perfect, every part shaded the same way. Repaint them as a professional game illustrator would by hand, with a brush-pen and flat colour:
- INK: the dark brown outline (#180E11) is drawn with a brush-pen: a strong living line about 10 px wide, clearly thicker at the bottom and on the right (shadow side), thinner at the upper left, with small natural irregularities, never broken; inner lines are thinner, in a dark shade of the colour beside them, and left open in places;
- COLOUR: flat paint in two tones per part, one base tone and one clearly shaped darker tone with a FIRM edge that follows the form; NO airbrush gradient, NO glow, NO gloss, NO white shine spots, NO bright rim, NO bevel;
- SNOW is clean cool white #F2F6FA with one firm-edged shadow shape in steel grey-blue #9DB6CE, and in the deepest folds #6F8FB0; truly white, never cream;
- PALETTE, fresh but natural: red #D5413A with shadow #942629; warm gold #F0B93A with shadow #C07F2E; steel blue #3F75C2 with shadow #274E8C; ice blue #8DBFE6 with shadow #4F8CC4; leaf green #4DA443 with shadow #2E6E35; wood #7B4430; carrot #E8832F;
- hand-made shapes: circles a little off, left and right halves not mirror copies, cloth in a few confident folds with a little weight to it.

They are shown about 80 pixels wide: big clear parts, strong contrast between neighbouring parts. No text, no sparkles, no shadow on the ground. """
JOBS = {
    'noel_tay_a': ('green', [('noel_1', 2, 1), ('noel_1', 2, 2), ('noel_1', 2, 3), ('noel_1', 2, 4), ('noel_4', 1, 2)], [
        'small snowman with a red bobble hat and red scarf', 'a red Santa hat with white fur band and white ball',
        'the same snowman with a steel blue bobble hat and scarf, its snow icy pale blue',
        'one big snowflake with six thick arms, ice blue, with one clear darker facet along the same side of every arm',
        'a heap of three packed snowballs with a little loose snow at the foot; the snowballs are lumpy and hand-packed, not perfect spheres']),
    'noel_tay_b': ('magenta', [('noel_3', 1, 1), ('noel_2', 1, 1), ('noel_2', 1, 2)], [
        'a knitted winter scarf tied in a loop, wide green and white stripes, white fringe',
        'a red gift box with a white ribbon and bow and a cap of snow on the lid',
        'a steel blue gift box with a gold ribbon and bow, a small gold bell at the knot and a cap of snow on the lid']),
}


def sheet(key, n):
    return Image.new('RGBA', icon.SHEET, icon.KEYS[key] + (255,))


for job, (key, src, text) in JOBS.items():
    cells = []
    c = sheet(key, len(src))
    cw, ch = c.width // icon.COLS, c.height // icon.ROWS
    for i, (j, run, n) in enumerate(src):
        p = icon.pieces(j, run)[n - 1]
        k = 390 / max(p.size)
        p = p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS)
        c.alpha_composite(p, (i % icon.COLS * cw + (cw - p.width) // 2, i // icon.COLS * ch + (ch - p.height) // 2))
        cells.append(json.loads((icon.HERE / f'jobs/{j}.json').read_text())['cells'][n - 1])
    d = icon.HERE / 'raw' / job
    d.mkdir(parents=True, exist_ok=True)
    c.convert('RGB').save(d / 'in.png')
    hexa = '#%02X%02X%02X' % icon.KEYS[key]
    (d / 'prompt.txt').write_text(
        'Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory '
        '(copy the generated file there without resizing or cropping it). Landscape 3:2 picture.\n\n'
        f'in.png is a sheet of {len(src)} bag item icons of a 2D mobile RPG, on a grid of 3 columns and 2 rows:\n'
        + '\n'.join(f'{i}. {t}' for i, t in enumerate(text, 1))
        + f'\n\n{PAINT}The background stays flat {hexa}, also in every gap and hole; nothing in the icons has that colour.\n')
    (icon.HERE / f'jobs/{job}.json').write_text(json.dumps({'family': 'vatpham', 'key': key, 'cells': cells}, ensure_ascii=False, indent=1) + '\n')

d = icon.HERE / 'raw/noel_stage'
shutil.copy(d / 'out_1.png', d / 'in_tay.png')
(d / 'prompt_tay.txt').write_text(
    'Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory '
    '(copy the generated file there without resizing or cropping it). Landscape 3:2 picture.\n\n'
    'in.png is a sheet on a grid of 3 columns and 2 rows: one snowman being built in five steps (cells 1 to 5) and a small reference snowman in cell 6. '
    'Every step stands on the same ground line and the bottom snowball is the same in steps 2 to 5: keep that exactly.\n\n'
    f'{PAINT}The background stays flat #00FF00, also in every gap; nothing in the pictures has that colour.\n')

# Đã vào game: i435 a1.1, i436 a1.2, i437 b1.1, i438 a1.3, i439 a2.4, i440 a1.5, i441 b1.2, i442 b1.3; snow_stage_0-4 = noel_stage lần 4.
