"""Nền trận 12 tầng của Vượt Tháp (Thập Nhị Ải): mỗi tầng một phòng trong tháp, theo hình của tầng đó trên ảnh tháp (../tower6).
  tower.py ngang [số tầng...]   -> raw/thapNN/       in.png = nền gốc (độ sâu, cách tô), map.png = tầng đó cắt từ ảnh tháp
  tower.py doc [số tầng...]     -> raw/thapNN_doc/   vẽ theo bản ngang đã chốt final/thapNN.png
Rồi như prompts.py: job.sh, finish.py, soi ảnh, install.py, UiMock battle-tower:<tầng>."""
import sys
from prompts import A, TALL, W, Image, job

TOWER = W.parent/'tower6'
WIDE = """Two images. in.png is an ORIGINAL battle backdrop of a 2D Vietnamese fantasy mobile RPG: it is the reference for the DEPTH, the camera, the line and the way of colouring.
map.png is one storey of the game's tower seen from OUTSIDE: take its main colour, its wall material and its emblem as the theme of the room.
TASK: use the image generation tool with both images and draw a battle backdrop of the INSIDE of that storey: a big open hall of an ancient Vietnamese wooden and stone tower. Same artist as in.png: same line thickness, same soft shading,
natural clear saturation, bright enough to read the characters. Do not copy the village of in.png.
DEPTH (the whole point, study in.png):
- Camera slightly ABOVE eye level looking gently down: the hall floor is a surface receding from the bottom edge up to about 58% of the image height; its boards or slabs converge inward. NO front edge of the floor, NO stairs, NO cross-section at the bottom.
- NOT a flat wall behind: the hall is deep, seen a little from one side, with rows of pillars getting smaller, side bays, and wide openings in the back through which far misty mountains, clouds and sky are seen (we are high up in a tower).
- At least five planes: (1) a few dark cropped objects in the bottom corners; (2) the open floor; (3) the big theme objects standing left and right at DIFFERENT heights, turned three-quarter, overlapping; (4) pillars and smaller objects farther back;
  (5) the openings with the pale far landscape. Near = rich colour, far = paler and hazier. Soft contact shadows under objects.
SPACE FOR THE GAME: wide 16:9. A puzzle board covers the middle third; fighters stand at about 25% and 75% of the width with their feet at about 78% of the height. From 66% to 90% of the height the floor is open, level and empty. The left and right
thirds carry the landmarks, above 64% of the height. Top 8% and bottom 8% may be cropped.
ONE clear main colour for the room and at most two accents. Emblems are simple shapes. NO dragons unless named, NO gold filigree everywhere, NO glowing particles.
SCENE: """
ROOMS = {
 1: 'the ENTRANCE HALL of the tower: warm cream plaster walls, polished light-brown wooden floor, red lacquer pillars, on the left the inside of the big red double gate with round brass studs, on the right a red weapon stand with a few spears and a big clay jar with green banana plants, sky-blue silk curtains tied at the pillars, open terrace at the back with blue sky and green hills.',
 2: 'the MEDICINE ROOM: cream walls with a big round red lattice window on the left, on the right a tall wooden cabinet of many small herb drawers, hanging bunches of dried herbs and several orange-red gourds, a round clay stove with a simmering pot and a thin wisp of steam, jade-teal curtains, a wooden floor with a round woven mat, garden and hills outside.',
 3: 'the BAMBOO ARCHERY HALL: walls and pillars of green and yellow bamboo, roof of palm leaves, on the left a row of round straw targets with a few arrows at different distances, on the right a rack with crossbows and quivers and conical leaf hats hanging on the wall, bamboo-mat floor, a real bamboo grove and pale hills seen through the wide openings.',
 4: 'the SHIELD HALL: warm honey-orange timber walls, thick wooden pillars, on the left and right huge round bronze shields with a simple sun star leaning and hanging at different heights, bundles of spears, a low palisade of sharpened logs near the back, dark plank floor, golden afternoon sky and brown hills outside.',
 5: 'the WAR CAMP HALL: cream walls with bright red beams, big crossed sabres on the left wall, a huge red war drum on a wooden frame on the right, a giant curved buffalo horn on a stand, orange and cream plain banners on poles in rows, a map table with small flags at the back, plank floor, sunny sky with camp tents far below.',
 6: 'the SNAKE CAVERN floor: grey mossy stone blocks and round stone arches, thick green vines, two big carved green stone snakes coiled around pillars left and right with calm heads, a shallow jade-green pool at the back with stepping stones, dark crimson curtains, small stone lamps with soft warm light, misty green valley outside through the arches; mysterious but clear and readable, not black.',
 7: 'the WHITE TIGER HALL: deep violet-blue walls and silver-white stone pillars, a huge carved bronze tiger head as a gate ornament high on the back left, two sitting white stone tigers left and right on low bases at different distances, big violet crystals at the pillar feet, polished blue-grey slab floor, a large full moon and pale clouds outside.',
 8: 'the FORGE: dark red brick walls and floor of warm brown stone slabs, on the left a huge brick furnace with orange fire in its arched mouth, on the right an anvil, tongs, a stack of round black iron bombs with rope fuses and wooden barrels, a big chain and pulley hanging from a beam, a chimney shaft, sunset orange sky and dark hills outside.',
 9: 'the WATER HALL: turquoise and sea-blue walls, the floor of pale wet blue-grey slabs, on both sides wide pools with big pink lotus flowers and round leaves, a small wooden boat moored on the left, a carved carp fountain on the right, blue wave-pattern banners (simple waves), coral-red pillars, river mouth, sails and sea outside.',
 10: 'the ICE HALL: pale ice-blue walls, clean icicles hanging from the beams, big simple ice crystals left and right, tall standing mirrors of polished ice in dark violet wooden frames at different distances, a large open violet war fan on a stand on the right, a floor of smooth pale blue ice slabs with soft reflections, snowy peaks and a clear cold sky outside.',
 11: 'the FORTRESS HALL near the top: massive steel-blue and grey stone blocks, square battlements at the open back edge, rows of big glowing red paper lanterns hanging at different heights, heavy iron-bound wooden gate half open on the left, a big siege crossbow machine on the right, crimson banners, floor of large grey slabs, dusk sky of blue and rose with clouds below the walls.',
 12: 'the THRONE HALL at the very top: golden-yellow and crimson, a round open pavilion with tall red pillars under a carved golden wooden ceiling, on the left a huge ancient Dong Son style bronze drum with one simple sun star standing on its base, on the right a high royal wooden throne on a low round platform under a yellow parasol, crimson carpet running diagonally into the depth, a sea of white clouds and a bright golden morning sky all around outside.',
}


