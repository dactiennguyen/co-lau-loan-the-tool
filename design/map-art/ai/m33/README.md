# M33 Vạn Độc Trạch (cấp 230, tên tạm)

Đầm lầy độc trong rừng tre, sau M31 Hỏa Diệm Sơn. Cách làm chép M31 (Codex sửa ảnh gốc, dáng ô bộ 3), theo `art-style`: tre
ngọc, lá ô liu, rêu xanh xám, nước đầm xanh rêu, độc màu lam tím (không hồng), điểm đỏ ở đèn lồng.

Mã: tileset **24**, nền xa **10067**, nền gần **10068**. Bố cục `layout_m33.py` seed 463: 40 đảo, 25 ô bậc dốc, 3 thang
(cột 4, 52, 110), 453 mặt đứng, 0 không tới được.

## Chạy

1. `python3 scripts/jobs.py <work>`, rồi `zsh scripts/job.sh <work>/<job>` cho từng job (14 job: camp herb shrine gate rcamp
   bamboo swamp dead bush rock lamp ladder bgfar bgnear; chạy song song 4 job một lúc). Prompt ở `prompts/`.
2. Trong `<work>`: `objs.py`, `signs.py` (điểm giữa biển đo trên `objs/`), `bgfix.py`, `ladder_cells.py ladder/out.png terrain.png`;
   chép kết quả vào thư mục này (biển có chữ: `objs/<tên>_s.png` → `<tên>.png`).
3. `python3 design/map-art/m33_ai.py` → `out/24.png`, `out/10067.png`, `out/10068.png`, `out/M33.bin`, `out/M33_full.png`.
4. Đất: chép `out/24.png` vào `design/map-art/ground/33/base.png`, chạy `python3.13 design/map-art/ground/ground.py 33 <ra>`, chép
   `<ra>/sheet.png` vào `games/Assets/GameAssets/maps/24.png`. `terrain.png` ở đây chỉ giữ dáng ô (đất M31), không lên game.

## Chỗ (ô: cột, hàng mặt đất; toạ độ server x = cột·32, y = hàng·32 cho góc trên-trái ô)

| Chỗ | Ô |
|---|---|
| Mặt đất | hàng 24 cột 0–14, 21 (18–33), 24 (37–53), 26 (56–72), 22 (77–92), 25 (96–112), 21 (117–130), 24 (134–149); đỉnh hàng 5 cột 60–86 |
| NHÀ SÀN 6×4 | đáy hàng 23, cột 2–7; cột đèn cột 8 |
| Vòng xoáy từ M31 / NPC giao nhiệm vụ | mặt hàng 24, cột 3 / cột 5 (cột 3–9 không rải cây) |
| DƯỢC LƯ 6×4 | đáy hàng 20, cột 26–31; NPC thầy thuốc mặt hàng 21 cột 18–24 (để trống) |
| Miếu Xà Thần 5×5 | đáy hàng 21, cột 86–90; NPC mặt hàng 22 cột 77–85 (để trống) |
| ĐỘC MÔN 6×4 | đáy hàng 4, cột 62–67 (đỉnh); cột đèn cột 68; làn boss mặt hàng 5 cột 69–83 (để trống) |
| Trại tỷ thí 6×4 | đáy hàng 23, cột 143–148; NPC mặt hàng 24 cột 134–142 (để trống) |

## Đất

Chủ game chọn bản 3 (phiến đá xanh xám như tàn tích chìm, rêu rủ) trong 3 bản Codex vẽ lên ảnh cảnh. Nguồn và prompt ở
`design/map-art/ground/33/`; mép lấy bản Codex đầu (nét rêu rõ hơn). Vách đầu (đá to, phẳng, nhạt) bị chê "chưa đẹp"; chủ game chọn
vách đá ướt tối, rêu dày rủ, rễ và dây leo, nấm tím (`prompt_wall.txt`: đá to nhất 190 × 140 px vì vách lặp theo dải 288 px).
Đáy vách M33 có thuỳ chênh sâu hơn (`LO` trong `ground.py`) cho khỏi thành răng đều.

Màu: chủ game chê đá "màu AI quá, xem các map đầu". Đo đá M8, M13: xám ấm 42°, độ rực 0,12–0,17, sáng 0,36–0,58, không có mảng
tối dưới 0,25; vách Codex xanh ngọc, rực 0,55, sáng 0,25, nửa ảnh tối. `ground/33/tone.py` chỉnh `wall_codex.png`, `edge_codex.png` (bản Codex
gốc) thành `wall.png`, `edge.png` (RGBA, đã tách nền): đá về độ rực, độ sáng của đá gốc, rêu về sắc cỏ gốc, rễ và pha lê dịu bớt. Chủ game
chọn sắc đá 70° (xám ngả xanh rêu) hơn 42° (đúng sắc M8, M13). Chạy `tone.py` trước `ground.py 33`.

## Vật, thang (soát lại trước khi gộp)

- Nấm tím (`rock`, `dead`): `key` mặc định và phép thử ám hồng coi tím là nền magenta, mép nấm thành sọc lam tím răng cưa. `objs.py`
  cho hai vật này (`PURPLE`) chỉ khử magenta ở mép, `calm_purple` hạ tím neon về tím rêu, `grey_stone` đổi đá xanh lam của cụm nấm
  về xám rêu như vách.
- Thang: khung bao của thang Codex gồm cả đuôi dải vải đỏ, canh giữa theo khung thì mất cột trái. `ladder_cells.py` canh giữa theo hai
  cột, bỏ đuôi vải ngoài cột phải, `bamboo()` kéo tre xanh chanh (độ rực 0,88) về tre khô.
