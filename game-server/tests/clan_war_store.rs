//! Tranh Bá trong store (docs/rules/clan.md#tranh-bá-sứ-quân): các tuần còn nợ thư quà (bộ nhớ, và PostgreSQL nếu có
//! `TEST_DATABASE_URL`); cột JSON không đọc được là lỗi có tên cột và tuần, không thành danh sách rỗng.

use std::collections::BTreeMap;
use std::sync::Arc;

use game_core::clan::war::{Board, BoardRow, WarClan, WarMail, WarPerson, WarResult};
use game_storage::{ClanWarStore, MemoryStore, PgStore, Store, StoreError};

fn result(week: i64, mailed: bool) -> WarResult {
    WarResult {
        week,
        settled_at: 1_800_000_000_000,
        boss: vec![BoardRow {
            rank: 1,
            clan: 7,
            name: "Long Ho".into(),
            flag: 1,
            value: 10,
            at: 1,
        }],
        pk: Vec::new(),
        mailed,
        pending: vec![WarMail {
            week,
            board: Board::Boss,
            rank: 1,
            clan: 7,
            clan_name: "Long Ho".into(),
            character: 1,
            name: "An".into(),
        }],
    }
}

/// Ba tuần liền nhau từ `first`: tuần giữa đã gửi xong thư, hai tuần kia còn nợ.
async fn unmailed_weeks(store: Arc<dyn Store>, first: i64) {
    for (week, mailed) in [(first, false), (first + 1, true), (first + 2, false)] {
        store.clan_war_settle(&result(week, mailed)).await.unwrap();
    }
    let owed = store.clan_war_unmailed_weeks(1_000).await.unwrap();
    let mine: Vec<i64> = owed
        .iter()
        .copied()
        .filter(|w| (first..first + 3).contains(w))
        .collect();
    assert_eq!(mine, [first, first + 2], "chỉ tuần chưa gửi xong, cũ trước");
    assert!(owed.windows(2).all(|w| w[0] < w[1]));
    assert_eq!(
        store.clan_war_unmailed_weeks(1).await.unwrap().len(),
        1,
        "không quá `limit`"
    );
    // Ghi dấu đã gửi thì tuần đó hết nợ.
    store.clan_war_settle(&result(first, true)).await.unwrap();
    let owed = store.clan_war_unmailed_weeks(1_000).await.unwrap();
    assert!(!owed.contains(&first) && owed.contains(&(first + 2)));
}

#[tokio::test]
async fn unmailed_weeks_in_memory() {
    unmailed_weeks(Arc::new(MemoryStore::default()), 100).await;
}

async fn wipe(store: &PgStore, weeks: std::ops::Range<i64>) {
    for table in ["clan_war_people", "clan_war_clans", "clan_war_results"] {
        sqlx::query(&format!(
            "DELETE FROM {table} WHERE week >= $1 AND week < $2"
        ))
        .bind(weeks.start)
        .bind(weeks.end)
        .execute(store.pool())
        .await
        .unwrap();
    }
}

fn backend(r: Result<impl std::fmt::Debug, StoreError>) -> String {
    match r {
        Err(StoreError::Backend(m)) => m,
        other => panic!("phải là lỗi database: {other:?}"),
    }
}

/// Các tuần của test nằm xa trong quá khứ: không tuần thật nào (và không test nào khác) dùng, kết quả mới nhất của server
/// khác trên cùng database không bao giờ là dòng của test này.
#[tokio::test]
async fn on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect_with(&url, 2).await.unwrap());
    let first = 10
        + (std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .unwrap()
            .as_millis()
            % 500) as i64
            * 4;
    let weeks = first..first + 4;
    wipe(&store, weeks.clone()).await;
    unmailed_weeks(store.clone(), first).await;

    // Cột `pending` không còn là danh sách thư: lỗi, không phải "không có thư".
    let bad = first + 2;
    sqlx::query("UPDATE clan_war_results SET pending = '{\"hong\": 1}'::jsonb WHERE week = $1")
        .bind(bad)
        .execute(store.pool())
        .await
        .unwrap();
    let message = backend(store.clan_war_result(Some(bad)).await);
    assert!(
        message.contains("pending") && message.contains(&bad.to_string()),
        "{message}"
    );
    backend(store.clan_war_results(1_000).await);
    // Tuần hỏng vẫn nằm trong các tuần còn nợ (chỉ đọc số tuần), tuần lành vẫn đọc được.
    assert!(store
        .clan_war_unmailed_weeks(1_000)
        .await
        .unwrap()
        .contains(&bad));
    assert!(store.clan_war_result(Some(first)).await.unwrap().is_some());

    // Sổ của buổi: `beaten`, `eligible` hỏng cũng là lỗi.
    let week = first + 3;
    let person = WarPerson {
        character: 1,
        clan: 7,
        name: "An".into(),
        points: 3,
        damage: 0,
        streak: 0,
        best_streak: 0,
        wins: 1,
        losses: 0,
        beaten: BTreeMap::from([(2, 1)]),
        zone: Some(0),
    };
    let clan = WarClan {
        clan: 7,
        name: "Long Ho".into(),
        flag: 1,
        damage: 0,
        damage_at: 0,
        points: 3,
        points_at: 1,
        eligible: vec![(1, "An".into())],
    };
    store
        .clan_war_save(
            week,
            std::slice::from_ref(&person),
            std::slice::from_ref(&clan),
        )
        .await
        .unwrap();
    assert_eq!(
        store.clan_war_load(week).await.unwrap(),
        (vec![person], vec![clan])
    );
    sqlx::query("UPDATE clan_war_people SET beaten = '[1, 2]'::jsonb WHERE week = $1")
        .bind(week)
        .execute(store.pool())
        .await
        .unwrap();
    let message = backend(store.clan_war_load(week).await);
    assert!(
        message.contains("beaten") && message.contains(&week.to_string()),
        "{message}"
    );
    sqlx::query("UPDATE clan_war_people SET beaten = '{}'::jsonb WHERE week = $1")
        .bind(week)
        .execute(store.pool())
        .await
        .unwrap();
    sqlx::query("UPDATE clan_war_clans SET eligible = '\"hong\"'::jsonb WHERE week = $1")
        .bind(week)
        .execute(store.pool())
        .await
        .unwrap();
    let message = backend(store.clan_war_load(week).await);
    assert!(message.contains("eligible"), "{message}");

    wipe(&store, weeks).await;
}
