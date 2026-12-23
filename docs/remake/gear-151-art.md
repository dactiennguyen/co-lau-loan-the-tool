# Đồ cấp 151: điều tra đồ 51 / 101 và plan vẽ

Điều tra ngày 06/12 trên tấm gốc trong `games/Assets/GameAssets/` (characters, weapons, items) và `data/items.json`. Hai bộ
thử (Thiên Ấn, Phượng băng) đã vẽ rồi xoá theo yêu cầu người dùng (06/12). Đã vẽ: 5 vũ khí (mục 5, 6) và 3 bộ Băng Long
(mục 7). Trong game có 6 bộ: 4 bộ khác màu ở [mục 8](#8-plan-4-bộ-khác-màu-0912) (Long Khải, Hỏa Phượng, Dạ Liên, Lạc
Hồng) và 2 bộ thêm Nhật Nguyệt, Âu Cơ ([mục 8.4a](#84a-kết-quả-0912)).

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
| Đại Đao Yển Nguyệt (10/12, vũ khí bộ Âu Cơ) | `yen_nguyet` | 88900 / 88999 | Tiên Kiếm 89100 | đại đao thật (không theo game): lưỡi trăng lưỡi liềm nhiều màu, lượt 2 + lượt style; vệt cut_2 (ánh hoàng hôn – biển, lưỡi lông hạc); icon d (`30 150 22 -8`) |

**Đã chép vào assets game (07/12, `design/gear-art/install_weapons.py`)**: tấm + `.meta.bytes` vào `GameAssets/characters`, ảnh quầng/độ gần/lửa/sét/băng + `wfx_<tấm+99>.dat.bytes` (JSON mã hoá như file gốc bằng `wfx_encode.ts`) vào `GameAssets/vfx/world`, icon túi `i347`–`i351` (Phán Quan Bút, Bảo Liên Đăng, Nhật Nguyệt Luân, Nhuyễn Tiên, Băng Long Kiếm) vào `GameAssets/items` + `data/icons/*.webp`; chạy `export:characters`, `export-character-fx.ts`, `export:items` (chỉ thêm dòng). Chụp bản sao Unity với số tấm thật (không thay tạm khuôn): cả 5 món đứng +16 băng và chém +15 lửa đều đúng.
10/12 thêm Đại Đao Yển Nguyệt: `install_weapons.py yen_nguyet` (tấm 88900, icon `i400`; dải tấm vũ khí 80000–89900, client
không kiểm dải, 88900 trống), rồi ba lệnh export như trên. Bản sao Unity (thay tạm Tiên Kiếm 89100): đứng +0/+15 lửa/+16
băng/+6 sét, chạy, chém 1–7 đều đúng.

**Đã thành món (11/12, chủ game chốt; chưa deploy):** 6 vũ khí là món 738 Phán Quan Bút (89400, i347), 739 Bảo Liên Đăng
(89500, i348), 740 Nhật Nguyệt Luân (89600, i349), 741 Nhuyễn Tiên (89700, i350), 742 Băng Long Kiếm (89800, i351), 743 Đại
Đao Yển Nguyệt (88900, i400): `data/items.json` (loại 2, cấp 151, món chung hai giới, độ bền 300, 5 búa như vũ khí 101),
`game-server/data/world.toml` (khối "Vũ khí cấp 151"), `ItemCatalog.txt` (`export:items`). Chỉ số bốc theo bậc 151 = vũ khí
bậc 101 × 1,3 (tấn công 29–49, 3 dòng phụ thuộc tính / phòng thủ 21–34, chí mạng 4–7), +N tới +16 = bậc 101 × 1,3
(`game-server/docs/rules/items.md#chỉ-số-riêng-từng-món`). Có được qua công thức **Vũ khí Bậc IV** (`[[craft]]` 23) ở Pháp
sư: cấp 151, 48 Quặng Bậc 3 + 48 Gỗ Bậc 3, 300.000 Xu, ra ngẫu nhiên 1 trong 6 món, Quý / 10% Sử Thi
(`game-server/docs/rules/craft.md`); admin sửa được ở màn Chế tạo (khối Bậc IV). Còn lại: deploy server + Game publish.
Từ 12/12 (chủ game chốt): nguyên liệu đổi sang Bậc 4 (Quặng 601, Gỗ 607), và công thức chỉ ra 5 món, bỏ Bảo Liên Đăng 739
(món vẫn giữ, admin vẫn tặng được).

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

## 7. Ba bộ nón + áo 151 "Băng Long" (09/12)

Đi cùng Băng Long Kiếm (89800). Ba kiểu, mỗi kiểu nam + nữ, người dùng duyệt cả ba (dáng đứng → tấm → icon).
Thư mục hình `design/gear-art/ai/bang_long/`; công cụ dùng chung cho mọi bộ 151 ở `design/gear-art/set151/`, bảng bộ
`SET151` trong `design/gear-art/sets.py` (khoá bộ: `a`, `b`, `c`, `hoa_phuong`, `da_lien`, `lac_hong`).

**Sau đó (09/12) người dùng chỉ giữ a Long Khải trong game**: ba bộ cùng một bảng màu (mục 8). Hình b, c còn nguyên ở
`ai/bang_long`, đã gỡ khỏi `games/`.

| Bộ | Kiểu | Nón nam / nữ | Áo nam / nữ | Khuôn áo 101 | Icon (nón nam, nón nữ, áo nam, áo nữ, giày nam, giày nữ, nhẫn, dây chuyền) |
|---|---|---|---|---|---|
| **a Long Khải** (trong game) | kỵ sĩ rồng băng: vương miện rồng vàng, giáp lam, áo choàng băng hai đuôi | 94400 / 98400 | 74400 / 78400 | Thần Long 74300 / 78300 | `i352`–`i359` |
| b Băng Tinh | đạo sĩ rồng băng: mão pha lê / sừng hươu băng, áo bào, rồng vàng quấn eo | 94500 / 98500 | 74500 / 78500 | Tiên 74000 / 78000 | đã gỡ (từng là `i360`–`i367`) |
| c Hàn Long | chiến tướng: mũ đầu rồng xanh đen sừng vàng (mặt hở), giáp lõi băng | 94600 / 98600 | 74600 / 78600 | Tử Thần 74200 / 78200 | đã gỡ (từng là `i368`–`i375`) |

Cả 6 nón dùng khuôn nón Thần Long nam **94300** (12 khung; nam nữ chung thân nên dùng được cho nữ), `kind` 0, tóc vẽ sẵn,
**không có mặt nạ `m<tấm>.png`**.

### 7.1 Vì sao cách cũ hỏng, cách mới ra sao

Các lần thử trước để Codex vẽ lại từng khung: mỗi khung một nét khác nhau, ghép lại là rung và "nhìn AI". Cách mới chỉ vẽ
**dáng gốc** rồi sinh khung còn lại bằng phép biến hình của chính khuôn:

1. **Dáng đứng** (`set151/stand_grid.py <bộ>`, `set151/stand_cut.py <lần> <bộ>`): nam + nữ bộ 101 cùng khuôn ×4 trên
   magenta, vũ khí đi cùng làm mẫu màu; mô tả trong `stand/design.txt` của bộ (Băng Long: `stand/design_<a|b|c>.txt`), 4
   dòng: nón nam, áo nam, nón nữ, áo nữ. Người dùng duyệt.
2. **Dáng gốc của khuôn** (`set151/views.py <tấm> [IoU]`): gom các khung của tấm khuôn thành nhóm cùng một hình (lật, xoay
   −48…48°, co giãn theo khung bao, so IoU). Nón 94300: 12 khung = **5 dáng gốc** `[0, 1, 2, 3, 7]` (IoU 0,8). Áo: 22–26
   dáng gốc trên 27 khung (IoU 0,88; Ma 74100: 23, 78100: 27). Kết quả ở `set151/views/<tấm>.json`.
3. **Lưới Codex** (`set151/hat_grid.py <bộ> <nam|nu> <lần dáng đứng>`, `set151/armour_grid.py` cùng tham số): lưới 3 × 2 ô 512 (1536 × 1024). Ô 1 = dáng đứng đã
   duyệt (nón: cắt 62 % trên; áo: cả người) làm mẫu thiết kế + màu; 5 ô sau = dáng gốc của khuôn phóng ×2,6–3. Prompt
   `set151/prompts/hat.txt`, `armour.txt` (màu viền và chất liệu lấy từ bảng bộ). Nón 1 lưới, áo 5–6 lưới; chạy `codex_run.sh`, 5 lưới song song được.
4. **Đóng tấm** (`set151/build.py <bộ> <non|ao> <nam|nu> <lần> [g2=<lần> …]`; khuôn và số tấm mới lấy từ bảng bộ): tách nền từng ô, sinh các
   khung không phải dáng gốc bằng đúng phép lật / xoay / co giãn của khuôn ở cỡ lớn, thu nhỏ **một lần**, xếp tấm và ghi
   `.meta` v3 vào `sheet/out/`.
5. **Kiểm** (`set151/board.py <bộ> <nam|nu>`): bảng 10 động tác, hàng trên bộ 101 khuôn, hàng dưới bộ mới, + GIF. Xem thêm ở ×2–3:
   mặt không bị che, tóc không bị cắt phẳng, khung quay lưng, chân đúng vạch.
6. **Icon** (`set151/icon_grid.py <bộ>`, `set151/icon_cut.py <bộ> <lần>`; mô tả 8 món ở `icons/items.json` của bộ): một lưới cho 8 món. Cột trái = hai dáng đứng
   đã duyệt, bên phải 3 × 3 ô chứa hình món của icon 101 cùng loại (bỏ khung nền, ×3) làm khuôn bố cục. Cắt, thu về cỡ món
   cũ, đặt lên khung nền gốc theo loại (đốm ở viền khung trống được lọc bằng trung vị dọc mép).
7. **Bản sao Unity** (`set151/mirror.py <thư mục ra> [real] <bộ> …`, `CLLT_MOCK_PROJECT=/Volumes/D/TEST/unity-mirror-maps`):
   thay tạm tấm 101 khuôn bằng tấm mới, hoặc `real` = mặc số tấm thật sau khi đã chép vào `games/`. Hai bộ chung khuôn thì
   script tự chia thành hai lượt chạy Unity.

### 7.2 Lỗi đã gặp

- Codex chép **vết cắt phẳng** ở đáy ô mẫu (ô 1 là ảnh cận cảnh bị cắt) vào tóc: prompt phải nói mỗi lọn tóc kết thúc bằng
  ngọn nhọn nằm trong ô.
- Một lần Codex trả **nền loang tím xanh có quầng sáng** thay vì magenta phẳng: không tách được, chạy lại.
- Tóc dài và dày (nữ c bản đầu) che gần hết áo khi chạy và che một bên mắt: người dùng chọn vẽ lại gọn (tóc tới bả vai,
  mái trên lông mày). Tóc đi cứng theo đầu vì cả tấm chỉ có 5 dáng nón: tóc càng dài càng lộ.
- Thay tạm lên nón khuôn `kind` 2 (94000, 94200, 98000, 98200) trong bản sao: `CharacterSheets.asset` vẫn trỏ mặt nạ tóc
  `m<khuôn>.png`, tóc mới bị tô sọc / đổi màu. `mirror.py` thay mặt nạ bằng ảnh đen; bản thật không có mặt nạ nên không bị.

### 7.3 Đã chép vào assets game (09/12, nay là `design/gear-art/install_set151.py <bộ>`)

12 tấm + `.meta.bytes` vào `GameAssets/characters`, 24 icon vào `GameAssets/items` + `data/icons/*.webp`; chạy
`export:characters` (131 tấm, 12 dòng mới, `mask: {fileID: 0}`) và `export:items` (376 icon). Chụp bản sao Unity với số tấm
thật: cả 6 nhân vật đúng ở M24 (+16 băng) và M1 (`ai/bang_long/mirror_real/board_unity.png`).

**Gỡ b, c (09/12, cùng ngày):** xoá 8 tấm + 16 icon của hai bộ khỏi `games/` và `data/icons`, chạy lại hai lệnh export:
còn 123 tấm (4 dòng mới của Long Khải) và 360 icon (`i352`–`i359`). Muốn cài lại: đặt `icon0` cho bộ trong `sets.py` rồi
chạy `install_set151.py`.

**Món, chỉ số, công thức Bậc IV:** đã làm cho cả 6 bộ (món 750–797), xem [mục 8.5](#85-ngoài-plan-vẽ-món-chỉ-số-công-thức-đã-làm).
Nhẫn, dây chuyền, giày chỉ có icon (giày trên người là của tấm áo).

## 8. Plan 4 bộ khác màu (09/12)

**Vì sao.** Ba bộ Băng Long chung một bảng màu (lam + vàng kim + trắng băng): đứng cạnh nhau như ba biến thể của một bộ.
Bậc 101 thì mỗi bộ một cặp màu, nhìn xa là phân biệt được. Người dùng chốt 09/12: bậc 151 có **4 bộ, mỗi bộ một màu**,
mỗi bộ đi cùng một vũ khí lẻ đã vẽ. Giữ **a Long Khải** làm bộ băng (b, c gỡ khỏi game, giữ hình), vẽ thêm 3 bộ.

### 8.1 Bốn bộ

| Bộ | Màu chính | Tóc | Nón | Áo | Vũ khí đi cùng |
|---|---|---|---|---|---|
| Long Khải (đã có) | lam + trắng băng | trắng băng | vương miện rồng vàng, sừng pha lê | giáp lam, áo choàng băng | Băng Long Kiếm 89800 |
| **Hỏa Phượng** | đỏ son → cam → vàng ở ngọn | nam cam lửa dựng ngắn; nữ đỏ búi cao | miện đầu phượng vàng, 3 lông đỏ cam to vuốt ra sau, ngọc đỏ | nam giáp đỏ son, vai cánh phượng, hai lông đuôi dài thay áo choàng; nữ váy giáp 4–5 cánh lông | Phán Quan Bút 89400 |
| **Dạ Liên** | tím thạch anh + chàm, ngọn cánh ngả hồng tím | nam chàm đen búi trên đỉnh; nữ tím búi thấp cài sen | mão nụ sen: gọng vàng, cánh thạch anh, ngọn lửa vàng | áo bào cánh sen xếp 3 lớp, đai chàm, dải lụa tím | Bảo Liên Đăng 89500 |
| **Lạc Hồng** | xanh ngọc đậm + đồng | đen: nam ngắn; nữ búi cài ngọc | mũ đồng, mào chim Lạc, 3 lông ngọc to dựng | giáp đồng, đĩa sao trống đồng trước ngực, váy vảy ngọc to, khăn lông ngắn | Nhuyễn Tiên 89700 |

Nhuyễn Tiên có năm màu nên chỉ hợp vừa phải với Lạc Hồng; Nhật Nguyệt Luân 89600 bốn màu, đi với bộ nào cũng được.

**Luật màu, đo được trên dáng đứng** (`stand_cut.py tier`: đỉnh biểu đồ hue, ô 10°, của điểm ảnh S ≥ 0,5; bỏ dải
20–60° là vàng kim, đồng và da. Trung bình hue không dùng được: đồng kéo xanh lục về vàng):

- Hỏa Phượng khoảng 5–30°, Lạc Hồng 150–165°, Băng Long 200–220°, Dạ Liên 270–285°. Hai bộ bất kỳ cách nhau ≥ 40°.
- Ba bộ mới **không có mảng lam hay xanh băng**. Vàng kim là điểm chung của cả bậc (viền, khớp), không quá 1/4 diện tích.
- Xanh của Lạc Hồng là xanh ngọc đậm ngả lục, không xanh chuối, không neon (luật màu chung).
- Khác cả bóng dáng, không chỉ màu: phượng = lông xoè ra sau; sen = nụ nhọn trên đỉnh đầu; Lạc = mào + lông dựng; Băng
  Long = sừng pha lê.

**Số tấm và icon:**

| Bộ | Thư mục `design/gear-art/ai/` | Nón nam / nữ | Áo nam / nữ | Khuôn áo 101 | Icon |
|---|---|---|---|---|---|
| Hỏa Phượng | `hoa_phuong` | 94700 / 98700 | 74700 / 78700 | Thần Long 74300 / 78300 | `i360`–`i367` |
| Dạ Liên | `da_lien` | 94800 / 98800 | 74800 / 78800 | Tiên 74000 / 78000 | `i368`–`i375` |
| Lạc Hồng | `lac_hong` | 94900 / 98900 | 74900 / 78900 | Ma 74100 / 78100 (đã đo: 23 và 27 dáng gốc) | `i376`–`i383` |

Nón: cả 6 dùng khuôn 94300 như Băng Long (5 dáng gốc, 1 lưới mỗi nón), `kind` 0, không mặt nạ. Số icon là số tiếp theo
sau khi gỡ b, c (icon lớn nhất đang là `i359`); lúc cài phải kiểm lại vì phiên khác có thể đã thêm icon, rồi mới đặt `icon0`
trong `sets.py`.

### 8.2 Các bước

Bước 0–5 xong 09/12 (xem 8.4a); còn bước 6.

0. **Công cụ dùng chung: xong 09/12.** Script của Băng Long (ghi cứng `a|b|c`) chuyển thành `design/gear-art/set151/`,
   mọi script nhận khoá bộ và đọc `SET151` trong `sets.py` (thư mục, bộ 101 khuôn, số tấm, icon khuôn, vũ khí, màu viền,
   chất liệu, cách tách nền); `install_bang_long.py` thành `install_set151.py`.
   - Ba bộ mới tách nền bằng **loang từ mép** (`common.key_flood`, bài học Bảo Liên Đăng): mảng tím, hồng, đỏ nằm trong
     viền không bị ăn như cách tách theo màu.
   - Đã kiểm không đổi kết quả cũ: đóng lại 4 tấm Long Khải, dựng lại lưới icon và cắt lại 8 icon, tất cả **giống từng
     byte** với file đang nằm trong `games/`.
   - Lạc Hồng không đưa Nhuyễn Tiên vào lưới dáng đứng (roi năm màu sẽ kéo bộ về năm màu).
1. **Dáng đứng 3 bộ**: 1 lưới mỗi bộ, nam + nữ, không cầm vũ khí, vũ khí đi cùng làm mẫu màu; mô tả 4 dòng trong
   `stand/design.txt` của từng bộ. Bảng duyệt: 4 bộ đứng cạnh nhau ở cỡ thật và ×3, cạnh 4 bộ 101, kèm số hue đo được.
   **Cổng 1: người dùng duyệt kiểu và màu.**
2. **Tấm nhân vật**: `views.py` cho 74100 / 78100; mỗi bộ 2 lưới nón + khoảng 10 lưới áo (cả 3 bộ khoảng 36 lưới, chạy 5
   lưới song song); `build.py`; `board.py` 10 động tác + GIF + bảng tổng quan. **Cổng 2: duyệt tấm.**
3. **Icon**: 1 lưới mỗi bộ cho 8 món, khuôn bố cục là icon 101 cùng khuôn áo. **Cổng 3: duyệt icon.**
4. **Bản sao Unity** (thay tạm tấm khuôn): M24 với +16 và hệ hợp màu từng bộ, M1; mỗi bộ cầm vũ khí đi cùng. Không chạy
   Unity trong `games/`.
5. **Chép vào game khi người dùng bảo**: cài theo bảng, `export:characters`, `export:items`, chụp lại bản sao với số tấm thật.
6. **Dọn nháp và commit khi người dùng bảo**: nháp chuyển ra `/Volumes/D/TEST/gear-art-drafts/<bộ>/`, soát bí mật trong
   diff (repo công khai).

### 8.3 Kiểm ở mỗi cổng

- Bảng 4 bộ ở **cỡ thật trong game**: không đọc chữ vẫn gọi được tên từng bộ bằng màu.
- ×3 cạnh bộ 101 cùng khuôn: viền màu đậm của chính mảng (không đen), ít mảng to, không sạn, không nét gợn.
- Mặt: mái trên lông mày, không che mắt ở cả 10 động tác (đo phần lớp mặt bị nón / áo che so với khuôn).
- Tóc: tới bả vai là cùng, mỗi lọn kết bằng ngọn nhọn nằm trong ô; tóc đi cứng theo đầu nên tóc dài sẽ lộ.
- Khung quay lưng của áo không có trang trí ngực; chân đúng vạch đất của khuôn; không gì bị khung cắt.
- Lưới Codex nền loang hay có quầng sáng: bỏ, chạy lại lưới đó.

### 8.4 Đã chốt và còn mở

- Đã chốt 09/12: giữ **a Long Khải** (rồng vàng ôm ngọc băng, vây lam: cùng mô típ với Băng Long Kiếm); gỡ b, c khỏi
  `games/`, giữ hình ở `design/`.
- Đã chốt 09/12: dáng đứng Hỏa Phượng lần 2, Dạ Liên lần 2, Lạc Hồng lần 3 (cổng 1); 12 tấm (cổng 2) và 24 icon (cổng 3)
  duyệt cả, chép vào game.
- Tên món: project đặt "loại món + tên bộ" (mục 8.5); chủ game đổi được trong `data/items.json` + `world.toml`.

### 8.4a Kết quả (09/12)

- Lưới tấm và icon: cả 40 lưới lấy lần 4 (một lượt Codex), trừ nón nam Lạc Hồng lấy lần 5. Lần 4 mặt sau chỉ còn ba
  chóp lông vì prompt nón chung ghi "chỉ thấy chóp trang trí ở mặt sau" (hợp vương miện, sai với chùm lông dựng cao).
  Lưới đó đã thêm một câu riêng (chùm lông cao phải thấy đủ từ sau lưng, mỏ chim ló một bên); prompt cũ giữ ở
  `grid_prompt_r4.txt`. Bộ sau có món dựng cao trên đỉnh đầu thì viết câu này vào prompt từ đầu.
- Bản sao Unity: Hỏa Phượng `wel=1` (lửa), Dạ Liên `wel=2` (sét), Lạc Hồng mặc định 4 (băng); khoá `wel` trong `SET151`.
  Hệ: 1 lửa, 2 sét, 4 băng.
- Đã cài vào `games/`: `icon0` 360 / 368 / 376 (đã kiểm `main`, worktree và `data/icons` không dùng `i360`–`i383`),
  `install_set151.py hoa_phuong da_lien lac_hong`; `export:characters` ra 135 tấm, `export:items` ra 384 icon; chụp lại
  bản sao với số tấm thật, giống lúc thay tạm. Bản cuối (v3, xem dưới) là commit `1b04a344`, đã có trong game-v0.1.122.
- **Vẽ lại vì một màu (09/12 khuya).** Người dùng: dáng ổn nhưng "1 màu quá", đồ khác luôn điểm 1–2 màu cho nổi. Luật
  "không có màu khác" ở 8.1 bỏ, thay bằng: màu chính khoảng 70 %, **1–2 màu điểm** 15–25 %, đặt theo mảng nguyên (ngọn
  lông, lót, đai, ngọc), không sọc chấm. Cách làm: `set151/accent.py <bộ> <phương án> <lần>` cho Codex tô lại dáng đứng
  đã duyệt, giữ nguyên hình. Lần đầu tô nhạt quá (vũ khí che người), phải ghi "BOLD" và nói rõ mảng nào đổi.
  Đã chọn: Hỏa Phượng **14** (ngọn lông trắng ngà, lót ngà, ngọc lam ngọc), Dạ Liên **13** (lá sen + dải lụa xanh ngọc,
  ngọn cánh trắng hồng), Lạc Hồng **11** (băng đô đỏ son, ngọn lông mào đỏ, tay áo + đai đỏ, mặt trời kem giữa đĩa sao).
  `palette` trong `sets.py`, câu `ACCENTS` trong `stand/design.txt` (bản cũ `design_v1.txt`) và `icons/items.json` (bản
  cũ `items_v1.json`) đã sửa theo; `prompts/hat.txt` thêm câu "mào / chùm lông / nụ cao trên đầu vẫn thấy đủ từ sau
  lưng". Tấm và icon bản một màu chuyển ra `/Volumes/D/TEST/gear-art-drafts/set151_v1/`; 37 lưới tấm + 3 lưới icon vẽ
  lại từ dáng đứng mới. Bản trong `games/` vẫn là bản một màu cho tới khi cài lại.
- **So với combo cũ, sửa độ "AI" (09/12 chiều).** Chụp trong bản sao (M1, cùng khung) 5 bộ 51, 4 bộ 101, Long Khải,
  bản một màu và bản màu điểm; đo trên tấm (điểm đặc, V < 0.3 = "tối", S > 0.75 và V > 0.6 = "rực", cạnh = chênh màu
  > 60 với điểm bên phải):

  | | S | V | rực | tối | cạnh |
  |---|---|---|---|---|---|
  | Đồ gốc 51 / 101 | 0.27–0.68 | 0.37–0.58 | 1–22 % | **20–46 %** | 15–32 % |
  | Long Khải | 0.62 | 0.81 | 30 % | 5.6 % | 44 % |
  | Hỏa Phượng màu điểm | 0.71 | 0.84 | 47 % | 0.3 % | 33 % |
  | Dạ Liên màu điểm | 0.73 | 0.63 | 21 % | 13.9 % | 35 % |

  Chỗ lạc, nặng trước: (1) không có mảng tối lớn (đồ gốc luôn có giáp đen / tóc đậm dưới vàng và màu chính), nên sáng
  đều, bóng, nhựa; (2) viền mảnh cùng màu mảng, đồ gốc viền nâu đen dày; (3) chi tiết vụn: nhiều ngọc nhỏ, tóc nhiều sợi,
  gai băng nhỏ; (4) chuyển màu mượt mọi chỗ (đồ gốc 2–3 tông; giữ vì là phong cách chọn 07/12). Hạ sáng cả hình thì màu
  đục, vàng ngả ô liu: không dùng. Người dùng chọn cả hai cách sửa:
  - **Viền tối**: `set151/outline.py`, `build.py` cho mọi khung qua `outline.darken` (viền ngoài 2 điểm × 0.32 độ sáng,
    nét trong × 0.6, giữ màu mảng). Riêng bước này đưa "tối" lên 14–24 %.
  - **Nền tối**: `set151/darkbase.py text <bộ>` thêm câu `DARK BASE` vào `design*.txt` / `items.json` (bản trước
    `*_v2`), `darkbase.py stand <bộ> <lần>` cho Codex thêm lớp lót tối vào dáng đứng màu điểm, giữ hình: Hỏa Phượng đỏ
    rượu sẫm (lót ngà bỏ, ngọn lông vẫn ngà; ngọc lam chỉ còn ở khoá đai), Dạ Liên chàm tím than, Lạc Hồng nâu đồng
    sẫm, Long Khải xanh than; mỗi bộ chỉ giữ 2–3 viên ngọc, tóc 4–6 lọn to. Rồi vẽ lại cả lưới tấm (cả Long Khải) và
    icon ba bộ mới; icon Long Khải giữ.
  Kết quả (09/12 tối, bản v3, đã cài vào games/): dáng đứng chọn Hỏa Phượng 15, Dạ Liên 14, Lạc Hồng 13, Long Khải 2
  (`stand_pick`); "tối" trên tấm Hỏa Phượng 26 %, Dạ Liên 36 %, Lạc Hồng 47 %, Long Khải 31 %, nằm trong dải đồ gốc.
  Mỗi lưới có thể ra ở lần Codex khác nhau (hết lượt giữa chừng), nên dựng bằng `build.py <bộ> <lớp> <giới> <lần g1>
  g2=<lần> …`. Bản màu điểm v2 cất ở `/Volumes/D/TEST/gear-art-drafts/set151_v2/`.
  Bộ sau: từ đầu ghi mảng tối lớn (25–30 %) và giới hạn số ngọc vào thiết kế, đo bảng trên trước khi đưa duyệt.
- **Làm sạch ở cỡ to (13/12, chủ game thấy đồ 151 mờ).** Nguyên nhân đo được: quầng tím nhạt của Codex thành viền nửa
  trong suốt; viền mảnh cùng màu mảng; vân nhỏ thu 6 lần thành lổn nhổn; nón/áo tô viền *sau khi* thu (viền nhoè 1 điểm).
  Nén GPU chỉ phụ (cả 30 tấm đã để RGBA32). Sửa không vẽ lại, không đổi hình: `clean151.py` (cần numpy, chạy bằng
  `/opt/homebrew/bin/python3.13`) bỏ quầng, lọc trung vị, tô viền tối ở cỡ to rồi mới thu một lần.
  - Nón/áo: `set151/build.py` gọi `clean151.clean(..., **SHEET)` trên hình cỡ lớn từng khung (viền 2 điểm × 0,32 như
    `outline.darken` cũ). Lưới Codex không nằm trong repo: lấy ở `/Volumes/D/TEST/gear-art-drafts/<thư mục>/sheet/…`
    (dựng lại bằng cách cũ khớp từng điểm ảnh 24 tấm trong game). Độ "tối" giữ như cũ, độ lổn nhổn (chênh điểm cạnh
    nhau) giảm khoảng 20 %.
  - Vũ khí: sau `frames.py` chạy `clean151.py weapon ai/<món>` (khung gốc giữ ở `sheet/raw/`, dấu md5 ở
    `raw/cleaned.json` nên chạy lại không làm sạch chồng), rồi `pack.py`. Viền 1,2 điểm × 0,4 (viền 2 điểm làm Nhuyễn
    Tiên, Phán Quan Bút đen đi rõ).
  - Cài: chỉ chép `<tấm>.png` + `.meta.bytes` (đừng dùng `install_weapons.py` cho việc này: nó ghi lại `.png.meta`
    theo 89100, mất cài đặt không nén), rồi `npm run export:characters`.
- **Nhật Nguyệt Luân cầm ngược khi bay (13/12).** Khung 1 (chạy, bay, lao) và 13 của khuôn quạt 400300: affine trong
  `wfx_400399` có lật gương và đưa khoen vàng (chỗ tay) của khung 0 tới đầu quạt. Quạt gần đối xứng nên khuôn không lộ,
  vòng có cán dài thì tay nắm vòng, cán chĩa ra sau. `ai/nhat_nguyet_luan/affine_fix.json` thay hai affine bằng phép xoay
  quanh khoen (đo khoen + mũi quạt trên khung khuôn, tỉ lệ 0,86 = căn |det| affine cũ); `frames.py` và `gear_wfx.build`
  cùng đọc file này nên hiệu ứng hệ (`wfx_89699`) bám đúng vòng. Đã soát mọi khung của 6 vũ khí với khuôn: 5 món khuôn
  kiếm 89100 đúng chiều cả 16 khung, Nhật Nguyệt Luân đúng cả 17 khung sau khi sửa.
- **Yển Nguyệt cầm chéo khi đứng có cánh, nhảy, rơi (22/12, chủ game gửi ảnh mẫu).** Đứng có cánh = khung nhảy bước 1 (khung 7),
  rơi = khung 8, 9. Khuôn kiếm chúc mũi xuống và affine khuôn lật gương (định thức âm): kiếm đối xứng nên không sao, còn lưỡi trăng
  khuyết thì cạnh sắc quay vào chân ("cầm nhầm lưỡi"). Đã thử và chủ game không chịu: dựng lưỡi lên ("làm gì có cầm lên trên"), thả
  xuống lật gương qua trục cán ("cầm nhầm rồi"). Cách chuẩn theo ảnh mẫu: như khung 0 (lưỡi phía trước mặt, cạnh sắc quay xuống, sống
  lưỡi có đầu hạc quay lên) nghiêng thêm 16 độ cho lưỡi chúc xuống trước, cán chéo lên sau tay. `ai/yen_nguyet/affine_fix.json` khung 7,
  8, 9 = affine khung 0 xoay quanh tâm nắm tay khung 0 rồi đặt vào tâm nắm tay khung đó (`haft.fist_centre`), cỡ theo affine khuôn (khung
  9 nhỏ 0,77 như khuôn). Khoá `near` giữ khe tay của khuôn để `grip.fist_mask` (frames.py, `haft.fist_of`) tìm đúng nắm tay. Quay trái
  hay phải: game lật cả nhân vật, nên lưỡi luôn ở phía trước mặt, cạnh sắc quay xuống.
- **Đại đao cầm giữa cán, tay nằm trước cán (20/12, chủ game: "sao thương lại cầm ở đuôi").** Khuôn là kiếm nên nắm tay ở sát
  ngọc đuôi, khe chừa cho tay lại lệch khoảng 10 điểm nên cán đè lên nắm tay. Sửa cho cả 16 khung của 88900:
  - `scripts/shaft.py` dựng lại `f0.png` từ `master.png`: lấp khe, cán liền một cây. **Độ dài giữ đúng như cũ**: đã thử nối cán dài
    thêm 3 đốt, chủ game chê "sao để nó dài thế". `master.png` không đổi (icon vẽ từ nó).
  - `grip.hold()` (gọi trong `frames.py`) khoét cán theo bóng nắm tay của từng dáng, lấy từ tấm Ninja 140800 (bàn tay trần, cùng chỗ
    với tay của thân 99000), nên tay hiện ra trước cán. Chạy/bay, thủ (khung 1, 11, 12): đuôi cán chĩa về mặt thì khuất sau
    đầu. Khung 10 (leo thang) đeo sau lưng, không khoét.
  - Khung 2 (giơ lên trước khi chém): khuôn chĩa kiếm ra sau, với cán dài thì cán nằm ngang đè lên mặt, hoặc cụt vào tóc nếu
    khoét (chủ game bắt lỗi hai lần). `affine_fix.json` cho lưỡi dựng 78°, lật gương để lưỡi cong về hướng chém, xoay quanh nắm
    tay: chọn cùng Codex astra 6.3 từ 13 phương án trên 6 bộ đồ. Đổi dáng cầm thì xem đủ 16 khung với cả nón 151 nam, nữ.
  - `affine_fix.json`: dời dọc cán tới 15 điểm cho nắm tay ở giữa cán (trừ khung 3, 4 có vệt chém liền và khung 10), dời ngang 2–5
    điểm cho cán đi qua tâm nắm tay.
  - Dựng lại: `shaft.py` → `frames.py` → `clean151.py weapon` → `pack.py` → `gear_wfx.py patch yen_nguyet 89100 88900 0 1 … 15`
    (chạy trước khi chép tấm mới vào game: nó đọc tấm và wfx đang cài làm gốc) → chép `.png`, `.meta.bytes`, `_glow`, `_near`,
    `wfx_encode.ts` → `plus20/bake.py` → `export-character-sheets.ts`, `export-character-fx.ts`.
- **Bốn cây còn lại: tay nằm trước cán (21/12, người chơi báo "cái chuôi bị gãy").** Phán Quan Bút 89400, Bảo Liên Đăng 89500, Nhuyễn
  Tiên 89700, Băng Long Kiếm 89800 cùng lỗi với Đại Đao: nắm tay nằm lệch khe 8–17 điểm về phía lưỡi nên cán đè lên tay, khe hở ra
  ngoài. Rõ nhất khi bay và đứng có cánh. Nhật Nguyệt Luân không bị.
  - `design/gear-art/haft.py <món ...>`: lấp khe của `master.png` bằng cột màu của chính cán (nằm dưới khâu và mẩu đuôi, độ dài như
    cũ) rồi dựng lại `f0.png`; sinh `affine_fix.json` dời từng khung cho giữa cán trùng tâm nắm tay (thường dưới 11 điểm, khung 2 tới 18). Khung 3, 4 (vung) và
    10 (leo thang) giữ chỗ cũ.
  - `frames.py` của món gọi `grip.hold(..., haft.fist(...))`. `haft.NUDGE` nhích cả chỗ nắm lẫn chỗ khoét theo tâm găng áo 151 (trung vị 11 áo): đo bằng tay trần thì cán
    chạy ngang cổ tay. Đại Đao cũng dùng bảng này.
    Khung 2 (giơ lên): găng mỗi áo một chỗ, thấp hơn tay trần khoảng 9 điểm, nên chỉ khoét nơi quá nửa số áo có găng.
  - Dựng lại: `haft.py` → `frames.py` → `clean151.py weapon` → `pack.py` → `gear_wfx.py patch <món> 89100 <tấm> 0 1 … 15` → chép và xuất như
    mục Đại Đao ở trên. Nhuyễn Tiên: từ 22/12 khung 7, 8, 9 là roi thẳng như kiếm (xem mục "Roi thẳng khi đứng có cánh"), hiệu ứng theo affine như mọi khung.
  - **Hiệu ứng cũng phải chừa bàn tay.** Quầng (từ +5) và ảnh hệ vẽ đè lên thân, nên khoét mỗi vũ khí thì từ khi có quầng nắm tay chìm trong
    màu cam và cán lại trông đứt. `gear_wfx.clear_hand` cho hai ảnh `_glow`, `_near` bằng 0 ở nắm tay, cho cả năm món (gồm Đại Đao 88900).
    Kiểm bằng ảnh Unity ở +16 và +20, đừng chỉ xem tấm không hiệu ứng.
  - Chỉ dựng lại hiệu ứng bằng `gear_wfx.py patch`. `scripts/wfx_elements.py` làm viền sáng từ khung 0 đã dời rồi lại dời thêm lần nữa theo
    affine khung 0, nên viền lệch 6–8 điểm.
  - Chỉnh chỗ nắm thì soi đủ 16 khung với cả 11 áo 151: áo nào cũng phải thấy trọn găng trước cán.
  - **Tấm mẫu chỗ cầm:** `design/gear-art/grip_guide.png` (sinh bằng `grip_guide.py`): 16 khung, vòng đỏ = nắm tay, đường xanh = trục cán. Vẽ
    vũ khí hay áo mới thì đưa cho Codex kèm lưới. Áo mới: găng phải nằm trong vòng đỏ, không thì cán đi ngang cổ tay.
- **Roi thẳng khi đứng có cánh (22/12).** Nhuyễn Tiên 89700 khung 7 (đứng có cánh, nhảy bước 1), 8, 9 (rơi) từng dựng roi rủ xuống rồi
  cong ra trước; chủ game chê "nhìn cong xấu quá", chọn thẳng như kiếm. `frames.py`: `HANG = {}`. Hiệu ứng: ba sub về `mode: "loop"`, bỏ
  ô `smear` 7–9 của ba ảnh hệ (cắt phần đáy trang `wfx_hang.py` thêm vào), rồi `gear_wfx.py patch nhuyen_tien 89100 89700 7 8 9`;
  `plus20/bake.py`, `export-character-fx.ts`. Chạy script của món trong worktree thì đổi đường dẫn cứng `co-lau-loan-the` trong script
  và `compose.G`, không thì `bake.py` đọc tấm ở main.
- **Lỗ lông bút Phán Quan Bút, vệt chém Đại Đao (22/12, soát bằng Astra 6.3).**
  - Phán Quan Bút 89400: đốm sáng nửa trong suốt (~50 điểm) trong túm lông tím bị ngưỡng `glow_cut` của `clean151` biến thành lỗ bầu dục
    nhìn xuyên nền ở cả 16 khung. `clean151.WEAPON_OWN['phan_quan_but'] = pinholes=80`: vùng kín nhỏ hơn 80 điểm tấm lấp bằng màu điểm
    đặc gần nhất trước khi làm sạch. Bốn món kia không bật, dựng lại không đổi. Rồi `pack.py`, `gear_wfx.py patch phan_quan_but 89100 89400 0 … 15`.
  - Đại Đao 88900: vệt chém khung 3, 4 tô xanh ngọc, vằn sóng, khung vàng như lòng lưỡi nên trông như lưỡi thứ hai cầm ngược (chủ game hỏi
    "cái đao cầm ngược lưỡi à"). Vẽ lại bằng Astra 6.3 (`trail/grid_prompt.txt` mới: dải lửa đỏ thẫm → cam → vàng trắng, cấm xanh, vằn,
    khung vàng; bỏ câu STYLE đòi hoa văn bên trong), chọn `trail/codex_3.png` → `trail_cut.py` → `pack.py` → `gear_wfx.py patch yen_nguyet 89100 88900 3 4`.
    `patch` không đụng ảnh hệ, nên ô smear 3, 4 của lửa / sét / băng vẫn mang viền sáng theo nét vệt cũ (vằn sóng hiện lên trong vệt mới ở +16).
    `scripts/wfx_retrail.py <tấm cũ 88900.png> <88999.meta.bytes cũ>` (lấy bằng `git show HEAD:…`) làm lại riêng các ô đó: xoá trong bóng
    khung cũ và mới, lấp chỗ chỉ thuộc khung cũ bằng màu hiệu ứng quanh đó, thêm viền sáng theo nét khung mới. Ô vòng giữ nguyên từng điểm. Rồi
    `wfx_encode.ts`, chép ba trang hệ vào game. Vầng lửa có vân mây ở +17 → +20 là hiệu ứng chung của đồ 151 (`plus20/crescent_*`), không phải vệt.
    Bay tới vẫn kéo đao sau lưng, cạnh sắc quay xuống; đứng có cánh, nhảy, rơi cầm chéo, lưỡi chúc xuống phía trước (mục trên).
  - Sau cả hai: `plus20/bake.py` (đặt `compose.G` về worktree), `export-character-fx.ts`, `export-character-sheets.ts`.
- **Cán đứt khi leo thang, sao +16 lệch (20/12).** Khuôn chừa khe cho nắm tay, nhưng lúc leo thang nhân vật quay lưng nên khe lộ
  ra: `grip.join()` nối mẩu đuôi vào cán (nay chỉ Nhật Nguyệt Luân khung 11 còn dùng, các món khác đã có cán liền). Nhật Nguyệt Luân khung 9 (rơi)
  dời (−3, +12) về đúng tay. Khung có affine riêng thì điểm sao +16 tính theo affine đó, trước đây lệch tới khoảng 81 điểm (89600
  khung 1, 13; 88900 khung 7). `gear_wfx.py patch` chỉ vá khung nêu tên, giữ phần ảnh hệ chỉnh tay. `frames.py` của Nhuyễn Tiên
  phải chạy bằng `/opt/homebrew/bin/python3.13` (Pillow khác làm lệch khung 3 một điểm).
- **Nón 151 to hơn nón 101 (13/12).** Đo ở dáng đứng: nón 101 nhô trên mặt 40–72 điểm, nón 151 67–95 điểm, diện tích
  nón nhiều hơn 30–50 % (áo chỉ hơn 3 %, vũ khí bằng nhau). Thu đều cả nón 80 % thì không được: nón 151 vẽ liền tóc,
  tóc nhỏ hơn đầu, lộ da đầu và tai lúc chạy, quay lưng. `set151/build.py` (`pull_top`, `HAT_KEEP` 40, `HAT_PULL` 0,7)
  giữ nguyên mọi thứ trong 40 điểm quanh tâm mặt (tâm mặt lấy từ tấm mặt 60300/60100 ở bước đầu tiên dùng khung đó),
  phần xa hơn kéo về phía đầu còn 70 % khi thẳng lên, ngang tai không kéo. Làm ở cỡ to trước clean, thu một lần. Kết
  quả: đỉnh nón 53–73 điểm trên mặt (ngang nón 101 cao nhất), diện tích giảm ~22 %. Mức 0,7 cố định này sau đó được
  thay bằng mức kéo từng khung (mục "Nón cùng cỡ nón 101" bên dưới): soát lại thì bản 0,7 vẫn hở một vệt da đầu sau
  vương miện ở a0s0, a1, a3s1, a6.
- **Sửa độ khớp áo / nón với thân (13/12, lưới `g9a`).** Lúc đứng có cánh (nhảy bước 1) và bay (chạy bước 0), áo có
  nắm tay da trần hoặc tay rời khỏi ống tay (Lạc Hồng nữ), nón có lọn tóc bên đứng xa má, hở da đầu (Hỏa Phượng). Lưới
  cũ chỉ có lớp khuôn đứng một mình nên Codex không biết thân nằm đâu. `set151/armfix_grid.py <bộ> <ao|non> <nam|nu>
  g9a <khung>` đặt ô Codex cũ lên bóng thân 99000 tô một màu khoá (xanh lam #00FFFF, riêng Long Khải xanh lá #00FF00
  vì áo nó có xanh lam), với nón thêm vùng mặt màu khoá đậm hơn. Prompt `prompts/armour_arms.txt` (cổ áo giữa dưới
  đầu, tay áo ôm tay, tay bị che vẽ thành găng màu áo) và `prompts/hat_fit.txt` (tóc và phần bên ôm đầu, không hở da
  đầu, chừa vùng mặt, giữ mào). `grid_lay.json` ghi `under` / `under2`; `build.py` bỏ màu đó (`key_flood`) trước khi
  dựng. Khung: áo 2 và 13 (khuôn 74x00/78x00: chạy bước 0 → 2, nhảy bước 1 → 13); nón nam 0 và 1 (khung 5 của nhảy
  bước 1 suy từ khung 0), nón nữ 0, 1 và 7 (khuôn nón nữ cũng là 94300: nhảy bước 1 là khung 5 suy từ khung 0, khung 7 là quay lưng). Cả 24 lớp mỗi lưới một lần Codex, ảnh trong
  gear-art-drafts như các lưới khác; đã dựng lại, so ở cỡ thật và cài vào games/.
- **Nón cùng cỡ nón 101: mắt, chiều cao, da đầu (13/12).** Sau `g9a`, tóc mái nhiều nón vẫn che mắt (Lạc Hồng nam
  a3, a6; nữ lúc chạy; lúc quay người), mào cao hơn nón 101 tới 32 điểm. Đo từng bước so với 3 nón 101 (94300/94100/94000,
  98300/98100/98000): phần mắt + miệng của tấm mặt bị nón che, đỉnh nón, điểm thân phía trên mắt mà nón không che.
  Chủ game chọn: đỉnh nón không cao hơn đỉnh nón 101 cùng bước quá 10 điểm, không che mắt hơn 101, không lộ da đầu.
  - Tóc mái (`g9b`, `armfix_grid.py ... mat`, prompt `hat_fringe.txt`): phần mặt mà nón 101 cùng bước để lộ được tô màu
    mặt đè lên nón (như khoét sẵn chỗ mắt), Codex vẽ lại mép tóc mái quanh đó. 10 lưới: Long Khải nam 3, nữ 1–3; Hỏa
    Phượng nam 2–3, nữ 1; Dạ Liên nữ 2; Lạc Hồng nam 0–2, nữ 2–3; Nhật Nguyệt nữ 1–3; Âu Cơ nam 2–3, nữ 3.
  - Kéo từng khung (`build.py` `hat_pull`): mức kéo tính riêng mỗi khung để đỉnh xuống `đỉnh 101 − HAT_TOP_PAD` (10),
    nhưng không lộ thêm da đầu quá `SCALP_TOL` so với không kéo (tìm nhị phân). Thử hai vùng giữ: 40 điểm quanh tâm mặt
    (kéo tới 35 %) và tới đỉnh đầu + 4 (chỉ nén mào, tới 60 %); lấy bản đỉnh thấp hơn. Khung không thấy mặt (quay lưng)
    lấy tâm đầu từ đỉnh thân 99000. Đã thử và bỏ: ép khít khung nón 101 (nón méo, tóc mái vẫn che mắt), thu đều cả nón
    (lộ đầu trọc), nén mào tới 35 % cho bằng đúng 101 (búp sen, lông, cánh bẹp hẳn).
  - Mào quá cao (`g9c`, `armfix_grid.py ... cap`, prompt `hat_crest.txt`): nền trên `đỉnh 101 + 10` tô xanh lam
    #0000FF (`under3`, `build.py` bỏ đi), Codex vẽ mào gọn hơn cùng chi tiết để cả nón nằm dưới dải. Dạ Liên nam 0–3, 7;
    Lạc Hồng nam 0–3, nữ 0, 2, 3, 7; Lạc Hồng nam khung quay lưng 7 thêm `g9d` với `cap=-14` cho chùm lông gọn bằng
    phía trước. Lần đầu dải đặt đúng đỉnh 101 thì Codex bỏ gần hết búp sen, lông còn vài cọng: không dùng.
  - Kết quả cả 12 nón so với 101: che mắt hơn nhiều nhất +10 điểm phần trăm (Âu Cơ nam lúc chạy; trước là tới +82),
    đỉnh cao hơn tối đa ~10 điểm (nữ lúc chạy a1s1/a1s4 nón 101 có khung tóc bay riêng nên so lệch thêm, mặt không
    nhún), không bước nào lộ da đầu. `build.py` tự lấy `codex_*.png` ở gear-art-drafts khi thư mục lưới không có; dựng
    lại 24 tấm từ repo ra đúng từng byte bản đã cài vào games/.
- **Áo che miệng (lưới `g9e`–`g9h`).** Lông vai và cổ áo của áo nam Hỏa Phượng, Long Khải, Lạc Hồng che miệng và cằm
  ở các khung chưa từng sửa (a4, a6, a8, a9 = khung 14–16, 21–23, 25, 26). Đo: phần mặt mà tổ hợp 101 cùng bước để lộ
  nhưng áo 151 che (nón 151 không che); trước khi sửa tới 184 điểm (Hỏa Phượng a6s1), áo nữ nhiều nhất 17.
  - `armfix_grid.py <bộ> ao <giới> <lưới> <khung> mat` (prompt `armour_face.txt`): vẽ bóng mặt dưới áo, phần mặt mà áo
    101 (74300 / 78300) để lộ tô đè lên áo bằng màu cấm `KEEP` (`under3`; mặc định xanh lam #0000FF, Long Khải đỏ
    #FF0000 vì áo nó xanh lam). Codex vẽ lại phần áo chạm vùng đó cho dừng dưới và cạnh nó. Lần đầu chỗ khoét tô màu mặt
    (`g9e`/`g9f`) thì Codex vẫn để đầu lông đè miệng: không dùng màu mặt cho chỗ khoét áo.
  - `grid_lay.json` của lưới này có `keep_edge`: `build.py` `keep_edge` kẻ viền (màu viền tối nhất của chính áo, 3 điểm
    ở cỡ lưới) dọc mép áo chỗ vùng cấm cắt, vì Codex chừa đúng mép màu cấm nên mép đó trơn không viền; và trả lại lỗ kín
    nhỏ (≤ 250 điểm) do bước bỏ bóng thân / bóng mặt ăn mất (ngọc xanh thắt lưng Hỏa Phượng trùng màu bóng cyan hoặc màu
    mặt). Chỉ lưới có cờ này mới qua bước đó, các tấm khác dựng lại không đổi.
  - Lưới: Hỏa Phượng nam `g9g` (14, 15, 16, 21, 22) + `g9h` (23, 25, 26); Long Khải nam `g9g` (15, 16, 21, 23, 26);
    Lạc Hồng nam `g9g` (21, 22, 25). `g9e`/`g9f` là lần thử màu mặt, bị lưới sau đè. Kết quả: cả ba áo về 0 ở mọi khung đã
    sửa; còn lại a3s0 bộ nào cũng ~20–25 điểm (kể cả bộ chưa đụng) và a2s1 Dạ Liên/Âu Cơ ~30, chưa sửa. Đã cài vào games/.
- **Áo lệch mặt: cổ áo, vai áo trồi lên má, cằm (lưới `g9i`/`g9j`, chế độ `head`).** So với áo 101 thì lọt (áo 101 có
  bao tay rồng che má theo thiết kế), nhưng trong game nhìn áo với mặt lệch nhau. Đo tuyệt đối: `head_mask` = phần da
  đầu của thân 99000 (mỗi hàng lấy dải da liền chứa tâm mặt, từ đỉnh tới cằm; dưới hàng rộng nhất của nửa trên không
  rộng hơn hàng trên, 8 điểm sát cằm thu 2 điểm mỗi hàng) hợp lớp mặt; trừ nón 151 của bộ; đếm điểm áo đè lên. Trước
  khi sửa tới 425 điểm (Long Khải nam a4s1).
  - `armfix_grid.py <bộ> ao <giới> <lưới> <khung> head`: như `mat` nhưng vùng cấm là `head_mask` trừ nón 151 của bộ,
    prompt `armour_face.txt`, có `keep_edge`.
  - Lưới: nam Long Khải `g9i` (8, 11, 12, 14, 15) + `g9j` (16, 21, 22, 23, 26), Hỏa Phượng `g9i` (8, 11, 12, 14, 15) +
    `g9j` (16, 21, 22, 25, 26), Dạ Liên `g9i` (8, 15, 16, 22, 24) + `g9j` (25, 26), Lạc Hồng `g9i` (8, 11, 12, 16, 21) +
    `g9j` (22, 25, 26), Nhật Nguyệt `g9i` (8, 12, 15, 16, 25), Âu Cơ `g9i` (8, 15, 16, 25); nữ (thư mục Long Khải
    `a_ao_nu`) `g9i`: Long Khải (8), Hỏa Phượng (8, 25), Dạ Liên (8, 22, 25), Lạc Hồng (8, 15, 16, 21, 25), Nhật Nguyệt
    (25), Âu Cơ (8, 15, 16, 25).
  - Kết quả: mọi khung đã sửa về ≤ 160 điểm, phần còn là đường viền sát mép cằm. Không sửa: a1 (khung 2–7, đi) và a2s1,
    a2s2 (khung 9, 10, quay người): phần đè là cổ áo ở gáy, sau tai, hoặc tay áo chắn ngang lúc quay như áo 101.
  - `keep_edge` thêm bước dọn vệt màu khoá kẹt giữa áo (Codex để lại vài điểm màu bóng thân cyan / xanh lá trong áo, có
    khi bị bước trả ngọc trả lại): vệt gần màu khoá trong vùng mặt / vùng cấm của `grid_in` (nở 8 điểm) tô bằng màu áo kề
    bên; bộ không có màu nào giống bóng thân (mọi bộ trừ Hỏa Phượng, `UNDER_ART`) thì tô ở đâu trong ô cũng được, kể cả
    lỗ vừa trả lại. Sau bước này 12 tấm áo không còn điểm màu khoá nào mà tấm cũ không có.
- **Nón Long Khải nữ: lọn tóc vắt qua mặt (lưới `a_non_nu/g9c`, `head` cho nón).** Ở khung nghiêng (khung nón 1, 2 =
  đi, quay) lọn tóc trước vắt từ thái dương qua má xuống dưới cằm; lưới `mat` (g9a/g9b) chỉ khoét mắt nên Codex kẻ viền
  quanh chỗ khoét, bỏ màu mặt xong thành "cửa sổ" viền xám ở mắt và miệng (lỗ kín 53, 70 điểm). `head` với nón: vùng cấm
  = `head_mask` trừ mũ 101 cùng bước, giao nét mặt (mắt, miệng của lớp mặt) nở 6 điểm, prompt `hat_face.txt` bảo lọn
  tóc rủ xuống bên mặt chứ không vắt ngang. Hai lần thử trước bỏ: vùng cấm cả mặt lộ dưới mũ 101 thì Codex xoá luôn tóc
  hông (sau đầu lộ da như hói); cắt thẳng ở mép sau mắt thì tóc hông thành đường thẳng đứng. Kiểm lỗ kín mọi nón 151:
  chỉ còn khe nhỏ giữa lọn tóc / trâm (≤ 36 điểm, mũ 101 nữ cũng có 7–12), Long Khải nữ khung 7 (quay lưng) khe 22
  điểm là chỗ cổ lộ giữa hai đuôi tóc.
- **Kiểm cả bộ 151 (13/12, sau khi cài):** mọi bước của 6 bộ × 2 giới, đặt cạnh 101 (nón che mắt, áo che mặt, áo đè
  đầu, lỗ kín trong nón, điểm màu khoá sót). Còn lại đúng thiết kế: a2s1/a2s2 áo che mắt như áo 101 (101 nữ 66 điểm),
  Dạ Liên / Âu Cơ nam a2s1 dải lụa trước cằm ~30 điểm.
- **Độ nét (13/12):** 30 tấm 151 vẫn RGBA32 không nén, lọc điểm (filterMode 0). Quầng alpha mép ~1,1 điểm (101 gốc
  ~1,7), viền ngoài tối hơn hẳn mảng; sửa vừa thân / mặt không làm mờ áo, chỉ khung quay lưng nón Dạ Liên / Lạc Hồng nam
  bớt ~20 % tương phản trong mảng tóc. Thứ tự vẽ trong game là thân → mặt → nón → áo → vũ khí (`CharacterLook.Layers`):
  bảng xem phải vẽ áo đè nón.
- **Áo, quần, giày, nón lệch thân (20/12, lưới `g9k1`–`g9k7`, chế độ `worn`).** Trước khi sửa, thân 99000 lộ da cạnh ống
  tay, găng, ống quần, giày ở gần như mọi bước; nón hở viền da đầu sau gáy.
  - Vẽ lại: `armfix_grid.py <bộ> ao <giới> g9kN <khung…> worn` đặt áo cũ đè lên hình nộm màu khoá đúng dáng từng khung,
    prompt `armour_worn.txt` bảo Codex mặc kín tay, chân, giày theo hình nộm (`pose.png`). Mô hình `gpt-6.3-astra`.
  - Ráp (`set151/fit.py`, cần numpy, scipy; chạy bằng `/opt/homebrew/bin/python3.13`): `skin` = phần thân áo phải che (trừ
    đầu, cổ, nón); `stretch` nắn hình áo giãn ra mép thân nên viền và hoạ tiết giãn theo; `plug` lấp khe còn lại bằng
    chính hình thân nhuộm màu vải tối của bộ (`CLOTH`); `dekey` bỏ vệt màu khoá. Nón: `cover` kéo màu tóc phủ viền da đầu.
  - Tay giơ ngang đầu (chém a2s1, a2s2) và cạnh đầu (leo a5) từng bị `head_mask` tính là đầu nên không được che mà số đo
    vẫn báo 0: `skin` tách tay ra bằng vòng tròn `ARM`. Khi đổi `skin`, xem ảnh phóng to chứ đừng chỉ tin số đo.
  - Đã thử và bỏ: kéo màu mép áo ra (`cover` cho áo) làm nhoè vàng, viền rách; lấp khe bằng một màu phẳng lộ mảng nâu, đỏ;
    tự dò màu vải từ hình ra sai màu.
  - Đo lại: `python3.13 set151/fit.py <bộ> <nam|nu>` in điểm lộ từng bước.
  - Dựng nón trước, áo sau: `skin` trừ phần nón che, và `build.py` đọc nón vừa dựng trong `out/` của bộ, không đọc nón đang
    cài trong game. `gear-art-drafts` chỉ giữ lượt đã chọn ở mỗi lưới (lượt bỏ nằm trong `khac/`) nên
    `build.py <bộ> <non|ao> <giới> 1` ra đúng hình đang cài (áo Âu Cơ nữ thêm `g2=2`).
  - Lượt đã chọn ở các lưới `g9k` của áo (không ghi = 1): Long Khải nữ `g9k3=3`; Hỏa Phượng nam `g9k4=2`;
    Dạ Liên nam `g9k1=3 g9k4=2 g9k6=2 g9k7=2`, nữ `g9k3=2`; Lạc Hồng nữ `g9k1=4 g9k3=2 g9k4=2`; Nhật Nguyệt nam `g9k3=2`,
    nữ `g9k2=5 g9k3=2 g9k4=2 g9k5=4`; Âu Cơ nữ `g9k1=2 g9k3=2`.
  - Bốn ảnh ghép tay: Lạc Hồng nữ `g9k1` lượt 4 = lượt 3 với ô khung 3 của lượt 1 (có giày sau), chấm sửa nhỏ ở ô khung 3, 4;
    Nhật Nguyệt nữ `g9k2` lượt 5 = lượt 3 với ô khung 8 của lượt 2 (tay giơ đúng chỗ); Dạ Liên nam `g9k4` lượt 2 = lượt 1 bỏ
    dải lụa hồng (bị tách nền mất ruột, còn hai nét viền); Dạ Liên nam `g9k6` lượt 2 = lượt 1 với tay phải khung 14 nới 1,28
    lần, xoay lên 10° quanh khuỷu (găng Codex vẽ ngắn hơn bàn tay thân nên `stretch` kéo phình cả dải lụa bên cạnh).
  - Bốn bước leo (khung 17–20) phải nằm chung một lưới (`g9k6`): `g9k3` và `g9k4` chia đôi động tác này nên màu giáp lưng,
    vòng tay, dải lụa chớp đổi khi leo. Ô nào lượt gần nhất đã mất chi tiết thì lấy ô cũ hơn bằng `<khung>@g9k`.
  - Bước thở lúc đứng (khung 1): đầu và thân nhích lên 3 điểm còn bàn chân đứng yên. `build.legs` giãn đoạn ống chân, giữ
    nguyên giày; dời cả hình rồi để `stretch` kéo bù thì mũi giày phồng lên xẹp xuống.
  - Bước ra chiêu a6s0 đưa nắm tay lên trước cổ: dưới cằm là ngón tay nên phải che cả vùng cổ (`FIST_UP`).
- **Icon túi 6 vũ khí (13/12):** icon cũ thu thẳng từ `master.png`, viền mảnh hơn icon 101. `weapon_icon_clean.py` dựng
  lại như `ai/<vk>/scripts/icon.py` (cùng góc / cỡ / dời, dò lại khớp từng điểm icon cũ), làm sạch ở ×6 bằng
  `clean151.clean(**WEAPON)` rồi thu; trước đó lấp khe alpha nhỏ kín trong hình (khe giữa nét lông Phán Quan Bút thành vệt
  tối nếu để nguyên). Ghi `items/i347–i351, i400` + `data/icons/*.webp`; icon nén ASTC như mọi icon khác.
- **Hai bộ thêm (`sets.EXTRA151`, 09–10/12, đã cài vào games/)**: Nhật Nguyệt (đen sơn mài, bạc, vàng; khuôn Tử Thần
  94200; dáng đứng 2; tấm 95000 / 75000 / 99100 / 79000, icon i384–i391, đi với Nhật Nguyệt Luân 89600) và Âu Cơ (hạc
  ngà + hồng đào, lót nâu mận; khuôn Tiên 94000; dáng đứng 1; tấm 95100 / 75200 / 99200 / 79100, icon i392–i399; vũ
  khí riêng Đại Đao Yển Nguyệt 88900 từ 10/12, trước đó bảng xem cầm tạm Bảo Liên Đăng). Mọi lưới lần 1, riêng áo nữ Âu Cơ g2 lần 2 (lần 1 lỗi 504):
  `build.py au_co ao nu 1 g2=2`. Bản sao Unity với số tấm thật đúng cả 4 nhân vật.
- Lưu ý `export:items`: lệnh này ghi lại `ItemCatalog.txt` từ `data/items.json`. Từ 09/12 `src/cli/export-item-art.ts`
  tự đổi tên (`RENAME`: món 42 "Kim", 427, 430) và đặt cánh cấp 51 (`LEVEL`), nên chạy lại không làm mất Kim nữa; đừng
  trả `ItemCatalog.txt` về bản HEAD sau khi chạy. (Trước 09/12 lệnh này đổi "Kim" về "Lượng", phải trả file.)

### 8.5 Ngoài plan vẽ: món, chỉ số, công thức (đã làm)

**Đã làm (chưa deploy):** 48 món đồ của 6 bộ: món 750–797 trong `data/items.json`, `ItemCatalog.txt` và `[[item]]` của
`game-server/data/world.toml` (khối "Đồ 6 bộ cấp 151"). Món = 750 + 8 × bộ + ô, icon = 352 + 8 × bộ + ô, bộ theo thứ tự
Long Khải, Hỏa Phượng, Dạ Liên, Lạc Hồng, Nhật Nguyệt, Âu Cơ, ô theo `SLOTS151` (Nón nam, Nón nữ, Áo nam, Áo nữ, Giày nam,
Giày nữ, Nhẫn, Dây Chuyền). Tên "Nón / Áo / Giày / Nhẫn / Dây Chuyền + tên bộ" (nam nữ chung tên như "Nón Thần Long")
[project đặt]. Nón, Áo mang số tấm của `sets.py` `new`; Giày, Nhẫn, Dây Chuyền `graphic` -1 như đồ 101. Cấp 151, hệ bit 1,
độ bền 300, 5 búa như đồ 101.

| Bộ | Món | Nón nam / nữ | Áo nam / nữ | Icon |
|---|---|---|---|---|
| Long Khải | 750–757 | 94400 / 98400 | 74400 / 78400 | i352–i359 |
| Hỏa Phượng | 758–765 | 94700 / 98700 | 74700 / 78700 | i360–i367 |
| Dạ Liên | 766–773 | 94800 / 98800 | 74800 / 78800 | i368–i375 |
| Lạc Hồng | 774–781 | 94900 / 98900 | 74900 / 78900 | i376–i383 |
| Nhật Nguyệt | 782–789 | 95000 / 99100 | 75000 / 79000 | i384–i391 |
| Âu Cơ | 790–797 | 95100 / 99200 | 75200 / 79100 | i392–i399 |

Chỉ số: `[[gear.kinds]]` bậc 151 cho Nón, Áo, Giày, Nhẫn, Dây chuyền = bậc 101 của ô đó × 1,3 (như vũ khí; bảng +N bậc 151 đã
có đủ 8 chỉ số), [items.md](../../game-server/docs/rules/items.md#chỉ-số-riêng-từng-món). Công thức Bậc IV ở Pháp sư: Nón 24,
Áo 25, Nhẫn 26, Giày 27, Dây chuyền 28 (48 + 48 nguyên liệu Bậc 4 cùng họ với Bậc III của loại đó, 300.000 Xu, cấp 151; ra món
đúng giới), [craft.md](../../game-server/docs/rules/craft.md#công-thức); menu client tự hiện nút "Bậc IV (Lv 151)".

6 vũ khí đã thành món trước đó: 738–743, công thức Vũ khí Bậc IV (`[[craft]]` 23), xem [mục 5](#5-plan-5-vũ-khí-151-0612).

Còn lại: deploy server + admin + Game. Production có bản admin đè `gear` và `crafts` (thay cả mục của world.toml): sau deploy
phải thêm 5 dòng `[[gear.kinds]]` bậc 151 và 5 công thức 24–28 vào hai bản đè đó, không thì bậc 151 và nút Bậc IV mới không
có trên production.
