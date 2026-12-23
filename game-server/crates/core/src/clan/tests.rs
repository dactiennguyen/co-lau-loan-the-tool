use super::*;
use crate::common::time::DAY_MS;
use crate::data::Catalog;
use crate::items::Grant;

/// Thứ Tư 2026-12-02 12:00 giờ Việt Nam (ms).
const NOW: u64 = 1_796_187_600_000;

fn actor(id: i64, level: u16) -> Actor {
    Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level,
    }
}

fn err(e: ClanError) -> GameError {
    e.into()
}

/// Sổ có một sứ quân "SuQuanA" (mã 1) do nhân vật 1 lập.
fn book() -> Book {
    let mut b = Book::default();
    let plan = b.create(&actor(1, 40), "SuQuanA", 2, 0, NOW).unwrap();
    b.apply(&plan);
    b
}

fn join(b: &mut Book, id: i64) {
    let plan = b.apply_to(&actor(id, 50), 1, NOW).unwrap();
    b.apply(&plan);
    let plan = b.approve(1, id, NOW).unwrap();
    b.apply(&plan);
}

#[test]
fn measured_numbers() {
    assert_eq!(def().capacity(1), 20);
    assert_eq!(def().capacity(3), 30);
    assert_eq!(def().capacity(5), 40);
    assert_eq!(def().upkeep(1), 0);
    assert_eq!(def().upkeep(3), 15_000);
    assert_eq!(def().upkeep(5), 25_000);
    assert_eq!(def().next_level(2).map(|n| n.1), Some(100_000));
    assert_eq!(def().next_level(3), Some((9_500, 150_000)));
    assert_eq!(def().next_level(4).map(|n| n.1), Some(250_000));
    assert_eq!(def().next_level(5), Some((29_500, 350_000)));
    assert_eq!(def().next_level(MAX_LEVEL), None);
}

#[test]
fn rights_follow_the_role_functions_of_the_client() {
    use Role::*;
    let all = [Soldier, Elite, Commander, Strategist, Leader];
    let review: Vec<_> = all.iter().map(|r| r.can_review()).collect();
    assert_eq!(review, [false, false, true, true, true]);
    let manage: Vec<_> = all.iter().map(|r| r.can_manage()).collect();
    assert_eq!(manage, [false, false, false, true, true]);
    assert!(Strategist.can_kick(Commander) && !Strategist.can_kick(Strategist));
    assert!(Leader.can_kick(Strategist) && !Leader.can_kick(Leader));
    assert!(!Commander.can_kick(Soldier));
    assert_eq!(Soldier.choices(), &[Commander, Strategist]);
    assert_eq!(Elite.choices(), &[Commander, Strategist]);
    assert_eq!(Commander.choices(), &[Soldier, Strategist]);
    assert_eq!(Strategist.choices(), &[Soldier, Commander]);
    assert!(Leader.choices().is_empty());
}

#[test]
fn names() {
    assert_eq!(clean_name("  Sứ Quân 1 "), Ok("Sứ Quân 1".into()));
    let bad = ClanError::BadName { min: 4, max: 14 };
    assert_eq!(clean_name("abc"), Err(bad.clone()));
    assert_eq!(clean_name("abcdefghijklmno"), Err(bad.clone()));
    assert_eq!(clean_name("hai  dau"), Err(bad.clone()));
    assert_eq!(clean_name("ten_xau"), Err(bad));
}

#[test]
fn create_charges_kim_and_makes_a_leader() {
    let b = Book::default();
    assert_eq!(
        b.create(&actor(1, 29), "SuQuanA", 0, 0, NOW),
        Err(err(ClanError::LevelTooLow { need: 30 }))
    );
    assert_eq!(
        b.create(&actor(1, 30), "SuQuanA", 8, 0, NOW),
        Err(err(ClanError::BadFlag))
    );
    let plan = b.create(&actor(1, 30), "SuQuanA", 7, 0, NOW).unwrap();
    assert_eq!(
        plan.charge,
        Some(Charge {
            currency: Currency::Kim,
            amount: 500
        })
    );
    let c = &plan.save[0];
    assert_eq!((c.id, c.level, c.members[0].role), (1, 1, Role::Leader));
    let b = book();
    assert_eq!(
        b.create(&actor(2, 30), "suquana", 0, 0, NOW),
        Err(err(ClanError::NameTaken))
    );
    assert_eq!(
        b.create(&actor(1, 30), "Khac", 0, 0, NOW),
        Err(err(ClanError::AlreadyInClan))
    );
}

