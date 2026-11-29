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
| Túi 42 ô, xếp chồng, túi khởi đầu | xong; dùng, mặc, bán, vứt, sắp xếp được; độ bền, sửa bằng búa, x2 EXP xong 29/11 |
| Dữ liệu thế giới `data/world.toml` (bản đồ, NPC, cổng, quái, nhiệm vụ), kiểm tra lúc khởi động | xong, nội dung là bộ mẫu |
| Nhiệm vụ: đạt cấp, nói chuyện, đưa đồ, đến bản đồ; tự nhận; trả thưởng trong transaction | xong |
| Di chuyển do server kiểm (biên bản đồ, tốc độ), phải lại gần NPC/cổng, đổi bản đồ qua cổng | xong; chưa có tường |
| Trận đấu match-3 do server tính (luật chép từ `Core/Match3`, AI quái, hết giờ lượt, bỏ chạy), client kiểm bằng CRC | xong |
| Quái trên bản đồ: thách đấu khi đứng gần, một người một con, hồi sinh | xong |
| Vật phẩm trong file dữ liệu, dùng bình (cả trong trận), cửa hàng NPC (mua, bán) | xong |
| Trang bị 6 ô, điểm tiềm năng 4 chỉ số, chỉ số tính từ cấp + điểm + đồ | xong |
| Chỉ số và sát thương theo công thức đo trên game gốc (F2): 4 tiềm năng, công thức riêng từng hệ, chênh cấp, P.Thủ, hụt, chí mạng, tim/đào/âm dương theo chỉ số, nội lực 0/100 mỗi trận | xong 29/11 |
| Bảng EXP lên cấp của game gốc (251 cấp), thua trận hồi đầy HP và mất EXP theo cấp | xong 29/11 |
| EXP thắng như game gốc: EXP gốc theo cấp quái, chênh cấp (−1%/cấp khi cao hơn, +2,5%/cấp khi thấp hơn, quá 20 cấp thì 0); quái khôn theo bậc cấp, boss khôn nhất | xong 29/11 |
| Kỹ năng theo hệ: học bằng điểm kỹ năng, dùng trong trận | xong |
| Quái dùng kỹ năng như game gốc: đủ nội lực thì 50% số lượt, bốc đều kỹ năng đủ nội lực, kỹ năng cấp 1 | xong 29/11 |
| Đủ 27 kỹ năng × 20 cấp của game gốc, luật học (học trước, điểm, cấp), phá quân, kiếm lửa, đi tiếp, hồi % máu, hiệu ứng nhiều lượt và có tỉ lệ | xong 29/11; còn mức tác dụng đúng của P.Thủ tăng, giảm |
| Thế giới thật: 13 bản đồ thường (NPC, cổng, 82 loại quái và boss đo từ trận thật), nhiệm vụ chính 2–45 dựng lại từ dữ liệu đã ghi (data/quests.json); bước nâng điểm, dùng điểm kỹ năng, gây sát thương, tỷ thí; thưởng theo giới tính, vũ khí ngẫu nhiên | xong 29/11; còn bản đồ sự kiện, chỗ đứng thật của quái |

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

### 3. Trận đấu match-3 (phần server xong 29/11)

Đã có: server giữ bàn và bộ sinh số, kiểm nước đi, chạy AI quái, tính sát thương, hồi máu, nội lực, nộ, thêm lượt, hết giờ lượt, bỏ chạy, bình và kỹ năng trong trận, phần thưởng, bước nhiệm vụ `kill`. Còn:

- Màn trận đấu trong Unity (mốc 5): chạy lại từng lượt bằng `Core/Match3` với `ListRefill`, so CRC.
- Hiệu ứng kéo dài nhiều lượt và có tỉ lệ của kỹ năng (tăng chỉ số, giảm phòng thủ, hút máu, triệt tiêu năng lượng). Client Unity chạy lại BattleCast (phá ô, kiếm lửa).
- Công thức sát thương, hụt, chí mạng, luật thua trận đã theo game gốc. Quái mẫu theo thang quái thật cấp thấp; EXP thắng và AI quái theo bậc cấp như game gốc. Quái dùng kỹ năng như game gốc; 27 kỹ năng của game gốc, có phá quân và hiệu ứng nhiều lượt; vật phẩm x2 EXP. Còn: boss nhiều người đánh.

