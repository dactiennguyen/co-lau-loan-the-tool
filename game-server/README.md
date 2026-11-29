# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Project Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Hiện có: kết nối TCP, Hello, đăng ký, đăng nhập, Ping, vào game, bảng lựa chọn tạo nhân vật, tạo nhân vật, thông tin nhân vật, túi đồ, nhiệm vụ (nói chuyện với NPC, đưa vật phẩm, đạt cấp, đến bản đồ; nhận thưởng), bản đồ với NPC và cổng, di chuyển do server kiểm (phải lại gần NPC/cổng mới dùng được, không báo cáo từ xa). Lưu vào **PostgreSQL** khi có `DATABASE_URL`, không có thì lưu trong bộ nhớ (mất khi tắt). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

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
← Nhân vật Trần Thủ Độ (hệ 4, cấp 1): HP 100/100, nội lực 50/50, EXP 0/100, Xu 0, bản đồ 1 (200, 300)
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
← Nhân vật: cấp 2, EXP 0/400, Xu 500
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

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi`. Thành công thì kết nối coi như đã đăng nhập |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 5 | EnterResult | `u8 0`: chưa có nhân vật (client mở màn tạo nhân vật). `u8 1`: có, và server gửi tiếp CharacterInfo, Map, Bag, Quests |
| 6 | CharacterOptions | `u8 số hàng` (6); mỗi hàng: `str tiêu đề, u8 số lựa chọn`; mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB` |
| 7 | CreateResult | thành công: `u8 1`, khối nhân vật; không: `u8 0, str câu báo lỗi`. Tạo xong thì client gửi EnterGame |
| 8 | CharacterInfo | khối nhân vật, rồi `u64 EXP, u64 EXP lên cấp, u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u64 Xu, u16 bản đồ, u16 x, u16 y` |
| 9 | Bag | `u8 sức chứa` (42), `u8 số ô có đồ`; mỗi ô: `u8 ô (0..41), u32 mã vật phẩm, str tên, u16 số lượng` |
| 10 | Quests | nhiệm vụ đang làm. `u16 số nhiệm vụ`; mỗi nhiệm vụ: `u32 mã, str tên, str mô tả, u8 bước đang làm (từ 0), u32 tiến độ, u8 số bước`; mỗi bước: `str nội dung, u32 cần`. Bước đang làm bằng số bước là chờ nhận thưởng (túi đầy) |
| 11 | NpcSay | `u32 mã NPC, str tên NPC, str lời` |
| 12 | QuestDone | `u32 mã, str tên, u8 n, n × str phần thưởng` ("100 kinh nghiệm", "500 Xu", "5 Bình máu nhỏ") |
| 13 | Notice | `str thông báo` (lên cấp, túi đầy, chưa lại gần NPC, chưa đủ cấp qua cổng…) |
| 14 | Map | `u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y` (vị trí nhân vật), `u16 số NPC`, mỗi NPC: `u32 mã, str tên, u16 x, u16 y`, rồi `u16 số cổng`, mỗi cổng: `u32 mã, str tên, u16 x, u16 y`. Gửi lúc vào game và sau khi qua cổng |
| 15 | Position | `u16 x, u16 y`: vị trí server đang giữ, khi Move bị từ chối. Client phải đưa nhân vật về đây |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |

Như trong game, server giữ bảng lựa chọn tạo nhân vật và gửi cho client (gói 6); client vẽ các hàng ‹ › theo bảng đó.

Cũng như game, không có gói để client hỏi túi đồ hay nhiệm vụ: server **tự gửi** CharacterInfo, cả túi (Bag) và nhiệm vụ (Quests) lúc vào game, và gửi lại gói nào đổi sau mỗi thao tác. Sau TalkNpc, server gửi theo thứ tự: NpcSay, QuestDone, Notice, rồi CharacterInfo, Bag, Quests (gói nào không có gì thì bỏ). Sau UsePortal: Map, rồi như trên. Hiện server gửi lại **cả** túi khi túi đổi; gói chỉ gửi phần thay đổi để sau.

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- gửi gói 5–10 khi chưa đăng nhập, hoặc TalkNpc/Move/UsePortal khi chưa vào game;
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục;
- 60 giây không nhận gói nào (client nên Ping mỗi ~20 giây);
- sai mật khẩu 5 lần trong một kết nối.

