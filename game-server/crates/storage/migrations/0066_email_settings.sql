-- Gửi email qua Resend (docs/rules/recover.md): cấu hình đặt trên trang quản trị, một dòng. Khác khoá webhook ủng hộ,
-- key Resend phải giữ nguyên văn vì server dùng nó để gọi Resend; trang quản trị chỉ hiện vài ký tự cuối.
-- Không có dòng: chưa cấu hình, quên mật khẩu tắt.
CREATE TABLE email_settings (
    id         SMALLINT PRIMARY KEY CHECK (id = 1),
    enabled    BOOLEAN  NOT NULL,               -- công tắc gửi thư (quên mật khẩu)
    api_key    TEXT     NOT NULL,               -- key Resend (re_…); rỗng: chưa đặt
    sender     TEXT     NOT NULL,               -- địa chỉ gửi: no-reply@tên-miền hay Tên <no-reply@tên-miền>
    updated_at BIGINT   NOT NULL,               -- ms Unix
    updated_by TEXT     NOT NULL                -- tên tài khoản quản trị
);
