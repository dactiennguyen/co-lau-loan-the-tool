-- Tài khoản quản trị (docs/rules/admin.md#tài-khoản-quản-trị): thay token chung, không chia vai trò.
CREATE TABLE admin_accounts (
    id                  BIGSERIAL PRIMARY KEY,
    username            TEXT    NOT NULL UNIQUE,    -- chữ thường, 3–32 ký tự [a-z0-9_.-]
    password_hash       TEXT    NOT NULL,           -- "pbkdf2_sha256$<vòng>$<muối hex>$<băm hex>", không bao giờ trả ra
    locked              BOOLEAN NOT NULL DEFAULT FALSE,
    created_at          BIGINT  NOT NULL,           -- ms Unix
    last_login_at       BIGINT,
    password_changed_at BIGINT  NOT NULL
);
