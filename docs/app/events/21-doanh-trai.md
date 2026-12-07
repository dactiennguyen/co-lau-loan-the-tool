# Doanh Trại (sứ quân)

Phiên **DT4** (04/12/2026, game 1.2.0): nick mania4 (cấp 121, sứ quân "Chiến") trên điện thoại, Frida ghi gói gửi và nhận. File: `captures/arena-2026-12-04/` (`doanh.jsonl`, `M26.bin`, ảnh `dt-*.png`; thư mục `captures/` không có trong git). Chỉ mở hộp thoại và bảng để xem: **không bấm Vào ải, Tiễu phỉ, Phỉ tướng, nâng cấp Binh pháp hay Mua Quân nhu**, vì đó là việc của cả sứ quân (có người chơi thật).

Doanh Trại là **trại riêng của sứ quân**: chỗ xem và nâng cấp Binh pháp bằng quỹ chung, đổi Quân công lấy đồ, và mở lượt đánh phỉ cho cả sứ quân.

## Vào và ra

- Vào: **Vệ Binh Lê Dũng** (npc 111, Làng Thanh Khê M1) → dòng 0 "Vào doanh trại": `c2s/57 (0, "M1", 111)` → `s2c/13 ("M26", 25, 0, 0)` → `c2s/11 "M26"` → `s2c/11` (4513 byte) → `c2s/43 "M26"` → `s2c/43` = `"M26" 03` (không quái, không ai khác). [Đo DT4]
- Ra: **Lính Gác Doanh** (npc 164) "Rời doanh trại?" [Rời doanh trại, Đóng]; dòng 0 → `s2c/13 ("M1", 0, 0, 0xff)`, về Thanh Khê khu 0 cạnh Vệ Binh. [Đo DT4]
- Bấm **Đóng** trong mọi hộp thoại ở đây cũng gửi `c2s/57` với số dòng của nút Đóng; server trả `s2c/1111` rỗng. [Đo DT4]
- Ô khu ở góc phải hiện **tên sứ quân** ("Chiến") thay cho "Khu N". Chạm vào thì hiện "Không thể đổi khu ở nơi này". Mỗi sứ quân có một trại riêng, ở `s2c/11` khu 0. [Đo DT4]
- Người chưa có sứ quân vào thì sao: chưa đo (bản làm lại: Notice "Bạn chưa ở sứ quân nào" [project đặt]).

## Map M26

- `s2c/11`: `M26` "Doanh Trại", khu 0, chỗ đứng (384, 512), chỉ số map 25, 22 × 64 ô (1408 byte ô). Bản gốc lưu ở `captures/arena-2026-12-04/M26.bin`; server bản làm lại dùng bản chuyển `game-server/data/maps/M26.bin`. [Đo DT4]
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
- Đo thật một lượt Tiễu phỉ (DP1, 07/12, tiheo1): [23-danh-phi](23-danh-phi.md).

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

**`s2c/1265 1a`, Binh pháp:** `u8 1a; 5 byte 0; u8 n (7); n × {u8 mã; u8 cấp; u8 cấp tối đa; u8 cấp sứ quân cần; i64 giá lên cấp kế (Xu quân lương); u8 đang có tác dụng}`, rồi mô tả và chữ từng cấp. Byte cuối (`sqah.f`) là "đang có tác dụng" do server gửi: 1 ở hai mục đã có cấp, 0 ở mục chưa học; đã học mà 0 là tạm ngưng vì sứ quân thiếu lương (REA 07/12, mục dưới). Nâng cấp trả bằng **Quân lương**, quỹ chung của sứ quân. [Đo DT4]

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

- **Mã món là mã vật phẩm thật** (sửa 07/12): client gốc tra tên bằng `com.mh.sqfs.L.get(b)` (`sqh.a` 0x3579c94), cùng bảng của mọi bản ghi món; Băng Tâm là 21, Bình Huyết Linh (Rỗng) là 16 (487, 415 trước đây ghi nhầm là số ô cửa hàng). Server bản làm lại giữ mã 3, 4 (Trứng Gà, Trứng Linh Điểu) là 10003, 10004 vì trùng bộ mẫu. [Đo code]
- Trường `f` (`sqab.f`) là cấp sứ quân cần, `g` là "đã mở" do server gửi: client không tự so cấp. [Đo code]
- Dưới bảng ghi "Cần ở sứ quân từ 3 ngày trở lên." (luật mua). [Đo DT4, ảnh `dt-17`, `dt-18`]
- **Quân công** là điểm riêng của từng người, còn **Quân lương** là quỹ chung. Có được quân công từ đâu: Hiệu triệu và Hậu cần nói là thưởng Phỉ tướng và cuối Tiễu phỉ. [Suy luận từ chữ]

