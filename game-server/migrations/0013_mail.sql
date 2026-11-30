-- Hòm thư (src/mail.rs), như game gốc (docs/app/events/14-npc.md#hòm-thư): mỗi thư thuộc một nhân vật, có tiêu đề,
-- nội dung, người gửi, giờ gửi, cờ đã đọc, đã nhận quà, hạn (không bắt buộc), tiền và vật phẩm. Giờ là ms Unix.
CREATE TABLE mails (
    id           BIGSERIAL PRIMARY KEY,                 -- mã thư tăng dần chung cả server (như game gốc)
    character_id BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    title        TEXT     NOT NULL,
    body         TEXT     NOT NULL,
    sender       TEXT     NOT NULL,
    created_at   BIGINT   NOT NULL,
    expires_at   BIGINT,                                -- NULL: không hết hạn (thư quà từ mã, thư Chợ trời)
    read         BOOLEAN  NOT NULL DEFAULT false,
    claimed      BOOLEAN  NOT NULL DEFAULT false,
    xu           BIGINT   NOT NULL DEFAULT 0 CHECK (xu >= 0),
    xu_khoa      BIGINT   NOT NULL DEFAULT 0 CHECK (xu_khoa >= 0),
    luong        BIGINT   NOT NULL DEFAULT 0 CHECK (luong >= 0),
    -- Khoá chống gửi trùng (quà boss: "boss:<spawn>:<giờ mở phiên>:<nhân vật>:<loại>"): gửi lại cùng khoá thì
    -- không thêm thư, nên trả quà lại sau lỗi database không bao giờ thành hai thư.
    dedup_key    TEXT
);

CREATE INDEX mails_by_character ON mails (character_id, id DESC);
CREATE UNIQUE INDEX mails_dedup ON mails (character_id, dedup_key) WHERE dedup_key IS NOT NULL;

-- Vật phẩm trong thư, như một ô túi (thuộc tính riêng như bag_items, migration 0012).
CREATE TABLE mail_items (
    mail_id    BIGINT   NOT NULL REFERENCES mails (id) ON DELETE CASCADE,
    pos        SMALLINT NOT NULL,
    item_id    INTEGER  NOT NULL,
    qty        INTEGER  NOT NULL CHECK (qty > 0),
    durability INTEGER  NOT NULL DEFAULT 0,
    locked     BOOLEAN  NOT NULL DEFAULT false,
    plus       SMALLINT NOT NULL DEFAULT 0 CHECK (plus BETWEEN 0 AND 16),
    element    SMALLINT NOT NULL DEFAULT 0 CHECK (element >= 0),
    quality    SMALLINT NOT NULL DEFAULT 0 CHECK (quality BETWEEN 0 AND 3),
    PRIMARY KEY (mail_id, pos)
);
