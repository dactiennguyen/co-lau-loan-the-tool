-- Túi vải mở từng 6 ô (docs/rules/items.md#túi-vải): bag_extra luôn là bội của 6, để luật "mỗi cấp một lần theo thứ
-- tự" (crates/core/src/items expand) không gặp sức chứa lẻ như 42 + 50.
ALTER TABLE characters ADD CONSTRAINT characters_bag_extra_step CHECK (bag_extra % 6 = 0);
