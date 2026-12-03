-- Giờ dùng khoá chống trùng của thư (docs/rules/admin.md#thống-kê-mã-quà-tặng): lượt nhận mã quà tặng theo ngày.
-- Dòng cũ lấy giờ của thư còn giữ; thư đã xoá thì để trống (không vào biểu đồ theo ngày, vẫn đếm tổng lượt).
ALTER TABLE mail_keys ADD COLUMN at BIGINT;

UPDATE mail_keys k SET at = m.created_at
FROM mails m
WHERE m.character_id = k.character_id AND m.dedup_key = k.dedup_key;

-- Lô mã dùng một lần đã ghi giờ dùng từ đầu (gift_batch_codes.used_at).
UPDATE mail_keys k SET at = g.used_at
FROM gift_batch_codes g
WHERE k.at IS NULL AND g.used_by = k.character_id AND g.used_at IS NOT NULL
  AND (k.dedup_key = 'gift-batch:' || g.batch_id::text OR k.dedup_key = 'gift-batch:' || g.batch_id::text || ':' || g.code);

CREATE INDEX mail_keys_at ON mail_keys (at) WHERE at IS NOT NULL;
