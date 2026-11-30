-- Vật phẩm mẫu 5 (Nón lá) và 6 (Kiếm sắt) đã bỏ khỏi data/world.toml khi nạp thế giới thật: xoá khỏi túi và đồ đang mặc
-- của nhân vật cũ, để khỏi hiện "Vật phẩm #5", "Vật phẩm #6" không dùng, bán, mặc được.
DELETE FROM bag_items WHERE item_id IN (5, 6);
DELETE FROM equipment WHERE item_id IN (5, 6);
