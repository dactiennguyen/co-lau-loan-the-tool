# Tài khoản

Thay phần **Tài khoản** (và đoạn băm mật khẩu) của mục "Luật" trong README cũ. Luật form ở `crates/core/src/rules/`; đăng ký, đăng nhập (gọi Store, băm mật khẩu) ở `crates/server/src/accounts/`. Trang web đăng ký, đăng nhập qua API công khai bằng chính các hàm này (`register_from`, `login_checked`): [public-api.md](public-api.md).

## Form đăng ký

Cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (form đăng ký trong game, bản 1.1.1). Đổi luật thì đổi cả hai bên; các ca test giống các ca của `CoreTests.cs` (`Bad_registrations_are_refused_with_the_game_message`).

| Ô | Luật | Câu báo |
|---|---|---|
| Tên đăng nhập | bỏ khoảng trắng hai đầu, chữ thường; 6–50 ký tự; chỉ chữ không dấu, số, `_` (game chỉ kiểm độ dài; giới hạn ký tự là của project) | "Tên tài khoản từ 6 đến 50 ký tự!", "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!" |
| Mật khẩu | 6–50, đếm theo UTF-16 như C# | "Mật khẩu từ 6 đến 50 ký tự!" |
| Xác nhận | giống mật khẩu | "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!" |
| Họ và tên | đưa về NFC, gộp dấu cách, bỏ hai đầu; 3–100 (UTF-16) | "Vui lòng nhập họ và tên!", "Họ và tên từ 3 đến 100 ký tự!" |
| Ngày sinh | đúng dạng `yyyy-MM-dd`, ngày có thật; không sau hôm nay; năm phải lớn hơn năm nay − 100 | "Vui lòng chọn ngày sinh!", "Ngày sinh không hợp lệ!", "Ngày sinh không được sau hôm nay!" |
| Email | chỉ nhận Gmail (game gốc hỏi số điện thoại; project đổi sang Gmail như bản Unity): bỏ khoảng trắng hai đầu, chữ thường; phần trước `@gmail.com` dài 6–30, chỉ chữ thường không dấu, số và dấu chấm, không bắt đầu, kết thúc bằng dấu chấm hay có hai dấu chấm liền nhau. Lưu dạng đã chuẩn hoá (cột `accounts.email`, migration 0025) | "Vui lòng nhập email!", "Chỉ nhận email Gmail (đuôi @gmail.com)!", "Địa chỉ Gmail không hợp lệ!" |

Trả lỗi đầu tiên theo thứ tự các ô trên form, như `AccountRules.CheckRegister`. "Hôm nay" tính theo giờ Việt Nam (UTC+7, `common::Date::today_vn`).

Câu báo là enum `rules::AccountError` (đăng ký, đăng nhập, khoá, gói Hello) và `rules::WebError` (API web), câu ở
`crates/i18n/locales/accounts/vi.toml`; `check_*` trả `Option<AccountError>`, server dịch lúc gửi.

Đăng ký không gửi thư. Mỗi Gmail chỉ lập được một nick (`AccountError::EmailUsed`; số này sửa ở [Xác minh Gmail](verify.md), áp dụng cả khi xác minh tắt). Khi Xác minh Gmail bật, lần đăng nhập game đầu tiên hỏi mã gửi tới Gmail.

## Mật khẩu

Băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking`, và số lần băm cùng lúc tối đa bằng số nhân CPU: nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.
