# Thú cưng mới: Linh Điểu (9310), Thần Long (9311), Kim Thiềm (9312), Hồ Ly (9319), Thỏ Ngọc (9320), Kỳ Lân (9321), Mèo Mây (9322), Gấu Trúc (9323)

> Phong cách vẽ: theo skill chung [art-style](../../.claude/skills/art-style/SKILL.md) từ 07/12/2026; phần dưới chỉ còn đúng cho định dạng, kích thước, công cụ và các bước kiểm.

Vẽ 05/12 theo [wing-pet-art.md](wing-pet-art.md) (định dạng `.pet`, style đã đo của 3 thú gốc).

- Mỗi con là hình **vẽ mới bằng Codex**, không đổi màu thú gốc.
- Dáng, nhịp (hold), neo và số khung lấy từ một thú gốc làm khuôn.
- Bản 1 (sáng 05/12) bị chê "nhìn hơi AI quá"; bản 2 vẽ lại đơn giản (mục 2); bản 2 bị chê "ít nét quá… ít đẹp, vẽ lại";
  **bản 3** (tối 05/12) thêm chi tiết, viền tối đậm có màu như thú gốc (mục 2a).
- **Đã gắn vào game** (mục 5, ảnh bản 3 đã chép vào `games/`), chưa commit. **Icon túi** riêng 343–345 đã vẽ, **chưa gắn**
  (mục 5a).

Công cụ ở [design/pet-art/](../../design/pet-art/):

| Tệp | Việc |
|---|---|
| `pets.py` | khai báo từng con |
| `pet_art.py` | cắt, sửa, dựng, đo, GIF |
| `contact.py` | tấm so cỡ (`contact.py <thư mục bản 2> v2`: gốc, bản 2, bản 3) |
| `pet_icon.py`, `codex_icon.sh` | icon túi (mục 5a) |
| `wire.py` | gắn vào game (`--icons`: cả icon túi) |
| `mirror_check.sh`, `mirror_icons.py`, `mirror_board.py` | chụp trong bản sao Unity (`ICONS=1`: cả icon túi), bảng ảnh |
| `codex_run.sh`, `prompts/` | gọi Codex (một lần chạy một lúc) |
| `attack_orig.py` | trạng thái `attack` cho thú gốc 9300–9302 (mục 2c) |
| `stand7.py`, `newpet7.py` | bốn thú 21/12: dáng đứng, đủ động tác, icon (mục 5d) |
| `v3.py` | vẽ lại rồng/chim cho nét mà giữ y ảnh gốc (mục 2c) |
| `v2.py` | cách "bản chuẩn ít chi tiết" đã bỏ; còn giữ vì các hàm chung (cắt lưới, thu nhỏ) |

Ảnh làm việc ở `design/pet-art/ai/<khoá>/`. `check/`, `run_*/`, `g*_r*/` (lượt Codex; ảnh đã chọn chép ra `g<N>.png`) và `ai/mirror*/` không đưa vào git (`.gitignore`).

## 1. Ba con

| | Linh Điểu | Thần Long | Kim Thiềm |
|---|---|---|---|
| Mã ảnh | 9310, tấm 444×484, 14 khung | 9311, 500×504, 24 khung | 9312, 422×490, 24 khung (13/12: 375×399, 52 khung, mục 5c) |
| Ý tưởng (bản 3) | Chim thần kiểu phượng nhỏ: đỏ thẫm + vàng + điểm xanh két, ba lông mào, cánh nhiều lớp lông (lông ống, lông che), ngực kem vảy, ba lông đuôi dài có mắt xanh-vàng | Rồng phương Đông con, xanh ngọc + vàng: sừng cong, bờm vàng bay, vây lưng, bụng kem có khoanh, râu ngắn xoắn, móng, chùm đuôi lửa vàng | Thiềm thừ ba chân vàng đồng + đỏ: mụn có chấm sáng, bụng vân, dây xu đỏ quanh cổ, ngậm đồng xu lỗ vuông có chữ khắc |
| Khuôn | 9301 Dơi nhỏ (`fly`) | 9300 Chồn nhỏ (`walk`) | 9302 Slime (`walk`) |
| Trạng thái | `stand0`, `blink`, `sleep` (ngủ trong tổ rơm, chỗ giá gỗ của Dơi), `move` | `stand0` (chớp mắt), `stand1` (vẫy đuôi), `rest0` (ngủ, bong bóng mũi), `move`, `jump`, `fly`, `hang` | `stand0` (phồng họng), `blink`, `tongue` (lè lưỡi bắt ruồi), `coin` (tung xu rồi đớp lại), `sleep` (bẹp, bong bóng mũi + zZ), `move` (nhảy cóc có `lift`), `jump`, `fly` (rơi, chân thõng), `hang` (nhìn từ sau) |
| Bỏ | `echo`, mọi emote | mọi emote | `bounce`, `melt` (thay bằng `tongue`, `coin`), mọi emote |
| Món | 627 Linh Điểu (có sẵn) | 630 Thần Long (có sẵn) | 733 Kim Thiềm (món mới) |

Kim Thiềm:

- `tongue`: 3 khung, `hold` 8, `weight` 2, chậm như `melt`.
- `coin`: 4 khung, `hold` 4, `weight` 1. Đồng xu bay lên trên đầu rồi rơi vào miệng.
- `move`: nhảy cóc 4 khung (ngồi thu → bật → bay → đáp), chân vẽ đúng neo.
  - Mỗi khung có trường `lift` = độ cao trên mặt đất, đơn vị ×1: `0, 5, 11, 3`.
  - Client đọc ở `PetSheet` (`PetFrame.Lift`) và `Pet.FrameLift` (đã có trong cây làm việc của `games/`).
  - Trạng thái khác không có `lift`.

## 2. Vì sao bản 1 "nhìn AI" và cách sửa

