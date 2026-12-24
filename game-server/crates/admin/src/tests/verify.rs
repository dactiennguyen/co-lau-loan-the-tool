//! Trang Xác minh Gmail và dấu đã xác minh của tài khoản (docs/rules/admin.md#xác-minh-gmail).

use super::roles::as_role;
use super::*;

const PAGE: &str = "/api/v1/admin/email-verify";

#[tokio::test]
async fn the_page_needs_the_mail_settings_and_checks_numbers() {
    let app = app();
    let r = get(&app, PAGE).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let mut rules = r.json()["rules"].clone();
    assert_eq!(rules["enabled"], false);
    assert_eq!(r.json()["bounds"]["wrongMax"], json!([3, 10]));
    rules["enabled"] = json!(true);
    let r = put(&app, PAGE, rules.clone()).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(r.text.contains("Gửi email"), "{}", r.text);

    let mail = json!({
        "enabled": true,
        "sender": "no-reply@thapnhisuquan.com",
        "providers": [{ "provider": "resend", "enabled": true, "apiKey": "re_test_123456789" }],
    });
    let r = put(&app, "/api/v1/admin/email-settings", mail).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = put(&app, PAGE, rules.clone()).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["active"], true);
    rules["sendsPerHour"] = json!(0);
    let r = put(&app, PAGE, rules).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(get(&app, PAGE).await.json()["rules"]["sendsPerHour"], 5);
}

#[tokio::test]
async fn admins_see_the_gmail_and_mark_an_account() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::sample();
    let id = new_player(store.as_ref(), &cat, "tester01", "LyCongUan").await;
    let app = app_with(Shared::with_today(store, day).with_catalog(cat), None);
    let url = "/api/v1/admin/accounts/Tester01/email-verify";
    let r = get(&app, url).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["email"], "nguyenvanan@gmail.com");
    assert_eq!(r.json()["emailVerifiedAt"], Value::Null);
    assert_eq!(r.json()["characterId"], id);

    let r = post(&app, url, json!({ "verified": true })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!(r.json()["emailVerifiedAt"].is_u64(), "{}", r.text);
    let player = format!("/api/v1/admin/players/{id}");
    let p = get(&app, &player).await.json();
    assert!(p["account"]["emailVerifiedAt"].is_u64());
    assert_eq!(p["account"]["email"], "ng*********@gmail.com");
    assert_eq!(get(&app, PAGE).await.json()["verified"], 1);
    let r = post(&app, url, json!({ "verified": false })).await;
    assert_eq!(r.json()["emailVerifiedAt"], Value::Null);
    let r = get(&app, "/api/v1/admin/accounts/khong_co/email-verify").await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    // Đổi Gmail: phải là Gmail hợp lệ, dấu xác minh bỏ.
    post(&app, url, json!({ "verified": true })).await;
    let change = "/api/v1/admin/accounts/tester01/email";
    let r = post(&app, change, json!({ "email": "a+1@gmail.com" })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    let r = post(&app, change, json!({ "email": "gmailmoi01@gmail.com" })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["email"], "gmailmoi01@gmail.com");
    assert_eq!(r.json()["emailVerifiedAt"], Value::Null);
    let logs = get(&app, "/api/v1/admin/logs?action=account.email&limit=50").await;
    assert!(!logs.text.contains("gmailmoi01"), "{}", logs.text);

    // Lịch sử thao tác không giữ Gmail đầy đủ.
    let logs = get(
        &app,
        "/api/v1/admin/logs?action=account.email_verify&limit=50",
    )
    .await;
    assert_eq!(logs.json()["total"], 3, "{}", logs.text);
    assert!(!logs.text.contains("nguyenvanan"), "{}", logs.text);

    // Chỉ có quyền xem: không thấy email đầy đủ, không đổi được, không mở được trang luật.
    let (viewer, _) = as_role(&app, "xem", "admin", None).await;
    for (method, path, body) in [
        (Method::GET, url, None),
        (Method::POST, url, Some(json!({ "verified": true }))),
        (
            Method::POST,
            change,
            Some(json!({ "email": "gmailmoi02@gmail.com" })),
        ),
        (Method::GET, PAGE, None),
    ] {
        let r = with_token(&app, method, path, &viewer, body).await;
        assert_eq!(r.status, StatusCode::FORBIDDEN, "{path} {}", r.text);
    }
}
