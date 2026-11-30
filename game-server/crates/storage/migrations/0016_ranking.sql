-- Bảng xếp hạng (src/ranking.rs, docs/rules/ranking.md): hoà điểm thì ai đạt trước xếp trên, nên mỗi nhân vật
-- giữ lúc đạt cấp hiện tại và lúc tổng cấp cường hoá đồ đang mặc đổi lần cuối (ms Unix). Tổng cấp cường hoá
-- (equip_plus) chép từ bảng equipment mỗi khi đồ đang mặc đổi, để xếp hạng chỉ đọc một bảng và dùng index.
ALTER TABLE characters
    ADD COLUMN level_reached_at BIGINT  NOT NULL DEFAULT 0,
    ADD COLUMN equip_plus       INTEGER NOT NULL DEFAULT 0 CHECK (equip_plus >= 0),
    ADD COLUMN plus_reached_at  BIGINT  NOT NULL DEFAULT 0;

-- Nhân vật có từ trước: không biết lúc lên cấp, lấy lúc tạo nhân vật.
UPDATE characters c
SET level_reached_at = floor(extract(epoch FROM c.created_at) * 1000)::bigint,
    equip_plus = coalesce((SELECT sum(e.plus) FROM equipment e WHERE e.character_id = c.id), 0),
    plus_reached_at = floor(extract(epoch FROM c.created_at) * 1000)::bigint;

-- Nhân vật mới: đạt cấp 1 lúc tạo.
ALTER TABLE characters
    ALTER COLUMN level_reached_at SET DEFAULT floor(extract(epoch FROM clock_timestamp()) * 1000)::bigint;

-- Cùng thứ tự với ORDER BY của top 100 và với phép đếm hạng của mình.
CREATE INDEX characters_rank_level ON characters (level DESC, level_reached_at, id);
CREATE INDEX characters_rank_element ON characters (element, level DESC, level_reached_at, id);
CREATE INDEX characters_rank_plus ON characters (equip_plus DESC, plus_reached_at, id) WHERE equip_plus > 0;
