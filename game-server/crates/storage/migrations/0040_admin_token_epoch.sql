-- Khoá tài khoản quản trị làm hết dùng hẳn mọi access token đã cấp trước đó (docs/rules/admin.md#tài-khoản-quản-trị):
-- access token mang `ep` = `token_epoch` lúc cấp; mỗi lần khoá tăng số này, nên mở khoá lại cũng không làm token cũ
-- sống lại.
ALTER TABLE admin_accounts ADD COLUMN token_epoch BIGINT NOT NULL DEFAULT 0;
