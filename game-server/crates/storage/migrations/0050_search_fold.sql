-- Tìm không dấu ở trang quản trị (docs/rules/admin.md#tìm-không-dấu): `admin_fold` hạ chữ thường và bỏ dấu tiếng Việt,
-- cùng bảng chữ với `game_core::common::text::{FROM, TO}` (test `migration_uses_the_same_tables` so hai chuỗi). Chữ hoa
-- có dấu cũng nằm trong bảng vì `lower()` của database chạy locale C không hạ được chữ ngoài ASCII.
-- Dấu rời (dạng NFD, U+0300–U+036F) bỏ trước, như `fold`.
CREATE FUNCTION admin_fold(t text) RETURNS text LANGUAGE sql IMMUTABLE PARALLEL SAFE AS $$
    SELECT translate(regexp_replace(lower(t), E'[\u0300-\u036f]', '', 'g'), 'àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐ', 'aaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd')
$$;

-- Ô tìm người chơi (tiền tố tên đăng nhập, tên nhân vật): chỉ mục theo chữ không dấu thay chỉ mục chữ thường của 0018.
DROP INDEX IF EXISTS characters_lower_username;
DROP INDEX IF EXISTS characters_lower_name;
CREATE INDEX characters_fold_username ON characters (admin_fold(username) text_pattern_ops);
CREATE INDEX characters_fold_name ON characters (admin_fold(name) text_pattern_ops);
