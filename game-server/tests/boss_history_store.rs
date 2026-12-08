//! Lịch sử phiên boss thế giới trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`; docs/rules/boss.md#lịch-sử-phiên):
//! ghi cả bảng một lần (ghi lại cùng phiên không thành hai dòng), danh sách mới trước có người đứng đầu mỗi bậc, đọc lại một
//! phiên đủ mọi dòng.

use std::sync::Arc;

use game_core::boss::{End, Killer, Record, Row, TierBoard};
use game_storage::{MemoryStore, PgStore, Store};

fn row(rank: u32, id: i64, name: &str, damage: u64) -> Row {
    Row {
        rank,
        id,
        name: name.into(),
        level: 40,
        damage,
    }
}

fn record(spawn: u32, started: u64, end: End, rows: u32) -> Record {
    let big: Vec<Row> = (1..=rows)
        .map(|r| row(r, r as i64, &format!("Nv{r}"), 10_000 - r as u64))
        .collect();
    Record {
        id: 0,
        spawn,
        session: 3,
        started,
        ended: started + 600_000,
        end,
        hp: if end == End::Killed { 0 } else { 500 },
        max_hp: 5_400_000,
        participants: rows + 1,
        killer: (end == End::Killed).then(|| Killer {
            id: 2,
            name: "Nv2".into(),
            tier: 1,
            damage: 9_998,
        }),
        tiers: vec![
            TierBoard {
                tier: 1,
                min_level: 30,
                max_level: 50,
                threshold: 9_950,
                count: rows,
                rows: big,
            },
            TierBoard {
                tier: 2,
                min_level: 51,
                max_level: 0,
                threshold: 12_000,
                count: 0,
                rows: vec![],
            },
        ],
    }
}

async fn flow(store: Arc<dyn Store>, tag: u64) {
    let spawn = 1_000_000 + tag as u32;
    let t0 = 1_795_440_780_000 + tag * 1_000;
    let day = 86_400_000;
    let old = record(spawn, t0, End::Escaped, 3);
    let new = record(spawn, t0 + day, End::Killed, 300);
    let id_old = store.boss_session_insert(&old).await.unwrap();
    let id_new = store.boss_session_insert(&new).await.unwrap();
    assert_ne!(id_old, id_new);
    assert_eq!(
        store.boss_session_insert(&new).await.unwrap(),
        id_new,
        "ghi lại cùng phiên: cùng mã"
    );

    let page = store.boss_sessions(Some(spawn), 20, 0).await.unwrap();
    assert_eq!(page.total, 2);
    let ids: Vec<u64> = page.rows.iter().map(|s| s.id).collect();
    assert_eq!(ids, [id_new, id_old], "mới trước");
    let s = &page.rows[0];
    assert_eq!(
        (s.end, s.started, s.ended, s.participants),
        (End::Killed, t0 + day, t0 + day + 600_000, 301)
    );
    assert_eq!(s.killer, new.killer);
    assert_eq!(
        s.leaders.len(),
        1,
        "bậc không ai đánh không có người đứng đầu"
    );
    assert_eq!(
        (s.leaders[0].tier, s.leaders[0].max_level, &s.leaders[0].row),
        (1, 50, &new.tiers[0].rows[0])
    );
    assert_eq!(page.rows[1].killer, None);
    let second = store.boss_sessions(Some(spawn), 1, 1).await.unwrap();
    assert_eq!(
        (second.total, second.rows[0].id),
        (2, id_old),
        "trang thứ hai"
    );

    let got = store.boss_session(id_new).await.unwrap().unwrap();
    assert_eq!(
        got,
        Record { id: id_new, ..new },
        "đủ mọi dòng, đúng thứ tự"
    );
    let got = store.boss_session(id_old).await.unwrap().unwrap();
    assert_eq!(got, Record { id: id_old, ..old });
    assert_eq!(store.boss_session(u64::MAX / 2).await.unwrap(), None);
}

fn tag() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        % 1_000_000
}

#[tokio::test]
async fn memory_store_keeps_every_boss_session() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_keeps_every_boss_session() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    flow(Arc::new(store), tag()).await;
}
