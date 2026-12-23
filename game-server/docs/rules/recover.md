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

`POST /api/v1/account/forgot {username}` (`email::ask_code`) chỉ kiểm ba việc **không phụ thuộc tài khoản** rồi trả lời
ngay, luôn là `{username, resendAfter}` (200):

1. Tắt (công tắc, thiếu key hay địa chỉ gửi) → `Off`.
2. Tên chuẩn hoá như đăng nhập (chữ thường, bỏ khoảng trắng hai đầu); rỗng → `UsernameEmpty`.
3. Mỗi IP xin tối đa 5 lần mỗi giờ (`SENDS_PER_IP_HOUR`; IPv6 tính theo /64; tên nào cũng tính, có tài khoản hay không;
   loopback không tính) → `IpLimited {minutes}` (429, header `Retry-After`). Một máy vì vậy không đốt hết số thư của
   Resend. Bảng đếm giữ tối đa 10.000 IP còn lượt trong giờ; bảng **đầy** (có kẻ đổi IP liên tục) mà IP đang gọi chưa
   có dòng thì cũng `IpLimited {60}`: không gửi thư nào mà không đếm được. IP đã có dòng vẫn theo số lượt của mình; qua
   một giờ bảng tự dọn.

Phần còn lại chạy ở task riêng sau khi đã trả lời (`email::request_code`), kết quả chỉ ghi log, **không báo về trang
web**: riêng đường dẫn này, người gọi không phân biệt được tên không có, tài khoản không có Gmail, đang phải chờ, hết
lượt, gửi lỗi hay gửi được, kể cả bằng cách đo thời gian trả lời. Trước đây tên không có trả 404 và lần gửi được trả
Gmail đã che, dò được tài khoản nào có thật và hai ký tự đầu Gmail của nó. Đường dẫn đặt lại thì **vẫn** trả lời khác
nhau theo tài khoản (mục [Còn hở](#còn-hở)).

4. Không có tài khoản → `NoAccount` (log).
5. Cột `accounts.email` phải là Gmail hợp lệ (`rules::check_email`). Tài khoản tạo trước migration 0025 giữ số điện thoại
   ở cột này → `NoEmail` (log): người chơi nhờ quản trị viên đặt lại ([admin.md](admin.md#đặt-lại-mật-khẩu-người-chơi)).
6. Giới hạn mỗi tài khoản: hai lần gửi cách nhau ít nhất 60 giây (`RESEND_MS`), tối đa 5 thư mỗi giờ (`SENDS_PER_HOUR`) →
   `TooSoon {secs}` (log; mã đã gửi còn dùng được tới hết hạn). Tối đa 10 mã mỗi ngày (`SENDS_PER_DAY`), và tài khoản đã
   nhập sai mã 20 lần trong ngày (`WRONG_PER_DAY`, mục Đặt lại) thì không được gửi mã nữa → `DayLimit` (log). Ngày tính
   theo giờ Việt Nam (`vn_day`), sang ngày thì đếm lại. Lần gửi lỗi vẫn tính, để không gọi dồn Resend.
7. Mã 6 số ngẫu nhiên đều (`recover::new_code`, bỏ phần đuôi lệch), mã mới thay mã cũ. Thư gửi tới Gmail của tài khoản:
   tiêu đề "Mã đặt lại mật khẩu Anh Hùng Loạn Thế", thân có tên tài khoản, mã, hạn 15 phút, câu "bỏ qua nếu không xin".
   Resend lỗi hay không trả lời trong 15 giây → `SendFailed` (log).

Trang web báo "Nếu tài khoản … có Gmail đã đăng ký, mã 6 số đã được gửi tới Gmail đó", tự đếm `resendAfter` giây trước khi
cho bấm Gửi lại mã, và nhắc xem Thư rác, kiểm lại tên tài khoản.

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

Log chỉ ghi tên tài khoản, không ghi mã. Thêm giới hạn theo IP của cổng công khai: `POST` tới đường dẫn này tính vào
`GAME_PUBLIC_REQUESTS_PER_MIN` như đăng ký, đăng nhập ([public-api.md](public-api.md#giới-hạn)).

## Đặt lại

`POST /api/v1/account/reset {username, code, password, confirm}`:

1. Mã bỏ khoảng trắng (dán từ thư); rỗng → `CodeEmpty`. Mật khẩu theo luật đăng ký (`check_password`, `check_confirm`).
   Các lỗi này không tốn mã.
2. Mã dùng được trong 15 phút sau khi gửi (`CODE_TTL_MS`), một lần. Sai → `CodeWrong`; hết hạn → `CodeExpired`; sai 5 lần
   (`WRONG_MAX`) → `TooManyWrong` (429) và mã bỏ, phải xin mã mới. Mã mới đặt lại số lần sai về 0. Số lần sai còn cộng
   theo ngày qua mọi mã: đủ 20 lần trong một ngày giờ Việt Nam (`WRONG_PER_DAY`) → `DayLimit` (429), mã đang chờ bỏ, và
   tới hôm sau tài khoản không đặt lại được (gõ đúng cũng bị từ chối) lẫn không xin được mã mới. Trước đây xin mã mới là
   có thêm 5 lần đoán, 5 mã mỗi giờ, không có trần theo ngày: 600 lần đoán mỗi ngày trên một triệu mã. Chỉ đếm lần gõ sai
   lúc tài khoản đang có mã chờ. Quản trị viên đặt lại mật khẩu hay người chơi đổi mật khẩu bỏ mã đang chờ nhưng giữ số
   đếm theo ngày.
3. Băm như đặt lại mật khẩu của quản trị viên (`accounts::new_password`, `set_password`): mật khẩu cũ hết dùng, phiên đăng
   nhập web cũ hết dùng (token so `pw`), đang online trong game thì bị đẩy ra với câu `AccountError::PasswordChanged`.
   Tài khoản đang khoá vẫn đặt lại được (khoá vẫn chặn đăng nhập).
4. Lỗi database sau khi mã đã đúng: trả mã lại để người chơi gõ lại được (`Codes::restore`). Chỉ trả đúng mã vừa dùng,
   và chỉ khi từ lúc đó chưa có gì huỷ nó: quản trị viên đổi mật khẩu hay Gmail, người chơi đổi mật khẩu
   (`Email::forget_codes`), hay một mã mới xen vào lúc lần đặt lại đang băm thì mã cũ **không** sống lại.
5. Xong thì tài khoản cũng được đánh dấu đã xác minh Gmail ([verify.md](verify.md#ai-là-đã-xác-minh)).

Mã chỉ giữ trong bộ nhớ của server (`core::recover::Codes`, băm SHA-256, không giữ mã gốc), tối đa 10.000 tài khoản
(`CODES_MAX`, đầy thì dọn dòng đã hết dùng; vẫn đầy thì tài khoản mới nhận `Busy`, không xoá dòng còn trong giờ hay còn số đếm của hôm nay): khởi động lại server thì mã đã gửi hết dùng, người chơi xin mã mới.

## Còn hở

Hai điều dưới đây là cách tính năng đang chạy, **chưa đóng**; ghi ra để không ai hiểu rằng Quên mật khẩu không lộ gì và
không bị phá được.

- **`POST /account/reset` trả lời khác nhau với tài khoản đang có mã chờ.** Tên không có tài khoản, tài khoản không có
  Gmail, hay chưa xin mã lần nào: gõ mã gì cũng `CodeWrong` (400), bao nhiêu lần cũng vậy. Tài khoản đã được gửi mã thì
  lần sai thứ năm là `TooManyWrong` (429), đủ 20 lần trong ngày là `DayLimit` (429), mã quá 15 phút là `CodeExpired`.
  Ai gọi `POST /account/forgot` cho một tên rồi gõ sai mã năm lần ở `POST /account/reset` vì vậy biết được tên đó **có
  tài khoản và có Gmail** (mỗi lần thử là một thư gửi tới chủ tài khoản, và bị giới hạn 5 lần xin mỗi giờ mỗi IP, 10
  request mỗi phút mỗi IP). Câu "trả lời như nhau" ở mục Xin mã chỉ đúng cho riêng `POST /account/forgot`.
- **Ai cũng dùng hết được lượt đặt lại trong ngày của một tài khoản.** Hai giới hạn theo ngày đếm theo tài khoản, không
  theo người gọi: 10 lần xin mã (`SENDS_PER_DAY`) hay 20 lần gõ sai mã (`WRONG_PER_DAY`) cho tên của người khác là tài
  khoản đó không xin được mã, không đặt lại được tới 00:00 giờ Việt Nam hôm sau, kể cả khi chủ tài khoản gõ đúng mã.
  Chủ tài khoản vẫn đăng nhập và chơi bình thường nếu còn nhớ mật khẩu; người quên mật khẩu thật thì phải chờ hôm sau
  hay nhờ quản trị viên đặt lại ([admin.md](admin.md#đặt-lại-mật-khẩu-người-chơi)). Giới hạn theo IP (5 lần xin mỗi
  giờ) làm việc này chậm lại với một IP, không chặn được người đổi IP. Đây là cái giá của việc chặn dò mã 6 số theo
  tài khoản: bỏ trần theo ngày thì mã dò được.

## Lỗi

| Lỗi | HTTP | `details.field` | Câu |
|---|---|---|---|
| `Off` | 503 | | Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên |
| `UsernameEmpty` | 400 | `username` | Chưa nhập tên tài khoản! |
| `IpLimited` | 429 | | Địa chỉ này đã xin mã quá nhiều lần, hãy thử lại sau N phút (header `Retry-After`); cũng trả khi bảng đếm theo IP đầy mà IP này chưa có dòng (N = 60) |
| `NoAccount`, `NoEmail`, `TooSoon`, `SendFailed`, `Busy`, `DayLimit` khi xin mã | — | | không trả về web (chỉ ghi log); `POST /account/forgot` vẫn 200 |
| `NoAccount` khi đặt lại | 404 | `username` | Không có tài khoản này (tài khoản bị xoá sau khi mã đã đúng) |
| `DayLimit` khi đặt lại | 429 | | Tài khoản này đã xin mã hoặc nhập sai mã quá nhiều lần trong hôm nay, hãy thử lại vào ngày mai |
| `CodeEmpty`, `CodeWrong`, `CodeExpired` | 400 | `code` | Chưa nhập mã! / Mã không đúng / Mã đã hết hạn, hãy gửi mã mới |
| `TooManyWrong` | 429 | | Nhập sai mã quá nhiều lần, hãy gửi mã mới |
| mật khẩu sai luật | 400 | `password` / `confirm` | câu của form đăng ký |

Trang quản trị: `ApiKeyLength`, `ApiKeyChars`, `NoApiKey` (bật khi chưa có key), `FromInvalid`, `TestToInvalid`.

## Số [project đặt]

Mã 6 số, hạn 15 phút, gửi lại sau 60 giây, 5 thư mỗi giờ và 10 thư mỗi ngày mỗi tài khoản, sai 5 lần thì bỏ mã, sai 20
lần trong ngày thì khoá đặt lại tới hôm sau, mỗi IP xin 5 lần mỗi giờ, chờ Resend 15 giây. Là hằng số trong
`crates/core/src/recover/mod.rs` (không sửa trên trang quản trị, như các số cũ).
