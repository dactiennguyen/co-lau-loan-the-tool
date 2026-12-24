# Mốc tiêu

Trong một đợt có giờ bắt đầu và kết thúc, người chơi tiêu đủ số Kim của một mốc thì vào **Phúc lợi › Mốc tiêu** bấm nhận quà (trước 24/12 tên "Quà tri ân"; cùng đợt có thể chạy [Mốc nạp](topup.md), đếm tiền nạp thay vì Kim tiêu). Game gốc có tab "Quà tiêu" cùng ý (sự kiện `SPEND_TOTAL`, [WT1](../../../docs/app/events/18-players-checkin.md#quà-nạp-quà-tiêu-quà-nạp-đầu-wt1)); mốc và quà mặc định chép số đo đó, còn đợt, việc được tính và thư trả quà là **project đặt** (chủ game chốt 16/12/2026).

Luật thuần ở `crates/core/src/spend/`, gói ở `crates/server/src/packets/spend.rs`, kết nối ở `handlers/spend.rs`, trả quà hết đợt ở `tasks/spend.rs`. Client: `games/Assets/Games/Core/Spend/`, tab ở [hud-windows.md](../../../docs/app/hud-windows.md#tab-mốc-tiêu). Trang quản trị: [Mốc tiêu](admin.md#mốc-tiêu).

## Đếm

| Luật | Server |
|---|---|
| Được tính | Kim bị trừ ở Cửa hàng (`shop`), Pháp sư (`smith`), mở hộp (`open`), Chế tạo (`craft`), Đổi Kim lấy Xu ở Hương Lão (`exchange`), Sự kiện Noel (`snow`: mua [Hoa Tuyết](snow.md#hoa-tuyết), phí chế hộp nếu đặt bằng Kim); mỗi việc một công tắc, bản cấu hình đã lưu chưa có `snow` thì coi là bật. Việc nhận diện theo nguồn của lịch sử đồ (`spend::Source::of_code`) |
| Không bao giờ tính | Mua ở Chợ trời (hai nick mua qua bán lại chỉ mất phí chợ mà lên mốc), phí lập Sứ quân, mọi nguồn khác |
| Số cộng | Kim trong ví trước trừ sau của cả thao tác, nên mở hộp tốn 10 Kim mà ra 3 Kim thì tính 7; thao tác làm ví tăng hay bị từ chối thì không cộng gì |
| Lúc cộng | trong `session::act`, **cùng transaction** với lần tiêu (`spend::count`): không có chuyện mất Kim mà không lên mốc |
| Ngoài đợt | không đếm. Đợt mới đếm lại từ 0 |
| Lưu | `character_welfare.spend_event` (mã đợt đang đếm), `spend_total`, `spend_claimed` (id các mốc đã nhận), migration 0071 |

## Nhận quà

- Mỗi mốc có ba trạng thái: chưa đủ, nhận được, đã nhận. Nhận một mốc hay mọi mốc nhận được trong một lần bấm.
- Một mốc trao cả hoặc không gì: túi đầy hay ví vượt trần thì mốc đó giữ nguyên, các mốc khác vẫn nhận; lời báo dùng chung với [Phúc lợi](welfare.md).
- Tiền (món 40 Xu, 42 Kim) vào ví, bỏ qua khoá; món khác khoá theo `locked`.
- Quà đọc từ cấu hình đang chạy lúc nhận, theo `id` của mốc: sửa quà giữa đợt thì ai chưa nhận sẽ nhận quà mới, ai nhận rồi không nhận lại.

## Hết đợt

Quà đã đạt mà chưa nhận được gửi vào Hòm thư, mỗi mốc một thư Hệ Thống "Mốc tiêu: mốc N Kim", không hết hạn.

- `tasks::spend` quét mỗi 30 giây (`storage::spend_owed` tìm người còn quà, cả người không online); mỗi nhân vật một transaction: đọc lại số đã tiêu và cấu hình dưới khoá (đợt vừa được kéo dài thì không gửi sớm), đánh dấu đã nhận và thêm thư. Khoá thư `spend:<mã đợt>:<id mốc>` chống trùng thêm một lớp.
- Người tiêu Kim ở đợt mới trước khi được quét tới: `count` trả quà đợt cũ trước (báo thư mới ngay) rồi mới đếm đợt mới từ 0.
- Đợt bị bỏ (xoá giờ) hay bị thay bằng đợt mới vẫn trả đủ: lúc lưu, server chép các mốc của đợt đó vào `closed`. Luôn giữ 5 đợt gần nhất; đợt cũ hơn chỉ bỏ khi không còn ai chờ quà (`drop_paid_events` ở `crates/admin/src/config.rs`).
- Đợt đã hết mà vẫn giữ giờ: lần lưu đầu tiên chốt bảng mốc lúc đó vào `closed`, quà trả theo bản chốt. Thay mốc cho đợt sau rồi mới đổi giờ thì người đợt cũ không nhận thêm, cũng không mất quà. Kéo dài đợt đó thì bản chốt bị bỏ, đợt chạy tiếp với các mốc đang lưu.

## Cấu hình

Khoá `spend_event` của trang quản trị, cả `[spend_event]` của `data/world.toml`. Mặc định có sẵn 8 mốc nhưng **không đặt giờ**, nên tính năng tắt: client không nhận SpendInfo và ẩn tab.

```toml
[spend_event]
event_start = 1796180400000   # ms Unix, [event_start, event_end); cả hai 0 là không có đợt
event_end = 1796785200000
shop = true                   # việc nào được tính
smith = true
open = true
craft = true
exchange = true
snow = true

[[spend_event.milestones]]    # tối đa 20 mốc, mỗi mốc 1–10 món
id = 2
need = 120                    # số Kim, 1–1.000.000, các mốc khác nhau
items = [{ item = 41, qty = 35000 }, { item = 417, qty = 3, locked = true }]
```

Món thường tối đa 999 cái, tiền tối đa 100.000.000, quà một mốc không cần nhiều ô hơn cả túi, `id` từ 1 (0 là "mọi mốc" trong gói SpendClaim). `event_id`, `milestone_seq`, `closed` do server đặt mỗi lần lưu (`spend::carry`), bản gửi lên ghi gì cũng bỏ qua. Mã đợt cùng luật với [Lật hình](lucky.md#mã-đợt-và-mã-mốc): sửa giờ, mốc, quà khi đợt chưa hết là **cùng đợt**, người chơi giữ số đã tiêu và mốc đã nhận; giờ mới sau khi đợt cũ hết là đợt mới. Khác Lật hình một điểm: xoá giờ là **đóng đợt ngay**, quà chưa nhận đi qua thư, đặt giờ lại là đợt mới.

Cảnh báo khi lưu (không chặn): bỏ đợt đang chạy; bỏ một mốc của đợt đang chạy (ai đạt mà chưa nhận sẽ mất quà mốc đó, thêm lại là mốc mới nên ai đã nhận được nhận lần nữa); sửa mốc của đợt đã hết; quà có Kim (tiêu tiếp để lên mốc sau); không việc nào được tính.

## Gói

Opcode 270 hai chiều, không đổi phiên bản giao thức.

| Hướng | Tên | Dữ liệu |
|---|---|---|
| c2s | SpendClaim | `u32 mã mốc` (0 mọi mốc nhận được). Client chỉ gửi khi đang có đợt: server cũ ngắt kết nối khi gặp gói lạ |
| s2c | SpendInfo | `u8 trạng thái` (0 không có đợt: hết gói; 1 sắp mở; 2 đang diễn ra), `u64 bắt đầu, u64 kết thúc` (ms Unix), `u64 đã tiêu, str ghi chú, u8 n, n × mốc` theo số Kim tăng dần; **mốc** `u32 mã, u32 số Kim cần, u8 (0 chưa đủ, 1 nhận được, 2 đã nhận), u8 m, m × {u32 mã món (tiền: 40, 42), str tên, u32 số lượng, u8 khoá}` |

Server gửi SpendInfo lúc vào game khi có đợt, mỗi khi nội dung đổi (vừa tiêu Kim, đợt mở hay hết, quản trị sửa: lưu xong là gửi ngay, kể cả người đang đứng yên), và luôn sau một SpendClaim để client hết chờ. Client cũ bỏ qua gói này.

Deploy: server, rồi admin, rồi bản Game mới. Bản Game mới chạy với server cũ chỉ không có tab.

## Test

`crates/core/src/spend/tests.rs`, `crates/admin/src/tests/spend.rs`, `tests/spend_tcp.rs` (qua TCP; với `TEST_DATABASE_URL` chạy cả PostgreSQL), vector `SpendInfo`, `SpendClaim` trong `tests/vectors/protocol.txt`.
