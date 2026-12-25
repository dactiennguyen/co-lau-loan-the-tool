//! Ghi mơ hồ (`write.rs`), thưởng Bạch Hổ (`boss.rs`), việc quản trị mới (`admin.rs`) và bảng Binh pháp không khoá
//! (`super::bonus`) trên `MemoryStore` có thử lỗi (`fail-points`).

use std::sync::atomic::Ordering::SeqCst;
use std::sync::Arc;

use game_core::action::GameError;
use game_core::clan::{Actor, Book, BossHit, BossRun, ClanError, ClanLog, RaidKind, TacticEffect};
use game_core::common::Date;
use game_core::data::Catalog;
use game_core::model::{Account, Character};
use game_storage::{ClanStore, ClanWrite, MailStore, MemoryStore, Store};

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
            clone: false,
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
    setup_with(Catalog::builtin(), || NOW).await
}

/// [`setup`] với thế giới `cat` và đồng hồ `clock` (sứ quân vẫn lập lúc `NOW`).
async fn setup_with(cat: Catalog, clock: fn() -> u64) -> (Shared, Arc<MemoryStore>, i64, i64) {
    let store = Arc::new(MemoryStore::default());
    let shared = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 8,
    })
    .with_catalog(cat)
    .with_clock(clock);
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

