use super::*;
use CharactersError as E;

/// Cùng các ca với `Character_names_follow_the_game` bên C#.
#[test]
fn names_follow_the_game() {
    assert_eq!(check_name(""), Some(E::NameEmpty));
    assert_eq!(check_name("Hùng"), Some(E::NameLength));
    assert_eq!(check_name("Trần Hưng Đạo Vương"), Some(E::NameLength));
    assert_eq!(check_name("Hùng_Vương"), Some(E::NameChars));
    assert_eq!(check_name("Lý Công Uẩn"), None);
}

#[test]
fn six_rows_in_the_game_order() {
    let o = options();
    assert_eq!(
        OptionRow::ALL.to_vec(),
        <OptionRow as strum::IntoEnumIterator>::iter().collect::<Vec<_>>()
    );
    assert_eq!(o.map(|r| r.len()), [2, 5, 3, 5, 15, 3]);
    assert_eq!(check_appearance(&[0, 0, 0, 0, 0, 2]), None);
    assert_eq!(
        check_appearance(&[0, 0, 0, 0, 0, 3]),
        Some(E::NotChosen {
            row: OptionRow::Element
        })
    );
}
