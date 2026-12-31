//! Thập Nhị Ải qua router (`MemoryStore`): khoá cấu hình `trials`, thống kê lượt leo, cho leo lại trong ngày.

use super::*;

const PATH: &str = "/api/v1/admin/config/trials";
const STATS: &str = "/api/v1/admin/trials/stats";

#[tokio::test]
async fn the_mode_is_opened_and_tuned_from_one_screen() {
    let shared = shared_with(Arc::new(MemoryStore::default())).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let put = |value: Value| {
        let app = app.clone();
        async move { call(&app, Method::PUT, PATH, Some(json!({ "value": value }))).await }
    };
    let mut value = get(&app, PATH).await.json()["value"].clone();
    value["enabled"] = json!(true);
    value["min_level"] = json!(40);
    value["gates"][0]["level"] = json!(40);
    value["gates"][0]["hp"] = json!(9_999);
    value["gates"][0]["blow"]["percent"] = json!(40);
    value["cards"]["chain"] = json!(35);
    value["gifts"][0]["from"] = json!(40);
    value["gifts"][0]["rows"][0]["picks"] =
        json!([{ "item": 414, "min": 7, "max": 7, "weight": 1, "locked": false }]);
    value["gates"][0]["continue_kim"] = json!(55);
    value["gates"][0]["continues"] = json!(5);
    let r = put(value.clone()).await;
    assert_eq!(r.json()["applied"], true, "{}", r.text);
    assert!(
        r.text.contains("Vượt Tháp cấp 40–100 tầng 1"),
        "nhắc món không khoá: {}",
        r.text
    );
    let t = shared.cat().trials.clone();
    assert!(t.on());
    assert_eq!((t.min_level, t.gates[0].hp), (40, 9_999));
    assert_eq!((t.gates[0].blow.percent, t.cards.chain), (40, 35));
    assert_eq!((t.gates[0].continue_kim, t.gates[0].continues), (55, 5));
    assert_eq!(t.gifts_for(45)[0].picks[0].min, 7);

    let mut moved = value.clone();
    moved["npc"] = json!(1);
    let r = put(moved).await;
    assert_ne!(r.json()["applied"], true, "{}", r.text);
    assert!(
        r.text.contains("npc chỉ sửa được trong world.toml"),
        "{}",
        r.text
    );

    let mut bad = value;
    bad["gates"][0]["blow"]["guard"] = bad["gates"][0]["blow"]["counter"].clone();
    let r = put(bad).await;
    assert_ne!(r.json()["applied"], true, "{}", r.text);
    assert!(r.text.contains("khác loại viên"), "{}", r.text);
}

#[tokio::test]
async fn the_run_of_the_day_can_be_reset_and_runs_are_counted() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let id = new_player(store.as_ref(), &shared.cat(), "tester01", "LyCongUan").await;
    let page = format!("/api/v1/admin/players/{id}");
    let url = format!("{page}/trial");
    assert!(get(&app, &page).await.json()["trial"].is_null());
    let r = delete(&app, &url).await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    assert_eq!(r.error(), "Hôm nay nhân vật chưa leo Vượt Tháp");

    let now = (shared.clock)();
    let mut run = game_core::trials::Run::new(55, game_core::welfare::day_of(now), now);
    run.cleared = 4;
    run.finish(game_core::trials::End::Lost);
    store
        .update_player(id, Box::new(move |p| p.welfare.trial = Some(run)))
        .await
        .unwrap();
    let gates = shared.cat().trials.gates.len();
    assert_eq!(
        get(&app, &page).await.json()["trial"],
        json!({ "started": now, "level": 55, "cleared": 4, "gates": gates, "end": "lost" })
    );
    let r = delete(&app, &url).await;
    assert_eq!(
        (r.status, &r.json()["cleared"]),
        (StatusCode::OK, &json!(4))
    );
    assert!(get(&app, &page).await.json()["trial"].is_null());
    let logs = get(&app, "/api/v1/admin/logs?limit=1").await.json();
    assert_eq!(logs["items"][0]["action"], "player.trial_reset");
    let lost = &logs["items"][0]["request"];
    assert_eq!(
        (&lost["cleared"], &lost["end"]),
        (&json!(4), &json!("lost"))
    );
    assert!(lost["kim"].is_u64() && lost["gifts"].is_array(), "{lost}");

    let line = game_storage::JournalRow {
        id: 0,
        at: now,
        character_id: id,
        kind: game_core::history::JournalKind::Trial,
        source: "trials".into(),
        detail: json!({ "level": 55, "cleared": 4, "end": "lost", "cards": [[1, 2]],
                        "guarded": 3, "partial": 2, "countered": 1, "hit": 5, "kim": 20 }),
    };
    store
        .history_write(game_storage::HistoryBatch {
            journal: vec![line],
            ..Default::default()
        })
        .await
        .unwrap();
    assert_eq!(
        get(&app, STATS).await.json(),
        json!({ "days": 7, "players": 1,
                "groups": [{ "level": 55, "cleared": 4, "end": "lost", "runs": 1,
                             "guarded": 3, "partial": 2, "countered": 1, "hit": 5, "kim": 20 }],
                "cards": [{ "card": 1, "runs": 1 }] })
    );
    let r = get(&app, &format!("{STATS}?days=0")).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
}
