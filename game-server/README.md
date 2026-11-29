# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Project Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Hiện có: kết nối TCP, Hello, đăng ký, đăng nhập, Ping, vào game, bảng lựa chọn tạo nhân vật, tạo nhân vật, thông tin nhân vật, túi đồ, nhiệm vụ (nói chuyện với NPC, đưa vật phẩm, đạt cấp, đến bản đồ; nhận thưởng), bản đồ với NPC và cổng, di chuyển do server kiểm (phải lại gần NPC/cổng mới dùng được, không báo cáo từ xa), quái trên bản đồ và trận đấu match-3 do server tính, vật phẩm và cửa hàng NPC, trang bị, điểm tiềm năng, kỹ năng. Lưu vào **PostgreSQL** khi có `DATABASE_URL`, không có thì lưu trong bộ nhớ (mất khi tắt). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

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
cargo run -- --data duong/dan/world.toml    # file dữ liệu thế giới khác (hoặc GAME_DATA=...); mặc định data/world.toml
cargo run -- --maps duong/dan/maps         # thư mục lưới bản đồ khác (hoặc GAME_MAPS=...); mặc định data/maps
```

Dòng đầu cho biết đang lưu ở đâu và đọc được gì: `game-server nghe TCP ở 127.0.0.1:7777 (lưu: PostgreSQL; 2 bản đồ, 3 NPC, 3 nhiệm vụ từ …/data/world.toml)`.

Thử bằng client mẫu, trong terminal khác:

```sh
cargo run --example try_client                              # 127.0.0.1:7777, tài khoản nguoichoi01 / matkhau1
cargo run --example try_client -- 127.0.0.1:7777 tenkhac01 matkhau2 "Trần Thủ Độ"   # tài khoản, mật khẩu, tên nhân vật
```

Client đăng ký, đăng nhập sai rồi đúng, Ping, vào game; chưa có nhân vật thì xem bảng lựa chọn, tạo nhân vật rồi vào game lại; sau đó thử nói chuyện từ xa (bị từ chối), rồi đi bộ đúng tốc độ tới Trưởng Làng, Thợ Rèn, Trưởng Làng (nhiệm vụ 1, mất vài giây):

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
← Nhân vật Trần Thủ Độ (hệ 4, cấp 1): HP 50/50, tiềm năng [10, 20, 10, 10], Tấn công 13, P.Thủ 10, chính xác 40, né tránh 60, chí mạng 7%, EXP 0/100, Xu 0, bản đồ 1 (200, 300)
← Túi đồ 4/42 ô:
    ô 0: Bình máu nhỏ ×10
    ô 1: Bình nội lực nhỏ ×10
    ô 2: Kiếm gỗ ×1
    ô 3: Áo vải ×1
← Nhiệm vụ 1 "Ngày Đầu Ở Làng": bước 1/3: Nói chuyện với Trưởng Làng (0/1)
→ Nói chuyện với Trưởng Làng ngay tại chỗ (chưa đi tới)
← Thông báo: Hãy lại gần Trưởng Làng để nói chuyện
→ Đi bộ tới Trưởng Làng (280, 400)
→ Nói chuyện với Trưởng Làng
← Trưởng Làng: Chào người mới! Hãy qua chào Thợ Rèn đi.
…
→ Nói chuyện với Trưởng Làng
← Trưởng Làng: Tốt lắm. Cầm lấy ít bình máu mà dùng.
← Xong nhiệm vụ "Ngày Đầu Ở Làng": 100 kinh nghiệm, 500 Xu, 5 Bình máu nhỏ
← Thông báo: Lên cấp 2!
← Nhân vật: cấp 2, EXP 50/100, Xu 500
← Túi: Bình máu nhỏ ×15, Bình nội lực nhỏ ×10, Kiếm gỗ ×1, Áo vải ×1
← Nhiệm vụ 2 "Giúp Thợ Rèn": bước 2/4: Nói chuyện với Thợ Rèn (0/1)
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
| 8 | TalkNpc | `u32 mã NPC`. Cần đã vào game (EnterGame có nhân vật). Phải đứng trong 3 ô quanh NPC |
| 9 | Move | `u16 x, u16 y`: vị trí mới. Cần đã vào game. Hợp lệ thì server không trả gì; không thì trả Position |
| 10 | UsePortal | `u32 mã cổng`. Cần đã vào game. Phải đứng trong 2 ô quanh cổng và đủ cấp |
| 11 | Challenge | `u32 mã spawn` (con quái trong gói Mobs). Phải đứng trong 3 ô quanh quái; quái sẵn sàng |
| 12 | BattleMove | `u8 r1, u8 c1, u8 r2, u8 c2`: đổi chỗ hai ô kề nhau (hàng 0 ở trên). Nước sai hay chưa tới lượt chỉ bị báo (Notice) |
| 13 | Flee | rỗng. Bỏ chạy: không thưởng |
| 14 | UseItem | `u8 ô túi`. Ngoài trận: hồi HP (bình chỉ có nội lực thì chỉ dùng trong trận). Trong trận, ở lượt mình: hồi HP/nội lực rồi mất lượt |
| 15 | Equip | `u8 ô túi`: mặc món đó (đồ cũ cùng ô trang bị về chỗ vừa trống) |
| 16 | Unequip | `u8 ô trang bị` (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền): cởi vào túi |
| 17 | AddPoints | `u8 tiềm năng (0 Cường Lực, 1 Thân Pháp, 2 Nội Lực, 3 Thể Lực), u16 số điểm` |
| 18 | OpenShop | `u32 mã NPC`. Phải đứng gần NPC có cửa hàng |
| 19 | Buy | `u32 mã NPC, u32 mã vật phẩm, u16 số lượng` (1–999). Đứng gần, đủ Xu, túi đủ chỗ |
| 20 | Sell | `u32 mã NPC, u8 ô túi, u16 số lượng`. Đứng gần NPC có cửa hàng |
| 21 | LearnSkill | `u32 mã kỹ năng`: học hoặc nâng một cấp (tốn điểm kỹ năng của cấp đó, 1–5) |
| 22 | BattleSkill | `u32 mã kỹ năng`: dùng trong trận ở lượt mình |

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi`. Thành công thì kết nối coi như đã đăng nhập |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 5 | EnterResult | `u8 0`: chưa có nhân vật (client mở màn tạo nhân vật). `u8 1`: có, và server gửi tiếp CharacterInfo, Map, Mobs, Bag, Equipment, Skills, Quests |
| 6 | CharacterOptions | `u8 số hàng` (6); mỗi hàng: `str tiêu đề, u8 số lựa chọn`; mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB` |
| 7 | CreateResult | thành công: `u8 1`, khối nhân vật; không: `u8 0, str câu báo lỗi`. Tạo xong thì client gửi EnterGame |
| 8 | CharacterInfo | khối nhân vật, rồi `u64 EXP, u64 EXP lên cấp, u32 HP, u32 HP tối đa, u64 Xu, u16 bản đồ, u16 x, u16 y, u32 điểm tiềm năng còn, u16×4 điểm đã cộng, u32 điểm kỹ năng, u32×4 tiềm năng, u32 tấn công, u32 P.Thủ, u32 chính xác, u32 né tránh, u32 chí mạng (%)`. Tiềm năng theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực, đã gồm khởi đầu của hệ, Thể Lực theo cấp và đồ. Các chỉ số đã tính cả đồ đang mặc. Nội lực không có ở đây vì không giữ qua trận |
| 9 | Bag | `u8 sức chứa` (42), `u8 số ô có đồ`; mỗi ô: `u8 ô (0..41), u32 mã vật phẩm, str tên, u16 số lượng` |
| 10 | Quests | nhiệm vụ đang làm. `u16 số nhiệm vụ`; mỗi nhiệm vụ: `u32 mã, str tên, str mô tả, u8 bước đang làm (từ 0), u32 tiến độ, u8 số bước`; mỗi bước: `str nội dung, u32 cần`. Bước đang làm bằng số bước là chờ nhận thưởng (túi đầy) |
| 11 | NpcSay | `u32 mã NPC, str tên NPC, str lời` |
| 12 | QuestDone | `u32 mã, str tên, u8 n, n × str phần thưởng` ("100 kinh nghiệm", "500 Xu", "5 Bình máu nhỏ") |
| 13 | Notice | `str thông báo` (lên cấp, túi đầy, chưa lại gần NPC, chưa đủ cấp qua cổng…) |
| 14 | Map | `u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y` (vị trí nhân vật), `u16 số NPC`, mỗi NPC: `u32 mã, str tên, u16 x, u16 y`, rồi `u16 số cổng`, mỗi cổng: `u32 mã, str tên, u16 x, u16 y`, rồi `u8 có lưới`. Có lưới (1): `u16 tileset, u16 nền xa, u16 nền gần, u16 số hàng, u16 số cột`, rồi ba lớp, mỗi lớp `hàng × cột` byte (hình ô, loại ô, lớp 3), ô 32 đơn vị (`src/layout.rs`). Client vẽ bản đồ hoàn toàn từ gói này, chỉ giữ ảnh. Gửi lúc vào game và sau khi qua cổng |
| 15 | Position | `u16 x, u16 y`: vị trí server đang giữ, khi Move bị từ chối. Client phải đưa nhân vật về đây |
| 16 | Mobs | quái của bản đồ. `u16 n`; mỗi con: `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ, u16 x, u16 y, u8 trạng thái (0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh)`. Gửi sau Map và sau mỗi trận |
| 17 | BattleStart | `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ`, khối chỉ số người chơi (`u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u32 nộ`; nội lực vào trận là 0/100), khối chỉ số quái, `u8 giây mỗi lượt, u8 ai đi trước (0 người chơi), u8×64 bàn` |
| 18 | BattleTurn | một lượt (của người chơi hoặc quái): `u8 bên (0/1), u8 r1, c1, r2, c2, u16 n, n × u8 viên mới rơi, u16×7 số viên đã ăn, u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 thêm lượt`, khối người chơi, khối quái, `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ u8×64 bàn mới], u32 CRC của bàn` |
| 19 | BattleSkip | `u8 bên`: hết giờ, bên đó mất lượt |
| 20 | BattleEnd | `u8 kết quả (0 thua, 1 thắng, 2 bỏ chạy), u64 EXP, u64 Xu, u8 n, n × {u32 mã vật phẩm, str tên, u16 số lượng}`; sau đó CharacterInfo, Bag, Quests, Mobs |
| 21 | Equipment | đồ đang mặc. `u8 n`; mỗi món: `u8 ô trang bị, u32 mã, str tên` |
| 22 | Shop | `u32 mã NPC, str tên NPC, u16 n`; mỗi món: `u32 mã, str tên, u64 giá mua, u64 giá bán lại` |
| 23 | BattleItem | dùng bình trong trận: `u8 bên, u32 mã, str tên, u32 HP hồi, u32 nội lực hồi`, khối người chơi |
| 24 | Skills | cây kỹ năng của hệ nhân vật. `u16 n`; mỗi kỹ năng: `u32 mã, str tên, u32 kỹ năng phải học trước (0 không cần), u8 cấp đã học (0 chưa học), u8 cấp tối đa, u16 cấp nhân vật cần cho cấp sau, u8 điểm kỹ năng cho cấp sau (hai số 0 khi đã tối đa), u32 nội lực tốn, u32 sát thương K, u8 dùng được trong trận, str mô tả, str mô tả cấp sau (rỗng khi tối đa)`. Nội lực, K, mô tả ở cấp đã học (chưa học: cấp 1); mô tả đúng chữ game gốc |
| 25 | BattleCast | dùng kỹ năng trong trận (bên 0 người chơi, bên 1 quái): `u8 bên, u32 mã, str tên, u8 cấp, u32 nội lực tốn, u8 cách (0 không đụng bàn, 1 phá ô, 2 biến thành kiếm lửa), u16 n, n × u8 ô (hàng × 8 + cột), u16 m, m × u8 viên mới, u16 × 7 số viên đã ăn, u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 thêm lượt`, khối người chơi, khối quái, `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ 64 byte], u32 CRC`. Client chạy lại bằng `client::replay_cast` |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |

Như trong game, server giữ bảng lựa chọn tạo nhân vật và gửi cho client (gói 6); client vẽ các hàng ‹ › theo bảng đó.

Cũng như game, không có gói để client hỏi túi đồ hay nhiệm vụ: server **tự gửi** CharacterInfo, cả túi (Bag) và nhiệm vụ (Quests) lúc vào game, và gửi lại gói nào đổi sau mỗi thao tác. Sau TalkNpc, server gửi theo thứ tự: NpcSay, QuestDone, Notice, rồi CharacterInfo, Bag, Quests (gói nào không có gì thì bỏ). Sau UsePortal: Map, rồi như trên. Hiện server gửi lại **cả** túi khi túi đổi; gói chỉ gửi phần thay đổi để sau.

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- gửi gói 5–22 khi chưa đăng nhập, hoặc gói 8–22 khi chưa vào game;
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục;
- 60 giây không nhận gói nào (client nên Ping mỗi ~20 giây);
- sai mật khẩu 5 lần trong một kết nối.

## Luật

**Tài khoản** (`src/rules.rs`), cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (form đăng ký trong game, bản 1.1.1): tên đăng nhập 6–50 ký tự (chữ không dấu, số, `_`), mật khẩu 6–50, họ và tên 3–100, ngày sinh không sau hôm nay và trong 100 năm, số điện thoại chỉ chữ số. Đổi luật thì đổi cả hai bên; các ca test giống các ca của `CoreTests.cs`.

**Nhân vật** (`src/characters.rs`), cùng nội dung với `CharacterOptionSet` và `AccountRules.CheckCharacterName` bên Unity: sáu hàng Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ (bộ lựa chọn hiện là bộ tạm); tên 5–15 ký tự gồm chữ, số, dấu cách, đưa về NFC; mỗi tài khoản một nhân vật; tên không trùng trên cả server (không phân biệt hoa thường).

Nhân vật mới: cấp 1, đầy HP (theo hệ, xem [Chỉ số](#chỉ-số-theo-hệ)), 0 EXP, 0 Xu, ở chỗ xuất hiện trong `data/world.toml`. **EXP lên cấp theo bảng mốc của game gốc** (`level_exp` trong `data/world.toml`): 249 cặp lấy từ gói kết thúc trận cộng cấp 1, 2 từ hồ sơ nhân vật. Cấp 1 cần 50, cấp 2 cần 100, cấp 3 cần 150, cấp 21 cần 2.041; cấp tối đa 251. EXP lưu trong cấp hiện tại (gói CharacterInfo gửi EXP trong cấp và EXP cần để qua cấp).

Lên cấp: EXP dư chuyển sang cấp sau, có thể lên nhiều cấp một lúc; mỗi cấp được 4 điểm tiềm năng, 1 điểm kỹ năng, Thể Lực tự +1; lên cấp thì hồi đầy HP.

**Túi đồ** (`src/items.rs`): 42 ô như game. Nhân vật mới có sẵn `start_items` (bộ mẫu: 10 bình máu, 10 bình nội lực, kiếm gỗ, áo vải).

Thêm đồ vào túi: dồn vào ô cùng loại còn chỗ (bình máu xếp tới 99), rồi sang ô trống nhỏ nhất; không đủ chỗ cho tất cả thì không thêm gì.

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking`, và số lần băm cùng lúc tối đa bằng số nhân CPU (`Shared::hashing`): nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.

