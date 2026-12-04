# Doanh Trại (sứ quân)

Phiên **DT4** (04/12/2026, game 1.2.0): nick mania4 (cấp 121, sứ quân "Chiến") trên điện thoại, Frida ghi gói gửi và nhận. File: `captures/arena-2026-12-04/` (`doanh.jsonl`, `M26.bin`, ảnh `dt-*.png`; thư mục `captures/` không có trong git). Chỉ mở hộp thoại và bảng để xem: **không bấm Vào ải, Tiễu phỉ, Phỉ tướng, nâng cấp Binh pháp hay Mua Quân nhu**, vì đó là việc của cả sứ quân (có người chơi thật).

Doanh Trại là **trại riêng của sứ quân**: chỗ xem và nâng cấp Binh pháp bằng quỹ chung, đổi Quân công lấy đồ, và mở lượt đánh phỉ cho cả sứ quân.

## Vào và ra

- Vào: **Vệ Binh Lê Dũng** (npc 111, Làng Thanh Khê M1) → dòng 0 "Vào doanh trại": `c2s/57 (0, "M1", 111)` → `s2c/13 ("M26", 25, 0, 0)` → `c2s/11 "M26"` → `s2c/11` (4513 byte) → `c2s/43 "M26"` → `s2c/43` = `"M26" 03` (không quái, không ai khác). [Đo DT4]
- Ra: **Lính Gác Doanh** (npc 164) "Rời doanh trại?" [Rời doanh trại, Đóng]; dòng 0 → `s2c/13 ("M1", 0, 0, 0xff)`, về Thanh Khê khu 0 cạnh Vệ Binh. [Đo DT4]
- Bấm **Đóng** trong mọi hộp thoại ở đây cũng gửi `c2s/57` với số dòng của nút Đóng; server trả `s2c/1111` rỗng. [Đo DT4]
- Ô khu ở góc phải hiện **tên sứ quân** ("Chiến") thay cho "Khu N". Chạm vào thì hiện "Không thể đổi khu ở nơi này". Mỗi sứ quân có một trại riêng, ở `s2c/11` khu 0. [Đo DT4]
- Người chưa có sứ quân vào thì sao: chưa đo.

## Map M26

- `s2c/11`: `M26` "Doanh Trại", khu 0, chỗ đứng (384, 512), chỉ số map 25, 22 × 64 ô (1408 byte ô). Bản gốc lưu ở `captures/arena-2026-12-04/M26.bin`. Server bản làm lại chưa có file này. [Đo DT4]
- Một mặt đất phẳng, hai bục gỗ trên cao. Cảnh: tháp canh, cờ, giá vũ khí, lều xanh, lò lửa, điện chỉ huy có bàn bản đồ, trống trận, lều trắng, kho lương (bao, thùng). [Đo DT4, ảnh]

| npc | Tên | Đứng (trái → phải) | Câu | Nút |
|---:|---|---|---|---|
| 164 | Lính Gác Doanh | cạnh chỗ vào | "Rời doanh trại?" | Rời doanh trại, Đóng |
| 165 | Quân Sư Trại | trước lò lửa | "Thống lĩnh trở lên mới được khởi binh. Chọn loại lượt:" | Tiễu phỉ, Phỉ tướng, Đóng |
| 166 | Tiên Phong Trại | cạnh điện chỉ huy | "Sứ quân đang có lượt đánh phỉ thì vào ải ở đây." | Vào ải, Đóng |
| 167 | Hậu Cần Trại | cạnh kho lương | "Binh pháp và Quân nhu của sứ quân." | Binh pháp, Quân nhu, Đóng |

Chạm NPC: `c2s/13 ("M26", npc)` → `s2c/57` như mọi NPC có menu ([14-npc](14-npc.md)). [Đo DT4]

## Đánh phỉ

- **Quân Sư Trại** mở lượt cho cả sứ quân ("khởi binh"), chỉ người có chức **Thống lĩnh** trở lên. Hai loại lượt: **Tiễu phỉ** và **Phỉ tướng**.
- **Tiên Phong Trại** cho vào ải khi sứ quân đang có lượt.
- Số lượt mỗi tuần và bậc chức: chưa đo. Binh pháp cho biết có giới hạn lượt theo tuần (Tiếp tế, Hiệu triệu thêm lượt).
- Thông báo của sứ quân lúc bắt: "Tối nay sau giờ bạch hổ, mở đánh phỉ tướng nha ae", nên Phỉ tướng có vẻ được hẹn giờ đánh chung.
- Chưa bấm nút nào, nên chưa có gói, ải, quái hay phần thưởng.

## Hậu cần: Binh pháp và Quân nhu

Bấm Binh pháp hay Quân nhu đều mở bảng **Hậu cần** có hai thẻ. Gói `c2s/1265` / `s2c/1265`, cùng opcode với bảng Sứ quân ([11-panels](11-panels.md)), byte đầu là lệnh con [Đo DT4]:

| Bước | Gửi | Nhận |
|---|---|---|
| Bấm Binh pháp | `c2s/57 (0, "M26", 167)` | `s2c/1265 68` + 6 byte 0 (7 byte): lệnh mở bảng |
| Bảng mở | `c2s/1265 00` | `s2c/1265 00` (187 byte): sứ quân của mình |
| Thẻ Binh pháp | `c2s/1265 1a` | `s2c/1265 1a` (2043 byte) |
| Thẻ Quân nhu | `c2s/1265 1c` | `s2c/1265 1c` (127 byte) |

