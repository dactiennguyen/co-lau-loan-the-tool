# Người chơi với nhau, Điểm danh

Phiên **PL1** (20/11, game 1.1.0): tiheo1 trên điện thoại (Frida ghi gói gửi và nhận), tiheo2 (akaito) đứng bằng bot TS ở Rìa Hồng Giang (`M25`) khu 0 và ghi mọi gói nhận được; sau đó điện thoại đăng nhập tiheo2 để điểm danh. Gói ở `captures/pl1-2026-11-20/` (`3-frida-tiheo1.jsonl` là cả hai nick trên điện thoại, `2-watch-tiheo2.jsonl` là phía akaito).

## Chạm vào người chơi khác

- Chạm vào nhân vật chỉ **chọn** họ (mũi tên đỏ trên đầu, ô mục tiêu ở giữa phía trên có avatar, cấp, HP). Chạm vào **avatar trong ô mục tiêu** mới mở menu. Cả hai không gửi gói nào. [Đo PL1]
- Menu có 5 nút: **Khiêu chiến** (chỉ sáng trong Đấu Trường M29, xám ở Rìa Hồng Giang và Làng Thanh Khê), **Kết bạn**, **Xem thông tin**, **Báo cáo**, **Chặn chat** (đổi thành **Bỏ chặn chat** khi đã chặn). Không có Giao dịch. [Đo PL1, MN2]
- **Không có PK trên bản đồ.** Ở Làng Thanh Khê, đang chọn akaito mà bấm nút kiếm thì nhân vật chỉ quay mặt, không gửi gói nào, không vào trận. Đánh nhau giữa người chơi chỉ có qua Khiêu chiến trong Đấu Trường. [Đo MN2]

