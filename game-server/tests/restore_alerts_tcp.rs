//! Hoàn đồ và cảnh báo bất thường qua TCP thật, HTTP thật và Postgres (docs/rules/admin.md#hoàn-đồ,
//! #cảnh-báo-bất-thường): người chơi nâng cấp hỏng bị tụt cấp, quản trị viên hoàn, người chơi nhận thư có món đúng cấp
//! cũ; quét cảnh báo trên vài nghìn dòng lịch sử.

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::{Catalog, Start};
use game_core::history::{Action, ActionKind, ActionResult, LoginChannel, LoginResult};
use game_core::mail::send::{Attach, Draft};
use game_core::model::BagItem;
use game_core::rng::Rng;
use game_core::smith;
use game_core::wallet::MONEY_XU;
use game_protocol::{c2s, s2c};
use game_server::{client, serve, Shared};
use game_storage::{
    ActionRow, AlertFilter, BattleRow, HistoryBatch, ItemRow, LoginRow, MemoryStore, PgStore, Store,
};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

const SEED: u64 = 42;
const SMITH: (u16, u16) = (712, 512);
/// Nhẫn Thái Cực (bậc 21, trần +8): hỏng không Bùa thì tụt về +4.
const RING: u32 = 333;
/// Đá cấp 6.
const STONE: u32 = 416;

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: SMITH.0,
        y: SMITH.1,
    };
    cat.daily = Default::default();
    cat.welfare = Default::default();
    cat
}

async fn start_both(store: Arc<dyn Store>, tag: &str) -> (SocketAddr, AdminApi) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), tag).await;
    let api = AdminApi {
        addr: admin.local_addr().unwrap(),
        user,
        id,
        pwd,
    };
    let addr = game.local_addr().unwrap();
    let shared = Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(world())
        .with_seed(SEED);
    tokio::spawn(serve(game, shared.clone()));
    tokio::spawn(game_admin::serve(
        admin,
        Admin::new(shared, "test")
            .with_iterations(1_000)
            .with_jwt_secret(ADMIN_JWT_SECRET),
        None,
    ));
    (addr, api)
}

/// HTTP/1.1 tối thiểu; trả `data` khi thành công, cả envelope khi lỗi.
async fn http(api: AdminApi, method: &str, path: &str, body: Option<Value>) -> (u16, Value) {
    let mut s = TcpStream::connect(api.addr).await.unwrap();
    let body = body.map(|b| b.to_string()).unwrap_or_default();
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\nAuthorization: {}\r\n\
         Content-Type: application/json\r\nContent-Length: {}\r\nConnection: close\r\n\r\n{body}",
        api.auth(),
        body.len()
    );
    s.write_all(req.as_bytes()).await.unwrap();
    let mut raw = Vec::new();
    tokio::time::timeout(Duration::from_secs(30), s.read_to_end(&mut raw))
        .await
        .expect("HTTP trả lời kịp")
        .unwrap();
    let text = String::from_utf8_lossy(&raw);
    let (head, rest) = text.split_once("\r\n\r\n").expect("có phần thân");
    let status: u16 = head.split(' ').nth(1).unwrap().parse().unwrap();
    let v: Value = serde_json::from_str(rest).unwrap_or_else(|_| panic!("không phải JSON: {rest}"));
    if v["success"] == true {
        (status, v["data"].clone())
    } else {
        (status, v)
    }
}

/// Đợi task ghi lịch sử (gom lô tối đa 1 giây).
async fn wait_for(api: AdminApi, path: &str, ok: impl Fn(&Value) -> bool) -> Value {
    let mut last = Value::Null;
    for _ in 0..60 {
        let (st, d) = http(api, "GET", path, None).await;
        assert_eq!(st, 200, "{d}");
        if ok(&d) {
            return d;
        }
        last = d;
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    panic!("{path}: chưa đủ: {last}");
}

fn bag_item(slot: u8, item_id: u32, qty: u16, plus: u8) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        plus,
        quality: 1,
        locked: true,
        durability: Catalog::builtin().max_durability(item_id),
        ..Default::default()
    }
}

