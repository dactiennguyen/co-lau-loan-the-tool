use super::*;
use crate::common::time::DAY_MS;
use crate::data::Catalog;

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

/// Sổ có sứ quân "SuQuanA" (mã 1, Chủ soái là 1, Tự duyệt) và các thành viên `members`.
fn book_with(members: &[i64]) -> Book {
    let mut b = Book::default();
    let plan = b.create(&actor(1, 40), "SuQuanA", 2, 0, NOW).unwrap();
    b.apply(&plan);
    let mut c = b.clan(1).unwrap().clone();
    c.admission = Admission::Auto;
    b.apply(&Plan::saving(c));
    for &id in members {
        let plan = b.apply_to(&actor(id, 50), 1, NOW).unwrap();
        b.apply(&plan);
    }
    b
}

#[test]
fn world_toml_matches_the_old_numbers() {
    let cat = Catalog::measured();
    assert_eq!(cat.clan_core, ClanCore::default());
    let mut out = Vec::new();
    base::problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    let r = ClanCore::default();
    assert_eq!(
        (1..=MAX_LEVEL).map(|l| r.capacity(l)).collect::<Vec<_>>(),
        [20, 25, 30, 35, 40, 45, 50, 55, 60, 65]
    );
    assert_eq!(r.upkeep(1), 0);
    assert_eq!(r.upkeep(10), 50_000);
    assert_eq!(r.next_level(1), Some((1_000, 50_000)));
    assert_eq!(r.next_level(9), Some((120_000, 1_500_000)));
    assert_eq!(r.next_level(MAX_LEVEL), None);
    assert_eq!(r.next_level(0), None);
}

