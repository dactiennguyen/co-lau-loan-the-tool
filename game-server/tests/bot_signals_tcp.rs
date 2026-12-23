//! Dấu hiệu chơi bằng máy qua TCP (docs/rules/admin.md#cảnh-báo-bất-thường): trận ghi nhịp tay đo ở server và cờ tự
//! động (`battle_log`); bước đi bị chặn ghi Nhật ký `move_reject` mỗi 20 lần và lúc rời game; lần quét ra cảnh báo
//! `fast_actions`, `move_reject`; trận tự động nhanh hơn game ra `auto_fast`; nước tới trước khi client diễn xong lượt
//! quái ra `too_early`; nghỉ giữa trận (`gap_regular`) và trận tay không có báo cáo thiết bị (`no_device`) gom giống nhau ở
//! Postgres và bộ nhớ.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::alerts::AlertRule;
use game_core::data::{Catalog, Start};
use game_core::history::JournalKind;
use game_protocol::{c2s, s2c};
use game_server::client;
use game_server::Shared;
use game_storage::{AlertFilter, MemoryStore, Store};
use serde_json::{json, Value};

/// Lợn Rừng (mob 1) không đánh, đủ máu để cần vài nước; ngưỡng cảnh báo thấp cho một trận.
fn world() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack) = (150, 0);
    m.drops.clear();
    cat.drop_bands.clear();
    cat.welfare = Default::default();
    cat.level_mails.clear();
    cat.alerts.fast_min_actions = 2;
    cat.alerts.fast_min_battles = 1;
    cat.alerts.move_min_rejects = 20;
    cat.alerts.too_early_min_moves = 1;
    cat
}

/// Chờ task ghi lịch sử (mỗi giây một lô) tới khi `ready` đúng.
async fn until<F, Fut>(mut ready: F)
where
    F: FnMut() -> Fut,
    Fut: std::future::Future<Output = bool>,
{
    for _ in 0..50 {
        if ready().await {
            return;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    panic!("lịch sử chưa ghi sau 5 giây");
}

#[tokio::test]
async fn battles_record_server_side_pace_and_rejected_steps_reach_the_journal() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "nhip_tay_01", "NhipTay").await;
    let id = store.character("nhip_tay_01").await.unwrap().unwrap().id;

    // Bot gửi nước ngay khi nhận kết quả: nhịp tay vài ms, không bật tự động.
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    fight_to_the_end(&mut r, &mut w, board).await;
    until(|| async { store.battle_log(id, 10, 0).await.unwrap().total == 1 }).await;
    let row = &store.battle_log(id, 10, 0).await.unwrap().rows[0];
    assert_eq!(row.auto, Some(false));
    let pace = row.pace.expect("trận có nước thì có nhịp tay");
    assert!(pace.actions >= 2, "{pace:?}");
    assert!(
        pace.median_ms < 300 && pace.min_ms <= pace.median_ms,
        "{pace:?}"
    );
    // Lượt quái client phải diễn ít nhất 2,4 s (`alerts::shown`): nước gửi ngay là tới sớm.
    assert!(
        pace.early >= 1 && pace.early <= pace.actions && pace.early_gap_ms >= 1_500,
        "{pace:?}"
    );

    // Có bước được nhận rồi thì ra ngoài bản đồ không phải do lag lúc vừa vào.
    exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(780, 400)).await;
    // Ra ngoài bản đồ: server trả lại chỗ cũ, đếm; 20 lần một dòng Nhật ký, 3 lần còn lại ghi lúc rời game.
    for _ in 0..23 {
        let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(60_000, 400)).await;
        assert_eq!(
            client::position(find(&got, s2c::POSITION)),
            Some((780, 400))
        );
    }
    let rejects = || async {
        store
            .journal_log(id, Some(JournalKind::MoveReject), (None, None), 10, 0)
            .await
            .unwrap()
    };
    until(|| async { rejects().await.total == 1 }).await;
    drop((r, w));
    until(|| async { rejects().await.total == 2 }).await;
    let rows = rejects().await.rows;
    let counts: Vec<(u64, u64, u64)> = rows
        .iter()
        .map(|j| {
            let n = |k: &str| j.detail[k].as_u64().unwrap();
            (n("count"), n("outside"), n("map"))
        })
        .collect();
    assert_eq!(counts, vec![(3, 3, 2), (20, 20, 2)], "mới trước");

    // Quét: trận nhanh (ngưỡng 1 trận) và 23 bước bị chặn (ngưỡng 20); chưa đánh liền đủ giờ.
    let shared = Shared::with_today(store.clone(), fixed_day).with_catalog(cat);
    let report = game_server::alerts::scan(&shared, game_core::common::time::now_ms())
        .await
        .unwrap();
    let hit = |rule| {
        report
            .by_rule
            .iter()
            .find(|(k, _)| *k == rule)
            .map_or(0, |e| e.1)
    };
    assert_eq!(
        (
            hit(AlertRule::FastActions),
            hit(AlertRule::MoveReject),
            hit(AlertRule::NonStop),
            hit(AlertRule::TooEarly)
        ),
        (1, 1, 0, 1)
    );
    let f = AlertFilter {
        rules: vec![AlertRule::MoveReject],
        ..AlertFilter::default()
    };
    let page = store.alerts(&f, 10, 0).await.unwrap();
    assert_eq!(page.rows[0].character_id, id);
    assert_eq!(page.rows[0].evidence["count"], 23);
    assert_eq!(page.rows[0].evidence["outside"], 23);
}

