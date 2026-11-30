-- Bạn bè (src/friends.rs, docs/rules/friends.md): kết bạn một chiều như game gốc (PL1), mỗi dòng là
-- "owner có friend trong danh sách". Xoá nhân vật thì xoá cả hai chiều.
CREATE TABLE friends (
    owner_id   BIGINT NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    friend_id  BIGINT NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    created_at BIGINT NOT NULL,                            -- ms Unix
    PRIMARY KEY (owner_id, friend_id),
    CHECK (owner_id <> friend_id)
);
