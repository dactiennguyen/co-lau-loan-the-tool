# Lật hình may mắn

Luật thuần ở `crates/core/src/lucky/` (bảng `[lucky_flip]`, bốc lưới, lật, thưởng mốc), gói ở `crates/server/src/packets/lucky/`, nối với kết nối ở `crates/server/src/handlers/lucky.rs`. Client Unity: `games/Assets/Games/Runtime/Core/Lucky/RemoteLuckyFlip.cs`, cửa sổ Sự kiện `EventsWindow.cs`.

Nhãn: **[Code]** đọc từ binary client 1.1.2 (tĩnh, không chạy game), **[Đoán]**; "project đặt" là luật riêng của server này. Bằng chứng (bảng lớp, gói, vị trí, trace): `captures/evidence-luckyflip-0212/README.md` (thư mục `captures/` không vào git).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Cửa sổ | Nút Sự kiện mở cửa sổ "Lật hình may mắn" (`com.g.e.sqcp`): lưới 3 × 3 ô (`sqfs`, ô 48), khung chi tiết món bên phải, hai hàng quà (5 món một hàng), chữ kết quả, dòng "Số lượt lật còn lại của bạn là: N", nút **Chọn** và **Lật x10** [Code] | |
| Số lượt | N là số Vé may mắn (món **39**) trong túi (`com.mh.sqin.a(39)`); client không có lượt miễn phí [Code] | mỗi lượt trừ một món `ticket` (39) trong túi, khoá hay không đều được |
| Mua vé | Cửa hàng [Ken] ô 306: Vé may mắn 5 Ken (docs/app/events/15-shops.md) | dòng `slot = 306` của shop 8 |
| Chọn ô | Chưa chọn ô: cả hai nút chỉ báo "Vui lòng chọn 1 ô để lật", không gửi gì [Code] | ô ngoài 0–8: từ chối cùng chữ |
| Nút | Chọn gửi `c2s/1189 u8 0, i32 ô`, Lật x10 gửi `u8 1, i32 ô`, rồi hiện màn chờ; client **không** kiểm số vé [Code] | LuckyFlip `u8 chế độ, u8 ô` |
| Kết quả | `s2c/1189`: `u8 trạng thái, i32 ô, i32 n, n × {i32 món, i32, bool}` (9 thẻ), rồi nếu còn byte `i16 m, m × {i32 món, i32 số lượng, bool}` (quà); trạng thái ≠ 0 thì client bỏ qua cả gói, màn chờ không tắt [Code] | LuckyResult (bảng Giao thức); không được thì vẫn trả LuckyResult `u8 0` kèm lời để client tắt màn chờ |
| Sau kết quả | Ô đã lật được chọn, nút Chọn đổi thành "Tiếp tục"; bấm "Tiếp tục" hay "Lật x10" lúc này chỉ đặt lại cửa sổ, không gửi gì [Code] | |
| Chữ kết quả | "Bạn nhận được: " + "tên x số lượng" nối bằng ", ", cùng tên thì gộp và cộng số lượng, số có dấu chấm ngăn nghìn ("Xu khóa x1.500") [Code `com.mh.s.sqs.a(String[], int[])`, `com.mh.v.sqb.e`] | server gửi sẵn chữ này (cùng cách ghép) |
| Bảng quà | **chưa đo** | `[lucky_flip].prizes` (project chốt 03/12/2026, dưới đây) |
| Chia lưới | **chưa đo**: 9 thẻ có trùng không | mỗi ô bốc độc lập theo `weight` (có thể trùng); quà là thẻ của ô đã chọn [Đoán] |
| Lật x10 | **chưa đo** | `batch` (10) lượt liền trên cùng ô, mỗi lượt một lưới mới; trả lưới của lượt cuối và mọi quà [Đoán] |
| Thiếu vé | **chưa đo** | Chọn: "Bạn không có Vé may mắn"; Lật x10 cần đủ `batch` vé trước khi lật: "Cần ít nhất 10 Vé may mắn để lật x10" (project đặt; Cẩm nang của remake cũng ghi "cần có ít nhất 10 vé") |
| Túi, ví đầy | **chưa đo** | lượt đầu không nhận được quà: từ chối, không mất vé; Lật x10 dừng ở lượt đầu không nhận được, giữ các lượt trước, Notice "{lý do}. Đã dừng sau N lượt" (project đặt) |
| Giới hạn ngày | không thấy trong client | `daily_max` lượt mỗi ngày giờ Việt Nam, 0 là không giới hạn (mặc định 0): "Hôm nay bạn đã lật đủ N lượt, hãy quay lại vào ngày mai" (project đặt) |
| Khoá giao dịch | `bool` của quà (`f[i]` → món `.t`) chưa rõ nghĩa | món nhận được khoá theo `locked` của quà (mặc định khoá) [Đoán: như quà, đồ rơi]; quà đặt `lock_rate` (phần vạn, 10000 luôn khoá, 0 không khoá) thì theo tỉ lệ đó: lưng chừng thì mỗi ô bốc một lần lúc chia lưới (cả ô khoá hay cả ô không), nên ô hiện đúng khoá của món nhận; luôn/không khoá không bốc thêm số ngẫu nhiên [Chủ game chọn 10/12/2026] |
| Trong trận | | không được ("Đang trong trận") |
| Tắt | | `prizes` trống: "Sự kiện Lật hình may mắn chưa mở" |

