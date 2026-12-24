//! Cấu hình gửi email trong store (bộ nhớ và PostgreSQL nếu có `TEST_DATABASE_URL`): một dòng giữ công tắc chung, địa chỉ
//! gửi, và công tắc cùng key riêng của từng dịch vụ (Resend, Brevo); ghi lại thì thay cả dòng (docs/rules/recover.md).

use std::sync::Arc;

use game_core::recover::MailProvider;
use game_storage::{EmailSettingsRow, EmailStore, MemoryStore, PgStore, ProviderRow, Store};

async fn round_trip(store: Arc<dyn Store>) {
    let first = EmailSettingsRow {
        enabled: true,
        sender: "Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>".into(),
        resend: ProviderRow {
            enabled: true,
            api_key: "re_test_123456789".into(),
        },
        brevo: ProviderRow {
            enabled: false,
            api_key: "xkeysib-test-abcdef".into(),
        },
        updated_at: 1_766_000_000_000,
        updated_by: "admin".into(),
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
    let second = EmailSettingsRow {
        enabled: false,
        resend: ProviderRow::default(),
        brevo: ProviderRow {
            enabled: true,
            ..first.brevo.clone()
        },
        updated_at: first.updated_at + 1,
        updated_by: "admin2".into(),
        ..first
    };
    store.email_settings_set(second.clone()).await.unwrap();
    assert_eq!(store.email_settings().await.unwrap(), Some(second));
}

#[tokio::test]
async fn each_provider_keeps_its_switch_and_key_in_memory() {
    let store = MemoryStore::default();
    assert_eq!(store.email_settings().await.unwrap(), None);
    round_trip(Arc::new(store)).await;
}

#[tokio::test]
async fn each_provider_keeps_its_switch_and_key_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    round_trip(Arc::new(store)).await;
}
