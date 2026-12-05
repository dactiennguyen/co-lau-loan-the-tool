# Đấu Trường

Phiên **DT1** (04/12/2026, game 1.2.0): nick mania4 (bậc 101-150) trên điện thoại, Frida ghi gói gửi và nhận (bộ ghi `com.mh.sqfk.a` / `com.mh.sqpy.e`). File: `captures/arena-2026-12-04/` (`pk.jsonl` vào map, `npc.jsonl` hộp thoại NPC, `npc-decoded.txt`, `M29.bin`, ảnh từng màn; thư mục `captures/` không có trong git). Lúc bắt, Đấu Trường đang đóng: **chưa có trận của chính mình**, chỉ xem trận người khác.

## Vào và ra

- Cửa vào là **Vệ Binh Lê Dũng** (npc 111) ở Làng Thanh Khê M1, chỗ (1167, 672). `c2s/13 ("M1", 111)` → `s2c/57` "Ngươi muốn về doanh trại của sứ quân hay vào Đấu Trường?" [Vào doanh trại, Vào Đấu Trường, Đóng]. [Đo DT1]
- Chọn dòng 1: `c2s/57 (1, "M1", 111)` → `s2c/13 ("M29", 28, 0, 0xff)` → `c2s/11 "M29"` → `s2c/11` (4479 byte) → `c2s/43` → `s2c/43`. Không mất phí. [Đo DT1]
- Ra: **Người Dẫn Đường** (npc 170) "Ngươi muốn rời Đấu Trường?" [Rời Đấu Trường, Đóng]; dòng 0 → `s2c/13 "M1"`, đứng lại cạnh Vệ Binh. [Đo DT1]
- Dòng "Vào doanh trại" dẫn sang map Doanh Trại `M26` của sứ quân: xem [21-doanh-trai](21-doanh-trai.md) (DT4).

## Map M29

