-- Số liệu vận hành (docs/rules/admin.md#số-liệu-vận-hành).
-- player_days: mỗi tài khoản một dòng mỗi ngày (giờ Việt Nam) có đăng ký (signup) hay vào game (active).
CREATE TABLE player_days (
    day       DATE NOT NULL,
    username  TEXT NOT NULL REFERENCES accounts (username) ON DELETE CASCADE,
    signup    BOOLEAN NOT NULL DEFAULT FALSE,
    active    BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (day, username)
);

CREATE INDEX player_days_signup ON player_days (day) WHERE signup;

-- Tài khoản có trước bảng này: ngày đăng ký lấy từ accounts.created_at.
INSERT INTO player_days (day, username, signup)
SELECT (created_at AT TIME ZONE 'Asia/Ho_Chi_Minh')::date, username, TRUE FROM accounts
ON CONFLICT DO NOTHING;

-- Số người online, mẫu mỗi 5 phút (at = ms Unix); giữ 90 ngày.
CREATE TABLE online_samples (
    at      BIGINT PRIMARY KEY,
    online  INTEGER NOT NULL CHECK (online >= 0)
);
