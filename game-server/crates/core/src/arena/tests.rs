use super::*;
use crate::model::Character;
use crate::npc_menu::{self, Action};

fn rules() -> ArenaRules {
    Catalog::builtin().arena
}

fn who(id: i64, level: u16, map: u16) -> Who {
    Who {
        id,
        level,
        map,
        zone: 0,
    }
}

#[test]
fn builtin_arena_is_m29_with_measured_numbers() {
    let cat = Catalog::builtin();
    let r = &cat.arena;
    assert_eq!(r.map, 29);
    assert_eq!(cat.map(29).map(|m| (m.width, m.height)), Some((2048, 704)));
    assert_eq!((r.duel_level, r.invite_secs, r.cooldown_secs), (10, 20, 30));
    for npc in [168, 169, 170] {
        assert_eq!(cat.npc(npc).map(|n| n.map), Some(29));
    }
    assert!(r.rules_text.starts_with("Trong Đấu Trường, từ cấp 10"));
    assert!(r.reward_text.ends_with("Thương nhân Lôi Đài."));
    // `[arena.ranked]` của world.toml mang số trận và thưởng chủ game chọn (admin production 12/12), còn lại như mặc định
    // (số gốc: arena::ranked::tests::builtin_ranked_rules_are_the_measured_defaults).
    let d = ranked::RankedRules::default();
    assert_ne!(r.ranked, d);
    assert_eq!(
        (
            r.ranked.days.as_slice(),
            r.ranked.start.as_str(),
            r.ranked.minutes
        ),
        (d.days.as_slice(), d.start.as_str(), d.minutes)
    );
}

#[test]
fn npc_rows_route_to_arena_actions() {
    let cat = Catalog::builtin();
    assert_eq!(
        npc_menu::action(&cat, 111, "Vào Đấu Trường"),
        Some(Action::ArenaEnter)
    );
    assert_eq!(
        npc_menu::action(&cat, 170, "Rời Đấu Trường"),
        Some(Action::ArenaLeave)
    );
    assert_eq!(
        npc_menu::action(&cat, 168, "Luật"),
        Some(Action::ArenaRules)
    );
    assert_eq!(
        npc_menu::action(&cat, 168, "Thưởng"),
        Some(Action::ArenaReward)
    );
    assert_eq!(
        npc_menu::action(&cat, 168, "Danh sách trận đấu"),
        Some(Action::ArenaMatches)
    );
    assert_eq!(npc_menu::action(&cat, 168, "Đóng"), Some(Action::Close));
    // Đấu Trường xếp hạng: bốn dòng đầu của Lôi Đài Quan.
    for (label, action) in [
        ("Báo danh", Action::RankedSignup),
        ("Rời hàng chờ", Action::RankedLeave),
        ("Điểm của tôi", Action::RankedPoints),
        ("Bảng xếp hạng", Action::RankedBoard),
    ] {
        assert_eq!(npc_menu::action(&cat, 168, label), Some(action));
    }
    // Lịch rỗng: tắt, các dòng báo "chưa mở".
    let mut off = cat.clone();
    off.arena.ranked.days.clear();
    assert_eq!(npc_menu::action(&off, 168, "Báo danh"), None);
    // Cửa hàng Lôi Đài: chưa có.
    assert_eq!(npc_menu::action(&cat, 169, "Cửa hàng Lôi Đài"), None);
    // Dòng vào chỉ của Vệ Binh.
    assert_eq!(npc_menu::action(&cat, 102, "Vào Đấu Trường"), None);
}

#[test]
fn enter_and_leave_move_the_character() {
    let cat = Catalog::builtin();
    let mut p = Player {
        character: Character {
            map: 1,
            x: 1183,
            y: 704,
            level: 30,
            ..Character::default()
        },
        ..Player::default()
    };
    let mut out = Outcome::default();
    enter(&cat, &mut p, &mut out).unwrap();
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (29, 392, 544)
    );
    leave(&cat, &mut p, &mut out).unwrap();
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (1, 1183, 704)
    );
}