async fn restore_flow(store: Arc<dyn Store>, tag: &str) {
    let (game, api) = start_both(store.clone(), &format!("restore_{tag}")).await;
    let user = format!("hoan{tag}");
    let (mut r, mut w) = new_player(game, &user, &format!("Hoan{tag}")).await;
    let id = store.character(&user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                let c = &mut p.character;
                (c.level, c.xu) = (100, 2_000_000);
                p.bag = vec![bag_item(0, RING, 1, 7), bag_item(1, STONE, 3, 0)];
            }),
        )
        .await
        .unwrap();
    let roll = smith::roll(&mut Rng::new(SEED ^ 1));
    let go = client::smith_upgrade(true, false, 0, None, &[(1, 1)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &go).await;
    let res = client::read_smith_result(find(&got, s2c::SMITH_RESULT)).unwrap();
    assert!(!res.success, "SEED phải cho lần đầu thất bại (số {roll})");
    let bag = store.bag(id).await.unwrap();
    let ring = bag.iter().find(|b| b.item_id == RING).copied().unwrap();
    assert_eq!(ring.plus, 4, "tụt cấp");

    let p = wait_for(api, &format!("/api/v1/admin/players/{id}/actions"), |d| {
        d["total"] == 1
    })
    .await;
    let row = &p["items"][0];
    assert_eq!(
        (
            row["result"].clone(),
            row["plusBefore"].clone(),
            row["plusAfter"].clone()
        ),
        (json!("downgrade"), json!(7), json!(4)),
        "{row}"
    );
    assert_eq!(row["restored"], Value::Null);
    let row_id = row["id"].as_u64().unwrap();
    let path = format!("/api/v1/admin/players/{id}/restore");
    let (st, d) = http(
        api,
        "POST",
        &path,
        Some(json!({ "source": "action", "rowId": row_id, "dryRun": true })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(
        d["stillHeld"],
        json!({ "place": "bag", "slot": 0, "plus": 4 })
    );
    let (st, d) = http(
        api,
        "POST",
        &path,
        Some(json!({ "source": "action", "rowId": row_id, "reason": "Lỗi server" })),
    )
    .await;
    assert_eq!(st, 200, "{d}");
    assert_eq!(
        (d["online"].clone(), d["exact"].clone()),
        (json!(true), json!(true))
    );
    let mail_id = d["mailId"].as_u64().unwrap();
    let (st, d) = http(
        api,
        "POST",
        &path,
        Some(json!({ "source": "action", "rowId": row_id, "reason": "Lại" })),
    )
    .await;
    assert_eq!((st, d["code"].clone()), (409, json!("conflict")), "{d}");

    // Người chơi đang online: MailNew tới ngay; thư có Nhẫn +7 và viên Đá đã tốn.
    let got = exchange(&mut r, &mut w, c2s::MAIL_LIST, &[]).await;
    let h = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!((h.id, h.title.as_str()), (mail_id, "Hoàn trả vật phẩm"));
    let got = exchange(&mut r, &mut w, c2s::MAIL_OPEN, &client::mail_id(mail_id)).await;
    let c = client::mail_content(find(&got, s2c::MAIL_CONTENT)).unwrap();
    assert!(c.body.ends_with("Lý do: Lỗi server"), "{}", c.body);
    let items: Vec<_> = c
        .items
        .iter()
        .map(|i| (i.item_id, i.qty, i.plus, i.quality, i.locked))
        .collect();
    assert_eq!(items, [(RING, 1, 7, 1, true), (STONE, 1, 0, 1, true)]);
    let got = exchange(&mut r, &mut w, c2s::MAIL_CLAIM, &client::mail_id(mail_id)).await;
    assert!(!all(&got, s2c::BAG_SLOTS).is_empty(), "{:?}", opcodes(&got));
    let bag = store.bag(id).await.unwrap();
    let rings: Vec<(u8, u64)> = bag
        .iter()
        .filter(|b| b.item_id == RING)
        .map(|b| (b.plus, b.roll))
        .collect();
    assert_eq!(
        rings,
        [(4, ring.roll), (7, ring.roll)],
        "món tụt vẫn giữ, món hoàn đúng mã bốc"
    );

    let p = wait_for(api, &format!("/api/v1/admin/players/{id}/actions"), |d| {
        d["items"][0]["restored"].is_object()
    })
    .await;
    assert_eq!(p["items"][0]["restored"]["mailId"], mail_id);
    drop_admin(store.as_ref(), api).await;
}

#[tokio::test]
async fn a_downgrade_is_restored_by_mail_over_tcp() {
    restore_flow(Arc::new(MemoryStore::default()), "mem").await;
}

#[tokio::test]
async fn a_downgrade_is_restored_by_mail_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = game_core::common::time::now_ms() % 100_000_000;
    restore_flow(pg, &format!("{tag}")).await;
}

// ---------- Cảnh báo trên Postgres ----------

const HOUR: u64 = 3_600_000;

async fn character(store: &dyn Store, cat: &Catalog, user: &str, name: &str, level: u16) -> i64 {
    let sem = tokio::sync::Semaphore::new(1);
    game_server::accounts::register(store, &sem, form(user), fixed_day())
        .await
        .unwrap();
    let id = game_server::characters::create(store, cat, user, name, [0; 6])
        .await
        .unwrap()
        .id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.level = level;
                p.character.xu = 100_000;
                p.bag = vec![BagItem {
                    locked: false,
                    ..bag_item(0, STONE, 50, 0)
                }];
            }),
        )
        .await
        .unwrap();
    id
}

