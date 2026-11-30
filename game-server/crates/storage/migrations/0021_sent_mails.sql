-- Thư đã gửi (src/mail.rs, docs/rules/mail.md#gửi-thư): mỗi thư người chơi gửi cho nhau một dòng, như tab Thư đã gửi
-- của game gốc (ML1, `s2c/1281`). Thư của người nhận nằm ở `mails`; dòng này giữ bản sao để người gửi vẫn xem được
-- khi người nhận đã xoá thư. `claimed` đổi trong cùng transaction với lần người nhận nhận quà. Giờ là ms Unix.
CREATE TABLE sent_mails (
    mail_id        BIGINT  PRIMARY KEY,                    -- mã thư bên người nhận (mails.id; không khoá ngoại vì
                                                           -- thư có thể bị xoá, mã không bao giờ dùng lại)
    sender_id      BIGINT  NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    recipient_id   BIGINT  REFERENCES characters (id) ON DELETE SET NULL,
    recipient_name TEXT    NOT NULL,                       -- tên lúc gửi
    title          TEXT    NOT NULL,
    body           TEXT    NOT NULL,
    created_at     BIGINT  NOT NULL,
    claimed        BOOLEAN NOT NULL DEFAULT false
);

-- Danh sách mới trước, và đếm số thư gửi trong 24 giờ.
CREATE INDEX sent_mails_by_sender ON sent_mails (sender_id, created_at DESC);

-- Món đính kèm như lúc gửi (như mail_items).
CREATE TABLE sent_mail_items (
    mail_id    BIGINT   NOT NULL REFERENCES sent_mails (mail_id) ON DELETE CASCADE,
    pos        SMALLINT NOT NULL,
    item_id    INTEGER  NOT NULL,
    qty        INTEGER  NOT NULL CHECK (qty > 0),
    durability INTEGER  NOT NULL DEFAULT 0,
    locked     BOOLEAN  NOT NULL DEFAULT false,
    plus       SMALLINT NOT NULL DEFAULT 0 CHECK (plus BETWEEN 0 AND 16),
    element    SMALLINT NOT NULL DEFAULT 0 CHECK (element >= 0),
    quality    SMALLINT NOT NULL DEFAULT 0 CHECK (quality BETWEEN 0 AND 3),
    roll       BIGINT   NOT NULL DEFAULT 0 CHECK (roll BETWEEN 0 AND 4294967295),
    PRIMARY KEY (mail_id, pos)
);
