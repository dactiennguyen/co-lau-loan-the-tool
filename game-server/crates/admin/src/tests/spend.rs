//! Mốc tiêu Ken qua router (`MemoryStore`): khoá cấu hình `spend_event` (mã đợt, đợt đã đóng do server đặt), thống kê đợt.

use super::*;

use game_core::spend::{self, SpendRules};

const DAY: u64 = 86_400_000;
const PATH: &str = "/api/v1/admin/config/spend_event";
const STATS: &str = "/api/v1/admin/spend/stats";

fn milestone(id: u32, need: u32) -> Value {
    json!({ "id": id, "need": need, "items": [{ "item": 41, "qty": 100, "locked": true }] })
}

/// Tiêu `n` Ken ở Cửa hàng lúc `at`, như server đếm trong `session::act`.
async fn spend_ken(shared: &Shared, id: i64, n: u64, at: u64) {
    let cat = shared.cat();
    let count = move |p: &mut game_core::model::Player| {
        spend::count(&cat, p, at, "shop", n, &|m: &dyn game_core::action::Msg| {
            m.key().to_string()
        })
    };
    shared
        .store
        .update_player(id, Box::new(count))
        .await
        .unwrap();
}

#[tokio::test]
async fn the_spend_event_keeps_server_fields_and_closes_into_the_list() {
    let mut cat = Catalog::builtin();
    cat.spend_event = SpendRules::default();
    let shared = shared_with(Arc::new(MemoryStore::default())).with_catalog(cat);
    let app = app_with(shared.clone(), None);
    let now = (shared.clock)();
    let start = now - 3_600_000;
    let put = |value: Value| {
        let app = app.clone();
        async move {
            let r = call(&app, Method::PUT, PATH, Some(json!({ "value": value }))).await;
            assert_eq!(r.status, StatusCode::OK, "{}", r.text);
            r
        }
    };
    let mut value = get(&app, PATH).await.json()["value"].clone();
    value["event_start"] = json!(start);
    value["event_end"] = json!(start + 7 * DAY);
    value["event_id"] = json!(999);
    value["closed"] = json!([{ "event_id": 5, "milestones": [] }]);
    value["smith"] = json!(false);
    value["milestones"] = json!([milestone(1, 40), milestone(2, 120)]);
    put(value.clone()).await;
    let r = shared.cat().spend_event.clone();
    assert_eq!((r.event_id, r.milestone_seq), (start, 2));
    assert!(r.closed.is_empty(), "đợt đã đóng gửi lên bị bỏ qua");
    assert!(!r.smith && r.shop);

    // Bỏ một mốc khi đang chạy: lưu được nhưng cảnh báo.
    value["milestones"] = json!([milestone(1, 40)]);
    let r = put(value.clone()).await;
    assert!(
        r.json()["warnings"].to_string().contains("120 Ken"),
        "{}",
        r.text
    );

    // Về mặc định: đợt đang chạy đóng lại, vẫn lưu thành một bản để server trả quà sau khi khởi động lại.
    let r = call(&app, Method::DELETE, PATH, None).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = shared.cat().spend_event.clone();
    assert_eq!(r.event_start, 0);
    assert_eq!(r.closed.len(), 1);
    assert_eq!(
        (r.closed[0].event_id, r.closed[0].milestones.len()),
        (start, 1)
    );
    let saved = shared.store.config_latest().await.unwrap();
    let row = saved.iter().find(|r| r.key == "spend_event").unwrap();
    assert!(row.value.as_deref().unwrap().contains("\"closed\""));

    // Số quá giới hạn bị từ chối.
    value["milestones"] = json!([milestone(1, 0)]);
    let r = call(&app, Method::PUT, PATH, Some(json!({ "value": value }))).await;
    assert_ne!(r.json()["applied"], true, "{}", r.text);
}

