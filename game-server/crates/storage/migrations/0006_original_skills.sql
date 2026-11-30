-- Kỹ năng của game gốc (mã 1000–1008, 2000–2008, 4000–4008) thay cho 6 kỹ năng mẫu (mã 1–6). Kỹ năng mẫu tốn 1 điểm
-- mỗi cấp: trả lại số điểm đó rồi xoá.
UPDATE characters c
SET skill_points = c.skill_points + s.spent
FROM (
    SELECT character_id, SUM(level)::INTEGER AS spent
    FROM character_skills
    WHERE skill_id < 1000
    GROUP BY character_id
) s
WHERE c.id = s.character_id;

DELETE FROM character_skills WHERE skill_id < 1000;
