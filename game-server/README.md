# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Project Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Hiện có: kết nối TCP, Hello, đăng ký, đăng nhập, Ping, vào game, bảng lựa chọn tạo nhân vật, tạo nhân vật, thông tin nhân vật, túi đồ, nhiệm vụ (nói chuyện với NPC, đưa vật phẩm, đạt cấp, đến bản đồ; nhận thưởng), bản đồ với NPC và cổng, di chuyển do server kiểm (phải lại gần NPC/cổng mới dùng được, không báo cáo từ xa), quái trên bản đồ và trận đấu match-3 do server tính, vật phẩm và cửa hàng NPC, trang bị, điểm tiềm năng, kỹ năng, nhiều người chơi (thấy người cùng bản đồ đi lại, vào trận; chat bản đồ, thế giới, tin của server; mỗi nhân vật một kết nối), nhiệm vụ hằng ngày ở Hương Lão, boss nhiều người đánh (một thanh máu chung, như Bạch Hổ), đồ quái rơi trên đất (cả bản đồ thấy, nhặt theo mã), hòm thư (quà boss, tiền Chợ trời), Chợ trời (đăng bán, mua, thu hồi, gia hạn), Pháp sư (nâng cấp, luyện đá, tách đá, chuyển hoá), cửa hàng của game gốc bằng Xu, Xu khóa, Lượng, giới hạn kết nối và đăng ký theo IP, tần suất gói. Lưu vào **PostgreSQL** khi có `DATABASE_URL`, không có thì lưu trong bộ nhớ (mất khi tắt). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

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
| 9 | Move | `u16 x, u16 y, u8 trạng thái, u8 hướng`: chân ở vị trí mới, trạng thái như `c2s/1169` của game gốc (0 đứng, 1 chạy, 2 trên thang, 3 rời thang, 5 nhảy lên, 6 rơi, 7 chạm đất, 8 bám thang), hướng 0 trái, 1 phải. Bản cũ chỉ `u16 x, u16 y` vẫn nhận (đi ngang là chạy, không thì đứng). Trạng thái hay hướng lạ là sai giao thức. Cần đã vào game. Hợp lệ thì server không trả gì; không thì trả Position. Xem [Kiểm tra di chuyển](#thế-giới-bản-đồ-npc-cổng-di-chuyển) |
| 10 | UsePortal | `u32 mã cổng`. Cần đã vào game. Phải đứng trong 2 ô quanh cổng và đủ cấp |
| 11 | Challenge | `u32 mã spawn` (con quái trong gói Mobs). Phải đứng trong 3 ô quanh quái; quái sẵn sàng |
| 12 | BattleMove | `u8 r1, u8 c1, u8 r2, u8 c2`: đổi chỗ hai ô kề nhau (hàng 0 ở trên). Nước sai hay chưa tới lượt chỉ bị báo (Notice) |
| 13 | Flee | rỗng. Bỏ chạy: không thưởng |
| 14 | UseItem | `u8 ô túi`. Ngoài trận: hồi HP (bình chỉ có nội lực thì chỉ dùng trong trận), Tăng Kinh Nghiệm bật x2 EXP (rồi Effects). Trong trận, ở lượt mình: hồi HP/nội lực rồi mất lượt |
| 15 | Equip | `u8 ô túi`: mặc món đó (đồ cũ cùng ô trang bị về chỗ vừa trống) |
| 16 | Unequip | `u8 ô trang bị` (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền): cởi vào túi |
| 17 | AddPoints | `u8 tiềm năng (0 Cường Lực, 1 Thân Pháp, 2 Nội Lực, 3 Thể Lực), u16 số điểm` |
| 18 | OpenShop | `u32 mã NPC`. Phải đứng gần NPC có cửa hàng. Trả Shop (mọi cửa hàng của NPC) |
| 19 | Buy | `u32 mã NPC, u16 mã cửa hàng, u32 ô cửa hàng, u16 số lượng` (1–999; trang bị chỉ 1). Đứng gần, đủ tiền của dòng đó, túi đủ chỗ. Xem [Cửa hàng](#cửa-hàng-của-game-gốc-đổi-lượng) |
| 20 | Sell | `u32 mã NPC, u8 ô túi, u16 số lượng`. Đứng gần NPC có cửa hàng. Món chưa khoá bán ra Xu, món khoá ra Xu khóa (đồ khoá không đổi thành Xu được). Game gốc không có bán cho NPC; đây là của bản làm lại |
| 21 | LearnSkill | `u32 mã kỹ năng`: học hoặc nâng một cấp (tốn điểm kỹ năng của cấp đó, 1–5) |
| 22 | BattleSkill | `u32 mã kỹ năng`: dùng trong trận ở lượt mình |
| 40 | Repair | `u8 nơi (0 đang mặc, 1 túi), u8 ô`: sửa món về đầy độ bền, tốn 1 búa (như `c2s/48` của game gốc). Không trong trận |
| 41 | DropItem | `u8 ô túi`: vứt bỏ cả ô, món bị huỷ (như `c2s/1186` action 2). Không trong trận |
| 42 | SortBag | rỗng: dồn các món về đầu túi, giữ thứ tự (như `c2s/1257`); server gửi lại Bag, Durability. Không trong trận |
| 50 | Chat | `u8 kênh (0 bản đồ, 1 thế giới), str nội dung`. Kênh khác là sai giao thức. Tin trống, dài quá, gửi quá nhanh: chỉ bị báo (Notice). Xem [Nhiều người chơi](#nhiều-người-chơi) |
| 60 | DailyMenu | `u32 mã NPC`: mở menu "Nhiệm vụ hàng ngày" của NPC giao nhiệm vụ ngày (Hương Lão, 102). Đứng gần (3 ô), không trong trận. Trả DailyMenu |
| 61 | DailyAction | `u32 mã NPC, u8 việc` (0 Nhận nhiệm vụ, 1 Hoàn thành nhiệm vụ, 2 Hủy nhiệm vụ hiện tại). Không làm được thì chỉ bị báo (Notice) |
| 70 | BossBoard | `u32 mã spawn` của boss thế giới: hỏi bảng công trạng (như `c2s/1275` của game gốc). Dùng được cả trong trận. Trả BossBoard; spawn không phải boss thế giới thì Notice. Xem [Boss nhiều người](#boss-nhiều-người) |
| 80 | MailList | rỗng: mở hòm thư (như `c2s/1215`). Trả MailList. Xem [Hòm thư](#hòm-thư) |
| 81 | MailOpen | `u64 mã thư`: mở thư, đánh dấu đã đọc (như `c2s/1216`). Trả MailContent (không có thì Notice "Thư không tồn tại"), MailUnread |
| 82 | MailClaim | `u64 mã thư`: nhận quà một thư (như `c2s/1217`). Được: CharacterInfo, BagSlots/Bag, Durability, MailClaimed 1, MailUnread. Không: Notice (túi đầy, đã nhận, hết hạn, không có quà), MailClaimed 0, MailUnread. Không trong trận |
| 83 | MailClaimAll | rỗng: nhận hết (như `c2s/1218`): Notice tổng kết, CharacterInfo, BagSlots/Bag, Durability (khi có đổi), MailList, MailUnread. Không trong trận |
| 84 | MailDelete | `u64 mã thư`: xoá một thư, kể cả thư còn quà (như `c2s/1219`; client hỏi lại trước). Trả MailDeleted, MailUnread. Không trong trận |
| 85 | MailDeleteSpent | rỗng: Xóa hết, nhưng **chỉ thư không còn gì để nhận** (khác `c2s/1221` của game gốc). Trả MailList, MailUnread, Notice "Đã xoá N thư". Không trong trận |
| 90 | MarketOpen | rỗng: mở Chợ trời (như `c2s/116`), ở bản đồ nào cũng được. Trả MarketInfo. Xem [Chợ trời](#chợ-trời) |
| 91 | MarketPage | `u8 mục (0–8; 255 Đang bán của mình), u16 trang (từ 1)` (như `c2s/1192`). Trả MarketPage (trang ngoài khoảng thì về trang gần nhất); mục lạ thì Notice |
| 92 | MarketSell | `u8 ô túi, u16 số lượng, u64 giá (Xu, cả lần đăng)` (như `c2s/112` loại 1). Được: CharacterInfo, BagSlots, Durability, MarketListed, Notice "Rao bán vật phẩm thành công". Không: Notice. Không trong trận |
| 93 | MarketBuy | `u64 mã tin` (như `c2s/115`). Được: CharacterInfo, BagSlots/Bag, Durability, MarketBought; người bán nhận MailNew, MailUnread (đang online). Không: Notice. Không trong trận |
| 94 | MarketCancel | `u64 mã tin`: thu hồi (như `c2s/113`). Được: CharacterInfo, BagSlots, Durability, MarketCancelled, Notice "Đã nhận lại vật phẩm …" (túi đầy: MailNew, MailUnread, Notice "Rương đã đầy, … đã gửi về hộp thư"). Không trong trận |
| 95 | MarketExtend | `u64 mã tin`: gia hạn 24 giờ, 1.000 Xu (như `c2s/112` loại 2). Được: CharacterInfo, MarketPage (Đang bán, trang 1), Notice "Gia hạn vật phẩm thành công". Không trong trận |
| 100 | PickUp | `u64 mã món trên đất` (như `c2s/1188` của game gốc): nhặt món đó trên bản đồ đang đứng, đứng đâu cũng được. Không trong trận. Được: Notice "Bạn vừa nhận được …", CharacterInfo (tiền) hoặc BagSlots, Durability (món), DailyQuest (Nhặt xu), GroundRemove. Không được thì chỉ Notice. Xem [Đồ rơi](#đồ-rơi) |
| 110 | SmithUpgrade | Nâng cấp ở Pháp sư: `u8 việc (0 hỏi giá, 1 bắt đầu), u8 chế độ (0 Thường, 1 Cẩn thận), u8 ô món, u8 ô bùa (255 không có), u8 n, n × {u8 ô đá, u16 số viên}`. Cùng ô có thể gửi nhiều lần (cộng dồn). Xem [Pháp sư](#pháp-sư) |
| 111 | SmithFuse | Luyện đá: `u8 việc, u8 cửa sổ (0 [Xu khóa], 1 [Xu]), u8 n, n × {u8 ô đá, u16 số viên}` |
| 112 | SmithSplit | Tách đá: `u8 việc, u8 ô món` |
| 113 | SmithTransmute | Chuyển hoá: `u8 việc, u8 ô nguồn, u8 ô đích, u8 ô vật phẩm Chuyển hoá` |
| 114 | LuongMenu | `u32 mã NPC`: menu Đổi lượng (Hương Lão, 102). Đứng gần. Trả LuongMenu |
| 115 | LuongExchange | `u32 mã NPC, u8 lựa chọn` (0 lấy Xu, 1 lấy Xu khóa): đổi ngay, như game gốc |

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi`. Thành công thì kết nối coi như đã đăng nhập |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 5 | EnterResult | `u8 0`: chưa có nhân vật (client mở màn tạo nhân vật). `u8 1`: có, và server gửi tiếp CharacterInfo, Map, Mobs, Players, (GroundList nếu bản đồ có đồ rơi), Bag, Equipment, Skills, Quests, Effects, Durability |
| 6 | CharacterOptions | `u8 số hàng` (6); mỗi hàng: `str tiêu đề, u8 số lựa chọn`; mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB` |
| 7 | CreateResult | thành công: `u8 1`, khối nhân vật; không: `u8 0, str câu báo lỗi`. Tạo xong thì client gửi EnterGame |
| 8 | CharacterInfo | khối nhân vật, rồi `u64 EXP, u64 EXP lên cấp, u32 HP, u32 HP tối đa, u64 Xu, u16 bản đồ, u16 x, u16 y, u32 điểm tiềm năng còn, u16×4 điểm đã cộng, u32 điểm kỹ năng, u32×4 tiềm năng, u32 tấn công, u32 P.Thủ, u32 chính xác, u32 né tránh, u32 chí mạng (%), u64 Xu khóa, u64 Lượng`. Tiềm năng theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực, đã gồm khởi đầu của hệ, Thể Lực theo cấp và đồ. Các chỉ số đã tính cả đồ đang mặc. Nội lực không có ở đây vì không giữ qua trận |
| 9 | Bag | `u8 sức chứa` (42), `u8 số ô có đồ`; mỗi ô: `u8 ô (0..41), u32 mã vật phẩm, str tên, u16 số lượng`, rồi **thuộc tính món**: `u8 khoá giao dịch (1 khoá), u8 cấp cường hoá (0..16), u8 hệ (1 Hỏa, 2 Lôi, 4 Thủy, 0 không), u8 phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi)` |
| 10 | Quests | nhiệm vụ đang làm. `u16 số nhiệm vụ`; mỗi nhiệm vụ: `u32 mã, str tên, str mô tả, u8 bước đang làm (từ 0), u32 tiến độ, u8 số bước`; mỗi bước: `str nội dung, u32 cần`. Bước đang làm bằng số bước là chờ nhận thưởng (túi đầy) |
| 11 | NpcSay | `u32 mã NPC, str tên NPC, str lời` |
| 12 | QuestDone | `u32 mã, str tên, u8 n, n × str phần thưởng` ("100 kinh nghiệm", "500 Xu", "5 Bình máu nhỏ") |
| 13 | Notice | `str thông báo` (lên cấp, túi đầy, chưa lại gần NPC, chưa đủ cấp qua cổng…) |
| 14 | Map | `u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y` (vị trí nhân vật), `u16 số NPC`, mỗi NPC: `u32 mã, str tên, u16 x, u16 y`, rồi `u16 số cổng`, mỗi cổng: `u32 mã, str tên, u16 x, u16 y`, rồi `u8 có lưới`. Có lưới (1): `u16 tileset, u16 nền xa, u16 nền gần, u16 số hàng, u16 số cột`, rồi ba lớp, mỗi lớp `hàng × cột` byte (hình ô, loại ô, lớp 3), ô 32 đơn vị (`src/layout.rs`). Client vẽ bản đồ hoàn toàn từ gói này, chỉ giữ ảnh. Gửi lúc vào game và sau khi qua cổng |
| 15 | Position | `u16 x, u16 y`: vị trí server đang giữ, khi Move bị từ chối. Client phải đưa nhân vật về đây |
| 16 | Mobs | quái của bản đồ. `u16 n`; mỗi con: `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ, u16 x, u16 y, u8 trạng thái (0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh)`. Gửi sau Map và sau mỗi trận |
| 17 | BattleStart | `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ`, khối chỉ số người chơi, khối chỉ số quái, `u8 giây mỗi lượt, u8 ai đi trước (0 người chơi), u8×64 bàn`. **Khối chỉ số** (cả trong gói 18, 23, 25): `u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u32 nộ, u8 n`, rồi n hiệu ứng đang có trên bên đó, mỗi cái `u32 mã kỹ năng, u8 chỉ số (0 Tấn công, 1 P.Thủ, 2 Né tránh), u8 hướng (0 tăng, 1 giảm), u32 lượng, u8 số nước còn tác dụng` ([Kỹ năng](#kỹ-năng)). Nội lực vào trận là 0/100 |
| 18 | BattleTurn | một lượt (của người chơi hoặc quái): `u8 bên (0/1), u8 r1, c1, r2, c2, u16 n, n × u8 viên mới rơi, u16×7 số viên đã ăn, u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 thêm lượt`, khối người chơi, khối quái, `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ u8×64 bàn mới], u32 CRC của bàn` |
| 19 | BattleSkip | `u8 bên`: hết giờ, bên đó mất lượt |
| 20 | BattleEnd | `u8 kết quả (0 thua, 1 thắng, 2 bỏ chạy), u64 EXP, u64 Xu, u8 n, n × {u32 mã vật phẩm, str tên, u16 số lượng}`: n món vừa **rơi xuống đất** (không vào túi; Xu khóa là mã 41); sau đó GroundAdd (có đồ rơi), Notice (lên cấp, "… sắp hỏng, hãy sửa"…), CharacterInfo, Quests, Durability, Mobs |
| 21 | Equipment | đồ đang mặc. `u8 n`; mỗi món: `u8 ô trang bị, u32 mã, str tên`, rồi thuộc tính món như Bag |
| 22 | Shop | `u32 mã NPC, str tên NPC, u8 số cửa hàng`; mỗi cửa hàng: `u16 mã, str tên, u16 n`; mỗi dòng: `u32 ô cửa hàng, u32 mã vật phẩm, str tên, u8 loại tiền (0 Xu, 1 Xu khóa, 2 Lượng), u64 giá một món, u64 giá NPC mua lại (0 là không mua)`. NPC `shop = [...]` của bộ mẫu: một cửa hàng mã 65535, ô là mã vật phẩm |
| 23 | BattleItem | dùng bình trong trận: `u8 bên, u32 mã, str tên, u32 HP hồi, u32 nội lực hồi`, khối người chơi |
| 24 | Skills | cây kỹ năng của hệ nhân vật. `u16 n`; mỗi kỹ năng: `u32 mã, str tên, u32 kỹ năng phải học trước (0 không cần), u8 cấp đã học (0 chưa học), u8 cấp tối đa, u16 cấp nhân vật cần cho cấp sau, u8 điểm kỹ năng cho cấp sau (hai số 0 khi đã tối đa), u32 nội lực tốn, u32 sát thương K, u8 dùng được trong trận, str mô tả, str mô tả cấp sau (rỗng khi tối đa)`. Nội lực, K, mô tả ở cấp đã học (chưa học: cấp 1); mô tả đúng chữ game gốc |
| 25 | BattleCast | dùng kỹ năng trong trận (bên 0 người chơi, bên 1 quái): `u8 bên, u32 mã, str tên, u8 cấp, u32 nội lực tốn, u8 cách (0 không đụng bàn, 1 phá ô, 2 biến thành kiếm lửa), u16 n, n × u8 ô (hàng × 8 + cột), u16 m, m × u8 viên mới, u16 × 7 số viên đã ăn, u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 thêm lượt, u32 HP hút được (không gồm trong hồi máu), u32 nội lực đối phương bị trừ, u8 đối phương bị giảm P.Thủ`, khối người chơi, khối quái (đã có hiệu ứng vừa thêm), `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ 64 byte], u32 CRC`. Client chạy lại bằng `client::replay_cast` |
| 40 | Effects | hiệu ứng có hạn giờ đang có. `u8 n`; mỗi hiệu ứng: `u8 loại (1 x2 EXP), u16 phần trăm (200 là ×2), u64 ms còn lại`. Gửi lúc vào game và khi dùng Tăng Kinh Nghiệm; client tự đếm lùi |
| 41 | Durability | độ bền mọi món có độ bền, đang mặc trước rồi trong túi. `u8 n`; mỗi món: `u8 nơi (0 đang mặc, 1 túi), u8 ô, u32 độ bền, u32 độ bền tối đa` (0 là hỏng). Gửi lúc vào game và sau mỗi lần túi, đồ đang mặc hay độ bền đổi (sau gói Quests) |
| 42 | BagSlots | chỉ các ô túi vừa đổi, thay cho Bag sau một thao tác: `u8 n`; mỗi ô: `u8 ô, u8 có đồ`, có đồ thì tiếp `u32 mã, str tên, u16 số lượng` và thuộc tính món như Bag; `có đồ` 0 là ô vừa trống. Đổi quá 8 ô thì server gửi lại cả Bag |
| 50 | Players | người chơi khác ở bản đồ vừa vào (không có mình). `u16 n`, n **khối người chơi**: `u64 mã nhân vật, str tên, u16 cấp, u8 hệ, u8×6 ngoại hình (như khối nhân vật), u16 x, u16 y, u8 đang trong trận, u8 trạng thái, u8 hướng` (như Move). Gửi sau Mobs lúc vào game và sau khi qua cổng; thay cả danh sách. Quá 400 người thì phần còn lại đến bằng PlayerEnter |
| 51 | PlayerEnter | một khối người chơi: người đó vừa tới bản đồ (vào game, qua cổng tới) |
| 52 | PlayerLeave | `u64 mã nhân vật`: người đó rời bản đồ (qua cổng, thoát, mất kết nối, bị đẩy ra) |
| 53 | PlayerMove | `u64 mã nhân vật, u16 x, u16 y, u8 trạng thái, u8 hướng`: để client vẽ đúng tư thế (chạy, nhảy, rơi, leo thang). Mỗi người tối đa một gói mỗi 100 ms (game gốc gửi c2s/1169 khoảng 100–145 ms một gói), mang vị trí và tư thế mới nhất |
| 54 | PlayerUpdate | `u64 mã nhân vật, u16 cấp, u8 đang trong trận`: khi người đó lên cấp, vào trận, hết trận |
| 55 | Chat | `u8 kênh (0 bản đồ, 1 thế giới, 2 server), u64 mã người gửi (0 là server), str tên (rỗng với server), str nội dung` (chữ đã làm sạch). Người gửi cũng nhận tin của mình |
| 56 | Kicked | `str lý do` ("Nhân vật đã vào game ở nơi khác", "Kết nối quá chậm, server đã ngắt"). Server đóng kết nối ngay sau gói này |
| 60 | DailyMenu | `u32 mã NPC, str tên NPC, str lời ("Hôm nay con đã nhận 1/3 nhiệm vụ hàng ngày."), u8 đã nhận hôm nay, u8 tối đa, u8 n, n × {u8 việc, str chữ}`. Việc như DailyAction, theo thứ tự hiện: chưa giữ nhiệm vụ thì Nhận; đang giữ thì Hủy, đã đủ tiến độ thì Hoàn thành đứng trước |
| 61 | DailyQuest | nhiệm vụ ngày, như `s2c/1195` của game gốc. `u8 loại`: 0 không giữ nhiệm vụ (vừa hủy); 1 nhiệm vụ đang giữ: `u32 mã, str tên, str mẫu ("Sử dụng %d vật phẩm trong trận đấu", `%d` là chỗ của tiến độ/mục tiêu), u32 tiến độ, u32 mục tiêu`; 2 vừa trả: `str tên, u8 n, n × str phần thưởng` (đã cộng, CharacterInfo theo sau); 3 tiến độ vừa đổi: `u32 tiến độ, u32 mục tiêu`. Gửi lúc vào game (chỉ khi đang giữ, ngay sau Quests), sau DailyAction, sau mỗi lần tiến độ đổi (dùng bình trong trận, hết trận thắng) |
| 70 | BossHp | máu chung của boss thế giới: `u32 mã spawn, u32 phiên, u32 HP, u32 HP tối đa, u16 số người đang đánh, u16 số người đã tham gia`. Gửi cho mọi người đã vào đánh trong phiên, tối đa một gói mỗi 300 ms, máu cuối luôn tới, lúc boss chết gửi ngay HP 0 |
| 71 | BossBoard | bảng công trạng (như `s2c/1275` của game gốc): `u32 mã spawn, u8 trạng thái (0 đang diễn ra, 1 boss đã bị tiêu diệt, 2 boss đã tẩu thoát, 3 chưa có phiên nào), u32 phiên, u64 lúc bắt đầu, u64 lần xuất hiện sau (ms Unix, 0 khi không có), u32 HP, u32 HP tối đa, u64 mã người kết liễu (0 không có), str tên, u8 bậc, u64 sát thương, u8 n bậc`; mỗi bậc: `u8 bậc, u16 cấp từ, u16 cấp tới (0 không giới hạn), u64 ngưỡng, u32 số người, u8 m dòng` (tối đa 64); mỗi dòng: `u32 hạng, u64 mã nhân vật, str tên, u16 cấp, u64 sát thương`; rồi `u8 bậc của mình (0 chưa đánh), u32 hạng (0 chưa gây sát thương), u64 sát thương, u8 đạt ngưỡng`. Trả lời c2s BossBoard, và tự gửi cho mọi người đã đánh lúc phiên hết |
| 72 | BossReward | tóm tắt quà boss thế giới vừa gửi vào hòm thư (chỉ người đang online): `u32 mã spawn, str tên boss, u8 n, n × str danh hiệu ("Quà tham gia bậc 2 (cấp 51–100)", "Hạng 1 bậc 2", "Kết liễu"), u8 m, m × str phần thưởng ("5000 Xu khóa", "1 Đá cấp 5")`; sau đó mỗi thư một MailNew, MailUnread và Notice "Quà tham gia … đã gửi vào hộp thư" |
| 80 | MailList | `u8 n`, n **đầu thư**, mới trước, tối đa 50: `u64 mã, str tiêu đề, str người gửi, u8 đã đọc, u8 có quà, u8 đã nhận, u8 hết hạn, u64 giờ gửi (ms Unix), u64 hết hạn lúc (0 không hết hạn)` (như `s2c/1215`) |
| 81 | MailContent | `u64 mã, str tiêu đề, str nội dung, str người gửi, u8 đã nhận, u8 hết hạn, u64 Xu, u64 Xu khóa, u64 Lượng, u8 n`, mỗi món như một món của Bag: `u32 mã, str tên, u16 số lượng, u8 khoá, u8 cấp cường hoá, u8 hệ, u8 phẩm chất` (như `s2c/1216`; tiền ở ba trường riêng thay cho vật phẩm `#40`–`#42` của game gốc, vì `u16` không đủ) |
| 82 | MailClaimed | `u64 mã thư, u8 được (1) hay không (0)` (như `s2c/1217`) |
| 83 | MailNew | một đầu thư: thư vừa tới, đẩy tới người đang online lúc nào cũng được (như `s2c/1222`) |
| 84 | MailDeleted | `u64 mã thư, u8 đã xoá` (như `s2c/1219`) |
| 85 | MailUnread | `u8` 1 khi còn thư chưa đọc (chấm đỏ của nút Thư, như `s2c/1220`). Lúc vào game chỉ gửi khi có (sau mọi gói vào game) |
| 90 | MarketInfo | `u8 n (9), n × {u8 mục, str tên, u32 số món}, str luật, u64 phí đăng bán (1.000), u16 số giờ bán (24), u8 phí chợ % (5), u64 giá thấp nhất (1.000), u64 giá cao nhất (100.000.000), u8 số món đang bán tối đa (20)` (như `s2c/116`) |
| 91 | MarketPage | `u8 mục, str tên mục ("Đang bán" với 255), u16 số trang, u16 trang, u8 n` (tối đa 20), mỗi món: `u64 mã tin, u32 mã vật phẩm, str tên, str người bán, u16 số lượng, u8 cấp cường hoá, u8 hệ, u8 phẩm chất, u32 độ bền, u32 độ bền tối đa (0 không có), u64 giá, u64 hết hạn lúc (ms Unix)`, mới đăng trước (như `s2c/1192` loại 1, 2) |
| 92 | MarketListed | `u64 mã tin, u8 ô túi, u16 số lượng` (như `s2c/112`) |
| 93 | MarketBought | `u64 mã tin` (như `s2c/115`); client tự hiện "Mua vật phẩm thành công!" như game gốc |
| 94 | MarketCancelled | `u64 mã tin` (như `s2c/113`) |
| 100 | GroundList | đồ đang nằm trên bản đồ vừa vào (như `s2c/1184`): `u16 bản đồ, u16 n, n ×` **bản ghi đồ trên đất** `u64 mã, u32 mã vật phẩm, str tên, u32 số lượng, u16 x, u16 y, u8 hệ (1 Hỏa, 2 Lôi, 4 Thủy, 0 không), u8 phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi), u64 mã nhân vật làm rơi, u32 ms còn giữ riêng cho người đó (0: ai cũng nhặt được), u32 ms còn tới khi mất`. Gửi ngay sau Players lúc vào game và sau khi qua cổng, **chỉ khi có món**: client bỏ hết đồ trên đất mỗi khi nhận Map. Quá 100 món thì phần sau đến bằng GroundAdd |
| 101 | GroundAdd | đồ vừa rơi (như `s2c/1182`), cùng bố cục GroundList; các món của một trận chung một gói. Người làm rơi nhận ngay sau BattleEnd, người khác cùng bản đồ nhận qua kênh. Mã đã có thì client thay món cũ |
| 102 | GroundRemove | món rời khỏi đất (như `s2c/1183`): `u16 bản đồ, u64 mã, u8 lý do (0 có người nhặt, 1 hết hạn, 2 bản đồ quá nhiều món)`. Gửi cho mọi người trên bản đồ đó; mã không có thì client bỏ qua |
| 110 | SmithQuote | trả lời "hỏi giá" (không đổi gì): `u8 việc (0 nâng cấp, 1 luyện đá, 2 tách đá, 3 chuyển hoá), u8 sẵn sàng, str chữ, u8 tỉ lệ %, u64 phí, u8 tiền phí (0 Xu, 1 Xu khóa: thiếu thì lấy cả Xu), u64 Lượng, u8 n`, n món sẽ ra: `u32 mã, str tên, u16 số lượng`, rồi thuộc tính riêng. Chữ như cửa sổ của game ("Cần: 19 Xu khóa (không đủ sẽ sử dụng cả Xu)\nCần: 0 Lượng\nTỉ lệ thành công: 16%"); chưa sẵn sàng thì là lời nhắc, hay thêm dòng lý do cuối (thiếu tiền, tỉ lệ ≤ 40%, túi đầy) |
| 111 | SmithResult | kết quả "bắt đầu": `u8 việc, u8 kết quả (1 thành công, 0 thất bại), str chữ, u8 n`, n món sau việc (món vừa nâng, đá nhận được, nguồn và đích): `u8 ô túi`, rồi như một món của Bag. Sau đó CharacterInfo (tiền), BagSlots, Durability, DailyQuest (tiến độ). Không làm được thì chỉ Notice |
| 114 | LuongMenu | `u32 mã NPC, str tên NPC, str lời ("Con muốn đổi gì."), u8 n`; mỗi lựa chọn: `u8 số chọn, str chữ ("50 lượng nhận 55.000 Xu khóa"), u64 Lượng, u8 loại tiền nhận, u64 số nhận` |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |

Như trong game, server giữ bảng lựa chọn tạo nhân vật và gửi cho client (gói 6); client vẽ các hàng ‹ › theo bảng đó.

Cũng như game, không có gói để client hỏi túi đồ hay nhiệm vụ: server **tự gửi** CharacterInfo, cả túi (Bag) và nhiệm vụ (Quests) lúc vào game, và gửi lại gói nào đổi sau mỗi thao tác. Sau TalkNpc, server gửi theo thứ tự: NpcSay, QuestDone, Notice, rồi CharacterInfo, Bag, Quests (gói nào không có gì thì bỏ). Sau UsePortal: Map, Mobs, Players, GroundList (khi bản đồ có đồ rơi), rồi như trên. Các gói 51–55 đến bất cứ lúc nào (do người khác), xen giữa các trả lời; client không được coi gói nào sau một thao tác là trả lời của nó chỉ vì đến sau. Sau một thao tác, túi đổi ít (tối đa 8 ô) thì server chỉ gửi các ô đổi (BagSlots), nhiều hơn thì gửi lại cả túi (Bag); chỗ nào trong bảng ghi "Bag" sau một thao tác là một trong hai gói này. Sau trận và khi nhận quà boss, server vẫn gửi cả túi.

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- gửi gói 5–22, 40–42, 50, 60–61, 70, 80–99, 100, 110–115 khi chưa đăng nhập, hoặc gói 8–22, 40–42, 50, 60–61, 70, 80–99, 100, 110–115 khi chưa vào game;
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục, kênh chat lạ;
- 60 giây không nhận gói nào (client nên Ping mỗi ~20 giây);
- sai mật khẩu 5 lần trong một kết nối;
- nhân vật vào game ở kết nối khác (gói Kicked trước);
- client không đọc kịp: 256 gói của người khác đang chờ ghi (Kicked), hoặc ghi một gói quá 10 giây;
- gửi gói quá nhanh ("Gửi gói quá nhanh", [Giới hạn](#giới-hạn-kết-nối-đăng-ký-tần-suất-gói));
- IP đã có đủ số kết nối cùng lúc: kết nối mới nhận Error "Quá nhiều kết nối từ địa chỉ này" rồi bị đóng ngay.

## Luật

**Tài khoản** (`src/rules.rs`), cùng độ dài và câu báo lỗi với `games/Assets/Games/Core/Auth/AccountRules.cs` (form đăng ký trong game, bản 1.1.1): tên đăng nhập 6–50 ký tự (chữ không dấu, số, `_`), mật khẩu 6–50, họ và tên 3–100, ngày sinh không sau hôm nay và trong 100 năm, số điện thoại chỉ chữ số. Đổi luật thì đổi cả hai bên; các ca test giống các ca của `CoreTests.cs`.

**Nhân vật** (`src/characters.rs`), cùng nội dung với `CharacterOptionSet` và `AccountRules.CheckCharacterName` bên Unity: sáu hàng Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ (bộ lựa chọn hiện là bộ tạm); tên 5–15 ký tự gồm chữ, số, dấu cách, đưa về NFC; mỗi tài khoản một nhân vật; tên không trùng trên cả server (không phân biệt hoa thường).

Nhân vật mới: cấp 1, đầy HP (theo hệ, xem [Chỉ số](#chỉ-số-theo-hệ)), 0 EXP, 0 Xu, ở chỗ xuất hiện trong `data/world.toml`. **EXP lên cấp theo bảng mốc của game gốc** (`level_exp` trong `data/world.toml`): 249 cặp lấy từ gói kết thúc trận cộng cấp 1, 2 từ hồ sơ nhân vật. Cấp 1 cần 50, cấp 2 cần 100, cấp 3 cần 150, cấp 21 cần 2.041; cấp tối đa 251. EXP lưu trong cấp hiện tại (gói CharacterInfo gửi EXP trong cấp và EXP cần để qua cấp).

Lên cấp: EXP dư chuyển sang cấp sau, có thể lên nhiều cấp một lúc; mỗi cấp được 4 điểm tiềm năng, 1 điểm kỹ năng, Thể Lực tự +1; lên cấp thì hồi đầy HP.

**Túi đồ** (`src/items.rs`): 42 ô như game. Nhân vật mới có sẵn `start_items` (bộ mẫu: 10 bình máu, 10 bình nội lực, kiếm gỗ, áo vải).

Thêm đồ vào túi: dồn vào ô cùng loại còn chỗ (bình máu xếp tới 99), rồi sang ô trống nhỏ nhất; không đủ chỗ cho tất cả thì không thêm gì.

Mật khẩu băm PBKDF2-SHA256, 60.000 vòng, muối 16 byte (như `LocalAuthService` bên Unity). Việc băm chạy trong `spawn_blocking`, và số lần băm cùng lúc tối đa bằng số nhân CPU (`Shared::hashing`): nhiều kết nối gửi Login liên tục chỉ phải xếp hàng, không chiếm hết CPU.

## Thế giới: bản đồ, NPC, cổng, di chuyển

Nội dung ở **`data/world.toml`** (`src/world.rs`), không ở database và không ở code: điểm xuất hiện của nhân vật mới, bản đồ (kích thước), NPC (bản đồ, x, y), cổng (chỗ đứng, chỗ đến, cấp tối thiểu), quái, nhiệm vụ. Bộ hiện có là **thế giới thật của game gốc**: 13 bản đồ thường (M1 Làng Thanh Khê, M2 Trại Vân Sơn, M25 Rìa Hồng Giang, M4 Hồng Giang, M10 Cửu Phong, M5 Lạc Cốc, M8 Bạch Nham, M13 Phong Nguyên, M11 Tiên Cốc, M12 Tam Khê, M14 Huyền Hồ, M6 Tân Trạch, M7 Nguyệt Đàm), mã bản đồ = số sau "M", kích thước theo lưới `s2c/11` (M6 chưa bắt được lưới nên theo NPC xa nhất). Có NPC đúng mã, đúng chỗ; cổng nối các bản đồ này với cấp tối thiểu của bản đồ đích; 82 loại quái, boss và quái tỷ thí, chỉ số đo trên các trận đã ghi (`data/mobs.json`, `tools/mobs-from-battles.ts`; 7 loại chưa gặp trận nào thì ước lượng theo cấp); 453 chỗ quái (số con một khu như game gốc; chỗ đứng là tạm vì game gốc cho quái đi lại); và nhiệm vụ chính 2–45. Chưa có: các bản đồ sự kiện (Luyện Ngục M15, M18–M23, Hang Bạch Hổ M24); NPC lính canh có nhiều chỗ đứng cùng mã thì chỉ giữ chỗ đầu. Phần này sinh bằng `python3 tools/world-from-data.py` từ `data/maps.json`, `data/quests.json`, `data/items.json` ở gốc repo, ghi vào vùng có dòng đánh dấu cuối `world.toml`; phần trên (luật, kỹ năng, vật phẩm bình máu) vẫn sửa tay. Test dùng thế giới mẫu nhỏ `tests/sample-world.toml` (`Catalog::sample()`). Database chỉ lưu nhân vật đang ở bản đồ nào, toạ độ nào. Sửa file rồi khởi động lại server; muốn dùng file khác thì `--data`.

**Lưới ô của bản đồ** ở `data/maps/` (`src/layout.rs`): mỗi file `<mã gốc>.bin` là lưới một bản đồ của game gốc (tileset, hai ảnh nền, ba lớp ô), xuất từ gói `s2c/11` đã bắt bằng `npm run export:maps` (18 file: 12 bản đồ thường M1, M2, M4, M5, M7, M8, M10–M14, M25 và 6 bản đồ sự kiện M15, M18–M21, M24). `data/maps/maps.toml` gán lưới cho bản đồ của `world.toml`: mã bản đồ là số sau "M", nên 12/13 bản đồ thật có lưới; M6 Tân Trạch chưa bắt được gói `s2c/11`. Server gửi lưới trong gói Map; client không giữ dữ liệu bản đồ, chỉ giữ ảnh. Lưới cũng là luật đi lại: server kiểm Move theo loại ô (dưới đây), chỉ khi lưới đúng cỡ `width` × `height` của bản đồ (có test kiểm cho thế giới thật).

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

**Kiểm tra di chuyển** (`src/movement.rs`). Client tự chạy vật lý như game gốc (`PlatformBody` của Unity, [06-map-mobs](../docs/app/events/06-map-mobs.md#đi-lại)) rồi gửi Move với chỗ chân và trạng thái; server chỉ nhận khi:

- vị trí nằm trong bản đồ;
- tốc độ theo thùng quãng đi của mỗi trục: ngang 217 đơn vị/giây (game gốc chạy 13 đơn vị client mỗi tick 40 ms), dọc 400 (rơi nhanh nhất 16 đơn vị server mỗi tick). Thời gian giữa hai gói đổ vào thùng, mỗi bước trừ đi; thùng chứa tối đa một giây đi cộng 32. Gói đến dồn sau lúc mạng chậm vẫn được, đứng yên lâu rồi nhảy xa vẫn bị chặn;
- theo lưới (bản đồ có lưới đúng cỡ), với loại ô là trường bit của game gốc (0x10 mặt đứng, 0x20 thang, 0x41/0x42 dốc, 0x08 đầu đi qua được):
  - đứng, chạy, chạm đất thì chân ở mặt đứng (mép trên ô đất, mặt dốc, lệch tối đa 6) dưới giữa hay hai mép hitbox, hoặc ở đáy bản đồ;
  - rơi không xuyên qua mép trên một hàng ô đất phẳng có ở cả cột cũ lẫn cột mới (nền chỉ chặn từ trên xuống; nhảy từ dưới lên xuyên nền được, như game gốc; rơi chéo qua góc bục, hay qua dốc, thì client không đứng lại nên server không chặn);
  - nhảy hay rơi thì không cao hơn chỗ đứng (hay thang) gần nhất server thấy quá 136 + 32 (lực nhảy 16, trọng lực 1 mỗi tick), trừ khi ngay dưới chân trong tầm đó có mặt đứng hay thang (chạm bục một tick rồi nhảy tiếp giữa hai gói). Chân chạm mặt đứng ở gói nào thì chỗ đứng gần nhất cập nhật ở gói đó, kể cả khi gói ghi trạng thái khác;
  - ở trạng thái nhảy lên tối đa 1,2 giây (game gốc 16 tick = 0,64 s); đang rơi thì không đi lên;
  - đi lên khi nhảy, rơi, chạm đất thì đầu (chân − 32) không vào ô thiếu bit 0x08 (trần);
  - bám thang, leo thang thì thân ở ô thang; rời thang thì cách ô thang tối đa một ô.

Đi ngang không có tường, như game gốc (chỉ có biên bản đồ). Client đứng ở đáy bản đồ (cột không có nền bên dưới) là `y = cao`; server đổi thành `cao − 1`. Gói Move bản cũ (không có trạng thái) bị coi là đứng hay chạy, nên ở bản đồ có lưới không gửi được vị trí trên không: client Unity cần gửi bản mới. Vào game và qua cổng thì server đặt chân xuống mặt đứng đầu tiên bên dưới, như client lúc mở bản đồ (chỗ xuất hiện `(1, 90, 640)` thành `(1, 90, 672)` trên nền M1). Không hợp lệ thì server giữ vị trí cũ và gửi Position. Vị trí được lưu vào database khi nói chuyện, qua cổng, đổi tài khoản và thoát.

Đối chiếu dữ liệu: trên 12 bản đồ có lưới, mọi NPC và cổng đều tới được khi đứng trên mặt đất; 11/416 chỗ quái đứng (tạm, game gốc cho quái đi lại) phải nhảy lên mới đủ gần để thách đấu. Chưa có: bay bằng cánh (client có, server chưa có món cánh), lưới M6. Người chơi khác cùng bản đồ: mục [Nhiều người chơi](#nhiều-người-chơi).

## Nhiều người chơi

Code ở `src/server/presence.rs` (ai đang trong game, gửi chéo giữa các kết nối) và `src/chat.rs` (luật chat). Mẫu nội dung là game gốc ([09-players-chat](../docs/app/events/09-players-chat.md)): danh sách người trong khu lúc vào (`s2c/1263`), vào/ra (`1167`/`1170`), vị trí (`1262`, mỗi 100 ms), cấp (`1253`), chat. Giao thức là của project (gói 50–56 ở trên).

**Danh sách người chơi** (`Shared::presence`) giữ mỗi nhân vật đang trong game: bản đồ, chỗ đứng, tên, cấp, hệ, ngoại hình, đang trong trận hay không. Mỗi kết nối có một kênh nhận gói của người khác (tối đa 256 gói); vòng chính của kết nối chờ cả gói từ client lẫn kênh này và là nơi duy nhất ghi ra socket, nên gói không chen nhau. Gói của người khác được ghi trước khi xử lý gói mới của client.

| Việc | Ai nhận gì |
|---|---|
| Vào game, qua cổng tới | mình: Players (những người đang ở đó); người ở bản đồ đó: PlayerEnter |
| Qua cổng đi, thoát, mất kết nối, bị đẩy ra | người ở bản đồ cũ: PlayerLeave |
| Đi (Move được nhận) | người cùng bản đồ: PlayerMove kèm trạng thái, hướng, tối đa một gói mỗi 100 ms mỗi người (`MOVE_EVERY`); các bước ở giữa gộp lại, vị trí và tư thế cuối luôn được gửi (cả khi chỉ đổi tư thế tại chỗ, như chạm đất rồi đứng). Move bị từ chối thì không gửi |
| Vào trận, hết trận, lên cấp | người cùng bản đồ: PlayerUpdate. Người đang trong trận vẫn hiện trên bản đồ (game gốc thì ẩn đi) |

Gói theo bản đồ còn nằm trong kênh lúc mình qua cổng thì bị bỏ, để người ở bản đồ cũ không hiện lên bản đồ mới. Vị trí người khác thấy là vị trí server đã kiểm (như Position), không phải vị trí client khai.

**Chat** (c2s Chat, s2c Chat):
- Kênh bản đồ tới người cùng bản đồ; kênh thế giới tới mọi người đang trong game; người gửi cũng nhận lại tin của mình (client hiện đúng chữ server đã làm sạch, như game gốc hiện chữ server trả).
- Làm sạch: đưa về NFC, bỏ ký tự vô hình (zero-width, đảo chiều chữ), xuống dòng, tab và mọi khoảng trắng thành một dấu cách, gộp dấu cách, bỏ hai đầu. Còn trống thì báo "Chưa nhập nội dung chat." (chữ game gốc); quá 120 ký tự thì báo "Tin nhắn dài quá, tối đa 120 ký tự".
- Giới hạn tần suất (`chat::RateLimit`, thùng token mỗi nhân vật): bản đồ liền 3 tin rồi 1 tin mỗi 2 giây; thế giới 1 tin mỗi 10 giây. Quá thì báo "Bạn chat quá nhanh" (chữ game gốc).
- **Tin của server** (kênh 2, mã người gửi 0): `Presence::announce`. Khi chạy `cargo run`, gõ một dòng vào terminal của server là gửi tới mọi người đang trong game.
- Chưa có: chat riêng, lọc từ cấm (game gốc che bằng `*`), chặn chat và báo cáo người chơi, chat thế giới tốn 5 Lượng như game gốc.

**Mỗi nhân vật một kết nối.** EnterGame với nhân vật đang trong game ở kết nối khác thì kết nối cũ nhận Kicked ("Nhân vật đã vào game ở nơi khác") rồi bị đóng. Kết nối mới **chờ** kết nối cũ rời game xong (đang trong trận thì tính bỏ chạy, thả quái; lưu HP, vị trí) rồi mới đọc nhân vật, nên vị trí và HP luôn là của kết nối cũ lúc bị đẩy ra. Kết nối cũ không rời được trong 15 giây (hiếm: kết nối cũ không đọc thì ghi một gói quá 10 giây là bị đóng) thì kết nối mới nhận Error "Nhân vật đang thoát ở nơi khác, hãy thử lại". Người cùng bản đồ thấy PlayerLeave rồi PlayerEnter cùng mã nhân vật.

**Client không đọc kịp**: kênh 256 gói đầy thì kết nối đó bị đẩy ra ("Kết nối quá chậm, server đã ngắt"); ghi một gói quá 10 giây (`WRITE_TIMEOUT`) thì đóng. Một client chậm không làm chậm người khác: gửi chéo không bao giờ chờ.

Tìm người theo bản đồ hiện là duyệt cả danh sách dưới một khoá chung: đủ cho vài trăm người. Đông hơn thì chia theo bản đồ, hay theo khu như game gốc (mỗi khu tối đa 20 người).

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
- Kỹ năng của quái là `skills` nếu khai, không thì mọi kỹ năng cùng hệ với quái, kể cả các kỹ năng chỉ tăng chỉ số hay trừ nội lực (Kim Cang Hộ Thể, Độc Thủy Ám Thuật… như game gốc).
- Server gửi BattleCast với bên 1.

- **Lượt**: người chơi đi trước, mỗi lượt `turn_secs` giây (30). Hết giờ thì mất lượt (BattleSkip) và quái đi.
- **Hết trận**: HP một bên về 0. Bỏ chạy: giữ HP lúc đó, không thưởng.
  - **Thắng:** EXP, Xu, tiến độ bước nhiệm vụ diệt quái; đồ rơi xuống đất chỗ mình đứng, phải nhặt mới vào túi ([Đồ rơi](#đồ-rơi)). Cách tính như game gốc, đo trên 66.807 trận thắng (bộ F3, 01–22/11):

    ```text
    d   = cấp mình − cấp quái
    EXP = EXP gốc của quái × f(d) + 2 × giọt nước + 4 × sao      (phần sao, giọt không đổi theo cấp)
    f(d)= 1 − 1% × d khi d > 0;  1 + 2,5% × min(−d, 8) khi d ≤ 0
    Xu  = 2 × thỏi vàng                                           (quái không cho Xu gốc)
    d > 20: không được EXP, Xu nào                               (2.847/2.847 trận ở d = 21 đều 0)
    EXP gốc (quái không khai exp) = round(1,113 × cấp quái^1,522) (cấp 10: 37, cấp 46: 378, cấp 95: 1.141)
    ```

    EXP gốc khớp trong ±5% với 38 loại quái cấp 7–95. Khi khớp phải trừ các trận có vật phẩm x2 EXP (nhân đôi cả EXP gốc lẫn sao, giọt; Xu không đổi). Server làm x2 như vậy ([Vật phẩm](#x2-exp)).
  - **Thua:** như game gốc, **hồi đầy HP** (243/259 trận ngay sau trận thua bắt đầu đầy HP) và **mất EXP** theo cấp: `round(0,615 × cấp^1,36)`, kèm Notice "Thua trận, mất N kinh nghiệm". Công thức khớp 245 dòng nhật ký của game (cấp 15 mất 25, cấp 22 mất 41, cấp 40 mất 93, cấp 115 mất 391; lệch tối đa 1) và không phụ thuộc quái. Không xuống cấp: EXP trong cấp không âm. **Thua boss** (`boss = true`) thì không mất EXP, như game gốc (docs/app/events/10-quests.md#boss).
- **HP mang qua trận** (vào trận với HP đang có, hết trận lưu lại). **Nội lực thì không**: vào trận là 0/100 (100 = 4 thành), hết trận là mất, như game gốc. Nộ cũng bắt đầu từ 0.
- **Thoát hay mất kết nối giữa trận** tính là bỏ chạy: thả quái, lưu HP, vị trí.
- Đang trong trận thì không đi lại, nói chuyện, qua cổng, vào game lại hay thách đấu con khác (server báo "Đang trong trận").
- Kết quả trận (HP, EXP, cấp, Xu, nhiệm vụ) lưu trong một transaction như mọi thao tác khác; đồ rơi chỉ ở bộ nhớ (trên đất) tới khi có người nhặt.

**Quái trên bản đồ**: mỗi `[[spawn]]` là một con đứng ở (x, y). Một con chỉ một người đánh một lúc (trừ boss thế giới có máu chung, [Boss nhiều người](#boss-nhiều-người)); bị đánh thắng thì biến mất `respawn_secs` giây (thua hay bỏ chạy thì sẵn sàng ngay). Trạng thái quái giữ trong bộ nhớ server (`src/mobs.rs`), tắt server thì mọi con hồi sinh.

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
drops = [{ item = 1, qty = 1, chance = 0.3 }]   # rơi xuống đất, thêm vào bảng [[drop_band]] (mục Đồ rơi)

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

Lôi yếu nhất ở cấp 1 vì Tấn công khởi đầu chỉ 9, như game gốc. Nếu quái không dùng kỹ năng thì Lôi thắng Lợn Rừng 95%, Sói Xám 42%. Boss nhiều người đánh (máu chung): mục [Boss nhiều người](#boss-nhiều-người).

## Boss nhiều người

Code ở `src/boss.rs` (luật, thuần, thời gian truyền vào để test), `src/server/boss.rs` (đồng hồ, gói) và phần trận ở `src/server/fight.rs`. Mẫu nội dung là **Bạch Hổ Thống Lĩnh** của game gốc ([17-bach-ho](../docs/app/events/17-bach-ho.md)): mỗi tối một phiên, mọi người cùng đánh vào **một thanh máu**, mỗi người vẫn đánh trận match-3 một mình với boss.

**Cấu hình** là bảng `[[world_boss]]` trỏ vào một `[[spawn]]` (boss `boss = true` bình thường không đổi gì: vẫn một người một con):

```toml
[[world_boss]]
spawn = 6                 # con quái [[spawn]] là boss; hp của [[mob]] không dùng
hp = 300                  # máu chung (game gốc giấu máu thật: s2c/21 gửi -1, s2c/1275 gửi phần nghìn)
daily = "21:00"           # giờ Việt Nam; không khai thì luôn mở, chết thì xuất hiện lại sau respawn_secs của spawn
open_mins = 60            # mở bao lâu mỗi ngày; hết giờ mà chưa chết thì boss tẩu thoát, không ai có quà
top = 5                   # số người đứng đầu mỗi bậc nhận top_reward
top_reward = { xu = 100 }
killer_reward = { items = [[2, 1]] }      # quà: xu, xu_khoa, items = [[mã, số lượng]] (vào thư, đã khoá)

[[world_boss.tier]]       # không khai thì 4 bậc của Bạch Hổ (dưới)
min_level = 1             # max_level không khai: không giới hạn trên
threshold = 20            # sát thương tối thiểu để có quà
reward = { xu = 50, items = [[1, 1]] }   # quà tham gia (mặc định 5.000 Xu khóa + 1 Đá cấp 5, mã 415)
```

| Luật | Game gốc | Server |
|---|---|---|
| Lịch | 21:00 mỗi ngày; người dùng xác nhận 21:00, giờ hết 21:59 là [Suy luận] | `daily`, `open_mins` (mặc định 60) |
| Một trận | Một mình đấu boss trên bàn cờ như đánh quái (`c2s/15`, `s2c/22`), 30 s mỗi lượt [Đo BH2] | trận thường (`battle.rs`, bàn và bộ sinh số riêng mỗi người, CRC như cũ); không ai giữ riêng con boss (`mobs.rs` không dùng) |
| Sát thương | Mọi người cùng đánh vào một thanh máu [Cẩm nang] | mỗi nước (kiếm, kỹ năng) trừ phần sát thương vừa gây vào máu chung dưới `Mutex` của boss (không giữ qua `.await`); quá máu còn lại thì chỉ tính phần còn lại; trước mỗi lượt máu boss trong trận đặt lại bằng máu chung, nên khối chỉ số của quái trong BattleTurn/BattleCast là máu chung; boss hồi máu (tim, kỹ năng) không hồi máu chung [Đoán] |
| Máu về 0 | Trận đang đánh kết thúc ngay, `won`, 0 EXP [Đo BH2] | đúng một lần chết mỗi phiên; trận của mọi người đang đánh boss kết thúc thắng (BattleEnd 1, 0 EXP, 0 Xu, không đồ rơi); nước đi đến sau lúc đó không được tính |
| Thua | Hồi đầy máu, không mất EXP, vào lại ngay [Đo BH2] | như thua boss: hồi đầy HP, không mất EXP; chỉ mình ra, sát thương đã gây vẫn giữ, vào lại ngay được |
| Thoát, mất kết nối, bị đẩy ra | [Chưa rõ] | tính là bỏ chạy như trận thường; sát thương đã gây vẫn giữ (đã trừ từng nước) |
| Hao đồ | Khoảng 1 độ bền mỗi món mỗi trận [Đo BH2] | như trận thường |
| Bậc | Theo cấp: 30–50 ngưỡng 3.000; 51–100 ngưỡng 12.000; 101–150 và 151+ ngưỡng 30.000 [Đo BH2, `s2c/1275`] | mặc định đúng như vậy; bậc tính theo cấp lúc vào đánh lần đầu trong phiên; dưới bậc đầu thì không vào được ("Cần đạt cấp 30 …") |
| Quà tham gia | Ai đủ ngưỡng bậc mình nhận thư "Quà tham gia Bạch Hổ" của Hệ Thống lúc boss chết: "Bạn đã đánh Bạch Hổ Thống Lĩnh ngày 21/11/2026 đủ ngưỡng tham gia của bậc 51-100", bậc 2 là 5.000 **Xu khóa** + 1 Đá cấp 5 (đã khoá) [Đo BH2] | đủ ngưỡng thì nhận thư `reward` của bậc, mặc định 5.000 Xu khóa + 1 Đá cấp 5 (mã 415), cùng chữ (tiêu đề dùng cả tên boss: "Quà tham gia Bạch Hổ Thống Lĩnh") [Đoán cho bậc 1, 3, 4] |
| Top, kết liễu | Top 5 sát thương và người kết liễu (phải đủ sát thương tối thiểu) có quà qua Hòm thư [Cẩm nang]; quà chưa đo | `top` người đầu mỗi bậc (đủ ngưỡng) thêm thư `top_reward` ("Quà hạng N …"); người kết liễu (đủ ngưỡng bậc mình) thêm thư `killer_reward` ("Quà kết liễu …"); mặc định không có gì [Đoán: top theo từng bậc, ngưỡng của người kết liễu là ngưỡng bậc, chữ hai thư này] |
| Hết giờ | Không ai nhận [Cẩm nang] | tẩu thoát: trận đang đánh kết thúc như bỏ chạy, báo "… đã tẩu thoát", không quà |
| Nhận quà | Hòm thư: `s2c/1222` (thư mới), `s2c/1256` "Quà tham gia Bạch Hổ đã gửi vào hộp thư" ngay lúc boss chết [Đo BH2] | [Hòm thư](#hòm-thư): mỗi phần quà (tham gia, top, kết liễu) một thư, gửi ở nhịp sau của đồng hồ boss cho mọi người có quà, đang đánh, đã ra trận hay đã thoát. Người đang online nhận BossReward (tóm tắt), MailNew mỗi thư, MailUnread, Notice. Quà nằm trong thư tới khi nhận, nên túi đầy không mất gì. Mỗi thư có khoá chống trùng (boss, lúc mở phiên, nhân vật, loại quà): lỗi database thì thử lại sau 5 giây (`PAYOUT_RETRY_MS`), thư đã gửi không gửi lại |
| Tin của server | `s2c/45`: "… đã phá vỡ Phong Ấn, đang ẩn náu tại …", "… vừa bị tiêu diệt bởi @…, công lớn thuộc về @… (51-100) và @… (30-50)" [Đo BH2] | cùng câu (kênh 2), người đứng đầu mỗi bậc; câu tẩu thoát là [Đoán] |
| Nhiệm vụ | | bước "Gây N sát thương" cộng phần sát thương thật sự trừ vào máu chung (thắng, thua hay thoát); nhiệm vụ ngày "Tiêu diệt Boss" đếm khi trận thắng (boss chết) và quái có `boss = true` |

**Máu chung tới người chơi.** Ai đã vào đánh trong phiên (kể cả đã thua, đang chờ) nhận BossHp qua kênh của `presence`, tối đa một gói mỗi 300 ms (`HP_EVERY_MS`); các lần trừ ở giữa gộp lại, máu cuối luôn được gửi (đồng hồ của boss, nhịp 100 ms); lúc boss chết gửi ngay máu 0. Lúc phiên hết mỗi người nhận BossBoard của mình (như "Kết quả Bạch Hổ"), người ở bản đồ của boss nhận lại Mobs (boss trạng thái 2). Client hỏi bảng bất cứ lúc nào bằng c2s BossBoard. Trong gói Mobs, boss thế giới có trạng thái 0 khi đang mở (ai cũng thách đấu được), 2 khi chưa xuất hiện, đã chết, đã tẩu thoát.

**Đồng hồ** (`server::boss::run`, chạy cùng `serve`): mở phiên đúng giờ, tẩu thoát khi hết giờ, phát máu đang chờ, gửi thư quà. Trạng thái boss (phiên, máu, sát thương từng người) chỉ ở bộ nhớ: tắt server giữa phiên thì phiên đó mất (game gốc cũng chỉ có một phiên mỗi tối); có lịch thì chạy lại trong giờ là mở phiên mới đầy máu tới hết giờ. Quà chỉ ở bộ nhớ từ lúc boss chết tới nhịp đồng hồ sau (≤ 100 ms) và trong lúc chờ thử lại khi database lỗi: tắt server đúng lúc đó thì mất quà của phiên đó; thư đã gửi thì nằm trong database. Đường trao quà thẳng lúc hết trận cũ trong `fight.rs` (BattleEnd, `boss_over`) không còn trao gì (`Pool::claim` luôn `None`).

**Kết nối** giữ phiên boss đã vào đánh (`Conn::boss`, kênh `watch` của boss): vòng chính chờ cả kênh này, nên boss chết thì trận đang đánh kết thúc ngay dù người đó đang chờ tới lượt. Khoá của boss có thể giữ khi đẩy gói vào kênh của người khác (để máu đi đúng thứ tự); `presence` không lấy khoá của boss.

**Chưa có**: Bạch Hổ thật trong `data/world.toml` (Hang Bạch Hổ M24 và Luyện Ngục M15 chưa có trong thế giới; chỉ số trận của boss cấp 155 chưa đo: với công thức chênh cấp hiện tại, người cấp 30–100 đánh quái cấp 155 chỉ còn 10% sức đánh (sàn của hệ số cấp), mà game gốc mỗi nước khoảng 130 sát thương (app, 21/11)); Bình Huyết Linh; +3 Điểm năng động; bảng `c2s/1252` riêng (BossBoard đã gồm cả hai bảng của game gốc).

## Hòm thư

Code ở `src/mail.rs` (luật, Store, gói) và `src/server/mail.rs` (gói 80–85). Mẫu là Hòm thư của game gốc ([14-npc](../docs/app/events/14-npc.md#hòm-thư), [11-panels](../docs/app/events/11-panels.md)). Chỉ server gửi thư (người gửi "Hệ Thống"): quà boss thế giới, tiền Chợ trời, món Chợ trời hết hạn hay thu hồi lúc túi đầy. Thư gửi được cho nhân vật offline; người đang online nhận MailNew và MailUnread ngay.

| Luật | Game gốc | Server |
|---|---|---|
| Một thư | Tiêu đề, nội dung, người gửi, giờ gửi, đã đọc, có quà, đã nhận; quà là vật phẩm, tiền là vật phẩm `#40` Xu, `#41` Xu khóa, `#42` Lượng [Đo G1] | như vậy, tiền ở ba trường riêng; thêm hạn (không bắt buộc). Món giữ khoá, cấp cường hoá, hệ, phẩm chất, cả độ bền (đồ đã dùng gửi qua Chợ trời không bị đầy lại) |
| Nhận | Cả thư hoặc không gì; thư chỉ có tiền nhận được dù túi đầy; túi không đủ chỗ: "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa", không lấy gì kể cả tiền [Đo G1] | như vậy. Món chồng được thì cộng vào chồng cùng khoá, cấp, hệ, phẩm chất (`items::add_grants`); món có độ bền mỗi món một ô trống thấp nhất |
| Nhận hết | Nhận từng thư còn chỗ, bỏ qua thư không đủ chỗ; "Đã nhận quà của N thư", "Đã nhận quà của N thư, rương đã đầy", "Rương đã đầy. …", "Không có quà nào để nhận"; thư nhận bằng Nhận hết vẫn chưa đọc [Đo G1] | như vậy, đi từ thư mới nhất tới cũ nhất [Đoán: thứ tự game gốc chưa đo], trên mọi thư của nhân vật (kể cả ngoài 50 thư đang hiện) |
| Danh sách | 50 thư mới nhất [Cẩm nang] | 50 thư mới nhất, mới trước |
| Hết hạn | Thư hết hạn vẫn trong danh sách, không nhận được [Cẩm nang]; cờ trên dây chưa thấy | cờ "hết hạn" trong đầu thư; nhận thì "Thư đã hết hạn, không nhận quà được nữa" [Đoán chữ]. Thư hiện có (quà boss, Chợ trời) đều không hết hạn |
| Chấm đỏ | `s2c/1220` sau mỗi lần mở, nhận, xoá: còn thư chưa đọc [Đo G1] | MailUnread sau mở, nhận, xoá, thư mới; lúc vào game chỉ gửi khi còn thư chưa đọc |
| Xoá một thư | Xoá cả thư còn quà; client hỏi lại [Đo G1] | như vậy |
| Xóa hết | **Xoá mọi thư, kể cả thư còn quà chưa nhận**; người chơi đã mất quà như vậy (manina2, G1) | **Khác game gốc, cố ý:** chỉ xoá thư không còn gì để nhận (không có quà, đã nhận, đã hết hạn); thư còn quà ở lại. Báo "Đã xoá N thư" như game gốc; không xoá được thư nào thì "Không có thư nào để xoá (thư còn quà không bị xoá)" [Đoán chữ] |
| Đang trong trận | [Chưa rõ] | xem, mở được; nhận, xoá thì "Đang trong trận" |

**Không nhận hai lần.** Nhận quà chạy trong một transaction: khoá dòng nhân vật (`FOR NO KEY UPDATE`, chặn cả `update_player` của cùng nhân vật), khoá các dòng thư (`FOR UPDATE`), cộng tiền, ghi túi, đánh dấu đã nhận, rồi commit. Hai lần nhận cùng một thư cùng lúc thì lần sau thấy thư đã nhận (có test trên PostgreSQL). Server không giữ túi trong bộ nhớ, nên sau khi nhận chỉ đọc lại nhân vật (qua `act`) rồi gửi CharacterInfo, BagSlots.

**Gửi trùng.** Thư có thể mang khoá chống trùng (`dedup_key`, duy nhất theo người nhận): gửi lại cùng khoá thì không thêm thư. Quà boss dùng khoá này để thử lại sau lỗi database mà không thành hai thư.

**Chưa có**: thư giữa người chơi; mã quà tặng (Hương Lão, `c2s/1223`, thư "Quà Alpha Test…"); thư quà đạt cấp; trang quản trị gửi thư.

## Chợ trời

Code ở `src/market.rs` (luật, Store, gói) và `src/server/market.rs` (gói 90–95, việc trả món hết hạn). Mẫu là Chợ trời của Ngọc Nga (NPC 104, M1) trong game gốc ([14-npc](../docs/app/events/14-npc.md#ngọc-nga) và các mục sau: bố cục, Mua, Đăng bán, Thu hồi, Gia hạn).

| Luật | Game gốc | Server |
|---|---|---|
| Mở chợ | Nút Chợ trời của thanh công cụ mở thẳng, ở bản đồ nào cũng được (Tiheo2 ở M2 xem, mua được); Ngọc Nga chỉ mở cùng cửa sổ [Đo CT1, NP1] | không cần đứng gần NPC nào, ở bản đồ nào cũng được, cả xem, đăng bán, mua, thu hồi, gia hạn. Đang trong trận thì chỉ xem |
| Đăng bán | Phí 1.000 Xu, bán 24 giờ, giá Xu cho cả lần đăng, tối đa 100.000.000; món đã khoá: "Vật phẩm không thể rao bán!"; "Rao bán vật phẩm thành công" [Đo CT1] | như vậy, cả số lượng (một phần chồng). Giá thấp nhất 1.000 Xu [Đoán: món rẻ nhất trong 592 món đúng 1.000]; mỗi người tối đa 20 món đang bán [Đoán]. Món rời túi và phí trừ trong cùng transaction |
| Mua | Túi đầy: "Rương đã đầy…", không mất Xu; mua được: Xu trừ, món vào túi **không khoá**, người mua đăng bán lại được ngay [Đo CT1, NP1] | như vậy, giữ độ bền, cấp cường hoá, hệ, phẩm chất. Không mua được món của chính mình [Đoán]. Món đã bán, thu hồi, hết hạn: "Vật phẩm không còn trên chợ" [Đoán chữ] |
| Tiền bán được | Thư Hệ Thống "Chợ trời: đã bán vật phẩm": "Thú cưng Slime x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu, thực nhận 19.000 Xu."; người bán online nhận thư mới ngay, Xu chỉ cộng khi nhận thư [Đo NP1] | đúng chữ đó; phí chợ làm tròn xuống [Đoán]. Thư gửi trong cùng transaction với lần mua |
| Thu hồi | Món về túi, "Đã nhận lại vật phẩm …", phí không hoàn [Đo CT1] | như vậy. Túi đầy thì món về hòm thư ("Chợ trời: thu hồi vật phẩm"), "Rương đã đầy, … đã gửi về hộp thư" [Đoán: game gốc chưa thử] |
| Gia hạn | 1.000 Xu, cộng 24 giờ vào hạn cũ, "Gia hạn vật phẩm thành công" [Đo NP1]; sau này bị đóng ("Chức năng gia hạn đang tạm đóng", 21/11) | có, như NP1 |
| Hết hạn | Món hết hạn về hòm thư [luật bán của game gốc]; thư chưa đo | đồng hồ `market::run` (mỗi 30 giây, chạy cùng `serve`) thôi bán món quá hạn và gửi thư "Chợ trời: vật phẩm hết hạn" mang món về [Đoán chữ]; món quá hạn không còn hiện ở các mục, vẫn hiện ở Đang bán tới khi về thư |
| Danh sách | 20 món mỗi trang, mới đăng trước; Đang bán là mục -1 [Đo CT1] | như vậy; Đang bán là mục 255 |

**Mục.** Game gốc có 9 mục theo loại đồ và giới tính: Vũ Khí, Nón Nam, Nón Nữ, Giáp Nam, Giáp Nữ, Nhẫn, Vật Phẩm Khác, Đá Quý, Vật Dụng. Dữ liệu vật phẩm của bản làm lại không có giới tính, nên mục tính từ vật phẩm lúc đăng (`market::category_of`): 0 Vũ Khí, 1 Nón, 2 Giày, 3 Giáp, 4 Dây Chuyền, 5 Nhẫn (theo ô trang bị), 6 Vật Phẩm Khác, 7 Đá Quý (`stone > 0`), 8 Vật Dụng (có `use` hay là búa). Vẫn 9 mục, các mục 0, 1, 3, 5–8 giữ số của game gốc; hai mục Nữ thành Giày, Dây Chuyền (game gốc không có mục riêng cho hai ô này).

**Không bán hai lần.** Mọi việc đổi túi, tiền chạy trong một transaction: khoá dòng nhân vật (`FOR NO KEY UPDATE`) rồi khoá dòng món (`FOR UPDATE`), ở mọi đường cùng thứ tự. Hai người cùng mua một món: người sau chờ, rồi thấy món không còn `status = 0` và nhận "Vật phẩm không còn trên chợ" (có test trên PostgreSQL). Việc trả món hết hạn lấy món bằng `FOR UPDATE SKIP LOCKED` (món đang có người mua thì để lần sau). Khoá dòng nhân vật là `NO KEY UPDATE` để thư gửi cho người bán (khoá ngoại tới dòng người bán) không thành khoá vòng với người bán đang thu hồi chính món đó.

**Chưa có**: tìm món theo tên, xếp theo giá; mục theo giới tính; các gói `c2s/1193`–`1199` chưa rõ nghĩa của game gốc; lịch sử mua bán cho người chơi (dòng đã bán vẫn giữ trong database, `status`).

## Đồ rơi

Như game gốc ([13-drops-items](../docs/app/events/13-drops-items.md#đồ-trên-đất)): thắng quái thì đồ **rơi xuống đất**, không vào thẳng túi. Luật thuần ở `src/ground.rs` (bốc đồ, kho đồ trên đất, nhặt, gói tin), nối với kết nối ở `src/server/ground.rs`; cấu hình `[ground]` và `[[drop_band]]` trong `data/world.toml`.

| Luật | Game gốc | Server |
|---|---|---|
| Khi nào rơi | Chỉ trận thắng; 0/15 trận thua có đồ [Đo G1]. Quái thấp hơn mình quá 20 cấp không rơi gì (Cẩm nang, đúng ở NP1). Boss thế giới không rơi (Cẩm nang) | thắng quái đứng trên bản đồ, không quá `reward_max_gap` (20) cấp dưới mình; không rơi khi thua, bỏ chạy, thoát giữa trận, tỷ thí (spawn 0), boss thế giới. Boss bản đồ (`boss = true`) rơi như quái thường [đoán] |
| Chỗ rơi | Đúng chỗ nhân vật đứng, các món của một trận cách nhau 32 [Đo G1, P3] | (x, y) server giữ của người thắng, món sau cách `spacing` (32), không quá mép phải bản đồ |
| Ai thấy | Cả map: `s2c/1182` khi rơi, `s2c/1183` khi mất, `s2c/1184` lúc vào map [Đo] | GroundAdd, GroundRemove cho mọi người trên bản đồ; GroundList lúc vào game, qua cổng. Người làm rơi, người nhặt nhận thẳng trong lượt trả lời của mình, người khác qua kênh của `presence` |
| Giữ riêng | Người khác bị từ chối ở 5–7 s và 16 s, nhặt được từ 17 s [Đo K3] | `protect_secs` = 16: trong 16 s chỉ người làm rơi nhặt được, người khác nhận "Không thể nhặt vật phẩm của người khác"; bản ghi mang mã người làm rơi và số ms còn giữ để client tự biết |
| Hết hạn | Khoảng 600 s (mọi món ở P3 hết hạn sau 601 s) [Đo] | `expire_secs` = 600; đồng hồ dọn mỗi 0,5 s gửi GroundRemove lý do 1; món hết hạn mà chưa dọn cũng không nhặt được, không có trong GroundList |
| Nhặt | `c2s/1188` uuid; không cần đứng gần (nhặt được từ 1430 px) [Đo K3] | PickUp theo mã, chỉ cần cùng bản đồ; không trong trận |
| Tranh nhau | | món được lấy ra khỏi đất dưới khoá trước khi cộng: hai người cùng nhặt thì đúng một người được, người kia nhận "Không thể thực hiện" (câu của game gốc khi nhặt món đã mất) |
| Xu khóa | Vào ví, `s2c/46`, "Bạn vừa nhận được 474 Xu khóa" [Đo P3, G2] | vào ví (CharacterInfo), Notice "Bạn vừa nhận được 1.639 Xu khóa" (số viết như game, `wallet::amount_text`); tính cho nhiệm vụ ngày Nhặt xu |
| Món | Vào ô trống, "Bạn vừa nhận được Áo Âu Lạc" [Đo K3, G2] | vào túi **đã khoá giao dịch**, giữ hệ và phẩm chất của món rơi (BagSlots); nhiều cái thì "Bạn vừa nhận được 2 Gỗ Bậc 1" [project đặt: chưa thấy câu của game cho món nhiều cái] |
| Túi đầy | [Chưa đo] | "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (câu của game ở chỗ khác), món nằm lại trên đất (giữ mã, lúc rơi); Xu khóa vẫn nhặt được |
| Lưu | Server gốc giữ, tắt server thì [Chưa rõ] | chỉ trong bộ nhớ (`Shared::ground`, một `Mutex`, không giữ qua `.await`); tắt server là mất. Mỗi bản đồ tối đa `max_per_map` (200) món, quá thì món cũ nhất bị bỏ (GroundRemove lý do 2) [project đặt] |

**Bảng đồ rơi** (`[[drop_band]]`, theo cấp quái). Mỗi lần bốc độc lập: với xác suất `chance` rơi một món bốc đều trong `items`, số lượng bốc đều trong `min..max`. Trang bị rơi ra có hệ bốc đều (Hỏa, Lôi, Thủy) và phẩm chất `quality` (mặc định 1 Hiếm). `drops` riêng của `[[mob]]` vẫn rơi thêm (cũng xuống đất). Số đo G1 (93 trận thắng cấp 7–20): 63% trận thắng có đồ, trung bình 0,76 món; Xu khóa ở 44% trận thắng, Đá 20%, trang bị 10%, Trứng Gà 2%. Bốc độc lập theo đúng bốn tỉ lệ này cho 60% trận có đồ (trong khoảng tin cậy 53–73%) và trung bình đúng 0,76 món (test `the_builtin_table_drops_like_the_measured_battles`).

| Cấp quái | Xu khóa mỗi đống (44%) | Đá (20%) | Trang bị (10%) | Trứng Gà (2%) | Nguyên liệu (30%) |
|---|---|---|---|---|---|
| 1–10 | 121–148 [Đo M1, quái cấp 7–10] | cấp 1–2 [Đo] | Nón Lá, Khăn Vòng, Muôi Sắt, Nhẫn Trơn [3 món đã thấy ở M1] | có | không |
| 11–20 | 205–250 [Đo M2, cấp 11–13] | cấp 2–3 [Đo] | Khăn Vòng, Áo Hào Kiệt, Ngư Tinh Kiếm [đã thấy ở M2], Kiếm Hào Kiệt, Rìu Âu Lạc | có | không |
| 21–30 | 290–360 [đoán: nội suy] | cấp 2–3 [đoán] | mọi trang bị cấp 1 của file | có | không |
| 31–45 | 381–476 [Đo M10 cấp 40, P3, một lần] | cấp 3–4 [Đo] | như trên | có | Gỗ, Quặng, Da, Linh Thạch Bậc 1 ×2–6 [loại, số lượng Đo; tỉ lệ đoán] |
| 46–59 | 490–615 [đoán] | cấp 4–5 [đoán] | như trên | có | Bậc 1 [đoán] |
| 60–79 | 640–795 [đoán] | cấp 5–6 [đoán] | như trên | có | Bậc 2 [đoán] |
| 80–99 | 1.300–1.620 [đoán] | cấp 6–7 [đoán] | như trên | có | Bậc 2 [đoán] |
| 100–150 | 1.900–2.370 [đoán] | cấp 7–8 [đoán] | như trên | có | Bậc 3 [đoán] |

- Đống Xu khóa từ cấp 46 là **đoán**: lấy đống đo ở cấp 40 nhân với tỉ số Xu khóa nhặt trung bình mỗi trận thắng của app theo cấp người chơi ([14-npc](../docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày): 133 ở cấp 30–49, 172 ở 50–59, 213–233 ở 60–79, 380–531 ở 80–99, 662 ở 100–109). Với bảng này Nhặt xu (500 + 50 × cấp Xu khóa) cần khoảng 12–16 trận thắng tới cấp 79, 6–8 trận từ cấp 80 (đánh quái cùng cấp), game gốc 9–22: các bậc từ 80 có lẽ đang cho nhiều Xu khóa quá.
- Đá tăng một cấp mỗi bậc, nguyên liệu Bậc 2 từ cấp 60, Bậc 3 từ cấp 100, tỉ lệ nguyên liệu 30%, và bốn tỉ lệ của cấp 7–20 cho mọi bậc: **đoán**. Ở M10 (P3) nguyên liệu là phần lớn đồ còn nằm trên đất (13/20 món), nhưng đó là đồ người chơi bỏ lại, không phải tỉ lệ rơi.
- Trang bị rơi là các món cấp 1 đã có trong `data/world.toml` (chỉ số cố định của món, game gốc mỗi món rơi ra có 2 chỉ số ngẫu nhiên). Game gốc ở cấp 40 rơi cả trang bị cấp 21 (Nhẫn Thái Cực, Nón Tiên Phong) mà file chưa có.
- Món mới (`data/world.toml`, cạnh Đá): Da, Quặng, Gỗ, Linh Thạch Bậc 1–3 (mã game 592–594, 598–600, 604–606, 610–612, chồng 999); **Trứng Gà mã 10003** (mã game 3 trùng Kiếm gỗ của bộ mẫu, nên 10000 + mã như Kim Đan Dược), chưa đập được.

```toml
[ground]                  # không khai thì đúng các số này
protect_secs = 16         # chỉ người làm rơi nhặt được trong 16 s
expire_secs = 600         # món mất sau 600 s
max_per_map = 200         # tối đa mỗi bản đồ, quá thì bỏ món cũ nhất
spacing = 32              # khoảng cách giữa các món của một trận

[[drop_band]]
min_level = 1
max_level = 10
rolls = [
  { chance = 0.44, items = [41], min = 121, max = 148 },   # 41: Xu khóa, vào ví lúc nhặt
  { chance = 0.20, items = [411, 412] },                   # Đá cấp 1–2
  { chance = 0.10, items = [48, 99, 264, 306] },           # trang bị: hệ ngẫu nhiên, quality mặc định 1 (Hiếm)
  { chance = 0.02, items = [10003] },                      # Trứng Gà
]
```

Lúc khởi động server kiểm: các bậc không chồng nhau, `1 ≤ min_level ≤ max_level`, `chance` trong 0..1, vật phẩm có thật (hoặc là tiền 40–42), `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền), tối đa 20 lần bốc mỗi bậc, `expire_secs` 1–86.400 và không nhỏ hơn `protect_secs`, `max_per_map` 1–1.000.

**Thứ tự gói.** Thắng: BattleEnd (liệt kê món rơi), GroundAdd, rồi Notice, CharacterInfo, Quests, Durability, Mobs; người cùng bản đồ nhận GroundAdd. Nhặt được: GroundRemove, Notice, CharacterInfo hoặc BagSlots và Durability, DailyQuest; người cùng bản đồ nhận GroundRemove. Test tua đồng hồ của kho bằng `Ground::advance` (`tests/ground_tcp.rs`) thay vì chờ 16 s, 600 s.

## Vật phẩm, trang bị, chỉ số, cửa hàng

Tất cả nằm trong `data/world.toml`: `[[item]]` (vật phẩm), `[[shop]]` và `shop` của NPC ([cửa hàng](#cửa-hàng-của-game-gốc-đổi-lượng)), `[character]` và `[[element]]` (công thức chỉ số), `start_items` (túi khởi đầu). Logic ở `src/inventory.rs`, `src/shops.rs` và `src/stats.rs`.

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
# gender = 0 / 1: chỉ nhân vật nam / nữ mặc được (lựa chọn Giới Tính lúc tạo nhân vật).

[[npc]]
id = 2
name = "Thợ Rèn"
...
shop = [3, 4, 5, 6]   # bộ mẫu: bán các món này bằng Xu theo price, mua lại đồ của người chơi
```

### Tiền và thuộc tính của món

Ba loại tiền như game gốc (`src/wallet.rs`, [15-shops](../docs/app/events/15-shops.md), [16-upgrade](../docs/app/events/16-upgrade.md)):

| Tiền | Có từ | Dùng cho |
|---|---|---|
| Xu | thưởng trận, bán đồ | cửa hàng [Xu], phí Chợ trời |
| Xu khóa | nhặt từ quái, quà nhiệm vụ ngày, boss | cửa hàng [Xu khóa] (đồ mua bị khoá), phí Pháp sư; thiếu thì lấy cả Xu ("không đủ sẽ sử dụng cả Xu") |
| Lượng | tiền nạp của game gốc; ở đây chỉ có qua thư quà | Nâng cấp [Cẩn thận], cửa hàng [Lượng], đổi ra Xu ở Hương Lão |

Trong thư và đồ trên đất, tiền là vật phẩm như game gốc: Xu `#40`, Xu khóa `#41`, Lượng `#42`, số tiền ở số lượng; `[[item]]` không được dùng ba mã này. Thiếu tiền thì server trả câu của game gốc "Không đủ Xu để thực hiện" (hay Xu khóa, Lượng). Mỗi loại tiền tối đa 1.000.000.000.000 (`XU_MAX`): nhận thư, nhặt tiền, đổi Lượng hay bán đồ mà vượt mức thì server từ chối (món, thư vẫn còn đó) thay vì cắt bớt.

Mỗi món trong túi và trên người mang bốn thuộc tính riêng (migration 0012), gửi cuối bản ghi món trong Bag, BagSlots, Equipment:
- **Khoá giao dịch** (`field1` = 0 của game gốc): đồ mua bằng Xu khóa, đồ rơi, quà, và **mọi món đã mặc** (game gốc khoá khi mặc lần đầu; đồ đang mặc từ trước migration coi như đã khoá). Món khoá không bán ở Chợ trời được. Cùng loại mà khác cờ khoá thì không chung ô.
- **Cấp cường hoá** +0…+16: mỗi cấp thêm khoảng 20% chỉ số gốc của món, ít nhất +1 (`stats::plus_stat`; gần đúng số đo Giáp Đại Tướng 16 → 19 → 23, Nhẫn Quỷ 17 → 20 → 24, lệch tối đa 1; công thức thật chưa tìm ra).
- **Hệ** (1 Hỏa, 2 Lôi, 4 Thủy) và **phẩm chất** (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi): chỉ để hiện, chưa cộng gì.

Đá nâng cấp: `stone = k` ở `[[item]]` (Đá cấp 1…12, mã 411–422, chồng 999); Đá cấp k bằng 4^(k−1) Đá cấp 1.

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
- **Dùng vật phẩm**: chỉ món có `use`; hồi tới mức tối đa, HP đã đầy thì báo và không mất bình. Bình nội lực chỉ dùng trong trận, Tăng Kinh Nghiệm chỉ ngoài trận. Trong trận: ở lượt mình, dùng xong mất lượt.
- **Mặc đồ**: đủ cấp, đúng giới tính (đồ có `gender`: "Áo Lụa chỉ dành cho nhân vật nữ"); ô trang bị đang có đồ thì đồ cũ về đúng ô túi vừa trống. Cởi đồ cần một ô trống. Cởi đồ làm HP tối đa giảm thì HP bị giới hạn lại (vào game cũng vậy, khi công thức đổi). Độ bền đi theo món: cởi món hỏng rồi mặc lại vẫn hỏng.
- **Cửa hàng**: phải đứng gần NPC (3 ô), như nói chuyện. Mua cần đủ tiền của dòng hàng và túi đủ chỗ ([cửa hàng](#cửa-hàng-của-game-gốc-đổi-lượng)); bán lại cho NPC theo giá `sell` (của project, game gốc không có).
- Không mặc/cởi đồ, cộng điểm, học kỹ năng, mua bán, sửa, vứt, sắp xếp túi khi đang trong trận.

<a id="x2-exp"></a>

**Vật phẩm thật của game gốc** (phần trên của `data/world.toml`, giữ mã 1–4 của bộ mẫu): Hoàn Linh Dược (mã 0), Kim Đan Dược (10001), Búa Sửa Chữa (10002), Tăng Kinh Nghiệm (7); mã của game, trừ hai món trùng mã 1, 2 của bộ mẫu thì lấy 10000 + mã game. Lái Buôn bán chúng ở Dược phẩm ([cửa hàng](#cửa-hàng-của-game-gốc-đổi-lượng)). Số đo ở [12-skills-items](../docs/app/events/12-skills-items.md#đo-lại-2911):

| Món | Dữ liệu | Game gốc (đo) |
|---|---|---|
| Hoàn Linh Dược | `use = { hp_percent = 25 }`: hồi ⌊25% HP tối đa⌋ | Mô tả ghi 30% nhưng 344/344 lần dùng trong trận (F3) hồi đúng ⌊25%⌋: +36 ở 145, +140 ở 561, +170 ở 682 |
| Kim Đan Dược | `use = { mp = 25 }` | +25 nội lực mỗi viên (A1), tức 25% của 100 |
| Tăng Kinh Nghiệm | `use = { exp_hours = 24 }` | x2 EXP 24 giờ, trôi cả lúc offline (`s2c/84`: 86.400.000 ms); dùng thêm khi còn hiệu lực thì **cộng dồn**: monoko dùng lúc còn 8 giờ 23 phút thì thành 32 giờ 23 phút |
| Búa Sửa Chữa | `repair = true` | 1 búa sửa 1 món về đầy (0/60 → 60/60; 1.995/1.999 lần "Đã sửa" của app, trận sau độ bền 60), không tốn Xu |

- **x2 EXP**: `characters.exp_x2_until` (ms Unix) lưu lúc hết hạn; dùng thêm thì `max(hết hạn, bây giờ) + 24 giờ`. Thắng trận khi còn hiệu lực: EXP (gốc theo chênh cấp + sao, giọt nước) × 2, Xu giữ nguyên (07-auto-battle.md). Gói Effects báo còn bao lâu; Notice "Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 24 giờ 00 phút".

<a id="độ-bền"></a>

**Độ bền** (`items.rs`, `battle.rs::roll_wear`). Trang bị có `equip.durability` (mặc định 60 như 451/731 món của game gốc; 0 là không hỏng). Món mới luôn đầy. Đo trên 3.672 trận của F3 (header `gear` trước trận so với `s2c/36` cuối trận, 21.000 món-trận):

- Sau **mỗi trận** (thắng, thua, bỏ chạy, cả khi thoát giữa trận) mọi món đang mặc còn độ bền **mất 1**: vũ khí mất đúng 1 ở 96% số trận; nón, áo, nhẫn, giày, dây chuyền mất 1 ở 72%, 2 ở 22%, 3 trở lên ở 4% (1–2% không mất, chưa rõ vì sao).
- Thêm 1 theo xác suất: vũ khí `wear_skill_chance` = 10% cho mỗi lần dùng kỹ năng (game: +0,098 mỗi kỹ năng, +0,009 mỗi lần đổi viên); các món khác bốc riêng `wear_hit_chance` = 4% cho mỗi lượt của quái (game: +0,031 đến 0,039 mỗi lượt quái; thua thêm ~0,25). Trung bình mỗi trận vũ khí mất ~1,08, món khác ~1,32, như game. Hai số ở `[battle]`.
- Xuống tới 10% độ bền tối đa (6/60) thì Notice "**X sắp hỏng, hãy sửa**" (1.500/1.503 câu của game đến đúng trận từ ≥ 7 xuống ≤ 6); về 0 thì "**X đã hỏng**" (1.497/1.497 câu đến đúng trận về 0). Món độ bền 0 **không cộng chỉ số** nào (HP bị giới hạn lại ngay) tới khi sửa.
- Sửa: gói Repair, 1 Búa Sửa Chữa (`repair = true`, lấy ở ô số lớn nhất) cho 1 món về đầy; sửa được cả món trong túi (`nơi` 1; game có biến thể `c2s/48` 3 tham số, chưa đo). Món còn nguyên độ bền thì từ chối, khỏi mất búa (game chưa đo).
- Database (migration `0008_durability_exp_x2.sql`): cột `durability` của `equipment`, `bag_items`; món có từ trước coi như đầy (server chặn về tối đa lúc vào game), món không có độ bền lưu 0.

**Vứt bỏ** (DropItem): huỷ cả ô như game gốc (K3: không rơi xuống đất). **Sắp xếp** (SortBag): dồn về đầu túi, đánh số lại ô, giữ thứ tự, không gộp chồng (I1; game có gộp chồng không thì chưa đo).

## Cửa hàng của game gốc, Đổi lượng

Lái Buôn (106) và Bà Tư Hạnh (103) bán đúng 14 cửa hàng của game gốc ([15-shops](../docs/app/events/15-shops.md)), mỗi cửa hàng một khối `[[shop]]` ở cuối `data/world.toml`, **sinh** bằng `python3 game-server/tools/shops-from-docs.py` từ bảng của 15-shops.md (sinh từ byte của `s2c/1190`) và `data/items.json`. Logic ở `src/shops.rs`, gói ở `src/server/smith.rs`.

```toml
[[shop]]
id = 6                # mã cửa hàng của game gốc (byte đầu của s2c/1190)
npc = 106
name = "Dược phẩm"    # như dòng menu
currency = 0          # loại tiền mặc định của các dòng: 0 Xu, 1 Xu khóa, 2 Lượng
rows = [
  { slot = 0, item = 0, price = 109 },                 # slot: ô cửa hàng (số gửi trong c2s/1190)
  { slot = 4, item = 0, price = 120, currency = 1 },   # dòng có loại tiền riêng
]
```

| NPC | Cửa hàng (mã) | Dòng |
|---|---|---:|
| Lái Buôn | Vũ khí [Xu] (0), Vũ khí [Xu khóa] (7), Dược phẩm (6), Cửa hàng [Lượng] (8) | 26, 26, 6, 14 |
| Bà Tư Hạnh | Nón Nam, Nón Nữ, Giáp Nam, Giáp Nữ, Nhẫn, mỗi loại [Xu] (1–5) và [Xu khóa] (9–13) | 12, 11, 11, 11, 12 mỗi bản |

- **Giá, ô, loại tiền** đúng từng dòng đo được (186 dòng). 7 dòng chưa bán vì server chưa có công dụng: Bình Huyết Linh (Rỗng), Băng Tâm, Tẩy Tủy Đan, Tẩy Kinh Đan, Vé may mắn, Túi vải cấp 1, 2.
- **Khoá**: món mua bằng **Xu khóa** bị khoá giao dịch; bằng Xu hay Lượng thì không [Đo, Cẩm nang]. Trang bị mua về mang **hệ của người mua** [Cẩm nang; đo 1 món].
- **Trang bị** mua từng cái: số lượng khác 1 thì "Số lượng không chính xác!" (game gốc trả đúng câu này khi mua 10 Đá cấp 6 lúc đá chưa chồng được, O1). Món chồng được mua tới 999 một lần.
- Câu báo như game: "Bạn vừa mua thành công! 1 Nhẫn Trơn", "Không đủ Xu để thực hiện" (P5; với Xu khóa, Lượng là đoán theo câu đó), "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (J3). Phải đứng gần NPC (game gốc mua được ở mọi chỗ trong M1).
- **71 trang bị** của cửa hàng (bậc 1, 21, 51) sinh cùng: tên, mã, ô mặc, cấp mặc, `gender` (Nón Nam/Nữ, Giáp Nam/Nữ), độ bền của items.json. **Chỉ số chính = giữa khoảng đo được** (Vũ khí sức tấn công 9 / 16 / 27, Nón phòng thủ 4 / 9 / 15, Giáp 7 / 11 / 16, Nhẫn sức tấn công 7 / 11 / 15); game gốc bốc ngẫu nhiên trong khoảng và thêm một chỉ số phụ ngẫu nhiên (Nhẫn Trơn J1: +1% chí mạng), ở đây cố định, không có phụ [đoán]. Món đã có từ trước (đồ thưởng nhiệm vụ của `tools/world-from-data.py`, nay cũng có `gender`) giữ định nghĩa cũ. Không có giá bán lại (game gốc không có NPC mua lại đồ).
- `shop = [...]` của NPC (bộ mẫu `tests/sample-world.toml`) vẫn dùng được: một cửa hàng mã 65535, bán bằng Xu theo `price`, ô là mã vật phẩm. Bán lại cho NPC (Sell) là của project, theo `sell` của vật phẩm.

**Đổi lượng** (`[luong_exchange]`, Hương Lão Trần Bá 102): "50 lượng nhận 50.000 Xu" hoặc "50 lượng nhận 55.000 Xu khóa", chọn là đổi ngay, **không giới hạn mỗi ngày** (đo 41 lần liền, NP1). Báo "Bạn vừa nhận được 55.000 Xu khóa" [Đo J3, G1]; thiếu Lượng: "Không đủ Lượng để thực hiện" [đoán, game gốc chưa đo]. Gói LuongMenu (114) và LuongExchange (115).

## Pháp sư

Pháp sư (`[smith] npc = 161`, Làng Thanh Khê) làm bốn việc của game gốc ([16-upgrade](../docs/app/events/16-upgrade.md)): **Nâng cấp** [Thường] / [Cẩn thận], **Luyện đá** [Xu khóa] / [Xu], **Tách đá**, **Chuyển hoá**. Luật thuần ở `src/smith.rs` (có test với mọi số đo), gói ở `src/server/smith.rs`.

- **Không giữ cửa sổ**: game gốc đặt từng món vào một cửa sổ (`c2s/97`) rồi bấm Bắt đầu (`c2s/91`); ở đây mỗi gói (110–113) mang đủ món (ô túi, số viên). `việc` 0 **hỏi giá**: trả SmithQuote (tỉ lệ, phí, Lượng, món sẽ ra, sẵn sàng chưa và vì sao), không đổi gì. `việc` 1 **bắt đầu** với cùng tham số: server tính lại từ đầu, không tin số client gửi; trả SmithResult rồi CharacterInfo, BagSlots…; không làm được thì chỉ Notice.
- Món chỉ lấy từ **túi** (game gốc cũng chỉ có tab Hành trang; đồ đang mặc phải cởi ra). Phải **đứng gần** Pháp sư (game gốc làm được ở mọi chỗ trong M1).
- **May rủi**: thành công khi số 0..100 rút từ bộ sinh số của kết nối nhỏ hơn tỉ lệ (100% luôn thành công). Server có seed cố định (test) thì kết nối mã k dùng `Rng::new(seed ^ k)`, test đoán trước được bằng `smith::roll` (`tests/smith_tcp.rs`).
- Chữ của SmithResult ("Nâng cấp thành công! Nhẫn Trơn +1", "Luyện đá thất bại! Mất 2 viên đá"…) là của project: gói kết quả của game gốc không có chữ.

**Nâng cấp.** V = tổng giá trị đá đã đặt, Đá cấp k = 4^(k−1) Đá cấp 1 (đá khác cấp cộng dồn được). Tỉ lệ [Thường] = min(trần, ⌊100 × V / R⌋); [Cẩn thận] = min(100, ⌊1,5 × tỉ lệ Thường⌋) và tốn thêm Lượng [Đo J2, O1: Đá 1 ở +0 16% → 24%, hai viên 33% → 49%; trần Cẩn thận 97, 90, 82, 75]. Phí trả bằng Xu khóa, thiếu thì lấy cả Xu ("không đủ sẽ sử dụng cả Xu"). Bảng `STEPS` (ô không ghi [Đo] là đoán):

| Lần nâng | R | Trần Thường | Phí nhẫn, dây chuyền | Phí vũ khí, áo, nón, giày | Lượng (Cẩn thận) |
|---|---:|---:|---:|---:|---:|
| +0→+1 | 6 [Đo] | 80% [Đo] | 19 [Đo] | 12 [Đo giáp] | 5 [Đo] |
| +1→+2 | 9 [Đo] | 75% [Đo] | 49 [Đo] | 33 [Đo giáp] | 5 [Đo] |
| +2→+3 | 50 [Đo] | 70% | 121 [Đo] | 81 | 5 [Đo] |
| +3→+4 | 128 | 65% [Đo] | 280 [Đo] | 187 | 5 [Đo] |
| +4→+5 | 256 | 60% [Đo] | 769 [Đo] | 513 | 5 [Đo] |
| +5→+6 | 512 [Đo] | 55% [Đo] | 2.910 [Đo] | 1.940 | 10 [Đo] |
| +6→+7 | 1.024 [Đo] | 50% [Đo] | 9.440 [Đo] | 6.293 | 15 [Đo] |
| +7→+8 | 5.120 [Đo] | 45% | 22.400 [Đo] | 14.933 | 20 |
| +8→+9 … +15→+16 | 10.240, gấp đôi mỗi cấp tới 1.310.720 | 40, 35, … 10, 10% | 50.000 … 1.500.000 | ≈ 2/3 phí nhẫn | 25 … 60 |

R đo từ tỉ lệ một viên (O1: Đá 3 ở +2 32%, Đá 5 ở +5 50%, ở +6 25%, ở +7 5%, Đá 6 ở +7 20%); R của +3, +4 chỉ biết ≤ 393 (Đá 5 chạm trần). Phí món khác nhẫn chỉ đo ở giáp +0, +1; áp cho mọi loại không phải nhẫn là đoán.

- **Trần cường hoá** theo cấp mặc [Cẩm nang]: bậc 1 tới +4, bậc 21 tới +8, bậc 51 tới +12, từ 101 tới +16.
- **Mọi viên đá đã đặt đều mất**, cả khi thừa [Đo J3]. Tối đa 18 viên một lần (cửa sổ có 18 ô; mỗi ô một viên là đoán).
- **Thành công**: +1 và món bị khoá giao dịch [Đo J1, J3]; nhiệm vụ ngày "Nâng cấp trang bị" (115, nay bật) cộng 1. **Thất bại**: mất đá, phí, Lượng; cấp về mốc gần nhất bên dưới trong +4, +8, +12, +14, dưới +4 giữ nguyên (+7 → +4) [Đo O1, Cẩm nang]; món không bị khoá thêm.
- **Bùa bảo vệ** (`charm` của vật phẩm): sơ, trung, cao, siêu cấp (35–38) cho lần nâng tới +8, +12, +14, +16; có bùa thì thất bại **giữ cấp**; bùa mất cả khi thành công lẫn thất bại [Đo O1]. Bùa cấp cao dùng cho lần nâng thấp hơn được [đoán].

**Luyện đá** (2–24 viên, khác cấp được) [Đo + Suy luận J2, J3, LD1, LD2]: đá ra là cấp T nhỏ nhất có 4^(T−1) ≥ V; tỉ lệ ⌊100 × V / 4^(T−1)⌋, phải **trên 40%** ("Tỉ lệ trên 40% mới có thể thực hiện"); phí ⌈0,4 × 4^(T−1)⌉ (Đá 2: 2, Đá 3: 7, Đá 6: 410, Đá 7: 1.639). Đá ra **chưa khoá** chỉ khi cửa sổ [Xu] và mọi viên chưa khoá (khi đó phí bằng Xu); không thì khoá, phí Xu khóa (thiếu lấy cả Xu). Thành công: mọi viên mất, một viên mới vào túi. **Thất bại** chưa đo: server cho mất hết đá và phí, không nhận gì [đoán]. Không quá Đá cấp 12. Thiếu viên: "Cần chọn đá số lượng 2 đến 24".

**Tách đá**: món đã nâng về +0 (giữ khoá), trả đá **đã khoá**, không tốn tiền; túi không đủ chỗ thì "Rương đồ không đủ ô trống" [Đo J3]; món +0: "Cần chọn trang bị đã nâng cấp". Số đá chỉ đo ở +1 (2 Đá cấp 1); server trả giá trị ⌊(tổng R của các lần nâng đã qua) / 3⌋ đổi ra ít viên nhất, cấp cao trước (+2: 1 Đá 2 + 1 Đá 1) [đoán].

**Chuyển hoá**: món nguồn đã cường hoá → món đích +0 **cùng ô mặc** ("Trang bị đích phải cùng loại với trang bị nguồn"), cấp mặc bằng hoặc cao hơn; tốn 1 vật phẩm Chuyển hoá (`transmute`: sơ, trung, cao cấp 616–618, nguồn tới +10, +13, +16); luôn thành công, không tốn tiền; đích nhận cấp của nguồn (chặn ở trần của đích) và bị khoá, nguồn về +0 [Đo J3, Cẩm nang]. Thiếu món: "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá".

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
# buff = { stat, amount, turns }: tăng chỉ số; weaken = { chance, amount, turns }: giảm P.Thủ đối phương;
# drain = { chance, hp }: hút máu; sap: trừ % nội lực đối phương (xem "Hiệu ứng" dưới).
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

**Hiệu ứng nhiều lượt và có tỉ lệ** (`Battle::cast`, `Effect`). Cả 27 kỹ năng đều dùng được trong trận, người chơi lẫn quái. Đo trên game gốc (bộ F3, [07-auto-battle](../docs/app/events/07-auto-battle.md#hiệu-ứng-nhiều-lượt-của-kỹ-năng-2911)):
- **Tăng chỉ số** (`buff`): Đại Lực Công 1002 tăng Tấn công, Kim Cang Hộ Thể 2001 tăng P.Thủ, Lôi Thần Nhập Thể 2002 tăng Né tránh của người dùng `amount` trong `turns` nước. Đại Lực Công còn luôn được đi tiếp (`keep_turn = 100`). Chỉ số tăng được cộng thẳng vào chỉ số trong công thức đòn, hụt.
- **Giảm P.Thủ** (`weaken`, Chấn Lôi Ma Công 2004): sau phần sát thương, `chance`% làm đối phương giảm `amount` P.Thủ (không dưới 0) trong `turns` nước.
- **Đếm nước:** hiệu ứng có tác dụng ở `turns` nước ngay sau nước dùng kỹ năng, đếm **mọi nước của cả hai bên**, cả nước được đi tiếp. Mất lượt vì hết giờ hay dùng bình cũng tính là một nước. Game gốc: sau Kim Cang Hộ Thể (6 nước), đòn kiếm của người chơi ở nước thứ 1–6 nhẹ hơn (18/19 lần), từ nước thứ 7 thì như cũ (19/19).
- **Dùng lại** cùng kỹ năng khi hiệu ứng còn: làm mới (lượng và số nước của lần sau), không cộng dồn. Các kỹ năng khác nhau thì cộng.
- **Hút máu** (`drain`: Hỏa Long Chưởng 1005, Huyết Lôi Loạn Trảm 2005, Băng Long Chưởng 4005): `chance`% hồi cho người dùng `hp` HP, không quá sát thương vừa gây và HP đã mất. Đối phương không mất thêm HP.
- **Trừ nội lực** (`sap`, Độc Thủy Ám Thuật 4002): "Triệt tiêu X% năng lượng" là trừ X% **nội lực tối đa** của đối phương (X điểm, vì nội lực tối đa là 100), không dưới 0. Nộ không đổi. Game gốc: cấp 1 trừ đúng 23 nội lực (68 → 45, 18 → 0) ở cả 32 lần, không lần nào đổi nộ.
- Client biết hiệu ứng đang có qua khối chỉ số của mỗi bên trong BattleStart, BattleTurn, BattleItem, BattleCast (mã kỹ năng, chỉ số, lượng, số nước còn), và biết hút máu, trừ nội lực, giảm P.Thủ vừa xảy ra qua ba trường cuối của BattleCast.
- **Chưa khớp:** P.Thủ tăng trong game gốc làm đòn nhẹ đi ít hơn công thức của server: Kim Cang Hộ Thể cấp 1 (+10) làm đòn 3 kiếm của người chơi nhẹ 1,2–2,4% (4–8 HP trên 250–600). Cộng 10 vào P.Thủ trong `200 / (200 + P.Thủ)` thì ra khoảng 4%. Server vẫn cộng thẳng `amount`.

Database: migration `0006_original_skills.sql` xoá 6 kỹ năng mẫu cũ (mã 1–6) và trả lại điểm kỹ năng đã dùng cho chúng.

## Nhiệm vụ

Nhiệm vụ cũng nằm trong `data/world.toml`. Bộ hiện có là **nhiệm vụ chính 2–45 của game gốc** (Trở Về Thanh Khê … Hạ Thành Vọng Nguyệt), dựng lại từ dữ liệu đã ghi:
- `tools/quests-from-logs.py` đọc mọi gói `s2c/39` trong `captures/` và `test/fixtures*.ts` (tên, mô tả, các bước với tham số, số cần, NPC), cùng nhật ký của app trong `cllt.db` (lời NPC từng bước, số con, mã NPC, phần thưởng), rồi ghi `data/quests.json`: 45 nhiệm vụ, 204 bước, 25 bước chưa biết (phần lớn là bước 1 "Đạt cấp độ N" mà server gốc bỏ qua vì bot đã đủ cấp).
- `tools/world-from-data.py` nạp nhiệm vụ 2–45 (46 còn thiếu bước). Bước 1 "Đạt cấp độ N" chưa thấy của 23 nhiệm vụ lấy cấp nội suy giữa các nhiệm vụ đã biết cấp (sau nhiệm vụ 38 thì ngoại suy); kiểm lại được với nhiệm vụ 15: ra cấp 24 đúng như tài liệu.
- Nhiệm vụ sau tự nhận khi xong nhiệm vụ trước; bước 1 "Đạt cấp độ N" giữ nhiệm vụ chờ tới khi đủ cấp, như game gốc.
- Lời NPC sau mỗi bước (`say`) là lời game gốc.
- Phần thưởng là EXP và Xu khoá (ở đây là Xu) như game gốc. Nhiệm vụ 2 cho một vũ khí trong 7 loại (`one_of`). Nhiệm vụ 3 cho bộ Hào Kiệt và Nón Lá với nhân vật nam, bộ Áo Lụa, Giày Lụa, Khăn Vòng với nhân vật nữ (`female`). Nhiệm vụ 4 cho Nhẫn Trơn và Dây Chuyền Trơn. Chỉ số đồ là giá trị hay gặp nhất trên đồ thật; game gốc có thêm một chỉ số phụ bốc ngẫu nhiên.
- **Không có thưởng điểm tiềm năng hay điểm kỹ năng.** Đã kiểm trên dữ liệu đã ghi: game gốc chỉ cho điểm khi lên cấp, mỗi cấp 4 điểm tiềm năng và 1 điểm kỹ năng (điểm còn = 4 × (cấp − 1) − đã cộng; 1.373/1.392 lần tự cộng sau khi lên cấp là đúng 4), và 620 lần trả nhiệm vụ đều chỉ có EXP, Xu khoá, đồ. Server đã làm như vậy.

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
# female = [[198, 1]]: thay items khi nhân vật là nữ; one_of = [[246, 1], [249, 1]]: thêm một món trong danh sách
```

| Loại bước | Xong khi | Đã chạy được |
|---|---|---|
| `level` | nhân vật đạt cấp `level` (tự bỏ qua nếu đã đủ) | có |
| `talk` | nói chuyện với NPC `npc` | có |
| `give` | nói chuyện với NPC `npc` khi trong túi có đủ `count` món `item`; số đó bị trừ | có |
| `kill` | thắng `count` trận với quái `mob` | có |
| `reach` | vào bản đồ `map` qua cổng (tự bỏ qua nếu đang ở đó) | có |
| `stat` | cộng ít nhất 1 điểm tiềm năng ("Nâng điểm tiềm năng") | có |
| `skill` | học hay nâng một kỹ năng ("Sử dụng điểm kỹ năng"); như game gốc, đã học kỹ năng nào từ trước thì xong ngay | có |
| `damage` | gây đủ `amount` sát thương lên quái `mob`, cộng dồn qua các trận, thắng hay thua ("Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc") | có; boss chưa dùng chung HP giữa nhiều người như game gốc |
| `duel` | nói chuyện với NPC `npc` thì vào trận với quái `mob` của NPC (BattleStart có mã spawn 0); thắng là xong ("Tỷ thí với Võ Quan Đinh Mộc") | có; game gốc hỏi "Cậu đã sẵn sàng chiến đấu chưa." trước, ở đây vào trận ngay |

Bước nào cũng có thể có `say`: lời NPC lúc xong bước (NPC của bước, không thì người giao nhiệm vụ), như `s2c/34` của game gốc.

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

Mỗi thao tác chạy trong `Store::update_player`: đọc nhân vật, túi, tiến độ nhiệm vụ, xử lý, rồi lưu phần đã đổi **trong một transaction**, có khoá dòng nhân vật (`SELECT … FOR UPDATE`). Mỗi nhân vật chỉ một kết nối trong game ([Nhiều người chơi](#nhiều-người-chơi)); khoá dòng vẫn giữ cho hai thao tác cùng lúc trên một nhân vật không mất cái nào (có test trên PostgreSQL).

## Nhiệm vụ hằng ngày

Như game gốc ([14-npc](../docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày)), code ở `src/daily.rs`, cấu hình ở bảng `[daily]` của `data/world.toml`:

- Nhận ở **Hương Lão Trần Bá** (NPC 102, Làng Thanh Khê): DailyMenu rồi DailyAction. Phải đứng gần NPC (3 ô) như nói chuyện, không trong trận.
- Tối đa **3 lượt mỗi ngày**, **hủy vẫn tính lượt**, mỗi lần giữ một nhiệm vụ. Ngày tính theo **giờ Việt Nam**, sang ngày mới lúc 0 giờ (`Date::today_vn`). Database lưu ngày của các lượt đã nhận, nên không cần việc chạy lúc 0 giờ. Nhiệm vụ đang giữ qua ngày vẫn giữ, chỉ số lượt về 0 (game gốc chưa đo).
- Làm xong thì về Hương Lão chọn **Hoàn thành nhiệm vụ**: nhận EXP (có thể lên cấp) và **Xu khóa** (như game gốc, dòng thưởng "590 xu khóa"), DailyQuest loại 2.
- Loại nhiệm vụ bốc đều trong các loại đang bật, theo mã nhân vật, ngày và số lượt: hủy rồi nhận lại là lượt khác.
- Tiến độ do server tự đếm (móc ở `fight::apply_result`, `fight::use_item` và `ground::grant`):

| Loại (`kind`) | Game gốc | Tiến độ | Bộ hiện có |
|---|---|---|---|
| `xu` | 113 Nhặt xu, "Thu thập %d xu khóa từ đánh quái" | cộng Xu khóa nhặt từ đồ quái rơi trên đất ([Đồ rơi](#đồ-rơi)); Xu của trận, đồ khác không tính | bật, 500 + 50 × cấp như game gốc |
| `use_item` | 116 Sử dụng vật phẩm, "Sử dụng %d vật phẩm trong trận đấu" | mỗi lần dùng bình trong trận | bật, 3 |
| `boss` | Tiêu diệt Boss, "Tiêu diệt %d Boss" | thắng quái `boss = true` | bật, 1 (mã tạm 114) |
| `kill` | không có trong dữ liệu đã ghi | thắng quái còn cho thưởng | không dùng |
| `upgrade` | Nâng cấp trang bị, "Nâng cấp thành công trang bị %d lần" | mỗi lần nâng cấp thành công ở [Pháp sư](#pháp-sư) | bật, 1 (mã tạm 115) |

Mục tiêu = `count + per_level × cấp lúc nhận`. Phần thưởng theo bậc cấp lúc nhận (cấp làm tròn xuống bội số của `reward_step`, ít nhất một bậc), nội suy thẳng giữa các mốc `rewards`, ngoài khoảng thì kéo dài theo đoạn gần nhất. Mục tiêu và cấp lúc nhận lưu cùng tiến độ, nên đổi cấu hình không làm đổi nhiệm vụ đang làm.

Số đo trên nhật ký app (`captures/f3-2026-11-23`, `app/cllt.db`), chi tiết ở [14-npc](../docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày):

- **Phần thưởng**: nhận ở cấp 31–32 (trả ở cấp 33–36) được 727 EXP, 590 Xu khóa (3 lần); cấp 45 (trả ở 47) được 993, 700; trả ở cấp 85 được 1.740, 1.010. Bảng `rewards` là ba mốc này ở bậc 30, 40, 80 (`xu` là Xu khóa): cấp 10–19 được 195 EXP, 370 Xu khóa; cấp 60–69 được 1.367, 855; cấp 100 được 2.114, 1.165. Bậc 10 cấp và phần ngoài 30–80 là suy luận; mốc 80 là của Sử dụng vật phẩm, hai mốc kia của Nhặt xu.
- **Nhặt xu** của game gốc cần `500 + 50 × cấp` Xu khóa (5 lần nhận đều khớp), đếm Xu khóa nhặt từ quái (NP1: mỗi lần nhặt tiến độ tăng đúng số đó; nhặt Áo Chiến, Đá cấp 3 không tính), tức 9–22 trận thắng vì Xu khóa rơi tăng theo cấp. Server làm đúng như vậy với bảng đồ rơi ở [Đồ rơi](#đồ-rơi) (khoảng 6–16 trận thắng khi đánh quái cùng cấp).
- Sử dụng vật phẩm 3, Tiêu diệt Boss 1, Nâng cấp trang bị 1 ở mọi cấp đã gặp.

```toml
[daily]
npc = 102                  # 0: không có nhiệm vụ ngày
per_day = 3
reward_step = 10
rewards = [{ level = 30, exp = 727, xu = 590 }, { level = 40, exp = 993, xu = 700 }, { level = 80, exp = 1740, xu = 1010 }]   # xu: Xu khóa

[[daily.quest]]
id = 116
name = "Sử dụng vật phẩm"
text = "Sử dụng %d vật phẩm trong trận đấu"   # phải có %d
kind = "use_item"          # xu, use_item, boss, kill, upgrade
count = 3
# per_level = 0; enabled = true
```

Lúc khởi động server kiểm: NPC có thật, `per_day` 1–100, `rewards` tăng dần, mã trùng, `text` có `%d`, mục tiêu khác 0 và vừa cột database, có NPC thì phải có ít nhất một loại bật và một mốc thưởng.

## Giới hạn kết nối, đăng ký, tần suất gói

Để mở server ra ngoài (`src/limits.rs`). Đặt bằng biến môi trường, không đặt thì dùng mặc định; 0 là không giới hạn mục đó:

| Biến | Mặc định | Vượt thì |
|---|---|---|
| `GAME_CONNS_PER_IP` | 8 kết nối cùng lúc mỗi IP | kết nối mới nhận Error "Quá nhiều kết nối từ địa chỉ này" và bị đóng; đóng một kết nối thì có chỗ lại |
| `GAME_REGISTERS_PER_IP` | 3 lần đăng ký thành công mỗi IP | RegisterResult lỗi "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau", **không đóng** kết nối, không băm mật khẩu |
| `GAME_REGISTER_WINDOW_SECS` | 3600 giây (khoảng trượt) | |
| `GAME_PACKETS_PER_SEC` | 30 gói mỗi giây mỗi kết nối | Error "Gửi gói quá nhanh" rồi đóng |
| `GAME_PACKET_BURST` | 60 gói gửi dồn một lúc | |
| `GAME_LIMIT_LOOPBACK` | 0: kết nối từ 127.0.0.1, ::1 không tính vào hai giới hạn theo IP | 1 thì tính cả loopback |

Tần suất gói tính theo thùng token: thùng đầy `GAME_PACKET_BURST` gói, mỗi gói (kể cả Hello, Ping) tốn một, hồi `GAME_PACKETS_PER_SEC` mỗi giây. Client đi bộ gửi Move vài lần mỗi giây và Ping mỗi ~20 giây nên xa mức này. Server in các mức đang dùng lúc khởi động (`Giới hạn: …`). `Shared::with_today` (test) không giới hạn gì; test giới hạn tự đặt bằng `with_limits` (`tests/limits_tcp.rs`).

Mỗi IP là địa chỉ của kết nối TCP (IPv4 gói trong IPv6 tính như IPv4). Server hiện chỉ nghe trên loopback, nên người ngoài vào qua proxy hay tunnel đều mang địa chỉ 127.0.0.1: tính theo IP sẽ chặn cả server, vì vậy mặc định loopback chỉ bị giới hạn tần suất gói. Sau NAT dùng chung thì nhiều người chung một IP; khi đó tăng `GAME_CONNS_PER_IP`. Lượt đăng ký được giữ ngay lúc kiểm (nhiều kết nối cùng IP gửi Register cùng lúc không vượt được) và trả lại khi đăng ký không thành.

## Database

`migrations/0001_accounts_characters.sql` … `0014_market.sql` (không có 0009):

- `accounts`: `username` (khoá), họ tên, ngày sinh, số điện thoại, `salt` 16 byte, `hash` 32 byte, số vòng băm.
- `characters`: tài khoản, tên, hệ (1/2/4), cấp, EXP, HP, Xu, bản đồ, x, y, `appearance` 6 byte. Ràng buộc `characters_one_per_account` (một nhân vật mỗi tài khoản) và chỉ mục `characters_name` (tên không trùng, không phân biệt hoa thường). Server dựa vào hai ràng buộc này để báo đúng lỗi khi hai người tạo cùng lúc.
- `bag_items`: mỗi dòng một ô có đồ (`character_id`, `slot` 0–41, `item_id`, `qty`). Nhân vật và túi khởi đầu được thêm trong cùng một transaction.
- `characters` (0004): thêm điểm tiềm năng chưa cộng, điểm kỹ năng, điểm đã cộng vào 4 chỉ số. Nhân vật có trước được bù điểm của các cấp đã lên.
- `characters` (0005): 4 tiềm năng thành `p_power`, `p_agility`, `p_inner`, `p_vitality` (Cường Lực, Thân Pháp, Nội Lực, Thể Lực); điểm đã cộng được trả lại hết (`points = 4 × (cấp − 1)`) vì ý nghĩa đổi; bỏ cột `mp` (nội lực không giữ qua trận).
- `equipment`: đồ đang mặc (`character_id`, `slot` 0–5, `item_id`).
- `character_skills`: kỹ năng đã học (`character_id`, `skill_id`, `level`).
- `character_quests`: tiến độ nhiệm vụ (`character_id`, `quest_id`, `step`, `progress`, `done`). Chỉ lưu tiến độ; nội dung nhiệm vụ ở `data/world.toml`.
- 0007: xoá tiến độ 3 nhiệm vụ mẫu cũ, đưa mọi nhân vật về Làng Thanh Khê (1, 90, 640) khi nạp thế giới thật; 0011: xoá vật phẩm mẫu 5, 6 (đã bỏ khỏi `world.toml`) khỏi túi và đồ đang mặc.
- `character_daily` (0010): nhiệm vụ ngày, mỗi nhân vật một dòng: `day` (ngày giờ Việt Nam của các lượt đã nhận), `taken` (số lượt, kể cả lượt hủy), nhiệm vụ đang giữ (`quest_id`, NULL là không giữ), `quest_level` (cấp lúc nhận), `progress`, `target`.
- `mails`, `mail_items` (0013): hòm thư. Mỗi thư thuộc một nhân vật (`id` tăng dần chung cả server), tiêu đề, nội dung, người gửi, `created_at`/`expires_at` (ms Unix, hạn có thể NULL), `read`, `claimed`, `xu`, `xu_khoa`, `luong`, `dedup_key` (duy nhất theo nhân vật khi có); vật phẩm như ô túi (khoá, cấp, hệ, phẩm chất, độ bền).
- `market_listings` (0014): Chợ trời, mỗi dòng một lần đăng: người bán (mã, tên lúc đăng), mục, món (như ô túi, không khoá), giá, `listed_at`, `expires_at`, `status` (0 đang bán, 1 đã bán, 2 thu hồi, 3 hết hạn), `buyer_id`, `closed_at`. Dòng không bị xoá khi đóng.

## Cấu trúc

```text
src/
  protocol.rs    khung gói, opcode, Writer/Reader
  rules.rs       luật đăng ký, ngày tháng
  accounts.rs    băm mật khẩu, register/login
  characters.rs  bảng lựa chọn, luật tên, chỉ số theo cấp, tạo nhân vật
  chat.rs        luật chat: làm sạch chữ, độ dài, giới hạn tần suất
  items.rs       túi 42 ô: thêm (xếp chồng), trừ, lấy theo ô
  stats.rs       chỉ số tính từ hệ, cấp, điểm, đồ đang mặc (công thức F2 của game gốc)
  inventory.rs   dùng vật phẩm, mặc/cởi đồ, cộng điểm, học kỹ năng, bán cho NPC
  shops.rs       cửa hàng [[shop]] (loại tiền từng dòng, đồ Xu khóa bị khoá), mua, Đổi lượng
  smith.rs       Pháp sư: bảng nâng cấp, nâng cấp, bùa, luyện đá, tách đá, chuyển hoá (luật thuần, có test)
  world.rs       đọc và kiểm tra data/world.toml (bản đồ, NPC, cổng, quái, vật phẩm, kỹ năng, nhiệm vụ), khoảng cách
  movement.rs    kiểm tra bước đi (tốc độ, lưới: mặt đứng, rơi, nhảy, thang)
  match3.rs      luật bàn cờ (cả phá ô của kỹ năng), AI quái (chép từ C#)
  battle.rs      trận đấu: lượt, sát thương, hụt, chí mạng, hiệu quả các viên, kỹ năng (chọn ô, phá quân, kiếm lửa), thắng thua
  mobs.rs        trạng thái quái trên bản đồ (đang bị đánh, chờ hồi sinh)
  boss.rs        boss thế giới máu chung: phiên theo lịch, trừ máu dưới khoá, bậc, xếp hạng, quà theo sát thương (thư), gói 70–72
  mail.rs        hòm thư: thư, nhận (cả thư hay không), nhận hết, xoá; MailStore (bộ nhớ, PostgreSQL); gói 80–85
  market.rs      Chợ trời: mục, đăng bán, mua, thu hồi, gia hạn, hết hạn; MarketStore (bộ nhớ, PostgreSQL); gói 90–94
  rng.rs         bộ sinh số có seed
  quests.rs      xử lý sự kiện nhiệm vụ, trả thưởng
  daily.rs       nhiệm vụ hằng ngày: menu ở Hương Lão, nhận/hủy/trả, đếm tiến độ, phần thưởng theo bậc cấp, gói 60–61
  ground.rs      đồ rơi trên đất: bảng đồ rơi theo cấp quái, kho đồ trên đất theo bản đồ (giữ riêng, hết hạn), nhặt, gói 100–102
  limits.rs      giới hạn kết nối và đăng ký theo IP, thùng token tần suất gói
  store.rs       trait Store (async), MemoryStore
  pg.rs          PgStore (sqlx), chạy migration
  server/mod.rs  nhận kết nối (task đọc gói riêng, đồng hồ lượt), xử lý từng gói; server::client dựng/đọc gói cho test và client thử
  server/fight.rs  thách đấu, nước đi, lượt quái, hết giờ, bỏ chạy, hết trận
  server/presence.rs  người chơi đang trong game: gửi chéo vào/ra/di chuyển/chat, mỗi nhân vật một kết nối
  server/boss.rs  đồng hồ boss thế giới (xuất hiện, tẩu thoát, phát máu chung, gửi thư quà), chờ phiên hết, bảng công trạng
  server/ground.rs  đồ rơi trên kết nối: đặt đồ của trận thắng, báo cả bản đồ, danh sách lúc vào bản đồ, nhặt, dọn món hết hạn
  server/mail.rs, server/market.rs  gói hòm thư, Chợ trời; đẩy thư mới tới người đang online; đồng hồ trả món hết hạn
  server/smith.rs  gói Pháp sư (110–113), Đổi lượng (114–115), OpenShop/Buy/Shop; số may rủi của kết nối
  main.rs        đọc địa chỉ và DATABASE_URL, chỉ cho loopback, Ctrl+C để dừng
data/world.toml  bản đồ, NPC, cổng, quái, vật phẩm, kỹ năng, nhiệm vụ, công thức
migrations/      SQL tạo bảng
tools/skills-to-toml.py  sinh các khối [[skill]] từ data/skills.json (gói s2c/30 của game gốc)
tools/shops-from-docs.py  sinh [[shop]] và trang bị của cửa hàng từ docs/app/events/15-shops.md, data/items.json
examples/try_client.rs
tests/tcp.rs     chạy server thật trên cổng ngẫu nhiên, nói chuyện qua TCP (bộ nhớ, và PostgreSQL khi có TEST_DATABASE_URL)
tests/daily_tcp.rs, tests/limits_tcp.rs  nhiệm vụ ngày và giới hạn qua TCP (hàm chung ở tests/common/)
tests/boss_tcp.rs  boss thế giới qua TCP: nhiều người đánh một thanh máu tới chết, người thua, người thoát vẫn có thư quà
tests/ground_tcp.rs  đồ rơi qua TCP: hai người một bản đồ, giữ riêng 16 s, tranh nhặt, hết hạn, túi đầy, người vào sau
tests/mail_tcp.rs  hòm thư, Chợ trời qua TCP (bộ nhớ, PostgreSQL: hai người cùng mua một món, hai lần nhận một thư)
tests/smith_tcp.rs  Pháp sư (số may rủi đoán trước), cửa hàng ba loại tiền, đồ nữ, Đổi lượng qua TCP (bộ nhớ và PostgreSQL)
docker-compose.yml, .env.example
```

## Việc tiếp theo

Danh sách đầy đủ cho cả Unity và server, xếp theo thứ tự nên làm: [docs/remake/roadmap.md](../docs/remake/roadmap.md). Phần của server:

1. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi các gói trên; màn tạo nhân vật lấy bảng lựa chọn từ gói 6; bỏ màn Chọn máy chủ.
2. **Túi đồ**: gói cập nhật túi chỉ gửi phần đổi. Pháp sư và 14 cửa hàng thật đã có (30/11, [Pháp sư](#pháp-sư)); còn: **Chế tạo** trang bị Bậc I–III, cánh, Băng Kiếm, Đổi Băng Tâm lấy bình (16-upgrade.md#chế-tạo), cánh nâng tới +16, hào quang khi đủ 4 món +8/+12/+14/+16, chỉ số phụ ngẫu nhiên của đồ mua, Túi vải (thêm ô túi), Tẩy Tủy Đan, Tẩy Kinh Đan; đo lại R, trần, phí nâng cấp từ +8 và Luyện đá thất bại để thay các số đoán.
3. **Nhiệm vụ**: trang quản trị (xem, sửa nhiệm vụ; xem người chơi kẹt ở bước nào). Nhiệm vụ hằng ngày đã có (29/11), cả Nâng cấp trang bị (30/11); còn điểm năng động, mã thật của Tiêu diệt Boss và Nâng cấp trang bị.
4. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback.
5. Giới hạn số kết nối, số lần đăng ký theo IP và tần suất gói: đã có (29/11, [Giới hạn](#giới-hạn-kết-nối-đăng-ký-tần-suất-gói)). Còn: giới hạn số lần đăng nhập sai theo IP (hiện chỉ theo kết nối), chặn IP theo danh sách.
6. Thế giới: lưới M6 (chưa bắt được gói `s2c/11`); quái đi lại trên lưới như game gốc; bay bằng cánh.
7. Nhiều người chơi: chat riêng, lọc từ cấm, chặn chat; báo người cùng bản đồ khi quái bị đánh, chết, hồi sinh; chia theo khu khi đông.
8. Đồ rơi ([Đồ rơi](#đồ-rơi)): đo tỉ lệ và đống Xu khóa ở các bậc đang đoán (cấp 21–30, từ 46); trang bị cấp 21 rơi ở map cấp 40 (Nhẫn Thái Cực, Nón Tiên Phong chưa có trong `world.toml`) và 2 chỉ số ngẫu nhiên của trang bị rơi; đập Trứng Gà (500 Xu khóa, 3 ô trống); chia đồ trên đất theo khu khi có khu.
9. Trận đấu: Bạch Hổ thật (Hang Bạch Hổ M24, Luyện Ngục M15, chỉ số trận của boss cấp 155; boss nhiều người đã có, [Boss nhiều người](#boss-nhiều-người)); P.Thủ tăng, giảm do kỹ năng tác dụng đúng mức game gốc (hiện mạnh hơn khoảng gấp đôi, [Kỹ năng](#kỹ-năng)). Client Unity cần chạy lại BattleCast (phá ô, kiếm lửa) như `client::replay_cast` và hiện các hiệu ứng trong khối chỉ số.
10. Hòm thư, Chợ trời (đã có, [Hòm thư](#hòm-thư), [Chợ trời](#chợ-trời)): mã quà tặng và thư quà đạt cấp gửi qua hòm thư; tìm món, xếp theo giá ở Chợ trời; đo trên game gốc chữ thư món hết hạn, giá thấp nhất, số món đang bán tối đa.
