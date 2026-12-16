//! Dòng tiền, giá Chợ trời, thông báo hẹn giờ qua router (`MemoryStore`).

use super::*;

use game_core::model::BagItem;
use game_core::wallet::{Currency, MONEY_LUONG, MONEY_XU, MONEY_XU_KHOA};
use game_storage::{BattleRow, ItemRow};

const DAY: u64 = 86_400_000;

fn stats_clock() -> u64 {
    history_clock()
}

fn stats_app(store: Arc<dyn Store>) -> (Router, Shared) {
    let shared = Shared::with_today(store, day)
        .with_catalog(Catalog::builtin())
        .with_clock(stats_clock);
    (app_with(shared.clone(), None), shared)
}

fn money(id: i64, item: u32, qty: i64, source: &str, at: u64) -> ItemRow {
    ItemRow {
        id: 0,
        at,
        character_id: id,
        item_id: item,
        qty,
        source: source.into(),
        roll: 0,
        quality: 0,
        plus: 0,
        element: None,
        locked: None,
        balance_after: 0,
        term: Default::default(),
    }
}

fn battle_xu(id: i64, xu: u64, at: u64) -> BattleRow {
    BattleRow {
        id: 0,
        at,
        character_id: id,
        mob_id: 1,
        spawn: 1,
        map: 1,
        level: 1,
        mob_level: 1,
        result: game_storage::RESULT_WON,
        turns: 1,
        ms: 1,
        exp: 1,
        xu,
        drops: Vec::new(),
        rolled: false,
        drop_percent: 100,
        xu_khoa_percent: 100,
        auto: None,
        pace: None,
    }
}

#[tokio::test]
async fn economy_sums_money_per_day_and_source_and_ranks_players() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = stats_app(store.clone());
    let cat = shared.cat();
    let a = new_player(store.as_ref(), &cat, "kinhte1", "LaiNhieu").await;
    let b = new_player(store.as_ref(), &cat, "kinhte2", "LoNhieu").await;
    let now = stats_clock();
    store
        .history_write(game_storage::HistoryBatch {
            battles: vec![battle_xu(a, 600, now - 1000), battle_xu(a, 400, now - 2000)],
            items: vec![
                money(a, MONEY_XU, 1000, "battle", now - 1000),
                money(a, MONEY_XU, -300, "shop", now - 500),
                money(b, MONEY_XU, 50, "market", now - 2 * DAY),
                money(b, MONEY_XU, -500, "admin", now - 3 * DAY),
                // Ngoài 7 ngày, tiền khác: không tính.
                money(b, MONEY_XU, 99_999, "admin", now - 30 * DAY),
                money(a, MONEY_XU_KHOA, 137, "pickup", now - 1000),
            ],
            ..Default::default()
        })
        .await
        .unwrap();

    let r = get(&app, "/api/v1/admin/stats/economy?days=7").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let e = r.json();
    assert_eq!(e["currency"], "xu");
    assert_eq!(e["name"], "Xu");
    assert_eq!(
        e["totals"],
        json!({ "created": 1050, "destroyed": 800, "net": 250 })
    );
    let daily = e["daily"].as_array().unwrap();
    assert_eq!(daily.len(), 7, "đúng 7 ngày, kể cả ngày không có gì");
    let today = daily.last().unwrap();
    assert_eq!(
        (today["created"].clone(), today["destroyed"].clone()),
        (json!(1000), json!(300))
    );
    assert_eq!(today["battleXu"], 1000, "Xu thưởng theo bảng trận");
    assert_eq!(daily[0]["created"], 0);
    let sources: Vec<&str> = e["bySource"]
        .as_array()
        .unwrap()
        .iter()
        .map(|s| s["source"].as_str().unwrap())
        .collect();
    assert_eq!(
        sources,
        ["battle", "admin", "shop", "market"],
        "nhiều nhất trước"
    );
    assert_eq!(e["dailyBySource"].as_array().unwrap().len(), 4);
    assert_eq!(e["gainers"][0]["characterId"], a);
    assert_eq!(e["gainers"][0]["name"], "LaiNhieu");
    assert_eq!(e["gainers"][0]["net"], 700);
    assert_eq!(e["losers"][0]["name"], "LoNhieu");
    assert_eq!(e["losers"][0]["net"], -450);
    assert_eq!(e["gainers"].as_array().unwrap().len(), 1, "chỉ người lãi");

    let e = get(&app, "/api/v1/admin/stats/economy?days=7&currency=xuKhoa")
        .await
        .json();
    assert_eq!(e["item"], MONEY_XU_KHOA);
    assert_eq!(e["totals"]["created"], 137);
    assert!(
        e["daily"][6]["battleXu"].is_null(),
        "chỉ Xu có Xu thưởng trận"
    );
    let e = get(&app, "/api/v1/admin/stats/economy?days=60&currency=42")
        .await
        .json();
    assert_eq!(e["item"], MONEY_LUONG);
    assert_eq!(e["totals"]["net"], 0);
    let e = get(&app, "/api/v1/admin/stats/economy?days=60")
        .await
        .json();
    assert_eq!(
        e["totals"]["created"],
        1050 + 99_999,
        "60 ngày thì có dòng cũ"
    );

    for bad in ["currency=vang", "days=0", "days=61", "top=0", "top=101"] {
        let r = get(&app, &format!("/api/v1/admin/stats/economy?{bad}")).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{bad}: {}", r.text);
        assert_eq!(r.code(), "invalid", "{bad}");
    }
    assert!(get(&app, "/api/v1/admin/stats/economy?currency=vang")
        .await
        .error()
        .contains("vang"));
}

