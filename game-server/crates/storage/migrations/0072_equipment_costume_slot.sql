-- Ô cải trang (docs/rules/items.md#cải-trang): ô trang bị 0…8 thay cho 0…7. Số 0072 vì 0071 đã dành cho nhánh Mốc tiêu Ken.
ALTER TABLE equipment DROP CONSTRAINT equipment_slot_check;
ALTER TABLE equipment ADD CONSTRAINT equipment_slot_check CHECK (slot >= 0 AND slot < 9);
