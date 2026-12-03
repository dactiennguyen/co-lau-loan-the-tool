-- Điểm năng động (crates/core/src/activity/, docs/rules/activity.md): điểm của tuần (activity_week là thứ Hai, giờ
-- Việt Nam), đã đổi Xu tuần đó chưa, và các bộ đếm trong ngày (activity_day). Ghi cùng dòng Phúc lợi trong transaction
-- của update_player; tuần hay ngày đã lưu khác hiện tại thì coi như 0, không cần việc chạy lúc 0 giờ. Số suất đã dùng
-- của một tuần là số dòng có activity_exchanged của tuần đó (index một phần bên dưới).
ALTER TABLE character_welfare
    ADD COLUMN activity_week      DATE,
    ADD COLUMN activity_points    INTEGER  NOT NULL DEFAULT 0 CHECK (activity_points >= 0),
    ADD COLUMN activity_exchanged BOOLEAN  NOT NULL DEFAULT false,
    ADD COLUMN activity_day       DATE,
    ADD COLUMN activity_quests    SMALLINT NOT NULL DEFAULT 0 CHECK (activity_quests >= 0),
    ADD COLUMN activity_wins      INTEGER  NOT NULL DEFAULT 0 CHECK (activity_wins >= 0),
    ADD COLUMN activity_boss      BOOLEAN  NOT NULL DEFAULT false;

CREATE INDEX character_welfare_activity_exchanged ON character_welfare (activity_week) WHERE activity_exchanged;
