"""effects.py: prompts of the moving layers of titles 9402-9411, all edited from the chosen emblems, two runs each."""
from PIL import Image
from cut import H, art, objects
from layers import EDIT, sheet
from prompts import STYLE, TAIL


def pick(job, i, height=None, smallest=3000):
    p = objects(art(job), smallest)[i]
    return p.resize((round(p.width * height / p.height), height), Image.LANCZOS) if height else p


GRID4 = 'on a regular grid of 2 columns and 2 rows, read from the top left, far apart, never touching, each frame centred in its cell'
REF = 'use it ONLY for the rendering, the colours and the outline thickness. Remove it and draw '
KEEP = 'same size, same colours, same outline thickness and shading, pixel for pixel wherever possible'
big = lambda p: sheet([(p, 768, 512)])
side = lambda p: sheet([(p, 320, 512)])


def jobs():
    ghost = pick('diet_quy_a', 1)
    paper = pick('diet_quy_a', 2)
    chest = max(objects(art('phu_kha_b')), key=lambda p: p.width)
    tiger, ice = objects(art('phuc_ho_a'))
    arrow = max(objects(art('tho_san_a')), key=lambda p: p.height)
    drum = max(objects(art('nhat_thong_b')), key=lambda p: p.width)
    seal = max(objects(art('minh_chu_a')), key=lambda p: p.width)
    forge = objects(art('than_ren_a'))[-1]
    pot = max(objects(art('thien_cong_a')), key=lambda p: p.width)
    master = max(objects(art('doc_co_b')), key=lambda p: p.width)
    half = lambda p, k: p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS)
    return {
        'dq_ghost': (sheet([(half(ghost, .62), 270, 270)]), f'''in.png shows the head of a ghost demon on flat magenta. Draw FOUR frames of this same ghost being struck by a holy sword, {GRID4}, all at the same size as in in.png.

Frame 1: exactly the ghost of in.png, {KEEP}. Frame 2: the same head, horns and flame hair, but in pain: both eyes shut tight like the marks > and <, the jagged mouth wide open in a howl, brows up. Frame 3: the same howling face is dissolving: its lower part and its sides break up into thick violet spirit flames, the face is paler. Frame 4: the head is gone, only five separate thick violet spirit flame wisps are left, rising from the place where it was. Deep violet outline everywhere.'''),
        'dq_burn': (sheet([(half(paper, .62), 250, 270)]), f'''in.png shows a yellow paper talisman with a red border and a red spiral mark on flat magenta. Draw SIX frames of this same talisman, on a regular grid of 3 columns and 2 rows, read from the top left, far apart, never touching, all at the same size and the same place in their cell.

Frame 1: exactly the talisman of in.png, {KEEP}. Frame 2: the same talisman shining: bright white-yellow paper, the mark glowing orange-red. Frame 3: its lower edge burns, small chunky golden flames, the paper above is whole. Frame 4: the lower half is gone, big golden-orange flames with a deep red outline eat the paper. Frame 5: only the top strip of paper is left above a tall golden flame. Frame 6: no paper, only one small golden flame and three little sparks.'''),
        'dc_slash': (sheet([(half(master, .7), 300, 400)]), f'''in.png shows a sword master in a white hat on flat magenta: {REF}FOUR frames of one huge SWORD LIGHT SLASH, on a regular grid of 2 columns and 2 rows, read from the top left, far apart, never touching. The slash runs from the UPPER LEFT to the LOWER RIGHT of its cell as one long, smooth, slightly curved crescent, flat cartoon style: white core, sky-blue edge, royal blue outline.

Frame 1: the first third of the crescent, at the upper left, pointed, thin. Frame 2: the full crescent from corner to corner, thick in the middle, both ends pointed sharp. Frame 3: the full crescent, thinner, splitting into three parallel streaks, with four chunky blue-white shards along it. Frame 4: only the lower right end is left, broken into three short pointed streaks and three small shards.'''),
        'pk_open': (sheet([(half(chest, .68), 400, 560)]), f'''in.png shows a closed royal treasure chest on flat magenta. Draw TWO pictures of this same chest side by side, far apart, not touching, both at the size of in.png, each about 42 % of the picture width, the bodies standing on the same ground line. The body of the chest (front panel, gold bands, feet) is exactly that of in.png, {KEEP}.

LEFT: the domed lid is lifted by a hand's width, parallel, bright yellow-white light shines out of the gap along its whole width.
RIGHT: the lid is thrown fully open and stands upright behind the body, so that we see its golden inner side from the front; the chest is filled to the brim with a heap of shining round gold coins without any sign, two gold ingots, a pearl string and a few gems; the lotus lock plate stays on the front of the body.'''),
        'pk_rays': (side(half(chest, .5)), f'''in.png shows a treasure chest on flat magenta: {REF}TWO pictures, one above the other, far apart, not touching, each left-right symmetric and about 80 % of the picture width: a FAN OF TREASURE LIGHT that shoots up out of an open chest which is not drawn.

TOP: nine separate thick pointed light rays spreading upwards like an open hand fan from one narrow foot, long and short in turn, pale yellow core, golden edge, orange outline. BOTTOM: the same fan turned by half a ray, so that the long rays stand where the short ones were, with small four-point sparkles between the tips. Clean flat cartoon shapes, few big rays.'''),
        'ph_roar': (big(tiger), f'''in.png shows the head of a white tiger god on flat magenta. Keep this exact head: same place, same size, same ears, gold ornament, gem, stripes, eyes, nose, cheek fur, colours, outline and shading, pixel for pixel wherever possible.

The ONLY change: the mouth is now WIDE OPEN in a roar. The lower jaw drops down by about 35 % of the head height, the upper lip and the two long upper fangs stay where they were, two shorter fangs stand on the lower jaw, the inside of the mouth is deep navy blue with a blue tongue and an ice-blue glow in the throat, the nose is wrinkled, the brows are angrier. The chin gets lower, the rest does not move.'''),
        'ph_claw': (side(half(tiger, .6)), f'''in.png shows a white tiger on flat magenta: {REF}FOUR frames of THREE CLAW SLASH MARKS ripping through the air, {GRID4}. Every mark is a long pointed blade-like gash, the three are parallel, slanted from the UPPER RIGHT to the LOWER LEFT, wide spaced: white core, ice-blue edge, deep royal blue outline.

Frame 1: the three marks have just begun at the upper right, short, pointed. Frame 2: full length, thick in the middle, very sharp ends. Frame 3: full length but thin, with jagged ice splinters along them. Frame 4: only short broken pieces at the lower left and four ice splinters.'''),
        'ph_ice': (side(ice), f'''in.png shows a cluster of ice crystals on flat magenta: {REF}FOUR frames of ICE SPIKES bursting out of the ground, {GRID4}, each frame left-right symmetric, wider than tall, standing on a straight ground line that is not drawn.

Frame 1: five short pointed crystals just coming out. Frame 2: a wide crown of nine big crystals, the middle ones nearly upright, the outer ones leaning far out to both sides. Frame 3: the same crown cracked, white gaps between broken blocks, tips flying off. Frame 4: ten separate ice splinters flying outwards in a wide half circle, the middle is empty.'''),
        'ts_leaf': (side(arrow), f'''in.png shows an arrow with green feathers on flat magenta: {REF}FOUR frames of a GREEN WIND BURST that shoots straight UP behind a flying arrow which is not drawn, {GRID4}, each frame left-right symmetric and taller than wide.

Frame 1: a short thick swirl of wind at the foot, two curled streaks. Frame 2: a tall pointed column of wind, two big streaks winding around an empty middle, six chunky green leaves around it. Frame 3: the column thinner and broken into four separate curled streaks, the leaves further out. Frame 4: only eight separate green leaves in a wide ring and two small wind curls. Wind streaks: white core, light green, emerald edge, deep green outline.'''),
        'nt_ring': (side(half(drum, .7)), f'''in.png shows an ancient bronze drum on flat magenta: {REF}FOUR frames of the SOUND WAVE of this drum, seen slightly from above as flat wide ELLIPSES (three times as wide as tall), on a grid of 2 columns and 2 rows, read from the top left, far apart, never touching, each left-right symmetric with an EMPTY middle that shows the flat magenta background.

Frame 1: a small thick golden ring. Frame 2: a wider ring made like the band of a bronze drum: thick gold band with bold triangular teeth pointing outwards. Frame 3: the widest ring, the band is cut into twelve separate curved gold plates with gaps between them, teeth outwards. Frame 4: only twelve small separate gold triangles in the same wide ellipse. Polished gold, orange shadows, dark brown outline.'''),
        'mc_stamp': (side(half(seal, .7)), f'''in.png shows a jade seal with a golden dragon on flat magenta: {REF}FOUR frames of the SHOCK WAVE when this heavy seal, which is not drawn, is stamped on the ground, {GRID4}, each frame left-right symmetric, three times as wide as tall, flat on the ground.

Frame 1: a compact low burst: short thick violet and gold flames pressed out to the left and right under the seal. Frame 2: the full wave: two big curled cloud-like waves of violet energy rolling out to the left and right, with gold edges and pale lilac cores. Frame 3: the waves far out to both sides, thinner, curled like dragon clouds, the middle is EMPTY. Frame 4: only small separate violet and gold cloud curls and four gold sparks at the far left and right. Violet body (deep violet, never pink), gold edge, very dark violet outline.'''),
        'tr_spark': (side(forge), f'''in.png shows a forge flame on flat magenta: {REF}FOUR frames of the SPARKS when a war hammer, which is not drawn, hits a glowing blade on an anvil, {GRID4}, each frame left-right symmetric, a half circle opening upwards, wider than tall.

Frame 1: a compact white-yellow flash star with eight thick short rays, the lower half cut off flat. Frame 2: a wide fan of eleven long thick pointed sparks shooting out to the left, up and right, white-yellow core, orange body, red outline. Frame 3: the middle is empty, the eleven sparks are separate drops further out, curved, their points outwards, with small round embers between them. Frame 4: only ten small separate drops of hot metal far out, falling down at both sides.'''),
        'tc_beam': (side(half(pot, .6)), f'''in.png shows a magic bronze furnace on flat magenta: {REF}FOUR frames of the MAGIC ENERGY that shoots straight up out of the furnace, which is not drawn, {GRID4}, each frame nearly symmetric and taller than wide, with one narrow foot at the bottom.

The energy is made of FIVE thick twisted ribbons, each in one pure colour: fire red, earth yellow, silver white, water blue, leaf green, with white highlights and one dark outline. Frame 1: a short knot of the five ribbons, like a flame. Frame 2: the five ribbons twist around each other into a tall column that opens at the top like a flower. Frame 3: the ribbons spread wide like a fountain, curling down at both sides, the foot gets thin. Frame 4: only ten small separate curls and drops of the five colours in a wide half circle, the middle is empty.'''),
    }


if __name__ == '__main__':
    todo = []
    for k, (pic, text) in jobs().items():
        for run in '12':
            if art(k + run).exists():
                continue
            d = H / f'raw/{k}{run}'
            d.mkdir(parents=True, exist_ok=True)
            pic.save(d / 'in.png')
            (H / f'jobs/{k}{run}.txt').write_text(EDIT + text + '\n\n' + STYLE + TAIL)
            todo.append(k + run)
    print(*todo)
