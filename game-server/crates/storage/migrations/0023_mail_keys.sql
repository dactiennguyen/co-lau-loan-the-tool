-- Khoá chống gửi trùng của thư (mails.dedup_key) giữ lại cả khi thư bị xoá. Chỉ dựa vào chỉ mục mails_dedup thì
-- xoá thư là mất khoá: nhập lại mã quà tặng (khoá "gift:<MÃ>") sau khi nhận và xoá thư sẽ được thêm một thư quà.
-- Bộ nhớ trong RAM (MemoryStore) vốn giữ khoá mãi, bảng này cho PostgreSQL làm giống vậy.
CREATE TABLE mail_keys (
    character_id BIGINT NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    dedup_key    TEXT   NOT NULL,
    PRIMARY KEY (character_id, dedup_key)
);

INSERT INTO mail_keys (character_id, dedup_key)
SELECT character_id, dedup_key FROM mails WHERE dedup_key IS NOT NULL
ON CONFLICT DO NOTHING;
