-- Nước tới sớm hơn hoạt cảnh tối thiểu client phải diễn (docs/rules/admin.md#cảnh-báo-bất-thường, luật too_early): mỗi
-- trận ghi số lần đo nhịp tay tới sớm quá too_early_margin_ms và lần sớm nhất. Dòng cũ để trống: không xét.
ALTER TABLE battle_log
    ADD COLUMN early        INT,                -- số lần tới sớm
    ADD COLUMN early_gap_ms INT;                -- lần sớm nhất: hoạt cảnh tối thiểu trừ nhịp tay