/// Một lệnh sứ quân đang ghi database (đang giữ khoá sổ, lần ghi bị chặn lại): những gì vào game và hết trận gọi đều xong
/// ngay, không chờ lần ghi. Trận thắng, điểm năng động, tên và cấp mới xếp hàng, vào sổ sau khi lệnh ghi xong: không mất,
/// không ghi đè lệnh.
#[tokio::test]
async fn hot_paths_do_not_wait_for_a_clan_write() {
    use tokio::sync::oneshot;
    const SOON: std::time::Duration = std::time::Duration::from_secs(30);
    let (shared, store, a, b) = setup().await;
    let worker = tokio::spawn(super::queue::run(shared.clone()));
    tokio::time::timeout(SOON, async {
        while !shared.clans.queue.working() {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("task của hàng việc phải chạy");

    let (reached, at_gate) = oneshot::channel::<()>();
    let (open, opened) = oneshot::channel::<()>();
    *store.clan_commit_gate.lock().unwrap() = Some(Box::pin(async move {
        let _ = reached.send(());
        let _ = opened.await;
    }));
    let writer = {
        let shared = shared.clone();
        tokio::spawn(async move { clan_admin(&shared, 1, notice("Đang ghi")).await })
    };
    at_gate.await.unwrap();
    assert!(
        shared.clans.book.try_lock().is_err(),
        "lệnh đang giữ khoá sổ suốt lúc ghi"
    );

    let cat = shared.cat();
    let renamed = Character {
        id: b,
        name: "TenMoi".into(),
        level: 77,
        map: cat.clan_camp.map,
        ..Character::default()
    };
    let mut sent = Vec::new();
    let hot = async {
        // Vào game: sứ quân của mình, lượt Tiễu phỉ, khu ở Doanh Trại, Config và thẻ trên đầu.
        assert_eq!(super::clan_id(&shared, a).await, 1);
        assert_eq!(super::clan_id(&shared, 999).await, 0);
        assert!(!super::raid::running(&shared, a).await);
        assert!(super::room_for(&shared, b, cat.clan_camp.map).await);
        assert_eq!(
            super::pick(&shared, &renamed).await,
            crate::presence::Pick::Camp(1)
        );
        super::enter(&mut sent, &shared, &renamed).await.unwrap();
        super::arrived(&mut sent, &shared, a, &[]).await.unwrap();
        // Hết trận: Thanh thế, mục tiêu tuần, điểm năng động.
        super::battle_won(&shared, b).await;
        super::battle_won(&shared, b).await;
        super::activity(&shared, b, 5).await;
        assert!(super::bonus(&shared, b, TacticEffect::MobExp) == 0);
    };
    tokio::time::timeout(SOON, hot)
        .await
        .expect("vào game và hết trận không được chờ lần ghi sứ quân");
    assert!(!sent.is_empty(), "Config và thẻ đã gửi");
    assert!(
        !writer.is_finished() && shared.clans.book.try_lock().is_err(),
        "lần ghi vẫn đang bị chặn"
    );

    open.send(()).unwrap();
    let wrote = tokio::time::timeout(SOON, writer).await.unwrap().unwrap();
    assert_eq!(wrote.unwrap().unwrap().unwrap().notice, "Đang ghi");
    // `lock` chờ hàng việc: mọi việc xếp trong lúc ghi đã vào sổ, trên bản lệnh vừa ghi.
    let book = tokio::time::timeout(SOON, shared.clans.lock())
        .await
        .unwrap();
    let c = book.clan(1).unwrap();
    assert_eq!(c.notice, "Đang ghi", "lệnh không bị việc xếp hàng ghi đè");
    assert_eq!((c.wins_week, c.activity_week), (2, 5));
    let m = c.member(b).unwrap();
    assert_eq!((m.wins_week, m.activity_week), (2, 5));
    assert_eq!((m.name.as_str(), m.level), ("TenMoi", 77));
    drop(book);
    worker.abort();
}

/// Không có task của hàng việc (handler gọi thẳng, không qua `serve`): việc làm ngay tại chỗ như trước.
#[tokio::test]
async fn without_the_worker_jobs_run_in_place() {
    let (shared, _, _, b) = setup().await;
    super::battle_won(&shared, b).await;
    super::activity(&shared, b, 3).await;
    let c = clan_get(&shared, 1).await.unwrap();
    assert_eq!((c.wins_week, c.activity_week), (1, 3));
}

/// Một việc trong hàng panic: chỉ việc đó bị bỏ, task của hàng làm tiếp việc sau và người chờ `lock` không kẹt.
#[tokio::test]
async fn a_panicking_job_does_not_stop_the_queue() {
    const SOON: std::time::Duration = std::time::Duration::from_secs(30);
    let (shared, _, _, b) = setup().await;
    let worker = tokio::spawn(super::queue::run(shared.clone()));
    tokio::time::timeout(SOON, async {
        while !shared.clans.queue.working() {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("task của hàng việc phải chạy");
    super::queue::push(&shared, super::queue::Job::Crash).await;
    super::battle_won(&shared, b).await;
    let book = tokio::time::timeout(SOON, shared.clans.lock())
        .await
        .unwrap();
    assert_eq!(book.clan(1).unwrap().wins_week, 1);
    drop(book);
    assert!(shared.clans.queue.working() && !worker.is_finished());
    worker.abort();
}

/// Chạy task của hàng việc và chờ nó nhận việc.
async fn worker(shared: &Shared) -> tokio::task::JoinHandle<()> {
    let worker = tokio::spawn(super::queue::run(shared.clone()));
    tokio::time::timeout(SOON, async {
        while !shared.clans.queue.working() {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("task của hàng việc phải chạy");
    worker
}

/// Hạn của mỗi bước chờ trong các test hàng việc dưới đây.
const SOON: std::time::Duration = std::time::Duration::from_secs(30);

/// Đồng hồ của `a_siege_win_queued_before_the_deadline_still_counts`.
static SIEGE_CLOCK: std::sync::atomic::AtomicU64 = std::sync::atomic::AtomicU64::new(NOW);

fn siege_clock() -> u64 {
    SIEGE_CLOCK.load(SeqCst)
}

/// Trận thắng quái thủ thành ngay trước giờ kết thúc Công thành, xếp hàng lúc task của hàng đang chờ một lệnh ghi database;
/// task làm tới việc đó sau giờ kết thúc. Trận vẫn tính điểm, và mốc "đạt điểm lúc" là lúc thắng, không phải lúc task làm.
#[tokio::test]
async fn a_siege_win_queued_before_the_deadline_still_counts() {
    use game_core::arena::ranked::week_of;
    use tokio::sync::oneshot;
    let cat = Catalog::builtin();
    let r = cat.clan_siege.clone();
    let chau = r.chaus[0].clone();
    let (start, end) = (r.start_at(week_of(NOW)), r.end_at(week_of(NOW)));
    // Khởi binh một ngày trước giờ Công thành (ngày khởi binh).
    let declared = start - 24 * 60 * 60_000;
    SIEGE_CLOCK.store(declared, SeqCst);
    let (shared, store, a, _) = setup_with(cat.clone(), siege_clock).await;
    {
        let mut book = shared.clans.lock().await;
        let plan = book.siege_declare(&cat, a, chau.id, declared).unwrap();
        book.apply(&plan);
    }
    let queue = worker(&shared).await;
    // Một giây trước giờ kết thúc: thách đấu, rồi một lệnh sứ quân giữ khoá sổ suốt lần ghi bị chặn.
    let won_at = end - 1_000;
    SIEGE_CLOCK.store(won_at, SeqCst);
    let ticket = {
        let book = shared.clans.lock().await;
        book.siege_fight(&cat, a, chau.map, r.soldier, won_at)
            .unwrap()
            .ticket
    };
    let (reached, at_gate) = oneshot::channel::<()>();
    let (open, opened) = oneshot::channel::<()>();
    *store.clan_commit_gate.lock().unwrap() = Some(Box::pin(async move {
        let _ = reached.send(());
        let _ = opened.await;
    }));
    let writer = {
        let shared = shared.clone();
        tokio::spawn(async move { clan_admin(&shared, 1, notice("Đang ghi")).await })
    };
    at_gate.await.unwrap();
    // Trận thắng xếp hàng (không chờ), rồi giờ kết thúc trôi qua trong lúc lệnh còn ghi.
    tokio::time::timeout(SOON, super::siege::won(&shared, a, ticket))
        .await
        .expect("trận thắng không chờ khoá sổ");
    SIEGE_CLOCK.store(end + 5_000, SeqCst);
    open.send(()).unwrap();
    tokio::time::timeout(SOON, writer)
        .await
        .unwrap()
        .unwrap()
        .unwrap()
        .unwrap()
        .unwrap();
    let book = tokio::time::timeout(SOON, shared.clans.lock())
        .await
        .unwrap();
    let s = &book.clan(1).unwrap().siege;
    assert_eq!(
        s.points,
        r.points_of(r.soldier),
        "trận thắng trước giờ chót vẫn tính"
    );
    assert_eq!(s.reached_at, won_at, "mốc đạt điểm là lúc thắng");
    drop(book);
    queue.abort();
}

/// Hạ Phỉ tướng làm lượt kết thúc: thư thưởng gửi ở việc riêng, ngoài task của hàng việc. Trong lúc một lá thư còn kẹt ở
/// database, lệnh sứ quân (ai khoá sổ qua `Clans::lock`) vẫn xong ngay; việc gửi thư là việc `serve` chờ lúc dừng; thả ra
/// thì mỗi người đúng một thư, kể cả khi lần kiểm nền gửi lại.
#[tokio::test]
async fn a_clan_command_does_not_wait_for_raid_prize_mails() {
    use tokio::sync::oneshot;
    let mut cat = Catalog::builtin();
    cat.clan_raid.warlord_clan_level = 1;
    cat.clan_raid.warlord_hits = 1;
    let (shared, store, a, _) = setup_with(cat.clone(), || NOW).await;
    let queue = worker(&shared).await;
    let ticket = {
        let mut book = shared.clans.lock().await;
        let plan = book.start_warlord(&cat, a, NOW).unwrap();
        book.apply(&plan);
        let fight = book
            .raid_fight(&cat, a, cat.clan_raid.warlord, 60, NOW)
            .unwrap();
        book.apply(&fight.plan);
        fight.ticket
    };
    let (reached, at_gate) = oneshot::channel::<()>();
    let (open, opened) = oneshot::channel::<()>();
    *store.send_mail_gate.lock().unwrap() = Some(Box::pin(async move {
        let _ = reached.send(());
        let _ = opened.await;
    }));
    super::raid::won(&shared, a, ticket).await;
    tokio::time::timeout(SOON, at_gate)
        .await
        .expect("thư thưởng phải tới lúc gửi")
        .unwrap();

    // Thư đang kẹt: lệnh sứ quân không chờ nó.
    let c = tokio::time::timeout(SOON, clan_admin(&shared, 1, notice("Không chờ thư")))
        .await
        .expect("lệnh sứ quân không được chờ thư thưởng Tiễu phỉ");
    assert_eq!(c.unwrap().unwrap().unwrap().notice, "Không chờ thư");
    assert_eq!(shared.shutdown.jobs(), 1, "việc gửi thư được chờ lúc dừng");
    assert!(store.mails(a, 50).await.unwrap().is_empty());

    open.send(()).unwrap();
    tokio::time::timeout(SOON, shared.shutdown.jobs_idle())
        .await
        .expect("việc gửi thư phải xong");
    assert_eq!(store.mails(a, 50).await.unwrap().len(), 1);
    assert!(shared.clans.lock().await.raid_unpaid().is_empty());
    // Lần kiểm nền chạy lại: không thành hai thư.
    super::raid::tick(&shared).await;
    assert_eq!(store.mails(a, 50).await.unwrap().len(), 1);
    queue.abort();
}
