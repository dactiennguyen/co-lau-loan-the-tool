-- Bảo thạch, đục lỗ, sao (docs/rules/smith.md#bảo-thạch, docs/remake/bao-thach-impl.md mục 3): lỗ, đá đã khảm và sao
-- đi theo món. `holes` 0–6, `stars` 0–10, `gems` = 6 ô × 8 bit (ô 0 ở 8 bit thấp, mỗi ô `loại << 4 | cấp`, 0 trống).
-- Hàng cũ = 0 (món chưa đục lỗ), không cần chép dữ liệu.
ALTER TABLE bag_items
    ADD COLUMN holes smallint DEFAULT 0 NOT NULL CHECK (holes BETWEEN 0 AND 6),
    ADD COLUMN stars smallint DEFAULT 0 NOT NULL CHECK (stars BETWEEN 0 AND 10),
    ADD COLUMN gems bigint DEFAULT 0 NOT NULL;
ALTER TABLE stash_items
    ADD COLUMN holes smallint DEFAULT 0 NOT NULL CHECK (holes BETWEEN 0 AND 6),
    ADD COLUMN stars smallint DEFAULT 0 NOT NULL CHECK (stars BETWEEN 0 AND 10),
    ADD COLUMN gems bigint DEFAULT 0 NOT NULL;
ALTER TABLE equipment
    ADD COLUMN holes smallint DEFAULT 0 NOT NULL CHECK (holes BETWEEN 0 AND 6),
    ADD COLUMN stars smallint DEFAULT 0 NOT NULL CHECK (stars BETWEEN 0 AND 10),
    ADD COLUMN gems bigint DEFAULT 0 NOT NULL;
ALTER TABLE mail_items
    ADD COLUMN holes smallint DEFAULT 0 NOT NULL CHECK (holes BETWEEN 0 AND 6),
    ADD COLUMN stars smallint DEFAULT 0 NOT NULL CHECK (stars BETWEEN 0 AND 10),
    ADD COLUMN gems bigint DEFAULT 0 NOT NULL;
ALTER TABLE sent_mail_items
    ADD COLUMN holes smallint DEFAULT 0 NOT NULL CHECK (holes BETWEEN 0 AND 6),
    ADD COLUMN stars smallint DEFAULT 0 NOT NULL CHECK (stars BETWEEN 0 AND 10),
    ADD COLUMN gems bigint DEFAULT 0 NOT NULL;
ALTER TABLE market_listings
    ADD COLUMN holes smallint DEFAULT 0 NOT NULL CHECK (holes BETWEEN 0 AND 6),
    ADD COLUMN stars smallint DEFAULT 0 NOT NULL CHECK (stars BETWEEN 0 AND 10),
    ADD COLUMN gems bigint DEFAULT 0 NOT NULL;
-- Nhật ký giữ đá để Khôi phục hoàn đúng món: một số `Gems::to_i64` (ô như `gems`, số lỗ ở bit 48–55, số sao ở bit 56–63).
ALTER TABLE item_log ADD COLUMN item_gems bigint DEFAULT 0 NOT NULL;
ALTER TABLE action_log ADD COLUMN item_gems bigint DEFAULT 0 NOT NULL;
