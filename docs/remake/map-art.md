# Art bản đồ: style gốc và cách làm map mới

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Ghi 05/12 khi làm nháp M16 Thiên Môn và M17 Mẫu Sơn (hai map game gốc chưa mở, không có layout hay tileset).
Công cụ ở [design/map-art/](../../design/map-art/), kết quả ra `design/map-art/out/` (không commit).
Mọi số đo dưới đây đo trên ảnh trong `games/Assets/GameAssets/maps/`.

## Map gồm những gì

| Thành phần | Ở đâu | Ghi chú |
|---|---|---|
| Layout | `game-server/data/maps/M*.bin` | `CLMP`, u8 phiên bản 1, u16 BE: tileset, nền xa, nền gần, số hàng, số cột; rồi 3 lớp hàng×cột byte: mã ô, loại ô, làn quái. Server TILE = 32 |
| Mã ô | lớp 1 | `n` = ô thứ `n−1` của tileset, đếm theo hàng; số ô mỗi hàng = `width / 96` (`TileLayer.cs`). Thêm hàng vào cuối tileset không đổi mã ô cũ |
| Loại ô | lớp 2 | tileset 4 / M1: 27 = mặt đứng được, 11 = trống; tileset 3: cờ bit, 31 = mặt nền, 72 = trống |
| Tileset | `maps/<1–17>.png` | ô 96 px, vẽ ở tỉ lệ 0.5, lọc Nearest ([texture-filter.md](../app/texture-filter.md)) |
| Nền xa, nền gần | `maps/100xx.png` | ảnh vẽ mềm; nền gần thường trong suốt phía trên |
| Trang trí | `maps/10052–10054, 10056` | `mapdeco_25…28`, lọc Linear |
| Client | `games/Assets/Games/Content/MapArt.asset` | danh sách `id` → texture; thêm ảnh mới phải thêm `.meta` (guid mới) và một dòng ở đây |

Map nào dùng tileset nào:

| Tileset | Nền xa / gần | Map |
|---|---|---|
| 1 | 10019 / 10020 | M1 |
| 2 | 10000 / 10002 | M10 |
| 3 | 10042 / 10041 | M9, M12 |
| 4 | 10040 / 10039 | M8, M13 (M3 dùng nền 10021 / 10022) |
| 5 | 10045 | M15, M18–M24 |
| 6 | 10027 / 10026 | M6, M11 (M5 dùng tileset 9) |
| 7 | 10004 / 10003, 10038 / 10037 | M14, M7 |
| 9 | 10044 / 10043 | M4, M25 |
| 13 | 10016 / 10017 | M2 |
| 17 | 10019 / 10055 | M29 |
| 14, 15, 16 | 10031, 10032, 10047, 10049, 10051 chưa map nào dùng | — |

## Style gốc

### Game gốc tự dùng lại art

- 14, 15, 16 cùng nét vẽ, chỉ khác màu. So từng pixel: 15 là 14 với đất nâu (hue 30) thành xám xanh (hue 210), cỏ giữ nguyên, độ sáng gần như không đổi (lệch trung bình 0.02, độ lệch chuẩn 0.07). Tức là đổi Hue/Saturation theo vùng.
- 13 là 1 có thêm nhà; 6 và 7 gần như một bộ; 4 dùng chung mảnh đền và nhà với 6 và 7; 9 lấy gạch của 2 và cây của 1.

Vậy **map mới của game gốc = art cũ đổi màu theo vùng + ghép mảnh**, không vẽ lại từ đầu.

### Màu

| Đo trên vùng nhà | Saturation (trung vị / p90) | Value (trung vị) |
|---|---|---|
| Đền tileset 2 | 0.65 / 0.87 | 0.52 |
| Nhà tileset 7 | 0.58 / 0.86 | 0.68 |
| Nhà tileset 1 | 0.54 / 0.78 | 0.58 |
| Tửu Quán tileset 13 | 0.69 / 0.96 | 0.67 |
| Đền tileset 4 | 0.57 / 0.83 | 0.56 |
| AI vẽ lại (Codex) | 0.76–0.77 / 0.89–0.92 | **0.88–0.96** |

- Màu gốc là tông trung bình: nhà sáng vừa, không trắng sáng, không neon. Bảng màu ấm, hơi xỉn: tường kem, be; mái xanh ngọc, hồng tím, đất nung, vàng đất, rơm; gỗ nâu cam; điểm đỏ ở đèn lồng và cửa.
- Ảnh AI sáng quá (value gần 1) và rực quá. Đây là lý do chính khiến nó "trông AI".

### Nét

- **Nét là nét màu, không đen**: 5% pixel tối nhất có value 0.21–0.32, saturation 0.63–0.84, và hue đi theo vật (mái xanh có nét xanh đậm, gỗ có nét nâu đậm). Bản AI dùng một màu nâu đỏ cho mọi thứ.
- **Độ dày thay đổi**: mép ngoài khối có khoảng 30% chỗ chỉ 1 px, còn lại 3–5 px; nét bên trong phần lớn 1–2 px. Bản AI đều 3–4 px ở mọi chỗ.
- Có chỗ không có nét, chỉ chuyển màu.

### Khối và tô

- Kiến trúc kiểu hoạt hình: tường phình bầu, mái cong vểnh có đầu cuộn hoặc quả cầu, ngói vảy, cửa vòm tròn, cửa sổ lưới hình học, đèn lồng đỏ, biển chữ Việt (Đình, Tửu Quán). Ít chi tiết, mảng lớn dễ đọc.
- Art vẽ bằng Flash: vector sạch, không hạt. Tô 2–3 tông mỗi chất liệu cộng một lớp chuyển mượt, ánh sáng từ trên, viền sáng mảnh ở mép trên ngói, dải tối ở chân tường. Rơm và gỗ có vân vẽ tay.
- Nhà cắt theo ô 96 px. Mái, tường, cột thường nằm ở ô riêng để ghép lại, và một nhà có thể trải 3–5 ô ngang, 1–3 ô dọc.

### Nền

Vẽ mềm, tương phản thấp, có sương: nền xa là trời, mây, đảo mờ; nền gần là núi hoặc đảo, đáy mờ dần. Không có nét viền.

