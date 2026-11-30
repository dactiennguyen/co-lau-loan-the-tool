-- Bản sửa cấu hình của quản trị viên (docs/rules/admin.md#cấu-hình): mỗi lần sửa một dòng, bản đang chạy của mỗi
-- `key` là dòng mới nhất; giữ hết dòng cũ để xem lịch sử và quay lại.
CREATE TABLE config_versions (
    id      BIGSERIAL PRIMARY KEY,
    key     TEXT   NOT NULL,       -- "drop_bands", "mob_drops", "drop_quality", "shops", "luong_exchange", "events"
    value   JSONB,                 -- NULL: về mặc định world.toml
    at      BIGINT NOT NULL,       -- ms Unix
    actor   TEXT   NOT NULL,       -- như admin_audit.actor
    note    TEXT
);
CREATE INDEX config_versions_key ON config_versions (key, id DESC);
