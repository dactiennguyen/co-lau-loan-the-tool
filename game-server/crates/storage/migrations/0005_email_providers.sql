-- Gửi email qua nhiều dịch vụ (docs/rules/recover.md#dịch-vụ-gửi-thư): Resend, Brevo, Mailtrap. Mỗi dịch vụ một dòng:
-- công tắc, key (nguyên văn, server cần để gọi dịch vụ; trang quản trị chỉ hiện vài ký tự cuối), độ ưu tiên (1 gửi trước,
-- cùng số thì chia lần lượt) và giới hạn thư mỗi ngày, mỗi tháng (0: không giới hạn). Không có dòng: tắt, chưa có key,
-- ưu tiên 1, không giới hạn. Công tắc chung và địa chỉ gửi vẫn ở `email_settings`.
CREATE TABLE email_providers (
    provider text NOT NULL,
    enabled boolean NOT NULL,
    api_key text NOT NULL,
    priority smallint NOT NULL,
    day_limit integer NOT NULL,
    month_limit integer NOT NULL,
    CONSTRAINT email_providers_pkey PRIMARY KEY (provider),
    CONSTRAINT email_providers_priority_check CHECK ((priority >= 1 AND priority <= 9)),
    CONSTRAINT email_providers_limits_check CHECK ((day_limit >= 0 AND month_limit >= 0))
);

-- Chép Resend và Brevo đang có; cùng ưu tiên 1 như cách chia lần lượt trước đây, không giới hạn.
INSERT INTO email_providers (provider, enabled, api_key, priority, day_limit, month_limit)
SELECT 'resend', resend_enabled, resend_api_key, 1, 0, 0 FROM email_settings WHERE id = 1
UNION ALL
SELECT 'brevo', brevo_enabled, brevo_api_key, 1, 0, 0 FROM email_settings WHERE id = 1;

ALTER TABLE email_settings
    DROP COLUMN resend_enabled,
    DROP COLUMN resend_api_key,
    DROP COLUMN brevo_enabled,
    DROP COLUMN brevo_api_key;

-- Số thư đã gửi được qua từng dịch vụ mỗi ngày (giờ UTC, như các dịch vụ tính hạn mức), để so với giới hạn ngày / tháng
-- và hiện trên trang quản trị. Khởi động lại thì nạp lại số của tháng hiện tại.
CREATE TABLE email_sends (
    provider text NOT NULL,
    day date NOT NULL,
    sent integer NOT NULL,
    CONSTRAINT email_sends_pkey PRIMARY KEY (provider, day)
);
