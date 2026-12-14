"""Prompt Codex cho nền trận theo bản đồ (docs/app/battle-screen.md#nền-theo-bản-đồ-remake).
  prompts.py ngang <tên> <ảnh bản đồ>   -> raw/<tên>/       ảnh bản đồ: maps.py
  prompts.py doc <tên...>               -> raw/<tên>_doc/   vẽ theo bản ngang đã chốt final/<tên>.png
Rồi: ls -d raw/* | xargs -P 6 -n 1 zsh scripts/job.sh ; finish.py ; soi từng ảnh ; install.py ; UiMock battle-map:<mã bản đồ>.
Bộ 14/12 vẽ hai lượt: lượt đầu ra ảnh phẳng (chủ game chê thiếu chiều sâu), lượt hai lấy ảnh phẳng làm map.png với prompt dưới đây."""
import sys
from pathlib import Path
from PIL import Image
W = Path(__file__).resolve().parents[1]; A = W.parents[2]/'games/Assets/GameAssets/unclassified'
STYLE = """RENDERING (matters as much as the subject): clean, bright 2D cartoon background for a casual mobile RPG, the same look as in.png.
Crisp smooth dark-coloured outlines (a dark shade of each material, never pure black), big simple readable shapes, smooth gradients inside
every shape, a few clean highlight shapes. Far layers are softer and paler than near layers. Clear, saturated colours.
NO grain, NO noise, NO canvas or brush texture, NO blur, NO photo-realism, NO 3D render, NO lens flare, NO tiny cluttered detail, NO lumpy or
broken lines. NO people, NO animals in the foreground, NO text, NO letters, NO interface, NO frame or border.
"""
SAVE = '\nSave the result as out.png in the current directory: copy the generated file exactly, do not resize or post-process it. Create only out.png.\n'
WIDE = """Two images. in.png is an ORIGINAL battle backdrop of a 2D Vietnamese fantasy mobile RPG: it is the reference for the DEPTH, the camera and the drawing style.
map.png shows the right PLACE: take the colours, the ground material, the plants and the mood from it (no floating platforms, no ladders).
TASK: use the image generation tool with both images and draw a battle backdrop of the place of map.png, with the same depth as in.png. Same artist as in.png: same line thickness, same foliage, cloud and rock
drawing, same soft shading and natural saturation. Do not copy the buildings of in.png.
DEPTH (the whole point, study in.png):
- Camera slightly ABOVE eye level looking gently down, so the ground is a surface receding into the distance from the bottom edge up to about 58% of the image height.
- NO straight horizontal line between ground and scenery and NO cross-section of soil, bricks or stones at the bottom. The ground flows into the scenery through curved shores, winding paths, slopes and overlapping bushes.
- At least five depth planes: (1) at the very bottom corners a few dark cropped foreground plants or rocks; (2) the open ground where fighters stand; (3) middle objects standing at DIFFERENT heights in the picture, some nearer and bigger,
  some further and smaller, overlapping each other, buildings, bridges or boats turned at a slight three-quarter angle; (4) a farther plane with much smaller buildings, trees or rocks; (5) far hills or cave walls, very pale and hazy.
- Atmospheric perspective: near = rich colour and darker lines, far = paler, bluer or mistier, thinner lines. Soft contact shadows on the ground under objects.
SPACE FOR THE GAME: wide 16:9. A puzzle board covers the middle third; fighters stand at about 25% and 75% of the width with their feet at about 78% of the height. Around those two spots (from 70% to 86% of the height) keep the ground open and level
(grass, path or floor only, no tall objects). The outer left and right parts carry the landmarks. Top 8% and bottom 8% may be cropped.
SCENE: """
TALL = """Two images. map.png is a finished WIDE battle backdrop of a 2D Vietnamese fantasy mobile RPG. in.png is the SQUARE backdrop the same game uses on upright phones: use it only
for the square framing (where the ground and the sky are), not for its subject.
TASK: use the image generation tool to draw the SQUARE 1:1 version of the place in map.png: same place, same landmarks, same colours, same light, same line and shading style, same depth.
Recompose it for a square: bring the left and right landmarks closer together so both are fully visible, keep everything at natural proportions (never squeeze or stretch), and show more sky (or cave ceiling) above.
SPACE FOR THE GAME: sky or ceiling from the top to about 35% of the height; landmarks and scenery between about 32% and 74%, at different distances, overlapping, smaller and hazier when farther. The open level ground runs from about 72%
to the bottom, receding naturally into the scenery through curved edges or a winding path (NO straight horizontal cut, NO cross-section of soil or bricks). Two fighters stand on it at 20% and 80% of the width with their feet at 88% of the height:
keep the ground around them free of tall objects. Only very small grass tufts or pebbles may touch the bottom corners; the lowest 8% is hidden by the interface.
"""
J = {
 'langque': 'the coastal village: thatched earthen houses, one near on the right, one further back on the left, a smaller cluster far away; a winding sandy village path from the bottom going between the houses down to a curved beach with a small boat; bamboo clump, banana trees, fish drying rack, straw stack, clay jar; a bay of blue sea with headlands and hazy hills.',
 'honggiang': 'the river landing in early evening: the river bends in a wide curve from the right foreground back between the hills; a wooden pier at an angle with a lantern post and a covered sampan on the left; a grassy bank with a footpath; reeds in the near corners; a banana tree on the right; rose pavilions on hills at different distances, a tiny red bridge far away in mist; dark blue starry sky fading to pale green.',
 'luyennguc': 'the hell cavern: a purple cobbled cave floor receding into the dark, with a winding crack of glowing blue light or a shallow pool leading the eye inward; purple rock pillars at different distances getting smaller and bluer, stalactites above, hanging blue vines with orange fruit, two stone braziers with fire (one nearer, one farther), cyan and magenta crystal clusters on ledges, blue crystal spires fading into violet mist far behind.',
 'cophong': 'a quiet misty coast: a wooden stilt house on a pier turned three-quarter on the left, a moored wooden boat, a curved grassy shore with a footpath, tiny palm islets at different distances on the calm pale teal sea, a big reddish-trunk tree and grey rocks on the right, a headland further back, muted olive-green sky with cream clouds.',
 'thacnuoc': 'a giant waterfall valley: waterfalls at three different distances between mossy cliffs with hanging vines, a stream winding from the falls through the middle toward the foreground, small floating green islets in mist, on the left an ancient weathered stone statue of a LION-DOG GUARDIAN BEAST (nghe) covered with vines (an animal statue: NO human face, NO Buddha), coral-red flowering bushes on the right, red-brown earth ground with grass tufts.',
 'nuibay': 'a cliff-top meadow above a sea of clouds at golden hour: amber-yellow sky, floating mountains with thin waterfalls at different distances getting paler, on the left a small wooden lookout pavilion with thatched roof at the end of a winding path, the curved edge of the cliff opening to the clouds in the middle, on the right a big orange-trunk tree and a plain stone marker.',
 'nguyetdam': 'Moon Lake at dusk: dusty red-violet sky, a large pale full moon at about 33% of the width and 15% of the height, turquoise stone pillars standing in the calm teal lake at many distances, a curved dark-teal grassy shore with a path, bamboo grove on the left, a small round clay hut with red tiled roof turned three-quarter on the right, moon reflection on the water.',
 'damngoc': 'an emerald lagoon country: deep green sky fading to light green, turquoise water channels winding between islands with green tops and lilac cliffs, orange-and-cream pagodas on islands at different distances, a small wooden plank bridge, a wooden trellis with hanging blue gourds in perspective on the left, a big banana tree on the right, bright grass ground with a path.',
 'sontrai': 'a bandit mountain stronghold: a palisade wall curving back in perspective, wooden watchtowers at two distances with plain red flags, log huts on cliffs, a rope bridge over a ravine in the middle distance, pine trees, snowy mountains, a weapon rack and barrel on the left, a big half-open log gate turned three-quarter on the right, yellow-green grass ground with a dirt track.',
 'doanhtrai': 'a military camp: rows of cream and red striped round tents getting smaller into the distance with plain red pennants, a dirt road winding between them to a wooden gate, a weapon rack with spears and shields on the left, straw training dummies and a big war drum on the right, rolling hills and pale blue mountains, brown earth drill ground with grass patches.',
 'luyennguc5': 'a fire cavern of hell: a red-brown rock floor receding into a very dark maroon cave, a winding lava stream leading the eye inward with soft glow, rock pillars at different distances, dark red stalactites, orange crystal spikes, glowing mushrooms, an ancient iron brazier on a ledge on the left, broken hanging chains on the right. Dark but readable, the floor is mid-tone so fighters stand out.',
 'luyennguc6': 'a poison jade cavern of hell: a jade rock floor receding into a very dark green cave, a winding stream of glowing pale green poison leading inward, jade pillars and stalactites at different distances, low green mist near the floor (NO clouds), lilac crystals, big teal mushrooms on the left, curling violet-blue plants, a cracked old stone coffin turned three-quarter on the right. Dark but readable, the floor is mid-tone so fighters stand out.',
 'bachho': 'the lair of the White Tiger: a violet stone floor receding into a huge dark blue cave, curtains of icy blue stalactites, on the left a giant golden demon-face cave gate with a pink glowing mouth surrounded by blue crystal, on the right a huge grey stone TIGER HEAD statue half buried in rocks with red eyes, turned three-quarter, braziers with fire at two distances, old bones, claw marks on a far wall, a frozen pool leading inward. No sandy stains on the floor.',
 'thienmon': 'Heaven Gate: coral-pink dusk sky with cream clouds, a bright meadow on a floating land whose curved edge opens to a sea of clouds, a white jade path winding up to a tall celestial gate (golden tiled roof, red pillars, jade steps) turned three-quarter on the right, a blossoming white plum tree and jade lantern on the left, floating peaks with waterfalls at many distances, a tiny golden palace far away.',
 'mauson': 'Mau Son highlands at dawn: lavender sky with pink light, a footpath winding through dry golden grass and reddish boulders toward misty valleys, a big gnarled pine on the left, a dark wood stilt house with thatched roof turned three-quarter on the right, a second tiny hamlet on a far slope, terraced hills, layers of blue-green mountains, pink peach trees in the distance.',
 'tuyetlinh': 'Snow Ridge: periwinkle-blue winter sky, a snowy ground with a trodden path and a winding frozen stream, a red and grey mountain temple with thick snow on the roof turned three-quarter on the right, a snow-covered old pine and light-blue ice crystals on the left, snowy pines getting smaller, a frozen waterfall and pale mountains far away. Snow has soft blue shading, no large pure white areas.',
 'hoadiemson': 'Flaming Mountain: dusty orange and peach sunset sky with a thin blue band, dark red cobbled rock ground receding with a thin winding lava stream leading the eye inward, a lava fall between dark red cliffs on the right, a coral-red blossoming tree on the left, one smoking volcano far on the left, hazy red-orange hills at several distances.',
 'dautruong_moi': 'a martial-arts tournament platform at NIGHT on a river: a wooden plank stage seen slightly from above with planks converging inward and a low red railing with gaps at the back, wooden steps down to the water, two dragon-head boats at different distances turned three-quarter, red paper lanterns on ropes receding in perspective, a lit riverside town curving along the river into the distance, a tiny arched bridge far away, big round moon at about 30% of the width, a few simple fireworks.',
}
def job(name, ref, ref_size, place, prompt):
    d = W/'raw'/name; d.mkdir(parents=True, exist_ok=True)
    Image.open(A/ref).convert('RGB').resize(ref_size, Image.LANCZOS).save(d/'in.png')
    Image.open(place).convert('RGB').resize((1536, 858), Image.LANCZOS).save(d/'map.png')
    (d/'prompt.txt').write_text(prompt + STYLE + SAVE); print(name)
kind, *names = sys.argv[1:]
if kind == 'ngang': job(names[0], 'bkplay.png', (1536, 858), names[1], WIDE + J[names[0]] + '\n')
else:
    for n in names: job(f'{n}_doc', 'bkplay_v.png', (1024, 1024), W/'final'/f'{n}.png', TALL)
