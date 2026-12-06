use super::*;
use CharactersError as E;

/// Cùng các ca với `Character_names_follow_the_game` bên C#.
#[test]
fn names_follow_the_game() {
    assert_eq!(check_name(""), Some(E::NameEmpty));
    assert_eq!(check_name("Hung"), Some(E::NameLength));
    assert_eq!(check_name("TranHungDaoVuong1"), Some(E::NameLength));
    assert_eq!(check_name("Hung_Vuong"), Some(E::NameChars));
    assert_eq!(check_name("Hung Vuong"), Some(E::NameChars));
    assert_eq!(check_name("HùngVương"), Some(E::NameChars));
    assert_eq!(check_name("LyCongUan"), None);
    assert_eq!(check_name("  Sapporo99  "), None);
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