**`s2c/1265 00`, sứ quân của mình** (chưa giải hết):
- Đã chắc: tên "Chiến", **Quân lương 16.011** (i64 `0x3e8b`), thông báo của sứ quân (string), tên "tiheo1", Quân công của mình 216 (`0xd8` gần cuối). [Đo DT4]
- Đoán: `u8 5` trước ba số i64 19.942, 29.500, 16.011 là cấp sứ quân 5, EXP 19.942 / 29.500. Cấp 5 khớp chuyện Hiệu triệu (mở ở cấp 6) còn khoá. Hai byte `0x22 0x28` (34, 40) có thể là số người / tối đa. [Suy luận]

**`s2c/1265 1a`, Binh pháp:** `u8 1a; 5 byte 0; u8 n (7); n × {u8 mã; u8 cấp; u8 cấp tối đa; u8 cấp sứ quân cần; i64 giá lên cấp kế (Xu quân lương); u8 ?}`, rồi mô tả và chữ từng cấp. Byte cuối mỗi dòng là 1 ở hai mục đã có cấp, 0 ở các mục khác [Chưa rõ]. Nâng cấp trả bằng **Quân lương**, quỹ chung của sứ quân. [Đo DT4]

| Mã | Binh pháp | Cấp (mania4) | Mở ở sứ quân cấp | Giá lên cấp kế | Tác dụng mỗi cấp 1 → 5 |
|---:|---|---|---:|---:|---|
| 1 | Luyện binh | 1/5 | 2 | 100.000 | Tăng EXP đánh quái cho mọi thành viên: +2, 4, 6, 8, 10% |
| 2 | Trận pháp | 2/5 | 3 | 200.000 | Tăng sát thương và sinh lực khi đánh Tiễu phỉ, Phỉ tướng: +2, 4, 6, 8, 10% mỗi thứ |
| 3 | Tiếp tế | 0/5 | 4 | 50.000 | Cấp 1–4 "Chưa có tác dụng"; cấp 5 +1 lượt Tiễu phỉ mỗi tuần |
| 4 | Lương thảo | 0/5 | 5 | 50.000 | Tăng Xu khóa nhặt trên bản đồ cho mọi thành viên: +1, 2, 3, 4, 5% |
| 5 | Hiệu triệu | 0/5 | 6 | 50.000 | Tăng quân công thưởng Phỉ tướng +10, 20, 30, 40, 50%; cấp 5 thêm +1 lượt Phỉ tướng mỗi tuần |
| 6 | Hậu cần | 0/5 | 7 | 50.000 | Tăng quân công và Xu khóa thưởng cuối Tiễu phỉ: +2, 4, 6, 8, 10% |
| 7 | Uy danh | 0/1 | 10 | 500.000 | "Dấu hiệu uy danh của sứ quân (cờ hiệu viền vàng, danh hiệu Danh tướng cho Chủ soái)"; cấp 1: "Chưa có tác dụng, phần hình sắp có" |

Bảng hiện giá theo dạng "Lên cấp 2: 100.000 Xu quân lương"; mục chưa mở hiện "Mở ở sứ quân cấp 6". Giá các cấp sau cấp kế không có trong gói. [Đo DT4, ảnh `dt-15`, `dt-16`]

**`s2c/1265 1c`, Quân nhu:** `u8 1c; 9 byte 0; i32 quân công của mình (216); u8 n (7); n × {i32 thứ tự; i32 mã món; i32 giá (quân công); i16 tối đa mỗi tuần; u8 cấp sứ quân cần; u8 mở}`. Đọc hết 127 byte. Số đã mua trong tuần không thấy riêng (cả 7 món đều 0/N trên màn hình), có lẽ nằm trong 9 byte 0 hoặc chưa có [Chưa rõ]. [Đo DT4]

| Món | Mã món | Giá (quân công) | Mỗi tuần | Sứ quân cấp | Mở |
|---|---:|---:|---:|---:|---|
| Trứng Gà | 3 | 7 | 7 | 1 | có |
| Băng Tâm | 21 | 35 | 10 | 1 | có |
| Trứng Linh Điểu | 4 | 29 | 3 | 2 | có |
| Bình Huyết Linh (Rỗng) | 16 | 110 | 3 | 3 | có |
| Trứng Thần Ưng | 5 | 77 | 1 | 5 | có |
| Trứng Phượng Hoàng | 6 | 230 | 1 | 8 | không ("Cần sứ quân cấp 8 để mở mục này") |
| Trứng Thần Long | 12 | 550 | 1 | 9 | không |

- **Mã món không phải mã vật phẩm**: Băng Tâm là vật phẩm 487, Bình Huyết Linh (Rỗng) là 415 ([12-skills-items](12-skills-items.md)). Client tìm tên và hình theo mã món bằng bảng nào thì chưa rõ, có thể là một bảng cấu hình riêng của Quân nhu [Chưa rõ].
- Dưới bảng ghi "Cần ở sứ quân từ 3 ngày trở lên." (luật mua). [Đo DT4, ảnh `dt-17`, `dt-18`]
- **Quân công** là điểm riêng của từng người, còn **Quân lương** là quỹ chung. Có được quân công từ đâu: Hiệu triệu và Hậu cần nói là thưởng Phỉ tướng và cuối Tiễu phỉ. [Suy luận từ chữ]

## Còn mở

- Đánh phỉ: gói khởi binh (Quân Sư), vào ải (Tiên Phong), quái, thưởng, số lượt mỗi tuần, bậc chức (Thống lĩnh, Chủ soái, …). Cần người có chức, hoặc hỏi người dùng trước khi bấm.
- Nâng cấp Binh pháp, mua Quân nhu: gói gửi đi và lời từ chối (mania4 không đủ quân lương; có thể bị luật 3 ngày).
- Cách góp Quân lương, cách tăng cấp sứ quân, từng trường còn lại của `s2c/1265 00`.
- Người không có sứ quân bấm "Vào doanh trại".
- Bản làm lại chưa có M26, NPC 164–167, sứ quân hay đánh phỉ.
