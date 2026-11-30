-- Chỉ số theo công thức của game gốc (F2): bốn tiềm năng Cường Lực, Thân Pháp, Nội Lực, Thể Lực thay cho
-- Sức mạnh, Thể lực, Nội công, Phòng thủ; mỗi cấp 4 điểm tiềm năng. Ý nghĩa các điểm đã cộng đổi, nên trả lại hết.
ALTER TABLE characters RENAME COLUMN p_strength TO p_power;
ALTER TABLE characters RENAME COLUMN p_defense TO p_agility;
ALTER TABLE characters RENAME COLUMN p_energy TO p_inner;
UPDATE characters SET points = 4 * (level - 1), p_power = 0, p_agility = 0, p_inner = 0, p_vitality = 0;

-- Nội lực không giữ qua trận (vào trận là 0, hết trận là mất).
ALTER TABLE characters DROP COLUMN mp;
