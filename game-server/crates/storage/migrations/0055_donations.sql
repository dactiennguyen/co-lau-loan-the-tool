-- Ủng hộ trên trang web (docs/rules/donate.md): mỗi giao dịch ngân hàng báo về một dòng, mã giao dịch không trùng (báo
-- lại cùng giao dịch không ghi hai lần). Quà gửi bằng thư có khoá chống trùng `donate:<tx_id>`.
CREATE TABLE donations (
    id             BIGSERIAL PRIMARY KEY,
    tx_id          TEXT NOT NULL UNIQUE,
    description    TEXT NOT NULL DEFAULT '',
    amount         BIGINT NOT NULL CHECK (amount >= 0),
    incoming       BOOLEAN NOT NULL,
    -- processing, credited, no_match, no_character, below_min, disabled, outgoing, failed, ignored (core::donate)
    status         TEXT NOT NULL,
    username       TEXT,
    character_id   BIGINT,
    luong          BIGINT NOT NULL DEFAULT 0 CHECK (luong >= 0),
    bonus_percent  INTEGER NOT NULL DEFAULT 0,
    note           TEXT,
    actor          TEXT,
    created_at     BIGINT NOT NULL,
    updated_at     BIGINT NOT NULL
);

CREATE INDEX donations_created ON donations (created_at DESC, id DESC);
CREATE INDEX donations_status ON donations (status);
CREATE INDEX donations_username ON donations (username, created_at DESC);