## Luật

**Tài khoản** (`src/rules.rs`), cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (form đăng ký trong game, bản 1.1.1): tên đăng nhập 6–50 ký tự (chữ không dấu, số, `_`), mật khẩu 6–50, họ và tên 3–100, ngày sinh không sau hôm nay và trong 100 năm, số điện thoại chỉ chữ số. Đổi luật thì đổi cả hai bên; các ca test giống các ca của `CoreTests.cs`.

**Nhân vật** (`src/characters.rs`), cùng nội dung với `CharacterOptionSet` và `AccountRules.CheckCharacterName` bên Unity: sáu hàng Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ (bộ lựa chọn hiện là bộ tạm); tên 5–15 ký tự gồm chữ, số, dấu cách, đưa về NFC; mỗi tài khoản một nhân vật; tên không trùng trên cả server (không phân biệt hoa thường).

Nhân vật mới: cấp 1, đầy HP và nội lực, 0 EXP, 0 Xu, ở bản đồ 1 (200, 300). HP tối đa `100 + 20×(cấp−1)`, nội lực tối đa `50 + 10×(cấp−1)`, EXP lên cấp `100×cấp²`: **công thức tạm** của project, chưa theo game.

Lên cấp: EXP dư chuyển sang cấp sau, có thể lên nhiều cấp một lúc, lên cấp thì hồi đầy HP và nội lực; cấp tối đa 150 (tạm).

**Túi đồ** (`src/items.rs`): 42 ô như game. Danh mục vật phẩm là bộ tạm (Bình máu nhỏ, Bình nội lực nhỏ, Kiếm gỗ, Áo vải); nhân vật mới có sẵn 10 bình máu, 10 bình nội lực, kiếm gỗ, áo vải.

