# Bảo mật trong game

Mục Bảo mật trong menu của game: đổi mật khẩu và xác minh Gmail của tài khoản đang chơi, không phải ra web. Game gốc không có.

Code: `crates/server/src/handlers/security.rs`, gói ở `packets/security.rs`. Lời: `crates/i18n/locales/accounts/vi.toml`,
`locales/verify/vi.toml`.

## Đổi mật khẩu

- Cùng luật và cùng câu báo với trang Tài khoản trên web (`POST /account/password`, [public-api.md](public-api.md)): phải có mật khẩu hiện
  tại, mật khẩu mới 6–50 ký tự, nhập lại phải khớp, và khác mật khẩu hiện tại. Xét theo thứ tự đó.
- Sai mật khẩu hiện tại 5 lần trong một giờ (`WRONG_PER_HOUR`) thì phải chờ tới khi lần sai cũ nhất tròn một giờ, kể cả khi gõ đúng. Đếm
  theo tài khoản, thoát ra vào lại không bắt đầu lại; khởi động lại server thì đếm lại từ đầu.
- Đổi xong người chơi chơi tiếp trên kết nối đang dùng. Mật khẩu cũ và phiên đăng nhập web cũ hết dùng, mã Quên mật khẩu đã gửi cũng bỏ.
  Mọi mã ghi nhớ máy của tài khoản bị xoá ([remember.md](remember.md#thu-hồi)); bản game giao thức 19 xin ngay một mã mới cho máy vừa
  đổi, máy khác phải gõ mật khẩu mới. Bản game 17, 18 thay mật khẩu đang giữ để tự nối lại và mật khẩu đã ghi nhớ trên máy đó.

## Xác minh Gmail

- Mã, giới hạn gửi, công tắc bật tắt là của [Xác minh Gmail](verify.md): mã gửi trong hộp lúc đăng nhập, trên web hay ở đây dùng lẫn được.
- Công tắc tắt (hay Gửi email tắt): cửa sổ vẫn báo đã hay chưa xác minh, không có nút xác minh.
- Xác minh xong server gửi lại trạng thái [Khoá đồ](pin-lock.md), vì Gmail đã xác minh nhận được mã đặt lại.
- Đổi Gmail chỉ có trên web ([verify.md](verify.md#trên-web)); game mở trang đó.

## Gói

| Chiều | Opcode | Nội dung |
|---|---|---|
| C2S | 265 Security | `u8 việc`: 0 hỏi trạng thái; 1 đổi mật khẩu `str hiện tại, str mới, str nhập lại`; 2 gửi mã xác minh tới Gmail; 3 nhập mã `str mã` |
| S2C | 265 Security | `u8 việc vừa làm (0: chỉ là trạng thái), u8 được, str lời, str Gmail đã che (rỗng: không có), u8 đã xác minh, u8 đang nhận xác minh, u8 số chữ số của mã, u8 còn mã đã gửi, u16 giây chờ gửi lại` |

- Server gửi trạng thái lúc vào game, ngay sau PinLock. Mỗi gói C2S được trả bằng đúng một gói S2C có việc đó, không có Notice kèm theo.
- Không tăng phiên bản giao thức. Client chỉ gửi 265 sau khi đã nhận Security, nên bản game mới gặp server cũ thì không hiện mục Bảo mật;
  client cũ bỏ qua gói này.
- Dùng được cả khi đang trong trận.

## Deploy

Server trước, rồi bản game mới. Không có migration, không có mục mới trong trang quản trị.

## Kiểm

`tests/security_tcp.rs` (qua TCP), `tests/vectors/protocol.txt` (byte của gói, client đọc cùng file).