/// Các dòng Nhật ký `move_reject` cộng lại: (bị chặn, do lag, đoạn đồng hồ nhanh, phần trăm nhanh nhất).
async fn reject_sums(store: &Arc<dyn Store>, id: i64) -> (u64, u64, u64, u64) {
    let sums = store.alert_rejects(0).await.unwrap();
    sums.iter()
        .find(|g| g.character_id == id)
        .map_or((0, 0, 0, 0), |g| (g.count, g.lag, g.clock, g.clock_percent))
}

#[tokio::test]
async fn steps_held_up_by_the_network_are_journaled_as_lag() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_walk_speed(217)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "mang_lag_01", "MangLag").await;
    let id = store.character("mang_lag_01").await.unwrap().unwrap().id;
    exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(780, 400)).await;
    // Mạng đứng 1,8 giây, 18 bước chạy (217 đơn vị mỗi giây) dồn về một lúc: thùng quãng đi chỉ đủ khoảng một giây.
    tokio::time::sleep(Duration::from_millis(1_800)).await;
    // Gửi liền một mạch rồi mới đọc: chờ trả lời từng bước thì máy CI chậm kịp hồi quãng đi, không bước nào bị chặn.
    for i in 1..=18u16 {
        client::write_frame(&mut w, c2s::MOVE, &client::move_to(780 - i * 21, 400))
            .await
            .unwrap();
    }
    exchange(&mut r, &mut w, c2s::PING, &7u32.to_be_bytes()).await;
    drop((r, w));
    until(|| async { reject_sums(&store, id).await.0 > 0 }).await;
    let (count, lag, clock, _) = reject_sums(&store, id).await;
    assert!((3..=10).contains(&count), "{count}");
    assert_eq!((lag, clock), (count, 0));
}

#[tokio::test]
async fn a_fast_ping_rhythm_is_journaled_and_raises_the_alert() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = world();
    cat.alerts.move_min_clock = 1;
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let (_r, mut w) = new_player(addr, "dong_ho_01", "DongHo").await;
    let id = store.character("dong_ho_01").await.unwrap().unwrap().id;
    // Game gửi cách nhau ít nhất 2 giây; ở đây khoảng 250 ms.
    for _ in 0..=40 {
        client::write_frame(&mut w, c2s::PING, &7u32.to_be_bytes())
            .await
            .unwrap();
        tokio::time::sleep(Duration::from_millis(250)).await;
    }
    until(|| async { reject_sums(&store, id).await.2 == 1 }).await;
    let (count, _, _, percent) = reject_sums(&store, id).await;
    assert_eq!(count, 0);
    assert!((500..=1_000).contains(&percent), "{percent}");
    let shared = Shared::with_today(store.clone(), fixed_day).with_catalog(cat);
    let report = game_server::alerts::scan(&shared, game_core::common::time::now_ms())
        .await
        .unwrap();
    assert!(report.by_rule.contains(&(AlertRule::MoveReject, 1)));
}

