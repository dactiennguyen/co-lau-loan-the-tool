use super::*;

/// Cùng các ca với `Character_names_follow_the_game` bên C#.
#[test]
fn names_follow_the_game() {
    assert_eq!(check_name("").as_deref(), Some("Chưa nhập tên nhân vật"));
    assert_eq!(
        check_name("Hùng").as_deref(),
        Some("Tên nhân vật từ 5 đến 15 ký tự!")
    );
    assert_eq!(
        check_name("Trần Hưng Đạo Vương").as_deref(),
        Some("Tên nhân vật từ 5 đến 15 ký tự!")
    );
    assert_eq!(
        check_name("Hùng_Vương").as_deref(),
        Some("Tên nhân vật chỉ gồm chữ, số và dấu cách!")
    );
    assert_eq!(check_name("Lý Công Uẩn"), None);
}

#[test]
fn six_rows_in_the_game_order() {
    let o = options();
    assert_eq!(
        TITLES,
        [
            "Giới Tính",
            "Khuôn Mặt",
            "Kiểu Tóc",
            "Màu Da",
            "Màu Tóc",
            "Hệ"
        ]
    );
    assert_eq!(o.map(|r| r.len()), [2, 5, 3, 5, 15, 3]);
    assert_eq!(check_appearance(&[0, 0, 0, 0, 0, 2]), None);
    assert_eq!(
        check_appearance(&[0, 0, 0, 0, 0, 3]).as_deref(),
        Some("Chưa chọn Hệ")
    );
}
