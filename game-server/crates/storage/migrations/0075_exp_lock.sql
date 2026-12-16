-- Ẩn Binh Phù (docs/rules/items.md#khoá-exp): không nhận EXP khi đánh tới lúc này (ms Unix); 0 là chưa từng dùng. Giờ trôi cả lúc offline.
ALTER TABLE characters ADD COLUMN exp_lock_until BIGINT NOT NULL DEFAULT 0 CHECK (exp_lock_until >= 0);
