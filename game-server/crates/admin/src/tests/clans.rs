//! Sứ quân (docs/rules/admin.md#sứ-quân): danh sách và tìm, chi tiết, sửa cáo thị, đổi tên, giải tán ngay (lịch sử thao
//! tác), tab Sứ quân của BXH có dữ liệu thật.

use super::*;

use game_core::clan::{Actor as ClanActor, Book};
use game_storage::ClanWrite;

/// Hai sứ quân lập bằng luật thật rồi ghi vào store, nạp lại sổ của server: "Long Ho" (2 người, cấp 2) và "Bach Viet".
async fn seed(store: &dyn Store, shared: &Shared) -> (u32, u32, i64, i64) {
    let cat = Catalog::sample();
    let a = new_player(store, &cat, "clan_a", "NguoiChoiA").await;
    let b = new_player(store, &cat, "clan_b", "NguoiChoiB").await;
    let c = new_player(store, &cat, "clan_c", "NguoiChoiC").await;
    let now = 1_796_187_600_000;
    let who = |id: i64, name: &str| ClanActor {
        id,
        name: name.into(),
        level: 60,
    };
    let mut book = Book::default();
    let p1 = book
        .create(&who(a, "NguoiChoiA"), "Long Ho", 2, 1, now)
        .unwrap();
    book.apply(&p1);
    let p2 = book.apply_to(&who(b, "NguoiChoiB"), 1, now).unwrap();
    book.apply(&p2);
    let p3 = book.approve(a, b, now).unwrap();
    book.apply(&p3);
    book.heard(&p3.says, now);
    let p4 = book
        .create(&who(c, "NguoiChoiC"), "Bach Viet", 0, 2, now)
        .unwrap();
    book.apply(&p4);
    let mut first = book.clan(1).unwrap().clone();
    first.level = 2;
    first.prestige = 1_500;
    let save = vec![first, book.clan(2).unwrap().clone()];
    store
        .clan_commit(ClanWrite {
            save,
            now,
            ..ClanWrite::default()
        })
        .await
        .unwrap()
        .unwrap();
    game_server::admin_support::clan_reload(shared)
        .await
        .unwrap();
    (1, 2, a, b)
}

