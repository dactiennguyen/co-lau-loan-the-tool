# M30 Tuyết Lĩnh (cấp 190), vẽ 08/12

Núi tuyết phương bắc sau chuỗi Thiên Ấn. Cách làm như M17 bản 2 (Codex sửa ảnh, dáng ô bộ 3), theo phong cách chung
`art-style` (07/12). Ảnh vào là vật đã duyệt của M17/M16 (cùng kiểu vẽ), nền là lớp gốc 10040 / 10039. Ảnh Codex gốc
không lưu trong repo; kết quả đã hậu kỳ nằm ở đây.

Chạy lại: `python3 design/map-art/m30_ai.py` → `out/20.png`, `out/10061.png`, `out/10062.png`, `out/M30.bin`, `out/M30_full.png`.

Mã: tileset **20** (768×2784, mã ô tới 225), nền xa **10061**, nền gần **10062**. Bố cục `layout_m30.py` seed 352: 40 đảo,
17 ô bậc dốc, 2 thang (cột 12, cột 115), 33 vật rải, `check_reach.py M30`: 400 mặt đứng, 0 không tới được.

## Script (`scripts/`, chạy trong một thư mục làm việc)

1. `jobs.py <thư mục>`: dựng in.png + prompt.txt cho 16 job (nhà, cây, nền, thang, đất); `job.sh <thư mục job>` chạy Codex.
   Prompt ở `prompts/` (`common.txt` = câu STYLE của art-style + luật vector sạch; nhà thêm `house_rules.txt`).
2. Đất: `ground_scene.py` (khuôn màu tuyết / đá băng) → Codex (`terrain.txt`, kèm `style.png` = đất M17 làm mẫu cách vẽ)
   → `ground_cells.py . terrain.png 640 200 576 44` → `ladder_cells.py ../ladder/out.png terrain.png`.
   Khác M17: không chỉnh tông (S_TARGET None), xoá mảng tuyết đọng trong thân đá (lặp theo ô thành hàng đều), lần đầu Codex
   vẽ đá quá to (ô thân ghép lộ đường cắt răng cưa): prompt thêm "đá nhỏ 45–75 px".
3. Vật: `objs.py` (tách magenta, viền ngoài liền 3 px ở cỡ Codex trước khi thu, chỉ khử pixel ám hồng, S tối đa 0.55,
   KHÔNG `soft_lines`: nét Codex ở đây không đen, soft_lines + defringe gốc làm viền tuyết đứt thành chấm), `signs.py`.
   Bụi và đá băng lần đầu Codex trả nền đen có quầng sáng: prompt thêm dòng "nền magenta, không quầng".
4. Nền: `bgfix.py` (lặp ngang 160 px, lớp gần cắt thẳng ở hàng 312, 160 px trên cùng pha sang màu đáy lớp xa).

## Chỗ (ô: cột, hàng mặt đất; toạ độ server x = cột·32, y = hàng·32 cho góc trên-trái ô)

| Chỗ | Ô |
|---|---|
| Mặt đất | hàng 26 cột 0–16, 24 (19–34), 21 (38–52), 19 (55–72), 22 (76–92), 24 (95–110), 21 (114–128), 25 (133–149); đỉnh hàng 5 cột 96–122 |
| TRẠM BIÊN 6×3 | đáy hàng 25, cột 2–7; cột đèn lồng cột 8 |
| Vòng xoáy từ M17 / NPC giao nhiệm vụ | mặt hàng 26, cột 3 / cột 5 (cột 3–9 không rải cây) |
| HÀN SƠN TỰ 7×5 | đáy hàng 23, cột 25–31 |
| Trại thợ săn 6×3 | đáy hàng 18, cột 58–63; NPC cao nguyên mặt hàng 19 cột 64–71 (để trống) |
| Băng Động 5×4 | đáy hàng 21, cột 84–88 |
| BĂNG MÔN 6×5 | đáy hàng 4, cột 98–103 (đỉnh); cột đèn cột 104; làn boss mặt hàng 5 cột 105–117 (để trống) |
| Trại luyện binh 6×4 | đáy hàng 24, cột 142–147; NPC tỷ thí mặt hàng 25 cột 133–141 (để trống) |

Làn quái đề xuất (mặt đất phẳng, tránh thang, dốc, chỗ NPC): hàng 24 cột 20–29, hàng 21 cột 40–49, hàng 19 cột 55–62,
hàng 22 cột 77–86, hàng 24 cột 97–106, hàng 21 cột 117–126, hàng 25 cột 142–149; boss: hàng 5 cột 107–116.
