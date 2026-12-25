//! Mã ghi nhớ máy trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`; docs/rules/remember.md): cấp khi băm mật
//! khẩu còn đúng và tài khoản không bị khoá, dùng thì gia hạn, hết hạn, tối đa N mã, thay mã của cùng máy, đổi mật khẩu
//! hay khoá là xoá hết.

use std::sync::Arc;

use game_core::model::Account;
use game_storage::{LoginTokenUse, MemoryStore, NewLoginToken, PgStore, Store};

const DAY: u64 = 24 * 3_600_000;
const NOW: u64 = 1_900_000_000_000;

/// Tên riêng mỗi lần chạy: database dùng chung với test khác và lần chạy trước.
fn tag() -> String {
    let t = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    format!("{:x}{:x}", t & 0xffff_ffff, std::process::id())
}

fn account(username: &str, hash: u8) -> Account {
    Account {
        username: username.into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: format!("{username}@gmail.com"),
        salt: [1; 16],
        hash: [hash; 32],
        iterations: 1,
        locked_until: None,
        lock_reason: None,
        clone: false,
        email_verified_at: None,
    }
}

/// Băm của mã số `n` trong lần chạy `run`: khác nhau giữa các lần chạy, vì `token_hash` là khoá chính của cả bảng.
fn token(run: u64, n: u8) -> [u8; 32] {
    let mut out = [n; 32];
    out[..8].copy_from_slice(&run.to_be_bytes());
    out
}

struct Device<'a> {
    user: &'a str,
    run: u64,
    token: u8,
    password: u8,
    device: &'a str,
    now: u64,
}

async fn add(store: &dyn Store, d: Device<'_>, keep: usize) -> bool {
    store
        .login_token_add(NewLoginToken {
            username: d.user,
            token: token(d.run, d.token),
            password: [d.password; 32],
            device_id: d.device,
            now: d.now,
            expires_at: d.now + 30 * DAY,
            keep,
        })
        .await
        .unwrap()
}

async fn used(store: &dyn Store, user: &str, (run, n): (u64, u8), now: u64) -> bool {
    store
        .login_token_use(LoginTokenUse {
            username: user,
            token: token(run, n),
            now,
            expires_at: now + 30 * DAY,
        })
        .await
        .unwrap()
}