## Thế giới: bản đồ, NPC, cổng, di chuyển

Nội dung ở **`data/world.toml`** (`src/world.rs`), không ở database và không ở code: điểm xuất hiện của nhân vật mới, bản đồ (kích thước), NPC (bản đồ, x, y), cổng (chỗ đứng, chỗ đến, cấp tối thiểu), quái, nhiệm vụ. Bộ hiện có là bộ mẫu của project: 2 bản đồ (Làng Khởi Đầu, Rừng Tre), 4 NPC, 2 cổng, 5 con quái, 3 nhiệm vụ. Database chỉ lưu nhân vật đang ở bản đồ nào, toạ độ nào. Sửa file rồi khởi động lại server; muốn dùng file khác thì `--data`.

**Lưới ô của bản đồ** ở `data/maps/` (`src/layout.rs`): mỗi file `<mã gốc>.bin` là lưới một bản đồ của game gốc (tileset, hai ảnh nền, ba lớp ô), xuất từ gói `s2c/11` đã bắt bằng `npm run export:maps` (13 bản đồ: M1, M4, M7, M8, M11, M12, M15, M18–M21, M24, M25). `data/maps/maps.toml` gán lưới cho bản đồ của `world.toml` (hiện `1 = "M1"`). Server gửi lưới trong gói Map; client không giữ dữ liệu bản đồ, chỉ giữ ảnh. Lưới chỉ để vẽ: đi lại vẫn kiểm theo `width`/`height` của `world.toml` (bản đồ 1 hiện 1600 × 800, còn lưới M1 rộng 4992 × 736), và chưa có va chạm theo loại ô.

