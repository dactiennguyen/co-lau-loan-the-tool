-- Thanh vàng (docs/rules/gold-bar.md): điểm của từng nhân vật, ngày nhận thưởng lần đầu gần nhất của từng tài khoản (mọi
-- nhân vật của tài khoản chung nhau), và lịch sử mọi lần đổi thưởng (chỉ trang quản trị đọc).
ALTER TABLE characters ADD COLUMN gold_bar BIGINT NOT NULL DEFAULT 0 CHECK (gold_bar >= 0);

-- Dòng này cũng là khoá của tài khoản lúc đổi thưởng (SELECT … FOR UPDATE sau khi đã khoá dòng nhân vật).
CREATE TABLE gold_bar_accounts (
    username   TEXT PRIMARY KEY REFERENCES accounts (username) ON DELETE CASCADE,
    first_day  DATE                    -- ngày (giờ Việt Nam) nhận thưởng lần đầu gần nhất; NULL: chưa lần nào
);

CREATE TABLE gold_bar_log (
    id            BIGSERIAL PRIMARY KEY,
    at            BIGINT   NOT NULL,      -- ms Unix
    username      TEXT     NOT NULL,
    character_id  BIGINT   NOT NULL,
    period_start  DATE     NOT NULL,      -- ngày đầu của kỳ (thứ Hai hay ngày 1), giờ Việt Nam
    tier          SMALLINT NOT NULL CHECK (tier IN (1, 2)),         -- core::gold_bar::Tier: 1 lần đầu, 2 các lần sau
    currency      SMALLINT NOT NULL CHECK (currency IN (0, 1, 2)),  -- 0 Xu, 1 Xu khóa, 2 Lượng
    amount        BIGINT   NOT NULL,
    cap           BIGINT   NOT NULL,      -- mức đầy đã dùng
    bar_before    BIGINT   NOT NULL,      -- điểm của thanh trước và sau lần đổi
    bar_after     BIGINT   NOT NULL
);
CREATE INDEX gold_bar_log_at ON gold_bar_log (at DESC, id DESC);
CREATE INDEX gold_bar_log_character ON gold_bar_log (character_id, at DESC);
CREATE INDEX gold_bar_log_username ON gold_bar_log (username, at DESC);
