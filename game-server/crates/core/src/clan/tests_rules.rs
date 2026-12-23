//! Từ cấm (`rules.rs`), thưởng Bạch Hổ (`boss.rs`), việc quản trị mới (`admin.rs`: trả lượt, huỷ giải tán, đặt Binh pháp),
//! bảng Binh pháp đọc không khoá và ghi mơ hồ (`sync.rs`).

use std::sync::{Arc, RwLock};

use super::*;
use crate::chat::WordFilter;
use crate::data::Catalog;

/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms).
const NOW: u64 = 1_796_611_200_000;
const LUYEN_BINH: u8 = 1;
const RENOWN: u8 = 7;
const EFFECTS: [TacticEffect; 8] = [
    TacticEffect::None,
    TacticEffect::MobExp,
    TacticEffect::MapXuKhoa,
    TacticEffect::RaidPower,
    TacticEffect::RaidTurns,
    TacticEffect::RaidMerit,
    TacticEffect::WarlordMerit,
    TacticEffect::Renown,
];

fn actor(id: i64, level: u16) -> Actor {
    Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level,
    }
}

/// Sứ quân 1 "SuQuanA" (nhân vật 1, 2, 3) và sứ quân 2 "SuQuanB" (nhân vật 4, 5).
fn book() -> Book {
    let mut b = Book::default();
    for (clan, name, ids) in [
        (1u32, "SuQuanA", vec![1i64, 2, 3]),
        (2, "SuQuanB", vec![4, 5]),
    ] {
        let plan = b.create(&actor(ids[0], 124), name, 1, clan, NOW).unwrap();
        b.apply(&plan);
        for &id in &ids[1..] {
            let plan = b.apply_to(&actor(id, 100), clan, NOW).unwrap();
            b.apply(&plan);
            let plan = b.approve(ids[0], id, NOW).unwrap();
            b.apply(&plan);
        }
    }
    b
}

fn rules(words: &[&str]) -> ClanRules {
    ClanRules {
        filter: WordFilter::new(words.iter().map(|w| w.to_string()).collect(), false, false),
        ..ClanRules::default()
    }
}

#[test]
fn banned_words_reject_names_and_notices_and_mask_chat() {
    let r = rules(&["xấu xa", "vcl"]);
    assert_eq!(
        r.check_name("Hội XẤU XA"),
        Err(ClanError::NameBanned {
            word: "XẤU XA".into()
        })
    );
    assert_eq!(r.check_name("Long Hổ"), Ok(()));
    assert_eq!(
        r.check_notice("  tối nay   VCL nhé "),
        Err(ClanError::NoticeBanned { word: "VCL".into() })
    );
    assert_eq!(r.mask_chat("ôi vcl thật"), "ôi *** thật");
    assert_eq!(r.mask_chat("ôi đm"), "ôi đm", "không có trong danh sách");
    // Tên gõ dạng tách dấu (chưa NFC) vẫn bị bắt, báo theo dạng sẽ lưu.
    let r = rules(&["địt"]);
    assert_eq!(
        r.check_name("Hoi đi\u{0323}t"),
        Err(ClanError::NameBanned {
            word: "địt".into()
        })
    );
    // Danh sách rỗng: không chặn gì.
    assert_eq!(ClanRules::default().check_name("vcl"), Ok(()));
}

#[test]
fn world_toml_rules_are_valid() {
    let cat = Catalog::builtin();
    let mut out = Vec::new();
    rules::problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    assert!(!cat.clan_rules.filter.words.is_empty());
    assert_eq!(cat.clan_rules.boss, BossReward::default());
    // Bật bỏ dấu với danh sách mặc định ("đm" và "dm" cùng có) vẫn hợp lệ.
    let mut folded = cat.clone();
    folded.clan_rules.filter.fold_tones = true;
    folded.clan_rules.filter.joined = true;
    let mut out = Vec::new();
    rules::problems(&folded, &mut out);
    assert!(out.is_empty(), "{out:?}");
    let mut bad = cat.clone();
    bad.clan_rules.boss.fund = crate::data::XU_MAX + 1;
    bad.clan_rules.filter.words = vec!["ok".into(), "OK".into()];
    let mut out = Vec::new();
    rules::problems(&bad, &mut out);
    assert_eq!(out.len(), 2, "{out:?}");
}

fn run(killed: bool, hits: &[(i64, u64, bool)]) -> BossRun {
    BossRun {
        spawn: 9,
        started: NOW - 600_000,
        killed,
        boss: "Bạch Hổ".into(),
        hits: hits
            .iter()
            .map(|&(id, damage, reached)| BossHit {
                id,
                damage,
                reached,
            })
            .collect(),
    }
}

