-- Lượt leo Thập Nhị Ải gần nhất của nhân vật (docs/rules/trials.md): game_core::trials::Run dạng JSON, NULL là chưa leo.
ALTER TABLE character_welfare ADD COLUMN trial JSONB;
