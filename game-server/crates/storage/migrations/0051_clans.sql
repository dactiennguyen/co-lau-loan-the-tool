-- Sứ quân (game-server/docs/rules/clan.md). Số 0051 vì main đã có 0049_admin_roles, 0050_search_fold; nếu lúc merge trùng thì đổi
-- tên file sang số kế tiếp (bảng mới, chỉ cần bảng characters).
--
-- Cả sứ quân (thành viên, đơn xin, nhật ký, số tuần) là một tài liệu JSON (`game_core::clan::Clan`); server giữ mọi sứ
-- quân trong bộ nhớ và ghi đè cả tài liệu sau mỗi lệnh. `clan_members` giữ luật "mỗi nhân vật một sứ quân" trong database
-- và bỏ thành viên khi nhân vật bị xoá.
CREATE TABLE clans (
    id         INT PRIMARY KEY,                      -- mã sứ quân (server cấp, lớn nhất + 1)
    name_key   TEXT   NOT NULL UNIQUE,               -- tên viết thường (không trùng tên)
    data       JSONB  NOT NULL,
    updated_at BIGINT NOT NULL                       -- ms Unix lần ghi cuối
);

CREATE TABLE clan_members (
    character_id BIGINT PRIMARY KEY REFERENCES characters (id) ON DELETE CASCADE,
    clan_id      INT NOT NULL REFERENCES clans (id) ON DELETE CASCADE
);
CREATE INDEX clan_members_clan ON clan_members (clan_id);

-- Rời sứ quân: chờ tới `until_ms` mới vào được sứ quân khác.
CREATE TABLE clan_waits (
    character_id BIGINT PRIMARY KEY REFERENCES characters (id) ON DELETE CASCADE,
    until_ms     BIGINT NOT NULL
);
