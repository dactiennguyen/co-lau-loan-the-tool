-- Thưởng mốc lượt Lật hình may mắn (crates/core/src/lucky/, docs/rules/lucky.md#thưởng-mốc): đợt đang đếm (nhận diện
-- bằng event_start của [lucky_flip], ms Unix; 0 là chưa đếm đợt nào), số lượt lật thành công trong đợt, id các mốc đã
-- gửi thư. Ghi cùng dòng Phúc lợi trong transaction của update_player, cùng lúc với thư mốc (mails, mail_keys); đợt khác
-- lucky_event thì coi như 0 lượt, chưa gửi mốc nào.
ALTER TABLE character_welfare
    ADD COLUMN lucky_event       BIGINT    NOT NULL DEFAULT 0 CHECK (lucky_event >= 0),
    ADD COLUMN lucky_event_flips INTEGER   NOT NULL DEFAULT 0 CHECK (lucky_event_flips >= 0),
    ADD COLUMN lucky_sent        INTEGER[] NOT NULL DEFAULT '{}';
