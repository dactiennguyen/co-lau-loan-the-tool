# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Project Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Hiện có: kết nối TCP, Hello, đăng ký, đăng nhập, Ping, danh sách máy chủ, bảng lựa chọn tạo nhân vật, tạo nhân vật. Lưu vào **PostgreSQL** khi có `DATABASE_URL`, không có thì lưu trong bộ nhớ (mất khi tắt). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

> **Quyết định (29/11): chỉ một máy chủ.** Không làm tính năng chọn máy chủ. Gói ServerList, cột `server_id` và `servers.rs` là phần làm trước quyết định này, sẽ gọn lại khi làm tới (khi đó mỗi tài khoản một nhân vật).

## Chạy

Rust nằm ở `/Volumes/D/dev` (biến môi trường trong `~/.zshenv`).

### PostgreSQL (Docker)

```sh
cd game-server
cp .env.example .env          # rồi đổi mật khẩu ở cả hai dòng; .env không lên git
docker compose up -d          # container game-server-postgres, 127.0.0.1:5434
```

Cổng 5434 vì 5432, 5433 trên máy này đã có Postgres của project khác. Server tự chạy migration (`migrations/`) lúc khởi động. Dừng: `docker compose stop`; xoá cả dữ liệu: `docker compose down -v`.

### Server

```sh
cargo run                                   # nghe 127.0.0.1:7777; đọc DATABASE_URL từ biến môi trường hoặc .env
cargo run -- --addr 127.0.0.1:9000          # cổng khác (hoặc GAME_SERVER_ADDR=127.0.0.1:9000)
```

Dòng đầu cho biết đang lưu ở đâu: `game-server nghe TCP ở 127.0.0.1:7777 (lưu: PostgreSQL)`.

Thử bằng client mẫu, trong terminal khác:

```sh
cargo run --example try_client                              # 127.0.0.1:7777, tài khoản nguoichoi01 / matkhau1
cargo run --example try_client -- 127.0.0.1:7777 tenkhac01 matkhau2
```

Client đăng ký, đăng nhập sai rồi đúng, Ping, xem danh sách máy chủ và bảng lựa chọn, rồi tạo nhân vật ở Máy chủ 2:

```text
← Welcome: giao thức Some(1), server Some("game-server")
← Đăng ký nguoichoi01: Ok(("nguoichoi01", "Người Chơi Thử"))
← Đăng nhập sai mật khẩu: Err("Sai tên tài khoản hoặc mật khẩu")
← Đăng nhập đúng: Ok(("nguoichoi01", "Người Chơi Thử"))
← Pong: Some(42)
← Máy chủ s1 "Máy chủ 1" tải 2: chưa có nhân vật
← Máy chủ s2 "Máy chủ 2" tải 1: chưa có nhân vật
…
← Hệ: Hỏa, Lôi, Thủy
← Tạo nhân vật: Ok(Character { server_id: "s2", name: "Lý Chiêu Hoàng", element: 4, level: 1, … })
```

Tắt server, bật lại, chạy client lần nữa: đăng ký báo "Tên tài khoản đã có người dùng", Máy chủ 2 hiện "Lý Chiêu Hoàng (cấp 1)" (đã lưu trong PostgreSQL).

### Kiểm tra

```sh
cargo test                                                       # luật, khung gói, server thật qua TCP (bộ nhớ)
TEST_DATABASE_URL=$(sed -n 's/^DATABASE_URL=//p' .env) cargo test   # thêm cả luồng trên PostgreSQL
cargo clippy --all-targets -- -D warnings
cargo fmt --check
```

## Giao thức (phiên bản 1)

Một gói trên TCP:

```text
[u32 BE  N        ]  độ dài, tính cả 2 byte opcode; 2 ≤ N ≤ 65.536
[u16 BE  opcode   ]
[N − 2 byte dữ liệu]
```

Trong dữ liệu: số nguyên big-endian; `str` là `u16 BE số byte` rồi các byte UTF-8. Gói thừa hoặc thiếu byte bị coi là sai.

**Khối nhân vật** (dùng trong ServerList, CreateResult): `str máy chủ, str tên, u8 mã hệ (1 Hỏa, 2 Lôi, 4 Thủy), u16 cấp, u8×6 lựa chọn (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ)`.

