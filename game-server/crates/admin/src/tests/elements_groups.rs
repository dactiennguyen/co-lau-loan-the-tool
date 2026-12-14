//! Khoá cấu hình `elements` (`[[element]]`) và `item_groups` (`[[item_group]]`) qua router (`MemoryStore`).

use super::*;

fn builtin_app() -> (Shared, Router) {
    let shared = Shared::new(Arc::new(MemoryStore::default())).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    (shared, app)
}

fn problems(r: &Res) -> Vec<String> {
    r.raw()["details"]["problems"]
        .as_array()
        .unwrap_or_else(|| panic!("{}", r.text))
        .iter()
        .map(|p| p.as_str().unwrap().to_string())
        .collect()
}

#[tokio::test]
async fn the_elements_key_edits_numbers_keeps_names_and_warns_on_start() {
    let (shared, app) = builtin_app();
    let path = "/api/v1/admin/config/elements";
    let r = get(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(d["label"], "Hệ số theo hệ");
    let mut v = d["value"].clone();
    assert_eq!(v.as_array().unwrap().len(), 3);
    assert_eq!(v[0]["attack_stat"], "power");

    // Tên hệ chỉ sửa trong world.toml.
    let mut renamed = v.clone();
    renamed[0]["name"] = json!("Lửa");
    let r = call(&app, Method::PUT, path, Some(json!({ "value": renamed }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        problems(&r)[0].starts_with("elements: [id=1].name chỉ sửa được trong world.toml"),
        "{}",
        r.text
    );

    // Thử trước: đổi `start` có cảnh báo, chưa lưu.
    v[0]["attack_mul"] = json!(1.25);
    v[0]["start"] = json!([22, 10, 10, 10]);
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}?dryRun=true"),
        Some(json!({ "value": v, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["applied"], false);
    assert!(
        r.json()["warnings"][0]
            .as_str()
            .unwrap()
            .contains("cả nhân vật đã tạo"),
        "{}",
        r.text
    );
    assert_eq!(shared.cat().element(1).unwrap().attack_mul, 1.0);

    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": v, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["applied"], true);
    let e = shared.cat().element(1).unwrap().clone();
    assert_eq!((e.attack_mul, e.start), (1.25, [22, 10, 10, 10]));
    assert_eq!(e.name, "Hỏa");

    // Ngoài khoảng: 400 kèm câu kiểm.
    v[1]["hp_per_vitality"] = json!(0);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": v }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(r.code(), "config_invalid");
    assert_eq!(problems(&r), ["hệ 2: hp_per_vitality cần 1–1000"]);
}

#[tokio::test]
async fn the_item_groups_key_refuses_dropping_a_group_in_use_and_the_picker_follows() {
    // Bảng rơi của world.toml (chủ game chọn, admin production 12/12) liệt kê từng món, không nhóm nào trỏ tới
    // `[[item_group]]`: cho nhóm đầu bảng rơi cấp 1–20 trỏ tới `nguyen_lieu_1`, nhóm đầu bảng rơi Luyện Ngục đầu trỏ tới
    // `linh_chau`, như world.toml trước 12/12.
    fn point(g: &mut game_core::ground::ChestGroup, key: &str) {
        g.entries.clear();
        g.items.clear();
        g.gear_level = None;
        g.item_group = Some(key.into());
    }
    let mut cat = Catalog::builtin();
    point(&mut cat.drop_bands[0].chests[0].groups[0], "nguyen_lieu_1");
    point(
        &mut cat.luyen_nguc.drop_bands[0].chests[0].groups[0],
        "linh_chau",
    );
    let shared = Shared::new(Arc::new(MemoryStore::default())).with_catalog(cat);
    let app = app_with(shared.clone(), None);
    let path = "/api/v1/admin/config/item_groups";
    let r = get(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["label"], "Nhóm vật phẩm");
    let v = r.json()["value"].clone();

    // Bỏ nhóm Luyện Ngục đang trỏ tới: câu riêng kèm chỗ dùng (cả khi thử trước).
    let mut gone = v.clone();
    gone.as_array_mut()
        .unwrap()
        .retain(|g| g["key"] != "linh_chau");
    for dry in ["?dryRun=true", ""] {
        let r = call(
            &app,
            Method::PUT,
            &format!("{path}{dry}"),
            Some(json!({ "value": gone })),
        )
        .await;
        let p = if dry.is_empty() {
            assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
            problems(&r)
        } else {
            assert_eq!(r.status, StatusCode::OK, "{}", r.text);
            serde_json::from_value(r.json()["problems"].clone()).unwrap()
        };
        assert_eq!(p.len(), 1, "{p:?}");
        assert!(
            p[0].starts_with("item_groups: nhóm linh_chau đang được dùng ở luyen_nguc.drop_bands "),
            "{p:?}"
        );
    }

    // Thêm nhóm: ô chọn (`GET /items/groups`) có ngay.
    let mut added = v.clone();
    added
        .as_array_mut()
        .unwrap()
        .push(json!({ "key": "da_moi", "name": "Đá mới", "items": [1, 2] }));
    let r = call(&app, Method::PUT, path, Some(json!({ "value": added }))).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let groups = get(&app, "/api/v1/admin/items/groups").await.json();
    assert!(
        groups
            .as_array()
            .unwrap()
            .iter()
            .any(|g| g["key"] == "da_moi" && g["items"] == json!([1, 2])),
        "{groups}"
    );

    // Bảng rơi trỏ tới nhóm mới: về mặc định `item_groups` bị chặn bằng câu riêng.
    let mut bands =
        game_core::tuning::Patch::current("drop_bands", &shared.cat(), &Catalog::builtin())
            .unwrap()
            .to_json();
    let g = bands
        .as_array_mut()
        .unwrap()
        .iter_mut()
        .flat_map(|b| b["chests"].as_array_mut().unwrap().iter_mut())
        .flat_map(|c| c["groups"].as_array_mut().unwrap().iter_mut())
        .find(|g| g.get("item_group").is_some())
        .unwrap();
    g["item_group"] = json!("da_moi");
    let r = call(
        &app,
        Method::PUT,
        "/api/v1/admin/config/drop_bands",
        Some(json!({ "value": bands })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let r = call(&app, Method::DELETE, path, None).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        problems(&r)[0].starts_with("item_groups: nhóm da_moi đang được dùng ở drop_band "),
        "{}",
        r.text
    );

    // Món lạ, danh sách rỗng.
    let mut bad = added.clone();
    let last = bad.as_array().unwrap().len() - 1;
    bad[last]["items"] = json!([999_999]);
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": bad.clone() })),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(
        problems(&r),
        ["item_group da_moi: vật phẩm 999999 không có"]
    );
    bad[last]["items"] = json!([]);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": bad }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert!(
        problems(&r).contains(&"item_group da_moi: không có món nào".to_string()),
        "{}",
        r.text
    );
}
