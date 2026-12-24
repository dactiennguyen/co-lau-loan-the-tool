# Đĩa đồng hồ lượt: đồng hồ bấm giờ

Hình `mb_clock_plate` trong trận, vẽ lại bằng Codex. Bản dùng trong game từ 24/12/2026: `out/stopwatch.png` (276×270, 3 điểm ảnh mỗi
đơn vị), đồng hồ bấm giờ vành vàng mặt xanh ngọc. Trước đó (14/12 đến 24/12) là chiêng đồng treo giá `out/gong.png` (306×237); cách làm
chiêng ở các bước 1–6 dưới đây, đồng hồ bấm giờ ở mục cuối.

Cách làm:

1. `scripts/prep_blank.py form_gong`: tạo `raw/form_gong/` với vòng vàng và mặt xanh trống trên nền hồng.
2. `scripts/job.sh raw/form_gong`: Codex vẽ giá chiêng quanh vòng. Prompt: `prompts/form_common.txt` + `prompts/form_gong.txt`.
3. `scripts/finish_big.py form_gong`: tách nền hồng, đặt tâm và cỡ theo mặt xanh của vòng, cắt về `out/form_gong.png`, ghi hộp vào `out/boxes.json`.
4. Giá dày hơn: `prompts/gong_solid.txt` sửa từ ảnh của `form_gong` (ảnh đó làm `in.png`), cột 85 px thay cho 46, xà dày thêm, mây to hơn.
   Bản cột 115 px có đai vàng bị bỏ: to quá và thêm chi tiết không có ở hình đã duyệt. `scripts/clouds.py gong_solid gong_stand 1.13` phóng
   thêm mây và đi lại viền. `prompts/gong_short.txt` hạ xà xuống cho hai dây treo ngắn lại, rồi `scripts/finish_big.py gong_short`.
5. `scripts/colours.py 6 out/gong.png`: đổi mặt chiêng từ xanh đậm sang xanh ngọc có viền tối bên trong, nâng màu bằng `fresh()` của
   `design/icon-art/tay.py`. Số vẫn dùng `mb_digits` và `mb_digits_red` của game gốc.
6. Chép sang `games/Assets/GameAssets/unclassified/mb_clock_plate.png`. Hộp hình khớp `BattleClockSpec.ArtX/ArtY/ArtW/ArtH`.

Các dạng khác đã vẽ cùng đợt (bảng xanh, khiên song kiếm, trống đồng, đài sen, trăng và mây) còn prompt ở `prompts/`.
`raw/` (ảnh Codex trả về) và các bản nháp khác trong `out/` chỉ có trên máy vẽ, không đưa vào git. Xem chung: `scripts/gallery.py`, so trong
trận: `scripts/preview_big.py`, bảng màu mặt chiêng và số: `scripts/colours.py`.

## Đồng hồ bấm giờ (24/12)

Chủ game muốn "dạng cái hình đồng hồ cách điệu". Vẽ sáu dạng cùng một cách như đợt đầu (`prep_blank.py`, `job.sh`, `finish_big.py`), mỗi
dạng một prompt `prompts/form_*.txt`: báo thức hai chuông (`form_alarm`), quả quýt (`form_pocket`), bấm giờ (`form_stopwatch`), có cánh
(`form_wing`), để bàn mái đình (`form_mantel`), bánh răng (`form_gear`). Chủ game chọn bấm giờ.

1. `scripts/finish_big.py form_stopwatch`: tách nền, đặt tâm và cỡ theo mặt đồng hồ, ghi hộp vào `out/boxes.json`.
2. `scripts/colours.py 6 out/stopwatch.png form_stopwatch`: mặt xanh ngọc có viền tối bên trong và nâng màu, như chiêng.
3. Chép sang `games/Assets/GameAssets/unclassified/mb_clock_plate.png`. Hộp hình khớp `BattleClockSpec.ArtX/ArtY/ArtW/ArtH`
   (−46, −56, 92, 90).

Lưu ý khi vẽ dạng mới: phần dưới vòng chỉ được thò xuống chừng 4 đơn vị (bàn chơi nằm ngay dưới), phần trên không cao quá 56 đơn vị
tính từ tâm vòng (mép trên màn ngang). Hai dạng để bàn và bánh răng lần đầu bị Codex dời vòng lên để lấy chỗ cho chân, phải vẽ lại
với câu dặn giữ nguyên tâm vòng. `scripts/gallery.py LAND.png OUT.png job:Tên ...` ghép các dạng lên ảnh trận; `preview_big.scene` xoá
hình đang có trong ảnh theo hộp của `IN_GAME`.