### Client → Server

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Hello | `u16 phiên bản giao thức` (= 1). Phải là gói đầu tiên |
| 2 | Register | `str tên đăng nhập, str mật khẩu, str nhập lại, str họ và tên, str ngày sinh (yyyy-MM-dd), str số điện thoại` |
| 3 | Login | `str tên đăng nhập, str mật khẩu` |
| 4 | Ping | `u32 số bất kỳ` |
| 5 | ServerList | rỗng. Cần đăng nhập |
| 6 | CharacterOptions | rỗng. Cần đăng nhập |
| 7 | CreateCharacter | `str máy chủ, str tên nhân vật, u8×6 chỉ số lựa chọn`. Cần đăng nhập |

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi`. Thành công thì kết nối coi như đã đăng nhập |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 5 | ServerList | `u8 số máy chủ`; mỗi máy chủ: `str id, str tên, u8 tải (0 bảo trì, 1 vắng, 2 đông, 3 đầy), u8 mới, u8 có nhân vật`, rồi khối nhân vật nếu có |
| 6 | CharacterOptions | `u8 số hàng` (6); mỗi hàng: `str tiêu đề, u8 số lựa chọn`; mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB` |
| 7 | CreateResult | thành công: `u8 1`, khối nhân vật; không: `u8 0, str câu báo lỗi` |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |

Như trong game, server giữ bảng lựa chọn tạo nhân vật và gửi cho client (gói 6); client vẽ các hàng ‹ › theo bảng đó.

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- gửi gói 5–7 khi chưa đăng nhập;
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục;
- 60 giây không nhận gói nào (client nên Ping mỗi ~20 giây);
- sai mật khẩu 5 lần trong một kết nối.

## Luật

**Tài khoản** (`src/rules.rs`), cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (form đăng ký trong game, bản 1.1.1): tên đăng nhập 6–50 ký tự (chữ không dấu, số, `_`), mật khẩu 6–50, họ và tên 3–100, ngày sinh không sau hôm nay và trong 100 năm, số điện thoại chỉ chữ số. Đổi luật thì đổi cả hai bên; các ca test giống các ca của `CoreTests.cs`.

**Nhân vật** (`src/characters.rs`), cùng nội dung với `CharacterOptionSet` và `AccountRules.CheckCharacterName` bên Unity: sáu hàng Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ (bộ lựa chọn hiện là bộ tạm); tên 5–15 ký tự gồm chữ, số, dấu cách, đưa về NFC; mỗi tài khoản một nhân vật mỗi máy chủ; tên không trùng trong một máy chủ (không phân biệt hoa thường); không tạo được ở máy chủ bảo trì.

**Máy chủ** (`src/servers.rs`): s1, s2, s3 (mới), s0 (bảo trì), như `GameApp.Servers` bên Unity.

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking`, và số lần băm cùng lúc tối đa bằng số nhân CPU (`Shared::hashing`): nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.

## Database

`migrations/0001_accounts_characters.sql`:

- `accounts`: `username` (khoá), họ tên, ngày sinh, số điện thoại, `salt` 16 byte, `hash` 32 byte, số vòng băm.
- `characters`: tài khoản, máy chủ, tên, hệ (1/2/4), cấp, `appearance` 6 byte. Ràng buộc `characters_one_per_server` (một nhân vật mỗi máy chủ) và chỉ mục `characters_name_per_server` (tên không trùng trong máy chủ, không phân biệt hoa thường). Server dựa vào hai ràng buộc này để báo đúng lỗi khi hai người tạo cùng lúc.

## Cấu trúc

```text
src/
  protocol.rs    khung gói, opcode, Writer/Reader
  rules.rs       luật đăng ký, ngày tháng
  accounts.rs    băm mật khẩu, register/login
  characters.rs  bảng lựa chọn, luật tên, tạo nhân vật
  servers.rs     danh sách máy chủ
  store.rs       trait Store (async), MemoryStore
  pg.rs          PgStore (sqlx), chạy migration
  server.rs      nhận kết nối, xử lý từng gói; server::client dựng/đọc gói cho test và client thử
  main.rs        đọc địa chỉ và DATABASE_URL, chỉ cho loopback, Ctrl+C để dừng
migrations/      SQL tạo bảng
examples/try_client.rs
tests/tcp.rs     chạy server thật trên cổng ngẫu nhiên, nói chuyện qua TCP (bộ nhớ, và PostgreSQL khi có TEST_DATABASE_URL)
docker-compose.yml, .env.example
```

## Việc tiếp theo

1. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi các gói trên; màn tạo nhân vật lấy bảng lựa chọn từ gói 6.
2. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback.
3. Giới hạn số kết nối và số lần đăng ký theo IP trước khi mở ra ngoài.
4. Vào thế giới: bản đồ, di chuyển, người chơi xung quanh; rồi trận đấu do server tính.
