//! Ghi mơ hồ (`write.rs`), thưởng Bạch Hổ (`boss.rs`), việc quản trị mới (`admin.rs`) và bảng Binh pháp không khoá
//! (`super::bonus`) trên `MemoryStore` có thử lỗi (`fail-points`).

use std::sync::atomic::Ordering::SeqCst;
use std::sync::Arc;

use game_core::action::GameError;
use game_core::clan::{Actor, Book, BossHit, BossRun, ClanError, ClanLog, RaidKind, TacticEffect};
use game_core::common::Date;
use game_core::data::Catalog;
use game_core::model::{Account, Character};
use game_storage::{ClanStore, ClanWrite, MemoryStore, Store};

use super::admin::{clan_admin, clan_get, ClanAdminAct};
use crate::Shared;

const NOW: u64 = 1_800_000_000_000;

async fn account(store: &MemoryStore, user: &str) -> i64 {
    store
        .insert_account(Account {
            username: user.into(),
            full_name: "Thử".into(),
            birth_date: "2000-01-01".into(),
            email: format!("{user}@example.com"),
            salt: [1; 16],
            hash: [2; 32],
            iterations: 1,
            locked_until: None,
            lock_reason: None,
            email_verified_at: None,
        })
        .await
        .unwrap();
    let c = Character {
        username: user.into(),
        name: format!("Nguoi{user}"),
        level: 60,
        ..Character::default()
    };
    store.insert_character(c, vec![]).await.unwrap().id
}

/// Server có sứ quân 1 "Long Ho" (Chủ soái và một Quân sĩ) đã ghi và đã nạp; trả server, store, mã hai người.
async fn setup() -> (Shared, Arc<MemoryStore>, i64, i64) {
    let store = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 8,
    })
    .with_catalog(Catalog::builtin())
    .with_clock(|| NOW);
    let (a, b) = (account(&store, "u1").await, account(&store, "u2").await);
    let who = |id: i64| Actor {
        id,
        name: format!("N{id}"),
        level: 60,
    };
    let mut book = Book::default();
    let p = book.create(&who(a), "Long Ho", 1, 1, NOW).unwrap();
    book.apply(&p);
    let p = book.apply_to(&who(b), 1, NOW).unwrap();
    book.apply(&p);
    let p = book.approve(a, b, NOW).unwrap();
    book.apply(&p);
    store
        .clan_commit(ClanWrite {
            save: vec![book.clan(1).unwrap().clone()],
            now: NOW,
            ..ClanWrite::default()
        })
        .await
        .unwrap()
        .unwrap();
    super::load(&shared).await.unwrap();
    (shared, store, a, b)
}

async fn in_db(store: &MemoryStore) -> game_core::clan::Clan {
    store.clan_load(0).await.unwrap().0.remove(0)
}

/// Bỏ các dòng chat hệ thống: `fan_out` thêm vào sổ sau khi ghi, lần ghi sau mới vào database (như trước giờ).
fn bare(mut c: game_core::clan::Clan) -> game_core::clan::Clan {
    c.chat.clear();
    c
}

fn notice(text: &str) -> ClanAdminAct {
    ClanAdminAct::Notice(text.into())
}

/// Mất trả lời sau khi database đã ghi: server đọc lại, thấy đã ghi, đổi sổ như ghi được.
#[tokio::test]
async fn a_write_lost_after_commit_is_applied() {
    let (shared, store, _, _) = setup().await;
    store.fail_clan_commit.store(2, SeqCst);
    let c = clan_admin(&shared, 1, notice("Đã ghi"))
        .await
        .unwrap()
        .unwrap()
        .unwrap();
    assert_eq!(c.notice, "Đã ghi");
    assert_eq!(in_db(&store).await, bare(c), "sổ và database cùng một bản");
}

/// Lỗi trước khi ghi: đọc lại thấy database chưa ghi, sổ giữ nguyên, không đánh dấu gì.
#[tokio::test]
async fn a_write_that_failed_before_commit_changes_nothing() {
    let (shared, store, _, _) = setup().await;
    let before = clan_get(&shared, 1).await.unwrap();
    store.fail_clan_commit.store(1, SeqCst);
    assert!(clan_admin(&shared, 1, notice("Chưa ghi")).await.is_err());
    assert_eq!(clan_get(&shared, 1).await.unwrap(), before);
    assert_eq!(in_db(&store).await, before);
    // Lần sau ghi bình thường (không bị coi là chưa rõ).
    let c = clan_admin(&shared, 1, notice("Lần hai"))
        .await
        .unwrap()
        .unwrap()
        .unwrap();
    assert_eq!(c.notice, "Lần hai");
}

