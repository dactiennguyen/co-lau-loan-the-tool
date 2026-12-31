# Tháp của cửa sổ Vượt Tháp

Bản chủ game chọn 30/12: 12 tầng chồng, cả tháp nằm gọn trong một khung, mỗi tầng một hình to ở giữa.

1. `guide.py`: khung bố cục (`guide.png`). `ref.png` là nhà gốc của game cắt từ bản đồ, `chon.png` là bản chủ game chọn.
2. `run.sh <lần>`: Codex vẽ theo `prompt.txt`; bản chốt là `chot.png`.
3. `install.py`: tách nền, cắt 12 tầng và bệ, ghép trời với nền cỏ, ghi vào `games/Assets/GameAssets/ui/tower`. Mép cắt phải khớp
   `HudTrialsSpec.Tower`.

Hình phủ lên ô bàn trong trận (`games/Assets/GameAssets/ui/tower/`): `brick.png` (gạch thành, tầng 11) vẽ bằng `brick.py`; `claw.png` (vuốt hổ 2 × 2 ô, tầng 7)
là tranh Codex `claw_ve.png` (lời ở `claw_prompt.txt`) qua `claw.py`: lông cam đổi thành trắng cho khỏi lẫn ô cam của Phản.

Đã bị chê: hộp cùng khuôn màu loè loẹt; tranh tả thực; tầng nối bằng thang phải cuộn mới tới nóc; dải mỏng nhiều chi tiết nhỏ.
