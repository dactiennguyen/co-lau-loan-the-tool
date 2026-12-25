//! Điểm tuần Đấu Trường trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`): `arena_save_pair` ghi hai dòng chung
//! một lần, `arena_rank` đếm hạng trong database ra đúng như `rk::rank_of` trên cả bậc.

use std::sync::Arc;

use game_core::arena::ranked::{self as rk, Bracket, Standing};
use game_core::model::{Account, Character};
use game_storage::{MemoryStore, PgStore, Store};
use Bracket::{From30, From51};

fn standing(week: i64, bracket: Bracket, best: u32, best_at: u64, matches_week: u16) -> Standing {
    Standing {
        week,
        bracket,
        points: best.saturating_sub(5),
        best,
        best_at,
        day: 20_000,
        matches_day: matches_week.min(3),
        matches_week,
        opponents: vec![7, 8],
    }
}

async fn flow(store: Arc<dyn Store>, tag: u64) {
    // Mỗi tài khoản một nhân vật.
    let mut ids = Vec::new();
    for i in 0..6 {
        let user = format!("dt_{tag}_{i}");
        store
            .insert_account(Account {
                username: user.clone(),
                full_name: "Đấu Trường".into(),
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
        let c = store
            .insert_character(
                Character {
                    username: user,
                    name: format!("Dt{tag}x{i}"),
                    element: 1,
                    level: 40,
                    hp: 100,
                    map: 29,
                    ..Default::default()
                },
                vec![],
            )
            .await
            .unwrap();
        ids.push(c.id);
    }
    // Tuần riêng của lần chạy này: database dùng chung không lẫn dòng của lần khác.
    let week = 1_000_000 + tag as i64;

    // Ghi đôi: đọc lại đúng cả hai dòng; dòng của nhân vật không có thì bỏ qua, dòng kia vẫn ghi.
    let a = standing(week, From30, 1010, 500, 2);
    let b = standing(week, From30, 1010, 400, 1);
    store
        .arena_save_pair((ids[0], a.clone()), (ids[1], b.clone()))
        .await
        .unwrap();
    assert_eq!(store.arena_standing(ids[0]).await.unwrap(), Some(a));
    assert_eq!(store.arena_standing(ids[1]).await.unwrap(), Some(b));
    let c = standing(week, From30, 1010, 400, 4);
    store
        .arena_save_pair((ids[2], c.clone()), (i64::MAX, c.clone()))
        .await
        .unwrap();
    assert_eq!(store.arena_standing(ids[2]).await.unwrap(), Some(c));
    assert_eq!(store.arena_standing(i64::MAX).await.unwrap(), None);

    // Hạng: điểm cao nhất trước, bằng thì đạt trước, rồi mã nhỏ; chưa đánh trận nào tuần này thì không có hạng; bậc khác không
    // tính.
    store
        .arena_save(ids[3], standing(week, From30, 1030, 900, 1))
        .await
        .unwrap();
    store
        .arena_save(ids[4], standing(week, From30, 2000, 1, 0))
        .await
        .unwrap();
    store
        .arena_save(ids[5], standing(week, From51, 3000, 1, 9))
        .await
        .unwrap();
    let entries = store.arena_entries(week, From30).await.unwrap();
    let mut got = Vec::new();
    for &id in &ids {
        let rank = store.arena_rank(week, From30, id).await.unwrap();
        assert_eq!(
            rank,
            rk::rank_of(&entries, week, From30, id),
            "nhân vật {id}"
        );
        got.push(rank);
    }
    assert_eq!(got, [4, 2, 3, 1, 0, 0]);
    assert_eq!(store.arena_rank(week, From51, ids[5]).await.unwrap(), 1);
    assert_eq!(store.arena_rank(week + 1, From30, ids[3]).await.unwrap(), 0);
}

fn tag() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        % 1_000_000
}

#[tokio::test]
async fn memory_store_saves_pairs_and_counts_ranks() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_saves_pairs_and_counts_ranks() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    flow(Arc::new(store), tag()).await;
}
