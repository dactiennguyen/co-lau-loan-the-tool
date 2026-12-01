-- Đăng ký bằng email Gmail thay cho số điện thoại (docs/rules/accounts.md), như form đăng ký của bản Unity.
-- Tài khoản tạo trước migration này giữ nguyên giá trị cũ (số điện thoại) trong cột email.
ALTER TABLE accounts RENAME COLUMN phone TO email;
