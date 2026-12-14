-- Đổi điểm năng động lấy vật phẩm (crates/core/src/activity/, docs/rules/activity.md#đổi-vật-phẩm): điểm đã tiêu trong
-- tuần activity_week (còn để đổi = activity_points − activity_spent) và số lần đã đổi từng dòng [[activity.items]] trong tuần
-- đó, theo mã món: activity_items[i] đổi activity_item_counts[i] lần. Ghi cùng dòng Phúc lợi trong transaction của
-- update_player; tuần đã lưu khác hiện tại thì coi như 0. Suất đã dùng của một dòng trong một tuần là tổng số lần của món
-- đó ở các dòng có activity_week của tuần đó (index một phần bên dưới).
ALTER TABLE character_welfare
    ADD COLUMN activity_spent       INTEGER   NOT NULL DEFAULT 0 CHECK (activity_spent >= 0),
    ADD COLUMN activity_items       INTEGER[] NOT NULL DEFAULT '{}',
    ADD COLUMN activity_item_counts INTEGER[] NOT NULL DEFAULT '{}',
    ADD CONSTRAINT character_welfare_activity_items_len
        CHECK (cardinality(activity_items) = cardinality(activity_item_counts));

CREATE INDEX character_welfare_activity_items ON character_welfare (activity_week)
    WHERE cardinality(activity_items) > 0;