async fn flow(store: Arc<dyn Store>, t: String) {
    let store = store.as_ref();
    let run = u64::from_str_radix(&t, 16).unwrap_or(u64::MAX);
    let used = |store, user, n: u8, now| used(store, user, (run, n), now);
    let (an, binh) = (format!("an{t}"), format!("binh{t}"));
    store.insert_account(account(&an, 7)).await.unwrap();
    store.insert_account(account(&binh, 8)).await.unwrap();
    let dev = |user, token, device, now| Device {
        user,
        run,
        token,
        password: 7,
        device,
        now,
    };

    // Không có tài khoản, hay băm mật khẩu khác băm đang lưu: không cấp.
    let ghost = format!("ma{t}");
    assert!(!add(store, dev(&ghost, 1, "", NOW), 5).await);
    let stale = Device {
        password: 9,
        ..dev(&an, 1, "", NOW)
    };
    assert!(!add(store, stale, 5).await);
    assert_eq!(store.login_token_count(&an, NOW).await.unwrap(), 0);

    // Cấp, dùng đúng tài khoản thì được; tài khoản khác hay mã lạ thì không.
    assert!(add(store, dev(&an, 1, "may-a", NOW), 5).await);
    assert!(used(store, &an, 1, NOW + 1).await);
    assert!(!used(store, &binh, 1, NOW + 1).await);
    assert!(!used(store, &an, 2, NOW + 1).await);

    // Hạn tính từ lần dùng gần nhất: dùng ở ngày 29 thì sống tới ngày 59; để quá hạn thì hết.
    assert!(used(store, &an, 1, NOW + 29 * DAY).await);
    assert!(used(store, &an, 1, NOW + 58 * DAY).await);
    assert!(!used(store, &an, 1, NOW + 58 * DAY + 30 * DAY).await);
    assert_eq!(
        store
            .login_token_count(&an, NOW + 58 * DAY + 30 * DAY)
            .await
            .unwrap(),
        0
    );

    // Cùng máy xin lại: mã cũ của máy đó bị thay (mã hết hạn ở trên cũng được dọn).
    let later = NOW + 100 * DAY;
    assert!(add(store, dev(&an, 10, "may-a", later), 5).await);
    assert!(add(store, dev(&an, 11, "may-a", later + 1), 5).await);
    assert!(!used(store, &an, 10, later + 2).await);
    assert!(used(store, &an, 11, later + 2).await);
    assert_eq!(store.login_token_count(&an, later + 2).await.unwrap(), 1);

    // Tối đa 3 mã: thêm mã thứ tư thì bỏ mã lâu không dùng nhất. 11 cũ nhất nhưng vừa dùng lại, nên 12 mới là mã bị bỏ.
    assert!(add(store, dev(&an, 12, "may-b", later + 3), 3).await);
    assert!(add(store, dev(&an, 13, "", later + 4), 3).await);
    assert!(used(store, &an, 11, later + 5).await);
    assert!(add(store, dev(&an, 14, "", later + 6), 3).await);
    assert_eq!(store.login_token_count(&an, later + 6).await.unwrap(), 3);
    assert!(
        !used(store, &an, 12, later + 7).await,
        "12 lâu không dùng nhất"
    );
    for token in [11, 13, 14] {
        assert!(used(store, &an, token, later + 7).await, "{token}");
    }

    // Bỏ ghi nhớ một máy: chỉ mã đó, và phải đúng tài khoản.
    let thirteen = token(run, 13);
    assert!(!store.login_token_remove(&binh, thirteen).await.unwrap());
    assert!(store.login_token_remove(&an, thirteen).await.unwrap());
    assert!(!store.login_token_remove(&an, thirteen).await.unwrap());
    assert!(!used(store, &an, 13, later + 8).await);
    assert!(used(store, &an, 14, later + 8).await);

    // Đổi mật khẩu: mọi mã của tài khoản mất, mã của người khác còn; băm cũ không xin được mã nữa.
    let other = Device {
        password: 8,
        ..dev(&binh, 20, "may-a", later)
    };
    assert!(add(store, other, 5).await);
    assert!(store.set_password(&an, [2; 16], [9; 32], 1).await.unwrap());
    assert_eq!(store.login_token_count(&an, later + 9).await.unwrap(), 0);
    assert!(!used(store, &an, 14, later + 9).await);
    assert!(used(store, &binh, 20, later + 9).await);
    assert!(!add(store, dev(&an, 30, "", later + 9), 5).await);
    let fresh = Device {
        password: 9,
        ..dev(&an, 30, "", later + 9)
    };
    assert!(add(store, fresh, 5).await);

    // Khoá tài khoản: cũng xoá hết; mở khoá không trả lại.
    assert!(store.lock(&an, u64::MAX, "test").await.unwrap());
    assert!(!used(store, &an, 30, later + 10).await);
    // Đang khoá thì không cấp mã mới (kết nối đăng nhập xong trước lệnh khoá, chưa vào game nên không bị đẩy ra): không
    // thì mã đó dùng được sau khi hết khoá.
    let mine = |token, now| Device {
        password: 9,
        ..dev(&an, token, "", now)
    };
    assert!(!add(store, mine(31, later + 10), 5).await);
    assert_eq!(store.login_token_count(&an, later + 10).await.unwrap(), 0);
    assert!(store.unlock(&an).await.unwrap());
    assert!(!used(store, &an, 30, later + 10).await);
    assert!(!used(store, &an, 31, later + 10).await);
    assert!(used(store, &binh, 20, later + 10).await);
    // Khoá có hạn: trong hạn không cấp, hết hạn thì cấp lại được. Tài khoản khác không bị ảnh hưởng.
    assert!(store.lock(&an, later + 20, "test").await.unwrap());
    assert!(!add(store, mine(32, later + 19), 5).await);
    let theirs = Device {
        password: 8,
        ..dev(&binh, 21, "may-b", later + 19)
    };
    assert!(add(store, theirs, 5).await);
    assert!(add(store, mine(33, later + 20), 5).await);
    assert!(!used(store, &an, 32, later + 21).await);
    assert!(used(store, &an, 33, later + 21).await);
}

#[tokio::test]
async fn memory_store_keeps_device_tokens() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_keeps_device_tokens() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    flow(Arc::new(store), tag()).await;
}
