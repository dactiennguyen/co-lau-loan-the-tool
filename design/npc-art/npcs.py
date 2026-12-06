"""NPC mới cho M16 Thiên Môn và M17 Mẫu Sơn (docs/remake/npc-art.md), bản 2 (06/12).

Cốt truyện: Vệ Xích thua ở Cổ Phong, chạy lên Thiên Môn, cướp Thiên Ấn rồi trốn vào sương núi Mẫu Sơn, tàn quân đóng trại ở đó.
Ba phe nhìn là nhận ra: Thiên Môn trắng-vàng-ngọc bích, phe Vệ Xích đỏ thẫm-đen, dân Mẫu Sơn chàm có thêu.

Bản 1 (ai/rejected_v1/) bị người dùng bỏ 06/12: mỗi NPC là Codex sửa một NPC gốc nên mặt, dáng thừa hưởng nhân vật cũ
(Bạch Vân giống ông lão 110320, Hàn Quang mặt Lê Viễn), nét nhìn AI (râu tóc nhiều sợi, nếp nhăn, giáp vảy, nét vụn).

Bản 2: mỗi NPC là NHÂN VẬT MỚI (mặt, tóc, dáng, áo, đồ cầm riêng). NPC gốc chỉ là mẫu nét vẽ: ảnh vào là dải 3 NPC gốc khác vai
(refs) + một ô trống, Codex vẽ nhân vật mới vào ô trống. Mỗi mục:
  n     = số tấm (n.png trên bản đồ, n+1.png chân dung, n+9.fx.bytes)
  base  = NPC gốc chỉ để lấy cỡ (cao), đáy chân, nhịp thở, .fx, khung chân dung; KHÔNG đưa vào ảnh cho Codex
  refs  = 3 NPC gốc làm mẫu nét (không trùng vai với NPC mới, để Codex khỏi chép), chân dung mẫu = 2 cái đầu
  tall  = cao so với mẫu (chữ cho prompt)
  key   = 'magenta' hay 'green': nền cho Codex (đỏ thẫm, chàm gần magenta thì dùng xanh lá)
  desc  = tả tiếng Anh: mảng to, ít nét."""