/// Trận của `id` lúc `at` với kết quả và EXP (âm là EXP mất).
fn fight(id: i64, result: u8, exp: i64, at: u64) -> BattleRow {
    BattleRow {
        result,
        exp,
        ..battle_xu(id, 0, at)
    }
}

#[tokio::test]
async fn earnings_split_money_and_items_per_hour_or_day_from_vietnam_midnight() {
    use game_storage::{RESULT_LOST, RESULT_WON};
    const HOUR: u64 = 3_600_000;
    const VN: u64 = 7 * HOUR;
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = stats_app(store.clone());
    let cat = shared.cat();
    let a = new_player(store.as_ref(), &cat, "thunhap1", "ThuNhap").await;
    let b = new_player(store.as_ref(), &cat, "thunhap2", "NguoiKhac").await;
    let now = stats_clock();
    // Nửa đêm hôm nay giờ Việt Nam (đồng hồ test là 15:00 giờ Việt Nam).
    let today = (now + VN) / DAY * DAY - VN;
    assert_eq!(now - today, 15 * HOUR);
    let mut gear = cat
        .items
        .iter()
        .map(|i| i.id)
        .filter(|&i| game_core::wallet::Currency::of_item(i).is_none());
    let (x, y) = (gear.next().unwrap(), gear.next().unwrap());
    store
        .history_write(game_storage::HistoryBatch {
            battles: vec![
                fight(a, RESULT_WON, 100, now - 1000),
                fight(a, RESULT_LOST, -40, now - 2000),
                fight(a, game_storage::RESULT_FLED, 0, now - 3000),
                fight(a, RESULT_WON, 9, today - 1),
                fight(b, RESULT_WON, 5000, now - 1000),
            ],
            items: vec![
                money(a, MONEY_XU, 1000, "battle", now - 1000),
                money(a, MONEY_XU, -300, "shop", now - 500),
                money(a, MONEY_XU_KHOA, 137, "pickup", today + HOUR),
                // Đúng nửa đêm: hôm nay; trước 1 ms: hôm qua.
                money(a, MONEY_LUONG, 5, "admin", today),
                money(a, MONEY_XU, 777, "quest", today - 1),
                money(a, x, 3, "pickup", now - 4000),
                money(a, y, 2, "battle", now - 4000),
                money(a, x, -1, "smith", now - 3000),
                money(b, MONEY_XU, 50_000, "market", now - 1000),
            ],
            ..Default::default()
        })
        .await
        .unwrap();
    let path = format!("/api/v1/admin/players/{a}/earnings");

    // Mặc định: hôm nay, theo giờ.
    let r = get(&app, &path).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let e = r.json();
    assert_eq!(
        (e["from"].clone(), e["to"].clone()),
        (json!(today), json!(today + DAY))
    );
    assert_eq!(e["bucket"], "hour");
    assert_eq!(e["keepDays"], 60);
    let t = &e["totals"];
    assert_eq!(
        t["xu"],
        json!({ "created": 1000, "destroyed": 300, "net": 700 })
    );
    assert_eq!(t["xuKhoa"]["created"], 137);
    assert_eq!(t["luong"]["net"], 5);
    assert_eq!(
        (t["itemsIn"].clone(), t["itemsOut"].clone()),
        (json!(5), json!(1))
    );
    assert_eq!(
        (
            t["battles"].clone(),
            t["won"].clone(),
            t["expGained"].clone(),
            t["expLost"].clone()
        ),
        (json!(3), json!(1), json!(100), json!(40)),
        "chỉ trận của người này, hôm nay"
    );
    let rows = e["rows"].as_array().unwrap();
    assert_eq!(rows.len(), 24, "mỗi giờ một dòng, kể cả giờ trống");
    assert_eq!(rows[0]["start"], today);
    assert!(rows[0]["label"].as_str().unwrap().ends_with(" 00:00"));
    assert_eq!(rows[0]["luong"]["created"], 5);
    assert_eq!(rows[1]["xuKhoa"]["created"], 137);
    assert_eq!(rows[14]["xu"]["net"], 700);
    assert_eq!(
        (rows[14]["battles"].clone(), rows[14]["itemsIn"].clone()),
        (json!(3), json!(5))
    );
    assert_eq!(rows[14]["start"], today + 14 * HOUR);
    assert_eq!(rows[15]["xu"]["created"], 0);
    let sources: Vec<&str> = e["bySource"]
        .as_array()
        .unwrap()
        .iter()
        .map(|s| s["source"].as_str().unwrap())
        .collect();
    assert_eq!(sources, ["battle", "shop", "pickup", "admin", "smith"]);
    assert_eq!(e["bySource"][2]["itemsIn"], 3);
    assert_eq!(e["bySource"][4]["itemsOut"], 1);
    assert_eq!(e["topItems"][0]["item"], x);
    assert_eq!(e["topItems"][0]["qty"], 3);
    assert_eq!(e["topItems"][0]["name"], cat.item_name(x));
    assert_eq!(e["topItems"][1]["qty"], 2);
    assert_eq!(
        e["topItems"].as_array().unwrap().len(),
        2,
        "tiền không vào món"
    );

    // Hôm qua: dòng 1 ms trước nửa đêm ở giờ 23.
    let e = get(&app, &format!("{path}?from={}&to={today}", today - DAY))
        .await
        .json();
    let rows = e["rows"].as_array().unwrap();
    assert_eq!(rows.len(), 24);
    assert!(rows[23]["label"].as_str().unwrap().ends_with(" 23:00"));
    assert_eq!(rows[23]["xu"]["created"], 777);
    assert_eq!(e["totals"]["expGained"], 9);
    assert!(
        e["totals"]["luong"]["created"] == 0,
        "dòng đúng nửa đêm thuộc hôm nay"
    );

    // 7 ngày: theo ngày, ô ngày bắt đầu lúc nửa đêm giờ Việt Nam.
    let e = get(
        &app,
        &format!("{path}?from={}&to={}", today - 6 * DAY, today + DAY),
    )
    .await
    .json();
    assert_eq!(e["bucket"], "day");
    let rows = e["rows"].as_array().unwrap();
    assert_eq!(rows.len(), 7);
    assert_eq!(rows[6]["start"], today);
    assert_eq!(rows[5]["start"], today - DAY);
    assert_eq!(rows[6]["xu"]["created"], 1000);
    assert_eq!(rows[5]["xu"]["created"], 777);
    assert_eq!(rows[6]["luong"]["created"], 5);
    assert_eq!(rows[0]["xu"]["created"], 0);
    assert_eq!(e["totals"]["battles"], 4);
    let label = rows[6]["label"].as_str().unwrap();
    assert_eq!(label.len(), 10, "{label}");
    assert!(
        get(&app, &format!("{path}?from={}&to={today}", today - DAY))
            .await
            .json()["rows"][0]["label"]
            .as_str()
            .unwrap()
            .starts_with(&format!("{} ", e["rows"][5]["label"].as_str().unwrap()))
    );

    // Đúng 2 ngày vẫn theo giờ, dài hơn thì theo ngày.
    let e = get(
        &app,
        &format!("{path}?from={}&to={}", today - DAY, today + DAY),
    )
    .await
    .json();
    assert_eq!(
        (e["bucket"].clone(), e["rows"].as_array().unwrap().len()),
        (json!("hour"), 48)
    );
    let e = get(
        &app,
        &format!("{path}?from={}&to={}", today - DAY - 1, today + DAY),
    )
    .await
    .json();
    assert_eq!(
        (e["bucket"].clone(), e["rows"].as_array().unwrap().len()),
        (json!("day"), 3)
    );
    // Chỉ `from`: một ngày.
    let e = get(&app, &format!("{path}?from={}", now - HOUR))
        .await
        .json();
    assert_eq!(e["to"], now - HOUR + DAY);

    // Khoảng sai.
    for (q, why) in [
        (format!("from={now}&to={now}"), "from_before_to"),
        (format!("from={now}&to={}", now - 1), "from_before_to"),
        (format!("from={}&to={now}", now - 61 * DAY), "history_range"),
        (
            format!("from={}&to={}", now - DAY, now + 60 * DAY),
            "history_range",
        ),
    ] {
        let r = get(&app, &format!("{path}?{q}")).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{q}: {}", r.text);
        assert_eq!(r.code(), "invalid", "{q}");
        if why == "history_range" {
            assert!(r.error().contains("60 ngày"), "{q}: {}", r.text);
        }
    }
    assert_eq!(
        get(&app, &format!("{path}?from={}&to={now}", now - 60 * DAY))
            .await
            .status,
        StatusCode::OK,
        "đúng 60 ngày được"
    );
    assert_eq!(
        get(&app, "/api/v1/admin/players/999999/earnings")
            .await
            .status,
        StatusCode::NOT_FOUND
    );

    // Cần quyền Nhật ký như lịch sử đồ.
    use game_core::admin::perms::{Perm, PermSet};
    let watch = [Perm::WatchView]
        .into_iter()
        .collect::<PermSet>()
        .with_views();
    let (t, _) = roles::as_role(&app, "chixem", "admin", Some(watch)).await;
    let r = with_token(&app, Method::GET, &path, &t, None).await;
    assert_eq!(roles::need(&r), ["logs.view"]);
}

