# Ghi nhớ máy: đăng nhập lại không gửi mật khẩu

[project đặt] Game gốc không có. Trước đây bản Unity giữ mật khẩu thật: trong bộ nhớ để tự nối lại, và trong PlayerPrefs
(mã hoá bằng khoá suy ra từ mã máy) khi bật "Ghi nhớ đăng nhập"; mỗi lần nối lại gửi lại mật khẩu trên kết nối không có
TLS. Từ giao thức 19, sau lần đăng nhập đúng mật khẩu đầu tiên trên một máy, bản game chỉ giữ một **mã ghi nhớ** riêng của
máy đó và đăng nhập lại bằng mã. Lộ mã thì chỉ mất một máy, thu hồi được; mật khẩu không nằm trên máy nữa.

Mã: `game_server::accounts::remember` (cấp, dùng, bỏ), `handlers::remember` (gói), `game_storage::LoginTokenStore`
(migration `0088_login_tokens.sql`). Bản game: `games/README.md#ghi-nhớ-đăng-nhập`.

## Mã ghi nhớ

- 32 byte ngẫu nhiên của hệ điều hành (`TOKEN_BYTES`), gửi cho máy đúng một lần dưới dạng 64 chữ số hex. Server chỉ lưu
  SHA-256 của 32 byte đó (bảng `login_tokens`, khoá chính là băm): lộ database không đăng nhập được. Kiểm mã là tìm
  dòng theo băm, không so từng byte với mã nào.
