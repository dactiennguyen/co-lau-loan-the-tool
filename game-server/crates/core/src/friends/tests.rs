use super::*;

fn f(id: i64, name: &str) -> Friend {
    Friend {
        id,
        name: name.into(),
        level: 1,
    }
}

#[test]
fn the_added_message_is_the_one_the_game_shows() {
    assert_eq!(added("Binh"), "Đã thêm Binh vào danh sách bạn bè.");
    assert_eq!(
        added_notice(&Added::Added("Binh".into())),
        "Đã thêm Binh vào danh sách bạn bè."
    );
    assert_eq!(
        added_notice(&Added::Full),
        "Danh sách bạn bè đã đủ 100 người"
    );
    assert_eq!(added_notice(&Added::NoSuchCharacter), NOT_FOUND);
}

#[test]
fn online_friends_come_first_then_by_name() {
    let mut list = vec![f(1, "Bình"), f(2, "an"), f(3, "Cường"), f(4, "An")];
    order(&mut list, |id| id == 3);
    let ids: Vec<i64> = list.iter().map(|f| f.id).collect();
    assert_eq!(ids, [3, 2, 4, 1]);
}
