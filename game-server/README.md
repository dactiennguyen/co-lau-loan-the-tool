# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Project Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Hiện có: kết nối TCP, Hello, đăng ký, đăng nhập, Ping, vào game, bảng lựa chọn tạo nhân vật, tạo nhân vật, thông tin nhân vật, túi đồ. Lưu vào **PostgreSQL** khi có `DATABASE_URL`, không có thì lưu trong bộ nhớ (mất khi tắt). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

> **Quyết định (29/11): chỉ một máy chủ.** Không có tính năng chọn máy chủ: mỗi tài khoản một nhân vật, tên nhân vật không trùng trên cả server. (Gói ServerList và cột `server_id` của bản đầu đã bỏ, migration 0002.)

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
cargo run --example try_client -- 127.0.0.1:7777 tenkhac01 matkhau2 "Trần Thủ Độ"   # tài khoản, mật khẩu, tên nhân vật
```

Client đăng ký, đăng nhập sai rồi đúng, Ping, vào game; chưa có nhân vật thì xem bảng lựa chọn, tạo nhân vật rồi vào game lại:

```text
← Welcome: giao thức Some(1), server Some("game-server")
← Đăng ký nguoichoi02: Ok(("nguoichoi02", "Người Chơi Thử"))
← Đăng nhập sai mật khẩu: Err("Sai tên tài khoản hoặc mật khẩu")
← Đăng nhập đúng: Ok(("nguoichoi02", "Người Chơi Thử"))
← Pong: Some(42)
← Vào game: chưa có nhân vật
← Giới Tính: Nam, Nữ
…
← Tạo nhân vật: Trần Thủ Độ (hệ 4, cấp 1)
← Nhân vật Trần Thủ Độ (hệ 4, cấp 1): HP 100/100, nội lực 50/50, EXP 0/100, Xu 0, bản đồ 1 (200, 300)
← Túi đồ 4/42 ô:
    ô 0: Bình máu nhỏ ×10
    ô 1: Bình nội lực nhỏ ×10
    ô 2: Kiếm gỗ ×1
    ô 3: Áo vải ×1
