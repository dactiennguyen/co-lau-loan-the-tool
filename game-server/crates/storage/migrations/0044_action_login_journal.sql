-- Lịch sử đập, mở; lịch sử đăng nhập; Nhật ký nhân vật (docs/rules/admin.md#lịch-sử-đập-mở, #lịch-sử-đăng-nhập,
-- #nhật-ký-nhân-vật). Ghi theo lô cùng task với battle_log, item_log (không làm chậm game); giữ GAME_LOG_DAYS ngày,
-- task dọn mỗi ngày.

-- Mỗi việc ở Pháp sư, đập trứng / mở rương, Chế tạo, Lật hình là một dòng.
CREATE TABLE action_log (
    id              BIGSERIAL PRIMARY KEY,
    at              BIGINT   NOT NULL,      -- ms Unix
    character_id    BIGINT   NOT NULL,
    kind            TEXT     NOT NULL,      -- core::history::ActionKind::code (upgrade, fuse, split, …, open, craft, lucky)
    result          TEXT     NOT NULL,      -- success, fail, downgrade
    item_id         INT      NOT NULL,      -- món làm (0: công thức ra trang bị ngẫu nhiên mà thất bại)
    slot            SMALLINT,               -- ô túi của món làm
    quality         SMALLINT NOT NULL,
    element_before  SMALLINT NOT NULL,
    element_after   SMALLINT NOT NULL,
    plus_before     SMALLINT NOT NULL,
    plus_after      SMALLINT NOT NULL,
    rate            SMALLINT,               -- % thành công thật đã dùng; NULL: việc không bốc tỉ lệ
    roll            SMALLINT,               -- số đã bốc 0..100
    xu              BIGINT   NOT NULL,      -- tiền đã trả
    xu_khoa         BIGINT   NOT NULL,
    luong           BIGINT   NOT NULL,
    materials       JSONB    NOT NULL,      -- [{item, qty, plus, quality}] đã tốn
    received        JSONB    NOT NULL,      -- [{item, qty, plus, quality}] nhận được (tiền là món 40–42)
    recipe          INT                     -- mã công thức Chế tạo
);
CREATE INDEX action_log_character ON action_log (character_id, at DESC);
CREATE INDEX action_log_at ON action_log (at);
CREATE INDEX action_log_kind ON action_log (kind, at DESC);

-- Mỗi lần đăng nhập tới bước kiểm tài khoản (và Hello bị từ chối vì giao thức). Không có mật khẩu, token.
CREATE TABLE login_log (
    id              BIGSERIAL PRIMARY KEY,
    at              BIGINT   NOT NULL,
    username        TEXT     NOT NULL,      -- đã chuẩn hoá; rỗng với Hello bị từ chối
    channel         TEXT     NOT NULL,      -- game, web
    result          TEXT     NOT NULL,      -- core::history::LoginResult::code
    ip              TEXT     NOT NULL,
    protocol        SMALLINT,               -- giao thức trong Hello (cổng game)
    session         BIGINT,                 -- mã lần đăng nhập thành công trên cổng game (ghi thêm lúc vào, lúc ra)
    character_id    BIGINT,
    character_name  TEXT,
    entered_at      BIGINT,
    ended_at        BIGINT,
    end_reason      TEXT,                   -- core::history::SessionEnd::code
    end_note        TEXT
);
CREATE INDEX login_log_username ON login_log (username, at DESC);
CREATE INDEX login_log_ip ON login_log (ip, at DESC);
CREATE INDEX login_log_at ON login_log (at);
CREATE INDEX login_log_session ON login_log (session) WHERE session IS NOT NULL;

-- Nhật ký nhân vật: lên cấp, EXP ngoài trận, nhiệm vụ, điểm tiềm năng, kỹ năng, Tẩy điểm.
CREATE TABLE journal_log (
    id              BIGSERIAL PRIMARY KEY,
    at              BIGINT   NOT NULL,
    character_id    BIGINT   NOT NULL,
    kind            TEXT     NOT NULL,      -- core::history::JournalKind::code
    source          TEXT     NOT NULL,      -- như item_log.source
    detail          JSONB    NOT NULL
);
CREATE INDEX journal_log_character ON journal_log (character_id, at DESC);
CREATE INDEX journal_log_at ON journal_log (at);