#[tokio::test]
async fn clans_are_listed_read_edited_and_disbanded() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let (long, bach, a, b) = seed(store.as_ref(), &shared).await;

    // Danh sách: cấp cao trước; tìm theo tên (không phân biệt hoa thường) hay mã.
    let r = get(&app, "/api/v1/admin/clans").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let page = r.json();
    assert_eq!(page["total"], 2);
    assert_eq!(page["items"][0]["name"], "Long Ho");
    assert_eq!(page["items"][0]["members"], 2);
    assert_eq!(page["items"][0]["leaderName"], "NguoiChoiA");
    let r = get(&app, "/api/v1/admin/clans?q=bach").await.json();
    assert_eq!(
        (r["total"].clone(), r["items"][0]["id"].clone()),
        (json!(1), json!(bach))
    );
    let r = get(&app, &format!("/api/v1/admin/clans?q={long}"))
        .await
        .json();
    assert_eq!(r["items"][0]["name"], "Long Ho");

    // Chi tiết: thành viên theo chức, nhật ký, hạng BXH.
    let r = get(&app, &format!("/api/v1/admin/clans/{long}")).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(
        (d["level"].clone(), d["prestige"].clone(), d["rank"].clone()),
        (json!(2), json!(1_500), json!(1))
    );
    assert_eq!(d["roster"][0]["id"], a);
    assert_eq!(d["roster"][0]["roleName"], "Chủ soái");
    assert_eq!(d["roster"][1]["id"], b);
    assert_eq!(d["members"], 2);
    assert!(d["logs"][0]["text"]
        .as_str()
        .unwrap()
        .contains("NguoiChoiB"));
    let r = get(&app, "/api/v1/admin/clans/99").await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    assert_eq!(r.error(), "Không có sứ quân 99");

    // Sửa cáo thị: làm sạch như trong game; quá dài bị từ chối với câu của game.
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/notice"),
        json!({ "notice": "  Tối nay   21h " }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["notice"], "Tối nay 21h");
    assert_eq!(r.json()["logs"][0]["text"], "Quản trị sửa cáo thị");
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/notice"),
        json!({ "notice": "a".repeat(151) }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);

    // Đổi tên: luật tên như lúc lập, không trùng sứ quân khác.
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/rename"),
        json!({ "name": "bach viet" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(r.error(), "Tên sứ quân đã có người dùng");
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/rename"),
        json!({ "name": "x" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/rename"),
        json!({ "name": "Ten Moi" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["name"], "Ten Moi");
    assert_eq!(
        r.json()["logs"][0]["text"],
        "Quản trị đổi tên sứ quân Long Ho thành Ten Moi"
    );

    // BXH tab Sứ quân: dữ liệu thật, dòng là sứ quân.
    let r = get(&app, "/api/v1/admin/ranking?tab=1").await.json();
    assert_eq!(r["rows"][0]["name"], "Ten Moi");
    assert_eq!(r["rows"][0]["id"], long);
    assert_eq!(r["rows"][0]["value"], 2);
    let tab = r["tabs"]
        .as_array()
        .unwrap()
        .iter()
        .find(|t| t["id"] == 1)
        .unwrap()
        .clone();
    assert_eq!(
        (tab["empty"].clone(), tab["clans"].clone()),
        (json!(false), json!(true))
    );

    // Giải tán ngay: mất khỏi sổ và database, thành viên không phải chờ.
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/disband"),
        json!(null),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (r.json()["name"].clone(), r.json()["members"].clone()),
        (json!("Ten Moi"), json!(2))
    );
    assert_eq!(
        get(&app, &format!("/api/v1/admin/clans/{long}"))
            .await
            .status,
        StatusCode::NOT_FOUND
    );
    let (left, waits) = store.clan_load(0).await.unwrap();
    assert_eq!(left.iter().map(|c| c.id).collect::<Vec<_>>(), vec![bach]);
    assert!(waits.is_empty());
    let r = post(
        &app,
        &format!("/api/v1/admin/clans/{long}/disband"),
        json!(null),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    // Lịch sử thao tác: mỗi lệnh một dòng, đích clan:<mã>.
    let rows = get(&app, "/api/v1/admin/logs?action=clan.").await.json()["items"].clone();
    let actions: Vec<&str> = rows
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap())
        .collect();
    for want in ["clan.notice", "clan.rename", "clan.disband"] {
        assert!(actions.contains(&want), "{actions:?}");
    }
    assert!(rows
        .as_array()
        .unwrap()
        .iter()
        .all(|e| e["target"] == format!("clan:{long}")));
}

#[tokio::test]
async fn members_leader_funds_level_and_chat_are_managed() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let (long, _, a, b) = seed(store.as_ref(), &shared).await;
    let url = |what: &str| format!("/api/v1/admin/clans/{long}/{what}");

    // Chi tiết có Binh pháp, Tiễu phỉ, kênh sứ quân, quân công còn.
    let d = get(&app, &format!("/api/v1/admin/clans/{long}"))
        .await
        .json();
    // Catalog mẫu không có Binh pháp: danh sách rỗng.
    assert!(d["tactics"].as_array().unwrap().is_empty(), "{d}");
    assert_eq!(
        (d["raid"]["started"].clone(), d["raid"]["current"].clone()),
        (json!(0), json!(null))
    );
    assert_eq!(d["raid"]["left"], d["raid"]["total"]);
    assert_eq!(d["chat"].as_array().unwrap().len(), 1);
    assert_eq!(d["chat"][0]["from"], 0);
    assert_eq!(d["roster"][0]["meritLeft"], 0);

    // Trao chức Chủ soái ngay; người đã là Chủ soái thì từ chối với câu của game.
    let r = post(&app, &url("leader"), json!({ "characterId": b })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["leaderId"], b);
    assert_eq!(r.json()["roster"][0]["id"], b);
    let r = post(&app, &url("leader"), json!({ "characterId": b })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    assert_eq!(r.error(), "Người này đang là Chủ soái");

    // Mời ra: Chủ soái không được; thành viên thì rời, không phải chờ.
    let r = post(&app, &url("kick"), json!({ "characterId": b })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = post(&app, &url("kick"), json!({ "characterId": a })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["members"], 1);
    assert_eq!(
        r.json()["logs"][0]["text"],
        "Quản trị mời NguoiChoiA ra khỏi sứ quân"
    );
    let (_, waits) = store.clan_load(0).await.unwrap();
    assert!(waits.is_empty());
    let r = post(&app, &url("kick"), json!({ "characterId": a })).await;
    assert_eq!(r.error(), "Người này không ở sứ quân");

    // Chỉnh Thanh thế, quân lương, cấp; ghi database ngay.
    let r = post(
        &app,
        &url("adjust"),
        json!({ "prestige": -500, "fund": 20_000, "level": 4, "note": "bù sự cố" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(
        (d["prestige"].clone(), d["fund"].clone(), d["level"].clone()),
        (json!(1_000), json!(20_000), json!(4))
    );
    assert_eq!(
        d["logs"][1]["text"],
        "Quản trị chỉnh Thanh thế −500, quân lương +20.000 Xu"
    );
    let (saved, _) = store.clan_load(0).await.unwrap();
    let saved = saved.iter().find(|c| c.id == long).unwrap();
    assert_eq!(
        (saved.prestige, saved.fund, saved.level),
        (1_000, 20_000, 4)
    );
    for (body, error) in [
        (
            json!({ "prestige": -1_001 }),
            "Thanh thế, quân lương không được âm",
        ),
        (json!({ "level": 11 }), "Cấp sứ quân từ 1 tới 10"),
        (json!({}), "Không có gì thay đổi"),
    ] {
        let r = post(&app, &url("adjust"), body).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
        assert_eq!(r.error(), error);
    }
    let r = post(
        &app,
        &url("adjust"),
        json!({ "fund": 1, "note": "a".repeat(201) }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);

    // Xoá kênh sứ quân; rỗng rồi thì không có gì để xoá.
    let r = post(&app, &url("clear-chat"), json!(null)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert!(r.json()["chat"].as_array().unwrap().is_empty());
    let r = post(&app, &url("clear-chat"), json!(null)).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = post(&app, "/api/v1/admin/clans/99/clear-chat", json!(null)).await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);

    // Lịch sử thao tác: mỗi lệnh một dòng, cả lần bị từ chối.
    let rows = get(&app, "/api/v1/admin/logs?action=clan.").await.json()["items"].clone();
    let actions: Vec<&str> = rows
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap())
        .collect();
    for want in ["clan.kick", "clan.leader", "clan.adjust", "clan.chat_clear"] {
        assert!(actions.contains(&want), "{actions:?}");
    }
    assert!(rows
        .as_array()
        .unwrap()
        .iter()
        .any(|e| e["action"] == "clan.adjust" && e["request"]["note"] == "bù sự cố"));
}

#[test]
fn tactics_show_every_tactic_of_the_data_with_the_clan_level() {
    let cat = Catalog::builtin();
    let book = Book::default();
    let who = ClanActor {
        id: 1,
        name: "NguoiChoiA".into(),
        level: 60,
    };
    let mut c = book.create(&who, "Long Ho", 0, 1, 0).unwrap().save[0].clone();
    let first = cat.clan_camp.tactics[0].clone();
    c.tactics.insert(first.id, 2);
    // Cấp đã nghiên cứu cao hơn dữ liệu: hiện như cấp tối đa.
    let last = cat.clan_camp.tactics.last().unwrap().clone();
    c.tactics.insert(last.id, last.max() + 3);
    let rows = serde_json::to_value(crate::clans::tactics(&cat, &c)).unwrap();
    let rows = rows.as_array().unwrap();
    assert_eq!(rows.len(), cat.clan_camp.tactics.len());
    assert_eq!(
        (rows[0]["level"].clone(), rows[0]["max"].clone()),
        (json!(2), json!(first.max()))
    );
    assert_eq!(rows[0]["effect"], first.effects[1]);
    let n = rows.len() - 1;
    assert_eq!(rows[n]["level"], json!(last.max()));
    assert_eq!(rows[n]["effect"], *last.effects.last().unwrap());
    assert!(rows[1..n]
        .iter()
        .all(|t| t["level"] == 0 && t["effect"] == ""));
}

/// Trả lượt Tiễu phỉ / Phỉ tướng, huỷ giải tán, đặt Binh pháp: ghi database, nhật ký, lịch sử thao tác.
#[tokio::test]
async fn raid_turns_disband_and_tactics_are_managed() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    // Đồng hồ cùng tuần với `seed` (không sang tuần lúc nạp: lượt đã khởi binh giữ nguyên).
    let shared = Shared::with_today(store.clone(), day)
        .with_catalog(Catalog::builtin())
        .with_clock(|| 1_796_187_600_000);
    let app = app_with(shared.clone(), None);
    let (long, _, _, _) = seed(store.as_ref(), &shared).await;
    let url = |what: &str| format!("/api/v1/admin/clans/{long}/{what}");
    let saved = |s: &Arc<dyn Store>| {
        let (all, _) = ready(s.clan_load(0)).unwrap();
        all.into_iter().find(|c| c.id == long).unwrap()
    };
    let put = |s: &Arc<dyn Store>, c| {
        ready(s.clan_commit(ClanWrite {
            save: vec![c],
            now: 1_796_187_600_000,
            ..ClanWrite::default()
        }))
        .unwrap()
        .unwrap();
    };

    // Chưa khởi binh lượt nào: từ chối với câu của game.
    for (kind, error) in [
        (
            "bandits",
            "Tuần này sứ quân chưa khởi binh lượt Tiễu phỉ nào",
        ),
        (
            "warlord",
            "Tuần này sứ quân chưa khởi binh lượt Phỉ tướng nào",
        ),
    ] {
        let r = post(&app, &url("refund-raid"), json!({ "kind": kind })).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
        assert_eq!(r.error(), error);
    }
    let r = post(&app, &url("refund-raid"), json!({ "kind": "khac" })).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    // Đã khởi binh 2 lượt Tiễu phỉ, 1 lượt Phỉ tướng (ghi thẳng database rồi nạp lại).
    let mut c = saved(&store);
    c.raid.started = 2;
    c.raid.warlord_started = 1;
    put(&store, c);
    game_server::admin_support::clan_reload(&shared)
        .await
        .unwrap();
    let r = post(
        &app,
        &url("refund-raid"),
        json!({ "kind": "bandits", "note": "lỗi server" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["raid"]["started"], 1);
    let r = post(&app, &url("refund-raid"), json!({ "kind": "warlord" })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["raid"]["warlordStarted"], 0);
    let c = saved(&store);
    assert_eq!((c.raid.started, c.raid.warlord_started), (1, 0));

    // Huỷ giải tán: chỉ khi đang chờ.
    let r = post(&app, &url("cancel-disband"), json!(null)).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    let mut c = saved(&store);
    c.disband_at = u64::MAX / 2;
    put(&store, c);
    game_server::admin_support::clan_reload(&shared)
        .await
        .unwrap();
    let r = post(&app, &url("cancel-disband"), json!(null)).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["disbandAt"], 0);
    assert_eq!(saved(&store).disband_at, 0);

    // Binh pháp: đặt cấp, cấp quá tối đa, không đổi gì.
    let cat = Catalog::builtin();
    let t = cat.clan_camp.tactics[0].clone();
    let r = post(&app, &url("tactic"), json!({ "tactic": t.id, "level": 2 })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["tactics"][0]["level"], 2);
    assert_eq!(saved(&store).tactics.get(&t.id), Some(&2));
    for (body, error) in [
        (
            json!({ "tactic": t.id, "level": t.max() + 1 }),
            format!("Cấp Binh pháp từ 0 tới {}", t.max()),
        ),
        (
            json!({ "tactic": t.id, "level": 2 }),
            "Không có gì thay đổi".to_string(),
        ),
    ] {
        let r = post(&app, &url("tactic"), body).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
        assert_eq!(r.error(), error);
    }

    let rows = get(&app, "/api/v1/admin/logs?action=clan.").await.json()["items"].clone();
    let actions: Vec<&str> = rows
        .as_array()
        .unwrap()
        .iter()
        .map(|e| e["action"].as_str().unwrap())
        .collect();
    for want in ["clan.raid_refund", "clan.disband_cancel", "clan.tactic"] {
        assert!(actions.contains(&want), "{actions:?}");
    }
}

/// Khoá `clan_core`: lưu thì sổ sứ quân dùng số mới ngay (quân số hạ dưới số người đang có không đuổi ai), thử trước báo
/// lỗi bảng sai, về mặc định lấy lại số world.toml.
#[tokio::test]
async fn clan_core_takes_effect_at_once_and_kicks_nobody() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let (long, _, _, _) = seed(store.as_ref(), &shared).await;
    let path = "/api/v1/admin/config/clan_core";
    let before = get(&app, path).await.json();
    assert_eq!(before["value"]["capacity"][1], 25, "{before}");

    let mut next = before["value"].clone();
    next["capacity"] = json!([1, 1, 1, 1, 1, 1, 1, 1, 1, 1]);
    next["create_fee"] = json!(700);
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": next, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().clan_core.create_fee, 700);
    let r = get(&app, &format!("/api/v1/admin/clans/{long}"))
        .await
        .json();
    assert_eq!(
        (r["members"].clone(), r["capacity"].clone()),
        (json!(2), json!(1)),
        "{r}"
    );
    let list = game_server::admin_support::clan_list(&shared).await;
    assert_eq!(list.iter().find(|c| c.id == long).unwrap().members.len(), 2);

    // Bảng giảm dần, chia cho 0: thử trước báo lỗi, không lưu.
    let mut bad = before["value"].clone();
    bad["capacity"] = json!([20, 25, 30, 35, 30, 45, 50, 55, 60, 65]);
    bad["xu_per_merit"] = json!(0);
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": bad })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let problems = r.json()["problems"].as_array().unwrap().clone();
    assert_eq!(problems.len(), 2, "{problems:?}");
    let r = call(&app, Method::PUT, path, Some(json!({ "value": bad }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(shared.cat().clan_core.create_fee, 700);

    // Về mặc định.
    let r = call(&app, Method::DELETE, path, None).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = get(&app, &format!("/api/v1/admin/clans/{long}"))
        .await
        .json();
    assert_eq!(r["capacity"], 25, "{r}");
    assert_eq!(shared.cat().clan_core, game_core::clan::ClanCore::default());
}

#[tokio::test]
async fn players_can_be_filtered_by_clan() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let (long, bach, ..) = seed(store.as_ref(), &shared).await;
    let cat = Catalog::sample();
    new_player(store.as_ref(), &cat, "clan_d", "NguoiChoiD").await;

    let names = |v: &Value| -> Vec<String> {
        v["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|i| i["name"].as_str().unwrap().to_string())
            .collect()
    };
    for (query, want) in [
        (format!("clan={long}"), vec!["NguoiChoiA", "NguoiChoiB"]),
        (format!("clan={bach}"), vec!["NguoiChoiC"]),
        (
            "clan=any".to_string(),
            vec!["NguoiChoiA", "NguoiChoiB", "NguoiChoiC"],
        ),
        ("clan=none".to_string(), vec!["NguoiChoiD"]),
        ("clan=99".to_string(), vec![]),
        (format!("clan={long}&online=true"), vec![]),
        (
            format!("clan={long}&online=false"),
            vec!["NguoiChoiA", "NguoiChoiB"],
        ),
    ] {
        let r = get(&app, &format!("/api/v1/admin/players?q=nguoichoi&{query}")).await;
        assert_eq!(r.status, StatusCode::OK, "{query}: {}", r.text);
        assert_eq!(names(&r.json()), want, "{query}");
    }
    let r = get(&app, "/api/v1/admin/players?q=nguoichoia").await.json();
    assert_eq!(
        (&r["items"][0]["clanId"], &r["items"][0]["clanName"]),
        (&json!(long), &json!("Long Ho"))
    );
}
