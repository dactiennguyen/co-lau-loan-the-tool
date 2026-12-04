-- Khiêu chiến tự do ở Đấu Trường (docs/rules/arena.md): số trận đã thắng, đã thua, hiện trong lời mời như game gốc
-- ("Thắng a, Thua b", DT2).
ALTER TABLE characters ADD COLUMN duel_wins INTEGER NOT NULL DEFAULT 0;
ALTER TABLE characters ADD COLUMN duel_losses INTEGER NOT NULL DEFAULT 0;
