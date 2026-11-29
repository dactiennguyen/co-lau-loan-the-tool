# Bản làm lại: đã có gì, còn phải làm gì

Gồm client Unity (`games/`) và server Rust (`game-server/`). Chi tiết kỹ thuật ở [games/README.md](../../games/README.md) và [game-server/README.md](../../game-server/README.md). Cập nhật 29/11/2026.

Cỡ việc: **S** vài giờ, **M** một đến vài ngày, **L** một tuần trở lên.

## Đã có

### Server (`game-server/`)

| Phần | Tình trạng |
|---|---|
| TCP, khung gói, Hello/Ping, đóng kết nối khi sai giao thức hoặc im lặng 60 s | xong |
| Đăng ký, đăng nhập (PBKDF2, giới hạn số lần băm cùng lúc, khoá sau 5 lần sai mỗi kết nối) | xong |
| PostgreSQL (sqlx, migration tự chạy), Docker Compose | xong |
| Một máy chủ; mỗi tài khoản một nhân vật; tạo nhân vật (bảng lựa chọn do server gửi) | xong |
| Vào game: server tự gửi nhân vật, bản đồ, túi, nhiệm vụ | xong |
| Túi 42 ô, xếp chồng, túi khởi đầu | xong, chưa có thao tác của người chơi |
| Dữ liệu thế giới `data/world.toml` (bản đồ, NPC, cổng, quái, nhiệm vụ), kiểm tra lúc khởi động | xong, nội dung là bộ mẫu |
| Nhiệm vụ: đạt cấp, nói chuyện, đưa đồ, đến bản đồ; tự nhận; trả thưởng trong transaction | xong; bước diệt quái chờ trận đấu |
| Di chuyển do server kiểm (biên bản đồ, tốc độ), phải lại gần NPC/cổng, đổi bản đồ qua cổng | xong; chưa có tường |
| Trận đấu match-3 do server tính (luật chép từ `Core/Match3`, AI quái, hết giờ lượt, bỏ chạy), client kiểm bằng CRC | xong |
| Quái trên bản đồ: thách đấu khi đứng gần, một người một con, hồi sinh | xong |
| Vật phẩm trong file dữ liệu, dùng bình (cả trong trận), cửa hàng NPC (mua, bán) | xong |
| Trang bị 6 ô, điểm tiềm năng 4 chỉ số, chỉ số tính từ cấp + điểm + đồ | xong |
| Kỹ năng theo hệ: học bằng điểm kỹ năng, dùng trong trận | xong; quái chưa dùng kỹ năng |

### Client (`games/`)

| Phần | Tình trạng |
|---|---|
| Màn Khởi động, Đăng nhập, Đăng ký, Tạo nhân vật, Sảnh, Chọn máy chủ | có giao diện; chạy với tài khoản giả trên máy (`LocalAuthService`) |
| Bộ giao diện dùng chung (ô nhập, hộp thoại, toast, chờ, danh sách, thanh trượt) | có |
| Joystick, nút ảo, điều khiển bàn phím | có |
| Lõi match-3 (`Core/Match3`: bàn, luật, rơi viên) và AI quái (`Core/Ai/MobAi`) | có, chưa có màn trận đấu |
| Nối server | **chưa** |

## Còn phải làm

