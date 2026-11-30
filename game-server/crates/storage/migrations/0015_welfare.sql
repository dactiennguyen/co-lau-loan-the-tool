-- Phúc lợi (crates/core/src/welfare/, docs/rules/welfare.md): mỗi nhân vật một dòng, đọc và ghi trong transaction của
-- update_player (khoá dòng nhân vật trước), nên một mốc không nhận được hai lần. Quà ở [welfare] của data/world.toml.
-- Không cần việc chạy lúc 0 giờ: tháng hay ngày đã lưu khác hôm nay thì coi như về 0.
CREATE TABLE character_welfare (
    character_id   BIGINT    PRIMARY KEY REFERENCES characters (id) ON DELETE CASCADE,
    checkin_month  INTEGER   NOT NULL DEFAULT 0 CHECK (checkin_month >= 0),   -- năm × 100 + tháng (giờ Việt Nam)
    checkin_days   INTEGER   NOT NULL DEFAULT 0 CHECK (checkin_days >= 0),    -- bit (ngày − 1): ngày đã điểm danh
    month_claimed  INTEGER[] NOT NULL DEFAULT '{}',                           -- mốc tháng đã nhận trong checkin_month
    level_claimed  INTEGER[] NOT NULL DEFAULT '{}',                           -- mốc thăng cấp đã nhận (một lần)
    online_day     DATE,                                                      -- ngày của online_secs, online_claimed
    online_secs    INTEGER   NOT NULL DEFAULT 0 CHECK (online_secs >= 0),     -- giây online đã cộng trong online_day
    online_claimed INTEGER[] NOT NULL DEFAULT '{}',
    updated_at     TIMESTAMPTZ NOT NULL DEFAULT now()
);