#[test]
fn apply_review_approve() {
    let mut b = book();
    let plan = b.apply_to(&actor(2, 50), 1, NOW).unwrap();
    assert_eq!(
        plan.notice,
        Some(ClanNotice::Applied {
            name: "SuQuanA".into()
        })
    );
    b.apply(&plan);
    assert_eq!(b.applied(2, NOW), vec![1]);
    assert_eq!(
        b.apply_to(&actor(2, 50), 1, NOW),
        Err(err(ClanError::AlreadyApplied))
    );
    // Quân sĩ không duyệt được.
    join(&mut b, 3);
    assert_eq!(b.approve(3, 2, NOW), Err(err(ClanError::NoRight)));
    let plan = b.approve(1, 2, NOW).unwrap();
    assert_eq!(plan.tags, vec![2]);
    b.apply(&plan);
    assert_eq!(
        b.tag(&CampRules::default(), 2).map(|t| (t.clan, t.role)),
        Some((1, Role::Soldier))
    );
    assert!(b.clan(1).unwrap().applications.is_empty());
    assert_eq!(b.mates(2).len(), 3);
}

/// Người đang có đơn chờ đổi tên: đơn mang tên mới, nên lúc được duyệt thành viên có tên mới.
#[test]
fn a_waiting_application_takes_the_new_name() {
    let mut b = book();
    let plan = b.apply_to(&actor(2, 50), 1, NOW).unwrap();
    b.apply(&plan);
    b.rename_applicant(2, "TenMoi02");
    assert_eq!(b.clan(1).unwrap().applications[0].name, "TenMoi02");
    let plan = b.approve(1, 2, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!(
        c.members.iter().find(|m| m.id == 2).unwrap().name,
        "TenMoi02"
    );
    // Người không có đơn nào: không đổi gì.
    b.rename_applicant(99, "Khac");
}

#[test]
fn applications_expire_after_48_hours() {
    let mut b = book();
    let plan = b.apply_to(&actor(2, 50), 1, NOW).unwrap();
    b.apply(&plan);
    let later = NOW + 48 * HOUR_MS;
    assert!(b.applied(2, later).is_empty());
    assert_eq!(
        b.approve(1, 2, later),
        Err(err(ClanError::NoSuchApplication))
    );
}

#[test]
fn auto_admission_joins_at_once_and_closed_refuses() {
    let mut b = book();
    let plan = b.set_admission(1, Admission::Auto, 60, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(
        b.apply_to(&actor(2, 59), 1, NOW),
        Err(err(ClanError::LevelTooLow { need: 60 }))
    );
    let plan = b.apply_to(&actor(2, 60), 1, NOW).unwrap();
    assert_eq!(
        plan.notice,
        Some(ClanNotice::Joined {
            name: "SuQuanA".into()
        })
    );
    b.apply(&plan);
    assert!(b.clan_of(2).is_some());
    let plan = b.set_admission(1, Admission::Closed, 10, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(
        b.apply_to(&actor(3, 60), 1, NOW),
        Err(err(ClanError::Closed))
    );
    assert_eq!(
        b.set_admission(1, Admission::Review, 9, NOW),
        Err(err(ClanError::BadMinLevel { min: 10, max: 300 }))
    );
}

#[test]
fn leave_waits_24_hours_kick_does_not() {
    let mut b = book();
    join(&mut b, 2);
    join(&mut b, 3);
    assert_eq!(b.leave(1, NOW), Err(err(ClanError::LeaderCannotLeave)));
    let plan = b.leave(2, NOW).unwrap();
    assert_eq!(plan.waits, vec![(2, NOW + 24 * HOUR_MS)]);
    b.apply(&plan);
    assert_eq!(
        b.apply_to(&actor(2, 50), 1, NOW + HOUR_MS),
        Err(err(ClanError::MustWait {
            hours: 23,
            minutes: 0
        }))
    );
    assert!(b.apply_to(&actor(2, 50), 1, NOW + 24 * HOUR_MS).is_ok());
    let plan = b.kick(1, 3, NOW).unwrap();
    assert!(plan.waits.is_empty());
    b.apply(&plan);
    assert!(b.clan_of(3).is_none());
}

#[test]
fn roles_transfer_and_limits() {
    let mut b = book();
    for id in 2..=8 {
        join(&mut b, id);
    }
    assert_eq!(
        b.set_role(1, 2, Role::Elite, NOW),
        Err(err(ClanError::BadRole))
    );
    for id in 2..=3 {
        let plan = b.set_role(1, id, Role::Strategist, NOW).unwrap();
        b.apply(&plan);
    }
    assert_eq!(
        b.set_role(1, 4, Role::Strategist, NOW),
        Err(err(ClanError::RoleFull { max: 2 }))
    );
    // Quân sư trục xuất được Quân sĩ, không trục xuất được Quân sư khác.
    assert_eq!(b.kick(2, 3, NOW), Err(err(ClanError::NoRight)));
    assert!(b.kick(2, 4, NOW).is_ok());
    assert_eq!(
        b.transfer(1, 5, NOW),
        Err(err(ClanError::TransferTooNew { days: 3 }))
    );
    let plan = b.transfer(1, 5, NOW + 3 * DAY_MS).unwrap();
    b.apply(&plan);
    assert_eq!(b.tag(&CampRules::default(), 5).unwrap().role, Role::Leader);
    assert_eq!(b.tag(&CampRules::default(), 1).unwrap().role, Role::Soldier);
}

#[test]
fn donate_gives_merit_up_to_50_a_week() {
    let mut b = book();
    assert_eq!(
        b.donate(1, 999, NOW),
        Err(err(ClanError::DonateTooSmall { min: 1_000 }))
    );
    let plan = b.donate(1, 10_000, NOW).unwrap();
    assert_eq!(
        plan.charge,
        Some(Charge {
            currency: Currency::Xu,
            amount: 10_000
        })
    );
    assert_eq!(
        plan.notice,
        Some(ClanNotice::Donated {
            xu: 10_000,
            merit: 50
        })
    );
    b.apply(&plan);
    let plan = b.donate(1, 2_000, NOW).unwrap();
    assert_eq!(
        plan.notice,
        Some(ClanNotice::Donated {
            xu: 2_000,
            merit: 0
        })
    );
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.fund, c.members[0].merit_week), (12_000, 50));
}

#[test]
fn upgrade_needs_prestige_and_spends_fund() {
    let mut b = book();
    assert_eq!(
        b.upgrade(1, NOW),
        Err(err(ClanError::NeedPrestige { need: 1_000 }))
    );
    let mut c = b.clan(1).unwrap().clone();
    c.prestige = 1_000;
    c.fund = 60_000;
    b.apply(&Plan::saving(c));
    let plan = b.upgrade(1, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.level, c.fund, c.prestige), (2, 10_000, 1_000));
    assert_eq!(c.capacity(&def()), 25);
}

