-- Hoàn đồ từ lịch sử và cảnh báo bất thường (docs/rules/admin.md#hoàn-đồ, #cảnh-báo-bất-thường).

-- Đủ thông tin để tạo lại đúng món đã mất: hệ và cờ khoá (dòng cũ để trống: hoàn với không hệ, khoá).
ALTER TABLE item_log ADD COLUMN element SMALLINT, ADD COLUMN locked BOOLEAN;
-- Món làm của việc đập, mở: mã bốc chỉ số và cờ khoá lúc trước (hoàn món về cấp + trước khi tụt).
ALTER TABLE action_log ADD COLUMN item_roll BIGINT NOT NULL DEFAULT 0,
    ADD COLUMN item_locked BOOLEAN NOT NULL DEFAULT true;
-- Quét cảnh báo đọc tiền (món 40–42) trong 24 giờ gần nhất.
CREATE INDEX item_log_item_at ON item_log (item_id, at);
-- Quét cảnh báo đọc thư người chơi gửi trong khoảng (chỉ mục cũ theo người gửi); tin đã bán dùng market_sold_at của 0045.
CREATE INDEX sent_mails_at ON sent_mails (created_at);

-- Mỗi dòng lịch sử hoàn được một lần (khoá chính); thư hoàn có khoá chống trùng restore:<source>:<row_id>.
CREATE TABLE restores (
    source       TEXT    NOT NULL,          -- item (item_log), action (action_log)
    row_id       BIGINT  NOT NULL,
    character_id BIGINT  NOT NULL,
    at           BIGINT  NOT NULL,          -- ms Unix lúc hoàn
    actor        TEXT    NOT NULL,          -- tên quản trị viên
    reason       TEXT    NOT NULL,
    mail_id      BIGINT,                    -- thư đã gửi (mails.id)
    sent         JSONB   NOT NULL,          -- {items: [...], xu, xuKhoa, luong, refundCost}
    PRIMARY KEY (source, row_id)
);
CREATE INDEX restores_character ON restores (character_id, at DESC);

-- Cảnh báo bất thường: mỗi (luật, nhân vật) một cảnh báo đang mở, lần quét sau cập nhật.
CREATE TABLE alerts (
    id           BIGSERIAL PRIMARY KEY,
    rule         TEXT     NOT NULL,         -- core::alerts::AlertRule::code
    character_id BIGINT   NOT NULL,
    severity     SMALLINT NOT NULL,         -- 1 thấp, 2 vừa, 3 cao
    status       TEXT     NOT NULL,         -- new, seen, ignored
    evidence     JSONB    NOT NULL,
    first_seen   BIGINT   NOT NULL,
    last_seen    BIGINT   NOT NULL,
    hits         INT      NOT NULL DEFAULT 1,
    note         TEXT     NOT NULL DEFAULT '',
    updated_by   TEXT,
    updated_at   BIGINT
);
CREATE INDEX alerts_rule_character ON alerts (rule, character_id, id DESC);
CREATE INDEX alerts_status ON alerts (status, last_seen DESC);
CREATE INDEX alerts_last_seen ON alerts (last_seen);
