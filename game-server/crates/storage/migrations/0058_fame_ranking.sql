-- BXH Danh vọng (tab 11, docs/rules/ranking.md): lúc danh vọng đổi lần cuối (ms Unix), để người cùng danh vọng thì ai đạt
-- trước xếp trên. Nhân vật có danh vọng từ trước giữ mốc 0 (không biết lúc đạt): cùng danh vọng thì xếp theo mã.
ALTER TABLE characters ADD COLUMN fame_reached_at BIGINT NOT NULL DEFAULT 0;

-- Cùng thứ tự với ORDER BY của top 100 và với phép đếm hạng của mình; chỉ nhân vật có danh vọng mới có tên trong tab.
CREATE INDEX characters_rank_fame ON characters (fame DESC, fame_reached_at, id) WHERE fame > 0;
