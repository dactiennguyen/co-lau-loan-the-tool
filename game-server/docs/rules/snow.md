# Sự kiện Noel

Trong một đợt có giờ bắt đầu và kết thúc, người chơi nhặt nguyên liệu khi đánh quái, chế hộp quà ở **Cây Thông Noel**, mở hộp lấy quà và Khối Tuyết, rồi đắp Người Tuyết. Quà mốc cho thêm theo số hộp đã dùng (mỗi loại hộp một bảng riêng) và số khối đã đắp; bảng xếp hạng theo số khối đã đắp. Game gốc chưa đo sự kiện này: mọi luật và số là **project đặt** (chủ game chốt 17/12/2026), và **mọi số sửa được trong trang quản trị**.

Luật thuần ở `crates/core/src/snow/`, gói ở `crates/server/src/packets/snow.rs`, kết nối ở `handlers/snow.rs`, trả quà hết đợt ở `tasks/snow.rs`. Client: `games/Assets/Games/Core/Snow/`, cửa sổ ở [hud-windows.md](../../../docs/app/hud-windows.md#sự-kiện-noel). Trang quản trị: [Sự kiện Noel](admin.md#sự-kiện-noel).

## Giai đoạn

| Giai đoạn | NPC | Làm được |
|---|---|---|
| Công tắc tắt, chưa đặt giờ, chưa tới giờ | không có | không gì (hộp còn giữ vẫn mở được, không tính mốc) |
| Đang diễn ra | có | tất cả |
| Thu dọn: `cleanup_days` ngày sau giờ kết thúc | có | chế hộp, mở hộp (vẫn tính mốc), đắp, nhận quà mốc. Không rơi đồ, không phát, không thưởng và không bán Hoa Tuyết |
| Đã đóng | không có | mở nốt hộp còn giữ: vẫn ra quà của hộp, không tính mốc, không ra Khối Tuyết |

Món còn lại trong túi không bị xoá.

Công tắc `enabled` chỉ ẩn hiện, không kết thúc đợt: tắt giữa chừng thì số đã làm còn nguyên, bật lại là chơi tiếp. Giờ vẫn chạy khi tắt, và hết ngày thu dọn quà chưa nhận vẫn gửi qua thư. Muốn bỏ hẳn đợt thì xoá giờ.

## NPC

Cây Thông Noel (`[snow_event.npc]`, mã 900) không nằm trong `[[npc]]`: chỉ có khi sự kiện mở, và client đặt nó lên bản đồ theo SnowInfo chứ không theo gói Map. Các dòng của hộp thoại lấy chữ từ `labels`: Chế tạo hộp quà, Quà mốc mở hộp, Đắp Người Tuyết (mở cửa sổ ở thẻ đó), Hướng dẫn (hiện `guide_text`; để trống thì không có dòng này), Đóng. Mọi lệnh đòi đứng cạnh NPC, như cửa hàng.

Khi NPC có mặt, quái cùng nền đất không vào gần nó hơn `mob_gap` ô mỗi bên (client chặn, [mob-paths](../../../docs/app/mob-paths.md#chừa-chỗ-cho-npc-sự-kiện)). Sự kiện đóng thì quái lại đi hết đường như cũ.

## Đồ rơi

Sau mỗi trận thắng quái mà [được rơi đồ](drops.md), server bốc thêm **nhiều nhất một** món sự kiện: `percent` % ra một món, món nào theo `weight`; số trận còn lại không ra gì. Mỗi món có số lượng một lần rơi `min`–`max` (bốc đều, mặc định 1) và `unlocked`, phần 0–1 số lần rơi mà món không khoá giao dịch (mặc định 0: luôn khoá; bốc một lần cho cả chồng, như [đồ rơi thường](drops.md#không-khóa)). Quái Luyện Ngục dùng `ln_drops`, quái khác dùng `map_drops`; mỗi bảng có số cái tối đa một ngày của mỗi nhân vật (`per_day`), trừ theo số lượng ngay khi rơi; lần rơi cuối chỉ ra phần còn lại. Ngày theo giờ Việt Nam. Không nhân hệ số của Sự kiện rơi đồ.

## Hoa Tuyết

`[snow_event.token]`; `item = 0` là bỏ hẳn Hoa Tuyết.

| Nguồn | Luật |
|---|---|
| Phát | `free` bông, mỗi nhân vật mỗi ngày một lần, bấm nhận ở NPC |
| Nhiệm vụ ngày | `per_quest` bông khi nhận thưởng, cho `quests_per_day` nhiệm vụ đầu tiên của ngày; túi đầy thì gửi thư |
| Mua | `price` mỗi bông bằng `currency`, tối đa `buy_per_day` bông một ngày |

Hoa Tuyết nhận về luôn khoá giao dịch.

## Hộp quà

- Chế 1–1000 hộp một lần (`CRAFT_MAX`; xin nhiều hơn thì chế 1000), chế bao nhiêu lần cũng được trong giới hạn cả đợt. Đủ nguyên liệu và phí cho cả số đó mới chế; món khoá dùng trước. Hộp luôn khoá.
- **Giới hạn cả đợt, riêng từng loại hộp** (chủ game chọn 18/12): mỗi nhân vật chế tối đa `limit` hộp mỗi loại trong một đợt, mặc định 1000, 0 là không giới hạn. Đếm lúc chế (`Snow::crafted`), mở hay chưa đều tính; quá giới hạn thì từ chối, không mất gì. Đổi `limit` giữa đợt có hiệu lực ngay, số đã chế giữ nguyên; đợt mới đếm lại từ 0. Bản cấu hình lưu trước khi có trường này nhận mặc định 1000.
- Quà trong hộp và tỉ lệ là `gifts` của công thức, cùng cú pháp và luật bốc với `[[open]]` ([Mở hộp](open.md)); mở không mất phí, không đòi cấp. Hộp còn trong túi vẫn mở được sau khi sự kiện đóng, miễn công thức của nó còn. Một hộp chỉ khai ở một nơi: có ở cả `[[open]]` lẫn đây thì bị từ chối.
- Mỗi hộp mở ra còn bốc riêng `snow_percent` % ra một Khối Tuyết (khoá; túi đầy thì gửi thư), và cộng 1 vào số hộp đã dùng: cả tổng mọi hộp (`boxes`) lẫn số của riêng loại hộp đó (`opened`).

## Đắp Người Tuyết

Nộp Khối Tuyết ở NPC. Không đắp quá mốc cuối: khối dư ở lại trong túi.

## Quà mốc

Ba trạng thái, trao cả hoặc không gì, sửa quà giữa đợt: giống hệt [Mốc tiêu Kim](spend.md#nhận-quà) (dùng chung `spend::take`, mỗi mốc tự lấy số đã làm của nó).

**Mốc sử dụng hộp, mỗi loại hộp một bảng** (chủ game chọn 18/12): mốc hộp có `item` là mã một hộp trong `recipes` chỉ đếm số hộp loại đó đã dùng; `item` 0 (hay không ghi) đếm mọi hộp cộng lại, để cấu hình cũ chạy như trước. Mặc định Hộp Quà Tuyết Đỏ (823) mốc 1–5, Hộp Quà Tuyết Xanh (824) mốc 6–10, cùng số cần 50/100/200/300/500 và cùng quà. Mã mốc chung một dãy (`box_seq`), số cần chỉ không được trùng trong cùng một hộp. Nhận tất cả (`u32 mã mốc` 0) nhận mọi mốc hộp nhận được của mọi bảng.

## Bảng xếp hạng

Thẻ Xếp hạng của cửa sổ: người đắp nhiều Khối Tuyết nhất trong đợt đang hiện (100 người), bằng khối thì ai đắp tới số đó trước xếp trên (`snow_built_at`, lúc đắp lần cuối), rồi theo mã nhân vật; chưa đắp khối nào thì không có tên. Thứ tự như BXH chung (`game_core::ranking::order`). Top 100 giữ 30 giây trong `handlers::ranking::Cache` (riêng từng đợt); hạng của mình hỏi database mỗi lần. Sự kiện không hiện thì trả SnowInfo trạng thái 0 thay vì bảng.

## Hết đợt

Hết ngày thu dọn, quà mốc đã đạt mà chưa nhận gửi vào Hòm thư, mỗi mốc một thư. `tasks::snow` quét mỗi 30 giây, kể cả người không online; mười lần liền không còn ai thì chỉ hỏi database mỗi giờ một lần; khoá thư `snow:<mã đợt>:<b hộp, s đắp>:<id mốc>` chống trùng. Đợt bị bỏ, bị thay hay đã hết mà còn sửa mốc vẫn trả theo bản chốt trong `closed`, cùng luật với [Mốc tiêu Kim](spend.md#hết-đợt).

## Cấu hình

Khoá `snow_event` của trang quản trị, cả `[snow_event]` của `data/world.toml`. Mặc định có đủ công thức, mốc, quà nhưng công tắc tắt và **không đặt giờ**.

| Trường | Nghĩa | Giới hạn |
|---|---|---|
| `name` | tên hiện ở cửa sổ và thư | 100 chữ |
| `enabled` | công tắc, mặc định tắt | |
| `event_start`, `event_end` | ms Unix, `[bắt đầu, kết thúc)`; cả hai 0 là không có đợt | |
| `cleanup_days` | số ngày thu dọn | 0–30 |
| `snow_item` | món Khối Tuyết | |
| `npc` | mã, tên, bản đồ, chỗ đứng, lời | mã không trùng NPC có sẵn |
| `mob_gap` | số ô mỗi bên NPC mà quái không vào | 0–20; 0 là quái đi như thường |
| `labels` | chữ các dòng hộp thoại, lời hướng dẫn | dòng 100 chữ, lời 1.000 chữ |
| `map_drops`, `ln_drops` | `percent`, `per_day`, `items = [{ item, weight, min, max, unlocked }]` (ba trường sau bỏ được) | 20 món; số lượng 1–999 |
| `token` | xem [Hoa Tuyết](#hoa-tuyết) | |
| `recipes` | `item` (hộp), `fee`, `currency` (0 Xu, 1 Xu khóa, 2 Kim), `snow_percent`, `limit` (số hộp mỗi người chế được cả đợt, 0 không giới hạn), `materials = [{ item, qty }]`, `gifts` (như [Mở hộp](open.md#cấu-hình)) | 6 loại hộp, mỗi loại 6 nguyên liệu, 1–50 phần quà; `limit` tối đa 100.000 |
| `box_milestones`, `build_milestones` | `id`, `need`, `items = [{ item, qty, locked }]`; mốc hộp thêm `item` (hộp mốc đếm, 0 mọi hộp) | như [Mốc tiêu Kim](spend.md#cấu-hình); `item` của mốc hộp phải là một hộp của `recipes`, của mốc đắp luôn 0; số cần không trùng trong một hộp; tối đa 20 mốc mỗi bảng (mỗi hộp một bảng) |

`event_id`, `box_seq`, `build_seq`, `closed` do server đặt mỗi lần lưu (`snow::carry`). Sửa khi đợt chưa đóng là cùng đợt, người chơi giữ số đã làm; giờ mới sau khi đóng là đợt mới, đếm lại từ 0. Lưu xong người đang online thấy ngay.

Cảnh báo khi lưu (không chặn): bỏ đợt đang mở; tắt công tắc khi đang mở; bỏ một mốc khi đang mở; sửa mốc của đợt đã hết; bỏ một loại hộp; `limit` thấp hơn mốc sử dụng của chính hộp đó (cũng báo ở ô nhập của tab hộp, và trong log lúc server khởi động khi đã đặt giờ sự kiện); quà hiếm trong hộp ra nhiều hơn mặc định quá 3 lần; nguyên liệu không có chỗ lấy.

## Lưu

`character_welfare.snow_*` ([migration 0078, 0079, 0080](storage.md)): mã đợt đang đếm, số hộp, số khối, lúc đắp lần cuối (`snow_built_at`, cho bảng xếp hạng; index `character_welfare_snow_rank`), số đã dùng của từng loại hộp (`snow_opened_items[i]` dùng `snow_opened_counts[i]` cái), số đã chế của từng loại hộp (`snow_crafted_*`, cùng dạng), mốc đã nhận của hai bảng, và các số của ngày. Đợt khác thì coi như chưa có gì, ngày khác thì các số của ngày về 0.

## Gói

Opcode 290 hai chiều, 291 (SnowRanking) và 292 (SnowLimits), không đổi phiên bản giao thức.

| Hướng | Tên | Dữ liệu |
|---|---|---|
| c2s | Snow | `u8 việc`: 0 hỏi lại; 1 chế hộp `u32 mã hộp, u16 số lượng`; 2 nhận Hoa Tuyết phát; 3 mua Hoa Tuyết `u16 số bông`; 4 đắp `u16 số khối`; 5 nhận quà mốc `u8 bảng (0 hộp, 1 đắp), u32 mã mốc` (0 mọi mốc nhận được); 6 hỏi bảng xếp hạng |
| s2c | SnowInfo | `u8 trạng thái` (0 không có sự kiện: hết gói; 1 đang diễn ra; 2 thu dọn), `u8 thẻ` (0 chỉ cập nhật; 1 Chế tạo, 2 Quà mốc, 3 Người Tuyết: mở cửa sổ), `str tên, u64 hết sự kiện, u64 hết thu dọn`; **NPC** `u32 mã, str tên, u16 bản đồ, u16 x, u16 y` (chỗ chân như gói Map), `u8 mob_gap`; **Hoa Tuyết** `u32 mã (0 không có), str tên, u32 số phát (0 không phát), u8 đã nhận hôm nay, u64 giá, u8 tiền, u32 còn mua được hôm nay`; **công thức** `u8 n, n × {u32 hộp, str tên, u64 phí, u8 tiền, u8 m, m × {u32 mã, str tên, u32 số}}`; **Khối Tuyết** `u32 mã, str tên, u32 đã đắp, u32 mốc cuối`; `u32 hộp đã mở` (mọi loại); **mốc hộp** `u8 g, g × {u32 hộp (0 mọi hộp), u32 số hộp đó đã dùng, bảng}` (bảng mọi hộp trước, rồi theo thứ tự công thức); bảng mốc đắp; mỗi bảng như [SpendInfo](spend.md#gói) |
| s2c | SnowRanking (291) | `u8 n, n × {u32 hạng, u64 mã nhân vật, str tên, u32 khối, u64 lúc đắp lần cuối}, u32 hạng của mình (0 chưa có tên), u32 khối, u64 lúc` (như RankingList, không có byte tab) |
| s2c | SnowLimits (292) | `u8 n, n × {u32 mã hộp, u32 đã chế, u32 tối đa cả đợt}`, chỉ loại hộp có giới hạn; trống khi sự kiện không hiện |

Server gửi SnowLimits ngay trước SnowInfo khi nó đổi. Là gói riêng vì bản game 0.1.150 báo lỗi khi SnowInfo thừa byte: client cũ bỏ qua gói này, vẫn chơi được và bị server chặn đúng giới hạn (thấy Notice); client mới gặp server cũ thì không hiện giới hạn.

Đổi 18/12: SnowInfo chia mốc hộp theo hộp, thêm SnowRanking. Client cũ đọc SnowInfo mới sẽ hỏng, nên server và bản game phải lên cùng lúc.

Server gửi SnowInfo lúc vào game khi có sự kiện, mỗi khi nội dung đổi (kể cả đợt mở, hết, đóng, quản trị sửa), sau khi chọn dòng mở cửa sổ của NPC, và luôn sau mỗi gói Snow (bị từ chối thì Notice đi trước). Client chỉ gửi Snow khi đang có sự kiện, vì server cũ ngắt kết nối khi gặp gói lạ. Client cũ bỏ qua SnowInfo và không thấy NPC.

Deploy: server, rồi admin, rồi bản Game mới; **sau đó** mới đặt giờ và bật công tắc.

## Test

`crates/core/src/snow/tests.rs`, `crates/admin/src/tests/snow.rs`, `tests/snow_tcp.rs` (qua TCP; với `TEST_DATABASE_URL` chạy cả PostgreSQL), vector `Snow(...)`, `SnowInfo`, `SnowRanking`, `SnowLimits` trong `tests/vectors/protocol.txt`.