#[test]
fn a_new_week_pays_upkeep_and_promotes_elites() {
    let mut b = book();
    join(&mut b, 2);
    join(&mut b, 3);
    let mut c = b.clan(1).unwrap().clone();
    c.level = 3;
    c.fund = 20_000;
    c.members[1].merit_week = 30;
    c.members[2].role = Role::Elite;
    c.members[2].merit_week = 29;
    b.apply(&Plan::saving(c));
    let plan = b.tick(NOW + 7 * DAY_MS);
    assert_eq!(plan.save.len(), 1);
    let c = &plan.save[0];
    assert_eq!(c.fund, 5_000);
    assert_eq!(c.members[1].role, Role::Elite);
    assert_eq!(c.members[2].role, Role::Soldier);
    assert_eq!(c.members[1].merit_week, 0);
    assert!(c
        .logs
        .iter()
        .any(|l| l.line == ClanLog::UpkeepPaid { xu: 15_000 }));
    b.apply(&plan);
    // Tuần sau không đủ quân lương.
    let plan = b.tick(NOW + 14 * DAY_MS);
    assert_eq!(plan.save[0].unpaid_weeks, 1);
}

/// Một việc mang giờ cũ hơn sổ (trận thắng xếp hàng trước 00:00 thứ Hai, chạy sau khi sổ đã sang tuần; lần quét lấy giờ
/// trước khi chờ khoá) không kéo sổ lùi về tuần trước: tiến độ tuần mới giữ nguyên, duy trì không bị trừ lần nữa.
#[test]
fn an_older_clock_never_rolls_the_week_back() {
    let mut b = book();
    join(&mut b, 2);
    let mut c = b.clan(1).unwrap().clone();
    c.level = 3;
    c.fund = 40_000;
    b.apply(&Plan::saving(c));
    // Chủ nhật 23:59 và thứ Hai 00:01 kế đó.
    let sunday = NOW + 4 * DAY_MS + 12 * 60 * 60_000 - 60_000;
    let monday = sunday + 2 * 60_000;
    assert_eq!(week_of(sunday), week_of(NOW));
    assert_eq!(week_of(monday), week_of(NOW) + 1);
    // Trận thắng lúc 00:01 đưa sổ sang tuần mới (trả duy trì một lần) và tính vào tuần mới.
    b.battle_won(2, monday);
    let c = b.clan(1).unwrap();
    assert_eq!((c.week, c.fund, c.wins_week), (week_of(monday), 25_000, 1));
    // Việc mang giờ 23:59 tới sau: không lùi tuần.
    b.battle_won(2, sunday);
    let plan = b.tick(sunday);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.week, c.fund, c.wins_week), (week_of(monday), 25_000, 2));
    assert_eq!(c.member(2).unwrap().wins_week, 2);
    let paid = |c: &Clan| {
        let line = ClanLog::UpkeepPaid { xu: 15_000 };
        c.logs.iter().filter(|l| l.line == line).count()
    };
    assert_eq!(paid(c), 1, "duy trì chỉ trả một lần");
    // Giờ lại tới thứ Hai: vẫn cùng tuần, không sang tuần lần hai.
    let plan = b.tick(monday + 60_000);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.week, c.fund, paid(c)), (week_of(monday), 25_000, 1));
}

