//! Sự kiện Noel qua router (`MemoryStore`): khoá cấu hình `snow_event` (mọi thứ của sự kiện sửa được, mã đợt và đợt đã đóng do
//! server đặt), thống kê đợt.

use super::*;

const DAY: u64 = 86_400_000;
const PATH: &str = "/api/v1/admin/config/snow_event";
const STATS: &str = "/api/v1/admin/snow/stats";

#[tokio::test]
async fn everything_of_the_event_is_saved_from_one_screen() {
    let shared = shared_with(Arc::new(MemoryStore::default())).with_catalog(Catalog::measured());
    let app = app_with(shared.clone(), None);
    let now = (shared.clock)();
    let start = now - 3_600_000;
    let put = |value: Value| {
        let app = app.clone();
        async move { call(&app, Method::PUT, PATH, Some(json!({ "value": value }))).await }
    };
    let mut value = get(&app, PATH).await.json()["value"].clone();
    value["name"] = json!("Giáng Sinh 2026");
    value["enabled"] = json!(true);
    value["event_start"] = json!(start);
    value["event_end"] = json!(start + 14 * DAY);
    value["event_id"] = json!(999);
    value["closed"] = json!([{ "event_id": 5, "box_milestones": [], "build_milestones": [] }]);
    value["npc"]["name"] = json!("Ông Già Noel");
    value["npc"]["x"] = json!(700);
    value["npc"]["text"] = json!("Chào bạn");
    value["labels"]["craft"] = json!("Gói quà");
    value["map_drops"]["percent"] = json!(35);
    value["map_drops"]["items"][0] =
        json!({ "item": 819, "weight": 40, "min": 1, "max": 3, "unlocked": 0.25 });
    value["token"]["price"] = json!(3);
    value["recipes"][0]["materials"][0]["qty"] = json!(2);
    value["recipes"][0]["gifts"] = json!([{ "weight": 1, "item": 40, "min": 5, "max": 9, }]);
    value["build_milestones"][0]["items"] = json!([{ "item": 744, "qty": 1, "locked": false }]);
    let r = put(value.clone()).await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    let e = shared.cat().snow_event.clone();
    assert_eq!((e.event_id, e.box_seq, e.build_seq), (start, 10, 4));
    assert!(e.closed.is_empty(), "đợt đã đóng gửi lên bị bỏ qua");
    assert_eq!(
        (e.name.as_str(), e.npc.name.as_str()),
        ("Giáng Sinh 2026", "Ông Già Noel")
    );
    assert_eq!((e.npc.x, e.labels.craft.as_str()), (700, "Gói quà"));
    assert_eq!((e.map_drops.percent, e.token.price), (35.0, 3));
    let drop = e.map_drops.items[0];
    assert_eq!((drop.min, drop.max, drop.unlocked), (1, 3, 0.25));
    assert_eq!(e.recipes[0].materials[0].qty, 2);
    let cat = shared.cat();
    let opening = game_core::open::def(&cat, 823).unwrap();
    assert_eq!(opening.gifts.len(), 1, "quà trong hộp theo bản vừa lưu");
    assert!(!e.build_milestones[0].items[0].locked);

    // Số sai bị từ chối kèm câu tiếng Việt.
    let mut bad = value.clone();
    bad["recipes"][0]["materials"] = json!([]);
    let r = put(bad).await;
    assert_ne!(r.json()["applied"], true, "{}", r.text);
    assert!(r.text.contains("nguyên liệu"), "{}", r.text);

    // Về mặc định: đợt đang mở đóng lại, còn lưu để trả quà.
    let r = call(&app, Method::DELETE, PATH, None).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let e = shared.cat().snow_event.clone();
    assert_eq!((e.event_start, e.closed.len()), (0, 1));
    assert_eq!(e.closed[0].name, "Giáng Sinh 2026");
}

#[tokio::test]
async fn stats_count_both_milestone_tables() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = Catalog::measured();
    let shared = shared_with(store.clone()).with_catalog(cat.clone());
    let app = app_with(shared.clone(), None);
    let r = get(&app, STATS).await.json();
    assert_eq!((&r["eventId"], &r["players"]), (&json!(0), &json!(0)));

    let now = (shared.clock)();
    let start = now - DAY;
    (cat.snow_event.event_start, cat.snow_event.event_end) = (start, now + DAY);
    let shared = shared.with_catalog(cat);
    let app = app_with(shared.clone(), None);
    let id = new_player(&*store, &shared.cat(), "taikhoan_a", "KiemKhach").await;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.welfare.snow.event = start;
                p.welfare.snow.boxes = 120;
                p.welfare.snow.opened = vec![(823, 100), (824, 20)];
                p.welfare.snow.built = 7;
                p.welfare.snow.box_claimed = vec![1];
            }),
        )
        .await
        .unwrap();
    let r = get(&app, STATS).await.json();
    assert_eq!((&r["boxes"], &r["built"]), (&json!(120), &json!(7)));
    assert_eq!(
        r["boxMilestones"][0],
        json!({ "id": 1, "need": 50, "item": 823, "reached": 1, "claimed": 1 })
    );
    assert_eq!(
        r["boxMilestones"][1],
        json!({ "id": 2, "need": 100, "item": 823, "reached": 1, "claimed": 0 })
    );
    assert_eq!(
        r["boxMilestones"][5],
        json!({ "id": 6, "need": 50, "item": 824, "reached": 0, "claimed": 0 }),
        "20 Hộp Quà Tuyết Xanh chưa tới mốc 50 của nó"
    );
    assert_eq!(
        r["buildMilestones"][0],
        json!({ "id": 1, "need": 5, "item": 0, "reached": 1, "claimed": 0 })
    );
    assert_eq!(r["top"][0]["name"], "KiemKhach");
}
