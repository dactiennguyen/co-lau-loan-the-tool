-- Dấu hiệu chơi bằng máy (docs/rules/admin.md#cảnh-báo-bất-thường, luật fast_actions, nonstop): mỗi trận ghi có bật tự
-- động của game không và nhịp tay đo ở server (từ lúc tới lượt người chơi tới lúc nhận nước, kỹ năng, bình). Dòng cũ để
-- trống: không xét.
ALTER TABLE battle_log
    ADD COLUMN auto         BOOLEAN,            -- đang bật Tự động của game lúc trận kết thúc
    ADD COLUMN actions      INT,                -- số lần đo nhịp tay
    ADD COLUMN react_min_ms INT,                -- nhanh nhất
    ADD COLUMN react_med_ms INT,                -- trung vị
    ADD COLUMN react_sd_ms  INT;                -- độ lệch chuẩn
-- Quét cảnh báo đọc Nhật ký move_reject (bước đi bị chặn) trong khoảng.
CREATE INDEX journal_log_kind_at ON journal_log (kind, at);