def storey(n):
    """Tầng n trên ảnh tháp (12 tầng cao gần bằng nhau): chỉ để Codex thấy màu, chất tường và hình của tầng."""
    im = Image.open(TOWER/'chot.png').convert('RGB'); w, h = im.size
    top, base = 0.03, 0.966; step = (base-top)/12.35; y1 = base-(n-1)*step; y0 = y1-step*1.35
    c = im.crop((round(w*.1), round(h*max(0, y0)), round(w*.9), round(h*min(1, y1+.01))))
    p = W/'raw'/f'thap{n:02d}'; p.mkdir(parents=True, exist_ok=True); c.save(p/'tang.png'); return p/'tang.png'


if __name__ == '__main__':
    kind, nums = sys.argv[1], [int(a) for a in sys.argv[2:]] or list(ROOMS)
    for n in nums:
        k = f'thap{n:02d}'
        if kind == 'ngang':
            t = storey(n); job(k, A/'Village.jpg', (1536, 858), t, WIDE + ROOMS[n] + '\n')
            im = Image.open(t); im.resize((1536, round(1536*im.height/im.width)), Image.LANCZOS).save(W/'raw'/k/'map.png')
        else: job(f'{k}_doc', A/'Village_v.jpg', (1024, 1024), W/'final'/f'{k}.png', TALL)
