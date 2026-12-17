# Sự kiện Noel

Trong một đợt có giờ bắt đầu và kết thúc, người chơi nhặt nguyên liệu khi đánh quái, chế hộp quà ở **Cây Thông Noel**, mở hộp lấy quà và Khối Tuyết, rồi đắp Người Tuyết. Hai bảng mốc cho quà thêm: số hộp đã mở và số khối đã đắp. Game gốc chưa đo sự kiện này: mọi luật và số là **project đặt** (chủ game chốt 17/12/2026), và **mọi số sửa được trong trang quản trị**.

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

Sau mỗi trận thắng quái mà [được rơi đồ](drops.md), server bốc thêm **nhiều nhất một** món sự kiện: `percent` % ra một món, món nào theo `weight`. Quái Luyện Ngục dùng `ln_drops`, quái khác dùng `map_drops`; mỗi bảng có số món tối đa một ngày của mỗi nhân vật (`per_day`), trừ ngay khi rơi. Ngày theo giờ Việt Nam. Không nhân hệ số của Sự kiện rơi đồ.

## Hoa Tuyết

`[snow_event.token]`; `item = 0` là bỏ hẳn Hoa Tuyết.

| Nguồn | Luật |
|---|---|
| Phát | `free` bông, mỗi nhân vật mỗi ngày một lần, bấm nhận ở NPC |
| Nhiệm vụ ngày | `per_quest` bông khi nhận thưởng, cho `quests_per_day` nhiệm vụ đầu tiên của ngày; túi đầy thì gửi thư |
| Mua | `price` mỗi bông bằng `currency`, tối đa `buy_per_day` bông một ngày |

Hoa Tuyết nhận về luôn khoá giao dịch.

## Hộp quà

- Chế 1–99 hộp một lần. Đủ nguyên liệu và phí cho cả số đó mới chế; món khoá dùng trước. Hộp luôn khoá.
- Quà trong hộp và tỉ lệ là `gifts` của công thức, cùng cú pháp và luật bốc với `[[open]]` ([Mở hộp](open.md)); mở không mất phí, không đòi cấp. Hộp còn trong túi vẫn mở được sau khi sự kiện đóng, miễn công thức của nó còn. Một hộp chỉ khai ở một nơi: có ở cả `[[open]]` lẫn đây thì bị từ chối.
- Mỗi hộp mở ra còn bốc riêng `snow_percent` % ra một Khối Tuyết (khoá; túi đầy thì gửi thư), và cộng 1 vào mốc số hộp đã mở.

## Đắp Người Tuyết

Nộp Khối Tuyết ở NPC. Không đắp quá mốc cuối: khối dư ở lại trong túi.

## Quà mốc