/// Cho `id` nhiều Xu và `n` món `item` (mỗi ô một cái, không khoá).
async fn stock(store: &dyn Store, id: i64, item: u32, n: u8) {
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.xu = 10_000_000;
                p.bag.clear();
                for slot in 0..n {
                    p.bag.push(BagItem {
                        slot,
                        item_id: item,
                        qty: 1,
                        ..Default::default()
                    });
                }
            }),
        )
        .await
        .unwrap();
}

/// Đăng bán ô `slot` của `seller` bằng `currency` rồi `buyer` mua, lúc `at`.
#[allow(clippy::too_many_arguments)]
async fn sell_in(
    store: &dyn Store,
    cat: &Catalog,
    seller: i64,
    buyer: i64,
    slot: u8,
    price: u64,
    currency: Currency,
    at: u64,
) {
    let listed = store
        .market_list(cat, seller, slot, 1, price, currency, at - 1000)
        .await
        .unwrap()
        .unwrap();
    store
        .market_buy(cat, buyer, listed.listing.id, at, game_i18n::translate_vi())
        .await
        .unwrap()
        .unwrap();
}

/// Đăng bán bằng Xu rồi mua.
async fn sell(
    store: &dyn Store,
    cat: &Catalog,
    seller: i64,
    buyer: i64,
    slot: u8,
    price: u64,
    at: u64,
) {
    sell_in(store, cat, seller, buyer, slot, price, Currency::Xu, at).await;
}

