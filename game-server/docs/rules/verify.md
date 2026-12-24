# Xác minh Gmail

Tài khoản chưa xác minh đăng nhập game thì hiện hộp nhập mã 6 số gửi tới Gmail của tài khoản. Game gốc không có; chủ game chọn
(14/12). Mặc định **tắt**.

Code: luật ở `crates/core/src/verify/`, giữ mã và gửi thư ở `crates/server/src/verify.rs`, gói ở `packets/verify.rs`,
`handlers/verify.rs` (hỏi từ `handlers/auth.rs`), trang quản trị ở `crates/admin/src/verify.rs`
([admin.md](admin.md#xác-minh-gmail)). Lời: `crates/i18n/locales/verify/vi.toml`. Bản mã dùng chung `core::recover::Codes` với
[Quên mật khẩu](recover.md) nhưng bảng riêng, giới hạn riêng.

## Cấu hình

Trang quản trị Hệ thống › Bảo vệ tài khoản (công tắc và Chỉ nhắc / Bắt buộc ở tab Đăng nhập, các giới hạn và tra tài khoản ở tab
Xác minh Gmail), lưu một dòng `email_verify_settings` (migration 0070, JSON `VerifyRules`). Lưu có hiệu lực
ngay với lần đăng nhập sau; người đang chơi không bị đẩy ra.

| Ô | Mặc định | Ngưỡng | |
|---|---|---|---|
| `enabled` | tắt | | Bật chỉ được khi [Gửi email](admin.md#gửi-email) đang chạy |
| `required` | bắt buộc | | Tắt: chỉ nhắc, hộp có nút Để sau và vẫn vào được game |
| `accountsPerGmail` | 1 | 0–100 | Số tài khoản một hòm Gmail lập và xác minh được; 0 không giới hạn |
| `codeMinutes` | 15 | 5–60 | Mã dùng được trong chừng này phút, một lần |
| `wrongMax` | 5 | 3–10 | Nhập sai đủ thì mã bỏ, phải gửi mã mới |
| `resendSecs` | 60 | 30–600 | Hai lần gửi của một tài khoản cách nhau ít nhất |
| `sendsPerHour` | 5 | 1–20 | Thư mỗi giờ mỗi tài khoản, và mỗi hòm Gmail (mọi tài khoản chung hòm cộng lại) |
| `sendsPerIpHour` | 60 | 0–1000 | Thư mỗi giờ mỗi IP, mọi tài khoản cộng lại; 0 không giới hạn. Để rộng vì nhiều máy 4G chung một IP của nhà mạng. Loopback không tính ([limits.md](limits.md)) |

Gửi email bị tắt (hay mất key) sau khi đã bật xác minh: xác minh tạm ngừng (`verify::active`), không ai bị chặn vì không nhận
được mã.

## Gmail nào được nhận

- Luật như lúc đăng ký (`rules::check_email`): chỉ `@gmail.com`, không có dấu `+`. `ten+1@gmail.com` bị từ chối.
- Gmail bỏ qua dấu chấm, nên `t.en@gmail.com` và `ten@gmail.com` là một hòm. `verify::gmail_key` gộp chúng thành một khoá; khoá
  này dùng để đếm `accountsPerGmail` (cột `accounts.email_key`).
- Lập nick bằng Gmail nào thì xác minh đúng Gmail đó: trong game không đổi được. Hộp chỉ hiện bản đã che
  (`ng•••@gmail.com`, server không gửi bản đầy đủ). Đổi Gmail: người chơi tự đổi ở trang Tài khoản trên web
  ([Trên web](#trên-web), chủ game cho phép 18/12; trước đó chỉ quản trị viên đổi), hay quản trị viên đổi.
- Mỗi nick một Gmail, không trùng (chủ game 14/12): lúc **đăng ký** (game và web, `accounts::register_from`, `verify::register_cap`),
  Gmail đã lập đủ `accountsPerGmail` nick (tính cả nick chưa xác minh) bị từ chối ở ô email: "Gmail này đã dùng cho tài khoản khác,
  hãy dùng Gmail khác!". Áp dụng **cả khi xác minh đang tắt**. Đếm và thêm là một bước nên hai người đăng ký cùng lúc không trùng được.
- Đánh đổi: ai lập nick bằng Gmail của người khác thì người đó không lập nick được tới khi quản trị viên đổi Gmail của nick kia.
- Mất hòm cũ hay tài khoản cũ không có Gmail: quản trị viên đổi (`POST /accounts/{username}/email`). Còn mật khẩu và hòm mới
  thì người chơi tự đổi trên web. Đổi xong dấu xác
  minh bỏ, mã đã gửi tới hòm cũ (xác minh và Quên mật khẩu) hết dùng. Gmail nick khác đang dùng thì không nhận.
- Nick có từ trước dùng chung Gmail quá giới hạn, hay không có Gmail, không tự xác minh được; trang quản trị báo số này (`stuck`).

## Ai là đã xác minh

`accounts.email_verified_at` khác NULL. Đặt khi: nhập đúng mã; đặt lại mật khẩu bằng mã Quên mật khẩu (người chơi có hòm đó; hòm đã
đủ tài khoản thì không đánh dấu); quản trị viên đánh dấu tay (không xét `accountsPerGmail`). Tài khoản có trước 14/12 là chưa.

Người đang chơi xác minh được ở mục Bảo mật trong menu của game ([security.md](security.md)), cùng mã và cùng giới hạn.

Không có nghĩa là tài khoản web bị chặn: đăng nhập trên web không hỏi xác minh.

## Trên web

Trang `/tai-khoan` có thẻ Gmail: địa chỉ đầy đủ, nhãn Đã xác minh / Chưa xác minh, nút xác minh và nút đổi Gmail. API ở
[public-api.md](public-api.md#gmail), code ở `crates/public/src/gmail.rs` và `crates/server/src/verify.rs`
(`send_change_code`, `confirm_change`), giao diện ở `web/src/components/GmailCard.tsx`.

**Xác minh** dùng chung với game: cùng bảng mã, cùng cấu hình, cùng công tắc. Mã gửi trong game nhập trên web được và ngược lại.
Công tắc tắt (hay Gửi email tắt) thì thẻ chỉ báo "máy chủ chưa bật", không có nút.

**Đổi Gmail** (chủ game 18/12, khác game gốc):
1. Người chơi nhập Gmail mới và mật khẩu hiện tại. Server xét theo thứ tự: Gmail mới đúng luật đăng ký, mật khẩu (sai thì tính vào
   giới hạn đăng nhập sai như Đổi mật khẩu), Gmail mới khác Gmail đang dùng (so theo `gmail_key`), Gmail mới chưa đủ
   `accountsPerGmail` nick. Đạt thì gửi mã 6 số **tới Gmail mới**. Gmail đang dùng **đã xác minh** thì gửi thêm một mã khác
   **tới Gmail cũ** (thư "Xác nhận đổi Gmail", ghi Gmail mới đã che; chủ game 18/12 sau review): người lấy được mật khẩu mà
   không có hòm cũ thì không đổi được Gmail, nên không chiếm được đường Quên mật khẩu. Gmail chưa xác minh thì không cần mã
   này (chưa chắc hòm đó là của người chơi). Chủ nick mất hòm cũ đã xác minh thì nhờ quản trị viên đổi.
2. Nhập đúng mã (và mã Gmail cũ khi có) thì đổi Gmail; mã Gmail mới đúng mà mã Gmail cũ sai thì mã Gmail mới giữ nguyên, chỉ
   gõ lại mã Gmail cũ; Gmail mới tính luôn là **đã xác minh** (người chơi vừa chứng minh có hòm đó). Mã gắn với đúng Gmail
   đã gửi: gửi mã tới A rồi gõ B thì mã không nhận.
3. Mã đã gửi tới hòm cũ (xác minh, Quên mật khẩu) hết dùng. Hòm cũ nhận thư báo "Gmail tài khoản … đã được đổi" kèm Gmail mới đã che
   (gửi được thì gửi, không chặn việc đổi). Phiên đăng nhập web vẫn giữ.
- Chỉ cần Gửi email đang chạy, **không cần bật công tắc xác minh**, để người chơi vẫn sửa được Gmail sai khi xác minh đang tắt.
- Sau khi xác minh hay đổi, phải chờ **24 giờ** mới đổi tiếp (`verify::CHANGE_EVERY_MS`, tính từ `email_verified_at`): tránh
  người lấy được mật khẩu đổi ngay Gmail rồi chiếm luôn tài khoản trước khi chủ thật kịp đọc thư báo.
- Mã đổi Gmail (Gmail mới) và mã xác nhận (Gmail cũ) mỗi loại một bảng riêng nhưng theo cùng giới hạn của bảng trên
  (`codeMinutes`, `wrongMax`, `resendSecs`); số thư mỗi hòm (hòm nhận thư) và mỗi IP cộng chung với thư xác minh, hai thư là
  hai lần.

## Giao thức

Không đổi số giao thức.

| Gói | Nội dung |
|---|---|
| S2C 263 EmailVerify | `u8 bắt buộc, str Gmail lúc đăng ký đã che, u8 số chữ số của mã, u8 còn mã đã gửi, u16 giây chờ gửi lại`; ngay trước LoginResult |
| C2S 263 EmailVerifySend | rỗng: gửi mã tới Gmail lúc đăng ký |
| C2S 264 EmailVerifyCode | `str mã` |
| S2C 264 EmailVerifyResult | `u8 việc (1 gửi mã, 2 nhập mã), u8 được, str câu báo, u16 giây chờ gửi lại` |

- Bắt buộc: LoginResult là lỗi `verify.need_verify` ("… hãy cập nhật bản game …"). Bản game cũ bỏ qua EmailVerify và hiện câu đó;
  bản mới hiện hộp, xong thì tự gửi Login lại.
- Chỉ nhắc: LoginResult thành công như thường; bản cũ không thấy gì.
- Server chỉ nhận hai lệnh trên kết nối vừa đăng nhập đúng mật khẩu (`Conn::verify`); không thì trả "Hãy đăng nhập lại rồi nhập mã".
- Mở app Gmail lấy mã hay làm rớt mạng: client tự đăng nhập lại và gửi lại một lần. Mã nằm ở server theo tài khoản nên vẫn dùng được
  (`còn mã đã gửi` = 1). Server khởi động lại thì mã cũ mất, gửi mã mới.
- Đăng ký trong game khi đang bắt buộc: tài khoản tạo xong nhưng kết nối chưa được vào game; người chơi đăng nhập và nhập mã.
- Lần gửi bị từ chối (chưa hết giờ chờ, IP hay hòm đã đủ thư) không trừ lượt nào.
- Mọi dịch vụ gửi thư đang bật cùng lỗi hay hết hạn mức ngày (một bên lỗi thì thư tự chuyển sang bên kia: [recover.md](recover.md#dịch-vụ-gửi-thư)) thì người chưa xác minh không vào được khi đang Bắt buộc (log `[xác minh Gmail] không gửi được mã`):
  chuyển sang Chỉ nhắc hay đánh dấu tay tới khi gửi được.
- Chờ gửi thư tối đa 8 giây (tính cả lúc chuyển sang dịch vụ thứ hai) vì client chỉ chờ 10 giây.
- EnterGame kiểm lại: bật bắt buộc, bỏ dấu hay đổi Gmail sau lúc đăng nhập thì kết nối đó cũng không vào được (Error "Hãy đăng nhập
  lại rồi nhập mã").
- Lịch sử đăng nhập ghi kết quả `unverified` khi bị chặn.

Deploy: server và admin trước, rồi bản game mới; sau khi phần lớn người chơi đã cập nhật mới bật Bắt buộc.
Phần web (18/12) chỉ cần deploy server rồi web, không cần bản game mới.
