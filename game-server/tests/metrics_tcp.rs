//! Số liệu vận hành (docs/rules/admin.md#số-liệu-vận-hành): đăng ký, đăng nhập qua cổng game ghi ngày hoạt động; mẫu online;
//! câu SQL của `PgStore` (khi có `TEST_DATABASE_URL`).

mod common;

use std::sync::atomic::{AtomicI64, Ordering};
use std::sync::Arc;

use common::*;
use game_core::common::Date;
use game_core::data::Catalog;
use game_protocol::{c2s, s2c, Reader};
use game_storage::{Cohort, DayCount, MemoryStore, PgStore, Store};

#[tokio::test]
async fn register_and_login_mark_the_day() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let today = fixed_day().days();
    let (_r, _w) = new_player(addr, "sltk0001", "SoLieu").await;
    let (_r2, _w2) = login(addr, "sltk0001").await;
    let (_r3, _w3) = new_player(addr, "sltk0002", "SoLieuHai").await;
    assert_eq!(
        store.day_counts(today, today).await.unwrap(),
        vec![DayCount {
            day: today,
            active: 2,
            signups: 2
        }]
    );
    let (_r4, _w4) = login(addr, "sltk0002").await;
    assert_eq!(
        store.day_counts(today, today).await.unwrap()[0].active,
        2,
        "một người một lần mỗi ngày"
    );
}

/// Ngày của `moving_day` (đổi được giữa test).
static DAY: AtomicI64 = AtomicI64::new(0);

fn moving_day() -> Date {
    Date::from_days(DAY.load(Ordering::SeqCst))
}

#[tokio::test]
async fn playing_past_midnight_counts_for_the_new_day() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let d = fixed_day().days();
    DAY.store(d, Ordering::SeqCst);
    let addr = start(store.clone(), Catalog::sample(), moving_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "sltk0003", "QuaDem").await;
    // Sang ngày mới, không đăng nhập lại: gói kế tiếp đánh dấu (ở tác vụ riêng, chờ chút).
    DAY.store(d + 1, Ordering::SeqCst);
    call(&mut r, &mut w, c2s::PING, &1u32.to_be_bytes()).await;
    for _ in 0..100 {
        if !store.day_counts(d + 1, d + 1).await.unwrap().is_empty() {
            break;
        }
        tokio::time::sleep(std::time::Duration::from_millis(10)).await;
    }
    assert_eq!(
        store.day_counts(d, d + 1).await.unwrap(),
        vec![
            DayCount {
                day: d,
                active: 1,
                signups: 1
            },
            DayCount {
                day: d + 1,
                active: 1,
                signups: 0
            },
        ]
    );
}

#[tokio::test]
async fn password_reset_blocks_enter_game_of_an_earlier_login() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    drop(new_player(addr, "sltk0004", "DoiMatKhau").await);
    // Đăng nhập bằng mật khẩu cũ, dừng ở màn chọn nhân vật; quản trị viên đặt lại mật khẩu.
    let (mut r, mut w) = login(addr, "sltk0004").await;
    let (salt, hash, iterations) =
        game_server::accounts::new_password(&tokio::sync::Semaphore::new(1), "matkhaumoi")
            .await
            .unwrap();
    assert!(store
        .set_password("sltk0004", salt, hash, iterations)
        .await
        .unwrap());
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(
        (f.opcode, Reader::new(&f.payload).str().as_deref()),
        (
            s2c::ERROR,
            Some("Mật khẩu của tài khoản vừa được đặt lại, hãy đăng nhập lại")
        )
    );
}

/// Ghi và đọc ngày hoạt động, mẫu online trên một store; `users` là ba tài khoản đã có, `d` một ngày không test nào khác dùng,
/// `t0` một mốc ms không test nào khác dùng.
async fn flow(store: &dyn Store, users: [&str; 3], d: i64, t0: u64) {
    let [a, b, c] = users;
    for u in [a, b] {
        store.mark_signup(u, d).await.unwrap();
        store.mark_active(u, d).await.unwrap();
    }
    store.mark_signup(c, d + 1).await.unwrap();
    store.mark_signup(c, d + 1).await.unwrap(); // gọi lại không sao
    for (u, day) in [(a, d + 1), (b, d + 1), (a, d + 7), (b, d + 30), (c, d + 2)] {
        store.mark_active(u, day).await.unwrap();
        store.mark_active(u, day).await.unwrap();
    }
    assert_eq!(
        store.day_counts(d, d + 30).await.unwrap(),
        vec![
            DayCount {
                day: d,
                active: 2,
                signups: 2
            },
            DayCount {
                day: d + 1,
                active: 2,
                signups: 1
            },
            DayCount {
                day: d + 2,
                active: 1,
                signups: 0
            },
            DayCount {
                day: d + 7,
                active: 1,
                signups: 0
            },
            DayCount {
                day: d + 30,
                active: 1,
                signups: 0
            },
        ]
    );
    assert_eq!(
        store.cohorts(d, d + 1).await.unwrap(),
        vec![
            Cohort {
                day: d,
                size: 2,
                d1: 2,
                d7: 1,
                d30: 1
            },
            Cohort {
                day: d + 1,
                size: 1,
                d1: 1,
                d7: 0,
                d30: 0
            },
        ]
    );
    assert_eq!(store.cohorts(d + 2, d + 40).await.unwrap(), vec![]);

    store.sample_online(t0, 3).await.unwrap();
    store.sample_online(t0 + 300_000, 5).await.unwrap();
    store.sample_online(t0 + 300_000, 7).await.unwrap(); // cùng mốc thì ghi đè
    assert_eq!(
        store.online_samples(t0, t0 + 600_000).await.unwrap(),
        vec![(t0, 3), (t0 + 300_000, 7)]
    );
    // Mẫu mới cách hơn 90 ngày xoá mẫu cũ.
    let later = t0 + 300_000 + game_storage::ONLINE_KEEP_MS + 1;
    store.sample_online(later, 1).await.unwrap();
    assert_eq!(
        store.online_samples(t0, later).await.unwrap(),
        vec![(later, 1)]
    );
}

#[tokio::test]
async fn metrics_in_memory() {
    let store = MemoryStore::default();
    flow(&store, ["a", "b", "c"], 20_000, 1_000_000_000_000).await;
}

#[tokio::test]
async fn metrics_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        % 1_000_000;
    let sem = tokio::sync::Semaphore::new(1);
    let mut users = Vec::new();
    for i in 0..3 {
        let user = format!("sl{tag:06}{i}");
        game_server::accounts::register(pg.as_ref(), &sem, form(&user), fixed_day())
            .await
            .unwrap();
        users.push(user);
    }
    // Đặt lại mật khẩu (quản trị viên): mật khẩu cũ hết dùng.
    let (salt, hash, iters) = game_server::accounts::new_password(&sem, "matkhau9")
        .await
        .unwrap();
    assert!(pg.set_password(&users[0], salt, hash, iters).await.unwrap());
    assert!(!pg
        .set_password("khongco99", salt, hash, iters)
        .await
        .unwrap());
    let acc = pg.find_account(&users[0]).await.unwrap().unwrap();
    assert!(
        game_server::accounts::verify(&acc, "matkhau9")
            && !game_server::accounts::verify(&acc, "secret1")
    );
    // Ngày, mốc ms riêng của lần chạy (năm 2054+, năm 2001): không trùng số liệu thật hay lần chạy khác.
    let day = 30_000 + (tag % 50_000) as i64 * 40;
    let t0 = 1_000_000_000_000 + tag * 10_000_000;
    flow(pg.as_ref(), [&users[0], &users[1], &users[2]], day, t0).await;
}
