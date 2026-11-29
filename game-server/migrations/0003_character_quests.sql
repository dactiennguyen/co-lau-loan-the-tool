-- Tiến độ nhiệm vụ của nhân vật. Nội dung nhiệm vụ ở data/quests.toml, không ở database.
CREATE TABLE character_quests (
    character_id  BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    quest_id      INTEGER  NOT NULL,
    step          SMALLINT NOT NULL CHECK (step >= 0),    -- bước đang làm; bằng số bước là chờ nhận thưởng
    progress      INTEGER  NOT NULL DEFAULT 0 CHECK (progress >= 0),
    done          BOOLEAN  NOT NULL DEFAULT false,
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (character_id, quest_id)
);
