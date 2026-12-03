-- Giờ tự động đánh quái (crates/core/src/auto/, docs/rules/auto.md): giờ của Bùa Tự Động còn lại và giờ miễn phí đã dùng
-- trong ngày (giờ Việt Nam). Ghi cùng dòng Phúc lợi trong transaction của update_player; auto_day khác hôm nay thì coi
-- như chưa dùng miễn phí, không cần việc chạy lúc 0 giờ.
ALTER TABLE character_welfare
    ADD COLUMN auto_bought_ms    BIGINT NOT NULL DEFAULT 0 CHECK (auto_bought_ms >= 0),
    ADD COLUMN auto_day          DATE,
    ADD COLUMN auto_free_used_ms BIGINT NOT NULL DEFAULT 0 CHECK (auto_free_used_ms >= 0);
