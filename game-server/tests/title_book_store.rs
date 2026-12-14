//! Sổ danh hiệu trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`): `update_player` ghi thêm, đổi hạn, xoá dòng
//! của `Player::titles` và đọc lại đúng thứ tự; xoá nhân vật thì dòng sổ đi theo. Migration 0059 chép danh hiệu đang đeo của
//! nhân vật cũ vào sổ (`docs/storage.md`).

use std::sync::Arc;

use game_core::model::{Account, Character, OwnedTitle, Player};
use game_storage::{MemoryStore, PgStore, Store};
use sqlx::{Executor, Row};

fn row(title: u32, until: u64) -> OwnedTitle {
    OwnedTitle { title, until }
}

async fn character(store: &Arc<dyn Store>, user: &str, name: &str) -> i64 {
    store
        .insert_account(Account {
            username: user.into(),
            full_name: "Danh Hiệu".into(),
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
    store
        .insert_character(
            Character {
                username: user.into(),
                name: name.into(),
                element: 1,
                level: 40,
                hp: 100,
                map: 29,
                ..Default::default()
            },
            vec![],
        )
        .await
        .unwrap()
        .id
}

async fn edit(store: &Arc<dyn Store>, id: i64, f: impl FnOnce(&mut Player) + Send + 'static) {
    store.update_player(id, Box::new(f)).await.unwrap();
}

async fn book(store: &Arc<dyn Store>, id: i64) -> (u32, u64, Vec<OwnedTitle>) {
    let p = store.player(id).await.unwrap().unwrap().1;
    (p.character.title, p.character.title_until, p.titles)
}

async fn flow(store: Arc<dyn Store>, tag: u64) {
    let a = character(&store, &format!("sdh_{tag}_a"), &format!("Sdh{tag}a")).await;
    let b = character(&store, &format!("sdh_{tag}_b"), &format!("Sdh{tag}b")).await;
    assert_eq!(book(&store, a).await, (0, 0, vec![]));

    // Thêm hai dòng và đeo một: đọc lại xếp theo mã danh hiệu, hạn u64 lớn vẫn nguyên.
    let far = i64::MAX as u64;
    edit(&store, a, move |p| {
        p.titles = vec![row(726, 5_000), row(723, far)];
        (p.character.title, p.character.title_until) = (726, 5_000);
    })
    .await;
    assert_eq!(
        book(&store, a).await,
        (726, 5_000, vec![row(723, far), row(726, 5_000)])
    );
    // Nhân vật khác không dính.
    assert_eq!(book(&store, b).await, (0, 0, vec![]));

    // Đổi hạn một dòng, bỏ một dòng, thêm một dòng trong cùng một lần ghi.
    edit(&store, a, |p| {
        p.titles = vec![row(726, 9_000), row(724, 7_000)];
        p.character.title_until = 9_000;
    })
    .await;
    assert_eq!(
        book(&store, a).await,
        (726, 9_000, vec![row(724, 7_000), row(726, 9_000)])
    );

    // Lần ghi không đụng sổ thì sổ giữ nguyên; tháo thì chỉ cột đang đeo đổi.
    edit(&store, a, |p| {
        (p.character.title, p.character.title_until) = (0, 0);
        p.character.xu += 1;
    })
    .await;
    assert_eq!(
        book(&store, a).await,
        (0, 0, vec![row(724, 7_000), row(726, 9_000)])
    );

    // Hai nhân vật có cùng danh hiệu: khoá là (nhân vật, danh hiệu).
    edit(&store, b, |p| p.titles = vec![row(726, 1)]).await;
    assert_eq!(book(&store, b).await.2, [row(726, 1)]);
    assert_eq!(book(&store, a).await.2.len(), 2);

    // Xoá hết.
    edit(&store, a, |p| p.titles.clear()).await;
    assert_eq!(book(&store, a).await, (0, 0, vec![]));
    assert_eq!(book(&store, b).await.2, [row(726, 1)]);
}

fn tag() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        % 1_000_000
}

#[tokio::test]
async fn memory_store_keeps_the_title_book() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_keeps_the_title_book() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect_with(&url, 2).await.unwrap();
    let pool = pg.pool().clone();
    let store: Arc<dyn Store> = Arc::new(pg);
    let tag = tag();
    flow(store.clone(), tag).await;

    // Xoá nhân vật: dòng sổ đi theo (ON DELETE CASCADE).
    let user = format!("sdh_{tag}_b");
    let id = store.character(&user).await.unwrap().unwrap().id;
    let count = |id: i64| {
        let pool = pool.clone();
        async move {
            sqlx::query("SELECT COUNT(*) FROM character_titles WHERE character_id = $1")
                .bind(id)
                .fetch_one(&pool)
                .await
                .unwrap()
                .get::<i64, _>(0)
        }
    };
    assert_eq!(count(id).await, 1);
    sqlx::query("DELETE FROM characters WHERE id = $1")
        .bind(id)
        .execute(&pool)
        .await
        .unwrap();
    assert_eq!(count(id).await, 0);
}

