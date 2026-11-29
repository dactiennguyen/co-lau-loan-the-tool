-- Điểm tiềm năng (chưa cộng và đã cộng vào 4 chỉ số), điểm kỹ năng.
ALTER TABLE characters
    ADD COLUMN points        INTEGER  NOT NULL DEFAULT 0 CHECK (points >= 0),
    ADD COLUMN skill_points  INTEGER  NOT NULL DEFAULT 0 CHECK (skill_points >= 0),
    ADD COLUMN p_strength    SMALLINT NOT NULL DEFAULT 0 CHECK (p_strength >= 0),
    ADD COLUMN p_vitality    SMALLINT NOT NULL DEFAULT 0 CHECK (p_vitality >= 0),
    ADD COLUMN p_energy      SMALLINT NOT NULL DEFAULT 0 CHECK (p_energy >= 0),
    ADD COLUMN p_defense     SMALLINT NOT NULL DEFAULT 0 CHECK (p_defense >= 0);

-- Nhân vật có trước migration này: điểm của các cấp đã lên (5 tiềm năng, 1 kỹ năng mỗi cấp, như mặc định).
UPDATE characters SET points = 5 * (level - 1), skill_points = level - 1;

-- Đồ đang mặc: mỗi ô (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền) một món.
CREATE TABLE equipment (
    character_id  BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    slot          SMALLINT NOT NULL CHECK (slot >= 0 AND slot < 6),
    item_id       INTEGER  NOT NULL,
    PRIMARY KEY (character_id, slot)
);

-- Kỹ năng đã học và cấp.
CREATE TABLE character_skills (
    character_id  BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    skill_id      INTEGER  NOT NULL,
    level         SMALLINT NOT NULL CHECK (level > 0),
    PRIMARY KEY (character_id, skill_id)
);
