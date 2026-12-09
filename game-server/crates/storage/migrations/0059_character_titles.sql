-- Sổ danh hiệu của nhân vật (docs/rules/arena.md#danh-hiệu, giao thức 14): mỗi danh hiệu đang có một dòng, kể cả danh hiệu
-- đang đeo. `characters.title` vẫn là danh hiệu đang đeo (0 = không đeo) và `characters.title_until` là bản chép hạn của
-- dòng đang đeo, để dáng nhân vật và CharacterInfo không phải đọc bảng này.
CREATE TABLE character_titles (
    character_id BIGINT  NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    title        INTEGER NOT NULL CHECK (title > 0),   -- mã vật phẩm danh hiệu
    until_ms     BIGINT  NOT NULL,                     -- ms Unix; hết hạn từ lúc này
    PRIMARY KEY (character_id, title)
);

-- Danh hiệu đang có trước bản này (một danh hiệu mỗi nhân vật, migration 0057) vào sổ, còn hạn hay đã hết: dòng hết hạn
-- server tự bỏ ở lần đổi sổ kế tiếp.
INSERT INTO character_titles (character_id, title, until_ms)
SELECT id, title, title_until FROM characters WHERE title > 0;
