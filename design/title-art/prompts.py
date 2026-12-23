"""prompts.py: writes jobs/<job>.txt and raw/<job>/in.png of the master emblems."""
import shutil, subprocess, sys
from pathlib import Path
H = Path(__file__).resolve().parent
STYLE = (H.parents[1] / '.claude/skills/art-style/style_prompt.txt').read_text().strip()
HEAD = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png shows, enlarged on a flat magenta #FF00FF background, four original title badges of a 2D chibi mobile RPG set in ancient Vietnam: an emblem above two lines of letters. Use them ONLY as the reference for how the emblem is rendered: clean vector-like cartoon shapes, bold dark outline, glossy two or three tone shading, few big parts. Remove all of them, letters included, and draw new objects. Do not copy any of these objects.

Draw a NEW picture with separate objects side by side, far apart, never touching each other, nothing cut by the border:
'''
TAIL = '''

IT IS SHOWN IN THE GAME ONLY ABOUT 110 PIXELS WIDE. These points win over STYLE:
- few big clear parts; nothing thinner than 1/40 of the object; no hair-thin strands, no dense pattern;
- strong contrast between neighbouring parts, deep colours in the shadows;
- one bold, smooth, even dark outline around each whole object;
- only what is described: no extra dragons, birds, clouds, scrolls or sparkles;
- no glow, no halo, no ground shadow, no text, no letters, no numbers, no card, no frame, no watermark.

The background is flat magenta #FF00FF, perfectly flat, everywhere outside the objects and in every gap and hole. No pink or magenta in the objects.
'''
FIRE = 'LEFT (about 25 % of the picture width): ONE separate tall flame tongue with three licks, deep red outline, red to orange to yellow core, leaning slightly to the left. '
SPEAR = 'LEFT (about 12 % of the picture width, almost the full height): ONE separate war spear standing exactly vertical, tip up: wide leaf-shaped steel blade with a gold socket, a short red tassel under the blade, dark red shaft, gold butt cap. '
JOBS = {
    'chua_te_a': FIRE + '''CENTRE-RIGHT (about 55 % of the picture width): the head of a DEMON LORD of the underworld, seen straight from the front, perfectly symmetric, wide and low. Deep crimson skin, two thick dark-gold horns curving out and up, fierce glowing yellow eyes under heavy black brows, broad flat nose, mouth CLOSED in a snarl with two big white tusks pointing up, a short mane of dark violet-black flame-shaped locks around the cheeks, a gold forehead plate with one red gem. Menacing but chibi: big head, round chunky shapes.''',
    'chua_te_b': FIRE + '''CENTRE-RIGHT (about 55 % of the picture width): the head of a BUFFALO DEMON KING, seen straight from the front, perfectly symmetric, wide and low. Very wide black buffalo horns with gold rings and gold tips sweeping out then up, dark maroon face, glowing orange eyes, a gold ring in the nose, mouth CLOSED with two lower tusks, small pointed ears, a gold crown band with a red gem between the horns, flame-red hair tuft on top. Menacing but chibi: big head, round chunky shapes.''',
    'chua_te_c': FIRE + '''CENTRE-RIGHT (about 55 % of the picture width): a DEMON WAR MASK, seen straight from the front, perfectly symmetric, wide and low. Black lacquer and crimson mask with thick polished gold edges, four horns (two big curved ones outside, two small ones inside), slanted glowing yellow-white eyes, heavy gold brows shaped like flames, jaw CLOSED with a row of big white fangs, crimson flame-shaped crest on both cheeks. Menacing but chibi: round chunky shapes.''',
    'chien_than_a': SPEAR + '''CENTRE-RIGHT (about 55 % of the picture width): a ROUND SHIELD seen straight from the front with a WAR HELMET in front of it, perfectly symmetric. Shield: deep royal blue face, thick polished gold rim with round studs, a simple gold sunburst star like the centre of a Vietnamese bronze drum showing around the helmet. Helmet: ancient Vietnamese general, gold dome with blue enamel, gold cheek guards, open dark face with two determined glowing white-blue eyes, a big red plume standing on top.''',
    'chien_than_b': SPEAR + '''CENTRE-RIGHT (about 55 % of the picture width): a big WAR HELMET seen straight from the front, perfectly symmetric, with two wide golden feathered wings spreading from its sides, three layers of chunky feathers each. Helmet: polished gold with royal blue enamel panels, gold brow plate with one blue gem, cheek guards, dark face opening with two glowing white-blue eyes, a big red plume standing on top.''',
    'chien_than_c': SPEAR + '''CENTRE-RIGHT (about 55 % of the picture width): a GOLDEN LION-HEAD SHIELD seen straight from the front, perfectly symmetric: a round royal blue shield with a thick gold rim, and on it a bold golden guardian lion face (Vietnamese nghe) with blue gem eyes, curly chunky mane, strong brows and closed mouth; a short red plume crest stands on the top of the rim and two red ribbons hang at the sides.''',
}
if __name__ == '__main__':
    ref = H / 'raw/refs.png'
    ref.parent.mkdir(exist_ok=True)
    (H / 'jobs').mkdir(exist_ok=True)
    subprocess.run([sys.executable, H / 'refs.py', ref], check=True)
    for k, t in JOBS.items():
        (H / 'raw' / k).mkdir(exist_ok=True)
        shutil.copy(ref, H / 'raw' / k / 'in.png')
        (H / f'jobs/{k}.txt').write_text(HEAD + t + '\n\n' + STYLE + TAIL)
    print(*JOBS)
