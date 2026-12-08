use super::*;

#[test]
fn packets_read_back() {
    let s = Snapshot {
        session: 3,
        hp: 7,
        max_hp: 9,
        fighting: 2,
        players: 4,
    };
    assert_eq!(client::hp(&hp_body(11, &s)), Some((11, s)));
    let titles = vec!["Kết liễu".to_string()];
    let lines = vec!["5000 Xu".to_string()];
    assert_eq!(
        client::reward(&reward_body(11, "Bạch Hổ", &titles, &lines)),
        Some((11, "Bạch Hổ".into(), titles, lines))
    );
}

#[test]
fn board_reads_back() {
    let b = Board {
        spawn: 6,
        state: 1,
        session: 3,
        started: 1_000,
        next_open: 9_000,
        hp: 0,
        max_hp: 100,
        killer: Some(Killer {
            id: 2,
            name: "Dũng".into(),
            tier: 2,
            damage: 60,
        }),
        tiers: vec![TierBoard {
            tier: 2,
            min_level: 30,
            max_level: 0,
            threshold: 10,
            count: 2,
            rows: vec![
                Row {
                    rank: 1,
                    id: 2,
                    name: "Dũng".into(),
                    level: 40,
                    damage: 60,
                },
                Row {
                    rank: 2,
                    id: 3,
                    name: "Cường".into(),
                    level: 35,
                    damage: 20,
                },
            ],
        }],
        me: Some(Mine {
            tier: 2,
            rank: 2,
            damage: 20,
            reached: false,
        }),
    };
    assert_eq!(client::board(&board_body(&b)), Some(b));
}

#[test]
fn history_and_session_read_back() {
    use game_core::boss::{End, Leader, Summary};
    let row = Row {
        rank: 1,
        id: 2,
        name: "Dũng".into(),
        level: 40,
        damage: 60,
    };
    let s = Summary {
        id: 9,
        spawn: 6,
        session: 0,
        started: 1_000,
        ended: 2_000,
        end: End::Killed,
        hp: 0,
        max_hp: 0,
        participants: 4,
        killer: Some(Killer {
            id: 0,
            name: "Dũng".into(),
            tier: 2,
            damage: 0,
        }),
        leaders: vec![Leader {
            tier: 2,
            min_level: 30,
            max_level: 0,
            row: row.clone(),
        }],
    };
    let escaped = Summary {
        id: 8,
        end: End::Escaped,
        killer: None,
        leaders: vec![],
        ..s.clone()
    };
    let rows = vec![s, escaped];
    assert_eq!(
        client::history(&history_body(6, 2, 3, 41, &rows)),
        Some((6, 2, 3, 41, rows))
    );
    let b = Board {
        spawn: 6,
        state: 2,
        session: 3,
        started: 1_000,
        next_open: 0,
        hp: 50,
        max_hp: 100,
        killer: None,
        tiers: vec![TierBoard {
            tier: 2,
            min_level: 30,
            max_level: 0,
            threshold: 10,
            count: 1,
            rows: vec![row],
        }],
        me: None,
    };
    let body = session_body(9, 2_000, &b);
    assert_eq!(client::session(&body), Some((9, 2_000, b.clone())));
    assert_eq!(
        &body[16..],
        &board_body(&b)[..],
        "đuôi đúng bố cục BossBoard"
    );
}
