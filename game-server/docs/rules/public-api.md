# API công khai cho trang web

Đăng ký tài khoản, đăng nhập và xem tài khoản từ trang web (`web/`, trang `/dang-ky`, `/dang-nhap`, `/tai-khoan`).
Code ở `crates/public/` (crate `game-public`): cổng riêng (`GAME_PUBLIC_ADDR`), router riêng, không dùng chung đường
dẫn, cổng hay đăng nhập với API quản trị ([admin.md](admin.md)). Chạy trong cùng tiến trình và cùng `Shared` với cổng
game, nên luật form, câu báo, chuẩn hoá, băm mật khẩu và giới hạn đăng ký theo IP là một
([accounts.md](accounts.md), [limits.md](limits.md)). Form đăng ký trong game (Unity) giữ như cũ.

## Đường dẫn

| Method, đường dẫn | Thân | Thành công (`data`) |
|---|---|---|
| `GET /api/v1/health` | — | `{"ok": true}` |
| `GET /api/v1/account/captcha` | `?for=login&username=` (không có `for`: đăng ký) | `{required, id, length, image, for}`: ảnh mã xác nhận cho lần đăng ký hay đăng nhập sắp tới ([register-guard.md](register-guard.md#api-web)); `required` false thì không hiện ô mã; `for` là `register` hay `login` |
| `POST /api/v1/account/register` | `{username, password, confirm, fullName, birthday, email, captchaId?, captcha?}` | `{username}` (đã chuẩn hoá: chữ thường, bỏ khoảng trắng hai đầu) |
| `POST /api/v1/account/login` | `{username, password, captchaId?, captcha?}` | `{username}`, kèm `Set-Cookie` phiên. Mã xác nhận thiếu, sai, hết hạn (lúc đang bị hỏi): 400, `details.field = "captcha"` |
| `GET /api/v1/account/me` | — (cookie phiên) | xem mục "Tài khoản" |
| `POST /api/v1/account/logout` | — | `{"ok": true}`, kèm `Set-Cookie` xoá phiên; luôn thành công |
| `POST /api/v1/account/password` | `{current, password, confirm}` (cookie phiên) | `{username, kicked}`, kèm `Set-Cookie` phiên mới; xem mục "Đổi mật khẩu" |
| `GET /api/v1/account/forgot` | — | `{enabled}`: Quên mật khẩu đang bật ([recover.md](recover.md)) |
| `POST /api/v1/account/forgot` | `{username}` | `{username, resendAfter}`: đã nhận lời xin mã (`resendAfter` giây). Trả lời **như nhau** dù tên có tài khoản hay không, tài khoản có Gmail hay không, thư gửi được hay không; mã 6 số chỉ tới Gmail của tài khoản có thật |
| `POST /api/v1/account/reset` | `{username, code, password, confirm}` | `{username}`: đã đặt mật khẩu mới. Lỗi của đường dẫn này **khác nhau** giữa tài khoản đang có mã chờ và tên khác ([recover.md](recover.md#còn-hở)) |
| `POST /api/v1/account/verify/send` | — (cookie phiên) | `{email, resendAfter}`: đã gửi mã xác minh tới Gmail đang dùng; xem mục "Gmail" |
| `POST /api/v1/account/verify` | `{code}` (cookie phiên) | `{email, emailVerified}` |
| `POST /api/v1/account/email/send` | `{password, email}` (cookie phiên) | `{email, oldEmail?, resendAfter}`: đã gửi mã tới Gmail mới (`email` đã che), và tới Gmail cũ đã xác minh (`oldEmail` đã che; không có thì không cần mã đó) |
| `POST /api/v1/account/email` | `{email, code, oldCode?}` (cookie phiên) | `{email, emailVerified}`: đã đổi Gmail; `oldCode` là mã gửi tới Gmail cũ, bắt buộc khi Gmail cũ đã xác minh |
| `GET /api/v1/referral` | — (cookie phiên) | `{enabled, code, inviter, canEnter, refused, invited}`; xem [Mã giới thiệu](referral.md#trên-web) |
| `POST /api/v1/referral` | `{code}` (cookie phiên) | nhập mã giới thiệu, trả như `GET`; bị từ chối: 400, `details.field` = `code` |
| `GET /api/v1/site` | — | cài đặt trang web do quản trị đặt: `{login, register, downloads, androidUrl, iosUrl, pcUrl, macUrl, zalo, facebook, telegram, tiktok, notice}`; xem mục "Cài đặt trang web" |

`birthday` dạng `yyyy-MM-dd`. Thân là JSON (`Content-Type: application/json`), tên trường camelCase, trường lạ bị từ
chối (`deny_unknown_fields`); thiếu trường thì coi như ô đó để trống (nhận câu báo của ô đó).

### Dạng response

Mọi response (cả 404, 405, 413) bọc như API quản trị nhưng viết riêng (`src/api.rs`):

```json
{"success": true, "status": 200, "traceId": "…uuid…", "timestamp": "2026-12-04T10:00:00Z", "path": "/api/v1/account/register", "data": {"username": "tester_01"}}
{"success": false, "status": 400, "traceId": "…", "timestamp": "…", "path": "…", "error": "Chỉ nhận email Gmail (đuôi @gmail.com)!", "details": {"field": "email"}}
```

`error` là câu tiếng Việt hiện thẳng cho người chơi. Header: `X-Trace-Id`, `Cache-Control: no-store`,
`X-Content-Type-Options: nosniff`.

| Mã | Khi | `error` |
|---|---|---|
| 400 | form đăng ký sai luật | câu báo của game cho ô sai đầu tiên, `details.field` = `username` / `password` / `confirm` / `fullName` / `birthday` / `email` |
| 400 | đăng nhập thiếu tên hay mật khẩu | "Chưa nhập tài khoản và mật khẩu!" |
| 400 | JSON hỏng, trường lạ, sai kiểu | "Thân request sai: …" |
| 400 | thiếu `Content-Type: application/json` | "Thân request phải là JSON (Content-Type: application/json)" |
| 401 | sai tên hay mật khẩu | "Sai tên tài khoản hoặc mật khẩu" (như trong game, không nói tên có hay không) |
| 401 | `/me` không có cookie | "Bạn chưa đăng nhập" |
| 401 | `/me` token sai chữ ký, hết hạn, tài khoản đã xoá, mật khẩu đã đổi | "Phiên đăng nhập đã hết, hãy đăng nhập lại" (kèm cookie xoá phiên) |
| 403 | đăng nhập hay `/me` khi tài khoản đang khoá | câu khoá của game (`accounts::locked`: lý do, hạn mở); `/me` xoá cookie |
| 404 | đường dẫn không có | "Không có đường dẫn API này" |
| 405 | sai method | "Đường dẫn này không nhận method đó" |
| 409 | tên đăng nhập đã có | "Tên tài khoản đã có người dùng", `details.field` = `username` |
| 413 | thân quá 4 KB | "Thân request quá lớn (tối đa 4 KB)" |
| 429 | IP đã đăng ký đủ số lần | "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau" (câu của cổng game) |
| 429 | quá số request mỗi phút | "Gửi quá nhiều yêu cầu, hãy thử lại sau ít phút", header `Retry-After` |
| 429 | đăng nhập sai quá nhiều | "Sai mật khẩu quá nhiều lần, hãy thử lại sau ít phút", header `Retry-After` |
| 429 | đăng nhập khi IP hay tài khoản đang bị chặn dò mật khẩu ([register-guard.md](register-guard.md#chặn-dò-mật-khẩu)) | "Đăng nhập sai quá nhiều lần, hãy thử lại sau N phút.", header `Retry-After` |
| 500 | lỗi database | "Lỗi máy chủ, thử lại sau" (chi tiết chỉ ghi log) |
| 503 | `login`, `me` khi chưa đặt `GAME_PUBLIC_SESSION_SECRET` | "Đăng nhập trên web chưa được bật, hãy đăng nhập trong game" (đăng ký vẫn chạy) |

## Đăng ký

Gọi `game_server::accounts::register_from`, cùng hàm với gói Register của cổng game (`handlers/auth.rs`): giữ lượt
đăng ký của IP trước khi băm mật khẩu, kiểm form (`rules::check_register_field`, trả cả ô sai để web tô đỏ đúng ô),
băm PBKDF2 sau semaphore chung, ghi tài khoản, trả lượt khi không thành, đánh dấu `signup` ngày hôm nay
(`player_days`, [admin.md](admin.md#số-liệu-vận-hành); đăng ký trên web không tính `active`, đăng ký trong game thì có vì
kết nối đó đã vào game). Tài khoản đăng ký trên web đăng nhập trong game như tài khoản tạo trong
game (đã thử bằng client TCP). Log: `[web <ip>] đăng ký <tên>`; mật khẩu không bao giờ vào log (`RegisterReq`,
`LoginReq` không derive `Debug`).

Trang `/dang-ky` kiểm trước trên trình duyệt bằng bản TypeScript của cùng luật và câu báo (`web/src/lib/account.ts`);
đổi luật thì đổi cả ba chỗ: `crates/core/src/rules/`, `AccountRules.cs` (Unity), `account.ts`.

## Đăng nhập

Gọi `game_server::accounts::login_checked`, cùng đường với gói Login: chuẩn hoá tên (bỏ khoảng trắng, chữ thường),
băm sau semaphore chung, cùng câu báo, tài khoản đang khoá bị từ chối bằng câu khoá của game. Đăng nhập trên web
**không** đánh dấu `active` (chỉ vào game mới tính) và không đụng phiên đang chơi trong game. Log:
`[web <ip>] đăng nhập <tên>`.

Trước khi kiểm mật khẩu, theo thứ tự: giới hạn lần sai của IP trên web (`GAME_PUBLIC_LOGIN_FAILS`, mục "Giới hạn"), chặn
dò mật khẩu chung với cổng game (`register_guard::login_gate`: lần sai theo IP và theo tài khoản, đặt trên trang quản
trị, [register-guard.md](register-guard.md#chặn-dò-mật-khẩu)), rồi mã xác nhận khi đang bật. Lần sai trên web và trong
game cộng chung, nên dò một tài khoản qua cả hai đường vẫn chỉ được chừng đó lần.

### Phiên đăng nhập

- Token JWT HS256 (`src/session.rs`, viết tay như `crates/admin/src/jwt.rs`), ký bằng `GAME_PUBLIC_SESSION_SECRET`;
  claims `{iss: "tnsq-web", sub: <tên>, pw, iat, exp}`, sống 7 ngày. Khác `iss` với token quản trị (`cllt-admin`) và
  khác khoá, nên không dùng lẫn được.
- Cookie `tnsq_session=<token>; Path=/api; Max-Age=604800; HttpOnly; SameSite=Strict; Secure`. `Path=/api`: chỉ gửi
  tới API, trang Next không nhận. `HttpOnly`: script trên trang không đọc được (đã thử: `document.cookie` rỗng).
  `SameSite=Strict`: trang khác không gửi được request kèm cookie (chống CSRF; API chỉ nhận JSON nên form HTML của
  trang khác cũng không gửi được). `Secure` tắt được bằng `GAME_PUBLIC_COOKIE_SECURE=0` cho http trên máy khác
  127.0.0.1 (Chromium nhận cookie `Secure` trên `http://127.0.0.1`, Firefox, Safari chưa thử).
- **Đổi mật khẩu là token cũ hết dùng**, không cần migration: `pw` = 16 byte đầu của HMAC(khoá, `"pw:"` ‖ băm ‖ muối),
  base64. Mỗi request `/me` đọc lại tài khoản và so `pw` (so hằng thời gian) với băm hiện tại; quản trị viên đặt lại
  mật khẩu (muối mới) là mọi phiên web cũ nhận 401. `pw` không lộ gì về băm.
- **Khoá có hiệu lực ngay**: mỗi request kiểm `locked_until`, khoá thì 403 + câu khoá và xoá cookie.
- Không có danh sách phiên trên server: đăng xuất chỉ xoá cookie trên trình duyệt; ai đã chép token thì dùng được tới
  khi hết hạn, đổi mật khẩu hay đổi `GAME_PUBLIC_SESSION_SECRET` (mọi phiên hết).
- Chưa đặt `GAME_PUBLIC_SESSION_SECRET`: `login`, `me` trả 503, `logout` vẫn xoá cookie, đăng ký vẫn chạy. Khoá
  ≥ 32 ký tự (`openssl rand -hex 32`), sai thì server không chạy; câu báo, `Debug`, dòng khởi động không in khoá.

Trang web không đọc được cookie, nên giữ một cờ không bí mật `tnsq_logged_in` trong localStorage
(`web/src/lib/session.ts`): thanh trên cùng chỉ gọi `/me` khi cờ bật (khách lạ không gọi API, trang vẫn tĩnh); `/me`
trả 401, 403 thì xoá cờ.

## Tài khoản

`GET /api/v1/account/me` chỉ đọc, dùng những gì `Store` đã có (`find_account`, `character`), không thêm bảng:

```json
{"username": "tester_01", "fullName": "Nguyễn Văn An", "email": "nguyenvanan@gmail.com", "birthday": "2000-01-15",
 "emailVerified": false, "verifyOn": true, "emailChangeOn": true, "emailChangeWait": 0,
 "character": {"name": "Anh Hùng", "level": 12, "element": "Hỏa", "gender": "Nam", "xu": 1500,
               "kim": 0, "map": "Làng Thanh Khê", "online": true}}
```

- `email` trả **đầy đủ**: chỉ chủ tài khoản (có cookie) xem được, và đó là Gmail người chơi tự nhập.
- `emailVerified`: đã xác minh Gmail. `verifyOn`: xác minh đang chạy (công tắc bật và Gửi email chạy, `verify::active`).
  `emailChangeOn`: đổi Gmail được (chỉ cần Gửi email chạy). `emailChangeWait`: số giờ còn phải chờ mới đổi Gmail được, 0 là
  đổi được ngay. Xem mục "Gmail".
- `character` là `null` khi chưa tạo nhân vật (mỗi tài khoản một nhân vật). `element` Hỏa / Lôi / Thủy, `gender` theo
  `appearance[0]` (1 là Nữ), `map` là tên bản đồ trong catalog, `online` theo `presence` (đang trong game).
- **Chưa có ngày tạo tài khoản**: `Store` chưa có hàm đọc `accounts.created_at` (mục "Việc còn lại").

## Đổi mật khẩu

`POST /api/v1/account/password` với cookie phiên (chưa có, hết hạn: 401 như `/me`; khoá: 403). Kiểm theo thứ tự, lỗi
ô nào trả 400 kèm `details.field` của ô đó:

| Ô | Lỗi |
|---|---|
| `current` | trống: `Vui lòng nhập mật khẩu hiện tại!` |
| `password` | sai độ dài: câu của form đăng ký (`Mật khẩu từ 6 đến 50 ký tự!`) |
| `confirm` | khác `password`: câu của form đăng ký |
| `password` | trùng `current`: `Mật khẩu mới phải khác mật khẩu hiện tại!` |
| `current` | sai: `Mật khẩu hiện tại không đúng` (sau khi băm; tính một lần sai vào giới hạn đăng nhập sai của IP, đang bị chặn thì 429 không băm) |

Thành công: băm mật khẩu mới (muối mới, `accounts::new_password` như quản trị viên đặt lại), nên mọi phiên web cũ hết
dùng (`pw` đổi); mã [Quên mật khẩu](recover.md) đang chờ của tài khoản cũng bỏ (`Email::forget_codes`); trình duyệt đang gọi nhận cookie mới ký theo băm mới, không bị đăng xuất. Nhân vật đang trong game bị
đẩy ra với câu `Mật khẩu của tài khoản vừa được đổi, hãy đăng nhập lại` (`AccountError::PasswordChanged`, cùng câu khi
quản trị viên đặt lại); `kicked: true` chỉ khi kết nối đã rời hẳn. Kết nối đã đăng nhập nhưng chưa vào game bị chặn ở
EnterGame như khi quản trị viên đặt lại ([admin.md](admin.md)). Không ghi lịch sử đăng nhập; log server có dòng
`[web IP] đổi mật khẩu <tên>`, không có mật khẩu.

Trang web: khung "Đổi mật khẩu" trong trang Tài khoản (`web/src/components/ChangePasswordForm.tsx`).

## Gmail

Thẻ Gmail của trang Tài khoản (`web/src/components/GmailCard.tsx`), code `crates/public/src/gmail.rs`. Luật xác minh và đổi
Gmail: [verify.md](verify.md#trên-web). Mọi đường dẫn cần cookie phiên (401 / 403 như `/me`).

| Mã | Khi | `details.field` |
|---|---|---|
| 400 | Gmail mới sai luật đăng ký, trùng Gmail đang dùng, hay đã đủ số nick | `email` |
| 400 | `password` trống hay sai ở `email/send` (câu như Đổi mật khẩu; sai thì tính vào giới hạn đăng nhập sai) | `password` |
| 400 | mã trống, sai, hết hạn; mã đổi Gmail gõ với Gmail khác Gmail đã nhận mã cũng là sai | `code` |
| 400 / 429 | `POST /account/email`: mã gửi tới Gmail cũ trống, sai, hết hạn (429 khi sai quá nhiều: xin mã mới) | `oldCode` |
| 409 | `verify*` khi đã xác minh rồi, hay Gmail đang dùng đã đủ số nick đã xác minh, hay tài khoản không có Gmail | — |
| 429 | chưa hết `resendSecs` (`Retry-After`), hòm hay IP đủ thư mỗi giờ (`Retry-After`), sai mã quá nhiều, bảng mã đầy | — |
| 429 | `email*` trong 24 giờ sau lần xác minh hay đổi gần nhất; `Retry-After` = số giờ còn lại × 3600 | — |
| 502 | Mọi dịch vụ gửi thư đang bật đều không gửi được (tối đa chờ 8 giây) | — |
| 503 | `verify*` khi xác minh đang tắt; `email*` khi Gửi email đang tắt | — |

Đổi xong: phiên web giữ nguyên (token ký theo mật khẩu, không theo Gmail), Gmail mới là đã xác minh, mã cũ gửi tới hòm cũ hết
dùng, hòm cũ nhận thư báo. Log server: `[web] <tên> xác minh Gmail`, `[web IP] <tên> đổi Gmail` (không ghi Gmail).

## Quên mật khẩu

Trang `/quen-mat-khau` của web gọi ba đường dẫn trên; luật, cấu hình trên trang quản trị, câu báo và mã HTTP của từng lỗi:
[recover.md](recover.md). `details.field` là `username`, `code`, `password` hay `confirm` khi lỗi thuộc một ô. Đặt lại
xong thì phiên đăng nhập web cũ của tài khoản hết dùng (token so `pw`).

`POST /account/forgot` **không cho biết tên có tài khoản hay không**: cùng mã 200, cùng thân `{username, resendAfter}`
(tên đã chuẩn hoá, 60) cho tên không có, tài khoản không có Gmail, tài khoản đang phải chờ gửi lại hay đã hết lượt trong
ngày, thư gửi lỗi, và lần gửi được. Tìm tài khoản và gửi thư chạy sau khi đã trả lời (task riêng), nên thời gian trả lời
cũng như nhau. Chỉ ba lỗi, đều không phụ thuộc tài khoản: 503 đang tắt, 400 chưa nhập tên (`details.field` =
`username`), 429 IP đã xin 5 lần trong giờ ("Địa chỉ này đã xin mã quá nhiều lần, hãy thử lại sau N phút", header
`Retry-After`; tên nào cũng tính, loopback không tính; bảng đếm theo IP đầy mà IP này chưa có dòng thì cũng 429, không
gửi thư mà không đếm). Trang web vì vậy báo "Nếu tài khoản … có Gmail đã đăng ký, mã đã được gửi tới Gmail đó" và tự
đếm 60 giây trước khi cho bấm gửi lại.

Điều đó chỉ đúng cho `POST /account/forgot`. `POST /account/reset` **vẫn trả lời khác nhau**: tài khoản đang có mã chờ
thì gõ sai nhận `TooManyWrong` (lần thứ năm), `DayLimit` (đủ 20 lần trong ngày) hay `CodeExpired` (mã quá 15 phút); tên
không có tài khoản, không có Gmail hay chưa xin mã thì luôn `CodeWrong`. Xin mã rồi gõ sai năm lần vì vậy vẫn cho biết
tên đó có tài khoản và có Gmail. Hai trần theo ngày (10 lần xin mã, 20 lần gõ sai) lại đếm theo tài khoản: ai cũng dùng
hết được lượt đặt lại trong ngày của tài khoản người khác. Cả hai chưa đóng, chi tiết ở
[recover.md](recover.md#còn-hở).

## Cài đặt trang web

`GET /api/v1/site` trả mục cấu hình `site` đang chạy ([site.md](site.md)): `login`, `register`, `downloads` (bật tắt Đăng
nhập, Đăng ký, mục tải game), link tải bốn nền tảng (trống: nút ghi "Sắp ra mắt"), `zalo`, `facebook`, `telegram`, `tiktok`
(`{show, url}`; link trống: web ghi "Sắp ra mắt"), `notice` (hộp thông báo `{title, text, url}` hay `null`), `countdowns` (mốc đếm ngược đang bật `[{title, at}]`, `at` giây Unix, tăng dần). Không cần đăng nhập, không tính vào giới hạn request. Đây là đường dẫn
duy nhất cho cache: `Cache-Control: public, max-age=30`; trang web (Next) đọc ở phía server và giữ bản đọc được 30 giây.

Quản trị tắt `login` hay `register` thì `POST /account/login`, `POST /account/register` trả **403** với câu `Đăng nhập trên
web đang tạm đóng` / `Đăng ký trên web đang tạm đóng` (kiểm trước mọi việc khác, không tính lượt đăng ký hay lần đăng nhập
sai). Phiên đã đăng nhập, Quên mật khẩu và cổng game không đổi.

## Giới hạn

| Giới hạn | Mức | Biến |
|---|---|---|
| Lần đăng ký thành công mỗi IP | chung một bộ đếm với cổng game: đăng ký trên web và trong game cùng tính | `GAME_REGISTERS_PER_IP`, `GAME_REGISTER_WINDOW_SECS` ([limits.md](limits.md)) |
| Request mỗi IP | 10 mỗi phút (thùng token, hồi đều), chỉ tính `POST` tới `register`, `login`, `password`, `forgot`, `reset`, `verify/send`, `verify`, `email/send`, `email`; `me`, `logout`, `health`, `GET forgot` không tính (`/me` gọi mỗi lần mở trang, nhiều người sau một NAT) | `GAME_PUBLIC_REQUESTS_PER_MIN`, 0 tắt |
| Đăng nhập sai mỗi IP | 10 lần trong 15 phút (khoảng trượt), quá thì 429 tới khi lần sai cũ nhất ra khỏi khoảng; không băm mật khẩu khi đang chặn | `GAME_PUBLIC_LOGIN_FAILS`, 0 tắt |
| Chặn dò mật khẩu (chung với cổng game) | 30 lần sai mỗi IP, 10 lần sai mỗi tài khoản trong 15 phút; quá thì 429, không băm mật khẩu (web không có vé hay mã ghi nhớ máy để qua) | trang quản trị › Chống lập nick ([register-guard.md](register-guard.md#chặn-dò-mật-khẩu)) |
| Xin mã Quên mật khẩu mỗi IP | 5 lần mỗi giờ, tên nào cũng tính; quá thì 429. Bảng đếm (10.000 IP) đầy thì IP chưa có dòng cũng 429 | `recover::SENDS_PER_IP_HOUR` ([recover.md](recover.md#xin-mã)) |
| Thân request | 4 KB | — |

Loopback (127.0.0.0/8, ::1) không tính vào giới hạn theo IP trừ khi `GAME_LIMIT_LOOPBACK=1`, như cổng game. Bảng IP
của hai giới hạn mới tối đa 10.000 mục, đầy thì dọn mục cũ.

### IP thật

Mặc định IP là địa chỉ của kết nối. `GAME_PUBLIC_TRUST_PROXY=1` thì lấy địa chỉ **cuối cùng** trong
`X-Forwarded-For` (địa chỉ proxy gần nhất ghi; các địa chỉ trước do người gọi tự thêm được), `::ffff:a.b.c.d` tính như
IPv4, đọc không được thì dùng IP kết nối. Chỉ bật khi cổng chỉ mở cho proxy: compose mở cổng ra
`PUBLIC_BIND_IP` = `127.0.0.1`, chỉ Caddy trên cùng máy gọi được.

Caddy (`reverse_proxy`) không có `trusted_proxies` thì **bỏ** `X-Forwarded-For` người gọi gửi và ghi IP kết nối của
người gọi (tài liệu `reverse_proxy` › Defaults: "By default, Caddy … ignores incoming X-Forwarded-* headers from
untrusted clients"). Đã thử với `caddy:2` (v2.11.9) trên máy: gửi `X-Forwarded-For: 1.2.3.4` qua Caddy, phía sau nhận
`127.0.0.1`. Nên giả IP qua header không được.

## Cổng và triển khai

| | Cổng trong container | Cổng ra máy (`PUBLIC_BIND_IP`, mặc định 127.0.0.1) | Caddy |
|---|---|---|---|
| production | 7781 | 7781 | `thapnhisuquan.com/api/*` → `127.0.0.1:7781`, còn lại → web 3000 |
| development | 7781 | 17781 | `dev.thapnhisuquan.com/api/*` → `127.0.0.1:17781`, còn lại → web 13000 |

- `deploy-vps.sh` đặt `GAME_PUBLIC_PORT` + `PUBLIC_BIND_IP=127.0.0.1` cho mỗi môi trường và sinh
  `GAME_PUBLIC_SESSION_SECRET` trên máy chủ khi `.env` chưa có (như `GAME_ADMIN_JWT_SECRET`); khoá không đi qua CI hay
  git.
- Caddy chỉ cập nhật ở lần deploy production: `dev.thapnhisuquan.com/api/*` chỉ chạy sau lần chạy production kế tiếp.
- Web (Next) chỉ gọi server qua code ở một chỗ: `GET /api/v1/site` từ phía server của Next tới `PUBLIC_API_UPSTREAM`
  (mục "Cài đặt trang web"). Mọi việc khác trình duyệt gọi `/api/...` cùng tên miền. Trên máy chủ Caddy chuyển thẳng tới
  server; khi chạy `npm run dev`, `next.config.ts` chuyển `/api/:path*` tới `PUBLIC_API_UPSTREAM` (mặc định
  `http://127.0.0.1:7781` khi dev; build production chỉ chuyển khi đặt biến, compose đặt `http://game-server:7781`).

## Biến môi trường

| Biến | Mặc định | |
|---|---|---|
| `GAME_PUBLIC_ADDR` | trống: không mở cổng | `ip:cổng`; ngoài loopback chỉ khi `GAME_BIND_ANY=1` (Docker: `0.0.0.0:7781`) |
| `GAME_PUBLIC_TRUST_PROXY` | `0` (compose `1`) | `1`: IP từ `X-Forwarded-For` (mục "IP thật") |
| `GAME_PUBLIC_REQUESTS_PER_MIN` | `10` | request `register`, `login` mỗi phút mỗi IP, 0 tắt |
| `GAME_PUBLIC_SESSION_SECRET` | trống: đăng nhập web tắt (503) | khoá ký phiên, ≥ 32 ký tự |
| `GAME_PUBLIC_COOKIE_SECURE` | `1` | `0` bỏ `Secure` (chỉ khi thử bằng http) |
| `GAME_PUBLIC_LOGIN_FAILS` | `10` | lần đăng nhập sai mỗi IP trong 15 phút, 0 tắt |
| `GAME_PUBLIC_PORT`, `PUBLIC_BIND_IP` | `7781`, `127.0.0.1` | chỉ compose dùng (cổng mở ra máy) |
| `PUBLIC_API_UPSTREAM` | dev `http://127.0.0.1:7781` | của web: `next.config.ts` chuyển `/api/*` (dev), và server của Next đọc `GET /site` lúc chạy (`web/src/lib/siteServer.ts`) |

Dòng khởi động: `API công khai: http://127.0.0.1:7781/api/v1 (10 request/phút mỗi IP; IP của kết nối; đăng nhập web
bật (cookie Secure; 10 lần sai/15 phút mỗi IP))`.

## Test

- `crates/public/src/tests.rs`: biến môi trường, khoá không bị in, `X-Forwarded-For`, thùng request, đếm lần sai,
  token (hết hạn, khoá khác, sửa token, đổi mật khẩu), cookie.
- `tests/public_http.rs` (server thật qua HTTP, bộ nhớ và PostgreSQL với `TEST_DATABASE_URL`): đăng ký đúng, từng ô sai,
  tên trùng, trường lạ, JSON hỏng, 404/405/413; bộ đếm đăng ký chung với cổng game (đăng ký trên web rồi đăng nhập
  trong game qua TCP); `X-Forwarded-For` chỉ tính khi tin proxy; request mỗi phút; đăng nhập sai, đúng, khoá; cờ
  cookie; `/me` không cookie, cookie sai, hết hạn; đổi mật khẩu làm token cũ hết dùng; đăng ký → đăng nhập → `/me` →
  đăng xuất; tắt khi chưa có khoá; chặn đăng nhập sai theo IP; chặn dò mật khẩu theo tài khoản từ nhiều IP (mật khẩu đúng cũng 429, tài khoản khác không bị); đổi mật khẩu trên web (từng ô sai, sai mật khẩu hiện
  tại tính vào lần sai của IP, cookie mới dùng được, cookie cũ hết, mật khẩu cũ không đăng nhập được, nhân vật đang
  trong game bị đẩy ra, mã Quên mật khẩu đang chờ hết dùng).
- `tests/site_http.rs`: `GET /site` mặc định và header cache; quản trị sửa mục `site` thì lần gọi sau thấy ngay; link không
  phải https và thông báo trống bị từ chối; tắt đăng ký, đăng nhập thì API trả 403, đăng ký trong game và phiên đã có vẫn chạy.
- `tests/recover_http.rs`: Quên mật khẩu qua HTTP thật với thư giả (không gọi Resend): tắt khi chưa cấu hình, gửi mã,
  trả lời như nhau cho tên không có, tài khoản không có Gmail và tài khoản gửi được, xin lại quá sớm không gửi thư mới,
  ô sai, mã sai, đặt lại rồi đăng nhập bằng mật khẩu mới, mã chỉ dùng một lần, mỗi IP 5 lần xin mỗi giờ, sai mã đủ số lần
  của ngày thì khoá tới hôm sau, giới hạn request chỉ tính `POST`.

## Việc còn lại

- **Captcha cho đăng ký và đăng nhập** (Cloudflare Turnstile): tạo widget trên Cloudflare (Turnstile › Add site, tên
  miền `thapnhisuquan.com`, `dev.thapnhisuquan.com`, `localhost`), lấy site key (biến `NEXT_PUBLIC_TURNSTILE_SITE_KEY`
  của web, nhúng lúc build) và secret key (secret của repo, `deploy-vps.sh` ghi vào `.env` thành
  `GAME_PUBLIC_TURNSTILE_SECRET`); server gọi `siteverify` trước khi băm mật khẩu, thiếu khoá thì bỏ qua như bây giờ.
- **Xem lại giới hạn** khi có số liệu thật: 10 request/phút, 10 lần sai/15 phút, 3 đăng ký/giờ mỗi IP có quá chặt với
  nhiều người sau một NAT (quán net, 4G) không. Chặn đoán mật khẩu theo tên tài khoản đã có
  ([register-guard.md](register-guard.md#chặn-dò-mật-khẩu)).
- **Ngày tạo tài khoản** trong `/me`: thêm hàm `Store` đọc `accounts.created_at` (cột đã có, không cần migration).
- Đăng xuất mọi thiết bị: cần danh sách phiên hay số phiên bản trong tài khoản (migration).
