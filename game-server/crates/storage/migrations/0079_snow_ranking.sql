-- Bảng xếp hạng Người Tuyết (docs/rules/snow.md#bảng-xếp-hạng): lúc đắp lần cuối, để ai bằng khối mà đắp xong trước xếp trên
-- (0: đắp trước khi có cột này). Index theo đúng thứ tự của bảng: top 100 của một đợt không quét cả bảng.
ALTER TABLE character_welfare
    ADD COLUMN snow_built_at BIGINT NOT NULL DEFAULT 0 CHECK (snow_built_at >= 0);

CREATE INDEX character_welfare_snow_rank
    ON character_welfare (snow_event, snow_built DESC, snow_built_at, character_id)
    WHERE snow_built > 0;

-- Mốc hộp theo từng loại hộp (docs/rules/snow.md#mốc): trong đợt `snow_event`, hộp snow_opened_items[i] đã mở
-- snow_opened_counts[i] cái. snow_boxes vẫn là tổng mọi hộp.
ALTER TABLE character_welfare
    ADD COLUMN snow_opened_items  INTEGER[] NOT NULL DEFAULT '{}',
    ADD COLUMN snow_opened_counts INTEGER[] NOT NULL DEFAULT '{}',
    ADD CONSTRAINT character_welfare_snow_opened_len
        CHECK (cardinality(snow_opened_items) = cardinality(snow_opened_counts));
