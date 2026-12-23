use super::*;
use game_core::daily::menu;
use game_core::model::DailyQuest;

const DAY: Date = Date {
    year: 2026,
    month: 11,
    day: 29,
};

fn cat() -> Catalog {
    Catalog::sample()
}

fn player(cat: &Catalog, level: u16) -> Player {
    let n = cat.npc(cat.daily.npc).unwrap();
    Player {
        character: Character {
            id: 7,
            element: 1,
            level,
            hp: 60,
            map: n.map,
            x: n.x + 40,
            y: n.y,
            ..Default::default()
        },
        ..Default::default()
    }
}

#[test]
fn packets_round_trip() {
    let cat = cat();
    let q = DailyQuest {
        quest_id: 116,
        level: 12,
        progress: 1,
        target: 3,
    };
    assert_eq!(
        client::read_quest(&news_body(&cat, &News::Quest(q))),
        Some(client::QuestInfo::Quest {
            id: 116,
            name: "Sử dụng vật phẩm".into(),
            text: "Sử dụng %d vật phẩm trong trận đấu".into(),
            progress: 1,
            target: 3
        })
    );
    assert_eq!(news_body(&cat, &News::None), [0]);
    let p = player(&cat, 3);
    let m = menu(&cat, &p, 102, DAY).unwrap();
    let info = client::read_menu(&menu_body(&cat, &m)).unwrap();
    assert_eq!(
        (info.name.as_str(), info.taken, info.per_day),
        ("Hương Lão Trần Bá", 0, 3)
    );
}