| Dấu hiệu AI ở bản 1 | Nguyên nhân | Bản 2 |
|---|---|---|
| Viền sần, lốm đốm, đứt, có chấm sáng dọc viền | `outline_lit` vẽ thêm viền rồi làm dày bằng hình thái học; `postfix.defringe` lấy trung bình 3 px nên màu thân lấn vào viền; thu nhỏ Lanczos tạo vòng sáng (ringing) | Codex vẽ **một** viền màu liền, mịn; hậu kỳ chỉ làm sạch mép (`clean_edge`: alpha mờ 0,6 rồi dốc). Mép lấy màu đặc gần nhất (`edge_colour`), không lấy trung bình. Thu nhỏ bằng BOX |
| Mảng tô vằn, nhiều sạn | bảng 256 màu chung (`palette`) gây vằn | bỏ hẳn lượng tử hoá; sạn bằng hoặc dưới thú gốc |
| Chi tiết vụn: râu xoắn, nhiều lông, đốm mắt đuôi | prompt tả nhiều chi tiết | vài mảng to, phẳng, 2 tông cel, một bóng trắng gọn. Rồng: đầu ≈ nửa thân, u sừng, một chùm bờm, không râu |
| Màu gắt, nhiều họ màu | 4 họ màu, S cao | một màu thân + một màu nhấn; S kéo về gần S của khuôn (`s_max`, `s_min`) |
| Mắt kiểu khác thú gốc | Codex tự vẽ mắt | prompt chép cách vẽ mắt của khuôn |
| Dáng lệch khuôn | Codex vẽ lại từ tả | ảnh vào là chính khung đứng của khuôn |

Cách làm bản 2:

1. **Đứng:** đưa Codex khung đứng của khuôn trên nền magenta, prompt [`prompts/stand.txt`](../../design/pet-art/prompts/stand.txt):
   "KEEP THE RENDERING OF THIS SPRITE EXACTLY and only replace the subject" + tả ngắn, dáng/viền/mắt của khuôn.
   - Chạy 2–3 lần, chọn lần giống "cùng một hoạ sĩ" nhất.
   - Bỏ mọi bản có vẻ tô vẽ (painterly).
