-- Chỉ số riêng của từng món trang bị (docs/rules/items.md#chỉ-số-riêng-từng-món): mã bốc chỉ số theo bảng [gear].
-- 0 là chỉ số cố định của bảng vật phẩm (mọi món có từ trước migration này).
ALTER TABLE bag_items       ADD COLUMN roll BIGINT NOT NULL DEFAULT 0 CHECK (roll BETWEEN 0 AND 4294967295);
ALTER TABLE equipment       ADD COLUMN roll BIGINT NOT NULL DEFAULT 0 CHECK (roll BETWEEN 0 AND 4294967295);
ALTER TABLE mail_items      ADD COLUMN roll BIGINT NOT NULL DEFAULT 0 CHECK (roll BETWEEN 0 AND 4294967295);
ALTER TABLE market_listings ADD COLUMN roll BIGINT NOT NULL DEFAULT 0 CHECK (roll BETWEEN 0 AND 4294967295);