/// Mất trả lời và không đọc lại được: sứ quân chưa rõ, lệnh đổi nó bị từ chối, việc nền không ghi đè; đọc lại được thì
/// lấy bản trong database (đã ghi).
#[tokio::test]
async fn an_unsure_clan_waits_for_the_database() {
    let (shared, store, _, _) = setup().await;
    store.fail_clan_commit.store(2, SeqCst);
    store.fail_clan_load.store(true, SeqCst);
    assert!(clan_admin(&shared, 1, notice("Đã ghi")).await.is_err());
    assert_eq!(
        clan_get(&shared, 1).await.unwrap().notice,
        "",
        "sổ chưa đổi"
    );
    assert_eq!(
        clan_admin(&shared, 1, notice("Khác")).await.unwrap(),
        Err(GameError::from(ClanError::Unsure))
    );
    assert!(!super::sweep(&shared).await, "chưa đọc lại được");
    store.fail_clan_load.store(false, SeqCst);
    assert_eq!(in_db(&store).await.notice, "Đã ghi", "database đã ghi");
    assert_eq!(
        clan_get(&shared, 1).await.unwrap().notice,
        "",
        "sổ chưa đọc lại"
    );
    assert!(super::sweep(&shared).await);
    assert_eq!(
        bare(clan_get(&shared, 1).await.unwrap()),
        in_db(&store).await
    );
    let c = clan_admin(&shared, 1, notice("Khác"))
        .await
        .unwrap()
        .unwrap()
        .unwrap();
    assert_eq!(c.notice, "Khác");
}

/// Sổ còn bản cũ (sứ quân chưa rõ) khi database đã đọc lại được: lệnh tính trên bản cũ bị từ chối chứ không ghi đè bản
/// trong database; lần sau tính lại trên bản mới và giữ cả hai thay đổi.
#[tokio::test]
async fn a_stale_plan_does_not_overwrite_the_database() {
    let (shared, store, _, _) = setup().await;
    store.fail_clan_commit.store(2, SeqCst);
    store.fail_clan_load.store(true, SeqCst);
    assert!(clan_admin(&shared, 1, notice("Đã ghi")).await.is_err());
    store.fail_clan_load.store(false, SeqCst);
    let rename = || ClanAdminAct::Rename("Ten Moi".into());
    // Đổi tên tính trên sổ cũ (cáo thị rỗng): từ chối, sổ đọc lại database.
    assert_eq!(
        clan_admin(&shared, 1, rename()).await.unwrap(),
        Err(GameError::from(ClanError::Unsure))
    );
    assert_eq!(clan_get(&shared, 1).await.unwrap().notice, "Đã ghi");
    let c = clan_admin(&shared, 1, rename())
        .await
        .unwrap()
        .unwrap()
        .unwrap();
    assert_eq!((c.name.as_str(), c.notice.as_str()), ("Ten Moi", "Đã ghi"));
    let db = in_db(&store).await;
    assert_eq!(
        (db.name.as_str(), db.notice.as_str()),
        ("Ten Moi", "Đã ghi")
    );
}

/// Mất trả lời, đọc lại được nhưng database không khớp bản cũ lẫn bản định ghi (nhân vật vừa bị xoá nên database bỏ
/// thành viên đó): sổ lấy luôn bản trong database, không phải chờ đọc lại.
#[tokio::test]
async fn a_mismatch_after_a_lost_write_takes_the_database_copy() {
    let (shared, store, _, b) = setup().await;
    store.forget_character(b);
    store.fail_clan_commit.store(2, SeqCst);
    let e = clan_admin(&shared, 1, notice("Đã ghi")).await.unwrap_err();
    assert!(format!("{e:?}").contains("sổ theo database"), "{e:?}");
    let c = clan_get(&shared, 1).await.unwrap();
    assert_eq!(c, in_db(&store).await);
    assert_eq!((c.notice.as_str(), c.members.len()), ("Đã ghi", 1));
    // Không bị coi là chưa rõ: lệnh sau ghi ngay.
    let c = clan_admin(&shared, 1, notice("Lần hai"))
        .await
        .unwrap()
        .unwrap()
        .unwrap();
    assert_eq!(c.notice, "Lần hai");
}

