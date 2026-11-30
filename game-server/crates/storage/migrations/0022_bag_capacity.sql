-- Túi vải (docs/rules/items.md#túi-vải): mỗi nhân vật có sức chứa túi riêng = 42 + bag_extra, tối đa 90 ô
-- (Túi vải cấp 1…5, mỗi lần +6 ô). Nhân vật có trước giữ 42 ô.
ALTER TABLE characters
    ADD COLUMN bag_extra SMALLINT NOT NULL DEFAULT 0 CHECK (bag_extra BETWEEN 0 AND 48);

-- Ô túi 0…89 thay cho 0…41.
ALTER TABLE bag_items DROP CONSTRAINT bag_items_slot_check;
ALTER TABLE bag_items ADD CONSTRAINT bag_items_slot_check CHECK (slot >= 0 AND slot < 90);
