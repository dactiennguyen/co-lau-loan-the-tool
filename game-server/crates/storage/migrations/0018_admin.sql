-- API quản trị (docs/rules/admin.md): lịch sử thao tác, khoá tài khoản, gỡ tin Chợ trời.
CREATE TABLE admin_audit (
    id      BIGSERIAL PRIMARY KEY,
    at      BIGINT NOT NULL,            -- ms Unix
    actor   TEXT   NOT NULL,            -- "token", "session:<8 ký tự đầu sha256 mã phiên>"
    action  TEXT   NOT NULL,            -- "mail.send", "player.kick", "account.lock", ...
    target  TEXT,                       -- "character:123", "account:abc", "listing:9"
    request JSONB  NOT NULL,            -- thân request đã bỏ trường nhạy cảm
    result  JSONB,                      -- kết quả, hay lỗi
    ok      BOOLEAN NOT NULL
);

ALTER TABLE accounts
    ADD COLUMN locked_until BIGINT,     -- NULL: không khoá; ms Unix; 9223372036854775807: vĩnh viễn
    ADD COLUMN lock_reason  TEXT;

-- 4: quản trị viên gỡ tin, món trả về hòm thư người bán.
ALTER TABLE market_listings DROP CONSTRAINT market_listings_status_check;
ALTER TABLE market_listings ADD CONSTRAINT market_listings_status_check CHECK (status BETWEEN 0 AND 4);

CREATE INDEX characters_lower_username ON characters (lower(username) text_pattern_ops);
CREATE INDEX characters_lower_name ON characters (lower(name) text_pattern_ops);
