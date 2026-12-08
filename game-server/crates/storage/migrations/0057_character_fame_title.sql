-- Danh vọng và danh hiệu của nhân vật (docs/rules/arena.md#danh-vọng, #danh-hiệu): danh vọng cộng từ thưởng Đấu Trường xếp
-- hạng; danh hiệu đang đeo là mã vật phẩm danh hiệu (0 = không có) và hạn (ms Unix).
ALTER TABLE characters ADD COLUMN fame BIGINT NOT NULL DEFAULT 0;
ALTER TABLE characters ADD COLUMN title INTEGER NOT NULL DEFAULT 0;
ALTER TABLE characters ADD COLUMN title_until BIGINT NOT NULL DEFAULT 0;