#[test]
fn check_follows_the_client_order() {
    let r = rules();
    assert_eq!(
        check(&r, who(1, 50, 29), who(1, 50, 29)),
        Err(ArenaError::SelfTarget)
    );
    assert_eq!(
        check(&r, who(1, 9, 29), who(2, 50, 29)),
        Err(ArenaError::LowLevel { level: 10 })
    );
    assert_eq!(
        check(&r, who(1, 50, 29), who(2, 9, 29)),
        Err(ArenaError::TargetLowLevel { level: 10 })
    );
    assert_eq!(
        check(&r, who(1, 50, 1), who(2, 50, 29)),
        Err(ArenaError::NotHere)
    );
    assert_eq!(
        check(&r, who(1, 50, 29), who(2, 50, 1)),
        Err(ArenaError::TargetGone)
    );
    let other_zone = Who {
        zone: 1,
        ..who(2, 50, 29)
    };
    assert_eq!(
        check(&r, who(1, 50, 29), other_zone),
        Err(ArenaError::TargetGone)
    );
    assert_eq!(check(&r, who(1, 10, 29), who(2, 10, 29)), Ok(()));
    let off = ArenaRules::default();
    assert_eq!(
        check(&off, who(1, 50, 29), who(2, 50, 29)),
        Err(ArenaError::Closed)
    );
}

#[test]
fn reinvite_waits_thirty_seconds_from_the_last_invite() {
    let r = rules();
    let mut inv = Invites::default();
    let flags = Flags::default();
    let first = inv.invite(&r, 1, 2, flags, 1_000).unwrap();
    // Từ chối rồi vẫn phải chờ; DT3: 24 giây sau còn 6.
    inv.answer(&r, first.id, 2, false, 3_000).unwrap();
    assert_eq!(
        inv.invite(&r, 1, 2, flags, 21_500),
        Err(ArenaError::Wait { secs: 10 })
    );
    assert_eq!(
        inv.invite(&r, 1, 2, flags, 25_000),
        Err(ArenaError::Wait { secs: 6 })
    );
    // Người khác, chiều ngược lại: không chờ.
    assert!(inv.invite(&r, 2, 1, flags, 2_000).is_ok());
    assert!(inv.invite(&r, 1, 3, flags, 2_000).is_ok());
    assert!(inv.invite(&r, 1, 2, flags, 31_000).is_ok());
}

#[test]
fn answers_expire_after_twenty_seconds_and_only_the_invitee_answers() {
    let r = rules();
    let mut inv = Invites::default();
    let flags = Flags {
        watch: true,
        no_skills: true,
    };
    let i = inv.invite(&r, 1, 2, flags, 0).unwrap();
    assert_eq!(
        inv.answer(&r, i.id, 1, true, 1_000),
        Err(ArenaError::Expired)
    );
    let got = inv.answer(&r, i.id, 2, true, 19_999).unwrap();
    assert_eq!(got.flags, flags);
    assert_eq!(
        inv.answer(&r, i.id, 2, true, 19_999),
        Err(ArenaError::Expired)
    );
    let late = inv.invite(&r, 1, 3, flags, 0).unwrap();
    assert_eq!(
        inv.answer(&r, late.id, 3, true, 20_000),
        Err(ArenaError::Expired)
    );
}