## Cách làm map mới

### 1. Layout: ghép cột của map gốc

`python3 design/map-art/build_layouts.py` → `out/M16.bin`, `out/M17.bin`.

- M16 (30×172) = M13[:84] + M8[38:109] + M13[133:], tileset 18, nền 10057 / 10058.
- M17 (35×125) = M12[:21] + cầu + M9 (đệm 5 hàng trên) [24:109] + cầu + M12[73:], tileset 19, nền 10059 / 10060.
- Chỗ nối hợp lệ khi mọi cặp (mã ô, loại ô) hai bên đã từng đứng cạnh nhau trong map gốc (`adj2` / `compat2`). Không có chỗ nối nào thì dựng một cột cầu kiểu WFC từ các cặp ngang và dọc học được (`learn` / `bridge1`).
- Lớp làn quái lấy giá trị hay gặp nhất của mỗi ô. Chưa rà lại.

### 2. Art: đổi màu theo vùng (đã duyệt)

`python3 design/map-art/recolor_m16_m17.py` → `out/18.png`, `out/19.png`, `out/10057–10060.png`.

Luật (xem [recolor.py](../../design/map-art/recolor.py)) là `(vùng ô, hue từ, hue tới, điều kiện, phép)`:

- `vùng ô`: danh sách `(cột0, hàng0, cột1, hàng1)` theo ô 96 px, hoặc `None` cho cả ảnh. Bắt buộc dùng vùng vì nâu, be, nâu đỏ có ở khắp nơi.
- `('rot', dh, s×, v×, v+)`: xoay hue, giữ biến thiên màu. Dùng như gốc làm 14 → 15.
- `('tint', h, s×, s+, v×, v+)`: đặt hue cố định. Dùng cho vùng xám (đá, bậc) vì xám không có hue để xoay.
- Luật đầu tiên khớp được áp; mép dải hue chuyển mềm 10°, phần còn lại rơi xuống luật sau.
- Giữ độ sáng gần như cũ (v× 0.85–1.25) để giữ nét và bóng của họa sĩ.

| Map | Từ | Đổi |
|---|---|---|
| M16 Thiên Môn | tileset 4, nền 10040 / 10039 | đá xám → trắng ngà ánh tím; cỏ → xanh lục; mái đền ô liu → vàng; tường → trắng ngà; nhà gỗ, thang → gỗ đỏ; cây đào → hoa trắng hồng; trời vàng → hồng bình minh |
| M17 Mẫu Sơn | tileset 3, nền 10042 / 10041 | đất nâu → đá xám xanh (như 14 → 15); lều → chàm viền đỏ, giữ hạt vàng; lá cam → hồng; trời xanh ngọc → xám sương; vách → xám |

### 3. Vẽ nhà: ghép từ nhà gốc đã ráp sẵn

`python3 design/map-art/houses_m16.py`, `python3 design/map-art/houses_m17.py` (sau bước 1 và 2). Bộ công cụ:
[kitbash.py](../../design/map-art/kitbash.py). Skill: `.claude/skills/map-art/SKILL.md`.

Nguyên tắc: **không vẽ mới, không để AI vẽ lại.** Mỗi nhà ghép từ mảnh của nhà gốc, giữ nguyên từng nét và từng
chi tiết (cửa chạm, cửa lưới, đèn lồng, ngói, rơm), chỉ đổi màu theo bảng của map.