#[tokio::test]
async fn market_prices_flag_cheap_sales_and_repeated_pairs() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = stats_app(store.clone());
    let cat = shared.cat();
    let item = cat
        .items
        .iter()
        .find(|i| i.id > 42 && cat.max_durability(i.id) == 0)
        .unwrap()
        .id;
    let s = new_player(store.as_ref(), &cat, "chotroi1", "NguoiBan").await;
    let b = new_player(store.as_ref(), &cat, "chotroi2", "NguoiMua").await;
    let c = new_player(store.as_ref(), &cat, "chotroi3", "NguoiKhac").await;
    stock(store.as_ref(), s, item, 7).await;
    stock(store.as_ref(), b, item, 0).await;
    stock(store.as_ref(), c, item, 0).await;
    let now = stats_clock();
    for (slot, buyer, price, ago) in [
        (0, b, 10_000, 3 * DAY),
        (1, b, 11_000, 2 * DAY),
        (2, b, 9_000, DAY),
        (3, b, 1_000, 5_000),
        (4, c, 10_000, 4_000),
    ] {
        sell(store.as_ref(), &cat, s, buyer, slot, price, now - ago).await;
    }
    // Một lần đăng chưa bán.
    store
        .market_list(&cat, s, 5, 1, 50_000, Currency::Xu, now - 100)
        .await
        .unwrap()
        .unwrap();
    // Một lần bán bằng Ken (200 Ken): không lẫn vào giá Xu, có bảng riêng với `currency=luong`.
    store
        .update_player(b, Box::new(|p| p.character.luong = 1_000))
        .await
        .unwrap();
    sell_in(
        store.as_ref(),
        &cat,
        s,
        b,
        6,
        200,
        Currency::Luong,
        now - 3_000,
    )
    .await;

    let r = get(
        &app,
        &format!("/api/v1/admin/stats/market?days=7&item={item}"),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let m = r.json();
    assert_eq!(
        (m["sales"].clone(), m["currency"].clone()),
        (json!(5), json!("xu"))
    );
    assert_eq!(m["items"][0]["item"], item);
    assert_eq!(m["items"][0]["sales"], 5);
    assert_eq!(m["items"][0]["listings"], 6);
    assert_eq!(m["items"][0]["median"], 10_000.0);
    assert_eq!(m["items"][0]["min"], 1_000.0);
    assert_eq!(m["items"][0]["avg"], 8_200.0);
    let d = &m["detail"];
    assert_eq!(d["daily"].as_array().unwrap().len(), 7);
    let today = d["daily"].as_array().unwrap().last().unwrap().clone();
    assert_eq!(today["sold"], 2);
    assert_eq!(today["listings"], 3, "3 lần đăng hôm nay");
    assert_eq!(d["recent"][0]["buyer"], "NguoiKhac", "mới nhất trước");
    assert_eq!(d["recent"][0]["seller"], "NguoiBan");
    assert_eq!(d["recent"][1]["unit"], 1_000.0);
    let sus = m["suspicious"].as_array().unwrap();
    assert_eq!(sus.len(), 1, "{sus:?}");
    assert_eq!(sus[0]["price"], 1_000);
    assert_eq!(sus[0]["median"], 10_000.0);
    assert_eq!(sus[0]["ratio"], 0.1);
    assert_eq!(m["pairs"].as_array().unwrap().len(), 1);
    assert_eq!(m["pairs"][0]["buyerId"], b);
    assert_eq!(m["pairs"][0]["trades"], 4);
    assert_eq!(m["pairs"][0]["total"], 31_000);

    // Ngưỡng: rẻ dưới 95% thì cả 9.000 cũng đáng ngờ; cặp từ 5 lần thì không còn cặp nào.
    let m = get(
        &app,
        "/api/v1/admin/stats/market?days=7&low=95&high=105&pairMin=5",
    )
    .await
    .json();
    assert_eq!(
        m["suspicious"].as_array().unwrap().len(),
        3,
        "1.000, 9.000, 11.000"
    );
    assert_eq!(m["suspicious"][0]["price"], 1_000, "lệch nhiều nhất trước");
    assert!(m["pairs"].as_array().unwrap().is_empty());
    assert!(m["detail"].is_null());
    // Nhóm ít hơn minSales lần bán thì không so.
    let m = get(&app, "/api/v1/admin/stats/market?days=7&minSales=6")
        .await
        .json();
    assert!(m["suspicious"].as_array().unwrap().is_empty());
    // 1 ngày: chỉ hai lần bán hôm nay.
    let m = get(&app, "/api/v1/admin/stats/market?days=1").await.json();
    assert_eq!(m["sales"], 2);
    // Giá Ken: chỉ lần bán bằng Ken.
    let m = get(&app, "/api/v1/admin/stats/market?days=7&currency=luong")
        .await
        .json();
    assert_eq!(
        (m["sales"].clone(), m["currency"].clone()),
        (json!(1), json!("luong"))
    );
    assert_eq!(m["items"][0]["median"], 200.0);
    assert_eq!(m["items"][0]["listings"], 1);
    assert!(m["suspicious"].as_array().unwrap().is_empty());

    for bad in [
        "days=0",
        "days=91",
        "low=0",
        "high=100",
        "pairMin=1",
        "minSales=0",
        "item=999999",
        "currency=xuKhoa",
        "currency=vang",
    ] {
        let r = get(&app, &format!("/api/v1/admin/stats/market?{bad}")).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{bad}: {}", r.text);
    }
}

