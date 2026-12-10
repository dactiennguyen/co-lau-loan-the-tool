-- Khoá webhook SieuThiCode đặt trên trang quản trị (docs/rules/donate.md#webhook): một dòng. Chỉ giữ SHA-256 của khoá,
-- không giữ khoá gốc; hint là 4 ký tự cuối để người vận hành nhận ra khoá nào đang dùng. Không có dòng: dùng biến môi
-- trường GAME_PUBLIC_DONATE_SECRET nếu có.
CREATE TABLE donate_webhook_key (
    id         SMALLINT PRIMARY KEY CHECK (id = 1),
    hash       BYTEA    NOT NULL,             -- SHA-256 của khoá (32 byte)
    hint       TEXT     NOT NULL,             -- 4 ký tự cuối của khoá
    updated_at BIGINT   NOT NULL,             -- ms Unix
    updated_by TEXT     NOT NULL              -- tên tài khoản quản trị
);
