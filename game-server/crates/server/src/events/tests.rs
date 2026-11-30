use super::*;

const H: u64 = 3_600_000;

fn ev(id: u32, start: u64, end: u64, xk: Option<u32>, exp: Option<u32>) -> Scheduled {
    Scheduled {
        id,
        name: format!("Sự kiện {id}"),
        start_ms: start,
        end_ms: end,
        xu_khoa_percent: xk,
        exp_percent: exp,
        drop_percent: None,
    }
}

#[test]
fn overlapping_events_take_the_largest_value_not_the_sum() {
    let e = Events::new(100);
    e.set_config(EventsConfig {
        base: Percents {
            xu_khoa_percent: 150,
            exp_percent: 100,
            drop_percent: 100,
        },
        schedule: vec![
            ev(1, 10 * H, 20 * H, Some(200), None),
            ev(2, 15 * H, 30 * H, Some(120), Some(300)),
        ],
    });
    let at = |t| e.effective_at(t);
    assert_eq!(at(0).xu_khoa_percent, 150, "chỉ mức gốc");
    assert_eq!(
        (at(12 * H).xu_khoa_percent, at(12 * H).exp_percent),
        (200, 100)
    );
    assert_eq!(
        (at(16 * H).xu_khoa_percent, at(16 * H).exp_percent),
        (200, 300),
        "lớn nhất, không cộng"
    );
    assert_eq!(
        (at(25 * H).xu_khoa_percent, at(25 * H).exp_percent),
        (150, 300),
        "mức gốc 150 > 120"
    );
    assert_eq!(at(30 * H).exp_percent, 100, "lúc kết thúc là hết");
}

#[test]
fn tick_announces_starts_and_ends_once() {
    let e = Events::new(100);
    e.set_config(EventsConfig {
        base: Percents {
            xu_khoa_percent: 100,
            exp_percent: 100,
            drop_percent: 100,
        },
        schedule: vec![ev(1, 10 * H, 20 * H, Some(200), Some(150))],
    });
    assert_eq!(e.tick(0), (vec![], vec![]));
    let (active, news) = e.tick(11 * H);
    assert_eq!(active, [1]);
    assert_eq!(news.len(), 1);
    assert!(
        news[0].starts_with("Sự kiện Sự kiện 1: Xu khóa ×2, EXP ×1,5 tới "),
        "{news:?}"
    );
    assert!(e.tick(12 * H).1.is_empty(), "không báo lại");
    assert_eq!(e.tick(20 * H).1, ["Sự kiện Sự kiện 1 đã kết thúc"]);
}

#[test]
fn problems_catch_bad_times_values_and_empty_events() {
    let base = Percents {
        xu_khoa_percent: 100,
        exp_percent: 100,
        drop_percent: 100,
    };
    let ok = EventsConfig {
        base,
        schedule: vec![ev(1, H, 2 * H, Some(200), None)],
    };
    assert!(problems(&ok).is_empty());
    let bad = EventsConfig {
        base: Percents {
            exp_percent: 0,
            ..base
        },
        schedule: vec![
            ev(1, 2 * H, H, Some(200), None),
            ev(2, 0, 40 * 24 * H, Some(2000), None),
            ev(2, H, 2 * H, None, None),
        ],
    };
    let p = problems(&bad);
    for want in [
        "% EXP cần",
        "sau lúc bắt đầu",
        "31 ngày",
        "% Xu khóa cần",
        "mã trùng",
        "ít nhất một hệ số",
    ] {
        assert!(p.iter().any(|x| x.contains(want)), "{want}: {p:?}");
    }
}
