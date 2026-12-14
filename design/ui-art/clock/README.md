# Đĩa đồng hồ lượt: chiêng đồng

Hình `mb_clock_plate` trong trận, vẽ lại bằng Codex. Bản dùng trong game: `out/gong.png` (306×258, 3 điểm ảnh mỗi đơn vị).

Cách làm:

1. `scripts/prep_blank.py form_gong`: tạo `raw/form_gong/` với vòng vàng và mặt xanh trống trên nền hồng.
2. `scripts/job.sh raw/form_gong`: Codex vẽ giá chiêng quanh vòng. Prompt: `prompts/form_common.txt` + `prompts/form_gong.txt`.
3. `scripts/finish_big.py form_gong`: tách nền hồng, đặt tâm và cỡ theo mặt xanh của vòng, cắt về `out/form_gong.png`, ghi hộp vào `out/boxes.json`.
4. `scripts/colours.py 6 out/gong.png`: đổi mặt chiêng từ xanh đậm sang xanh ngọc có viền tối bên trong. Số vẫn dùng `mb_digits` và `mb_digits_red` của game gốc.
5. Chép sang `games/Assets/GameAssets/unclassified/mb_clock_plate.png`. Hộp hình khớp `BattleClockSpec.ArtX/ArtY/ArtW/ArtH`.

Các dạng khác đã vẽ cùng đợt (bảng xanh, khiên song kiếm, trống đồng, đài sen, trăng và mây) còn prompt ở `prompts/`.
`raw/` (ảnh Codex trả về) và các bản nháp khác trong `out/` chỉ có trên máy vẽ, không đưa vào git. Xem chung: `scripts/gallery.py`, so trong
trận: `scripts/preview_big.py`, bảng màu mặt chiêng và số: `scripts/colours.py`.