#[tokio::test]
async fn spend_stats_count_reached_and_claimed() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = Catalog::builtin();
    cat.spend_event = SpendRules::default();
    let shared = shared_with(store.clone()).with_catalog(cat);
    let app = app_with(shared.clone(), None);
    assert_eq!(
        get(&app, STATS).await.json(),
        json!({ "eventId": 0, "players": 0, "total": 0, "milestones": [], "top": [] })
    );

    let now = (shared.clock)();
    let mut cat = (*shared.cat()).clone();
    cat.spend_event = SpendRules {
        event_start: now - DAY,
        event_end: now + DAY,
        milestones: serde_json::from_value(json!([milestone(2, 120), milestone(1, 40)])).unwrap(),
        ..SpendRules::default()
    };
    let shared = shared.with_catalog(cat);
    let app = app_with(shared.clone(), None);
    let a = new_player(&*store, &shared.cat(), "taikhoan_a", "KiemKhach").await;
    let b = new_player(&*store, &shared.cat(), "taikhoan_b", "KimCang").await;
    spend_ken(&shared, a, 130, now).await;
    spend_ken(&shared, b, 50, now).await;
    let cat = shared.cat();
    store
        .update_player(
            b,
            Box::new(move |p| {
                let mut out = game_core::action::Outcome::default();
                spend::claim(&cat, p, spend::ALL, now, &mut out).unwrap();
            }),
        )
        .await
        .unwrap();
    let d = get(&app, STATS).await.json();
    assert_eq!(
        d,
        json!({
            "eventId": now - DAY, "players": 2, "total": 180,
            "milestones": [
                { "id": 1, "need": 40, "reached": 2, "claimed": 1 },
                { "id": 2, "need": 120, "reached": 1, "claimed": 0 }
            ],
            "top": [
                { "characterId": a, "name": "KiemKhach", "total": 130, "claimed": 0 },
                { "characterId": b, "name": "KimCang", "total": 50, "claimed": 1 }
            ]
        })
    );
}

/// Đóng nhiều đợt liền nhau trước khi server kịp trả quà: đợt còn người chờ quà không bị bỏ, trả xong mới bỏ.
#[tokio::test]
async fn a_closed_event_stays_until_its_gifts_are_paid() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = Catalog::builtin();
    let now = game_core::common::time::now_ms();
    let first = now - DAY;
    cat.spend_event = SpendRules {
        event_start: first,
        event_end: now + DAY,
        milestones: serde_json::from_value(json!([milestone(1, 40)])).unwrap(),
        ..SpendRules::default()
    };
    let shared = shared_with(store.clone()).with_catalog(cat);
    let app = app_with(shared.clone(), None);
    let id = new_player(&*store, &shared.cat(), "taikhoan_a", "KiemKhach").await;
    spend_ken(&shared, id, 50, now).await;
    let value = get(&app, PATH).await.json()["value"].clone();
    let events = || {
        let closed = shared.cat().spend_event.closed.clone();
        closed.iter().map(|c| c.event_id).collect::<Vec<u64>>()
    };
    let mut off = value.clone();
    (off["event_start"], off["event_end"]) = (json!(0), json!(0));
    let put = |v: &Value| {
        let (app, v) = (app.clone(), json!({ "value": v }));
        async move {
            let r = call(&app, Method::PUT, PATH, Some(v)).await;
            assert_eq!(r.status, StatusCode::OK, "{}", r.text);
        }
    };
    for _ in 0..8 {
        put(&off).await;
        put(&value).await;
    }
    // 5 đợt gần nhất và đợt đầu còn người chờ quà; các đợt giữa không ai chờ thì bỏ.
    assert_eq!(events().len(), 6, "{:?}", events());
    assert_eq!(events()[0], first);

    assert_eq!(game_server::settle_spend(&shared, now).await, 1);
    assert_eq!(store.mails(id, 10).await.unwrap().len(), 1);
    put(&off).await;
    assert_eq!(events().len(), 5, "{:?}", events());
    assert!(!events().contains(&first));
}
