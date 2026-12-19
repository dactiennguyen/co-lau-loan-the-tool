//! Thanh vàng qua router (`MemoryStore`): khoá cấu hình `gold_bar`, lịch sử đổi thưởng, điểm trong trang người chơi.

use super::*;

use game_core::gold_bar::{self, GoldBarRules, Period, Reward};
use game_core::wallet::Currency;

const HOUR: u64 = 3_600_000;
/// 2026-12-09 12:00 giờ Việt Nam (thứ Tư; tuần bắt đầu thứ Hai 2026-12-07).
const NOON: u64 = 1_796_792_400_000;

/// Đặt thanh của nhân vật thành `bar` rồi đổi thưởng lúc `at` như server làm sau trận thắng.
async fn exchange(store: &dyn Store, cat: &Catalog, id: i64, bar: u64, at: u64) -> usize {
    let mut n = 0;
    store
        .gold_bar_exchange(
            id,
            at,
            Box::new(|p, first_day| {
                p.character.gold_bar = bar;
                let today = game_core::welfare::day_of(at);
                let mut out = game_core::action::Outcome::default();
                let done =
                    gold_bar::settle(&cat.gold_bar, &mut p.character, first_day, today, &mut out);
                n = done.len();
                done
            }),
        )
        .await
        .unwrap();
    n
}

