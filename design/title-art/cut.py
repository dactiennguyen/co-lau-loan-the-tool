"""cut.py: objects(path) -> the separate objects of a Codex picture on flat magenta, left to right, as RGBA crops (full size)."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage as nd
H = Path(__file__).resolve().parent


def art(job):
    """Codex picture of a job: the chosen ones are kept in art/ (in git), every other one only in raw/."""
    kept = H / f'art/{job}.webp'
    return kept if kept.exists() else H / f'raw/{job}/out.png'


def objects(path, smallest=3000, places=False):
    a = np.asarray(Image.open(path).convert('RGB')).astype(float)
    key = np.median(np.concatenate([a[:8].reshape(-1, 3), a[-8:].reshape(-1, 3)]), 0)
    d = np.sqrt(((a - key) ** 2).sum(-1))
    lab, _ = nd.label(d < 60)                                # background: what hangs together with the border, and clean holes
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    clean = nd.median(d, lab, range(lab.max() + 1)) < 25
    clean &= nd.sum(np.ones_like(d), lab, range(lab.max() + 1)) > 60
    clean[edge] = True
    clean[0] = False
    far = nd.distance_transform_edt(~clean[lab]) > 7
    solid = (d > 150) | far                                  # surely the object (violet is close to the key); the rim is mixed with the key
    inside = nd.binary_erosion(solid, iterations=2)
    _, (iy, ix) = nd.distance_transform_edt(~inside, return_indices=True)
    near = a[iy, ix]                                         # colour of the closest clean pixel: the outline
    v = near - key
    alpha = np.clip(((a - key) * v).sum(-1) / np.maximum((v * v).sum(-1), 1), 0, 1)
    alpha = np.where(inside, 1, np.where((d < 40) & ~far, 0, alpha))
    rgb = np.where(inside[..., None], a, near)
    r, g, b = (rgb[..., i] for i in range(3))
    pink = (r > 120) & (g < 70) & (b > 90) & (b > .45 * r) & (r >= b - 8) & (alpha > 0)
    spots, n = nd.label(pink)                                # the key shut in between two outlines: filled with the outline
    size = nd.sum(pink, spots, range(n + 1))
    pink = pink & (size[spots] < 400) & (size[spots] > 12)
    pink = nd.binary_dilation(pink, iterations=2) & (alpha > 0) & (b > 40) & (g < 90)
    _, (iy, ix) = nd.distance_transform_edt(pink | (alpha == 0), return_indices=True)
    rgb = np.where(pink[..., None], rgb[iy, ix], rgb)
    lab, n = nd.label(alpha > .5)
    out = []
    for i, box in enumerate(nd.find_objects(lab), 1):
        if (lab[box] == i).sum() < smallest:
            continue
        y0, y1, x0, x1 = box[0].start - 3, box[0].stop + 3, box[1].start - 3, box[1].stop + 3
        y0, x0 = max(y0, 0), max(x0, 0)
        own = nd.binary_dilation(lab[y0:y1, x0:x1] == i, iterations=3)
        rgba = np.dstack([rgb[y0:y1, x0:x1], alpha[y0:y1, x0:x1] * own * 255])
        out.append((x0, y0, Image.fromarray(np.uint8(rgba), 'RGBA')))
    out.sort(key=lambda t: t[0])
    return out if places else [p for _, _, p in out]


def fit(pic, width=None, height=None, scale=1):
    """Resize to a width or height in sheet pixels times `scale`."""
    k = (width / pic.width if width else height / pic.height) * scale
    return pic.resize((max(1, round(pic.width * k)), max(1, round(pic.height * k))), Image.LANCZOS)
