-- Lịch sử phiên boss thế giới (docs/rules/boss.md#lịch-sử-phiên; khác game gốc, chủ game chọn 08/12): mỗi phiên hết (bị
-- tiêu diệt hay tẩu thoát) ghi cả bảng, mọi bậc, mọi dòng, giữ mãi. Server ghi sau khi phiên hết, ngoài khoá boss; phiên
-- còn mở lúc server dừng thì mất. Giờ là ms Unix.
CREATE TABLE boss_sessions (
    id            BIGSERIAL PRIMARY KEY,
    spawn         INT      NOT NULL,
    session       INT      NOT NULL,                             -- số phiên của lần chạy server (đếm lại sau khởi động)
    started_at    BIGINT   NOT NULL,
    ended_at      BIGINT   NOT NULL,
    outcome       SMALLINT NOT NULL CHECK (outcome IN (1, 2)),   -- 1 bị tiêu diệt, 2 tẩu thoát
    hp            BIGINT   NOT NULL,                             -- máu còn lúc hết
    max_hp        BIGINT   NOT NULL,
    participants  INT      NOT NULL,                             -- mọi người đã vào đánh, kể cả 0 sát thương
    killer_id     BIGINT,                                        -- NULL khi tẩu thoát
    killer_name   TEXT,
    killer_tier   SMALLINT,
    killer_damage BIGINT,
    -- Ghi lại (thử lại sau lỗi database) không thành hai dòng.
    UNIQUE (spawn, started_at)
);

CREATE INDEX boss_sessions_started ON boss_sessions (started_at DESC, id DESC);
CREATE INDEX boss_sessions_spawn_started ON boss_sessions (spawn, started_at DESC, id DESC);

-- Mỗi bậc (khung cấp) của phiên, như cấu hình lúc phiên hết.
CREATE TABLE boss_session_tiers (
    session_id BIGINT   NOT NULL REFERENCES boss_sessions (id) ON DELETE CASCADE,
    tier       SMALLINT NOT NULL,
    min_level  INT      NOT NULL,
    max_level  INT      NOT NULL,                                -- 0: không giới hạn trên
    threshold  BIGINT   NOT NULL,                                -- sát thương tối thiểu để có quà tham gia
    count      INT      NOT NULL,                                -- số người đã gây sát thương trong bậc
    PRIMARY KEY (session_id, tier)
);

-- Mọi dòng của bảng (người gây sát thương > 0), hạng trong bậc. Tên và cấp như lúc vào đánh.
CREATE TABLE boss_session_rows (
    session_id   BIGINT   NOT NULL REFERENCES boss_sessions (id) ON DELETE CASCADE,
    tier         SMALLINT NOT NULL,
    rank         INT      NOT NULL,
    character_id BIGINT   NOT NULL,
    name         TEXT     NOT NULL,
    level        INT      NOT NULL,
    damage       BIGINT   NOT NULL,
    reached      BOOLEAN  NOT NULL,                              -- đủ ngưỡng quà tham gia
    PRIMARY KEY (session_id, tier, rank)
);
