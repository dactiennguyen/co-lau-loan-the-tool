# Đi lại, khoảng cách, lưới bản đồ

Thay cho phần di chuyển và lưới của mục **Thế giới: bản đồ, NPC, cổng, di chuyển** trong `README.md` (bảng khoảng
cách, Kiểm tra di chuyển, Lưới ô của bản đồ, Đối chiếu dữ liệu). Code: `crates/core/src/movement/`,
`crates/core/src/layout/`, các hằng `TALK_RANGE`, `PORTAL_RANGE`, `CHALLENGE_RANGE` ở `crates/core/src/data/check.rs`.
Phần nội dung `world.toml` (bản đồ, NPC, cổng): [world-data.md](world-data.md).

Nhãn: **[Đo]** số đo hay đọc trong code game gốc, **[Suy luận]**, **[Đoán]**.

## Đơn vị

- Toạ độ là đơn vị server, 32 đơn vị = 1 ô lưới (như game). Đơn vị server = đơn vị client / 1,5.
- Toạ độ là chỗ chân. Toạ độ hợp lệ `0 ≤ x < rộng`, `0 ≤ y < cao`.
- Hitbox: rộng 25 đơn vị client (nửa bề ngang 8 đơn vị server, đứng ở mép ô vẫn tính), cao 48 đơn vị client
  (32 đơn vị server). Chân cách mặt đứng tối đa 6 đơn vị server vẫn tính là đứng trên đó (client làm tròn từ đơn vị
  client × 2/3).
- Một tick của game gốc là 40 ms.

## Không có báo cáo từ xa

Server tự giữ vị trí nhân vật; mọi việc cần đứng gần đều tính theo vị trí đó (vị trí của gói Move đã kiểm), không theo
vị trí client khai:

