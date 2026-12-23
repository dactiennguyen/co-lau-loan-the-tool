"""pack.py: a title as ticks of placed sprites -> sheet .png + .fx.bytes (v2, one action, anchor 33, hold 1 = 40 ms a tick)."""
import struct
from pathlib import Path
import numpy as np
from PIL import Image


class Title:
    def __init__(self, size=(300, 180)):
        self.size, self.sprites, self.ticks, self._seen = size, [], [], {}

    def sprite(self, pic, at=(0, 0)):
        """Keep a sheet-size picture; returns a piece (sprite, x, y) at its natural place. Empty borders are cut off."""
        box = pic.getchannel('A').point(lambda v: 255 * (v > 3)).getbbox()
        if not box:
            return None
        pic = pic.crop(box)
        key = pic.size, pic.tobytes()
        if key not in self._seen:
            self._seen[key] = len(self.sprites)
            self.sprites.append(pic)
        return self._seen[key], at[0] + box[0], at[1] + box[1]

    def tick(self, *pieces):
        """Pieces from back to front: (piece, dx, dy) or piece or None."""
        out = []
        for p in pieces:
            if p is None or p[0] is None:
                continue
            if isinstance(p[0], tuple):
                (i, x, y), dx, dy = p
                p = i, x + round(dx), y + round(dy)
            out.append((p[0], round(p[1]), round(p[2])))
        self.ticks.append(out)

    def frame(self, t):
        pic = Image.new('RGBA', self.size)
        for i, x, y in self.ticks[t]:
            layer = Image.new('RGBA', self.size)
            layer.paste(self.sprites[i], (x, y))
            pic.alpha_composite(layer)
        return pic

    def headroom(self, h):
        """Add h rows on top of the frame (the foot, where the game anchors it, stays)."""
        self.size = self.size[0], self.size[1] + h
        self.ticks = [[(i, x, y + h) for i, x, y in t] for t in self.ticks]

    def outside(self):
        """Pieces that leave the frame: the game does not cut them, the label does not expect them."""
        return sorted({(t, i) for t, ps in enumerate(self.ticks) for i, x, y in ps
                       if x < 0 or y < 0 or x + self.sprites[i].width > self.size[0] or y + self.sprites[i].height > self.size[1]})

    def save(self, folder, n, width=1200):
        used = sorted({i for t in self.ticks for i, _, _ in t}, key=lambda i: (-self.sprites[i].height, -self.sprites[i].width))
        cell, x, y, row = {}, 0, 0, 0
        for i in used:
            w, h = self.sprites[i].size
            if x + w > width:
                x, y, row = 0, y + row + 2, 0
            cell[i] = x, y, w, h
            x, row = x + w + 2, max(row, h)
        size = width, (y + row + 3) // 4 * 4
        sheet = Image.new('RGBA', size)
        for i, (cx, cy, _, _) in cell.items():
            sheet.paste(self.sprites[i], (cx, cy))
        a = np.asarray(sheet).copy()
        a[a[..., 3] == 0] = 0
        Image.fromarray(a, 'RGBA').save(Path(folder) / f'{n}.png', optimize=True)
        order = {i: k for k, i in enumerate(cell)}
        steps, index, ticks = [], {}, []
        for t in self.ticks:
            key = tuple(t)
            if key not in index:
                index[key] = len(steps)
                steps.append(t)
            ticks.append(index[key])
        assert len(steps) < 256 and max(map(len, steps)) < 256
        b = struct.pack('>BiHHBH', 2, n, *size, 0, len(cell)) + b''.join(struct.pack('>4H', *c) for c in cell.values())
        b += struct.pack('>BBHHBBHB', 1, 0, *self.size, 33, 1, 1 << 8, len(steps))
        for s in steps:
            b += struct.pack('>B', len(s)) + b''.join(struct.pack('>Hhh', order[i], x, y) for i, x, y in s)
        b += struct.pack('>H', len(ticks)) + b''.join(struct.pack('>h', t) for t in ticks)
        (Path(folder) / f'{n}.fx.bytes').write_bytes(b)
        return size, len(cell), len(steps)
