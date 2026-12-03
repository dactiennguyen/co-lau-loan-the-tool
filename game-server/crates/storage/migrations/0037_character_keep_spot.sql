-- Quản trị viên dời chỗ nhân vật lúc offline: lần đăng nhập kế tiếp đứng đúng chỗ đó thay vì rơi từ mép trên bản đồ
-- (docs/rules/movement.md#đáy-bản-đồ-vào-bản-đồ), rồi tắt.
ALTER TABLE characters ADD COLUMN keep_spot BOOLEAN NOT NULL DEFAULT FALSE;
