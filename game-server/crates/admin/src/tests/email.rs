//! Trang Gửi email: hai dịch vụ Resend và Brevo, mỗi dịch vụ một công tắc và một key (docs/rules/admin.md#gửi-email).

use std::sync::atomic::{AtomicBool, Ordering as AtomicOrdering};
use std::sync::Mutex;

use game_core::recover::MailProvider;
use game_server::email::{MailSender, OutMail};
use game_storage::BoxFuture;

use super::*;

const PAGE: &str = "/api/v1/admin/email-settings";
const TEST: &str = "/api/v1/admin/email-settings/test";
const RESEND_KEY: &str = "re_test_123456789";
const BREVO_KEY: &str = "xkeysib-test-abcdef";

/// Ghi key đã dùng thay vì gửi; `fail` thì từ chối như dịch vụ thật.
#[derive(Default)]
struct Fake {
    keys: Mutex<Vec<String>>,
    fail: AtomicBool,
}

impl MailSender for Fake {
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        _from: &'a str,
        _mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        Box::pin(async move {
            if self.fail.load(AtomicOrdering::Relaxed) {
                return Err("401 key sai".into());
            }
            self.keys.lock().unwrap().push(api_key.to_string());
            Ok(())
        })
    }
}

fn provider(code: &str, enabled: bool, key: Option<&str>) -> Value {
    let mut v = json!({ "provider": code, "enabled": enabled });
    if let Some(k) = key {
        v["apiKey"] = json!(k);
    }
    v
}

fn settings(enabled: bool, providers: Vec<Value>) -> Value {
    json!({ "enabled": enabled, "sender": "Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>", "providers": providers })
}