Ba trạng thái, trao cả hoặc không gì, sửa quà giữa đợt: giống hệt [Mốc tiêu Ken](spend.md#nhận-quà) (dùng chung `spend::take`).

## Hết đợt

Hết ngày thu dọn, quà mốc đã đạt mà chưa nhận gửi vào Hòm thư, mỗi mốc một thư. `tasks::snow` quét mỗi 30 giây, kể cả người không online; mười lần liền không còn ai thì chỉ hỏi database mỗi giờ một lần; khoá thư `snow:<mã đợt>:<b hộp, s đắp>:<id mốc>` chống trùng. Đợt bị bỏ, bị thay hay đã hết mà còn sửa mốc vẫn trả theo bản chốt trong `closed`, cùng luật với [Mốc tiêu Ken](spend.md#hết-đợt).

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
| `map_drops`, `ln_drops` | `percent`, `per_day`, `items = [{ item, weight }]` | 20 món |
| `token` | xem [Hoa Tuyết](#hoa-tuyết) | |
| `recipes` | `item` (hộp), `fee`, `currency` (0 Xu, 1 Xu khóa, 2 Ken), `snow_percent`, `materials = [{ item, qty }]`, `gifts` (như [Mở hộp](open.md#cấu-hình)) | 6 loại hộp, mỗi loại 6 nguyên liệu, 1–50 phần quà |
| `box_milestones`, `build_milestones` | `id`, `need`, `items = [{ item, qty, locked }]` | như [Mốc tiêu Ken](spend.md#cấu-hình) |

`event_id`, `box_seq`, `build_seq`, `closed` do server đặt mỗi lần lưu (`snow::carry`). Sửa khi đợt chưa đóng là cùng đợt, người chơi giữ số đã làm; giờ mới sau khi đóng là đợt mới, đếm lại từ 0. Lưu xong người đang online thấy ngay.

Cảnh báo khi lưu (không chặn): bỏ đợt đang mở; tắt công tắc khi đang mở; bỏ một mốc khi đang mở; sửa mốc của đợt đã hết; bỏ một loại hộp; quà hiếm trong hộp ra nhiều hơn mặc định quá 3 lần; nguyên liệu không có chỗ lấy.

## Lưu

`character_welfare.snow_*` ([migration 0078](storage.md)): mã đợt đang đếm, số hộp, số khối, mốc đã nhận của hai bảng, và các số của ngày. Đợt khác thì coi như chưa có gì, ngày khác thì các số của ngày về 0.

## Gói

Opcode 290 hai chiều, không đổi phiên bản giao thức.

| Hướng | Tên | Dữ liệu |
|---|---|---|
| c2s | Snow | `u8 việc`: 0 hỏi lại; 1 chế hộp `u32 mã hộp, u16 số lượng`; 2 nhận Hoa Tuyết phát; 3 mua Hoa Tuyết `u16 số bông`; 4 đắp `u16 số khối`; 5 nhận quà mốc `u8 bảng (0 hộp, 1 đắp), u32 mã mốc` (0 mọi mốc nhận được) |
| s2c | SnowInfo | `u8 trạng thái` (0 không có sự kiện: hết gói; 1 đang diễn ra; 2 thu dọn), `u8 thẻ` (0 chỉ cập nhật; 1 Chế tạo, 2 Quà mốc, 3 Người Tuyết: mở cửa sổ), `str tên, u64 hết sự kiện, u64 hết thu dọn`; **NPC** `u32 mã, str tên, u16 bản đồ, u16 x, u16 y` (chỗ chân như gói Map), `u8 mob_gap`; **Hoa Tuyết** `u32 mã (0 không có), str tên, u32 số phát (0 không phát), u8 đã nhận hôm nay, u64 giá, u8 tiền, u32 còn mua được hôm nay`; **công thức** `u8 n, n × {u32 hộp, str tên, u64 phí, u8 tiền, u8 m, m × {u32 mã, str tên, u32 số}}`; **Khối Tuyết** `u32 mã, str tên, u32 đã đắp, u32 mốc cuối`; `u32 hộp đã mở`; hai bảng mốc (hộp, đắp), mỗi bảng như [SpendInfo](spend.md#gói) |

Server gửi SnowInfo lúc vào game khi có sự kiện, mỗi khi nội dung đổi (kể cả đợt mở, hết, đóng, quản trị sửa), sau khi chọn dòng mở cửa sổ của NPC, và luôn sau mỗi gói Snow (bị từ chối thì Notice đi trước). Client chỉ gửi Snow khi đang có sự kiện, vì server cũ ngắt kết nối khi gặp gói lạ. Client cũ bỏ qua SnowInfo và không thấy NPC.

Deploy: server, rồi admin, rồi bản Game mới; **sau đó** mới đặt giờ và bật công tắc.

## Test

`crates/core/src/snow/tests.rs`, `crates/admin/src/tests/snow.rs`, `tests/snow_tcp.rs` (qua TCP; với `TEST_DATABASE_URL` chạy cả PostgreSQL), vector `Snow(...)`, `SnowInfo` trong `tests/vectors/protocol.txt`.