#[test]
fn boss_reward_pays_each_clan_by_counted_members_and_the_lead() {
    let mut b = book();
    let r = BossReward::default();
    // Sứ quân A: 1 và 2 đủ ngưỡng, 3 chưa đủ; B: 4 đủ ngưỡng, sát thương lớn nhất; 9 không ở sứ quân.
    let x = run(
        true,
        &[
            (1, 100, true),
            (2, 100, true),
            (3, 5, false),
            (4, 500, true),
            (9, 999, true),
        ],
    );
    let before_a = b.clan(1).unwrap().clone();
    let pay = b.boss_reward(&r, &x, NOW);
    assert_eq!(pay.lead, Some((2, "SuQuanB".to_string())));
    let a = pay.plan.save.iter().find(|c| c.id == 1).unwrap();
    let bb = pay.plan.save.iter().find(|c| c.id == 2).unwrap();
    assert_eq!(a.prestige - before_a.prestige, 2 * r.prestige);
    assert_eq!(a.fund - before_a.fund, 2 * r.fund);
    assert_eq!(a.member(1).unwrap().merit_week, r.merit);
    assert_eq!(a.member(3).unwrap().merit_week, 0, "chưa đủ ngưỡng");
    assert_eq!(bb.prestige, r.prestige + r.lead_prestige);
    assert_eq!(bb.member(4).unwrap().merit_total, r.merit as u64);
    assert_eq!(
        pay.plan.says.len(),
        3,
        "mỗi sứ quân một dòng, B thêm dòng dẫn đầu"
    );
    assert_eq!(pay.plan.tags.len(), 5);
    b.apply(&pay.plan);
    // Gọi lại cùng phiên (thử lại sau lỗi database): không thưởng lại.
    let again = b.boss_reward(&r, &x, NOW);
    assert!(again.plan.save.is_empty() && again.lead.is_none());
    // Phiên sau của cùng boss thì thưởng.
    let mut next = x.clone();
    next.started = NOW;
    assert_eq!(b.boss_reward(&r, &next, NOW).plan.save.len(), 2);
}

#[test]
fn boss_reward_caps_escape_off_and_disbanding() {
    let b = book();
    let capped = BossReward {
        prestige: 300,
        prestige_max: 400,
        fund: 0,
        merit: 0,
        lead_prestige: 0,
        reached_only: false,
        ..BossReward::default()
    };
    let x = run(true, &[(1, 1, false), (2, 1, false), (3, 1, false)]);
    let pay = b.boss_reward(&capped, &x, NOW);
    assert_eq!(pay.plan.save[0].prestige, 400, "3 × 300 chặn ở 400");
    assert_eq!(
        pay.lead,
        Some((1, "SuQuanA".to_string())),
        "lead_prestige 0: vẫn báo dẫn đầu, không thêm Thanh thế"
    );
    // Tẩu thoát: mặc định không thưởng; on_escape thì thưởng, không dẫn đầu.
    let esc = run(false, &[(1, 100, true)]);
    assert!(b
        .boss_reward(&BossReward::default(), &esc, NOW)
        .plan
        .save
        .is_empty());
    let on = BossReward {
        on_escape: true,
        ..BossReward::default()
    };
    let pay = b.boss_reward(&on, &esc, NOW);
    assert_eq!((pay.plan.save.len(), pay.lead), (1, None));
    // Mọi số 0: tắt. Sứ quân đang giải tán: bỏ qua.
    let off = BossReward {
        prestige: 0,
        fund: 0,
        merit: 0,
        lead_prestige: 0,
        ..BossReward::default()
    };
    assert!(b.boss_reward(&off, &x, NOW).plan.save.is_empty());
    let mut b2 = b.clone();
    let plan = b2.disband(1, "SuQuanA", NOW).unwrap();
    b2.apply(&plan);
    assert!(b2
        .boss_reward(&BossReward::default(), &run(true, &[(1, 100, true)]), NOW)
        .plan
        .save
        .is_empty());
}

#[test]
fn boss_lead_ties_go_to_more_members_then_lower_id() {
    let b = book();
    let r = BossReward::default();
    let x = run(true, &[(1, 50, true), (2, 50, true), (4, 100, true)]);
    assert_eq!(b.boss_reward(&r, &x, NOW).lead.unwrap().0, 1);
    let x = run(true, &[(1, 100, true), (4, 100, true)]);
    assert_eq!(b.boss_reward(&r, &x, NOW).lead.unwrap().0, 1);
}

