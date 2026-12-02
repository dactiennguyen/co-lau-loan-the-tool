-- Lật hình may mắn (crates/core/src/lucky/, docs/rules/lucky.md): số lượt đã lật trong ngày (giờ Việt Nam) cho
-- daily_max của [lucky_flip]. Ghi cùng dòng Phúc lợi trong transaction của update_player; lucky_day khác hôm nay thì
-- coi như 0 lượt, không cần việc chạy lúc 0 giờ.
ALTER TABLE character_welfare
    ADD COLUMN lucky_day   DATE,
    ADD COLUMN lucky_flips INTEGER NOT NULL DEFAULT 0 CHECK (lucky_flips >= 0);