#[test]
fn disband_after_24_hours_unless_cancelled() {
    let mut b = book();
    join(&mut b, 2);
    assert_eq!(
        b.disband(1, "SuQuan", NOW),
        Err(err(ClanError::WrongName {
            name: "SuQuanA".into()
        }))
    );
    let plan = b.disband(1, "SuQuanA", NOW).unwrap();
    b.apply(&plan);
    assert!(b.tick(NOW + DAY_MS - 1).delete.is_empty());
    let plan = b.cancel_disband(1, NOW).unwrap();
    b.apply(&plan);
    let plan = b.disband(1, "SuQuanA", NOW).unwrap();
    b.apply(&plan);
    let plan = b.tick(NOW + DAY_MS);
    assert_eq!(plan.delete, vec![1]);
    assert_eq!(plan.tags, vec![1, 2]);
    b.apply(&plan);
    assert!(b.clan_of(2).is_none());
    assert_eq!(b.wait_until(2, NOW + DAY_MS), 0);
}

#[test]
fn battle_wins_add_prestige_and_reach_the_goal() {
    let mut b = book();
    for _ in 0..def().win_prestige_week + 5 {
        b.battle_won(1, NOW);
    }
    let c = b.clan(1).unwrap();
    assert_eq!(c.prestige, def().win_prestige_week as u64);
    assert_eq!(b.dirty().len(), 1);
    let mut c = c.clone();
    c.wins_week = def().goal_wins - 1;
    b.apply(&Plan::saving(c));
    assert_eq!(b.battle_won(1, NOW), Some((1, ClanSay::Goal)));
    assert_eq!(b.battle_won(1, NOW), None);
    assert_eq!(
        b.clan(1).unwrap().prestige,
        def().win_prestige_week as u64 + def().goal_prestige
    );
}

