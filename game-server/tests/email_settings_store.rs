//! Cấu hình gửi email trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`): công tắc chung, địa chỉ gửi, và
//! công tắc, key, ưu tiên, giới hạn riêng của từng dịch vụ (Resend, Brevo, Mailtrap); ghi lại thì thay hết; số thư đã gửi
//! theo ngày (docs/rules/recover.md).

use std::sync::Arc;

use game_core::recover::MailProvider;
use game_storage::{EmailSettingsRow, EmailStore, MemoryStore, PgStore, ProviderRow, Store};

async fn round_trip(store: Arc<dyn Store>) {
    let mut first = EmailSettingsRow {
        enabled: true,
        sender: "Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>".into(),
        updated_at: 1_766_000_000_000,
        updated_by: "admin".into(),
        ..EmailSettingsRow::default()
    };
    *first.provider_mut(MailProvider::Resend) = ProviderRow {
        enabled: true,
        api_key: "re_test_123456789".into(),
        ..ProviderRow::default()
    };
    *first.provider_mut(MailProvider::Brevo) = ProviderRow {
        enabled: false,
        api_key: "xkeysib-test-abcdef".into(),
        priority: 2,
        day_limit: 300,
        month_limit: 0,
    };
    *first.provider_mut(MailProvider::Mailtrap) = ProviderRow {
        enabled: false,
        api_key: "mt_test_0123456789abcdef".into(),
        priority: 9,
        day_limit: 150,
        month_limit: 4_000,
    };
    store.email_settings_set(first.clone()).await.unwrap();
    let got = store.email_settings().await.unwrap().expect("có dòng");
    assert_eq!(got, first);
    assert_eq!(
        got.provider(MailProvider::Brevo).api_key,
        "xkeysib-test-abcdef"
    );

    // Ghi lại: tắt Resend và xoá key của nó, bật Brevo, tắt công tắc chung. Vẫn một dòng. (Để lại dòng đang tắt: test
    // khác dùng chung database sẽ không gửi thư bằng key giả này.)
    let mut second = EmailSettingsRow {
        enabled: false,
        updated_at: first.updated_at + 1,
        updated_by: "admin2".into(),
        ..first.clone()
    };
    *second.provider_mut(MailProvider::Resend) = ProviderRow::default();
    second.provider_mut(MailProvider::Brevo).enabled = true;
    store.email_settings_set(second.clone()).await.unwrap();
    assert_eq!(store.email_settings().await.unwrap(), Some(second));
}

/// Số thư đã gửi cộng dồn theo (dịch vụ, ngày); đọc từ một ngày trở đi. Ngày xa trong tương lai để không lẫn với test
/// khác dùng chung database.
async fn sends(store: Arc<dyn Store>) {
    let day = 40_000; // 2079-07-07
    let before = store.email_sends_since(day).await.unwrap();
    for _ in 0..3 {
        store
            .email_sent(MailProvider::Mailtrap, day + 1)
            .await
            .unwrap();
    }
    store
        .email_sent(MailProvider::Resend, day + 2)
        .await
        .unwrap();
    store
        .email_sent(MailProvider::Resend, day - 1)
        .await
        .unwrap();
    let mut got = store.email_sends_since(day).await.unwrap();
    got.retain(|r| !before.contains(r));
    got.sort_by_key(|(p, d, _)| (*d, p.index()));
    let mailtrap = got
        .iter()
        .find(|(p, d, _)| *p == MailProvider::Mailtrap && *d == day + 1)
        .unwrap();
    assert!(mailtrap.2 >= 3);
    assert!(got
        .iter()
        .any(|(p, d, _)| *p == MailProvider::Resend && *d == day + 2));
    assert!(got.iter().all(|(_, d, _)| *d >= day));
}

#[tokio::test]
async fn each_provider_keeps_its_switch_and_key_in_memory() {
    let store = MemoryStore::default();
    assert_eq!(store.email_settings().await.unwrap(), None);
    let store: Arc<dyn Store> = Arc::new(store);
    round_trip(store.clone()).await;
    sends(store).await;
}

#[tokio::test]
async fn each_provider_keeps_its_switch_and_key_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store: Arc<dyn Store> = Arc::new(PgStore::connect_with(&url, 2).await.unwrap());
    round_trip(store.clone()).await;
    sends(store).await;
}
