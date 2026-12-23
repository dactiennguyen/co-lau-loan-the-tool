"""masters.py: prompts of the emblems of titles 9402-9411, two designs each, every moving part already a separate object.
The reference picture shows the two approved titles and two originals, so that the whole set keeps one look."""
from PIL import Image
from cut import H, art
from prompts import STYLE, TAIL
from refs import frames

HEAD = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png shows, enlarged on a flat magenta #FF00FF background, four title badges of a 2D chibi mobile RPG set in ancient Vietnam: an emblem above lines of letters. Use them ONLY as the reference for how the emblem is rendered: clean vector-like cartoon shapes, one bold dark outline, glossy two or three tone shading, polished gold, few big parts. The new picture must look like the next badge of the same set by the same artist. Remove all of them, letters included, and draw new objects. Do not copy any of these objects.

Draw a NEW picture with separate objects, far apart, never touching or overlapping each other, nothing cut by the border:
'''
CLOUD = 'ONE curled cartoon cloud, wide and low, white with pale ice-blue shadows and a deep blue outline, two big spiral curls, drifting to the right. '
GEMS = 'FIVE separate big cut gems in a row, each of another shape and colour: red round, orange teardrop, sky blue square, violet oval, emerald green hexagon; each about 9 % of the picture width, thick dark outline, one white gloss. '
ARROW = 'ONE war arrow standing exactly vertical, tip UP, half as tall as the picture: wide leaf-shaped steel head with an emerald gem at its socket, thick dark wood shaft, three chunky green feathers at the foot. '
JOBS = {
    # 9402 violet, silver, yellow talismans
    'diet_quy_a': '''LEFT (about 15 % of the picture width, almost the full height): ONE demon-slaying sword standing exactly vertical, tip DOWN: broad polished silver blade with a violet groove, gold guard shaped like two curled clouds, violet wrapped grip, round gold pommel with a violet gem.
CENTRE (about 45 % of the width): the head of a GHOST DEMON seen straight from the front, perfectly symmetric, round and chubby: pale violet face, two short dark-violet horns, big round glowing yellow-green eyes with angry lids, jagged dark grin with two white fangs, a crown of thick violet spirit flames as hair.
RIGHT (about 13 % of the width, half the height): ONE paper talisman standing upright: a long strip of bright yellow paper, slightly curved, thick red border, in its middle one big simple red spiral mark and two red dots; no letters, no writing.''',
    'diet_quy_b': '''LEFT (about 15 % of the picture width, almost the full height): ONE demon-slaying sword standing exactly vertical, tip DOWN: wide silver blade with a row of three small gold discs set in it, gold guard shaped like a pair of wings, dark violet grip, gold ring pommel.
CENTRE (about 45 % of the width): a DEMON SKULL seen straight from the front, perfectly symmetric, wide and low: pale lilac bone, two thick curved indigo horns with gold rings, deep eye holes with glowing violet-white flames inside, big upper fangs, thick violet spirit flames around its back.
RIGHT (about 13 % of the width, half the height): ONE paper talisman standing upright: a long strip of bright yellow paper, slightly curved, thick red border, in its middle one big simple red spiral mark and two red dots; no letters, no writing.''',
    # 9403 white, ice blue, silver
    'doc_co_a': '''LEFT (about 16 % of the picture width, almost the full height): ONE legendary sword standing exactly vertical, tip DOWN: wide blade of white jade and polished steel with a glowing sky-blue core line, silver guard shaped like two spread crane wings, dark blue wrapped grip, silver pommel with a round blue gem.
CENTRE (about 50 % of the width): ONE lonely MOUNTAIN PEAK, wide and low, perfectly symmetric: one tall rock spire in the middle between two lower ones, big clean facets in slate blue, thick caps of white snow, a dark narrow cleft in the top of the middle spire where a sword can stand.
RIGHT (about 22 % of the width): ''' + CLOUD,
    'doc_co_b': '''LEFT (about 16 % of the picture width, almost the full height): ONE legendary sword standing exactly vertical, tip DOWN: wide blade of white jade and polished steel with a glowing sky-blue core line, silver guard shaped like two spread crane wings, dark blue wrapped grip, silver pommel with a round blue gem.
