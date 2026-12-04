# Việc còn phải đo trên game gốc

Ngày 03/12/2026. Một danh sách cho mọi thứ của bản làm lại (Unity `games/`, server Rust `game-server/`) **chỉ chốt được khi chạy game
gốc**: điện thoại, bot TS đăng nhập gửi gói, bắt gói, Frida lúc chạy, ảnh chụp hay video. Những gì đọc được từ binary tĩnh (r2, giả lập
unicorn, jadx, bảng dữ liệu) không nằm ở đây mà ở mục [Còn REA tĩnh được](#còn-rea-tĩnh-được-không-cần-chơi).

Nguồn đã rà: mọi checklist và lượt xác minh ở [checklist/](checklist/01-map.md) (khoảng 930 dấu ❓), các tài liệu `docs/app/*.md`,
[events/](events/README.md), luật server ở `game-server/docs/rules/` (nhãn **[Đoán]**, **[Chưa rõ]**, "project đặt", "chưa đo"),
[roadmap](../remake/roadmap.md) và bảng "Còn cần bot" của [mob-paths](mob-paths.md#còn-cần-bot-ghi-02122026). Mỗi dòng dưới đây đã gộp
các ❓ trùng nhau giữa checklist và các file `verify*`. Đường dẫn remake tính từ `games/Assets/Games/`, server từ `game-server/`.

## Cách dùng

- Chọn dòng theo **Ưu tiên** rồi theo **Cách đo**: gom các dòng cùng một lần chơi (ví dụ một trận có kỹ năng kiếm quay video được cả
  KN1, KN9, TR4).
- Đo xong thì ghi số đo vào tài liệu ở cột **Nguồn** (như mọi lần đo khác, có mã lần đo), sửa code ở cột **Dùng ở đâu**, rồi xoá dòng
  khỏi file này.
- Trước mỗi lần bot đăng nhập: kiểm game trên điện thoại có đang chạy không (bot vào sẽ đá phiên kia). Hỏi người dùng trước khi cho
  nhân vật đánh trận hay tiêu tiền. Một số nhân vật đang bị cấm nhận kinh nghiệm tới một ngày nhất định: việc dùng nhân vật nào, điện
  thoại lúc nào do người dùng quyết; bảng chỉ ghi **cấp tối thiểu** cần có.
- Ảnh và video điện thoại có tên người chơi thật: không chép tên vào tài liệu.

### Cách đo

| Ký hiệu | Nghĩa |
|---|---|
| **Điện thoại** | Chơi tay trên máy thật, chụp ảnh màn hình, đọc chữ hiện ra |
| **Bot TS** | Bot TypeScript (`src/`) đăng nhập và gửi gói trực tiếp, ghi mọi gói trả về |
| **Bắt gói** | Ghi gói của client thật (hook native writer/reader như các phiên A1, B1, VG1) trong lúc chơi tay |
| **Frida** | Đọc trường, đếm lời gọi hàm của client lúc chạy (cần gắn Frida vào game trên điện thoại) |
| **Video** | Quay màn hình điện thoại (60 khung/giây nếu cần đếm tick 40 ms) |

### Ưu tiên

| Mức | Nghĩa |
|---|---|
| **Cao** | Số người chơi cảm thấy: sát thương, chỉ số, tỉ lệ, phí, đồ rơi, EXP, độ bền, dữ liệu nhiệm vụ/quái; hoặc chặn một bản sửa đang chờ |
| **Trung** | Luật và gói ảnh hưởng hành vi nhưng không đổi số (câu từ chối, thứ tự, điều kiện hiện) |
| **Thấp** | Chỉ là hình: vị trí, cỡ, nhịp hoạt ảnh, âm, chữ |

## Tổng quan

| Khu vực | Cao | Trung | Thấp | Tổng |
|---|---:|---:|---:|---:|
| [Bản đồ và di chuyển](#bản-đồ-và-di-chuyển) | 0 | 5 | 9 | 14 |
| [Trận đấu và bàn cờ](#trận-đấu-và-bàn-cờ) | 0 | 7 | 12 | 19 |
| [Kỹ năng](#kỹ-năng) | 4 | 4 | 9 | 17 |
| [Chỉ số, công thức trận, nhân vật](#chỉ-số-công-thức-trận-nhân-vật) | 5 | 3 | 1 | 9 |
| [Trang bị và Thợ Rèn](#trang-bị-và-thợ-rèn) | 7 | 7 | 0 | 14 |
| [Thú cưng, Cánh, Hào quang, Ẩn Nón](#thú-cưng-cánh-hào-quang-ẩn-nón) | 6 | 3 | 1 | 10 |
| [Rơi đồ, quái, boss](#rơi-đồ-quái-boss) | 9 | 6 | 0 | 15 |
| [NPC, nhiệm vụ, cửa hàng, dùng vật phẩm](#npc-nhiệm-vụ-cửa-hàng-dùng-vật-phẩm) | 5 | 9 | 1 | 15 |
| [Giao diện HUD và cửa sổ](#giao-diện-hud-và-cửa-sổ) | 0 | 6 | 22 | 28 |
| [Người chơi khác, online, chat](#người-chơi-khác-online-chat) | 0 | 5 | 2 | 7 |
| [Luật chỉ ở server](#luật-chỉ-ở-server) | 0 | 11 | 3 | 14 |
| **Tổng** | **36** | **66** | **60** | **162** |

### Mười việc nên làm trước

1. KN1: sát thương kỹ năng theo cấp (nhiều `s2c/20` của một kỹ năng ở các cấp khác nhau).
2. TB1, TB2: R, trần, phí, Lượng của Thợ Rèn từ +7→+8 trở lên, và R theo loại món dưới +6.
3. TB3: chỉ số món ở +8…+16 và bộ 6 món.
4. TC1, TC2: chỉ số và độ mòn của cánh (cản đòn, hồi sinh).
5. TC4: thú cưng (dòng mặc định của Slime cố định hay ngẫu nhiên); TC5 xong 04/12 (Khai Linh).
6. CS1, CS2: hiệu ứng Kim Cang Hộ Thể trên P.Thủ, Lôi Thần Nhập Thể, Chấn Lôi Ma Công.
7. CS4: chỉ số cấp 1 của Hỏa và Thủy (tạo nhân vật mới).
8. RQ1, RQ2: Tấn công, P.Thủ của quái Luyện Ngục, M3, M9 và luật vào Luyện Ngục.
9. NV1: nhiệm vụ 51–58 thật và từ 62 trở đi.
10. ~~BD1~~: xong ở MT1 (03/12), xem [map-travel](map-travel.md#hộp-cổng-và-hộp-npc-bd1-frida-mt1). BD2, NV14 cũng xong ở MT1.

## Bản đồ và di chuyển

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| BD3 | Có cánh lúc vào map: lơ lửng mép trên, nhún 1 đơn vị, chu kỳ 22 tick | Thấp | Giả lập ra chu kỳ 22 tick; chưa đếm trên máy | Video như BD2 với nick đeo cánh (cấp ≥ 101 để mặc cánh) | `PlatformBody.Fly.cs` | [07](checklist/07-spawn-move-mapchange.md#cần-quay-video--điện-thoại), [verify-07-08-09](checklist/verify-07-08-09.md#còn-mở) |
| BD4 | Đoạn từ lúc bấm "Vào" ở cổng tới khi map mới hiện (màn nạp hay không) | Thấp | Tĩnh 03/12: hộp chờ `sqjk(sqjp)` 10 s, cảnh cũ vẫn vẽ, không màn nạp ([Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng)); video chỉ để đối chiếu | Video bấm một cổng | `WorldScreen` đổi map | [07](checklist/07-spawn-move-mapchange.md#cần-quay-video--điện-thoại) |
| BD5 | Về bản đồ sau trận: hướng mặt (quay trái đánh quái), chỗ đứng, `s2c/11` `x, y` so với trước trận; quái trong `s2c/43` mới (con vừa đánh còn không) (02 #32, #33) | Trung | Luồng `c2s/11` → `s2c/11`, `s2c/43` đã đọc nhưng chưa so số thật | Bắt gói một trận thắng và một trận thua; video lúc về | `WorldScreen` sau trận | [02](checklist/02-transition-hud.md#cần-quay-video--điện-thoại), [07](checklist/07-spawn-move-mapchange.md#cần-quay-video--điện-thoại) |
| BD6 | Thua một trận: về đâu, có hoạt cảnh không; `sqnc` có gửi `c2s/11` khác khi thua | Trung | Chưa có gói `s2c/11` sau trận thua | Bắt gói một trận thua (Điện thoại hoặc Bot TS) | `Core/Battle/Rules/BattleResult.cs`, server `battle` | [07](checklist/07-spawn-move-mapchange.md#cần-quay-video--điện-thoại) |
| BD7 | Cú chém trên map của nhân vật nam, kiếm gỗ 89900, quay trái và phải, vài vũ khí khác | Thấp | Chỉ có video nữ 83100 quay phải | Video nhân vật nam | Chém trên map (`Core/Map`) | [01](checklist/01-map.md#cần-quay-video--điện-thoại) |
| BD8 | Màu tên Chỉ Huy Sơn Tặc và Thủ Lĩnh Sơn Tặc (`g` của Thủ Lĩnh trong `s2c/1177`) | Thấp | Code nói `g` 2 là vàng; `g` của Thủ Lĩnh chưa đọc từ gói thật | Ảnh một khung có cả hai con, kèm bắt `s2c/1177` | Nhãn tên quái `MobView` | [01](checklist/01-map.md#cần-quay-video--điện-thoại) |
| BD9 | Quái đi có mượt không (remake nhích bậc), người khác leo thang | Thấp | Chưa có video | Video quái đi; video người khác leo thang | `MobView`, vẽ người khác | [01](checklist/01-map.md#cần-quay-video--điện-thoại) |
| BD10 | Máy có bậc đồ hoạ 0 hoặc 3 (`sqjp.c` là phép đồng nhất) | Thấp | Remake cố định nhánh 1,5×; chưa có máy nào chạy bậc khác | Frida đọc `sqjp.a()` / `sqfe.n` trên một máy màn nhỏ hoặc máy cũ | `Core/Map/PhysicsSpec.cs` | [verify4](checklist/verify4-01-02-03-05.md#còn-mở) |
| BD11 | Tick của game trên máy: `sqll.a_` / `sqeb.a_` chạy bao nhiêu lần mỗi giây | Trung | Mọi số tính theo một lần mỗi 40 ms (`sqes`); chưa đếm trên trận thật | Frida hook `sqeb.a_()` 0xb53794, đếm lần/giây trong một trận | Mọi bộ đếm tick (`FrameTicks.cs`) | [12](checklist/12-attack-lunge.md#-còn-mở) |
| BD12 | Bỏ mục tiêu đã chọn bằng nút đổi mục tiêu | Thấp | Chưa đo; Unity giữ tới lần bấm sau | Điện thoại: bấm nút đổi mục tiêu nhiều lần khi chỉ có một quái gần | `Controls` đổi mục tiêu | [06-map-mobs](events/06-map-mobs.md#tấn-công-nút-chém-trên-bản-đồ-game-112) |
| BD13 | Mốc mở cổng theo nhiệm vụ (vd. cổng Hồng Giang từ M25) | Trung | Chỉ biết từ chối ở nhiệm vụ 9 và mở ở nhiệm vụ 14 | Bot TS gửi `c2s/13` ở từng bước nhiệm vụ giữa 9 và 14 | server `movement`, `world.toml` cổng | [06-map-mobs](events/06-map-mobs.md#bản-đồ-đã-quét-s1-s2) |
| BD14 | M6 Tân Trạch: `s2c/11` (lưới) | Trung | Chưa bắt được gói của M6; 12/13 map có lưới | Bot TS vào M6, ghi `s2c/11` | `game-server/data/maps/*.bin` | [movement](../../game-server/docs/rules/movement.md) |
| BD15 | Một nhát chém thách đấu mấy lần: `sqir.e_` (0xf19ea8) còn thử hộp đánh khi `O` đã bật (hộp VS đang chờ), tức quái thứ hai chạm hộp trong cùng nhát có gửi `c2s/15` lần nữa không | Thấp | Server gốc không từ chối vì khoảng cách nên đường này không hiện ra khi chơi thường; hàm `e_` phẳng hoá 210 KB, chưa giả lập nhánh quanh 0xf2f698–0xf342b4 | Frida: đếm `sqir.a(sqkf, Z)` 0xf5b6d0 trong một nhát chém khi hai quái cùng đi qua hộp; hoặc giả lập `sqir.e_` | `MapView._swingHit` (`Runtime/UI/Screens/World/MapView.Attack.cs`) | [06-map-mobs](events/06-map-mobs.md#một-lần-thách-đấu-mỗi-nhát-chém) |
| BD16 | `sqpm.a(trúng, i, z)` chọn con trúng hộp: `i` và `z` lấy từ đâu (mục tiêu đang chọn `sqlp.I`, cờ chọn tay `sqlp.K`?) | Thấp | Đã giả lập `sqpm.a` (03/12); đối số nạp qua ô nhớ stack `[x29−0x50]`, `[x29−0x58]` trước lời gọi 0xf31a38, chưa lần ra | Frida đọc đối số của `sqpm.a` 0x177b9e8 khi chém lúc đang chọn một quái và hai quái cùng chạm hộp; hoặc giả lập `sqir.e_` | `MapAttack.Target` (remake lấy con đầu mảng) | [06-map-mobs](events/06-map-mobs.md#tấn-công-nút-chém-trên-bản-đồ-game-112) |

## Trận đấu và bàn cờ

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| TR1 | "Còn N lượt" có hiện không, điều kiện và cờ vàng/đỏ | Trung | REA 03/12: vàng/đỏ theo bên mới `j` (`o.sqe.a5`), hiện khi `I && G > 0`, `G += F[1]` chỉ ở trận quái; `F[1]`, `sqsy.b2` chưa nối với gói | Video một trận dài; Frida đọc `sqnc.G/H` mỗi lượt | `TurnBannerView.cs:74-86` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại) |
| TR2 | Nút nào sáng ở lượt nào, có tắt khi bàn đang rơi (`sqad.q`, nơi ghi `sqmb.x`) | Trung | Nút Kỹ năng đã chốt tĩnh 03/12 (05 C2: `q == 2` ⇔ lượt mình, trạng thái 8, chưa hết trận; tắt khi bàn rơi); chưa tìm được nơi ghi `sqmb.x` ngoài `sqmb.B24` | Frida đọc `sqad.q` trong một trận, hoặc video mở hộp Kỹ năng khi bàn đang rơi | Nút trận, `BattleController` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại), [05](checklist/05-skill-select-logic.md#danh-sách-) |
| TR3 | Combo "xN": chữ thứ hai ở chỗ giao L/T, ô ứng viên đợt đầu sau tráo | Thấp | N, đặt lại, chỗ chữ, lệch 6/21 đã giả lập 03/12 ([Combo](battle-screen.md#combo-xn)) | Video một nước dây chuyền ≥ 2 đợt | `EffectsLayer.cs:89-97`, `BattleController.cs:123-124` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại) |
| TR4 | Không có vụ nổ trên bàn khi phá viên Kiếm lửa (xác nhận bằng mắt) | Thấp | REA kết luận game không vẽ 9201 ở đường ăn viên; remake đã bỏ theo REA | Video ăn Kiếm lửa | `BC:120-121` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại), [11](checklist/11-hoa-bang-skills.md#-đã-giải) |
| TR5 | Âm từng loại viên, viên lên cấp có tiếng không | Thấp | Quy tắc chọn `i` của `sqfq.a()` chưa gỡ | Video có tiếng một trận | `SoundMixer.cs` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại) |
| TR6 | Lượt quái: khung `9215`, vòng 9 chấm chờ (`sqdg`) có hiện không | Thấp | REA 03/12: `9215` chỉ vẽ khi có `s2c/1261` (chưa bắt được gói nào); nơi bật `sqdg` chưa thấy | Video lượt quái, nhất là khi mạng chậm | Lớp con trỏ trận | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại) |
| TR7 | Trận boss: nút `i-rank`, "Kiểu quyết đấu" khi mở Kỹ năng/Túi đồ | Trung | REA 03/12: `sqmb.q` và `sqmb.g` là byte của `s2c/22`; gói Bạch Hổ đã bắt có `g = 1`, `q = 1`; nút `i-rank` mở gì chưa gỡ | Điện thoại: trận Bạch Hổ (boss bản đồ có `g = 0`, `q = 0`: 5 gói `c2s/1178`), mở Kỹ năng và Túi đồ; Frida đọc `sqmb.g`, `sqmb.q` | Nút trận boss | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại), [13](checklist/13-battle-screen-audit.md#chưa-rõ-) |
| TR8 | Cỡ chữ banner Thắng/Thua, lề bảng Cài đặt trận | Thấp | Cỡ vẽ `text_win/text_lose` và lề `draw-bg-dlg-white` chưa chốt | Ảnh banner và bảng Cài đặt | `BattleResult`, `BattleSettingsPanel.cs` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại) |
| TR9 | Nền trận nhuộm theo giờ | Thấp | REA 03/12: luôn nhuộm như bản đồ (`sqlm.a5`), remake đã sửa; chỉ còn đối chiếu ảnh | Ảnh trận lúc tối (sau 17 giờ) và ban ngày cùng map | Nền arena | [03](checklist/03-battle-board.md#còn-mở) |
| TR10 | Bàn rơi vào lúc mở trận và chờ sau biển lượt (đối chiếu số tick đã sửa) | Thấp | Đã sửa theo REA, chưa đối chiếu máy | Video 60 khung/giây đầu một trận | `BattleFlow.cs` | [03](checklist/03-battle-board.md#cần-quay-videođiện-thoại) |
| TR11 | Thứ tự trong một khung giữa xử lý gói (`sqnc`) và `sqmx.A()` (lệch 1 tick của đòn ăn kiếm, thanh máu) | Trung | Không thấy bằng mắt; hai bên REA chưa gỡ | Frida: đánh dấu thứ tự gọi `sqnc.a10` và `sqll.a_` trong cùng khung | `BattleController.cs:71-75` | [11](checklist/11-hoa-bang-skills.md#-còn-lại-1), [12](checklist/12-attack-lunge.md#-còn-mở) |
| TR12 | Lúc `sqll.c` / `a34` đọc máu, nội lực thì `s2c/19` đã áp chưa | Thấp | Gốc chùm tia theo máu trước hay sau đòn chưa đo | Frida đọc `sqce.n/o` khi `sqll.c` chạy | `SidePanelView.Set`, `HitSpark.cs` | [11](checklist/11-hoa-bang-skills.md#-còn-lại-1) |
| TR13 | Giá trị đầu của `sqjr` và `s2c/20` có qua `sqnc.a8` để ghi lại `sqjr` không | Trung | Trước gói đòn đầu, game "đỡ", remake `MoveFlag = 0` | Frida đọc `sqjr.h` đầu trận và sau `s2c/20` | `FighterMotion.cs` | [11](checklist/11-hoa-bang-skills.md#-còn-lại-2) |
| TR15 | Đòn "attack reverse" (`sqmx.a(bên, 14, 4, true)`): gói nào bật | Trung | Nhánh tin nhắn trong `sqnc.w` 0x155f1a8 (chuỗi "--- process attack reverse:" 0x1563d68, lời gọi 0x156bc80) sau `sqnc.b([B)` / `a([B)`; không thấy mã gói trong nhánh | Bắt gói một trận dài, tìm gói ngay trước lần nhân vật lao 14 tick ngoài đòn thường | `BattleController`, `FighterMotion` | [04](checklist/04-fighters-skills.md#còn-mở) D14, [11](checklist/11-hoa-bang-skills.md#-còn-lại-1) |
| TR14 | Hết giờ khi hộp Kỹ năng đang mở: hộp có tự đóng | Trung | Đã đọc trạng thái 9/15 ẩn hộp; chưa thấy trên máy | Video mở hộp Kỹ năng, để hết giờ lượt | Hộp Kỹ năng trận | [05](checklist/05-skill-select-logic.md#cần-quay-videođiện-thoại) |
| TR16 | Lọc ảnh (Nearest/Linear) của từng texture remake vẽ | Thấp | Chốt tĩnh 03/12: bảng bộ nạp → lọc có địa chỉ, 310 ảnh đổi sang Point, chân dung HUD chụp vào RenderTexture 112 Bilinear như FrameBuffer `o.sqr` ([Lọc ảnh](texture-filter.md)); còn các ảnh không thấy nơi nạp và cách trộn alpha của chân dung ([Còn mở](texture-filter.md#còn-mở)) | Frida: trong một trận và ở HUD, liệt kê `Texture` đang vẽ với `getMinFilter()` và tên file (hook `sqp.a9`, `sqj.a4`) | `TextureFilterSpec.cs`, `HudPortraitCapture.cs` | [texture-filter](texture-filter.md#luật-nhập-ảnh-của-remake) |
| TR17 | "Còn N lượt" trên máy: vị trí cụm chữ | Thấp | REA 03/12 đã chốt: N = tổng `flags[1]` (`sqsz.F`) cộng ở trạng thái 15, hiện ở gói lượt kế tiếp. `flags[1]` đã đo 03/12: số lượt thêm (0–5), remake gửi đúng số này ([Thêm lượt](events/07-auto-battle.md#thêm-lượt)) | Video một nước ăn 4 và một nước được hai lượt để đối chiếu vị trí cụm chữ | `BattleFlow.TurnsLeft`, `TurnBannerView` | [battle-screen](battle-screen.md#còn-n-lượt) |
| TR18 | Thêm lượt: 293 / 1.280.576 nước luật cho lượt mà `flags[1] = 0` (171 trong số đó bên đó vẫn đi tiếp); hết giờ hay dùng bình khi còn lượt thêm thì mất phần còn lại không | Thấp | Luật (đoạn ≥ 4, cặp L/T 3 + 3 trừ chữ thập, cộng mọi đợt) khớp 99,977 % bộ F3; chưa có mẫu hết giờ hay dùng bình khi `G > 0`. Remake bỏ lượt thêm còn lại khi BattleSkip; bình tốn một lượt (người dùng chốt 04/12, không cần đo nữa) | Bot TS: in bàn từng đợt của 293 nước lệch (`captures/evidence-extra-turn/shapes/rule4.ts`, nhóm `Emiss`); một trận cố ý hết giờ ngay sau nước được hai lượt | `match3::bonus_turns`, `Battle::skip`, `Rules.BonusTurns`, `OfflineBattle.PassTurn` | [07-auto-battle](events/07-auto-battle.md#thêm-lượt), [battle](../../game-server/docs/rules/battle.md#thêm-lượt) |
| TR19 | Nộ đầy: ruột thanh nộ tắt/hiện xen kẽ từng bước `A()` trông thế nào trên máy (chớp đều hay nháy theo khung hình), và thanh máu gần 0 tắt một bước trong ba | Thấp | REA 03/12 chốt bằng giả lập: `sqll.n` 1, 0, 1, 0 khi `sqce.p()`, `n ≥ 1` → độ rộng nộ −1 (chỉ máng); `S` quay 0–2, máu `sqoy.b ≤ 1` và `S == 2` → không vẽ ruột máu ([Nộ đầy](battle-screen.md#nộ-đầy-thanh-nộ-chớp)). Chưa có video nào của game gốc lúc nộ đầy | Video 60 khung/giây một trận tới lúc đầy nộ (đứng yên vài giây không đánh) và lúc máu đối thủ còn rất ít | `SidePanelView.Blink`, `PowerBlink.cs` | [battle-screen](battle-screen.md#nộ-đầy-thanh-nộ-chớp) |

## Kỹ năng

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| KN1 | Công thức sát thương kỹ năng theo cấp kỹ năng | Cao | Chỉ có mẫu ở vài cấp; client không tính sát thương | Bot TS hoặc bắt gói: nhiều `s2c/20` của cùng kỹ năng ở các cấp khác nhau, kèm `s2c/9` chỉ số nhân vật | server `battle` (BattleCast), `OfflineBattle` | [05](checklist/05-skill-select-logic.md#danh-sách-) |
| KN2 | Viên khác bị kỹ năng phá có tính cho người dùng không | Cao | Chưa có `s2c/20` phá ô kiếm/tim/đào để so đơn vị | Bắt gói kỹ năng phá bàn (1004, 2006…) | server `battle`, `SkillScript.cs` | [05](checklist/05-skill-select-logic.md#danh-sách-) |
| KN3 | Server kiểm gì với `c2s/20` (thiếu nội lực, ngoài lượt) | Trung | Chỉ thấy luồng hợp lệ | Bot TS gửi `c2s/20` khi thiếu nội lực / ngoài lượt, ghi gói trả | server `battle` kiểm nước | [05](checklist/05-skill-select-logic.md#danh-sách-) |
| KN4 | Bùa/hiệu ứng hết hạn: số lượt của biểu tượng tăng/giảm lấy từ trường nào của gói kỹ năng | Trung | Luật gỡ đã REA (03/12): `sqnc.v()` 0x15586e8 mỗi lần đổi lượt giảm bộ đếm rồi gọi `sqmx.a70`; bộ đếm nạp trong `sqnc.a46` từ một số của gói (có lẽ `t` của `s2c/20`), chưa có gói mẫu để biết trường | Bắt gói kỹ năng tăng/giảm chỉ số tới lúc biểu tượng tắt, đếm lượt | `BuffIcons.cs`, `BuffRow.cs` | [05](checklist/05-skill-select-logic.md#danh-sách-), [04](checklist/04-fighters-skills.md#còn-mở) J5 |
| KN5 | 2004: số thứ tư `t` của `s2c/20` (đầu lâu "giảm thủ còn mấy lượt") | Cao | `cllt.db` không có lần dùng 2004; server remake phải gửi số này | Bắt gói một trận dùng 2004 (nhân vật Lôi đã học 2004) | server `BattleCast`, `ShockBolt.cs` | [10](checklist/10-loi-skills.md#-đã-chốt), [05-battle](events/05-battle.md) |
| KN6 | Thanh sức mạnh có về 0 sau khi dùng kỹ năng lúc thanh đầy | Cao | Chưa có trận mẫu | Video hoặc bắt gói `s2c/19` quanh lần dùng | Thanh nộ trận | [05](checklist/05-skill-select-logic.md#cần-quay-videođiện-thoại) |
| KN7 | Tự động có chọn kỹ năng: dùng ngay khi đủ nội lực, uống bình dưới ngưỡng; giá trị `sqg.e` (chờ sau gói, mặc định 2500 ms) máy chủ có gửi đè | Trung | Nhịp `com.mh.a.sqa.a6` đã giả lập 03/12 ([battle-skills](battle-skills.md#nhịp-tự-chơi)), nhưng `sqf.f.e` có thể do gói máy chủ đặt, và cổng chạy theo giờ thật, remake theo tick 40 ms | Video bật Tự động có chọn kỹ năng; Frida đọc `com.mh.a.sqf.f.e` trong trận | `AutoPlay.cs`, `BattleFlowSpec.Auto` | [05](checklist/05-skill-select-logic.md#cần-quay-videođiện-thoại) |
| KN8 | Nhánh danh sách kỹ năng khi chưa học kỹ năng nào (`learned == null`) | Thấp | Không có trận mẫu nào không học kỹ năng | Bắt `s2c/22` của nhân vật mới tạo (cấp 1–2) | `BattleModels.cs` | [verify2](checklist/verify2-01-02-03-05.md#còn-mở) |
| KN9 | Kỹ năng kiếm 1003/2005/4004: nhân vật lao tới chém, có tiếng `skill_slash_*` | Thấp | Đã sửa theo giả lập (checklist 12), chưa đối chiếu máy | Video một trận có kỹ năng kiếm | `FighterMotion.cs`, `SkillScript.cs` | [04](checklist/04-fighters-skills.md#cần-quay-videođiện-thoại), [11](checklist/11-hoa-bang-skills.md#cần-quay-video) |
| KN10 | 2004: tia có kéo từ tay tới đối thủ, khung T4 loé tia dài, chiều cao tia | Thấp | Không có video kỹ năng Lôi nào | Video 2004 | `ShockBolt.cs` | [10](checklist/10-loi-skills.md#cần-quay-video) |
| KN11 | 2000, 2005, 2006, 2007: chỗ tia, chỗ nổ, trễ 25–30 tick, cột sét | Thấp | Ảnh đối chiếu chỉ dựng lại từ danh sách vẽ | Video từng kỹ năng | `SkillScript.cs` | [10](checklist/10-loi-skills.md#cần-quay-video), [04](checklist/04-fighters-skills.md#cần-quay-videođiện-thoại) |
| KN12 | 2008, 4007: cột sét/kiếm băng trên thân, tia trúng đòn, nhịp thanh máu | Thấp | Như KN11 | Video | `SkillScript.cs` | [04](checklist/04-fighters-skills.md#cần-quay-videođiện-thoại) |
| KN13 | 1006: cột lửa đứng trên mục tiêu hay lệch; cột ô giữa khối 3×3 | Thấp | Chưa có video Hỏa/Băng | Video 1006 với Gà Điên | `SkillScript.cs` | [11](checklist/11-hoa-bang-skills.md#cần-quay-video) |
| KN14 | 1000/4000/4008 nổ ở giữa khối 2×2; 1007, 1008 chỗ dung nham, phượng | Thấp | Như KN13 | Video | `SkillScript.cs` | [11](checklist/11-hoa-bang-skills.md#cần-quay-video) |
| KN15 | 1005/4005: có luồng chưởng và đợt nổ thứ hai, đợt đầu có bị cắt | Thấp | `sqnu`/`sqoi` cho hai đợt theo REA, chưa thấy trên máy | Video | `SkillScript.cs` | [04](checklist/04-fighters-skills.md#cần-quay-videođiện-thoại), [11](checklist/11-hoa-bang-skills.md#cần-quay-video) |
| KN16 | Tư thế niệm: cỡ, chỗ quả cầu 9210; cỡ lửa giận và khiên | Thấp | Chưa có ảnh máy | Video niệm chú | `FighterMotion.cs` | [04](checklist/04-fighters-skills.md#cần-quay-videođiện-thoại) |
| KN17 | Tab Kỹ năng: câu báo khi Nâng cấp thiếu điểm / thiếu cấp / chưa học kỹ năng trước / đã tối đa; dòng "Đã chọn: …" của cửa sổ Tự động | Trung | Server remake tự đặt câu; chưa chụp câu của game | Điện thoại: bấm Nâng cấp ở từng trường hợp, chụp; mở cửa sổ Tự động | server `characters` (học kỹ năng), `SelfWindow` | [05](checklist/05-skill-select-logic.md#cần-quay-videođiện-thoại) |

## Chỉ số, công thức trận, nhân vật

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| CS1 | P.Thủ tăng (Kim Cang Hộ Thể) làm đòn nhẹ đi bao nhiêu | Cao | Game nhẹ 1,2–2,4%, công thức server cho ~4% | Bắt gói nhiều trận dùng Kim Cang Hộ Thể ở các cấp, so sát thương kiếm trước/sau | `game-server/crates/core/src/battle/` (hiệu ứng nhiều lượt) | [battle](../../game-server/docs/rules/battle.md#hiệu-ứng-nhiều-lượt) |
| CS2 | Hiệu ứng của Lôi Thần Nhập Thể và Chấn Lôi Ma Công | Cao | 3 lần và 1 lần, chưa đủ để ra số | Bắt gói các trận dùng hai kỹ năng này (nhân vật Lôi đã học) | server `battle` | [07-auto-battle](events/07-auto-battle.md#hiệu-ứng-nhiều-lượt-của-kỹ-năng-2911) |
| CS3 | Phần P.Thủ, Né tránh, Chí mạng của Thân Pháp | Cao | Chỉ đo +3 Chính xác mỗi điểm | Điện thoại: cộng 1 điểm Thân Pháp, chụp bảng chỉ số trước/sau (tốn điểm thật: hỏi trước) | `game-server/crates/core/src/stats/` | [07-auto-battle](events/07-auto-battle.md) |
| CS4 | Chỉ số cấp 1 của Hỏa và Thủy | Cao | Lôi đã đo 02/12; Hỏa, Thủy còn suy luận | Điện thoại: tạo nhân vật Hỏa, Thủy mới, chụp Bản thân ở cấp 1 | server `characters` | [characters](../../game-server/docs/rules/characters.md#chỉ-số) |
| CS5 | Khoảng 12% đòn cao hơn 2–3% (xuyên giáp hay ngẫu nhiên) | Trung | Không theo số kiếm, không theo thanh sức mạnh | Bắt gói nhiều trận với nhân vật có/không có dòng xuyên giáp | server `battle` sát thương | [07-auto-battle](events/07-auto-battle.md#w-theo-chỉ-số-f2-0111) |
| CS6 | EXP ở quái cấp ≥ 51 còn hệ số khác (chỉ 8–30% trận khớp) | Cao | Có thể là sự kiện, khu, VIP | Bắt gói kết thúc trận ở quái ≥ 51 với nhân vật không VIP, ghi khu, giờ | `battle/rewards/mod.rs` | [07-auto-battle](events/07-auto-battle.md#gợi-ý-quái-2111) |
| CS7 | Hoàn Linh Dược ở HP tối đa khác (đã đo ⌊25%⌋ ở 145 và 344) | Trung | Mô tả ghi 30% | Bot TS dùng bình trong trận ở nhân vật HP tối đa khác | server dùng vật phẩm | [item-catalog](../../game-server/docs/rules/item-catalog.md#câu-hỏi-còn-mở) |
| CS8 | Tẩy Tủy Đan, Tẩy Kinh Đan: có trả phần Thể Lực tự động, câu báo của game | Trung | Project đặt câu và luật | Điện thoại: dùng một viên (tốn món: hỏi trước) | server `characters` tẩy điểm | [characters](../../game-server/docs/rules/characters.md#tẩy-điểm) |
| CS9 | `c2s/10` của Nội Lực, Thể Lực, nút "Cộng nhiều"; nhập số lớn hơn điểm còn | Thấp | Chưa đo trực tiếp | Bắt gói khi cộng điểm trên điện thoại | server `characters` cộng điểm | [12-skills-items](events/12-skills-items.md#chưa-rõ) |

## Trang bị và Thợ Rèn

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| TB1 | R, trần Thường, phí, Lượng Cẩn thận từ +7→+8 tới +15→+16 | Cao | Số đo tới +6→+7; cao hơn là đoán (R gấp đôi, trần −5, Lượng +5) | Bot TS "Hỏi giá" và đặt đá rồi đọc tỉ lệ (không bấm Bắt đầu) với món +7 bậc 21, +8…+11 bậc 51, +12 trở lên bậc 101. Cần **một món đang ở đúng từng cấp** (+7, +8, … +15) và đủ đá các cấp để thử nhiều cách bỏ đá (tách R, trần, phí, Lượng). Chỉ hỏi giá: không tốn đá, Xu, Lượng (ghi 03/12, người dùng sẽ cho nick sau) | `game-server/crates/core/src/smith/mod.rs` (`STEPS`, `need_for`) | [smith](../../game-server/docs/rules/smith.md#nâng-cấp) |
| TB2 | R theo loại món ở +2→+3 (nón/áo/giày, vũ khí) và nón/áo/giày ở +5→+6 | Cao | +3→+4, +4→+5 mọi loại và vũ khí +5→+6 đã có từ log app (03/12, [smith](../../game-server/docs/rules/smith.md#nâng-cấp)); còn các ô này theo R của nhẫn | Bot TS đặt đá, đọc tỉ lệ ở món nón/áo và vũ khí +2, nón/áo +5 (không bấm Bắt đầu) | `smith::need_for` | [smith](../../game-server/docs/rules/smith.md#nâng-cấp) |
| TB3 | Chỉ số món ở +8…+16 (thiếu +9, +11, +13…+16) và bậc 1 | Cao | Phần lớn là [Đoán] theo bước | Đọc `s2c/1258` (UpgradePreview) bằng Bot TS với món các bậc, các cấp | `items` chỉ số theo cường hoá | [items](../../game-server/docs/rules/items.md#chỉ-số-riêng-từng-món) |
| TB4 | Thưởng bộ cùng hệ: 4 món **Quý** có thêm +8% tấn công, +8% HP thật không (server chỉ tính từ Quý), bộ 6 món (`B`, `C`); phẩm chất nào có thưởng đúng hệ (Thường, Sử Thi) | Cao | Chưa thấy bộ 6 món; "chỉ từ Quý" là đoán (6 món Hiếm khớp công thức không thưởng) | Bắt bản ghi nhân vật mặc 4 rồi 6 món cùng hệ các phẩm chất, so tấn công/HP với công thức; mở chi tiết một món của bộ ("Bộ cùng hệ (n/4)") | `[[gear.sets]]`, `items` thưởng đúng hệ | [items](../../game-server/docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ) |
| TB5 | Tách đá áo, giày và món bậc khác 51 | Cao | Đo trên món bậc 51 (nhẫn, dây chuyền, nón, vũ khí) | Bot TS "Hỏi giá" Tách đá các món | `smith` tách đá | [smith](../../game-server/docs/rules/smith.md#tách-đá) |
| TB6 | Bùa bảo vệ cấp cao dùng cho lần nâng thấp hơn | Trung | Đoán | Bot TS đặt bùa trung cấp ở lần nâng ≤ +8, đọc lời trả | `smith` bùa | [smith](../../game-server/docs/rules/smith.md#nâng-cấp) |
| TB7 | Tối đa 18 viên: mỗi ô một viên? Luyện đá 24 viên; viên trả lại khi hai viên cùng cấp cao nhất khác khoá | Trung | Đoán theo số ô | Bot TS đặt chồng nhiều viên vào một ô; Luyện 24 viên | `UPGRADE_STONES_MAX`, `smith` luyện | [smith](../../game-server/docs/rules/smith.md#nâng-cấp), [16-upgrade](events/16-upgrade.md#luyện-đá-hợp-nhất-đá) |
| TB8 | Nâng món đang mặc (biến thể `c2s/97`) và mặc lại món đang nằm trong cửa sổ Pháp sư | Trung | Chưa đo | Bot TS gửi `c2s/97` byte thứ hai khác 0 với ô trang bị | `smith`, `handlers/items.rs` | [16-upgrade](events/16-upgrade.md#tóm-tắt) |
| TB9 | Bùa May Mắn (8), Bùa Bảo Hộ (11), Đá loại 22 (43, 45, 46) Pháp sư còn nhận không | Trung | Chưa thấy ở đâu | Bot TS đặt các món này (cần có trong túi) | `smith` | [item-catalog](../../game-server/docs/rules/item-catalog.md#câu-hỏi-còn-mở) |
| TB10 | Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục làm thật một lần: hệ mới, phí, tỉ lệ, khoá, lời kết quả, nhẫn ra (độ bền, khoá) | Cao | CR1 (03/12) đọc lời cửa sổ, chưa làm thật; server làm 04/12 với phần chưa đo là project đặt ([smith.md](../../game-server/docs/rules/smith.md#chế-tạo)) | Bot TS: đổi hệ 1 món bậc 21 (1 Linh Châu, 30 Lượng), ghép 2 nhẫn Tầng 1 (10.000 Xu); hỏi người dùng trước khi tiêu | `smith` (pair.rs) | [item-catalog](../../game-server/docs/rules/item-catalog.md#câu-hỏi-còn-mở) |
| TB11 | Linh thú: mở cửa sổ Khai Linh, Tẩy Linh, Phóng sinh (tiêu đề, số ô, lời lúc trống, lời hỏi giá); tỉ lệ ra của từng chỉ số (cần nhiều lần Khai Linh hay nhiều ảnh thú +N); % mỗi cấp của thú phẩm chất khác Thường; Phóng sinh trả gì; Định Linh Phù dùng làm gì | Trung | Đã biết 04/12 (ảnh của người dùng): Khai Linh Đan +1, tối đa +8, 3% một chỉ số ngẫu nhiên mỗi cấp, Tẩy Linh về +0; server làm đúng thế, phần còn lại project đặt ([smith.md](../../game-server/docs/rules/smith.md#linh-thú)) | Bot TS: Pháp sư → Chế tạo → Linh thú → từng dòng, đọc `s2c/99`, chỉ "Hỏi giá" (không tốn); hỏi người dùng trước khi Khai Linh thật | `smith` (spirit.rs) | [smith](../../game-server/docs/rules/smith.md#linh-thú) |
| TB11 | Chế tạo: cấp của Bậc I, đúng giới tính, phẩm chất luôn Quý | Cao | Một mẫu O1 Quý; giới tính đoán | Bot TS chế tạo vài lần (tốn nguyên liệu: hỏi trước) | `game-server/crates/core/src/craft/` | [craft](../../game-server/docs/rules/craft.md#công-thức) |
| TB12 | Sửa món trong túi (`c2s/48` 3 tham số), sửa món còn nguyên độ bền | Trung | Chưa đo | Bot TS gửi biến thể với một món túi hơi mòn, rồi một món đầy | `items` sửa | [items](../../game-server/docs/rules/items.md#độ-bền) |
| TB13 | 1–2% trận món không mất độ bền | Trung | Chưa rõ vì sao | Phân tích thêm trận bot (header `gear` / `s2c/36`) theo loại trận | `roll_wear` | [items](../../game-server/docs/rules/items.md#độ-bền) |
| TB14 | Chỉ số món bậc 101 chưa thấy (Tiên Mão, Tiên Y, Ma Giáp, Tiên Hài, Giày Thần Long, Luyện Ngục Tầng 4) | Trung | Chưa có số đo nào | Bot TS quét Chợ trời (`s2c/1192`) nhiều lần | `world.toml` vật phẩm | [item-catalog](../../game-server/docs/rules/item-catalog.md#tình-trạng-điều-tra) |

## Thú cưng, Cánh, Hào quang, Ẩn Nón

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| TC1 | Chỉ số cánh: % cản đòn, hồi sinh (mã chỉ số 13 là % cơ hội hay % máu) | Cao | Chưa bắt bản ghi món loại 4 nào; server không cộng gì | Bắt `s2c/1192` Chợ trời hoặc túi có cánh; Frida đọc bản ghi; một trận có cánh để thấy hồi sinh | `items` cánh, server `battle` | [items](../../game-server/docs/rules/items.md#cánh), [item-catalog](../../game-server/docs/rules/item-catalog.md#nhóm-cánh-393398-cánh-tiên--cánh-quỷ-cấp-13-loại-4) |
| TC2 | Cánh mòn mỗi trận (chỉ 1 cơ bản hay thêm theo lượt quái) | Cao | `roll_wear` chỉ có 6 ô; game gốc chưa đo (số búa sửa đã theo bảng vật phẩm, 5 búa) | Bot TS: nhân vật đeo cánh đánh vài trận, đọc độ bền | `roll_wear` | [items](../../game-server/docs/rules/items.md#cánh) |
| TC3 | Nâng cánh ở Thợ Rèn: phí, đá, R, giá trị Tách đá | Cao | Cẩm nang nói tới +16; chưa đo | Bot TS "Hỏi giá" với cánh (cần nhân vật có cánh, cấp ≥ 101) | `SMITH_REFUSES`, `smith` | [smith](../../game-server/docs/rules/smith.md) |
| TC4 | Thú cưng: dòng mặc định mỗi loài cố định hay bốc ngẫu nhiên (Slime 3% sinh lực + 2% hấp thu trong ảnh 04/12, một Slime open beta 2% + 1%) | Trung | Server để cố định theo ảnh 04/12; Dơi, Chồn 2% / 1% ở cả +0 và +8 | Nhiều ảnh hay tin Chợ trời (`s2c/1192`) của Slime | `world.toml` thú cưng | [items](../../game-server/docs/rules/items.md#thú-cưng) |
| TC5 | ~~Thú cưng nâng cấp được ở Thợ Rèn không~~ | — | Xong 04/12: thú lên +N bằng Khai Linh (Khai Linh Đan, +1 mỗi lần, tối đa +8), không qua Nâng cấp (người dùng cho biết, ảnh thú +8) | — | `smith` (spirit.rs) | [smith](../../game-server/docs/rules/smith.md#linh-thú) |
| TC6 | Thú 627–630 (Linh Điểu… Thần Long), Huyết Châu 399–401: chỉ số, có mặc được | Trung | `graphic` −1, chưa thấy ở đâu | Đập Trứng Linh Điểu… (Bot TS) xem ra thú gì; quét Chợ trời | `world.toml` | [item-catalog](../../game-server/docs/rules/item-catalog.md#câu-hỏi-còn-mở) |
| TC7 | Hào quang: món nào được tính (giày, dây chuyền, thú, cánh), món hỏng có tính | Cao | Mẫu sống duy nhất: hào quang 1 với vũ khí +12 | Bot TS đọc `ap` của người khác trong `s2c/1263`/`1167`, đối chiếu đồ họ mặc (`s2c/1166`); hoặc nick có 4 món +8 thử cởi/làm hỏng một món | `items::aura` (`AURA_PLUS`) | [items](../../game-server/docs/rules/items.md#hào-quang) |
| TC8 | `s2c/1212`: nghĩa `cờ` (luôn 1 khi có thú) và `w` (kiểu 1, khối hai kiểu 2, ghép vào `sqlp.x`); đuôi mỗi mục `s2c/1263` | Trung | `sqiw` không đọc `cờ`; chưa thấy `w` ≠ −1 | Bắt gói lâu ở khu đông người; Frida đọc `sqlp.x` khi `w` đổi | `packets/players.rs`, vẽ người khác | [09-players-chat](events/09-players-chat.md#s2c-1212), [character-sprites](character-sprites.md#thú-cưng-trên-bản-đồ) |
| TC9 | Gói trả lời sau `c2s/7` (Ẩn Nón) | Trung | Chưa bắt (`com.f.sqa.z()` 0x24c71e0 đã đọc 03/12: hộp "Vui lòng chờ...") | Bắt gói lúc bấm ô Ẩn Nón | server HideHat (`c2s/25` của project) | [items](../../game-server/docs/rules/items.md#ẩn-nón) |
| TC10 | Thú cưng trong trận (chỗ đứng 48/96, bay 75/108, thứ tự vẽ) | Thấp | Giả lập ✅, chưa đối chiếu máy | Video một trận của nhân vật có thú, có và không có cánh | `Core/Battle/Presentation/BattlePet.cs` | [08](checklist/08-end-drops-npc-pet.md#cần-quay-video--điện-thoại) |

## Rơi đồ, quái, boss

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| RQ1 | Tấn công, P.Thủ của 13 loại quái Luyện Ngục 1–4; P.Thủ 8 loại quái M3 và Vệ Xích; P.Thủ Khỉ Đầu Đàn, Báo Xanh, Nguyễn Bá Dực (M9) | Cao | Đang ước theo cấp (`MEASURED_EXTRA`); mẫu M3 có đồ hỏng | Bot TS đánh với nick mặc đồ còn độ bền (Luyện Ngục cần nhẫn Luyện Ngục, cấp ≥ 30) | `world.toml`, `tools/world-from-data.py` | [mob-paths](mob-paths.md#còn-cần-bot-ghi-02122026) |
| RQ2 | Luật vào Luyện Ngục: nhẫn mất bao nhiêu độ bền, giờ mở, thua bị gì; EXP, đồ rơi ở đó | Cao | Server kiểm nhẫn từ 04/12 ([luyen-nguc](../../game-server/docs/rules/luyen-nguc.md): chặn trận, 1 độ bền/trận, EXP x2 là project đặt) | Bot TS bắt gói lúc vào xoáy M15 và lúc đánh | server `movement`, `drops` | [mob-paths](mob-paths.md#còn-cần-bot-ghi-02122026), [19-luyen-nguc](events/19-luyen-nguc.md#luyện-ngục-2-3-4) |
| RQ3 | M22, M23 (Luyện Ngục 5, 6): có quái theo giờ không | Trung | Ba lần vào đều trống (MP1 05:03, HB1, MT1 18:30). Cổng ra 21, 22 và biển Trở Về đã xong ở MT1 (03/12): cổng ra trả "Không thể chuyển khu vực", Trở Về mở Bản đồ thế giới ([map-travel](map-travel.md#bản-làm-lại-so-với-game-gốc), remake đã làm) | Bot TS vào lúc khác giờ, đi qua cổng | `world.toml` | [mob-paths](mob-paths.md#còn-cần-bot-ghi-02122026) |
| RQ4 | Boss bản đồ: thời gian ra lại sau khi bị hạ (server để 60 s), luật chọn ô, thêm ô | Cao | ~13 s đo là lúc đổi chỗ, chưa phải sau khi chết | Bot TS đứng trong map, hạ boss rồi đếm tới `s2c/1177` field 0 | `boss/map.rs`, `data/maps.json` | [mob-paths](mob-paths.md#còn-cần-bot-ghi-02122026), [boss](../../game-server/docs/rules/boss.md#boss-bản-đồ) |
| RQ5 | Máu boss bản đồ chung giữa nhiều người, riêng từng khu hay chung cả map; hai boss cùng lúc | Cao | Chỉ biết máu giữ giữa các trận | Hai bot cùng đánh một boss ở hai khu; Frida/điện thoại xem `sqjl.g` | `boss/map.rs` | [boss](../../game-server/docs/rules/boss.md#boss-bản-đồ) |
| RQ6 | Hạ boss ở cấp gần mình được gì (EXP, Xu, đồ) | Cao | Lần đo boss thấp hơn 68 cấp nên 0 | Bot TS hạ boss chênh ≤ 20 cấp | `battle/rewards` | [06-map-mobs](events/06-map-mobs.md) |
| RQ7 | Bạch Hổ: chỉ số trận của boss cấp 155, chỗ sát thương mỗi trận trong `s2c/21`, mức sát thương Bình Huyết Linh | Cao | 1.480 byte `s2c/21` chưa đọc; 5,4 triệu máu là ước | Bắt gói 21:00–21:59 trong hang (cấp ≥ 30) | `boss`, `world.toml` `[[world_boss]]` | [17-bach-ho](events/17-bach-ho.md#chưa-rõ-cần-đo-thật), [roadmap](../remake/roadmap.md) |
| RQ8 | Bạch Hổ: trạng thái 0/1 và các số của `s2c/1252`, câu `s2c/45` khi tẩu thoát, trường hai `s2c/43` | Trung | Chỉ có `s2c/1252` ngoài giờ | Như RQ7, và một tối boss không bị hạ | `boss`, bảng công trạng | [17-bach-ho](events/17-bach-ho.md#chưa-rõ-cần-đo-thật) |
| RQ9 | Thoát, mất kết nối giữa trận boss | Trung | [Chưa rõ] | Bot TS ngắt kết nối giữa trận Bạch Hổ, vào lại | `boss` luật | [boss](../../game-server/docs/rules/boss.md#luật) |
| RQ10 | Boss lang thang: nhịp nhắc, chỗ đứng gốc | Trung | [Đoán] | Bot TS ghi `s2c/45` cả ngày | `boss` lang thang (`ROAM_REMIND_MS`) | [boss](../../game-server/docs/rules/boss.md#boss-lang-thang) |
| RQ11 | Bảng rơi cấp 121–150 | Cao | [Đoán: theo bước] | Bot TS đánh quái ≥ 121 (nick cấp ≥ 101), ghi nhặt | `world.toml` bảng rơi | [drops](../../game-server/docs/rules/drops.md#bảng-đồ-rơi) |
| RQ12 | Tỉ lệ rơi theo từng loại quái, chênh cấp có giảm tỉ lệ | Cao | Mỗi loại mới 7–40 trận thắng | Thêm trận bot ở nhiều loại quái | `world.toml` | [13-drops-items](events/13-drops-items.md#chưa-rõ) |
| RQ13 | Phẩm chất Thường có đúng `field4` 0, hệ 4 là Thủy | Trung | Chưa có trang bị Thường | Bắt bản ghi một món Thường (rơi, cửa hàng) | `items` phẩm chất | [13-drops-items](events/13-drops-items.md#chưa-rõ) |
| RQ14 | Nhặt khi túi đầy, cộng vào ô cùng món (kể cả khác khoá), nhặt trong trận | Trung | Chưa thử | Bot TS túi đầy rồi nhặt (`c2s/1188`) | `ground` nhặt | [13-drops-items](events/13-drops-items.md#todo) |
| RQ15 | Quái có "chết" phía server sau khi thắng (thách đấu lại cùng `mobId`) | Cao | 3 lần thách liền được nhận nhưng chưa thử sau khi thắng | Bot TS thắng rồi thách lại cùng `mobId` ngay | `mobs` hồi sinh | [07-auto-battle](events/07-auto-battle.md) |

## NPC, nhiệm vụ, cửa hàng, dùng vật phẩm

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| NV1 | Nhiệm vụ 51–58 thật (đang đoán/bịa trong `FILL`) và từ 62 trở đi | Cao | Chưa có nick đi qua | Bot TS ghi `s2c/1179`… với nick đang ở các nhiệm vụ đó (cấp ~115 trở lên) | `data/quests.json`, `tools/world-from-data.py` | [mob-paths](mob-paths.md#còn-cần-bot-ghi-02122026), [quests](../../game-server/docs/rules/quests.md#dữ-liệu) |
| NV2 | Bước 1 "Đạt cấp độ N" của 23 nhiệm vụ; cấp, hệ NPC tỷ thí Nguyệt Đàm | Cao | Chưa thấy | Bot TS lúc nhận từng nhiệm vụ | `data/quests.json` | [quests](../../game-server/docs/rules/quests.md#dữ-liệu) |
| NV3 | Nhiệm vụ tân thủ: server trả gì sau mỗi `c2s/1194`; thưởng bản 1.2.0 | Trung | Chưa bắt gói nhiệm vụ 1 | Điện thoại: tạo nhân vật mới, bắt gói tân thủ | server `quests` tân thủ | [quests](../../game-server/docs/rules/quests.md#nhiệm-vụ-tân-thủ) |
| NV4 | HP có hồi đầy trước trận không (luật hồi máu) | Cao | Có trận vào với HP như trên bản đồ | Bot TS ghi HP bản đồ (`s2c/1253`/`s2c/10`) và HP đầu trận nhiều lần | server `battle` bắt đầu trận | [10-quests](events/10-quests.md#kết-quả-q3q6-hp-lên-cấp-tiến-độ-các-lỗi-đã-gặp) |
| NV5 | Nhiệm vụ ngày: lượt thứ 4, giờ sang ngày, nhiệm vụ giữ qua ngày, mã Tiêu diệt Boss và Nâng cấp trang bị, thưởng theo loại | Trung | Chưa đo | Bot TS qua 0 giờ với nhiệm vụ đang giữ | `game-server/crates/core/src/daily/` | [14-npc](events/14-npc.md#nhiệm-vụ-hàng-ngày) |
| NV6 | Điểm năng động: đổi Xu khi đủ 100 điểm | Trung | Tốn Xu khóa, chưa đo | Bot TS khi đủ 100 điểm | server điểm năng động | [14-npc](events/14-npc.md#điểm-năng-động) |
| NV7 | Nút "OK" của 15 NPC có gói trả không; mã menu 9999 từ đâu | Trung | MT1 (03/12): OK của hộp thoại nhiệm vụ Hương Lão Trần Bá (`s2c/34`) không gửi gói nào ([map-travel](map-travel.md#các-cách-đổi-map-và-gói-của-từng-cách)); còn OK của menu 15 NPC và mã 9999 | Bắt gói lúc bấm OK | `npc_menu` | [npc-menu](../../game-server/docs/rules/npc-menu.md#client) |
| NV8 | Cửa hàng: thiếu Xu khóa/Lượng, mua nhiều món trang bị một lần, túi đầy; dòng Vũ khí và Cửa hàng [Lượng] của Lái Buôn | Trung | Câu với Xu khóa, Lượng là đoán | Bot TS mua khi thiếu tiền / túi đầy | `shops` | [15-shops](events/15-shops.md#chưa-đo), [shops](../../game-server/docs/rules/shops.md#cửa-hàng-của-game-gốc) |
| NV9 | Đồ cửa hàng: chỉ số chính bốc trong khoảng và một chỉ số phụ ngẫu nhiên (server lấy giữa khoảng); giá [Xu] và trang bị cấp khác 51 bản beta | Cao | Giá alpha chưa đo lại | Bot TS mua vài món giống nhau, đọc bản ghi; quét `s2c` cửa hàng | `shops`, `tools/shops-from-docs.py` | [shops](../../game-server/docs/rules/shops.md#cửa-hàng-của-game-gốc) |
| NV10 | Bảng quà: Trứng Thần Ưng đủ, Trứng Phượng Hoàng, Thần Long, Rương nguyên liệu hiếm, Bảo Rương (món nào, phẩm chất), Rương Đá Nâng Cấp, Bình Huyết Linh (Đầy) (một hay nhiều phần quà mỗi lần); câu khi thiếu cấp mở bảo rương; câu "thành công" của món phí 0 | Cao | Server đã mở được cả 11 món; bảng trứng, Bình Huyết Linh, Rương nguyên liệu hiếm suy luận 04/12 (người dùng nhờ), chưa đo bảng thật; độ ưu tiên đo hạ xuống | Bot TS đập/mở khi có món | `open` | [open](../../game-server/docs/rules/open.md#project-đặt) |
| NV11 | Túi vải: dùng một cấp hai lần hay vượt cấp, câu báo; túi gốc 42 hay 48 ô, cấp 3–5 lấy ở đâu | Trung | Project đặt | Bot TS dùng Túi vải ở nick mới | `items` túi vải | [items](../../game-server/docs/rules/items.md#túi-vải) |
| NV12 | Kết quả "Sử dụng" món loại 10, 21, 22, 24; Thẻ tuần, Thẻ tháng; Bùa Tự Động | Trung | Chưa đo | Bot TS gửi `c2s/84` với từng loại có trong túi | server dùng vật phẩm | [inventory](inventory.md#còn-mở), [item-catalog](../../game-server/docs/rules/item-catalog.md#câu-hỏi-còn-mở) |
| NV13 | Danh hiệu có cộng chỉ số không, cách lấy 427–430; Lệnh bài Lôi Đài từ đâu | Trung | Chưa thấy | Điện thoại: mặc danh hiệu, chụp Bản thân trước/sau | `items` danh hiệu | [item-catalog](../../game-server/docs/rules/item-catalog.md#câu-hỏi-còn-mở) |
| NV15 | Tìm đường qua cổng: gói `s2c/1274` (đồ thị `sqf`, 5 mảng int) và một `s2c/39` có phần thêm (`Z` bật, `sqpo.h` danh sách bản đồ) | Trung | MT1 (03/12) đã bắt và giải `s2c/1274`: `u16 n; n × {i32 map đi; i32 mã cổng; i32 map đến}` (54 cạnh), `u16 m; m × {i32 map; i32 cấp}` (29 map) ([map-travel](map-travel.md#gói-s2c1274-đồ-thị-cổng-và-cấp-của-từng-map)); còn `s2c/39` có phần thêm; remake chỉ đi trong một bản đồ, bước ở bản đồ khác báo "Không tìm được đường tới đích" | Bắt gói lúc vào game và lúc nhận một bước nhiệm vụ ở bản đồ khác | server gói mới, `QuestPath` đi qua cổng | [quest-pathfind](quest-pathfind.md#còn-mở) 2 |
| NV16 | Đường game gốc tự đi tới NPC (chạy, nhảy, leo thang ở đâu), có bỏ đường khi vào trận, cờ `sqcf.h` lúc tự đi | Thấp | Thuật toán `sql`/`sqy` chưa đọc, remake tự thử thao tác nên đường có thể khác; đích và điều kiện tới nơi đã theo binary | Video 2–3 lần tự tìm đường ở M1 (nhân vật ở xa NPC, có bục và thang), cùng chỗ xuất phát chạy lại trên remake để so | `Core/Map/PathPlanner.cs` | [quest-pathfind](quest-pathfind.md#còn-mở) 1, 5, 6 |

## Giao diện HUD và cửa sổ

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| GD1 | Hộp đối đầu (VS): dịch dọc chữ, nền tối sau hộp, khung nhân vật / dòng 18+ / thẻ mục tiêu có còn, màn giữa bản đồ và bàn cờ (cập nhật từ tick sau: đã chốt tĩnh 03/12) | Thấp | Cần ảnh từng khung | Video 60 khung/giây lúc chém quái | Hộp VS (`Runtime/UI/Screens/World`) | [02](checklist/02-transition-hud.md#cần-quay-video--điện-thoại) |
| GD2 | Khung chân dung thứ hai khi chọn người chơi khác | Thấp | x, thanh, thứ tự vẽ chỉ một bên REA | Ảnh khi chạm một người chơi khác | HUD | [02](checklist/02-transition-hud.md#cần-quay-video--điện-thoại), [verify](checklist/verify-01-02-03-05.md) |
| GD3 | Joystick kéo hết cỡ (núm 52,5), vùng chết, ô chéo ở chế độ 4 nút | Thấp | `sqcu.touchDragged` chưa đọc | Video chạm | `Controls` joystick | [02](checklist/02-transition-hud.md#cần-quay-video--điện-thoại) |
| GD4 | HUD trên máy tỉ lệ khác (stage ≈ 984): nút chat, dòng 18+ | Thấp | `getSafeInset*` cần `Gdx.graphics` thật | Ảnh trên máy tỉ lệ khác | HUD | [02](checklist/02-transition-hud.md#cần-quay-video--điện-thoại) |
| GD5 | Chấm đỏ thư và Phúc lợi | Thấp | Chỗ vẽ `badge` chưa thấy | Ảnh khi có thư mới, có quà Phúc lợi | HUD góc phải | [02](checklist/02-transition-hud.md#cần-quay-video--điện-thoại) |
| GD6 | Line height phông FreeType lúc chạy (bóng chat, tên map, chữ libGDX lật y) | Thấp | `(int)(lineHeight·1,2)` hay `(int)lineHeight` phụ thuộc lớp phông (`com.a.sqd.b6` 0x6c84fc: `com.a.sqa` MSDF → ·1,2); nền thẻ mục tiêu (chelthmsd14 → 17) đã chốt tĩnh 03/12 | Frida đọc `com.a.sqd.b()` của regular16, chelthm18 | `HudColorSpec`, các nhãn | [verify](checklist/verify-01-02-03-05.md#còn-mở), [verify2](checklist/verify2-01-02-03-05.md#còn-mở) |
| GD7 | Nguồn của nút Nạp (`IapController.gI().a()`, `!sqo.d()`) | Trung | Cờ `HudState.TopUpButton` chưa có nguồn | Frida đọc hai giá trị trên máy | HUD nút Nạp | [verify4](checklist/verify4-01-02-03-05.md#còn-mở) |
| GD8 | Danh sách "Không thể đổi khu" (gói cấu hình máy chủ) | Trung | Chưa có nguồn trong remake | Bắt gói lúc vào game, tìm danh sách | HUD đổi khu | [verify3](checklist/verify3-01-02-03-05.md#còn-mở) |
| GD9 | Hết trận: hộp "Thưởng"/"Điểm Phạt", màn chuyển, câu `s2c/1256`; lên cấp sau trận | Trung | Bộ đọc `s2c/1256` của 1.1.2 chưa tìm | Video và bắt gói một trận thắng, một trận thua, một trận lên cấp | `Core/Battle/Rules/BattleResult.cs` | [08](checklist/08-end-drops-npc-pet.md#cần-quay-video--điện-thoại), [07](checklist/07-spawn-move-mapchange.md#cần-quay-video--điện-thoại) |
| GD10 | Hòm đồ rơi: nảy 10 đơn vị, chạm đất, trôi ngang; hộp Nhặt, chữ báo; nháy giây cuối | Thấp | Giả lập ✅, chưa đối chiếu máy | Video trận thắng có đồ rơi, để một hòm hết hạn | `Core/Map/GroundDrop.cs` | [08](checklist/08-end-drops-npc-pet.md#cần-quay-video--điện-thoại) |
| GD11 | NPC: dấu hỏi nháy 20/20 tick, ảnh chọn; chạm thân NPC và ảnh "i" | Thấp | Chưa có video | Video NPC giao nhiệm vụ đang theo | `MapEntities` NPC | [08](checklist/08-end-drops-npc-pet.md#cần-quay-video--điện-thoại) |
| GD12 | Tab Kỹ năng khi đã chọn ô (đã học, chưa học, tối đa): màu, khoảng dòng, ngắt dòng, nút; bốn góc nhảy; sau khi nâng cấp | Thấp | Ảnh hiện có không chọn ô | Ảnh và video tab Kỹ năng | `SelfWindow.SkillTreeView` | [09](checklist/09-skill-tab-layout.md#cần-quay-videođiện-thoại) |
| GD13 | Cao nhãn "Vui lòng chờ..." (chelthm18) | Thấp | `Label.getPrefHeight` chưa giải. Video MT1 (03/12): hộp trắng 619 × 234 điểm ảnh, chữ V cao 31 điểm ảnh kể cả viền trên ảnh 2400 × 1080 ([map-travel](map-travel.md#hộp-chờ-và-nút-vào-video-mt1)): chỉ để đối chiếu | Frida đọc `getPrefHeight` hoặc ảnh hộp chờ | Hộp chờ | [09](checklist/09-skill-tab-layout.md#còn-mở-sau-bước-4), [verify-07-08-09](checklist/verify-07-08-09.md#còn-mở) |
| GD14 | Cánh trên bản đồ (đứng → nhảy → đứng, chạy, chém, bay), trong trận, hộp VS, Bản thân (bóng, hướng) | Thấp | Chưa có video đeo cánh | Video nhân vật đeo cánh (cấp ≥ 101) | `WornLook.cs`, vẽ cánh | [06](checklist/06-gear-visuals.md#cần-quay-videođiện-thoại) |
| GD15 | Bật/tắt "Hiệu ứng vũ khí người khác" khi có vũ khí +5 trở lên gần; đồ +13…+16 (nhịp quầng, sao) | Thấp | Máy chỉ có đồ +6 | Video ở khu đông, hoặc nick có đồ +13 trở lên | Vẽ vũ khí phát sáng | [06](checklist/06-gear-visuals.md#cần-quay-videođiện-thoại) |
| GD16 | Thư trên 6 quà, thư đã nhận; chữ chờ khi Sửa chữa; thứ tự nút Vứt bỏ; tab Bán Chợ trời, hộp Rao bán | Thấp | Chưa chụp | Ảnh từng cửa sổ | Hòm thư, Bản thân, Chợ trời | [06](checklist/06-gear-visuals.md#cần-quay-videođiện-thoại) |
| GD17 | Toast / chữ nổi sau khi mặc đồ (`s2c/1186`, `s2c/10` kiểu 4) | Thấp | Bộ xử lý chưa đọc | Video mặc một món | `HudWindows` | [inventory](inventory.md#so-sánh-với-đồ-đang-mặc-không-có) |
| GD18 | Bóng chat trên bản đồ (mình, người khác) và trong trận: ảnh, chỗ, thời gian, dọc chữ ([verify2](checklist/verify2-07-08-09.md#còn-mở-chỉ-một-bên) B11) | Thấp | Công thức ✅ chỉ một bên | Video gõ chat | Bóng chat | [08](checklist/08-end-drops-npc-pet.md#cần-quay-video--điện-thoại) |
| GD19 | Mũi tên nhiệm vụ (`com.mh.sqmk`, `pointer_arrow`): NPC ngoài màn (elip quanh nhân vật, góc), trong màn (trên đầu NPC chỉ xuống), lúc NPC đang được chọn; thứ tự vẽ so với bóng chat, số nổi, biển `sqfu` | Thấp | Làm theo binary tĩnh, chưa có ảnh máy; `sqfr.a`, `sqkv.d()`, `sqno.c/d` chưa đọc lúc chạy | Video đi từ xa về phía NPC nhiệm vụ rồi chạm NPC; Frida đọc ba giá trị trên | `Core/Quest/QuestArrow.cs`, `MapView.QuestArrow.cs` | [quest-pathfind](quest-pathfind.md#mũi-tên-nhiệm-vụ-commhsqmk) |
| GD20 | Đăng xuất rồi vào lại (chưa thoát app): hộp chào và các giới thiệu tân thủ có hiện lại, bàn tay chỉ Cẩm nang có hiện lại khi đã mở Cẩm nang trước đó | Thấp | Binary: đăng xuất gọi `com.f.sqa.v()` → `sqa.reset()` (xoá `u, v, w, x`), remake làm theo; chưa thấy trên máy | Điện thoại: nhân vật mới, mở Cẩm nang, đăng xuất, vào lại, chụp ảnh | `NewbieGuide`, `GuideWindow` | [newbie-guide](newbie-guide.md) |
| GD21 | Toast trùng lời: hệ số nảy khi đếm thêm (`sqt.a(F)` đặt `squ.c = max(c, 0,12)`; `squ.draw` 0x32f9598 phóng nền theo `c / 0,12` nhân một số đọc từ `[sp, 0x40]`), tốc độ giảm `c` | Thấp | Số nhân đi qua ô nhớ stack, chưa lần ra nguồn | Frida đọc `squ.c` và cỡ nền khi gửi hai lần cùng một lời; hoặc giả lập `squ.draw` với `c` = 0,12 | `UiToast.Repeat` (remake chưa nảy) | [hud-windows](hud-windows.md#toast-trùng-lời) |
| GD22 | Tự động: server trả gì cho `c2s/1276 [1]…` (bắt đầu) khi hết giờ, khi chưa đủ cấp, khi đủ (mã `b`, lời báo, `sqg.a`); có tự gửi `s2c/1276` khi giờ về 0 hay qua 0:00 không; Bùa Tự Động cộng vào `sqg.b` thế nào; nghĩa `sqg.f` (bắt được 127) | Trung | Client chỉ làm theo gói (`sqb.a(sqe)` 0x19bb104); mới có một gói lúc mở cửa sổ khi còn 0 giờ | Bot TS (nick có Bùa Tự Động hoặc giờ miễn phí) gửi `c2s/1276 [1][i16 n][i32…][u8 cờ]`, chờ hết giờ, ghi mọi `s2c/1276` | Server Rust `c2s/1276` (chưa có), `AutoWindow` | [auto-fight-original](auto-fight-original.md#server-trả-s2c1276) |
| GD23 | Tự động: ảnh thanh HUD `com.g.b.sqj` (đang chạy, tạm dừng, trong trận "Tự động") và hàng hai nút của cửa sổ lúc đang chạy; rộng thật của thanh theo phông chelthmbd14 | Thấp | Đã giả lập bounds, ảnh, màu; thiếu bảng glyph chelthmbd14 và ảnh máy | Ảnh điện thoại lúc tự động chạy, lúc chạm màn cho tạm dừng | Thanh tự động (chưa có trong remake) | [auto-fight-original](auto-fight-original.md#thanh-hud-comgbsqj) |
| GD24 | Ngôi sao "x2" dưới khung nhân vật: vị trí, cỡ, chữ giờ, màu chữ trên ảnh máy | Trung | Quét mọi ảnh và video điện thoại trong `captures/` (03/12): không khung nào có sao; màu chữ chỉ thu hẹp được bằng REA (bốn hàm đổi màu `sqey.p` đều trả WHITE trong trace tuyến tính) | Ảnh điện thoại nick đang có x2 (Hhhhhh tới khoảng 12:57 ngày 06/12) ở bản đồ, rồi `mock.sh` `hud02-x2` cùng giờ còn lại và `compare.py` | `HudEffects`, `HudEffectSpec` | [hud-windows](hud-windows.md#ngôi-sao-x2-exp) |
| UA1 | Đặc quyền: byte cuối `s2c/1209` trên máy chủ thật (nút HUD mở Đặc quyền hay Bảo Điển), nội dung thật của `RECHARGE_MONTHLY` (tên, hạn, mốc, quà, trạng thái) | Trung | Cờ `aa.sqa` và dữ liệu chỉ đến từ server; remake chưa có gói `c2s/1236`/`1239` với khoá này | Bot TS gửi `c2s/1236` và `c2s/1239` khoá `RECHARGE_MONTHLY`, ghi `s2c/1209` lúc vào game | `HudState.Privilege`, `PrivilegeWindow` | [hud-windows](hud-windows.md#đặc-quyền-comgesqfn) |
| UA2 | Đặc quyền: nhãn kết quả dưới cùng (`sqs.a(String, Z)`), dáng nút "Nhận tất cả" khi tắt, nền chọn `sqbv.a`, dọc chữ trên thanh tiến độ | Thấp | Chưa có ảnh máy của cửa sổ này | Ảnh điện thoại khi có mốc chờ nhận và sau khi nhận, hoặc Frida đọc vị trí nhãn | `PrivilegeWindow`, `HudPrivilegeSpec` | [hud-windows](hud-windows.md#đặc-quyền-comgesqfn) |

## Người chơi khác, online, chat

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| NC1 | Trận PvP: hộp VS, cài đặt đối thủ, thú/cánh/hào quang/vũ khí phát sáng trong trận | Trung | Chưa có trận PvP nào | Video tỷ thí với một người chơi có đủ đồ | Trận PvP (chưa có) | [04](checklist/04-fighters-skills.md#cần-quay-videođiện-thoại), [06](checklist/06-gear-visuals.md#danh-sách--và-cách-chốt) |
| NC2 | Chat khu: khoảng cách tối thiểu ("Bạn chat quá nhanh"), độ dài tối đa | Trung | Chưa đo | Bot TS gửi `c2s/1174` liên tục, chuỗi dài | `game-server/crates/core/src/chat/` | [09-players-chat](events/09-players-chat.md#c2s1174-và-s2c1174-nói-trong-khu-ch1) |
| NC3 | Chặn và báo cáo: số lệnh chặn/bỏ chặn của `c2s/1284`, trả lời `c2s/1285` | Trung | Chưa đo | Bắt gói khi chặn, bỏ chặn, báo cáo một người | server chặn/báo cáo (chưa có) | [09-players-chat](events/09-players-chat.md#chặn-chat-và-báo-cáo-1284-1285) |
| NC4 | Toạ độ ngoài map hay giữa khối đá có bị server từ chối | Trung | Server gốc không kiểm quãng đường; ngoài map chưa thử | Bot TS gửi `c2s/1169` ngoài lưới | server `movement` | [09-players-chat](events/09-players-chat.md) |
| NC5 | Mỗi map bao nhiêu khu (mới đo M1, M2); đổi vào khu đầy; ngưỡng chữ đỏ dân số | Trung | Chưa đo map khác | Bot TS gửi `c2s/1172` ở từng map | `zones` | [zones](../../game-server/docs/rules/zones.md), [08-server-map-zone](events/08-server-map-zone.md#c2s1172--s2c1172) |
| NC6 | Làm mượt vị trí người khác (`PetSmoothing`) | Thấp | Chưa đối chiếu | Video người khác chạy cạnh mình | Vẽ người khác | [verify4](checklist/verify4-01-02-03-05.md#còn-mở) |
| NC7 | `i32` cuối `s2c/46` (tổng nạp, VIP?) | Thấp | Nick chưa nạp luôn 0 | Bot TS với nick đã nạp | ví, VIP | [04-push](events/04-push.md#s2c46) |

## Luật chỉ ở server

Các dòng **[Đoán]**, **[Chưa rõ]**, "project đặt, game gốc chưa đo" trong `game-server/docs/rules/`. Server đã có luật riêng; đo được thì
đổi theo game gốc.

| # | Cần đo | Ưu tiên | Vì sao chưa chứng minh được | Cách đo | Dùng ở đâu | Nguồn |
|---|---|---|---|---|---|---|
| SV1 | Thư hết hạn: cờ trên dây, câu khi nhận; nhận/xoá thư lúc đang trong trận | Trung | [Đoán chữ], [Chưa rõ] | Bot TS với thư hết hạn; mở thư giữa trận | `mail` | [mail](../../game-server/docs/rules/mail.md) |
| SV2 | Gửi thư: byte đầu `s2c/1280` khác 0 (sai tên, thiếu Xu, món khoá) | Trung | Chưa thấy lỗi nào | Bot TS gửi thư sai tên, thiếu Xu | `mail` gửi thư | [18-players-checkin](events/18-players-checkin.md) |
| SV3 | Chợ trời: mua món của chính mình, thu hồi khi túi đầy, thư hết hạn; nghĩa `c2s/1193`–`1195` | Trung | [Đoán] | Bot TS đăng bán rồi thử | `market` | [market](../../game-server/docs/rules/market.md) |
| SV4 | Bạn bè: số bạn tối đa, gói và câu khi xoá bạn (`c2s/1198`) | Trung | Project đặt | Bot TS | `friends` | [friends](../../game-server/docs/rules/friends.md) |
| SV5 | Phúc lợi: câu "đã nhận" / "chưa đủ điều kiện", trọng số quà ngày, gói và câu server gửi lúc điểm danh đủ 7/14/21/28 ngày (mốc tháng tự nhận theo code client, server remake đã làm 03/12 với câu tự đặt "Điểm danh đủ N ngày: nhận …"), cờ chấm đỏ | Trung | [Đoán] | Bot TS bấm Nhận ở mốc đã nhận / chưa đủ; bắt gói lúc điểm danh ngày thứ 7 của tháng | `welfare` | [welfare](../../game-server/docs/rules/welfare.md#điểm-danh-tháng-sự-kiện-64-của-game-gốc) |
| SV6 | Quà nạp: nghĩa `RECHARGE_TOTAL`, tab nào khoá | Thấp | [Chưa rõ] | Điện thoại chụp các tab Phúc lợi | `welfare` | [18-players-checkin](events/18-players-checkin.md#quà-nạp-quà-tiêu-quà-nạp-đầu-wt1) |
| SV7 | Xếp hạng: "Đạt lúc" của Cường hoá, tổng 0 có tên không, bao lâu làm mới, xem trong trận | Trung | [Chưa rõ], [Đoán] | Bot TS đọc `s2c/1254` trước/sau khi đổi đồ | `handlers/ranking.rs` | [ranking](../../game-server/docs/rules/ranking.md) |
| SV8 | Mã quà tặng: đếm "quá nhanh" theo lần đăng nhập hay mã đã dùng làm về 0; có phân biệt hoa thường | Trung | Client luôn gửi chữ hoa | Bot TS gửi mã chữ thường, đếm sai liền | `giftcode` | [14-npc](events/14-npc.md#mã-quà-tặng) |
| SV9 | Captcha: bấm sai, hết lần thử, không giải lâu, luật chọn nick | Trung | Chưa đo | Bot TS nick cấp ≥ 100 trả `c2s/1283` sai | server captcha (chưa có) | [02-login](events/02-login.md#captcha) |
| SV10 | Khu: đổi vào khu đầy | Trung | Chưa đo | Bot TS đổi vào khu 20/20 | `zones` | [zones](../../game-server/docs/rules/zones.md#chưa-có) |
| SV11 | Đổi Lượng ở Hương Lão khi thiếu Lượng | Thấp | [Đoán] | Bot TS với nick 0 Lượng | `shops` `[luong_exchange]` | [shops](../../game-server/docs/rules/shops.md) |
| SV12 | Câu "Bạn vừa nhận được N <món>" khi rơi món nhiều cái | Thấp | Project đặt | Bot TS nhặt một chồng | `ground` | [drops](../../game-server/docs/rules/drops.md) |
| SV13 | Nhận món vào chồng sẵn có khác cờ khoá (thư, nhặt) | Trung | [Chưa rõ] | Bot TS nhận thư có món trùng loại khác khoá | `inventory` | [14-npc](events/14-npc.md) |
| SV14 | Mặc món hỏng / sửa xong: chỉ số đổi trước `s2c/10` kế tiếp không | Trung | Chưa đo | Bot TS sửa món rồi đọc `s2c/10` | `items` độ bền | [12-skills-items](events/12-skills-items.md#chưa-rõ) |
| SV15 | x2 EXP hết giữa phiên: server gốc có gửi `s2c/84` hay `s2c/9` (danh sách mới) không, hay để ngôi sao đếm âm tới lần vào game sau | Trung | 35 gói `s2c/9` có `"ef7"` trong `captures/` đều còn ≥ 11 giờ, phiên dài nhất 0,37 giờ; remake đã gửi Effects rỗng lúc hết giờ | Bot TS giữ phiên Hhhhhh qua lúc x2 hết (khoảng 12:57 ngày 06/12), ghi mọi gói quanh lúc đó | `handlers/effects.rs` | [items](../../game-server/docs/rules/items.md#hết-giờ-giữa-phiên) |

## Còn REA tĩnh được (không cần chơi)

Các ❓ dưới đây đọc tiếp được bằng r2, giả lập hay jadx, không cần game chạy. Số là số mục còn mở sau các lượt sửa (đếm từ bảng "Còn
mở" và các dòng "chỉ một bên" của lượt xác minh), không phải số dấu ❓ thô.

| File | Còn mở (tĩnh) | Ví dụ |
|---|---:|---|
| [01-map](checklist/01-map.md#rea-tĩnh-0312) | 3 | đi trên dốc (nhánh dốc `sqcf.a`, thay khoảng bám ±20: ❌ chưa sửa), `sqg.a` nâng chữ, phần dọc thẻ sứ quân `sqag.c/d/e` |
| [02-transition-hud](checklist/02-transition-hud.md#rea-tĩnh-0312) | 3 | bề rộng phông khi cắt tên (bảng `sqbi.b3`), danh hiệu `sqcc.V` (`sqpv.a12/aa70/e11`), dòng y của tên (glyph '0' của `sqv.a6`) |
| [03-battle-board](checklist/03-battle-board.md#còn-mở) | 10 | nhánh `sqmb.g == 1` (Bạch Hổ) chưa gỡ (94b; kiểu trận Online đã vào gói mở trận 03/12), `F[1]`/`sqsy.b2` của "Còn N lượt", nơi gọi `sqnc.a44`, N combo (`sqnc.a10`), nút `i-rank` mở gì, âm từng viên `sqfq.a()` |
| [04-fighters-skills](checklist/04-fighters-skills.md#còn-mở) | 12 | hộp 84 × 81 `sqbr.a24`, hộp quái theo động tác, `reset()` trong `sqnc.d`, loại `sqea`, tia sét 2004 `a7`/`a8` |
| [05-skill-select-logic](checklist/05-skill-select-logic.md#rea-tĩnh-0312) | 0 | đã đóng 03/12 (C2, C13, E13, G5, `sqon.f`); phần còn lại cần máy (KN7) |
| [06-gear-visuals](checklist/06-gear-visuals.md#rea-tĩnh-0312) | 1 | #66 chỗ nhân vật ở Bản thân: vị trí bảng `T` sau layout scene2d (11 mục khác chốt 03/12) |
| [07-spawn-move-mapchange](checklist/07-spawn-move-mapchange.md#rea-tĩnh-0312) | 0 | (03/12: #14 ✅, #25 ✅; #16 hộp chờ khi qua cổng đã sửa: [Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng)) |
| [08-end-drops-npc-pet](checklist/08-end-drops-npc-pet.md#rea-tĩnh-0312) | 2 | bộ hiện `s2c/1256` (bảng nhảy `sqpv.c` là nhãn mã phẳng, cần Frida: GD9), ngưỡng khoảng cách trong `sqir.G()` khi chạm NPC đã chọn |
| [09-skill-tab-layout](checklist/09-skill-tab-layout.md#cao-nhãn-chờ) | 1 | (03/12: nơi ghi `sqo.g` = `sqo.a(ZII)` từ `OrientationPolicy.b()`) còn: cây kỹ năng chơi dọc `z` = 0,72 (`sqfb.a18`, setter `OrientationPolicy.a(Z)`) |
| [11-hoa-bang-skills](checklist/11-hoa-bang-skills.md#-còn-lại) | 5 | tick viên đổi thành Kiếm lửa (1001-4), hình tia động tác 2, `HitSpark`, `blood_throw` |
| [12-attack-lunge](checklist/12-attack-lunge.md#-còn-mở) | 4 | `a56` mỗi đoạn hay mỗi đợt, cờ `jr` của kỹ năng kiếm (đã biết người ghi, còn `sqjr` chung hay mỗi bên), hộp quái đổi theo động tác |
| [13-battle-screen-audit](checklist/13-battle-screen-audit.md#chưa-rõ-) | 3 | neo vẽ viên (điểm A/B), `sqsz.d` 3/4/5, lưới hộp Kỹ năng căn ngang |
| [verify-01-02-03-05](checklist/verify-01-02-03-05.md) | 6 | "chỉ một bên": bước hình quái, hình thang người khác, bộ đệm nhảy, nhịp thanh trễ HP, cây kỹ năng của ai (A1), hộp khi hết trận (C14) (khu 03 đóng 03/12) |
| [verify-07-08-09](checklist/verify-07-08-09.md#rea-tĩnh-0312) | 0 | (03/12: 27 dòng đóng theo vòng 2–4 và REA tĩnh; dọc chữ bóng chat B11 sang GD18; nhặt, nâng cấp thuộc lớp mạng) |
| [verify2/3/4](checklist/verify2-01-02-03-05.md#còn-mở) | 4 | chỗ dọc tên map (02-49), `sqaf.c` chạm bản đồ (02-72b), `PetSmoothing` (01-104) (phần 07/08/09: B23, B26 đóng 03/12, B11 sang GD18; 03-122, 03-98 đóng 03/12) |
| [quest-pathfind](quest-pathfind.md#còn-mở) | 3 | thuật toán chọn đường `sql` (A* 6000 nút, `sql.b/c`), `sqy`, `sqv`, `sqt`; hộp đích quái/boss `sqa.a(sqkf, sqlp)` 0x48c0c (`a`, `c`, `d`) và đích loại 4 (bản đồ); nguồn cờ `Z` của `sqpv.a` và `sqn.f()` |
| Luật server, `docs/app` | 2 | [`inventory.md`](inventory.md#còn-mở): lệnh nào trong `sqlf.a37` dẫn tới `sqlf.w()` (màn `com.mh.sqhe` "Mua Ô Trống"), lớp vẽ dòng tiền tab Trang bị (`com.mh.q.sqh` `m-gold`/`m-xu`). Ẩn Nón `z()`, `sqci` hàng hai, đầu khối ngoại hình chốt 03/12 |
| **Tổng** | **36** | **64** | **56** | **156** |

## Đã loại khỏi danh sách

- **Thiết kế, không phải đo:** trang bị Huyền thoại, cường hoá +20 và mọi luật "project đặt" mà game gốc không có (bán cho NPC, Xóa hết
  chỉ xoá thư đã nhận, tốc độ đi 5 ô/giây tạm).
- **Đã giải ở lượt sau:** các ❓ của checklist 03 đã thành ✅/❌ ở bước 3 (bàn rơi vào, biển lượt, "Đang đợi đối thủ!", mũi tên gợi ý,
  kéo chéo, "Tự chơi", sao combo, âm `board_combo`), 08 #4–#6, #24, #25, 07 #11 (chu kỳ nhún 22 tick), 10 G0, 11 H9, 4001-4, 4003-4.
- **Ký hiệu, tiêu đề cột, chú giải** (`Khớp?`, "❓ chưa chứng minh được").
- **Phân tích dữ liệu đã có** (không cần chơi): khi nào quái dùng kỹ năng (F3, đếm nội lực trong `cllt.db`).
- **Không đo được nữa:** vật phẩm sự kiện theo mùa (15, 22–34) chỉ đo khi sự kiện chạy lại; M16, M17 server gốc báo "chưa mở"; đồ trên
  đất khi server gốc tắt.
