-- Hạn dùng của cải trang (crates/core/src/model/term.rs, docs/rules/items.md#hạn-cải-trang) đi theo món ở mọi nơi món nằm:
-- 0 vĩnh viễn, -1 đã hết hạn, 1…65535 số ngày chưa bắt đầu (đếm từ lần mặc đầu), lớn hơn là ms Unix lúc hết hạn.
ALTER TABLE bag_items       ADD COLUMN term BIGINT NOT NULL DEFAULT 0 CHECK (term >= -1);
ALTER TABLE equipment       ADD COLUMN term BIGINT NOT NULL DEFAULT 0 CHECK (term >= -1);
ALTER TABLE mail_items      ADD COLUMN term BIGINT NOT NULL DEFAULT 0 CHECK (term >= -1);
ALTER TABLE sent_mail_items ADD COLUMN term BIGINT NOT NULL DEFAULT 0 CHECK (term >= -1);
ALTER TABLE market_listings ADD COLUMN term BIGINT NOT NULL DEFAULT 0 CHECK (term >= -1);

-- Hạn của món lúc mất, để hoàn đồ trả đúng món có hạn (docs/rules/admin.md#hoàn-đồ).
ALTER TABLE item_log   ADD COLUMN term      BIGINT NOT NULL DEFAULT 0;
ALTER TABLE action_log ADD COLUMN item_term BIGINT NOT NULL DEFAULT 0;

-- Ẩn Cải Trang (docs/rules/items.md#ẩn-cải-trang).
ALTER TABLE characters ADD COLUMN hide_costume BOOLEAN NOT NULL DEFAULT false;
