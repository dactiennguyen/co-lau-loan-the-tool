"""arena_parts.py [JOB ...]: the moving parts of the four stage titles. The chosen emblems (dai_1 .. dai_4 of arena3.py) give the design; the two original
arena titles next to them give the hand: the owner found the first drawings too "AI" (plastic gloss on everything, stock crown, neon colours)."""
import sys
from PIL import Image
from cut import H, art
from refs import frames

HEAD = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png, on flat magenta #FF00FF: on the LEFT the rough design of a game emblem (the fighting stage of a martial arts tournament in old Vietnam). On the RIGHT two finished badges that an illustrator drew BY HAND for the same game: look at the drum, the swords, the flames, the wood.
Redraw the design the way that illustrator would, TAKEN APART for animation: every part listed below as a separate, complete object (what was hidden behind other parts is completed). Keep the design, the main colours and the proportions between the parts; change the hand.

THE HAND OF THE ILLUSTRATOR:
- wood, rope, cloth and drum skin are MATTE: a base colour, one broad softly blended shadow from below, nothing shiny. Only steel, silver and gold get one clean light facet. No white gloss dots or gloss stripes anywhere, no plastic or balloon look, no bevel, no rim light;
- natural painted colours of old Vietnamese festivals: vermilion, ochre gold, cream, indigo, jade green, warm brown; rich, never neon;
- confident brush-like outline in very dark brown (very dark navy for the blue set), heavier on the lower and outer side, lighter inside and at the top; clean, never lumpy or jagged;
- small human irregularities: planks of slightly different width, cloth with two or three real folds and a swallow tail that is not symmetric, a rope that sags naturally, a tassel that hangs;
- few big parts, large calm areas. No filigree, no engraved patterns, no rows of studs, no jewels, no sparkles, no smoke, no glow, no texture, no grain.

THE PARTS, all at the same scale as each other, as large as fits, far apart, never touching or overlapping, nothing cut by the border:
'''
TAIL = '''

