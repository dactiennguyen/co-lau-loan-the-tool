# Bản làm lại: đã có gì, còn phải làm gì

Gồm client Unity (`games/`) và server Rust (`game-server/`). Chi tiết kỹ thuật ở [games/README.md](../../games/README.md) và [game-server/README.md](../../game-server/README.md) (luật từng tính năng ở `game-server/docs/rules/`; cấu trúc workspace ở [server-refactor.md](server-refactor.md)). Cập nhật 30/11/2026.

Cỡ việc: **S** vài giờ, **M** một đến vài ngày, **L** một tuần trở lên.

## Đã có

### Server (`game-server/`)

| Phần | Tình trạng |
|---|---|
| TCP, khung gói, Hello/Ping, đóng kết nối khi sai giao thức hoặc im lặng 120 s | xong |
| Đăng ký, đăng nhập (PBKDF2, giới hạn số lần băm cùng lúc, khoá sau 5 lần sai mỗi kết nối) | xong |
| PostgreSQL (sqlx, migration tự chạy), Docker Compose | xong |
| Một máy chủ; mỗi tài khoản một nhân vật; tạo nhân vật (bảng lựa chọn do server gửi) | xong |
| Vào game: server tự gửi nhân vật, bản đồ, túi, nhiệm vụ | xong |
| Túi 42 ô, xếp chồng, túi khởi đầu | xong; dùng, mặc, bán, vứt, sắp xếp được; độ bền, sửa bằng búa, x2 EXP xong 29/11; mỗi món có khoá giao dịch, cấp cường hoá, hệ, phẩm chất, gói chỉ gửi các ô đổi (30/11) |
| Ba loại tiền Xu, Xu khóa, Lượng như game gốc (`wallet.rs`) | xong 30/11; Lượng chỉ có qua thư quà |
| Đồ rơi trên đất: cả bản đồ thấy, 16 s đầu chỉ người làm rơi nhặt được, hết hạn 600 s, nhặt từ xa; bảng rơi theo cấp quái | xong 30/11; tỉ lệ đo ở quái cấp 7–20, nhiều bậc cấp còn đoán |
| Hòm thư: thư quà (tiền, đồ), nhận, nhận hết, xoá; quà boss gửi bằng thư | xong 30/11; mã quà tặng xong 30/11 ([giftcode.md](../../game-server/docs/rules/giftcode.md)); gửi thư giữa người chơi kèm món và Thư đã gửi xong 01/12 ([mail.md](../../game-server/docs/rules/mail.md#gửi-thư)); chưa có thư quà đạt cấp |
| Chợ trời: đăng bán (phí 1.000 Xu, 24 giờ, phí chợ 5%), mua, thu hồi, gia hạn; tiền bán và món hết hạn về hòm thư | xong 30/11; mục theo loại món (chưa có giới tính), chưa tìm kiếm |
| Pháp sư: nâng cấp Thường/Cẩn thận có bùa, luyện đá, tách đá, chuyển hoá | xong 30/11; công thức đo tới +7, từ +8 trở lên đoán; chưa có chế tạo |
| Cửa hàng của game gốc (Lái Buôn, Bà Tư Hạnh: 186/193 dòng, Xu / Xu khóa / Lượng), Đổi lượng ở Hương Lão | xong 30/11 |
| Dữ liệu thế giới `data/world.toml` (bản đồ, NPC, cổng, quái, nhiệm vụ), kiểm tra lúc khởi động | xong, nội dung là bộ mẫu |
| Nhiệm vụ: đạt cấp, nói chuyện, đưa đồ, đến bản đồ; tự nhận; trả thưởng trong transaction | xong |
| Di chuyển do server kiểm (biên bản đồ, tốc độ, lưới ô như vật lý của game gốc), trạng thái và hướng nhìn gửi cho người cùng bản đồ, phải lại gần NPC/cổng, đổi bản đồ qua cổng | xong 30/11; lưới 12/13 bản đồ (thiếu M6) |
| Trận đấu match-3 do server tính (luật chép từ `Core/Match3`, AI quái, hết giờ lượt, bỏ chạy), client kiểm bằng CRC | xong |
| Quái trên bản đồ: thách đấu khi đứng gần, một người một con, hồi sinh | xong |
| Boss nhiều người (như Bạch Hổ): một thanh máu chung, mỗi người một trận, boss chết thì mọi trận thắng, bậc theo cấp, ngưỡng, top, kết liễu, lịch hằng ngày hay hồi sinh, máu chung phát cho người tham gia (gói 70–72) | xong 30/11 (server); còn Bạch Hổ thật trong `world.toml` (M24, M15, chỉ số boss cấp 155), hòm thư, màn Unity |
| Vật phẩm trong file dữ liệu, dùng bình (cả trong trận), cửa hàng NPC (mua, bán lại cho NPC) | xong |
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
| Màn thế giới: bản đồ, nhân vật, NPC, cổng, quái, HUD (dữ liệu giả trên máy) | có (c1, 30/11) |
| Nối server | **chưa** |

## Còn phải làm

Mỗi mục ghi phải làm gì và phụ thuộc vào gì. Thứ tự làm thật theo [Lộ trình](#lộ-trình-đề-xuất): backend trước, nối Unity sau.

### 1. Nối Unity với server (M)

Để sau cùng (mốc 5). Plan chi tiết, nối dần từng phần và giữ chế độ Offline: [client-server-plan.md](client-server-plan.md) (02/12). Khi làm thì cần:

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
- Công thức sát thương, hụt, chí mạng, luật thua trận đã theo game gốc. Quái mẫu theo thang quái thật cấp thấp; EXP thắng và AI quái theo bậc cấp như game gốc. Quái dùng kỹ năng như game gốc; 27 kỹ năng của game gốc, có phá quân và hiệu ứng nhiều lượt; vật phẩm x2 EXP. Boss nhiều người đánh (máu chung): server xong 30/11 (`game-server/crates/core/src/boss/`, gói 70–72); còn Bạch Hổ thật trong `world.toml` và màn bảng công trạng bên Unity.

### 4. Quái trên bản đồ (phần server xong 29/11)

Đã có: `[[spawn]]` trong `world.toml`, gói Mobs, thách đấu khi đứng gần, một người một con, hồi sinh. Còn:

- Báo cho người khác cùng bản đồ khi quái bị đánh, chết, hồi sinh (cần mục 6; hiện chỉ người đánh nhận gói Mobs mới).
- Boss nhiều người đánh: **server xong 30/11** (`[[world_boss]]`, `game-server/crates/core/src/boss/`, `crates/server/src/tasks/boss.rs`; [README](../../game-server/docs/rules/boss.md)). Mọi người đánh một thanh máu chung, mỗi người một trận match-3; boss chết thì trận của mọi người thắng, quà theo sát thương (bậc, ngưỡng, top, kết liễu đo từ BH2); lịch 21:00 hay hồi sinh sau khi chết. Lịch sử phiên (khác game gốc, chủ game chọn 08/12; giao thức 11, gói 73–74, migration 0056): mọi phiên đã hết, cả bảng, giữ mãi, xem trong cửa sổ Kết quả Bạch Hổ (nút Lịch sử) và tab Lịch sử của màn Boss trên trang quản trị ([boss.md](../../game-server/docs/rules/boss.md#lịch-sử-phiên)). Còn: Bạch Hổ thật (Hang Bạch Hổ M24 qua Luyện Ngục M15, chỉ số trận của boss cấp 155 chưa đo), hòm thư cho quà, Bình Huyết Linh, thanh máu và bảng công trạng bên Unity.

### 5. Nhân vật, túi đồ, trang bị (M–L)

Đã có (29/11): vật phẩm trong `world.toml`, dùng bình, trang bị 6 ô, điểm tiềm năng, điểm kỹ năng, kỹ năng theo hệ. Còn:

- Gói cập nhật túi chỉ gửi phần đổi: **xong 30/11** (BagSlots).
- Nâng cấp, luyện đá, tách đá, chuyển hoá: **xong 30/11** (Pháp sư). Còn: chế tạo trang bị Bậc I–III, cánh, Băng Kiếm, Đổi Băng Tâm; hào quang khi đủ 4 món +8 trở lên; chỉ số phụ ngẫu nhiên của đồ mua và đồ rơi.
- Chỉ số theo hệ, bảng EXP (cấp tối đa 251) đã theo game gốc. Còn tạm: tốc độ đi 5 ô/giây.
- Đủ vật phẩm của game: **xong 30/11**. 320 món còn dùng của bảng `it1` có trong `world.toml`, test so từng món với `data/items.json`; ý nghĩa, cách dùng từng món ở [item-catalog.md](../../game-server/docs/rules/item-catalog.md). Bảng đồ rơi theo số đo F3: trang bị đúng bậc, Đá tối đa cấp 5, nguyên liệu từ cấp 21. Đập Trứng Gà, Linh Điểu, Thần Ưng: **xong 30/11** (bảng quà đo từ 1.443 lần đập, gói 140–141, [open.md](../../game-server/docs/rules/open.md)). Còn: chỉ số trang bị bốc ngẫu nhiên; hệ thống cho các món chưa dùng được (bảng quà trứng và rương chưa đo xong, đang dùng bảng suy luận 04/12, [open.md](../../game-server/docs/rules/open.md#bảng-suy-luận); cánh, thú cưng, danh hiệu, lật hình; Túi vải và Tẩy điểm xong 01/12).

### 6. Nhiều người chơi (M–L)

Đã có (29/11, server; [game-server/README.md](../../game-server/docs/rules/multiplayer.md)):
- Thấy người chơi khác cùng bản đồ: danh sách lúc vào bản đồ, vào/ra/di chuyển (tối đa một gói mỗi 200 ms mỗi người), lên cấp, vào trận.
- Chat bản đồ và thế giới: làm sạch khoảng trắng, tối đa 120 ký tự, giới hạn tần suất; tin của server.
- **Mỗi nhân vật một kết nối**: vào game ở máy khác thì đẩy máy cũ ra; máy mới chờ máy cũ lưu HP, vị trí xong mới đọc nhân vật.

Còn:
- Chat riêng, lọc từ cấm (game gốc che bằng `*`); chat thế giới tốn Lượng như game gốc. Chặn chat và báo cáo: **xong 05/12** ([social.md](../../game-server/docs/rules/social.md)).
- Chia khu: **xong 01/12** ([zones.md](../../game-server/docs/rules/zones.md)).
- Unity: vẽ người chơi khác, bong bóng chat, bảng chat (mốc 5).

### 7. Bản đồ chi tiết (M)

- Lưới ô cho từng bản đồ: **server xong 30/11** cho 12/13 bản đồ thật (`game-server/data/maps`, xuất từ `s2c/11` đã bắt; còn M6 Tân Trạch). Server kiểm Move theo loại ô như vật lý của game gốc (mặt đứng, rơi không xuyên nền, nhảy tối đa 136, trần, thang; đi ngang không có tường), và phát trạng thái, hướng nhìn trong PlayerMove để client vẽ đúng tư thế ([README](../../game-server/docs/rules/movement.md)). Còn: quái đi lại trên lưới, bay bằng cánh, lưới M6.
- Định dạng file bản đồ và công cụ nhập (từ Tiled hoặc từ editor trong Unity).

### 8. Kinh tế (M)

- Cửa hàng NPC (mua, bán bằng Xu, giá trong `world.toml`): xong 29/11. Cửa hàng thật của game gốc với ba loại tiền, Đổi lượng: **xong 30/11**.
- Đồ rơi, Xu khóa, hòm thư, Chợ trời: **xong 30/11** ([README](../../game-server/docs/rules/drops.md)).
- Gửi thư kèm đồ giữa người chơi (6 món, phí 1.000 Xu, Thư đã gửi): **server xong 01/12** ([mail.md](../../game-server/docs/rules/mail.md#gửi-thư)).
- Túi vải mở thêm ô (42 → 90, theo thứ tự cấp), Tẩy Tủy Đan, Tẩy Kinh Đan, bán ở Cửa hàng [Lượng]: **server xong 01/12** ([items.md](../../game-server/docs/rules/items.md#túi-vải), [characters.md](../../game-server/docs/rules/characters.md#tẩy-điểm), migration 0022). Unity: vẽ ô khoá theo sức chứa của gói Bag.
- Thanh vàng: **xong 09/12** (giao thức 15; thiết kế riêng của bản làm lại, dùng lại thanh thứ ba của cửa sổ Bản thân và hộp Thưởng của game gốc). Viên vàng phá được trong trận đánh quái không còn trả Xu mà cộng điểm thanh vàng khi thắng; thanh đầy thì server tự đổi lấy thưởng (trừ một mức đầy, phần dư giữ lại) và báo bằng Notice. Unity: CharacterInfo thêm `u64 thanh vàng, u64 mức đầy`, BattleEnd thêm `u64 điểm thanh vàng` ([games/README.md › Thanh vàng](../../games/README.md#thanh-vàng)). Server: điểm mỗi thỏi vàng (mặc định 2), mức đầy (10.000), lần đổi đầu tiên của tài khoản trong tuần hay tháng thưởng riêng (10 Lượng), các lần sau 10.000 Xu, mọi số sửa ở trang quản trị (Phần thưởng › Thanh vàng) kèm lịch sử đổi thưởng; migration 0060 ([gold-bar.md](../../game-server/docs/rules/gold-bar.md)). Chưa thử trên server thật; **deploy server và Game publish phải cùng lúc**.
- Thưởng mốc lượt Lật hình may mắn: **xong, chưa chạy với server thật** (giao thức 16; project đặt, khác game gốc): đợt sự kiện và mốc trong `[lucky_flip]` (trang quản trị Lật hình), lật đủ lượt trong đợt thì Hệ Thống gửi thư quà ngay trong lần lật (cùng transaction, migration 0062), cửa sổ Lật hình hiện tiến độ và rương mốc ([lucky.md](../../game-server/docs/rules/lucky.md#thưởng-mốc)).
- Chợ trời bán bằng Ken: **xong, chưa chạy với server thật** (giao thức 17; khác game gốc, chủ game chọn 13/12): người bán chọn Xu hay Ken khi đăng, phí đăng vẫn Xu, phí chợ Ken riêng (5%), giá Ken 1–100.000, bật/tắt trong trang quản trị Luật Chợ trời; migration 0069. Server và bản Game lên cùng lúc ([market.md](../../game-server/docs/rules/market.md#bán-bằng-ken)).
- Còn: Trứng Gà (đập ra món ngẫu nhiên).

### 9. Nhiệm vụ mở rộng (S–M)

- Nhiệm vụ hằng ngày: **server xong 29/11** (`game-server/crates/core/src/daily/`, gói c2s/s2c 60–61, migration 0010). Nhận ở Hương Lão (102), 3 lượt mỗi ngày, hủy vẫn tính lượt, reset 0 giờ giờ Việt Nam; Nhặt xu, Sử dụng vật phẩm, Tiêu diệt Boss; thưởng EXP, Xu theo bậc cấp đo từ nhật ký app. Còn: Nâng cấp trang bị (tắt, chờ hệ thống nâng cấp), điểm năng động, tab Phụ và menu bên Unity.
- Nhiệm vụ phụ (tab Phụ).
- Trang quản trị: **xong 30/11** (`admin/`, `game-server/crates/admin/`, [admin.md](../../game-server/docs/rules/admin.md)): nhiệm vụ kẹt theo bước, sửa tay bước và tiến độ (offline, hay đẩy ra rồi sửa). Còn: sửa định nghĩa nhiệm vụ không cần khởi động lại.

### 10. Vận hành và bảo mật (M), trước khi mở ra ngoài

- **TLS** (`tokio-rustls`); hiện server chỉ nghe trên 127.0.0.1 vì mật khẩu chưa được mã hoá trên đường truyền.
- Giới hạn tần suất gói mỗi kết nối, số kết nối cùng lúc và số lần đăng ký theo IP: **xong 29/11** (`game-server/crates/server/src/limits/`, biến môi trường `GAME_*`, test TCP). Còn: đăng nhập sai theo IP, chặn IP.
- Log có cấu trúc, số liệu (người đang chơi, lỗi), sao lưu database.
- Đóng gói Docker cho server, cấu hình qua biến môi trường, quy trình triển khai.
- Mốc tiêu Ken: **xong 16/12, chưa chạy với server thật** (opcode 270, không đổi giao thức; migration 0071): đợt có giờ và mốc trong `[spend_event]` (trang quản trị Phần thưởng › Quà tri ân), nhận quà ở Phúc lợi › Quà tri ân, hết đợt thì quà chưa nhận gửi vào Hòm thư ([spend.md](../../game-server/docs/rules/spend.md)).
- Công cụ quản trị: **xong 30/11** (API HTTP cùng tiến trình, cổng riêng loopback, token + phiên cookie, lịch sử thao tác `admin_audit`; trang React `admin/` do game-server phát): xem người online theo bản đồ, tìm và xem đủ nhân vật, khoá tài khoản có thời hạn và lý do, đẩy ra, gửi thư quà (một người, nhiều người, tất cả) có khoá chống trùng, thông báo cả server, sửa cấp, vị trí, tiền, nhiệm vụ, gỡ tin Chợ trời, gọi boss ra ngay, sửa đồ rơi, cửa hàng, Đổi lượng lúc chạy (lưu trong database, thử trước, lịch sử, quay lại bản cũ), sự kiện cả server có lịch (Xu khóa, EXP, tỉ lệ rơi; chồng giờ lấy số lớn nhất), kiểm world.toml, mô phỏng trận; lịch sử trận và nhận, mất đồ của từng người chơi, thống kê tỉ lệ rơi thật so với cấu hình, xuất TOML (01/12); lọc và sắp xếp danh sách, màn Boss bản đồ (bật/tắt, khu, số con, máu, thời gian ra, trạng thái sống, Ra ngay; 01/12). Sửa lúc chạy thêm bản đồ, NPC, cổng, quái, chỗ quái, nhiệm vụ, mã quà, Lật hình (02/12). Pháp sư (đập đồ, luyện, tách đá), Chế tạo, Lật hình, Phúc lợi, nhiệm vụ ngày, boss thế giới sửa lúc chạy (03/12). Còn: phân quyền giữa các tài khoản admin; thống kê đập đồ, trang bị, vật phẩm, kỹ năng, công thức trận: plan [đợt 2](admin-config-plan.md#đợt-2-0312-các-mục-worldtoml-admin-chưa-sửa-được).
- CI: `cargo test` với Postgres, test EditMode của Unity.

### 11. Hệ thống của game gốc chưa có (server)

Có tài liệu giao thức trong `docs/app/events/`, xếp theo thứ tự nên làm:

- **Phúc lợi**: **xong 30/11** cho điểm danh tháng, quà thăng cấp, quà online, chấm đỏ ([welfare.md](../../game-server/docs/rules/welfare.md)). Mã quà tặng **xong 30/11** ([giftcode.md](../../game-server/docs/rules/giftcode.md)). Còn: Tri ân, Mua chung, Nạp đầu, trò lật hình dùng Vé may mắn; **điểm năng động** ở Hương Lão.
- **Bảng xếp hạng**: **xong 30/11**, 7 tab ([ranking.md](../../game-server/docs/rules/ranking.md)), thêm tab Danh vọng (mã 11, tự đặt) 09/12; client Unity nối server 05/12 (trước đó cửa sổ BXH hiện bảng mẫu cả khi Online); Tab Sứ quân có dữ liệu thật từ 06/12; 12 châu rỗng tới khi có châu.
- **Luyện Ngục** ([19-luyen-nguc](../app/events/19-luyen-nguc.md)): **xong 04/12** cho nhẫn theo tầng (thiếu nhẫn thì chặn trận), nhẫn mất 1 độ bền mỗi trận, EXP x2 ([luyen-nguc.md](../../game-server/docs/rules/luyen-nguc.md)). Còn: Tấn công, P.Thủ, EXP, đồ rơi đo ở game gốc. **Tầng 5, 6 (M22, M23) xong 12/12**: quái vẽ mới, nhẫn 748, 749, cổng ở M15 ([luyen-nguc.md](../../game-server/docs/rules/luyen-nguc.md#tầng-5-6)). **Bạch Hổ thật** (M15, M24, boss cấp 155).
- **Đấu Trường và Khiêu chiến** ([20-dau-truong](../app/events/20-dau-truong.md)): **xong 05/12** cho bản đồ M29, ba NPC 168–170 (vào qua Vệ Binh 111, ra qua Người Dẫn Đường), Luật / Thưởng của Lôi Đài Quan, Khiêu chiến tự do: mời, đồng ý, từ chối, hết hạn 20 s, chờ mời lại 30 s, chỉ trong M29, máu đầy, trận người đánh người có kỹ năng (trừ khi chọn "Không dùng kỹ năng"), đầu hàng, không thưởng, đếm thắng / thua, cờ "Cho xem" ([arena.md](../../game-server/docs/rules/arena.md)); gói 220–222, giao thức 5. Xem trận (05/12, [arena.md](../../game-server/docs/rules/arena.md#xem-trận)): cửa sổ "Trận đang diễn ra" từ dòng "Danh sách trận đấu" của Lôi Đài Quan, trận mới / số người xem / trận hết đẩy tới, xem từ giữa trận, chỉ nút Thoát, nền khán đài `bkplay_arena`; gói c2s 222–224, s2c 223–225. Client: vào M29 qua NPC, hộp gửi và nhận lời mời có đếm ngược, trận với người chơi, lối vào `WorldHud.DuelInvite(tên, cấp)` (menu ô mục tiêu của người chơi do việc khác làm). Còn: sát thương người đánh người chỉ khớp hai trận đo (`battle/pvp.rs`, [Chưa đo đủ]); ai đi trước, đứt mạng giữa trận chưa đo; người xem nhận gì lúc hết trận, toạ độ trong một dòng của cửa sổ xem trận chưa đo; Vào doanh trại, đấu xếp hạng, cửa hàng Đấu Trường chưa làm; chưa thử trên bản build.
- **Bạn bè, chat riêng**: **xong 30/11** ([friends.md](../../game-server/docs/rules/friends.md)). Menu người chơi, Xem thông tin, chặn chat, báo cáo: **xong 05/12** ([social.md](../../game-server/docs/rules/social.md), [player-menu-ui](../app/player-menu-ui.md)). Sứ quân (bang hội) phần lõi: **làm 06/12, chưa thử trên máy** ([clan.md](../../game-server/docs/rules/clan.md), [22-su-quan](../app/events/22-su-quan.md)): lập, xin, duyệt, mời, chức, góp, nâng cấp, duy trì, giải tán, nhật ký, chat kênh 3, thẻ trên đầu, BXH Sứ quân; giao thức 9 (deploy server và Game publish cùng lúc); các số [project đặt] chờ duyệt. Đợt 2b **làm 07/12, chưa thử trên máy**: hộp chi tiết sứ quân (lệnh 2, REA `sqbg`), lịch sử kênh sứ quân 30 dòng (ClanChat 252), mục tiêu tuần 2 Điểm năng động, mã sứ quân không dùng lại (migration 0053), màn quản trị Sứ quân (danh sách, chi tiết, sửa cáo thị, đổi tên, giải tán ngay) và BXH Sứ quân thật ở trang quản trị; giao thức 10. Doanh Trại M26 (mỗi sứ quân một khu, không đổi khu) và Hậu cần (Binh pháp: nghiên cứu, Luyện binh +% EXP, Lương thảo +% Xu khóa; Quân nhu: mua bằng quân công, món khoá giao dịch): **làm 07/12, chưa thử trên máy** ([clan.md#doanh-trại](../../game-server/docs/rules/clan.md#doanh-trại), [21-doanh-trai](../app/events/21-doanh-trai.md)); giao thức 10, không migration (deploy server và Game publish cùng lúc). Tiễu phỉ (Quân Sư Trại khởi binh, Vào ải Sơn Trại M27 mỗi sứ quân một khu, ải 20 / 30 / 40 + sào huyệt, quái theo cấp người đánh, 12 trận mỗi người, lượt 1 giờ, Raid loại 103, thưởng cuối lượt + thư "Thưởng Tiễu phỉ", về doanh trại sau 10 giây, mục tiêu tuần 3, Trận pháp / Tiếp tế / Hậu cần có tác dụng; Unity: tab Hoạt động hiện lượt tuần và thẻ lượt đang diễn ra): **làm 07/12, chưa thử trên máy** ([clan.md#tiễu-phỉ](../../game-server/docs/rules/clan.md#tiễu-phỉ), [23-danh-phi](../app/events/23-danh-phi.md#bản-làm-lại)); giao thức 10, không migration (deploy server và Game publish cùng lúc); số [project đặt] chờ duyệt. Còn: Phỉ tướng (chủ ý chưa làm), 12 châu; lọc từ cấm (server chưa có bộ lọc nào), hộp Danh sách chặn.
- **Chia khu**: **xong 01/12** (100 khu, 20 người mỗi khu, quái và đồ rơi riêng từng khu, [zones.md](../../game-server/docs/rules/zones.md)).
- **Chế tạo**: **xong 30/11** cho trang bị Bậc I–III, cánh, Băng Kiếm, đổi Băng Tâm ([craft.md](../../game-server/docs/rules/craft.md)). Ô cánh có; thưởng hệ và thưởng bộ của đồ chế tạo chạy qua luật chung của trang bị (đồ Quý, bậc 4 và 6 món; bậc 6 món suy luận 04/12).
- **Linh thú** (Pháp sư → Chế tạo → Linh thú: Khai Linh, Tẩy Linh, Phóng sinh): **xong 04/12**, gói 118 ([smith.md](../../game-server/docs/rules/smith.md#linh-thú)). Luật theo ảnh bản 1.2.0 và lời người dùng: Khai Linh Đan nâng thú +1 (tối đa +8), mỗi cấp +3% một chỉ số ngẫu nhiên (thú Thường), Tẩy Linh về +0; dòng % mặc định của từng loài; chỉ số % mới trong trận (hấp thu, xuyên giáp, cản đòn, % sinh lực, % tấn công, % phòng thủ, % sát thương lên quái, % kinh nghiệm: [battle.md](../../game-server/docs/rules/battle.md#chỉ-số-của-thú-cưng), cách tính project đặt). Còn làm, theo thứ tự:
  1. **Deploy**: server production trước, rồi Game publish bản client mới (client gửi gói 116–118, đọc byte cản đòn).
  2. **Thử thật trên bản build**: Khai Linh tới +8, Tẩy Linh, Phóng sinh; dòng % hiện ở túi, ô mặc, Chợ trời, thư; cản đòn hiện chữ "Cản" trong trận; EXP thêm theo % kinh nghiệm. Mới chạy test và mock.
  3. **Đo nốt** (TB11, TC4 trong [measure-todo.md](../app/measure-todo.md)): cửa sổ thật, tỉ lệ ra từng chỉ số, % của phẩm chất khác Thường, Phóng sinh trả gì, dòng mặc định của Slime. Định Linh Phù: chủ game đặt luật 11/12 (giữ 1 dòng khi Tẩy Linh, thú 3 dòng), không cần đo.
  4. ~~**Client đọc mã món từ server**~~: **xong 04/12**. Client không còn mã Khai Linh Đan, Tẩy Linh Phù: ô thứ hai nhận mọi vật phẩm (không phải trang bị), server báo sai món ở lần hỏi giá; mở cửa sổ hay bỏ hết món thì client hỏi giá với 0 ô và hiện lời lúc trống của server (`SmithBench.AsksWhenEmpty`). Admin sửa `smith.spirit` là client theo ngay, không cần bản game mới.
  5. **Chỉ số trận đo game gốc**: cách tính cản đòn, hấp thu, xuyên giáp hiện là project đặt; khi có số đo thì sửa `battle` (S–M).
  6. **Thú còn thiếu**: hình cho 4 thú 627–630, thú cưng trong trận so với video (TC10).

### 12. Nội dung game (việc của chủ project)

Code chỉ có hệ thống và bộ dữ liệu mẫu. Nội dung thật do chủ project điền:

- Bản đồ, NPC, cổng, quái, nhiệm vụ: vào `game-server/data/world.toml`.
- Vật phẩm, kỹ năng, cửa hàng, công thức chỉ số, luật trận: cũng trong `world.toml` (`[[item]]`, `[[skill]]`, `[character]`, `[battle]`). Số quá lớn bị từ chối lúc khởi động (`VALUE_MAX`, `XU_MAX` trong `world.rs`).
- Hình, âm thanh: theo giấy phép. Repo đang công khai, nên tài nguyên có bản quyền không đưa lên git (`Assets/Licensed/` đã nằm trong `.gitignore`).

### 13. Build game trên CI và tải asset sau khi cài (Addressables + CDN) (M–L)

**Build trên CI.** Thử ngày 02/12: GameCI (`game-ci/unity-builder@v4`, image `unityci/editor:ubuntu-2022.3.62f3-linux-il2cpp-3`) kích hoạt được giấy phép Unity Personal và build `games/` cho Linux trong khoảng 4 phút (lần đầu, chưa có cache `Library`), rồi trả lại lượt kích hoạt. Secret đã có: `UNITY_LICENSE` (nội dung `Unity_lic.ulf`, hạn ghi trong file là 01/01/2027, có thể phải lấy lại định kỳ), `UNITY_EMAIL`, `UNITY_PASSWORD`, và keystore Android riêng cho game `GAME_ANDROID_KEYSTORE_B64`, `GAME_ANDROID_KEYSTORE_PASSWORD`, `GAME_ANDROID_KEY_ALIAS`, `GAME_ANDROID_KEY_PASSWORD`. Còn phải làm:

- Workflow: **xong 02/12** (`.github/workflows/game.yml`, `Games.EditorTools.CiBuild`; [games/README.md › Build trên CI](../../games/README.md#build-trên-ci)): Android (APK, IL2CPP, ký bằng keystore trên), Windows, macOS (ký ad-hoc), mỗi nền tảng một bản production và một bản dev (có dữ liệu giả, chạy Offline). Còn: iOS và ký/notarize macOS khi có tài khoản Apple Developer; secret `GAME_RELEASE_TOKEN` để tạo release (GITHUB_TOKEN bị 403).
- Đưa bản cài (APK, Windows, macOS) lên GitHub Releases: miễn phí, không tốn đĩa máy chủ; nút tải của web (`NEXT_PUBLIC_ANDROID_URL`…) trỏ vào đó. **Chỉ giữ bản mới nhất** (quyết định 02/12): ra bản mới thì CI xoá release và tag game cũ. Repo công khai: ai đăng nhập GitHub cũng tải được.

**Tải asset sau khi cài.** Hiện mọi asset (322 MB) đóng vào bản build. Game gốc tải nội dung từ CDN theo `revision`, không cài lại APK ([artifact.md › Cơ chế cập nhật](../app/artifact.md#cơ-chế-cập-nhật)). Bản làm lại làm tương tự bằng Unity Addressables:

- **Chia nhóm asset:** nhóm *local* đóng trong bản build gồm những gì cần trước khi có mạng: màn Khởi động, Đăng nhập, phông chữ, giao diện chung, lõi match-3. Nhóm *remote* tải sau: bản đồ (mỗi bản đồ một nhóm), quái, nhân vật, hiệu ứng kỹ năng, âm thanh. Bundle theo nhãn để tải dần: vào bản đồ nào tải bản đồ đó.
- **Nơi để asset (quyết định 02/12: không tốn tiền, đơn giản nhất):** chính máy chủ. Caddy phát thư mục tĩnh ở `cdn.anhhungloanthe.com` (`file_server`), production `/opt/ahlt/cdn/production/`, dev `/opt/ahlt/cdn/development/`; không S3, không R2, không thêm container. CI đẩy file qua đúng kết nối SSH của job Deploy. Đường dẫn `/<nền tảng>/<revision>/` cho bundle và catalog. Không bật đám mây cam của Cloudflare cho tên miền này (điều khoản gói miễn phí hạn chế phát nhiều file nặng).
- **Chỉ giữ bản mới nhất** (quyết định 02/12): mỗi nền tảng chỉ một revision trên máy chủ. Thứ tự: đẩy revision mới vào thư mục mới, đổi `version/<nền tảng>.json` sang revision đó, rồi xoá mọi revision khác. Ước tính đĩa: khoảng 300 MB × 3 nền tảng × 2 môi trường ≈ 2 GB (máy chủ 24 GB). Người chơi đang giữ catalog cũ mà gặp 404 thì client đọc lại `version/<nền tảng>.json` rồi tải catalog mới.
- **Nén:** bundle remote nén LZMA lúc build (nhỏ nhất khi tải); Unity tự giải nén khi tải về và lưu trong cache dạng LZ4 để đọc nhanh. Tên bundle kèm hash nội dung: bundle không đổi giữa hai revision giữ nguyên tên, người chơi chỉ tải phần đổi, dù trên máy chủ chỉ còn revision mới. Không gộp cả bộ thành một file nén lớn (mỗi lần đổi một ảnh lại phải tải lại hết).
- **Phiên bản:** một file kiểu `version/<nền tảng>.json` giống game gốc, gồm `minimumVersion` (bản client cũ hơn thì bắt tải bản mới), `revision` nội dung và đường dẫn catalog. Client đổi asset mà không đổi code thì chỉ cần build Addressables lại (Content Update), không ra bản cài mới.
- **Client:** thêm màn tải sau Khởi động. Màn này kiểm tra phiên bản, báo dung lượng cần tải (hỏi trước khi tải bằng 4G), hiện tiến độ, tải lại khi lỗi. Asset đã tải nằm trong cache của Addressables, chạy được khi mất mạng nếu đã tải đủ. Có thể thêm hai mức chất lượng ảnh như `a1`/`a2` của game gốc.
- **CI:** build Addressables cho từng nền tảng cùng lúc build game, đẩy bundle và catalog lên máy chủ rồi mới cập nhật `version/<nền tảng>.json` (để người chơi không thấy catalog trỏ tới bundle chưa có), sau cùng xoá revision cũ.
- **Phụ thuộc:** nên làm cùng mục 1 (nối server), vì màn tải và kiểm tra phiên bản cũng là bước đầu khi mở game. Asset trên CDN là công khai, nên vẫn theo giấy phép ở mục 12.

### 14. Cường hoá lên +20 (TODO, thiết kế riêng của bản làm lại) (M)

Game gốc 1.1.2 dừng ở **+16**. Bảng bậc `q.sqe.d` chỉ có 17 ô (+0…+16), sao lấp lánh chỉ ở +16, và dữ liệu `wfx` chỉ có khung cho bậc hiệu ứng 1–4 ([character-sprites.md › Hiệu ứng vũ khí](../app/character-sprites.md#hiệu-ứng-vũ-khí), [hud-windows.md › Viền động](../app/hud-windows.md#viền-động-theo-cấp-cường-hoá)). Vì vậy +17…+20 **không REA được**: màu, hoạt cảnh và giao diện dưới đây do bản làm lại tự nghĩ (người dùng giao ngày 02/12). Phần +0…+16 giữ đúng binary, không đổi gì. Tỉ lệ, chi phí và chỉ số thì chủ project phải duyệt trước khi code.

**Bậc mới.** Theo nhịp của game (hai cấp cuối mỗi bậc đi cặp: +13/+14, +15/+16):

| Cấp | Bậc hiệu ứng vũ khí | Bậc viền ô | Tên gọi trong code |
|---|---|---|---|
| +17, +18 | 5 | 6 | Huyết Ngọc |
| +19, +20 | 6 | 7 | Kim Quang |

**Hiệu ứng vũ khí** (`WeaponFxSpec`, `WeaponFxView`, shader `Games/UI Weapon Glow`):

- **Quầng.** Bậc 5: đỏ hồng `FF2E7A`, độ đục 1 × `GlowScale` 0,9. Bậc 6: lõi trắng vàng `FFF2B0`, sắc độ quay chậm quanh vòng màu (đỏ → vàng → lam → tím) trong 96 bước 25 fps (khoảng 3,8 s một vòng), độ đục 1 × 1,0.
- **Nhịp.** Bậc 5: dùng sóng 48 bước sẵn có nhưng biên độ sâu hơn (0,6–1,0 thay vì 0,7–1,0). Bậc 6: hai sóng chồng nhau, sóng 48 bước và một sóng 16 bước biên độ nhỏ 0,1, nên quầng "thở" và lấp lánh cùng lúc.
- **Vòng hệ (lửa/sét/băng).** Không có khung bậc 5–6, nên dùng lại khung `elements.<hệ>.loop.4`. Phóng 1,15 lần (bậc 5) và 1,25 lần (bậc 6) quanh điểm gốc của khung, cộng sáng (additive) pha về màu bậc khoảng 35 %, vòng lặp 12 → 15 fps. Khung `smear` khi chém cũng phóng và pha màu như vậy.
- **Sao.** Từ +16 trở lên luôn có sao. +17/+18: thêm một sao phụ lệch nửa chu kỳ ở mỗi điểm `flash`, màu đỏ hồng. +19/+20: tia dài gấp 1,3 lần, chu kỳ ngắn hơn 20 %, sao vàng. +20 thêm một chớp trắng toàn quầng (độ đục 0,35, 0,2 s) mỗi 4 s.
- **Mã hoá.** `WeaponFx.Code`: trường bậc đã có 3 bit (`TierMask` 7), nên chứa được bậc 5, 6. Đổi điều kiện sao từ `level == FlashLevel` thành `level >= FlashLevel`. `Grade` kéo dài thành 21 ô.

**Viền ô vật phẩm** (`SlotFxSpec`, viền động ở mọi chỗ có ô món: túi đồ, ô trang bị, bảng chi tiết, quà trong thư, Pháp sư):

- `Tiers`, `Comets` kéo dài tới +20, `MaxTier` = 7. Số sao chổi theo nhịp +13…+16: +17 → 3, +18 → 4, +19 → 3, +20 → 4.
- **Ảnh mới.** Khung và quầng viền là ảnh riêng từng bậc, màu vẽ sẵn trong ảnh (`GameAssets/unclassified/slotfx_frame_t1…t5`, `slotfx_glow_t1…t5`, 108 px, vẽ 54). Bậc 6, 7 cần `slotfx_frame_t6/t7`, `slotfx_glow_t6/t7`: dựng từ ảnh bậc 5 (đỏ), đổi sắc sang đỏ hồng `FF2E7A` (bậc 6) và vàng kim `FFD54A` (bậc 7) bằng script, giữ nguyên độ đục và viền. Bậc 7 thêm một lớp ánh kim mảnh quay vòng màu như quầng vũ khí bậc 6 (shader). Dải `slotfx_comet` và `slotfx_glint` dùng chung, chỉ đổi màu nhân.
- Bậc 6: sao chổi và ánh lướt màu đỏ hồng (`CometTint` 1, 0,42, 0,62, 1; `GlintTint` 1, 0,7, 0,82, 1), có nhịp như bậc 4–5.
- Bậc 7: sao chổi vàng kim; +20 có thêm sao chổi thứ hai quay ngược chiều. Ánh lướt đổi sắc theo cùng vòng màu của quầng bậc 6.

**Chữ và giao diện:**

- Tên món và chữ "+N": +17/+18 màu `FF2E7A`, +19/+20 chuyển màu vàng `FFD54A` → trắng `FFF7D6` (chạy chậm từ trái sang phải). "+20" vẫn là hai chữ số như +10…+16, nên không phải đổi bố cục.
- Cửa sổ Pháp sư: cho chọn tới +20, dòng "Tối đa +20". Từ +17 hiện thêm cảnh báo đỏ (nếu luật thất bại có tụt cấp). Khi thành công ở +17…+20 thì chớp viền ô theo màu bậc mới, kéo dài 0,5 s.
- Tooltip / Thông tin vật phẩm: dòng cấp cường hoá và chỉ số cộng thêm theo cấp mới.

**Server** (`game-server/`):

- `PLUS_MAX` 16 → 20 (`core/src/smith/mod.rs`, `core/src/gear/config.rs`), thêm 4 dòng `STEPS`, mảng `add` của đồ cho phép tới 20 số, giới hạn `plus` trong admin (`admin/src/bag.rs`). Giao thức không đổi (`plus` là `u8`).
- **Chủ project duyệt trước:** tỉ lệ thành công, Xu, đá, bùa cho từng bước +16→+17…+19→+20; luật thất bại (giữ cấp, tụt cấp hay vỡ); chỉ số cộng thêm mỗi cấp. Đề xuất để bàn: tỉ lệ 3 % / 2 % / 1,5 % / 1 %, chi phí gấp đôi mỗi bước so với +16, chỉ số cộng theo đà +13…+16.

**Test:** `WeaponFx.Code` cho +17…+20, bảng `SlotFxSpec` mới, ảnh mock bằng `UiMock` (`plus=17…20`, cả ba hệ), test bước Pháp sư +16→+20 trên server.

**Phụ thuộc:** không chặn việc gì. Nên làm sau trận Online (bước 4 của [client-server-plan.md](client-server-plan.md)), vì Pháp sư chưa nối máy chủ.

### 15. Phẩm chất Truyền Thuyết (TODO, thiết kế riêng của bản làm lại) (M)

Game gốc có 4 phẩm chất: 0 Thường `0b1b59`, 1 Hiếm `0f7a24`, 2 Quý `1565c0`, 3 Sử Thi `8e24aa` ([hud-windows.md › Phẩm chất của món](../app/hud-windows.md#phẩm-chất-của-món), [items.md › Chỉ số riêng từng món](../../game-server/docs/rules/items.md#chỉ-số-riêng-từng-món)). Thêm mức **4 Truyền Thuyết**: không có trong binary, do bản làm lại tự nghĩ (người dùng giao ngày 02/12). Bốn mức cũ giữ đúng số đo. Số liệu đánh dấu "đề xuất" cần chủ project duyệt trước khi code.

**Công thức dòng chỉ số** (nối tiếp luật đo được: phẩm chất nhân cả khoảng chính, phụ và phần cường hoá, làm tròn):

| | Thường | Hiếm | Quý | Sử Thi | **Truyền Thuyết** (đề xuất) |
|---|---|---|---|---|---|
| Hệ số khoảng (`quality_percent`) | 100 | 100 | 115 | 130 | **150** |
| Dòng chính | bốc đều `min..=max` × hệ số | như trên | như trên | như trên | như trên |
| Số dòng phụ | theo bậc món (bậc 1, 21, 51: 1; Vũ khí 51: 2; bậc 101: 2, Vũ khí 3) | như trên | như trên | như trên | **theo bậc + 1** |
| Phần cường hoá `[[gear.plus]]` | × hệ số | × hệ số | × hệ số | × hệ số | **× 1,50** |
| "Đúng hệ nhân vật +x %" (`element_match_percent`) | 0 | 0 | 5 | 5 | **8** |
| Dòng Truyền Thuyết | không | không | không | không | **một dòng riêng, luôn có** |

- **Dòng phụ thêm**: bốc từ đúng bộ phụ của loại món theo `weight`, không trùng chỉ số với các dòng đã có, giá trị = khoảng phụ Hiếm của loại và bậc × 1,50.
- **Dòng Truyền Thuyết** (đề xuất): Vũ khí, Nhẫn, Dây chuyền **+3…6 % tấn công**; Nón, Áo, Giày **+3…6 % sinh lực tối đa**. Bốc đều theo mã bốc của món, không nhân cường hoá, cộng như thưởng bộ cùng hệ (cùng cơ chế `attack_percent`, `hp_percent` của `[[gear.sets]]`). Món hỏng (độ bền 0) không cộng.
- **Bộ cùng hệ**: Truyền Thuyết tính như Quý trở lên (`min_quality` 2).
- **Ví dụ**, Vũ khí bậc 51: chính Hiếm 20–34 → Truyền Thuyết 30–51; phụ thuộc tính 10–18 → 15–27; 3 dòng phụ thay vì 2; +6 tấn công 37 → 56; thêm +3…6 % tấn công.

**Nguồn** (đề xuất, chủ project chốt tỉ lệ): không rơi từ quái thường; boss nhiều người (như Bạch Hổ) rơi rất hiếm cho top sát thương; chế tạo Bậc III có 1 % ra Truyền Thuyết; chuyển hoá ở Pháp sư nâng Sử Thi → Truyền Thuyết với tỉ lệ thấp và chi phí cao; mã quà, admin.

**Hiển thị** (giữ nguyên giao diện, chỉ thêm màu như 4 mức cũ):

- Màu tên món và chữ phẩm chất: cam đậm **`E65100`**, khác hẳn tím Sử Thi và đọc rõ trên nền cửa sổ sáng. Tên món có ánh lướt mảnh từ trái sang phải mỗi 3 s (độ sáng +25 %, 0,4 s), chỉ ở cửa sổ thông tin vật phẩm.
- Dòng "Phẩm chất: Truyền Thuyết" như các mức cũ. Dòng Truyền Thuyết ghi `★ +5% Tấn công` màu `E65100`, ngay dưới các dòng phụ.
- Ô vật phẩm: không đổi. Nền ô nằm trong ảnh icon theo loại món, game không vẽ gì theo phẩm chất trên ô; viền động vẫn chỉ theo cấp cường hoá.

**Code:**

- Client: `ItemSpec.Quality.Max` 3 → 4, `Names` thêm "Truyền Thuyết", màu phẩm chất thêm `E65100`, `ItemSlotRules.HasQuality` nhận 0…4, cửa sổ thông tin vẽ dòng Truyền Thuyết, `UiMock` có kịch bản món Truyền Thuyết.
- Server: kiểm `quality` 0..=4 ở `gear/config.rs` (`quality_percent`, `element_match_percent` thành 5 số, `shop_quality`, `sets.min_quality`), `craft/config.rs`, admin (thêm vào túi, lô quà), Chợ trời (lọc theo phẩm chất); `gear` bốc thêm dòng phụ và dòng Truyền Thuyết từ cùng mã bốc; thưởng % tính trong `stats`. Giao thức và database không đổi (`quality` là `u8`).
- **Phụ thuộc:** client cần server gửi các dòng chỉ số riêng của món (hiện Bag chưa gửi, [client-server-plan.md](client-server-plan.md) bước 3 "Còn") thì mới hiện được dòng Truyền Thuyết.

**Test:** khoảng × 1,50 và làm tròn, đủ số dòng theo bậc + 1, không trùng chỉ số, dòng Truyền Thuyết đúng khoảng và cộng đúng vào tấn công/sinh lực, món hỏng không cộng, cùng mã bốc ra cùng chỉ số.

## Lộ trình đề xuất

**Quyết định (29/11): làm backend trước, nối Unity sau.** Các mốc 1–4 chỉ làm ở `game-server/`, thử bằng test và client mẫu (`examples/try_client.rs`); mục 1, 2 (phía Unity) để tới mốc 5.

| Mốc | Gồm | Kết quả |
|---|---|---|
| 1 | Mục 3, 4 (phần server) | Đánh quái match-3 do server tính, nhiệm vụ diệt quái chạy được. **Xong 29/11** |
| 2 | Mục 5, 8 | Trang bị, kỹ năng, cửa hàng: có vòng chơi lên cấp. **Xong 29/11**; đồ rơi, Xu khóa, hòm thư, Chợ trời, Pháp sư, cửa hàng thật **xong 30/11** (còn: chế tạo) |
| 3 | Mục 6, 7 (phần server) | Nhiều người cùng bản đồ, chat, mỗi nhân vật một kết nối, va chạm. Mục 6 **xong 29/11**, lưới bản đồ và đồng bộ di chuyển **xong 30/11** (chat riêng **xong 30/11**, chia khu **xong 01/12**; còn lọc từ cấm) |
| 4 | Mục 9, 10, 11 | Hằng ngày, quản trị, TLS và giới hạn. **Hằng ngày và giới hạn xong 29/11** (còn quản trị, TLS) |
| 5 | Mục 1, 2, màn trận đấu Unity | Nối Unity với server: chơi được trên client |
| 6 | Mục 13 | Build Android, Windows, macOS trên CI (bản cài trên GitHub Releases, chỉ giữ bản mới nhất); asset nén LZMA, tải từ `cdn.anhhungloanthe.com` trên máy chủ bằng Addressables, chỉ giữ revision mới nhất, cập nhật nội dung không cần bản cài mới. Kích hoạt Unity và build Linux trên CI đã thử được 02/12 |

## Những chỗ tạm cần nhớ

- `skipValidation = true` trong `GameApp` (Unity): mọi form không kiểm tra, đăng nhập gì cũng vào.
- Màn Chọn máy chủ và `GameApp.Servers` còn trong Unity dù chỉ có một máy chủ.
- Công thức chỉ số, sát thương, bảng EXP, luật thua trận là số đo trên game gốc. Kỹ năng là 27 kỹ năng của game gốc; 13 bản đồ thường và nhiệm vụ 2–45 là của game gốc. Còn tạm: 4 vật phẩm (bình, kiếm gỗ, áo vải) và hàng của Lái Buôn, chỗ đứng của quái trong `world.toml` (quái theo thang thật nhưng tên và số do project đặt), tốc độ đi.
- Bộ mẫu nhỏ cho test ở `game-server/tests/sample-world.toml` (2 bản đồ, 3 nhiệm vụ); `data/world.toml` là thế giới thật sinh bằng `tools/world-from-data.py`.
- Gói Bag gửi kèm tên vật phẩm; khi client có danh mục vật phẩm riêng thì chỉ cần gửi mã.
- Đồ trên đất chỉ ở trong bộ nhớ: tắt server là mất (game gốc cũng vậy).
- Phải đứng gần NPC mới dùng Pháp sư, cửa hàng, Đổi lượng; game gốc cho làm ở bất cứ đâu trong M1.