#[test]
fn admin_refund_gives_back_one_turn_of_each_kind() {
    let cat = Catalog::builtin();
    let mut b = book();
    assert_eq!(
        b.admin_refund(1, RaidKind::Bandits, NOW),
        Err(ClanError::AdminNoRaidUsed.into())
    );
    assert_eq!(
        b.admin_refund(1, RaidKind::Warlord, NOW),
        Err(ClanError::AdminNoWarlordUsed.into())
    );
    {
        let c = b.clans.get_mut(&1).unwrap();
        c.raid.started = 2;
        c.raid.warlord_started = 1;
    }
    let left = b.raid_turns(&cat, 1, NOW).left;
    let plan = b.admin_refund(1, RaidKind::Bandits, NOW).unwrap();
    assert_eq!(plan.tags.len(), 3);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.raid.started, c.raid.warlord_started), (1, 1));
    assert_eq!(b.raid_turns(&cat, 1, NOW).left, left + 1);
    let plan = b.admin_refund(1, RaidKind::Warlord, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.raid.started, c.raid.warlord_started), (1, 0));
    assert!(matches!(
        c.logs.first().unwrap().line,
        ClanLog::AdminWarlordRefund
    ));
    assert_eq!(
        b.admin_refund(99, RaidKind::Bandits, NOW),
        Err(ClanError::NoSuchClan.into())
    );
}

