"""One icon for several sizes of the same item (Ẩn Binh Phù 7 and 30 days): the same picture, a gold number in the upper
left corner (the game writes the quantity of the stack in the lower right one). The number is set by code in the font of the game; the edges are smoothed with
pet-art/smooth_edge.py (no redraw).

python3.13 number.py JOB RUN CELL TEXT...            out/JOB/<run>_<cell>_<text>.png, ready for `icon.py install JOB <run> <cell>_<text> item`
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from cards import card, image
from icon import HERE, build, pieces, spec
from title import COLOURS, S, line
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'pet-art'))
from smooth_edge import frame  # noqa: E402

RIM, GLOW = 2.4, (255, 236, 60)                           # the line round i7
INK = (58, 26, 14)                                        # warm dark brown, the outline of i336-i338
HIGH, WIDE, LEFT, TOP = 28, 36, 8, 8        # largest number with its outline, its corner inside the card


def smooth(job, run, n):
    j, f = spec(job)
    lay = build(pieces(job, run)[n - 1], j['cells'][n - 1], {**f, 'kind': 'free', 'size': 96})
    return image(frame(np.asarray(lay).astype(float), INK))


def rim(lay, width, colour):
    """The bright line round the whole picture, as round the star of i7. `lay` is at S times the size."""
    d = nd.distance_transform_edt(np.asarray(lay.getchannel('A')) < 128) / S
    a = np.clip((width - d) / 1.2 + .5, 0, 1) * 255                # soft outside, as on i7
    out = image(np.dstack([np.full((*a.shape, 3), colour, float), a]))
    out.alpha_composite(lay)
    return out


def number(obj, text, ground='xam'):
    n = line(text, WIDE, HIGH, COLOURS['vang'])
    lay = obj.resize((96 * S, 96 * S), Image.BICUBIC)
    lay.alpha_composite(n, (LEFT * S, TOP * S))
    out = image(card(ground))
    out.alpha_composite(rim(lay, RIM, GLOW).resize((96, 96), Image.BOX))
    return out


if __name__ == '__main__':
    job, run, cell, *texts = sys.argv[1:]
    stem = HERE / 'out' / job / f'{run}_{cell}'
    obj = smooth(job, run, int(cell))
    for t in texts:
        number(obj, t).save(f'{stem}_{t}.png')
