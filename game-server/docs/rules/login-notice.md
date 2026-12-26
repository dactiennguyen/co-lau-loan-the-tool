# Thông báo ở màn Đăng nhập

Hộp thông báo game hiện khi người chơi tới màn Đăng nhập, ví dụ giờ mở cửa, lịch bảo trì, sự kiện sắp tới [project đặt
26/12]. Quản trị đổi lúc chạy, không cần build lại game. Khác với [hộp thông báo trang web](site.md) (chỉ trên web) và
Thông báo › Gửi ngay / Hẹn giờ (chat Hệ Thống, chỉ người đang online).

Luật thuần ở `crates/core/src/login_notice/` (`config.rs` khoá `[login_notice]`, `tests.rs`); gửi gói ở
`crates/server/src/handlers/auth.rs` (nhánh Hello). Test qua TCP thật: `tests/login_notice_tcp.rs`. Client:
`games/Assets/Games/Core/Auth/LoginNotice.cs` (đọc gói, nhớ đã hiện), `LoginScreen.ShowLoginNotice`.

## Cấu hình

`[login_notice]` của `data/world.toml` (không khai: tắt), sửa lúc chạy bằng khoá `login_notice` của trang quản trị (menu Lệnh ›
Thông báo › Lúc vào game; quyền theo nhóm Lệnh):

| Khoá | Mặc định | Nghĩa |
|---|---|---|
| `show` | `false` | Bật: game hiện hộp. Bật mà lời trống thì server không gửi (trang quản trị báo lỗi khi lưu) |
| `title` | trống | Tiêu đề, tối đa 40 ký tự, không xuống dòng. Trống: hộp ghi "Thông báo" |
| `text` | trống | Lời, tối đa 300 ký tự và 8 dòng (hộp của game cao vừa chừng đó dòng chữ cỡ 16). Xuống dòng được; `\r\n` coi như `\n` |

Server gửi tiêu đề và lời đã bỏ khoảng trắng hai đầu.

## Khi nào hiện

- Server gửi LoginNotice ngay sau Welcome (và sau RegisterGuard nếu có) cho mọi kết nối, kể cả nối lại.
- Game giữ thông báo tới khi màn Đăng nhập mở thì hiện một hộp (khung Notice của game, tiêu đề xanh đậm, nút Đóng). Màn đang mở
  lúc gói tới thì hiện ngay.
- Mỗi nội dung (tiêu đề + lời) hiện một lần mỗi lần mở app: đăng xuất về màn Đăng nhập, rớt mạng nối lại mà server vẫn gửi đúng
  thông báo đó thì không hiện nữa. Quản trị đổi lời: lần kết nối sau mang bản mới, lần tới màn Đăng nhập mở (hay đang mở) thì hiện.
- Không có ở chế độ Offline.

## Gói

LoginNotice (s2c 350): `str tiêu đề, str lời`. Gói thêm, không tăng giao thức: bản game chưa biết gói bỏ qua như mọi gói lạ.
Vector byte: `tests/vectors/protocol.txt` (`s2c LoginNotice`, `s2c LoginNotice(no title)`).
