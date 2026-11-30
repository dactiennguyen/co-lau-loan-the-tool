-- Xu khóa, Lượng và thuộc tính riêng của từng món (khoá giao dịch, cấp cường hoá, hệ, phẩm chất), như game gốc
-- (docs/app/events/15-shops.md#khoá, 16-upgrade.md, 13-drops-items.md#phẩm-chất).
ALTER TABLE characters
    ADD COLUMN xu_khoa BIGINT NOT NULL DEFAULT 0 CHECK (xu_khoa >= 0),
    ADD COLUMN luong   BIGINT NOT NULL DEFAULT 0 CHECK (luong >= 0);

ALTER TABLE bag_items
    ADD COLUMN locked  BOOLEAN  NOT NULL DEFAULT false,
    ADD COLUMN plus    SMALLINT NOT NULL DEFAULT 0 CHECK (plus BETWEEN 0 AND 16),
    ADD COLUMN element SMALLINT NOT NULL DEFAULT 0 CHECK (element >= 0),
    ADD COLUMN quality SMALLINT NOT NULL DEFAULT 0 CHECK (quality BETWEEN 0 AND 3);

ALTER TABLE equipment
    ADD COLUMN locked  BOOLEAN  NOT NULL DEFAULT false,
    ADD COLUMN plus    SMALLINT NOT NULL DEFAULT 0 CHECK (plus BETWEEN 0 AND 16),
    ADD COLUMN element SMALLINT NOT NULL DEFAULT 0 CHECK (element >= 0),
    ADD COLUMN quality SMALLINT NOT NULL DEFAULT 0 CHECK (quality BETWEEN 0 AND 3);

-- Game gốc khoá đồ khi mặc lần đầu: đồ đang mặc từ trước migration này coi như đã khoá.
UPDATE equipment SET locked = true;
