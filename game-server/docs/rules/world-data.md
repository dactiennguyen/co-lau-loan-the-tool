# Dữ liệu thế giới: `data/world.toml`

Thay cho phần nội dung `world.toml` của mục **Thế giới: bản đồ, NPC, cổng, di chuyển** trong `README.md`, các khối
TOML ví dụ của mục **Trận đấu**, **Vật phẩm, trang bị, chỉ số, cửa hàng**, **Kỹ năng**, **Nhiệm vụ**, và đoạn **Kiểm
tra lúc khởi động**. Code: `crates/core/src/data/` (`Catalog`). Luật dùng các số này ở các file khác trong thư mục
này.

## Tổng quan

Nội dung thế giới ở **`data/world.toml`**, không ở database và không ở code: điểm xuất hiện của nhân vật mới, bản đồ
(kích thước), NPC (bản đồ, x, y), cổng (chỗ đứng, chỗ đến, cấp tối thiểu), quái, vật phẩm, kỹ năng, nhiệm vụ, công
thức. Server đọc lúc khởi động và kiểm tra hết; sai thì liệt kê mọi chỗ sai và không chạy. Sửa file rồi khởi động lại
server; muốn dùng file khác thì `--data`. Database chỉ lưu nhân vật đang ở bản đồ nào, toạ độ nào.

