-- Kiểm tra thiết bị (docs/rules/device.md, crates/core/src/device/): bản báo cáo mới nhất client gửi (DeviceReport) của
-- mỗi nhân vật. Cảnh báo device_tamper, device_rooted nằm trong bảng alerts của 0046 như các luật khác.
CREATE TABLE device_reports (
    character_id BIGINT   PRIMARY KEY REFERENCES characters (id) ON DELETE CASCADE,
    platform     SMALLINT NOT NULL,           -- core::device::Platform::id (0 không rõ, 1 Android, 2 iOS, 3 Windows, 4 macOS, 5 Linux)
    flags        INTEGER  NOT NULL,           -- bit DeviceFlag thấy
    checked      INTEGER  NOT NULL,           -- bit DeviceFlag đã kiểm được
    app_version  TEXT     NOT NULL,
    model        TEXT     NOT NULL,
    os           TEXT     NOT NULL DEFAULT '', -- hệ điều hành và phiên bản client báo
    device_id    TEXT     NOT NULL DEFAULT '', -- mã máy đã băm (32 hex, client băm; server không có mã gốc), rỗng: không rõ
    evidence     TEXT[]   NOT NULL DEFAULT '{}',
    first_at     BIGINT   NOT NULL,           -- ms Unix, báo cáo đầu tiên
    at           BIGINT   NOT NULL,           -- ms Unix, báo cáo mới nhất
    reports      INTEGER  NOT NULL DEFAULT 1  -- số báo cáo đã nhận
);
CREATE INDEX device_reports_device ON device_reports (device_id) WHERE device_id <> '';

-- Máy của mỗi lần vào game: ghi từ DeviceReport đầu tiên của phiên (kể cả khi công tắc kiểm tắt). Trống: client cũ, bản
-- Editor/Development, hay chưa vào nhân vật.
ALTER TABLE login_log
    ADD COLUMN platform     SMALLINT,
    ADD COLUMN device_model TEXT,
    ADD COLUMN device_os    TEXT,
    ADD COLUMN device_id    TEXT;
CREATE INDEX login_log_device ON login_log (device_id, at DESC) WHERE device_id IS NOT NULL;
