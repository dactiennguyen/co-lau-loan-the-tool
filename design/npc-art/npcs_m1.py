"""NPC map 1 Làng Thanh Khê vẽ lại (24/12, chủ game: đổi tên theo phương án A + vẽ lại), cùng cách M30/M31
(docs/remake/npc-art.md). Khai báo riêng, gộp vào npcs.SPECS bởi m30.py.

Tấm gốc của các NPC này (110020, 110030, 110040, 110060, 110120, 110280, 110330) giữ nguyên vì 110330 còn dùng cho 16 tướng
ở map khác và 110120 cho Quân Sư Trại: NPC map 1 lấy tấm mới 110590–110650. Khuôn (base) là tấm gốc của chính NPC đó, chỉ
cho cỡ, đáy chân, nhịp thở và `.fx`. Mỗi NPC là nhân vật mới, không giống tấm gốc.
Làng Thanh Khê là làng quê đồng bằng thời Thập Nhị Sứ Quân: dân làng màu đất ấm (nâu, chàm, xanh lá), Thành Chủ đỏ son + vàng,
lính đội trưởng chàm + đồng. Thợ rèn khác Mạc Thiết M31 (lùn hói khăn lam, tạp dề nâu)."""
from npcs_m30 import PLAIN

SPECS_M1 = {
    'tran_ba': dict(
        n=110590, base=110020, h=182, refs=(110160, 110340, 110050), name='Già Làng Trần Bá', key='magenta',
        tall='a little shorter than the middle reference',
        role='the kind, wise old elder of a peaceful Vietnamese farming village who welcomes newcomers and gives daily tasks',
        desc=('a kind, smiling OLD village elder, slightly stooped, with soft happy eyes, WHITE hair in a small topknot wrapped '
              'in a dark-brown cloth turban, thick white eyebrows and a long WHITE beard drawn as ONE smooth shape each. A long '
              'EARTH-BROWN robe with a cream inner collar and a moss-green cloth sash, simple dark cloth shoes. He leans on a '
              'gnarled wooden walking stick with a small brown gourd tied under its top, his other hand raised in a welcoming '
              'gesture. ' + PLAIN),
        line='very dark brown',
    ),
    'hai_loc': dict(
        n=110600, base=110060, h=215, refs=(110100, 110290, 110370), name='Lái Buôn Hai Lộc', key='magenta',
        tall='about as tall as the middle reference',
        role='a cheerful, chubby travelling merchant who sells weapons and potions in the village',
        desc=('a cheerful, CHUBBY middle-aged merchant with round rosy cheeks, a big friendly grin, small eyes, a thin black '
              'moustache with curled ends drawn as one shape, a small black cloth cap. A JADE-GREEN robe with a cream collar and '
              'a wide ORANGE sash tied in a knot over his round belly, a fat money pouch with a gold coin clasp hanging at the '
              'sash, brown trousers and shoes. A big woven bamboo backpack full of goods on his back (a rolled red cloth and a '
              'sword hilt peeking out). He holds a wooden abacus in one hand and a small round red potion bottle in the other. '
              + PLAIN),
        line='very dark green and dark brown',
    ),
    'ba_tu': dict(
        n=110610, base=110030, h=173, refs=(110010, 110160, 110370), name='Thợ May Bà Tư', key='green',
        tall='a little shorter than the middle reference',
        role='a warm, motherly village tailor woman who sells hats, clothes and jewellery',
        desc=('a warm, motherly PLUMP woman in her fifties with a round kind face, smiling eyes, rosy cheeks, dark grey hair in '
              'a neat low bun with a wooden comb pin. A traditional INDIGO-BLUE four-panel dress (ao tu than) over a cream '
              'bodice, a red-brown sash, a dark skirt, cloth shoes. A big folded bolt of bright RED silk cloth over her left arm, '
              'and in her right hand a pair of large iron tailor scissors. A small cloth measuring cord around her neck. '
              + PLAIN),
        line='very dark navy and dark red-brown',
    ),
    'lao_thiet': dict(
        n=110620, base=110120, h=217, refs=(110230, 110060, 110170), name='Thợ Rèn Lão Thiết', key='green',
        tall='about as tall as the left reference',
        role='a tall, wiry, proud old master smith who upgrades gear, refines stones and crafts new items for the village',
        desc=('a TALL, WIRY old master smith with a long face, sharp proud eyes, a long drooping GREY moustache and a short grey '
              'goatee drawn as ONE smooth shape each, grey hair pulled back in a topknot with a leather strap. A short-sleeved '
              'black work shirt, a long dark RED-BROWN leather apron with two gold rivets, brown trousers, rolled leather '
              'wrist guards, sturdy boots. In his right hand a long-handled smithing hammer hangs down beside his leg; in his '
              'raised left hand he holds up a glowing JADE-GREEN refining stone, inspecting it. ' + PLAIN),
        line='very dark red-brown and dark grey',
    ),
    'ngoc_nga': dict(
        n=110630, base=110040, h=200, refs=(110070, 110290, 110010), name='Chủ Chợ Ngọc Nga', key='green',
        tall='about as tall as the left reference',
        role='a bright, clever young woman who runs the village market stalls and keeps the storehouse',
        desc=('a bright, clever YOUNG woman with a sweet confident smile, big lively eyes, long black hair in ONE thick braid '
              'over her shoulder tied with a teal ribbon. A PEACH-ORANGE long dress (ao dai style of old times) with a cream '
              'collar, a TEAL sash with a ring of big brass storehouse keys hanging at it, dark cream trousers, cloth shoes. She '
              'holds an open bamboo-slip ledger in one hand and a small brush in the other. ' + PLAIN),
        line='very dark red-brown and dark teal',
    ),
    'le_dung': dict(
        n=110640, base=110330, h=225, refs=(110180, 110300, 110150), name='Đội Trưởng Lê Dũng', key='green',
        tall='about as tall as the left reference',
        role='the loyal, brave captain of the village guard who leads players to the clan camp, the arena and the clan war',
        desc=('a brave, loyal YOUNG guard captain with a strong friendly face, determined eyes, short black sideburns, no beard. '
              'A round INDIGO-BLUE lacquered helmet with a bronze rim and a short RED horsehair tassel on top. Armour of a few '
              'BIG smooth indigo plates with bronze edges (no scales), a red cloth scarf, an indigo cloth skirt in two panels, '
              'dark boots. He holds a tall SPEAR upright in his right hand (wooden shaft, a steel leaf blade, a small red '
              'triangular pennant under the blade), the blade above his helmet; a round bronze-rimmed wooden shield on his left '
              'arm. ' + PLAIN),
        line='very dark navy and dark red-brown',
    ),
    'nguyen_khang': dict(
        n=110650, base=110280, h=231, refs=(110170, 110340, 110220), name='Thành Chủ Nguyễn Khang', key='green',
        tall='about as tall as the left reference',
        role='the dignified, just lord of the town who leads the fight against the Hắc Nham bandits in the main story',
        desc=('a dignified, stern but just MIDDLE-AGED town lord with calm sharp eyes, a neat BLACK beard and moustache drawn as '
              'ONE smooth shape each, black hair under a BLACK lacquered official hat with two short flat side wings and a small '
              'gold plaque. A long VERMILION-RED official robe with wide sleeves, a broad black collar band with thin gold trim, '
              'a JADE belt with a gold buckle, black boots. His left hand rests on the hilt of a sheathed long sword at his hip '
              '(black scabbard, gold fittings); his right hand is held behind his back. ' + PLAIN),
        line='very dark red and black-brown',
    ),
}

IDS_M1 = {102: 'tran_ba', 106: 'hai_loc', 103: 'ba_tu', 161: 'lao_thiet', 104: 'ngoc_nga', 111: 'le_dung', 129: 'nguyen_khang'}