Each part is drawn once, with a closed outline all around. No text, no labels, no numbers, no arrows, no ground shadow, no card, no frame.
The background is flat magenta #FF00FF, perfectly flat, everywhere outside the parts and in every gap. No pink or magenta in the parts.
'''
STAGE = '''BOTTOM, across about two thirds of the width: the fighting STAGE alone, EMPTY, seen from the front and slightly from above, wide and low: %s; two broad steps in the middle; a short thick %s post with a round wooden knob at each front corner; one natural twisted rope sagging from each post to the steps.
TOP ROW from left to right: '''
BANNER = '(1) ONE BANNER: a slim %s pole, exactly vertical, with a plain %s spear tip; near its top a swallow-tailed %s cloth with a %s hem blows to the LEFT. '
PARTS = {
    'dai_1': STAGE % ('platform of vermilion lacquered planks with an ochre gold edge', 'dark red') + BANNER % ('dark red', 'gold', 'vermilion', 'ochre gold') +
    '''(2) ONE broad SWORD standing exactly vertical, tip UP, whole: steel blade, ochre gold guard, red wrapped grip, pommel with a short red tassel. (3) the big round WAR DRUM on a low dark red wooden stand, seen straight from the front: cream drum skin with a plain painted sunburst in ochre brown, thick vermilion wooden rim with an ochre gold band. (4) a big BOW OF RED SILK, the kind tied on festival drums: a round silk knot flower in the middle, one puffed loop at each side, two ribbon tails hanging down to the left and the right.''',
    'dai_2': STAGE % ('platform of blue-grey stone blocks with a pale edge', 'indigo') + BANNER % ('indigo', 'steel', 'indigo blue', 'white') +
    '''(2) ONE war SPEAR standing exactly vertical, tip UP, whole: wide leaf-shaped steel blade, indigo shaft, a short blue horsehair tassel under the blade. (3) the GATE FRAME alone: two thick indigo wooden pillars with stone feet, a cross beam, and above it a roof beam whose ends curve up; NOTHING hangs in it, magenta shows through its opening. (4) the big round SILVER GONG alone, seen straight from the front: raised boss in the middle, one wide plain ring, two short loops of rope at its top.''',
    'dai_3': STAGE % ('platform of warm brown wooden planks with a copper edge', 'dark jade green') + BANNER % ('dark green', 'copper', 'jade green', 'copper-ochre') +
    '''(2) ONE heavy BATTLE AXE standing exactly vertical, whole: wide steel blade at the top pointing to the LEFT, thick dark wood shaft with a leather wrapping. (3) the big round SHIELD alone, seen straight from the front: brick-red lacquered wood made of a few broad boards, thick copper rim, round copper boss in the middle, one old notch in the edge.''',
    'dai_4': STAGE % ('platform of plain warm brown planks with a vermilion edge', 'vermilion') +
    '''(1) the LEFT ARM of a fighter alone, horizontal, its clenched fist at the right end: short vermilion sleeve, forearm and wrist wrapped in white cloth bands, strong bare knuckles, whole. (2) the RIGHT ARM of his opponent alone, horizontal, its clenched fist at the left end, seen from the back of the hand: short dark indigo sleeve, forearm wrapped in white cloth bands, whole. (3) ONE comic STAR BURST: about nine uneven thick points, ochre yellow with an orange edge, nothing in front of it.''',
}

# the moving fire and the blow, in the same hand
FX = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png, on flat magenta #FF00FF: on the LEFT a game emblem, on the RIGHT two badges that an illustrator drew BY HAND for the same game: look at the FLAMES around the drum. Remove everything and draw, in that illustrator's hand, %s

THE HAND: flat painted colours, at most three tones that meet in clear calm shapes; confident brush-like outline in very dark red-brown, heavier outside and below; clean, never lumpy; natural colours (vermilion, orange, ochre yellow), never neon. No white gloss, no shine, no bevel, no glow, no gradients that look like plastic, no sparkles, no texture.

No text, no numbers, no card, no frame, no shadow. The background is flat magenta #FF00FF, perfectly flat, everywhere else. No pink in the drawing.
'''
FX_JOBS = {
    'dai_fire': '''SIX frames of ONE burning flame as a loop, on a regular grid of 3 columns and 2 rows, read from the top left, far apart, never touching, every flame standing on the same line of its row, the foot always equally wide and at the middle of its cell. A torch flame with two or three curled tongues, about twice as tall as wide: vermilion outside, orange, ochre yellow heart. From frame to frame the tongues rise, bend and break off at the top like in a hand-drawn cartoon; frame 6 leads back to frame 1.''',
    'dai_hit': '''FOUR frames of a cartoon IMPACT, on a regular grid of 2 columns and 2 rows, read from the top left, far apart, never touching, each centred in its cell and left-right balanced. Frame 1: a small compact burst with eight uneven pointed tongues, cream heart, ochre edge. Frame 2: a big wide burst with eleven uneven long and short points, cream heart, ochre, orange edge. Frame 3: the burst has broken up: ten separate brush-stroke wedges in ochre and orange fly outwards in a wide ring, thick at the outer end and pointed towards the middle, the middle is empty. Frame 4: only eight short thin wedges are left in a wider ring.''',
}


def sheet(job):
    """The design on the left, the two original arena titles on the right."""
    out = Image.new('RGBA', (1536, 1024), (255, 0, 255, 255))
    p = Image.open(art(job)).convert('RGBA')
    p = p.resize((960, round(p.height * 960 / p.width)), Image.LANCZOS)
    out.paste(p, (0, 512 - p.height // 2))
    for k, n in enumerate((9288, 9291)):
        f = frames(n)[0][0]
        f = f.crop(f.getchannel('A').point(lambda v: 255 * (v > 3)).getbbox())
        z = min(520 / f.width, 460 / f.height)
        f = f.resize((round(f.width * z), round(f.height * z)), Image.LANCZOS)
        out.alpha_composite(f, (1250 - f.width // 2, 256 + k * 512 - f.height // 2))
    return out.convert('RGB')


if __name__ == '__main__':
    jobs = [j for j in sys.argv[1:] or (f'{k}_{r}' for k in [*(k + 'p' for k in PARTS), *FX_JOBS] for r in 'ab') if not (H / f'raw/{j}/out.png').exists()]
    for j in jobs:
        (H / f'raw/{j}').mkdir(parents=True, exist_ok=True)
        sheet('dai_4' if j[:-2] in FX_JOBS else j[:5]).save(H / f'raw/{j}/in.png')
        (H / f'jobs/{j}.txt').write_text(FX % FX_JOBS[j[:-2]] if j[:-2] in FX_JOBS else HEAD + PARTS[j[:5]] + TAIL)
    print(*jobs)