/// Một trận đã ghi với nhịp tay cho trước.
fn paced(id: i64, at: u64, auto: Option<bool>, median: u32, sd: u32) -> game_storage::BattleRow {
    game_storage::BattleRow {
        id: 0,
        at,
        character_id: id,
        mob_id: 1,
        spawn: 1,
        map: 1,
        level: 1,
        mob_level: 1,
        result: game_storage::RESULT_WON,
        turns: 3,
        ms: 30_000,
        exp: 10,
        xu: 0,
        drops: Vec::new(),
        rolled: false,
        drop_percent: 100,
        xu_khoa_percent: 100,
        auto,
        pace: auto.map(|_| game_core::alerts::Pace {
            actions: 10,
            min_ms: median / 2,
            median_ms: median,
            sd_ms: sd,
            ..Default::default()
        }),
    }
}

#[tokio::test]
async fn bot_signal_queries_on_postgres_match_the_memory_store() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(game_storage::PgStore::connect(&url).await.unwrap());
    let mem: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let now = game_core::common::time::now_ms();
    // Mã nhân vật giả, không trùng lần chạy khác (bảng lịch sử không có khoá ngoại).
    let base = -((now % 1_000_000_000) as i64) * 10;
    let (bot, autoer, human, old, speeder) = (base - 1, base - 2, base - 3, base - 4, base - 5);
    let ids = [bot, autoer, human, old, speeder];
    let m = 60_000;
    let mut b = game_storage::HistoryBatch::default();
    for j in 0..12u64 {
        let mut early = paced(bot, now - j * m, Some(false), 20, 5);
        if let Some(p) = early.pace.as_mut() {
            (p.early, p.early_gap_ms) = (7, 2_000 + j as u32);
        }
        b.battles.push(early);
        b.battles
            .push(paced(autoer, now - j * m, Some(true), 1_500, 3));
        // Tự động nhanh hơn game (game chờ 1 s): 800 ms, 3 lần đo (dưới ngưỡng đo của trận tay).
        let mut fast_auto = paced(speeder, now - j * m, Some(true), 800 + j as u32, 300);
        if let Some(p) = fast_auto.pace.as_mut() {
            p.actions = 3;
        }
        b.battles.push(fast_auto);
        // Người thật: nghỉ 30 phút giữa hai nửa.
        let gap = if j >= 6 { 30 * m } else { 0 };
        b.battles.push(paced(
            human,
            now - j * m - gap,
            Some(false),
            900 + j as u32,
            400,
        ));
        // Dòng trước migration: không xét.
        b.battles.push(paced(old, now - j * m, None, 0, 0));
    }
    let journal = |at: u64, detail: Value| game_storage::JournalRow {
        id: 0,
        at,
        character_id: bot,
        kind: JournalKind::MoveReject,
        source: "other".into(),
        detail,
    };
    b.journal.push(journal(
        now - 5 * m,
        json!({"map": 3, "count": 20, "outside": 0, "jump": 0, "physics": 2, "speed": 18, "lag": 12,
               "clock": 1, "clockPercent": 150}),
    ));
    b.journal.push(journal(
        now - m,
        json!({"map": 8, "count": 5, "outside": 1, "jump": 0, "physics": 4, "speed": 0, "lag": 1,
               "clock": 2, "clockPercent": 201}),
    ));
    pg.history_write(b.clone()).await.unwrap();
    mem.history_write(b).await.unwrap();

    let since = now - 24 * 3_600_000;
    let pace = |s: Arc<dyn Store>| async move {
        let mut v = s.alert_pace(since, 5, 300, 25, 3, 900).await.unwrap();
        v.retain(|g| ids.contains(&g.character_id));
        v.sort_by_key(|g| g.character_id);
        v
    };
    let (p, q) = (pace(pg.clone()).await, pace(mem.clone()).await);
    assert_eq!(p, q);
    // Bot: 12 trận nhanh, 12 trận đều; tự động 1,5 s đều nhưng không tính; người thật không nhanh, không đều. Speeder:
    // 12 trận tự động dưới 900 ms (3 lần đo nên không vào phần trận tay).
    assert_eq!(p.len(), 2, "{p:?}");
    let (sp, p) = (&p[0], &p[1..]);
    assert_eq!(
        (
            sp.character_id,
            sp.battles,
            sp.auto_battles,
            sp.auto_fast,
            sp.auto_best_median_ms,
            sp.auto_avg_median_ms,
            sp.auto_min_ms,
            sp.auto_last_at
        ),
        (speeder, 0, 12, 12, 800, 806, 400, now)
    );
    assert_eq!(
        (
            p[0].character_id,
            p[0].battles,
            p[0].fast,
            p[0].regular,
            p[0].auto,
            p[0].auto_fast
        ),
        (bot, 12, 12, 12, 0, 0)
    );
    assert_eq!(
        (p[0].best_median_ms, p[0].avg_median_ms, p[0].min_ms),
        (20, 20, 10)
    );

    let early = |s: Arc<dyn Store>, min| async move {
        let mut v = s.alert_early(since, min).await.unwrap();
        v.retain(|g| ids.contains(&g.character_id));
        v
    };
    let (p, q) = (early(pg.clone(), 84).await, early(mem.clone(), 84).await);
    assert_eq!(p, q);
    // Bot: 12 trận × 7 nước sớm = 84; người khác không có nước sớm.
    assert_eq!(
        p.iter()
            .map(|g| (
                g.character_id,
                g.battles,
                g.moves,
                g.early,
                g.max_gap_ms,
                g.last_at
            ))
            .collect::<Vec<_>>(),
        vec![(bot, 12, 120, 84, 2_011, now)]
    );
    assert!(early(pg.clone(), 85).await.is_empty());
    assert!(early(mem.clone(), 85).await.is_empty());

    let gaps = |s: Arc<dyn Store>, min| async move {
        let mut v = s
            .alert_gaps(since, game_core::alerts::GAP_MAX_MS, min)
            .await
            .unwrap();
        v.retain(|g| ids.contains(&g.character_id));
        v.sort_by_key(|g| g.character_id);
        v
    };
    let (p, q) = (gaps(pg.clone(), 10).await, gaps(mem.clone(), 10).await);
    assert_eq!(p, q);
    // Trận 30 s mỗi phút: nghỉ 30 s. Bot 11 lần nghỉ; người thật 10 (lần nghỉ 30 phút quá 60 s nên bỏ); trận tự động và dòng
    // cũ không tính.
    let got: Vec<(i64, u64, u32, u32, u64)> = p
        .iter()
        .map(|g| (g.character_id, g.gaps, g.p50_ms, g.p90_ms, g.last_at))
        .collect();
    assert_eq!(
        got,
        vec![
            (human, 10, 30_000, 30_000, now),
            (bot, 11, 30_000, 30_000, now)
        ]
    );
    let (p, q) = (gaps(pg.clone(), 11).await, gaps(mem.clone(), 11).await);
    assert_eq!(p, q);
    assert_eq!(
        p.iter().map(|g| g.character_id).collect::<Vec<_>>(),
        vec![bot]
    );

    let no_dev = |s: Arc<dyn Store>, min| async move {
        let mut v = s
            .alert_no_device(since, min, since - 24 * 3_600_000)
            .await
            .unwrap();
        v.retain(|g| ids.contains(&g.character_id));
        v.sort_by_key(|g| g.character_id);
        v
    };
    let (p, q) = (no_dev(pg.clone(), 12).await, no_dev(mem.clone(), 12).await);
    assert_eq!(p, q);
    // 12 trận tay, chưa từng có báo cáo thiết bị (mã giả không có dòng `device_reports`); trận tự động không tính.
    let got: Vec<(i64, u64, u64, u64)> = p
        .iter()
        .map(|g| (g.character_id, g.battles, g.last_report_at, g.last_at))
        .collect();
    assert_eq!(got, vec![(human, 12, 0, now), (bot, 12, 0, now)]);
    assert!(no_dev(pg.clone(), 13).await.is_empty());
    // Bản bộ nhớ: báo cáo gần đây bỏ khỏi danh sách; báo cáo quá cũ (trước khoảng lùi 24 giờ) vẫn báo.
    let rep = game_core::device::DeviceReport::new(1, 0, 0, "0.1.127", "Pixel", &[]).unwrap();
    mem.device_save(human, &rep, now - m).await.unwrap();
    let old = since - 25 * 3_600_000;
    mem.device_save(bot, &rep, old).await.unwrap();
    let got: Vec<(i64, u64)> = no_dev(mem.clone(), 12)
        .await
        .iter()
        .map(|g| (g.character_id, g.last_report_at))
        .collect();
    assert_eq!(got, vec![(bot, old)]);

    let rejects = |s: Arc<dyn Store>| async move {
        let mut v = s.alert_rejects(since).await.unwrap();
        v.retain(|g| ids.contains(&g.character_id));
        v
    };
    let (p, q) = (rejects(pg.clone()).await, rejects(mem.clone()).await);
    assert_eq!(p, q);
    assert_eq!(
        (
            p[0].count,
            p[0].outside,
            p[0].physics,
            p[0].speed,
            p[0].maps.clone()
        ),
        (25, 1, 6, 18, vec![3, 8])
    );

    let runs = |s: Arc<dyn Store>| async move {
        let mut v = s.alert_runs(since, 10 * m, 5 * m).await.unwrap();
        v.retain(|g| ids.contains(&g.character_id));
        v.sort_by_key(|g| g.character_id);
        v
    };
    let (p, q) = (runs(pg.clone()).await, runs(mem.clone()).await);
    assert_eq!(p, q);
    // Bot đánh liền 12 trận; người thật hai đoạn 6 trận (lấy đoạn dài nhất); tự động và dòng cũ không tính.
    let got: Vec<(i64, u64, u64)> = p
        .iter()
        .map(|r| (r.character_id, r.battles, r.to - r.from))
        .collect();
    assert_eq!(
        got,
        vec![(human, 6, 5 * m + 30_000), (bot, 12, 11 * m + 30_000),]
    );

    // Đã xem tất cả: chỉ cảnh báo Mới khớp bộ lọc.
    use game_core::alerts::{AlertStatus, Found, Severity};
    for who in [bot, human] {
        let f = Found {
            rule: AlertRule::FastActions,
            character_id: who,
            severity: Severity::Medium,
            evidence: json!({}),
        };
        pg.alert_record(f, now, 3_600_000).await.unwrap();
    }
    let only_bot = AlertFilter {
        rules: vec![AlertRule::FastActions],
        character_id: Some(bot),
        ..AlertFilter::default()
    };
    assert_eq!(pg.alerts_seen(&only_bot, "quantri", now).await.unwrap(), 1);
    assert_eq!(pg.alerts_seen(&only_bot, "quantri", now).await.unwrap(), 0);
    for (who, want) in [(bot, AlertStatus::Seen), (human, AlertStatus::New)] {
        let f = AlertFilter {
            character_id: Some(who),
            ..AlertFilter::default()
        };
        let a = pg.alerts(&f, 5, 0).await.unwrap().rows.remove(0);
        assert_eq!(a.status, want);
    }
}
