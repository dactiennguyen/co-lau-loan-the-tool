//! Kho đồ trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`): `update_player` ghi phần đổi của `Player::stash`, giữ
//! đủ thuộc tính, không lẫn với túi; xoá nhân vật thì kho đi theo (`docs/rules/stash.md`).

use std::sync::Arc;

use game_core::model::{Account, BagItem, Character, Equipped, PinLock, Player, Term};
use game_storage::{MemoryStore, PgStore, Store};
use sqlx::Row;

async fn character(store: &Arc<dyn Store>, user: &str, name: &str) -> i64 {
    store
        .insert_account(Account {
            username: user.into(),
            full_name: "Kho Đồ".into(),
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
        name: name.into(),
        element: 1,
        level: 40,
        hp: 100,
        map: 1,
        ..Default::default()
    };
    store.insert_character(c, vec![]).await.unwrap().id
}

async fn edit(store: &Arc<dyn Store>, id: i64, f: impl FnOnce(&mut Player) + Send + 'static) {
    store.update_player(id, Box::new(f)).await.unwrap();
}

async fn both(store: &Arc<dyn Store>, id: i64) -> (Vec<BagItem>, Vec<BagItem>) {
    let p = store.player(id).await.unwrap().unwrap().1;
    (p.bag, p.stash)
}

async fn flow(store: Arc<dyn Store>, tag: u64) {
    let a = character(&store, &format!("kho_{tag}_a"), &format!("Kho{tag}a")).await;
    let b = character(&store, &format!("kho_{tag}_b"), &format!("Kho{tag}b")).await;
    assert_eq!(both(&store, a).await, (vec![], vec![]));
    let sword = BagItem {
        slot: 3,
        item_id: 301,
        qty: 1,
        durability: 12,
        locked: true,
        plus: 20,
        element: 4,
        quality: 3,
        // Cánh, cải trang ghi số bảng dòng ở phần cao (`gear::stamp`).
        roll: 3 << 32 | u32::MAX as u64,
        term: Term::Until(1_900_000_000_000),
        gems: Default::default(),
    };
    let pile = BagItem {
        slot: 0,
        item_id: 0,
        qty: 999,
        ..Default::default()
    };
    // Ghi không theo thứ tự ô: đọc lại theo ô. Cùng số ô ở túi và ở kho là hai món khác nhau.
    edit(&store, a, move |p| {
        p.stash = vec![sword, pile];
        p.bag = vec![BagItem { qty: 5, ..pile }];
    })
    .await;
    let bag = vec![BagItem { qty: 5, ..pile }];
    assert_eq!(both(&store, a).await, (bag.clone(), vec![pile, sword]));
    assert_eq!(both(&store, b).await, (vec![], vec![]));
    // Sửa một ô, bỏ một ô, thêm một ô trong cùng một lần ghi; túi không đổi.
    let moved = BagItem { slot: 29, ..sword };
    edit(&store, a, move |p| {
        p.stash = vec![BagItem { qty: 1, ..pile }, moved];
    })
    .await;
    let want = (bag.clone(), vec![BagItem { qty: 1, ..pile }, moved]);
    assert_eq!(both(&store, a).await, want);
    // Lần ghi không đụng kho thì kho giữ nguyên.
    edit(&store, a, |p| p.character.xu += 1).await;
    assert_eq!(both(&store, a).await, want);
    edit(&store, b, move |p| p.stash = vec![pile]).await;
    edit(&store, a, |p| p.stash.clear()).await;
    assert_eq!(both(&store, a).await, (bag, vec![]));
    assert_eq!(both(&store, b).await.1, [pile]);

    // Đồ đang mặc cũng giữ mã bốc có số bảng dòng.
    let wing = Equipped {
        slot: 7,
        item_id: 736,
        plus: 9,
        roll: sword.roll,
        ..Default::default()
    };
    edit(&store, a, move |p| p.equipment = vec![wing]).await;
    let worn = store.player(a).await.unwrap().unwrap().1.equipment;
    assert_eq!(worn, [wing]);

    // Khoá kho: đi và về đủ mọi trường, kể cả khi bỏ khoá.
    let lock = PinLock {
        salt: [7; 16],
        hash: [8; 32],
        set_at: 1_800_000_000_000,
        auto_minutes: None,
        open_until: 1_900_000_000_000,
        device: "f".repeat(64),
        fails: 6,
        blocked_until: 1_900_000_360_000,
    };
    // Tắt tự khoá: mở mãi.
    let kept = PinLock {
        auto_minutes: Some(0),
        open_until: i64::MAX as u64,
        ..lock.clone()
    };
    for want in [Some(lock), Some(kept), None] {
        let set = want.clone();
        edit(&store, b, move |p| p.character.pin_lock = set).await;
        let got = store.player(b).await.unwrap().unwrap().1.character;
        assert!(got.pin_lock == want, "{got:?}");
        let other = store.player(a).await.unwrap().unwrap().1.character;
        assert!(other.pin_lock.is_none());
    }
}

fn tag() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        % 1_000_000
}

#[tokio::test]
async fn memory_store_keeps_the_stash() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_keeps_the_stash() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect_with(&url, 2).await.unwrap();
    let pool = pg.pool().clone();
    let store: Arc<dyn Store> = Arc::new(pg);
    let tag = tag();
    flow(store.clone(), tag).await;
    let user = format!("kho_{tag}_b");
    let id = store.character(&user).await.unwrap().unwrap().id;
    let count = || async {
        sqlx::query("SELECT COUNT(*) FROM stash_items WHERE character_id = $1")
            .bind(id)
            .fetch_one(&pool)
            .await
            .unwrap()
            .get::<i64, _>(0)
    };
    assert_eq!(count().await, 1);
    sqlx::query("DELETE FROM characters WHERE id = $1")
        .bind(id)
        .execute(&pool)
        .await
        .unwrap();
    assert_eq!(count().await, 0);
}
