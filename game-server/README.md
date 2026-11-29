# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Project Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Hiện có: kết nối TCP, Hello, đăng ký, đăng nhập, Ping. Tài khoản lưu **trong bộ nhớ** (mất khi tắt server). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

## Chạy

Rust nằm ở `/Volumes/D/dev` (biến môi trường trong `~/.zshenv`).

```sh
cd game-server
cargo run                                   # nghe 127.0.0.1:7777
cargo run -- --addr 127.0.0.1:9000          # cổng khác (hoặc GAME_SERVER_ADDR=127.0.0.1:9000)
```

Thử bằng client mẫu, trong terminal khác:

```sh
cargo run --example try_client                              # 127.0.0.1:7777, tài khoản nguoichoi01 / matkhau1
cargo run --example try_client -- 127.0.0.1:7777 tenkhac01 matkhau2
```

Client gửi Hello, đăng ký, đăng nhập sai mật khẩu, đăng nhập đúng, rồi Ping:

```text
← Welcome: giao thức Some(1), server Some("game-server")
← Đăng ký nguoichoi01: Ok(("nguoichoi01", "Người Chơi Thử"))
← Đăng nhập sai mật khẩu: Err("Sai tên tài khoản hoặc mật khẩu")
← Đăng nhập đúng: Ok(("nguoichoi01", "Người Chơi Thử"))
← Pong: Some(42)
```

Kiểm tra: `cargo test` (luật đăng ký, khung gói, và test chạy server thật qua TCP), `cargo clippy --all-targets -- -D warnings`, `cargo fmt --check`.

## Giao thức (phiên bản 1)

Một gói trên TCP:

```text
[u32 BE  N        ]  độ dài, tính cả 2 byte opcode; 2 ≤ N ≤ 65.536
[u16 BE  opcode   ]
[N − 2 byte dữ liệu]
```

Trong dữ liệu: số nguyên big-endian; `str` là `u16 BE số byte` rồi các byte UTF-8. Gói thừa hoặc thiếu byte bị coi là sai.

### Client → Server

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Hello | `u16 phiên bản giao thức` (= 1). Phải là gói đầu tiên |
| 2 | Register | `str tên đăng nhập, str mật khẩu, str nhập lại, str họ và tên, str ngày sinh (yyyy-MM-dd), str số điện thoại` |
| 3 | Login | `str tên đăng nhập, str mật khẩu` |
| 4 | Ping | `u32 số bất kỳ` |

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi` |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục;
- 60 giây không nhận gói nào (client nên Ping mỗi ~20 giây);
- sai mật khẩu 5 lần trong một kết nối.

## Luật tài khoản

`src/rules.rs` dùng cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (lấy từ form đăng ký trong game, bản 1.1.1): tên đăng nhập 6–50 ký tự (chữ không dấu, số, `_`), mật khẩu 6–50, họ và tên 3–100, ngày sinh không sau hôm nay và trong 100 năm, số điện thoại chỉ chữ số. Đổi luật thì đổi cả hai bên; các ca test trong `rules.rs` giống các ca của `CoreTests.cs`.

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking` để không chặn các kết nối khác, và số lần băm cùng lúc tối đa bằng số nhân CPU (`Shared::hashing`): nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.

## Cấu trúc

```text
src/
  protocol.rs   khung gói, opcode, Writer/Reader
  rules.rs      luật đăng ký, ngày tháng
  accounts.rs   băm mật khẩu, AccountStore (MemoryStore), register/login
  server.rs     nhận kết nối, xử lý từng gói; server::client dựng gói cho test và client thử
  main.rs       đọc địa chỉ, chỉ cho loopback, Ctrl+C để dừng
examples/try_client.rs
tests/tcp.rs    chạy server thật trên cổng ngẫu nhiên và nói chuyện qua TCP
```

## Việc tiếp theo

1. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback.
2. **PostgreSQL** (`sqlx`, chạy bằng Docker): một `AccountStore` mới thay `MemoryStore`, có migration.
3. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi đúng các gói trên; các màn hình không phải sửa.
4. Tạo nhân vật, danh sách máy chủ, rồi trận đấu.