2. **Sửa:** chạy thêm một lượt [`prompts/fix.txt`](../../design/pet-art/prompts/fix.txt) trên bản đã chọn ("bigger simpler shapes,
   bigger eyes, smoother outline", viền đều, mỏng hơn chút ở trên-trái).
   - Codex hay đổi tỉ lệ khung (1436×1096) hoặc trả nền trong suốt.
   - `refit` đặt lại lên magenta, khớp chiều cao hình với bản trước, canh đáy giữa.
3. **So:** `standcmp` ghép mới cạnh khuôn ×3 (`ai/<khoá>/standcmp.png`). Chỉ làm lưới khi dáng đứng trông như cùng một hoạ sĩ.
4. **Lưới:** [`prompts/grid.txt`](../../design/pet-art/prompts/grid.txt). Ô 0 = dáng đứng đã duyệt, ô khác = khung khuôn làm chỗ giữ
   (Kim Thiềm: ô tự vẽ cho lưỡi, xu, nhảy cóc). Chạy 2 lần, chọn từng lưới (`gridcmp<i>.png`).
5. **Dựng** (`build`):
   - **Khung khoá:** chỉ dán phần khuôn đổi (mắt, đuôi, lưỡi, xu) từ ô Codex. `lock_zone` để dán trong một vùng.
   - `main_part` bỏ mảng rời, giữ mảng ≥ 40 px (đồng xu đang bay).
   - **Hiệu ứng lấy nét của khuôn:**
     - chữ zZ của Dơi cho chim;
     - bong bóng mũi của Chồn cho rồng;
     - bong bóng + zZ của Slime cho cóc (lọc màu).
   - **Vị trí:** đầu chim khớp khung 0; tổ đặt đúng đáy giá gỗ của Dơi; chân thú đi khớp đáy; khung treo khớp đỉnh.
     Chân cóc khi nhảy đặt đúng neo, độ cao nằm ở `lift`.
   - **Màu từng khung:** S > 0,70 kéo về 0,68, V > 0,745 kéo về 0,73. Viền cóc sáng quá (V 0,33–0,36) nên làm tối
     (`line_dark` 0,8). Lỗ vuông của đồng xu khoét lại (`dehole`, không đụng mống mắt tím).
6. **Đóng gói:** toạ độ và neo chẵn, tấm ×2. `.pet` ghi đúng cách game ghi (`roundtrip` khớp từng byte trên 3 tệp gốc).
   Dựng lại cho ra đúng từng byte như tệp đang ở `games/`.

Làm lại: `pet_art.py build <khoá>`, `check <khoá>`, rồi `contact.py`, `wire.py --write`, `npm run export:items`,
`mirror_check.sh ai/mirror`.

## 2a. Bản 3: nhiều nét hơn, viền tối có màu (tối 05/12)

Người dùng về bản 2: "ít nét quá… nhìn thì ok rồi nhưng ít nét và ít đẹp, vẽ lại"; "vẽ lại cho nét có màu… pet cũ các nét vẽ
nó đậm hơn"; "không khác nha và nhìn không AI nha".

- **Prompt:** `stand.txt`, `fix.txt` (nay là lượt thêm chi tiết), `grid.txt` đòi viền ngoài **tối đậm có màu** (sắc tối của
  màu thân tại chỗ, không xám, không đen, mỏng hơn ở trên-trái), nét trong cùng màu mảnh hơn, cel 3 tông, bóng trắng, chi
  tiết ngang hoặc hơn khuôn (`ref_detail`, `detail_lines` trong `pets.py`). Ô lưới nào cũng phải đủ chi tiết.
- **`ink()`** (sau khi cắt, trước `clean_edge`): viền ngoài (`outer_runs`, quét từ nền vào) và nét trong mảnh (V < 0,30, bỏ
  mảng tối dày như con ngươi) tô lại thành H trung bình của thân quanh đó, S 1, V 0,09–0,18. Viền nới 1 px xuống dưới-phải
  (trên-trái mỏng hơn như nét tay). Lòng trắng mắt, bóng trắng giữ nguyên.
- **Sắc nét:** BOX thu nhỏ làm nhoè nét trong nhỏ → `sharp` (unsharp 1/60/2) trước khi tô nét.
- **Sạn:** làm mịn mảng phẳng tới `grain_max` của từng con (Dơi 7,0, Chồn 5,0, Slime 4,5), tối đa 3 lần; khung nào sau dựng
  còn sạn > `grain_max` + 0,5 thì làm mịn thêm (tối đa 3 lần).
- **Rồng:** lưới tô bóng sâu hơn dáng đứng (tối 0,25–0,27) → `lift_shadows` nâng bóng V 0,17–0,32 lên (nét mực giữ). Cung
  xám mờ cạnh đuôi khi vẫy (khung 3–10) là nét viền đuôi cũ của khung khoá còn lại ở mép mềm của mask → `lock_keep=None`:
  trong `lock_zone`, chỗ ô Codex là nền thì xoá hẳn khung khoá.
- Chọn: Linh Điểu đứng `run_stand2`, lưới `run_grid0_1`, `run_grid1_1`; Thần Long đứng `run_stand1`, lưới `run_grid{0,1,2}_1`;
  Kim Thiềm đứng `run_fix1`, lưới `run_grid{0,1}_2`. Bản 2 sao lưu ở scratchpad (`wingpet/v2/`), không trong repo.

## 2b. Kim Thiềm bản nét đơn giản (06/12, chưa gắn)

Người dùng chê bản 3: mờ, viền dày, gợn, hạt li ti; muốn giữ con cóc, xu cắn ở mép trên treo dưới miệng như icon i345,
bỏ bong bóng ngủ. Nguyên nhân: khung chỉ ~76×62 điểm tấm (38×31 đơn vị như Slime), hình Codex nhiều chi tiết thu ~3 lần
thành nhoè; viền 3–4 điểm (Slime 1–2).

1. Xu treo: Codex `prompts/coin.txt` trên ảnh bản 3, `coin_merge.py` chỉ ghép vùng quanh xu (dáng đứng `run_coin_stand3`,
   lưới `run_coin_grid{0,1}_2`) → `ai/kim_thiem/simple/coin_*.png`.
2. Hình to đơn giản: Codex `prompts/simple.txt` trên ảnh đó (mụn và đốm bụng thành bóng mềm, xu một màu mọi khung, viền
   mảnh): dáng đứng `run_simple_stand1`, lưới `run_simple_grid0_1`, `run_simple_grid1_2` (lần 1 của lưới 1 vẽ kiểu 3D, mắt nhỏ).
3. Cắt: `resample='bicubic'` (không BOX), không unsharp, không làm mịn (`grain_max=99`), `ink_off=True`; khoá mặt chỉ còn ba
   khung tung xu (khoá cả mặt ghép hai đồng xu lệch nhau); `fx … bubble=False` chỉ dán chữ zZ.
4. `pet_repack.py` đặt vào khung cũ (`.pet.bytes` giữ nguyên, xén ≤ 16 điểm mép mờ), rồi `reink.py … 0.17 1 2 <png cũ>
   <pet cũ> 1.2`: kéo độ sáng L thân vàng theo phân vị về khung 0 bản 3 (+ gamma 1,2 cho phần bóng), viền vẽ lại 1 điểm
   trên-trái / 2 điểm dưới-phải, màu = H thân gần nhất, S 1, V 0,17 (Slime 0,16).

Số đo (trung vị 24 khung, cũ → mới; Slime khung 0): ngắn 17,9 → 2,7 (2,3); đoạn 21,6 → 4,7 (4,1); biên 32 → 18 % (14 %);
nhiễu 10,99 → 3,98 (4,30); viền V 0,17 S 1,00 dày 2. Thân V p50 0,75–0,77 → 0,75; p25 cao hơn 0,03–0,06 (bỏ nét mụn tối).
Ảnh: `ai/kim_thiem/check/old_vs_new_3x.png` (+ `old_vs_new_numbers.txt`, GIF), trong game
`ai/mirror_kim_simple/board_9312.png`, `stand_old_vs_new_2x.png`. Gắn: chép `ai/kim_thiem/out/pet_9312.png` (wire.py).

## 2c. Thêm động tác + cho nét, không đổi hình ảnh gốc (07/12)

- **Thêm động tác:** Thần Long có thêm nói, khóc, thả tim, ăn, đứng dậy, choáng, cảnh giác, giận, `attack` (49 khung, 24 khung cũ
  giữ); Linh Điểu thêm biểu cảm của Dơi + `attack` (39 khung). Khai báo `new_states`, `self_ph`, `ext_fix` trong `pets.py`.
- **Thú gốc** (Chồn, Dơi, Slime) chỉ thêm `attack` 4 khung bằng `attack_orig.py`: tấm gốc giữ từng điểm, 4 khung nối dưới tấm.
  Lượt 1 (lưới cỡ khung) ra sạn, hiệu ứng đứt; lượt 2 lưới 2×2 phóng to (~4–5 điểm Codex cho một điểm khung) ra nét. Màu thân
  từng khung kéo về dáng đứng gốc (Chồn vẽ lại sáng hơn ~11%), khung cuối là chính khung đứng gốc.
- **Rồng, chim mờ hơn Chồn** (người dùng: "rất mờ"): lưới 10 dáng Codex chỉ ~1,8 điểm cho một điểm khung, và cách cắt cũ (BOX,
  làm mịn mảng, tô nét trong) làm nhoè cả dáng đứng, dù ảnh gốc `ai/<khoá>/pick_stand.png` rất nét (~5,6 điểm/điểm khung).
- **Không được đổi hình ảnh gốc** (người dùng 07/12). Bản `v2.py` (Codex vẽ lại "bản chuẩn ít chi tiết") đã đổi hình: rồng
  mất sừng cong và vảy, chim mất lông cánh, màu tươi hơn; bỏ. `v3.py`: khung 0 = `pick_stand.png` thu bằng Lanczos
  (premultiplied) + calm_greens + `tone.json` + chỉ tô viền ngoài; lưới 2×2 có ô 1 là chính ảnh gốc, Codex chép y thú sang dáng
  của khung cũ; khung khoá (chớp mắt, vẫy đuôi) chỉ ghép phần đổi lên khung khoá mới; khung `same` lấy phần khác (zZ) y từ khung
  cũ. Kiểm: `v3/check/board_1x.png` (cũ trên, mới dưới), `v3/shape.txt` (độ trùng dáng từng khung với khung cũ), GIF.

## 3. Số đo

Bản 3, mọi khung (`measure_img` của mob-art). Khoảng thú gốc đo ở [wing-pet-art.md](wing-pet-art.md).

| Số đo | Thú gốc | Linh Điểu (14) | Thần Long (24) | Kim Thiềm (24) |
|---|---|---|---|---|
| Viền V | 0,09–0,32 | 0,09–0,13 | 0,09–0,10 | 0,09–0,14 |
| Viền S | ≥ 0,60 | 1,00 | 0,93–1,00 | 1,00 |
| Thân V | Dơi 0,41–0,48, Chồn 0,50–0,74, Slime 0,53–0,65 | 0,72–0,73 | 0,57–0,64 | 0,69–0,74 |
| Thân S | Dơi 0,27–0,45, Chồn 0,44–0,70, Slime 0,68–0,71 | 0,63–0,65 | 0,50–0,68 | 0,65–0,69 |
| Tối | ≤ 0,25 | 0,15–0,18 | 0,21–0,25 | 0,07–0,16 |
| Số màu (ô 5 bit) | 180–900 | 931–1407 | 598–1090 | 584–969 |
| Sạn | Dơi 4,4–11,7, Chồn 0,5–5,7, Slime ~1,6 | 5,4–6,9 | 3,7–6,3 | 2,2–4,9 |

Viền ngoài theo cách người dùng đo (`pet_art.py inkstat`: điểm alpha ≥ 200 kề nền; dày = số điểm V < 0,32 liền nhau từ nền vào):

| Tấm | Viền V | Viền S | Màu viền khung 0 | Dày (trung vị) | Trên-trái / dưới-phải |
|---|---|---|---|---|---|
| 9300 Chồn (gốc) | 0,14 | 0,94 | (39, 4, 4) | 4 | 4 / 4 |
| 9301 Dơi (gốc) | 0,09 | 1,00 | (21, 0, 11) | 2 | 2 / 2 |
| 9302 Slime (gốc) | 0,19 | 0,97 | (0, 41, 36) | 1 | 1 / 1 |
| 9310 Linh Điểu | 0,10 | 1,00 | (33, 18, 0) | 3 | 2 / 3 |
| 9311 Thần Long | 0,09 | 1,00 | (26, 22, 0) | 4 | 3 / 4 |
| 9312 Kim Thiềm | 0,10 | 1,00 | (32, 16, 0) | 3 | 2 / 4 |

"khung lệch: 0" cả ba (số màu chim vượt trần nhưng sạn trong khoảng Dơi: theo luật mob-art không tính).

Còn khác thú gốc (tự nhận):

- **Màu viền chỗ thân vàng/kem là nâu sẫm** (33, 18, 0), không đỏ thẫm như Chồn: đúng sắc tối của màu tại chỗ.
- **Rồng bận nét hơn Chồn:** vảy chấm, bờm nhiều sợi; khung đi (17–20) sạn 5,6–6,3, nhỉnh hơn Chồn (≤ 5,7).
- **Cóc sạn 2,2–4,9,** cao hơn Slime (~1,6, Slime trơn bóng); chi tiết nhỏ (chữ trên xu, mụn) mờ ở cỡ game.
- **Chim nhiều màu hơn Dơi** (931–1407 ô) vì lông nhiều lớp.

## 4. Ảnh

| Ảnh | Đường dẫn trong `design/pet-art/ai/` |
|---|---|
| Đứng mới cạnh khuôn ×3 | `<khoá>/standcmp.png` |
| Lưới Codex đã chọn | `<khoá>/gridcmp<i>.png` |
| Bảng khung | `<khoá>/check/board.png` (khuôn trái, mới phải) |
| Đứng ×3 | `<khoá>/check/zoom3_stand.png` |
| GIF từng trạng thái | `<khoá>/check/<trạng thái>.gif` |
| Tấm so cỡ cạnh nhân vật | `contact_pets.png` |
| Cùng tấm ở cỡ game (×1) | `contact_pets_1x.png` |
| Trong game, bản sao `unity-mirror-maps`, mã thật | bản 3: `mirror_v3/board_<mã>.png` (cắt gộp) + ảnh gốc trong `mirror_v3/`; bản 2: `mirror/` |
| Icon túi | `icons/icons_all_3x.png`, `icons/icons_all_1x.png` (gốc cạnh mới), `icons/icons_<khoá>_3x.png` (các lần chạy) |
| Icon trong game (bản sao) | `mirror_v3/board_icons.png`, `mirror_v3/smith-spirit-*.png`, `mirror_v3/mock-bag-actions.png` |

Mỗi `board_<mã>.png` có: M1 đứng, ngủ, biến thể, nhảy; 8 khung chạy theo (tick 26–40); trận `fix08b`.

Chụp chạy theo phải để nhân vật ở `y=600`:

- Ở `y=672` nhân vật rơi xuống làn dưới khi chạy, nên thú nào cũng ở trạng thái `jump`. Slime và Chồn gốc cũng vậy, không phải
  lỗi hình.
- Ở `y=600` cóc nhảy đúng nhịp: bật lên, bay cao hơn, ngồi thu sát đất.
- Ở các khung chạy, thú nằm dưới tấm mờ của bảng nhiệm vụ nên trông tối hơn.

Sau khi chụp, `mirror_check.sh` trả tệp thú và `.meta` từ `games/`, rồi `cmp` khớp. Unity thêm khối iPhone vào `.meta` khi nhập.

## 5. Gắn vào game (`wire.py --write`, 05/12)

- **Ảnh:** `games/Assets/GameAssets/pets-wings/pet_<mã>.png` và `.pet.bytes`.
  - `.meta` chép từ `pet_9302`, GUID cố định = md5(`pets-wings/pet_<mã>.<đuôi>`).

| Mã | GUID png | GUID pet.bytes |
|---|---|---|
| 9310 | `4d472a75bc4c045529fa943b8b9a53d3` | `5a9103e7778306585732a1acc2a7fb73` |
| 9311 | `0c5023d0bbef757c2b191b9e8c3c722a` | `d3c0e6618e4ef4973f10be10f95d0fa4` |
| 9312 | `fc87e2a84e7df1331ff64f29cc09cb0d` | `85bc385911cb848e50e33b8686ec2e31` |

- **`games/Assets/Games/Content/CharacterExtraArt.asset`:** thêm 3 mục `pets` sau 9302.
- **`data/items.json`:**
  - 627 `graphic` 9310, 630 `graphic` 9311.
  - Thêm món 733 "Thú cưng Kim Thiềm": loại 5, icon 239 (mượn icon thú cưng), `graphic` 9312, cấp 1, cả hai giới, không độ bền.
- **`ItemCatalog.txt`** (`npm run export:items`):
  - Đổi 3 dòng thú.
  - Thêm 731, 732: Ẩn Binh Phù đã có trong `items.json` nhưng chưa xuất.
  - Đầu tệp ghi bản 33.
  - `ItemArt.asset` không đổi.
- **`game-server/data/world.toml`:**
  - 627: `equip` ô `pet`, `attack_pct = 2, hp_pct = 2, exp_pct = 3`; 630: `attack_pct = 3, hp_pct = 2, pierce = 2`
    (người dùng 05/12: mỗi con một kiểu, nhỉnh hơn thú gốc một chút).
  - Thêm khối `[[item]]` 733: `hp_pct = 3, defense_pct = 2, block = 1`.
  - Chỉ số **project đặt, chờ người dùng duyệt**.
- **`game-server/crates/core/src/data/tests.rs`:** số món kiểm `322 → 323` (món 733).
  - `items_are_the_original_games` kiểm tên, ô `pet`, mã hình thú, độ bền của món so với `items.json`.
  - `cargo test -p game-core`: 449 qua.
- **`game-server/docs/rules/items.md`:** thêm ghi chú 627/630/733.
- **Chỉ số:** người dùng đổi 05/12 trên main (627 công 2 / sinh lực 2 / kinh nghiệm 3 %, 630 công 3 / sinh lực 2 /
  xuyên giáp 2 %, 733 sinh lực 3 / phòng thủ 2 / cản đòn 1 %, mô tả mới). `wire.py` đã ghi đúng các số này và không ghi đè.
- **Phát hành:** cần deploy server (món 733 và `equip` mới) cùng **Game publish** (tệp thú, catalog, lift ở client).
- Bản 3 chỉ đổi `pet_<mã>.png` + `.pet.bytes` (cùng khung, trạng thái, `lift`, GUID); `.meta`, CharacterExtraArt, món, chỉ
  số giữ nguyên.

## 5a. Icon túi (343–345, đã gắn)

Kim Thiềm i345 làm lại 16/12 bằng `kim5_icon.py` ([mục 5c](#5c-kim-thiềm-9312-vẽ-lại-cho-nét-121312-đã-gắn)); nháp icon cũ và mục `kim_thiem` trong `pet_icon.py` đã
xoá. Phần dưới nói về Kim Thiềm là bản cũ.

Icon thú gốc (`items/i239` Chồn, `i240` Dơi, `i241` Slime, 96×96): khung tím chung của 65 icon (i210–i269, i331–i337), hình thú
cận cảnh to, bị lòng ô xén thẳng ở 7 px từ mép (góc bo ~3 px). Viền thú trong icon: V 0,14–0,25, S 0,56–0,66, ~2 px (viền
tối có màu + khử răng cưa), không có quầng sáng. 341/342 giữ cho cánh nên thú lấy **343 Linh Điểu, 344 Thần Long, 345 Kim
Thiềm**.

Cách làm (`pet_icon.py`):

1. `frame`: khung trống = trung vị 65 icon cùng khung (lòng ô khớp mặt bậc hai, sai số 2,6) + `clip.png` (lòng ô).
2. `in <khoá>`: hình icon gốc ×2 trên magenta (Linh Điểu ← Dơi i240, Thần Long ← Chồn i239, Kim Thiềm ← Slime i241) + dáng
   đứng Codex của thú mới làm `ref.png` + prompt [`prompts/icon.txt`](../../design/pet-art/prompts/icon.txt) (cùng bố cục,
   cùng cách xén, thiết kế theo ref, viền tối có màu).
3. `codex_icon.sh <khoá> <lần>`: một lần chạy một lúc.
4. `cut`: bỏ magenta, BOX về 96, kéo S/V thân về khung 0 của tấm mới (Codex tô icon tươi hơn: chim V 0,91 S 0,78), làm mịn
   tới sạn icon gốc + 1, `ink()` với viền 2–3 px, xén theo lòng ô, đặt lên khung trống.
5. `pick <khoá> <lần>` → `ai/icons/i<số>.png`; `board` → `icons_all_3x.png` / `_1x.png`.

Chọn: Linh Điểu lần 1, Thần Long lần 2 (lần 1 mõm dài, vảy chấm sạn 14,6), Kim Thiềm lần 2 (lần 1 mắt tím của Slime, xu như
cục u).

| Icon | Viền V | Viền S | Dày | Thân V | Thân S | Sạn |
|---|---|---|---|---|---|---|
| i240 Dơi (gốc) | 0,14 | 0,63 | 2 | 0,49 | 0,26 | 10,4 |
| i239 Chồn (gốc) | 0,24 | 0,56 | 3 | 0,61 | 0,59 | 8,3 |
| i241 Slime (gốc) | 0,25 | 0,66 | 1 | 0,59 | 0,61 | 1,7 |
| i343 Linh Điểu | 0,13 | 1,00 | 2 | 0,71 | 0,65 | 8,5 |
| i344 Thần Long | 0,11 | 1,00 | 2 | 0,59 | 0,59 | 5,0 |
| i345 Kim Thiềm | 0,13 | 1,00 | 2 | 0,72 | 0,68 | 3,1 |

Gắn sau khi duyệt:

1. `/usr/bin/python3 design/pet-art/wire.py --write --icons`: chép `i343–i345.png` vào `games/Assets/GameAssets/items/`
   (`.meta` chép từ i239, GUID = md5(`items/i<số>.png`)), đổi `icon` của 627/630/733 trong `data/items.json` (239 → 343/344/345).
2. `npm run export:items` (ItemCatalog.txt + ItemArt.asset), kiểm diff chỉ có 3 dòng món + 3 icon.
3. Cần **Game publish** (icon nằm ở client).

Đã xem trong bản sao: `ICONS=1 mirror_check.sh ai/mirror_v3` chép icon + dựng ItemArt/ItemCatalog **chỉ trong bản sao**
(`mirror_icons.py`; món gốc 425/424/423 tạm mượn 343/344/345 để màn mock Thợ rèn Khai Linh / Tẩy Linh có sẵn hiện icon mới),
rồi bỏ icon và trả bản sao như `games/` (`cmp` ItemArt.asset, ItemCatalog.txt, tệp thú, CharacterExtraArt).

## 5b. Hồ Ly 9319 (12/12): tô như thú gốc, không tô mảng

Chủ game nhờ "vẽ thêm vài con pet + động tác khác" (12/12). Đường đi tới bản được duyệt, để lần sau khỏi lặp:

| Vòng | Làm gì | Chủ game nói |
|---|---|---|
| 1 | Thần Ưng, Phượng Hoàng, Kim Quy (`stand3.py`, tô mảng `v3.cel`) | "có con chim rồi mà" (Linh Điểu): bỏ hai con chim |
| 2 | 4 con đi: Nghê, Voi chiến, Ngựa sắt Gióng, Hồ ly ×2 mẫu | chọn Nghê A, Ngựa B, Hồ ly B (tím) |
| 3 | đủ động tác cho 3 con (`newpet.py`, tô mảng) | Hồ ly, Ngựa "ok nhưng vẽ lại cho đẹp, nhiều màu" |
| 4 | nhiều màu: đuôi mỗi cái một màu, giáp ngọc, đá (`stand4.py`) | "xấu quá": rối, vụn màu ở cỡ thật, tô bệt nhìn AI, không hợp thú gốc |
| 5 | **tô như Chồn/Slime gốc**: 1–2 màu + kem, chuyển màu mềm, bóng, má hồng, viền đậm trơn (`stand5.py`) | Ngựa "ít nét quá, xấu"; **Hồ ly cam 3 đuôi (r5 b) "ok"** |
| 6 | cùng cách tô vòng 5 + nét trong 3 mức L1–L3 (`stand6.py`) | chưa chọn (chỉ Hồ ly đi tiếp) |

Bài học:

- Thú nhỏ **không** tô mảng phẳng (`v3.cel` / MEDIANCUT / `to_palette`) nữa: chủ game thấy bệt, nhìn AI. Thần Long 9310/9311 được
  duyệt 07/12 với cách đó, nhưng từ 12/12 thú mới tô như **thú gốc**: ít màu, chuyển màu mềm trong từng mảng, vệt bóng trắng,
  má hồng, viền nâu đậm trơn dày ~4 điểm ảnh tấm ×2.
- Không mờ: Codex vẽ **to** (con thú ~1100 px trên khung 1254), có ảnh thú gốc phóng ×6 làm mẫu cách vẽ (`ref.png`), rồi thu một
  lần về cỡ tấm (Lanczos premultiplied) + viền ngoài (`pet_art.ink`). Không có bước trace.
- Nhiều màu / nhiều đá ở cỡ ~110 px thành vụn; quá ít nét thì trơn. Mức đúng gần với Chồn gốc.

Động tác (`newpet5.py`, 14 lưới Codex + 1 icon): giống lưới vòng 3 (45 khung, 19 trạng thái, cùng nhịp và trường `.pet`) nhưng ô 1
là ảnh lớn đã duyệt (`ai/ho_ly/r5/b/draw/out.png`), màu mỗi khung chỉ kéo nhẹ theo dáng đứng (`v3.match_bands`, hệ số 0,8–1,25),
không ép bảng màu. Khung choáng: vòng mảnh Codex vẽ bị viền ngoài phủ tối, `redraw_ring` xoá vòng cũ rồi vẽ lại vòng elip vàng kem
viền nâu sau đầu và sao. Soi 45 khung ×3–5: viền kín, không viền hồng, không chấm rời (< 8 điểm ảnh).

Gắn (`wire.py --write --icons --only=9319`): `pet_9319.png` + `.pet.bytes` (GUID `47fca29366dc068459e28baeffbdb591` /
`21d52b88fb75c2b6c7275156015914cb`), icon `items/i410.png` (`0b4c05712e082716dc06f4b6bd765e28`), CharacterExtraArt thêm 9319,
**món mới 798 "Thú cưng Hồ Ly"** (không dùng lại 628: Trứng Thần Ưng cùng tên), `world.toml` ô `pet` 2% sức tấn công + 2% sinh
lực + 2% chí mạng (project đặt), `npm run export:items` (một dòng ItemCatalog + một icon ItemArt). Cần deploy server (món 798) cùng
Game publish; thêm 798 vào Rương Thú Cưng / Rương Thần Thú ở admin Mở hộp thì mới có nguồn ra.

Còn lại: Ngựa sắt Gióng (vòng 6 L1–L3 chờ chọn), Nghê (bộ tô mảng vòng 3, chờ), Kim Quy (dừng), động tác `dance`/`greet` cho 6 thú
cũ (`motions.py`, `ai/motions_review/`, chờ duyệt).

## 5c. Kim Thiềm 9312 vẽ lại cho nét (12–13/12, đã gắn)

Chủ game: "vẽ lại kim thiềm cho nét hơn", vì bản cũ "mờ quá".

| Vòng | Làm gì | Chủ game nói |
|---|---|---|
| 1 (a/b/c) | như Hồ Ly: Codex vẽ to, có `ref.png`, thu một lần rồi `pet_art.ink` | "chưa ok, nét chưa đẹp" |
| 2 (d/e/f) | prompt đặt chất lượng nét lên trước, viền và nét trong làm **ở ảnh to** | chọn **D** |

Bài học: `pet_art.ink` chạy **sau khi thu nhỏ** cho viền ngoài loang và gần đen trên thân vàng, vì màu viền lấy theo màu trung bình
của thân nên ra ô liu. Cách đúng là làm viền ở ảnh to rồi mới thu (`kim5.py`):
- `big_lines` làm đậm nét trong: điểm tối V < 0,42, nở MinFilter 5.
- `big_ring` thêm viền ngoài nâu ấm (92, 44, 18): nới 10 điểm ảnh, làm mờ 1,5.
- Sau đó thu **một lần** (Lanczos premultiplied) rồi `clean_edge`.

Prompt Codex phải nói rõ: bóng trơn không gợn, viền đều, ít nét trong mà sắc.

Bộ khung (`kim5_anim.py`, 16 lưới Codex 2×2, ô 1 là ảnh D lớn):
- 52 khung, đúng thứ tự và `states` của bộ emote (`ai/kim_thiem/out_emotes`), nên Kim Thiềm giờ có đủ emote và `attack`.
- Mỗi ô được phóng về độ phân giải của D rồi hoàn thiện như D.
- Khung chỉ đổi mặt (chớp mắt, nói, tim, choáng, giận…) dùng `lock_inside`: chỉ lấy phần đổi nằm trong lòng dáng đứng, cộng hiệu
  ứng rời, nên không còn mẩu viền ma.
- Tỉ lệ ×1,178 so với bản cũ, `ax`/`ay` cũng nhân theo; `lift` giữ 5/11/3. Tấm 750×798 (`size` 375×399).

Gắn: chép `ai/kim_thiem/r5/out/pet_9312.png` + `.pet.bytes` đè lên tấm cũ, giữ `.meta` (GUID không đổi). Món 733 không đổi.
`PetActionTests` thêm 9312 vào các vòng thú có `attack` / `cry` / `love`. Chỉ cần build Game, không cần server.
Bảng duyệt `r5/anim_board.png` có tên nhân vật thật: không commit.

**Icon túi i345 (16/12).** Lần gắn 13/12 bỏ sót icon: trong túi vẫn là con cóc cũ (da sần, màu xỉn), nên chủ game tưởng chưa thay.
`kim5_icon.py` dựng icon thẳng từ ảnh lớn bản D, không qua Codex: viền và nét làm ở ảnh to, thu một lần, đặt lên khung tím trống.
Chủ game xem 6 phương án (khung tím cả con / cận mặt, khung xanh ngọc, lam, đỏ, lá) và chọn **cả con, khung tím** như các thú khác.
Script ghi đủ 3 nơi: `ai/icons/i345.png` (nguồn của `wire.py --icons`), `items/i345.png` trong game, `data/icons/i345.webp`.
Vẽ lại một con thú thì thay luôn icon của nó.

## 5d. Thỏ Ngọc 9320, Kỳ Lân 9321, Mèo Mây 9322, Gấu Trúc 9323 (21/12)

| Vòng | Làm gì | Chủ game nói |
|---|---|---|
| 1 | Dê Tết, Nghê, Nghé đen, Thỏ Ngọc theo chủ đề game | "bỏ mấy loại theo game đi, vẽ pet nào nó đẹp ấy": chỉ giữ Thỏ Ngọc |
| 2 | Thỏ, Kỳ Lân, Mèo Mây, Gấu Trúc, mỗi con 3 mẫu (`stand7.py`) | chọn C / A / C / A, nhưng "màu ít, không có điểm nhấn" |
| 3 | thêm phụ kiện màu tương phản, giữ nguyên dáng (`stand7.py accents`) | Thỏ E, Kỳ Lân E, Mèo D, Gấu D |
| 4 | Kỳ Lân: "chân nhìn đơn điệu" (`stand7.py body`) | **G**: tất tím sang hồng, vòng vàng ở chân, tim ở hông |

Bài học:

- Thú mới chọn theo **độ đẹp**, không cần đúng chủ đề cổ trang Việt. Thân một màu lớn phải có 1–2 điểm nhấn màu đậm (hoa, nơ, khăn,
  chuông), kể cả ở chân.
- Đổi thiết kế khi đã có đủ khung: cho Codex **tô lại lưới cũ** (ô 1 là mẫu mới, "chỉ thêm phụ kiện"), rẻ hơn và dáng không đổi.
- Khung Codex vẽ đã khớp dáng đứng: chỉ dóng vị trí. Ghép từng phần để lại đường nối. Riêng chớp mắt chỉ thay vùng mắt (`blink`).
- `open_holes` (xoá nền kẹt trong lòng hình) phải ngặt (đỏ, lam > 225, lục < 45), không thì ăn mất bờm và tai hồng.
- Lỗi hay gặp phải soi ×4–5 từng khung: mắt giận trắng dã, giọt nước mắt hay vụn thức ăn không viền, viền tím quanh hiệu ứng, đầu
  giật 5–7 điểm giữa các bước đi. Sửa bằng `newpet7.py fix <khoá>:<lưới>[:lượt]` với một câu trong `FIX` / `FIX3` / `FIX4`.

Mỗi con 45 khung, 19 trạng thái, cùng nhịp với Hồ Ly 9319. Lệnh: `newpet7.py grids | run | fix | build | icon <khoá>`; bộ đang dùng ở
`ai/<khoá>/r2`. Lưới Codex không được giữ lại: sửa khung thì dùng `r2/anim/frames/`, muốn `build` lại từ đầu phải vẽ lại lưới.

Gắn: `wire.py --write --icons --only=9320,9321,9322,9323`, `npm run export:items`, icon admin `data/icons/i451–i454.webp`.

| Món | Thú | Icon | Chỉ số (chủ game duyệt) |
|---|---|---|---|
| 833 Thú cưng Thỏ Ngọc | 9320 | 451 | 2% sinh lực, 3% kinh nghiệm, 1% cản đòn |
| 834 Thú cưng Kỳ Lân | 9321 | 452 | 3% sức tấn công, 2% sinh lực, 2% chí mạng |
| 835 Thú cưng Mèo Mây | 9322 | 453 | 2% sức tấn công, 2% chí mạng, 2% xuyên giáp |
| 836 Thú cưng Gấu Trúc | 9323 | 454 | 3% sinh lực, 2% phòng thủ, 2% hấp thu sát thương |

Cần deploy server cùng Game publish: game cũ không có hình và tên bốn món này. Chưa có nguồn ra: sau deploy thêm 833–836 vào Rương Thú
Cưng / Rương Thần Thú (744/745) hay quà sự kiện trong admin.

## 6. Còn mở

- **Bản 3 + icon chờ người dùng duyệt** (06/12).
- **Icon túi:** đã vẽ 343–345, chưa gắn (mục 5a); trong game cả ba vẫn mượn i239.
- **Emote:** Thần Long 9311 và Linh Điểu 9310 có đủ (mục 2c), vẽ lại kiểu tô mảng (`v3.py`, `ai/<key>/v4`, chủ game duyệt
  07/12 tối) và đã gắn vào game; Chồn/Dơi/Slime giữ tấm gốc, thêm 4 khung `attack` (`ai/orig_<mã>/out`, đã gắn). Kim Thiềm có đủ từ
  13/12 (mục 5c). Kim Quy: bản nháp bị chê, tạm dừng. Client kích emote theo sự kiện và động tác
  `attack`: hợp đồng ở mục 7.
- **Thần Ưng, Phượng Hoàng (628, 629):** chưa có hình.
- **Chưa thử thật:** chưa chạy trong bản build thật, chưa có người chơi xem trên điện thoại (thú mới không có trong game gốc).
- **`lift`:** cách client vẽ là phần việc của agent khác (`PetLiftTests.cs`). Ở đây chỉ chụp thấy cóc lên xuống đúng nhịp.

## 7. Động tác đánh và emote theo sự kiện (bản làm lại)

Chủ game chọn 07/12/2026; **không có trong game gốc**, chỉ là hình ở client. Luật chạy ở
[character-sprites.md#thú-cưng-làm-lại-thêm](../app/character-sprites.md#thú-cưng-làm-lại-thêm). Phần này là hợp đồng cho người vẽ:
giữ đúng tên trường, client đọc như sau.

**`attack`** — thú đánh cùng chủ (lao vào quái khi chủ chém trên bản đồ; nhảy tới địch khi chủ đánh đòn thường trong trận).

```json
"attack": {"group": "emote", "on": ["owner_attack"], "hold": 3, "frames": [24, 25, 26, 27]}
```

| Trường | Bắt buộc | Ghi chú |
|---|---|---|
| tên `attack` | có | client tìm trạng thái theo tên |
| `group` | `emote` | để không bao giờ chạy khi đứng chơi (không ghi `idle_flavor` trong `on`) |
| `on` | `["owner_attack"]` | |
| `frames` | 3–4 khung | khung 0 lấy đà, khung 1–2 là cú đánh (nhát trúng rơi khoảng tick 2–4 sau khi khung 0 bắt đầu), khung cuối thu về |
| `hold` | có | tick 40 ms mỗi khung, như trạng thái khác; 2–4 là vừa (một vòng 6–16 tick) |
| `loops` | không | mặc định 1 |
| `chance` | không | mặc định 1 (lần nào chủ đánh cũng theo) |
| `cooldown` | không | **thiếu thì không có cooldown riêng** (khác emote thường: 125). Bản đồ vẫn có giãn cách 1,5 s của client |
| `fx` | không cần | |

- Hướng: vẽ nhìn sang phải như mọi khung (client lật khi quay trái). Neo `ax, ay` ở chân như `stand0`, để khi đổi sang `attack`
  thú không nhảy chỗ. Thú bay: neo như `move`.
- Thú chưa có `attack`: client tự lùi về khung `jump` (thú đi) hay `move` (thú bay), không lỗi, không biến mất.

**Emote theo sự kiện** — emote nhóm `emote`, `on` liệt kê sự kiện; client chọn đều một emote hết cooldown có sự kiện đó, rồi tung
`chance`. Thêm `idle_flavor` nếu muốn emote đó cũng chạy ngẫu nhiên lúc đứng chơi (như thú gốc). **Ngoại lệ (chủ game chọn 07/12):**
`player_hit`, `player_dead` luôn chạy trạng thái tên `cry`, `player_win` (thắng trận) luôn chạy `love` hoặc `alert`, không theo `on`
và `chance` của tệp; `cry` không bao giờ tự chạy lúc đứng chơi dù ghi `idle_flavor`. Vậy thú mới cần có `cry` và `love` (hoặc
`alert`) để có phản ứng ([character-sprites.md](../app/character-sprites.md#thú-cưng-làm-lại-thêm)).

| Sự kiện | Khi nào | Gợi ý tranh |
|---|---|---|
| `player_level_up` | chủ lên cấp | mừng, nhảy cẫng |
| `player_hit` | chủ bị trúng đòn trong trận | client luôn chạy `cry` |
| `player_dead` | chủ ngã trong trận | client luôn chạy `cry` |
| `player_win` | chủ thắng trận (không ghi vào `on`) | client luôn chạy `love` hoặc `alert` |
| `pet_summon` | vừa mặc thú, hay lần đầu thấy sau khi vào game | chào, hiện ra |
| `player_chat` | chủ nói (bóng chat) | nói theo, gật gù |
| `pet_fed`, `pet_hungry` | chưa có nguồn trong bản làm lại, client bỏ | |

Gợi ý `chance` 0,3–0,35 và `cooldown` 250–1500 tick như thú gốc, để thú không múa mỗi lần.

