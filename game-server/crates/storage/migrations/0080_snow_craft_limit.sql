-- Giới hạn số hộp chế cả đợt của từng loại hộp (docs/rules/snow.md#hộp-quà): trong đợt `snow_event`, hộp snow_crafted_items[i] đã
-- chế snow_crafted_counts[i] cái.
ALTER TABLE character_welfare
    ADD COLUMN snow_crafted_items  INTEGER[] NOT NULL DEFAULT '{}',
    ADD COLUMN snow_crafted_counts INTEGER[] NOT NULL DEFAULT '{}',
    ADD CONSTRAINT character_welfare_snow_crafted_len
        CHECK (cardinality(snow_crafted_items) = cardinality(snow_crafted_counts));

-- Người đang chơi dở đợt trước khi có cột này: số đã chế = số đã mở + số hộp còn giữ ở túi và Kho đồ (hộp luôn khoá nên không ở
-- chỗ khác). 823 Hộp Quà Tuyết Đỏ, 824 Hộp Quà Tuyết Xanh.
UPDATE character_welfare w
SET snow_crafted_items = c.items, snow_crafted_counts = c.counts
FROM (
    SELECT character_id, array_agg(item ORDER BY item) AS items, array_agg(n ORDER BY item) AS counts
    FROM (
        SELECT character_id, item, sum(qty)::INTEGER AS n
        FROM (
            SELECT s.character_id, o.item, o.qty
            FROM character_welfare s, unnest(s.snow_opened_items, s.snow_opened_counts) AS o(item, qty)
            UNION ALL
            SELECT character_id, item_id, qty FROM bag_items WHERE item_id IN (823, 824)
            UNION ALL
            SELECT character_id, item_id, qty FROM stash_items WHERE item_id IN (823, 824)
        ) AS boxes
        GROUP BY character_id, item
    ) AS sums
    GROUP BY character_id
) AS c
WHERE w.character_id = c.character_id AND w.snow_event > 0;