CENTRE (about 45 % of the width): the LONELY SWORD MASTER, head and shoulders, chibi with a big head, seen straight from the front, perfectly symmetric: a wide silver-white conical straw hat whose shadow hides the upper face, two sharp glowing ice-blue eyes shining out of the shadow, long white hair locks at both sides, a high slate-blue collar covering the mouth, a short white fur cape with silver clasps on the shoulders.
RIGHT (about 22 % of the width): ''' + CLOUD,
    # 9404 gold, red
    'dai_gia_a': '''CENTRE (about 45 % of the picture width): the head of a RICH GOLDEN DRAGON seen straight from the front, perfectly symmetric, chubby and proud: polished gold face, round snout with two big nostrils, thick red eyebrows shaped like flames, big bright eyes with round dark pupils, gold antlers, red and orange mane in chunky locks around the cheeks, happy closed smile with two small white fangs, two thick gold whiskers curling upwards.
LEFT (about 16 % of the width): ONE golden dragon PAW alone, seen from the front, four chunky toes with white claws curled over an edge as if it holds the rim of a big coin that is not drawn, short gold scaly wrist.
RIGHT (about 22 % of the width): ONE small heap of treasure: three shiny gold boat-shaped ingots and some round plain gold coins without any sign, with one red gem.''',
    'dai_gia_b': '''CENTRE-LEFT (about 60 % of the picture width): ONE GOLDEN DRAGON whose thick body is bent into a closed round RING seen straight from the front; the INSIDE of the ring is an empty perfect circle that shows the flat magenta background (its diameter is half of the ring's); the dragon's big chubby head rests on the top middle of the ring and looks straight at the viewer, perfectly symmetric head: polished gold face, red flame eyebrows, big bright eyes, gold antlers, red-orange mane, two curled whiskers; two front paws with white claws grip the ring from outside at the left and the right; big smooth gold belly plates, a red flame fin along the outer edge, the tail tip as a red flame at the bottom right.
RIGHT (about 22 % of the width): ONE small heap of treasure: three shiny gold boat-shaped ingots and some round plain gold coins without any sign, with one red gem.''',
    # 9405 jade, gold
    'phu_kha_a': '''TOP CENTRE (about 50 % of the picture width, upper two thirds of the picture): a royal TREASURE CHEST, CLOSED, seen straight from the front, perfectly symmetric, chunky and wide: emerald jade panels, very thick polished gold frame with round studs, a domed lid, a big gold lock plate shaped like a round dragon face with a red gem, two gold ring handles at the sides, four short gold feet.
BOTTOM (one row under the chest): ''' + GEMS,
    'phu_kha_b': '''TOP CENTRE (about 50 % of the picture width, upper two thirds of the picture): a royal TREASURE CHEST, CLOSED, seen straight from the front, perfectly symmetric, chunky and wide: deep teal lacquer, very thick gold bands, the domed lid is shaped like the back of a golden turtle shell with jade plates, a gold lotus as lock plate, a small gold dragon head at each upper corner, four gold claw feet.
BOTTOM (one row under the chest): ''' + GEMS,
    # 9406 ice blue, white
    'phuc_ho_a': '''CENTRE-LEFT (about 55 % of the picture width): the head of the WHITE TIGER GOD seen straight from the front, perfectly symmetric, big and round, chibi: snow-white fur in big chunky shapes, bold deep-blue stripes on forehead and cheeks, round ears, fierce glowing ice-blue eyes under heavy brows, blue nose, mouth CLOSED with two long white fangs over the lower lip, thick pointed cheek fur like ice blades, on the forehead a gold ornament with a sky-blue gem.
RIGHT (about 22 % of the width): ONE cluster of three big pointed ICE CRYSTALS growing upwards and slightly to the right, pale blue with white facets and a deep blue outline.''',
    'phuc_ho_b': '''CENTRE-LEFT (about 55 % of the picture width): the head of a WHITE TIGER seen straight from the front, perfectly symmetric, big and round, chibi, wearing a hero's war crown: a wide gold and royal blue headband with a big sky-blue gem and two small gold wings; snow-white fur, bold navy stripes, fierce glowing ice-blue eyes, blue nose, mouth CLOSED with two long white fangs, mane of sharp ice-blue fur tips around the face.
RIGHT (about 22 % of the width): ONE cluster of three big pointed ICE CRYSTALS growing upwards and slightly to the right, pale blue with white facets and a deep blue outline.''',
    # 9407 green, brown, bone
    'tho_san_a': '''TOP LEFT (about 60 % of the picture width, very wide and low): ONE war BOW lying horizontally, seen from the front, perfectly symmetric, its two limbs sweeping out to the left and right and up like a pair of wings: thick dark carved wood, gold bands, green leather grip in the middle, gold tips; the bow has NO string at all.
BOTTOM LEFT (about 40 % of the width): the SKULL OF A HORNED MONSTER seen straight from the front, perfectly symmetric, wide and low: ivory bone with brown shadows, two big curved dark-brown horns, deep eye holes with glowing emerald-green eyes, four big fangs, one crack in the forehead.
RIGHT: ''' + ARROW,
    'tho_san_b': '''TOP LEFT (about 60 % of the picture width, very wide and low): ONE war BOW lying horizontally, seen from the front, perfectly symmetric, its two limbs sweeping out to the left and right and up like a pair of wings: emerald green lacquer, gold bands, gold leaf ornaments, brown leather grip in the middle, gold tips; the bow has NO string at all.
BOTTOM LEFT (about 40 % of the width): the head of a WILD FOREST BEAST seen straight from the front, perfectly symmetric, wide and low: dark green-brown shaggy fur in big chunky shapes, two boar tusks, two ram horns in ivory and brown, glowing yellow-green eyes, broad dark snout, snarling closed mouth.
RIGHT: ''' + ARROW,
    # 9408 red, bronze
    'nhat_thong_a': '''CENTRE (about 45 % of the picture width): the big round face of an ancient Vietnamese BRONZE DRUM seen exactly from the front like a round shield, perfectly symmetric: polished golden bronze, in the middle a star with twelve thick rays, around it two wide plain rings and one ring of simple flying crane birds in bold flat shapes, thick rounded rim with eight round studs.
LEFT (about 24 % of the width, almost the full height): ONE war banner on an exactly vertical dark-red pole with a gold spear tip: a big crimson triangular flag with a thick gold border and wavy edge, waving to the LEFT of the pole, with one gold cloud curl on it; no star, no letters.
RIGHT (about 10 % of the width): ONE drumstick standing exactly vertical, its big round red padded head with gold ring at the TOP, dark wood handle.''',
    'nhat_thong_b': '''CENTRE (about 45 % of the picture width): an ancient Vietnamese BRONZE DRUM standing on the ground, seen from the front and slightly from above, perfectly symmetric: the round top face shows as a wide flat ellipse with a twelve-ray star, the body below has the typical waist with bulging shoulder and wide foot, polished golden bronze with teal-green shadows, one band of simple boat shapes, two thick handles at the sides.
LEFT (about 24 % of the width, almost the full height): ONE war banner on an exactly vertical dark-red pole with a gold spear tip: a big crimson triangular flag with a thick gold border and wavy edge, waving to the LEFT of the pole, with one gold cloud curl on it; no star, no letters.
RIGHT (about 10 % of the width): ONE drumstick standing exactly vertical, its big round red padded head with gold ring at the TOP, dark wood handle.''',
    # 9409 violet, jade
    'minh_chu_a': '''CENTRE (about 42 % of the picture width): the IMPERIAL JADE SEAL seen straight from the front, perfectly symmetric: a thick square block of glowing green jade with gold corner plates and a gold base rim, on its top a proud golden dragon head between two curled dragon bodies as the handle, one violet gem in the middle of the front face; no letters.
LEFT (about 14 % of the width, almost the full height): ONE noble straight sword in its scabbard standing exactly vertical, hilt UP: violet lacquer scabbard with three gold bands, gold guard, violet grip with a jade pommel.
RIGHT (about 20 % of the width): ONE wide silk ribbon end, violet with a gold border, hanging down and waving to the right, split end like a swallow tail.''',
    'minh_chu_b': '''CENTRE (about 42 % of the picture width): a ROYAL SEAL seen straight from the front, perfectly symmetric: a thick square block of deep violet crystal with gold corner plates and a wide gold base, on its top a golden phoenix with both wings raised as the handle, one round green jade disc in the middle of the front face; no letters.
LEFT (about 14 % of the width, almost the full height): ONE noble straight sword in its scabbard standing exactly vertical, hilt UP: violet lacquer scabbard with three gold bands, gold guard, violet grip with a jade pommel.
RIGHT (about 20 % of the width): ONE wide silk ribbon end, violet with a gold border, hanging down and waving to the right, split end like a swallow tail.''',
    # 9410 orange, steel
    'than_ren_a': '''CENTRE (about 50 % of the picture width): a big blacksmith's ANVIL seen straight from the front, perfectly symmetric, wide and low: dark blue steel with bright polished edges, a gold band with three rivets and a gold flame ornament on its front, horns at both sides, standing on a short thick wooden block with a gold ring. On the flat top lies ONE red-hot glowing sword blade, horizontal, yellow in the middle and orange at both ends.
LEFT (about 18 % of the width, almost the full height): ONE huge war HAMMER of the smith god standing exactly vertical, head at the TOP: a massive steel block head with gold edges and a glowing orange gem on its side, thick brown leather handle, gold pommel.
RIGHT (about 18 % of the width): ONE tall forge flame with three licks, red outline, orange to yellow core.''',
    'than_ren_b': '''CENTRE (about 50 % of the picture width): a magic ANVIL seen straight from the front, perfectly symmetric, wide and low: its body is the head of a bronze guardian lion (Vietnamese nghe) with glowing orange eyes and a closed mouth, its flat top is polished dark blue steel with gold edges and two pointed horns at the sides. On the flat top lies ONE red-hot glowing sword blade, horizontal, yellow in the middle and orange at both ends.
LEFT (about 18 % of the width, almost the full height): ONE huge war HAMMER of the smith god standing exactly vertical, head at the TOP: a massive steel block head with gold edges and a glowing orange gem on its side, thick brown leather handle, gold pommel.
RIGHT (about 18 % of the width): ONE tall forge flame with three licks, red outline, orange to yellow core.''',
    # 9411 bronze and five colours
    'thien_cong_a': '''TOP CENTRE (about 45 % of the picture width, under the lid with a clear gap): the BODY of a magic alchemy FURNACE seen straight from the front, perfectly symmetric: a round fat bronze cauldron with polished gold rim, three short lion-claw feet, two upright ring handles, on the belly a round window with a black and white yin-yang disc in a gold ring, around it simple thick gold bars; the open top shows a dark hole with orange glow.
TOP CENTRE, ABOVE the body, separate: its LID, a low bronze dome with a gold flame-shaped knob and three round holes.
BOTTOM (one row): FIVE separate round glass ORBS, each about 9 % of the picture width, thick dark outline, one white gloss, a simple symbol inside: fire red with a flame, earth yellow with a mountain, metal silver-white with a sword blade, water blue with a wave, wood green with a leaf.''',
    'thien_cong_b': '''TOP CENTRE (about 45 % of the picture width, under the lid with a clear gap): the BODY of a magic alchemy FURNACE seen straight from the front, perfectly symmetric: an eight-sided bronze cauldron with teal enamel panels and thick gold edges, two golden dragon heads as handles at the sides, three strong gold feet, in the front panel an open arched fire door with bright orange flames inside; the open top shows a dark hole with orange glow.
TOP CENTRE, ABOVE the body, separate: its LID, a small pagoda roof in bronze and teal with upturned gold corners and a red gem on top.
BOTTOM (one row): FIVE separate round glass ORBS, each about 9 % of the picture width, thick dark outline, one white gloss, a simple symbol inside: fire red with a flame, earth yellow with a mountain, metal silver-white with a sword blade, water blue with a wave, wood green with a leaf.''',
}


def reference():
    """The two approved titles and two originals, enlarged on magenta."""
    out = Image.new('RGBA', (1536, 1024), (255, 0, 255, 255))
    for k, (n, folder) in enumerate(((9400, H / 'out/sheet'), (9401, H / 'out/sheet'), (9264, None), (9288, None))):
        f = frames(n, *([folder] if folder else []))[0][0]
        f = f.crop(f.getchannel('A').point(lambda v: 255 * (v > 3)).getbbox())
        z = min(700 / f.width, 480 / f.height)
        f = f.resize((round(f.width * z), round(f.height * z)), Image.LANCZOS)
        out.alpha_composite(f, (384 + (k % 2) * 768 - f.width // 2, 256 + (k // 2) * 512 - f.height // 2))
    return out.convert('RGB')


if __name__ == '__main__':
    (H / 'jobs').mkdir(exist_ok=True)
    ref = reference()
    todo = [k for k in JOBS if not art(k).exists()]
    for k in todo:
        (H / f'raw/{k}').mkdir(parents=True, exist_ok=True)
        ref.save(H / f'raw/{k}/in.png')
        (H / f'jobs/{k}.txt').write_text(HEAD + JOBS[k] + '\n\n' + STYLE + TAIL)
    print(*todo)