#[tokio::test]
async fn scheduled_announcements_crud_fire_once_and_survive_restart() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = stats_app(store.clone());
    let now = stats_clock();
    let path = "/api/v1/admin/scheduled-announcements";

    let r = post(
        &app,
        path,
        json!({ "text": "  Bảo trì\nlúc 22:00 ", "startMs": now, "repeat": "every", "everyMins": 30,
                "mailTitle": "Thông báo bảo trì" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let a = r.json();
    let id = a["id"].as_u64().unwrap();
    assert_eq!(
        a["text"], "Bảo trì lúc 22:00",
        "làm sạch như tin của server"
    );
    assert_eq!(a["status"], "waiting");
    assert_eq!(a["nextAt"], now, "tới giờ ngay");
    assert_eq!(a["createdBy"], ADMIN);

    for (body, want) in [
        (
            json!({ "text": " ", "startMs": now, "repeat": "once" }),
            "Cần nội dung thông báo",
        ),
        (
            json!({ "text": "a", "startMs": now - DAY, "repeat": "once" }),
            "Giờ gửi đã qua",
        ),
        (
            json!({ "text": "a", "startMs": now, "repeat": "every", "everyMins": 1 }),
            "Lặp mỗi 5–10080 phút",
        ),
        (
            json!({ "text": "a", "startMs": now, "repeat": "daily", "dailyAt": "25:00" }),
            "Giờ hằng ngày cần dạng HH:MM (00:00–23:59)",
        ),
        (
            json!({ "text": "a", "startMs": now, "repeat": "daily" }),
            "Cách lặp cần once, every (kèm everyMins) hay daily (kèm dailyAt)",
        ),
        (
            json!({ "text": "a", "startMs": now, "endMs": now + DAY, "repeat": "once" }),
            "Thông báo một lần không có giờ kết thúc",
        ),
        (
            json!({ "text": "a", "startMs": now, "endMs": now, "repeat": "every", "everyMins": 60 }),
            "Giờ kết thúc phải sau giờ bắt đầu",
        ),
        (
            json!({ "text": "a", "startMs": now, "repeat": "once", "mailTitle": "  " }),
            "Cần tiêu đề thư",
        ),
    ] {
        let r = post(&app, path, body.clone()).await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{body}: {}", r.text);
        assert_eq!(r.error(), want, "{body}");
    }
    let r = post(
        &app,
        path,
        json!({ "text": "a", "startMs": now, "repeat": "once", "x": 1 }),
    )
    .await;
    assert_eq!(r.code(), "bad_request", "trường lạ");

    // Server tới mốc: gửi một lần (không ai online), thư gửi nền; lần xem sau không gửi lại.
    assert_eq!(
        game_server::fire_announcements(&shared, now + 1000).await,
        1
    );
    assert_eq!(
        game_server::fire_announcements(&shared, now + 2000).await,
        0
    );
    // Khởi động lại trên cùng store: vẫn không gửi lại mốc đó; mốc sau (30 phút) thì gửi.
    let again = Shared::with_today(store.clone(), day).with_catalog(Catalog::builtin());
    assert_eq!(
        game_server::fire_announcements(&again, now + 5_000).await,
        0
    );
    assert_eq!(
        game_server::fire_announcements(&again, now + 30 * 60_000).await,
        1
    );
    let a = get(&app, path).await.json()["items"][0].clone();
    assert_eq!(a["sentCount"], 2);
    assert_eq!(a["lastSlot"], now + 30 * 60_000);
    assert!(a["mailedAt"].is_u64(), "thư gửi một lần ở lần đầu");

    // Tắt thì không gửi; gửi tay vẫn được.
    let r = post(&app, &format!("{path}/{id}/disable"), json!({})).await;
    assert_eq!(r.json()["status"], "off");
    assert_eq!(
        game_server::fire_announcements(&shared, now + 60 * 60_000).await,
        0
    );
    let r = post(&app, &format!("{path}/{id}/send"), json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["recipients"], 0);
    assert_eq!(r.json()["mailing"], false, "đã gửi thư rồi");
    assert_eq!(r.json()["announcement"]["sentCount"], 3);
    let r = post(&app, &format!("{path}/{id}/enable"), json!({})).await;
    assert_eq!(r.json()["status"], "waiting");

    // Sửa: đổi sang hằng ngày lúc 20:30.
    let r = call(
        &app,
        Method::PUT,
        &format!("{path}/{id}"),
        Some(json!({ "text": "Tối nay 20:30 có boss", "startMs": now, "repeat": "daily", "dailyAt": "20:30" })),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["dailyAt"], "20:30");
    assert!(r.json()["mailTitle"].is_null());
    assert_eq!(
        call(
            &app,
            Method::PUT,
            &format!("{path}/999"),
            Some(json!({ "text": "a", "startMs": now, "repeat": "once" }))
        )
        .await
        .status,
        StatusCode::NOT_FOUND
    );

    // Lịch sử thao tác có lệnh của quản trị viên và lần gửi của server.
    let logs = get(
        &app,
        &format!("/api/v1/admin/logs?target=announcement:{id}&limit=50"),
    )
    .await
    .json();
    let actions: Vec<(String, String)> = logs["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|l| {
            (
                l["actor"].as_str().unwrap().into(),
                l["action"].as_str().unwrap().into(),
            )
        })
        .collect();
    for want in [
        (ADMIN, "announcement.create"),
        ("system", "announcement.fire"),
        (ADMIN, "announcement.disable"),
        (ADMIN, "announcement.send"),
        (ADMIN, "announcement.enable"),
        (ADMIN, "announcement.edit"),
    ] {
        assert!(
            actions.iter().any(|(a, b)| a == want.0 && b == want.1),
            "{want:?} trong {actions:?}"
        );
    }

    let r = call(&app, Method::DELETE, &format!("{path}/{id}"), None).await;
    assert_eq!(r.json()["deleted"], true);
    assert!(get(&app, path).await.json()["items"]
        .as_array()
        .unwrap()
        .is_empty());
    assert_eq!(
        call(&app, Method::DELETE, &format!("{path}/{id}"), None)
            .await
            .status,
        StatusCode::NOT_FOUND
    );
}
