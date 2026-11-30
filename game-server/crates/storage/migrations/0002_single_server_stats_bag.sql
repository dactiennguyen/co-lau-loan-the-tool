-- Chỉ một máy chủ (quyết định 29/11): bỏ server_id; mỗi tài khoản một nhân vật; tên không trùng trên cả server.
DROP INDEX characters_name_per_server;
ALTER TABLE characters DROP CONSTRAINT characters_one_per_server;
ALTER TABLE characters DROP COLUMN server_id;
ALTER TABLE characters ADD CONSTRAINT characters_one_per_account UNIQUE (username);
CREATE UNIQUE INDEX characters_name ON characters (lower(name));

-- Chỉ số đang có của nhân vật. HP/nội lực/EXP tối đa không lưu, server tính theo cấp (src/characters.rs).
ALTER TABLE characters
    ADD COLUMN exp     BIGINT  NOT NULL DEFAULT 0 CHECK (exp >= 0),
    ADD COLUMN hp      INTEGER NOT NULL DEFAULT 0 CHECK (hp >= 0),
    ADD COLUMN mp      INTEGER NOT NULL DEFAULT 0 CHECK (mp >= 0),
    ADD COLUMN xu      BIGINT  NOT NULL DEFAULT 0 CHECK (xu >= 0),
    ADD COLUMN map_id  INTEGER NOT NULL DEFAULT 1,
    ADD COLUMN x       INTEGER NOT NULL DEFAULT 200,
    ADD COLUMN y       INTEGER NOT NULL DEFAULT 300;

-- Nhân vật tạo trước migration này: đầy HP và nội lực theo công thức hiện tại.
UPDATE characters SET hp = 100 + 20 * (level - 1), mp = 50 + 10 * (level - 1);

-- Túi đồ: mỗi dòng một ô có đồ; 42 ô (0..41).
CREATE TABLE bag_items (
    character_id  BIGINT   NOT NULL REFERENCES characters (id) ON DELETE CASCADE,
    slot          SMALLINT NOT NULL CHECK (slot >= 0 AND slot < 42),
    item_id       INTEGER  NOT NULL,
    qty           INTEGER  NOT NULL CHECK (qty > 0),
    PRIMARY KEY (character_id, slot)
);