Mỗi mục ghi phải làm gì và phụ thuộc vào gì. Thứ tự làm thật theo [Lộ trình](#lộ-trình-đề-xuất): backend trước, nối Unity sau.

### 1. Nối Unity với server (M)

Để sau cùng (mốc 5). Khi làm thì cần:

- Lớp mạng C#: `TcpClient`, đọc/ghi khung `[u32 N][u16 opcode][dữ liệu]`, chuỗi `u16 + UTF-8`, một luồng đọc riêng, Ping mỗi ~20 s, tự báo khi rớt mạng.
- Gói tin C# dựng từ bảng gói ở README server; thêm test đọc/ghi gói so với các ca của Rust.
- `RemoteAuthService : IAuthService` cho đăng ký, đăng nhập, tạo nhân vật (bảng lựa chọn lấy từ gói CharacterOptions).
- Bỏ màn **Chọn máy chủ** và `GameApp.Servers` (chỉ một máy chủ).
- **Tắt `skipValidation`** (đang bật mặc định để thử giao diện), bỏ `LocalAuthService` khỏi bản phát hành.

### 2. Màn thế giới trong Unity (L)

Phụ thuộc: mục 1.

- Vẽ bản đồ, nhân vật, NPC, cổng theo gói Map; camera theo nhân vật.
- Joystick đi lại: gửi Move ít nhất mỗi giây khi đang đi; nhận Position thì kéo nhân vật về.
- Bấm NPC khi đứng gần: gửi TalkNpc, hiện lời thoại (NpcSay), thông báo (Notice), phần thưởng (QuestDone).
- Bấm cổng: gửi UsePortal, tải bản đồ mới.
- Bảng nhiệm vụ (gói Quests), túi đồ (gói Bag), thanh HP/nội lực/EXP/Xu (gói CharacterInfo).
- Thay màn Sảnh bằng màn thế giới.

Xong mục 1 và 2 là chơi được vòng nhiệm vụ mẫu từ đầu đến bước diệt quái.

### 3. Trận đấu match-3 do server tính (L)

Phần chơi chính. Phần server làm được ngay, thử bằng test và client mẫu; màn trận đấu Unity để tới mốc 5.

- Server giữ bàn cờ và seed, kiểm từng nước đi, tính rơi viên và combo, chạy AI quái, tính sát thương, HP, nội lực, thêm lượt, thắng thua. Client chỉ gửi nước đi và vẽ lại.
- Chép luật match-3 sang Rust (`Core/Match3` là bản C#), dùng chung bộ ca test hai bên như luật đăng ký.
- Kỹ năng theo hệ (Hỏa, Lôi, Thủy), dùng bình trong trận, giới hạn thời gian mỗi lượt.
- Phần thưởng: EXP, Xu, đồ rơi; nối bước nhiệm vụ `kill` (`quests::won_battle` đã viết sẵn).
- Màn trận đấu trong Unity, dùng `Core/Match3` để chạy hiệu ứng.

### 4. Quái trên bản đồ (M)

Phụ thuộc: mục 3.

- Bảng quái của từng bản đồ trong `world.toml`: loại, cấp, số lượng, chỗ xuất hiện, thời gian hồi sinh.
- Gói danh sách quái, gói thách đấu (phải đứng gần), quái biến mất khi đang đánh hoặc đã chết.

### 5. Nhân vật, túi đồ, trang bị (M–L)

- Danh mục vật phẩm chuyển từ code (`items.rs`) sang file dữ liệu, kiểm tra lúc khởi động như `world.toml`.
- Thao tác túi: dùng (bình ngoài trận), vứt, sắp xếp; gói cập nhật túi chỉ gửi phần đổi (cả túi / một ô / thêm một món) thay cho gửi lại cả túi.
- Trang bị: các ô mặc trên người, chỉ số cộng từ đồ, độ bền.
- Điểm tiềm năng, điểm kỹ năng, cây kỹ năng theo hệ.
- Thay các **công thức tạm**: HP, nội lực, EXP lên cấp, cấp tối đa 150, tốc độ đi 5 ô/giây.

### 6. Nhiều người chơi (M–L)

- Thấy người chơi khác cùng bản đồ: server gửi vào/ra/di chuyển cho những người xung quanh.
- Chat (bản đồ, thế giới, riêng), có lọc và giới hạn tần suất.
- **Mỗi nhân vật một kết nối**: vào game ở máy khác thì đẩy máy cũ ra. Hiện hai máy vào cùng lúc vẫn được; dữ liệu không hỏng nhờ transaction, nhưng vị trí lưu theo máy thoát sau.

### 7. Bản đồ chi tiết (M)

- Lưới ô và ô cấm (tường, vực, nước) cho từng bản đồ; server chặn đi xuyên vật cản.
- Định dạng file bản đồ và công cụ nhập (từ Tiled hoặc từ editor trong Unity).

### 8. Kinh tế (M)

- Cửa hàng NPC: mua, bán bằng Xu; giá trong file dữ liệu.
- Sau này: chợ giữa người chơi, gửi thư kèm đồ.

### 9. Nhiệm vụ mở rộng (S–M)

- Nhiệm vụ hằng ngày: số lượt mỗi ngày, reset 0 giờ giờ Việt Nam, hủy vẫn tính lượt.
- Nhiệm vụ phụ (tab Phụ).
- Trang quản trị: xem, sửa nhiệm vụ; xem người chơi kẹt ở bước nào; sửa tay tiến độ.

### 10. Vận hành và bảo mật (M), trước khi mở ra ngoài

- **TLS** (`tokio-rustls`); hiện server chỉ nghe trên 127.0.0.1 vì mật khẩu chưa được mã hoá trên đường truyền.
- Giới hạn tần suất gói mỗi kết nối: mỗi lần nói chuyện với NPC hay qua cổng là một transaction database.
- Giới hạn số kết nối và số lần đăng ký theo IP.
- Log có cấu trúc, số liệu (người đang chơi, lỗi), sao lưu database.
- Đóng gói Docker cho server, cấu hình qua biến môi trường, quy trình triển khai.
- Công cụ quản trị: khoá tài khoản, lệnh GM.
- CI: `cargo test` với Postgres, test EditMode của Unity.

### 11. Nội dung game (việc của chủ project)

Code chỉ có hệ thống và bộ dữ liệu mẫu. Nội dung thật do chủ project điền:

- Bản đồ, NPC, cổng, quái, nhiệm vụ: vào `game-server/data/world.toml`.
- Vật phẩm, kỹ năng, công thức chỉ số: vào các file dữ liệu sẽ có ở mục 5.
- Hình, âm thanh: theo giấy phép. Repo đang công khai, nên tài nguyên có bản quyền không đưa lên git (`Assets/Licensed/` đã nằm trong `.gitignore`).

## Lộ trình đề xuất

**Quyết định (29/11): làm backend trước, nối Unity sau.** Các mốc 1–4 chỉ làm ở `game-server/`, thử bằng test và client mẫu (`examples/try_client.rs`); mục 1, 2 (phía Unity) để tới mốc 5.

| Mốc | Gồm | Kết quả |
|---|---|---|
| 1 | Mục 3, 4 (phần server) | Đánh quái match-3 do server tính, nhiệm vụ diệt quái chạy được. **Xong 29/11** |
| 2 | Mục 5, 8 | Trang bị, kỹ năng, cửa hàng: có vòng chơi lên cấp. **Xong 29/11** (còn: vứt/sắp xếp túi, độ bền, chế tạo, chợ) |
| 3 | Mục 6, 7 (phần server) | Nhiều người cùng bản đồ, chat, mỗi nhân vật một kết nối, va chạm |
| 4 | Mục 9, 10 | Hằng ngày, quản trị, TLS và giới hạn |
| 5 | Mục 1, 2, màn trận đấu Unity | Nối Unity với server: chơi được trên client |

## Những chỗ tạm cần nhớ

- `skipValidation = true` trong `GameApp` (Unity): mọi form không kiểm tra, đăng nhập gì cũng vào.
- Màn Chọn máy chủ và `GameApp.Servers` còn trong Unity dù chỉ có một máy chủ.
- Công thức HP, nội lực, EXP, tốc độ đi và danh mục 4 vật phẩm là số tạm.
- `data/world.toml` là bộ mẫu: 2 bản đồ, 3 NPC, 2 cổng, 3 nhiệm vụ.
- Gói Bag gửi kèm tên vật phẩm; khi client có danh mục vật phẩm riêng thì chỉ cần gửi mã.
- Server gửi lại cả túi mỗi khi túi đổi.
