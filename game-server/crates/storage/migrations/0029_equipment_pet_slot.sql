-- Ô thú cưng (docs/rules/items.md): ô trang bị 0…6 thay cho 0…5.
ALTER TABLE equipment DROP CONSTRAINT equipment_slot_check;
ALTER TABLE equipment ADD CONSTRAINT equipment_slot_check CHECK (slot >= 0 AND slot < 7);