#[test]
fn list_pages_and_ranking() {
    let mut b = Book::default();
    for id in 1..=12 {
        let plan = b
            .create(&actor(id, 40), &format!("SuQuan{id:02}"), 0, 0, NOW)
            .unwrap();
        b.apply(&plan);
    }
    let p = b.list("", 2, 99, NOW);
    assert_eq!((p.page, p.pages, p.rows.len()), (2, 2, 2));
    let p = b.list("quan1", 1, 99, NOW);
    assert_eq!(p.rows.len(), 3);
    let mut c = b.clan(5).unwrap().clone();
    c.level = 2;
    b.apply(&Plan::saving(c));
    assert_eq!(b.ranking()[0].id, 5);
    assert_eq!(b.list("", 1, 99, NOW).rows[0].id, 5);
}

#[test]
fn invites() {
    let mut b = book();
    join(&mut b, 2);
    assert_eq!(
        b.check_invite(2, &actor(3, 10), NOW).map(|c| c.id),
        Err(err(ClanError::NoRight))
    );
    assert_eq!(b.check_invite(1, &actor(3, 10), NOW).map(|c| c.id), Ok(1));
    let plan = b
        .accept_invite(&actor(3, 10), 1, "NguoiChoi1", NOW)
        .unwrap();
    b.apply(&plan);
    assert_eq!(b.tag(&CampRules::default(), 3).unwrap().clan, 1);
    assert_eq!(
        b.check_invite(1, &actor(3, 10), NOW).map(|c| c.id),
        Err(err(ClanError::TargetInClan))
    );
}

/// Sổ có sứ quân mẫu ở `level` với `fund` Quân lương, thành viên 2 (Quân sĩ, vào từ 4 ngày trước, 300 quân công).
fn camp_book(level: u8, fund: u64) -> Book {
    let mut b = book();
    join(&mut b, 2);
    let c = b.clans.get_mut(&1).unwrap();
    c.level = level;
    c.fund = fund;
    let m = c.member_mut(2).unwrap();
    m.joined_at = NOW - 4 * DAY_MS;
    m.merit_total = 300;
    b
}

