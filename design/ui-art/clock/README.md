# Đĩa đồng hồ lượt: song long chầu ngọc

Hình `mb_clock_plate` trong trận, vẽ lại bằng Codex. Bản dùng trong game: `out/final_soft.png` (438×273, 3 điểm ảnh mỗi đơn vị).

Đường đi của bản cuối:

1. `raw/ridge` (rồng to, đuôi dựng lên) → `raw/tail_out` (đuôi thả xuống, hất ra ngoài) → `raw/final` (xóa mẩu thân thừa).
   Prompt ở `prompts/`; chạy `scripts/job.sh raw/<tên>`.
2. `scripts/finish_big.py final`: tách nền hồng, đặt tâm và cỡ theo mặt xanh của vòng, cắt về `out/final.png`, ghi hộp vào `out/boxes.json`.
3. `scripts/tone.py out/final.png out/final_soft.png soft`: dịu vàng, đỏ và xanh cho hợp giao diện trong trận.
4. Chép sang `games/Assets/GameAssets/unclassified/mb_clock_plate.png`. Hộp hình khớp `BattleClockSpec.ArtX/ArtY/ArtW/ArtH`.

`raw/` (ảnh Codex trả về) và các bản nháp khác trong `out/` chỉ có trên máy vẽ, không đưa vào git. Xem chung: `scripts/gallery.py`, so trong trận: `scripts/preview_big.py`.
