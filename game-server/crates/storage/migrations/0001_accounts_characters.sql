-- Tài khoản: mật khẩu chỉ giữ dạng băm PBKDF2-SHA256 (hash 32 byte, salt 16 byte).
CREATE TABLE accounts (
    username    TEXT PRIMARY KEY,
    full_name   TEXT NOT NULL,
    birth_date  TEXT NOT NULL,          -- yyyy-MM-dd, như game gửi
    phone       TEXT NOT NULL,
    salt        BYTEA NOT NULL CHECK (octet_length(salt) = 16),
    hash        BYTEA NOT NULL CHECK (octet_length(hash) = 32),
    iterations  INTEGER NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Nhân vật: mỗi tài khoản một nhân vật mỗi máy chủ; tên không trùng trong một máy chủ (không phân biệt hoa thường).
CREATE TABLE characters (
    id          BIGSERIAL PRIMARY KEY,
    username    TEXT NOT NULL REFERENCES accounts (username) ON DELETE CASCADE,
    server_id   TEXT NOT NULL,
    name        TEXT NOT NULL,
    element     SMALLINT NOT NULL CHECK (element IN (1, 2, 4)),  -- 1 Hỏa, 2 Lôi, 4 Thủy
    level       INTEGER NOT NULL DEFAULT 1,
    appearance  BYTEA NOT NULL CHECK (octet_length(appearance) = 6),  -- chỉ số sáu hàng của màn tạo nhân vật
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT characters_one_per_server UNIQUE (username, server_id)
);

CREATE UNIQUE INDEX characters_name_per_server ON characters (server_id, lower(name));
