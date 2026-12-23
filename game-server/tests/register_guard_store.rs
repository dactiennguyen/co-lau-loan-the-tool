//! Luật chống lập nick và đếm nick mới trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`;
//! docs/rules/register-guard.md).

use std::sync::Arc;

use game_core::register_guard::{CaptchaWhen, GuardRules};
use game_storage::{GuardSettingsRow, MemoryStore, PgStore, Signup, Store, SIGNUP_KEEP_MS};

/// IP và dải riêng mỗi lần chạy: database dùng chung với test khác và lần chạy trước.
fn tag() -> String {
    let t = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    format!("{t:x}-{}", std::process::id())
}

async fn flow(store: Arc<dyn Store>, t: String) {
    let rules = GuardRules {
        captcha_web: true,
        captcha_when: CaptchaWhen::Suspicious,
        per_subnet_hour: 9,
        ..GuardRules::default()
    };
    store
        .guard_settings_set(GuardSettingsRow {
            rules: rules.clone(),
            updated_at: 5,
            updated_by: "admin".into(),
        })
        .await
        .unwrap();
    let row = store.guard_settings().await.unwrap().unwrap();
    assert_eq!((row.rules, row.updated_by.as_str()), (rules, "admin"));

    let now = 1_900_000_000_000u64;
    let subnet = format!("test-{t}");
    let ip_a = format!("{subnet}.1");
    let ip_b = format!("{subnet}.2");
    for (at, ip) in [
        (now - 2 * 3_600_000, ip_a.as_str()),
        (now - 10_000, ip_a.as_str()),
        (now - 5_000, ip_a.as_str()),
        (now - 1_000, ip_b.as_str()),
    ] {
        store
            .signup_add(Signup {
                at,
                ip,
                subnet: &subnet,
            })
            .await
            .unwrap();
    }
    let n = store
        .signup_counts(&ip_a, &subnet, now - 3_600_000)
        .await
        .unwrap();
    assert_eq!((n.ip, n.subnet), (2, 3));
    assert!(n.total >= 3);
    // Ghi một lần rất muộn: các lần cũ hơn 7 ngày bị dọn.
    let later = now + SIGNUP_KEEP_MS + 1;
    store
        .signup_add(Signup {
            at: later,
            ip: &ip_b,
            subnet: &subnet,
        })
        .await
        .unwrap();
    let n = store.signup_counts(&ip_a, &subnet, 0).await.unwrap();
    assert_eq!((n.ip, n.subnet), (0, 1));
}

#[tokio::test]
async fn memory_store_keeps_rules_and_counts_signups() {
    flow(Arc::new(MemoryStore::default()), tag()).await;
}

#[tokio::test]
async fn postgres_store_keeps_rules_and_counts_signups() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    flow(Arc::new(store), tag()).await;
}
