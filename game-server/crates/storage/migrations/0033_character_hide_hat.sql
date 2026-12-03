-- Ẩn Nón (docs/rules/items.md#ẩn-nón): mỗi nhân vật nhớ lựa chọn, người khác cũng thấy.
ALTER TABLE characters ADD COLUMN hide_hat BOOLEAN NOT NULL DEFAULT FALSE;
