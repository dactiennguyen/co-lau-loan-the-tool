# Mốc nạp

Trong một đợt có giờ bắt đầu và kết thúc, tổng tiền một tài khoản [Nạp Kim](donate.md) đủ số tiền của một mốc thì người chơi
vào **Phúc lợi › Mốc nạp** bấm nhận quà. Game gốc có tab "Quà nạp" cùng ý (sự kiện `RECHARGE_TOTAL`,
[WT1](../../../docs/app/events/18-players-checkin.md#quà-nạp-quà-tiêu-quà-nạp-đầu-wt1)), chung tab "Tri ân" với Quà tiêu.
Bản làm lại tách thành hai tab, Mốc nạp và [Mốc tiêu](spend.md). Đợt, cách đếm và thư trả quà là **project đặt** (chủ game
chốt 24/12/2026). Mốc nạp thay Mốc tích luỹ cũ của Nạp Kim ([donate.md](donate.md#mốc-tích-luỹ-đã-bỏ)).

Luật thuần ở `crates/core/src/topup/`, gói ở `crates/server/src/packets/topup.rs`, kết nối ở `handlers/topup.rs`, trả quà
hết đợt ở `tasks/topup.rs`, lưu trữ ở `crates/storage/src/topup.rs`. Client dùng chung trang với Mốc tiêu
(`games/Assets/Games/Core/Spend/`, `SpendKind.Topup`), tab ở
[hud-windows.md](../../../docs/app/hud-windows.md#tab-mốc-nạp). Trang quản trị: [Mốc nạp](admin.md#mốc-nạp).

## Đếm

| Luật | Server |
|---|---|
| Được tính | giao dịch tiền vào của bảng `donations` đã gửi Kim (`credited`) mà tài khoản là người nhận, cả giao dịch quản trị viên gán tay hay gửi lại |
| Giờ xét | `created_at` của giao dịch (lúc giao dịch tới), không phải lúc gửi Kim: giao dịch tới trong đợt mà gửi Kim muộn (gán tay, gửi lại sau khi đợt hết) vẫn tính cho đợt đó |
| Số cộng | số tiền chuyển khoản (đồng), không phải số Kim; khuyến mại, bậc thưởng không đổi số này |
| Theo | tài khoản (mỗi tài khoản một nhân vật) |
| Không lưu tổng | server đọc tổng từ `donations` (`DonateStore::donation_sum`) lúc vào game, khi cấu hình hay trạng thái đợt đổi, khi một giao dịch của tài khoản vừa gửi Kim, và khi bấm Nhận. Không có số riêng nào lệch được với bảng giao dịch |
| Khoảng giờ | `[event_start, event_end)`, nhưng không sớm hơn giờ kết thúc của đợt đã đóng gần nhất (`TopupRules::window`): đóng sớm rồi đặt đợt mới bắt đầu lùi về trước thì một giao dịch không tính ở hai đợt |
| Ngoài đợt | không tính. Đợt mới đếm lại từ 0 |

Một giao dịch vừa gửi Kim (`donate::credit`, mọi đường: webhook, gán, gửi lại) thì `handlers::topup::stale` đánh dấu nhân
vật và đánh thức phiên của người đó: người đang online nhận TopupInfo mới ngay, kể cả khi đứng yên.

## Lưu

`character_welfare.topup_events` (`BIGINT[]`) và `topup_ids` (`INTEGER[]`): mỗi cặp (mã đợt, id mốc) là một mốc đã nhận
(`model::Topup::claimed`), migration `0002_topup.sql`. Lưu theo cặp để quà của một đợt đã hết vẫn trả đúng sau khi đợt mới
đã bắt đầu. Cặp của đợt không còn trong cấu hình (không phải đợt đang đặt, không nằm trong `closed`) bị bỏ ở lần ghi kế
tiếp.

## Nhận quà

Như [Mốc tiêu](spend.md#nhận-quà) (dùng chung `spend::take`):

- Mỗi mốc có ba trạng thái: chưa đủ, nhận được, đã nhận. Nhận một mốc hay mọi mốc nhận được trong một lần bấm.
- Một mốc trao cả hoặc không gì: túi đầy hay ví vượt trần thì mốc đó giữ nguyên, các mốc khác vẫn nhận.
- Tiền (món 40 Xu, 42 Kim) vào ví, bỏ qua khoá; món khác khoá theo `locked`.
- Quà đọc từ cấu hình đang chạy lúc nhận, theo `id` của mốc.
- Lúc bấm, server đọc lại tổng từ `donations`; lỗi database thì báo lỗi máy chủ, không trao gì.
- Đợt sắp mở thì bảng hiện tổng 0 và mọi mốc chưa đủ; bấm Nhận ngoài đợt thì báo đợt đã kết thúc.

## Hết đợt

Quà đã đạt mà chưa nhận được gửi vào Hòm thư, mỗi mốc một thư Hệ Thống "Mốc nạp: mốc N đ", không hết hạn.

- `tasks::topup` quét mỗi 30 giây. Với mỗi đợt đã hết (`TopupRules::over`: các đợt trong `closed` và đợt đang đặt khi đã
  qua giờ kết thúc), `storage::topup_owed` tìm các nhân vật có tổng nạp trong khoảng giờ của đợt đủ một mốc chưa nhận, cả
  người không online. Mỗi nhân vật một transaction: đọc lại cấu hình dưới khoá (đợt vừa được kéo dài thì không gửi), đánh
  dấu đã nhận, thêm thư. Khoá thư `topup:<mã đợt>:<id mốc>` chống trùng thêm một lớp. Người đang online nhận MailNew.
- Quét lại mỗi lần, nên giao dịch của đợt đã hết được gửi Kim muộn vẫn được trả quà ở lần quét sau, không trả hai lần.
- Đợt bị bỏ (xoá giờ) hay bị thay bằng đợt mới vẫn trả đủ: lúc lưu, server chép mốc và khoảng giờ đã đếm của đợt đó vào
  `closed` (đóng giữa đợt thì giờ kết thúc ghi là lúc lưu). Luôn giữ 5 đợt gần nhất; đợt cũ hơn chỉ bỏ khi không còn ai
  chờ quà (`drop_paid_topup` ở `crates/admin/src/config.rs`).
- Đợt đã hết mà vẫn giữ giờ: lần lưu đầu tiên chốt bảng mốc lúc đó vào `closed`, quà trả theo bản chốt. Kéo dài đợt đó thì
  bản chốt bị bỏ, đợt chạy tiếp với các mốc đang lưu.

## Cấu hình

Khoá `topup_event` của trang quản trị, cả `[topup_event]` của `data/world.toml`. Mặc định không có mốc và không đặt giờ, nên
tính năng tắt: client không nhận TopupInfo và ẩn tab.

```toml
[topup_event]
event_start = 1798650000000   # ms Unix, [event_start, event_end); cả hai 0 là không có đợt
event_end = 1799254800000

[[topup_event.milestones]]    # tối đa 20 mốc, mỗi mốc 1–10 món
id = 1
need = 100000                 # số tiền (đồng), 1–1.000.000.000, các mốc khác nhau
items = [{ item = 40, qty = 50000, locked = true }, { item = 417, qty = 3, locked = true }]
```

Món thường tối đa 999 cái, tiền tối đa 100.000.000, quà một mốc không cần nhiều ô hơn cả túi, `id` từ 1 (0 là "mọi mốc"
trong gói TopupClaim). `event_id`, `milestone_seq`, `closed` do server đặt mỗi lần lưu (`topup::carry`), bản gửi lên ghi gì
cũng bỏ qua. Mã đợt cùng luật với [Mốc tiêu](spend.md#cấu-hình): sửa giờ, mốc, quà khi đợt chưa hết là **cùng đợt**; giờ
mới sau khi đợt cũ hết là đợt mới; xoá giờ là đóng đợt ngay, quà chưa nhận đi qua thư.

Cảnh báo khi lưu (không chặn): bỏ đợt đang chạy; bỏ một mốc của đợt đang chạy; sửa mốc của đợt đã hết; đợt mới bắt đầu
trước khi đợt trước kết thúc (phần giờ chồng lên chỉ tính cho đợt trước).

## Gói

Opcode 271 hai chiều, không đổi phiên bản giao thức.

| Hướng | Tên | Dữ liệu |
|---|---|---|
| c2s | TopupClaim | `u32 mã mốc` (0 mọi mốc nhận được). Client chỉ gửi khi đang có đợt: server cũ ngắt kết nối khi gặp gói lạ |
| s2c | TopupInfo | cùng bố cục với [SpendInfo](spend.md#gói): `u8 trạng thái` (0 không có đợt: hết gói; 1 sắp mở; 2 đang diễn ra), `u64 bắt đầu, u64 kết thúc` (ms Unix), `u64 đã nạp (đồng), str ghi chú, u8 n, n × mốc` theo số tiền tăng dần; **mốc** `u32 mã, u32 số tiền cần, u8 (0 chưa đủ, 1 nhận được, 2 đã nhận), u8 m, m × {u32 mã món, str tên, u32 số lượng, u8 khoá}` |

Server gửi TopupInfo lúc vào game khi có đợt, mỗi khi nội dung đổi (giao dịch vừa gửi Kim, nhận quà, đợt mở hay hết, quản trị
sửa: lưu xong là gửi ngay), và luôn sau một TopupClaim để client hết chờ. Client cũ bỏ qua gói này.

Deploy: server (chạy migration `0002_topup.sql` lúc khởi động), rồi admin, rồi bản Game mới. Bản Game mới chạy với server cũ
chỉ không có tab.

## Test

`crates/core/src/topup/tests.rs`, `tests/topup_tcp.rs` (qua TCP: nạp thì bảng tự cập nhật, nhận, hết đợt gửi thư, giao dịch
gửi Kim muộn vẫn được trả; với `TEST_DATABASE_URL` chạy cả PostgreSQL), vector `TopupInfo`, `TopupClaim` trong
`tests/vectors/protocol.txt`.
