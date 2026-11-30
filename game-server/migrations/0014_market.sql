-- Chợ trời (src/market.rs), như Ngọc Nga của game gốc (docs/app/events/14-npc.md#ngọc-nga). Mỗi dòng một lần đăng
-- bán; dòng không bị xoá khi bán được, thu hồi hay hết hạn (status đổi), để còn tra lại. Giờ là ms Unix.
CREATE TABLE market_listings (
    id          BIGSERIAL PRIMARY KEY,
    seller_id   BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    seller_name TEXT     NOT NULL,                      -- tên lúc đăng
    category    SMALLINT NOT NULL CHECK (category BETWEEN 0 AND 8),
    item_id     INTEGER  NOT NULL,
    qty         INTEGER  NOT NULL CHECK (qty > 0),
    durability  INTEGER  NOT NULL DEFAULT 0,
    plus        SMALLINT NOT NULL DEFAULT 0 CHECK (plus BETWEEN 0 AND 16),
    element     SMALLINT NOT NULL DEFAULT 0 CHECK (element >= 0),
    quality     SMALLINT NOT NULL DEFAULT 0 CHECK (quality BETWEEN 0 AND 3),
    price       BIGINT   NOT NULL CHECK (price > 0),    -- giá cả lần đăng (Xu), không phải giá mỗi cái
    listed_at   BIGINT   NOT NULL,
    expires_at  BIGINT   NOT NULL,
    status      SMALLINT NOT NULL DEFAULT 0 CHECK (status BETWEEN 0 AND 3),  -- 0 đang bán, 1 đã bán, 2 thu hồi, 3 hết hạn
    buyer_id    BIGINT   REFERENCES characters (id) ON DELETE SET NULL,
    closed_at   BIGINT
);

CREATE INDEX market_open_by_category ON market_listings (category, id DESC) WHERE status = 0;
CREATE INDEX market_open_by_seller ON market_listings (seller_id, id DESC) WHERE status = 0;
CREATE INDEX market_open_by_expiry ON market_listings (expires_at) WHERE status = 0;