#[tokio::test]
async fn each_provider_has_its_own_switch_and_key() {
    let app = app();
    let r = get(&app, PAGE).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v = r.json();
    assert_eq!(
        (v["enabled"].clone(), v["active"].clone()),
        (json!(false), json!(false))
    );
    assert_eq!(v["pauseMinutes"], 10);
    let codes: Vec<&str> = v["providers"]
        .as_array()
        .unwrap()
        .iter()
        .map(|p| p["provider"].as_str().unwrap())
        .collect();
    assert_eq!(codes, ["resend", "brevo", "mailtrap"]);
    assert_eq!(v["providers"][1]["name"], "Brevo");
    assert_eq!(v["providers"][2]["name"], "Mailtrap");
    assert_eq!(
        (v["priorityMax"].clone(), v["sendLimitMax"].clone()),
        (json!(9), json!(1_000_000))
    );
    let m = &v["providers"][2];
    assert_eq!(
        (
            m["priority"].clone(),
            m["dayLimit"].clone(),
            m["monthLimit"].clone(),
            m["state"].clone()
        ),
        (json!(1), json!(0), json!(0), json!("off"))
    );
    assert_eq!(
        (m["sentToday"].clone(), m["sentMonth"].clone()),
        (json!(0), json!(0))
    );
    assert!(v["providers"]
        .as_array()
        .unwrap()
        .iter()
        .all(|p| p["enabled"] == false && p["hasKey"] == false));

    // Bật Brevo khi chưa có key của Brevo; bật gửi thư khi chưa bật dịch vụ nào.
    let r = put(
        &app,
        PAGE,
        settings(false, vec![provider("brevo", true, None)]),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("Chưa nhập key Brevo"), "{}", r.text);
    let r = put(&app, PAGE, settings(true, vec![])).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.text.contains("Chưa bật dịch vụ gửi thư nào"),
        "{}",
        r.text
    );
    let r = put(
        &app,
        PAGE,
        settings(false, vec![provider("sendgrid", true, Some(RESEND_KEY))]),
    )
    .await;
    assert!(r.status.is_client_error(), "{}", r.text);

    // Bật cả hai: mỗi dịch vụ giữ key riêng, trang chỉ thấy vài ký tự cuối.
    let both = vec![
        provider("resend", true, Some(RESEND_KEY)),
        provider("brevo", true, Some(BREVO_KEY)),
    ];
    let r = put(&app, PAGE, settings(true, both)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!(
        !r.text.contains(RESEND_KEY) && !r.text.contains(BREVO_KEY),
        "{}",
        r.text
    );
    let v = r.json();
    assert_eq!(
        (v["enabled"].clone(), v["active"].clone()),
        (json!(true), json!(true))
    );
    assert_eq!(v["providers"][0]["keyHint"], "6789");
    assert_eq!(v["providers"][1]["keyHint"], "cdef");

    // Tắt Resend, không gửi key: key Resend vẫn còn; Brevo không có trong danh sách thì giữ nguyên.
    let r = put(
        &app,
        PAGE,
        settings(true, vec![provider("resend", false, None)]),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let v = r.json();
    assert_eq!(
        (
            v["providers"][0]["enabled"].clone(),
            v["providers"][0]["hasKey"].clone()
        ),
        (json!(false), json!(true))
    );
    assert_eq!(
        (v["providers"][1]["enabled"].clone(), v["active"].clone()),
        (json!(true), json!(true))
    );
    // Xoá key của dịch vụ cuối cùng đang bật thì phải tắt nó, và khi đó công tắc chung cũng phải tắt.
    let r = put(
        &app,
        PAGE,
        settings(true, vec![provider("brevo", false, Some(""))]),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    let r = put(
        &app,
        PAGE,
        settings(false, vec![provider("brevo", false, Some(""))]),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["providers"][1]["hasKey"], false);
    assert_eq!(r.json()["active"], false);

    // Lịch sử thao tác không giữ key, chỉ vài ký tự cuối.
    let logs = get(&app, "/api/v1/admin/logs?action=email.settings").await;
    assert_eq!(logs.status, StatusCode::OK, "{}", logs.text);
    assert!(logs.text.contains("cdef"), "{}", logs.text);
    assert!(
        !logs.text.contains(RESEND_KEY) && !logs.text.contains(BREVO_KEY),
        "{}",
        logs.text
    );
}

#[tokio::test]
async fn the_test_mail_goes_through_the_chosen_provider() {
    let shared = shared_with(Arc::new(MemoryStore::default()));
    let (resend, brevo) = (Arc::new(Fake::default()), Arc::new(Fake::default()));
    shared
        .email
        .set_provider_sender(MailProvider::Resend, resend.clone());
    shared
        .email
        .set_provider_sender(MailProvider::Brevo, brevo.clone());
    let app = app_with(shared, None);

    let r = post(&app, TEST, json!({ "to": "admin@gmail.com" })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        r.text.contains("Chưa bật dịch vụ gửi thư nào"),
        "{}",
        r.text
    );
    let r = post(
        &app,
        TEST,
        json!({ "to": "admin@gmail.com", "provider": "brevo" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("Chưa nhập key Brevo"), "{}", r.text);

    // Lưu key cả hai, chỉ bật Resend, công tắc chung tắt: vẫn gửi thử được, kể cả qua Brevo đang tắt.
    let saved = vec![
        provider("resend", true, Some(RESEND_KEY)),
        provider("brevo", false, Some(BREVO_KEY)),
    ];
    let r = put(&app, PAGE, settings(false, saved)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = post(&app, TEST, json!({ "to": "admin@gmail.com" })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["provider"], "resend");
    let r = post(
        &app,
        TEST,
        json!({ "to": "admin@gmail.com", "provider": "brevo" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["provider"], "brevo");
    assert_eq!(*resend.keys.lock().unwrap(), [RESEND_KEY]);
    assert_eq!(*brevo.keys.lock().unwrap(), [BREVO_KEY]);

    // Brevo từ chối: quản trị viên thấy lời Brevo trả, và trang ghi Brevo đang bị xếp sau.
    brevo.fail.store(true, AtomicOrdering::Relaxed);
    let r = post(
        &app,
        TEST,
        json!({ "to": "admin@gmail.com", "provider": "brevo" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("401 key sai"), "{}", r.text);
    let v = get(&app, PAGE).await.json();
    assert!(v["providers"][1]["pausedSecs"].as_u64().unwrap() > 0);
    assert_eq!(v["providers"][1]["lastError"], "401 key sai");
    assert_eq!(v["providers"][0]["pausedSecs"], 0);
}

#[tokio::test]
async fn priority_and_limits_are_saved_per_provider() {
    let app = app();
    let mut mailtrap = provider("mailtrap", true, Some("mt_test_0123456789abcdef"));
    mailtrap["priority"] = json!(2);
    mailtrap["dayLimit"] = json!(150);
    mailtrap["monthLimit"] = json!(4000);
    let r = put(&app, PAGE, settings(true, vec![mailtrap])).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let m = r.json()["providers"][2].clone();
    assert_eq!(
        (
            m["priority"].clone(),
            m["dayLimit"].clone(),
            m["monthLimit"].clone(),
            m["state"].clone()
        ),
        (json!(2), json!(150), json!(4000), json!("ready"))
    );
    // Ưu tiên ngoài 1..9: lỗi, không lưu.
    let mut bad = provider("mailtrap", true, None);
    bad["priority"] = json!(10);
    let r = put(&app, PAGE, settings(true, vec![bad])).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("Độ ưu tiên từ 1 đến 9"), "{}", r.text);
    // Không gửi ưu tiên, giới hạn: giữ như cũ.
    let r = put(
        &app,
        PAGE,
        settings(true, vec![provider("mailtrap", true, None)]),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["providers"][2]["dayLimit"], 150);
}