#[tokio::test]
async fn admin_refunds_turns_cancels_disband_and_sets_tactics() {
    let (shared, store, a, b) = setup().await;
    assert_eq!(
        clan_admin(&shared, 1, ClanAdminAct::Refund(RaidKind::Warlord))
            .await
            .unwrap(),
        Err(ClanError::AdminNoWarlordUsed.into())
    );
    // Hai lượt đã khởi binh (ghi thẳng vào database rồi nạp lại).
    let mut c = in_db(&store).await;
    c.raid.started = 2;
    c.raid.warlord_started = 1;
    c.disband_at = NOW + 1_000;
    store
        .clan_commit(ClanWrite {
            save: vec![c],
            now: NOW,
            ..ClanWrite::default()
        })
        .await
        .unwrap()
        .unwrap();
    super::load(&shared).await.unwrap();
    for kind in [RaidKind::Bandits, RaidKind::Warlord] {
        clan_admin(&shared, 1, ClanAdminAct::Refund(kind))
            .await
            .unwrap()
            .unwrap();
    }
    let c = in_db(&store).await;
    assert_eq!((c.raid.started, c.raid.warlord_started), (1, 0));
    clan_admin(&shared, 1, ClanAdminAct::CancelDisband)
        .await
        .unwrap()
        .unwrap();
    assert_eq!(in_db(&store).await.disband_at, 0);
    assert!(super::sweep(&shared).await);
    assert!(clan_get(&shared, 1).await.is_some(), "không còn giải tán");
    // Binh pháp: bảng đọc không khoá theo ngay.
    assert_eq!(super::bonus(&shared, b, TacticEffect::MobExp), 0);
    clan_admin(
        &shared,
        1,
        ClanAdminAct::Tactic {
            tactic: 1,
            level: 2,
        },
    )
    .await
    .unwrap()
    .unwrap();
    let cat = shared.cat();
    let want = cat.clan_camp.tactic(1).unwrap().bonus[1];
    assert_eq!(super::bonus(&shared, a, TacticEffect::MobExp), want);
    assert_eq!(super::bonus(&shared, b, TacticEffect::MobExp), want);
    assert_eq!(in_db(&store).await.tactics.get(&1), Some(&2));
    assert!(matches!(
        in_db(&store).await.logs.first().unwrap().line,
        ClanLog::AdminTactic { from: 0, to: 2, .. }
    ));
    // Tên và cáo thị quản trị đặt cũng qua từ cấm.
    let banned = cat.clan_rules.filter.words[0].clone();
    assert!(matches!(
        clan_admin(&shared, 1, ClanAdminAct::Rename(format!("Hoi {banned}")))
            .await
            .unwrap(),
        Err(GameError::Clan(ClanError::NameBanned { .. }))
    ));
}

/// Thưởng Bạch Hổ: ghi database, gọi lại cùng phiên (thử lại) không thưởng thêm; lần ghi mất trả lời vẫn chỉ một lần.
#[tokio::test]
async fn boss_reward_is_written_once() {
    let (shared, store, a, b) = setup().await;
    let r = shared.cat().clan_rules.boss.clone();
    let run = BossRun {
        spawn: 3,
        started: NOW - 60_000,
        killed: true,
        boss: "Bạch Hổ".into(),
        hits: vec![
            BossHit {
                id: a,
                damage: 10,
                reached: true,
            },
            BossHit {
                id: b,
                damage: 5,
                reached: true,
            },
        ],
    };
    let before = in_db(&store).await;
    store.fail_clan_commit.store(2, SeqCst);
    assert!(super::boss::reward(&shared, &run).await);
    assert!(super::boss::reward(&shared, &run).await);
    let c = in_db(&store).await;
    assert_eq!(
        c.prestige - before.prestige,
        2 * r.prestige + r.lead_prestige
    );
    assert_eq!(c.fund - before.fund, 2 * r.fund);
    assert_eq!(c.member(b).unwrap().merit_week, r.merit);
    assert_eq!(c.raid.boss_paid.get(&3), Some(&run.started));
    assert_eq!(bare(clan_get(&shared, 1).await.unwrap()), c);
}

/// Bảng phiên boss thành `BossRun`: đủ ngưỡng theo ngưỡng của bậc mình.
#[test]
fn boss_run_reads_every_tier() {
    use game_core::boss::{End, Record, Row, TierBoard};
    let row = |id: i64, damage: u64| Row {
        rank: 1,
        id,
        name: String::new(),
        level: 60,
        damage,
    };
    let tier = |threshold: u64, rows: Vec<Row>| TierBoard {
        tier: 1,
        min_level: 1,
        max_level: 0,
        threshold,
        count: rows.len() as u32,
        rows,
    };
    let rec = Record {
        id: 0,
        spawn: 4,
        session: 1,
        started: 7,
        ended: 9,
        end: End::Escaped,
        hp: 1,
        max_hp: 2,
        participants: 3,
        killer: None,
        tiers: vec![
            tier(100, vec![row(1, 100), row(2, 99)]),
            tier(5, vec![row(3, 5)]),
        ],
    };
    let run = super::boss::run_of(&rec, "B".into());
    assert_eq!((run.spawn, run.started, run.killed), (4, 7, false));
    let reached: Vec<_> = run.hits.iter().map(|h| (h.id, h.reached)).collect();
    assert_eq!(reached, vec![(1, true), (2, false), (3, true)]);
}