/// Quân số hạ dưới số người đang có: không ai bị đuổi (kể cả lúc sang tuần), chỉ chặn người mới vào bằng mọi đường.
#[test]
fn lower_capacity_blocks_joins_but_kicks_nobody() {
    let mut b = book_with(&[2, 3, 4]);
    let r = ClanCore {
        capacity: vec![2; 10],
        ..ClanCore::default()
    };
    b.set_core(&r);
    assert_eq!(b.clan(1).unwrap().members.len(), 4);
    assert!(b.clan(1).unwrap().full(b.core()));
    assert_eq!(b.apply_to(&actor(5, 50), 1, NOW), Err(err(ClanError::Full)));
    assert_eq!(
        b.check_invite(1, &actor(5, 50), NOW).map(|c| c.id),
        Err(err(ClanError::Full))
    );
    assert_eq!(
        b.accept_invite(&actor(5, 50), 1, "NguoiChoi1", NOW),
        Err(err(ClanError::Full))
    );
    // Sang tuần: vẫn đủ 4 người.
    let plan = b.tick(NOW + 7 * DAY_MS);
    b.apply(&plan);
    assert_eq!(b.clan(1).unwrap().members.len(), 4);
    // Danh sách và Chi tiết báo quân số mới.
    assert_eq!(b.list("", 1, 9, NOW).rows[0].capacity, 2);
    // Quản trị vẫn bù quân lương được khi không đổi cấp.
    let plan = b
        .admin_adjust(
            1,
            Adjust {
                fund: 1_000,
                ..Adjust::default()
            },
            NOW,
        )
        .unwrap();
    b.apply(&plan);
    assert_eq!(b.clan(1).unwrap().fund, 1_000);
    // Một người rời thì vẫn còn đủ: chưa vào thêm được tới khi dưới mức mới.
    let plan = b.leave(4, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(b.apply_to(&actor(5, 50), 1, NOW), Err(err(ClanError::Full)));
}

/// Bớt chỗ Quân sư, Thống lĩnh: người đang giữ chức không bị hạ, chỉ chặn phong thêm.
#[test]
fn fewer_role_slots_demote_nobody() {
    let mut b = book_with(&[2, 3, 4, 5]);
    for (id, role) in [
        (2, Role::Strategist),
        (3, Role::Strategist),
        (4, Role::Commander),
    ] {
        let plan = b.set_role(1, id, role, NOW).unwrap();
        b.apply(&plan);
    }
    let r = ClanCore {
        strategists_max: 1,
        commanders_max: 0,
        ..ClanCore::default()
    };
    b.set_core(&r);
    let plan = b.tick(NOW + 7 * DAY_MS);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!(c.member(2).unwrap().role, Role::Strategist);
    assert_eq!(c.member(3).unwrap().role, Role::Strategist);
    assert_eq!(c.member(4).unwrap().role, Role::Commander);
    assert_eq!(
        b.set_role(1, 5, Role::Strategist, NOW),
        Err(err(ClanError::RoleFull { max: 1 }))
    );
    assert_eq!(
        b.set_role(1, 5, Role::Commander, NOW),
        Err(err(ClanError::RoleFull { max: 0 }))
    );
    // Hạ một Quân sư vẫn được; còn 1 Quân sư (đủ mức mới) nên vẫn chưa phong thêm được.
    let plan = b.set_role(1, 2, Role::Soldier, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(
        b.set_role(1, 5, Role::Strategist, NOW),
        Err(err(ClanError::RoleFull { max: 1 }))
    );
}

/// Các số của `[clan_core]` được đọc ở từng lệnh: phí và cấp lập, góp, lên cấp, duy trì, Tinh binh, đơn xin.
#[test]
fn edited_numbers_drive_the_commands() {
    let mut r = ClanCore {
        create_fee: 900,
        create_level: 45,
        donate_min: 5_000,
        xu_per_merit: 1_000,
        donate_merit_week: 7,
        upkeep: vec![100; 10],
        elite_merit: 5,
        applications_per_player: 1,
        applications_per_clan: 1,
        ..ClanCore::default()
    };
    r.prestige_need[0] = 10;
    r.upgrade_cost[0] = 20;
    let mut b = Book::default();
    b.set_core(&r);
    assert_eq!(
        b.create(&actor(1, 44), "SuQuanA", 0, 0, NOW),
        Err(err(ClanError::LevelTooLow { need: 45 }))
    );
    let plan = b.create(&actor(1, 45), "SuQuanA", 0, 0, NOW).unwrap();
    assert_eq!(plan.charge.map(|c| c.amount), Some(900));
    b.apply(&plan);
    assert_eq!(
        b.donate(1, 4_999, NOW),
        Err(err(ClanError::DonateTooSmall { min: 5_000 }))
    );
    let plan = b.donate(1, 9_000, NOW).unwrap();
    assert_eq!(
        plan.notice,
        Some(ClanNotice::Donated {
            xu: 9_000,
            merit: 7
        })
    );
    b.apply(&plan);
    let mut c = b.clan(1).unwrap().clone();
    c.prestige = 10;
    b.apply(&Plan::saving(c));
    let plan = b.upgrade(1, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.level, c.fund), (2, 9_000 - 20));
    // Đơn xin: mỗi người 1, mỗi sứ quân 1.
    let plan = b.create(&actor(9, 45), "SuQuanB", 0, 0, NOW).unwrap();
    b.apply(&plan);
    let plan = b.apply_to(&actor(2, 50), 1, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(
        b.apply_to(&actor(2, 50), 2, NOW),
        Err(err(ClanError::TooManyApplications { max: 1 }))
    );
    assert_eq!(
        b.apply_to(&actor(3, 50), 1, NOW),
        Err(err(ClanError::ClanApplicationsFull))
    );
    // Sang tuần: duy trì theo bảng, Chủ soái có 7 quân công nhưng không phải Quân sĩ; người duyệt vào với 5 quân công lên
    // Tinh binh.
    let plan = b.approve(1, 2, NOW).unwrap();
    b.apply(&plan);
    let mut c = b.clan(1).unwrap().clone();
    c.members[1].merit_week = 5;
    b.apply(&Plan::saving(c));
    let plan = b.tick(NOW + 7 * DAY_MS);
    let c = plan.save.iter().find(|c| c.id == 1).unwrap();
    assert_eq!(c.member(2).unwrap().role, Role::Elite);
    assert!(c
        .logs
        .iter()
        .any(|l| l.line == ClanLog::UpkeepPaid { xu: 100 }));
}

/// Trần Thanh thế từ trận thắng và mục tiêu tuần theo `[clan_core]`.
#[test]
fn edited_weekly_caps_and_goals() {
    let mut b = book_with(&[2]);
    let r = ClanCore {
        win_prestige_week: 3,
        goal_wins: 4,
        goal_prestige: 50,
        goal_activity: 10,
        ..ClanCore::default()
    };
    b.set_core(&r);
    for _ in 0..3 {
        assert_eq!(b.battle_won(2, NOW), None);
    }
    assert_eq!(b.battle_won(2, NOW), Some((1, ClanSay::Goal)));
    let c = b.clan(1).unwrap();
    assert_eq!(c.prestige, 3 + 50);
    assert_eq!(b.goals(2)[0], (GOAL_WIN_BATTLES, 4, 4, 4));
    assert_eq!(b.activity(2, 10, NOW), Some((1, ClanSay::GoalActivity)));
    assert_eq!(b.clan(1).unwrap().prestige, 3 + 50 + 50);
    assert_eq!(b.goals(2)[1], (GOAL_ACTIVITY_POINTS, 10, 10, 10));
}
