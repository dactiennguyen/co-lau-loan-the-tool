# Chống lập nick hàng loạt

[project đặt 22/12/2026] Game gốc không có. Làm sau đợt bot lập 154 nick ngày 22/12 bằng cách gửi gói Register thẳng qua
TCP (không qua app), mỗi IP đúng 3 nick để lọt giới hạn cũ `GAME_REGISTERS_PER_IP`. Mã: `core::register_guard` (luật, dải
IP, vẽ ảnh, `FailWindow` đếm lần sai), `game_server::register_guard` (mã đang chờ, đếm, kiểm), migration
`0087_register_guard.sql`. Cùng bảng luật còn có mã xác nhận khi đăng nhập và chặn dò mật khẩu (hai mục cuối).

## Luật

Đặt trên trang quản trị Hệ thống › Bảo vệ tài khoản, tab Đăng ký và tab Đăng nhập (quyền `accounts`), lưu ở bảng `register_guard_settings`. Chưa lưu lần
nào thì dùng mặc định: **tắt hết** (captcha tắt, không giới hạn nào đếm trong database). Giới hạn cũ
`GAME_REGISTERS_PER_IP` (3 nick một IP mỗi giờ, trong bộ nhớ) vẫn chạy như trước.

| Ô | Mặc định | Ngưỡng | Nghĩa |
|---|---|---|---|
| `captchaGame` | tắt | | Hỏi mã khi đăng ký trong game. Bản game chưa có ô mã thì không đăng ký được khi bật ("Cần nhập mã xác nhận để đăng ký. Bản game cũ chưa có ô mã: cập nhật bản mới.") |
| `captchaWeb` | tắt | | Hỏi mã khi đăng ký trên web (/dang-ky) |
| `captchaWhen` | `always` | `always` / `suspicious` | Luôn hỏi, hay chỉ khi dải IP đã lập từ `suspiciousAfter` nick trong giờ qua |
| `suspiciousAfter` | 1 | 1–50 | |
| `captchaLength` | 5 | 4–8 | Số ký tự của mã |
| `captchaSecs` | 120 | 30–600 | Mã dùng được trong chừng này giây |
| `perIpHour` | 0 | 0–100 | Nick mới mỗi IP mỗi giờ; 0 không giới hạn |
| `perSubnetHour` | 0 | 0–500 | Nick mới mỗi dải IP mỗi giờ; 0 không giới hạn |
| `totalHour` | 0 | 0–10.000 | Nick mới cả server mỗi giờ; 0 không giới hạn |

- Dải IP: IPv4 /24 (`14.251.3.*`), IPv6 /48. Nhà mạng cấp IP động trong cùng dải nên đổi IP vẫn cùng dải.
- Đếm trong bảng `signup_log` (mỗi lần lập nick thành công, cả game lẫn web, giữ 7 ngày), nên server khởi động lại không
  mất số đếm. Lỗi form, trùng tên không tính.
- Giới hạn cũ `GAME_REGISTERS_PER_IP` (bộ nhớ, docs/rules/limits.md) vẫn chạy song song để chặn nhiều Register cùng lúc.
- IP loopback không tính (như các giới hạn khác), trừ khi `GAME_LIMIT_LOOPBACK=1`.
- Lưu luật có hiệu lực ngay với lần đăng ký sau. Bật captcha trong game: kết nối mới nhận RegisterGuard sau Welcome; kết nối mở từ trước thì đăng ký lần đầu bị báo "Cần nhập mã…", server gửi kèm RegisterGuard nên bản game mới hiện ô mã ngay.

## Mã xác nhận

- Ký tự: chữ in hoa và số, bỏ `0 O 1 I L`. Đáp án không phân biệt hoa thường, bỏ khoảng trắng.
- Ảnh PNG cao 60, rộng `28 + 28 × số ký tự` (5 ký tự: 168 × 60), vẽ bằng code (không thư viện ảnh): mỗi chữ là lưới 5 × 7
  nối nét tròn, xoay, nghiêng, to nhỏ, lệch dòng khác nhau; cả ảnh uốn sóng; chấm nhiễu và hai đường cong cắt qua chữ.