- **Mỗi nhà là tổ hợp mới** từ 2–3 nhà gốc khác nhau (mái nhà này + thân nhà kia + cột, đèn, tượng, biển).
  Không dùng nguyên một nhà gốc đổi màu: người chơi map gốc nhận ra ngay (người dùng hỏi "lấy assets ở các map
  khác à?" khi bản đầu M16 chỉ đổi màu Đình, nhà tròn, lầu, cổng vòm).
- Mảnh lấy từ tileset nào cũng được, game gốc cũng dùng chung (6 ≈ 7, 13 = 1 + nhà, 15 = 14 đổi màu).
- Không khoét mất chi tiết: bản đầu khoét trống ba gian của đền làm cổng, mất cửa chạm và cửa lưới nên thưa chi
  tiết hơn nhà gốc, người dùng chê. Cắt chỉ ở ranh mái/thân, mép cắt luôn vẽ viền màu (`outline`).
- Làm từng map một, xem trong game rồi mới sang map sau.

1. Lấy nhà đã ráp trong map gốc bằng `grab(map, hàng0, hàng1, cột0, cột1)`: đúng cách họa sĩ ghép ô, không phải
   đoán ô nào nằm cạnh ô nào. Danh sách nhà gốc và chỗ của chúng:

   | Nhà | Lấy ở | Tileset |
   |---|---|---|
   | Đền mái vàng có tượng, hoa, đèn đá | M10 hàng 5–7, cột 66–73 | 2 |
   | Lầu cổng vòm trên cầu đá, lan can | M10 hàng 16–19, cột 119–127 | 2 |
   | Chùa hai tầng mái xanh, đèn lồng | M6 hàng 8–12, cột 41–44 (cùng kiểu ở M3, tileset 4) | 6 |
   | Đình có biển, cửa lưới | M1 hàng 5–7, cột 8–12 | 1 |
   | Nhà tròn có đèn lồng, cửa chạm | M14 hàng 9–11, cột 33–37 | 7 |
   | Cổng vòm mái ngói | M14 hàng 7–9, cột 66–69 | 7 |
   | Tửu Quán | M2 hàng 21–23, cột 59–62 | 13 |
   | Nhà đất mái rơm | M2 hàng 23–25, cột 43–48 | 13 |
   | Nhà gỗ mái rơm | M13 hàng 10–12, cột 66–69 | 4 |
   | Nhà tre hai tầng | M4 hàng 15–18, cột 74–78 | 9 |
   | Nhà mái rơm chữ A | M4 hàng 2–5, cột 54–58 | 9 |
   | Quầy mái rơm, lều | M9 hàng 22–24, cột 144–148; M9 hàng 15–17, cột 115–121 | 3 |

2. Tách mái khỏi thân bằng `cut_at(ảnh, ranh)`: `ranh[x]` là y của đường cắt ở cột x, dựng bằng
   `line(rộng, [(x, y), ...])` hoặc `[y] * rộng`. Đo trên ảnh grab phóng to có thước, cắt sát dưới mép mái để
   giữ nét viền của mái. Tách tự động theo màu (`split`) răng cưa, chỉ dùng để dò.
   Đường cắt đã đo (pixel trong ảnh grab):

   | Nhà | Ranh | Ghi chú |
   |---|---|---|
   | Đình M1 | `(0,160) (14,160) (50,154) (430,154) (466,160) (480,160)` | trên là mái hai tầng |
   | Nhà tròn M14 | y 108 | dưới là thân: hàng đầu kèo, đèn lồng, cửa chạm |
   | Chùa M6 | y 316 | dưới là tầng dưới: cửa đỏ, đèn lồng, hoa văn; bỏ cỏ x < 38, x ≥ 348 |
   | Lầu cổng vòm M10 | y 188 ở cột pixel 290–580 | trên là mái hai tầng, dưới là vòm + cầu |
   | Cổng vòm M14 | y 160 | trên là hai tầng mái, dưới là vòm có hai mái nhỏ |
   | Đền M10 | xoá x 86–394, y 133–258 | còn mái, cột đỏ, mép tường, bệ đá; dải cột kéo giãn dọc bằng `resize` (cột hơi nghiêng, lặp đoạn sẽ gãy khúc) |

3. Ghép trên `Canvas(w, h)` (đơn vị ô); thân đặt trước, mái đặt sau đè lên 10–15 pixel đầu thân để che mép cắt.
   Mảnh lẻ cắt bằng `crop(tileset, khung pixel)`: cột đèn đá tileset 2
   `(480, 672, 576, 1056)`, cột tre đèn lồng tileset 2 `(960, 864, 1056, 1056)`. `flip()` để có cặp đối xứng.
4. Biển chữ: `sign(chữ, rộng)` lấy viền biển Tửu Quán kéo dài, chữ `barmene_bold` kem viền đỏ sẫm.
5. Đổi màu từng mảnh trước khi ghép (`rc(ảnh, luật, khung)`); khi cùng một màu có ở hai chất liệu (mái ngói và
   tường cùng tông cam), giới hạn luật bằng khung pixel. Tường vốn sáng thì chỉ bớt vàng, giữ độ sáng
   (`IVORY_SOFT`); đẩy sáng lên gần trắng là ra ngay vẻ AI.
6. `append_cells` thêm ô vào cuối tileset (ô trùng dùng chung mã, ô trống là mã 0; mã ô tối đa 255,
   ảnh tối đa 4096 px). `clear_box` xoá trọn cây và nhà cũ chạm vào khung, `place` đặt nhà với hàng đáy ngay trên
   mặt đất và loại ô trống (11 cho tileset 18, 72 cho tileset 19).

Nhà đã làm:

| Map | Nhà | Ghép từ | Đặt ở (hàng đáy, cột trái) |
|---|---|---|---|
| M16 | (bản ghép này đã thay bằng bản vẽ Codex, xem mục 4; code cũ còn ở `houses_m16.py`) | | |
| M17 (chưa làm lại, còn nguyên nhà gốc đổi màu) | Nhà gỗ mái rơm, 4×3 | tileset 4, gỗ sẫm, rơm xỉn | (12, 36), (18, 40) |
| M17 | Nhà tre hai tầng, 5×4 | tileset 9, tre xanh ngọc thành tre già | (9, 22) |
| M17 | Nhà chữ A, 5×4 | tileset 9 | (9, 44) |
| M17 | Nhà trình tường mái rơm, 6×3 | tileset 13 | (27, 87) |

Tileset 19 thành 768×2016 (mã tới 168).

Lần thử Codex đầu (vẽ từ đầu theo một tấm ghép nhiều nhà, dặn "ít chi tiết") ra kiểu icon vector: một màu viền,
mảng phẳng, sáng. Cách làm Codex dùng được ở mục 4.

### 4. Vẽ mới bằng Codex (M16, 05/12 tối)

Người dùng không muốn map mới lấy art của map cũ, muốn art mới theo tên map, không nhìn ra AI và không cứng nhắc.
Art gốc vẽ bằng Flash: **vector sạch**, nét viền đậm liền và sắc, tô mảng phẳng với một lớp chuyển màu mượt và vài mảng
sáng/tối cắt gọn, **không có hạt, không có nét cọ**. Bản Codex đầu (dặn "painterly, có hạt, hơi xỉn") ra nét nhoè, mặt lấm
tấm hạt như giấy màu nước: người dùng nói "nét vẫn có hướng của AI", "thang AI quá" (thang sơn đỏ bóng như nhựa).

1. **Sửa ảnh, không vẽ từ đầu.** `codex exec --skip-git-repo-check -s workspace-write -C <thư mục> -i in.png - < prompt.txt`.
   `in.png` = đúng **một** vật gốc sạch (nhà, cây, nền) phóng 2× trên nền magenta `#FF00FF`, chừa chỗ trống nếu vật mới
   to hơn. Vẽ từ đầu theo tấm ghép thì ra icon vector.
2. **Prompt** = `ai/m16/prompts/common.txt` (nền: `bgcommon.txt`) + một đoạn mô tả vật mới (dáng khác vật vào, theo tên map,
   biển trống). Phần chung nói rõ: art Flash vector; nét sạch sắc, màu đậm theo chất liệu, ngoài dày trong mỏng; tô mượt
   như ảnh vào; **tuyệt đối không hạt, nhiễu, nét cọ, màu nước, vết bẩn, nứt**; độ chi tiết như ảnh vào; màu tươi như ảnh
   vào, không nhạt trắng, không neon. Không dặn "painterly", "grain", "muted".
3. **Hậu kỳ** (`postfix.py`): tách magenta → cắt sát → thu về cỡ game → `tone`: MỘT đường cong cho cả ảnh (nhân độ bão hòa,
   gamma độ sáng) kéo về gần ảnh gốc mẫu, mức 0.7 → khử viền hồng → khung bội số 96, đáy sát đáy khung.
   **Không dùng `match` và `colour_lines`** cho bản vector: hai bước đó ánh xạ từng pixel theo thứ hạng nên mảng phẳng vỡ
   thành hạt (chính là cái "nét AI" lần đầu). Vật màu khác hẳn mẫu (đào tiên hồng so với cây xanh) thì bỏ `tone`.
   **Nhà** thêm `prompts/house_rules.txt` sau phần chung. Lần vector đầu người dùng vẫn thấy nhà "AI, nét cứng, đậm":
   đo thì nét nhà Codex tối tới V 0.13–0.19 (gốc thấp nhất 0.31–0.37), phần tối chiếm 21–33% diện tích (gốc 14%),
   dáng thẳng thước, đối xứng gương. `house_rules.txt` dặn: nét là màu sẫm ấm của chính vật, không tối hơn ~35%, không đen;
   mảnh 2–3 px như gốc, tách mảng bằng màu chứ không bằng nét; vẽ tay bằng chuột: nét hơi lượn, tường phình, cột hơi nghiêng
   cong, mái võng, ngói không đều, trái phải không giống hệt; dáng lùn mập như gốc; màu đất ấm, không đỏ/vàng thuần, không bóng.
   Hậu kỳ nhà thêm `soft_lines` (`postfix.py`): pixel tối hơn V 0.45 nâng tuyến tính về [0.30, 0.45], pixel tối mà xám ngả
   nâu ấm; chỉ theo màu từng pixel nên không ra hạt.
4. **Biển chữ** (`scripts/signs.py`): loang từ giữa biển trống lấy khung, viết tên bằng font game (`barmene_bold`); biển tối
   chữ kem viền nâu, biển sáng (Lầu Nguyệt) chữ đỏ sẫm. Dặn Codex vẽ biển đủ rộng cho một dòng chữ.
5. **Ô đất** (`scripts/terrain.py`): Codex vẽ lại cả dải ô 1–21 của tileset 4 một lần (7×3 ô, 2×), giữ nguyên mọi đường
   viền, dốc, lớp cỏ, chỉ đổi chất liệu: cỏ, đá sa thạch be nâu (cùng độ sáng với đá xám gốc), **thang tre** buộc thừng.
   Lấy alpha của ô gốc; mép ô: học bảng màu gốc→mới, tô lại dải 12 px sát mép mỗi ô theo bảng (mọi cặp ô vốn khớp vẫn khớp);
   ô 22 tô theo cùng bảng. Cuối cùng kéo cỏ xanh ngọc của Codex về xanh cốm hơi vàng như cỏ gốc (hue −38°, bão hòa ×0.88).
6. **Nền**: sửa từng lớp nền gốc (nền gốc vốn mềm kiểu phun, giữ được). Nền lặp ngang: kéo rộng 160 px rồi trộn đầu vào cuối.
7. **Bố cục** (`layout_m16.py`), theo nhịp của M8/M13 (người dùng: "M13 nó dài và có nhiều lên xuống"):
   - Mặt đất nhiều gò cao thấp hàng 23–26, dốc mỗi cột một hàng; nhà đặt trên đoạn phẳng cố định.
   - Đảo sinh theo seed: dài 3–9 ô, khoảng 40% có 1–2 bậc dốc lên/xuống 2 hàng giữa trời, ghép đúng như M13
     (lên: 7/8/18 + 17; xuống: 10/9/21 + 22). Chừa 2 hàng trống trên và dưới mỗi đảo; đảo thấp được nằm sát trên đất (như M13).
   - Đảo mới chỉ nhận khi **nhảy tới được** từ chỗ đã tới (lên ≤ 3 hàng); thỉnh thoảng (25%) nhận đảo nối bằng thang 4–8 hàng.
     Thang không đi qua chỗ nhà. Seed chọn: ít thang, nhiều bậc dốc, không hai thang sát nhau.
   - `check_reach.py` kiểm mọi mặt đứng đều tới được (nhảy cao 105 px ≈ 3 hàng theo `PhysicsSpec`, nhảy qua khe, rơi, thang).
     Luật này cho M1, M3, M4, M8, M10, M13, M14 gốc tới được 100%. Bản trước của M16 có 3 đảo nhỏ trên cao không lên được.
8. **Trang trí** (`m16_ai.py`): cây (tròn, mai trắng, tùng, đào), bụi, cỏ hoa rải theo seed lên các đoạn mặt cỏ phẳng,
   có bản lật cho cây tròn, cỏ, đèn; không che đầu thang. Mã ô giữ ≤ 251 (map gốc dùng tới 140).
   Cột nào có chân vật (pixel đặc ở đáy ảnh) chỉ được đứng trên ô cỏ giữa (mã 2): ô đầu đảo 1/3 bo tròn xuống nên chân
   phẳng đặt lên đó hở trời ở góc, người dùng thấy "cỏ bay". Cụm cỏ hoa vẽ thành một khóm liền, hai đầu thuôn (bản đầu chép
   dải hoa gốc: mép cắt thẳng đứng, có bông hoa lẻ không chạm đất). Hoa tím gần màu nền magenta: `key(..., edges_only=True)`
   và `defringe(..., purple=True)` để không bạc màu phần trong.
   Đầu thang (ô 4) vẽ thang đè lên mặt cỏ, thang thò xuống dưới đảo: y như M8/M13 gốc (ô 4 nằm giữa hàng cỏ, ô 5 bên dưới).

| Ô / vật M16 | Vẽ từ (ảnh vào) | Cỡ ô | Đặt ở (hàng đáy, cột trái) |
|---|---|---|---|
| Ô đất (cỏ xanh cốm, đá sa thạch, thang tre) | ô 1–21 tileset 4 | mã 1–28 | cả map |
| Nền xa: trời bình minh hồng vàng, biển mây | 10040 | 960×600 | 10057 |
| Nền gần: núi đá trắng nổi trên mây, tùng, thác | 10039 | 960×984 | 10058 |
| Cổng THIÊN MÔN tam quan | cổng vòm M14 | 8×5 | (5, 129) trên đỉnh mây |
| Chính điện | Đình M1 | 6×4 | (25, 5) |
| Tàng Kinh Các ba tầng | chùa M6 | 5×6 | (25, 39) |
| Lầu Nguyệt trên cầu đá | lầu M10 | 9×5 | (24, 63) |
| Cổng Vân (lầu cổng hai tầng) | đền M10 | 6×5 | (24, 109) |
| Cột đèn đá (và bản lật) | cột đèn tileset 2 | 1×4 | hai bên Chính điện, Lầu Nguyệt, Thiên Môn |
| Cây tròn (và bản lật), mai trắng, tùng, đào tiên | cây M13 | 3×3, 3×4, 4×4, 4×5 | rải theo seed |
| Bụi lá, cụm cỏ hoa (và bản lật) | hàng hoa tileset 4 | 4×1 | rải theo seed |

Bố cục 30×150 ô (bằng M8/M13), seed 9: 40 đảo, 9 bậc dốc giữa trời, 11 thang (dài nhất 8 hàng), 32 cây/bụi rải, 440 mặt
đứng đều tới được. Tileset 18 = 672×3360, mã ô tới 241. Đã xem trong Unity mirror ở 6 chỗ (Chính điện, đảo bậc dốc,
Tàng Kinh Các, Lầu Nguyệt, Cổng Vân, đỉnh Thiên Môn). Người dùng chốt M16 ngày 05/12.
Còn sót: lớp nền gần 10058 của M16 vẫn giữ mấy đảo mây nổi trên phần magenta của ảnh gốc 10039 (Codex chép lại); M17 xoá
phần đó khỏi ảnh vào trước khi gửi Codex.

Code chung (05/12): `layout_ai.py` (Spec: mặt đất, nhà, đỉnh, seed; sinh đảo, thang, kiểm tra), `map_ai.py` (Art: vật,
cây rải, vật cố định; dựng tileset, đặt nhà, rải cây, lưu .bin, ảnh toàn map). Mỗi map chỉ còn cấu hình:
`layout_m16.py` + `m16_ai.py`, `layout_m17.py` + `m17_ai.py`. Tách ra xong dựng lại M16 ra y hệt từng byte.

#### M30 Tuyết Lĩnh (08/12)

Map tuyết cấp 190 sau chuỗi Thiên Ấn, cùng cách M17 bản 2 (Codex sửa ảnh, dáng ô bộ 3). Tileset 20, nền 10061 / 10062,
`layout_m30.py` + `m30_ai.py`; cách làm, chỗ đặt nhà và cổng ở [design/map-art/ai/m30/README.md](../../design/map-art/ai/m30/README.md).
Chủ game duyệt 08/12. Biển nhỏ (Trạm Biên, Hàn Sơn Tự) phải vẽ chữ ở 4× rồi thu: ở cỡ thật dấu chỉ cao 1–2 px, viền 1 px che
mất. Soát "nhìn AI" 08/12: ô đá thân đất còn mảnh vỡ ở chỗ nối, cây trơ cành treo băng viền răng cưa: chưa sửa.

#### M17 Mẫu Sơn (05/12, cùng cách và kiểu nét)

Núi mẹ lạnh, sương, đào hồng, người Dao. Thư mục làm việc như M16; prompt nhà = common + `house_rules.txt` + mô tả.

| Ô / vật M17 | Vẽ từ (ảnh vào) | Cỡ ô | Đặt ở (hàng đáy, cột trái) |
|---|---|---|---|
| Ô đất: cỏ xanh núi, đá granite xám xanh có rêu, thang dây chão + bậc gỗ | ô 1–21 tileset 4 | mã 1–28 | cả map |
| Nền xa: trời sáng xanh nhạt sang tím hồng, biển mây, dãy núi xa | 10040 | 960×600 | 10059 |
| Nền gần: đồi núi xanh xám, rừng sa mu, đào hồng, sương | 10039 (đã xoá đảo mây trên phần magenta) | 960×984 | 10060 |
| Nhà gỗ mái ván, hiên có thúng chè | nhà gỗ M13 | 4×4 | (25, 3) |
| ĐỀN MẪU: tường đá tròn, mái ngói rêu, lư hương | Đình M1 | 6×4 | (23, 29) |
| QUÁN TRÀ nhà sàn hai tầng | nhà tre M4 | 6×5 | (20, 61) |
| Nhà trình tường người Dao, ngói âm dương, ngô, ớt, củi | nhà trình tường M2 | 7×4 | (24, 87) |
| Cửa ải MẪU SƠN (tường đá, vòm, chòi canh, cờ) | cổng vòm M14 | 8×5 | (4, 65) trên đỉnh |
| Cột đèn lồng gỗ (và bản lật) | cột đèn tileset 2 | 1×4 | cạnh nhà gỗ, Đền Mẫu, Quán Trà, cửa ải |
| Đào hồng, sa mu, sơn tra (và bản lật), phong đỏ | cây M13 | 4×4, 3×4, 4×4, 3×4 | rải theo seed |
| Dương xỉ hoa chuông (và bản lật), đá rêu | hàng hoa tileset 4 | 4×1, 3×1 | rải theo seed |

Khác M16 ở hậu kỳ: cỏ Codex xanh rừng tối (V 0.47, gốc 0.62) nên `terrain.py` nâng sáng dải hue xanh lá bằng gamma; lớp nền
gần: `key(edges_only=True)` (hoa đào hồng gần magenta), 160 px trên cùng pha dần sang màu đáy lớp xa (KHÔNG làm trong suốt:
lớp xa không phủ tới đó, trong suốt thì lộ dải đen của camera, đã thấy trong mirror).
Bố cục: thấp bên trái, cao nguyên giữa map hàng 21, đỉnh cửa ải giữa map hàng 5; seed 151 (40 đảo, 15 ô bậc dốc, 10 thang,
không hai thang nào cách dưới 5 cột), 34 cây/bụi rải, 499 mặt đứng đều tới được. Tileset 19 = 672×3168, mã ô tới 226.
Đã xem trong Unity mirror ở 6 chỗ (nhà gỗ, Đền Mẫu, Quán Trà, nhà trình tường, đỉnh, đảo bậc dốc).

### 5. Xem trong game (mirror, không chạy trong `games/`)

1. Chép `out/*.png` vào `<mirror>/Assets/GameAssets/maps/`. Ảnh mới cần `.meta` (chép `.meta` của một tileset, đổi guid) và dòng `- id: N / texture: {fileID: 2800000, guid: G, type: 3}` trong `MapArt.asset` của mirror.
2. Chạy:

   ```
   CLLT_MAPS_DIR=design/map-art/out CLLT_MOCK_OUT=<thư mục ảnh> CLLT_MOCK_SCREENS="world:M16+x=400+y=848,world:M17+x=2880+y=912" \
     Unity -batchmode -projectPath <mirror> -executeMethod Games.EditorTools.UiMock.Batch -logFile <log>
   ```

   `x`, `y` là toạ độ server: 32 mỗi ô (ô cột c, hàng r: x = c·32 + 16, y = r·32 + 16).
   `mock.sh` rsync `Assets/Games` với `--delete` sẽ xoá dòng thêm vào `MapArt.asset`, nên gọi Unity trực tiếp.

### Mở map thật

M16 đã mở (05/12, người dùng chốt map): `18.png`, `10057.png`, `10058.png` + `.meta` (guid như mirror) trong
`games/Assets/GameAssets/maps/`, ba dòng `MapArt.asset`; `game-server/data/maps/M16.bin`, `maps.toml` 16 = "M16",
`world.toml`: `[[map]]` 16 Thiên Môn 4800 × 960, dòng Bản đồ thế giới cấp 150 (bỏ `closed`), biển "Bản đồ" cổng 1616 (32, 816).
Chưa có quái, NPC, làn quái, cổng tới map khác (người dùng: "chưa cần, lưu data ảnh map trước").
Map mới làm lại thì chạy lại `m16_ai.py` rồi chép `out/18.png`, `out/M16.bin` vào hai chỗ trên.

M17 đã vẽ xong (05/12), chưa nối vào game: chờ người dùng xem; nối thì làm như M16 (tileset 19, nền 10059 / 10060,
guid trong mirror) và chọn cấp mở.

Sửa tay `game-server/data/maps/M17.bin` (05/12, sau khi nối): ô (hàng 24, cột 130) đổi loại 0x50 → 0x1a (ô mép trái, chặn khi
đi phải; [luật tường](../app/events/06-map-mobs.md)), mã ô vẽ giữ 11. Hai ô dốc (24, 129) và (23, 130) để lại kẽ chéo: người
rơi chéo từ bục hàng 15 (cột 124) sang phải lọt qua kẽ vào khối đất 0x50 (đi ngang xuyên được), rơi xuyên xuống đáy bản đồ
(hàng 27–29 trống) và nằm kẹt ở đáy. `MapFloorTests.Walking_every_floor_never_leaves_the_map` bắt được lỗi này ("M17:134").
Sinh lại M17 từ `m17_ai.py` thì phải đặt lại ô này. Đã thả thử ở mọi cột của mọi bản đồ, hai hướng: không còn chỗ rơi
xuống đáy; `check_reach.py M17` vẫn 0 mặt không tới được.

### NPC và chuỗi nhiệm vụ 63–80

05/12: 8 NPC đặt tay trên M16, M17 cho chuỗi nhiệm vụ Thiên Môn – Mẫu Sơn (danh sách nhiệm vụ, quái tỷ thí, boss:
[quests.md](../../game-server/docs/rules/quests.md#chuỗi-thiên-môn--mẫu-sơn-6380)). Chỗ (x, y) của `world.toml` là góc
trên-trái ô; chân (x + 16, y + 32) đứng trên mặt Ground, không trên làn quái (test Rust `npcs_of_the_new_maps_stand_on_ground`).
Vẽ lại lưới thì chạy test đó và dời NPC nếu hỏng. Hình trên map và chân dung là tấm NPC gốc mượn tạm (`REMAKE_NPCS` của
`src/cli/export-map-entities.ts`, rồi `npm run export:entities`): vẽ art riêng xong thì đổi số tấm ở đó.

| Mã | NPC | Map | Ô (cột, hàng mặt đất) | x, y | Chỗ | Tấm tạm |
|---|---|---|---|---|---|---|
| 171 | Bạch Vân Tiên Ông (giao 68–74) | M16 | 6, 26 | 192, 800 | trước Chính điện, cạnh biển "Bản đồ" (vào bằng Bản đồ thế giới rơi xuống đây) | 110020 (ông lão, như Hương Lão) |
| 172 | Thủ Môn Đại Tướng Mạc Uy | M16 | 127, 6 | 4064, 160 | đảo mây trên cùng, bên trái Cổng Thiên Môn, giữa hai làn Ngọc Sư | 110250 (tướng già giáp bạc) |
| 173 | Thiên Tướng Hàn Quang (tỷ thí) | M16 | 73, 25 | 2336, 768 | thao trường cạnh Lầu Nguyệt | 110260 (tướng giáp xanh) |
| 174 | Lính Thiên Môn (tỷ thí ×3) | M16 | 69, 25 | 2208, 768 | như trên | 110110 (lính) |
| 175 | Già Làng Nông Thạch (giao 75–80) | M17 | 5, 26 | 160, 800 | trước nhà gỗ, cạnh biển "Bản đồ" (chỗ vào bằng Bản đồ thế giới) | 110320 (ông lão, như Trưởng Làng) |
| 176 | Thợ Săn A Sương | M17 | 64, 19 | 2048, 576 | cao nguyên giữa map, giữa hai làn quái | 110310 (cô gái nón) |
| 177 | Phó Tướng Hắc Sơn (tỷ thí) | M17 | 145, 23 | 4640, 704 | trại tàn quân, góc dưới bên phải | 110170 (tướng râu) |
| 178 | Tàn Binh Vệ Xích (tỷ thí ×3) | M17 | 141, 23 | 4512, 704 | như trên | 110110 (lính) |

Boss Vệ Xích Hóa Ma (quái 310, spawn 696): ô (67, 4), x 2144, y 160, trên làn quái cột 60–68 dưới Cửa ải Mẫu Sơn (đỉnh giữa
map), như Vệ Xích đứng trên làn quái của M3. M16 vào bằng Bản đồ thế giới thì đáp trên đảo nhỏ hàng 7 (cột 2–6) rồi đi ra mép
là rơi xuống mặt đất hàng 26 chỗ Tiên Ông; M17 đáp thẳng xuống mặt đất hàng 26 cạnh Già Làng.

Cổng thật (bảng ở [quests.md](../../game-server/docs/rules/quests.md#chuỗi-thiên-môn--mẫu-sơn-6380)): biển 102503 ở mép
phải M3 (cột 149, hàng mặt đất 14, tường thành phía đông Vệ Xích); vòng xoáy 101016 ở M16 ô (3, 26) và 102517 ở M17 ô
(3, 26), giữa biển "Bản đồ" và NPC đầu; vòng xoáy 102616 ở M16 ô (134, 6) dưới vòm Cổng Thiên Môn (cột 129–136), Mạc Uy
cột 127. Vòng xoáy đứng như NPC (chân (x + 16, y + 32) trên Ground, ngoài làn quái), biển ở mép với y = hàng · 32 − 16
(test `new_portals_stand_on_ground`). Vẽ lại lưới thì chạy test đó và dời cổng nếu hỏng.

### Đất trải mảng lớn M30, M31

18/12 chủ game chê đất M30, M31 "gạch xấu quá": một ô 96 px lặp khắp mặt đất. Bản mới (astra 6.3 vẽ, chủ game chọn) trải hoa văn
trên mảng 12 × 3 ô, nên không còn thấy ô lặp.

- **Sheet**: `maps/20.png`, `maps/21.png` rộng 1920 px (20 ô mỗi hàng) × 4032. Ô 1–223 (M30), 1–220 (M31) giữ mã cũ; phần thêm
  bắt đầu ở 224 và 221: 17 mã đất × 36 ô.
- **Client** chọn ô theo chỗ trên bản đồ (`MapGround.Cell`, gọi trong `TileLayer`): `đầu + thứ tự mã × 36 + (hàng % 3) × 12 + cột % 12`.
  Mã 20, 21, 22 dùng như 19. Layout `.bin` và server không đổi. Ô mã đất cũ trên sheet vẫn có hình đất, nên bản game chưa biết luật này không bị lỗ.
- **Dựng lại**: `python3.13 design/map-art/ground/ground.py 30 <thư mục ra>` (hoặc 31), chép `sheet.png` vào `maps/20.png` (21). Sửa thứ tự
  mã, `PW`, `PH` trong script thì sửa cả `MapGround.cs`.
- **Nguồn vẽ** ở `design/map-art/ground/<map>/`: `edge.png` (dải mép: cỏ khô, rễ, tuyết, nhũ băng) và `wall.png` (vách đá). Script khâu hai tấm cho
  lặp liền (đường nối đi theo khe tối giữa các viên đá), nghiêng dải mép theo dốc, đổ bóng dưới mép, bo mép dưới.

Bài học: bản sóng mượt bị chê "trơn"; chỉ thay ảnh mà vẫn lặp ô 96 px thì tranh nào cũng thành vảy cá. Cách được chọn: cho Codex vẽ thẳng
lên ảnh chụp cảnh trong game, kèm ảnh đất map gốc làm chuẩn (`prompt_concept.txt`), chủ game chọn tranh, rồi mới tách thành dải mép
(`prompt_edge.txt`) và vách (`prompt_wall.txt`).

### M30 Tuyết Lĩnh, M31 Hỏa Diệm Sơn

M31 (cấp 210, tên tạm) đã nối vào game: tileset 21, nền 10063 / 10064 trong `MapArt.asset`, `game-server/data/maps/M31.bin`,
`[[map]] id = 31` trong `world.toml`. Vòng xoáy 102830 ở M30 ô (140, 25), giữa Đô Úy Bạch Phong (cột 138) và làn quái cột
141–149, cần cấp 210; về bằng 102731 ở M31 ô (3, 25) trước Tiền Đồn; biển "Bản đồ" 3131. Chưa có quái, NPC, nhiệm vụ.

Đất của cả hai map vẽ lại lần ba theo chất liệu (cách cắt ô ở `design/map-art/ai/m3x/README.md`): Codex vẽ cả mảng, rồi vẽ
thêm một tấm thân đất kín khung. Ô thân lặp (T) lấy ở vùng êm nhất của tấm, 3 ô biến thể ở vùng nhiều chi tiết nhất. Đất nhiều
chi tiết mà chỉ một ô T lặp thì lộ lưới: vệt dung nham chữ V, hòn đá xám cứ 96 px một hòn.

M30 sau đó chủ game chọn một ô (khối băng lớn, trong) cho cả thân đất (`BODY_ONLY=21`, thay sau bước giảm màu) và bảo nét tối
giữa các khối nhạt bớt (`SOFT_LINES=0.5`). Lấy thêm "các ô giống ô đó" trên tấm thân thì có cục tối lặp mỗi 96 px, đã bỏ.

### M33 Vạn Độc Trạch

M33 (cấp 230, tên tạm): đầm lầy độc + rừng tre, sau M31. Bố cục `design/map-art/layout_m33.py` (seed 463), dựng bằng
`design/map-art/m33_ai.py`; nhà, cây, nền Codex vẽ, cách làm ở `design/map-art/ai/m33/README.md`. Tileset 24, nền 10067 / 10068 trong
`MapArt.asset`, `game-server/data/maps/M33.bin`, `[[map]] id = 33` trong `world.toml`. Vòng xoáy 102931 ở M31 x 4448, mặt hàng 21, ngay sau
đảo nổi cột 135–137 (đặt dưới đảo thì đá treo đè lên cổng; hai NPC trại dời sang x 4512, 4560), cần cấp 230; về bằng 102833 ở M33 ô (3, 23) trước Nhà Sàn; biển "Bản đồ" 3333. Chưa có quái, NPC, nhiệm vụ, ô trên Bản đồ thế giới.

Đất: chủ game chọn bản phiến đá xanh xám kiểu tàn tích chìm, rêu rủ (trong 3 bản Codex vẽ lên ảnh cảnh). Vách vẽ lại lần hai: đá ướt tối, rêu dày, rễ, dây leo; đá nhỏ hơn (vách lặp theo dải 288 px, đá to quá thì phẳng và lộ hàng). Rồi chủ game chê "màu AI": `ground/33/tone.py` kéo đá về độ rực 0,12–0,17, sáng 0,36–0,58 như đá M8, M13 (đo trên ảnh), sắc 70°. `ground/33/` có `concept.png`,
`edge.png`, `wall.png`, `base.png` (tileset 768 px do `m33_ai.py` dựng; dựng lại map thì chép lại `out/24.png` vào đây rồi chạy
`ground.py 33`). Phần đất trải mảng bắt đầu ở ô 218 (`MapGround.First(24)`).

Bài học: Codex tô đá tối, rực (xanh ngọc rực 0,55, nửa ảnh tối dưới 0,25), chủ game nhìn ra ngay là AI; đo đá map gốc rồi kéo về trước khi đưa xem.
Bài học: seed đầu (311) bị `MapFloorTests.Walking_every_floor_never_leaves_the_map` bắt: người rơi chéo từ đảo cao xuyên ô dốc mép gò
(cột 15–17, 93–95) rồi lọt xuống đáy map. Chọn seed thì chạy cả test này, không chỉ `check_reach.py`.

### M34 Bích Hải Đảo

M34 (cấp 250, tên tạm): bờ biển, đảo đá, sau M33. Bố cục `design/map-art/layout_m34.py` (seed 425), dựng bằng
`design/map-art/m34_ai.py`; nhà, cây, nền Codex vẽ, cách làm ở `design/map-art/ai/m34/README.md`. Tileset 25, nền 10069 / 10070 trong
`MapArt.asset`, `game-server/data/maps/M34.bin`, `[[map]] id = 34` trong `world.toml`. Vòng xoáy 103033 ở M33 x 4288 (mặt hàng 24, cột 134
ngay chân dốc, trước Kiếm Khách Rừng Tre), cần cấp 250; về bằng 102934 ở M34 ô (3, 23) trước Làng Chài; biển "Bản đồ" 3434. Chưa có quái,
NPC, nhiệm vụ, ô trên Bản đồ thế giới.

Đất: chủ game chọn bản đá san hô hoá thạch xám kem (trong 3 bản: sa thạch vàng, đá xám lam có hà, san hô hoá thạch), rồi chê "cho ốc các
thứ vào nhìn sida": mép (`ground/34/prompt_edge.txt`) và vách (`prompt_wall.txt`) vẽ lại không ốc, vỏ sò, sao biển, san hô; các vật (dừa, cỏ,
xác thuyền, cổng, Lăng Ông) cho Codex xoá những thứ đó (`ai/m34/prompts/clean.txt`), cụm đá vẽ lại cùng tông đá đất. Phần đất trải mảng bắt
đầu ở ô 222 (`MapGround.First(25)`); số này đổi khi số ô vật thay đổi, `ground.py` in ra `BASE`.

Bài học: seed 727 (1 thang) bị `MapFloorTests` bắt (rơi chéo xuyên ô dốc cột 101–102). Lọc seed nhanh: dựng `.bin` từ `layout_ts3.build`
+ `save` vào thư mục có đủ `.bin` khác, chạy `dotnet test --filter Walking_every_floor` với `CLLT_MAPS_DIR`.

### Sửa hình map mới (21/12)

- **M16**: nền xa `10058` có mây bị cắt đứng ở mép và một vạch ngang trời → `ai/m16/scripts/bg_fix_2112.py`. Nền gần không được làm mờ bằng alpha
  dưới hàng 316: nền xa chỉ phủ tới đó, bên dưới là đen. Muốn tan vào trời thì trộn màu đáy trời vào chính tấm nền gần.
- **M31**: thang mất thanh phải (`rails` trong `ground/ground.py`), thông có mũ tuyết (`ai/m31/ash.png`, Codex vẽ lại chỗ đó), lá bớt rực.
  Đảo cột 100–103 nâng 2 hàng và Hắc Diệm Binh dời về cột 99–109 vì đứng kẹt dưới đáy đảo.
- **M30, M31**: thang đi qua cột mép đảo thì đáy đảo bị cắt thẳng. Luật: ô đáy có thang (35) phải có đất ở cả hai bên; bên trống thì dùng
  35 ở hàng trên, 36 ở hàng này, ô kề bên thành 27 hoặc 29.
- **Luyện Ngục 5, 6**: dây leo hở khỏi bục → `vine()` đặt thêm cặp ô 29 / 19. Pha lê, nấm tileset 23 vỡ hạt → dựng lại từ tileset 22, tím hạ
  rực (`ai/ln56/scripts/crystals_2112.py`).
- Độ chói đo trên ảnh chụp trong game, so M8 và M13: sáng trung bình 62–71 (gốc 67–69), vùng vừa sáng vừa rực 1–2 % (gốc 7–8 %; M16 bằng gốc).

### Hạt bay

Không có ở game gốc. Chủ game chọn (08/12): bản đồ vẽ mới có hạt bay trước nền, sau đất; bản đồ cũ giữ nguyên.

- `AmbientSpec.For(mã bản đồ)`: M30 tuyết hai lớp (bông nhỏ xa, bông to gần), M31 tàn lửa bay lên nhấp nháy + tro rơi. Bản
  đồ không có dòng thì MapView không tạo node `Ambient`.
- `AmbientLayer`: một mesh, nằm giữa `Near` và `World` trong viewport nên sau đất, NPC, quái, người chơi. Trôi theo camera
  0.38–0.55 (nền gần 0.29), quấn vòng trong màn + 24 đơn vị mỗi phía, nhuộm theo màu ngày/đêm của nền. Vị trí chỉ tính từ
  `GameClock` + camera + hạt giống của từng hạt, nên UiMock (đồng hồ đứng yên) chụp lần nào cũng giống.
- Test `MapViewTests.Ambient_particles_*`.
