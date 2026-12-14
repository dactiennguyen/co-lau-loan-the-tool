//! Super admin, Admin thường và quyền tích, tìm không dấu (router, `MemoryStore`).

use super::*;

use game_core::admin::perms::{Perm, PermSet, Role};
use strum::IntoEnumIterator;

/// Quyền kiểu "Vận hành": xem Theo dõi, Nhật ký, làm Lệnh.
pub(super) fn operator() -> PermSet {
    use Perm::*;
    [WatchView, CommandsEdit, LogsView]
        .into_iter()
        .collect::<PermSet>()
        .with_views()
}

/// Quyền kiểu "Cân bằng game": sửa Thế giới, Kinh tế, Phần thưởng, Sự kiện; xem Theo dõi, Cấu hình game, Nhật ký.
fn balance() -> PermSet {
    use Perm::*;
    [
        WatchView,
        ConfigView,
        WorldEdit,
        EconomyEdit,
        RewardsEdit,
        EventsEdit,
        LogsView,
    ]
    .into_iter()
    .collect::<PermSet>()
    .with_views()
}

/// Tạo tài khoản quản trị `user` loại `role` (bằng tài khoản `ADMIN`), tích `perms` nếu có, rồi đăng nhập; trả
/// `Bearer …` và mã.
pub(super) async fn as_role(
    app: &Router,
    user: &str,
    role: &str,
    perms: Option<PermSet>,
) -> (String, u64) {
    let pw = "mat-khau-vai-tro-1";
    let r = post(
        app,
        "/api/v1/admin/admin-accounts",
        json!({ "username": user, "password": pw, "role": role }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let id = r.json()["id"].as_u64().unwrap();
    if let Some(p) = perms {
        let r = call(
            app,
            Method::PUT,
            &format!("/api/v1/admin/admin-accounts/{id}/permissions"),
            Some(json!({ "role": role, "perms": p.codes() })),
        )
        .await;
        assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    }
    (signed_in(app, user, pw).await.0, id)
}

pub(super) fn need(r: &Res) -> Vec<String> {
    assert_eq!(r.status, StatusCode::FORBIDDEN, "{}", r.text);
    assert_eq!(r.code(), "forbidden");
    r.raw()["details"]["need"]
        .as_array()
        .unwrap()
        .iter()
        .map(|v| v.as_str().unwrap().to_string())
        .collect()
}

#[test]
fn every_route_declares_a_permission() {
    let spec = serde_json::to_value(openapi()).unwrap();
    let public = ["/auth/login", "/auth/refresh", "/auth/logout"];
    let mut ops = Vec::new();
    for (path, item) in spec["paths"].as_object().unwrap() {
        for method in item.as_object().unwrap().keys() {
            let m: Method = method.to_uppercase().parse().unwrap();
            ops.push((m.clone(), path.clone()));
            if public.contains(&path.as_str()) {
                assert_eq!(perms::need_of(&m, path), None, "{m} {path}");
                continue;
            }
            assert!(
                perms::need_of(&m, path).is_some(),
                "{m} {path} chưa khai quyền trong perms::ROUTES"
            );
        }
    }
    // Không có dòng thừa (đường dẫn đã bỏ) hay trùng.
    for (i, (m, t, _)) in perms::ROUTES.iter().enumerate() {
        assert!(
            ops.iter().any(|(om, op)| om == m && op == t),
            "perms::ROUTES có {m} {t} mà router không có"
        );
        assert!(
            !perms::ROUTES[..i]
                .iter()
                .any(|(m2, t2, _)| m2 == m && t2 == t),
            "{m} {t} khai hai lần"
        );
    }
    assert_eq!(perms::ROUTES.len() + public.len(), ops.len());
}

#[test]
fn config_routes_follow_the_key_group() {
    use perms::Need::ConfigKey;
    let t = "/config/{key}";
    let viewer = Role::Admin.defaults();
    let lack = |edit, path: &str, have| perms::missing(ConfigKey { edit }, t, path, have);
    assert_eq!(lack(false, "/config/shops", viewer), vec![]);
    assert_eq!(lack(true, "/config/shops", viewer), vec![Perm::EconomyEdit]);
    assert_eq!(lack(true, "/config/alerts", viewer), vec![Perm::WatchEdit]);
    assert_eq!(lack(false, "/config/gift_codes", viewer), vec![Perm::Gift]);
    let balance = balance();
    assert_eq!(lack(true, "/config/mob_drops", balance), vec![]);
    assert_eq!(lack(true, "/config/gift_codes", balance), vec![Perm::Gift]);
    assert_eq!(lack(true, "/config/alerts", balance), vec![Perm::WatchEdit]);
    // Khoá lạ: Xem Cấu hình game, handler trả 404.
    assert_eq!(
        lack(true, "/config/khong-co", PermSet::default()),
        vec![Perm::ConfigView]
    );
    assert_eq!(
        perms::missing(
            ConfigKey { edit: true },
            "/config/{key}/restore/{id}",
            "/config/maps/restore/3",
            viewer
        ),
        vec![Perm::WorldEdit]
    );
}

#[tokio::test]
async fn me_returns_the_role_and_permissions_and_the_catalogue_lists_roles() {
    let app = app();
    let me = get(&app, "/api/v1/admin/auth/me").await.json();
    assert_eq!(me["role"], "super");
    assert_eq!(me["roleName"], "Super admin");
    assert_eq!(me["perms"].as_array().unwrap().len(), Perm::iter().count());
    let (viewer, _) = as_role(&app, "xem", "admin", None).await;
    let me = with_token(&app, Method::GET, "/api/v1/admin/auth/me", &viewer, None).await;
    assert_eq!(me.status, StatusCode::OK);
    assert_eq!(me.json()["roleName"], "Admin thường");
    let perms = me.json()["perms"].as_array().unwrap().clone();
    assert_eq!(perms.len(), 8);
    assert!(perms.iter().all(|p| p.as_str().unwrap().ends_with(".view")));
    let cat = get(&app, "/api/v1/admin/admin-accounts/roles").await.json();
    let roles: Vec<_> = cat["roles"]
        .as_array()
        .unwrap()
        .iter()
        .map(|r| r["name"].as_str().unwrap().to_string())
        .collect();
    assert_eq!(roles, ["Super admin", "Admin thường"]);
    assert_eq!(cat["groups"].as_array().unwrap().len(), 8);
    assert_eq!(cat["groups"][2]["edit"], Value::Null);
    // Quyền riêng tích được: chỉ Tặng đồ/tiền (Quản lý tài khoản admin là của Super admin).
    assert_eq!(
        cat["special"],
        json!([{ "id": "gift", "name": "Tặng đồ/tiền",
        "description": cat["special"][0]["description"] }])
    );
    // Tài khoản mới không ghi loại: Admin thường, Xem mọi nhóm.
    let r = post(
        &app,
        "/api/v1/admin/admin-accounts",
        json!({ "username": "moi", "password": "mat-khau-vai-tro-1" }),
    )
    .await;
    assert_eq!(r.json()["role"], "admin");
    assert_eq!(r.json()["perms"], json!(Role::Admin.defaults().codes()));
    let r = post(
        &app,
        "/api/v1/admin/admin-accounts",
        json!({ "username": "moi2", "password": "mat-khau-vai-tro-1", "role": "owner" }),
    )
    .await;
    assert_eq!(
        (r.status, r.code().as_str()),
        (StatusCode::BAD_REQUEST, "invalid")
    );
}

#[tokio::test]
async fn each_role_is_refused_outside_its_permissions() {
    let store = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let id = new_player(&*store, &shared.cat(), "nguoichoi", "NguoiChoi").await;
    let app = app_with(shared, None);
    let (viewer, _) = as_role(&app, "xem", "admin", None).await;
    let (op, _) = as_role(&app, "vanhanh", "admin", Some(operator())).await;
    let (bal, _) = as_role(&app, "canbang", "admin", Some(balance())).await;
    let call = |t: &str, m: Method, p: &str, v: Option<Value>| {
        let (t, p) = (t.to_string(), format!("/api/v1/admin{p}"));
        let app = app.clone();
        async move { with_token(&app, m, &p, &t, v).await }
    };
    let player = format!("/players/{id}");

    // Admin thường mới tạo: xem được mọi nhóm, không sửa gì, không vào Tài khoản quản trị.
    for p in [
        "/players",
        player.as_str(),
        "/config",
        "/config/shops",
        "/events",
        "/logs",
        "/gift-batches",
    ] {
        let r = call(&viewer, Method::GET, p, None).await;
        assert_eq!(r.status, StatusCode::OK, "{p}: {}", r.text);
    }
    let r = call(
        &viewer,
        Method::POST,
        "/announcements",
        Some(json!({ "text": "x" })),
    )
    .await;
    assert_eq!(need(&r), ["commands.edit"]);
    assert_eq!(
        r.error(),
        "Tài khoản của bạn không có quyền Lệnh (Sửa)",
        "{}",
        r.text
    );
    let r = call(&viewer, Method::PUT, "/config/shops", Some(json!({}))).await;
    assert_eq!(need(&r), ["economy.edit"]);
    let r = call(&viewer, Method::GET, "/config/gift_codes", None).await;
    assert_eq!(need(&r), ["gift"]);
    let r = call(&viewer, Method::GET, "/config/export", None).await;
    assert_eq!(need(&r), ["gift"]);
    // Khoá mã hoá `%XX` vẫn ra đúng nhóm (handler giải mã `Path`).
    let r = call(
        &viewer,
        Method::PUT,
        "/config/gift%5Fcodes",
        Some(json!({})),
    )
    .await;
    assert_eq!(need(&r), ["rewards.edit", "gift"], "{}", r.text);
    let r = call(&viewer, Method::PUT, "/config/%6Dobs", Some(json!({}))).await;
    assert_eq!(need(&r), ["world.edit"], "{}", r.text);
    // HEAD theo quyền của GET.
    let r = call(&viewer, Method::HEAD, "/players", None).await;
    assert_eq!(r.status, StatusCode::OK);
    let r = call(&viewer, Method::GET, "/admin-accounts", None).await;
    assert_eq!(need(&r), ["accounts"]);
    // Dữ liệu tham chiếu, đổi mật khẩu của mình: mọi tài khoản.
    let r = call(&viewer, Method::GET, "/items?q=bình", None).await;
    assert_eq!(r.status, StatusCode::OK);

    // Kiểu Vận hành: thông báo, thư không quà, khoá; không thư có quà, không sửa tiền, không xem cấu hình.
    let r = call(
        &op,
        Method::POST,
        "/announcements",
        Some(json!({ "text": "Bảo trì" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let mail = |xu: u64| {
        json!({ "to": [id], "title": "Chào", "body": "", "xu": xu, "xuKhoa": 0, "luong": 0, "items": [],
                "dedupKey": format!("roles-{xu}") })
    };
    let r = call(&op, Method::POST, "/mails", Some(mail(0))).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = call(&op, Method::POST, "/mails", Some(mail(100))).await;
    assert_eq!(need(&r), ["gift"]);
    // Lần bị từ chối Tặng đồ/tiền vẫn vào lịch sử thao tác.
    let logs = game_storage::AdminStore::audit_list(&*store, &Default::default(), 1, 0)
        .await
        .unwrap();
    let last = &logs.rows[0];
    assert_eq!(
        (last.action.as_str(), last.actor.as_str(), last.ok),
        ("mail.send", "vanhanh", false),
        "{}",
        last.request
    );
    let r = call(&op, Method::PATCH, &player, Some(json!({ "xu": 5 }))).await;
    assert_eq!(need(&r), ["gift"]);
    let r = call(&op, Method::PATCH, &player, Some(json!({ "level": 3 }))).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = call(
        &op,
        Method::POST,
        &format!("{player}/items"),
        Some(json!({ "item": 1, "qty": 1 })),
    )
    .await;
    assert_eq!(need(&r), ["gift"]);
    let r = call(
        &op,
        Method::POST,
        "/accounts/nguoichoi/lock",
        Some(json!({ "untilMs": null, "reason": "thử" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = call(&op, Method::GET, "/config", None).await;
    assert_eq!(need(&r), ["config.view"]);
    let r = call(&op, Method::GET, "/events", None).await;
    assert_eq!(need(&r), ["events.view"]);

    // Kiểu Cân bằng game: sửa cấu hình của bốn nhóm, không thao tác với người chơi, không tạo lô mã quà.
    let r = call(
        &bal,
        Method::POST,
        &format!("{player}/kick"),
        Some(json!({})),
    )
    .await;
    assert_eq!(need(&r), ["commands.edit"]);
    let r = call(
        &bal,
        Method::PUT,
        "/events",
        Some(json!({ "expPercent": 150 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = call(
        &bal,
        Method::POST,
        "/gift-batches",
        Some(json!({ "name": "Tết", "count": 1, "reward": {} })),
    )
    .await;
    assert_eq!(need(&r), ["gift"]);
    let r = call(&bal, Method::GET, "/gift-batches/1/codes", None).await;
    assert_eq!(need(&r), ["gift"]);
    let r = call(
        &bal,
        Method::PUT,
        "/gift-batches/1/time",
        Some(json!({ "until": null })),
    )
    .await;
    assert_eq!(need(&r), ["gift"]);
    let r = call(&bal, Method::PUT, "/config/alerts", Some(json!({}))).await;
    assert_eq!(need(&r), ["watch.edit"]);
    // Sai method vẫn 405 (không phải 403).
    let r = call(&bal, Method::DELETE, "/maps", None).await;
    assert_eq!(r.status, StatusCode::METHOD_NOT_ALLOWED, "{}", r.text);
    assert_eq!(r.headers[header::ALLOW], "GET");
}

#[tokio::test]
async fn permission_changes_apply_on_the_next_request_and_are_logged() {
    let app = app();
    let (t, id) = as_role(&app, "vanhanh", "admin", Some(operator())).await;
    let ann = |t: String| {
        let app = app.clone();
        async move {
            with_token(
                &app,
                Method::PUT,
                "/api/v1/admin/events",
                &t,
                Some(json!({ "expPercent": 120 })),
            )
            .await
        }
    };
    assert_eq!(need(&ann(t.clone()).await), ["events.edit"]);
    // Tích Sửa Sự kiện (Xem đi kèm), Tặng đồ/tiền và cả Quản lý tài khoản (bị bỏ), bỏ Nhật ký.
    let path = format!("/api/v1/admin/admin-accounts/{id}/permissions");
    let r = call(
        &app,
        Method::PUT,
        &path,
        Some(json!({ "role": "admin",
            "perms": ["watch.view", "commands.edit", "events.edit", "gift", "accounts"] })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        r.json()["perms"],
        json!([
            "watch.view",
            "commands.view",
            "commands.edit",
            "events.view",
            "events.edit",
            "gift"
        ])
    );
    // Cùng access token: có hiệu lực ngay.
    assert_eq!(ann(t.clone()).await.status, StatusCode::OK);
    let r = with_token(&app, Method::GET, "/api/v1/admin/logs", &t, None).await;
    assert_eq!(need(&r), ["logs.view"]);
    let r = with_token(&app, Method::GET, "/api/v1/admin/admin-accounts", &t, None).await;
    assert_eq!(need(&r), ["accounts"]);
    // `perms` bỏ trống: Xem mọi nhóm.
    let r = call(&app, Method::PUT, &path, Some(json!({ "role": "admin" }))).await;
    assert_eq!(r.json()["perms"], json!(Role::Admin.defaults().codes()));
    assert_eq!(need(&ann(t.clone()).await), ["events.edit"]);
    // Lên Super admin: mọi quyền, kể cả quản lý tài khoản.
    let r = call(&app, Method::PUT, &path, Some(json!({ "role": "super" }))).await;
    assert_eq!(
        r.json()["perms"].as_array().unwrap().len(),
        Perm::iter().count()
    );
    let r = with_token(&app, Method::GET, "/api/v1/admin/admin-accounts", &t, None).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    // Mã lạ 400.
    let r = call(
        &app,
        Method::PUT,
        &path,
        Some(json!({ "role": "admin", "perms": ["world.delete"] })),
    )
    .await;
    assert_eq!(
        (r.status, r.code().as_str()),
        (StatusCode::BAD_REQUEST, "invalid")
    );
    // Lịch sử: ai đổi ai, trước → sau.
    let logs = get(
        &app,
        "/api/v1/admin/logs?action=admin.account.permissions&ok=true",
    )
    .await
    .json();
    let items = logs["items"].as_array().unwrap();
    let first = items.last().unwrap().clone();
    assert_eq!(first["actor"], ADMIN);
    assert_eq!(first["target"], "admin:vanhanh");
    let result = |v: &Value| -> Value {
        match &v["result"] {
            Value::String(s) => serde_json::from_str(s).unwrap(),
            v => v.clone(),
        }
    };
    let res = result(&first);
    assert_eq!(res["before"]["role"], "admin");
    assert_eq!(
        res["before"]["perms"],
        json!(Role::Admin.defaults().codes())
    );
    assert_eq!(res["after"]["perms"], json!(operator().codes()));
    assert_eq!(result(&items[0])["after"]["role"], "super");
}

#[tokio::test]
async fn the_last_super_admin_cannot_be_removed() {
    let app = app();
    let me = "/api/v1/admin/admin-accounts/1/permissions";
    // Super admin duy nhất tự hạ xuống Admin thường: 409.
    let r = call(&app, Method::PUT, me, Some(json!({ "role": "admin" }))).await;
    assert_eq!(
        (r.status, r.code().as_str()),
        (StatusCode::CONFLICT, "conflict")
    );
    assert!(r.error().contains("Super admin"), "{}", r.text);
    // Có Super admin thứ hai thì được.
    let (t2, id2) = as_role(&app, "chu2", "super", None).await;
    let r = with_token(&app, Method::PUT, me, &t2, Some(json!({ "role": "admin" }))).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    // Mình hết quyền quản lý ngay; người kia không tự hạ mình được nữa.
    let r = get(&app, "/api/v1/admin/admin-accounts").await;
    assert_eq!(need(&r), ["accounts"]);
    let r = with_token(
        &app,
        Method::PUT,
        &format!("/api/v1/admin/admin-accounts/{id2}/permissions"),
        &t2,
        Some(json!({ "role": "admin" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT, "{}", r.text);
    // Super admin khoá được tài khoản không còn là Super admin.
    let r = with_token(
        &app,
        Method::PATCH,
        "/api/v1/admin/admin-accounts/1",
        &t2,
        Some(json!({ "locked": true })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
}

#[tokio::test]
async fn bootstrap_accounts_are_super_admins() {
    // Tài khoản tạo lúc khởi động (`bootstrap`) là Super admin.
    let shared = shared_with(Arc::new(MemoryStore::default()));
    let admin = Admin::new(shared.clone(), "bộ nhớ").with_iterations(ITER);
    admin
        .bootstrap(Some(("chu", "mat-khau-chu-123")))
        .await
        .unwrap();
    let acc = shared.store.admin_account("chu").await.unwrap().unwrap();
    assert_eq!(acc.role, Role::Super);
    assert!(acc.perms.is_empty());
}

#[tokio::test]
async fn searches_ignore_accents_and_case() {
    let store = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let cat = shared.cat();
    // Tên nhân vật mới chỉ có chữ ASCII; tên cũ có dấu thì sửa thẳng trong store.
    for (user, name, tmp) in [
        ("khachmoi", "ĐỗHằng", "TamThoi1"),
        ("nguoiban", "Tuấn", "TamThoi2"),
    ] {
        let id = new_player(&*store, &cat, user, tmp).await;
        store
            .update_player(id, Box::new(move |p| p.character.name = name.into()))
            .await
            .unwrap();
    }
    let app = app_with(shared, None);
    for q in ["do", "ĐỖ", "đỗh", "Dohang"] {
        let r = get(&app, &format!("/api/v1/admin/players?q={}", urlenc(q))).await;
        assert_eq!(r.status, StatusCode::OK, "{}", r.text);
        let names: Vec<_> = r.json()["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|x| x["name"].as_str().unwrap().to_string())
            .collect();
        assert_eq!(names, ["ĐỗHằng"], "{q}");
    }
    let r = get(&app, &format!("/api/v1/admin/players?q={}", urlenc("tuan"))).await;
    assert_eq!(r.json()["total"], 1);
    // Tên món: "binh" ra "Bình …".
    let r = get(&app, "/api/v1/admin/items?q=binh").await;
    let items = r.json();
    assert!(
        !items.as_array().unwrap().is_empty()
            && items
                .as_array()
                .unwrap()
                .iter()
                .all(
                    |i| game_core::common::text::fold(i["name"].as_str().unwrap()).contains("binh")
                ),
        "{items}"
    );
    // Trang bị có `slot`, món khác `null`.
    let all = get(&app, "/api/v1/admin/items/all").await.json();
    let rows = all.as_array().unwrap();
    assert!(rows
        .iter()
        .any(|i| i["kind"] == "Trang bị" && i["slot"].is_string()));
    assert!(rows
        .iter()
        .filter(|i| i["kind"] != "Trang bị")
        .all(|i| i["slot"].is_null()));
}

/// Trang quản trị chép bảng quyền (`admin/src/lib/perms.ts`) để ẩn, khoá nút: lệch với server thì đỏ ở đây.
#[test]
fn the_admin_ui_copies_the_same_permission_tables() {
    use game_core::admin::perms::config_group;
    let ts = std::fs::read_to_string(
        std::path::Path::new(env!("CARGO_MANIFEST_DIR")).join("../../../admin/src/lib/perms.ts"),
    )
    .unwrap();
    let block = |start: &str, end: &str| -> String {
        let from = ts
            .find(start)
            .unwrap_or_else(|| panic!("perms.ts thiếu {start}"));
        let rest = &ts[from..];
        rest[..rest.find(end).unwrap()].to_string()
    };
    // Khoá cấu hình → nhóm.
    let keys = block("export const CONFIG_KEY_GROUP", "\n}");
    let mut n = 0;
    for line in keys.lines().skip(1) {
        let Some((k, g)) = line.trim().trim_end_matches(',').split_once(": ") else {
            continue;
        };
        let g = g.trim_matches('\'');
        assert_eq!(
            config_group(k).map(|x| x.code()),
            Some(g),
            "perms.ts: {k} thuộc {g}"
        );
        n += 1;
    }
    assert_eq!(n, game_core::tuning::KEYS.len());
}