Mọi bước của một lần bấm (trừ vé, nhận quà, đếm lượt trong ngày và trong đợt, gửi thư thưởng mốc) chạy trong transaction của nhân vật (`act`, `Store::update_player`): từ chối thì không đổi gì. Số lượt trong ngày lưu ở `character_welfare.lucky_day`, `lucky_flips` (migration 0030), đặt lại lúc 00:00 giờ Việt Nam như Phúc lợi. Số ngẫu nhiên: mỗi lần bấm lấy một số của `Rng` của kết nối (có seed khi test) làm hạt cho mọi lượt của lần đó; mỗi ô hai số (một chọn quà theo `weight`, một chọn số lượng trong `min..=max`).

Tần suất: không có giới hạn riêng; mỗi lần bấm là một gói của thùng token chung của kết nối ([limits.md](limits.md)), và client gốc chờ kết quả (màn chờ) trước khi cho bấm tiếp. Lịch sử thao tác: nguồn `lucky` (trang Lịch sử của quản trị); mỗi lần bấm (cả Lật x10) là một dòng [Lịch sử đập, mở](admin.md#lịch-sử-đập-mở) `lucky`: số vé đã tốn, quà gộp theo món.

## Thưởng mốc

Toàn bộ là **project đặt** (game gốc không có), chủ game chốt thiết kế: trong một đợt sự kiện, người chơi lật đủ số lượt của một mốc thì Hệ Thống gửi thư mang quà của mốc. Không có nút Nhận.

| Luật | Server |
|---|---|
| Đợt | `[event_start, event_end)` (ms Unix) của `[lucky_flip]`; cả hai 0 là không đặt đợt. Thưởng mốc bật khi có đợt hợp lệ và có mốc; tắt thì trò lật chạy như cũ |
| Đếm | chỉ lượt lật **thành công** có giờ của lần bấm trong đợt (Lật x10 dừng giữa chừng vì túi đầy chỉ đếm lượt đã lật thật; lần bấm bị từ chối không đếm); lưu theo nhân vật: đợt đang đếm (nhận diện bằng mã đợt, [dưới](#mã-đợt-và-mã-mốc)), số lượt trong đợt, id các mốc đã gửi (`character_welfare.lucky_event`, `lucky_event_flips`, `lucky_sent`, migration 0062) |
| Đợt mới | mã đợt khác đợt nhân vật đang đếm: đếm lại từ 0, quên các mốc đã gửi |
| Gửi quà | ngay trong lần lật làm số lượt vượt mốc (Lật x10 có thể vượt nhiều mốc), mọi mốc đủ lượt mà chưa gửi được gửi thư Hệ Thống (mốc thấp trước), người gửi "Hệ Thống", tiêu đề "Thưởng mốc N lượt Lật hình may mắn"; món theo `locked` của mốc, tiền 40–42 vào tiền của thư (bỏ qua khoá); thư không hết hạn. Đánh dấu đã gửi và thêm thư trong **cùng transaction** của lần lật (`Player::outbox`, [storage.md](storage.md#một-thao-tác-một-transaction)): không mất thư, không gửi trùng; thêm khoá thư `lucky:<mã đợt>:<id>` chống trùng một lớp nữa. Không bao giờ chặn lượt lật vì quà mốc (thư không cần chỗ trong túi) |
| Sửa giữa đợt | đã gửi tính theo `id` của mốc: sửa `need` không gửi lại; hạ `need` xuống dưới số đã lật, hay thêm mốc mới đã đủ lượt, thì gửi sớm, không chờ lần lật kế tiếp: lúc vào game và khi client xin LuckyMilestones (mở cửa sổ), nếu đợt đang diễn ra (`lucky::settle_event`: cùng vòng lặp với lúc lật nhưng không cộng lượt). Vào game: server hỏi trước bằng `lucky::settle_due` (chỉ đọc) và chỉ mở transaction khi có mốc đến hạn; mở cửa sổ: gói vốn đã đọc nhân vật trong một transaction, không có mốc đến hạn thì transaction đó không ghi gì. Có mốc vừa gửi: Notice "Đạt mốc N lượt: quà đã gửi vào Hòm thư" mỗi mốc, LuckyMilestones theo trạng thái mới, rồi MailNew + MailUnread như dưới |
| Chữ kết quả | chữ của LuckyResult thêm mỗi mốc vừa gửi một dòng sau `\n`: "Đạt mốc 20 lượt: quà đã gửi vào Hòm thư" |
| Báo thư | sau khi transaction commit, server đọc lại từng thư mốc theo khoá chống trùng (`MailStore::mail_by_key`, bỏ thư cũ cùng khoá có giờ gửi khác) để có mã thư, gửi MailNew từng thư (Hòm thư đang mở tự thêm thư) rồi MailUnread (bật chấm đỏ Hòm thư); chung cho lúc lật, vào game và mở cửa sổ (`handlers::mail::send_outbox`) |
| Client | LuckyMilestones (giao thức 16): xin khi mở cửa sổ; server tự gửi sau mỗi LuckyResult được và lúc vào game khi có đợt. Client hiện số lượt trong đợt, thanh tiến độ, rương mốc (mở: đã gửi, hay đợt chưa kết thúc mà đủ lượt; đóng, mờ: còn lại, kể cả đủ lượt mà chưa gửi khi đợt đã hết), giờ kết thúc; chạm rương xem quà của mốc |

### Giao thức 16

| Hướng | Opcode | Tên | Dữ liệu |
|---|---|---|---|
| c2s | 201 | LuckyMilestones | rỗng; dùng được trong trận |
| s2c | 201 | LuckyMilestones | `u8 trạng thái (0 tắt, 1 chưa bắt đầu, 2 đang diễn ra, 3 đã kết thúc), u64 bắt đầu, u64 kết thúc (ms Unix; 0 khi tắt), u32 đã lật trong đợt, u8 n, n × mốc` theo số lượt tăng dần; **mốc** `u32 mã, u32 số lượt cần, u8 đã gửi, u8 m, m × thẻ` (thẻ như LuckyResult: `u32 mã món (tiền 40–42), str tên, u32 số lượng, u8 khoá`; tiền luôn khoá 0) |

Không gói cũ nào đổi byte (LuckyResult chỉ có thêm dòng trong `str chữ`).

### Mã đợt và mã mốc

Người chơi lưu đợt đang đếm và id các mốc đã gửi, nên hai mã này phải ổn định qua các lần sửa ở trang quản trị. Cả hai
do server đặt mỗi lần lưu `lucky_flip` (`lucky::carry`, theo bản đang chạy), bản gửi lên ghi gì cũng bỏ qua:

| Mã | Luật |
|---|---|
| Mã đợt (`event_id`, `LuckyRules::event_key`) | bản đang chạy có đợt **chưa kết thúc**, hay đợt mới bắt đầu **trước giờ kết thúc** của đợt đang chạy (sửa giờ, kéo dài đợt đã hết): cùng đợt, giữ mã cũ, người chơi giữ số lượt và mốc đã nhận, không thư nào gửi lại. Không đặt đợt: giữ mã cuối (đợt tắt, không đếm gì). Còn lại (đợt cũ đã hết và đợt mới bắt đầu từ giờ kết thúc cũ trở đi, hay đặt đợt sau khi đã bỏ đợt): đợt mới, mã là `event_start` của nó nhưng luôn lớn hơn mã cuối, nên không trùng mã một đợt cũ (đợt từng bị dời giờ sớm hơn có mã lớn hơn giờ bắt đầu của nó). `event_id` 0 (bản cũ, `world.toml`) thì mã là `event_start`, nên bản đầu tiên có mã giữ đúng đợt đang chạy |
| Mã mốc lớn nhất (`milestone_seq`) | lớn nhất của id mọi mốc từng có, cả mốc đã xoá; không bao giờ giảm. Trang quản trị cấp mốc mới bằng số lớn hơn, nên xoá mốc cao nhất rồi thêm mốc không lấy lại id cũ (người đã nhận mốc cũ sẽ không bao giờ nhận mốc mới). Cùng đợt mà bản lưu có mốc mang lại id của mốc đã xoá (đem lại một bản cũ) thì cảnh báo, không chặn (`lucky::save_warnings`) |

Muốn mở đợt mới khi đợt cũ chưa hết: bỏ đợt (xoá giờ) và lưu, rồi đặt giờ mới. Lưu bản bỏ một đợt chưa kết thúc thì cảnh
báo (không chặn): đặt giờ lại sau đó là đợt mới, người chơi đếm lại từ 0 và nhận lại quà mốc. "Về mặc định" của
`lucky_flip` vẫn lưu thành một bản sửa (số của `world.toml` cộng hai mã trên), không xoá bản sửa như các mục khác: `world.toml`
không có hai mã này, khởi động lại mà mất mã thì đợt đang chạy thành đợt khác và quà mốc gửi lại.

## Cấu hình

```toml
[lucky_flip]
ticket = 39          # món trừ mỗi lượt (Vé may mắn)
batch = 10           # số lượt của Lật x10 (1–10: hai hàng quà của cửa sổ chứa 10 món)
daily_max = 0        # lượt tối đa mỗi ngày, 0 là không giới hạn
prizes = [
  { weight = 300, item = 41, min = 1000, max = 3000 },   # 41: Xu khóa vào ví
  { weight = 20, item = 417 },                           # min, max mặc định 1, locked mặc định true
  { weight = 10, item = 418, lock_rate = 3000 },         # 30% ô ra khoá, 70% không (thay locked)
]
event_start = 1796180400000   # đợt thưởng mốc, ms Unix [event_start, event_end); cả hai 0 (mặc định) là không đặt đợt
event_end = 1796785200000
event_id = 1796180400000      # mã đợt, server tự đặt khi lưu ở trang quản trị; 0 (mặc định) là theo event_start
milestone_seq = 2             # id mốc lớn nhất từng có, server tự giữ khi lưu
milestones = [
  { id = 1, need = 20, items = [{ item = 41, qty = 5000 }, { item = 415, qty = 2 }] },  # qty mặc định 1, locked mặc định true
  { id = 2, need = 50, items = [{ item = 416, qty = 1, locked = false }] },
]
```

Sửa lúc chạy: khoá cấu hình `lucky_flip` của trang quản trị ([admin.md](admin.md)). Lúc khởi động và khi sửa, server kiểm: `prizes` trống thì tắt (bỏ qua các kiểm khác); bật thì `ticket` là món có thật, `batch` 1–10, tối đa 100 quà, `weight` > 0, quà có thật (hay tiền 40–42), không khai trùng (món, min, max, tỉ lệ khoá), `lock_rate` 0–10000 và tiền không đặt `lock_rate`, `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền).

Đợt và mốc (kiểm cả khi trò lật tắt): đặt đợt thì `event_start > 0` và `event_end > event_start`; tối đa 20 mốc; `id` không trùng; `1 ≤ need ≤ 1.000.000`, không trùng; mỗi mốc 1–10 món; món có thật (hay tiền 40–42); `1 ≤ qty ≤ 999` với món, 1.000.000 với tiền; một mốc không khai trùng (món, khoá) (tiền: trùng mã là trùng). Cảnh báo (không chặn, `lucky::warnings`) khi `daily_max > 0` và một mốc cần nhiều lượt hơn số ngày lịch giờ Việt Nam của đợt (tính cả ngày đầu và ngày cuối) × `daily_max`. `data/world.toml` không đặt đợt (mốc tắt); chủ game đặt đợt và mốc ở trang quản trị.

### Bảng quà project chốt (03/12/2026)

`data/world.toml` có 10 quà **do project đặt** (không phải số của game gốc), người dùng duyệt giữ nguyên ngày 03/12/2026, cùng `batch` 10 và không giới hạn lượt mỗi ngày (`daily_max` 0). Đổi bảng thì sửa ở trang quản trị:

| Quà | Số lượng | weight |
|---|---|---|
| Xu khóa (41) | 1.000–3.000 | 300 |
| Hoàn Linh Dược (0) | 3–5 | 150 |
| Kim Đan Dược (10001) | 3–5 | 150 |
| Búa Sửa Chữa (10002) | 2–3 | 100 |
| Đá cấp 5 (415) | 1–2 | 120 |
| Đá cấp 6 (416) | 1 | 60 |
| Đá cấp 7 (417) | 1 | 20 |
| Tăng Kinh Nghiệm (7) | 1 | 40 |
| Bùa bảo vệ sơ cấp (35) | 1 | 30 |
| Vé may mắn (39) | 1 | 30 |

## Còn mở (cần đo trên game gốc)

1. 9 thẻ của game gốc có trùng nhau không (bảng quà đã chốt theo project, không cần đo nữa).
2. Lật x10 trên server gốc: 10 lượt độc lập trên cùng ô? lưới trả về là của lượt nào?
3. Thiếu vé (dưới 1, dưới 10 với Lật x10), túi đầy: server gốc trả gì, câu báo nào.
4. Có giới hạn lượt mỗi ngày không (project chốt: không giới hạn).
5. Nghĩa của `bool` mỗi quà (khoá giao dịch?) và `i32`, `bool` không dùng của mỗi thẻ.
6. Server gốc gửi gì khi trạng thái ≠ 0 (client 1.1.2 không làm gì, kể cả tắt màn chờ).
7. Khung chi tiết `sqcn` vẽ thẻ thế nào (remake hiện tên và mô tả món).
