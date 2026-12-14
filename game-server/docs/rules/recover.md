# Quên mật khẩu qua Gmail

Người chơi quên mật khẩu tự lấy lại trên trang web (`/quen-mat-khau`): nhập tên tài khoản, nhận mã 6 số ở Gmail đã khai lúc
đăng ký, nhập mã cùng mật khẩu mới. Game gốc không có; chủ game chọn (12/12), gửi thư qua [Resend](https://resend.com).
Chữ "Quên mật khẩu?" ở màn Đăng nhập trong game mở trang này (`NetConfig.WebBase + ForgotPath`: bản production mở
`https://anhhungloanthe.com/quen-mat-khau`, bản dev và Editor mở `https://dev.anhhungloanthe.com/quen-mat-khau`).

Code: luật ở `crates/core/src/recover/` (mã, hạn, giới hạn, che email, kiểm cấu hình), gửi thư và cấu hình ở
`crates/server/src/email.rs`, API web ở `crates/public/src/recover.rs` ([public-api.md](public-api.md#quên-mật-khẩu)), trang
quản trị ở `crates/admin/src/email.rs` ([admin.md](admin.md#gửi-email)). Lời: `crates/i18n/locales/recover/vi.toml`.

## Cấu hình (trang quản trị)

Menu Hệ thống → Gửi email, chỉ Super admin (quyền `accounts`):

- **Công tắc** bật/tắt Quên mật khẩu. Tắt thì trang web báo "Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên"
  (503); mã đã gửi trước đó vẫn đặt lại được tới hết hạn.
- **Key Resend** (`re_…`, 10–200 ký tự ASCII không dấu cách). Server phải giữ key nguyên văn để gọi Resend (khác khoá
  webhook ủng hộ chỉ giữ băm); trang quản trị và lịch sử thao tác chỉ thấy 4 ký tự cuối. Để trống khi lưu là giữ key cũ.
- **Địa chỉ gửi**: `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>`; tên miền phải đã xác minh trên Resend (bản ghi DNS do
  chủ game tự thêm).
- **Gửi thử** tới một địa chỉ bằng key và địa chỉ gửi đang lưu, cả khi công tắc tắt. Resend từ chối thì trang hiện lời
  Resend trả (mã HTTP, câu báo; ví dụ tên miền chưa xác minh).
- Bật cần có key và địa chỉ gửi đúng. Lưu có hiệu lực ngay, không cần khởi động lại.

Lưu một dòng bảng `email_settings` (migration 0066: `enabled, api_key, sender, updated_at, updated_by`), nạp lúc khởi
động (`Shared::apply_saved`). Không có dòng là chưa cấu hình (tắt). Không nằm trong khoá cấu hình (`/config`) nên không
có trong bản xuất TOML hay lịch sử phiên bản cấu hình.

## Xin mã

`POST /api/v1/account/forgot {username}`:

1. Tắt (công tắc, thiếu key hay địa chỉ gửi) → `Off`.
2. Tên chuẩn hoá như đăng nhập (chữ thường, bỏ khoảng trắng hai đầu); rỗng → `UsernameEmpty`; không có tài khoản →
   `NoAccount` (cùng mức lộ thông tin với đăng ký, vốn đã báo tên đã có người dùng).
3. Cột `accounts.email` phải là Gmail hợp lệ (`rules::check_email`). Tài khoản tạo trước migration 0025 giữ số điện thoại
   ở cột này → `NoEmail`: người chơi nhờ quản trị viên đặt lại ([admin.md](admin.md#đặt-lại-mật-khẩu-người-chơi)).
4. Giới hạn mỗi tài khoản: hai lần gửi cách nhau ít nhất 60 giây (`RESEND_MS`), tối đa 5 thư mỗi giờ (`SENDS_PER_HOUR`) →
   `TooSoon {secs}` (429, header `Retry-After`). Lần gửi lỗi vẫn tính, để không gọi dồn Resend.
5. Mã 6 số ngẫu nhiên đều (`recover::new_code`, bỏ phần đuôi lệch), mã mới thay mã cũ. Thư gửi tới Gmail của tài khoản:
   tiêu đề "Mã đặt lại mật khẩu Anh Hùng Loạn Thế", thân có tên tài khoản, mã, hạn 15 phút, câu "bỏ qua nếu không xin".
   Resend lỗi hay không trả lời trong 15 giây → `SendFailed` (502; chi tiết chỉ ghi log).

### Mẫu thư

Mọi thư (mã đặt lại, thư thử của admin) dùng chung khung `crates/server/src/email/mail.html`: dải tên game chữ vàng trên
nền đêm `#1a1538` (màu của web), thẻ trắng có tiêu đề, các khối nội dung, dòng nhỏ cuối thư. Mã nằm trong ô nền kem viền
vàng đứt nét, chữ 34 px cách rộng để đọc và chép. Khung là bảng + style viết thẳng trong thẻ (Gmail, Outlook bỏ `<style>`),
rộng tối đa 480 px, không ảnh (ảnh ngoài hay bị chặn). Dòng ẩn (`preheader`) là chữ hộp thư hiện sau tiêu đề: "Mã của bạn:
123456, dùng được trong 15 phút."

- Câu chữ ở `locales/recover/vi.toml` mục `[recover.mail]`, mỗi đoạn một khoá (`RecoverMail`). Bản chữ thường gửi kèm là các
  đoạn đó cách một dòng trống, rồi tên game và dòng cuối thư.
- Dựng thư: `email::code_mail`, `email::test_mail` → `OutMail::letter(Letter {subject, preheader, heading, blocks})`;
  khối là `Block::Text` hay `Block::Code`. Chỗ trống `{{tên}}` thay một lượt, mọi chữ đã thoát ký tự HTML.
- Xem thử: `MAIL_PREVIEW_DIR=/thư/mục cargo test -p game-server --lib mails_fill_every_slot` ghi `code.html` và `test.html`.
6. Trả `{username, email, resendAfter}`: `email` đã che (`ng•••@gmail.com`: hai ký tự đầu, `•••`, phần sau `@`).

Log chỉ ghi tên tài khoản, không ghi mã. Thêm giới hạn theo IP của cổng công khai: `POST` tới đường dẫn này tính vào
`GAME_PUBLIC_REQUESTS_PER_MIN` như đăng ký, đăng nhập ([public-api.md](public-api.md#giới-hạn)).

## Đặt lại

`POST /api/v1/account/reset {username, code, password, confirm}`:

1. Mã bỏ khoảng trắng (dán từ thư); rỗng → `CodeEmpty`. Mật khẩu theo luật đăng ký (`check_password`, `check_confirm`).
   Các lỗi này không tốn mã.
2. Mã dùng được trong 15 phút sau khi gửi (`CODE_TTL_MS`), một lần. Sai → `CodeWrong`; hết hạn → `CodeExpired`; sai 5 lần
   (`WRONG_MAX`) → `TooManyWrong` (429) và mã bỏ, phải xin mã mới. Mã mới đặt lại số lần sai về 0.
3. Băm như đặt lại mật khẩu của quản trị viên (`accounts::new_password`, `set_password`): mật khẩu cũ hết dùng, phiên đăng
   nhập web cũ hết dùng (token so `pw`), đang online trong game thì bị đẩy ra với câu `AccountError::PasswordChanged`.
   Tài khoản đang khoá vẫn đặt lại được (khoá vẫn chặn đăng nhập).
4. Lỗi database sau khi mã đã đúng: trả mã lại để người chơi gõ lại được.
5. Xong thì tài khoản cũng được đánh dấu đã xác minh Gmail ([verify.md](verify.md#ai-là-đã-xác-minh)).

Mã chỉ giữ trong bộ nhớ của server (`core::recover::Codes`, băm SHA-256, không giữ mã gốc), tối đa 10.000 tài khoản
(`CODES_MAX`, đầy thì dọn dòng đã hết dùng; vẫn đầy thì tài khoản mới nhận `Busy`, 429, không xoá dòng còn trong giờ): khởi động lại server thì mã đã gửi hết dùng, người chơi xin mã mới.

## Lỗi

| Lỗi | HTTP | `details.field` | Câu |
|---|---|---|---|
| `Off` | 503 | | Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên |
| `UsernameEmpty` | 400 | `username` | Chưa nhập tên tài khoản! |
| `NoAccount` | 404 | `username` | Không có tài khoản này |
| `NoEmail` | 400 | `username` | Tài khoản này chưa có Gmail, hãy liên hệ quản trị viên để lấy lại mật khẩu |
| `TooSoon` | 429 | | Vừa gửi mã, hãy chờ N giây rồi gửi lại |
| `SendFailed` | 502 | | Chưa gửi được thư, hãy thử lại sau |
| `CodeEmpty`, `CodeWrong`, `CodeExpired` | 400 | `code` | Chưa nhập mã! / Mã không đúng / Mã đã hết hạn, hãy gửi mã mới |
| `TooManyWrong` | 429 | | Nhập sai mã quá nhiều lần, hãy gửi mã mới |
| `Busy` | 429 | | Đang có quá nhiều yêu cầu gửi mã, hãy thử lại sau ít phút |
| mật khẩu sai luật | 400 | `password` / `confirm` | câu của form đăng ký |

Trang quản trị: `ApiKeyLength`, `ApiKeyChars`, `NoApiKey` (bật khi chưa có key), `FromInvalid`, `TestToInvalid`.

## Số [project đặt]

Mã 6 số, hạn 15 phút, gửi lại sau 60 giây, 5 thư mỗi giờ mỗi tài khoản, sai 5 lần thì bỏ mã, chờ Resend 15 giây.
