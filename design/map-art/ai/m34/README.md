# M34 Bích Hải Đảo (cấp 250, tên tạm)

Bờ biển, đảo đá, sau M33 Vạn Độc Trạch. Cách làm chép M33 (Codex sửa ảnh gốc, dáng ô bộ 3), theo `art-style`: gỗ nâu bạc
gió, rơm vàng, lá dừa xanh lá, đá xám lam ấm, cát kem, nước biển lam ngọc vẽ thành dải phẳng có bọt trắng, san hô đỏ cam;
điểm đỏ ở đèn lồng, buồm nâu đất.

Mã: tileset **25**, nền xa **10069**, nền gần **10070**. Bố cục `layout_m34.py` seed 425: 40 đảo, 29 ô bậc dốc, 3 thang
(cột 26, 92, 118), 0 không tới được; qua `MapFloorTests` (seed 727 bị bắt: rơi chéo xuyên ô dốc cột 101–102).

## Chạy

1. `python3 scripts/jobs.py <work>`, rồi `zsh scripts/job.sh <work>/<job>` cho từng job (14 job: camp herb shrine gate rcamp
   palm casu wreck bush rock lamp ladder bgfar bgnear; chạy song song 4 job một lúc). Prompt ở `prompts/`.
2. Trong `<work>`: `objs.py`, `signs.py` (điểm giữa biển đo trên `objs/`), `bgfix.py`, `ladder_cells.py ladder/out.png terrain.png`;
   chép kết quả vào thư mục này (biển có chữ: `objs/<tên>_s.png` → `<tên>.png`).
3. `python3 design/map-art/m34_ai.py` → `out/25.png`, `out/10069.png`, `out/10070.png`, `out/M34.bin`, `out/M34_full.png`.
4. Đất: chép `out/25.png` vào `design/map-art/ground/34/base.png`, chạy `python3.13 design/map-art/ground/ground.py 34 <ra>`, chép
   `<ra>/sheet.png` vào `games/Assets/GameAssets/maps/25.png`. `terrain.png` ở đây chỉ giữ dáng ô (đất M31), không lên game.

## Chỗ (ô: cột, hàng mặt đất; toạ độ server x = cột·32, y = hàng·32 cho góc trên-trái ô)

| Chỗ | Ô |
|---|---|
| Mặt đất | hàng 24 cột 0–15, 22 (18–35), 25 (39–55), 21 (60–75), 25 (80–95), 22 (99–114), 24 (117–131), 21 (135–149); đỉnh hàng 5 cột 60–86 |
| LÀNG CHÀI 6×4 | đáy hàng 23, cột 2–7; cột đèn cột 8 |
| Vòng xoáy từ M33 / NPC giao nhiệm vụ | mặt hàng 24, cột 3 / cột 5 (cột 3–9 không rải cây) |
| BẾN THUYỀN 6×4 | đáy hàng 24, cột 47–52; NPC mặt hàng 25 cột 39–45 (để trống) |
| Lăng Ông 5×5 | đáy hàng 21, cột 107–111; NPC mặt hàng 22 cột 99–105 (để trống) |
| LONG CUNG 6×4 | đáy hàng 4, cột 62–67 (đỉnh); cột đèn cột 68; làn boss mặt hàng 5 cột 69–83 (để trống) |
| Trại tỷ thí 6×4 | đáy hàng 20, cột 143–148; NPC mặt hàng 21 cột 135–142 (để trống) |