#[test]
fn auto_refusal_at_expiry_still_reaches_the_inviter() {
    // DT3: hết 20 giây client người được mời tự gửi từ chối, người mời nhận "từ chối" như bấm nút. Client đếm từ lúc gói
    // mời tới nên từ chối tới server sau 20 giây một chút.
    let r = rules();
    let mut inv = Invites::default();
    let flags = Flags::default();
    let i = inv.invite(&r, 1, 2, flags, 0).unwrap();
    // Lời mời khác làm `prune` chạy lúc từ chối còn trên đường: lời mời vẫn còn.
    inv.invite(&r, 5, 6, flags, 21_000).unwrap();
    let got = inv.answer(&r, i.id, 2, false, 21_500).unwrap();
    assert_eq!((got.from, got.to), (1, 2));
    // Đồng ý cùng lúc đó: hết hạn.
    let j = inv.invite(&r, 3, 4, flags, 0).unwrap();
    assert_eq!(
        inv.answer(&r, j.id, 4, true, 20_000),
        Err(ArenaError::Expired)
    );
    // Từ chối quá phần chờ thêm: hết hạn như trả lời muộn (DT3, 43 giây).
    let k = inv.invite(&r, 7, 8, flags, 0).unwrap();
    let grace = (r.invite_secs as u64 + REFUSE_GRACE_SECS) * 1000;
    assert_eq!(
        inv.answer(&r, k.id, 8, false, grace),
        Err(ArenaError::Expired)
    );
    let k2 = inv.invite(&r, 9, 8, flags, 0).unwrap();
    assert!(inv.answer(&r, k2.id, 8, false, grace - 1).is_ok());
}

#[test]
fn drop_all_forgets_invites_of_a_player() {
    let r = rules();
    let mut inv = Invites::default();
    inv.invite(&r, 1, 2, Flags::default(), 0).unwrap();
    inv.invite(&r, 3, 1, Flags::default(), 0).unwrap();
    inv.invite(&r, 3, 4, Flags::default(), 0).unwrap();
    inv.drop_all(1);
    assert_eq!(inv.pending().len(), 1);
}

fn side(level: u16, agility: u32) -> Contender {
    Contender { level, agility }
}

#[test]
fn level_rule_higher_level_goes_first() {
    let r = FirstRules {
        duel: FirstBy::Level,
        ranked: FirstBy::Coin,
        cap: 80,
    };
    assert_eq!(
        first(&r, false, side(121, 0), side(105, 999), 0.99),
        Side::Player
    );
    assert_eq!(
        first(&r, false, side(105, 999), side(121, 0), 0.0),
        Side::Mob
    );
    assert_eq!(
        first(&r, false, side(50, 1), side(50, 9), 0.49),
        Side::Player
    );
    assert_eq!(first(&r, false, side(50, 1), side(50, 9), 0.5), Side::Mob);
    // Xếp hạng theo `ranked` (Coin): cấp không đổi gì.
    assert_eq!(first(&r, true, side(121, 0), side(105, 0), 0.6), Side::Mob);
}

#[test]
fn agility_rule_is_a_weighted_draw_within_the_cap() {
    let c = |a, b, cap| first_chance(FirstBy::Agility, cap, side(1, a), side(200, b));
    assert!((c(300, 100, 80) - 0.75).abs() < 1e-9);
    assert!((c(100, 300, 80) - 0.25).abs() < 1e-9);
    // Chênh quá thì chặn 80 / 20; hai bên cộng lại luôn 100 %.
    assert!((c(1000, 10, 80) - 0.8).abs() < 1e-9);
    assert!((c(10, 1000, 80) - 0.2).abs() < 1e-9);
    assert!((c(0, 0, 80) - 0.5).abs() < 1e-9);
    assert!((c(5, 0, 100) - 1.0).abs() < 1e-9);
    assert!((c(5, 0, 50) - 0.5).abs() < 1e-9);
    // `cap` ngoài 50–100 (bản lưu hỏng) vẫn chặn trong khoảng đó.
    assert!((c(5, 0, 30) - 0.5).abs() < 1e-9);
    let r = FirstRules::default();
    assert_eq!(
        first(&r, false, side(1, 300), side(200, 100), 0.74),
        Side::Player
    );
    assert_eq!(
        first(&r, true, side(1, 300), side(200, 100), 0.76),
        Side::Mob
    );
}