#[tokio::test]
async fn the_gold_bar_key_is_read_checked_and_applied() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let app = app_with(shared.clone(), None);
    let path = "/api/v1/admin/config/gold_bar";

    let r = get(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let d = r.json();
    assert_eq!(d["label"], "Thanh vàng");
    assert_eq!(
        d["value"],
        json!({ "points_per_gold": 2, "cap": 10000, "period": "week",
            "first": { "currency": 2, "amount": 10 }, "next": { "currency": 0, "amount": 10000 },
            "via_mail": true })
    );

    // Sai luật: 400 kèm từng lỗi; không đổi gì.
    let bad = json!({ "value": { "points_per_gold": 1001, "cap": 99, "period": "week",
        "first": { "currency": 3, "amount": 10 }, "next": { "currency": 0, "amount": 0 } } });
    let r = call(&app, Method::PUT, path, Some(bad)).await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    assert_eq!(r.code(), "config_invalid");
    let problems: Vec<String> = r.raw()["details"]["problems"]
        .as_array()
        .unwrap()
        .iter()
        .map(|p| p.as_str().unwrap().to_string())
        .collect();
    assert_eq!(
        problems,
        [
            "gold_bar: points_per_gold cần 0–1000",
            "gold_bar: cap cần 100–1000000000",
            "gold_bar: first.currency 3 không có (0 Xu, 1 Xu khóa, 2 Ken)",
            "gold_bar: next.amount cần 1–1000000000",
        ]
    );
    // Kỳ lạ, trường lạ: không đọc được.
    for value in [
        json!({ "points_per_gold": 2, "cap": 10000, "period": "day",
            "first": { "currency": 2, "amount": 10 }, "next": { "currency": 0, "amount": 10000 } }),
        json!({ "points_per_gold": 2, "cap": 10000, "period": "week", "bonus": 1,
            "first": { "currency": 2, "amount": 10 }, "next": { "currency": 0, "amount": 10000 } }),
    ] {
        let r = call(&app, Method::PUT, path, Some(json!({ "value": value }))).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
    }
    assert_eq!(shared.cat().gold_bar, GoldBarRules::default());

    // Áp dụng: có hiệu lực ngay.
    let next = json!({ "points_per_gold": 5, "cap": 100000, "period": "month",
        "first": { "currency": 2, "amount": 20 }, "next": { "currency": 1, "amount": 5000 },
        "via_mail": false });
    let r = call(
        &app,
        Method::PUT,
        path,
        Some(json!({ "value": next, "version": 0, "note": "Tháng" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["applied"], true);
    assert_eq!(
        shared.cat().gold_bar,
        GoldBarRules {
            points_per_gold: 5,
            cap: 100_000,
            period: Period::Month,
            first: Reward {
                currency: Currency::Luong as u8,
                amount: 20
            },
            next: Reward {
                currency: Currency::XuKhoa as u8,
                amount: 5000
            },
            via_mail: false,
        }
    );
    assert_eq!(get(&app, path).await.json()["value"], next);

    // Về mặc định.
    let r = delete(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(shared.cat().gold_bar, GoldBarRules::default());
}

#[tokio::test]
async fn the_gold_bar_key_and_history_follow_the_rewards_group() {
    let app = app();
    let (viewer, _) = roles::as_role(&app, "xem", "admin", None).await;
    let (op, _) = roles::as_role(&app, "vanhanh", "admin", Some(roles::operator())).await;
    let call = |t: &str, m: Method, p: &str, v: Option<Value>| {
        let (t, p) = (t.to_string(), format!("/api/v1/admin{p}"));
        let app = app.clone();
        async move { with_token(&app, m, &p, &t, v).await }
    };
    // Admin thường mới tạo: xem được, không sửa được.
    for p in ["/config/gold_bar", "/gold-bar/history"] {
        let r = call(&viewer, Method::GET, p, None).await;
        assert_eq!(r.status, StatusCode::OK, "{p}: {}", r.text);
    }
    let r = call(&viewer, Method::PUT, "/config/gold_bar", Some(json!({}))).await;
    assert_eq!(roles::need(&r), ["rewards.edit"]);
    // Kiểu Vận hành: không có Phần thưởng.
    let r = call(&op, Method::GET, "/gold-bar/history", None).await;
    assert_eq!(roles::need(&r), ["rewards.view"]);
}

#[tokio::test]
async fn gold_bar_history_is_listed_newest_first_and_filtered() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = shared_with(store.clone());
    let mut cat = (*shared.cat()).clone();
    cat.gold_bar.via_mail = false; // thưởng vào ví để xem ngay ở trang người chơi
    let a = new_player(&*store, &cat, "taikhoan_a", "KiemKhach").await;
    let b = new_player(&*store, &cat, "taikhoan_b", "KimCang").await;
    let app = app_with(shared.clone(), None);
    let path = "/api/v1/admin/gold-bar/history";

    let r = get(&app, path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        r.json(),
        json!({ "items": [], "total": 0, "limit": 20, "offset": 0 })
    );

    // A đổi 2 lần một lúc (lần đầu + lần sau), B đổi 1 lần sau đó một giờ, A đổi thêm 1 lần sau hai giờ.
    assert_eq!(exchange(&*store, &cat, a, 21_500, NOON).await, 2);
    assert_eq!(exchange(&*store, &cat, b, 10_000, NOON + HOUR).await, 1);
    assert_eq!(exchange(&*store, &cat, a, 11_500, NOON + 2 * HOUR).await, 1);

    let d = get(&app, path).await.json();
    assert_eq!(d["total"], 4);
    let rows = d["items"].as_array().unwrap();
    let brief: Vec<(i64, &str, u64, u64, u64)> = rows
        .iter()
        .map(|r| {
            (
                r["characterId"].as_i64().unwrap(),
                r["tier"].as_str().unwrap(),
                r["currency"].as_u64().unwrap(),
                r["before"].as_u64().unwrap(),
                r["after"].as_u64().unwrap(),
            )
        })
        .collect();
    assert_eq!(
        brief,
        [
            (a, "next", 0, 11_500, 1_500),
            (b, "first", 2, 10_000, 0),
            (a, "next", 0, 11_500, 1_500),
            (a, "first", 2, 21_500, 11_500),
        ]
    );
    assert_eq!(
        rows[3],
        json!({ "id": rows[3]["id"], "at": NOON, "username": "taikhoan_a", "characterId": a,
            "name": "KiemKhach", "periodStart": "2026-12-07", "tier": "first", "currency": 2, "amount": 10,
            "cap": 10000, "before": 21500, "after": 11500 })
    );
    // Ví của A: 10 Ken lần đầu, 2 × 10.000 Xu các lần sau; trang người chơi có điểm còn lại của thanh.
    let p = get(&app, &format!("/api/v1/admin/players/{a}"))
        .await
        .json();
    assert_eq!(p["character"]["goldBar"], 1_500, "{p}");
    assert_eq!(p["character"]["luong"], 10);

    let total = |q: String| {
        let app = app.clone();
        async move {
            let r = get(&app, &format!("{path}?{q}")).await;
            assert_eq!(r.status, StatusCode::OK, "{q}: {}", r.text);
            r.json()["total"].as_u64().unwrap()
        }
    };
    assert_eq!(total(format!("characterId={a}")).await, 3);
    assert_eq!(total("name=kim".into()).await, 1);
    assert_eq!(total("name=KIEM".into()).await, 3);
    assert_eq!(total("username=TaiKhoan_b".into()).await, 1);
    assert_eq!(total("username=taikhoan".into()).await, 4);
    assert_eq!(total("username=khac".into()).await, 0);
    // from ≤ at < to.
    assert_eq!(total(format!("from={}", NOON + HOUR)).await, 2);
    assert_eq!(total(format!("to={}", NOON + HOUR)).await, 2);
    assert_eq!(
        total(format!("from={}&to={}", NOON + HOUR, NOON + 2 * HOUR)).await,
        1
    );
    assert_eq!(
        total(format!("characterId={a}&from={}", NOON + HOUR)).await,
        1
    );

    // Trang.
    let d = get(&app, &format!("{path}?limit=1&offset=1")).await.json();
    assert_eq!(
        (d["total"].as_u64(), d["limit"].as_u64()),
        (Some(4), Some(1))
    );
    assert_eq!(d["items"].as_array().unwrap().len(), 1);
    assert_eq!(d["items"][0]["characterId"], b);
    let d = get(&app, &format!("{path}?limit=9999")).await.json();
    assert_eq!(d["limit"], 200);

    // Tham số sai.
    for q in [
        format!("from={}&to={}", NOON, NOON),
        format!("name={}", "a".repeat(51)),
        format!("username={}", "a".repeat(51)),
        "characterId=abc".to_string(),
    ] {
        let r = get(&app, &format!("{path}?{q}")).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{q}: {}", r.text);
    }
}
