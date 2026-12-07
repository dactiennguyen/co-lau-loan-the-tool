-- Giới hạn mua mỗi tuần của cửa hàng NPC (game-server/docs/rules/shops.md#giới-hạn-tuần; Cửa hàng Lôi Đài): số món đã mua tuần
-- này ở các dòng có `week` của [[shop]]. shop_week là thứ Hai (giờ Việt Nam) của tuần đó; khác tuần hiện tại thì coi như 0, không
-- cần việc chạy lúc 0 giờ thứ Hai. shop_bought là các bộ ba (mã cửa hàng, ô cửa hàng, số đã mua) nối liền. Ghi cùng dòng Phúc
-- lợi trong transaction của update_player (cùng lúc với túi đồ).
ALTER TABLE character_welfare
    ADD COLUMN shop_week   DATE,
    ADD COLUMN shop_bought BIGINT[] NOT NULL DEFAULT '{}';

-- Thưởng tuần Đấu Trường xếp hạng (game-server/docs/rules/arena.md#thưởng-tuần): tuần đã trả xong thư thưởng tuần. Trả bù lúc
-- server lên lại không tính lại tuần đã trả (dòng điểm có thể đã sang tuần mới, hạng tính lại sẽ khác); khoá thư
-- arena:weekly:<tuần> vẫn chặn trùng từng người.
CREATE TABLE arena_weeks_paid (
    week    BIGINT PRIMARY KEY,   -- tuần như arena_standings.week
    paid_at BIGINT NOT NULL       -- ms Unix
);
