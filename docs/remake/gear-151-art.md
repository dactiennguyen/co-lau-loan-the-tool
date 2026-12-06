# Đồ cấp 151: điều tra đồ 51 / 101 và plan vẽ

Điều tra ngày 06/12 trên tấm gốc trong `games/Assets/GameAssets/` (characters, weapons, items) và `data/items.json`. Chưa vẽ gì.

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
