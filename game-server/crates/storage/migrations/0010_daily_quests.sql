-- Nhiệm vụ hằng ngày (src/daily.rs): mỗi nhân vật một dòng. Nội dung nhiệm vụ ở [daily] của data/world.toml, không ở
-- database. `day` là ngày (giờ Việt Nam) của các lượt đã nhận: khác hôm nay thì coi như chưa nhận lượt nào, nên
-- không cần việc chạy lúc 0 giờ. Lượt đã hủy vẫn tính trong `taken`.
CREATE TABLE character_daily (
    character_id  BIGINT   PRIMARY KEY REFERENCES characters (id) ON DELETE CASCADE,
    day           DATE,
    taken         SMALLINT NOT NULL DEFAULT 0 CHECK (taken >= 0),
    quest_id      INTEGER,                                               -- nhiệm vụ đang giữ; NULL là không giữ
    quest_level   INTEGER  NOT NULL DEFAULT 0 CHECK (quest_level >= 0),  -- cấp lúc nhận: phần thưởng theo cấp này
    progress      INTEGER  NOT NULL DEFAULT 0 CHECK (progress >= 0),
    target        INTEGER  NOT NULL DEFAULT 0 CHECK (target >= 0),       -- mục tiêu, tính lúc nhận
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);