### 4. Quái trên bản đồ (phần server xong 29/11)

Đã có: `[[spawn]]` trong `world.toml`, gói Mobs, thách đấu khi đứng gần, một người một con, hồi sinh. Còn:

- Báo cho người khác cùng bản đồ khi quái bị đánh, chết, hồi sinh (cần mục 6; hiện chỉ người đánh nhận gói Mobs mới).
- Boss nhiều người đánh.

### 5. Nhân vật, túi đồ, trang bị (M–L)

Đã có (29/11): vật phẩm trong `world.toml`, dùng bình, trang bị 6 ô, điểm tiềm năng, điểm kỹ năng, kỹ năng theo hệ. Còn:

- Gói cập nhật túi chỉ gửi phần đổi (cả túi / một ô / thêm một món) thay cho gửi lại cả túi.
- Chế tạo, nâng cấp (vứt, sắp xếp túi, độ bền, sửa đồ đã có 29/11).
- Chỉ số theo hệ, bảng EXP (cấp tối đa 251) đã theo game gốc. Còn tạm: tốc độ đi 5 ô/giây.

### 6. Nhiều người chơi (M–L)

Đã có (29/11, server; [game-server/README.md](../../game-server/README.md#nhiều-người-chơi)):
- Thấy người chơi khác cùng bản đồ: danh sách lúc vào bản đồ, vào/ra/di chuyển (tối đa một gói mỗi 200 ms mỗi người), lên cấp, vào trận.
- Chat bản đồ và thế giới: làm sạch khoảng trắng, tối đa 120 ký tự, giới hạn tần suất; tin của server.
- **Mỗi nhân vật một kết nối**: vào game ở máy khác thì đẩy máy cũ ra; máy mới chờ máy cũ lưu HP, vị trí xong mới đọc nhân vật.

Còn:
- Chat riêng, lọc từ cấm (game gốc che bằng `*`), chặn chat và báo cáo; chat thế giới tốn Lượng như game gốc.
- Chia theo khu khi đông (game gốc: mỗi khu tối đa 20 người).
- Unity: vẽ người chơi khác, bong bóng chat, bảng chat (mốc 5).

### 7. Bản đồ chi tiết (M)

- Lưới ô và ô cấm (tường, vực, nước) cho từng bản đồ; server chặn đi xuyên vật cản.
- Định dạng file bản đồ và công cụ nhập (từ Tiled hoặc từ editor trong Unity).

### 8. Kinh tế (M)

- Cửa hàng NPC (mua, bán bằng Xu, giá trong `world.toml`): xong 29/11.
- Sau này: chợ giữa người chơi, gửi thư kèm đồ.

### 9. Nhiệm vụ mở rộng (S–M)

- Nhiệm vụ hằng ngày: **server xong 29/11** (`game-server/src/daily.rs`, gói c2s/s2c 60–61, migration 0010). Nhận ở Hương Lão (102), 3 lượt mỗi ngày, hủy vẫn tính lượt, reset 0 giờ giờ Việt Nam; Nhặt xu, Sử dụng vật phẩm, Tiêu diệt Boss; thưởng EXP, Xu theo bậc cấp đo từ nhật ký app. Còn: Nâng cấp trang bị (tắt, chờ hệ thống nâng cấp), điểm năng động, tab Phụ và menu bên Unity.
- Nhiệm vụ phụ (tab Phụ).
- Trang quản trị: xem, sửa nhiệm vụ; xem người chơi kẹt ở bước nào; sửa tay tiến độ.

### 10. Vận hành và bảo mật (M), trước khi mở ra ngoài

- **TLS** (`tokio-rustls`); hiện server chỉ nghe trên 127.0.0.1 vì mật khẩu chưa được mã hoá trên đường truyền.
- Giới hạn tần suất gói mỗi kết nối, số kết nối cùng lúc và số lần đăng ký theo IP: **xong 29/11** (`game-server/src/limits.rs`, biến môi trường `GAME_*`, test TCP). Còn: đăng nhập sai theo IP, chặn IP.
- Log có cấu trúc, số liệu (người đang chơi, lỗi), sao lưu database.
- Đóng gói Docker cho server, cấu hình qua biến môi trường, quy trình triển khai.
- Công cụ quản trị: khoá tài khoản, lệnh GM.
- CI: `cargo test` với Postgres, test EditMode của Unity.

### 11. Nội dung game (việc của chủ project)

Code chỉ có hệ thống và bộ dữ liệu mẫu. Nội dung thật do chủ project điền:

- Bản đồ, NPC, cổng, quái, nhiệm vụ: vào `game-server/data/world.toml`.
- Vật phẩm, kỹ năng, cửa hàng, công thức chỉ số, luật trận: cũng trong `world.toml` (`[[item]]`, `[[skill]]`, `[character]`, `[battle]`). Số quá lớn bị từ chối lúc khởi động (`VALUE_MAX`, `XU_MAX` trong `world.rs`).
- Hình, âm thanh: theo giấy phép. Repo đang công khai, nên tài nguyên có bản quyền không đưa lên git (`Assets/Licensed/` đã nằm trong `.gitignore`).

## Lộ trình đề xuất

**Quyết định (29/11): làm backend trước, nối Unity sau.** Các mốc 1–4 chỉ làm ở `game-server/`, thử bằng test và client mẫu (`examples/try_client.rs`); mục 1, 2 (phía Unity) để tới mốc 5.

| Mốc | Gồm | Kết quả |
|---|---|---|
| 1 | Mục 3, 4 (phần server) | Đánh quái match-3 do server tính, nhiệm vụ diệt quái chạy được. **Xong 29/11** |
| 2 | Mục 5, 8 | Trang bị, kỹ năng, cửa hàng: có vòng chơi lên cấp. **Xong 29/11** (còn: chế tạo, chợ) |
| 3 | Mục 6, 7 (phần server) | Nhiều người cùng bản đồ, chat, mỗi nhân vật một kết nối, va chạm. Mục 6 **xong 29/11** (còn chat riêng, lọc từ cấm, chia khu) |
| 4 | Mục 9, 10 | Hằng ngày, quản trị, TLS và giới hạn. **Hằng ngày và giới hạn xong 29/11** (còn quản trị, TLS) |
| 5 | Mục 1, 2, màn trận đấu Unity | Nối Unity với server: chơi được trên client |

## Những chỗ tạm cần nhớ

- `skipValidation = true` trong `GameApp` (Unity): mọi form không kiểm tra, đăng nhập gì cũng vào.
- Màn Chọn máy chủ và `GameApp.Servers` còn trong Unity dù chỉ có một máy chủ.
- Công thức chỉ số, sát thương, bảng EXP, luật thua trận là số đo trên game gốc. Kỹ năng là 27 kỹ năng của game gốc; 13 bản đồ thường và nhiệm vụ 2–45 là của game gốc. Còn tạm: 4 vật phẩm (bình, kiếm gỗ, áo vải) và hàng của Lái Buôn, chỗ đứng của quái trong `world.toml` (quái theo thang thật nhưng tên và số do project đặt), tốc độ đi.
- Bộ mẫu nhỏ cho test ở `game-server/tests/sample-world.toml` (2 bản đồ, 3 nhiệm vụ); `data/world.toml` là thế giới thật sinh bằng `tools/world-from-data.py`.
- Gói Bag gửi kèm tên vật phẩm; khi client có danh mục vật phẩm riêng thì chỉ cần gửi mã.
- Server gửi lại cả túi mỗi khi túi đổi.