#[test]
fn coin_rule_is_half_half() {
    let a = side(150, 999);
    let b = side(10, 0);
    assert_eq!(first_chance(FirstBy::Coin, 80, a, b), 0.5);
}

#[test]
fn watch_check_needs_the_arena_a_free_viewer_and_a_watchable_match() {
    use crate::action::CommonError;
    let cat = Catalog::builtin();
    let r = &cat.arena;
    let here = Viewer {
        map: r.map,
        busy: false,
    };
    let open = Some(Flags {
        watch: true,
        no_skills: false,
    });
    assert_eq!(watch_check(r, here, open), Ok(()));
    assert_eq!(
        watch_check(r, Viewer { map: 1, ..here }, open),
        Err(ArenaError::WatchNotHere.into())
    );
    assert_eq!(
        watch_check(r, Viewer { busy: true, ..here }, open),
        Err(CommonError::InBattle.into())
    );
    assert_eq!(
        watch_check(r, here, None),
        Err(ArenaError::MatchGone.into())
    );
    let hidden = Some(Flags {
        watch: false,
        no_skills: true,
    });
    assert_eq!(
        watch_check(r, here, hidden),
        Err(ArenaError::MatchGone.into())
    );
    let mut off = r.clone();
    off.map = 0;
    assert_eq!(
        watch_check(&off, here, open),
        Err(ArenaError::Closed.into())
    );
}

fn prize_rules() -> PrizeRules {
    PrizeRules {
        enabled: true,
        ..Default::default()
    }
}

#[test]
fn a_prize_needs_an_open_currency_and_a_stake_in_range() {
    use crate::wallet::Currency;
    let r = prize_rules();
    let p = r.prize(Some(Currency::Xu), 10_000).unwrap();
    assert_eq!((p.stake, p.fee(), p.payout()), (10_000, 2_000, 18_000));
    // Phí làm tròn xuống: tổng 22 Kim, 10% là 2.
    let p = r.prize(Some(Currency::Kim), 11).unwrap();
    assert_eq!((p.fee(), p.payout()), (2, 20));
    for stake in [0, 999, 1_000_001, u64::MAX] {
        assert_eq!(
            r.prize(Some(Currency::Xu), stake),
            Err(ArenaError::PrizeRange {
                currency: Currency::Xu,
                min: 1_000,
                max: 1_000_000
            })
        );
    }
    // Xu khóa, mã lạ, loại tiền đang tắt, cả mục đang tắt.
    let no_kim = PrizeRules { kim: false, ..r };
    let off = PrizeRules::default();
    for (r, c) in [
        (&r, Some(Currency::XuKhoa)),
        (&r, None),
        (&no_kim, Some(Currency::Kim)),
        (&off, Some(Currency::Xu)),
    ] {
        assert_eq!(r.prize(c, 1_000), Err(ArenaError::PrizeOff));
    }
}