- Mỗi mã dùng một lần (đúng hay sai đều bỏ), chỉ dùng được từ IP đã xin, hết hạn sau `captchaSecs`. Mã chỉ ở bộ nhớ.
- Một IP (IPv6: một /64) xin tối đa 300 ảnh mỗi giờ (`IMAGES_PER_IP_HOUR`; rộng vì nhà mạng di động cho nhiều máy chung IP).
  Hết ảnh thì báo "Đổi mã quá nhiều lần…" trước khi hỏi database; đăng ký không có mã lúc đó cũng nhận câu này.
- Ảnh riêng của kết nối [project đặt 23/12]: mỗi kết nối game còn được 5 ảnh (`FREE_IMAGES_PER_CONN`, đăng ký lẫn đăng
  nhập) khi IP đã hết ảnh, không tính vào số ảnh của IP. Một máy xin ảnh dồn dập vì vậy không làm người khác chung IP
  (4G, quán net) hết đường lấy mã; người đó mở kết nối mới là lại có 5 ảnh. IP còn ảnh thì tính vào IP như thường. Web
  không có kết nối riêng từng người nên chỉ có số ảnh theo IP (như giới hạn request và lần sai mật khẩu của web).
- Quá 20 000 mã đang chờ: dọn mã hết hạn, vẫn đầy thì bỏ mã sắp hết hạn nhất (không chặn mọi người).
- Đếm "mỗi IP": IPv4 nguyên địa chỉ, IPv6 cả /64 (`ip_key`). Tắt hết (mặc định) thì không đếm, không truy vấn thêm khi
  đăng ký; chỉ ghi một dòng `signup_log` khi lập nick thành công. Chỉ đếm khi có giới hạn bật hay captcha kiểu `Chỉ khi nghi`.

## Giao thức

Không tăng số giao thức. Gói thêm, client cũ bỏ qua.

| Hướng | Opcode | Gói | Bố cục |
|---|---|---|---|
| s2c | 320 | RegisterGuard | `u8 bật` (luôn 1): ngay sau Welcome, chỉ khi captcha trong game đang bật. Không nhận gói này thì coi như tắt |
| c2s | 320 | Captcha | rỗng: xin ảnh mã. Chỉ gửi sau RegisterGuard; dùng được trước khi đăng nhập |
| s2c | 321 | Captcha | `u32 mã` (0: lúc này không cần nhập), `u8 số ký tự, u32 n, n byte PNG` |
| c2s | 2 | Register | 6 `str` như cũ, thêm `u32 mã, str đáp án` ở cuối khi có ô mã |

- Register lỗi trên kết nối đã xin ảnh: server gửi Captcha mới (hay mã 0) ngay trước RegisterResult.
- Câu báo trong RegisterResult: "Nhập mã xác nhận trong ảnh.", "Mã xác nhận không đúng.", "Mã xác nhận đã hết hạn, đã đổi mã
  mới.", "Cần nhập mã xác nhận để đăng ký. Bản game cũ chưa có ô mã: cập nhật bản mới." (kết nối chưa xin ảnh; server gửi RegisterGuard ngay trước RegisterResult), "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử
  lại sau", "Máy chủ đang nhận quá nhiều tài khoản mới, hãy thử lại sau ít phút".

## API web

- `GET /api/v1/account/captcha` → `{required, id, length, image}` (`image` là `data:image/png;base64,…`). `required` false:
  không hiện ô mã. Mỗi lần gọi là một mã mới. Quá 300 ảnh mỗi giờ: 429.
- `POST /api/v1/account/register` thêm `captchaId`, `captcha`. Mã thiếu, sai, hết hạn: 400, `details.field = "captcha"`.
  Giới hạn IP, dải IP, cả server: 429.

