use super::*;

fn f(id: i64, name: &str) -> Friend {
    Friend {
        id,
        name: name.into(),
        level: 1,
    }
}

#[test]
fn adding_says_added_or_why_not() {
    assert_eq!(
        added_notice(&Added::Added("Binh".into())),
        Ok(FriendsNotice::Added {
            name: "Binh".into()
        })
    );
    assert_eq!(
        added_notice(&Added::Already("Binh".into())),
        Err(FriendsError::Already {
            name: "Binh".into()
        }
        .into())
    );
    assert_eq!(
        added_notice(&Added::Full),
        Err(FriendsError::Full { max: 100 }.into())
    );
    assert_eq!(
        added_notice(&Added::NoSuchCharacter),
        Err(FriendsError::NotFound.into())
    );
}

#[test]
fn online_friends_come_first_then_by_name() {
    let mut list = vec![f(1, "Bình"), f(2, "an"), f(3, "Cường"), f(4, "An")];
    order(&mut list, |id| id == 3);
    let ids: Vec<i64> = list.iter().map(|f| f.id).collect();
    assert_eq!(ids, [3, 2, 4, 1]);
}
