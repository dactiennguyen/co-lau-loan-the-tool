//! Hoàn đồ từ lịch sử và cảnh báo bất thường qua router (`MemoryStore`).

use super::*;

use game_core::history::{
    Action, ActionItem, ActionKind, ActionResult, LoginChannel, LoginResult, Spent,
};
use game_core::mail::send::{Attach, Draft};
use game_core::model::BagItem;
use game_core::wallet::MONEY_XU;
use game_storage::{ActionRow, HistoryBatch, ItemRow, LoginRow};

const HOUR: u64 = 3_600_000;

fn now() -> u64 {
    history_clock()
}

fn app_of(store: Arc<dyn Store>, cat: Catalog) -> (Router, Shared) {
    let shared = Shared::with_today(store, day)
        .with_catalog(cat)
        .with_clock(now);
    (app_with(shared.clone(), None), shared)
}

#[allow(clippy::too_many_arguments)]
fn item_row(id: i64, item: u32, qty: i64, source: &str, at: u64) -> ItemRow {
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
        element: Some(0),
        locked: Some(true),
        balance_after: 0,
        term: Default::default(),
        gems: Default::default(),
    }
}

fn action(id: i64, at: u64, a: Action) -> ActionRow {
    ActionRow {
        id: 0,
        at,
        character_id: id,
        name: String::new(),
        action: a,
    }
}

/// Nâng Nhẫn Trơn +9 hỏng không Bùa: về +8 (mã bốc 77, khoá), tốn 3 Đá cấp 1 và 2 000 Xu.
fn downgrade() -> Action {
    Action {
        result: ActionResult::Downgraded,
        slot: Some(0),
        quality: 1,
        item_roll: 77,
        item_locked: true,
        element_before: 2,
        element_after: 2,
        plus_before: 9,
        plus_after: 8,
        rate: Some(10),
        roll: Some(50),
        spent: Spent::of(game_core::wallet::Currency::Xu, 2_000),
        materials: vec![ActionItem::plain(411, 3)],
        ..Action::new(ActionKind::Upgrade, 306)
    }
}

async fn restore(app: &Router, id: i64, v: Value) -> Res {
    post(app, &format!("/api/v1/admin/players/{id}/restore"), v).await
}