## Chặn dò mật khẩu

[project đặt 23/12/2026] Game gốc không có. **Luôn chạy**, không phụ thuộc công tắc captcha nào, cho cả gói Login của
cổng game lẫn `POST /api/v1/account/login` của web (chung một bộ đếm). Trước đó cổng game chỉ đếm 5 lần sai trên một kết
nối (`MAX_LOGIN_FAILS`, nối lại là đếm lại từ 0), nên dò mật khẩu bằng cách mở kết nối mới không bị chặn.

| Ô | Mặc định | Ngưỡng | Nghĩa |
|---|---|---|---|
| `loginIpFails` | 30 | 0–1000 | Lần sai tên hay mật khẩu của một IP trong `loginLockMinutes`; đủ thì IP đó bị từ chối đăng nhập (trừ lần kèm vé và lần bằng mã ghi nhớ máy đúng, xem dưới). 0: không giới hạn theo IP |
| `loginAccountFails` | 10 | 0–1000 | Lần sai mật khẩu của một tài khoản (mọi IP cộng lại) trong `loginLockMinutes`; đủ thì tài khoản đó bị từ chối đăng nhập. 0: không giới hạn theo tài khoản |
| `loginLockMinutes` | 15 | 1–1440 | Khoảng đếm (trượt) của hai giới hạn trên, phút |

Ba ô nằm trong cùng bảng luật (`GuardRules`), sửa ở thẻ "Chặn dò mật khẩu" của tab Đăng nhập (Hệ thống › Bảo vệ tài khoản). Dòng luật lưu từ
trước khi có ba ô này đọc ra số mặc định, nên giới hạn chạy ngay sau khi lên server mới.

- Đếm: mỗi lần sai tên hay mật khẩu (`LoginError::Wrong`, `NoAccount`), game lẫn web, trong bộ nhớ (`FailWindow`), theo
  IP (`ip_key`: IPv4 nguyên địa chỉ, IPv6 cả /64) và theo tài khoản (tên đã chuẩn hoá). Tên **không có tài khoản** chỉ
  tính cho IP, nên gõ tên bịa không làm đầy bảng tài khoản. Bảng giữ tối đa 100 000 khoá, đầy thì dọn khoá hết lần sai
  trong khoảng (vẫn đầy thì không ghi khoá mới). Server khởi động lại thì đếm lại từ 0.
- Kiểm (`register_guard::login_gate`) trước mọi việc khác của lần đăng nhập: trước mã xác nhận (mã gửi kèm chưa bị dùng),
  trước khi băm mật khẩu (không tốn lượt băm). Bị chặn thì trả "Đăng nhập sai quá nhiều lần, hãy thử lại sau N phút."
  (`GuardError::LoginLocked`; N là phút tới khi lần sai cũ nhất còn tính ra khỏi khoảng), cả khi mật khẩu gõ lần này
  đúng. Lần bị từ chối **không** tính thêm lần sai. Câu như nhau cho chặn theo IP và theo tài khoản.
- Giữ chỗ (`register_guard::login_hold`, ngay sau `login_gate`, trước khi băm): lần sai chỉ được ghi sau khi băm xong,
  nên nếu chỉ đọc số đã ghi thì các gói Login gửi **cùng lúc** (nhiều kết nối, nhiều IP) đều lọt qua. Mỗi lần đang kiểm
  mật khẩu của một tài khoản giữ một chỗ và tính như một lần sai tới khi có kết quả: số lần sai còn tính cộng số lần
  đang kiểm đủ `loginAccountFails` thì gói tới sau bị từ chối với N = 1 phút. Lần qua được nhờ vé thì mỗi lúc chỉ một
  lần kiểm. Giới hạn theo IP không giữ chỗ (một IP có tối đa `GAME_CONNS_PER_IP` kết nối, vượt vài lần; giữ chỗ theo
  IP sẽ chặn nhầm nhiều người chung IP đăng nhập cùng lúc).