```toml
start = { map = 1, x = 200, y = 400 }       # chỗ nhân vật mới xuất hiện

[[map]]
id = 1
name = "Làng Khởi Đầu"
width = 1600                                # toạ độ hợp lệ 0 ≤ x < 1600, 0 ≤ y < 800
height = 800

[[npc]]
id = 1
name = "Trưởng Làng"
map = 1
x = 320
y = 400

[[portal]]
id = 1
name = "Đường ra Rừng Tre"
map = 1
x = 1568
y = 400
to_map = 2                                  # sang bản đồ 2 ở (96, 400)
to_x = 96
to_y = 400
min_level = 3
```

Toạ độ là đơn vị server, 32 đơn vị = 1 ô lưới (như game).

**Không có báo cáo từ xa.** Server tự giữ vị trí nhân vật; mọi việc cần đứng gần đều tính theo vị trí đó, không theo vị trí client khai:

| Việc | Điều kiện |
|---|---|
| Nói chuyện với NPC (TalkNpc), kể cả báo cáo, đưa vật phẩm, nhận thưởng | cùng bản đồ, cách NPC tối đa 3 ô (96) |
| Qua cổng (UsePortal) | cùng bản đồ, cách cổng tối đa 2 ô (64), đủ `min_level` |
| Đổi bản đồ | chỉ qua cổng |

**Kiểm tra di chuyển** (`src/movement.rs`). Client gửi Move với vị trí mới; server chỉ nhận khi:

- vị trí nằm trong bản đồ;
- quãng đường từ lần trước không quá `tốc độ × thời gian + 32`. Tốc độ 160 đơn vị/giây (5 ô/giây, tạm); thời gian tính tối đa 1 giây, nên đứng yên lâu rồi nhảy xa vẫn bị chặn. Client đang đi phải gửi Move ít nhất mỗi giây.

Không hợp lệ thì server giữ vị trí cũ và gửi Position. Vị trí được lưu vào database khi nói chuyện, qua cổng, đổi tài khoản và thoát.

