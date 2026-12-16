"""refs.py OUT.png: four original titles enlarged on magenta, the rendering reference for Codex."""
import struct, subprocess, sys
from pathlib import Path
from PIL import Image
HERE = Path(__file__).resolve().parent
GA = HERE / 'out/original'


def original(path):
    """A picture or sheet of the original titles. They left the game on 16/12 (docs/remake/title-art.md#8): read from the last commit with them."""
    to = GA / Path(path).name
    if not to.exists():
        GA.mkdir(parents=True, exist_ok=True)
        to.write_bytes(subprocess.run(['git', 'show', f'4c181671:games/Assets/GameAssets/{path}'], cwd=HERE, check=True, capture_output=True).stdout)
    return to


for _n in (9264, 9276, 9288, 9291):
    for _e in ('png', 'fx.bytes'):
        original(f'vfx/battle/{_n}.{_e}')


def fx(path):
    """First action of a .fx v2 file: (frames, (width, height), steps, ticks, hold)."""
    b, at = Path(path).read_bytes(), 0

    def u(f):
        nonlocal at
        v = struct.unpack_from('>' + f, b, at)[0]
        at += struct.calcsize('>' + f)
        return v
    u('B'), u('i'), u('H'), u('H'), u('B')
    cells = [tuple(u('H') for _ in range(4)) for _ in range(u('H'))]
    u('B'), u('B')
    size = u('H'), u('H')
    u('B'), u('B')
    hold = u('H') >> 8
    steps = [[(u('H'), u('h'), u('h')) for _ in range(u('B'))] for _ in range(u('B'))]
    return cells, size, steps, [u('h') for _ in range(u('H'))], hold


def frames(n, folder=GA):
    """Every tick of title sheet n as a full picture, and the time of one tick in ms."""
    cells, size, steps, ticks, hold = fx(Path(folder) / f'{n}.fx.bytes')
    sheet = Image.open(Path(folder) / f'{n}.png').convert('RGBA')
    pics = []
    for step in steps:
        pic = Image.new('RGBA', size)
        for f, dx, dy in step:
            x, y, w, h = cells[f]
            part = Image.new('RGBA', size)
            part.paste(sheet.crop((x, y, x + w, y + h)), (dx, dy))
            pic.alpha_composite(part)
        pics.append(pic)
    return [pics[t] for t in ticks], max(1, hold) * 40


if __name__ == '__main__':
    out = Image.new('RGBA', (1536, 1024), (255, 0, 255, 255))
    for k, n in enumerate((9264, 9288, 9291, 9276)):
        f = frames(n)[0][0]
        f = f.resize((round(f.width * 2.35), round(f.height * 2.35)), Image.LANCZOS)
        out.alpha_composite(f, (384 + (k % 2) * 768 - f.width // 2, 256 + (k // 2) * 512 - f.height // 2))
    out.convert('RGB').save(sys.argv[1])
