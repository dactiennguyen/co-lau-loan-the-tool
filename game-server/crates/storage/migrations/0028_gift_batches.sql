-- Lô mã quà tặng dùng một lần (docs/rules/giftcode.md#lô-mã). Mã dùng chung vẫn ở world.toml / config_versions.
CREATE TABLE gift_batches (
    id            BIGSERIAL PRIMARY KEY,
    name          TEXT    NOT NULL,
    -- GiftCode (serde JSON): quà, hạn, ngày bắt đầu, cấp; `code` là tiền tố.
    template      JSONB   NOT NULL,
    -- Mỗi nhân vật một mã của lô (khoá thư gift-batch:<id>), không thì mỗi mã một khoá.
    per_character BOOLEAN NOT NULL,
    disabled      BOOLEAN NOT NULL DEFAULT false,
    created_by    TEXT    NOT NULL,
    created_at    BIGINT  NOT NULL
);

CREATE TABLE gift_batch_codes (
    code     TEXT   PRIMARY KEY,
    batch_id BIGINT NOT NULL REFERENCES gift_batches (id) ON DELETE CASCADE,
    -- Mã nhân vật đã dùng; nhân vật bị xoá thì còn used_at, mã vẫn là đã dùng.
    used_by  BIGINT REFERENCES characters (id) ON DELETE SET NULL,
    used_at  BIGINT
);
CREATE INDEX gift_batch_codes_batch ON gift_batch_codes (batch_id, code);

-- Đếm tổng lượt của một mã (số nhân vật có khoá thư đó).
CREATE INDEX mail_keys_key ON mail_keys (dedup_key);