#[test]
fn admin_cancels_a_pending_disband() {
    let mut b = book();
    assert_eq!(
        b.admin_cancel_disband(1, NOW),
        Err(ClanError::NotDisbanding.into())
    );
    let plan = b.disband(1, "SuQuanA", NOW).unwrap();
    b.apply(&plan);
    assert!(b.clan(1).unwrap().disbanding());
    let plan = b.admin_cancel_disband(1, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert!(!c.disbanding());
    assert!(matches!(
        c.logs.first().unwrap().line,
        ClanLog::AdminDisbandCancelled
    ));
    // Việc nền không còn xoá.
    assert!(b.tick(NOW + 2 * DISBAND_MS).delete.is_empty());
}

#[test]
fn admin_sets_a_tactic_level_without_cost() {
    let cat = Catalog::builtin();
    let r = &cat.clan_camp;
    let mut b = book();
    let max = r.tactic(LUYEN_BINH).unwrap().max();
    assert_eq!(
        b.admin_tactic(r, 1, LUYEN_BINH, max + 1, NOW),
        Err(ClanError::AdminTacticLevel { max }.into())
    );
    assert_eq!(
        b.admin_tactic(r, 1, 99, 1, NOW),
        Err(ClanError::NoSuchTactic.into())
    );
    assert_eq!(
        b.admin_tactic(r, 1, LUYEN_BINH, 0, NOW),
        Err(ClanError::AdminNothing.into())
    );
    let fund = b.clan(1).unwrap().fund;
    let plan = b.admin_tactic(r, 1, LUYEN_BINH, 3, NOW).unwrap();
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!((c.tactics.get(&LUYEN_BINH), c.fund), (Some(&3), fund));
    assert_eq!(
        b.bonus(r, 2, TacticEffect::MobExp),
        r.tactic(LUYEN_BINH).unwrap().bonus[2]
    );
    // Uy danh không cần sứ quân cấp 10: thẻ đổi (renown_sync báo thành viên).
    let plan = b.admin_tactic(r, 1, RENOWN, 1, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(b.renown_sync(r).len(), 3);
    // Cấp 0 là bỏ.
    let plan = b.admin_tactic(r, 1, LUYEN_BINH, 0, NOW).unwrap();
    b.apply(&plan);
    assert_eq!(b.clan(1).unwrap().tactics.get(&LUYEN_BINH), None);
    assert!(matches!(
        &b.clan(1).unwrap().logs.first().unwrap().line,
        ClanLog::AdminTactic { from: 3, to: 0, .. }
    ));
}

/// Bảng đọc không khoá luôn bằng `Book::bonus` với mọi người, mọi hiệu ứng, sau mỗi lần sổ đổi.
#[test]
fn tactic_view_matches_book_bonus_after_every_change() {
    let cat = Catalog::builtin();
    let r = &cat.clan_camp;
    let view: SharedView = Arc::new(RwLock::new(TacticView::default()));
    let mut b = book();
    b.share_view(view.clone());
    let same = |b: &Book| {
        let v = view.read().unwrap();
        for id in 0..=9 {
            for e in EFFECTS {
                assert_eq!(view_bonus(&v, r, id, e), b.bonus(r, id, e), "{id} {e:?}");
            }
            // Mã sứ quân và thẻ trên đầu lúc vào game đọc cùng bảng (`view_clan`, `view_tag`).
            assert_eq!(view_clan(&v, id), b.clan_of(id).map_or(0, |c| c.id), "{id}");
            assert_eq!(view_tag(&v, r, id), b.tag(r, id), "{id}");
        }
    };
    same(&b);
    let plan = b.admin_tactic(r, 1, LUYEN_BINH, 2, NOW).unwrap();
    b.apply(&plan);
    same(&b);
    assert!(view_bonus(&view.read().unwrap(), r, 3, TacticEffect::MobExp) > 0);
    // Rời sứ quân, thiếu lương, sang tuần.
    let plan = b.leave(3, NOW).unwrap();
    b.apply(&plan);
    same(&b);
    assert_eq!(view_clan(&view.read().unwrap(), 3), 0);
    // Đổi chức: thẻ theo ngay.
    let plan = b.set_role(1, 2, Role::Commander, NOW).unwrap();
    b.apply(&plan);
    same(&b);
    assert_eq!(
        view_tag(&view.read().unwrap(), r, 2).map(|t| t.role),
        Some(Role::Commander)
    );
    b.clans.get_mut(&1).unwrap().level = 10;
    b.clans.get_mut(&1).unwrap().fund = 0;
    let week = NOW + 7 * 24 * 3_600_000;
    let plan = b.tick(week);
    b.apply(&plan);
    assert!(b.clan(1).unwrap().unpaid_weeks > 0);
    same(&b);
    // Bản sao của sổ không mang bảng theo.
    let mut copy = b.clone();
    let plan = copy.admin_tactic(r, 2, LUYEN_BINH, 5, NOW).unwrap();
    copy.apply(&plan);
    same(&b);
}

#[test]
fn verdict_tells_written_from_not_written() {
    let b = book();
    let plan = b.set_notice(1, "Tối nay đánh boss", NOW).unwrap();
    let old: Vec<Clan> = b.clans().cloned().collect();
    let mut new = old.clone();
    new[0] = plan.save[0].clone();
    assert_eq!(b.verdict(&plan, &new), Some(true));
    assert_eq!(b.verdict(&plan, &old), Some(false));
    // Bản thứ ba (người khác vừa ghi), hay sứ quân mất: không rõ.
    let mut other = old.clone();
    other[0].notice = "khác".into();
    assert_eq!(b.verdict(&plan, &other), None);
    assert_eq!(b.verdict(&plan, &old[1..]), None);
    // Giải tán: xoá rồi là đã ghi.
    let mut d = Plan::default();
    d.delete.push(2);
    assert_eq!(b.verdict(&d, &old[..1]), Some(true));
    assert_eq!(b.verdict(&d, &old), Some(false));
    assert_eq!(b.verdict(&Plan::default(), &old), None);
}

#[test]
fn unsure_clans_are_left_alone_until_resynced_from_the_database() {
    let mut b = book();
    let plan = b.set_notice(1, "Tối nay đánh boss", NOW).unwrap();
    b.suspect(&plan);
    assert!(b.unsure() && b.touches_unsure(&plan));
    assert!(!b.touches_unsure(&b.set_notice(4, "B", NOW).unwrap()));
    // Việc nền không ghi đè sứ quân chưa rõ.
    let mut a = b.clans.get(&1).unwrap().clone();
    a.week -= 1;
    b.clans.insert(1, a);
    b.dirty.insert(1);
    let week = NOW + 7 * 24 * 3_600_000;
    assert!(b.tick(week).save.iter().all(|c| c.id != 1));
    // Database giữ bản đã ghi (cáo thị mới) và người 3 đã rời.
    let mut db: Vec<Clan> = b.clans().cloned().collect();
    db[0] = plan.save[0].clone();
    db[0].members.retain(|m| m.id != 3);
    let tags = b.resync(db, vec![(3, NOW + 1)]);
    assert_eq!(tags, vec![1, 2, 3]);
    assert!(!b.unsure());
    assert_eq!(b.clan(1).unwrap().notice, "Tối nay đánh boss");
    assert!(b.clan_of(3).is_none());
    assert_eq!(b.wait_until(3, NOW), NOW + 1);
    assert!(!b.dirty.contains(&1));
}
