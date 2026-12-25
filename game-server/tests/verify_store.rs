//! Dấu đã xác minh Gmail và luật xác minh trong store (bộ nhớ, và PostgreSQL nếu có `TEST_DATABASE_URL`): giới hạn số tài
//! khoản mỗi hòm đúng cả khi hai tài khoản ghi cùng lúc (docs/rules/verify.md).

use std::sync::Arc;

use game_core::model::Account;
use game_core::verify::{gmail_key, VerifyRules};
use game_storage::{
    MemoryStore, PgStore, Store, StoreError, VerifiedGmail, VerifySaved, VerifySettingsRow,
};

fn account(username: &str, email: &str) -> Account {
    Account {
        username: username.into(),
        full_name: "Xác Minh".into(),
        birth_date: "2000-01-01".into(),
        email: email.into(),
        salt: [1; 16],
        hash: [2; 32],
        iterations: 1,
        locked_until: None,
        lock_reason: None,
        clone: false,
        email_verified_at: None,
    }
}

async fn flow(store: Arc<dyn Store>, tag: u64) {
    let (a, b) = (format!("xm_{tag}_a"), format!("xm_{tag}_b"));
    let email = format!("xm.{tag}@gmail.com");
    let key = gmail_key(&email);
    for user in [&a, &b] {
        store.insert_account(account(user, &email)).await.unwrap();
    }
    let before = store.verify_counts(1).await.unwrap();
    assert_eq!(
        store.registered_with(&key, "").await.unwrap(),
        2,
        "tính cả chưa xác minh"
    );
    let gmail = |at| VerifiedGmail {
        email: &email,
        key: Some(&key),
        per_key: 1,
        at,
    };
    // Hai tài khoản, một hòm, cùng lúc: đúng một tài khoản được.
    let (ra, rb) = tokio::join!(
        store.set_verified(&a, gmail(5)),
        store.set_verified(&b, gmail(5))
    );
    let got = [ra.unwrap(), rb.unwrap()];
    assert_eq!(got.iter().filter(|r| **r == VerifySaved::Done).count(), 1);
    assert_eq!(
        got.iter().filter(|r| **r == VerifySaved::KeyFull).count(),
        1
    );
    let (winner, loser) = if got[0] == VerifySaved::Done {
        (&a, &b)
    } else {
        (&b, &a)
    };
    let w = store.find_account(winner).await.unwrap().unwrap();
    assert_eq!(
        (w.email.as_str(), w.email_verified_at),
        (email.as_str(), Some(5))
    );
    let l = store.find_account(loser).await.unwrap().unwrap();
    assert_eq!(
        (l.email.as_str(), l.email_verified_at),
        (email.as_str(), None)
    );
    assert_eq!(store.verified_with(&key, loser).await.unwrap(), 1);
    assert_eq!(store.verified_with(&key, winner).await.unwrap(), 0);
    let after = store.verify_counts(1).await.unwrap();
    assert!(after.verified > before.verified && after.stuck >= 1 && after.total >= 2);

    // Ghi lại chính mình không tính là hòm đã dùng; không giới hạn thì tài khoản kia cũng được.
    assert_eq!(
        store.set_verified(winner, gmail(6)).await.unwrap(),
        VerifySaved::Done
    );
    let free = VerifiedGmail {
        per_key: 0,
        ..gmail(7)
    };
    assert_eq!(
        store.set_verified(loser, free).await.unwrap(),
        VerifySaved::Done
    );
    assert_eq!(
        store.set_verified("khong_co_ai", free).await.unwrap(),
        VerifySaved::NoAccount
    );
    assert!(store.clear_verified(loser).await.unwrap());
    assert!(!store.clear_verified("khong_co_ai").await.unwrap());
    assert_eq!(store.verified_with(&key, winner).await.unwrap(), 0);

    // Quản trị viên đổi email: bỏ dấu; người đang nhập mã của email cũ không ghi đè được.
    let other = format!("xm.moi.{tag}+phu@gmail.com");
    assert!(store.set_email(winner, &other).await.unwrap());
    assert!(!store.set_email("khong_co_ai", &other).await.unwrap());
    let w = store.find_account(winner).await.unwrap().unwrap();
    assert_eq!(
        (w.email.as_str(), w.email_verified_at),
        (other.as_str(), None)
    );
    assert_eq!(
        store.set_verified(winner, gmail(8)).await.unwrap(),
        VerifySaved::NoAccount
    );
    // Khoá tính trong database giống core::verify::gmail_key (dấu chấm, phần sau dấu cộng).
    assert_eq!(
        store.registered_with(&gmail_key(&other), "").await.unwrap(),
        1
    );
    assert_eq!(store.registered_with(&key, "").await.unwrap(), 1);

    // Đăng ký: hai người cùng hòm cùng lúc thì đúng một người được; tên trùng vẫn báo trùng tên.
    let mail = format!("dk{tag}@gmail.com");
    let k = gmail_key(&mail);
    let (x, y) = (format!("xm_{tag}_x"), format!("xm_{tag}_y"));
    let (rx, ry) = tokio::join!(
        store.register_account(account(&x, &mail), &k, 1),
        store.register_account(account(&y, &mail), &k, 1)
    );
    assert_ne!(rx.unwrap(), ry.unwrap());
    assert!(matches!(
        store
            .register_account(account(winner, "khac01@gmail.com"), "khac01@gmail.com", 9)
            .await,
        Err(StoreError::UsernameTaken)
    ));

    // Số điện thoại ở cột email: không có hòm, không tự xác minh được.
    let stuck = store.verify_counts(0).await.unwrap().stuck;
    let phone = format!("xm_{tag}_c");
    store
        .insert_account(account(&phone, "0385123456"))
        .await
        .unwrap();
    assert!(store.verify_counts(0).await.unwrap().stuck > stuck);
}

async fn settings(store: &dyn Store) {
    let row = VerifySettingsRow {
        rules: VerifyRules {
            enabled: true,
            wrong_max: 7,
            ..VerifyRules::default()
        },
        updated_at: 12,
        updated_by: "admin".into(),
    };
    store.verify_settings_set(row.clone()).await.unwrap();
    assert_eq!(store.verify_settings().await.unwrap(), Some(row.clone()));
    let off = VerifySettingsRow {
        rules: VerifyRules::default(),
        ..row
    };
    store.verify_settings_set(off.clone()).await.unwrap();
    assert_eq!(store.verify_settings().await.unwrap(), Some(off));
}

#[tokio::test]
async fn memory() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    assert_eq!(store.verify_settings().await.unwrap(), None);
    flow(store.clone(), 1).await;
    settings(store.as_ref()).await;
}

#[tokio::test]
async fn postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: không có TEST_DATABASE_URL");
        return;
    };
    let store: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    flow(store.clone(), game_core::common::time::now_ms()).await;
    settings(store.as_ref()).await;
}