| Nút | Gửi | Server trả | Người kia nhận |
|---|---|---|---|
| Xem thông tin | `c2s/9` = `string tên; u8 0x6b; i32 -1` | `s2c/9` cùng bố cục với `s2c/9` lúc đăng nhập ([user-data](../user-data.md#đuôi-s2c9)), byte đầu `0x6b` như gói gửi; 865 byte (PL1), 928 byte (mania4, CS1). Đủ 10 chỉ số của thẻ Chỉ số: tiềm năng gốc `stats[0..3]`, phần đồ cộng `stats[4..7]`, Tấn công, P.Thủ, Chính xác, Né tránh, Chí mạng trong `combat`, Sinh lực = `maxHp`; cả 8 ô trang bị với dòng chỉ số; sứ quân ("Chiến"). Danh sách kỹ năng rỗng, x, y, điểm tiềm năng và điểm kỹ năng bằng 0. Bảng "Thông tin" | không gì |
| Kết bạn | `c2s/1197` = `i32 idNgườiChơi` (akaito 254) | `s2c/1256` "Đã thêm akaito vào danh sách bạn bè." | không gì: kết bạn một chiều, không hỏi |
| Khiêu chiến | Trong Đấu Trường: `c2s/16` ([Khiêu chiến tự do](20-dau-truong.md#khiêu-chiến-tự-do)). Ngoài Đấu Trường nút xám, bấm vào thì client tự hiện "Chỉ khiêu chiến được trong Đấu Trường", không gửi gói nào (MN2, Làng Thanh Khê). Bot gửi thẳng `c2s/16` từ M1 thì server cũng trả `s2c/1256` đúng câu đó (DT3) | | |
| Báo cáo | `c2s/1285` khi bấm Gửi, chưa gửi lần nào. Hộp thoại xem [09-players-chat](09-players-chat.md#chặn-chat-và-báo-cáo) | | |
| Chặn chat / Bỏ chặn chat | `c2s/1284 (01 hay 02, id)` ([09-players-chat](09-players-chat.md#chặn-chat-và-báo-cáo)) | `s2c/1284` danh sách chặn mới | không gì; chặn chỉ ẩn bong bóng chat ở máy người chặn |

## Bạn bè và chat riêng

- Menu ≡ → Xã hội → **Bạn bè**: `c2s/1196` rỗng → `s2c/1196` = `i32 n; n × {i32 id; string tên; i32 cấp; u8 online}` (`00000001 000000fe "akaito" 00000036 01`). [Đo PL1]
- Bấm vào một bạn: **Chat**, **Xóa bạn**. Chat mở hộp "Chat với akaito" (ô chữ, OK, Đóng). [Đo PL1]
- Chat riêng: `c2s/1199` = `i32 idNgườiNhận; string chữ`. Người nhận được `s2c/1199` = `i32 idNgườiGửi; string tênNgườiGửi; string chữ` (tiheo1 id 513). [Đo PL1]

## Chuyển đồ: Gửi thư

Không có giao dịch trực tiếp trong menu. Đồ chuyển qua **Hòm thư → tab Gửi thư**: Tên người nhận (tên nhân vật), Chủ đề, Nội dung (không bắt buộc), **6 ô đính kèm** chọn từ túi đồ bên phải, **Phí gửi thư: 1.000 Xu**. Tab **Thư đã gửi** giữ thư đã gửi. Món khoá có dấu ổ khoá trong túi, có lẽ không gửi được [Suy luận]. [Đo PL1, màn hình]

ML1 (23/11, game 1.1.1, điện thoại có Frida): tiheo1 gửi 5 **Tăng Kinh Nghiệm** (mã 7, không khoá) cho nhân vật **mania4** (nick manina3). [Đo]

- Trên máy: chạm một món trong túi → cửa sổ mô tả, nút **Chọn** → ô số lượng (−/+, tối đa cả chồng), **Đặt** → món vào ô đính kèm; bấm **Gửi thư** → "Gửi thư cho mania4 kèm 1 món, phí 1.000 Xu?" (đếm số ô, không đếm số lượng) → **OK**.
- `c2s/1280` (75 byte) = `string người nhận; string chủ đề; string nội dung; u8 n; n × {i32 ô túi (từ 0); string uuid của món; i32 số lượng}`. Mẫu: `"mania4"`, `"Gui ẽp"`, `""`, `01`, `{35, "b9d4e060-…", 5}`. Ô 35 là ô cuối của hàng 6 (túi 6 cột, đếm từ 0).
- Server trả trong 150 ms: `s2c/46` ("update Xu", trừ 1.000 Xu), `s2c/1187` cả túi (ô 35 trống), rồi `s2c/1280` = `u8 0; string "Đã gửi thư cho mania4"` (cùng lời hiện giữa màn hình). Chưa thấy trường hợp lỗi (sai tên, thiếu Xu, món khoá) nên chưa biết byte đầu khác 0 nghĩa là gì.
- Người nhận đang online được thư ngay: app của manina3 ghi "Thư mới: Gui ẽp (từ tiheo1)" (`s2c/1222`) cùng giây.
- **Thư đã gửi**: `c2s/1281` rỗng → `s2c/1281` = `i32 n; n × {i64 mã thư; string người nhận; string chủ đề; string nội dung; i64 giờ gửi (ms); u8 trạng thái; i32 k; k × bản ghi vật phẩm}`. Trạng thái 0 "chưa nhận", 2 "ĐÃ NHẬN" (như mốc Phúc lợi). Bản ghi vật phẩm như `s2c/1187`, ô `0xff`, uuid mới (khác uuid lúc còn trong túi). Đọc hết 227 byte (2 thư).

## Điểm danh

Nút **Phúc lợi** (thanh trên, có chấm đỏ khi còn quà) mở thẳng tab **Điểm Danh**; các tab khác: Online, Tri ân, Mua chung, Giftcode, Nạp đầu.

- Mở bảng: mỗi khoá một cặp `c2s/1236` (định nghĩa) và `c2s/1239` (tiến độ), `string khoá`: `RECHARGE_TOTAL`, `SPEND_TOTAL`, `FIRST_CHARGE`, `CHECKIN_MONTHLY`; thêm `c2s/1278` (`u8 0`). [Đo PL1]
- `s2c/1236` của `CHECKIN_MONTHLY`: `u8 1; i64 ?; i64 64 (mã sự kiện); string khoá; string "Điểm danh tháng"; i32 4 mốc; mỗi mốc {i64 mã; i32 số ngày cần; i32 n; n × bản ghi vật phẩm}`, rồi `i32 10` quà ngày, mỗi món `{bản ghi vật phẩm (ô `0xff`); i16 ?}` (2 byte thêm, 0 ở PL1, có lẽ là trọng số bốc thăm). [Đo PL1]
  - Mốc tháng: 299 = 7 ngày → 1 Vé may mắn; 300 = 14 ngày → 1 Đá cấp 7; 301 = 21 ngày → 1 Bùa bảo vệ sơ cấp; 302 = 28 ngày → 1 Tăng Kinh Nghiệm + 1 Vé may mắn.
  - Quà ngày (thứ tự là chỉ số): 0 Xu khóa ×1.500, 1 Xu khóa ×3.000, 2 Hoàn Linh Dược ×5, 3 Kim Đan Dược ×5, 4 Búa Sửa Chữa ×5, 5 Đá cấp 5 ×2, 6 Đá cấp 6 ×1, 7 Đá cấp 7 ×1, 8 Vé may mắn ×1, 9 Tăng Kinh Nghiệm ×1. Đều khoá.
- `s2c/1239` của `CHECKIN_MONTHLY`: `u8 1; i64 ?; i64 64; string khoá; string kỳ "2026-11"; i32 sốNgàyĐãĐiểmDanh; i64 0; i32 4; 4 × {i64 mãMốc; u8 trạngThái (0 chưa đủ, 1 nhận được, 2 đã nhận; xem Quà Online)}; u8 hômNayĐãĐiểmDanh; u8 ngày (20); u8 sốNgàyCủaTháng (30); i32 mặtNạNgàyĐãĐiểmDanh (bit ngày−1: ngày 20 = `0x00080000`); i64 giờ reset (ms, 21/11 00:00)`. akaito trước khi bấm: 0 ngày, cờ 0, mặt nạ 0; sau: 1 ngày, cờ 1, mặt nạ `0x00080000`. [Đo PL1]
- **Bấm Điểm danh**: `c2s/1232` = `i64 64 (mã sự kiện); i64 0 (mốc; 0 = quà ngày)`. Server trả trong 110 ms [Đo PL1, akaito]:
  1. `s2c/1187` loại 1: **cả túi** (quà vào **thẳng túi**, không qua thư);
  2. `s2c/1232` = `i64 64; i64 0; u8 1 (thành công); string "Điểm danh ngày 20: nhận 1 Đá cấp 6"; u8 0; u8 6 (chỉ số quà ngày); i32 0`;
  3. `s2c/1239` tiến độ mới;
  4. `s2c/1279` = `i32 1`: Phúc lợi còn quà chưa nhận (chấm đỏ). Ở đây là quà Online; nhận xong quà Online thì server gửi `i32 0`.
- **Mỗi ngày nhận ngẫu nhiên một** trong 10 món (akaito ngày 20 được Đá cấp 6, chỉ số 6, ô đó được đóng khung trên bảng). [Đo 1 lần]
- **Bấm lại khi đã điểm danh** (bot TS, `--again`): `s2c/1232` = `i64 64; i64 0; u8 0; string "Hôm nay bạn đã điểm danh"; u8 0xff; u8 0xff; i32 0`, rồi `s2c/1256` cùng lời. Không có `s2c/1187` hay `s2c/1239`. [Đo PL1, akaito]
- Nhận quà mốc tháng: client 1.1.2 **không gửi gói nào**; chạm mốc ở lịch chỉ mở hộp "Mốc N ngày" với "Đã nhận" hay "Tự nhận khi điểm danh đủ N ngày trong tháng" (`com.g.g.sql.a(FF)Z` 0x2f51244, giả lập 03/12), nên server tự nhận mốc lúc điểm danh đủ ngày [Đo code; gói server gửi lúc đó chưa đo]. `c2s/1237`, `c2s/1238` (rỗng) chưa thấy dùng.
- Nút Nhận quà của mọi khoá (`com.g.g.sqy.f()` 0x2fcdd4c): không mốc nào nhận được thì toast "Chưa có mốc nào nhận được."; đúng một mốc thì `c2s/1232 (sựKiện, mãMốc)`; từ hai mốc thì `c2s/1233 (sựKiện)`. Đang chờ trả lời (`sqy.g`) thì bỏ qua; hết chờ khi có `s2c/1232` hay `s2c/1239` ([hud-windows](../hud-windows.md#phúc-lợi-nối-máy-chủ)). [Đo code]

## Quà nạp, Quà tiêu, Quà Nạp Đầu (WT1)

**WT1** (01/12, nick test cấp 105, bot TS chỉ đọc): gửi `c2s/1236` rồi `c2s/1239` với ba khoá còn lại của bảng Phúc lợi, như client lúc mở bảng. Server trả định nghĩa theo đúng bố cục của `CHECKIN_MONTHLY` (`u8 1; i64 ?; i64 mãSựKiện; string khoá; string tên; i32 n; n × {i64 mãMốc; i32 điềuKiện; i32 k; k × bản ghi vật phẩm}`) và tiến độ (`…; string kỳ "-"; i32 tiếnĐộ 0; i64 0; i32 n; n × {i64 mãMốc; u8 trạngThái 0}`). [Đo WT1]

| Khoá | Sự kiện | Tên | Mốc (điều kiện → quà) |
|---|---:|---|---|
| `RECHARGE_TOTAL` | 67 | Quà nạp | 313: 40 → 3.000 Xu; 314: 120 → 10.000 Xu; 315: 400 → 35.000 Xu; 316: 2.000 → 180.000 Xu; 317: 4.000 → 400.000 Xu; 346: 10.000 → 750.000 Xu; 318: 20.000 → 1.500.000 Xu; 319: 40.000 → 3.000.000 Xu |
| `SPEND_TOTAL` | 68 | Quà tiêu | 320: 40 → 10.000 Xu khóa; 321: 120 → 35.000 Xu khóa + 3 Đá cấp 7; 322: 400 → 125.000 Xu khóa + 3 Đá cấp 8; 323: 2.000 → 700.000 Xu khóa + 3 Đá cấp 9; 324: 4.000 → 1.500.000 Xu khóa + 1 Bùa bảo vệ siêu cấp; 347: 10.000 → 1.000.000 Xu khóa + 5 Đá cấp 9 + 1 Lam Thiết Bảo Rương; 325: 20.000 → 3.000.000 Xu khóa + 1 Tử Kim Bảo Rương; 326: 40.000 → 5.000.000 Xu khóa + 1 Xích Long Bảo Rương |
| `FIRST_CHARGE` | 66 | Quà Nạp Đầu | 310: 20 → 50.000 Xu khóa + 2 Đá cấp 5; 311: 50 → 150.000 Xu khóa + 3 Đá cấp 6; 312: 100 → 250.000 Xu khóa + 3 Đá cấp 6 + 1 Trứng Thần Ưng |

- Điều kiện có lẽ là Lượng đã nạp (Quà nạp, Nạp Đầu) và Lượng đã tiêu (Quà tiêu) trong kỳ; nick chưa nạp nên tiến độ 0, kỳ "-". [Suy luận]
- `RECHARGE_TOTAL` có thêm sau các mốc: `i32 8; 8 × {i32; i32}` = (0, 0), (0, 0), (10, 5), (20, 10), (30, 15), (35, 17), (40, 20), (50, 25). Nghĩa chưa rõ (có thể là % thưởng thêm theo bậc nạp). [Chưa rõ]
- Tab nào trên máy hiện khoá nào (Tri ân, Mua chung, Nạp đầu) chưa đối chiếu bằng mắt. [Chưa đo]

## Quà Online

Tab **Online** của Phúc lợi (bảng "Quà Online") có hai phần, mỗi phần một nút **Nhận quà** nhận **mọi mốc đủ điều kiện một lần**. [Đo PL1, akaito cấp 54]

- Mở tab: `c2s/1239` với khoá `LEVEL_UP` và `ONLINE_DAILY`. Định nghĩa (`s2c/1236`) lấy từ lúc mở Phúc lợi; bố cục giống `CHECKIN_MONTHLY`: `i32 mốc; mỗi mốc {i64 mã; i32 điều kiện; i32 n; n × bản ghi vật phẩm}`.
- Bản ghi vật phẩm: `u8 0xff; i32 mãMón; string uuid; i32 0; i32 -1; i32 sốLượng; u8 ?; …`. Byte sau số lượng là 0 ở 25.000 Xu khóa (ô có ổ khoá) và 1 ở 5.000/10.000 Xu khóa (ô không có ổ khoá), nhưng cả ba đều vào Xu khóa.
- Tiến độ (`s2c/1239`): `… string khoá; string kỳ; i32 tiếnĐộ; i64 0; i32 n; n × {i64 mãMốc; u8 trạngThái}`. **Trạng thái mốc: 0 chưa đủ, 1 nhận được, 2 đã nhận.**
- **Bấm Nhận quà: `c2s/1233` = `i64 mãSựKiện`** (65 hoặc 21), không có mã mốc. Server trả `s2c/46` "update Xu" (Xu, Xu khóa, Lượng mới), `s2c/1187` (cả túi), `s2c/1256` "Đã nhận N phần thưởng", `s2c/1239` (mốc đã nhận chuyển 1 → 2). Quà vào **thẳng túi và ví**, không qua thư.
- **Không còn gì để nhận** (bot TS, `--again`): `s2c/1256` "Không có phần thưởng nào để nhận" rồi `s2c/1239` y như cũ; không có `s2c/46` hay `s2c/1187`. [Đo PL1, akaito]

**Quà thăng cấp** (`LEVEL_UP`, sự kiện 65, kỳ `"-"`, một lần mỗi nhân vật, tiến độ = cấp):

| Mốc | Cấp | Quà |
|---|---|---|
| 303 | 10 | 25.000 Xu khóa |
| 304 | 21 | 1 Tăng Kinh Nghiệm |
| 305 | 30 | 10 Hoàn Linh Dược, 10 Kim Đan Dược |
| 306 | 40 | 1 Tăng Kinh Nghiệm |
| 307 | 51 | 1 Chuyển hoá trang bị trung cấp |
| 308 | 75 | 3 Đá cấp 9 |
| 309 | 101 | 1 Bùa bảo vệ trung cấp |

akaito (cấp 54) bấm một lần nhận 5 mốc 303–307: Xu khóa 408.262 → 433.262 (+25.000); túi thêm 10 Hoàn Linh Dược, 10 Kim Đan Dược, 2 Tăng Kinh Nghiệm, 1 Chuyển hoá trang bị trung cấp. [Đo PL1]

**Quà online** (`ONLINE_DAILY`, sự kiện 21, "Online mỗi ngày", kỳ là ngày `"2026-11-20"`, tiến độ = số phút online hôm nay; "Hôm nay đã online 484 phút"):

| Mốc | Phút | Quà |
|---|---|---|
| 47 | 30 | 5.000 Xu khóa |
| 48 | 60 | 1 Đá cấp 5 |
| 49 | 120 | 10.000 Xu khóa |
| 50 | 180 | 1 Đá cấp 6 |

akaito bấm một lần nhận cả 4: Xu khóa 433.262 → 448.262 (+15.000), túi thêm 1 Đá cấp 5 và 1 Đá cấp 6; sau đó `s2c/1279` = `i32 0`. [Đo PL1]

Bot TS làm được cả ba việc này: `npm run welfare` ([Phúc lợi bằng Node.js](../../integration/nodejs/welfare.md)). Lúc vào game, `s2c/1279` cho biết còn gì để nhận: akaito vào bằng điện thoại khi chưa điểm danh và chưa nhận quà online thì được 9 (bit 0 Online, bit 3 Điểm danh); vào lại bằng bot sau khi đã nhận hết thì được 0. [Đo PL1]

Phút online có lẽ tính cả thời gian bot đứng trong game (akaito đã có 484 phút, phần lớn là bot TS đứng ở Rìa Hồng Giang) [Suy luận]. Nếu đúng vậy, bot có thể tự nhận `c2s/1233 (21)` và `c2s/1233 (65)` khi `s2c/1279` = 1.