#[test]
fn research_needs_the_role_the_clan_level_and_the_fund() {
    let cat = Catalog::builtin();
    let r = &cat.clan_camp;
    let b = camp_book(1, 1_000_000);
    assert_eq!(b.research(r, 2, 1, NOW), Err(err(ClanError::NoRight)));
    assert_eq!(
        b.research(r, 1, 1, NOW),
        Err(err(ClanError::TacticLocked { level: 2 }))
    );
    assert_eq!(b.research(r, 1, 99, NOW), Err(err(ClanError::NoSuchTactic)));
    let b = camp_book(5, 40_000);
    assert_eq!(
        b.research(r, 1, 1, NOW),
        Err(err(ClanError::NeedFund { need: 50_000 }))
    );
    let mut b = camp_book(5, 400_000);
    let plan = b.research(r, 1, 2, NOW).unwrap();
    b.apply(&plan);
    let plan = b.research(r, 1, 2, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    // Trận pháp cấp 1 tiêu 50.000, cấp 2 100.000 (nhật ký guild.jsonl:321).
    assert_eq!(c.fund, 250_000);
    assert_eq!(c.tactics.get(&2), Some(&2));
    assert_eq!(
        c.logs[0].line,
        ClanLog::Research {
            name: "NguoiChoi1".into(),
            tactic: "Trận pháp".into(),
            level: 2,
            cost: 100_000
        }
    );
    let rows = b.tactics(r, 2).unwrap();
    assert_eq!(rows.len(), 7);
    assert_eq!(
        rows[1],
        TacticRow {
            id: 2,
            level: 2,
            max: 5,
            need: 3,
            cost: 200_000,
            active: true
        }
    );
    assert_eq!(rows[6].cost, 500_000);
    assert_eq!(b.tactics(r, 99), Err(ClanError::NotInClan));
}

#[test]
fn uy_danh_has_one_level() {
    let cat = Catalog::builtin();
    let r = &cat.clan_camp;
    let mut b = camp_book(10, 2_000_000);
    let plan = b.research(r, 1, 7, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(b.research(r, 1, 7, NOW), Err(err(ClanError::TacticMax)));
    assert_eq!(b.tactics(r, 1).unwrap()[6].cost, 0);
}

#[test]
fn bonus_counts_only_working_tactics() {
    let cat = Catalog::builtin();
    let r = &cat.clan_camp;
    let mut b = camp_book(5, 0);
    b.clans.get_mut(&1).unwrap().tactics = [(1, 2), (4, 3), (2, 5)].into_iter().collect();
    assert_eq!(b.bonus(r, 2, TacticEffect::MobExp), 4);
    assert_eq!(b.bonus(r, 2, TacticEffect::MapXuKhoa), 3);
    assert_eq!(b.bonus(r, 2, TacticEffect::None), 0);
    assert_eq!(b.bonus(r, 99, TacticEffect::MobExp), 0);
    // Thiếu lương: tạm ngưng, dòng tắt `active`.
    b.clans.get_mut(&1).unwrap().unpaid_weeks = 1;
    assert_eq!(b.bonus(r, 2, TacticEffect::MobExp), 0);
    assert!(b.tactics(r, 2).unwrap().iter().all(|t| !t.active));
}

#[test]
fn buy_checks_in_the_order_of_the_client_then_the_stay() {
    let cat = Catalog::builtin();
    let r = &cat.clan_camp;
    let mut b = camp_book(5, 0);
    assert_eq!(
        b.buy(&cat, 2, 6, 1, NOW).map(|x| x.1),
        Err(err(ClanError::SupplyLocked { level: 8 }))
    );
    assert_eq!(
        b.buy(&cat, 2, 99, 1, NOW).map(|x| x.1),
        Err(err(ClanError::NoSuchSupply))
    );
    // Trứng Gà: 7 quân công, 7 mỗi tuần.
    for _ in 0..7 {
        let (plan, grant) = b.buy(&cat, 2, 1, 1, NOW).unwrap();
        assert_eq!(grant, Grant::locked(10_003, 1));
        b.apply(&plan);
    }
    assert_eq!(
        b.buy(&cat, 2, 1, 1, NOW).map(|x| x.1),
        Err(err(ClanError::WeekLimit))
    );
    let s = b.supplies(r, 2, NOW).unwrap();
    assert_eq!(s.merit, 300 - 49);
    assert_eq!((s.rows[0].bought, s.rows[0].week), (7, 7));
    assert!(s.rows[4].open && !s.rows[5].open);
    // Bình Huyết Linh (Rỗng) 110: còn 251 → hai bình, bình thứ ba thiếu.
    for _ in 0..2 {
        let (plan, _) = b.buy(&cat, 2, 4, 1, NOW).unwrap();
        b.apply(&plan);
    }
    assert_eq!(
        b.buy(&cat, 2, 4, 1, NOW).map(|x| x.1),
        Err(err(ClanError::NeedMerit { need: 110 }))
    );
    // Thành viên mới (vào hôm nay) chưa mua được.
    b.clans
        .get_mut(&1)
        .unwrap()
        .member_mut(2)
        .unwrap()
        .joined_at = NOW - DAY_MS;
    assert_eq!(
        b.buy(&cat, 2, 2, 1, NOW).map(|x| x.1),
        Err(err(ClanError::StayTooShort { days: 3 }))
    );
    // Tuần sau: số đã mua về 0, quân công đã tiêu vẫn trừ.
    let s = b.supplies(r, 2, NOW + 7 * DAY_MS).unwrap();
    assert_eq!(s.rows[0].bought, 0);
    assert_eq!(s.merit, 300 - 49 - 220);
}
