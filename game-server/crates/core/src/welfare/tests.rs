use super::*;
use crate::items::BAG_CAPACITY;
use crate::model::{BagItem, Character};

/// 20/11/2026 10:00 giờ Việt Nam (ngày của PL1).
const T: u64 = 1_795_143_600_000;
const MIN: u64 = 60_000;

/// world.toml với bảng quà Phúc lợi đo trên game gốc ([`original`]): các con số PL1 (akaito) của test cơ chế đo theo bảng
/// này.
fn cat() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = original();
    cat
}

/// Bảng quà Phúc lợi của game gốc [Đo PL1]. world.toml từ 12/12 mang bảng chủ game chọn (admin production 12/12), kiểm ở
/// `data_matches_the_owner_table`.
fn original() -> WelfareRules {
    // (mã, need, Xu khóa, món).
    type Row<'a> = (u32, u32, u64, &'a [(u32, u16)]);
    let ms = |rows: &[Row]| -> Vec<Milestone> {
        rows.iter()
            .map(|&(id, need, xu_khoa, items)| Milestone {
                id,
                need,
                gift: gift(xu_khoa, items),
            })
            .collect()
    };
    WelfareRules {
        day: vec![
            gift(1_500, &[]),
            gift(3_000, &[]),
            gift(0, &[(0, 5)]),
            gift(0, &[(10001, 5)]),
            gift(0, &[(10002, 5)]),
            gift(0, &[(415, 2)]),
            gift(0, &[(416, 1)]),
            gift(0, &[(417, 1)]),
            gift(0, &[(39, 1)]),
            gift(0, &[(7, 1)]),
        ],
        month: ms(&[
            (299, 7, 0, &[(39, 1)]),
            (300, 14, 0, &[(417, 1)]),
            (301, 21, 0, &[(35, 1)]),
            (302, 28, 0, &[(7, 1), (39, 1)]),
        ]),
        level: ms(&[
            (303, 10, 25_000, &[]),
            (304, 21, 0, &[(7, 1)]),
            (305, 30, 0, &[(0, 10), (10001, 10)]),
            (306, 40, 0, &[(7, 1)]),
            (307, 51, 0, &[(617, 1)]),
            (308, 75, 0, &[(419, 3)]),
            (309, 101, 0, &[(36, 1)]),
        ]),
        online: ms(&[
            (47, 30, 5_000, &[]),
            (48, 60, 0, &[(415, 1)]),
            (49, 120, 10_000, &[]),
            (50, 180, 0, &[(416, 1)]),
        ]),
    }
}

/// Quà viết thành chữ như câu tiếng Việt (câu thật do i18n ghép, test ở crate `game-i18n`).
fn plain(gift: &crate::action::List<GiftPart>) -> String {
    gift.items()
        .iter()
        .map(|p| match p {
            GiftPart::Money { amount, .. } => format!("{amount} Xu khóa"),
            GiftPart::Item { qty, item } => format!("{qty} {item}"),
        })
        .collect::<Vec<_>>()
        .join(", ")
}

fn said(n: WelfareNotice) -> Notice {
    n.into()
}

fn refused(e: impl Into<GameError>) -> WelfareNotice {
    WelfareNotice::Refused {
        reason: Box::new(e.into()),
    }
}

fn full_bag_refused() -> WelfareNotice {
    refused(crate::action::CommonError::FullBag)
}

