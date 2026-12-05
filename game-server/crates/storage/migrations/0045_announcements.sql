-- Thông báo hẹn giờ của trang quản trị (docs/rules/admin.md#thông-báo-hẹn-giờ). Server xem mỗi 10 giây, gửi ở kênh chat
-- Hệ Thống (s2c Chat kênh 2). last_slot là mốc lịch đã gửi: giữ mốc (UPDATE … WHERE last_slot < mốc) rồi mới gửi, nên
-- khởi động lại hay chạy hai server không gửi một mốc hai lần. Giờ là ms Unix.
CREATE TABLE announcements (
    id           BIGSERIAL PRIMARY KEY,
    text         TEXT     NOT NULL,
    start_at     BIGINT   NOT NULL,
    end_at       BIGINT,                                         -- chỉ khi lặp; NULL là không hết
    repeat_kind  SMALLINT NOT NULL CHECK (repeat_kind BETWEEN 0 AND 2),  -- 0 một lần, 1 mỗi N phút, 2 hằng ngày
    repeat_value INT      NOT NULL DEFAULT 0,                    -- số phút (1) hay phút trong ngày giờ Việt Nam (2)
    mail_title   TEXT,                                           -- có thì gửi thêm thư tới mọi nhân vật, một lần
    enabled      BOOLEAN  NOT NULL DEFAULT TRUE,
    last_slot    BIGINT,                                         -- mốc lịch đã gửi gần nhất
    sent_at      BIGINT,                                         -- lúc gửi thật gần nhất (cả gửi tay)
    sent_count   INT      NOT NULL DEFAULT 0,
    mailed_at    BIGINT,                                         -- lúc bắt đầu gửi thư (giữ trước khi gửi)
    created_by   TEXT     NOT NULL,
    created_at   BIGINT   NOT NULL,
    updated_by   TEXT     NOT NULL,
    updated_at   BIGINT   NOT NULL
);

-- Giá Chợ trời (GET /stats/market): các món đã bán theo lúc bán.
CREATE INDEX market_sold_at ON market_listings (closed_at) WHERE status = 1;
