# Khoá đồ

Người chơi tự đặt mã 4 số để khoá Hành trang, Kho đồ và tiền của nhân vật: người vào được tài khoản cũng không bán, gửi hay phá đồ được.
Đồ tự khoá lại sau 8 giờ, hay sau số giờ người chơi chọn. Phần này project đặt, game gốc không có (chủ game duyệt 20/12).

Luật thuần ở `crates/core/src/pin_lock/`, cổng chặn và gói ở `crates/server/src/handlers/pin_lock.rs`. Cửa sổ của client:
[docs/app/hud-windows.md](../../../docs/app/hud-windows.md#khoá-đồ).

## Luật

| Việc | Cách làm |
|---|---|
| Đặt mã | Không bắt buộc. Đúng 4 chữ số, không nhận bốn số giống nhau hay liền nhau (1111, 1234, 9876). Client hỏi hai lần. Đặt xong đồ đang mở |
| Nhập đúng | Đồ mở tới giờ tự khoá, tính theo giờ server, cả lúc thoát game. Hết giờ thì tự khoá |
| Giờ tự khoá | Chưa chọn: `open_hours` giờ (`[pin_lock]`, mặc định 8, admin sửa được). Người chơi chọn số khác (server nhận 5 phút tới 7 ngày) hay tắt: tắt thì đồ mở tới khi bấm Khoá ngay, vẫn chỉ trên máy đó. Chọn xong đồ mở lại từ lúc đó. Đổi hay đặt lại mã thì giữ lựa chọn; bỏ mã thì mất |
| Máy khác | Chỉ mở trên máy đã nhập mã (mã máy của [DeviceReport](device.md#thông-tin-máy)); vào từ máy khác là đồ khoá |
| Khoá ngay | Không cần mã |
| Đổi mã, bỏ mã, chọn giờ tự khoá | Luôn hỏi mã đang dùng, kể cả khi đồ đang mở: người cầm máy đang mở không tắt được khoá |
| Nhập sai | Đếm chung cho mở, đổi, bỏ, chọn giờ và giữ qua lần đăng nhập. Sai 5 lần liền: chặn 15 phút; 5 lần nữa: 1 giờ; từ lần thứ ba: 24 giờ. Đang bị chặn thì mã đúng cũng không nhận. Nhập đúng thì tính lại từ đầu |
| Chỗ đứng | Đứng đâu cũng đặt, mở, khoá được, cả trong trận |

- Client gửi DeviceReport vài giây sau khi vào game. Trước lúc đó server chưa biết máy nên coi đồ là khoá. Nhập mã trong lúc đó thì đồ
  mở riêng cho phiên này (mã tạm của phiên); báo cáo tới thì tính là mở trên máy vừa báo. Client không báo máy (bản Development, Dev) thì
  mỗi lần vào game nhập mã một lần. Máy có báo mà không đọc được mã máy thì mọi máy như vậy được coi là một.
- Server lưu SHA-256 lặp 2.000 lần có muối, không lưu mã. Mã chỉ có 10.000 khả năng, nên thứ chặn dò mã là luật nhập sai ở trên, không
  phải băm: lộ database thì coi như lộ mã.

## Chặn gì

Lúc đồ đang khoá, server từ chối mọi việc làm mất đồ hay tiền: "Đồ đang khoá, hãy nhập mã 4 số để mở".

| Bị chặn | Vẫn làm được |
|---|---|
| Bán cho NPC, vứt đồ, mua ở cửa hàng | Đánh quái, boss, Luyện Ngục; tự động |
| Chợ trời: đăng bán, mua, gia hạn | Chợ trời: xem, gỡ món đang bán, nhận tiền |
| Gửi thư | Đọc thư, nhận quà |
| Pháp sư: nâng cấp, ghép, tách, chuyển hoá, đổi hệ, Khai Linh, tẩy cánh / cải trang… | Sửa đồ bằng búa |
| Chế tạo, mở rương, hộp, trứng (cả bằng Sử dụng), lật hình | Uống bình, dùng vật phẩm, mặc và tháo đồ, sắp xếp, nhặt đồ |
| Đổi Kim, đổi điểm năng động lấy đồ | Nhận nhiệm vụ, trả nhiệm vụ |
| Lấy đồ khỏi Kho đồ | Cất đồ vào kho, sắp xếp kho |
| Sự kiện Noel: chế hộp, mua Hoa Tuyết, đắp Người Tuyết | Nhận quà mốc |
| Lập sứ quân, góp quân lương | Các việc khác của sứ quân |
| Khiêu chiến có phần thưởng: gửi lời mời và nhận lời | Khiêu chiến thường |
| Đổi tên, đổi ngoại hình ([profile.md](profile.md)) | Xem giá Đổi tên, Ngoại hình |
| Trả Kim đánh tiếp trong Vượt Tháp ([trials.md](trials.md)) | Leo, chọn thẻ, dừng, nhận quà |

Gói mới mà người chơi mất đồ hay tiền vì nó thì thêm vào `guarded`. Việc không đọc ra được từ gói (đổi Kim, đổi điểm qua hộp thoại NPC, nhận
lời khiêu chiến có phần thưởng) thì nơi xử lý gọi `refused`. Không đọc được database để biết đồ có khoá không thì không cho làm.

Tiền góp của khiêu chiến chỉ bị giữ lúc người kia nhận lời: người mời khoá đồ (hay hết giờ mở) trước lúc đó thì lời mời không thành. Kiểm
khoá của cả hai bên trong chính transaction trừ tiền (`prize::hold`): khoá xong là không mất.

## Quên mã

- Tài khoản đã [xác minh Gmail](verify.md) từ trước khi đặt mã đang dùng: xin mã 6 số gửi tới Gmail đó, rồi đặt mã mới bằng mã trong
  thư. Số lần gửi, thời gian chờ, hạn của mã theo luật của mã xác minh; số thư mỗi giờ của một IP, một hòm đếm chung. Đặt lại xong thì
  hết bị chặn nhập.
- Gmail xác minh sau khi đặt mã (kể cả đổi sang Gmail mới) thì không lấy lại mã được: người lấy được mật khẩu của tài khoản chưa xác minh
  gắn được Gmail của họ. Đổi mã một lần, có mã cũ, thì Gmail mới dùng được.
- Chưa xác minh Gmail, Gmail xác minh sau, hay server chưa bật gửi thư: quản trị viên gỡ khoá ở tab Túi và trang bị của người chơi
  (`DELETE /players/{id}/pin-lock`). Làm được khi người chơi đang online.
- Gmail chưa xác minh không dùng được vì có thể là hòm của người khác.

## Gói

| Chiều | Opcode | Nội dung |
|---|---|---|
| C2S | 281 PinLock | `u8 việc`: 1 mở khoá `str mã`; 2 khoá ngay; 3 đặt mã `str mã`; 4 đổi mã `str mã cũ, str mã mới`; 5 bỏ mã `str mã`; 6 gửi mã tới Gmail; 7 đặt lại `str mã trong thư, str mã đồ mới`; 8 chọn giờ tự khoá `str mã, u16 số phút (0: tắt)` |
| S2C | 281 PinLock | `u8 việc vừa làm (0: server tự gửi), u8 được, str lời, u8 trạng thái, u32 giây còn mở, u8 lần thử còn, u32 giây còn bị chặn, str Gmail đã che, u16 giây chờ gửi lại mã, u16 số phút tự khoá (0: tắt)` |

- Trạng thái: 0 chưa đặt mã; 1 đang khoá; 2 đang mở (giây còn mở 0: không tự khoá). Gmail rỗng: không xin mã được.
- Server tự gửi (việc 0) lúc vào game, ngay sau DeviceCheck; sau DeviceReport đầu tiên của phiên, nếu nhân vật có mã; khi quản trị viên vừa
  gỡ khoá; và khi vừa chặn một việc. Lúc chặn thì `được` = 0: client hỏi mã ngay. Sau đó là Notice, cùng gói mà cửa sổ đang chờ nếu có (Stash, MailSendResult,
  LuckyResult, SnowInfo).
- Mỗi gói C2S 281 được trả bằng đúng một PinLock có việc đó, theo thứ tự gửi, kể cả khi bị từ chối; không có Notice kèm theo. Client đếm số
  lệnh chưa được trả lời để nhận ra câu trả lời muộn của lệnh đã bỏ.
- Không tăng phiên bản giao thức. Client chỉ gửi 281 sau khi đã nhận PinLock. Client cũ bỏ qua PinLock: không đặt được mã, và nếu nhân vật
  đã có mã (đặt từ bản mới) thì chỉ thấy câu báo khoá.

## Lưu trữ

Tám cột `pin_*` của `characters` (migration 0083), ghi cùng `update_player`: muối, băm, lúc đặt mã, số phút tự khoá (NULL: theo cấu hình), giờ mở tới (`i64::MAX`: không tự khoá), máy đã nhập mã, số lần sai liền
nhau, giờ bị chặn tới. Mã gửi qua Gmail chỉ giữ trong bộ nhớ, khởi động lại server thì phải xin lại.

## Trang quản trị

- `GET /players/{id}` có `pinLock` (`autoMinutes`, `openUntil`, `fails`, `blockedUntil`; null khi chưa đặt mã): hiện đầu tab Túi và trang bị cùng nút Gỡ khoá
  đồ (quyền Lệnh sửa, lịch sử thao tác `player.pin_unlock`). Không trả mã, băm hay mã máy.
- Khoá cấu hình `pin_lock` (nhóm Thế giới): trang Trận & nhân vật, tab Khoá đồ, sửa `open_hours` 1–168. Lần nhập mã sau mới theo số mới; người đã tự chọn giờ
  thì không theo.

## Deploy

Server trước, rồi admin, rồi bản game mới.

## Kiểm

`crates/core/src/pin_lock/tests.rs` (luật), `tests/pin_lock_tcp.rs` (qua TCP: từng gói bị chặn, việc vẫn làm được, quên mã, PostgreSQL),
`tests/vectors/protocol.txt` (byte của gói, client đọc cùng file).
