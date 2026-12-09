-- Tiền "Lượng" của game gốc ở bản làm lại tên là "Ken" (09/12, docs/rules/shops.md#ken). Chữ nội dung game nằm trong các
-- bản sửa cấu hình đã lưu phải đổi theo world.toml: dòng menu "Đổi lượng" là chữ server so để mở Đổi Ken
-- (core::npc_menu::LUONG_LABEL), tên "Cửa hàng [Lượng]" là dòng menu của Lái Buôn và tên cửa hàng. Đổi cả dòng lịch sử,
-- để quay lại bản cũ ở trang quản trị không làm mất dòng Đổi Ken. Tên mục, tên trường (`luong`) giữ nguyên.
UPDATE config_versions
SET value = replace(replace(value::text, '"Đổi lượng"', '"Đổi Ken"'), 'Cửa hàng [Lượng]', 'Cửa hàng [Ken]')::jsonb
WHERE key IN ('npcs', 'shops')
  AND value IS NOT NULL
  AND (value::text LIKE '%"Đổi lượng"%' OR value::text LIKE '%Cửa hàng [Lượng]%');
