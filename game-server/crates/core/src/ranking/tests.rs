use super::*;

fn entry(id: i64, element: u8, level: u16, level_at: u64, plus: u32, plus_at: u64) -> Entry {
    Entry {
        id,
        name: format!("Người {id}"),
        element,
        level,
        level_at,
        plus,
        plus_at,
    }
}

fn ids(rows: &[Row]) -> Vec<i64> {
    rows.iter().map(|r| r.id).collect()
}

#[test]
fn seven_tabs_as_the_original() {
    use RankingLabel::*;
    let names: Vec<_> = TABS.iter().map(|t| (t.0, t.1, t.2)).collect();
    assert_eq!(
        names,
        vec![
            (0, Masters, LevelColumn),
            (1, Lords, LevelShortColumn),
            (2, Provinces, LevelShortColumn),
            (3, Plus, PlusColumn),
            (4, Fire, LevelColumn),
            (5, Thunder, LevelColumn),
            (6, Water, LevelColumn),
        ]
    );
    for (tab, _, _) in TABS {
        assert!(source(tab).is_some());
    }
    assert_eq!(source(7), None);
    assert_eq!(source(255), None);
}

#[test]
fn higher_level_first_then_who_reached_it_first() {
    let all = [
        entry(1, 1, 10, 500, 0, 0),
        entry(2, 2, 12, 900, 0, 0),
        entry(3, 4, 10, 300, 0, 0),
        entry(4, 1, 10, 300, 0, 0),
    ];
    let rows = top(Source::Level(None), &all, TOP);
    assert_eq!(ids(&rows), vec![2, 3, 4, 1]);
    assert_eq!(
        rows.iter().map(|r| r.rank).collect::<Vec<_>>(),
        [1, 2, 3, 4]
    );
    assert_eq!((rows[0].value, rows[0].at), (12, 900));
    // Cùng cấp, cùng lúc: mã nhỏ trước.
    assert_eq!(mine(Source::Level(None), &all, 4).rank, 3);
    assert_eq!(
        mine(Source::Level(None), &all, 1),
        Mine {
            rank: 4,
            value: 10,
            at: 500
        }
    );
}

#[test]
fn element_tabs_only_list_that_element() {
    let all = [
        entry(1, 1, 30, 1, 0, 0),
        entry(2, 2, 40, 1, 0, 0),
        entry(3, 1, 35, 1, 0, 0),
        entry(4, 4, 20, 1, 0, 0),
    ];
    assert_eq!(ids(&top(source(FIRE).unwrap(), &all, TOP)), vec![3, 1]);
    assert_eq!(ids(&top(source(THUNDER).unwrap(), &all, TOP)), vec![2]);
    assert_eq!(ids(&top(source(WATER).unwrap(), &all, TOP)), vec![4]);
    assert_eq!(mine(source(FIRE).unwrap(), &all, 1).rank, 2);
    assert_eq!(mine(source(THUNDER).unwrap(), &all, 1), Mine::default());
}

#[test]
fn plus_tab_counts_worn_items_and_skips_zero() {
    let worn = [
        Equipped {
            slot: 0,
            plus: 7,
            ..Default::default()
        },
        Equipped {
            slot: 1,
            plus: 5,
            durability: 0,
            ..Default::default()
        },
    ];
    assert_eq!(total_plus(&worn), 12);
    assert_eq!(total_plus(&[]), 0);
    let all = [
        entry(1, 1, 99, 1, 0, 0),
        entry(2, 1, 1, 1, 12, 800),
        entry(3, 1, 1, 1, 12, 700),
        entry(4, 1, 1, 1, 3, 100),
    ];
    let src = source(PLUS).unwrap();
    assert_eq!(ids(&top(src, &all, TOP)), vec![3, 2, 4]);
    assert_eq!(mine(src, &all, 1), Mine::default());
    assert_eq!(
        mine(src, &all, 2),
        Mine {
            rank: 2,
            value: 12,
            at: 800
        }
    );
}

#[test]
fn lords_and_provinces_are_empty() {
    let all = [entry(1, 1, 50, 1, 9, 1)];
    for tab in [LORDS, PROVINCES] {
        let src = source(tab).unwrap();
        assert_eq!(src, Source::Empty);
        assert!(top(src, &all, TOP).is_empty());
        assert_eq!(mine(src, &all, 1), Mine::default());
    }
}

#[test]
fn only_the_top_hundred_but_my_rank_beyond_it() {
    let all: Vec<Entry> = (1..=150)
        .map(|i| entry(i, 1, (200 - i) as u16, 1, 0, 0))
        .collect();
    let rows = top(Source::Level(None), &all, TOP);
    assert_eq!(rows.len(), 100);
    assert_eq!(rows[99].rank, 100);
    assert_eq!(mine(Source::Level(None), &all, 140).rank, 140);
    assert_eq!(mine(Source::Level(None), &all, 999), Mine::default());
}
