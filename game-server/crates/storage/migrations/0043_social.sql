-- Chặn chat và báo cáo người chơi khác (src/social.rs, docs/rules/social.md). Chặn chỉ là danh sách: client tự ẩn tin
-- của người bị chặn (như game gốc, MN2). Xoá nhân vật thì xoá cả hai chiều.
CREATE TABLE chat_blocks (
    owner_id   BIGINT NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    blocked_id BIGINT NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    created_at BIGINT NOT NULL,                            -- ms Unix
    PRIMARY KEY (owner_id, blocked_id),
    CHECK (owner_id <> blocked_id)
);

-- Một dòng cho mỗi cặp người báo, người bị báo: báo lại thì đổi lý do và giờ, tăng `times`.
-- reason: 0 Khác, 1 Spam, 2 Xúc phạm, 3 Lừa đảo (mã của game gốc, c2s/1285).
CREATE TABLE reports (
    reporter_id BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    target_id   BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    reason      SMALLINT NOT NULL CHECK (reason BETWEEN 0 AND 3),
    times       INTEGER  NOT NULL DEFAULT 1,
    created_at  BIGINT   NOT NULL,                         -- ms Unix, lần báo đầu
    updated_at  BIGINT   NOT NULL,                         -- ms Unix, lần báo gần nhất
    PRIMARY KEY (reporter_id, target_id),
    CHECK (reporter_id <> target_id)
);

CREATE INDEX reports_updated_at ON reports (updated_at DESC);
