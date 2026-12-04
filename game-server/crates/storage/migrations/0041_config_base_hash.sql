-- Báo lệch world.toml (docs/rules/admin.md#báo-lệch-worldtoml): mỗi bản sửa nhớ hash SHA-256 (hex) của JSON chuẩn mục
-- đó trong world.toml lúc lưu. Khác hash mặc định hiện tại thì world.toml đã đổi sau bản sửa (`default_changed`).
-- NULL: dòng "về mặc định", dòng sự kiện, hay dòng lưu trước migration này (không biết gốc, `base_unknown`).
ALTER TABLE config_versions ADD COLUMN base_hash TEXT;
