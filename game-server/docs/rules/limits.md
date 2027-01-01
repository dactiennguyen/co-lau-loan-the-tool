# Giới hạn kết nối, đăng ký, tần suất gói

Thay mục "Giới hạn kết nối, đăng ký, tần suất gói" của README cũ, cùng các dòng về hạn giờ, sai mật khẩu, độ dài gói của "Server đóng kết nối khi". Code ở `crates/server/src/limits/` (`Limits`, `Guard`, `Bucket`), `crates/server/src/session.rs` (hằng số của kết nối), `crates/server/src/net.rs`, `crates/server/src/router.rs`.

## Biến môi trường

Để mở server ra ngoài. Đặt bằng biến môi trường (`Limits::from_env`), không đặt thì dùng `Limits::default()`; giá trị là số nguyên không âm, 0 là không giới hạn mục đó:

| Biến | Mặc định | Vượt thì |
|---|---|---|
| `GAME_CONNS_PER_IP` | 8 kết nối cùng lúc mỗi IP (vài máy sau cùng một NAT) | kết nối mới nhận Error "Quá nhiều kết nối từ địa chỉ này" và bị đóng ngay; đóng một kết nối thì có chỗ lại |
| `GAME_REGISTERS_PER_IP` | 3 lần đăng ký thành công mỗi IP | RegisterResult lỗi "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau", **không đóng** kết nối, không băm mật khẩu |
| `GAME_REGISTER_WINDOW_SECS` | 3600 giây (khoảng trượt) | |
| `GAME_PACKETS_PER_SEC` | 30 gói mỗi giây mỗi kết nối | Error "Gửi gói quá nhanh" rồi đóng; Move thì [bỏ gói thừa](#tần-suất-gói) |
| `GAME_PACKET_BURST` | 60 gói gửi dồn một lúc; đặt 0 khi `GAME_PACKETS_PER_SEC` > 0 thì bằng `GAME_PACKETS_PER_SEC` | |
| `GAME_LIMIT_LOOPBACK` | 0: kết nối từ 127.0.0.0/8, ::1 không tính vào hai giới hạn theo IP | 1 thì tính cả loopback |

Server in các mức đang dùng lúc khởi động (`Giới hạn: …`). `Shared::with_today` (test) không giới hạn gì (`Limits::none()`); test giới hạn tự đặt bằng `Shared::with_limits` (`tests/limits_tcp.rs`).

## Tần suất gói

Thùng token mỗi kết nối: thùng đầy `GAME_PACKET_BURST` gói, mỗi gói trừ Move (kể cả Hello, Ping) tốn một, hồi `GAME_PACKETS_PER_SEC` mỗi giây. Client đi bộ gửi Move vài lần mỗi giây và Ping mỗi ~20 giây nên xa mức này. Chỗ nào client tự gửi liên tiếp (Ghép nhiều, Ghép nhanh nhẫn) phải tự nghỉ giữa hai gói, không dựa vào độ trễ mạng.

Move có thùng riêng cùng hai mức đó (`Packets`), vì client gửi Move theo đồng hồ (tối đa 10 gói mỗi giây), không chờ trả lời: mạng đứng vài giây rồi thông thì mọi Move trong lúc đó tới cùng lúc. Move vượt thùng chỉ bị **bỏ qua**, kết nối vẫn giữ và các gói khác không bị tính lây; bỏ quá 1200 gói (`MOVE_BACKLOG`, 120 giây đi bộ, client biết mạng chết sau 90 tới 120 giây) thì mới đóng như gửi phá. Thùng Move dồn hồi chậm, 1 gói mỗi giây
(`MOVE_BACKLOG_PER_SEC`): nó chỉ đỡ những lần mạng đứng rồi thông; client gửi thừa Move mãi (quá tốc độ hồi của thùng Move)
thì cạn dần rồi bị đóng. Người chơi vừa đứng mạng lâu như vậy thì đằng nào cũng bị đưa về chỗ server giữ ([Tốc độ](movement.md#tốc-độ)).

## Theo IP

- Mỗi IP là địa chỉ của kết nối TCP; IPv4 gói trong IPv6 (`::ffff:a.b.c.d`) tính như IPv4.
- Server hiện chỉ nghe trên loopback (chưa có TLS), nên người ngoài vào qua proxy hay tunnel đều mang địa chỉ 127.0.0.1: tính theo IP sẽ chặn cả server. Vì vậy mặc định loopback chỉ bị giới hạn tần suất gói. Sau NAT dùng chung thì nhiều người chung một IP; khi đó tăng `GAME_CONNS_PER_IP`. Trong Docker mọi kết nối từ máy mang IP cổng Docker (ví dụ 172.x.0.1), không phải loopback, nên `docker-compose.yml` ở gốc repo đặt `GAME_CONNS_PER_IP=0`, `GAME_REGISTERS_PER_IP=0`.
- Chỗ kết nối (`Slot`) giữ tới khi kết nối đóng, trả lại khi bị huỷ.
- Lượt đăng ký được giữ ngay lúc kiểm (`reserve_register`), trước khi băm mật khẩu: nhiều kết nối cùng IP gửi Register cùng lúc không vượt được. Đăng ký không thành (tên đã có, form sai…) thì trả lại lượt (`release_register`).
- Đăng ký trên trang web (API công khai) dùng chung bộ đếm `GAME_REGISTERS_PER_IP` với cổng game; IP lấy từ `X-Forwarded-For` của Caddy khi `GAME_PUBLIC_TRUST_PROXY=1`. Cổng đó còn giới hạn request mỗi phút và lần đăng nhập sai mỗi IP riêng: [public-api.md](public-api.md#giới-hạn).
- Bảng IP quá 256 mục (`PRUNE_AT`) thì mỗi kết nối mới dọn các IP không còn kết nối và không còn lượt đăng ký trong khoảng.

## Kết nối

| Giới hạn | Mức | Vượt thì |
|---|---|---|
| Độ dài N của gói (opcode + dữ liệu) | 2 ≤ N ≤ `MAX_FRAME` = 65.536 | đóng kết nối |
| Không nhận gói nào | `IDLE` = 120 giây (client Unity Ping mỗi 30 giây trên bản đồ, mỗi 2 giây ngoài bản đồ; client gốc coi là mất kết nối sau 3 Ping không trả lời, server gốc đóng sau 90 giây im lặng [Đo một lần]) | đóng ("hết giờ chờ"), client Unity tự nối lại ([games/README.md](../../../games/README.md#kết-nối-lại)) |
| Sai mật khẩu trong một kết nối | `MAX_LOGIN_FAILS` = 5 lần (lần Login bị chặn dò mật khẩu từ chối cũng tính) | đóng |
| Sai tên hay mật khẩu của một IP, của một tài khoản (qua mọi kết nối, cả web) | 10 lần trong 15 phút mỗi loại, sửa trên trang quản trị ([register-guard.md](register-guard.md#chặn-dò-mật-khẩu)) | LoginResult "Đăng nhập sai quá nhiều lần, hãy thử lại sau N phút.", không kiểm mật khẩu tới khi lần sai cũ ra khỏi khoảng |
| Ghi một gói (client không đọc) | `WRITE_TIMEOUT` = 10 giây | đóng; cả gói Error cuối cũng có hạn giờ này, nên client không đọc thì không treo phiên trong game mãi |
| Gói của người khác chờ ghi | `QUEUE` = 256 gói | Kicked "Kết nối quá chậm, server đã ngắt" ([multiplayer.md](multiplayer.md#client-không-đọc-kịp)) |
| Băm mật khẩu cùng lúc | số nhân CPU (`Shared::hashing`) | xếp hàng: Login dồn dập không chiếm hết CPU |

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng (`ITERATIONS`, tài khoản cũ giữ số vòng đã lưu), muối 16 byte, như `LocalAuthService` bên Unity; mỗi lần băm tốn vài chục ms nên chạy trong `spawn_blocking`.