## Bảng Hậu cần (REA 07/12)

Nguồn: jadx `captures/apk-1.2.0-vc10`, trace JNI và giả lập (script `captures/evidence-clan-rea/camp/`). Màn hình 1068 × 500,
y từ trên xuống; bảng màu `sqcj`: a 0b1b59, b 26324f, c 5f6b85, d d06a10, e cc2f27, f 1f8a3a; chữ `sqez.r` chelthm16,
`sqez.I` regular16, `sqez.y` regular14. Số trong code: `games/Assets/Games/Runtime/UI/Specs/HudLogisticsSpec.cs`.

- **Khung `sqcl`**: `sqbb` 520 × 462 tại (274, 16) (nội dung 480 × 386, gốc (294, 60)), tiêu đề "Hậu cần". Hàng tab `sqfn`
  ["Binh pháp", "Quân nhu"] ô cao 32, padRight 2, `btn-tab` / `btn-tab-active`, chữ chelthmbd16 trắng; hàng cao 36.
- **Mở** (`s2c/1265 0x68`, byte `p`): `p = 1` mở thẻ Quân nhu, khác 1 là Binh pháp. `sqcl.a(Stage, tab)`: "Đang tải..." ở cả
  hai thẻ → gửi `00` → hiện bảng → gửi `1a` (Binh pháp) hay `1c` (Quân nhu). Đổi thẻ gửi lại lệnh của thẻ. Lỗi tải: chữ của
  server, rỗng thì "Chưa tải được dữ liệu.".
- **Thẻ Binh pháp `sqcp`**: icon `sqh.bD` 24 padRight 8 + "Quân lương: N Xu" (regular16, a) trong `sqcx` 440 × 26, bảng rộng
  472 padTop 2; dòng 472 × 18 "Sứ quân đang thiếu lương: binh pháp tạm ngưng tác dụng" (regular14, e) khi `sqad.s > 0`;
  danh sách `sqcb` 480 × 298, hàng cao 58, padLeft/Right 16, padBottom 6, danh sách padTop/Bottom 6. Nền hàng `ui/row_card`
  9-patch 14, pad (4, 10, 4, 10). Icon `sqh.b(sqh.bI, mã)` 40 × 40 padRight 10 (bản làm lại: `ui/sq_tech_<mã>`). Ô chữ rộng
  378 (có nút: 258), cao 50: "Tên  Cấp b / c" (chelthm16, a), dòng 2 `sqac.d` (regular14, c) hay "Tạm ngưng: sứ quân thiếu
  lương" (e). Nút "Nghiên cứu" 116 × 34 `blue-bd-2-16`, chỉ khi chức ≥ 3 (Quân sư, Chủ soái), khoá khi `!(lv ≥ d && b < c)`.
  Hỏi "Nghiên cứu X cấp N?\nTiêu M Xu quân lương (đang có L)." → `1b <mã>`. Chạm hàng mở `sqco`.
- **Luật `sqac`**: `a(ah, lv)` chưa mở = `b == 0 && lv < d`; `b(ah, lv)` icon mờ = `!f || a(ah, lv)`; `c(ah, lv)` được nghiên
  cứu = `lv ≥ d && b < c`; `b(ah)` tạm ngưng = `b > 0 && !f`; `d(ah, lv)`: `lv < d` → "Mở ở sứ quân cấp d", `b ≥ c` → "Đã đạt
  cấp tối đa", còn lại "Lên cấp b+1: e Xu quân lương". Giả lập 7 hàng thật khớp ảnh `dt-15`, `dt-16`.
- **Hộp chi tiết `sqco`**: tiêu đề = tên binh pháp; ScrollPane 400 × min(300, chữ + 48), nền `panel_list` 14; ô chữ rộng
  352, pad 10: "Cấp hiện tại: b / c" (chelthm16, a); mô tả (regular16, b) hay "Chưa có mô tả." (c); mỗi cấp "Cấp k: hiệu ứng"
  thêm " (đang có)" ở cấp b (regular16, k ≤ b màu f, còn lại c); dòng cuối "Có tác dụng khi sứ quân không thiếu lương duy
  trì." (regular14, c). Không có nút ngoài nút đóng. Khung 440 × (cao + 84).