`x, y` của NPC và cổng là góc trên-trái ô 32 × 32 của nó, như bản ghi `s2c/11` của game gốc (sửa ở trang quản trị cũng
vậy). Server gửi chỗ chân `(x + 16, y + 32)` trong gói Map và đo khoảng cách từ đó
([movement.md](movement.md#không-có-báo-cáo-từ-xa)). Chỗ của nhân vật (`start`, chỗ đến của cổng) là chỗ chân.

Bộ hiện có là **thế giới thật của game gốc**:

- 23 bản đồ (cập nhật tối 02/12): 14 bản đồ thường (M1 Làng Thanh Khê, M2 Trại Vân Sơn, M3 Cổ Phong, M25 Rìa Hồng Giang,
  M4 Hồng Giang, M10 Cửu Phong, M5 Lạc Cốc, M8 Bạch Nham, M13 Phong Nguyên, M11 Tiên Cốc, M12 Tam Khê, M14 Huyền Hồ,
  M6 Tân Trạch, M7 Nguyệt Đàm), M9 Lam Lĩnh, M15 Cổng Luyện Ngục, M18–M23 Luyện Ngục 1–6, M24 Hang Bạch Hổ. Mã bản đồ = số sau "M", kích
  thước theo lưới `s2c/11`.
- NPC đúng mã, đúng chỗ; cổng nối các bản đồ này với cấp tối thiểu của bản đồ đích (cổng 1010 M1 → M3 cấp 130).
- 116 loại quái, boss và quái tỷ thí, chỉ số đo trên các trận đã ghi (`data/mobs.json`, `tools/mobs-from-battles.ts`,
  `MEASURED_EXTRA`); loại chưa gặp trận nào (NPC tỷ thí Nguyệt Đàm…) ước lượng theo cấp. M3 đủ 8 loại và Vệ Xích đo từ trận tối 02/12 (`data/mobs-bot.json`), P.Thủ vẫn ước. Tấm hình (`sprite`) của cả 116 loại: đo từ `s2c/22` (`data/mob-sprites.json`, `tools/sprites-from-battles.ts`), còn lại suy ra hay đoán theo `SPRITE_RULES` của `tools/world-from-data.py` (ghi chú trên từng `[[mob]]`).
- 627 chỗ quái (6 của boss lang thang Chằn Tinh, Hà Bá Tướng, [boss.md](boss.md#boss-lang-thang)), ô sinh theo `s2c/43` của server gốc; 15 boss bản đồ với các ô đã thấy (`spots`).
- Boss thế giới Bạch Hổ Thống Lĩnh ở Hang Bạch Hổ, ô (17, 10), 21:00 mỗi ngày, mở 60 phút ([boss.md](boss.md)). Máu chung
  5,4 triệu là ước lượng từ bảng công trạng phiên 21/11 (game gốc giấu máu thật) [Đoán]; Tấn công ước theo cấp.
- Nhiệm vụ chính 2–62 của game gốc, và chuỗi 63–80 Thiên Môn – Mẫu Sơn của project
  ([quests.md](quests.md#chuỗi-thiên-môn--mẫu-sơn-6380)).
- Viết tay ngoài vùng sinh (05/12), khối "Chuỗi Thiên Môn – Mẫu Sơn" ngay sau dòng hết vùng: NPC 171–178 ở M16, M17, quái
  tỷ thí 304–309, boss Vệ Xích Hóa Ma 310 (chỗ 696 trên đỉnh M17, boss bản đồ máu chung như Vệ Xích 620), cổng thật 102503, 101016, 102616, 102517 (M3 ↔ M16 ↔ M17), nhiệm vụ
  63–80.
  Chạy lại `tools/world-from-data.py` không đụng tới khối này.
- M22, M23 (Luyện Ngục 5, 6): game gốc không có quái (22/11 05:03, 02/12 11:24), cổng ra 21, 22 bị chặn. Bản làm lại từ
  12/12 (chủ game chọn, [luyen-nguc](luyen-nguc.md#tầng-5-6)): quái vẽ mới 331–336 (khối `design/mob-art/wire.py` trong
  "Chuỗi Tuyết Lĩnh"), cổng 100415, 100515 ở M15 và cổng ra 2122, 2223 về M15 (khối viết tay "Bản đồ thế giới…"). M24 có
  cổng 23 ↔ 1006 của M15.
- Bản đồ thế giới (`[world_map]`, viết tay sau vùng sinh): 34 dòng (25 như game gốc; từ 10/12 thêm M26–M29 đóng giữ chỗ, M30 cấp 190, M31 cấp 210; từ 30/12 M32 đóng giữ chỗ, M33 cấp 230, M34 cấp 250), cấp như `s2c/1274`, khoá theo nhiệm vụ cho M3, M4, M6,
  M7, M8, M11–M14 và M16 (nhiệm vụ 67), M17 (nhiệm vụ 74), M30 (nhiệm vụ 81), M33 (nhiệm vụ 97), M34 (nhiệm vụ 105) của bản làm lại; 15 biển mở Bản đồ thế giới (13 biển "Bản
  đồ", gồm biển 1616, 1717 của M16, M17, "Trở Về" và "Sơn Vi" của M15). Luật: [movement.md](movement.md#khoá-bản-đồ).
- Chưa có: NPC lính canh có nhiều chỗ đứng cùng mã thì chỉ giữ chỗ đầu.
- Khác game gốc (sửa tay trong vùng sinh, 05/12, chủ game yêu cầu): M9 Lam Lĩnh (cấp 120) không dùng Cá Sấu 31 và Voi
  Điên 70 như `s2c/43` gốc (HB1 02/12) mà bản riêng mã 302 Cá Sấu cấp 120 và 303 Voi Điên cấp 122, cùng hình, cùng hệ; chỉ
  số = công thức theo cấp của `tools/world-from-data.py` nhân tỉ lệ đo của con gốc. M4, M13 và nhiệm vụ 16, 29 vẫn dùng mã
  10, 219. Chạy lại công cụ thì phải thêm lại phần này (công cụ đã lệch `world.toml` từ trước: đồ có `graphic`, quái M16/M17).
- Khác game gốc (08/12, chủ game chọn): 7 quái thường của M3 Cổ Phong hạ cấp, giữ Máu, Tấn công, P.Thủ như đo: Heo Tinh
  154 → 133, Thỏ Tím 167 → 135, Tê Giác Tinh 185 → 137, Thủy Linh 190 → 139, Tê Giác Yêu Vương 202 → 141, Hỏa Linh Chiến
  Binh 205 → 143, Độc Xà 209 → 146. Game gốc gửi cấp 154–209 cho quái mà nhiệm vụ 60–63, 66 (cấp 131–146) bắt đánh: chênh
  23–72 cấp, người chơi chỉ còn ×0,10 sát thương, quái đánh ×2 (`level_gap`), nhiệm vụ 61 trở đi gần như không thắng nổi.
  Chỉ số của chính các con này vốn ngang quái cấp 140–150. Nay chênh với cấp nhiệm vụ +2 tới +9 như các bản đồ khác; EXP
  mỗi con theo cấp mới; đồ rơi không đổi (một bậc 121–250). Công cụ có sẵn (`REMAKE_LEVEL` của `tools/world-from-data.py`).
- Khác game gốc (06/12, chủ game yêu cầu "map 100 nâng quái lv70 lên 100, làm lại quái và nhiệm vụ"): M7 Nguyệt Đàm không dùng
  Dơi Tím 71 và Quái Điểu 80 mà bản riêng mã 311 Dơi Tím cấp 100 và 312 Quái Điểu cấp 98 (cùng hình, cùng hệ, chỉ số như M9);
  dải quái M7 thành 95–120. Nhiệm vụ 46 "Đường Vào Nguyệt Đàm" (đến M7 rồi diệt 20 Dơi Tím, 15 Quái Điểu) trỏ sang 311, 312;
  phần thưởng giữ (đã theo nhịp 45 → 47). M6, M11, M13 và nhiệm vụ 29, 32, 33 vẫn dùng 220, 228. Chạy lại công cụ thì cũng
  phải thêm lại phần này.
- Khác game gốc (31/12, chủ game: "quái ở phía ngoài yếu quá, phang còn nhanh hơn cả Luyện Ngục"; "Luyện Ngục mất tiền nên
  phải nhanh hơn, ở ngoài không cần nhanh", "cùng thời gian một trận thì Luyện Ngục phải gấp đôi EXP ngoài"): P.Thủ của
  60 quái thường ngoài Luyện Ngục cấp 90 trở lên (có chỗ đứng, không phải boss, quái Sứ quân, Bạch Hổ, Đại Thú Vương; máu
  dưới 100.000) nâng lên sao cho độ trâu `Máu × (defense_k + P.Thủ) / defense_k` bằng **100%** quái Luyện Ngục cùng cấp
  (nội suy theo cấp giữa 19 quái Luyện Ngục, trên cấp 210 kéo dài theo đoạn 200–210), làm tròn 10, không hạ con nào. Máu,
  Tấn công giữ nguyên. Đánh lâu như nhau nên Luyện Ngục (×2 EXP) nhanh gấp khoảng 2 lần ngoài; người chơi hay đánh quái
  ngoài cao hơn mình 10–20 cấp (EXP gốc và thưởng chênh cấp cao hơn) nên thực tế khoảng 1,7–2 lần. Ví dụ Hồng Xà 114:
  53 → 1030, Báo Nâu 132: 70 → 1620, Độc Phong 241: 98 → 4010. Trước đó quái ngoài cấp 110–150 chỉ trâu bằng 41–60%,
  M30/M31/M33 22–45%, vì quái Luyện Ngục 3–6 đã được nâng P.Thủ lên 250–1800 còn quái ngoài vẫn 50–110; battle_log
  production 28–31/12 (cấp 100+): ngoài 4.500–5.300 EXP/phút, Luyện Ngục 5.600–6.200. Cùng ngày đã đặt 80% trước (Luyện
  Ngục chỉ nhanh hơn khoảng 1,4 lần). Chạy lại công cụ thì phải đặt lại (riêng M33, M34: `design/mob-art/wire.py`
  `stats()` tự tính theo 100%). M34 Bích Hải Đảo theo cùng luật ngay từ đầu.
  Production đặt số này qua bản sửa `mobs` trong admin (chưa có quái M33, M34): deploy server có world.toml này thì bấm
  **Về mặc định** cho mục `mobs`, không thì bản sửa che quái M33, M34 và mọi thay đổi quái sau này.

Phần thế giới sinh bằng `python3 tools/world-from-data.py` từ `data/maps.json`, `data/quests.json`, `data/items.json` ở
gốc repo, ghi vào vùng có dòng đánh dấu cuối `world.toml`; phần trên (luật, kỹ năng, vật phẩm bình máu) vẫn sửa tay.
Các khối `[[skill]]` sinh bằng `python3 tools/skills-to-toml.py` từ `data/skills.json` (gói `s2c/30`). Bảng `FIRE`
trong công cụ đổi số kiếm lửa khác game gốc; hiện rỗng: 18/12 chủ game nâng Hỏa Kiếm Thuật 1001 lên 11–13 kiếm ở cấp 20,
28/12 trả về gốc (8–10 từ cấp 9) vì Hỏa được quá nhiều lượt. Đổi bảng đó thì chép cả câu mô tả vào
`games/Assets/Games/Resources/SkillTree.txt`. Test dùng thế
giới mẫu nhỏ `tests/sample-world.toml` (`Catalog::sample()`): bản đồ, NPC, quái, nhiệm vụ do project đặt, luật như
`data/world.toml`, để test không đổi theo dữ liệu thật.

**Số chủ game chỉnh (24/12/2026).** 28 mục luật của `data/world.toml` mang số của bản production cuối (chủ game chỉnh
trên trang quản trị tới 23/12/2026, lấy từ bảng `config_versions` của bản sao lưu), không còn là số đo game gốc: bảng
EXP, chỉ số quái, đồ rơi (thường và Luyện Ngục), `[gear]`, cửa hàng, Pháp sư, Chế tạo, Mở hộp, boss, Phúc lợi, quà lên
cấp, nhiệm vụ ngày, Điểm năng động, Đấu Trường, luật trận, chỉ số nhân vật, hệ, độ khôn quái, thú cưng, thanh vàng, Đổi
Kim, phí lập sứ quân, Lật hình, sự kiện tiêu và sự kiện tuyết. Mỗi mục in bằng "Xuất TOML" (`tuning::toml_of`) nên
chú thích trong mục không còn; dòng chú thích đầu mục ghi nguồn. Cách chuyển từ dạng cũ: Xu khóa gộp vào Xu (quà phát
cả hai thì cộng số; dòng bốc theo trọng số thì cộng trọng số; giá đổi Kim giữ số Xu), tên trường `luong`/`ken` thành
`kim`. Phần `world.toml` thêm sau lần chỉnh cuối trên production được giữ (danh hiệu Đấu Trường 804–815, hộp 825–828 và
837–840, bốn thú cưng mới, quái 49020). Không chép: `donate`, `referral`, `alerts`, `gift_codes` (việc vận hành, không
phải luật game). Các công cụ sinh mục từ số đo (`tools/smith-to-toml.py`…) vì vậy không còn khớp file: chạy lại sẽ ghi
đè số chủ game.

Test đo đạc (số của game gốc, bảng mặc định cũ) chạy trên **`tests/measured-world.toml`** (`Catalog::measured()`), là
`data/world.toml` ngay trước ngày 24/12/2026 và đứng yên từ đó; chỉ có trong bản build test (tính năng `test-data` của
`game-core`). Test cần đúng một số đã đo thì dùng bản này; test chỉ cần thế giới thật hợp lệ thì dùng `Catalog::builtin()`.

Mọi bảng đều `deny_unknown_fields`: gõ sai tên trường cũng bị bắt.

## Bản đồ, NPC, cổng

Toạ độ là đơn vị server, 32 đơn vị = 1 ô lưới ([movement.md](movement.md#đơn-vị)). Lưới ô của bản đồ ở `data/maps/`
([movement.md](movement.md#lưới-bản-đồ)).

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
# shop = [3, 4, 5, 6]: NPC là cửa hàng bộ mẫu, bán các món này bằng Xu theo price, mua lại đồ của người chơi
# text = "Xin chào" và [[npc.menu]] label = "...": lời và các nút của hộp thoại (npc-menu.md)

[[portal]]
id = 1
name = "Đường ra Rừng Tre"
map = 1
x = 1568
y = 400
to_map = 2                                  # sang bản đồ 2 ở (96, 400)
to_x = 96
to_y = 400
min_level = 3                               # 0 là không cần
# kind = "world_map": biển "Bản đồ", mở Bản đồ thế giới (không cần to_map); kind = "closed": "Không thể chuyển khu vực"

# Bản đồ thế giới (movement.md#bản-đồ-thế-giới): một dòng mỗi bản đồ từ 1 tới mã lớn nhất, dòng = mã − 1.
[world_map]
arrive_x = 108                              # chỗ chân khi Vào thành, mọi bản đồ
arrive_y = 64

[[world_map.region]]
map = 3
level = 130                                 # phải bằng min_level của mọi cổng vào bản đồ 3
quest = 60                                  # phải đã nhận nhiệm vụ 60; 0 là không cần
# closed = true: chưa mở, luôn khoá ("Khu vực này hiện tại chưa mở"), không cần có [[map]]
```

## Nhân vật

```toml
start_items = [[1, 10], [2, 10], [3, 1], [4, 1]]   # [mã vật phẩm, số lượng], mỗi món một ô từ ô 0

level_exp = [0, 50, 150, ...]   # mốc EXP tích luỹ bắt đầu mỗi cấp (cấp 1 là 0), thêm một mốc chặn trên của cấp
                                # cao nhất; cấp cao nhất = số mốc − 1. Không khai: 100 × cấp² mỗi cấp, tối đa cấp 150.
                                # Trang quản trị sửa được (khoá level_exp, admin.md#bảng-exp-chợ-trời)

[character]                     # không khai thì đúng các số này (F2); trang quản trị sửa được (khoá character)
points_per_level = 4            # mỗi lần lên cấp: điểm tiềm năng, điểm kỹ năng, Thể Lực tự cộng
skill_points_per_level = 1
vitality_per_level = 1
defense_per_agility = 0.5       # P.Thủ = ⌊defense_per_agility × Thân Pháp⌋ + đồ
crit_base = 5.0                 # Chí mạng (%) = ⌊crit_base + Thân Pháp / crit_agility_divisor của hệ⌋ + đồ
heart_per_vitality = 0.11667    # 0,35 / 3: HP mỗi viên tim = hệ số × Thể Lực
yin_per_sqrt_inner = 0.62       # 1,86 / 3: nội lực mỗi viên âm dương = hệ số × √Nội Lực
peach_base = 4.1333             # 12,4 / 3: nộ mỗi viên đào = peach_base + peach_per_power × Cường Lực
peach_per_power = 0.03236       # 1 / 30,9
mp_max = 100                    # thanh nội lực trong trận (100 = 4 thành)

[[element]]                     # không khai thì ba hệ mặc định dưới đây
id = 1                          # 1 Hỏa, 2 Lôi, 4 Thủy (như byte hệ của nhân vật trong game)
name = "Hỏa"
start = [20, 10, 10, 10]        # tiềm năng ở cấp 1: Cường Lực, Thân Pháp, Nội Lực, Thể Lực
attack_stat = "power"           # Tấn công = ⌊attack_mul × tiềm năng attack_stat + attack_power_mul × Cường Lực
attack_mul = 1.0                #            + attack_add⌋ + đồ
hp_per_vitality = 6             # HP tối đa = hp_per_vitality × Thể Lực + đồ
accuracy_per_agility = 3.0      # Chính xác = ⌊hệ số × Thân Pháp⌋ + đồ; né tránh tương tự
evasion_per_agility = 2.0
crit_agility_divisor = 8.0
```

Hệ mặc định: Hỏa như trên; Lôi `start = [10, 10, 20, 10]`, `attack_stat = "agility"`, `attack_mul = 0.8`,
`attack_power_mul = 0.15625`, `hp_per_vitality = 4`, `evasion_per_agility = 1.5`; Thủy `start = [10, 20, 10, 10]`,
`attack_stat = "inner"`, `attack_mul = 1.3`, `hp_per_vitality = 5`, `accuracy_per_agility = 2.0`,
`evasion_per_agility = 3.0`. Công thức và số đo: [characters.md](characters.md#chỉ-số).

## Vật phẩm

```toml
[[item]]
id = 1
name = "Bình máu nhỏ"
stack = 99            # số lượng tối đa một ô (mặc định 1: không xếp chồng)
price = 20            # giá mua ở cửa hàng (Xu)
sell = 5              # cửa hàng mua lại (0 là không bán được)
use = { hp = 50 }     # hp, hp_percent (làm tròn xuống), mp (chỉ trong trận), exp_hours (x2 EXP, chỉ ngoài trận)
# Công dụng riêng, chỉ ngoài trận, mỗi món tối đa một và không đi cùng hp, hp_percent, mp: exp (Bình Kinh Nghiệm, nhận ngay
# N EXP, 1..=100 tỉ; admin sửa ở khoá exp_potions), exp_hours,
# bag_level = 1..=5 (Túi vải cấp k), reset_points = true (Tẩy Tủy Đan), reset_skills = true (Tẩy Kinh Đan).

[[item]]
id = 3
name = "Kiếm gỗ"
price = 100
sell = 25
equip = { slot = "weapon", level = 1, attack = 2 }
# slot: weapon, armor, hat, shoes, ring, necklace. Cộng tiềm năng: power, agility, inner, vitality.
# Cộng thẳng: attack, defense, hp, accuracy, evasion, crit (như các mã chỉ số của đồ trong game).
# durability: độ bền tối đa, mặc định 60; 0 là không hỏng.
# hammers: số búa một lần sửa tốn (`g` của data/items.json), mặc định 1; 0 là không sửa được.
# gender = 0 / 1: chỉ nhân vật nam / nữ mặc được (lựa chọn Giới Tính lúc tạo nhân vật).
```

Trường khác của `[[item]]`: `repair = true` (búa sửa đồ), `stone = k` (Đá cấp k, 1..=12), `charm = n` (bùa bảo vệ cho
lần nâng tới +n, Pháp sư), `transmute = n` (vật phẩm Chuyển hoá, món nguồn tối đa +n). Luật: [items.md](items.md).

## Kỹ năng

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
areas = { width = 2, height = 2, min = [1, ...], max = [2, ...] }   # phá 1–2 vùng 2×2 (cột × hàng); hay count
# requires = 1000: kỹ năng phải học trước. Cách tác động khác: random = { min, max } (quân ngẫu nhiên), rows, cols
# (hàng ngang, dọc), fire = { min, max } (biến thành kiếm lửa); keep_turn: % đi tiếp; heal, heal_percent: hồi máu.
# buff = { stat, amount, turns }: tăng chỉ số (attack, defense, evasion); weaken = { chance, amount, turns }: giảm
# P.Thủ đối phương; drain = { chance, hp }: hút máu; sap: trừ % nội lực tối đa đối phương.
```

Mảng theo cấp ngắn hơn cấp đang xét thì lấy phần tử cuối (cấp 0 coi như 1). Luật trong trận:
[battle.md](battle.md#kỹ-năng); học: [characters.md](characters.md#kỹ-năng-học).

## Quái, chỗ đứng, luật trận

```toml
[[mob]]
id = 1
name = "Lợn Rừng"
level = 1
element = 1           # hệ, chỉ để hiện (game gốc không có luật khắc hệ nào đo được); 0 không hệ
sprite = 100010       # tấm hình trong mobs/ của game gốc: hình trận N, hình đi trên bản đồ N + 8; gửi trong gói Mobs và
                      # BattleStart; 0 / không khai: chưa biết (client vẽ quả cầu theo hệ)
hp = 50
attack = 7            # Tấn công, P.Thủ: tính như của người chơi
defense = 5
accuracy = 260        # chính xác, né tránh; mặc định 250, −250 (quái game gốc: né tránh −400…−130)
evasion = -350
heart = 4.4           # HP mỗi viên tim (mặc định 5); yin, peach: nội lực, nộ mỗi viên (mặc định 2,5, 4,5)
# crit: chí mạng %, mặc định 0. exp: EXP gốc khi thắng; không khai thì round(mob_exp_mul × cấp^mob_exp_pow).
# xu: Xu gốc, mặc định 0. boss = true: AI của boss, thua không mất EXP.
# ai = { piece = [...7 số], cascade, extra_turn, first_found }: không khai thì theo bậc cấp hay ai_boss.
# skills = [1000, ...]: kỹ năng dùng trong trận; không khai thì mọi kỹ năng cùng hệ; [] là không dùng.
drops = [{ item = 1, qty = 1, chance = 0.3 }]   # rơi xuống đất, thêm vào bảng [[drop_band]] (drops.md)
# drop_one = true: rớt đúng một món của drops bốc theo trọng số chance, không bốc [[drop_band]] (boss lang thang).

[[spawn]]
id = 1
mob = 1
map = 2
x = 800
y = 400
respawn_secs = 10     # mặc định 10

[battle]              # không khai thì đúng các số này (số đo F2, F3); trang quản trị sửa được (khoá battle) trừ
                      # rage_full, mob_skill_level (client giữ 100, 1)
turn_secs = 30        # thời gian mỗi lượt của người chơi
rage_full = 100       # nộ đầy: đòn kiếm (hay phần kiếm của kỹ năng) kế tiếp gấp đôi, rồi nộ về 0
level_gap = 0.0175
defense_k = 200.0
miss_scale = 130.0
miss_mode = "logistic" # công thức hụt (battle.md#công-thức-hụt): "logistic" game gốc, "ratio" theo tỉ lệ
miss_k = 3.0          # ratio: Chính xác nặng gấp bấy nhiêu Né tránh
miss_min = 0          # % hụt tối thiểu, tối đa mọi đòn; 0 và 100 = không chặn (game gốc)
miss_max = 100
crit_multiplier = 1.5
crit_cap = 100        # trần % chí mạng mọi đòn
crit_mode = "flat"    # công thức chí mạng (battle.md#công-thức-chí-mạng): "flat" game gốc, "ratio" chia theo bên bị đánh
crit_k = 100.0        # ratio: Chí mạng bên bị đánh bằng số này thì Chí mạng bên đánh còn một nửa
skill_miss_rate = 0   # né kỹ năng (battle.md#né-kỹ-năng): % tỉ lệ hụt đòn kiếm áp cho kỹ năng, 0 = game gốc
skill_crit_rate = 0   # chí mạng kỹ năng (battle.md#chí-mạng-kỹ-năng): % Chí mạng áp cho kỹ năng, 0 = game gốc
skill_crit_multiplier = 1.5
skill_crit_on_k = true
exp_per_drop = 2      # EXP mỗi giọt nước, mỗi sao (thỏi vàng: [gold_bar], gold-bar.md)
exp_per_star = 4
mob_exp_mul = 1.113
mob_exp_pow = 1.522
exp_gap_penalty = 0.01     # d > 0: giảm mỗi cấp
exp_gap_bonus = 0.025      # d < 0: thêm mỗi cấp, tối đa exp_bonus_levels cấp
exp_bonus_levels = 8
reward_max_gap = 20        # cao hơn quái quá bấy nhiêu cấp thì không có EXP, Xu nào
lose_hp_percent = 100      # HP sau khi thua, phần trăm HP tối đa
lose_exp_mul = 0.615       # thua mất round(lose_exp_mul × cấp^lose_exp_pow) EXP
lose_exp_pow = 1.36
mob_skill_chance = 0.5
mob_skill_level = 1
wear_skill_chance = 0.1
wear_hit_chance = 0.04

[[ai_tier]]           # không khai thì năm bậc mặc định (như world.toml); bậc đầu có max_level ≥ cấp quái
max_level = 9
ai = { piece = [0.262, 0.209, 0.161, 0.114, 0.027, 0.016, 0.012], cascade = -0.023, extra_turn = 0.714, first_found = 0.508 }

[[ai_tier]]
max_level = 29
ai = { piece = [0.539, 0.429, 0.331, 0.234, 0.055, 0.033, 0.024], cascade = -0.048, extra_turn = 1.47, first_found = 1.045 }

[ai_boss]             # boss bản đồ, mọi cấp
piece = [1.558, 1.119, 0.766, 0.564, 0.028, 0.052, 0.045]
cascade = -0.118
extra_turn = 4.199
first_found = 1.459
```

`piece` theo thứ tự kiếm, tim, âm dương, đào, giọt, sao, vàng. Bậc mặc định (world.toml ghi đủ, code giữ cùng số khi không
khai): tới cấp 9 (20%, chủ game thêm 09/12), 29, 46, 83, và trên 83. Ý nghĩa, độ khôn và số đo:
[battle.md](battle.md#quái-chọn-nước). Trang quản trị sửa cả `[[ai_tier]]` lẫn `[ai_boss]` (khoá `mob_ai`) và `ai` từng quái
(khoá `mobs`): [admin.md](admin.md#độ-khôn-quái).

## Nhiệm vụ

```toml
[[quest]]
id = 2
name = "Giúp Thợ Rèn"
giver = 2                                  # NPC giao nhiệm vụ (nhận thưởng lại ở đây khi lần trước túi đầy)
requires = { level = 2, quest = 1 }        # tự nhận khi đủ cấp 2 và đã xong nhiệm vụ 1
steps = [
  { kind = "level", level = 2, text = "Đạt cấp độ 2" },
  { kind = "talk", npc = 2, text = "Nói chuyện với Thợ Rèn", say = "…" },
  { kind = "give", npc = 2, item = 1, count = 5, text = "Đưa 5 Bình máu nhỏ cho Thợ Rèn" },
  { kind = "talk", npc = 1, text = "Báo cáo với Trưởng Làng" },
]
reward = { exp = 400, xu = 800, items = [[2, 5]] }   # [mã vật phẩm, số lượng]
# female = [[198, 1]]: thay items khi nhân vật là nữ; one_of = [[246, 1], [249, 1]]: thêm một món trong danh sách
# description = "...": mô tả
```

Các loại bước (`level`, `talk`, `give`, `kill`, `reach`, `stat`, `skill`, `damage`, `duel`, `open`) và trường của mỗi loại:
[quests.md](quests.md#các-bước). Bước nào cũng có thể có `say`.

## Phần của các tính năng khác

Mỗi phần có tài liệu và hàm kiểm của module mình: `[daily]` ([daily.md](daily.md)), `[[world_boss]]`
([boss.md](boss.md)), `[ground]`, `[[drop_band]]` và `[[item_group]]` ([drops.md](drops.md), [rương rơi](drops.md#rương-rơi)), `[[shop]]` và `[kim_exchange]`
([shops.md](shops.md)), `[market]` ([market.md](market.md#cấu-hình)), `[smith]` ([smith.md](smith.md)), `[welfare]` ([welfare.md](welfare.md)), `[[gift_code]]` ([giftcode.md](giftcode.md)), `[luyen_nguc]`
([luyen-nguc.md](luyen-nguc.md)), `[gold_bar]` ([gold-bar.md](gold-bar.md#cấu-hình)), `[pin_lock]` ([pin-lock.md](pin-lock.md#luật)).

## Kiểm tra lúc khởi động

Server đọc file và liệt kê mọi chỗ sai rồi không chạy. Ví dụ:

```text
Dữ liệu thế giới sai, server không chạy.
data/world.toml:
nhiệm vụ 1, bước 2: NPC 9 không có
nhiệm vụ 3: nhiệm vụ yêu cầu 7 không có
```

**Tham chiếu**: mã trùng (bản đồ, NPC, cổng, quái, spawn, nhiệm vụ, vật phẩm, hệ); điểm xuất hiện, NPC, cổng (cả chỗ
đến), spawn nằm ngoài bản đồ hay ở bản đồ không có; NPC, quái, bản đồ, vật phẩm, kỹ năng không có; nhiệm vụ yêu cầu
nhiệm vụ không có, yêu cầu chính nó, hoặc yêu cầu nhau thành vòng (khi đó không ai nhận được nhiệm vụ nào trong vòng);
kỹ năng học trước không có, khác hệ hay quay vòng; quái tỷ thí có trên bản đồ; trường lạ.

**Giới hạn độ dài và số lượng**, để mỗi gói gửi xuống (Map, Quests, QuestDone) nằm gọn trong một khung 64 KB:

| Giới hạn | Số |
|---|---|
| tên (bản đồ, NPC, cổng, quái, vật phẩm, hệ, nhiệm vụ) | 100 ký tự |
| `text`, `say` của bước | 500 ký tự |
| mô tả nhiệm vụ | 2000 ký tự |
| bước mỗi nhiệm vụ | 50 (ít nhất 1) |
| vật phẩm thưởng mỗi nhiệm vụ, loại đồ rơi riêng mỗi quái | 20 |
| `start_items` | 42 ô, số lượng 1..=stack |

**Số lớn nhất**, để chỉ số không tràn và vừa cột database:

| Giới hạn | Số |
|---|---|
| mã vật phẩm, kỹ năng, nhiệm vụ (cột INTEGER) | 2147483647 (`ID_MAX`) |
| HP, tấn công, phòng thủ, chính xác, né tránh, chí mạng, sát thương, hồi máu, điểm kỹ năng, nội lực, chỉ số đồ, độ bền, các số nguyên của `[character]`, `[[element]]`, `rage_full` | 1000000 (`VALUE_MAX`) |
| hệ số thực của `[character]`, `[[element]]`, `[battle]`, `heart`/`yin`/`peach` của quái | hữu hạn, trong 0..=1000000 |
| giá, giá bán lại, EXP, Xu thưởng, EXP/Xu mỗi viên, mốc `level_exp` | 10^12 (`XU_MAX`) |

**Từng phần**:

- Hệ: phải có đủ ba hệ 1, 2, 4 trong `[[element]]` (tạo nhân vật chọn được), không có hệ khác; kỹ năng và quái chỉ dùng
  hệ có (hoặc 0). Mỗi hệ: `start` 0–1000 mỗi ô, `attack_stat` là power, agility hay inner, `attack_mul`, `attack_power_mul`,
  `accuracy_per_agility`, `evasion_per_agility` 0–100, `attack_add` 0–10.000, `hp_per_vitality` 1–1000, `crit_agility_divisor`
  0,1–1000 (`element_range_problems`; trang quản trị sửa qua khoá `elements`, [admin.md](admin.md#hệ-số-theo-hệ)).
- `level_exp`: bắt đầu bằng 0, tăng dần, ít nhất 2 mốc, tối đa 65535 mốc.
- Bản đồ không nhỏ hơn một ô (32 × 32). `min_level` của cổng không quá cấp tối đa. Cổng `kind = "map"` (mặc định) phải có
  chỗ đến; cổng vào bản đồ có trên Bản đồ thế giới phải có `min_level` bằng `level` của dòng, không dẫn vào dòng `closed`.
- Bản đồ thế giới: không thiếu dòng nào từ bản đồ 1 tới mã lớn nhất, không trùng, tối đa 255 dòng; `quest` có trong
  `[[quest]]`; cấp không quá cấp tối đa; chỗ đến chung nằm trong mọi bản đồ không `closed`.
- Vật phẩm: `stack` > 0; trang bị có `stack = 1`; không vừa dùng được vừa mặc được; `use` phải có công dụng,
  `hp_percent` ≤ 100, `exp` ≤ 100 tỉ, `exp`, `exp_hours` không đi cùng `hp`, `hp_percent`, `mp`; búa sửa đồ, đá không mặc hay dùng được;
  `stone` ≤ 12; không dùng mã 40, 42 (tiền) và 41 (loại tiền đã bỏ); `sell` không cao hơn `price` (khi có giá); món NPC bán phải có giá.
- Kỹ năng: `max_level` > 0; mảng theo cấp phải là một số hoặc đủ `max_level` số; cấp nhân vật trong 1..=cấp tối đa;
  phần trăm không quá 100; số vùng, quân, hàng vừa bàn 8 × 8 (`min ≤ max`); mỗi kỹ năng một cách tác động lên bàn; phải
  có ít nhất một hiệu ứng.
- Quái: cấp 1..=cấp tối đa, `hp` > 0; đồ rơi có thật, số lượng > 0, `chance` trong 0..1.
- `[battle]`: `turn_secs`, `rage_full`, `mob_skill_level` > 0; `lose_hp_percent` 1..=100; `mob_skill_chance`,
  `wear_skill_chance`, `wear_hit_chance` trong 0..=1; `defense_k`, `miss_scale`, `miss_k`, `crit_k` > 0; `miss_min` ≤ `miss_max` ≤ 100.
- `[[ai_tier]]`: ít nhất một bậc, `max_level` tăng dần; mọi trọng số AI hữu hạn.
- Nhiệm vụ: có tên, có NPC giao; bước có `text`; `count`, `amount` > 0; cấp của bước `level` trong 1..=cấp tối đa.
