-- Đấu Trường xếp hạng (game-server/docs/rules/arena.md#đấu-trường-xếp-hạng): điểm tuần của từng nhân vật, một dòng mỗi
-- nhân vật (tuần đang tính; tuần mới hay lên bậc thì server ghi đè bằng dòng mới). Tuần, ngày tính theo giờ Việt Nam
-- (game_core::arena::ranked::week_of, vn_day).
CREATE TABLE arena_standings (
    character_id BIGINT PRIMARY KEY REFERENCES characters (id) ON DELETE CASCADE,
    week         BIGINT   NOT NULL,                 -- tuần bắt đầu thứ Hai, đếm từ tuần có 1970-01-01
    bracket      SMALLINT NOT NULL,                 -- bậc 1–4 (30-50, 51-100, 101-150, 151+)
    points       INT      NOT NULL,                 -- điểm hiện tại
    best         INT      NOT NULL,                 -- điểm cao nhất tuần (BXH xếp theo đây)
    best_at      BIGINT   NOT NULL,                 -- ms Unix lúc đạt điểm cao nhất ("Đạt lúc")
    day          BIGINT   NOT NULL,                 -- ngày phiên của matches_day (số ngày từ 1970-01-01)
    matches_day  INT      NOT NULL,
    matches_week INT      NOT NULL,
    opponents    BIGINT[] NOT NULL DEFAULT '{}'     -- các đối thủ khác nhau trong tuần
);
-- BXH một bậc của một tuần.
CREATE INDEX arena_standings_board ON arena_standings (week, bracket);