#[test]
fn holding_takes_both_stakes_or_refuses() {
    use super::prize::{hold, Purse};
    use crate::action::CommonError;
    use crate::model::{Character, PinLock};
    use crate::pin_lock::PinLockError;
    use crate::wallet::Currency;
    const NOW: u64 = 1_000;
    let prize = prize_rules().prize(Some(Currency::Xu), 1_000).unwrap();
    let who = |name: &str, xu| Character {
        name: name.into(),
        xu,
        xu_khoa: 9_999,
        ..Default::default()
    };
    let hold_both = |mut me: Character, my_today, mut foe: Character, foe_today| {
        let r = hold(
            &prize,
            3,
            Purse {
                character: &mut me,
                today: my_today,
            },
            Purse {
                character: &mut foe,
                today: foe_today,
            },
            NOW,
        );
        r.map(|()| (me.xu, foe.xu, me.xu_khoa))
    };
    let run = |my_xu, my_today, foe_xu, foe_today| {
        hold_both(who("An", my_xu), my_today, who("Bình", foe_xu), foe_today)
    };
    assert_eq!(run(1_500, 2, 1_000, 0), Ok((500, 0, 9_999)));
    let currency = Currency::Xu;
    assert_eq!(
        run(999, 0, 1_000, 0),
        Err(CommonError::NoMoney { currency }.into())
    );
    let name = "Bình".to_string();
    assert_eq!(
        run(1_000, 0, 999, 0),
        Err(ArenaError::PrizeFoeNoMoney {
            name: name.clone(),
            currency
        }
        .into())
    );
    assert_eq!(
        run(1_000, 3, 1_000, 0),
        Err(ArenaError::PrizePerDay { max: 3 }.into())
    );
    assert_eq!(
        run(1_000, 0, 1_000, 3),
        Err(ArenaError::PrizeFoePerDay {
            name: name.clone(),
            max: 3
        }
        .into())
    );
    // Đồ của một bên đã khoá: không trừ ai.
    let pinned = |name, open_until| Character {
        pin_lock: Some(PinLock {
            salt: [0; 16],
            hash: [0; 32],
            set_at: 0,
            auto_minutes: None,
            open_until,
            device: String::new(),
            fails: 0,
            blocked_until: 0,
        }),
        ..who(name, 1_000)
    };
    let (an, foe) = (|| who("An", 1_000), || who("Bình", 1_000));
    assert_eq!(
        hold_both(an(), 0, pinned("Bình", NOW), 0),
        Err(PinLockError::FoeLocked { name }.into())
    );
    assert_eq!(
        hold_both(pinned("An", 0), 0, foe(), 0),
        Err(PinLockError::Locked.into())
    );
    assert_eq!(
        hold_both(pinned("An", NOW + 1), 0, pinned("Bình", NOW + 1), 0),
        Ok((0, 0, 9_999))
    );
}

#[test]
fn a_full_wallet_is_paid_by_mail() {
    use super::prize::pay_out;
    use crate::action::test_translate;
    use crate::data::XU_MAX;
    use crate::model::Character;
    use crate::wallet::Currency;
    let prize = prize_rules().prize(Some(Currency::Kim), 100).unwrap();
    let text = test_translate();
    let mut c = Character::default();
    let won = PrizeEnd::Won(1);
    let (amount, mail) = pay_out(&prize, won, &mut c, false, "k".into(), text);
    assert_eq!((amount, mail.is_none(), c.kim), (180, true, 180));
    c.kim = XU_MAX - 179;
    let (amount, mail) = pay_out(&prize, won, &mut c, false, "k".into(), text);
    let mail = mail.unwrap();
    assert_eq!((amount, c.kim), (180, XU_MAX - 179));
    assert_eq!(
        (mail.xu, mail.kim, mail.key.as_deref()),
        (0, 180, Some("k"))
    );
    // Hoàn: đúng phần đã góp, không phí; `by_mail` thì luôn vào thư.
    c.kim = 0;
    let (amount, mail) = pay_out(&prize, PrizeEnd::Refund, &mut c, true, "k".into(), text);
    assert_eq!((amount, c.kim, mail.unwrap().kim), (100, 0, 100));
}

#[test]
fn bad_prize_rules_are_reported() {
    let problems = |f: fn(&mut PrizeRules)| {
        let mut r = prize_rules();
        f(&mut r);
        let mut out = Vec::new();
        super::prize::problems(&r, &mut out);
        out.len()
    };
    assert_eq!(problems(|_| {}), 0);
    assert_eq!(problems(|r| r.fee_percent = 51), 1);
    assert_eq!(problems(|r| r.xu_min = 0), 1);
    assert_eq!(problems(|r| r.kim_max = 1), 1);
    assert_eq!(problems(|r| r.xu_max = u64::MAX), 1);
    assert_eq!(problems(|r| (r.xu, r.kim) = (false, false)), 1);
}
