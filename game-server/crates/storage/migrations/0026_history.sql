-- Lịch sử trận và nhận, mất đồ của người chơi (docs/rules/admin.md#lịch-sử-trận-và-đồ). Ghi theo lô từ một task
-- riêng (không làm chậm trận); giữ GAME_LOG_DAYS ngày (mặc định 60), task dọn mỗi ngày.
CREATE TABLE battle_log (
    id              BIGSERIAL PRIMARY KEY,
    at              BIGINT   NOT NULL,      -- ms Unix lúc trận kết thúc
    character_id    BIGINT   NOT NULL,
    mob_id          INT      NOT NULL,
    spawn           INT      NOT NULL,
    map             INT      NOT NULL,
    level           INT      NOT NULL,      -- cấp người chơi lúc vào trận
    mob_level       INT      NOT NULL,
    result          SMALLINT NOT NULL,      -- 1 thắng, 2 thua, 3 bỏ chạy
    turns           INT      NOT NULL,      -- số lượt của quái
    ms              BIGINT   NOT NULL,      -- thời gian trận
    exp             BIGINT   NOT NULL,      -- EXP nhận (thua: số âm là EXP mất)
    xu              BIGINT   NOT NULL,      -- Xu thưởng trận
    drops           JSONB    NOT NULL,      -- [{item, qty, quality}] thả ra đất
    rolled          BOOLEAN  NOT NULL,      -- có bốc đồ rơi (không: boss, chênh cấp); thống kê rơi chỉ tính dòng này
    drop_percent    INT      NOT NULL,      -- % tỉ lệ rơi của sự kiện lúc đó
    xu_khoa_percent INT      NOT NULL       -- % Xu khóa của sự kiện lúc đó
);
CREATE INDEX battle_log_character ON battle_log (character_id, at DESC);
CREATE INDEX battle_log_at ON battle_log (at);

CREATE TABLE item_log (
    id            BIGSERIAL PRIMARY KEY,
    at            BIGINT   NOT NULL,
    character_id  BIGINT   NOT NULL,
    item_id       INT      NOT NULL,        -- 40 Xu, 41 Xu khóa, 42 Lượng
    qty           BIGINT   NOT NULL,        -- được (+) hay mất (-)
    source        TEXT     NOT NULL,        -- battle, pickup, shop, sell, smith, mail, market, admin…
    roll          BIGINT   NOT NULL,
    quality       SMALLINT NOT NULL,
    plus          SMALLINT NOT NULL,
    balance_after BIGINT   NOT NULL
);
CREATE INDEX item_log_character ON item_log (character_id, at DESC);
CREATE INDEX item_log_at ON item_log (at);
