-- Nhiệm vụ chính của game gốc (mã 2–13) thay cho 3 nhiệm vụ mẫu (mã 1–3), và bản đồ, NPC của game gốc thay cho bộ
-- mẫu. Tiến độ của nhiệm vụ mẫu không còn nghĩa (mã 2, 3 nay là nhiệm vụ khác): xoá, để nhân vật nhận lại từ nhiệm vụ
-- 2. Nhân vật đang đứng ở toạ độ của bản đồ mẫu thì về chỗ xuất hiện của nhân vật mới (Làng Thanh Khê).
DELETE FROM character_quests WHERE quest_id IN (1, 2, 3);
UPDATE characters SET map_id = 1, x = 90, y = 640;