fn player(level: u16) -> Player {
    Player {
        character: Character {
            id: 254,
            name: "akaito".into(),
            level,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn full_bag() -> Vec<BagItem> {
    (0..BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            ..Default::default()
        })
        .collect()
}

fn count(p: &Player, item: u32) -> u32 {
    items::count(&p.bag, item)
}

fn gift(xu_khoa: u64, items: &[(u32, u16)]) -> Gift {
    Gift {
        xu_khoa,
        items: items.iter().map(|&x| x.into()).collect(),
    }
}

#[test]
fn clock_is_vietnam_time() {
    assert_eq!(
        day_of(T),
        Date {
            year: 2026,
            month: 11,
            day: 20
        }
    );
    // 00:00 giờ Việt Nam là 17:00 UTC hôm trước.
    let midnight = day_start(T);
    assert_eq!(midnight % DAY_MS, 17 * 3_600_000);
    assert_eq!(T - midnight, 10 * 3_600_000);
    assert_eq!(day_of(midnight - 1).day, 19);
    assert_eq!(day_of(midnight).day, 20);
    assert_eq!(next_reset(T), midnight + DAY_MS);
    assert_eq!(day_of(next_reset(T)).day, 21);
}

#[test]
fn data_matches_the_original_game() {
    // Bảng gốc [Đo PL1] (`original`) viết thành chữ như cửa sổ Phúc lợi của game gốc.
    let cat = cat();
    let r = &cat.welfare;
    let names: Vec<String> = r.day.iter().map(|g| plain(&g.text(&cat))).collect();
    assert_eq!(
        names,
        [
            "1.500 Xu khóa",
            "3.000 Xu khóa",
            "5 Hoàn Linh Dược",
            "5 Kim Đan Dược",
            "5 Búa Sửa Chữa",
            "2 Đá cấp 5",
            "1 Đá cấp 6",
            "1 Đá cấp 7",
            "1 Vé may mắn",
            "1 Tăng Kinh Nghiệm",
        ]
    );
    let rows = |ms: &[Milestone]| -> Vec<(u32, u32, String)> {
        ms.iter()
            .map(|m| (m.id, m.need, plain(&m.gift.text(&cat))))
            .collect()
    };
    let own = |v: &[(u32, u32, &str)]| -> Vec<(u32, u32, String)> {
        v.iter().map(|&(a, b, c)| (a, b, c.to_string())).collect()
    };
    assert_eq!(
        rows(&r.month),
        own(&[
            (299, 7, "1 Vé may mắn"),
            (300, 14, "1 Đá cấp 7"),
            (301, 21, "1 Bùa bảo vệ sơ cấp"),
            (302, 28, "1 Tăng Kinh Nghiệm, 1 Vé may mắn"),
        ])
    );
    assert_eq!(
        rows(&r.level),
        own(&[
            (303, 10, "25.000 Xu khóa"),
            (304, 21, "1 Tăng Kinh Nghiệm"),
            (305, 30, "10 Hoàn Linh Dược, 10 Kim Đan Dược"),
            (306, 40, "1 Tăng Kinh Nghiệm"),
            (307, 51, "1 Chuyển hoá trang bị trung cấp"),
            (308, 75, "3 Đá cấp 9"),
            (309, 101, "1 Bùa bảo vệ trung cấp"),
        ])
    );
    assert_eq!(
        rows(&r.online),
        own(&[
            (47, 30, "5.000 Xu khóa"),
            (48, 60, "1 Đá cấp 5"),
            (49, 120, "10.000 Xu khóa"),
            (50, 180, "1 Đá cấp 6"),
        ])
    );
}

#[test]
fn data_matches_the_owner_table() {
    // world.toml: bảng chủ game chọn (admin production 12/12; cấp 30 thêm Tẩy Tủy Đan, cấp 40 thêm Tẩy Kinh Đan từ 13/12),
    // khác bảng gốc ở `original`.
    let cat = Catalog::builtin();
    let r = &cat.welfare;
    assert_eq!(r.day, vec![gift(0, &[(7, 1)]); 8]);
    let rows = |ms: &[Milestone]| -> Vec<(u32, u32, String)> {
        ms.iter()
            .map(|m| (m.id, m.need, plain(&m.gift.text(&cat))))
            .collect()
    };
    let own = |v: &[(u32, u32, &str)]| -> Vec<(u32, u32, String)> {
        v.iter().map(|&(a, b, c)| (a, b, c.to_string())).collect()
    };
    assert_eq!(
        rows(&r.month),
        own(&[
            (299, 7, "1 Vé may mắn"),
            (300, 14, "1 Đá cấp 7"),
            (301, 21, "1 Bùa bảo vệ sơ cấp"),
            (302, 28, "1 Bùa bảo vệ sơ cấp, 1 Vé may mắn"),
        ])
    );
    assert_eq!(
        rows(&r.level),
        own(&[
            (303, 10, "10.000 Xu khóa, 20 Đá cấp 2, 5 Trứng Gà"),
            (304, 21, "20.000 Xu khóa, 10 Đá cấp 4, 10 Trứng Gà"),
            (
                305,
                30,
                "30.000 Xu khóa, 15 Đá cấp 4, 15 Trứng Gà, 1 Tẩy Tủy Đan"
            ),
            (
                306,
                40,
                "40.000 Xu khóa, 20 Đá cấp 4, 20 Trứng Gà, 1 Tẩy Kinh Đan"
            ),
            (307, 51, "50.000 Xu khóa, 1 Bùa bảo vệ sơ cấp, 25 Đá cấp 5"),
            (308, 75, "1 Bùa bảo vệ trung cấp, 40 Đá cấp 5"),
            (309, 101, "2 Bùa bảo vệ trung cấp, 50 Đá cấp 5"),
        ])
    );
    assert_eq!(
        rows(&r.online),
        own(&[
            (47, 30, "5.000 Xu khóa, 1 Đá cấp 5"),
            (48, 60, "10.000 Xu khóa, 2 Đá cấp 5"),
            (49, 120, "15.000 Xu khóa, 3 Đá cấp 5"),
            (50, 180, "20.000 Xu khóa, 4 Đá cấp 5"),
        ])
    );
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn check_in_once_a_day_into_the_bag_locked() {
    let cat = cat();
    let mut p = player(54);
    let mut out = Outcome::default();
    assert_eq!(
        dots(&cat, 54, &p.welfare, None, T) & DOT_CHECK_IN,
        DOT_CHECK_IN
    );
    let d = check_in(&cat, &mut p, T, 0, &mut out).unwrap();
    assert!(d.ok);
    assert_eq!(d.pick as usize, day_pick(10, 254, day_of(T), 0));
    let g = &cat.welfare.day[d.pick as usize];
    assert_eq!(
        d.text,
        said(WelfareNotice::CheckedIn {
            day: 20,
            gift: g.text(&cat)
        })
    );
    assert!(
        out.notices.is_empty(),
        "điểm danh được: chữ ở WelfareResult"
    );
    assert_eq!(p.character.xu_khoa, g.xu_khoa);
    for &crate::items::RewardItem { item: id, qty, .. } in &g.items {
        assert_eq!(count(&p, id), qty as u32);
        assert!(p.bag.iter().all(|b| b.locked), "quà điểm danh khoá");
    }
    assert_eq!(p.welfare.days, 1 << 19, "ngày 20 là bit 19 (0x00080000)");
    assert_eq!(p.welfare.month, 202_611);
    assert!(checked_today(&p.welfare, T));
    assert_eq!(dots(&cat, 54, &p.welfare, None, T) & DOT_CHECK_IN, 0);

    let before = p.clone();
    let mut out = Outcome::default();
    let d = check_in(&cat, &mut p, T + 3_600_000, 0, &mut out).unwrap();
    assert_eq!(
        (d.ok, &d.text, d.pick),
        (false, &said(WelfareNotice::Checked), NO_PICK)
    );
    assert_eq!(out.notices, [said(WelfareNotice::Checked)]);
    assert_eq!(p, before);

    // 00:00 hôm sau: điểm danh lại được.
    let tomorrow = next_reset(T);
    assert!(!checked_today(&p.welfare, tomorrow));
    let d = check_in(&cat, &mut p, tomorrow, 0, &mut Outcome::default()).unwrap();
    assert!(d.ok);
    assert!(
        matches!(
            &d.text,
            Notice::Welfare(WelfareNotice::CheckedIn { day: 21, .. })
        ),
        "{:?}",
        d.text
    );
    assert_eq!(p.welfare.days, (1 << 19) | (1 << 20));
    assert_eq!(progress(MONTH, 54, &p.welfare, None, tomorrow), 2);
}

#[test]
fn every_day_gift_can_come_and_the_pick_is_fixed_for_the_day() {
    let today = day_of(T);
    assert_eq!(day_pick(10, 254, today, 7), day_pick(10, 254, today, 7));
    let mut seen = [0u32; 10];
    for id in 1..=2_000 {
        seen[day_pick(10, id, today, 0)] += 1;
    }
    assert!(seen.iter().all(|&n| (130..=270).contains(&n)), "{seen:?}");
    let days: std::collections::HashSet<usize> = (0..30)
        .map(|d| day_pick(10, 254, day_of(T + d * DAY_MS), 0))
        .collect();
    assert!(days.len() >= 5, "đổi theo ngày: {days:?}");
}

#[test]
fn full_bag_refuses_the_check_in_without_losing_it() {
    let cat = cat();
    let today = day_of(T);
    // Một nhân vật có quà ngày là món (không phải Xu khóa).
    let id = (1..).find(|&id| day_pick(10, id, today, 0) >= 2).unwrap();
    let mut p = player(54);
    p.character.id = id;
    p.bag = full_bag();
    let mut out = Outcome::default();
    let d = check_in(&cat, &mut p, T, 0, &mut out).unwrap();
    assert_eq!((d.ok, &d.text), (false, &said(full_bag_refused())));
    assert_eq!(out.notices, [said(full_bag_refused())]);
    assert_eq!(p.welfare.days, 0, "chưa tính là đã điểm danh");
    p.bag.clear();
    let d = check_in(&cat, &mut p, T, 0, &mut Outcome::default()).unwrap();
    assert!(d.ok);
    assert_eq!(
        d.pick as usize,
        day_pick(10, id, today, 0),
        "vẫn đúng món đó"
    );
}

#[test]
fn xu_khoa_over_the_cap_is_refused() {
    let cat = cat();
    let today = day_of(T);
    let id = (1..).find(|&id| day_pick(10, id, today, 0) == 0).unwrap();
    let mut p = player(54);
    p.character.id = id;
    p.character.xu_khoa = crate::data::XU_MAX - 1_000;
    let d = check_in(&cat, &mut p, T, 0, &mut Outcome::default()).unwrap();
    assert_eq!(d.text, said(refused(wallet::over_cap(Currency::XuKhoa))));
    assert!(!d.ok);
    assert_eq!(p.character.xu_khoa, crate::data::XU_MAX - 1_000);
}

#[test]
fn month_milestones_at_7_14_21_28_days_come_with_the_check_in_and_reset_next_month() {
    let cat = cat();
    let mut p = player(10);
    // Điểm danh ngày 1–28 tháng 11; mốc tháng tự nhận ngay lúc điểm danh đủ ngày (game gốc không có gói nhận mốc).
    let first = day_start(T) - 19 * DAY_MS;
    assert_eq!(day_of(first).day, 1);
    let mut tickets = 0;
    for d in 0..28 {
        let at = first + d * DAY_MS + 3_600_000;
        let before = count(&p, 39);
        let mut out = Outcome::default();
        let done = check_in(&cat, &mut p, at, 0, &mut out).unwrap();
        assert!(done.ok);
        let have = (d + 1) as u32;
        let id = match have {
            7 => Some(299),
            14 => Some(300),
            21 => Some(301),
            28 => Some(302),
            _ => None,
        };
        assert_eq!(
            done.claimed,
            id.into_iter().collect::<Vec<_>>(),
            "ngày {have}"
        );
        if id.is_some() {
            assert_eq!(out.notices.len(), 1, "ngày {have}: {:?}", out.notices);
            assert!(
                matches!(&out.notices[0], Notice::Welfare(WelfareNotice::MonthReward { need, .. }) if *need == have),
                "{:?}",
                out.notices[0]
            );
        } else {
            assert!(out.notices.is_empty());
        }
        if matches!(have, 7 | 28) {
            tickets += 1;
        }
        // Vé may mắn của quà ngày (mã 8) cũng là món 39: chỉ kiểm phần của mốc.
        let day_ticket = u32::from(done.pick == 8);
        assert_eq!(
            count(&p, 39) - before,
            day_ticket + u32::from(matches!(have, 7 | 28))
        );
        let st: Vec<u8> = statuses(&cat, MONTH, 10, &p.welfare, None, at)
            .iter()
            .map(|(_, s)| *s)
            .collect();
        let want: Vec<u8> = [7, 14, 21, 28]
            .iter()
            .map(|&n| if have >= n { CLAIMED } else { NOT_YET })
            .collect();
        assert_eq!(st, want, "ngày {have}");
        assert_eq!(
            dots(&cat, 10, &p.welfare, None, at) & DOT_MONTH,
            0,
            "ngày {have}"
        );
    }
    assert!(tickets == 2);
    let at = first + 27 * DAY_MS + 3_600_000;
    assert_eq!(p.welfare.days, (1 << 28) - 1);
    assert_eq!(p.welfare.month_claimed, [299, 300, 301, 302]);
    assert!(p.bag.iter().all(|b| b.locked));
    let d = claim(&cat, &mut p, MONTH, ALL, None, at, &mut Outcome::default()).unwrap();
    assert_eq!((d.ok, &d.text), (false, &said(WelfareNotice::Nothing)));
    let d = claim(&cat, &mut p, MONTH, 300, None, at, &mut Outcome::default()).unwrap();
    assert_eq!((d.ok, &d.text), (false, &said(WelfareNotice::Already)));

    // Tháng 12: mặt nạ và mốc về 0.
    let dec = first + 30 * DAY_MS + 3_600_000;
    assert_eq!(day_of(dec).month, 12);
    assert_eq!(progress(MONTH, 10, &p.welfare, None, dec), 0);
    assert!(statuses(&cat, MONTH, 10, &p.welfare, None, dec)
        .iter()
        .all(|(_, s)| *s == NOT_YET));
    assert!(
        check_in(&cat, &mut p, dec, 0, &mut Outcome::default())
            .unwrap()
            .ok
    );
    assert_eq!(p.welfare.days, 1);
    assert_eq!(p.welfare.month, 202_612);
    assert!(p.welfare.month_claimed.is_empty());
}

#[test]
fn a_month_milestone_that_does_not_fit_stays_ready_until_the_bag_has_room() {
    let cat = cat();
    let first = day_start(T) - 19 * DAY_MS;
    let day7 = first + 6 * DAY_MS + 3_600_000;
    // Nhân vật có quà ngày 7 là Xu khóa (vào ví, không cần ô túi), để túi đầy chỉ chặn mốc 7 ngày.
    let id = (1..)
        .find(|&id| day_pick(10, id, day_of(day7), 0) < 2)
        .unwrap();
    let mut p = player(10);
    p.character.id = id;
    for d in 0..6 {
        p.bag.clear();
        let at = first + d * DAY_MS + 3_600_000;
        assert!(
            check_in(&cat, &mut p, at, 0, &mut Outcome::default())
                .unwrap()
                .ok
        );
    }
    p.bag = full_bag();
    let mut out = Outcome::default();
    let d = check_in(&cat, &mut p, day7, 0, &mut out).unwrap();
    assert!(d.ok, "điểm danh vẫn được: quà ngày là Xu khóa");
    assert!(d.claimed.is_empty());
    assert_eq!(out.notices, [said(full_bag_refused())]);
    assert_eq!(
        statuses(&cat, MONTH, 10, &p.welfare, None, day7)[0].1,
        READY
    );
    assert_eq!(
        dots(&cat, 10, &p.welfare, None, day7) & DOT_MONTH,
        DOT_MONTH
    );
    // Dọn túi: lần điểm danh sau trao tiếp.
    p.bag.clear();
    let day8 = day7 + DAY_MS;
    let mut out = Outcome::default();
    let d = check_in(&cat, &mut p, day8, 0, &mut out).unwrap();
    assert_eq!(d.claimed, [299]);
    assert!(matches!(
        &out.notices[0],
        Notice::Welfare(WelfareNotice::MonthReward { need: 7, .. })
    ));
    assert_eq!(dots(&cat, 10, &p.welfare, None, day8) & DOT_MONTH, 0);
}

#[test]
fn level_gifts_once_per_character() {
    let cat = cat();
    let mut p = player(54);
    let st: Vec<u8> = statuses(&cat, LEVEL, 54, &p.welfare, None, T)
        .iter()
        .map(|(_, s)| *s)
        .collect();
    assert_eq!(st, [READY, READY, READY, READY, READY, NOT_YET, NOT_YET]);
    assert_eq!(dots(&cat, 54, &p.welfare, None, T) & DOT_LEVEL, DOT_LEVEL);
    p.character.xu_khoa = 408_262;
    let mut out = Outcome::default();
    let d = claim(&cat, &mut p, LEVEL, ALL, None, T, &mut out).unwrap();
    // PL1: akaito cấp 54 nhận 5 mốc 303–307.
    assert_eq!(d.text, said(WelfareNotice::Claimed { n: 5 }));
    assert_eq!(d.claimed, [303, 304, 305, 306, 307]);
    assert_eq!(p.character.xu_khoa, 433_262);
    assert_eq!(count(&p, 0), 10);
    assert_eq!(count(&p, 10001), 10);
    assert_eq!(count(&p, 7), 2);
    assert_eq!(count(&p, 617), 1);
    assert!(out.character_changed && out.bag_changed);
    assert_eq!(dots(&cat, 54, &p.welfare, None, T) & DOT_LEVEL, 0);
    // Không về 0 sang ngày, tháng mới.
    let later = T + 40 * DAY_MS;
    let d = claim(
        &cat,
        &mut p,
        LEVEL,
        ALL,
        None,
        later,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(d.text, said(WelfareNotice::Nothing));
    let d = claim(
        &cat,
        &mut p,
        LEVEL,
        308,
        None,
        later,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!((d.ok, &d.text), (false, &said(WelfareNotice::NotYet)));
    p.character.level = 75;
    assert_eq!(
        dots(&cat, 75, &p.welfare, None, later) & DOT_LEVEL,
        DOT_LEVEL
    );
    let d = claim(
        &cat,
        &mut p,
        LEVEL,
        308,
        None,
        later,
        &mut Outcome::default(),
    )
    .unwrap();
    assert!(d.ok);
    assert_eq!(count(&p, 419), 3);
    p.character.level = 101;
    claim(
        &cat,
        &mut p,
        LEVEL,
        ALL,
        None,
        later,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(count(&p, 36), 1);
    assert_eq!(p.welfare.level_claimed, [303, 304, 305, 306, 307, 308, 309]);
}

#[test]
fn online_minutes_add_up_over_sessions_and_reset_at_midnight() {
    let cat = cat();
    let mut w = Welfare::default();
    // Phiên một: 20 phút 30 giây.
    let s1 = T;
    assert_eq!(online_minutes(&w, Some(s1), s1 + 20 * MIN + 30_000), 20);
    let next = credit(&mut w, s1, s1 + 20 * MIN + 30_500);
    assert_eq!(w.online_secs, 20 * 60 + 30);
    assert_eq!(next, s1 + 20 * MIN + 30_000, "phần lẻ 500 ms giữ lại");
    // Đăng xuất, một giờ sau vào lại: phiên hai cộng tiếp.
    let s2 = T + 2 * 3_600_000;
    assert_eq!(online_minutes(&w, None, s2), 20);
    assert_eq!(online_minutes(&w, Some(s2), s2 + 9 * MIN + 30_000), 30);
    let st: Vec<u8> = statuses(&cat, ONLINE, 1, &w, Some(s2), s2 + 9 * MIN + 30_000)
        .iter()
        .map(|(_, s)| *s)
        .collect();
    assert_eq!(st, [READY, NOT_YET, NOT_YET, NOT_YET]);
    assert_eq!(
        dots(&cat, 1, &w, Some(s2), s2 + 9 * MIN + 29_999) & DOT_ONLINE,
        0,
        "29 phút 59,999 giây"
    );
    assert_eq!(
        next_change(&cat, &w, Some(s2), s2),
        Some(s2 + 9 * MIN + 30_000),
        "lúc đủ 30 phút"
    );
    assert_eq!(
        dots(&cat, 1, &w, Some(s2), s2 + 9 * MIN + 30_000) & DOT_ONLINE,
        DOT_ONLINE
    );
    assert_eq!(
        next_change(&cat, &w, None, s2),
        Some(next_reset(s2)),
        "đang offline"
    );
    // Phiên qua 00:00: chỉ phần sau 00:00 tính cho ngày mới.
    let midnight = next_reset(T);
    let s3 = midnight - 10 * MIN;
    assert_eq!(online_minutes(&w, Some(s3), midnight + 5 * MIN), 5);
    credit(&mut w, s3, midnight + 5 * MIN);
    assert_eq!(w.online_secs, 5 * 60);
    assert_eq!(w.online_day, Some(day_of(midnight)));
}

#[test]
fn online_gifts_claimed_together_and_again_tomorrow() {
    let cat = cat();
    let mut p = player(54);
    p.character.xu_khoa = 433_262;
    let since = credit(&mut p.welfare, T, T + 484 * MIN);
    assert_eq!(
        progress(ONLINE, 54, &p.welfare, Some(since), T + 484 * MIN),
        484
    );
    let mut out = Outcome::default();
    let d = claim(
        &cat,
        &mut p,
        ONLINE,
        ALL,
        Some(since),
        T + 484 * MIN,
        &mut out,
    )
    .unwrap();
    // PL1: akaito nhận cả 4: +15.000 Xu khóa, 1 Đá cấp 5, 1 Đá cấp 6.
    assert_eq!(d.text, said(WelfareNotice::Claimed { n: 4 }));
    assert_eq!(d.claimed, [47, 48, 49, 50]);
    assert_eq!(p.character.xu_khoa, 448_262);
    assert_eq!((count(&p, 415), count(&p, 416)), (1, 1));
    assert_eq!(
        dots(&cat, 54, &p.welfare, Some(since), T + 484 * MIN) & DOT_ONLINE,
        0
    );
    let d = claim(
        &cat,
        &mut p,
        ONLINE,
        ALL,
        Some(since),
        T + 485 * MIN,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(d.text, said(WelfareNotice::Nothing));
    // Hôm sau: phút về 0, mốc nhận lại được khi đủ phút.
    let tomorrow = next_reset(T) + 3_600_000;
    assert_eq!(progress(ONLINE, 54, &p.welfare, None, tomorrow), 0);
    let s = credit(&mut p.welfare, tomorrow, tomorrow + 31 * MIN);
    let d = claim(
        &cat,
        &mut p,
        ONLINE,
        47,
        Some(s),
        tomorrow + 31 * MIN,
        &mut Outcome::default(),
    )
    .unwrap();
    assert!(d.ok);
    assert_eq!(p.welfare.online_claimed, [47]);
}

#[test]
fn full_bag_keeps_the_milestone_for_later() {
    let cat = cat();
    let mut p = player(1);
    let since = credit(&mut p.welfare, T, T + 200 * MIN);
    p.bag = full_bag();
    let now = T + 200 * MIN;
    let mut out = Outcome::default();
    let d = claim(&cat, &mut p, ONLINE, ALL, Some(since), now, &mut out).unwrap();
    // Hai mốc Xu khóa vào ví, hai mốc đá chờ túi trống.
    assert_eq!(
        d.text,
        said(WelfareNotice::ClaimedSome {
            n: 2,
            skipped: 2,
            reason: Box::new(crate::action::CommonError::FullBag.into())
        })
    );
    assert_eq!(d.claimed, [47, 49]);
    assert_eq!(p.character.xu_khoa, 15_000);
    assert_eq!(
        dots(&cat, 1, &p.welfare, Some(since), now) & DOT_ONLINE,
        DOT_ONLINE
    );
    let d = claim(
        &cat,
        &mut p,
        ONLINE,
        48,
        Some(since),
        now,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!((d.ok, &d.text), (false, &said(full_bag_refused())));
    p.bag.clear();
    let d = claim(
        &cat,
        &mut p,
        ONLINE,
        ALL,
        Some(since),
        now,
        &mut Outcome::default(),
    )
    .unwrap();
    assert_eq!(
        (&d.text, d.claimed.as_slice()),
        (&said(WelfareNotice::Claimed { n: 2 }), &[48, 50][..])
    );
    let st: Vec<u8> = statuses(&cat, ONLINE, 1, &p.welfare, Some(since), now)
        .iter()
        .map(|(_, s)| *s)
        .collect();
    assert_eq!(st, [CLAIMED; 4]);
}

#[test]
fn unknown_part_or_milestone_is_an_error() {
    let cat = cat();
    let mut p = player(54);
    let mut out = Outcome::default();
    assert_eq!(
        claim(&cat, &mut p, CHECK_IN, ALL, None, T, &mut out),
        Err(WelfareError::NoPart { part: CHECK_IN }.into())
    );
    assert_eq!(
        claim(&cat, &mut p, 9, ALL, None, T, &mut out),
        Err(WelfareError::NoPart { part: 9 }.into())
    );
    assert_eq!(
        claim(&cat, &mut p, LEVEL, 47, None, T, &mut out),
        Err(WelfareError::NoMilestone {
            id: 47,
            part: PartName::Level
        }
        .into()),
        "47 là mốc online"
    );
    let empty = Catalog::sample();
    assert!(!empty.welfare.enabled());
    assert_eq!(
        check_in(&empty, &mut p, T, 0, &mut out).unwrap_err(),
        GameError::from(WelfareError::Closed)
    );
    assert_eq!(dots(&empty, 54, &p.welfare, Some(T), T + DAY_MS), 0);
    assert_eq!(next_change(&empty, &p.welfare, Some(T), T), None);
}

#[test]
fn view_has_periods_progress_and_statuses() {
    let cat = cat();
    let mut p = player(54);
    check_in(&cat, &mut p, T, 0, &mut Outcome::default()).unwrap();
    let since = credit(&mut p.welfare, T, T + 45 * MIN);
    let v = view(&cat, &p, Some(since), T + 45 * MIN);
    assert_eq!(v.month, "2026-11");
    assert!(v.checked_today);
    assert_eq!((v.day, v.month_days, v.days), (20, 30, 0x0008_0000));
    assert_eq!(v.reset_at, next_reset(T));
    assert_eq!(v.gifts.len(), 10);
    let parts: Vec<(u8, PartName, &str, u32)> = v
        .parts
        .iter()
        .map(|p| (p.part, p.name, p.period.as_str(), p.progress))
        .collect();
    assert_eq!(
        parts,
        [
            (MONTH, PartName::Month, "2026-11", 1),
            (LEVEL, PartName::Level, "-", 54),
            (ONLINE, PartName::Online, "2026-11-20", 45),
        ]
    );
    let online: Vec<u8> = v.parts[2].rows.iter().map(|r| r.status).collect();
    assert_eq!(online, [READY, NOT_YET, NOT_YET, NOT_YET]);
    assert_eq!(
        dots(&cat, 54, &p.welfare, Some(since), T + 45 * MIN),
        DOT_ONLINE | DOT_LEVEL
    );
}

#[test]
fn bad_config_is_reported() {
    let mut cat = cat();
    cat.welfare.level[1].need = 5;
    cat.welfare.online[0].id = 303;
    cat.welfare.month[0].gift = Gift::default();
    cat.welfare.day[2].items[0] = (999_999, 0).into();
    cat.welfare.online[3].need = 2_000;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    let text = out.join("\n");
    for want in [
        "welfare.level: need phải tăng dần",
        "welfare.online 303: mã bị trùng",
        "welfare.month 299: quà rỗng",
        "welfare: quà ngày 2: vật phẩm 999999 không có",
        "số lượng vật phẩm 999999 phải lớn hơn 0",
        "welfare.online 50: need phải từ 1 tới 1440",
    ] {
        assert!(text.contains(want), "thiếu {want:?} trong:\n{text}");
    }
}

#[test]
fn an_unlocked_gift_item_lands_unlocked() {
    let mut cat = cat();
    for g in &mut cat.welfare.day {
        g.items = vec![
            (7, 1).into(),
            crate::items::RewardItem {
                item: 10001,
                qty: 2,
                locked: false,
            },
        ];
    }
    let mut p = player(54);
    assert!(
        check_in(&cat, &mut p, T, 0, &mut Outcome::default())
            .unwrap()
            .ok
    );
    let got = |id: u32| {
        p.bag
            .iter()
            .find(|b| b.item_id == id)
            .map(|b| (b.qty, b.locked))
    };
    assert_eq!(got(7), Some((1, true)), "dòng không ghi cờ: khoá như cũ");
    assert_eq!(got(10001), Some((2, false)), "dòng ghi false: không khoá");
}