- **Thẻ Quân nhu `sqcf`**: icon `sqh.bE` 24 + "Quân công: N" ("Quân công: ..." khi chưa tải) trong `sqcx` 440 × 30; danh sách
  480 × 286 padTop 2, hàng cao 62; rỗng: "Quân nhu chưa có mục nào."; chân luôn hiện "Cần ở sứ quân từ 3 ngày trở lên."
  (regular14, c) ô 480 × 20 padTop 4. Hàng: ô vật phẩm 48 × 48 padRight 10 (mờ ×0,45 khi `!g`), chữ rộng 270 cao 54: tên
  (chelthm16, a), "c quân công, tuần này d / e" (regular14, b), trạng thái (regular14, e). Trạng thái `sqac.a(sqab, J)` theo thứ
  tự: `!g` → "Cần sứ quân cấp f để mở mục này"; `d ≥ e` → "Đã đủ giới hạn tuần"; `J < c` → "Không đủ quân công, cần c"; còn
  lại không có. Nút "Mua" 96 × 34 `btn-yellow-bd-16`, khoá khi có trạng thái; hỏi "Mua 1 X với c quân công?\nMón mua về khoá
  giao dịch." → `1d <mục> 01`. Chạm hàng mở bảng chi tiết món (`com.g.e.sqcm`). Client **không** kiểm 3 ngày.
- Không có chữ "Bạn không có quyền…" trong `sqcp`, `sqcf`, `sqco`: quyền chỉ ẩn / hiện nút, lỗi khác là chữ của server.

Vị trí đo thêm trên ảnh (không có trong REA): thẻ đầu của danh sách ở y 146 (Binh pháp) / 133 (Quân nhu) của khung, tức nền
danh sách lùi thêm 14 phía trên; tab ở x 143, bước 118, y 45 [Đo ảnh `dt-15`, `dt-17`].

## Hộp khu

`com.g.v.sqfu.f()` 0x3b59750 (chạm hộp khu trên HUD): đang Công thành thì báo riêng; bản đồ có trong `sqm.p` (gói Config
lệnh 100: `[25, 26, 27]` = M26, M27, M28) thì toast "Không thể đổi khu ở nơi này" (`sqai.d`); còn lại mở danh sách khu. Chữ
trong hộp (`sqai.a(sqm, map, zone, name)` 0x233ddd4): map không thuộc `p` → "Khu vực N"; map 25 (M26) → tên sứ quân của
mình (`sqfu.h()`), rỗng thì "Doanh trại"; map khác thuộc `p` → "Ải". Ảnh `dt-15` thấy "Chiến" ở hộp khu M26. [Đo code, giả lập
`zone.py`, `zone2.py`]

## Bản làm lại (07/12, chưa thử trên máy)

Server: [clan.md#doanh-trại](../../../game-server/docs/rules/clan.md#doanh-trại) (luật, số [project đặt]), giao thức 10.
Client Unity: `Core/Clan/ClanCamp.cs` (luật `sqac`, `sqai`), `Runtime/UI/Screens/World/Hud/Windows/LogisticsWindow.cs`,
`HudLogisticsSpec`, hộp khu ở `HudCluster` / `WorldScreen.Clan.cs`, mock `hud-clan-logistics*`, `hud-clan-supplies*`,
`hud-clan-tactic-detail`, `hud-clan-research-confirm`, `hud-clan-buy-confirm`, `hud-clan-camp-zone`.

## Còn mở

- Đánh phỉ: gói khởi binh (Quân Sư), vào ải (Tiên Phong), quái, thưởng, số lượt mỗi tuần, bậc chức (Thống lĩnh, Chủ soái, …). Cần người có chức, hoặc hỏi người dùng trước khi bấm.
- Nâng cấp Binh pháp, mua Quân nhu: gói gửi đi và lời từ chối (mania4 không đủ quân lương; có thể bị luật 3 ngày).
- Cách góp Quân lương, cách tăng cấp sứ quân, từng trường còn lại của `s2c/1265 00`.
- Người không có sứ quân bấm "Vào doanh trại".
- REA Hậu cần còn mở: y từng dòng chữ trong ô `sqcx` (giả lập phần vẽ NPE; chữ căn giữa dọc hệ số 0,5), bề rộng tối thiểu ảnh
  `btn-tab`, vị trí chữ "danh sách rỗng", ảnh phụ `com.mh.r.sqh.h` vẽ khi ô vật phẩm có cờ thứ ba (ảnh `dt-17` thấy ổ khoá ở
  góc), `sqaa.b`, khi nào `sqfu.a(String)` rút gọn chữ hộp khu, chiều cao dòng regular16 khi xuống dòng ở rộng 352, ảnh nút
  khi khoá.
- Icon hàng Binh pháp "mờ" (`sqac.b(ah, lv)`) theo REA phải mờ cả mục chưa học, nhưng ảnh `dt-15` thấy icon Tiếp tế (chưa học)
  vẫn đủ màu: hiệu ứng mờ của `sqa` chưa REA, bản làm lại chưa làm mờ icon Binh pháp.
- Bản làm lại chưa có đánh phỉ (Quân Sư, Tiên Phong chỉ báo "chưa mở").