SPECS = {
    # ---------- M16 Thiên Môn: trắng, vàng, ngọc bích ----------
    'bach_van': dict(
        n=110400, base=110120, h=190, pick='stand1',  # stand2 cùng ý, sạn 6,2 (stand1 5,0)
        refs=(110280, 110370, 110150), name='Bạch Vân Tiên Ông', key='magenta',
        tall='about as tall as the middle reference',
        role='a serene old immortal who keeps the heavenly gate and guides the player',
        desc=('a tall, slim, serene old immortal. Long STRAIGHT white hair falling behind his shoulders in one smooth shape, '
              'a long narrow white goatee drawn as ONE smooth tapering shape, long white eyebrows as two simple shapes, '
              'gentle OPEN eyes and a small calm smile. A tall gold Taoist crown cap with one round jade bead on top of his '
              'head. A long pale-gold robe with a broad jade-green collar band and broad jade-green sleeve cuffs, a narrow '
              'jade sash. He holds a big white crane-feather fan (one fan shape, 3-4 feather lines) in one hand in front of '
              'his chest'),
        line='very dark jade green and dark brown',
    ),
    'mac_uy': dict(
        n=110410, base=110170, h=236, pick='stand1',  # stand2 giáp trắng ám tím, sạn 11,7
        refs=(110270, 110280, 110340), name='Thủ Môn Đại Tướng Mạc Uy', key='magenta',
        tall='about as tall as the left reference (without the weapon)',
        role='the stern, imposing commander of the heavenly gate',
        desc=('a broad-shouldered, stern gate commander, CLEAN-SHAVEN with a strong square jaw, thick black eyebrows and a '
              'short black moustache. A gold helmet with a tall upright gold FLAME-SHAPED crest on the front and two short '
              'jade-green tassels at the sides (no plume, no feathers). WHITE armour made of a few big smooth plates with '
              'gold edges, big round white shoulder plates each with a simple gold lion face, a jade-green cloth skirt in '
              'two big panels, gold belt. He holds a tall guandao (long gold shaft, one broad curved blade) upright beside '
              'him, the blade above his helmet'),
        line='very dark olive-brown and dark jade green',
        # chân dung: portrait1 có cả lưỡi đao, mặt bé hơn chân dung gốc; chọn portrait2 (pnote: bỏ đao)
        pnote='Do NOT show the guandao (no blade, no shaft) in the portrait: only his head, helmet with the flame crest and his shoulders, the face as large as the faces in cells 2 and 3.',
    ),
    'han_quang': dict(
        n=110420, base=110340, h=204, pick='stand1',  # stand2 cùng ý, mặt kém gọn hơn, quần ám tím
        refs=(110220, 110350, 110150), name='Thiên Tướng Hàn Quang', key='magenta',
        tall='about as tall as the middle reference',
        role='a proud young heavenly general who suspects the player and is ready to duel',
        desc=('a proud, alert YOUNG heavenly general, slim, with a confident slight frown and sharp eyes, no beard. Long '
              'dark navy-black hair tied in a HIGH PONYTAIL with a small silver crown ring, the ponytail one big smooth '
              'swooping shape behind him, one bang over his forehead. Light SILVER-BLUE armour: a smooth sky-blue chest '
              'plate, silver shoulder plates shaped like simple clouds, a long sky-blue scarf flowing behind his neck, '
              'white trousers, silver boots. He holds a long straight silver sword drawn, pointing down beside his leg'),
        line='very dark navy blue',
    ),
    'linh_thien_mon': dict(
        n=110430, base=110330, h=206, pick='stand2',  # stand1 cờ bé khó thấy, sạn 10
        refs=(110230, 110360, 110180), name='Lính Thiên Môn', key='magenta',
        tall='about as tall as the left reference',
        role='a young, disciplined guard of the heavenly gate',
        desc=('a young, disciplined gate guard standing straight with a serious round face, no beard. A simple round WHITE '
              'helmet with a gold rim and a small jade knob on top, cheek guards. A white tabard over his chest with ONE '
              'big simple gold gate emblem, a gold belt, jade-green sleeves and jade-green trousers, brown boots. He holds '
              'a tall spear upright beside him with a small triangular jade-green banner flag just under the spear head, '
              'the spear head above his helmet'),
        line='very dark jade green and dark brown',
    ),
    # ---------- M17 Mẫu Sơn: dân làng chàm có thêu ----------
    'gia_lang': dict(
        n=110440, base=110320, h=150, pick='stand2',  # vòng bạc to, rõ người vùng cao hơn stand1
        refs=(110120, 110370, 110060), name='Già Làng Nông Thạch', key='green',
        tall='a little shorter than the left reference',
        role='a kind, worried highland village elder whose village suffers from the beasts and Vệ Xích\'s camp',
        desc=('a short, stocky, kind highland village elder with a WORRIED face (eyebrows raised and slanted in concern, '
              'small mouth turned down), round cheeks, smooth skin (no wrinkles). Grey hair tied in a small knot on top, a '
              'short grey goatee as ONE simple shape. A big round SILVER neck ring (highland style). An INDIGO jacket and '
              'trousers with ONE broad red band and ONE thin yellow band on the collar and cuffs (plain bands, no pattern), '
              'a red cloth sash. He holds a long bamboo smoking pipe in one hand. Straw sandals'),
        line='very dark indigo and dark brown',
    ),
    'a_suong': dict(
        n=110450, base=110070, pick='stand1',  # stand2 dây cung đứt quãng (ngắn 5,9), chàm tối hơn
        refs=(110040, 110290, 110310), name='Thợ Săn A Sương', key='green',
        tall='about as tall as the left reference',
        role='an agile, alert young huntress who guides the player through the mountain mist',
        desc=('an agile, alert young mountain huntress with a keen, friendly look. SHORT black bob hair with two short braids '
              'in front of her ears, an indigo head scarf tied with the knot at the side, a silver hoop earring. A short '
              'INDIGO jacket with ONE broad red band on the hem and cuffs (plain band), a brown leather belt, a short '
              'indigo skirt over black leggings, brown fur-topped boots. She holds a wooden hunting BOW in one hand, a brown '
              'quiver with three arrows on her back'),
        line='very dark indigo and dark brown',
    ),
    # ---------- phe Vệ Xích: đỏ thẫm, đen ----------
    'hac_son': dict(
        n=110460, base=110190, pick='stand1',  # stand2 cùng ý, mặt kém dữ, giáp phẳng hơn
        refs=(110200, 110100, 110090), name='Phó Tướng Hắc Sơn', key='green',
        tall='about as tall as the left reference',
        role='Vệ Xích\'s loyal, menacing lieutenant',
        desc=('a big, burly, menacing lieutenant with NO helmet: a SHAVED head with a short black topknot, a black EYEPATCH '
              'over one eye, a heavy scowl, a dark stubble jaw drawn as one flat darker skin tone (no hairs). BLACK armour of '
              'a few big plates with CRIMSON edges, big round black shoulder plates, a broad crimson sash, black trousers, '
              'heavy black boots. He rests a big heavy spiked iron club (one simple club shape with a few blunt spikes) '
              'on his shoulder'),
        line='very dark crimson',
        tone=(1.0, 1.0, 1.0),   # đỏ thẫm là phe, giữ S
    ),
    'tan_binh': dict(
        n=110470, base=110180, pick='stand1',  # stand2 có nét quầng mắt, giày rơm lấm tấm
        refs=(110300, 110350, 110230), name='Tàn Binh Vệ Xích', key='green',
        tall='a little shorter than the middle reference',
        role='a tired, beaten remnant soldier of Vệ Xích\'s defeated army',
        desc=('a thin, tired young remnant soldier with a gloomy, wary face and droopy eyes. A dented round CRIMSON helmet '
              'tilted on his head, a white bandage around his head under it, his left arm in a white cloth sling. A faded '
              'crimson tunic with a torn hem (2-3 simple notches), a black chest plate with one crack, a frayed black sash, '
              'grey wrapped legs, straw sandals. He leans on a BROKEN spear shaft (no head, splintered top) like a crutch'),
        line='very dark crimson and dark brown',
    ),
}
