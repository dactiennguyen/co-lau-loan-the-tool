Script đã chạy khi vẽ M16 (05/12, bản vector sạch), trong một thư mục làm việc có `in.png` / `out.png` (Codex) cho từng vật:
`refs.py` (ảnh gốc làm mẫu), `job.sh <thư mục>` (prompt `../prompts/common.txt` + mô tả → Codex), `objs.py` (hậu kỳ vật,
dùng `../../../postfix.py` chép thành `fix.py` cạnh nó: tách nền, cỡ game, `tone` một đường cong cho cả ảnh, khử viền),
`signs.py` (viết tên lên biển), `terrain.py` (ô đất: alpha gốc, mép ô qua bảng màu, ô 22, cỏ về xanh cốm),
`bgfix.py` (nền lặp ngang). Ảnh Codex gốc không lưu trong repo; kết quả đã hậu kỳ nằm ở `ai/m16/`.
Không dùng `match` / `colour_lines` cho bản vector: hai bước đó ánh xạ từng pixel nên mảng phẳng vỡ thành hạt (nhìn ra AI).