- `s2c/11` "Đấu Trường", thứ tự map **28**. Vậy `squd.d == 28` trong code (tab "Đấu" ở [hud-windows](../hud-windows.md#chạm-bảng-nhiệm-vụ), nền trận ở [battle-screen](../battle-screen.md#nền)) là **M29**, không phải "M28". Bảng cấp cổng ở [map-travel](../map-travel.md) ghi thứ tự 28 cần cấp 30: khớp luật "từ cấp 30 báo danh". [Đo DT1]
- Tileset 17, nền xa 10019, nền gần 10055 (cả ba đã có trong `games/Assets/GameAssets/maps`). 22 hàng × 64 cột. Hàng 17–21 là đất kín bề ngang, một bục ở hàng 15 cột 29–40. Không có cổng. Điểm hiện ra (384, 512). [Đo DT1]
- Bố cục đã xuất ra `M29.bin` (CLMP v1). Bản làm lại dùng file này cho M29 (`game-server/data/maps/M29.bin`, [arena.md](../../../game-server/docs/rules/arena.md)).
- `s2c/43` chỉ 8 byte: không quái.
- Ba NPC (ảnh đều có trong `games/Assets/GameAssets/npcs`):

| npc | Tên | x, y | Ảnh |
|---|---|---|---|
| 168 | Lôi Đài Quan | 800, 512 | 110360 |
| 169 | Thương nhân Lôi Đài | 1568, 512 | 110370 |
| 170 | Người Dẫn Đường | 480, 512 | 110380 |

- Chữ "Nhà Cái" trên đầu một người chơi là tên bang, không phải NPC.
- Dòng chữ chạy báo trận đang diễn ra: "[Đấu trường] ThanhLong2212 (Lv.35) đang thi đấu với ultramagnus (Lv.39)". [Đo DT1]

## Lôi Đài Quan (168)

Mở: `c2s/13 ("M29", 168)` → `s2c/57` "Báo danh để được ghép với đối thủ cùng bậc. Thắng nhiều để lên hạng tuần." Chọn: `c2s/57 (u8 dòng, "M29", 168)`.

| Dòng | Nút | Server trả |
|---|---|---|
| 0 | Báo danh | `s2c/1256` "Đấu trường mở lúc 20:00 ngày 05/12" (đang đóng) |
| 1 | Rời hàng chờ | `s2c/1269` loại `0x69` (trạng thái), `s2c/1256` "Đã rời hàng chờ Đấu trường" |
| 2 | Điểm của tôi | `s2c/0` "Bậc 101-150: 1000 điểm, chưa có hạng. Hôm nay 0/3 trận, tuần này 0 trận (cần 15 trận để xếp hạng)." |
| 3 | Bảng xếp hạng | `s2c/1254` như BXH thường ([11-panels](11-panels.md#s2c1254-bảng-xếp-hạng)): bốn tab "Đấu 30+", "Đấu 51+", "Đấu 101+", "Đấu 151+" là tab 7, 8, 9, 10; đổi tab gửi `c2s/1254 01 <tab>` |
| 4 | Danh sách trận đấu | Cửa sổ "Trận đang diễn ra": `s2c/1269` loại `0x6a`, `0x67`, rồi `0x68`/`0x6b` đến liên tục. Làm mới `c2s/1269 08`, đóng `c2s/1269 09` |
| 5 | Luật và Thưởng | `s2c/57` "Ngươi muốn xem luật hay phần thưởng của Đấu trường?" [Luật, Thưởng, Đóng]; mỗi dòng trả một `s2c/0` dài (bên dưới) |

Mỗi lần mở hộp thoại còn có hai `s2c/1253` (17 byte). Đó là gói HP/cấp của người chơi khác ([04-push](04-push.md#s2c-1253)), không thuộc Đấu Trường. [Đo DT1]

### Luật (nguyên văn `s2c/0`)

> Trong Đấu Trường, từ cấp 10, chạm vào người chơi khác để khiêu chiến tự do. Trận cho xem sẽ được báo khắp nơi và hiện ở "Danh sách trận đấu".
> Đấu trường mở lúc 20:00-20:45 các ngày có phiên. Từ cấp 30, gặp Lôi Đài Quan để báo danh.
> Ghép với người cùng bậc cấp (30-50, 51-100, 101-150, 151+), điểm gần nhau. Bậc theo cấp hiện tại: lên bậc giữa tuần thì điểm và số trận tuần tính lại từ đầu ở bậc mới.
> Mỗi tuần bắt đầu 1.000 điểm, thắng cộng, thua trừ. Không dùng bình trong trận.
> Không sẵn sàng hoặc treo máy là thua và ra khỏi hàng. Kết thúc sớm: bên thắng không được điểm.
> Đánh đủ 3 trận một phiên nhận Xu khóa và Lệnh bài. Đủ 15 trận một tuần được xếp hạng, top 10 mỗi bậc nhận thưởng.
> Cần gặp ít nhất 5 đối thủ khác nhau trong tuần. Hạng k nhận Xu khi bậc có từ 2*k người được xếp hạng, ít hơn thì nhận Xu khóa.

### Thưởng (tóm tắt `s2c/0`)

- **Thưởng ngày**: đánh đủ 3 trận trong một phiên, nhận qua thư khi hết phiên. Bậc 30-50 được 800 Xu khóa, 51-100 được 1.300, 101-150 được 2.000, 151+ được 2.800. Bậc nào cũng thêm 3 Lệnh bài và +10 danh vọng mỗi ngày.
- **Thưởng tuần**: chốt sau phiên thứ Bảy, cần 15 trận và ít nhất 5 đối thủ khác nhau. Xu theo hạng:

| Bậc | Hạng 1 | 2 | 3 | 4-5 | 6-10 |
|---|---|---|---|---|---|
| 30-50 | 30.000 | 25.000 | 20.000 | 15.000 | 10.000 |
| 51-100 | 50.000 | 40.000 | 30.000 | 25.000 | 20.000 |
| 101-150 | 80.000 | 60.000 | 50.000 | 40.000 | 30.000 |
| 151+ | 100.000 | 80.000 | 70.000 | 60.000 | 50.000 |

- Lệnh bài + danh vọng: hạng 1 được 40 + 100, hạng 2 được 30 + 60, hạng 3 được 20 + 40, hạng 4-5 được 15 + 30, hạng 6-10 được 10 + 20.
- Hạng 1-3 thêm Kim Thạch (từ bậc 51-100 thêm Huyết Thạch). Hạng 1 thêm trứng. Top 10 có thẻ danh hiệu Đấu trường 7 ngày. Hạng k chỉ nhận Xu khi bậc có ít nhất 2k người được xếp hạng; ít hơn thì nhận cùng số đó bằng Xu khóa.

## Thương nhân Lôi Đài (169)

"Lệnh bài Lôi Đài đổi được vật phẩm ở đây." [Cửa hàng Lôi Đài, Đóng]. Dòng 0 trả `s2c/1190` "Cửa hàng Lôi Đài" ([15-shops](15-shops.md)). Tiền là vật phẩm 716 (Lệnh bài Lôi Đài). Mỗi món giới hạn số lần mua trong tuần, làm mới sáng thứ Hai. Chưa mua thử vì Lệnh bài đang là 0. [Đo DT1]

| Vật phẩm | Tên | Giá (Lệnh bài) | Mỗi tuần |
|---|---|---|---|
| 415 | Đá cấp 5 | 3 | 3 |
| 416 | Đá cấp 6 | 10 | 3 |
| 21 | Băng Tâm | 10 | 10 |
| 16 | Bình Huyết Linh (Rỗng) | 20 | 3 |
| 7 | Tăng Kinh Nghiệm (x2 EXP 24 giờ) | 36 | 1 |
| 726 | Võ sĩ Lôi Đài (danh hiệu 30 ngày) | 30 | 1 |

## Gói s2c/1269

Một opcode, byte đầu là loại. Chuỗi là `i32 độ dài` + UTF-8, số theo big-endian như mọi gói khác. Trong bảng sự kiện, `s2c/1269` còn mang nhãn cũ `config_1269` ([04-push](04-push.md#s2c-1269)).

| Loại | Khi nào | Bố cục |
|---|---|---|
| `0x64` | Sau đăng nhập (30 byte) | `u8 0x64; i32 0; i16 1; u8 1;` 11 số `i16`: 500, 300, 10, 30, 50, 100, 15, 5, 20, 480, 40. Các số 10, 30, 50, 100, 15, 5 trùng với cấp khiêu chiến tự do, cấp báo danh, ranh giới bậc, số trận tuần và số đối thủ trong Luật, nên đây nhiều khả năng là cấu hình Đấu Trường. Các số còn lại chưa rõ. [Suy luận] |
| `0x69` | Rời hàng chờ (40 byte) | `u8 0x69;` 10 byte 0; `u8 bậc` (3 = 101-150); `i32 điểm` (1000); 8 byte 0 (hạng, trận hôm nay, trận tuần [Suy luận]); `i64 giờ mở` (ms, 05/12 20:00); `i64 giờ đóng` (05/12 20:45) |
| `0x6a` | Mở Danh sách trận đấu (8 byte) | `6a 00 00 00 00 00 00 01`, chưa rõ nghĩa |
| `0x67` | Danh sách trận | `u8 0x67; i32 0; i16 1; i16 n;` n × trận |
| `0x68` | Cập nhật một trận, khoảng mỗi giây | `u8 0x68; i32 0; i16 0;` một trận |
| `0x6b` | Một trận mới bắt đầu, gửi cho người đứng trong M29 | `u8 0x6b; i32 0; u8 0; i32 mãTrận; string tên1; i16 cấp1; string tên2; i16 cấp2; u8`. DT2: trận khiêu chiến akaito gặp mania4 bắt đầu thì có ngay `0x6b` mã 1274 (`akaito` 105, `mania4` 121). Ở DT1, `0x6b` mã 1264, 1265 là các trận mới của người khác. Byte cuối chưa rõ |
| `0x08` / `0x09` | Trả `c2s/1269 08` (làm mới) / `09` (đóng) | `u8 loại; 5 byte 0`. Sau `08` server gửi lại `0x67` |

Một trận trong `0x67`/`0x68`: `i32 mãTrận; i32 id1; string tên1; i16 cấp1; i32 id2; string tên2; i16 cấp2; i32 số giây; 3 byte` (3 byte này có thể là số người xem, chưa rõ). Ví dụ trận 1263: ultramagnus (id 2478, cấp 39) gặp ThanhLong2212 (id 6296, cấp 35) ở giây 122. Gói `0x68` một giây sau ghi 123. [Đo DT1]

Binary 1.2.0 đọc một trận bằng `com.mh.u.sqe.a(sqn, long)` (0x1fb17bc): `i32 mãTrận; i32 id1; string tên1; i16 cấp1; i32 id2; string tên2; i16 cấp2; i16 j; i16 k; u8 l`, rồi gọi `sqe(int, int, String, int, int, String, int, int, int, boolean, long)` với `long` là giờ nhận gói. Dòng vẽ `j` cạnh dấu `ld_mark_view` (số người xem) và dấu `ld_mark_noskill` khi `l` bật (Không dùng kỹ năng). Áp vào mẫu trên: `j` = 0, `k` = 0x7a = 122 (số giây), `l` = 0, còn thừa 2 byte `00 00`. Có thể bên gọi (`com.mh.u.sqf`) đọc thêm trước hay sau, chưa lần ra. [Code; 2 byte cuối Chưa đo đủ]

Mẫu `0x67` (64 byte):

```text
67 00000000 0001 0001 | 000004ef 000009ae 0000000b "ultramagnus" 0027 00001898 0000000d "ThanhLong2212" 0023 0000007a 000000
```

`c2s/1269` chỉ có một byte: `08` để làm mới, `09` để đóng cửa sổ.

## Xem trận

- Chạm một trận trong danh sách: `c2s/49 (string tên người chơi, u8 1)` ([c2s-builders](../c2s-builders.md)). Server trả `s2c/22` (1188 byte) với byte 1 = **9**. Trận khiêu chiến thật (DT2) có byte 1 = 0, nên 9 là dấu của **người xem**, không phải kiểu trận Đấu Trường (0 là đánh quái, 1 là Bạch Hổ; [05-battle](05-battle.md#s2c-22)). Sau đó các lượt đến bằng `s2c/20`, `s2c/19`, `s2c/24` như trận thường. [Đo DT1]
- Bốn byte sau bàn 64 ô là `1e 00 01 00`, tức byte `s` = 0. Gặp `s = 0`, client tự đặt `s = (thứ tự map == 28)`, nên trận trong M29 dùng nền **`bkplay_arena`** ([battle-screen](../battle-screen.md#nền)). Màn hình đúng là nền có khán đài. Server không cần gửi `s` khác 0. [Đo DT1]
- Bấm Thoát hiện "Bạn muốn thoát khỏi trận đấu", OK → client gửi `c2s/49 (tên mình, 0)` và `c2s/11 "M29"` để tải lại map. [Đo DT1] Câu hỏi nằm trong bảng chữ của `com.mh.sqne` (chỉ số 52). [Code]

### Cửa sổ Trận đang diễn ra

Đọc binary 1.2.0 (`libgdx-flashds.so`, [REA](../../../.claude/skills/mock-ui/REA.md)), so với ảnh `ldq-danh-sach-tran.png`. [Code]

- Lớp `com.g.m.sqa extends sqbb`, tiêu đề "Trận đang diễn ra". Rộng `e = sqau.a(480, "draw-bg-dlg-white")` (`sqau.a(I,Drawable)` 0x2a1d3ec gọi `sqau.a(IZIFF)I` 0x2a1dc54 với `sqo.g`, `sqo.h`, lề trái/phải của NinePatch; giả lập 05/12: ngang giữ 480, dọc `min(480, sqo.h − (int)trái − (int)phải)` = 500 − 20 − 20 = 460); cao `f` = 520 ở màn dọc (`sqo.g`), 330 khi `sqo.d()`, 380 còn lại; `h = e − 28` (clinit 0x33be454).
- Trống: chữ "Chưa có trận nào đang diễn ra." (Label style `default`, xám 0.45, giữa) trên ảnh `ld_list_empty` (160 × 96), padBottom 16.
- Danh sách: `sqbn(…, new sqm())` với `a(46, 4)` (dòng cao 46, cách 4) trong ScrollPane (style `sqe.R`) chỉ cuộn dọc, tắt mờ; ô chứa rộng `e`, cao `f`, padTop 10.
- Chân: bảng rộng `e`, cao 44, padTop 6: chữ "Chạm một trận để xem" (expandX, trái, padLeft 8) và nút "Làm mới" (style `sqe.s`, 130 × 40, padRight 8). Chạm dòng: `sqb.a(II)` 0x33b8ef8; Làm mới: `sqc.run` 0x33ba380.
- Một dòng (`com.g.m.sqm.a4` 0x33d6fd0): khiên `ld_kind_free` 24 × 24 bên trái; tên và cấp hai bên (`chelthm16` cho tên, `regular14` cho cấp, `sqm.a6`); kiếm chéo `ic_action_challenge` 28 × 28 ở giữa; `ld_mark_time` 20 × 20 với thời gian đã đánh (`com.mh.p.sqv`); `ld_mark_view` 20 × 20 với số người xem; `ld_mark_noskill` khi trận không dùng kỹ năng. Toạ độ từng phần tính ở `sqm.b5` từ 7 số của `com.g.m.sqo`: chưa giải ra số cụ thể. [Chưa đo đủ]
- `com.mh.u.sqf` là bộ chia `s2c/1269` (hằng 1269, lệnh 5–9, loại 100, 103–107); `com.mh.u.a.sqa` là bộ sinh trận giả để thử ("fake-loidai-"), không dùng khi chơi.
- Tên ảnh lấy từ bảng `sqh` của bản 1.1.2 (`captures/cc1-2026-11-29/sqh-images.txt`): bản 1.2.0 có 373 trường, bảng chỉ có 314 tên.

## Khiêu chiến tự do

Phiên **DT2** (04/12, 22:34–22:45 giờ máy): bot TS đăng nhập tiheo2 (akaito, cấp 105), vào M29 khu 0 và đứng cạnh mania4 (cấp 121) trên điện thoại. Ghi gói ở cả hai bên: Frida trên máy (`duel.jsonl`, `duel2.jsonl`) và bot (`duel-bot.log`, `fight-bot.log` cùng trace đầy đủ). Script ở `duel-bot.ts`, `duel-fight.ts`. Lúc này Đấu Trường đang đóng, nhưng khiêu chiến tự do vẫn dùng được. [Đo DT2]

Phiên **DT3** (04/12, 22:53–22:57) đo nốt các chỗ còn mở bằng `duel-probe.ts`: ba lời mời có trường lạ, hai trận ngắn bot đầu hàng ngay, một lời mời từ M1. Gói phía máy ở `duel3.jsonl`, phía bot ở `probe-bot.log` và `probe-bot-trace.jsonl`. [Đo DT3]

**Mời.** Chạm người chơi để chọn, chạm avatar ở ô mục tiêu thì mở menu 5 nút. Nút **Khiêu chiến** sáng trong M29 (ở Rìa Hồng Giang thì xám, [18-players-checkin](18-players-checkin.md)) và mở hộp "Khiêu chiến": "Mời akaito (cấp 105) đấu", ô **Cho xem** (mặc định bật), ô **Không dùng kỹ năng** (mặc định tắt), nút Gửi / Huỷ. Bấm Gửi thì client hiện "Đã gửi lời mời khiêu chiến tới akaito." mà không cần server trả gì. [Đo DT2]

| Gói | Bố cục | Ghi chú |
|---|---|---|
| `c2s/16` mời | `string tên; string ""; i64 0; u8 choXem; u8 0; u8 khôngKỹNăng` (25 byte với "akaito") | Máy gửi `01 00 00` khi để mặc định, `00 00 01` khi bỏ Cho xem và bật Không dùng kỹ năng. Bot gửi gói y hệt thì server nhận. Server **bỏ qua** chuỗi thứ hai, `i64` và byte giữa: bot gửi `i64` = 500, byte giữa = 1, chuỗi thứ hai "thu" (mỗi lần một trường), máy vẫn nhận `s2c/17` y như lời mời thường (`i64` = 0, hộp mời không có gì thêm) [Đo DT3] |
| `s2c/17` lời mời tới người được mời | `string uuidLờiMời; string tênNgườiMời; i64 0; i32 id; i16 cấp; i32 thắng; i32 thua; u8 choXem; u8 khôngKỹNăng` (74 byte) | Hộp "Khiêu chiến": "akaito (cấp 105) mời bạn đấu / Thắng 0, Thua 0 / Cho xem / tự đóng sau 19 giây", nút Đồng ý / Từ chối. Dòng "Cho xem" chỉ hiện khi cờ bật. Sau một trận thắng, lời mời của mania4 ghi thắng 1: server đếm thắng thua của khiêu chiến |
| `c2s/17` trả lời | `u8 đồngÝ; string uuidLờiMời; string ""` | Từ chối (bấm trên máy): `00`, người mời nhận `s2c/16 (string tên người từ chối)`. Đồng ý: `01` |
| `s2c/1256` | | "Lời mời giao chiến đã hết hạn": trả lời cho `c2s/17` gửi muộn (bot trả lời sau 43 giây). "Vui lòng chờ N giây để mời lại người này": mời cùng một người cách lời mời trước chưa đủ 30 giây (đo N = 6 sau 24 giây, N = 11 sau 20 giây), dù lời mời trước bị từ chối, hết hạn hay đã đánh xong. "Chỉ khiêu chiến được trong Đấu Trường": bot đứng ở M1 mời mania4 đang ở M29, server chặn, máy không nhận gì [Đo DT3] |

**Hết hạn.** Máy được mời không bấm gì thì đúng 20 giây sau chính client gửi `c2s/17 00` (từ chối) và hộp mời đóng, người mời nhận `s2c/16` như bị từ chối. Đo 3 lần trong DT3, cách `s2c/17` 20,0 giây. [Đo DT3]

**Vào trận.** Khi được đồng ý, người mời nhận `s2c/1112` (rỗng, opcode trước giờ chưa thấy), rồi cả hai nhận `s2c/22`. Chuỗi tên đầu tiên trong `s2c/22` là **người mời** ở cả hai phía, không phải "mình". Byte 1 = 0, bốn byte sau bàn cờ `1e 00 01 00` (s = 0), nên nền là `bkplay_arena` vì đang ở M29. Gói có 1076 byte, còn trận không dùng kỹ năng chỉ có 1004 byte. Mỗi bên gửi `c2s/18 (uuid trận)`, bên chưa gửi thấy "Đang đợi đối thủ!". Cả hai bước vào trận với **máu đầy** (mania4 1003/1003 dù ngoài map chỉ còn 485). [Đo DT2]

**Trong trận.**
- `s2c/18` (6 byte: `i32 0; u8 điTrước; u8 0`) có byte 4 = 1 cho người đi trước. Cả **năm** trận (DT2: 3, DT3: 2) đều là mania4 (cấp 121, id 501) đi trước, akaito (cấp 105, id 254) đi sau. Không phụ thuộc ai mời, ai gửi `c2s/18` trước (máy sẵn sàng trước 13 giây ở trận 1 DT2, bot sẵn sàng trước ở trận 2 và DT3), hay cờ Không dùng kỹ năng. Nếu chọn ngẫu nhiên thì 5 lần liền chỉ có xác suất 1/32, nên nhiều khả năng server chọn theo cấp hoặc một chỉ số. Với một cặp nhân vật thì không tách được cấp, id hay chỉ số; cần thêm một nhân vật cấp cao hơn mania4.
- Lượt dài 30 giây. Bỏ lượt thì server chỉ chuyển lượt (`s2c/24`), không xử thua.
- Trước mỗi `c2s/19`, máy gửi thêm `c2s/47 (uuid; i32 lượt; i32 x; i32 y)`, opcode trước giờ chưa thấy. `x`, `y` là **ô đầu** của nước sắp đi, cùng hệ toạ độ với `c2s/19 (lượt, x1, y1, x2, y2)`: ví dụ `c2s/47 (4, 2, 5)` rồi `c2s/19 (4, 2, 5, 2, 6)`. Đối thủ nhận `s2c/47 (i32 x; i32 y)`. Có lẽ để client đối thủ đánh dấu viên vừa chọn, chưa kiểm trên màn hình. Bot chỉ gửi `c2s/19` mà không gửi `c2s/47` thì server vẫn nhận nước đi. [Đo DT2]
- Khi bàn được xếp lại, máy xin lại bàn bằng `c2s/23` và nhận `s2c/23` (1048 byte).
- Trận bật **Không dùng kỹ năng** thì hộp Kỹ năng trống. [Đo DT2]

**Kết thúc.**
- **Đánh đến hết máu** (trận thứ ba): bot đánh bằng `BattleRunner` của bot TS, chỉ đổi ô. Nước đi của máy do cùng bộ tìm nước tính trên bàn cờ bot đang theo dõi, rồi vuốt qua adb. Sau 39 nước (máy 21 lần vuốt, bot 20 nước), mania4 về 0, akaito còn 788/1662.
  - Gói cuối là `s2c/19` có cờ kết thúc, rồi `s2c/46`, `s2c/1214`, `s2c/10` gửi cho cả hai bên.
  - Máy hiện **THUA**: Điểm Thu Thập 0 Xu, 0 EXP, **Điểm Phạt 0**. Máu ngoài map vẫn 485 như trước trận.
  - Sau đó mỗi bên tự gửi `c2s/11 "M29"` và `c2s/43`, rồi nhận `s2c/1212` (11 byte). Đây là gói thú cưng thường gặp ([09-players-chat](09-players-chat.md#s2c-1212)), không riêng khiêu chiến: `000001f5 02 00 01 0000243f` = id 501 (mania4), kiểu 2, không có khối thú, `w` = 9279.
- **Đầu hàng**: `c2s/11` và `c2s/40` gửi cùng lúc, như khi đầu hàng quái. Người đầu hàng về map ngay, không có hộp kết quả. Người thắng nhận `s2c/40` rồi `s2c/46`, `s2c/1214`, `s2c/10`, và máy hiện **THẮNG** với 0 Xu, 0 EXP, Thưởng 0.
  - `s2c/40` = `u8 1` rồi đúng khối kết quả của `s2c/19` khi hết trận ([05-battle](05-battle.md#battle-end)): `u8 thắng 1; i32 exp 0; i32 tiền 0; 7 byte 0; u8 n; n × {i32 từ; i32 đến}` (mốc EXP từ cấp hiện tại), rồi 8 byte 0. mania4 cấp 121 có n = 131 nên gói dài 1074 byte, akaito cấp 105 có n = 147 nên dài 1202 byte. [Đo DT2, DT3]
- Khiêu chiến tự do không cho Xu, không cho EXP, không trừ gì. Chỉ có bộ đếm thắng/thua trong lời mời thay đổi: akaito "Thắng 2, Thua 1" sau DT2, "Thua 2" sau trận đầu hàng đầu tiên của DT3 (đầu hàng tính là thua). [Đo DT2, DT3]

**Sát thương người đánh người (CS1, đọc lại trận thứ ba của DT2).** Chỉ số lấy từ `s2c/9` Xem thông tin ngày 04/12 (bảng Chỉ số trên máy khớp từng số): akaito cấp 105 Tấn công 693, P.Thủ 163; mania4 cấp 121 Tấn công 655, P.Thủ 444. Đòn 3 kiếm đo được trong `fight-bot.log` [Đo, 1 trận]:

| Bên đánh → bên bị đánh | Đo | Công thức đánh quái của server Rust (`hit3`) | Bỏ hệ số cấp, giữ 200 |
|---|---|---:|---:|
| akaito → mania4 | 234, 241; 351 (= 234 × 1,5, chí mạng) | 155 | 215 |
| mania4 → akaito | 376, 376; 251 (= 376 × 2/3, nước 9, chưa rõ vì sao) | 462 | 361 |

- Công thức đánh quái (`H = Tấn công × (1 + 0,0175 × chênh cấp) × 200 / (200 + P.Thủ)`, [battle.md](../../../game-server/docs/rules/battle.md#công-thức-sát-thương)) **không khớp** trận người đánh người: lệch −34% và +23% ở chênh 16 cấp.
- Hợp nhất với số đo là bỏ hệ số cấp và dùng hằng số P.Thủ khoảng 227 (`693 × 227 / 671` = 234, `655 × 227 / 390` = 381). Mới có 2 cặp chỉ số nên chưa kết luận. [Suy luận]
- Cần thêm trận khiêu chiến với chênh cấp khác (và cùng cấp) để tách hệ số cấp khỏi hằng số P.Thủ.

**PK1 (04/12 tối, 3 trận nữa, Đấu Trường khu 4 không có ai khác).** Bot akaito đổi đồ trước mỗi trận, chỉ số đọc bằng `c2s/9` ngay trước trận. mania4 giữ nguyên đồ (Tấn công 655, P.Thủ 444, như CS1; `c2s/9` cho mania4 lần này bị "Thao tác quá nhanh"). Script `captures/arena-2026-12-04/duel-series.ts`, log `duel-series.log`, ảnh `pk-ket-*.png`. akaito thua cả 3 trận; đồ mặc lại đủ sau đó (chỉ số cuối = đầu). [Đo]

| Trận | akaito: Tấn công / P.Thủ / Né tránh / Sinh lực | mania4 → akaito, 3 kiếm ở đợt đầu | akaito → mania4 |
|---|---|---|---|
| Đủ đồ | 693 / 163 / 98 / 1662 | 376 | 234, 234 (3 kiếm) |
| Cởi áo (món 178) | 693 / 120 / 98 / 1170 | 396, 396 | 234 (3 kiếm) |
| Cởi vũ khí (món 286) | 590 / 144 / 20 / 1662 | 397, 397, 384 | 530 (4 kiếm cùng 3 quân khác) |

- **3 kiếm ở đợt rơi sau = 2/3 đòn đầu:** 264 = 396 × 2/3, 256 ≈ 384 × 2/3, và 251 = 376 × 2/3 ở nước 9 của DT2 đều là nước có 2 đợt (`waves` 2). [Đo 3 lần, Suy luận về luật]
- **4 kiếm ≈ 4/3 của 3 kiếm:** 502 = 376 × 4/3 (mania4, đủ đồ). [Đo 1 lần]
- **P.Thủ của bên bị đánh gần như không đổi sát thương:** 376 ở 163, 397 ở 144, 396 ở 120. `Tấn công × k/(k + P.Thủ)` cho k lần lượt 220, 222, 184, nên **dạng chia cho P.Thủ không khớp**. Có thể có dao động ngẫu nhiên khoảng ±3% (384 và 397 cùng chỉ số). [Đo]
- **Cởi vũ khí mà đánh mạnh hơn:** akaito không vũ khí đánh 4 kiếm 530 (≈ 397 cho 3 kiếm, hay 265 nếu là chí mạng), trong khi có vũ khí 3 kiếm chỉ 234 mỗi lần. Có thể vũ khí mang hệ (Hỏa đánh Lôi bị giảm?), hay sát thương PvP không theo "Tấn công" của bảng Chỉ số. **Chưa giải thích được.** [Đo 1 lần]
- Kết luận: công thức người đánh người **chưa tìm ra**. Sát thương do server gốc tính nên không đọc được từ binary client. Muốn chốt cần trận cùng hệ, trận vũ khí khác hệ, và một nhân vật thứ ba khác cấp.

Ảnh: `kc-menu`, `kc-gui`, `kc-gui-khongkn`, `kc-nhan`, `kc-tran`, `kc-tran-khongkn`, `kc-kynang-trong`, `kc-dau-hang`, `kc-thang`, `kc-that-dau`, `kc-that-giua`, `kc-that-ket-qua`, `kc-that-ket-qua2` (THUA). DT3: `kc-probe-bet500`, `kc-probe-mid1`, `kc-probe-s2` (hộp mời như thường), `kc-probe-tran`, `kc-probe-tu-m1`.

## Còn mở

- Trận của chính mình: báo danh khi đang mở, hàng chờ, ghép trận, bắt đầu trận (`s2c/22` kiểu 9 với mình là một bên), cộng/trừ điểm, `0x69` khi đang trong hàng, thư thưởng ngày. Phiên kế tiếp là 20:00–20:45 ngày 05/12.
- Khiêu chiến: công thức sát thương người đánh người (xem CS1 ở trên); luật chọn người đi trước (cần nhân vật thứ ba); client có vẽ ô đối thủ chọn từ `s2c/47` không; luật "từ cấp 10" (cần nhân vật dưới cấp 10); trường hợp cả hai cùng đứng ngoài M29 (đã đo: người mời ở M1 bị server chặn); trận có tính giờ đi tiếp khi một bên mất kết nối hay không.
- Tab "Đấu" của bảng nhiệm vụ ("Đấu Trường đóng · mở lúc 20:00", "Bạc 101-150 · 1.000 điểm", "Hôm nay" 3 ô, "Tuần 0/15 trận", "Phiên kế: ngày mai") đã thấy trên máy, nhưng chưa xác định gói dữ liệu của nó. Có thể là `s2c/1269 0x69`, chưa kiểm.
- Bản làm lại có M29, NPC 168–170, khiêu chiến tự do và xem trận ([arena.md](../../../game-server/docs/rules/arena.md)); chưa có trận xếp hạng, cửa hàng Lôi Đài.
- Xem trận: người xem nhận gì khi trận hết, trận hết thì dòng bị bỏ bằng gói nào, xem được khi đứng ngoài M29 không, cửa sổ có tự đóng khi bắt đầu xem không, người xem có chat được không. [Chưa đo]