/// Thao tác phải chờ khoá dòng nhân vật đọc được sổ mà transaction giữ khoá vừa ghi: sổ đọc sau câu khoá, không phải bằng
/// truy vấn con trong chính câu `SELECT … FOR UPDATE` (câu đó chờ khoá xong vẫn thấy sổ của lúc bắt đầu chờ).
#[tokio::test]
async fn postgres_reads_the_title_book_after_waiting_for_the_row_lock() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect_with(&url, 3).await.unwrap();
    let pool = pg.pool().clone();
    let store: Arc<dyn Store> = Arc::new(pg);
    let tag = tag();
    let id = character(&store, &format!("sdh_{tag}_k"), &format!("Sdh{tag}k")).await;
    edit(&store, id, |p| p.titles = vec![row(723, 5_000)]).await;

    let mut holder = pool.begin().await.unwrap();
    sqlx::query("SELECT id FROM characters WHERE id = $1 FOR UPDATE")
        .bind(id)
        .execute(&mut *holder)
        .await
        .unwrap();
    sqlx::query("DELETE FROM character_titles WHERE character_id = $1 AND title = 723")
        .bind(id)
        .execute(&mut *holder)
        .await
        .unwrap();
    sqlx::query(
        "INSERT INTO character_titles (character_id, title, until_ms) VALUES ($1, 726, 9000)",
    )
    .bind(id)
    .execute(&mut *holder)
    .await
    .unwrap();

    let seen = Arc::new(std::sync::Mutex::new(None));
    let waiter = tokio::spawn({
        let (store, seen) = (store.clone(), seen.clone());
        async move {
            edit(&store, id, move |p| {
                *seen.lock().unwrap() = Some(p.titles.clone());
                // Ghi lại theo sổ vừa đọc: sổ cũ thì dòng 726 của transaction kia bị xoá mất.
                p.character.xu += 1;
            })
            .await;
        }
    });
    tokio::time::sleep(std::time::Duration::from_millis(300)).await;
    assert!(!waiter.is_finished(), "thao tác thứ hai phải đang chờ khoá");
    holder.commit().await.unwrap();
    waiter.await.unwrap();

    assert_eq!(seen.lock().unwrap().clone(), Some(vec![row(726, 9_000)]));
    assert_eq!(book(&store, id).await.2, [row(726, 9_000)]);
}

/// Chạy đúng file migration 0059 trên một bảng `characters` cũ (schema riêng, xoá sau khi xong): nhân vật đang đeo danh hiệu
/// (còn hạn hay đã quá hạn) có một dòng sổ với đúng hạn cũ, nhân vật không đeo thì không có dòng nào.
#[tokio::test]
async fn migration_0059_copies_the_worn_title_of_old_characters_into_the_book() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect_with(&url, 1).await.unwrap();
    let mut conn = pg.pool().acquire().await.unwrap();
    let schema = format!("sdh_mig_{}", tag());
    conn.execute(
        format!(
            "CREATE SCHEMA {schema}; SET search_path TO {schema};
             CREATE TABLE characters (
                 id BIGINT PRIMARY KEY,
                 title INTEGER NOT NULL DEFAULT 0,
                 title_until BIGINT NOT NULL DEFAULT 0
             );
             INSERT INTO characters (id, title, title_until) VALUES
                 (1, 726, 1800000000000), (2, 0, 0), (3, 723, 5), (4, 0, 99);"
        )
        .as_str(),
    )
    .await
    .unwrap();
    conn.execute(include_str!(
        "../crates/storage/migrations/0059_character_titles.sql"
    ))
    .await
    .unwrap();
    let rows = sqlx::query(
        "SELECT character_id, title, until_ms FROM character_titles ORDER BY character_id",
    )
    .fetch_all(&mut *conn)
    .await
    .unwrap();
    let got: Vec<(i64, i32, i64)> = rows
        .iter()
        .map(|r| (r.get(0), r.get(1), r.get(2)))
        .collect();
    assert_eq!(got, [(1, 726, 1_800_000_000_000), (3, 723, 5)]);
    // Cột đang đeo của nhân vật không đổi.
    let worn: (i32, i64) = sqlx::query("SELECT title, title_until FROM characters WHERE id = 1")
        .fetch_one(&mut *conn)
        .await
        .map(|r| (r.get(0), r.get(1)))
        .unwrap();
    assert_eq!(worn, (726, 1_800_000_000_000));
    // Khoá chính (nhân vật, danh hiệu) và khoá ngoại xoá theo nhân vật.
    assert!(conn
        .execute("INSERT INTO character_titles VALUES (1, 726, 7)")
        .await
        .is_err());
    conn.execute("DELETE FROM characters WHERE id = 1")
        .await
        .unwrap();
    let left: i64 = sqlx::query("SELECT COUNT(*) FROM character_titles")
        .fetch_one(&mut *conn)
        .await
        .unwrap()
        .get(0);
    assert_eq!(left, 1);
    conn.execute(format!("SET search_path TO public; DROP SCHEMA {schema} CASCADE;").as_str())
        .await
        .unwrap();
}