Thêm đồ vào túi: dồn vào ô cùng loại còn chỗ (bình máu xếp tới 99), rồi sang ô trống nhỏ nhất; không đủ chỗ cho tất cả thì không thêm gì.

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking`, và số lần băm cùng lúc tối đa bằng số nhân CPU (`Shared::hashing`): nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.

## Thế giới: bản đồ, NPC, cổng, di chuyển

Nội dung ở **`data/world.toml`** (`src/world.rs`), không ở database và không ở code: điểm xuất hiện của nhân vật mới, bản đồ (kích thước), NPC (bản đồ, x, y), cổng (chỗ đứng, chỗ đến, cấp tối thiểu), quái, nhiệm vụ. Bộ hiện có là bộ mẫu của project: 2 bản đồ (Làng Khởi Đầu, Rừng Tre), 3 NPC, 2 cổng, 3 nhiệm vụ. Database chỉ lưu nhân vật đang ở bản đồ nào, toạ độ nào. Sửa file rồi khởi động lại server; muốn dùng file khác thì `--data`.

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
| `kill` | thắng `count` trận với quái `mob` | xử lý xong (`quests::won_battle`), chờ hệ thống trận đấu gọi tới |
| `reach` | vào bản đồ `map` qua cổng (tự bỏ qua nếu đang ở đó) | có |

**Kiểm tra lúc khởi động.** Server đọc file và liệt kê mọi chỗ sai rồi không chạy: mã trùng, điểm xuất hiện/NPC/cổng nằm ngoài bản đồ, cổng dẫn tới bản đồ không có, NPC/quái/bản đồ/vật phẩm không có, NPC ở bản đồ không có, nhiệm vụ yêu cầu nhiệm vụ không có hoặc yêu cầu nhau thành vòng, bước thiếu `text`, `count` bằng 0, trường lạ (gõ sai tên trường cũng bị bắt), chữ quá dài (tên tối đa 100 ký tự, `text`/`say` 500, mô tả 2000), quá 50 bước hay quá 20 vật phẩm thưởng một nhiệm vụ (để mỗi gói gửi xuống nằm gọn trong một khung 64 KB). Ví dụ:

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

`migrations/0001_accounts_characters.sql`, `0002_single_server_stats_bag.sql`, `0003_character_quests.sql`:

- `accounts`: `username` (khoá), họ tên, ngày sinh, số điện thoại, `salt` 16 byte, `hash` 32 byte, số vòng băm.
- `characters`: tài khoản, tên, hệ (1/2/4), cấp, EXP, HP, nội lực, Xu, bản đồ, x, y, `appearance` 6 byte. Ràng buộc `characters_one_per_account` (một nhân vật mỗi tài khoản) và chỉ mục `characters_name` (tên không trùng, không phân biệt hoa thường). Server dựa vào hai ràng buộc này để báo đúng lỗi khi hai người tạo cùng lúc.
- `bag_items`: mỗi dòng một ô có đồ (`character_id`, `slot` 0–41, `item_id`, `qty`). Nhân vật và túi khởi đầu được thêm trong cùng một transaction.
- `character_quests`: tiến độ nhiệm vụ (`character_id`, `quest_id`, `step`, `progress`, `done`). Chỉ lưu tiến độ; nội dung nhiệm vụ ở `data/world.toml`.

## Cấu trúc

```text
src/
  protocol.rs    khung gói, opcode, Writer/Reader
  rules.rs       luật đăng ký, ngày tháng
  accounts.rs    băm mật khẩu, register/login
  characters.rs  bảng lựa chọn, luật tên, chỉ số theo cấp, tạo nhân vật
  items.rs       danh mục vật phẩm, sức chứa túi, túi khởi đầu, thêm/trừ đồ
  world.rs       đọc và kiểm tra data/world.toml (bản đồ, NPC, cổng, quái, nhiệm vụ), khoảng cách
  movement.rs    kiểm tra bước đi (tốc độ)
  quests.rs      xử lý sự kiện nhiệm vụ, trả thưởng
  store.rs       trait Store (async), MemoryStore
  pg.rs          PgStore (sqlx), chạy migration
  server.rs      nhận kết nối, xử lý từng gói; server::client dựng/đọc gói cho test và client thử
  main.rs        đọc địa chỉ và DATABASE_URL, chỉ cho loopback, Ctrl+C để dừng
data/world.toml  bản đồ, NPC, cổng, quái, nhiệm vụ
migrations/      SQL tạo bảng
examples/try_client.rs
tests/tcp.rs     chạy server thật trên cổng ngẫu nhiên, nói chuyện qua TCP (bộ nhớ, và PostgreSQL khi có TEST_DATABASE_URL)
docker-compose.yml, .env.example
```

## Việc tiếp theo

1. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi các gói trên; màn tạo nhân vật lấy bảng lựa chọn từ gói 6; bỏ màn Chọn máy chủ.
2. **Thao tác túi đồ**: dùng, vứt, sắp xếp; gói cập nhật túi (cả túi / một ô / thêm một món); trang bị (ô mặc trên người).
3. **Nhiệm vụ**: nối `kill` vào trận đấu khi có; nhiệm vụ hằng ngày (số lượt mỗi ngày, reset 0 giờ); trang quản trị (xem, sửa nhiệm vụ; xem người chơi kẹt ở bước nào).
4. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback.
5. Giới hạn số kết nối và số lần đăng ký theo IP trước khi mở ra ngoài.
6. Thế giới: lưới ô và ô cấm của bản đồ (chặn đi xuyên tường), người chơi xung quanh, quái; rồi trận đấu do server tính (nối vào bước `kill`).
7. Mỗi nhân vật chỉ một kết nối trong game: vào game ở máy khác thì đẩy kết nối cũ ra (hiện hai kết nối cùng lúc vẫn được, transaction giữ cho dữ liệu không hỏng, nhưng vị trí lưu theo kết nối thoát sau).
