-- Mốc nạp (docs/rules/topup.md): các mốc đã nhận, mỗi chỗ của hai mảng là một cặp (mã đợt, id mốc).
ALTER TABLE character_welfare
    ADD COLUMN topup_events bigint[] DEFAULT '{}'::bigint[] NOT NULL,
    ADD COLUMN topup_ids integer[] DEFAULT '{}'::integer[] NOT NULL,
    ADD CONSTRAINT character_welfare_topup_pairs CHECK (cardinality(topup_events) = cardinality(topup_ids));