- Mỗi dòng: tài khoản, mã máy đã băm (cùng mã với Hello và DeviceReport, [device.md](device.md#mã-máy); bản game không đọc được mã máy thì dùng mã ngẫu nhiên đã lưu của bản cài), lúc
  cấp, lần dùng gần nhất, hạn.
- Hạn 30 ngày (`TOKEN_DAYS`) tính từ lần dùng gần nhất: mỗi lần đăng nhập bằng mã là tính lại. Không đổi mã mỗi lần dùng
  (gói trả lời có thể không tới máy lúc mạng chập chờn, đổi mã lúc đó là máy cầm mã chết).
- Mỗi tài khoản tối đa 5 mã (`TOKENS_PER_ACCOUNT`). Cấp mã thứ sáu thì bỏ mã lâu không dùng nhất. Cùng một máy (cùng mã
  máy, khác rỗng) xin lại thì mã cũ của máy đó bị thay, không chiếm thêm chỗ. Mã hết hạn của tài khoản được dọn lúc cấp
  mã mới.

## Cấp mã

Bản game gửi RememberDevice ngay sau LoginResult thành công. Server chỉ cấp khi kết nối này **vừa chứng minh mật khẩu**:
Login đúng, đăng ký trong game đã vào luôn, hay vừa đổi mật khẩu trong game. Mỗi lần chứng minh đúng một mã; các lần xin
khác (chưa đăng nhập, đã xin rồi, kết nối vào bằng mã) nhận LoginToken rỗng, không đóng kết nối.

Lúc cấp, server so băm mật khẩu kết nối đã chứng minh với băm đang lưu và kiểm tài khoản không đang bị khoá, dưới khoá
dòng tài khoản: mật khẩu vừa đổi ở nơi khác thì phiên của mật khẩu cũ không đổi được lấy mã, và một mã không thể lọt qua
lần đổi mật khẩu hay lệnh khoá đang chạy cùng lúc. Tài khoản đang khoá thì không cấp (LoginToken rỗng): kết nối đăng
nhập xong trước lệnh khoá mà chưa vào game (nên không bị đẩy ra) không xin được một mã dùng sau khi hết khoá.

## Đăng nhập bằng mã

Gói LoginToken (tên, mã, thêm hai ô mã xác nhận hay vé như Login) thay gói Login. Mã xác nhận khi đăng nhập đang bật thì
kiểm trước tiên, như Login ([register-guard.md](register-guard.md#mã-xác-nhận-khi-đăng-nhập)): thiếu hay sai mã, không
kèm vé còn hạn thì LoginResult lỗi kèm ảnh mới, mã ghi nhớ không bị tiêu, không tính là lần sai [chủ game chọn
24/12/2026: mở app lại vẫn phải nhập mã, chỉ lần tự nối lại kèm vé là vào thẳng]. Mã đúng, còn hạn và đúng là của tài
khoản đó thì:

- mở phiên **y như Login** (cùng hàm `handlers::auth::logged_in`): rời nhân vật đang chơi trên kết nối, dòng lịch sử
  đăng nhập, đẩy máy đang chơi ra lúc EnterGame, `Conn::login_hash` để EnterGame chặn phiên của mật khẩu cũ;
- gửi gói LoginTicket như sau một lần mật khẩu đúng (vé kèm theo còn đúng thì giữ nguyên vé đó): bản game dùng vé khi
  tự nối lại; Ping của phiên này giữ vé, không ghi "một lần đăng nhập lại không cần mã"
  ([register-guard.md](register-guard.md#vé-đăng-nhập-chỉ-trong-game));
- **không bị chặn dò mật khẩu chặn lại** ([register-guard.md](register-guard.md#chặn-dò-mật-khẩu)): server tra mã
  trước, mã đúng thì vào được cả khi IP hay tài khoản đang bị chặn vì sai quá nhiều lần (nhiều người chơi chung một IP
  của nhà mạng; một người gửi sai dồn dập không đẩy được người đang chơi ra);
- tài khoản đang khoá: LoginResult lỗi với lời khoá, như Login ([admin.md](admin.md#khoá-tài-khoản)). Thường không tới
  đây vì khoá đã xoá mã;
- bắt buộc xác minh Gmail mà chưa xác minh: EmailVerify rồi LoginResult lỗi, như Login ([verify.md](verify.md)); kết nối
  này được gửi lệnh xác minh. Mã ghi nhớ vẫn còn: xác minh xong thì LoginToken lại là vào.

Mã sai, hết hạn, đã thu hồi, sai dạng, hay không có tài khoản: server gửi **LoginToken rỗng** (bảo máy xoá mã đang giữ)
rồi LoginResult lỗi "Ghi nhớ đăng nhập trên máy này đã hết hạn, hãy nhập lại mật khẩu" (`AccountError::RememberExpired`).
Lần đó tính như một lần sai tên (`register_guard::token_failed`): vào số lần sai của kết nối (5 lần thì đóng,
`MAX_LOGIN_FAILS`), vào giới hạn lần sai của IP (chặn dò mật khẩu) và vào bộ đếm hỏi mã xác nhận của tài khoản trên IP
đó; **không** vào giới hạn lần sai của tài khoản (mã dài 256 bit không dò được; tính thì ai gửi mã bịa cũng khoá được
đường mật khẩu của tài khoản đó). Kết nối đã xin ảnh mã đăng nhập thì nhận Captcha mới trước LoginResult, như mọi
LoginResult lỗi của Login.

IP đang bị chặn dò mật khẩu mà mã không dùng được: vẫn LoginToken rỗng, rồi LoginResult lỗi "Đăng nhập sai quá nhiều
lần, hãy thử lại sau N phút." thay cho câu trên; chỉ tính vào số lần sai của kết nối, không thêm lần sai nào cho IP hay
ngưỡng hỏi mã (như mọi lần đăng nhập bị từ chối lúc đang chặn), lịch sử ghi `too_many_fails`. Lỗi database: LoginResult lỗi máy chủ, không có LoginToken rỗng
(máy giữ mã), không tính là lần sai.

Lịch sử đăng nhập ([admin.md](admin.md#lịch-sử-đăng-nhập)): kết quả `token` (vào được bằng mã) và `bad_token` (mã không
dùng được). Các chỗ lọc "lần đăng nhập được" (tìm người chơi theo IP, cảnh báo chuyển đồ cùng IP) tính cả `ok` lẫn
`token`. Lịch sử không bao giờ ghi mã.

## Thu hồi

| Việc | Mã bị xoá |
|---|---|
| Đổi mật khẩu: trong game ([security.md](security.md)), trên web, Quên mật khẩu, quản trị viên đặt lại | mọi mã của tài khoản |
| Khoá tài khoản (trang quản trị) | mọi mã của tài khoản; mở khoá không trả lại; đang khoá thì không cấp mã mới |
| ForgetDevice (bỏ tick "Ghi nhớ đăng nhập", nút xoá tài khoản đã ghi nhớ, đăng xuất khi không ghi nhớ) | đúng mã đó |
| Xoá tài khoản | mọi mã (`ON DELETE CASCADE`) |
| Hết hạn, quá 5 máy, cùng máy xin lại | mã đó |

Mọi đường đổi mật khẩu đều ghi qua `AdminStore::set_password`, khoá qua `AdminStore::lock`: hai hàm này xoá mã trong
cùng transaction, nên đường đổi mật khẩu mới thêm sau này cũng thu hồi. Đổi mật khẩu trong game: máy vừa đổi xin lại
được một mã mới ngay trên kết nối đang chơi; máy khác phải gõ mật khẩu mới.

Xoá mã không đẩy phiên đang chơi ra (đặt lại mật khẩu ở trang quản trị thì vẫn đẩy như trước).

## Gói (giao thức 19)

| Hướng | Opcode | Gói | Bố cục |
|---|---|---|---|
| c2s | 330 | LoginToken | `str tên, str mã` (64 chữ số hex), thêm `u32 mã ảnh, str đáp án` ở cuối khi có ô mã hay có vé (mã ảnh 0: đáp án là vé), như Login. Thay Login; trả LoginResult (s2c 3) như Login |
| c2s | 331 | RememberDevice | `str mã máy đã băm` (32 chữ số hex như DeviceReport; rỗng hay sai dạng: không biết máy). Luôn trả LoginToken |
| c2s | 332 | ForgetDevice | `str tên, str mã`. Xoá đúng mã đó; dùng được trước khi đăng nhập. Không trả lời |
| s2c | 330 | LoginToken | `str mã` (64 chữ số hex; rỗng: máy này không còn mã, xoá mã đang giữ). Trả RememberDevice; và ngay trước LoginResult lỗi khi mã trong LoginToken (c2s) không còn dùng được |

- Không gói cũ nào đổi byte. Lúc ra giao thức 19, bản game 17, 18 vẫn đăng nhập bằng mật khẩu như trước và không
  bao giờ nhận gói 330; từ giao thức 20 `MIN_PROTOCOL_VERSION` là 20 nên các bản đó không còn vào được.
- Ba gói c2s chỉ nhận trên phiên chào bằng giao thức 19; phiên 17, 18 gửi thì là gói lạ (Error, đóng kết nối), như trên
  server chưa có tính năng này.
- Gói sai bố cục: Error, đóng kết nối.
- ForgetDevice dùng được trước khi đăng nhập và không trả lời; một kết nối gửi quá 10 gói (`FORGETS_PER_CONN`) thì các
  gói sau bị bỏ qua, không hỏi database.
- Mọi việc ở trên chỉ chạy khi phiên chào bằng số từ `LOGIN_TOKEN_PROTOCOL` (19) trở lên (`Conn::protocol`).
- Bản game 19 gặp server chỉ tới 18: Hello 19 bị từ chối (Error rồi đóng); bản game nối lại một lần và chào bằng 18
  (`Opcodes.MinServerProtocol`), rồi chạy như bản 18: không gửi gói ghi nhớ máy nào, giữ mật khẩu trong bộ nhớ của phiên
  như trước.

## Đưa lên

1. Server (migration 0088 chỉ thêm bảng; server cũ đọc cùng database không bị ảnh hưởng). Bản game cũ không thấy gì khác.
2. Trang quản trị (hai kết quả mới của Lịch sử đăng nhập có màu; chưa lên thì vẫn hiện tên, không màu).
3. Bản game 19. Lần đăng nhập đầu sau khi cập nhật dùng mật khẩu đã ghi nhớ một lần cuối, nhận mã, rồi xoá mật khẩu đã lưu.

## Kiểm

`tests/remember_tcp.rs` (qua TCP; có mã đúng qua chặn theo tài khoản và theo IP, mã bịa lúc IP bị chặn không tính thêm,
phiên vào bằng mã không để lại lần miễn mã xác nhận, đang khoá không cấp mã), `tests/remember_store.rs` (store bộ nhớ
và PostgreSQL), `register_guard::tests` (`token_failed`, `token_session`), `accounts::remember::tests` (dạng mã, băm), `tests/vectors/protocol.txt` (byte của gói, client đọc cùng file).
