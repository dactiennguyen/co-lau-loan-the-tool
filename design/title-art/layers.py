"""layers.py: writes jobs/<job>.txt and raw/<job>/in.png of the moving parts, all edited from the chosen masters (1A, 2B)."""
from PIL import Image
from cut import art, objects
from prompts import H, STYLE, TAIL
KEY = (255, 0, 255)


def sheet(parts, size=(1536, 1024)):
    """Parts [(picture, centre x, centre y)] on magenta."""
    o = Image.new('RGBA', size, KEY + (255,))
    for p, x, y in parts:
        o.alpha_composite(p, (round(x - p.width / 2), round(y - p.height / 2)))
    return o.convert('RGB')


EDIT = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

'''
fire, head = objects(art('chua_te_a'))
spear, helmet = objects(art('chien_than_b'))
OPEN = (sheet([(head, 768, 480)]), '''in.png shows the head of a demon lord on flat magenta. Keep this exact head: same place, same size, same horns, gold forehead plate, gem, brows, eyes, nose, ears, violet mane, tusks, colours, outline and shading, pixel for pixel wherever possible.

The ONLY change: the mouth is now WIDE OPEN in a roar. The lower jaw drops down by about 35 % of the head height, the upper lip stays where it was, the two white tusks stay attached to the lower jaw, a row of big white upper teeth shows, the inside of the mouth is very dark red with a glowing orange-yellow fire deep in the throat. The chin gets lower, the rest does not move.''')
FLAMES = (sheet([(fire, 300, 512)]), '''in.png shows one cartoon flame tongue on flat magenta. Draw SIX drawings of this same flame as the six frames of a looping burning animation, on a regular grid of 3 columns and 2 rows, read from the top left, far apart, never touching, all with exactly the same base width and the same base position in their cell, all with the same rendering, colours and outline thickness as in.png.

Frame 1: as in in.png, tall, tip leaning left. Frame 2: the tip curls over to the left, the right lick grows. Frame 3: the tip breaks off low, the right lick is now the tallest. Frame 4: wide and lower, two licks of equal height. Frame 5: the left lick grows up and leans right. Frame 6: tall again, tip straight up, about to lean left. Every frame: deep red outline, red to orange to yellow core, three licks at most.''')
BREATH = (sheet([(fire, 300, 512)]), '''in.png shows one cartoon flame tongue on flat magenta: use it ONLY for the rendering, the colours and the outline thickness. Remove it and draw FOUR frames of a FIRE BREATH blasting straight DOWN out of a mouth that is above the picture, on a regular grid of 2 columns and 2 rows, read from the top left, far apart, never touching, each frame left-right symmetric and centred in its cell.

Frame 1: a short thick drop of fire, narrow at the top, round at the bottom. Frame 2: a full cone, narrow at the top, spreading to the bottom, where it begins to splash outwards. Frame 3: the cone has hit the ground: narrow top, the lower part rolls out flat to the left and to the right in big curled flame licks, three times as wide as tall at the bottom. Frame 4: the column at the top is gone, only two big curled waves of fire remain, rolling away left and right with a gap in the middle. Deep red outline, red to orange to a yellow-white core.''')
PARTS = (sheet([(helmet, 768, 512)]), '''in.png shows a winged war helmet with a red plume on flat magenta. Draw it TAKEN APART into three separate objects, far apart, never touching, with exactly the same design, size, colours, outline thickness and shading as in in.png:

CENTRE: the helmet alone, without wings and without plume: same gold and blue dome, gold socket on top, gold brow plate with the blue gem, round gold hinges at the sides, cheek guards, dark face opening with the two glowing white-blue eyes. The places that were hidden behind the wings and the plume are completed. Perfectly symmetric.
LEFT: the left golden wing alone, spread as in in.png, with its rounded root completed where the hinge covered it.
RIGHT: the red plume alone, upright, with its narrow foot completed.''')
BURST = (sheet([(helmet, 300, 512)]), '''in.png shows a winged war helmet on flat magenta: use it ONLY for the rendering, the gold colours and the outline thickness. Remove it and draw FOUR frames of a golden CLASH IMPACT BURST that flashes BEHIND that helmet, on a regular grid of 2 columns and 2 rows, read from the top left, far apart, never touching, each frame left-right symmetric and centred in its cell, wider than tall (about 3:2).

Frame 1: a compact chunky star burst with eight thick pointed rays, white-yellow centre, gold body, orange rim. Frame 2: the star burst at full size, sixteen thick rays, long and short in turn, white-yellow centre, gold body, orange-brown outline. Frame 3: the centre is EMPTY (background colour): an open ring of separate thick pointed ray pieces flying outwards, between them eight chunky gold sparks. Frame 4: the centre is EMPTY and wide: only ten small separate gold shards and four-point sparkles left, far out, in the same oval. Cartoon comic-book impact, few big shapes.''')
JOBS = {'cb_burst': BURST, 'ct_open': OPEN, 'ct_flames': FLAMES, 'ct_breath': BREATH, 'cb_parts': PARTS}
if __name__ == '__main__':
    (H / 'jobs').mkdir(exist_ok=True)
    for k, (pic, text) in JOBS.items():
        for run in '12':
            d = H / f'raw/{k}{run}'
            if art(k + run).exists():
                continue
            d.mkdir(parents=True, exist_ok=True)
            pic.save(d / 'in.png')
            (H / f'jobs/{k}{run}.txt').write_text(EDIT + text + '\n\n' + STYLE + TAIL)
    print(*(k + r for k in JOBS for r in '12' if not art(k + r).exists()))