| Việc | Điều kiện |
|---|---|
| Nói chuyện với NPC (TalkNpc), kể cả báo cáo, đưa vật phẩm, nhận thưởng, mua bán | cùng bản đồ, cách chân NPC tối đa 3 ô (96) |
| Qua cổng (UsePortal) | cùng bản đồ, cách chân cổng tối đa 2 ô (64), rồi các khoá của bản đồ đến ([Khoá bản đồ](#khoá-bản-đồ)) |
| Thách đấu quái | cùng bản đồ, cách **đường đi** của quái tối đa 3 ô (96), không phải điểm sinh ([battle](battle.md#thách-đấu)) |
| Đổi bản đồ | qua cổng, hay Vào thành trên Bản đồ thế giới (EnterRegion: không cần đứng ở đâu, [Bản đồ thế giới](#bản-đồ-thế-giới)) |

Khoảng cách đo từ chân nhân vật tới chân NPC, chân cổng: giữa đáy ô của chúng, `(x + 16, y + 32)` với `x, y` của
`world.toml` (góc trên-trái ô, như bản ghi `s2c/11`). Gói Map cũng gửi chỗ chân đó, để client đặt NPC đứng trên bục như
game gốc ([map-entities](../../../docs/app/map-entities.md)). Chỗ nhân vật trong gói Map cũng là chỗ chân (đơn vị
server), khác `s2c/11` của game gốc (góc trên-trái hitbox 25 × 48): client đổi về kiểu game gốc bằng
`MapSpawn.FromServerFeet` trước khi dựng bản đồ, không thì nhân vật đứng thấp hơn 48 đơn vị client và rơi xuyên sàn.

Game gốc không kiểm khoảng cách khi nói chuyện, nên bot gửi gói từ xa vẫn được [Đo]; ở đây không.

## Khoá bản đồ

Như game gốc (số đo và gói của game gốc: [map-travel](../../../docs/app/map-travel.md)). Dữ liệu ở `[world_map]` của
`world.toml` (một dòng mỗi bản đồ: `level`, `quest`, `closed`); code ở `crates/core/src/travel/`. Đi bằng cổng hay bằng
Bản đồ thế giới đều kiểm như nhau, theo thứ tự này, gặp khoá nào thì dừng ở đó và gửi Notice với lời của game gốc
(`s2c/1256`, đúng từng byte chữ, test `refusal_texts_are_the_bytes_of_the_original`):

| Khoá | Khi nào | Lời |
|---|---|---|
| Chưa mở | `closed = true` (game gốc: M16 Thiên Môn, M17 Mẫu Sơn; bản làm lại đã mở cả hai; từ 10/12 đóng M26–M29, dòng giữ chỗ không có ô, xem [Bản đồ thế giới](#bản-đồ-thế-giới)) | "Khu vực này hiện tại chưa mở" |
| Cấp | cấp < `min_level` của cổng (đi bằng cổng) hay `level` của dòng (Bản đồ thế giới); server bắt hai số bằng nhau | "Bạn phải đạt cấp N mới vào được X", X là tên bản đồ đến |
| Nhiệm vụ | chưa nhận nhiệm vụ chính `quest` (đang làm hay đã xong đều được) | "Bạn cần hoàn thành nhiệm vụ trước khi tới đây" |
| Cổng bị chặn | cổng `kind = "closed"` (game gốc: cổng ra Luyện Ngục 5, 6; bản làm lại mở hai cổng này từ 12/12, hiện không còn cổng nào `closed`) | "Không thể chuyển khu vực" |

Thứ tự cấp trước nhiệm vụ: game gốc trả lời cấp khi thiếu cả hai (S3 cấp 79 ở cổng Tam Khê, MP1 cấp 98 ở cổng Nguyệt Đàm).
Mốc nhiệm vụ của từng bản đồ là nhiệm vụ có bước "Đến …" đầu tiên tới bản đồ đó: khớp mọi lần đo, chưa chứng minh
([map-travel](../../../docs/app/map-travel.md#map-nào-khoá-khoá-thế-nào)); chỉ đặt cho bản đồ đã thấy lời nhiệm vụ, và M16 (67),
M17 (74), M30 (81), M33 (97), M34 (105) theo cùng luật với chuỗi 63–80 của project ([quests.md](quests.md#chuỗi-thiên-môn--mẫu-sơn-6380)); cổng thật vào
M16, M17 (102503, 102616, 102517) bị khoá đúng như vậy vì khoá đi theo bản đồ đến, không theo cổng. Test
`quest_locks_never_block_the_main_story` bắt khoá không chặn được bước nào của nhiệm vụ chính.

## Bản đồ thế giới

- WorldMap (rỗng) → WorldMap: mỗi dòng `(cấp, khoá)` theo nhân vật, cùng luật khoá ở trên, và dòng đang đứng. Khớp cờ khoá
  của 13 gói `s2c/11 "M99"` đã bắt (8 nhân vật; test `world_map_locks_match_every_captured_m99_packet`).
- EnterRegion `u8 dòng` (dòng = mã bản đồ − 1): từ bất cứ bản đồ nào, kể cả bản đồ đang đứng. Được thì nhân vật tới chỗ đến
  chung của mọi bản đồ (`arrive_x`, `arrive_y`: chân (108, 64), tức `s2c/11` (100, 32) của game gốc ở cả 22 bản đồ đã vào),
  server thả xuống mặt đứng như khi qua cổng. Bước "Đến …" của nhiệm vụ xong ngay khi vào.
- Biển "Bản đồ", "Trở Về", "Sơn Vi" (`kind = "world_map"`): UsePortal trả WorldMap với mở = 1, client mở bảng; không đổi chỗ.
- Hình của cổng (`look`, gửi trong gói Map): mặc định biển ở mép bản đồ; `look = "vortex"` là vòng xoáy đặt đúng ô cổng (năm cổng
  của M15 và cổng ra M18–M24, như bản ghi loại 1 của game gốc). Vòng xoáy chỉ vào bằng nút Vào; luật qua cổng không đổi.
- Client không gửi EnterRegion cho dòng khoá (nút Vào thành mờ, như game gốc); server vẫn kiểm.
- Bản làm lại (10/12): thêm ô **M30 Tuyết Lĩnh** (dòng 29, cấp 190) và **M31 Hỏa Diệm Sơn** (dòng 30, cấp 210), cấp như cổng
  xoáy M17 → M30, M30 → M31. M30 khoá thêm theo nhiệm vụ 81 "Hơi Lạnh Phương Bắc" (project đặt 11/12, cùng luật với M16,
  M17: nhiệm vụ đầu tiên có bước "Đến Tuyết Lĩnh"); M31 chưa có nhiệm vụ nào tới nên chỉ khoá cấp 210. Vì dòng = mã − 1, M26 Doanh Trại, M27 Sơn Trại, M28 ải Phỉ tướng, M29 Đấu
  Trường có dòng `closed = true` (vào bằng NPC, không qua `travel`, nên không đổi; EnterRegion dòng 25–28 bị từ chối). Gói
  WorldMap nay 31 dòng. Client: mỗi ô có `Row` riêng (`HudWorldMapSpec.Regions`: 17 ô gốc dòng 0–16, hai ô mới dòng 29, 30),
  hai điểm vẽ thêm lên `unclassified/mm.png` (`design/map-art/ai/worldmap_m30_m31`). Server cũ (25 dòng) thì hai ô mới cấp 0,
  không khoá, bấm Vào thì server trả "Không thể chuyển khu vực".
- 30/12: thêm ô **M33 Vạn Độc Trạch** (dòng 32, cấp 230 như cổng xoáy M31 → M33, khoá thêm theo nhiệm vụ 97 "Khói Độc Tràn
  Qua Núi" như M30) và dòng 31 M32 Chiến Trường Tranh Bá `closed = true` (vào bằng sự kiện Tranh Bá). Gói WorldMap 33 dòng;
  client thêm ô dòng 32 (`HudWorldMapSpec.Regions`), điểm vẽ lên mm.png dưới Hỏa Diệm Sơn (`design/map-art/ai/worldmap_m33`).
  Server trước 30/12 (31 dòng) thì ô M33 cấp 0, không khoá, bấm Vào bị từ chối.
- 31/12: thêm ô **M34 Bích Hải Đảo** (dòng 33, cấp 250 như cổng xoáy M33 → M34, khoá thêm theo nhiệm vụ 105). Gói WorldMap
  34 dòng; điểm vẽ lên mm.png ở `design/map-art/ai/worldmap_m34`.

## Kiểm tra di chuyển

Client tự chạy vật lý như game gốc (`PlatformBody` của Unity,
[06-map-mobs](../../../docs/app/events/06-map-mobs.md#đi-lại)) rồi gửi Move với chỗ chân và trạng thái; server chỉ nhận
khi hợp lệ. Không hợp lệ thì server giữ vị trí cũ và gửi Position, rồi đếm lần bị chặn theo lý do (ra ngoài bản đồ, nhảy
quá lâu, sai luật đi, quá tốc) vào Nhật ký nhân vật `move_reject` cho luật cảnh báo cùng tên
([admin.md](admin.md#cảnh-báo-bất-thường)).

**Trạng thái** (trường state của `c2s/1169`, `s2c/1262`, `sqlp.j` của game gốc) [Đo]: 0 đứng, 1 chạy, 2 leo thang,
3 rời thang, 5 nhảy, 6 rơi, 7 chạm đất, 8 bám thang.

**Loại ô** (lớp 2 của lưới, trường bit `com.mh.sqt` của game gốc) [Đo]: `0x10` mặt đứng (đất), `0x20` thang, `0x41`
dốc lên bên phải, `0x42` dốc xuống bên phải, `0x08` đầu đi qua được. Ngoài bản đồ là không khí (chỉ có `0x08`).

### Tốc độ

- Ngang tối đa 217 đơn vị server/giây: game gốc chạy d(9) = 13 đơn vị client mỗi tick 40 ms (chỉ số di chuyển từ 20),
  tức 13 / 1,5 / 0,04 ≈ 217 [Đo code: `sqlp.c(sqcc)`, `com.mh.sqes`].
- Dọc tối đa 400: rơi nhanh nhất 16 đơn vị server mỗi tick (lực nhảy). Leo thang chậm hơn.
- Tính theo thùng quãng đi của mỗi trục: thời gian giữa hai gói đổ vào thùng (tính tối đa 1 giây cho một lần Move),
  mỗi bước trừ đi; thùng chứa tối đa một giây đi cộng 32 (lệch do trễ mạng, làm tròn). Vừa vào game hay qua cổng thì
  thùng chỉ có phần lệch 32.
- Gói đến dồn sau lúc mạng chậm (cách nhau gần 0 ms) vẫn được, vì thời gian chờ đã đổ vào thùng; đứng yên lâu rồi nhảy
  xa vẫn bị chặn vì thùng có đáy. Client phải gửi vị trí ít nhất mỗi giây khi đang đi.

### Move tới sai lúc

Move tới khi chưa đăng nhập hay chưa vào game thì bị bỏ qua, không trả lời, không đóng kết nối (gói khác trong game thì đóng):
client tự nối lại trên bản đồ báo ngay chỗ đứng, trước cả gói đăng nhập. Chỗ đứng lúc vào game vẫn do server quyết định.

### Mạng lag hay tăng tốc

Bước bị chặn vì quá tốc có hai nguyên nhân: mạng đứng quá 1 giây rồi gói dồn về, hay client chạy nhanh hơn giờ thật. Server
tách hai loại bằng một điều chắc chắn: **lag chỉ làm gói tới muộn**, nên tổng quãng đi client báo không quá giờ thật cộng
độ trễ. Code: `crates/core/src/movement/pace.rs`. Chỉ để phân loại cho [cảnh báo](admin.md#cảnh-báo-bất-thường); bước nào
bị chặn thì vẫn bị chặn như trước.

- **Quãng đi** (`RunMeter`, giữ suốt kết nối): quỹ giờ tối đa 10 giây (`LAG_MAX`), đầy lại theo giờ server cộng 5% sai số,
  mỗi bước **client báo** (kể cả bước bị từ chối) trừ quãng ngang / tốc độ chạy, ít nhất 0,1 giây (client chỉ báo khi đã qua 100 ms của đồng hồ máy). Quãng về chỗ server giữ sau gói Position không
  tính. Quỹ còn dưới 1 giây là đi nhanh hơn giờ thật. Một bước xa hơn 1 giây chạy là nhảy chỗ, không phải lag.
- **Do lag** (`LagRun`): bước quá tốc khi quỹ còn, hay nhảy quá lâu khi gói trước cách ít nhất 0,56 giây, và mọi bước bị chặn
  tiếp theo tới khi có bước được nhận, tối đa 10 giây. Vừa tới bản đồ cũng vậy: gói Move của bản đồ cũ còn trên đường.
- **Đồng hồ của máy** (`ClockMeter`): client gửi Ping mỗi 30 giây khi ở trên bản đồ, chỗ khác (trong trận) cách nhau ít nhất 2
  giây và chỉ khi Ping trước đã có trả lời (`GameConnection.PingLoop`). Công cụ tăng tốc làm đồng hồ chạy nhanh nên Ping dày
  lên, kể cả khi đứng yên. Một đoạn chạy nhanh là 6 khoảng liền nhau, đều nhau (lệch trung vị ≤ 15%), trung vị dưới 85% của 30
  giây; hay 40 khoảng ngắn liền nhau có trung bình dưới 85% của 2 giây. Mở lại app cũng gửi Ping nên nhịp 30 giây phải đều.
- Giới hạn: tăng dưới khoảng 5% không thấy; tăng ×2 mất khoảng 10 giây chạy liền mới lộ, ×1,2 khoảng 1 phút, các bước bị chặn
  trước đó ghi là lag. Mạng đứng quá khoảng 9 giây có thể bị tính là tăng tốc.
- Test: `a_bad_network_is_never_taken_for_speeding`, `speeding_shows_once_the_lag_allowance_is_spent`,
  `a_fast_device_clock_shows_in_the_ping_rhythm` (`crates/core/src/movement/pace/tests.rs`).

### Theo lưới

Chỉ khi bản đồ có lưới đúng cỡ `width` × `height` trong `world.toml` (có test kiểm cho thế giới thật); không thì chỉ
kiểm biên và tốc độ. Luật đọc trong code game gốc
([06-map-mobs](../../../docs/app/events/06-map-mobs.md#đi-lại)) [Đo]:

- Đi ngang không có tường, chỉ có biên bản đồ.
- Đứng, chạy, chạm đất thì chân ở mặt đứng (mép trên ô đất, mặt dốc, lệch tối đa 6) cách giữa hitbox tối đa 13 theo
  chiều ngang, hoặc ở đáy bản đồ. 13 chứ không phải nửa hitbox (8): client xét đất rồi mới bước, nên tick đầu ra khỏi
  mép bục vẫn là chạy (thả phím ngay đó thì là đứng) ở chỗ cách mép tối đa một bước 13 đơn vị client cộng phần chân thụt
  vào 5,5 (`PlatformBody.RunTick`, `GroundInset` 7), tức ≈ 12,3 đơn vị server; tick sau mới rơi. Chỗ đứng gần nhất (cho
  độ cao nhảy) vẫn tính theo nửa hitbox.
- Rơi không xuyên qua mép trên một hàng ô đất phẳng có ở cả cột cũ lẫn cột mới. Nền chỉ chặn từ trên xuống; nhảy từ
  dưới lên xuyên nền được. Rơi chéo qua góc bục, hay qua dốc, thì client không đứng lại (client chỉ đứng lại khi mép
  hitbox ở trên ô đất lúc chân vừa qua mép ô), nên server không chặn.
- Nhảy cao tối đa 16 + 15 + … + 1 = 136 đơn vị server (lực nhảy 16, trọng lực 1 mỗi tick). Nhảy hay rơi thì không cao
  hơn chỗ đứng (hay thang) gần nhất server thấy quá 136 + 32, trừ khi ngay dưới chân trong tầm đó có mặt đứng hay thang
  (chạm bục một tick rồi nhảy tiếp giữa hai gói: server không thấy lúc đứng trên bục). Chân chạm mặt đứng ở gói nào thì
  chỗ đứng gần nhất cập nhật ở gói đó, kể cả khi gói ghi trạng thái khác.
- Ở trạng thái nhảy lên tối đa 1,2 giây (game gốc: lực nhảy 16 giảm 1 mỗi tick là 16 tick = 0,64 s, cộng trễ mạng);
  quá thì là lơ lửng. Đang rơi thì không đi lên.
- Đi lên khi nhảy, rơi, chạm đất thì đầu (chân − 32) không vào ô thiếu bit `0x08` (trần).
- Bám thang, leo thang thì thân ở ô thang; rời thang thì cách ô thang tối đa một ô.

### Bay bằng cánh

- Client mặc món loại 4 (ô cánh, [items](items.md#cánh)) thì bay ở trạng thái **đứng (0)** và **chạy (1)**: lơ lửng ở chân
  `ENTER_FEET_Y` lúc vào bản đồ (không rơi), đứng yên giữa trời, lên, xuống, chéo bằng tốc độ chạy, bay xuống qua ô thang, không
  xét trần ([06-map-mobs](../../../docs/app/events/06-map-mobs.md#cánh-lúc-vào-bản-đồ),
  [cờ lên khi bay](../../../docs/app/events/06-map-mobs.md#cờ-lên-khi-bay)) [Đo code].
- Server (`movement::check_winged`, chọn theo `presence::winged`: `Look::wing` > 0 của đồ đã báo) không xét đất dưới chân và rơi
  xuyên nền cho hai trạng thái đó; vẫn kiểm biên và tốc độ (bay dọc bằng tốc độ chạy, dưới 400). Nhảy, rơi, chạm đất, thang vẫn theo
  các luật trên, vì cánh không đổi Nhảy, Rơi. Trước đây server coi bay là "đứng trên không" và gửi Position mỗi gói: nhân vật mặc cánh
  đứng im ở chỗ cũ (lỗi "đeo cánh không di chuyển được").
- Test: `wings_fly_in_the_stand_and_run_states` (`crates/core/src/movement/tests.rs`), `winged_players_fly_in_the_air` (`tests/tcp.rs`).

### Đáy bản đồ, vào bản đồ

- Client đứng ở đáy bản đồ (cột không có nền bên dưới) là `y = cao`; server đổi thành `cao − 1`.
- Gói Move bản cũ (không có trạng thái) bị coi là đứng hay chạy, nên ở bản đồ có lưới không gửi được vị trí trên
  không: client Unity cần gửi bản mới.
- Qua cổng (và admin dời chỗ) thì server đặt chân xuống mặt đứng đầu tiên bên dưới (`session::land`).
- **Đăng nhập** (`session::enter`): giữ x, đặt chân ở `ENTER_FEET_Y` = 37 (góc trên-trái khung ở y = 5), client đứng ở đó
  (trạng thái 0) rồi rơi xuống mặt đứng đầu tiên của cột; server nhận cú rơi như mọi gói Move. Như game gốc: mọi lần đăng
  nhập thật bắt được từ 21/11 có `s2c/11` y = 5 với x là chỗ lưu (M24 (447, 5), M12 (2784, 5), M12 (2593, 5) ngay sau khi
  thoát ở (2593, 192), M1 (593, 5) hai lần, M7 (100, 5) hai lần); các lần trước đó (01/11, 20/11) y là chỗ lưu [Đo gói,
  [06-map-mobs](../../../docs/app/events/06-map-mobs.md#đăng-nhập-y--5)]. Client game gốc không tự nâng hay dò sàn: nó
  đặt nhân vật đúng chỗ gói gửi [Đo code]. Nhân vật chưa rời chỗ xuất hiện (`start` của `world.toml`, sau khi thả xuống:
  `(1, 90, 672)` trên nền M1) vẫn vào ở đó; game gốc làm gì với nhân vật mới sau 21/11 còn **mở** (chưa bắt gói).
- Quản trị viên dời chỗ lúc offline (`PATCH /players/{id}` có `map`/`x`/`y`, [admin](admin.md#sửa-người-đang-online)) bật
  `characters.keep_spot`: lần đăng nhập kế tiếp đứng đúng chỗ đã dời (thả xuống bằng `land`) thay vì rơi từ mép trên, rồi
  tắt cờ; lần sau nữa rơi như thường. Không có cờ này thì chỗ admin đặt cạnh NPC mất ngay (cạnh Pháp sư M1 (712, 544),
  rơi từ mép trên xuống bục 192), test mạng `games/dotnet` đặt nhân vật cạnh NPC cũng dựa vào nó. Game gốc không có
  admin dời chỗ để so.
- Vì sao: chỗ lưu có thể ở đáy bản đồ dưới một nền (ảnh kẹt 03/12: client trước 636911c7 đọc chân của gói Map là góc
  trên-trái, nhân vật ở M1 thấp 48 đơn vị client, rơi qua hàng đất 22 xuống đáy 1104, client gửi 736 → lưu 735). Ở đó
  client ở trạng thái rơi mãi, không nhảy được; thả xuống (`drop_to_ground`) không đưa lên được. Rơi lại từ mép trên thì ra.
  Test: `falling_from_the_login_top_is_accepted_everywhere`, `a_spot_saved_under_the_floor_stays_there_unless_dropped_from_the_top`
  (`crates/core/src/movement/tests.rs`), `logging_in_drops_from_the_top_of_the_map_like_the_original` (`tests/tcp.rs`).
- Vị trí được lưu vào database khi nói chuyện, qua cổng, đổi tài khoản và thoát.

### Đối chiếu dữ liệu

Trên 12 bản đồ có lưới, mọi NPC và cổng đều tới được khi đứng trên mặt đất; quái đi qua lại trên
đường của nó (lớp 3) và thách đấu tính theo cả đường ([battle](battle.md#thách-đấu)). Bay bằng cánh: [mục trên](#bay-bằng-cánh). Chưa có:
lưới M6. Người chơi khác cùng bản đồ: [multiplayer.md](multiplayer.md).

## Lưới bản đồ

Thư mục `data/maps/`. Server gửi cả lưới trong gói Map, như gói `s2c/11` của game gốc: client chỉ giữ ảnh, không giữ
dữ liệu bản đồ. Lưới cũng là luật đi lại (ở trên). Bản đồ không có lưới thì gói Map không kèm lưới.

- Mỗi file `<mã gốc>.bin` là lưới một bản đồ của game gốc, xuất từ gói `s2c/11` đã bắt bằng `npm run export:maps`
  (23 file: 15 bản đồ thường M1–M14, M25 và 8 bản đồ sự kiện M15, M18–M24).
- `data/maps/maps.toml`: `[maps]` mã bản đồ của `world.toml` = tên file lưới (không có `.bin`). Mã bản đồ là số sau
  "M"; mọi bản đồ thật đều có lưới (M3, M6, M9, M22, M23 bắt 02/12, `captures/hb1-2026-12-02`).
- Định dạng `.bin`, big-endian: `"CLMP"`, `u8` phiên bản 1, `u16` tileset, `u16` nền xa, `u16` nền gần, `u16` số hàng,
  `u16` số cột, rồi ba lớp, mỗi lớp `hàng × cột` byte theo hàng từ trên xuống, mỗi byte một ô 32 đơn vị: hình (mã n là
  ô n − 1 của ảnh tileset, 0 là trống), loại ô (mã nhiều nhất là không khí), lớp 3 (chưa rõ nghĩa)
  ([06-map-mobs](../../../docs/app/events/06-map-mobs.md#vẽ-bản-đồ)).
- Lưới phải vừa một gói Map: `3 × hàng × cột` cộng 16 KB cho phần đầu gói (tên, NPC, cổng) không vượt khung 64 KB.
