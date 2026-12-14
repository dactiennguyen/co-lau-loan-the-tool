-- Xác minh Gmail (docs/rules/verify.md) [project đặt]. Tài khoản có từ trước là chưa xác minh; tính năng mặc định tắt
-- nên chưa ai bị hỏi.
ALTER TABLE accounts
    ADD COLUMN email_verified_at BIGINT,        -- ms Unix; NULL: chưa xác minh
    ADD COLUMN email_key         TEXT;          -- hòm Gmail đã xác minh, bỏ dấu chấm và phần sau '+' (core::verify::gmail_key)
-- Đếm số tài khoản đã xác minh bằng cùng một hòm.
CREATE INDEX accounts_email_key ON accounts (email_key) WHERE email_key IS NOT NULL;

-- Hòm Gmail của một email, cùng kết quả với core::verify::gmail_key: bỏ dấu chấm và phần sau '+'. NULL: không phải Gmail
-- (tài khoản cũ giữ số điện thoại ở cột này).
CREATE FUNCTION gmail_key(email TEXT) RETURNS TEXT LANGUAGE sql IMMUTABLE PARALLEL SAFE AS $$
    SELECT CASE WHEN lower(email) LIKE '%@gmail.com'
        THEN replace(split_part(split_part(lower(email), '@', 1), '+', 1), '.', '') || '@gmail.com' END
$$;
-- Lúc đăng ký đếm số tài khoản đã lập bằng cùng một hòm.
CREATE INDEX accounts_gmail_key ON accounts (gmail_key(email));

-- Luật đặt trên trang quản trị, một dòng; không có dòng: mặc định của core::verify::VerifyRules (tắt).
CREATE TABLE email_verify_settings (
    id         SMALLINT PRIMARY KEY CHECK (id = 1),
    rules      JSONB    NOT NULL,               -- core::verify::VerifyRules
    updated_at BIGINT   NOT NULL,               -- ms Unix
    updated_by TEXT     NOT NULL                -- tên tài khoản quản trị
);
