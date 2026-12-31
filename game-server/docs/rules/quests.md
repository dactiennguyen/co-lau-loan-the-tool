# Nhiệm vụ chính

Thay cho mục **Nhiệm vụ** của `README.md` (trừ đoạn Kiểm tra lúc khởi động, nay ở
[world-data.md](world-data.md#kiểm-tra-lúc-khởi-động)). Code: `crates/core/src/quests/`, `data/quests.rs`. Định dạng
`[[quest]]`: [world-data.md](world-data.md#nhiệm-vụ). Nhiệm vụ hằng ngày: [daily.md](daily.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Suy luận]**, **[Đoán]**; "project đặt" là luật riêng của server này.

## Dữ liệu

Bộ hiện có là **Nhiệm vụ tân thủ (1)**, **nhiệm vụ chính 2–62** (Trở Về Thanh Khê … Công Thành Cổ Phong) và
**chuỗi 63–80 Thiên Môn – Mẫu Sơn** của project ([dưới](#chuỗi-thiên-môn--mẫu-sơn-6380)), **chuỗi 81–88 Tuyết
Lĩnh** ([dưới](#chuỗi-tuyết-lĩnh-8188)). 2–50, 59–62 của game gốc,
51–58 có phần điền (dưới), dựng lại từ dữ liệu đã ghi:

- `tools/quests-from-logs.py` đọc mọi gói `s2c/39` trong `captures/` và `test/fixtures*.ts` (tên, mô tả, các bước với
  tham số, số cần, NPC), cùng nhật ký của app trong `cllt.db` (lời NPC từng bước, số con, mã NPC, phần thưởng), rồi ghi
  `data/quests.json`: 45 nhiệm vụ, 204 bước, 25 bước chưa biết (phần lớn là bước 1 "Đạt cấp độ N" mà server gốc bỏ qua
  vì bot đã đủ cấp).
- 02/12: thêm `cllt.db` của app desktop (nhật ký tới nhiệm vụ 52) và trace của bot TS (`s2c/39` 0.0.7, lời NPC `s2c/34`,
  thưởng `s2c/35`); `data/quests.json` có 2–52, 55, 59–62; danh sách đọc được: `docs/app/quest-list.md`.
- `tools/world-from-data.py` nạp nhiệm vụ 2–62. Chuỗi phải liền mà 51–58 chưa bắt đủ (không nick nào đang ở đoạn đó),
  nên người dùng cho điền (02/12 tối): `FILL` của tool, `data/quests.json` vẫn chỉ có dữ liệu thật; trong `world.toml`
  mỗi nhiệm vụ có điền mang dòng chú thích "Có phần điền … bịa/đoán". Bắt được bản thật thì xoá mục trong `FILL`.
  - [Đoán] 51 (bước cuối "Báo cáo với Tướng Quân Lê Viễn"), 52 (bước 1 cấp 115, mỗi loại 20 con, bước cuối báo cáo),
    thưởng của 51, 52, 55, 62: theo khuôn các nhiệm vụ cùng vùng. Thưởng thường EXP = 7.370 + 88 × (cấp − 103), Xu
    = 3.480 + 28 × (cấp − 103); nhiệm vụ kết vùng (45, 50, 59) ≈ 2,48 lần.
  - [Bịa] 53 "Phá Thủy Trại Tân Trạch", 54 "Lôi Tướng Tân Trạch" (kết vùng Tân Trạch như 49–50 kết Nguyệt Đàm: tỷ thí
    Lính Tân Trạch ×3 và Đội Trưởng Hà Bá, hạ boss Lôi Tướng, gặp Thống Lĩnh Thiết Phong), 56 "Lòng Dân Lam Lĩnh", 57 "Thú
    Dữ Núi An Viễn", 58 "Người Đứng Đầu Lam Lĩnh" (dẫn vào 59 "Sau nhiều ngày quan sát, Nguyễn Bá Dực…").
  - Tên quái trong bước khác tên trên bản đồ: `QUEST_MOB` ("Lão Thỏ Tinh" của 61 là Thỏ Tím [Đo: tham số = loại − 1];
    "Mầm Xanh" của 52 là Mầm Yêu [Đoán]). Từ 06/12 (chủ game) chữ bước cũng đổi theo: "Tiêu diệt Thỏ Tím", "Tiêu diệt Mầm Yêu"
    (game gốc vẫn ghi tên cũ, server đếm theo mã quái nên giết vẫn được tính).
- NPC tỷ thí chưa đánh (Lính Nguyệt Đàm, Phó tướng Trác Nham, Tướng Quân Nguyệt Đàm) có cấp, hệ đoán
  trong `GUESS`. Mã quái đã có trong `world.toml` được giữ khi nhiệm vụ mới cho mã thật của game. Bước 1 "Đạt cấp độ N" chưa thấy của 23 nhiệm vụ
  lấy cấp nội suy giữa các nhiệm vụ đã biết cấp (sau nhiệm vụ 38 thì ngoại suy) [Suy luận]; kiểm lại được với nhiệm vụ
  15: ra cấp 24 đúng như tài liệu.
- Lời NPC sau mỗi bước (`say`) là lời game gốc (`s2c/34`) [Đo]: lời của NPC trong bước (nói chuyện, đưa đồ, tỷ thí),
  không thì của người giao nhiệm vụ.

## Chuỗi Thiên Môn – Mẫu Sơn (63–80)

Project đặt (người dùng duyệt 05/12): game gốc dừng ở nhiệm vụ 62 (Vệ Xích chưa bị hạ) và chưa mở M16, M17. Cốt truyện:
Vệ Xích thua ở Cổ Phong, trốn lên **Thiên Môn** (M16, cấp 150), cướp **Thiên Ấn** rồi trốn vào **Mẫu Sơn** (M17, cấp 170).
Dữ liệu ở khối "Chuỗi Thiên Môn – Mẫu Sơn" của `world.toml`, viết tay ngoài vùng sinh của `tools/world-from-data.py`.

- Khuôn như 53–62: bước "Đạt cấp độ N" đầu, mỗi loại quái 20 con, bước cuối nói chuyện với người giao (trừ 67, 74: kết ở
  NPC đầu tiên của bản đồ mới). Thưởng nối từ 62 (10.190 EXP, 4.380 Xu): mỗi nhiệm vụ +180 EXP, +60 Xu; nhiệm vụ
  hạ boss 65, 73, 80 ×2,3 (như 54, 59). Không có đồ thưởng.
- 67 và 74 là mốc nhiệm vụ của M16, M17 trên Bản đồ thế giới (`quest` của `[world_map]`, cùng luật "nhiệm vụ có bước Đến
  đầu tiên", [movement.md](movement.md#khoá-bản-đồ)).
- Cổng thật (project đặt 05/12, `[[portal]]` trong cùng khối): Cổ Phong ↔ Thiên Môn ↔ Mẫu Sơn. Cổng khoá theo dòng Bản đồ
  thế giới của bản đồ đến (cấp + nhiệm vụ 67/74), chưa đủ thì server từ chối bằng câu gốc "Bạn cần hoàn thành nhiệm vụ
  trước khi tới đây" / "cần cấp …". Các cổng kind `map` nên MapGraph (s2c/30) có cạnh M3→M16, M16→M17 và chiều về: tìm
  đường nhiệm vụ tới đích ở M16, M17 từ mọi bản đồ (đủ cấp).

| Cổng | Ở | Chỗ (x, y) | Hình | Tới | Chỗ tới | Cấp |
|---|---|---|---|---|---|---|
| 102503 Thiên Môn | M3 Cổ Phong | 4768, 432 (mép phải, tường thành phía đông nơi Vệ Xích bay đi) | biển | M16 | 176, 832 (cạnh Tiên Ông) | 150 |
| 101016 Cổ Phong | M16 Thiên Môn | 96, 800 (giữa biển Bản đồ và Tiên Ông) | vòng xoáy | M3 | 4704, 448 | 130 |
| 102616 Mẫu Sơn | M16 Thiên Môn | 4288, 160 (dưới vòm Cổng Thiên Môn, cạnh Mạc Uy) | vòng xoáy | M17 | 144, 832 (cạnh Già Làng) | 170 |
| 102517 Thiên Môn | M17 Mẫu Sơn | 96, 800 (giữa biển Bản đồ và Già Làng) | vòng xoáy | M16 | 4336, 192 | 150 |

Mã cổng = mã gốc × 100 + bản đồ (biển gốc 1010–1024; mới 1025 → Thiên Môn, 1026 → Mẫu Sơn). Test: core
`the_new_gates_to_thien_mon_and_mau_son_are_quest_locked`, `new_portals_stand_on_ground`.

| # | Cấp | Tên | Người giao | Các bước (sau bước cấp) | Thưởng EXP / Xu |
|---|---|---|---|---|---|
| 63 | 137 | Tàn Quân Hỏa Linh | Lê Viễn (162) | Hỏa Linh Chiến Binh ×20, Độc Xà ×20 → Lê Viễn | 10.370 / 4.440 |
| 64 | 140 | Nội Thành Cổ Phong | Lê Viễn | tỷ thí Lính Cổ Phong (NPC 140, quái 304) ×3, Tướng Vệ Khôi (159, 305) → Lê Viễn | 10.550 / 4.500 |
| 65 | 143 | Quyết Chiến Vệ Xích | Lê Viễn | hạ Vệ Xích (276) → Vệ Xích (NPC 119, bị thương, bay lên mây) → Lê Viễn | 24.680 / 10.490 |
| 66 | 146 | Dấu Vết Trên Mây | Lê Viễn | Tướng Quân Chống Đối (160, kể về Thiên Môn, Thiên Ấn) → Độc Xà ×20 → Lê Viễn | 10.910 / 4.620 |
| 67 | 150 | Cổng Trời | Lê Viễn | đến Thiên Môn (M16) → Bạch Vân Tiên Ông (171) | 11.090 / 4.680 |
| 68 | 152 | Hạc Trắng Lạc Lối | Tiên Ông (171) | Tiên Hạc ×20 → Tiên Ông | 11.270 / 4.740 |
| 69 | 155 | Vườn Đào Bị Phá | Tiên Ông | Đào Tiên Tinh ×20, Thiên Đăng Yêu ×20 → Tiên Ông | 11.450 / 4.800 |
| 70 | 158 | Thử Thách Thiên Binh | Tiên Ông | tỷ thí Lính Thiên Môn (174, 306) ×3, Thiên Tướng Hàn Quang (173, 307) → Tiên Ông | 11.630 / 4.860 |
| 71 | 161 | Kho Ngọc Thiên Đình | Tiên Ông | Ngọc Thố Thiên Tướng ×20, Hồ Tiên Kiếm ×20 → Tiên Ông | 11.810 / 4.920 |
| 72 | 164 | Lửa Kỳ Lân | Tiên Ông | Kỳ Lân Lửa ×20 → Tiên Ông (Thiên Ấn bị cướp, Vệ Xích trốn xuống Mẫu Sơn) | 11.990 / 4.980 |
| 73 | 167 | Ngọc Sư Trấn Cổng | Tiên Ông | Ngọc Sư Gác Cổng ×3 → Thủ Môn Đại Tướng Mạc Uy (172, mở đường xuống Mẫu Sơn) → Tiên Ông | 27.990 / 11.590 |
| 74 | 170 | Sương Mù Mẫu Sơn | Tiên Ông | đến Mẫu Sơn (M17) → Già Làng Nông Thạch (175) | 12.350 / 5.100 |
| 75 | 172 | Tiếng Hót Lạ | Già Làng (175) | Họa Mi Đào ×20 → Già Làng | 12.530 / 5.160 |
| 76 | 175 | Đàn Khỉ Đá | Già Làng | Khỉ Đá Mẫu Sơn ×20, Rắn Lục Sương ×20 → Thợ Săn A Sương (176) → Già Làng | 12.710 / 5.220 |
| 77 | 178 | Lối Mòn Thợ Săn | Già Làng | Sơn Dương Mù Sương ×20, Heo Rừng Hồi ×20 → Già Làng | 12.890 / 5.280 |
| 78 | 181 | Trại Tàn Quân | Già Làng | tỷ thí Tàn Binh Vệ Xích (178, 308) ×3, Phó Tướng Hắc Sơn (177, 309) → Già Làng | 13.070 / 5.340 |
| 79 | 185 | Báo Gấm Canh Núi | Già Làng | Báo Gấm Mẫu Sơn ×20 → Già Làng | 13.250 / 5.400 |
| 80 | 190 | Đỉnh Mẫu Sơn | Già Làng | Gấu Ngựa Mẫu Sơn ×20, hạ Vệ Xích Hóa Ma (310) → Già Làng → mang Thiên Ấn về Tiên Ông → Lê Viễn (lời kết) | 30.890 / 12.560 |

Quái tỷ thí mới (không có `[[spawn]]`, hình lính 100660 / tướng 101060 như tỷ thí gốc): chỉ số = quái thường cùng cấp của
`design/mob-art/wire.py` (máu 4400 + 14·(cấp − 150), đánh 850 + 6·(cấp − 150), thủ 75 + (cấp − 150)/4) nhân tỉ lệ của Lính
Lam Lĩnh 120 (máu ×0,90, đánh ×1,45) và Tướng Quân Lam Lĩnh 121 (máu ×0,905, đánh ×1,48).

| Quái | Cấp | Hệ | Máu | Tấn công | P.Thủ |
|---|---|---|---|---|---|
| 304 Lính Cổ Phong | 140 | Lôi | 3.834 | 1.146 | 71 |
| 305 Tướng Vệ Khôi | 141 | Lôi | 3.868 | 1.178 | 72 |
| 306 Lính Thiên Môn | 158 | Thủy | 4.061 | 1.302 | 76 |
| 307 Thiên Tướng Hàn Quang | 159 | Thủy | 4.096 | 1.338 | 76 |
| 308 Tàn Binh Vệ Xích | 181 | Lôi | 4.351 | 1.502 | 82 |
| 309 Phó Tướng Hắc Sơn | 182 | Lôi | 4.387 | 1.542 | 82 |
| 310 Vệ Xích Hóa Ma (boss) | 190 | Lôi | 256.000 | 2.580 | 41 |

Vệ Xích Hóa Ma: đường boss gốc (Tướng Nham Hổ 95 … Vệ Xích 150) khớp thẳng theo cấp, tính từ Vệ Xích lên cấp 190; một chỗ
(spawn 696) trên đỉnh M17 (cửa ải giữa map, x 2144, y 160, trên làn quái cột 60–68), hồi 60 s, boss bản đồ máu chung như Vệ
Xích 620. Hình tạm 101050 (Vệ Xích gốc) tới khi art riêng (102140, `design/mob-art/ai/m17.py`) gắn vào.

**Cần xem:** Hỏa Linh Chiến Binh (cấp 205) và Độc Xà (209) của 63, 66 cao hơn nhiều so với cấp nhiệm vụ (137, 146): giữ như bảng
người dùng duyệt, chưa thử nhân vật cấp đó đánh được không.

## Chuỗi Tuyết Lĩnh (81–88)

Project đặt (chủ game 08/12, "vẽ 2 map"): sau nhiệm vụ 80 khí đen của Thiên Ấn trốn lên phương bắc, đánh thức **Hàn Băng
Long** bị phong dưới Băng Môn, cả **Tuyết Lĩnh** (M30, cấp 190) đóng băng. M28 đã dành cho ải Phỉ tướng
(`[clan_camp] fixed_maps`), nên map mới là M30. Dữ liệu ở khối "Chuỗi Tuyết Lĩnh" của `world.toml` (viết tay), quái thường ở
khối "Quái M30 vẽ mới" do `design/mob-art/wire.py` ghi.

- Khuôn như 63–80: bước "Đạt cấp độ N" đầu, mỗi loại quái 20 con (Hàn Binh 3, boss 1), bước cuối về Đồn Trưởng Tạ Băng.
  Thưởng nối từ 79 (+180 EXP, +60 Xu mỗi nhiệm vụ), 88 hạ boss ×2,3.
- M30 vào bằng cổng xoáy ở M17 hay ô Tuyết Lĩnh trên Bản đồ thế giới (thêm 10/12, [movement.md](movement.md#bản-đồ-thế-giới)),
  khoá cấp 190 và nhiệm vụ 81 (project đặt 11/12, như M16 với 67, M17 với 74). Biển "Bản đồ" 3030 ở mép trái M30 mở Bản đồ
  thế giới.

| Cổng | Ở | Chỗ (x, y) | Hình | Tới | Chỗ tới | Cấp |
|---|---|---|---|---|---|---|
| 102717 Tuyết Lĩnh | M17 Mẫu Sơn | 4736, 704 (trại tàn quân, mép phải) | vòng xoáy | M30 | 176, 832 (cạnh Tạ Băng) | 190 |
| 102630 Mẫu Sơn | M30 Tuyết Lĩnh | 96, 800 (giữa biển Bản đồ và Tạ Băng) | vòng xoáy | M17 | 4656, 736 | 170 |

Mã cổng mới 1027 → Tuyết Lĩnh. NPC: 179 Đồn Trưởng Tạ Băng (Trạm Biên), 180 Sư Cô Tịnh Tuyết (Hàn Sơn Tự), 181 Thợ Săn
Lạc Hồ (trại thợ săn), 182 Đô Úy Bạch Phong và 183 Hộ Quân Tuyết Lĩnh (trại tỷ thí, mép phải); hình 110480–110520
(`design/npc-art/npcs_m30.py`).

| # | Cấp | Tên | Người giao | Các bước (sau bước cấp) | Thưởng EXP / Xu |
|---|---|---|---|---|---|
| 81 | 192 | Hơi Lạnh Phương Bắc | Tiên Ông (171) | đến Tuyết Lĩnh (M30) → Đồn Trưởng Tạ Băng (179) | 13.610 / 5.520 |
| 82 | 194 | Cáo Tuyết Trộm Lửa | Tạ Băng (179) | Tuyết Hồ ×20 → Tạ Băng | 13.790 / 5.580 |
| 83 | 196 | Bầy Thú Hóa Băng | Tạ Băng | Băng Tước ×20, Sói Tuyết ×20 → Tạ Băng | 13.970 / 5.640 |
| 84 | 198 | Chuông Chùa Hàn Sơn | Tạ Băng | Sư Cô Tịnh Tuyết (180) → Tuyết Nhân ×20 → Sư Cô → Tạ Băng | 14.150 / 5.700 |
| 85 | 201 | Tinh Thể Ma Băng | Tạ Băng | Băng Tinh ×20 → Thợ Săn Lạc Hồ (181) → Tạ Băng | 14.330 / 5.760 |
| 86 | 203 | Thử Thách Biên Ải | Tạ Băng | tỷ thí Hộ Quân Tuyết Lĩnh (183, 320) ×3, Đô Úy Bạch Phong (182, 321) → Tạ Băng | 14.510 / 5.820 |
| 87 | 205 | Gấu Băng Giữ Động | Tạ Băng | Gấu Băng ×20 → Tạ Băng | 14.690 / 5.880 |
| 88 | 208 | Băng Môn | Tạ Băng | Hàn Binh Băng Giáp ×3, hạ Hàn Băng Long (322) → Tạ Băng → Tiên Ông (lời kết) | 34.200 / 13.660 |

Quái thường (`wire.py`, chỉ số theo công thức ở trên, "làn" = số chỗ sinh; mỗi loại 4 vì M30 nhiều đảo 4 ô, ít đất phẳng;
Hàn Binh canh Băng Môn trên đỉnh như Ngọc Sư Gác Cổng của M16). Tỷ thí và boss viết tay như 304–310:

| Quái | Cấp | Hệ | Kiểu | Làn | Máu | Tấn công | P.Thủ | Hình |
|---|---|---|---|---|---|---|---|---|
| 313 Tuyết Hồ | 192 | Thủy | nhanh | 4 | 4.240 | 1.378 | 1.990 | 102190 |
| 314 Băng Tước | 194 | Lôi | nhanh | 4 | 4.264 | 1.392 | 2.120 | 102200 |
| 315 Sói Tuyết | 196 | Thủy | vua | 4 | 5.044 | 1.126 | 1.760 | 102210 |
| 316 Tuyết Nhân | 199 | Lôi | trau | 4 | 6.103 | 915 | 1.430 | 102220 |
| 317 Băng Tinh | 201 | Thủy | vua | 4 | 5.114 | 1.156 | 2.000 | 102230 |
| 318 Gấu Băng | 204 | Hỏa | trau | 4 | 6.187 | 939 | 1.590 | 102240 |
| 319 Hàn Binh Băng Giáp | 207 | Thủy | to | 3 | 7.797 | 1.788 | 1.140 | 102250 |
| 320 Hộ Quân Tuyết Lĩnh | 203 | Thủy | tỷ thí | – | 4.628 | 1.694 | 88 | 100660 |
| 321 Đô Úy Bạch Phong | 204 | Thủy | tỷ thí | – | 4.666 | 1.738 | 88 | 101060 |
| 322 Hàn Băng Long (boss) | 208 | Thủy | boss | 1 | 270.000 | 2.840 | 43 | 102260 |

Hàn Băng Long: Vệ Xích Hóa Ma nhân theo cấp (máu × 5212/4960 = quái thường cấp 208/190), đánh ×2,37 quái thường cùng
cấp; một chỗ (spawn 730) trước Băng Môn trên đỉnh (x 3552, y 160, trên làn Hàn Binh giữa), hồi 60 s, boss bản đồ máu chung
như 696. Test: core `the_main_chain_runs_from_1_to_112`, server `the_tuyet_linh_chain_has_maps_for_every_goal`.

**M31 Hỏa Diệm Sơn (cấp 210, chuỗi 89–96 ở mục dưới).** Khí đen cuối cùng của chuỗi Tuyết Lĩnh trốn vào lòng núi lửa. Đã
có map, cổng (102830 ở trại luyện binh M30 ↔ 102731 cột 3 của M31) và 5 NPC (hình 110530–110570,
`design/npc-art/npcs_m31.py`, tên tạm); chân đứng trên đất, ngoài làn quái (test core `npcs_of_the_new_maps_stand_on_ground`):

| NPC | Chỗ (x, y) | Ở |
|---|---|---|
| 184 Đồn Trưởng Lý Viêm | 160, 768 | mặt hàng 25 cột 5, trước Tiền Đồn, cạnh vòng xoáy từ M30 (người giao nhiệm vụ) |
| 185 Thợ Rèn Mạc Thiết | 704, 672 | mặt hàng 22 cột 22, bên trái Lò Rèn |
| 186 Đạo Sĩ Xích Tùng | 1984, 640 | mặt hàng 21 cột 62, trước cửa Hỏa Động |
| 187 Võ Sư Liệt Hỏa | 4560, 640 | mặt hàng 21, trại luyện võ cuối map |
| 188 Hỏa Vệ Binh | 4512, 640 | mặt hàng 21, trại luyện võ (cặp tỷ thí với Liệt Hỏa); x 4448 là cổng sang M33 |

### Quái M31 Hỏa Diệm Sơn

M31 (cấp 210, tên tạm) nối sau Tuyết Lĩnh: khí đen cuối cùng của chuỗi trốn vào lòng núi lửa. Quái thường ở khối "Quái M31
vẽ mới" của `world.toml` (`design/mob-art/wire.py`, hình `design/mob-art/ai/m31.py`), cấp như M30 dời lên 20, chỉ số cùng
công thức. Mỗi loại một mặt đất riêng (`ZONES`, ghi theo hàng mặt đất): mặt đất chỉ 11–17 cột nên mỗi loại 2 làn (làn 5–8
ô cách 2 ô; Hỏa Hồ, Hỏa Nha cách 1 ô), không 4 như M30. Làn tránh NPC 184–188 ± 2 cột và chỗ để trống quanh chúng (`AVOID`:
mặt 25 cột 3–9, mặt 22 cột 19–24, mặt 21 cột 60–64, mặt 21 cột 134–143); test core
`m31_mobs_walk_their_own_ground_and_leave_the_npc_spots_free`. Chưa có đồ rơi riêng.

| Quái | Cấp | Hệ | Kiểu | Mặt đất (hàng, cột) | Làn | Máu | Tấn công | P.Thủ | Hình |
|---|---|---|---|---|---|---|---|---|---|
| 323 Hỏa Hồ | 212 | Hỏa | nhanh | 22, 25–35 | 2 | 4.478 | 1.528 | 2.970 | 102270 |
| 324 Nham Thạch Quái | 214 | Lôi | trau | 25, 39–55 | 2 | 6.355 | 987 | 1.870 | 102280 |
| 325 Hỏa Nha | 216 | Hỏa | nhanh | 21, 65–75 | 2 | 4.525 | 1.558 | 3.120 | 102290 |
| 326 Xích Diệm Xà | 219 | Hỏa | vua | 24, 79–94 | 2 | 5.366 | 1.264 | 2.600 | 102300 |
| 327 Hắc Diệm Binh | 221 | Lôi | vua | 20, 99–114 | 2 | 5.394 | 1.276 | 2.660 | 102310 |
| 328 Dung Nham Tê | 224 | Hỏa | trau | 23, 118–131 | 2 | 6.523 | 1.035 | 2.130 | 102320 |
| 329 Hỏa Môn Vệ | 227 | Hỏa | to | đỉnh 5, 51–73 | 3 | 8.217 | 1.968 | 1.570 | 102330 |
| 330 Hắc Viêm Ma (boss) | 228 | Hỏa | boss | đỉnh 5 | 1 | 280.000 | 3.120 | 45 | 102340 |

Hỏa Môn Vệ canh Hỏa Môn trên đỉnh như Hàn Binh canh Băng Môn (3 làn chia đều cột 51–73: 51–56, 59–64, 67–72). Hắc Viêm
Ma tính như Hàn Băng Long: Vệ Xích Hóa Ma nhân theo cấp (máu × 5492/4960 = quái thường cấp 228/190, làm tròn chục nghìn),
đánh ×2,37 quái thường cùng cấp, thủ 41 × 5492/4960; một chỗ (spawn 760) trên làn boss cột 59–72, đứng ô (63, 4) trên
làn Hỏa Môn Vệ giữa (x 2016, y 160), hồi 60 s, boss bản đồ máu chung như 730. Ô sinh thường 731–745 (còn chỗ tới 759 nếu
thêm làn).

## Chuỗi Hỏa Diệm Sơn (89–96)

Project đặt (30/12, chủ game: "M31 trước rồi M33"): sau nhiệm vụ 88 một sợi khí đen cuối cùng trốn vào lòng núi lửa Hỏa
Diệm Sơn (M31), hóa thành **Hắc Viêm Ma** trước Hỏa Môn. Dữ liệu ở khối "Chuỗi Hỏa Diệm Sơn" của `world.toml` (viết tay, sau
chuỗi Tuyết Lĩnh), quái thường ở khối "Quái M31 vẽ mới".

- Khuôn như 81–88: bước "Đạt cấp độ N" đầu, mỗi loại quái 20 con (Hỏa Môn Vệ 3, boss 1), bước cuối về Đồn Trưởng Lý Viêm.
  Xu nối từ 88 (+60 mỗi nhiệm vụ, 96 hạ boss ×2,3). EXP theo cấp của bước đầu: 0,32 % số EXP lên cấp đó (nhiệm vụ
  thường), 0,71 % (nhiệm vụ boss), đúng tỉ lệ của 81–88; cộng đều +180 như trước thì tới 104 chỉ còn 0,22 % / 0,51 %.
- M31 mở từ 10/12 chỉ khoá cấp 210, không khoá nhiệm vụ: giữ vậy để người chơi đã ở M31 không bị chặn.
- Tỷ thí ở trại luyện võ cuối map: 337 Hỏa Vệ Binh (NPC 188) ×3, 338 Võ Sư Liệt Hỏa (NPC 187); hình lính 100660 /
  tướng 101060 và chỉ số như 320, 321 (quái thường cùng cấp × máu 0,90 / 0,905, đánh 1,45 / 1,48).

| # | Cấp | Tên | Người giao | Các bước (sau bước cấp) | Thưởng EXP / Xu |
|---|---|---|---|---|---|
| 89 | 212 | Lửa Trong Lòng Núi | Tiên Ông (171) | đến Hỏa Diệm Sơn (M31) → Đồn Trưởng Lý Viêm (184) | 16.320 / 6.000 |
| 90 | 214 | Cáo Lửa Đốt Trại | Lý Viêm (184) | Hỏa Hồ ×20 → Lý Viêm | 16.790 / 6.060 |
| 91 | 216 | Lò Rèn Mạc Thiết | Lý Viêm | Thợ Rèn Mạc Thiết (185) → Nham Thạch Quái ×20 → Mạc Thiết → Lý Viêm | 17.260 / 6.120 |
| 92 | 219 | Quạ Lửa, Rắn Đỏ | Lý Viêm | Hỏa Nha ×20, Xích Diệm Xà ×20 → Lý Viêm | 17.980 / 6.180 |
| 93 | 221 | Bùa Trấn Hỏa Động | Lý Viêm | Đạo Sĩ Xích Tùng (186) → Hắc Diệm Binh ×20 → Xích Tùng → Lý Viêm | 18.450 / 6.240 |
| 94 | 224 | Tê Giác Dung Nham | Lý Viêm | Dung Nham Tê ×20 → Mạc Thiết → Lý Viêm | 19.200 / 6.300 |
| 95 | 226 | Thử Thách Hỏa Vệ | Lý Viêm | tỷ thí Hỏa Vệ Binh (188, 337) ×3, Võ Sư Liệt Hỏa (187, 338) → Lý Viêm | 19.700 / 6.360 |
| 96 | 228 | Hỏa Môn | Lý Viêm | Hỏa Môn Vệ ×3, hạ Hắc Viêm Ma (330) → Lý Viêm → Tiên Ông (lời kết, báo khói độc tràn xuống đầm lầy) | 44.830 / 14.770 |

| Quái | Cấp | Hệ | Kiểu | Máu | Tấn công | P.Thủ | Hình |
|---|---|---|---|---|---|---|---|
| 337 Hỏa Vệ Binh | 225 | Hỏa | tỷ thí | 4.905 | 1.885 | 94 | 100660 |
| 338 Võ Sư Liệt Hỏa | 226 | Hỏa | tỷ thí | 4.945 | 1.933 | 94 | 101060 |

Test: core `the_main_chain_runs_from_1_to_112` (tỷ thí Hỏa Vệ ×3, quà 96), server
`the_hoa_diem_son_chain_has_maps_for_every_goal`.

## Chuỗi Vạn Độc Trạch (97–104)

Project đặt (30/12): Tiên Ông báo khói độc từ núi lửa tràn qua núi xuống đầm lầy rừng tre **Vạn Độc Trạch** (M33, cấp 230,
cổng 102931 ở M31 x 4448 ↔ 102833 cột 3 của M33). Xà Thần của miếu trong đầm bị khói độc nhập, hóa thành **Vạn Độc Xà
Vương**. Dữ liệu ở khối "Chuỗi Vạn Độc Trạch" của `world.toml` (viết tay, sau chuỗi Hỏa Diệm Sơn), quái thường ở khối "Quái
M33 vẽ mới" (`design/mob-art/wire.py`, hình `design/mob-art/ai/m33.py`), NPC trong khối M33 (hình 110660–110700,
`design/npc-art/npcs_m33.py`).

- Khuôn như 89–96: bước cấp đầu, mỗi loại quái 20 con (Nê Thủy Quái 3, boss 1), báo cáo về Già Bản Mộc Thủy (104 về tới Bạch Vân Tiên Ông như 96). Xu nối từ
  96 (+60 mỗi nhiệm vụ, 104 hạ boss ×2,3); EXP theo tỉ lệ như 89–96 (0,32 % / 0,71 % số EXP lên cấp của bước đầu).
- M33 khoá cấp 230 và nhiệm vụ 97 trên Bản đồ thế giới (như M30 với 81); ô M33 vẽ thêm lên mm.png dưới Hỏa Diệm Sơn
  (`design/map-art/ai/worldmap_m33`). Dòng 31 (M32 Chiến Trường Tranh Bá) đóng giữ chỗ, M33 là dòng 32.
- Tỷ thí ở trại cuối map: 347 Kiếm Khách Rừng Tre (NPC 193) ×3, 348 Thủy Trại Chủ Hắc Ngạc (NPC 194); hình và chỉ
  số như 337, 338.
- Chính xác / né: quái ngoài M31, M33 có số theo dải 10 cấp (221–230: 2978 / 1261, mỗi dải +135 / +57), nên 231–240 là
  3113 / 1318, 241–250 là 3248 / 1375 (`HIT_BANDS` trong wire.py; tỷ thí, boss ghi tay). Thiếu hai dòng thì server lấy
  250 / −250, quái đánh trượt gần hết.

| NPC | Chỗ (x, y) | Ở |
|---|---|---|
| 190 Già Bản Mộc Thủy | 160, 736 | mặt hàng 24 trước Nhà Sàn, cạnh vòng xoáy từ M31 (người giao nhiệm vụ) |
| 191 Lang Y Tô Diệp | 672, 640 | mặt hàng 21 bên trái Dược Lư |
| 192 Thủ Miếu Lão Xà | 2592, 672 | mặt hàng 22 trước Miếu Xà Thần |
| 193 Kiếm Khách Rừng Tre | 4384, 736 | mặt hàng 24, trại tỷ thí cuối map (cặp tỷ thí với Hắc Ngạc) |
| 194 Thủy Trại Chủ Hắc Ngạc | 4480, 736 | mặt hàng 24, trại tỷ thí cuối map |

| # | Cấp | Tên | Người giao | Các bước (sau bước cấp) | Thưởng EXP / Xu |
|---|---|---|---|---|---|
| 97 | 232 | Khói Độc Tràn Qua Núi | Tiên Ông (171) | đến Vạn Độc Trạch (M33) → Già Bản Mộc Thủy (190) | 21.220 / 6.480 |
| 98 | 234 | Cóc Độc Bên Bờ | Già Bản (190) | Độc Thiềm ×20 → Già Bản | 21.750 / 6.540 |
| 99 | 236 | Thuốc Giải Của Lang Y | Già Bản | Lang Y Tô Diệp (191) → Xích Hoàn Xà ×20 → Tô Diệp → Già Bản | 22.270 / 6.600 |
| 100 | 239 | Đầm Lầy Dậy Sóng | Già Bản | Ngạc Đầm Lầy ×20, Nấm Độc Yêu ×20 → Già Bản | 23.060 / 6.660 |
| 101 | 241 | Miếu Xà Thần | Già Bản | Thủ Miếu Lão Xà (192) → Độc Phong ×20 → Lão Xà → Già Bản | 23.590 / 6.720 |
| 102 | 244 | Bình Độc Của Cổ Độc Sư | Già Bản | Cổ Độc Sư ×20 → Tô Diệp → Già Bản | 24.420 / 6.780 |
| 103 | 246 | Thử Thách Thủy Trại | Già Bản | tỷ thí Kiếm Khách Rừng Tre (193, 347) ×3, Thủy Trại Chủ Hắc Ngạc (194, 348) → Già Bản | 24.970 / 6.840 |
| 104 | 248 | Độc Môn | Già Bản | Nê Thủy Quái ×3, hạ Vạn Độc Xà Vương (346) → Lão Xà → Già Bản → Tiên Ông (lời kết) | 56.640 / 15.870 |

### Quái M33 Vạn Độc Trạch

Cấp như M31 dời lên 20, chỉ số cùng công thức. Mỗi loại một mặt đất riêng (`ZONES`); Độc Thiềm, Độc Phong, Cổ Độc Sư mỗi làn
một mặt (danh sách). Làn tránh NPC và chỗ để trống quanh chúng (`AVOID`: mặt 24 cột 0–9, mặt 21 cột 18–24, mặt 22 cột 77–90,
mặt 24 cột 134–149). Nê Thủy Quái canh Độc Môn trên đỉnh (`GUARD`, 3 làn cột 60–66, 69–75, 78–84) như Hỏa Môn Vệ. Ngạc Đầm
Lầy và Nê Thủy Quái có đòn ném (khuôn 100100, 100470 có động tác 5): cầu nước độc và cục bùn vẽ lại bằng `ai/roam_fx.py`.
Chưa có đồ rơi riêng.

| Quái | Cấp | Hệ | Kiểu | Ô sinh | Máu | Tấn công | P.Thủ | Hình |
|---|---|---|---|---|---|---|---|---|
| 339 Độc Thiềm | 232 | Thủy | nhanh | 793–794 | 4.716 | 1.678 | 3.700 | 102440 |
| 340 Xích Hoàn Xà | 234 | Hỏa | vua | 795–796 | 5.576 | 1.354 | 3.060 | 102450 |
| 341 Ngạc Đầm Lầy | 236 | Thủy | trau | 797–798 | 6.725 | 1.093 | 2.430 | 102460 |
| 342 Nấm Độc Yêu | 239 | Lôi | trau | 799–800 | 6.775 | 1.107 | 2.500 | 102470 |
| 343 Độc Phong | 241 | Lôi | nhanh | 801–802 | 4.823 | 1.745 | 4.010 | 102480 |
| 344 Cổ Độc Sư | 244 | Hỏa | vua | 803–804 | 5.716 | 1.414 | 3.340 | 102490 |
| 345 Nê Thủy Quái | 247 | Thủy | to | 805–807 | 8.637 | 2.148 | 1.950 | 102500 |
| 346 Vạn Độc Xà Vương (boss) | 248 | Lôi | boss | 820 | 300.000 | 3.410 | 48 | 102510 |
| 347 Kiếm Khách Rừng Tre | 245 | Thủy | tỷ thí | – | 5.157 | 2.059 | 99 | 100660 |
| 348 Thủy Trại Chủ Hắc Ngạc | 246 | Thủy | tỷ thí | – | 5.198 | 2.110 | 99 | 101060 |

Vạn Độc Xà Vương tính như Hắc Viêm Ma: Vệ Xích Hóa Ma nhân theo cấp (máu × quái thường cấp 248/190, làm tròn chục nghìn),
đánh ×2,37 quái thường cùng cấp; một chỗ (spawn 820, x 2336, y 160) trên làn Nê Thủy Quái giữa, lệch con thường 806 một ô như 760 với 744, hồi 60 s, boss bản đồ máu
chung như 760. Ô sinh thường 793–807 (còn chỗ tới 819).

Test: core `the_main_chain_runs_from_1_to_112` (tỷ thí Kiếm Khách Rừng Tre ×3, quà 104, kết ở M16),
`world_map_and_portal_kinds_are_checked` (mốc (33, 97)), travel `closed_regions_blocked_exits_and_world_map_signs`
(M33 dòng 32), server `the_van_doc_trach_chain_has_maps_for_every_goal`.

## Chuỗi Bích Hải Đảo (105–112)

Project đặt (30/12): sau 104, vệt khí đen cuối của Thiên Ấn trôi ra biển Đông tới **Bích Hải Đảo** (M34, cấp 250, cổng
103033 ở M33 x 4288 ↔ 102934 cột 3 của M34), làm mê **Ngư Long Vương** giữ cổng Long Cung. Dữ liệu ở khối "Chuỗi Bích Hải
Đảo" của `world.toml` (sau chuỗi Vạn Độc Trạch), quái thường ở khối "Quái M34 vẽ mới" (`design/mob-art/wire.py`, hình
`design/mob-art/ai/m34.py`, tô tay hai tông theo `ai/m34_review_mau.md`), NPC trong khối M34 (hình 110710–110750,
`design/npc-art/npcs_m34.py`). Không quái nào mang ốc, sò, sao biển, san hô (chủ game chê trên map).

- Khuôn như 97–104: bước cấp đầu, mỗi loại quái 20 con (Dạ Xoa 3, boss 1), báo cáo về Lão Ngư Ông Hải (112 về tới Bạch
  Vân Tiên Ông). Xu nối từ 104 (+60 mỗi nhiệm vụ, 112 hạ boss ×2,3); EXP 0,32 % / 0,71 % số EXP lên cấp của bước đầu.
- M34 khoá cấp 250 và nhiệm vụ 105 trên Bản đồ thế giới (như M33 với 97); ô M34 vẽ thêm lên mm.png dưới Vạn Độc Trạch
  (`design/map-art/ai/worldmap_m34`), dòng 33.
- Tỷ thí ở trại mũi đảo: 357 Nữ Hiệp Sóng Bạc (NPC 198) ×3, 358 Hải Khấu Râu Đỏ (NPC 199); hình và cách tính như 347, 348.
- Chính xác / né theo dải 10 cấp nối tiếp: 251–260 là 3383 / 1432, 261–270 là 3518 / 1489 (`HIT_BANDS`).

| NPC | Chỗ (x, y) | Ở |
|---|---|---|
| 195 Lão Ngư Ông Hải | 288, 736 | mặt hàng 24 trong Làng Chài, cạnh vòng xoáy từ M33 (người giao nhiệm vụ) |
| 196 Chị Lái Đò Sương | 1440, 768 | mặt hàng 25 bên trái Bến Thuyền |
| 197 Bà Từ Lăng Ông | 3328, 672 | mặt hàng 22 trước Lăng Ông |
| 198 Nữ Hiệp Sóng Bạc | 4384, 640 | mặt hàng 21, trại tỷ thí mũi đảo |
| 199 Hải Khấu Râu Đỏ | 4480, 640 | mặt hàng 21, trại tỷ thí mũi đảo |

| # | Cấp | Tên | Người giao | Các bước (sau bước cấp) | Thưởng EXP / Xu |
|---|---|---|---|---|---|
| 105 | 252 | Sóng Đen Biển Đông | Tiên Ông (171) | đến Bích Hải Đảo (M34) → Lão Ngư Ông Hải (195) | 26.630 / 6.900 |
| 106 | 254 | Hải Âu Cướp Cá | Lão Ngư (195) | Hải Âu Tặc ×20 → Lão Ngư | 27.190 / 6.960 |
| 107 | 256 | Bến Thuyền Xao Động | Lão Ngư | Chị Lái Đò Sương (196) → Rái Cá Xiên Cá ×20 → Lái Đò → Lão Ngư | 27.740 / 7.020 |
| 108 | 259 | Mực Đen Dưới Ghềnh | Lão Ngư | Bạch Tuộc Mực ×20, Sứa Điện ×20 → Lão Ngư | 28.570 / 7.080 |
| 109 | 261 | Lăng Ông Nam Hải | Lão Ngư | Bà Từ Lăng Ông (197) → Cá Nóc Gai ×20 → Bà Từ → Lão Ngư | 29.130 / 7.140 |
| 110 | 264 | Đao Khách Sa Ngư | Lão Ngư | Sa Ngư Đao Khách ×20 → Lão Ngư | 29.960 / 7.200 |
| 111 | 266 | Thử Thách Mũi Đảo | Lão Ngư | tỷ thí Nữ Hiệp Sóng Bạc (198, 357) ×3, Hải Khấu Râu Đỏ (199, 358) → Lão Ngư | 30.510 / 7.260 |
| 112 | 268 | Cổng Long Cung | Lão Ngư | Dạ Xoa Long Cung ×3, hạ Ngư Long Vương (356) → Bà Từ → Lão Ngư → Tiên Ông (lời kết) | 68.920 / 16.840 |

### Quái M34 Bích Hải Đảo

Cấp như M33 dời lên 20, Máu và Tấn công cùng công thức; P.Thủ theo luật 100 % độ trâu Luyện Ngục
([world-data.md](world-data.md)). Mỗi loại một mặt đất riêng (`ZONES`); Cá Nóc Gai, Sa Ngư mỗi làn một mặt.
Làn tránh NPC (`AVOID`, hàng làn: 23 cột 0–11, 24 cột 43–53, 21 cột 102–112, 20 cột 134–149). Dạ Xoa canh cổng Long
Cung trên đỉnh (`GUARD`, 3 làn cột 60–66, 69–75, 78–84). Bạch Tuộc Mực có đòn ném (khuôn 100470): cục mực bay và mực bắn
vẽ lại bằng `ai/roam_fx.py`. Sa Ngư thu 0,8 (khuôn gấu to hơn con canh). Chưa có đồ rơi riêng.

| Quái | Cấp | Hệ | Kiểu | Ô sinh | Máu | Tấn công | P.Thủ | Hình |
|---|---|---|---|---|---|---|---|---|
| 349 Hải Âu Tặc | 252 | Lôi | nhanh | 821–822 | 4.954 | 1.828 | 4.370 | 102520 |
| 350 Rái Cá Xiên Cá | 254 | Thủy | vua | 823–824 | 5.856 | 1.474 | 3.620 | 102530 |
| 351 Bạch Tuộc Mực | 256 | Thủy | trau | 825–826 | 7.061 | 1.189 | 2.890 | 102540 |
| 352 Sứa Điện | 259 | Lôi | nhanh | 827–828 | 5.037 | 1.880 | 4.580 | 102550 |
| 353 Cá Nóc Gai | 261 | Hỏa | vua | 829–830 | 5.954 | 1.516 | 3.800 | 102560 |
| 354 Sa Ngư Đao Khách | 264 | Hỏa | trau | 831–832 | 7.195 | 1.227 | 3.060 | 102570 |
| 355 Dạ Xoa Long Cung | 267 | Lôi | to | 833–835 | 9.057 | 2.328 | 2.300 | 102580 |
| 356 Ngư Long Vương (boss) | 268 | Thủy | boss | 840 | 310.000 | 3.690 | 50 | 102590 |
| 357 Nữ Hiệp Sóng Bạc | 265 | Thủy | tỷ thí | – | 5.409 | 2.233 | 104 | 100660 |
| 358 Hải Khấu Râu Đỏ | 266 | Hỏa | tỷ thí | – | 5.452 | 2.288 | 104 | 101060 |

Ngư Long Vương tính như Vạn Độc Xà Vương: máu × quái thường "vua" cấp 268/248 (làm tròn chục nghìn), thủ cùng tỉ lệ, đánh
×2,37 quái thường cùng cấp; một chỗ (spawn 840, x 2336, y 160) trên làn Dạ Xoa giữa, hồi 60 s, boss bản đồ máu chung như 820.
Ô sinh thường 821–835 (còn chỗ tới 839).

Test: core `the_main_chain_runs_from_1_to_112` (tỷ thí Nữ Hiệp Sóng Bạc ×3, quà 112, kết ở M16),
`world_map_and_portal_kinds_are_checked` (34 dòng, mốc (34, 105)), travel `closed_regions_blocked_exits_and_world_map_signs`
(M34 dòng 33), layout `m34_mobs_walk_their_own_ground_and_leave_the_npc_spots_free`, server
`the_bich_hai_dao_chain_has_maps_for_every_goal`.

## Nhiệm vụ tân thủ

Nhiệm vụ đầu tiên của nhân vật mới trong game 1.2.0, đi kèm lớp hướng dẫn của client. "Trở Về Thanh Khê" chỉ mở khi
xong nhiệm vụ này.
Lớp hướng dẫn (lời chào, ba màn giới thiệu, bàn tay chỉ) chạy hoàn toàn trên client: [docs/app/newbie-guide.md](../../../docs/app/newbie-guide.md).

| Bước | Chữ trên khung nhiệm vụ | Xong khi (client gửi OpenPanel) |
|---|---|---|
| 0 | "Mở bảng thông tin hướng dẫn" [Đo] | mở Cẩm nang (`panel = "guide"`, byte 0) |
| 1 | "Mở bảng thông tin nhân vật" [Đo] | mở bảng Bản thân (`character`, 1) |
| 2 | "Mở bảng t…" (ảnh chỉ thấy chừng này; đang ghi "Mở bảng thông tin nhân vật") | bảng Bản thân ở tab Chỉ số (`stats`, 2) |
| 3 | "Mở bảng t…" (như trên) | bảng Bản thân ở tab Kỹ năng (`skills`, 3) |

- **Thưởng 88 kinh nghiệm, 630 Xu, không có đồ** [Đo 02/12, nick phamnguyen, `captures/pn1-2026-12-02/t10.png`:
  "Bạn vừa hoàn thành nhiệm vụ: Nhiệm vụ tân thủ"]. Nhân vật cấp 1 lên cấp 2.
- Bốn bước và điều kiện từng bước: REA 1.2.0 (`com.g.u.sqe` chọn bước, `sqe.c` 0x37880ac là điều kiện xong;
  `captures/evidence-newbie-guide/report.md`). Client gốc gửi **`c2s/1194` rỗng** một lần mỗi bước (cờ bit `sqa.v`);
  bản làm lại gửi gói riêng **OpenPanel `u8 bảng`** để server kiểm đúng bảng của bước. Bảng khác bước hiện tại, mở
  lại bảng cũ hay nhiệm vụ đã xong: không đổi gì.
- Project đặt: mã nhiệm vụ 1, người giao Già Làng Trần Bá (102, game gốc: Hương Lão Trần Bá). Thưởng của "Trở Về Thanh Khê" vẫn là 88 kinh
  nghiệm, 630 Xu và một vũ khí, đo ở các bản trước 1.2.0 (log 14 nick: "Xong nhiệm vụ Trở Về Thanh Khê: 88 kinh
  nghiệm, 630 …, 1 Ngư Tinh Kiếm"); bản 1.2.0 có đổi thưởng này không thì chưa đo.
- **Còn mở:** chữ đầy đủ của bước 2, 3; server gốc trả gì sau mỗi `c2s/1194` (chưa bắt gói nhiệm vụ 1); EXP trên máy
  là 37,6% sau khi lên cấp 2, còn bảng EXP của server (cấp 2: 50 → 150) cho 38/100 = 38%.

## Phần thưởng

- EXP và Xu: số như game gốc [Đo]. Game gốc trả phần tiền của nhiệm vụ bằng một loại tiền khoá riêng; bản này đã bỏ loại tiền đó và trả Xu cùng số (dòng thưởng "N Xu").
- Nhiệm vụ 2 cho một vũ khí trong 7 loại (`one_of`). Món ngẫu nhiên chọn theo mã nhân vật và nhiệm vụ, để lần nhận lại
  sau khi túi đầy ra cùng món.
- Nhiệm vụ 3 cho bộ Hào Kiệt và Nón Lá với nhân vật nam, bộ Áo Lụa, Giày Lụa, Khăn Vòng với nhân vật nữ (`female`).
- Nhiệm vụ 4 cho Nhẫn Trơn và Dây Chuyền Trơn.
- Chỉ số đồ là giá trị hay gặp nhất trên đồ thật; game gốc có thêm một chỉ số phụ bốc ngẫu nhiên.
- **Không có thưởng điểm tiềm năng hay điểm kỹ năng.** Game gốc chỉ cho điểm khi lên cấp; 620 lần trả nhiệm vụ đều chỉ
  có EXP, tiền, đồ [Đo] ([characters.md](characters.md#cấp-và-exp)).

## Các bước

| Loại bước | Chữ trong game | Xong khi |
|---|---|---|
| `level` | "Đạt cấp độ N" | nhân vật đạt cấp `level` (tự bỏ qua nếu đã đủ); giữ nhiệm vụ chờ tới khi đủ cấp, như game gốc |
| `talk` | "Nói chuyện với X", "Báo cáo với X" | nói chuyện với NPC `npc` (đứng gần) |
| `give` | "Đưa 5 Bình máu nhỏ cho Thợ Rèn" (bộ mẫu) | nói chuyện với NPC `npc` khi trong túi có đủ `count` món `item`; số đó bị trừ. Chưa đủ thì NPC nói "Cậu mới có a/b X. Đủ rồi hãy quay lại nhé." |
| `kill` | "Tiêu diệt X" | thắng `count` trận với quái `mob` |
| `reach` | "Trinh sát X", "Đến vùng đất X" | vào bản đồ `map` qua cổng (tự bỏ qua nếu đang ở đó) |
| `stat` | "Nâng điểm tiềm năng" | cộng ít nhất 1 điểm tiềm năng |
| `skill` | "Sử dụng điểm kỹ năng" | học hay nâng một kỹ năng; như game gốc, đã học kỹ năng nào từ trước thì xong ngay [Đo] |
| `damage` | "Gây 500 sát thương lên Thủ Lĩnh Sơn Tặc" | gây đủ `amount` sát thương lên quái `mob`, cộng dồn qua các trận, thắng hay thua. Boss chưa dùng chung HP giữa nhiều người như game gốc |
| `open` | "Mở bảng thông tin hướng dẫn" | client báo đã mở bảng `panel` (gói OpenPanel); chỉ Nhiệm vụ tân thủ dùng |
| `duel` | "Tỷ thí với Võ Quan Đinh Mộc", "Đánh bại X" | nói chuyện với NPC `npc` thì vào trận với quái `mob` của NPC (BattleStart có mã spawn 0); thắng `count` lần là xong (mặc định 1; nhiệm vụ 59 "Đánh bại Lính Lam Lĩnh" 3 lần [Đo]). Game gốc hỏi "Cậu đã sẵn sàng chiến đấu chưa." trước, ở đây vào trận ngay |

Quái tỷ thí không được đứng trên bản đồ: thắng quái đó ở đâu cũng tính là thắng tỷ thí (và ngược lại tính vào bước
diệt quái).

<a id="bước-đạt-cấp"></a>

## Bước đạt cấp: tìm đường tới quái gợi ý

Khác gốc có chủ ý (người chơi thử 08/12: cấp 5 chờ "Đạt cấp độ 6" bấm nhiệm vụ thì chỉ được "Bước này không tự tìm đường
được", không biết đi đâu). Game gốc gửi bước `level` là loại 0 (không tự tìm đường); bản làm lại gửi như bước diệt quái
(QuestGoals loại 2 + mã quái, QuestMaps là bản đồ của quái), nên bấm nhiệm vụ thì tự đi tới quái để đánh lên cấp.

- Quái: quái thường (không boss) có ô sinh ở bản đồ nhân vật vào được (vùng Bản đồ thế giới mở, đủ cấp, đã nhận nhiệm vụ
  mở vùng: `travel::can_enter`); lấy con cấp cao nhất không quá cấp nhân vật + 2 (`LEVEL_STEP_MOB_ABOVE`; cùng cấp lấy mã
  nhỏ hơn), không có thì con cấp thấp nhất (`quests::level_step_mob`). Cấp 5: Heo Mọi (cấp 7) ở M1; cấp 10: Sói Xám
  (cấp 11) ở M2.
- Bản đồ gửi đi chỉ gồm bản đồ vào được, theo thứ tự `[[spawn]]`.
- Lên cấp giữa bước này (chưa đủ cấp) thì server gửi lại Quests, QuestGoals, QuestMaps, MapGraph để quái gợi ý theo cấp mới.
- Chỉ đổi server, không đổi giao thức: client đã phát hành đọc được.

## Cách tính

Server quyết định hết; client chỉ báo việc mình làm (TalkNpc, UsePortal, OpenPanel), không bao giờ báo "đã xong".

1. Mỗi sự kiện (nói chuyện, thắng trận, vào bản đồ, lên cấp, cộng điểm, học kỹ năng) đi qua các nhiệm vụ đang làm:
   bước hiện tại khớp thì cộng tiến độ, đủ thì sang bước sau.
2. Bước đã thoả sẵn (`level` đủ cấp, `reach` đang ở bản đồ đó, `skill` đã học kỹ năng) được bỏ qua ngay.
3. Hết bước thì trả thưởng: EXP (có thể lên cấp), Xu, đồ vào túi. Túi không đủ chỗ thì nhiệm vụ chờ nhận thưởng,
   server báo "Túi đầy…"; dọn túi rồi nói chuyện với NPC giao nhiệm vụ để nhận.
4. Sau đó tự nhận các nhiệm vụ vừa đủ điều kiện (cấp, nhiệm vụ trước), như nhiệm vụ chính trong game; lặp tới khi
   không còn gì đổi (tối đa 64 vòng, phòng dữ liệu có chuỗi nhiệm vụ tự xong quá dài).
5. Nói chuyện với NPC thì phải đứng gần NPC ([movement.md](movement.md#không-có-báo-cáo-từ-xa)). Nói chuyện mà không
   khớp bước nào thì NPC trả lời và menu của mình như game gốc ([npc-menu.md](npc-menu.md)); lời nhiệm vụ có một nút OK.
6. Nhiệm vụ đã bị xoá khỏi dữ liệu thì giữ nguyên tiến độ, không làm gì.

Mỗi thao tác chạy trong `Store::update_player`: đọc nhân vật, túi, tiến độ nhiệm vụ, xử lý, rồi lưu phần đã đổi
**trong một transaction**, có khoá dòng nhân vật (`SELECT … FOR UPDATE`). Mỗi nhân vật chỉ một kết nối trong game;
khoá dòng vẫn giữ cho hai thao tác cùng lúc trên một nhân vật không mất cái nào (có test trên PostgreSQL).