Chưa có: ô cấm (tường, vực) nên chưa chặn đi xuyên vật cản; dữ liệu lưới ô của bản đồ; người chơi khác và quái trên bản đồ.

## Trận đấu

Luật bàn cờ ở `src/match3.rs`, chép từ `games/Assets/Games/Core/Match3` (C#) cùng các ca test, để client và server tính giống nhau: bàn 8×8; đổi hai ô kề nhau tạo đoạn ≥ 3; mọi đoạn bị xoá cùng lúc; kiếm lửa bị ăn thì nổ 3×3 (nổ lan); viên rơi xuống; lấp từng cột trái sang phải, từ dưới lên; lặp tới hết đoạn; có đoạn ≥ 4 thì đi tiếp. Hết nước thì server xếp lại bàn.

Trận (`src/battle.rs`, nối gói tin ở `src/server/fight.rs`) **do server tính**: server giữ bàn và bộ sinh số, kiểm từng nước đi, sinh viên mới, chạy AI quái, tính sát thương. Client chỉ gửi nước đi. Mỗi BattleTurn mang danh sách viên mới đã rơi và CRC của bàn: client chạy lại lượt đó bằng `ListRefill` rồi so CRC (`client::replay` trong Rust; `BoardHash.Crc32` bên C#).

Công thức là số đo trên game gốc (F2, 1033 trận đã ghi; [07-auto-battle](../docs/app/events/07-auto-battle.md#công-thức-sát-thương)):

| Viên | Hiệu quả (cho bên vừa đi) |
|---|---|
| kiếm, kiếm lửa | `n` kiếm gây `n × H / 3` (làm tròn, ít nhất 1), `H` là đòn 3 kiếm dưới đây. Có thể **hụt** (cả đòn gây 0) hay **chí mạng** (× 1,5); nộ đầy thì gấp đôi rồi nộ về 0 |
| tim | hồi `heart` HP mỗi viên (người chơi: 0,35/3 × Thể Lực) |
| âm dương | thêm `yin` nội lực mỗi viên (người chơi: 1,86/3 × √Nội Lực), tới 100 |
| đào | thêm `peach` nộ mỗi viên (người chơi: (12,4 + Cường Lực / 10,3) / 3), tối đa 100 |
| giọt nước, sao, vàng | chỉ người chơi: 2 EXP, 4 EXP, 2 Xu mỗi viên, nhận khi thắng |

```text
Đòn 3 kiếm  H = Tấn công × (1 + 0,0175 × (cấp bên đánh − cấp bên bị đánh)) × 200 / (200 + P.Thủ bên bị đánh)
Hụt         1 / (1 + e^(−(Né tránh bên bị đánh − Chính xác bên đánh) / 130))
Chí mạng    xác suất = Chí mạng %, sát thương × 1,5 (quái mặc định 0%: game gốc không thấy quái chí mạng)
Kỹ năng     H × (3 + S) / 3 + K (S kiếm bị phá hay rơi theo chuỗi; K = damage); nộ đầy thì phần kiếm gấp đôi; không hụt
```

Viên bị nổ cũng tính cho bên vừa đi. Ví dụ đo được: Tấn công 160 cấp 34 đánh quái cấp 31 có P.Thủ 24 thì đòn 3 kiếm là 150 (test `hit3_matches_the_measured_hits`). Các hệ số nằm trong `[battle]` (`level_gap`, `defense_k`, `miss_scale`, `crit_multiplier`). Quái chọn nước theo trọng số `ai` (như `MobAi` bên C#).

**Quái dùng kỹ năng** (`Battle::mob_turn`), như game gốc. Đo trên 45.135 lượt quái đủ nội lực, bộ F3 ([07-auto-battle](../docs/app/events/07-auto-battle.md#quái-dùng-kỹ-năng-2911)):
- Ở lượt của quái, nếu có kỹ năng đủ nội lực thì quái dùng kỹ năng với xác suất `mob_skill_chance` (50%). Tỉ lệ này như nhau ở mọi mức nội lực, mọi cấp quái, cả boss.
- Quái bốc đều một kỹ năng trong số đủ nội lực. Có 25–49 nội lực thì chỉ dùng được kỹ năng gốc; từ 50 thì có thêm kỹ năng 50 nội lực.
- Không dùng kỹ năng thì quái đổi viên.
- Kỹ năng của quái phá quân, đánh như của người chơi ([Kỹ năng](#kỹ-năng)). Cấp kỹ năng là `mob_skill_level` (1): quái game gốc từ cấp 7 tới cấp 105, cả boss, đều đánh `W × (3 + S) + 11`.
- Kỹ năng của quái là `skills` nếu khai, không thì mọi kỹ năng cùng hệ với quái; bỏ 4 kỹ năng server chưa làm được hiệu ứng.
- Server gửi BattleCast với bên 1.

- **Lượt**: người chơi đi trước, mỗi lượt `turn_secs` giây (30). Hết giờ thì mất lượt (BattleSkip) và quái đi.
- **Hết trận**: HP một bên về 0. Bỏ chạy: giữ HP lúc đó, không thưởng.
  - **Thắng:** EXP, Xu, đồ rơi theo xác suất (túi đầy thì mất món đó, có báo), tiến độ bước nhiệm vụ diệt quái. Cách tính như game gốc, đo trên 66.807 trận thắng (bộ F3, 01–22/11):

    ```text
    d   = cấp mình − cấp quái
    EXP = EXP gốc của quái × f(d) + 2 × giọt nước + 4 × sao      (phần sao, giọt không đổi theo cấp)
    f(d)= 1 − 1% × d khi d > 0;  1 + 2,5% × min(−d, 8) khi d ≤ 0
    Xu  = 2 × thỏi vàng                                           (quái không cho Xu gốc)
    d > 20: không được EXP, Xu nào                               (2.847/2.847 trận ở d = 21 đều 0)
    EXP gốc (quái không khai exp) = round(1,113 × cấp quái^1,522) (cấp 10: 37, cấp 46: 378, cấp 95: 1.141)
    ```

    EXP gốc khớp trong ±5% với 38 loại quái cấp 7–95. Khi khớp phải trừ các trận có vật phẩm x2 EXP (nhân đôi cả EXP gốc lẫn sao, giọt; Xu không đổi). Server chưa có x2.
  - **Thua:** như game gốc, **hồi đầy HP** (243/259 trận ngay sau trận thua bắt đầu đầy HP) và **mất EXP** theo cấp: `round(0,615 × cấp^1,36)`, kèm Notice "Thua trận, mất N kinh nghiệm". Công thức khớp 245 dòng nhật ký của game (cấp 15 mất 25, cấp 22 mất 41, cấp 40 mất 93, cấp 115 mất 391; lệch tối đa 1) và không phụ thuộc quái. Không xuống cấp: EXP trong cấp không âm.
- **HP mang qua trận** (vào trận với HP đang có, hết trận lưu lại). **Nội lực thì không**: vào trận là 0/100 (100 = 4 thành), hết trận là mất, như game gốc. Nộ cũng bắt đầu từ 0.
- **Thoát hay mất kết nối giữa trận** tính là bỏ chạy: thả quái, lưu HP, vị trí.
- Đang trong trận thì không đi lại, nói chuyện, qua cổng, vào game lại hay thách đấu con khác (server báo "Đang trong trận").
- Kết quả trận (HP, EXP, cấp, Xu, đồ rơi, nhiệm vụ) lưu trong một transaction như mọi thao tác khác.

**Quái trên bản đồ**: mỗi `[[spawn]]` là một con đứng ở (x, y). Một con chỉ một người đánh một lúc; bị đánh thắng thì biến mất `respawn_secs` giây (thua hay bỏ chạy thì sẵn sàng ngay). Trạng thái quái giữ trong bộ nhớ server (`src/mobs.rs`), tắt server thì mọi con hồi sinh.

```toml
[[mob]]
id = 1
name = "Lợn Rừng"
level = 1
element = 1           # hệ, chỉ để hiện (game gốc không có luật khắc hệ nào đo được)
hp = 50
attack = 7            # Tấn công, P.Thủ: tính như của người chơi
defense = 5
accuracy = 260        # chính xác, né tránh (quái game gốc: né tránh −400…−130)
evasion = -350
heart = 4.4           # HP mỗi viên tim; yin, peach: nội lực, nộ mỗi viên
# exp: EXP gốc khi thắng; không khai thì theo cấp. xu mặc định 0. boss = true: AI của boss.
# ai = { piece = [...], extra_turn = ..., first_found = ... }: không khai thì theo bậc cấp
drops = [{ item = 1, qty = 1, chance = 0.3 }]

[[spawn]]
id = 1
mob = 1
map = 2
x = 800
y = 400
respawn_secs = 10

[battle]              # không khai thì dùng mặc định (số đo F2)
turn_secs = 30
level_gap = 0.0175
```

**Hai quái mẫu** (tên do project đặt) theo thang quái thật cấp thấp trong các trận đã ghi:
- Gà Điên cấp 1 có 50 HP; Heo Mọi cấp 7 có 146 HP; Kẻ Gây Rối cấp 7 có Tấn công 18, P.Thủ 10.
- Tim ~4,4, đào ~4,5, âm dương ~2,5 mỗi viên.
- EXP gốc theo cấp (công thức trên), AI theo bậc cấp như dưới, kỹ năng là cả cây kỹ năng cùng hệ (ở cấp 1).

**Quái khôn theo cấp** (`Catalog::mob_ai`): quái không khai `ai` chọn nước theo bậc cấp `[[ai_tier]]`, boss (`boss = true`) theo `ai_boss`. Trọng số mặc định fit trên 626.043 nước đổi viên của quái trong 78.625 trận của game gốc (`npm run mob-ai`, [07-auto-battle](../docs/app/events/07-auto-battle.md#quái-khôn-theo-cấp-boss-khôn-nhất-2811)):

| Bậc | Cấp quái | Kiếm | Tim | Thêm lượt | Độ khôn đo được |
|---|---|---:|---:|---:|---:|
| 1 | ≤ 29 | 0,54 | 0,43 | 1,47 | 42% |
| 2 | 30–46 | 0,58 | 0,45 | 1,86 | 52% |
| 3 | 47–83 | 0,83 | 0,64 | 2,39 | 64% |
| 4 | ≥ 84 | 1,30 | 0,99 | 3,70 | 79% |
| boss | mọi cấp | 1,56 | 1,12 | 4,20 | 84% |

Mô phỏng 1000 trận mỗi ô, nhân vật cấp 1 chưa cộng điểm, chọn nước khôn và dùng kỹ năng 25 nội lực ngay khi đủ:

| Quái | Hỏa | Lôi | Thủy | Quái dùng kỹ năng mỗi trận |
|---|---:|---:|---:|---:|
| Lợn Rừng (cấp 1) | 99% | 68% | 91% | 0,2–0,8 |
| Sói Xám (cấp 3) | 83% | 13% | 45% | 0,5–1,0 |

Lôi yếu nhất ở cấp 1 vì Tấn công khởi đầu chỉ 9, như game gốc. Nếu quái không dùng kỹ năng thì Lôi thắng Lợn Rừng 95%, Sói Xám 42%. Chưa có: đánh boss nhiều người.

## Vật phẩm, trang bị, chỉ số, cửa hàng

Tất cả nằm trong `data/world.toml`: `[[item]]` (vật phẩm), `shop` của NPC, `[character]` và `[[element]]` (công thức chỉ số), `start_items` (túi khởi đầu). Logic ở `src/inventory.rs` và `src/stats.rs`.

```toml
[[item]]
id = 1
name = "Bình máu nhỏ"
stack = 99            # số lượng tối đa một ô
price = 20            # giá mua ở cửa hàng
sell = 5              # cửa hàng mua lại (0 là không bán được)
use = { hp = 50 }

[[item]]
id = 3
name = "Kiếm gỗ"
price = 100
sell = 25
equip = { slot = "weapon", level = 1, attack = 2 }
# slot: weapon, armor, hat, shoes, ring, necklace. Cộng tiềm năng: power, agility, inner, vitality.
# Cộng thẳng: attack, defense, hp, accuracy, evasion, crit (như các mã chỉ số của đồ trong game).

[[npc]]
id = 2
name = "Thợ Rèn"
...
shop = [3, 4, 5, 6]   # NPC có shop thì bán các món này và mua lại đồ của người chơi
```

<a id="chỉ-số-theo-hệ"></a>

**Chỉ số** (`stats.rs`) không lưu mà tính mỗi lần, nên đổi công thức hay chỉ số đồ là mọi nhân vật đổi theo. Công thức đo trên game gốc (F2; khớp lại trên 78 lần chụp chỉ số của 6 nhân vật trong `app/cllt.db`; [12-skills-items](../docs/app/events/12-skills-items.md#chỉ-số-theo-tiềm-năng)). Bốn tiềm năng: **Cường Lực, Thân Pháp, Nội Lực, Thể Lực** (đã gồm phần đồ cộng):

| Chỉ số | Hỏa | Thủy | Lôi |
|---|---|---|---|
| Tiềm năng ở cấp 1 | 20, 10, 10, 10 | 10, 20, 10, 10 | 10, 10, 20, 10 |
| Tấn công | Cường Lực | ⌊1,3 × Nội Lực⌋ | ⌊0,8 × Thân Pháp + 0,15625 × Cường Lực⌋ |
| HP tối đa | 6 × Thể Lực | 5 × Thể Lực | 4 × Thể Lực |
| P.Thủ | ⌊Thân Pháp / 2⌋ | như Hỏa | như Hỏa |
| Chính xác | 3 × Thân Pháp | 2 × Thân Pháp | 3 × Thân Pháp |
| Né tránh | 2 × Thân Pháp | 3 × Thân Pháp | ⌊1,5 × Thân Pháp⌋ |
| Chí mạng (%) | ⌊5 + Thân Pháp / 8⌋ | như Hỏa | như Hỏa |

Mỗi chỉ số cộng thêm phần đồ cộng thẳng. Phần riêng của hệ ở `[[element]]`, phần chung ở `[character]`. Độ khớp trên 78 lần chụp: Chính xác, Né tránh, HP, Chí mạng khớp hết; Tấn công lệch 3/78 (lúc đồ đổi giữa chừng); P.Thủ lệch 1/78. Tấn công Lôi khớp 36/36 (công thức F2 cũ `0,8125 × Thân Pháp + 3,5` sai ở Thân Pháp nhỏ: nhân vật Lôi cấp 3 có Tấn công 9, công thức cũ ra 12). Chí mạng Hỏa là `/8` (F2 ghi `/9`, sai ở Thân Pháp 16). Test `matches_the_measured_characters` và `lightning_matches_the_measured_character_and_gear_adds_up` dùng các mẫu này. Game gốc không có luật khắc hệ nào đo được, nên server cũng không có; quái hệ Thủy chỉ có Tấn công cao hơn quái cùng cấp.

- **Điểm**: mỗi lần lên cấp nhận 4 điểm tiềm năng, 1 điểm kỹ năng, Thể Lực tự +1; lên cấp thì hồi đầy HP. Gợi ý của game: cộng vào chỉ số chính của hệ (Hỏa Cường Lực, Lôi Thân Pháp, Thủy Nội Lực); Nội Lực còn giúp âm dương nạp nhanh hơn, Thể Lực thêm HP và lượng máu tim hồi.
- **Dùng vật phẩm**: chỉ món có `use`; hồi tới mức tối đa, HP đã đầy thì báo và không mất bình. Bình nội lực chỉ dùng trong trận. Trong trận: ở lượt mình, dùng xong mất lượt.
- **Mặc đồ**: đủ cấp; ô trang bị đang có đồ thì đồ cũ về đúng ô túi vừa trống. Cởi đồ cần một ô trống. Cởi đồ làm HP tối đa giảm thì HP bị giới hạn lại (vào game cũng vậy, khi công thức đổi).
- **Cửa hàng**: phải đứng gần NPC (3 ô), như nói chuyện. Mua cần đủ Xu và túi đủ chỗ; bán theo giá `sell`.
- Không mặc/cởi đồ, cộng điểm, học kỹ năng, mua bán khi đang trong trận.

## Kỹ năng

Đủ **27 kỹ năng của game gốc**: 3 cây Hỏa, Lôi, Thủy, mỗi cây 9 kỹ năng, mỗi kỹ năng 20 cấp. Dữ liệu là gói `s2c/30` bắt từ game (`data/skills.json` ở gốc repo, [12-skills-items](../docs/app/events/12-skills-items.md#bảng-kỹ-năng-s2c30)). Các khối `[[skill]]` trong `data/world.toml` sinh bằng `python3 tools/skills-to-toml.py`.

**Học như game gốc** (`inventory::learn_skill`):
- chỉ học kỹ năng đúng hệ, và phải học kỹ năng đứng trước trong cây (`requires`);
- mỗi cấp cần một cấp nhân vật (`level`; kỹ năng gốc: 2, 7, 12… tới 97) và tốn số điểm kỹ năng của cấp đó (`points`; kỹ năng gốc 1 điểm ở cấp 1–10, 2 điểm ở cấp 11–20; nhánh sau 2–5 điểm);
- tối đa 20 cấp.

```toml
[[skill]]
id = 1000
name = "Hỏa Cầu Thuật"
element = 1                     # 1 Hỏa, 2 Lôi, 4 Thủy, 0 mọi hệ
max_level = 20
points = [1, 1, ..., 2]         # mỗi số: một số cho mọi cấp, hoặc mảng max_level số (cấp 1 trước)
level = [2, 7, ..., 97]         # cấp nhân vật cần cho từng cấp
mp = 25                         # nội lực mỗi lần dùng (25 = 1 thành)
damage = [11, 19, ..., 168]     # K
areas = { width = 2, height = 2, min = [1, ...], max = [2, ...] }   # phá 1–2 vùng 2×2
# requires = 1000: kỹ năng phải học trước. Cách tác động khác: random = { min, max } (quân ngẫu nhiên), rows, cols
# (hàng ngang, dọc), fire = { min, max } (biến thành kiếm lửa); keep_turn: % đi tiếp; heal, heal_percent: hồi máu.
# buff, weaken, drain, sap: hiệu ứng nhiều lượt và có tỉ lệ, chỉ có trong dữ liệu và câu mô tả.
```

**Trong trận**, ở lượt mình: tốn nội lực, tác động lên bàn, rồi bàn rơi như sau một nước đi (BattleCast). Quái cũng dùng kỹ năng ([Trận đấu](#trận-đấu)). Luật đo trên game gốc (bộ F3, [07-auto-battle](../docs/app/events/07-auto-battle.md#kỹ-năng-phá-quân-2911)):
- **Mọi viên bị phá hay rơi theo chuỗi tính như viên ăn được.** Âm dương cho nội lực, tim hồi máu, đào thêm nộ, giọt nước, sao, vàng cho EXP, Xu. Kiếm lửa bị phá cũng nổ 3×3.
- **Kỹ năng có K đánh `W × (3 + số kiếm ăn được) + K`.** Số kiếm gồm cả kiếm bị phá và kiếm rơi theo chuỗi. Nộ đầy thì phần kiếm gấp đôi. Không hụt, không chí mạng.
- **Kỹ năng không có K** (Hỏa Kiếm Thuật) không tự đánh. Kiếm rơi theo chuỗi sau nó đánh như nước đi thường: có thể hụt hay chí mạng.
- **Cách chọn ô:**
  - phá vùng: số vùng bốc đều trong khoảng; mỗi vùng tính từ góc trên trái và nằm trọn trong bàn; các góc khác nhau, bốc đều, nên vùng có thể chồng nhau;
  - phá quân ngẫu nhiên: số quân bốc đều trong khoảng, các ô khác nhau;
  - phá hàng ngang hay hàng dọc: các hàng khác nhau, bốc đều;
  - kiếm lửa: biến quân thường (không phải viên đặc biệt) thành kiếm lửa.
- **"Vùng 3x4" là 3 cột × 4 hàng.**
- **Được đi tiếp** khi chuỗi rơi có đoạn ≥ 4, hoặc trúng `keep_turn`% (Hỏa Kiếm Thuật 51–60%).
- Hồi `heal_percent`% HP tối đa (Hàn Lưu Thánh Thủy 11–30%).

Server làm được hiệu ứng chính của 23 kỹ năng. Còn 4 kỹ năng chỉ tăng chỉ số hay triệt tiêu năng lượng (Đại Lực Công 1002, Kim Cang Hộ Thể 2001, Lôi Thần Nhập Thể 2002, Độc Thủy Ám Thuật 4002): vẫn học được, nhưng dùng trong trận thì server báo "chưa dùng được trong trận"; quái cũng bỏ qua các kỹ năng này. Phần có tỉ lệ của bốn kỹ năng khác (hút máu 1005, 2005, 4005; giảm phòng thủ 2004) cũng chưa có, nhưng phần sát thương thì có.

Database: migration `0006_original_skills.sql` xoá 6 kỹ năng mẫu cũ (mã 1–6) và trả lại điểm kỹ năng đã dùng cho chúng.

## Nhiệm vụ

Nhiệm vụ cũng nằm trong `data/world.toml`. Bộ hiện có là chuỗi mẫu 3 nhiệm vụ của project.

```toml
[[quest]]
id = 2
name = "Giúp Thợ Rèn"
giver = 2                                  # NPC giao nhiệm vụ
requires = { level = 2, quest = 1 }        # tự nhận khi đủ cấp 2 và đã xong nhiệm vụ 1
steps = [
  { kind = "level", level = 2, text = "Đạt cấp độ 2" },
  { kind = "talk", npc = 2, text = "Nói chuyện với Thợ Rèn", say = "…" },
  { kind = "give", npc = 2, item = 1, count = 5, text = "Đưa 5 Bình máu nhỏ cho Thợ Rèn" },
  { kind = "talk", npc = 1, text = "Báo cáo với Trưởng Làng" },
]
reward = { exp = 400, xu = 800, items = [[2, 5]] }   # [mã vật phẩm, số lượng]
```

| Loại bước | Xong khi | Đã chạy được |
|---|---|---|
| `level` | nhân vật đạt cấp `level` (tự bỏ qua nếu đã đủ) | có |
| `talk` | nói chuyện với NPC `npc` | có |
| `give` | nói chuyện với NPC `npc` khi trong túi có đủ `count` món `item`; số đó bị trừ | có |
| `kill` | thắng `count` trận với quái `mob` | có |
| `reach` | vào bản đồ `map` qua cổng (tự bỏ qua nếu đang ở đó) | có |

**Kiểm tra lúc khởi động.** Server đọc file và liệt kê mọi chỗ sai rồi không chạy: mã trùng, điểm xuất hiện/NPC/cổng nằm ngoài bản đồ, cổng dẫn tới bản đồ không có, NPC/quái/bản đồ/vật phẩm không có, NPC ở bản đồ không có, nhiệm vụ yêu cầu nhiệm vụ không có hoặc yêu cầu nhau thành vòng, bước thiếu `text`, `count` bằng 0, trường lạ (gõ sai tên trường cũng bị bắt), chữ quá dài (tên tối đa 100 ký tự, `text`/`say` 500, mô tả 2000), quá 50 bước hay quá 20 vật phẩm thưởng một nhiệm vụ (để mỗi gói gửi xuống nằm gọn trong một khung 64 KB). Hệ: phải có đủ ba hệ 1, 2, 4 trong `[[element]]`; kỹ năng và quái chỉ dùng hệ có (hoặc 0). Số quá lớn cũng bị từ chối, để chỉ số không tràn và vừa cột database: mã vật phẩm/kỹ năng/nhiệm vụ tối đa 2147483647; HP, tấn công, phòng thủ, chính xác, né tránh, sát thương, hồi máu và các hệ số `[character]`, `[[element]]`, `[battle]` tối đa 1000000 (`VALUE_MAX`; hệ số thực phải không âm); giá, EXP, Xu thưởng tối đa 10^12 (`XU_MAX`). Ví dụ:

```text
Dữ liệu thế giới sai, server không chạy.
data/world.toml:
nhiệm vụ 1, bước 2: NPC 9 không có
nhiệm vụ 3: nhiệm vụ yêu cầu 7 không có
```

**Cách tính** (`src/quests.rs`). Server quyết định hết; client chỉ báo việc mình làm (TalkNpc, UsePortal), không bao giờ báo "đã xong".

1. Mỗi sự kiện (nói chuyện, thắng trận, vào bản đồ) đi qua các nhiệm vụ đang làm: bước hiện tại khớp thì cộng tiến độ, đủ thì sang bước sau.
2. Bước đã thoả sẵn (`level` đủ cấp, `reach` đang ở bản đồ đó) được bỏ qua ngay.
3. Hết bước thì trả thưởng: EXP (có thể lên cấp), Xu, đồ vào túi. Túi không đủ chỗ thì nhiệm vụ chờ nhận thưởng, server báo "Túi đầy…"; dọn túi rồi nói chuyện với NPC giao nhiệm vụ để nhận.
4. Sau đó tự nhận các nhiệm vụ vừa đủ điều kiện (cấp, nhiệm vụ trước), lặp tới khi không còn gì đổi.
5. Nói chuyện với NPC thì phải đứng gần NPC (xem bảng ở mục Thế giới). Game gốc không kiểm, nên bot gửi gói từ xa vẫn được; ở đây không.

Mỗi thao tác chạy trong `Store::update_player`: đọc nhân vật, túi, tiến độ nhiệm vụ, xử lý, rồi lưu phần đã đổi **trong một transaction**, có khoá dòng nhân vật (`SELECT … FOR UPDATE`). Hai kết nối cùng tài khoản trả nhiệm vụ cùng lúc thì chỉ một bên nhận thưởng (có test).

## Database

`migrations/0001_accounts_characters.sql` … `0005_element_stats.sql`:

- `accounts`: `username` (khoá), họ tên, ngày sinh, số điện thoại, `salt` 16 byte, `hash` 32 byte, số vòng băm.
- `characters`: tài khoản, tên, hệ (1/2/4), cấp, EXP, HP, Xu, bản đồ, x, y, `appearance` 6 byte. Ràng buộc `characters_one_per_account` (một nhân vật mỗi tài khoản) và chỉ mục `characters_name` (tên không trùng, không phân biệt hoa thường). Server dựa vào hai ràng buộc này để báo đúng lỗi khi hai người tạo cùng lúc.
- `bag_items`: mỗi dòng một ô có đồ (`character_id`, `slot` 0–41, `item_id`, `qty`). Nhân vật và túi khởi đầu được thêm trong cùng một transaction.
- `characters` (0004): thêm điểm tiềm năng chưa cộng, điểm kỹ năng, điểm đã cộng vào 4 chỉ số. Nhân vật có trước được bù điểm của các cấp đã lên.
- `characters` (0005): 4 tiềm năng thành `p_power`, `p_agility`, `p_inner`, `p_vitality` (Cường Lực, Thân Pháp, Nội Lực, Thể Lực); điểm đã cộng được trả lại hết (`points = 4 × (cấp − 1)`) vì ý nghĩa đổi; bỏ cột `mp` (nội lực không giữ qua trận).
- `equipment`: đồ đang mặc (`character_id`, `slot` 0–5, `item_id`).
- `character_skills`: kỹ năng đã học (`character_id`, `skill_id`, `level`).
- `character_quests`: tiến độ nhiệm vụ (`character_id`, `quest_id`, `step`, `progress`, `done`). Chỉ lưu tiến độ; nội dung nhiệm vụ ở `data/world.toml`.

## Cấu trúc

```text
src/
  protocol.rs    khung gói, opcode, Writer/Reader
  rules.rs       luật đăng ký, ngày tháng
  accounts.rs    băm mật khẩu, register/login
  characters.rs  bảng lựa chọn, luật tên, chỉ số theo cấp, tạo nhân vật
  items.rs       túi 42 ô: thêm (xếp chồng), trừ, lấy theo ô
  stats.rs       chỉ số tính từ hệ, cấp, điểm, đồ đang mặc (công thức F2 của game gốc)
  inventory.rs   dùng vật phẩm, mặc/cởi đồ, cộng điểm, học kỹ năng, mua/bán ở cửa hàng
  world.rs       đọc và kiểm tra data/world.toml (bản đồ, NPC, cổng, quái, vật phẩm, kỹ năng, nhiệm vụ), khoảng cách
  movement.rs    kiểm tra bước đi (tốc độ)
  match3.rs      luật bàn cờ (cả phá ô của kỹ năng), AI quái (chép từ C#)
  battle.rs      trận đấu: lượt, sát thương, hụt, chí mạng, hiệu quả các viên, kỹ năng (chọn ô, phá quân, kiếm lửa), thắng thua
  mobs.rs        trạng thái quái trên bản đồ (đang bị đánh, chờ hồi sinh)
  rng.rs         bộ sinh số có seed
  quests.rs      xử lý sự kiện nhiệm vụ, trả thưởng
  store.rs       trait Store (async), MemoryStore
  pg.rs          PgStore (sqlx), chạy migration
  server/mod.rs  nhận kết nối (task đọc gói riêng, đồng hồ lượt), xử lý từng gói; server::client dựng/đọc gói cho test và client thử
  server/fight.rs  thách đấu, nước đi, lượt quái, hết giờ, bỏ chạy, hết trận
  main.rs        đọc địa chỉ và DATABASE_URL, chỉ cho loopback, Ctrl+C để dừng
data/world.toml  bản đồ, NPC, cổng, quái, vật phẩm, kỹ năng, nhiệm vụ, công thức
migrations/      SQL tạo bảng
tools/skills-to-toml.py  sinh các khối [[skill]] từ data/skills.json (gói s2c/30 của game gốc)
examples/try_client.rs
tests/tcp.rs     chạy server thật trên cổng ngẫu nhiên, nói chuyện qua TCP (bộ nhớ, và PostgreSQL khi có TEST_DATABASE_URL)
docker-compose.yml, .env.example
```

## Việc tiếp theo

Danh sách đầy đủ cho cả Unity và server, xếp theo thứ tự nên làm: [docs/remake/roadmap.md](../docs/remake/roadmap.md). Phần của server:

1. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi các gói trên; màn tạo nhân vật lấy bảng lựa chọn từ gói 6; bỏ màn Chọn máy chủ.
2. **Túi đồ**: vứt, sắp xếp; gói cập nhật túi chỉ gửi phần đổi; độ bền đồ, nâng cấp, chế tạo.
3. **Nhiệm vụ**: nhiệm vụ hằng ngày (số lượt mỗi ngày, reset 0 giờ); trang quản trị (xem, sửa nhiệm vụ; xem người chơi kẹt ở bước nào).
4. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback.
5. Giới hạn số kết nối và số lần đăng ký theo IP trước khi mở ra ngoài.
6. Thế giới: lưới ô và ô cấm của bản đồ (chặn đi xuyên tường), người chơi xung quanh.
7. Mỗi nhân vật chỉ một kết nối trong game: vào game ở máy khác thì đẩy kết nối cũ ra (hiện hai kết nối cùng lúc vẫn được, transaction giữ cho dữ liệu không hỏng, nhưng vị trí lưu theo kết nối thoát sau).
8. Trận đấu: hiệu ứng nhiều lượt và có tỉ lệ của kỹ năng (tăng tấn công, phòng thủ, né tránh; giảm phòng thủ; hút máu; triệt tiêu năng lượng), boss nhiều người đánh, vật phẩm x2 EXP. Client Unity cần chạy lại BattleCast (phá ô, kiếm lửa) như `client::replay_cast`.
