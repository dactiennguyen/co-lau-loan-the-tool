# Đấu Trường

Phiên **DT1** (04/12/2026, game 1.2.0): nick mania4 (bậc 101-150) trên điện thoại, Frida ghi gói gửi và nhận (bộ ghi `com.mh.sqfk.a` / `com.mh.sqpy.e`). File: `captures/arena-2026-12-04/` (`pk.jsonl` vào map, `npc.jsonl` hộp thoại NPC, `npc-decoded.txt`, `M29.bin`, ảnh từng màn; thư mục `captures/` không có trong git). Lúc bắt, Đấu Trường đang đóng: **chưa có trận của chính mình**, chỉ xem trận người khác.

## Vào và ra

- Cửa vào là **Vệ Binh Lê Dũng** (npc 111) ở Làng Thanh Khê M1, chỗ (1167, 672). `c2s/13 ("M1", 111)` → `s2c/57` "Ngươi muốn về doanh trại của sứ quân hay vào Đấu Trường?" [Vào doanh trại, Vào Đấu Trường, Đóng]. [Đo DT1]
- Chọn dòng 1: `c2s/57 (1, "M1", 111)` → `s2c/13 ("M29", 28, 0, 0xff)` → `c2s/11 "M29"` → `s2c/11` (4479 byte) → `c2s/43` → `s2c/43`. Không mất phí. [Đo DT1]
- Ra: **Người Dẫn Đường** (npc 170) "Ngươi muốn rời Đấu Trường?" [Rời Đấu Trường, Đóng]; dòng 0 → `s2c/13 "M1"`, đứng lại cạnh Vệ Binh. [Đo DT1]
- Dòng "Vào doanh trại" dẫn sang map Doanh Trại (NPC Lính Gác Doanh "Rời doanh trại?"). **Chưa bắt**: chưa có bố cục map, mã map hay NPC.

## Map M29

- `s2c/11` "Đấu Trường", thứ tự map **28**. Vậy `squd.d == 28` trong code (tab "Đấu" ở [hud-windows](../hud-windows.md#chạm-bảng-nhiệm-vụ), nền trận ở [battle-screen](../battle-screen.md#nền)) là **M29**, không phải "M28". Bảng cấp cổng ở [map-travel](../map-travel.md) ghi thứ tự 28 cần cấp 30: khớp luật "từ cấp 30 báo danh". [Đo DT1]
- Tileset 17, nền xa 10019, nền gần 10055 (cả ba đã có trong `games/Assets/GameAssets/maps`). 22 hàng × 64 cột. Hàng 17–21 là đất kín bề ngang, một bục ở hàng 15 cột 29–40. Không có cổng. Điểm hiện ra (384, 512). [Đo DT1]
- Bố cục đã xuất ra `M29.bin` (CLMP v1). Server bản làm lại chưa có (`game-server/data/maps` chưa có M29).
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
| `0x6b` | Trận kết thúc hoặc trận mới [Suy luận] | `u8 0x6b; i32 0; u8 0; i32 mã; string tên1; i16 cấp1; string tên2; i16 cấp2; u8` (37 và 47 byte). Mã đo được là 1264 và 1265, còn trận ultramagnus trong `0x67` là 1263, nên chưa biết mã này có phải mã trận hay không |
| `0x08` / `0x09` | Trả `c2s/1269 08` (làm mới) / `09` (đóng) | `u8 loại; 5 byte 0`. Sau `08` server gửi lại `0x67` |

Một trận trong `0x67`/`0x68`: `i32 mãTrận; i32 id1; string tên1; i16 cấp1; i32 id2; string tên2; i16 cấp2; i32 số giây; 3 byte` (3 byte này có thể là số người xem, chưa rõ). Ví dụ trận 1263: ultramagnus (id 2478, cấp 39) gặp ThanhLong2212 (id 6296, cấp 35) ở giây 122. Gói `0x68` một giây sau ghi 123. [Đo DT1]

Mẫu `0x67` (64 byte):

```text
67 00000000 0001 0001 | 000004ef 000009ae 0000000b "ultramagnus" 0027 00001898 0000000d "ThanhLong2212" 0023 0000007a 000000
```

`c2s/1269` chỉ có một byte: `08` để làm mới, `09` để đóng cửa sổ.

## Xem trận

- Chạm một trận trong danh sách: `c2s/49 (string tên người chơi, u8 1)` ([c2s-builders](../c2s-builders.md)). Server trả `s2c/22` (1188 byte) với byte 1 = **9**, một kiểu trận mới (0 là đánh quái, 1 là Bạch Hổ; [05-battle](05-battle.md#s2c-22)). Sau đó các lượt đến bằng `s2c/20`, `s2c/19`, `s2c/24` như trận thường. [Đo DT1]
- Bốn byte sau bàn 64 ô là `1e 00 01 00`, tức byte `s` = 0. Gặp `s = 0`, client tự đặt `s = (thứ tự map == 28)`, nên trận trong M29 dùng nền **`bkplay_arena`** ([battle-screen](../battle-screen.md#nền)). Màn hình đúng là nền có khán đài. Server không cần gửi `s` khác 0. [Đo DT1]
- Bấm Thoát hiện "Bạn muốn thoát khỏi trận đấu", OK → client gửi `c2s/49 (tên mình, 0)` và `c2s/11 "M29"` để tải lại map. [Đo DT1]

## Còn mở

- Trận của chính mình: báo danh khi đang mở, hàng chờ, ghép trận, bắt đầu trận (`s2c/22` kiểu 9 với mình là một bên), cộng/trừ điểm, `0x69` khi đang trong hàng, thư thưởng ngày. Phiên kế tiếp là 20:00–20:45 ngày 05/12.
- Khiêu chiến tự do từ cấp 10 (chạm người chơi khác trong M29).
- Tab "Đấu" của bảng nhiệm vụ ("Đấu Trường đóng · mở lúc 20:00", "Bạc 101-150 · 1.000 điểm", "Hôm nay" 3 ô, "Tuần 0/15 trận", "Phiên kế: ngày mai") đã thấy trên máy, nhưng chưa xác định gói dữ liệu của nó. Có thể là `s2c/1269 0x69`, chưa kiểm.
- Map Doanh Trại.
- Bản làm lại chưa có M29, NPC 168–170, cửa hàng Lôi Đài hay server Đấu Trường.
