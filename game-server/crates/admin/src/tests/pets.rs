//! Khoá cấu hình `pets` (dòng chỉ số gốc của thú cưng) qua router (`MemoryStore`).

use super::*;

#[tokio::test]
async fn the_pets_key_edits_base_lines_warns_and_checks() {
    let shared = Shared::new(Arc::new(MemoryStore::default())).with_catalog(Catalog::builtin());
    let app = app_with(shared.clone(), None);
    let path = "/api/v1/admin/config/pets";
    let r = get(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(d["label"], "Thú cưng");
    let mut v = d["value"].clone();
    assert_eq!(v.as_array().unwrap().len(), 11); // 423–425, 733 Kim Thiềm, 798 Hồ Ly, 833–836, 627, 630
    assert_eq!(v[0]["id"], 423);

    // Thử trước: cảnh báo thú đã có đổi theo, chưa lưu.
    v[0]["lines"] = json!([{ "stat": "hp_pct", "value": 6 }]);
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
            .starts_with("pets: thú 423"),
        "{}",
        r.text
    );
    let slime = |s: &Shared| s.cat().item(423).unwrap().equip.clone().unwrap();
    assert_eq!((slime(&shared).hp_pct, slime(&shared).absorb), (3, 2));

    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": v, "version": 0 })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["applied"], true);
    assert_eq!((slime(&shared).hp_pct, slime(&shared).absorb), (6, 0));

    // Số ngoài khoảng: 400 kèm câu kiểm.
    v[1]["lines"] = json!([{ "stat": "pierce", "value": 200 }]);
    let r = call(&app, Method::PUT, path, Some(json!({ "value": v }))).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(r.code(), "config_invalid");
    assert_eq!(
        r.raw()["details"]["problems"],
        json!(["pets: thú 424 dòng pierce cần 1–100"])
    );
}
