//! Lượt leo Thập Nhị Ải trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`): cột `character_welfare.trial` đọc lại
//! nguyên vẹn, xoá được; thống kê đếm từ Nhật ký nhân vật (docs/rules/trials.md).

use std::sync::Arc;

use game_core::history::JournalKind;
use game_core::model::{Account, Character};
use game_core::trials::{Card, Held, Run};
use game_core::welfare::day_of;
use game_storage::{HistoryBatch, JournalRow, MemoryStore, PgStore, Store, TrialGroup};
use serde_json::json;

async fn character(store: &Arc<dyn Store>, user: &str) -> i64 {
    store
        .insert_account(Account {
            username: user.into(),
            full_name: "Leo Ải".into(),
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
        name: user.into(),
        element: 1,
        level: 60,
        hp: 100,
        map: 29,
        ..Default::default()
    };
    store.insert_character(c, vec![]).await.unwrap().id
}

async fn saved(store: &Arc<dyn Store>, id: i64) -> Option<Run> {
    store.player(id).await.unwrap().unwrap().1.welfare.trial
}

/// `at` ở xa hiện tại để dữ liệu khác trong database dùng chung không lẫn vào.
fn line(at: u64, id: i64, cleared: u32, end: &str, cards: serde_json::Value) -> JournalRow {
    JournalRow {
        id: 0,
        at,
        character_id: id,
        kind: JournalKind::Trial,
        source: "trials".into(),
        detail: json!({ "level": 60, "cleared": cleared, "end": end, "cards": cards,
                        "guarded": 2, "partial": 1, "countered": 3, "hit": 0, "kim": 10 }),
    }
}

async fn flow(store: Arc<dyn Store>, tag: u64) {
    let a = character(&store, &format!("tna_{tag}_a")).await;
    let b = character(&store, &format!("tna_{tag}_b")).await;
    assert_eq!(saved(&store, a).await, None);

    let now = 1_700_000_000_000;
    let mut run = Run::new(60, day_of(now), now);
    run.cleared = 2;
    run.fighting = true;
    run.hand.push(Held {
        card: Card::Vigor,
        level: 2,
    });
    let want = run.clone();
    store
        .update_player(a, Box::new(move |p| p.welfare.trial = Some(run)))
        .await
        .unwrap();
    assert_eq!(saved(&store, a).await, Some(want.clone()));
    // Lần ghi khác không làm mất lượt leo; nhân vật khác không dính.
    store
        .update_player(a, Box::new(|p| p.character.xu += 1))
        .await
        .unwrap();
    assert_eq!(saved(&store, a).await, Some(want));
    assert_eq!(saved(&store, b).await, None);
    store
        .update_player(a, Box::new(|p| p.welfare.trial = None))
        .await
        .unwrap();
    assert_eq!(saved(&store, a).await, None);

    let from = 9_000_000_000_000 + tag * 1_000;
    let batch = HistoryBatch {
        journal: vec![
            line(from - 1, a, 6, "won", json!([])),
            line(from, a, 2, "lost", json!([[1, 1], [5, 2]])),
            line(from + 1, b, 2, "lost", json!([[5, 1]])),
            line(from + 2, b, 2, "quit", json!([])),
            JournalRow {
                kind: JournalKind::Level,
                ..line(from + 2, b, 9, "", json!([]))
            },
        ],
        ..Default::default()
    };
    store.history_write(batch).await.unwrap();
    let s = store.trial_stats(from).await.unwrap();
    assert_eq!(s.players, 2);
    let group = |end: &str, runs: u64| TrialGroup {
        level: 60,
        cleared: 2,
        end: end.into(),
        runs,
        counts: [2 * runs, runs, 3 * runs, 0, 10 * runs],
    };
    assert_eq!(s.groups, [group("lost", 2), group("quit", 1)]);
    assert_eq!(s.cards, [(1, 1), (5, 2)]);
    assert_eq!(
        store.trial_stats(from + 10).await.unwrap(),
        Default::default()
    );
}

fn tag() -> u64 {
    game_core::common::time::now_ms() % 1_000_000
}

#[tokio::test]
async fn memory_store_keeps_the_run() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_keeps_the_run() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect_with(&url, 2).await.unwrap();
    flow(Arc::new(pg), tag()).await;
}