- Tên không thể là tài khoản (dài hơn `USERNAME_MAX`, có ký tự điều khiển như byte 0; `rules::impossible_username`):
  trả lời như sai tên và được đếm, không hỏi database (PostgreSQL từ chối byte 0, câu truy vấn lỗi sẽ thành "lỗi máy
  chủ" không ai đếm). Gói LoginToken cũng vậy: như mã sai.
- IP bị chặn: lần đăng nhập bằng mật khẩu từ IP đó bị từ chối, tài khoản nào cũng vậy. Tài khoản bị chặn: bị từ chối từ
  mọi IP. Cả hai cùng chặn thì N là số phút của cái lâu hơn.
- **Hai ngoại lệ**, cho cả chặn theo IP lẫn theo tài khoản, vì nhiều người chơi chung một IP của nhà mạng di động (một
  người gửi sai dồn dập không được đẩy cả những người đang chơi ra) và vì biết tên tài khoản không đủ để đẩy chủ nó ra:
  - Gói Login kèm **vé đăng nhập còn hạn của chính tài khoản đó** (mục Vé đăng nhập): vẫn được kiểm mật khẩu. Vé của
    tài khoản khác, vé sai, vé hết hạn: như không có vé. Lần kèm vé vẫn kiểm mật khẩu như thường; qua được nhờ vé mà
    **sai mật khẩu** thì lần sai được tính và vé bị bỏ (người cầm vé cũ sau khi mật khẩu bị đổi không dò tiếp được).
  - Gói LoginToken kèm **mã ghi nhớ máy đúng** ([remember.md](remember.md)): vào được (mã xác nhận vẫn hỏi như Login, mục
    Mã xác nhận khi đăng nhập). Server tra mã trước chặn dò mật khẩu; mã không
    dùng được mà IP đang bị chặn thì từ chối với câu "sai quá nhiều lần", **không** tính thêm lần sai nào; IP chưa bị
    chặn thì tính như một lần sai tên (cho IP và ngưỡng hỏi mã, không cho tài khoản).
  - Web không có vé, không có mã ghi nhớ: IP hay tài khoản bị chặn là bị từ chối.
- Đăng nhập đúng **không** xoá số đếm: lần sai tự hết hạn theo khoảng (xoá theo IP sẽ cho kẻ dò tự xoá bằng tài khoản
  của mình).
- Loopback không đếm, không bị chặn (như các giới hạn khác), trừ khi `GAME_LIMIT_LOOPBACK=1`.
- Cổng game: lần bị từ chối tính vào 5 lần sai của kết nối (`MAX_LOGIN_FAILS`, đủ thì ngắt). Lịch sử đăng nhập ghi kết
  quả `too_many_fails` ("Sai quá nhiều lần, tạm chặn"). Web: 429 kèm `Retry-After`.
- Giới hạn cũ của web (`GAME_PUBLIC_LOGIN_FAILS`, 10 lần sai mỗi IP trong 15 phút, tính cả lần gõ sai mật khẩu hiện tại
  khi đổi mật khẩu, đổi Gmail: docs/rules/public-api.md#giới-hạn) vẫn chạy song song và kiểm trước.
- Người chơi sau một IP chung (4G, quán net) chia nhau `loginIpFails` cho các lần **gõ mật khẩu** (màn Đăng nhập, web);
  người đang chơi tự nối lại bằng vé hay mã ghi nhớ máy thì không bị ảnh hưởng. Mặc định 30 (giới hạn theo tài khoản
  vẫn 10): thấy nhiều người bị chặn oan lúc gõ mật khẩu thì nâng số này.

## Mã xác nhận khi đăng nhập

[project đặt 23/12/2026] Cùng ảnh mã, cùng bảng luật, hai công tắc riêng. Mặc định **tắt**: tắt thì gói Login như cũ,
bản game cũ và mới đều đăng nhập như trước; gói thêm duy nhất là LoginTicket (bản cũ bỏ qua) khi có giới hạn lần sai theo
tài khoản hay theo IP (mục Chặn dò mật khẩu).

| Ô | Mặc định | Ngưỡng | Nghĩa |
|---|---|---|---|
| `captchaLoginGame` | tắt | | Hỏi mã khi đăng nhập trong game. Bản game chưa có ô mã thì không đăng nhập được lúc bị hỏi ("Cần nhập mã xác nhận để đăng nhập. Bản game cũ chưa có ô mã: hãy cập nhật bản mới.") |
| `captchaLoginWeb` | tắt | | Hỏi mã khi đăng nhập trên web (/dang-nhap) |
| `loginWhen` | `afterFails` | `always` / `afterFails` | Luôn hỏi (mọi lần bấm Đăng nhập, cả bằng mã ghi nhớ máy; trong game trừ lần tự nối lại kèm vé), hay chỉ khi tài khoản đó đã bị đăng nhập sai từ cùng IP từ `loginFailsAfter` lần trong giờ qua (hay cả IP đã sai gấp 10 số đó) |
| `loginFailsAfter` | 3 | 1–50 | |

- Đếm lần sai: mỗi lần sai tên hay mật khẩu (game lẫn web), theo **từng tài khoản trên từng IP** (`ip_key`, tên đã chuẩn
  hoá), trong bộ nhớ, giữ một giờ. Vài người gõ nhầm sau cùng một IP (4G, quán net) vì vậy không kéo nhau vào diện bị
  hỏi mã. Thêm một ngưỡng cho cả IP: IP sai đủ `loginFailsAfter × 10` lần trong giờ (`LOGIN_IP_FAILS_FACTOR`; dò nhiều
  tài khoản, mỗi cái vài lần) thì mọi lần đăng nhập từ IP đó bị hỏi. Server khởi động lại thì đếm lại từ 0. Đăng nhập
  đúng không xoá số đếm. Loopback không đếm.
- Xin ảnh lúc chưa biết tài khoản (gói Captcha `u8 1` lúc mở màn Đăng nhập, web chưa gõ tên): chỉ xét ngưỡng cả IP. Tài
  khoản đang bị hỏi thì ảnh tới ngay trước LoginResult của lần Login bị chặn (game), hay ở lần xin kèm `username` (web).
- Mã kiểm trước mật khẩu: thiếu hay sai mã thì không kiểm mật khẩu, không tính là lần sai mật khẩu (lịch sử đăng nhập ghi
  kết quả `captcha`), không tính vào 5 lần sai của kết nối. Một kết nối bị chặn vì mã 20 lần (`MAX_CAPTCHA_FAILS`) thì
  server báo "Đăng nhập thiếu hay sai mã xác nhận quá nhiều lần, hãy thử lại sau." rồi đóng kết nối; nối lại là đếm lại.
- Ảnh mã và hạn: như đăng ký (mục Mã xác nhận). Số ảnh đếm **riêng** với đăng ký: 1000 ảnh mỗi IP mỗi giờ cho đăng nhập
  (`LOGIN_IMAGES_PER_IP_HOUR`), nên xin ảnh đăng nhập không làm hết ảnh đăng ký và ngược lại.
- Một kết nối gửi quá 60 gói Captcha (`MAX_CAPTCHA_REQUESTS`, đăng ký lẫn đăng nhập) thì server báo "Đổi mã quá nhiều
  lần…" rồi đóng kết nối.

### Vé đăng nhập (chỉ trong game)

Tự nối lại (rớt mạng, app xuống nền) đăng nhập lại không có người gõ mã, nên mỗi lần mật khẩu đúng (hay đăng ký xong)
(hay đăng nhập bằng mã ghi nhớ máy được) server cấp một **vé**: 16 byte ngẫu nhiên của hệ điều hành (`TICKET_BYTES`, như mã ghi nhớ máy; không phải bộ sinh số
của game) viết thành 32 ký tự hex, gửi trong gói LoginTicket ngay trước LoginResult / RegisterResult. Server so vé trong
thời gian không đổi (`subtle`). Lần Login sau của cùng tài khoản kèm vé còn hạn thì không hỏi mã, và vẫn được kiểm mật
khẩu khi tài khoản hay IP đang bị chặn vì sai quá nhiều lần (mục Chặn dò mật khẩu). Cấp vé khi `captchaLoginGame` bật,
`loginAccountFails` > 0 hay `loginIpFails` > 0 (`GuardRules::login_tickets_on`; mặc định có cấp); cả ba tắt thì không có
gói LoginTicket.

- Còn online thì vé còn sống: mỗi Ping của kết nối đã đăng nhập gia hạn vé thêm 24 giờ, nên người treo máy nhiều ngày
  rớt mạng vẫn tự nối lại được; 24 giờ tính từ lúc rời game.
- Bật captcha đăng nhập lúc có người đang chơi mà không có vé (đăng nhập lúc `captchaLoginGame`, `loginAccountFails`
  và `loginIpFails` đều đang tắt): Ping kế tiếp của kết nối đó ghi cho tài khoản **một lần đăng nhập lại không cần mã** (hạn
  24 giờ, dùng một lần, mật khẩu vẫn phải đúng); lần đó cấp vé như thường. Bản game cũ đang online cũng được đúng một lần
  này. Lần này chỉ miễn mã, không miễn chặn dò mật khẩu.
- Mỗi tài khoản một vé. Login kèm đúng vé còn hạn thì **giữ nguyên vé**, chỉ gia hạn thêm 24 giờ (gói LoginTicket có thể
  không tới client lúc mạng chập chờn; đổi vé lúc đó là client cầm vé chết). Login không kèm vé (gõ mã, máy khác) thì vé
  mới thay vé cũ, vé máy kia hết dùng được. Hạn 24 giờ (`LOGIN_TICKET_SECS`) từ lần dùng gần nhất. Vé chỉ ở bộ nhớ:
  server khởi động lại thì mọi người gõ mã một lần ở lần đăng nhập sau.
- Vé không thay mật khẩu: vẫn kiểm mật khẩu như thường. Vé sai hay hết hạn: coi như không có vé. Vé vừa giúp qua chặn
  dò mật khẩu (theo IP hay theo tài khoản) mà mật khẩu lần đó sai: bỏ vé.
- **Đổi mật khẩu là bỏ vé** (`register_guard::password_changed`: đổi trong game, đổi trên web, đặt lại bằng mã Quên mật
  khẩu, quản trị viên đặt lại). Vé là bằng chứng của một lần gõ đúng mật khẩu cũ; để lại thì người biết mật khẩu cũ vẫn
  qua được mã xác nhận và chặn dò mật khẩu, và Ping của chủ tài khoản còn gia hạn vé đó mãi. Phiên đang chơi của chủ tài
  khoản tự nối lại bằng mã ghi nhớ máy (giao thức 19, không cần vé); bản 17, 18 nối lại bằng mật khẩu mới, khi captcha
  đăng nhập đang bật thì nhờ "một lần đăng nhập lại không cần mã" mà Ping kế tiếp ghi.
- Bản game trước 23/12 không giữ vé (bỏ qua gói LoginTicket): tài khoản đang bị dò, hay IP đang bị chặn, thì bản đó
  không tự nối lại được tới khi hết chặn.
- Client giữ vé trong bộ nhớ của lần chạy app (không ghi ra máy), theo tên tài khoản, và chỉ gửi vé khi **tự nối lại**,
  khi đăng nhập lại sau hộp xác minh Gmail, và ở lần đăng nhập đầu ngay sau khi đăng ký [chủ game chọn 24/12/2026].
  Người chơi bấm Đăng nhập (mở app lại, đăng xuất rồi vào lại) thì nhập mã như thường, kể cả bằng mã ghi nhớ máy.
- **Gói LoginToken** (đăng nhập bằng mã ghi nhớ máy, [remember.md](remember.md)) cũng bị hỏi mã như Login [chủ game
  chọn 24/12/2026; trước đó mã ghi nhớ đúng là vào thẳng]: cùng hai ô thêm, kiểm mã trước mã ghi nhớ (bị chặn vì mã thì
  mã ghi nhớ không bị tiêu, không tính là lần sai). Kèm vé còn hạn thì không hỏi mã. Vào được (hay bị giữ lại vì chưa xác
  minh Gmail) thì server gửi LoginTicket như sau một lần mật khẩu đúng, cho lần tự nối lại sau; nhờ vậy Ping của phiên
  đó giữ vé chứ không ghi "một lần đăng nhập lại không cần mã" ở gạch đầu dòng trên (lần miễn mã đó chỉ theo tên tài
  khoản, kết nối nào cũng dùng được, nên chỉ dành cho phiên thật sự đăng nhập từ lúc chưa cấp vé). Mã ghi nhớ không dùng
  được tính là một lần đăng nhập sai (trừ khi IP đang bị chặn: từ chối, không tính).

### Gói (không tăng số giao thức)

| Hướng | Opcode | Gói | Bố cục |
|---|---|---|---|
| s2c | 320 | RegisterGuard | `u8 mã khi đăng ký, u8 mã khi đăng nhập` (0/1). Gửi ngay sau Welcome khi có ít nhất một cái bật. Bản game 22/12 chỉ đọc byte đầu. Thiếu byte hai: coi là 0 |
| c2s | 320 | Captcha | rỗng: ảnh cho đăng ký. `u8 1`: ảnh cho đăng nhập (chỉ gửi sau RegisterGuard có byte hai = 1) |
| s2c | 321 | Captcha | như cũ; ảnh cho đăng nhập thêm `u8 1` ở cuối (ảnh cho đăng ký không có byte này) |
| c2s | 3 | Login | `str tên, str mật khẩu`, thêm `u32 mã, str đáp án` ở cuối khi có ô mã hay có vé. `mã` = 0: `đáp án` là vé. Server tắt mã đăng nhập vẫn nhận hai ô thêm và bỏ qua |
| c2s | 330 | LoginToken | `str tên, str mã ghi nhớ`, thêm hai ô như Login ([remember.md](remember.md)) |
| s2c | 322 | LoginTicket | `str vé`. Ngay trước LoginResult khi mật khẩu đúng (cả khi bị chặn vì chưa xác minh Gmail), và trước RegisterResult khi đăng ký được, và trước LoginResult của LoginToken khi mã ghi nhớ đúng (cả khi bị chặn vì chưa xác minh Gmail); chỉ khi `captchaLoginGame` bật, `loginAccountFails` > 0 hay `loginIpFails` > 0 (mặc định có gửi) |

Login bị chặn vì mã (lúc đang phải nhập mã):

1. Kết nối đã xin ảnh đăng nhập (c2s Captcha `u8 1`) hay Login đã kèm hai ô thêm: server gửi Captcha mới (cho đăng nhập)
   trước LoginResult.
2. Kết nối chưa làm việc nào trong hai việc đó (bản game cũ, hay bản mới chưa hiện ô mã): server gửi RegisterGuard (byte
   hai = 1) trước LoginResult, kể cả khi đã gửi sau Welcome. Bản mới coi gói này là "xin ảnh ngay"; bản cũ bỏ qua.
3. LoginResult lỗi: "Nhập mã xác nhận trong ảnh.", "Mã xác nhận không đúng.", "Mã xác nhận đã hết hạn, đã đổi mã mới.",
   "Đổi mã quá nhiều lần…", hay câu cho bản cũ ở bảng trên.

Mọi LoginResult lỗi khác (sai mật khẩu, tài khoản khoá, chưa xác minh Gmail) trên kết nối đã xin ảnh đăng nhập: server
cũng gửi Captcha mới (hay mã 0 khi lúc này chưa phải nhập) trước LoginResult, vì mã vừa dùng đã bỏ và lần sai mật khẩu
này có thể làm IP chạm ngưỡng. Chưa xác minh Gmail: LoginTicket tới trước Captcha.

Bản game có ô mã đăng nhập:

- Nhận RegisterGuard có byte hai = 1 lúc màn Đăng nhập đang mở: xin ảnh (c2s Captcha `u8 1`). Ảnh mã 0: không hiện ô.
- Bấm Đăng nhập lúc chưa có ảnh: gửi Login như thường (kèm vé nếu có). Bị chặn vì mã thì RegisterGuard (byte hai = 1)
  tới trước LoginResult, kể cả trên kết nối đã nhận gói đó sau Welcome: client xin ảnh, hiện ô mã và báo câu của mình
  ("Nhập mã xác nhận trong ảnh.") thay cho câu "bản game cũ".
- Tự nối lại: Login kèm vé. Vé không còn dùng được thì về màn Đăng nhập, hiện ô mã.

### API web

- `GET /api/v1/account/captcha?for=login&username=<tên đang gõ>` → như ảnh đăng ký; `required` false: không hiện ô mã.
  Thiếu `username`: chỉ xét ngưỡng cả IP. Trang web xin lại (kèm tên) sau mỗi lần đăng nhập lỗi.
- `POST /api/v1/account/login` thêm `captchaId`, `captcha`. Mã thiếu, sai, hết hạn: 400, `details.field = "captcha"`;
  hết ảnh: 429. Web không có vé (đã có cookie phiên).
- Chặn dò mật khẩu: IP hay tài khoản đang bị chặn thì 429 "Đăng nhập sai quá nhiều lần, hãy thử lại sau N phút.", header
  `Retry-After`, chưa kiểm mã và mật khẩu.

### Bản cũ và lúc bật

- Tắt (mặc định): không hỏi mã ở bản nào. Server vẫn gửi LoginTicket trước LoginResult / RegisterResult khi
  `loginAccountFails` > 0 hay `loginIpFails` > 0 (mặc định); bản cũ bỏ qua gói lạ.
- Bật `afterFails`: bản cũ chỉ bị chặn ở tài khoản vừa bị sai mật khẩu nhiều lần từ cùng IP (hay ở IP đang dò rất nhiều
  tài khoản), tới khi hết giờ. Người khác chung IP vẫn đăng nhập như thường.
- Bật `always`: bản cũ không đăng nhập được (người đang online lúc bật còn một lần tự nối lại). Đặt bản tối thiểu (bắt
  cập nhật) lên bản có ô mã trước, rồi mới bật.
- Bản game trước 24/12/2026 gửi LoginToken không kèm mã hay vé (và không dùng vé khi tự nối lại bằng mã ghi nhớ): lúc bị
  hỏi mã (`always`, hay `afterFails` đang chặn) chúng không tự nối lại được và phải gõ mật khẩu, nhập mã ở màn Đăng nhập
  (bản cũ chưa có ô mã thì phải cập nhật). Số giao thức không đổi nên server không phân biệt được bản này.
- Thứ tự đưa lên: deploy server trước rồi mới phát hành bản game có hai ô thêm ở LoginToken. Server cũ đọc LoginToken
  đúng hai chuỗi, gặp ô thêm thì ngắt kết nối (BadLayout).

## Đưa lên

1. Server, admin, migration (captcha tắt): người chơi không thấy gì khác.
2. Web.
3. Bản game có ô mã (Android, iOS).
4. Khi đa số đã lên bản mới thì bật ở admin, nên bắt đầu bằng "Chỉ khi nghi".
5. Mã khi đăng nhập: cần bản game có ô mã đăng nhập (sau 23/12). Bật "Chỉ sau khi sai mật khẩu" trước; "Luôn hỏi" chỉ khi
   đã bắt cập nhật lên bản đó.