#[tokio::test]
async fn an_item_row_is_restored_once_by_mail_with_the_same_item() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = app_of(store.clone(), Catalog::builtin());
    let cat = shared.cat();
    let a = new_player(store.as_ref(), &cat, "hoando1", "HoanMot").await;
    let b = new_player(store.as_ref(), &cat, "hoando2", "HoanHai").await;
    let t = now() - HOUR;
    store
        .history_write(HistoryBatch {
            items: vec![
                ItemRow {
                    roll: 1234,
                    quality: 2,
                    plus: 7,
                    element: Some(4),
                    locked: Some(false),
                    ..item_row(a, 306, -1, "discard", t)
                },
                item_row(a, 306, 1, "pickup", t),
                item_row(b, MONEY_XU, -5_000, "shop", t),
            ],
            ..Default::default()
        })
        .await
        .unwrap();
    let r = get(&app, &format!("/api/v1/admin/players/{a}/items")).await;
    let rows = r.json()["items"].as_array().unwrap().clone();
    let lost = rows.iter().find(|r| r["qty"] == -1).unwrap();
    let gained = rows.iter().find(|r| r["qty"] == 1).unwrap();
    assert_eq!(
        (lost["element"].clone(), lost["locked"].clone()),
        (json!(4), json!(false))
    );
    assert_eq!(lost["restored"], Value::Null);
    let lost_id = lost["id"].as_u64().unwrap();

    // Thử trước: không cần lý do, không gửi, không ghi lịch sử.
    let r = restore(
        &app,
        a,
        json!({ "source": "item", "rowId": lost_id, "dryRun": true }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(p["dryRun"], true);
    assert_eq!(p["exact"], true);
    assert_eq!(p["mailId"], Value::Null);
    let it = &p["items"][0];
    assert_eq!(
        (
            it["item"].clone(),
            it["qty"].clone(),
            it["plus"].clone(),
            it["quality"].clone(),
            it["element"].clone()
        ),
        (json!(306), json!(1), json!(7), json!(2), json!(4))
    );
    assert_eq!(
        (it["roll"].clone(), it["locked"].clone()),
        (json!(1234), json!(false))
    );
    assert_eq!(it["durability"], cat.max_durability(306));
    assert!(store.mails(a, 50).await.unwrap().is_empty());

    // Luật.
    let r = restore(&app, a, json!({ "source": "item", "rowId": lost_id })).await;
    assert_eq!(
        (r.status, r.error().as_str()),
        (StatusCode::BAD_REQUEST, "Cần lý do hoàn")
    );
    let gid = gained["id"].as_u64().unwrap();
    let r = restore(
        &app,
        a,
        json!({ "source": "item", "rowId": gid, "reason": "x" }),
    )
    .await;
    assert_eq!(r.error(), "Dòng này là nhận đồ, không có gì để hoàn");
    let r = restore(
        &app,
        b,
        json!({ "source": "item", "rowId": lost_id, "reason": "x" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND, "dòng của người khác");
    let r = restore(
        &app,
        a,
        json!({ "source": "kho", "rowId": lost_id, "reason": "x" }),
    )
    .await;
    assert_eq!(r.error(), "source không có: kho (item, action)");

    // Gửi thật: thư Hệ Thống có đúng món.
    let r = restore(
        &app,
        a,
        json!({ "source": "item", "rowId": lost_id, "reason": "Lỗi vứt nhầm" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let mail_id = r.json()["mailId"].as_u64().unwrap();
    let mails = store.mails(a, 50).await.unwrap();
    assert_eq!(mails.len(), 1);
    let m = &mails[0];
    assert_eq!(m.id, mail_id);
    assert_eq!(m.title, "Hoàn trả vật phẩm");
    assert!(m.body.contains("Lý do: Lỗi vứt nhầm"), "{}", m.body);
    let mi = m.items[0];
    assert_eq!(
        (
            mi.item_id,
            mi.qty,
            mi.plus,
            mi.quality,
            mi.element,
            mi.roll,
            mi.locked,
            mi.durability
        ),
        (306, 1, 7, 2, 4, 1234, false, cat.max_durability(306))
    );

    // Lần hai: 409, không thêm thư.
    let r = restore(
        &app,
        a,
        json!({ "source": "item", "rowId": lost_id, "reason": "lại" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT);
    assert_eq!(r.code(), "conflict");
    assert!(
        r.error().starts_with("Dòng này đã hoàn lúc "),
        "{}",
        r.error()
    );
    assert!(r.error().ends_with(&format!("({ADMIN})")), "{}", r.error());
    assert_eq!(store.mails(a, 50).await.unwrap().len(), 1);
    // Thử trước cũng báo đã hoàn.
    let r = restore(
        &app,
        a,
        json!({ "source": "item", "rowId": lost_id, "dryRun": true }),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT);

    // Bảng lịch sử hiện đã hoàn.
    let r = get(&app, &format!("/api/v1/admin/players/{a}/items")).await;
    let lost = r.json()["items"]
        .as_array()
        .unwrap()
        .iter()
        .find(|r| r["qty"] == -1)
        .cloned()
        .unwrap();
    assert_eq!(lost["restored"]["actor"], ADMIN);
    assert_eq!(lost["restored"]["reason"], "Lỗi vứt nhầm");
    assert_eq!(lost["restored"]["mailId"], mail_id);

    assert_eq!(r.json()["items"].as_array().unwrap().len(), 2);

    // Tiền mất: gửi lại đúng số tiền.
    let r = get(&app, &format!("/api/v1/admin/players/{b}/items")).await;
    let row = r.json()["items"][0]["id"].as_u64().unwrap();
    let r = restore(
        &app,
        b,
        json!({ "source": "item", "rowId": row, "reason": "Hoàn phí" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (r.json()["xu"].clone(), r.json()["items"].clone()),
        (json!(5_000), json!([]))
    );
    assert_eq!(store.mails(b, 50).await.unwrap()[0].xu, 5_000);

    // Lịch sử thao tác: lần gửi, lần bị từ chối (thử trước thì không).
    let r = get(&app, "/api/v1/admin/logs?action=player.restore").await;
    let logs = r.json()["items"].as_array().unwrap().clone();
    assert_eq!(logs.len(), 7, "{logs:?}");
    let ok: Vec<&Value> = logs.iter().filter(|l| l["ok"] == true).collect();
    assert_eq!(ok.len(), 2);
    let first = ok.last().unwrap();
    assert_eq!(first["target"], format!("character:{a}"));
    assert_eq!(first["request"]["rowId"], lost_id);
    assert_eq!(first["request"]["reason"], "Lỗi vứt nhầm");
    assert_eq!(first["result"]["items"][0]["roll"], 1234);
}

#[tokio::test]
async fn a_loss_from_smithing_is_restored_only_from_its_action_row() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = app_of(store.clone(), Catalog::builtin());
    let a = new_player(store.as_ref(), &shared.cat(), "hoando9", "HoanChin").await;
    let t = now() - HOUR;
    store
        .history_write(HistoryBatch {
            items: vec![
                item_row(a, 411, -3, "smith", t),
                item_row(a, MONEY_XU, -9_000, "open", t),
            ],
            ..Default::default()
        })
        .await
        .unwrap();
    let r = get(&app, &format!("/api/v1/admin/players/{a}/items")).await;
    for row in r.json()["items"].as_array().unwrap() {
        let id = row["id"].as_u64().unwrap();
        let r = restore(
            &app,
            a,
            json!({ "source": "item", "rowId": id, "reason": "Đập hỏng", "dryRun": true }),
        )
        .await;
        assert_eq!(r.status, StatusCode::BAD_REQUEST, "{}", r.text);
        assert!(r.text.contains("tab Đập, mở"), "{}", r.text);
    }
    assert!(store.mails(a, 50).await.unwrap().is_empty());
}

#[tokio::test]
async fn a_downgrade_is_restored_at_the_old_plus_and_the_row_is_tagged() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = app_of(store.clone(), Catalog::builtin());
    let cat = shared.cat();
    let a = new_player(store.as_ref(), &cat, "hoando3", "HoanBa").await;
    // Món đã tụt còn trong túi.
    store
        .update_player(
            a,
            Box::new(|p| {
                p.bag = vec![BagItem {
                    slot: 4,
                    item_id: 306,
                    qty: 1,
                    plus: 8,
                    quality: 1,
                    element: 2,
                    roll: 77,
                    locked: true,
                    durability: 10,
                    term: Default::default(),
                    gems: Default::default(),
                }];
            }),
        )
        .await
        .unwrap();
    let ok = Action {
        result: ActionResult::Success,
        plus_after: 10,
        ..downgrade()
    };
    store
        .history_write(HistoryBatch {
            actions: vec![
                action(a, now() - 2 * HOUR, ok),
                action(a, now() - HOUR, downgrade()),
            ],
            ..Default::default()
        })
        .await
        .unwrap();
    let r = get(&app, &format!("/api/v1/admin/players/{a}/actions")).await;
    let rows = r.json()["items"].as_array().unwrap().clone();
    let (down, win) = (
        rows[0]["id"].as_u64().unwrap(),
        rows[1]["id"].as_u64().unwrap(),
    );
    let r = restore(
        &app,
        a,
        json!({ "source": "action", "rowId": win, "reason": "x" }),
    )
    .await;
    assert_eq!(r.error(), "Việc này thành công, không có gì để hoàn");

    let r = restore(
        &app,
        a,
        json!({ "source": "action", "rowId": down, "dryRun": true }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let p = r.json();
    assert_eq!(
        p["stillHeld"],
        json!({ "place": "bag", "slot": 4, "plus": 8 })
    );
    assert_eq!(p["xu"], 0, "không hoàn phí khi không chọn");
    let r = restore(
        &app,
        a,
        json!({ "source": "action", "rowId": down, "reason": "Lỗi tụt cấp", "refundCost": true }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["xu"], 2_000);
    let m = store.mails(a, 50).await.unwrap().remove(0);
    let got: Vec<_> = m
        .items
        .iter()
        .map(|i| {
            (
                i.item_id, i.qty, i.plus, i.quality, i.element, i.roll, i.locked,
            )
        })
        .collect();
    assert_eq!(
        got,
        [(306, 1, 9, 1, 2, 77, true), (411, 3, 0, 0, 0, 0, true)]
    );
    assert_eq!(m.xu, 2_000);
    let r = get(&app, &format!("/api/v1/admin/players/{a}/actions")).await;
    assert_eq!(r.json()["items"][0]["restored"]["reason"], "Lỗi tụt cấp");
    assert_eq!(r.json()["items"][1]["restored"], Value::Null);
    let r = get(&app, "/api/v1/admin/actions?kind=upgrade").await;
    assert_eq!(r.json()["items"][0]["restored"]["actor"], ADMIN);
    let r = restore(
        &app,
        a,
        json!({ "source": "action", "rowId": down, "reason": "lại" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::CONFLICT);
}

// ---------- Cảnh báo ----------

fn login(user: &str, ip: &str, at: u64) -> LoginRow {
    LoginRow {
        id: 0,
        at,
        username: user.into(),
        channel: LoginChannel::Game,
        result: LoginResult::Ok,
        ip: ip.into(),
        protocol: None,
        session: None,
        character_id: None,
        character_name: None,
        entered_at: None,
        ended_at: None,
        end_reason: None,
        end_note: None,
        device: None,
    }
}

fn battle(id: i64, exp: i64, at: u64) -> game_storage::BattleRow {
    game_storage::BattleRow {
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
        exp,
        xu: 0,
        drops: Vec::new(),
        rolled: false,
        drop_percent: 100,
        xu_percent: 100,
        auto: None,
        pace: None,
    }
}

fn rated(id: i64, at: u64, ok: bool) -> ActionRow {
    action(
        id,
        at,
        Action {
            result: if ok {
                ActionResult::Success
            } else {
                ActionResult::Failed
            },
            rate: Some(20),
            roll: Some(if ok { 5 } else { 90 }),
            ..Action::new(ActionKind::Upgrade, 306)
        },
    )
}

/// Mỗi luật một người bất thường, cùng vài người bình thường.
async fn alert_data(store: &Arc<dyn Store>, cat: &Catalog) -> [i64; 7] {
    let mut ids = [0i64; 7];
    for (i, id) in ids.iter_mut().enumerate() {
        *id = new_player(
            store.as_ref(),
            cat,
            &format!("canhbao{i}"),
            &format!("Canh{i}"),
        )
        .await;
    }
    let [rich, normal, fast, lucky, giver, taker, _] = ids;
    for &id in &ids {
        store
            .update_player(
                id,
                Box::new(|p| {
                    p.character.level = 30;
                    p.character.xu = 100_000;
                    p.bag = vec![BagItem {
                        slot: 0,
                        item_id: 411,
                        qty: 50,
                        ..Default::default()
                    }];
                }),
            )
            .await
            .unwrap();
    }
    let t = now();
    let mut b = HistoryBatch::default();
    // Lãi 6 triệu Xu trong giờ (ngưỡng 5 triệu); người thường 100 000; quản trị viên thêm không tính.
    b.items.push(item_row(
        rich,
        MONEY_XU,
        6_000_000,
        "battle",
        t - 10 * 60_000,
    ));
    b.items.push(item_row(
        normal,
        MONEY_XU,
        100_000,
        "battle",
        t - 10 * 60_000,
    ));
    b.items.push(item_row(
        normal,
        MONEY_XU,
        900_000_000,
        "admin",
        t - 10 * 60_000,
    ));
    // Nhận 25 triệu Xu qua thư trong ngày (ngưỡng chuyển 20 triệu): Chuyển tiền, không phải Lãi tiền.
    b.items
        .push(item_row(taker, MONEY_XU, 25_000_000, "mail", t - 3 * HOUR));
    // EXP: mọi người ~2 000, `fast` 50 000.
    for &id in &ids {
        b.battles.push(battle(
            id,
            if id == fast { 50_000 } else { 2_000 },
            t - 5 * 60_000,
        ));
    }
    // 30 lần Nâng cấp 20% mà 25 lần được; người thường 30 lần 6 lần được.
    for i in 0..30u64 {
        b.actions.push(rated(lucky, t - HOUR - i, i < 25));
        b.actions.push(rated(normal, t - HOUR - i, i < 6));
    }
    // Hai tài khoản cùng IP; người thường IP khác.
    b.logins.push(login("canhbao4", "10.0.0.9", t - 2 * HOUR));
    b.logins.push(login("canhbao5", "10.0.0.9", t - 2 * HOUR));
    b.logins.push(login("canhbao1", "10.0.0.7", t - 2 * HOUR));
    store.history_write(b).await.unwrap();
    // `giver` gửi thư cho `taker` (cùng IP) và cho `normal` (khác IP).
    for to in ["Canh5", "Canh1"] {
        let d = Draft {
            to: to.into(),
            title: "Quà".into(),
            body: String::new(),
            items: vec![Attach { slot: 0, qty: 5 }],
        };
        store
            .send_player_mail(cat, giver, d, t - HOUR)
            .await
            .unwrap()
            .unwrap();
    }
    let _ = taker;
    ids
}

#[tokio::test]
async fn each_rule_fires_on_crafted_data_and_stays_quiet_on_normal_data() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = Catalog::builtin();
    cat.alerts.exp_min_sample = 4;
    let (app, shared) = app_of(store.clone(), cat);
    let cat = shared.cat();
    let [rich, normal, fast, lucky, giver, taker, _] = alert_data(&store, &cat).await;

    let r = get(&app, "/api/v1/admin/alerts").await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (r.json()["total"].clone(), r.json()["lastScan"].clone()),
        (json!(0), Value::Null)
    );
    assert_eq!(r.json()["scanMinutes"], 10);

    let r = post(&app, "/api/v1/admin/alerts/scan", json!({})).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    let s = r.json();
    assert_eq!(
        (s["created"].clone(), s["updated"].clone()),
        (json!(6), json!(0)),
        "{s}"
    );

    let r = get(&app, "/api/v1/admin/alerts?limit=50").await;
    let page = r.json();
    let mut got: Vec<(String, i64)> = page["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|a| {
            (
                a["rule"].as_str().unwrap().to_string(),
                a["characterId"].as_i64().unwrap(),
            )
        })
        .collect();
    got.sort();
    let mut want = vec![
        ("exp_rate".to_string(), fast),
        ("lucky".to_string(), lucky),
        ("money".to_string(), rich),
        ("same_ip".to_string(), giver),
        ("same_ip".to_string(), taker),
        ("transfer".to_string(), taker),
    ];
    want.sort();
    assert_eq!(got, want, "người thường ({normal}) không bị báo");
    assert_eq!(page["counts"], json!({ "new": 6, "seen": 0, "ignored": 0 }));
    let money = page["items"]
        .as_array()
        .unwrap()
        .iter()
        .find(|a| a["rule"] == "money")
        .unwrap()
        .clone();
    assert_eq!(money["name"], "Canh0");
    assert_eq!(money["status"], "new");
    assert_eq!(money["ruleName"], "Lãi tiền bất thường");
    assert_eq!(money["evidence"]["windows"][0]["net"], 6_000_000);
    let ip = page["items"]
        .as_array()
        .unwrap()
        .iter()
        .find(|a| a["rule"] == "same_ip" && a["characterId"] == giver)
        .unwrap()
        .clone();
    assert_eq!(ip["evidence"]["partners"][0]["characterId"], taker);
    assert_eq!(ip["evidence"]["partners"][0]["ips"], json!(["10.0.0.9"]));
    assert_eq!(ip["evidence"]["partners"][0]["mailItems"], 5);

    // Lọc.
    let r = get(&app, "/api/v1/admin/alerts?rule=lucky").await;
    assert_eq!(r.json()["total"], 1);
    let r = get(&app, "/api/v1/admin/alerts?rule=vo").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    // Nhiều loại một lúc; mã lạ lẫn trong danh sách vẫn là lỗi.
    let r = get(&app, "/api/v1/admin/alerts?rule=same_ip,transfer,same_ip").await;
    assert_eq!(r.json()["total"], 3);
    let r = get(&app, "/api/v1/admin/alerts?rule=lucky,vo").await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    // Đếm theo từng loại không theo lọc loại, có đủ mọi loại (0 khi không có).
    let r = get(&app, "/api/v1/admin/alerts?rule=lucky").await;
    assert_eq!(
        r.json()["ruleCounts"],
        json!([
            { "rule": "money", "count": 1 },
            { "rule": "transfer", "count": 1 },
            { "rule": "exp_rate", "count": 1 },
            { "rule": "lucky", "count": 1 },
            { "rule": "same_ip", "count": 2 },
            { "rule": "fast_actions", "count": 0 },
            { "rule": "auto_fast", "count": 0 },
            { "rule": "too_early", "count": 0 },
            { "rule": "gap_regular", "count": 0 },
            { "rule": "no_device", "count": 0 },
            { "rule": "move_reject", "count": 0 },
            { "rule": "nonstop", "count": 0 },
            { "rule": "device_tamper", "count": 0 },
            { "rule": "device_rooted", "count": 0 },
        ])
    );
    let r = get(&app, "/api/v1/admin/alerts?status=seen").await;
    assert!(r.json()["ruleCounts"]
        .as_array()
        .unwrap()
        .iter()
        .all(|c| c["count"] == 0));

    // Quét lại: cập nhật, không thêm.
    let r = post(&app, "/api/v1/admin/alerts/scan", json!({})).await;
    assert_eq!(
        (r.json()["created"].clone(), r.json()["updated"].clone()),
        (json!(0), json!(6))
    );
    assert_eq!(get(&app, "/api/v1/admin/alerts").await.json()["total"], 6);
    let r = get(&app, "/api/v1/admin/alerts?rule=money").await;
    assert_eq!(r.json()["total"], 1);
    assert_eq!(r.json()["items"][0]["hits"], 2);
    assert!(r.json()["lastScan"]["ms"].is_u64());

    // Đã xem tất cả theo bộ lọc: chỉ cảnh báo Mới khớp luật; mã lạ 400; ghi lịch sử `alerts.seen`.
    let seen = |v: Value| post(&app, "/api/v1/admin/alerts/seen", v);
    let r = seen(json!({ "rule": "same_ip,transfer" })).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(r.json()["updated"], 3);
    assert_eq!(
        seen(json!({ "rule": "same_ip" })).await.json()["updated"],
        0
    );
    assert_eq!(
        seen(json!({ "rule": "vo" })).await.status,
        StatusCode::BAD_REQUEST
    );
    assert_eq!(seen(json!({})).await.json()["updated"], 3);
    let r = get(&app, "/api/v1/admin/alerts?status=new").await;
    assert_eq!(r.json()["total"], 0);
    assert_eq!(r.json()["counts"]["seen"], 6);
    let r = get(&app, "/api/v1/admin/alerts?rule=money").await;
    assert_eq!(r.json()["items"][0]["updatedBy"], ADMIN);
    let r = get(&app, "/api/v1/admin/logs?action=alerts.seen").await;
    assert!(r.json()["total"].as_u64().unwrap() >= 3, "{}", r.text);
}

#[tokio::test]
async fn status_and_note_are_saved_audited_and_ignored_alerts_stay_quiet() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (app, shared) = app_of(store.clone(), Catalog::builtin());
    let cat = shared.cat();
    let rich = new_player(store.as_ref(), &cat, "canhbaox", "CanhX").await;
    store
        .history_write(HistoryBatch {
            items: vec![item_row(
                rich,
                MONEY_XU,
                6_000_000,
                "battle",
                now() - 60_000,
            )],
            ..Default::default()
        })
        .await
        .unwrap();
    post(&app, "/api/v1/admin/alerts/scan", json!({})).await;
    let r = get(&app, "/api/v1/admin/alerts").await;
    let id = r.json()["items"][0]["id"].as_u64().unwrap();
    assert_eq!(r.json()["items"][0]["severity"], "medium");

    let r = patch(&app, &format!("/api/v1/admin/alerts/{id}"), json!({})).await;
    assert_eq!(r.error(), "Cần trạng thái hay ghi chú");
    let r = patch(
        &app,
        &format!("/api/v1/admin/alerts/{id}"),
        json!({ "status": "xong" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::BAD_REQUEST);
    let r = patch(
        &app,
        "/api/v1/admin/alerts/999",
        json!({ "status": "seen" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::NOT_FOUND);
    let r = patch(
        &app,
        &format!("/api/v1/admin/alerts/{id}"),
        json!({ "status": "seen", "note": "Đã hỏi người chơi" }),
    )
    .await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    assert_eq!(
        (
            r.json()["status"].clone(),
            r.json()["note"].clone(),
            r.json()["updatedBy"].clone()
        ),
        (json!("seen"), json!("Đã hỏi người chơi"), json!(ADMIN))
    );
    let r = get(&app, "/api/v1/admin/logs?action=alert.update").await;
    assert_eq!(r.json()["total"], 4);
    assert_eq!(r.json()["items"][0]["target"], format!("alert:{id}"));

    // Đã xem mà lần quét sau mức cao hơn (gấp 3 ngưỡng) thì về Mới.
    store
        .history_write(HistoryBatch {
            items: vec![item_row(
                rich,
                MONEY_XU,
                20_000_000,
                "battle",
                now() - 30_000,
            )],
            ..Default::default()
        })
        .await
        .unwrap();
    post(&app, "/api/v1/admin/alerts/scan", json!({})).await;
    let r = get(&app, "/api/v1/admin/alerts").await;
    assert_eq!(r.json()["total"], 1);
    assert_eq!(
        (
            r.json()["items"][0]["status"].clone(),
            r.json()["items"][0]["severity"].clone()
        ),
        (json!("new"), json!("high"))
    );

    // Bỏ qua: quét lại không đổi trạng thái, không thêm cảnh báo, không tính vào số mới.
    patch(
        &app,
        &format!("/api/v1/admin/alerts/{id}"),
        json!({ "status": "ignored" }),
    )
    .await;
    post(&app, "/api/v1/admin/alerts/scan", json!({})).await;
    let r = get(&app, "/api/v1/admin/alerts").await;
    assert_eq!(r.json()["total"], 1);
    assert_eq!(r.json()["items"][0]["status"], "ignored");
    assert_eq!(r.json()["items"][0]["hits"], 3);
    assert_eq!(
        r.json()["counts"],
        json!({ "new": 0, "seen": 0, "ignored": 1 })
    );
}
