# Đồ cấp 151: điều tra đồ 51 / 101 và plan vẽ

Điều tra ngày 06/12 trên tấm gốc trong `games/Assets/GameAssets/` (characters, weapons, items) và `data/items.json`. Hai bộ
thử (Thiên Ấn, Phượng băng) đã vẽ rồi xoá theo yêu cầu người dùng (06/12); plan hiện tại là 5 vũ khí mới ở [mục 5](#5-plan-5-vũ-khí-151-0612).

Ảnh ghép không giữ trong repo (là hình gốc của game, xem lại thì sinh ra): `python3 design/gear-art/study_boards.py` ra
`design/gear-art/study/` (thư mục bị bỏ qua khi commit):

| Ảnh | Nội dung |
|---|---|
| `b101_a.png`, `b101_b.png` | 4 bộ cấp 101, nam và nữ, mặc cả bộ: đứng, chạy, chém 4 bước |
| `b101_nowpn.png` | Cùng 4 bộ không vũ khí: 8 động tác, để thấy nón và áo |
| `b51_a.png`, `b51_b.png` | 10 bộ cấp 51 |

Icon từng món xem thẳng trong `games/Assets/GameAssets/items/`.

Ghép bằng `design/gear-art/compose.py`, đọc `.meta` v3 như [character-sprites](../app/character-sprites.md). Ảnh ghép để
nguyên màu tóc xám xanh: game đổi màu tóc bằng shader, công cụ ghép không đổi.

## 1. Đồ cấp 51 và 101 đang có

Đồ chia bậc theo cấp: 1, 21, 51, 101 có đủ bộ. Các cấp lẻ 11–99 chỉ có một loại món. Cấp 159 chỉ có nhẫn "Ngừng dùng".

**Cấp 101: 4 bộ, mỗi bộ 9 món, cùng một chủ đề:**

| Bộ | Nón nam / nữ | Áo nam / nữ | Vũ khí | Nhẫn | Giày nam / nữ | Dây chuyền |
|---|---|---|---|---|---|---|
| Tiên | Tiên Mão 94000 / 98000 | Tiên Bào 74000 / Tiên Y 78000 | Tiên Kiếm 89100 | Tiên Nhẫn | Tiên Hài | Tiên Liên |
| Ma | Ma Ấn 94100 / 98100 | Ma Giáp 74100 / 78100 | Ma Kiếm 89000 | Ma Nhẫn | Ma Hài | Ma Liên |
| Tử Thần | Mặt Nạ Tử Thần 94200 / 98200 | Áo Tử Thần 74200 / 78200 | Lưỡi Hái Tử Thần 89200 | Nhẫn Tử Thần | Giày Tử Thần | Dây Chuyền Tử Thần |
| Thần Long | Nón Thần Long 94300 / 98300 | Giáp Thần Long 74300 / 78300 | Đao Thần Long 89300 | Nhẫn Thần Long | Giày Thần Long | Dây Chuyền Thần Long |

Thêm 2 kiếm lẻ: Lôi Kiếm 400600 và Hỏa Kiếm 401100. Cùng bậc còn có Cánh Tiên, Cánh Quỷ và Huyết Châu. Số là tấm hình trên người.

Cấp 51 có 6 bộ theo tên: Đại Tướng, Anh Hùng, Long Quân / Âu Cơ, Quỷ / Phù Thủy, Ma Cà Rồng, Chữ Thập.
- Mỗi bộ: nón, áo, nhẫn, giày, dây chuyền.
- Vũ khí không theo bộ, có 14 cây.

Đồ có được qua chế tạo ở Thợ rèn: `[[craft]]` "Nón Bậc I/II/III" ở cấp 21 / 51 / 101, mỗi loại món một công thức, ra ngẫu nhiên một món
cùng ô và cùng cấp (`game-server/data/world.toml`).

**Từ 51 lên 101 đồ thay đổi thế nào** (xem ảnh): đây là chuẩn để làm 151 "to hơn nữa".

- **Nón:**
  - Bậc 51 là băng đô, vòng, khăn; tóc người chơi vẫn là chính.
  - Bậc 101 trùm cả đầu và vẽ luôn tóc riêng: sừng Ma, mặt nạ Tử Thần + tóc dài, mũ vàng Thần Long + tóc dựng, búi tóc hồng Tiên nữ.
- **Áo:**
  - Bậc 51 là áo hay giáp đơn.
  - Bậc 101 có áo choàng hoặc khăn bay (Thần Long khăn đỏ, Tử Thần áo choàng đen đỏ, Tiên dải lụa xanh), hoạ tiết theo chủ đề (đầu lâu, vảy rồng, vân mây).
- **Vũ khí:**
  - Bậc 51 dài khoảng một thân người, khung tối đa 138 × 168 (80600) tới 164 × 226 (83100).
  - Bậc 101 dài gần gấp đôi người, khung tới 328 × 266 (89200).
  - Vệt chém bậc 101 là mảng màu lớn đặc theo chủ đề: tím Ma, tím than Tử Thần, đỏ cam Thần Long, vàng Tiên.
- **Màu:** bậc 101 dùng vàng làm điểm nhấn chung, và mỗi bộ một cặp màu chính: Tiên vàng + xanh ngọc / hồng, Ma đen + tím, Tử Thần đen + đỏ, Thần Long vàng + đỏ.

## 2. Một món gồm những hình gì

| Món | Hình trên người | Icon |
|---|---|---|
| Nón (nam, nữ riêng) | Tấm nhân vật 10 động tác, 12–23 khung (94300: 12, 94100: 23) | Có |
| Áo (nam, nữ riêng) | Tấm 10 động tác, **luôn 27 khung**, gồm cả tay, chân, giày | Có |
| Vũ khí (chung) | Tấm 10 động tác, 15–18 khung, có cả vệt chém | Có |
| Nhẫn, dây chuyền | Không hiện trên người | Có |
| Giày (nam, nữ riêng) | Không có lớp riêng: giày trên người là của tấm áo | Có |

**Mỗi bộ cần 5 tấm nhân vật** (2 nón, 2 áo, 1 vũ khí), khoảng 110 khung, và **9 icon**.

### Tấm nhân vật

- Khuôn chung theo [character-sprites](../app/character-sprites.md):
  - khung chung 168 × 162, quay mặt sang trái;
  - 10 động tác có số bước `2, 6, 4, 2, 3, 4, 3, 1, 1, 1`;
  - mỗi bước là (khung, dx, dy), `.meta` v3 = tên tấm + 99.
  - Tấm png dài tối đa 2048.
- Động tác nhìn trên ảnh:
  - 0 đứng thở, 1 chạy, 2 chém 4 bước (giơ, vung có vệt, theo đà, thu);
  - 3 đứng nhìn chéo, 4 nhảy / lơ lửng, 5 quay lưng (leo thang);
  - 6–9 chưa đặt tên.
- Thứ tự vẽ: thân 99000 → mặt → **nón hoặc tóc** → áo → vũ khí.
  - **Đội nón thì không vẽ tóc**. Nón bậc 101 phải vẽ cả tóc lộ ra.
  - Nón có tóc dùng `kind` 2 và mặt nạ `mN.png` (trắng = phần tóc): tóc ăn màu tóc người chơi.
  - Nón vẽ tóc màu riêng thì `kind` 0, không mặt nạ (94300, 98300 Thần Long: tóc nâu dựng, tóc xanh ngọc).
- **Vũ khí vẽ cuối, đè lên tay.** Tấm vũ khí chừa trống chỗ nắm tay, để bàn tay của lớp áo lộ ra giữa cán (Tiên Kiếm: khoảng
  trống giữa chuôi và núm). Vệt chém nằm trong khung vũ khí ở bước vung.
- **Hiệu ứng cường hoá** (quầng, lửa / sét / băng từ +5) không vẽ sẵn trong tấm vũ khí.
  - Game vẽ nó theo file `wfx_<meta>.dat` + 5 ảnh riêng cho từng vũ khí ([Hiệu ứng vũ khí](../app/character-sprites.md#hiệu-ứng-vũ-khí)).
  - 35 vũ khí gốc có file này. **Vũ khí mới không có file thì cường hoá không sáng**: phải sinh dữ liệu cho nó (việc riêng).

### Icon

- PNG 96 × 96. **Khung nền vẽ sẵn trong icon**, màu theo loại:
  - xanh lục (viền `D1E9D2`, nền `BDD8BA`) cho đồ nam;
  - hồng (`FCDEF6` / `DEBAD9`) cho đồ nữ;
  - be (`F7F2E9` / `E4CFBA`) cho vũ khí;
  - tím nhạt (`E4D3F0` / `CCB6D4`) cho nhẫn và dây chuyền;
  - xanh trắng (`F0F2FF` / `D8DDF0`) cho cánh.
- Món đặt to sát khung:
  - vũ khí nằm chéo góc trên phải → dưới trái;
  - giày vẽ một đôi lệch nhau;
  - dây chuyền vòng xích tròn, mặt đá ở dưới;
  - nhẫn nhìn nghiêng.
- Icon cùng bộ giống hình trên người: icon áo là bộ áo không người, icon nón là nón không đầu.

## 3. Cách vẽ (đo trên tấm gốc)

- **Flash vector như quái và NPC:**
  - nét viền màu, dày đều khoảng 2 px ở tấm (1 px trên màn);
  - viền vàng là nâu đỏ, viền tím là tím than;
  - chỉ đồ đen mới viền gần đen (74200: V 0,00; 74100: V 0,13);
  - viền mảng màu sáng có V khoảng 0,20–0,42 với S cao.
- **Mảng phẳng + 1–2 nấc bóng cel + vệt bóng trắng dài** trên kim loại và đá. Không có vân, sạn, lông, nếp vải nhỏ.
- Mỗi khung có 2.500–5.600 màu. Số màu cao là do mép khử răng cưa, không phải vân.
- Đá quý: hình tròn hay hình thoi, một màu đậm, một chấm sáng trắng.
- **Trang trí ít mà to:**
  - Thần Long: 3–4 gai vàng to trên mũ, vảy đao là 6 răng lớn chứ không phải vảy nhỏ;
  - Ma: đầu lâu một mảng, sừng trắng hai nấc bóng.
- Các dấu "AI" người dùng đã bắt ở NPC, quái, pet ([art-hand-drawn-look] trong memory, [npc-art](npc-art.md)) đều phải tránh:
  - sợi tóc, nếp nhăn, vảy dày, thêu dày;
  - nét vụn, viền gợn hay đứt, sạn, mờ, chấm lấm tấm;
  - chuyển màu bẩn, viền dày hơn đồ gốc.
- Chuyển màu phải là **đậm → nhạt trơn** như vẽ tay.

## 4. Plan vẽ đồ 151

**Bước 0. Đã chốt với người dùng (06/12):**
- 4 bộ như bậc 101, chủ đề theo truyện Thiên Môn / Mẫu Sơn. Tên từng bộ còn chờ duyệt, gợi ý: Thiên Ấn, Phượng Hoàng, Thanh Long, Hóa Ma.
- Làm thử 1 bộ trước.
- Món lấy bằng chế tạo "Bậc IV" ở Thợ rèn (cấp 151, ra ngẫu nhiên một món cùng ô, như Bậc I–III).
- Vũ khí phải sáng khi cường hoá: làm luôn file `wfx` (bước 5).
- Còn mở: có vũ khí lẻ ngoài bộ không.

**Kết quả hai bộ thử (06/12), đã xoá hình, giữ công cụ** (`design/gear-art/`: `gear_art.py`, `gear_sheet.py`, `gear_wfx.py`,
`mirror_gear.py`, `sets.py`, `prompts/`):
- Thiên Ấn (kiếm, trắng ngà + xanh hoàng gia) đã duyệt cả icon, dáng đứng và 5 tấm; Phượng băng (giáo, bạc + xanh băng) làm tới tấm.
- Bài học dùng cho mọi món sau:
  - món kiểu mới phải vẽ vào ô trống (`gear_art.py freein`), icon cũ chỉ làm mẫu nét; sửa từ icon cũ thì ra giống món cũ;
  - vẽ tấm ở cỡ lớn ngay lượt đầu (`gear_sheet.py freshin`, ×2–2,6 cỡ game); Codex vẽ nhỏ thì nét gợn, "nhìn AI";
  - đầu nhân vật dưới lớp nón là đầu trọc: nón phải vẽ cả tóc, không thì mặt trước lộ da đầu;
  - `gear_wfx.py` chép ảnh lửa / sét / băng của khuôn, mà các ảnh đó có vẽ sẵn bóng vũ khí khuôn (giáo trên khuôn lưỡi hái lộ
    vệt lưỡi hái ở bậc 4). Vũ khí khác dáng khuôn phải có ảnh hệ mới (mục 5).

**Bước 1. Icon trước.** 9 icon mỗi bộ, rẻ, dùng để duyệt kiểu dáng cả bộ trước khi vẽ lên người.
- Cách vẽ: Codex vẽ theo dải mẫu như NPC v2.
  - Dải có 3 icon gốc cùng loại (ví dụ 3 nón 101) và một ô trống.
  - Mô tả bộ mới, Codex vẽ món mới vào ô trống.
- Khung nền: cắt khung nền từ icon gốc cùng loại, dán món lên. Không để Codex vẽ khung.
- Kiểm ở 3× cạnh icon 101 cùng loại.

**Bước 2. Dáng đứng cả bộ.**
- Dải mẫu: 3 nhân vật mặc bộ 101 ở động tác 0 (ghép bằng `compose.py`) và một ô trống.
- Codex vẽ nhân vật mặc bộ 151, nam và nữ. Người dùng duyệt.

**Bước 3. Tách lớp, mỗi lớp lấy một tấm 101 làm khuôn.**
- Chọn tấm 101 có dáng gần nhất: ví dụ áo có áo choàng thì lấy 74200, nón trùm đầu thì lấy 94100.
- Lưới Codex cho từng tấm:
  - ô 1 là lớp đã duyệt ở bước 2;
  - các ô còn lại là khung của khuôn ở đủ 10 động tác, như lưới quái ([mob-art](mob-art.md)).
- Giữ nguyên bước (khung, dx, dy) của khuôn, chỉ đổi số tấm. Vì vậy tay, chân, tay cầm vũ khí, nhịp động tác khớp sẵn với thân 99000.
- Áo 27 khung, nên tách 2–3 lưới.
- Hình mới vẽ trong khuôn, không phải đổi màu khuôn (quy tắc không recolour).

**Bước 4. Nón:** làm mặt nạ tóc `mN.png` nếu tóc ăn màu người chơi. Không thì `kind` 0.

**Bước 5. Vũ khí:**
- vẽ vệt chém theo màu bộ;
- chừa chỗ nắm tay;
- sinh `wfx_<meta>.dat` + 5 ảnh để cường hoá có sáng: cần đọc thêm cách game dựng ảnh độ gần / quầng, hoặc tạm không sáng.

**Bước 6. Kiểm, mọi lần:**
- ghép đủ 10 động tác bằng `compose.py`;
- GIF đứng, chạy, chém;
- so 3× với bộ 101 cùng loại;
- số màu viền, mảng như mục 3;
- chụp trong bản sao Unity (không chạy Unity trong `games/`).

**Bước 7. Nối vào game khi người dùng bảo:**
- tấm vào `games/Assets/GameAssets/characters` (+ `.meta`), `npm run export:characters`;
- icon vào `items/`, `export:items`;
- món trong `data/items.json` và `world.toml` (chỉ số, chế tạo), test server.

**Khối lượng mỗi bộ:** 9 icon + 5 tấm (khoảng 110 khung). Nên làm thử 1 bộ (icon → dáng đứng → 1 tấm áo) trước khi làm hết.

**Số tấm đề xuất:** dải chưa dùng 74400… / 78400… (áo), 94400… / 98400… (nón), 89400… (vũ khí). Kiểm lại cho không trùng tấm có sẵn.

## 5. Plan 5 vũ khí 151 (06/12)

Người dùng: "5 vũ khí ở 151, khác tất cả các vũ khí kia và đẹp nhất". Chưa vẽ.

**Đã có trong game (không được giống):** 110 vũ khí trong `data/items.json`, còn dùng 33 món ở cấp 1, 21, 51, 101: đao, kiếm,
chùy, rìu, côn sắt, quạt lông, dù, lưỡi hái, trảo, chổi, muôi, cành gai, cá. Cấp 11, 31, 41, 61–91 chỉ có món "Ngừng dùng"
(dùng lại hình món khác). Cả 5 món dưới đây là loại game chưa có.

**Ràng buộc chung:** mọi vũ khí dùng chung một bộ động tác (10 động tác, bước `2, 6, 4, 2, 3, 4, 3, 1, 1, 1`) và cầm cùng một
chỗ ([mục 2](#tấm-nhân-vật)). Món mới chỉ khác hình vẽ, vệt chém và hiệu ứng; không có động tác đâm hay bắn riêng.

| # | Tên | Hình | Vệt chém | Màu | Khuôn tấm + wfx | Rủi ro |
|---|---|---|---|---|---|---|
| 1 | **Phán Quan Bút** | Bút lông lớn: cán ngọc chạm rồng, đầu lông đen vuốt nhọn, đuôi cán có ấn vàng | Một nét mực thư pháp lớn, đầu đậm, đuôi xơ | Đen mực, ngọc bích, vàng | Tiên Kiếm 89100 (thẳng, wfx 89199) | Thấp |
| 2 | **Bảo Liên Đăng** | Gậy ngắn, đầu là đèn hoa sen pha lê có ngọn lửa trong, cánh sen hơi mở | Vệt sáng vàng ấm, cánh sen bay theo | Hồng sen, vàng kim, trắng | Tiên Kiếm 89100 | Thấp; đầu đèn to hơn lưỡi kiếm nên ảnh hệ có thể hụt ở đầu đèn |
| 3 | **Nhật Nguyệt Luân** | Vòng lớn cầm ở thanh ngang trong lòng: nửa mặt trời có tia, nửa trăng lưỡi liềm bạc | Vệt tròn nửa vàng nửa bạc | Vàng cam, bạc, xanh đêm | Vũ Phiến 400300 (quạt tròn, wfx 400399) | Vừa: vẽ quá to thì nhìn như khiên |
| 4 | **Nhuyễn Tiên Long Cốt** | Roi xích đốt xương rồng, cán đầu rồng, đuôi mũi nhọn | Roi quất thành đường cong dài | Xám ngà, tím than, đỏ son | Lưỡi Hái 89200 (tầm với dài); wfx phải làm ảnh hệ mới | Cao: dây roi uốn khác nhau ở cả 18 khung mà vẫn liền |
| 5 | **Băng Long Kiếm** (thay Phượng Vũ Cung, rồi Phượng Linh Xoa, 07/12) | Kiếm to bản lưỡi pha lê băng nhiều mặt cắt, rồng vàng cuộn quanh ngọc băng ở chắn tay, cánh rồng lam bạc, quầng xanh | Vệt cánh rồng băng: lam đậm → xanh băng → trắng (trail run 2) | Lam sapphire, xanh băng, vàng | Khuôn Tiên Kiếm 89100, ×1.0 | Đã xong (`ai/kiem_rong`): cung bị bỏ vì cầm giữa thân và đòn đánh chạy tới chém; đinh ba 4 lượt không ưng |

Nếu chỉ làm 3 món, đề xuất 1, 2, 3 (rẻ, rõ ở cỡ icon, hợp vòng vung có sẵn).

**Số tấm đề xuất:** 89400, 89500, 89600, 89700, 89800 (đang trống; wfx là số + 99).

**Kết quả 07/12** (chỉ hình, chưa nối vào game; thư mục `design/gear-art/ai/<món>/`, cách làm trong skill `weapon-art`).
Bản thực tế khác bảng trên theo góp ý người dùng:

| Món | Thư mục | Tấm / wfx | Khuôn | Bản chọn |
|---|---|---|---|---|
| Phán Quan Bút | `phan_quan_but` | 89400 / 89499 | Tiên Kiếm 89100 | v4 b1, bờm lửa đỏ son, bỏ tua; vệt 3 |
| Bảo Liên Đăng | `bao_lien_dang` | 89500 / 89599 | Tiên Kiếm 89100 | r3 b "Dạ Liên" (búp sen tím, lửa vàng); vệt 1 |
| Nhật Nguyệt Luân | `nhat_nguyet_luan` | 89600 / 89699 | Vũ Phiến 400300 | vòng phi tiêu 4 lưỡi, mỗi lưỡi một màu; vệt 2 |
| Nhuyễn Tiên | `nhuyen_tien` | 89700 / 89799 | Tiên Kiếm 89100 | r3 b "Ngũ Hành" (mỗi đốt một màu, không đầu rồng), dài ×1,0; roi quất dựng bằng code; vệt 3 |
| Băng Long Kiếm | `kiem_rong` | 89800 / 89899 | Tiên Kiếm 89100 | r2 f (lưỡi pha lê băng, rồng vàng cuộn ngọc băng, cánh lam), ×1,0; vệt 2; icon a |

**Đã chép vào assets game (07/12, `design/gear-art/install_weapons.py`)**: tấm + `.meta.bytes` vào `GameAssets/characters`, ảnh quầng/độ gần/lửa/sét/băng + `wfx_<tấm+99>.dat.bytes` (JSON mã hoá như file gốc bằng `wfx_encode.ts`) vào `GameAssets/vfx/world`, icon túi `i347`–`i351` (Phán Quan Bút, Bảo Liên Đăng, Nhật Nguyệt Luân, Nhuyễn Tiên, Băng Long Kiếm) vào `GameAssets/items` + `data/icons/*.webp`; chạy `export:characters`, `export-character-fx.ts`, `export:items` (chỉ thêm dòng). Chụp bản sao Unity với số tấm thật (không thay tạm khuôn): cả 5 món đứng +16 băng và chém +15 lửa đều đúng.

**Chưa làm, chủ game làm sau** (07/12: "chưa cần công thức"): món trong `data/items.json` (tên, loại 2, `graphic` = tấm, icon 347–351, cấp 151, hệ), chỉ số, công thức chế tạo Bậc IV ở Thợ rèn trong `world.toml`, rồi deploy server + Game publish. Chưa có món thì người chơi chưa thấy vũ khí.

Mỗi thư mục chỉ giữ hình chọn, tấm (`sheet/out`), wfx, icon, `mirror_out/board_unity.png`,
`anim.gif` và script; bản nháp để ngoài repo ở `/Volumes/D/TEST/gear-art-drafts/`.

**Các bước cho mỗi món** (như [mục 4](#4-plan-vẽ-đồ-151), chỉ phần vũ khí):
1. Icon: `gear_art.py freein`, 2 kiểu × 2 lượt + lượt tô nét đậm; người dùng chọn.
2. Dáng đứng: nhân vật 101 cầm món mới ở động tác 0, đúng chỗ tay nắm của khuôn; người dùng duyệt.
3. Tấm: theo [mục 6](#6-cách-vẽ-vũ-khí-đo-trên-33-tấm-0612): vẽ MỘT hình gốc ở dáng khung 0 của khuôn, sinh các khung
   còn lại bằng affine của khuôn, chỉ vẽ tay các khung chém (2.1, 2.2) và vài khung ngắn; kiểm đủ 10 động tác.
4. Hiệu ứng: `gear_wfx.py build` cho quầng và ảnh độ gần (dựng từ khung mới, đúng mọi dáng). Ảnh lửa / sét / băng:
   - món 1–3: dùng ảnh của khuôn cùng dáng, kiểm bậc 4 không lộ bóng vũ khí khuôn;
   - món 4–5 (hoặc khi lộ bóng khuôn): làm ảnh hệ mới. Ảnh vòng chỉ cần theo dáng **khung 0** (game tự biến đổi bằng affine
     cho các khung khác): 12 khung × 4 bậc mỗi hệ, cộng khung smear của khung chém. Cách làm chưa chốt (Codex theo ảnh khuôn
     hay sinh bằng code); thử trên một hệ trước.
5. Kiểm trong bản sao Unity (`mirror_gear.py`, sửa để đọc số tấm từ `sets.py` thay vì số cứng 744xx), rồi người dùng duyệt.
6. Nối vào game chỉ khi người dùng bảo.

## 6. Cách vẽ vũ khí (đo trên 33 tấm, 06/12)

Xem lại cả 33 vũ khí còn dùng (cấp 1, 21, 51, 101) ở 8 tư thế (đứng, chạy, 4 bước chém, quay lưng, nhảy), icon, từng khung
của tấm và số liệu viền / màu / vệt chém. Ảnh xem lại sinh bằng `compose.py` (không giữ trong repo).

### 6.1 Một hình vẽ, xoay ra mọi khung

Game gốc vẽ vũ khí trong Flash như **một hình duy nhất rồi xoay, lật, co theo trục** cho từng tư thế; chỉ khung chém vẽ thêm.
- Đo: lấy khung 0, biến đổi bằng `affine` của khung i trong `wfx_<tấm + 99>` (mục `subs[i]`), so bóng với khung i: trùng
  0,84–0,98 (IoU) ở mọi khung không phải smear, trên 5 tấm thử (89100, 89200, 89300, 400300, 400500). Chỗ lệch là đuôi cán
  (mảnh rời, xem dưới) và mép khử răng cưa.
- Khung không biến đổi được (mode `smear` trong wfx) là khung vẽ riêng:
  - mọi tấm: **2.1** (vung có vệt lớn), đa số có thêm **2.2** (vệt đuôi);
  - một số tấm: dáng nhìn xiên khi chạy (1.x: Đao Đại Hiệp, Cổ Kiếm, Lưỡi Hái, Quỷ Vong, Đao Thần Long), nhảy (4.x) hoặc
    động tác 6.
- Khung 0 của mọi tấm: vũ khí **nằm ngang, đầu (lưỡi) quay sang TRÁI, chuôi bên phải**, hơi chúc đầu xuống. Hình gốc của
  món mới vẽ đúng hướng này, chỗ nắm tay đặt đúng chỗ nắm của khuôn.
- Vũ khí là **2 mảnh trong một khung**: đầu (lưỡi + chắn) và **đoạn đuôi cán rời**, cách nhau một khe đúng chỗ bàn tay (bàn tay
  ở lớp áo lộ ra giữa khe). Cán dài (Kim Đao, Thanh Lam Đao, lưỡi hái) cũng cắt khe như vậy.
- Mỗi tấm 15–18 khung cho 30 bước; nhiều bước dùng chung khung (chạy 6 bước dùng 1 khung, quay lưng 4 bước dùng 1 khung).

**Hệ quả cho món mới:** vẽ (Codex hoặc tay) **một hình gốc** thật đẹp ở cỡ lớn, sinh mọi khung affine bằng code từ affine của
khuôn, rồi chỉ vẽ tay khung 2.1, 2.2 (và khung xiên nếu khuôn có). Mọi khung giống hệt nhau về nét và màu, không trôi kiểu
như khi Codex vẽ lại từng khung (lỗi của hai bộ thử). Ảnh hệ lửa / sét / băng của wfx cũng chỉ cần theo dáng khung 0.

### 6.2 Dáng và cỡ

| Bậc | Rộng khung đứng (điểm ảnh tấm, game vẽ ½) | Dài so với người | Ghi chú |
|---|---|---|---|
| 1–21 | 112–200 | khoảng một thân người | hình đơn, 1–2 màu chính |
| 51 | 138–320 | 1–1,8 thân | thêm chắn tay, gai, đầu lâu, hoa văn to |
| 101 | 222–328 | khoảng 2 thân | to, dày, nhiều mảng trang trí lớn; khung chém tới 328 × 266 |

- Hình nhận ra được bằng **bóng đen**: mỗi món một dáng rõ (đao cong, lưỡi răng cưa, đầu chùy tròn, lưỡi hái móc). Món
  101 đổi dáng bằng mảng to (cánh chắn, đầu lâu, vảy thành 6 răng lớn), không bằng chi tiết nhỏ.
- Mỗi món một **điểm nhấn trung tâm ở chắn tay**: viên ngọc tròn có chấm sáng (Tiên, Hỏa Kiếm), đầu lâu (Ma Kiếm, Quỷ Vong).

### 6.3 Nét và màu

- **Viền:** dày đều khoảng 2 điểm ảnh tấm. Khác áo và nón, **một nửa số vũ khí viền đen hẳn** (V ≈ 0: Đao Đại Hiệp, Chùy Gỗ,
  Lưỡi Hái, Lưỡi Hái Tử Thần, Lôi Kiếm…); số còn lại viền màu đậm theo mảng (nâu đỏ quanh vàng, xanh than quanh xanh).
- **Viền sáng ngoài** ở vài món mạnh: một dải màu 2–3 điểm ảnh bọc ngoài viền đen (tím ở Ma Kiếm, xanh lá ở Quỷ Vong Kiếm).
- **Mảng:** 2–3 nấc màu phẳng, ranh rõ; lưỡi có **đường sống giữa** đậm hơn và **một vệt sáng trắng dài** dọc lưỡi (Tiên Kiếm,
  Băng Kiếm). Ngọc tròn một màu đậm + chấm trắng.
- **Số màu một khung đứng:** 51 khoảng 1.200–4.000; 101 khoảng 3.300–7.200 (phần lớn do khử răng cưa, không phải vân).
- Lửa gắn trên vũ khí (Hỏa Phủ) là mảng lửa phẳng 3 nấc vàng → cam → đỏ, có viền, không mờ khói.

**Yêu cầu người dùng (06/12): đẹp, nhiều chi tiết, không mang hướng AI.** Hai lần hỏng trước cho biết ranh giới:
- ít chi tiết, phẳng → "xấu"; chi tiết vụn (chỉ hoa văn mảnh, chấm lấp lánh, chữ giả, vàng sọc chrome, nét mảnh mờ) → "AI".
- Chi tiết đúng kiểu gốc là **nhiều bộ phận to, mỗi bộ phận có hình rõ**: chắn tay nhiều lớp, đai chạm khắc là mảng đặc, ngọc có
  ổ chấu, răng / gai / cánh to, tua là vài mảng lớn. Ước trên ảnh 101: khoảng 4–8 bộ phận nhìn ra được ở cỡ game (Tiên Kiếm: lưỡi,
  vệt sáng, chắn hoa vàng, ngọc, 2 móc xanh, đuôi cán có ngọc); chi tiết nhỏ nhất cỡ viên ngọc nhỏ trên lưỡi Ma Kiếm.
- Mỗi bộ phận: viền ngoài dày đều, nét trong mảnh và thon đầu, chuyển màu đậm → nhạt trơn, một vệt bóng trắng dài.
- Vì chỉ vẽ **một hình gốc** (6.1), có thể làm kỹ hình đó nhiều lượt (Codex vẽ, lượt tô nét đậm, sửa tay) và duyệt ở 3× cạnh
  vũ khí 101 trước khi sinh khung; không phải chấp nhận nét trôi của từng khung như trước.

### 6.4 Vệt chém (khung 2.1, 2.2)

- **2.1:** vũ khí ở cuối cú vung (chúc xuống phía trước, bên trái), **vệt hình lưỡi liềm lớn** quét từ trên đầu ra trước xuống
  đất, ôm cả người. Bậc 101 vệt rộng gần gấp đôi bậc 51.
- **2.2:** vũ khí vẫn ở dưới, chỉ còn **đuôi vệt** ngắn dựng lên (thường thành lưỡi lửa / ngọn sóng nhọn).
- Vệt **gần như đặc** (4–13 % điểm ảnh bán trong suốt): mảng màu phẳng theo màu chủ đề của món, 2–3 dải màu chạy song song
  theo đường cong, mép trong sáng hơn, mép ngoài có viền màu đậm hoặc răng cưa theo chủ đề.
- **Vệt mang chủ đề của món**, đây là chỗ món khác nhau nhiều nhất: cá → sóng nước có bọt, Thiết Côn → vỏ ốc xoắn, Cành Gai
  → thân xương rồng, Hắc Chùy → lửa và đá vụn, Tiên Kiếm → ngọn lửa vàng, Đao Thần Long → lửa đỏ, Ma Kiếm / Lôi Kiếm → tím
  có tua. Món mới nên có vệt mang chủ đề tương tự (bút → nét mực, đèn sen → cánh sen và ánh sáng).

### 6.5 Icon vũ khí

- Nền be có khung vẽ sẵn (mục 2). Món nằm **chéo từ góc trên phải (chuôi) xuống góc dưới trái (đầu)**.
- Bậc 1–51: cả món nằm gọn trong ô.
- Bậc 101: **phóng to phần đầu**, lưỡi hay cán bị ô cắt mất (Ma Kiếm chỉ thấy chắn đầu lâu và nửa lưỡi, Tiên Kiếm cắt lưỡi ở
  đáy ô). Món 151 làm theo kiểu 101.
- Nét icon dày hơn trên người (cùng hình nhưng phóng to, viền đen / màu đậm rõ).

### 6.6 Quy trình đề xuất cho một vũ khí mới

1. Chọn khuôn cùng dáng (bảng mục 5) và đọc `affine` của khuôn từ `wfx_<khuôn + 99>`.
2. Vẽ **hình gốc** ở dáng khung 0 của khuôn, cỡ ×3 tấm (Codex vào ô trống theo `icon_free.txt` + luật mục 6.3, rồi lượt tô nét
   đậm), tách 2 mảnh: đầu và đuôi cán, khe đúng chỗ nắm tay của khuôn. Người dùng duyệt hình gốc.
3. Thu về cỡ tấm, sinh mọi khung affine bằng code (mảnh đuôi cán đặt theo chỗ đuôi cán của khuôn ở từng khung).
4. Vẽ tay (Codex theo lưới, hình gốc làm mẫu) khung 2.1, 2.2 với vệt theo chủ đề, và khung xiên nếu khuôn có.
5. Icon: phóng phần đầu của hình gốc theo kiểu 101, đặt chéo trên nền be.
6. Ghép 10 động tác với nhân vật, GIF, so 3× với vũ khí 101; rồi wfx (mục 5 bước 4) và bản sao Unity.
