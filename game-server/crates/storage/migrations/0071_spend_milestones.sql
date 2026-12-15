-- Mốc tiêu Ken (crates/core/src/spend/, docs/rules/spend.md): đợt đang đếm (mã đợt của [spend_event]; 0 là chưa đếm đợt
-- nào), số Ken đã tiêu trong đợt, id các mốc đã nhận. Ghi cùng dòng Phúc lợi trong transaction của lần tiêu; đợt khác
-- spend_event thì coi như chưa tiêu, chưa nhận mốc nào.
ALTER TABLE character_welfare
    ADD COLUMN spend_event   BIGINT    NOT NULL DEFAULT 0 CHECK (spend_event >= 0),
    ADD COLUMN spend_total   BIGINT    NOT NULL DEFAULT 0 CHECK (spend_total >= 0),
    ADD COLUMN spend_claimed INTEGER[] NOT NULL DEFAULT '{}';

-- Tìm người còn quà chưa nhận lúc hết đợt (quét mỗi 30 giây), thống kê đợt của trang quản trị.
CREATE INDEX character_welfare_spend ON character_welfare (spend_event, spend_total DESC) WHERE spend_event > 0;