```

Tắt server, bật lại, chạy client lần nữa: đăng ký báo "Tên tài khoản đã có người dùng", vào game là có ngay nhân vật và túi đồ (đã lưu trong PostgreSQL).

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

**Khối nhân vật** (dùng trong CreateResult, CharacterInfo): `str tên, u8 mã hệ (1 Hỏa, 2 Lôi, 4 Thủy), u16 cấp, u8×6 lựa chọn (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ)`.

### Client → Server

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Hello | `u16 phiên bản giao thức` (= 1). Phải là gói đầu tiên |
| 2 | Register | `str tên đăng nhập, str mật khẩu, str nhập lại, str họ và tên, str ngày sinh (yyyy-MM-dd), str số điện thoại` |
| 3 | Login | `str tên đăng nhập, str mật khẩu` |
| 4 | Ping | `u32 số bất kỳ` |
| 5 | EnterGame | rỗng. Cần đăng nhập |
| 6 | CharacterOptions | rỗng. Cần đăng nhập |
| 7 | CreateCharacter | `str tên nhân vật, u8×6 chỉ số lựa chọn`. Cần đăng nhập |

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi`. Thành công thì kết nối coi như đã đăng nhập |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 5 | EnterResult | `u8 0`: chưa có nhân vật (client mở màn tạo nhân vật). `u8 1`: có, và server gửi tiếp CharacterInfo rồi Bag |
| 6 | CharacterOptions | `u8 số hàng` (6); mỗi hàng: `str tiêu đề, u8 số lựa chọn`; mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB` |
| 7 | CreateResult | thành công: `u8 1`, khối nhân vật; không: `u8 0, str câu báo lỗi`. Tạo xong thì client gửi EnterGame |
| 8 | CharacterInfo | khối nhân vật, rồi `u64 EXP, u64 EXP lên cấp, u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u64 Xu, u16 bản đồ, u16 x, u16 y` |
| 9 | Bag | `u8 sức chứa` (42), `u8 số ô có đồ`; mỗi ô: `u8 ô (0..41), u32 mã vật phẩm, str tên, u16 số lượng` |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |

Như trong game, server giữ bảng lựa chọn tạo nhân vật và gửi cho client (gói 6); client vẽ các hàng ‹ › theo bảng đó.

Cũng như game, không có gói để client hỏi túi đồ: server **tự gửi** CharacterInfo và cả túi (Bag) lúc vào game. Khi có thao tác làm túi đổi (dùng, nhặt, mua…), server sẽ gửi gói cập nhật phần thay đổi (chưa làm).

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- gửi gói 5–7 khi chưa đăng nhập;
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục;
- 60 giây không nhận gói nào (client nên Ping mỗi ~20 giây);
- sai mật khẩu 5 lần trong một kết nối.

## Luật

**Tài khoản** (`src/rules.rs`), cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (form đăng ký trong game, bản 1.1.1): tên đăng nhập 6–50 ký tự (chữ không dấu, số, `_`), mật khẩu 6–50, họ và tên 3–100, ngày sinh không sau hôm nay và trong 100 năm, số điện thoại chỉ chữ số. Đổi luật thì đổi cả hai bên; các ca test giống các ca của `CoreTests.cs`.

**Nhân vật** (`src/characters.rs`), cùng nội dung với `CharacterOptionSet` và `AccountRules.CheckCharacterName` bên Unity: sáu hàng Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ (bộ lựa chọn hiện là bộ tạm); tên 5–15 ký tự gồm chữ, số, dấu cách, đưa về NFC; mỗi tài khoản một nhân vật; tên không trùng trên cả server (không phân biệt hoa thường).

Nhân vật mới: cấp 1, đầy HP và nội lực, 0 EXP, 0 Xu, ở bản đồ 1 (200, 300). HP tối đa `100 + 20×(cấp−1)`, nội lực tối đa `50 + 10×(cấp−1)`, EXP lên cấp `100×cấp²`: **công thức tạm** của project, chưa theo game.

**Túi đồ** (`src/items.rs`): 42 ô như game. Danh mục vật phẩm là bộ tạm (Bình máu nhỏ, Bình nội lực nhỏ, Kiếm gỗ, Áo vải); nhân vật mới có sẵn 10 bình máu, 10 bình nội lực, kiếm gỗ, áo vải.

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking`, và số lần băm cùng lúc tối đa bằng số nhân CPU (`Shared::hashing`): nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.

## Database

`migrations/0001_accounts_characters.sql`, `0002_single_server_stats_bag.sql`:

- `accounts`: `username` (khoá), họ tên, ngày sinh, số điện thoại, `salt` 16 byte, `hash` 32 byte, số vòng băm.
- `characters`: tài khoản, tên, hệ (1/2/4), cấp, EXP, HP, nội lực, Xu, bản đồ, x, y, `appearance` 6 byte. Ràng buộc `characters_one_per_account` (một nhân vật mỗi tài khoản) và chỉ mục `characters_name` (tên không trùng, không phân biệt hoa thường). Server dựa vào hai ràng buộc này để báo đúng lỗi khi hai người tạo cùng lúc.
- `bag_items`: mỗi dòng một ô có đồ (`character_id`, `slot` 0–41, `item_id`, `qty`). Nhân vật và túi khởi đầu được thêm trong cùng một transaction.

## Cấu trúc

```text
src/
  protocol.rs    khung gói, opcode, Writer/Reader
  rules.rs       luật đăng ký, ngày tháng
  accounts.rs    băm mật khẩu, register/login
  characters.rs  bảng lựa chọn, luật tên, chỉ số theo cấp, tạo nhân vật
  items.rs       danh mục vật phẩm, sức chứa túi, túi khởi đầu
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

1. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi các gói trên; màn tạo nhân vật lấy bảng lựa chọn từ gói 6; bỏ màn Chọn máy chủ.
2. **Thao tác túi đồ**: dùng, vứt, sắp xếp; gói cập nhật túi (cả túi / một ô / thêm một món); trang bị (ô mặc trên người).
3. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback.
4. Giới hạn số kết nối và số lần đăng ký theo IP trước khi mở ra ngoài.
5. Vào thế giới: bản đồ, di chuyển, người chơi xung quanh; rồi trận đấu do server tính.
