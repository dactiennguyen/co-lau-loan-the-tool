-- Ô cánh (docs/rules/items.md#cánh): ô trang bị 0…7 thay cho 0…6.
ALTER TABLE equipment DROP CONSTRAINT equipment_slot_check;
ALTER TABLE equipment ADD CONSTRAINT equipment_slot_check CHECK (slot >= 0 AND slot < 8);
