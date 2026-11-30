-- Độ bền của trang bị (đang mặc và trong túi; cởi ra vẫn giữ) và x2 EXP của Tăng Kinh Nghiệm, như game gốc
-- (docs/app/events/12-skills-items.md#độ-bền, #x2-exp).
--
-- Món có từ trước migration này coi như đầy độ bền: cột tạm nhận số lớn nhất, rồi server chặn về độ bền tối đa theo
-- data/world.toml lúc nhân vật vào game (món không có độ bền thì về 0). Server luôn ghi rõ độ bền, nên bỏ DEFAULT.
ALTER TABLE equipment ADD COLUMN durability INTEGER NOT NULL DEFAULT 2147483647 CHECK (durability >= 0);
ALTER TABLE equipment ALTER COLUMN durability DROP DEFAULT;

ALTER TABLE bag_items ADD COLUMN durability INTEGER NOT NULL DEFAULT 2147483647 CHECK (durability >= 0);
ALTER TABLE bag_items ALTER COLUMN durability DROP DEFAULT;

-- x2 EXP còn hiệu lực tới lúc này (ms Unix); 0 là chưa từng dùng. Giờ trôi cả lúc offline.
ALTER TABLE characters ADD COLUMN exp_x2_until BIGINT NOT NULL DEFAULT 0 CHECK (exp_x2_until >= 0);