fn money(id: i64, qty: i64, source: &str, at: u64) -> ItemRow {
    ItemRow {
        id: 0,
        at,
        character_id: id,
        item_id: MONEY_XU,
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

fn battle(id: i64, exp: i64, at: u64) -> BattleRow {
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
    ActionRow {
        id: 0,
        at,
        character_id: id,
        name: String::new(),
        action: Action {
            result: if ok {
                ActionResult::Success
            } else {
                ActionResult::Failed
            },
            rate: Some(20),
            roll: Some(if ok { 5 } else { 90 }),
            ..Action::new(ActionKind::Upgrade, 306)
        },
    }
}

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

/// Mỗi luật một người bất thường giữa 40 người bình thường; vài nghìn dòng lịch sử trong khoảng quét; quét hai lần (lần
/// hai chỉ cập nhật). In thời gian quét.
#[tokio::test]
async fn the_alert_scan_on_postgres_finds_each_rule_and_is_quick() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = game_core::common::time::now_ms() % 100_000_000;
    let mut cat = world();
    cat.alerts.same_ip_ignore = Vec::new();
    let shared = Shared::with_today(pg.clone(), fixed_day).with_catalog(cat.clone());
    let now = game_core::common::time::now_ms();
    let ip = format!(
        "10.{}.{}.{}",
        tag % 250,
        (tag / 250) % 250,
        (tag / 62_500) % 250
    );

    let mut normal = Vec::new();
    for i in 0..40 {
        normal.push(
            character(
                pg.as_ref(),
                &cat,
                &format!("cbt{i}_{tag}"),
                &format!("CB{i}{tag}"),
                30,
            )
            .await,
        );
    }
    let names = ["a", "b", "c", "d", "e"];
    let mut odd = Vec::new();
    for n in names {
        odd.push(
            character(
                pg.as_ref(),
                &cat,
                &format!("cb{n}_{tag}"),
                &format!("CB{n}{tag}"),
                30,
            )
            .await,
        );
    }
    let [rich, fast, lucky, giver, taker] = odd[..] else {
        unreachable!()
    };

    let mut b = HistoryBatch::default();
    // Người thường: 60 dòng tiền, 25 trận, 30 lần nâng cấp 20% (6 lần được) mỗi người, trong 24 giờ.
    for (k, &id) in normal.iter().enumerate() {
        for j in 0..60u64 {
            let at = now - (j * 20 + k as u64) * 60_000;
            b.items.push(money(id, 1_000 + j as i64, "battle", at));
        }
        for j in 0..25u64 {
            b.battles
                .push(battle(id, 80, now - j * 2 * 60_000 - k as u64));
        }
        for j in 0..30u64 {
            b.actions
                .push(rated(id, now - 2 * HOUR - j * 1000 - k as u64, j < 6));
        }
        b.logins.push(login(
            &format!("cbt{k}_{tag}"),
            &format!("{ip}{k}"),
            now - 3 * HOUR,
        ));
    }
    b.items
        .push(money(rich, 6_000_000, "battle", now - 5 * 60_000));
    b.items
        .push(money(normal[0], 900_000_000, "admin", now - 5 * 60_000));
    b.items
        .push(money(taker, 25_000_000, "mail", now - 3 * HOUR));
    b.battles.push(battle(fast, 50_000, now - 5 * 60_000));
    for j in 0..30u64 {
        b.actions.push(rated(lucky, now - HOUR - j * 1000, j < 25));
    }
    b.logins
        .push(login(&format!("cbd_{tag}"), &ip, now - 2 * HOUR));
    b.logins
        .push(login(&format!("cbe_{tag}"), &ip, now - 2 * HOUR));
    let rows = b.rows();
    pg.history_write(b).await.unwrap();
    for to in [format!("CBe{tag}"), format!("CB0{tag}")] {
        let d = Draft {
            to,
            title: "Quà".into(),
            body: String::new(),
            items: vec![Attach { slot: 0, qty: 5 }],
        };
        pg.send_player_mail(&cat, giver, d, now - HOUR)
            .await
            .unwrap()
            .unwrap();
    }

    let first = game_server::alerts::scan(&shared, now).await.unwrap();
    let second = game_server::alerts::scan(&shared, now).await.unwrap();
    eprintln!(
        "quét cảnh báo trên Postgres, {rows} dòng lịch sử mới: lần đầu {} ms, lần hai {} ms",
        first.ms, second.ms
    );
    assert!(first.ms < 5_000, "{first:?}");

    let mut got = Vec::new();
    for &id in normal.iter().chain(&odd) {
        let f = AlertFilter {
            character_id: Some(id),
            ..Default::default()
        };
        for a in pg.alerts(&f, 50, 0).await.unwrap().rows {
            got.push((a.rule.code(), id, a.hits));
        }
    }
    got.sort();
    let mut want = vec![
        ("money", rich, 2),
        ("exp_rate", fast, 2),
        ("lucky", lucky, 2),
        ("same_ip", giver, 2),
        ("same_ip", taker, 2),
        ("transfer", taker, 2),
    ];
    want.sort();
    assert_eq!(
        got, want,
        "chỉ người bất thường, mỗi (luật, người) một cảnh báo"
    );

    // Lọc nhiều loại (`= ANY`) và đếm theo từng loại.
    use game_core::alerts::AlertRule;
    let only = |rules: Vec<AlertRule>| AlertFilter {
        rules,
        character_id: Some(taker),
        ..Default::default()
    };
    let both = pg
        .alerts(&only(vec![AlertRule::SameIp, AlertRule::Transfer]), 50, 0)
        .await
        .unwrap();
    assert_eq!(both.total, 2);
    let none = pg
        .alerts(&only(vec![AlertRule::Lucky]), 50, 0)
        .await
        .unwrap();
    assert_eq!(none.total, 0);
    let mut by = pg
        .alert_rule_counts(&only(vec![AlertRule::Lucky]))
        .await
        .unwrap();
    by.sort_by_key(|(r, _)| r.code());
    assert_eq!(
        by,
        vec![(AlertRule::SameIp, 1), (AlertRule::Transfer, 1)],
        "đếm không theo lọc loại"
    );

    // Bỏ qua thì quét lại không mở cảnh báo mới.
    let f = AlertFilter {
        character_id: Some(rich),
        ..Default::default()
    };
    let a = pg.alerts(&f, 1, 0).await.unwrap().rows.remove(0);
    pg.alert_set(
        a.id,
        Some(game_core::alerts::AlertStatus::Ignored),
        Some("đã hỏi"),
        "quantri",
        now,
    )
    .await
    .unwrap()
    .unwrap();
    game_server::alerts::scan(&shared, now + 60_000)
        .await
        .unwrap();
    let rows = pg.alerts(&f, 5, 0).await.unwrap().rows;
    assert_eq!(rows.len(), 1);
    assert_eq!(
        (rows[0].status, rows[0].hits, rows[0].note.as_str()),
        (game_core::alerts::AlertStatus::Ignored, 3, "đã hỏi")
    );
}
