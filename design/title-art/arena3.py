"""arena3.py [JOB ...]: third round of the arena titles, all about the fighting stage (lôi đài): dai_* = the stage with drum, gong, shield, fists;
vs_* = a fighter in front of the war drum. Each emblem is ONE finished drawing; the moving parts are drawn out of the chosen one later."""
import sys
from PIL import Image
from cut import H, art
from refs import frames

HEAD = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png shows, enlarged on flat magenta #FF00FF, four title badges of a 2D chibi mobile RPG set in ancient Vietnam: an emblem above two lines of letters. They are the reference for how the emblem is rendered: clean cartoon shapes, one bold dark outline, glossy two or three tone shading, few big parts. The new emblem must look like the next badge of the same set by the same artist. Remove all of them, letters included. Do not copy any of these objects.

Draw ONE new emblem, a single connected group in the middle of the picture, about 80 % of the picture width, nothing cut by the border. Theme: a martial arts tournament on a "loi dai", the raised fighting stage of old Vietnam.
'''
TAIL = '''

HOW IT IS DRAWN:
- a strong compact silhouette, wide at the foot and highest in the middle, symmetric as a whole; the parts overlap each other and belong together, with a clear front, middle and back; what lies behind is darker;
- smooth shading from a light top to a deep shadow at the bottom of every part, one soft white highlight on metal and lacquer, short cast shadows of the front parts on the parts behind;
- one bold, smooth, dark outline around the whole group, thinner lines inside;
- rich clean colours, as described, strong contrast between neighbouring parts.
IT IS SHOWN ONLY ABOUT 150 PIXELS WIDE: few big parts, nothing thinner than 1/40 of the emblem. No filigree, no scrolls, no engraved patterns, no rows of tiny studs, no extra jewels, no sparkles, no smoke, no glow, no halo, no texture, no ground shadow.
Only what is described. No text, no letters, no signs on the flags, no numbers, no card, no frame, no watermark.
The background is flat magenta #FF00FF, perfectly flat, everywhere outside the emblem and in every gap. No pink or magenta in the emblem.
'''
STAGE = '''FOOT: the fighting stage seen straight from the front and slightly from above: a wide low platform of %s with three broad steps in the middle; at each front corner a short thick %s post with a round %s knob; two thick ropes hang in a soft curve from the posts to the stage edge.
'''
DRUM = 'BEHIND THE FIGHTER: a very big round war drum seen straight from the front like a disc, %s; it frames the head and the shoulders. '
JOBS = {
    'dai_1': STAGE % ('dark red lacquered wood with a gold edge', 'red', 'gold') +
    '''ON THE STAGE: ONE huge round WAR DRUM facing the viewer, cream drum skin with one simple gold sun in the middle, thick red lacquer rim with a gold ring; on top of the drum a simple gold champion's crown.
BEHIND THE DRUM: two broad steel swords with gold guards, crossed, tips up, reaching out to the upper left and upper right.
AT BOTH SIDES: one tall red pole with a gold tip and a long swallow-tailed crimson banner with a gold border, waving outwards.''',
    'dai_2': STAGE % ('blue-grey stone with a silver edge', 'royal blue', 'silver') +
    '''ON THE STAGE: ONE big round SILVER GONG facing the viewer, polished silver with a raised boss in the middle and one wide plain ring, hanging in a strong royal blue wooden gate frame whose roof beam curves up at both ends.
BEHIND THE GONG: two war spears with broad steel blades and short blue tassels, crossed, tips up, reaching out to the upper left and upper right.
AT BOTH SIDES: one tall blue pole with a silver tip and a long swallow-tailed royal blue banner with a silver-white border, waving outwards.''',
    'dai_3': STAGE % ('brown wooden beams with a copper edge', 'dark green', 'copper') +
    '''ON THE STAGE: ONE big round COPPER SHIELD facing the viewer, polished red copper, thick rim, one plain round boss in the middle and one simple dent of an old fight.
BEHIND THE SHIELD: two heavy battle axes with wide steel blades and dark wood shafts, crossed, blades up, reaching out to the upper left and upper right.
AT BOTH SIDES: one tall dark green pole with a copper tip and a long swallow-tailed emerald green banner with a copper border, waving outwards.''',
    'dai_4': STAGE % ('plain warm brown wooden planks with a red edge', 'red', 'orange') +
    '''ON THE STAGE: TWO big clenched FISTS of two fighters, one coming from the left and one from the right, wrapped in white cloth bands, forearms with red wrist guards, hitting each other knuckles to knuckles exactly in the middle; behind the point of impact one bold yellow and orange star burst with eight thick points.
