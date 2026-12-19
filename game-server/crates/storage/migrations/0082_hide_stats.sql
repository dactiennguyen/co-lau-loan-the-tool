-- Ẩn Chỉ Số (docs/rules/social.md#ẩn-chỉ-số).
ALTER TABLE characters ADD COLUMN hide_stats BOOLEAN NOT NULL DEFAULT false;
