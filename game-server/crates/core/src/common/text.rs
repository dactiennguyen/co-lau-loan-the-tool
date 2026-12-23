//! Chữ không dấu để tìm (docs/rules/admin.md#tìm-không-dấu): ô tìm của trang quản trị so tên, tên đăng nhập không phân
//! biệt hoa thường và dấu tiếng Việt. PostgreSQL dùng hàm `admin_fold` (migration 0050) cùng bảng chữ với `FROM`, `TO`.

/// Chữ có dấu tiếng Việt (thường rồi hoa), cùng thứ tự với `TO`. Migration 0050 chép đúng hai chuỗi này vào `translate()`.
pub const FROM: &str = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐ";
/// Chữ không dấu tương ứng từng chữ của `FROM`.
pub const TO: &str = "aaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd";

/// Hạ chữ thường, bỏ dấu tiếng Việt (`đ`, `Đ` → `d`), bỏ dấu rời (dạng NFD: U+0300–U+036F).
pub fn fold(s: &str) -> String {
    s.chars()
        .filter(|c| !('\u{300}'..='\u{36f}').contains(c))
        .flat_map(char::to_lowercase)
        .map(|c| match FROM.chars().position(|f| f == c) {
            Some(i) => TO.chars().nth(i).unwrap_or(c),
            None => c,
        })
        .collect()
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn folds_vietnamese() {
        assert_eq!(fold("Đỗ Thị Hằng"), "do thi hang");
        assert_eq!(fold("đĐ"), "dd");
        assert_eq!(fold("NGUYỄN Ưng Ẩn"), "nguyen ung an");
        assert_eq!(fold("Tiheo2_x.y-Z"), "tiheo2_x.y-z");
        // Dạng NFD: chữ gốc + dấu rời.
        assert_eq!(fold("Ha\u{300}ng"), "hang");
        assert_eq!(fold(""), "");
    }

    #[test]
    fn tables_match() {
        assert_eq!(FROM.chars().count(), TO.chars().count());
        assert_eq!(FROM.chars().count(), 134);
        assert!(TO.chars().all(|c| c.is_ascii_lowercase()));
        for (f, t) in FROM.chars().zip(TO.chars()) {
            assert_eq!(fold(&f.to_string()), t.to_string());
        }
    }

    #[test]
    fn migration_uses_the_same_tables() {
        let sql = include_str!("../../../storage/migrations/0001_init.sql");
        assert!(
            sql.contains(FROM),
            "migration 0001_init phải có đúng chuỗi FROM"
        );
        assert!(
            sql.contains(TO),
            "migration 0001_init phải có đúng chuỗi TO"
        );
    }
}
