#!/usr/bin/env python3.13
"""The open padlock ui/lock_open (52 x 72) from the game's own closed one, unclassified/lock: the shackle goes up, its right leg ends in the air.
No Codex. Run: python3.13 lock_open.py OUT.png"""
import sys
import numpy as np
from PIL import Image
from cards import GA

BODY, RISE, SPLIT, CUT = 25, 9, 26, 22  # first row of the body, rows the shackle rises, column between the legs, row where the right leg ends
OUTLINE = (112, 40, 12, 255)

a = np.asarray(Image.open(GA / 'unclassified/lock.png').convert('RGBA'))
h, w = a.shape[:2]
out = np.zeros((h + RISE, w, 4), np.uint8)
leg = a[BODY - 3]                        # a straight row of both legs
out[:BODY - 2] = a[:BODY - 2]
out[BODY - 2:BODY + RISE, :SPLIT] = leg[:SPLIT]  # the left leg reaches down to the body
end = leg[SPLIT:].copy()
out[CUT:BODY + RISE, SPLIT:] = 0
for i, inset in enumerate((0, 1, 2)):    # rounded dark end of the right leg
    row = end.copy()
    cols = np.flatnonzero(row[:, 3] > 128)
    keep = cols[inset:len(cols) - inset]
    row[:] = 0
    row[keep] = end[keep]
    row[keep[:2 + i]] = row[keep[-2 - i:]] = OUTLINE
    if i:
        row[keep] = OUTLINE
    out[CUT + i, SPLIT:] = row
body = a[BODY:].copy()
body[0, SPLIT + 10:w - 3] = body[0, SPLIT]  # the leg joined the body here
low = out[BODY + RISE:]
m = body[..., 3:] / 255
low[..., :3] = body[..., :3] * m + low[..., :3] * (1 - m)
low[..., 3] = np.maximum(body[..., 3], low[..., 3])
Image.fromarray(out).save(sys.argv[1])
