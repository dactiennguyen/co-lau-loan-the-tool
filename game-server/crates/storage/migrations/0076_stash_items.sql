-- Kho đồ (docs/rules/stash.md): như bag_items (một dòng mỗi ô có đồ, giữ đủ thuộc tính của món), 30 ô mỗi nhân vật.
CREATE TABLE stash_items (
    character_id BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    slot         SMALLINT NOT NULL CHECK (slot >= 0 AND slot < 90),
    item_id      INTEGER  NOT NULL,
    qty          INTEGER  NOT NULL CHECK (qty > 0),
    durability   INTEGER  NOT NULL CHECK (durability >= 0),
    locked       BOOLEAN  NOT NULL DEFAULT false,
    plus         SMALLINT NOT NULL DEFAULT 0,
    element      SMALLINT NOT NULL DEFAULT 0,
    quality      SMALLINT NOT NULL DEFAULT 0,
    roll         BIGINT   NOT NULL DEFAULT 0 CHECK (roll BETWEEN 0 AND 4294967295),
    term         BIGINT   NOT NULL DEFAULT 0 CHECK (term >= -1),
    PRIMARY KEY (character_id, slot)
);
