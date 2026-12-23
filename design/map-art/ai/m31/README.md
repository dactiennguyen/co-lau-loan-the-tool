# M31 Hỏa Diệm Sơn (cấp 210), bắt đầu 08/12

Núi lửa phía tây nam sau chuỗi Tuyết Lĩnh (khí đen cuối cùng trốn vào lòng núi lửa). Cách làm chép nguyên M30 (Codex
sửa ảnh, dáng ô bộ 3), theo phong cách chung `art-style` (07/12): đá núi lửa nâu đỏ, mặt đất cát son, cỏ khô cam, dung
nham và lửa vẽ thành mảng màu phẳng sạch (không quầng mờ), hắc diện thạch tím đen.

Mã: tileset **21**, nền xa **10063**, nền gần **10064**. Bố cục `layout_m31.py` seed 19: 40 đảo, 21 ô bậc dốc,
3 thang (cột 42 hàng 13–21, cột 57 hàng 15–19, cột 74 hàng 5–12 từ đỉnh xuống), 454 mặt đứng, 0 không tới được.

**Trạng thái 08/12 14:10:** bố cục, prompt, script xong; 15 job Codex chưa chạy được (Codex hết lượt tới 16:30).

## Chạy

1. `python3 scripts/jobs.py <work>` rồi `cd <work>/ground && python3 <scripts>/ground_scene.py` (khuôn đất).
2. `zsh scripts/job.sh <work>/<job>` cho từng job (15 job: camp forge cave gate rcamp ash flame dead bush rock lamp
   ladder bgfar bgnear ground; chạy song song được). Prompt ở `prompts/`.
3. Hậu kỳ như M30: `ground_cells.py`, `ladder_cells.py`, `objs.py`, `signs.py` (đo lại điểm trong biển trước), `bgfix.py`;
   chép kết quả vào thư mục này (`terrain.png`, `<vật>.png`, `10063.png`, `10064.png`).
4. `python3 design/map-art/m31_ai.py` → `out/21.png`, `out/10063.png`, `out/10064.png`, `out/M31.bin`, `out/M31_full.png`.

## Chỗ (ô: cột, hàng mặt đất; toạ độ server x = cột·32, y = hàng·32 cho góc trên-trái ô)

| Chỗ | Ô |
|---|---|
| Mặt đất | hàng 25 cột 0–15, 22 (19–35), 25 (39–55), 21 (60–75), 24 (79–94), 20 (99–114), 23 (118–131), 21 (134–149); đỉnh hàng 5 cột 50–76 |
| TIỀN ĐỒN 6×3 | đáy hàng 24, cột 2–7; chậu lửa cột 8 |
| Vòng xoáy từ M30 / NPC giao nhiệm vụ | mặt hàng 25, cột 3 / cột 5 (cột 3–9 không rải cây) |
| LÒ RÈN 7×5 | đáy hàng 21, cột 28–34; NPC thợ rèn mặt hàng 22 cột 19–23 (để trống) |
| Hỏa Động 5×4 | đáy hàng 20, cột 68–72; NPC mặt hàng 21 cột 60–63 (để trống) |
| HỎA MÔN 6×5 | đáy hàng 4, cột 52–57 (đỉnh); chậu lửa cột 58; làn boss mặt hàng 5 cột 59–72 (để trống); thang xuống cột 74 |
| Trại luyện võ 6×4 | đáy hàng 20, cột 143–148; NPC tỷ thí mặt hàng 21 cột 134–142 (để trống) |

Làn quái mặt đất (phẳng ≥ 12 cột, tránh thang, dốc, chỗ NPC): hàng 22 cột 24–35, hàng 25 cột 39–55, hàng 21 cột 64–75,
hàng 24 cột 79–94, hàng 20 cột 99–109 (từ cột 110 có đảo đè sát đầu), hàng 23 cột 118–131; quái thứ 7 canh đỉnh như Hàn Binh ở M30; boss hàng 5 cột 61–72.

## Đất bản 2 (08/12 tối)

Chủ game chê bản đầu giống map cũ (cỏ + đá cuội), rồi chê các bản vẽ bằng code. Bản này để Codex vẽ lại cả mảng đất theo
`prompts/terrain.txt`: không cỏ, không đá cuội, thân là khối lớn góc cạnh (M31 đá đỏ nâu có vệt dung nham, M30 khối băng).
Khuôn `in.png`/`grid.json` giữ như job `ground`; `style.png` = nhà + vật đã duyệt (không dùng đất map khác).
Cắt ô: `CLEAN_YELLOW=0 python3.13 scripts/ground_cells.py . terrain.png 640 200 690 44` rồi `ladder_cells.py`.

## Đất bản 3 chi tiết (08/12 khuya, đã duyệt)

Chủ game chê bản 2 ít chi tiết. Bản này: `prompts/terrain.txt` (cả mảng, thêm `detail.png` = đất M30 cũ để Codex theo
mật độ chi tiết) + `prompts/terrain_body.txt` (một tấm thân đất kín khung, `style.png` = cảnh vừa vẽ). Một ô thân 96 px lặp
làm lộ lưới khi đất nhiều chi tiết, nên T lấy ở vùng êm nhất của tấm thân, 3 ô biến thể ở vùng nhiều chi tiết nhất
(`BODY_SRC`, tấm thân được chỉnh màu về thân trong cảnh). Chủ game duyệt rồi bảo giảm màu chút: `TONE`.
Cắt ô: `BODY_SRC=<tấm thân> TONE=0.58,0.61 CLEAN_YELLOW=0 python3.13 scripts/ground_cells.py . terrain.png 640 200 690 44`
rồi `ladder_cells.py`.

## Đất hiện dùng (18/12)

Thay bản 3 ở trên: [Đất trải mảng lớn](../../../../docs/remake/map-art.md#đất-trải-mảng-lớn-m30-m31), dựng bằng `design/map-art/ground/ground.py`.
Chạy lại `m31_ai.py` rồi chép `out/21.png` vào game sẽ đưa đất cũ trở lại.

Từ 21/12 `M31.bin` trong `game-server/data/maps/` được sửa thẳng (đảo cột 100–103 nâng 2 hàng, đáy đảo cạnh thang), nên khác
bản `layout_m31.py` sinh ra: chạy lại bố cục cũng sẽ làm mất các chỗ này.
