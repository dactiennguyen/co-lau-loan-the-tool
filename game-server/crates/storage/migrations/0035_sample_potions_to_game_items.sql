-- Hai bình mẫu của server (1 "Bình máu nhỏ", 2 "Bình nội lực nhỏ") game gốc không có: client không có icon nên ô túi,
-- thư, Chợ trời vẽ chữ thay hình. Nhân vật tạo từ 29/11 tới 02/12 nhận mỗi loại 10 bình (start_items cũ). Đổi sang bình
-- thật của game cùng số lượng: 1 → 0 Hoàn Linh Dược, 2 → 10001 Kim Đan Dược (data/world.toml). Kiếm gỗ (3), Áo vải (4)
-- giữ nguyên. Chỉ đổi mã món; số lượng không vượt chồng 999 của bình thật (bình mẫu chồng 99).
UPDATE bag_items SET item_id = CASE item_id WHEN 1 THEN 0 ELSE 10001 END WHERE item_id IN (1, 2);
UPDATE mail_items SET item_id = CASE item_id WHEN 1 THEN 0 ELSE 10001 END WHERE item_id IN (1, 2);
UPDATE sent_mail_items SET item_id = CASE item_id WHEN 1 THEN 0 ELSE 10001 END WHERE item_id IN (1, 2);
UPDATE market_listings SET item_id = CASE item_id WHEN 1 THEN 0 ELSE 10001 END WHERE item_id IN (1, 2);
