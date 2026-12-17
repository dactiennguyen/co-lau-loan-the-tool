-- Sự kiện Noel (crates/core/src/snow/, docs/rules/snow.md): đợt đang đếm (mã đợt của [snow_event]; 0 là chưa đếm đợt nào), số
-- hộp đã mở, số Khối Tuyết đã đắp, id các mốc đã nhận của hai bảng, rồi các số của ngày snow_day (giờ Việt Nam): món đã rơi ở
-- bản đồ thường và Luyện Ngục, đã nhận Hoa Tuyết phát chưa, số nhiệm vụ ngày đã thưởng, số bông đã mua. Đợt khác snow_event thì
-- coi như chưa có gì, ngày khác snow_day thì các số của ngày coi như 0.
ALTER TABLE character_welfare
    ADD COLUMN snow_event         BIGINT    NOT NULL DEFAULT 0 CHECK (snow_event >= 0),
    ADD COLUMN snow_boxes         INTEGER   NOT NULL DEFAULT 0 CHECK (snow_boxes >= 0),
    ADD COLUMN snow_built         INTEGER   NOT NULL DEFAULT 0 CHECK (snow_built >= 0),
    ADD COLUMN snow_box_claimed   INTEGER[] NOT NULL DEFAULT '{}',
    ADD COLUMN snow_build_claimed INTEGER[] NOT NULL DEFAULT '{}',
    ADD COLUMN snow_day           DATE,
    ADD COLUMN snow_map_drops     INTEGER   NOT NULL DEFAULT 0 CHECK (snow_map_drops >= 0),
    ADD COLUMN snow_ln_drops      INTEGER   NOT NULL DEFAULT 0 CHECK (snow_ln_drops >= 0),
    ADD COLUMN snow_free_taken    BOOLEAN   NOT NULL DEFAULT FALSE,
    ADD COLUMN snow_quests        INTEGER   NOT NULL DEFAULT 0 CHECK (snow_quests >= 0),
    ADD COLUMN snow_bought        INTEGER   NOT NULL DEFAULT 0 CHECK (snow_bought >= 0);

-- Tìm người còn quà chưa nhận lúc hết đợt, thống kê đợt của trang quản trị. Chỉ có mã đợt: thêm số hộp thì mỗi lần mở hộp phải
-- ghi cả index.
CREATE INDEX character_welfare_snow ON character_welfare (snow_event) WHERE snow_event > 0;
