-- Refresh token của trang quản trị (docs/rules/admin.md#đăng-nhập): access token là JWT 15 phút, refresh token ngẫu nhiên
-- nằm trong cookie HttpOnly, ở đây chỉ giữ băm sha256. Mỗi lần làm mới thì đổi token mới cùng `family` (một lần đăng
-- nhập); token đã dùng mà bị dùng lại sau thời gian ân hạn thì xoá cả family (token bị lộ).
CREATE TABLE admin_refresh_tokens (
    id          BIGSERIAL PRIMARY KEY,
    account_id  BIGINT NOT NULL REFERENCES admin_accounts (id) ON DELETE CASCADE,
    family      TEXT   NOT NULL,           -- 32 byte ngẫu nhiên hex, là `sid` trong access token
    token_hash  TEXT   NOT NULL UNIQUE,    -- sha256 hex của token, không giữ token
    created_at  BIGINT NOT NULL,           -- ms Unix
    expires_at  BIGINT NOT NULL,
    used_at     BIGINT                     -- đã đổi lấy token mới lúc nào
);
CREATE INDEX admin_refresh_tokens_account ON admin_refresh_tokens (account_id);
CREATE INDEX admin_refresh_tokens_family ON admin_refresh_tokens (family);
