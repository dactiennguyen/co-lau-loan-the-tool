-- Ủng hộ: đợt khuyến mại và mốc tích luỹ (docs/rules/donate.md#khuyến-mại).
-- Tên đợt khuyến mại cho `bonus_percent` của giao dịch (NULL: bậc thưởng hay không thưởng).
ALTER TABLE donations ADD COLUMN promo TEXT;

-- Quà mốc tích luỹ đã gửi: một dòng mỗi tài khoản, kỳ (`all`, `w2026-12-07`, `m2026-12`), mốc. Thư quà có khoá chống trùng
-- `donate_ms:<kỳ>:<mốc>` theo nhân vật; bảng này để trang quản trị xem.
CREATE TABLE donate_milestones (
    id            BIGSERIAL PRIMARY KEY,
    username      TEXT NOT NULL,
    character_id  BIGINT NOT NULL,
    period        TEXT NOT NULL,
    amount        BIGINT NOT NULL CHECK (amount > 0),
    luong         BIGINT NOT NULL DEFAULT 0 CHECK (luong >= 0),
    -- RewardItem dạng JSON ([mã, số lượng] hay [mã, số lượng, false]).
    items         TEXT NOT NULL DEFAULT '[]',
    tx_id         TEXT NOT NULL,
    created_at    BIGINT NOT NULL,
    UNIQUE (username, period, amount)
);

CREATE INDEX donate_milestones_created ON donate_milestones (created_at DESC, id DESC);