AT BOTH SIDES: one tall cartoon flame with three curled tongues, red outside, orange, yellow in the middle.''',
    'vs_1': DRUM % 'cream skin, thick red lacquer rim with a gold ring' + '''Two broad steel swords with gold guards stick out crossed from behind the drum to the upper left and upper right.
THE FIGHTER, head and shoulders down to the chest, chibi with a big head, seen from the front: the young CHAMPION of the tournament, spiky black hair tied up with a red ribbon, a plain gold forehead band, thick confident eyebrows, bright brown eyes, winner's smile; red martial arts jacket with broad gold collar, big plain gold shoulder guards, arms crossed over the chest.
FOOT: the red wooden edge of the fighting stage with a thick rope in front, a short red post with a round gold knob at each end.''',
    'vs_2': DRUM % 'pale blue-white skin, thick royal blue rim with a silver ring' + '''Two war spears with broad steel blades and blue tassels stick out crossed from behind the drum to the upper left and upper right.
THE FIGHTER, head and shoulders down to the chest, chibi with a big head, seen from the front: a proud young WOMAN fighter, long dark hair in a high ponytail swinging to one side, a plain silver forehead band, sharp blue eyes, calm half smile; royal blue martial arts jacket with a white collar, plain silver shoulder guards, one fist pressed into the other palm in a fighter's salute in front of the chest.
FOOT: the blue-grey edge of the fighting stage with a thick rope in front, a short blue post with a round silver knob at each end.''',
    'vs_3': DRUM % 'tan skin, thick dark green rim with a copper ring' + '''Two heavy battle axes with wide steel blades stick out crossed from behind the drum to the upper left and upper right.
THE FIGHTER, head and shoulders down to the chest, chibi with a big head, seen from the front: a burly good-natured STRONGMAN, shaved head with a short dark topknot, dark green headband, bushy eyebrows, short dark beard, a wide grin, a small scar on one cheek; bare tanned shoulders with a dark green vest, plain copper arm rings, both fists planted against each other in front of the chest.
FOOT: the brown wooden edge of the fighting stage with a thick rope in front, a short green post with a round copper knob at each end.''',
    'vs_4': '''BEHIND THE FIGHTER: a round war drum seen straight from the front like a disc, cream skin, thick red rim; a tall cartoon flame with three curled tongues, red, orange, yellow, rises at each side of it.
THE FIGHTER, head and shoulders down to the chest, chibi with a big head, seen from the front: a hot-headed young BOXER, messy brown hair, wide white headband whose two ends fly to one side, determined eyes, a small plaster on the nose, teeth clenched; sleeveless orange-red jacket, both fists wrapped in white cloth bands raised in front of the chest, ready to fight.
FOOT: the brown wooden edge of the fighting stage with a thick rope in front, a short red post with a round orange knob at each end.''',
}


def reference():
    out = Image.new('RGBA', (1536, 1024), (255, 0, 255, 255))
    for k, (n, *folder) in enumerate(((9288,), (9291,), (9401, H / 'out/sheet'), (9403, H / 'out/sheet'))):
        f = frames(n, *folder)[0][0]
        f = f.crop(f.getchannel('A').point(lambda v: 255 * (v > 3)).getbbox())
        z = min(700 / f.width, 480 / f.height)
        f = f.resize((round(f.width * z), round(f.height * z)), Image.LANCZOS)
        out.alpha_composite(f, (384 + (k % 2) * 768 - f.width // 2, 256 + (k // 2) * 512 - f.height // 2))
    return out.convert('RGB')


if __name__ == '__main__':
    (H / 'jobs').mkdir(exist_ok=True)
    ref, todo = reference(), [k for k in sys.argv[1:] or JOBS if not art(k).exists()]
    for k in todo:
        (H / f'raw/{k}').mkdir(parents=True, exist_ok=True)
        ref.save(H / f'raw/{k}/in.png')
        (H / f'jobs/{k}.txt').write_text(HEAD + JOBS[k] + TAIL)
    print(*todo)
