-- Phần thưởng của Khiêu chiến tự do (docs/rules/arena.md#phần-thưởng-khiêu-chiến): mỗi trận một dòng, giữ mãi. Tiền của hai bên
-- đã trừ khỏi ví khi có dòng status 0 (đang đánh); 1 đã trả người thắng (winner_id), 2 đã hoàn cả hai.
CREATE TABLE duel_prizes (
    id          BIGSERIAL PRIMARY KEY,
    a_id        BIGINT   NOT NULL,
    b_id        BIGINT   NOT NULL,
    currency    SMALLINT NOT NULL CHECK (currency IN (0, 2)),
    stake       BIGINT   NOT NULL CHECK (stake > 0),
    fee_percent SMALLINT NOT NULL CHECK (fee_percent BETWEEN 0 AND 100),
    status      SMALLINT NOT NULL DEFAULT 0 CHECK (status IN (0, 1, 2)),
    winner_id   BIGINT,
    created_at  BIGINT   NOT NULL,
    closed_at   BIGINT
);
CREATE INDEX duel_prizes_a ON duel_prizes (a_id, created_at);
CREATE INDEX duel_prizes_b ON duel_prizes (b_id, created_at);
CREATE INDEX duel_prizes_open ON duel_prizes (id) WHERE status = 0;
