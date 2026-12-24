//! Ủng hộ qua HTTP thật (docs/rules/donate.md): webhook SieuThiCode ghi giao dịch và gửi thư cảm ơn kèm Kim, báo lại
//! không gửi hai lần, giao dịch không khớp, dưới mức, tiền ra, tài khoản chưa có nhân vật; trang web đọc cấu hình và lịch
//! sử của mình (không có Kim); trang quản trị gán, gửi lại, bỏ qua, thống kê và đặt khoá webhook; trên bộ nhớ và PostgreSQL
//! (`TEST_DATABASE_URL`).

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::Catalog;
use game_core::donate::{
    BankInfo, BonusTier, DonateRules, DonationStatus, GameButton, MilestonePeriod, MilestoneTier,
    Milestones, Promo,
};
use game_protocol::{c2s, s2c};
use game_public::Public;
use game_server::client::{self, read_frame};
use game_server::{serve, Shared};
use game_storage::{DonationFilter, MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::{TcpListener, TcpStream};

const HOOK: &str = "/api/v1/donate/webhook/sieuthicode";
const HOOK_SECRET: &str = "khoa-webhook-sieuthicode";
const SESSION: &[u8] = b"khoa-thu-phien-dang-nhap-du-32-byte!!";

fn tag() -> String {
    let ns = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    format!("{:08}", ns / 1000 % 100_000_000)
}

fn rules() -> DonateRules {
    DonateRules {
        enabled: true,
        bank: BankInfo {
            name: "MB Bank".into(),
            bin: "970422".into(),
            account_number: "0123456789".into(),
            account_name: "NGUYEN VAN A".into(),
        },
        kim_per_thousand: 2,
        bonus: vec![BonusTier {
            min_amount: 100_000,
            percent: 10,
        }],
        ..DonateRules::default()
    }
}

/// Cổng game, cổng web và cổng quản trị dùng chung một `Shared`.
async fn start_all(
    store: Arc<dyn Store>,
    hook: bool,
    t: &str,
) -> (SocketAddr, SocketAddr, AdminApi) {
    start_with(store, hook, t, |_| {}).await
}

/// Như `start_all`, `edit` sửa catalog (sau `rules()`) trước khi chạy.
async fn start_with(
    store: Arc<dyn Store>,
    hook: bool,
    t: &str,
    edit: impl FnOnce(&mut Catalog),
) -> (SocketAddr, SocketAddr, AdminApi) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let public = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), &format!("uh_{t}")).await;
    let api = AdminApi {
        addr: admin.local_addr().unwrap(),
        user,
        id,
        pwd,
    };
    let addrs = (
        game.local_addr().unwrap(),
        public.local_addr().unwrap(),
        api,
    );
    let mut cat = Catalog::sample();
    cat.donate = rules();
    edit(&mut cat);
    let shared = Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(cat)
        .with_seed(42);
    tokio::spawn(serve(game, shared.clone()));
    let a = Admin::new(shared.clone(), "bộ nhớ")
        .with_iterations(1_000)
        .with_jwt_secret(ADMIN_JWT_SECRET);
    tokio::spawn(game_admin::serve(admin, a, None));
    let mut p = Public::new(shared)
        .with_requests_per_min(0)
        .with_session_secret(SESSION);
    if hook {
        p = p.with_donate_secret(HOOK_SECRET);
    }
    tokio::spawn(game_public::serve(public, p));
    addrs
}

/// HTTP/1.1 tối thiểu; trả mã và thân JSON (webhook không bọc envelope).
async fn http(
    addr: SocketAddr,
    method: &str,
    path: &str,
    extra: &str,
    body: &str,
) -> (u16, Value, String) {
    let mut s = TcpStream::connect(addr).await.unwrap();
    let req = format!(
        "{method} {path} HTTP/1.1\r\nHost: 127.0.0.1\r\n{extra}Content-Length: {}\r\nConnection: close\r\n\r\n{body}",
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
    let body: Value =
        serde_json::from_str(rest).unwrap_or_else(|_| panic!("không phải JSON: {rest}"));
    (status, body, head.to_string())
}

async fn hook(web: SocketAddr, signature: Option<&str>, body: &Value) -> (u16, Value) {
    let sig = signature.map_or(String::new(), |s| format!("signature: {s}\r\n"));
    let (status, body, _) = http(
        web,
        "POST",
        HOOK,
        &format!("Content-Type: application/json\r\n{sig}"),
        &body.to_string(),
    )
    .await;
    (status, body)
}

/// Gọi API quản trị: thành công trả `data`, lỗi trả cả envelope.
async fn admin(api: AdminApi, method: &str, path: &str, body: Option<Value>) -> (u16, Value) {
    let body = body.map(|b| b.to_string()).unwrap_or_default();
    let extra = format!(
        "Authorization: {}\r\nContent-Type: application/json\r\n",
        api.auth()
    );
    let (status, v, _) = http(
        api.addr,
        method,
        &format!("/api/v1/admin{path}"),
        &extra,
        &body,
    )
    .await;
    assert_eq!(v["status"], status, "envelope: {v}");
    if v["success"] == true {
        (status, v["data"].clone())
    } else {
        (status, v)
    }
}

fn tx(id: &str, description: &str, amount: Value, kind: &str) -> Value {
    json!({ "transactionID": id, "description": description, "amount": amount, "type": kind })
}

/// Đăng ký qua cổng game, không tạo nhân vật.
async fn register_only(game: SocketAddr, user: &str) {
    let (mut r, mut w) = connect(game).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
}

async fn row(store: &dyn Store, tx_id: &str) -> game_core::donate::Donation {
    let f = DonationFilter {
        search: Some(tx_id.into()),
        ..DonationFilter::default()
    };
    let page = store.donations(&f, 10, 0).await.unwrap();
    assert_eq!(page.total, 1, "{tx_id}");
    page.rows[0].clone()
}

async fn web_login(web: SocketAddr, user: &str) -> String {
    let (status, body, head) = http(
        web,
        "POST",
        "/api/v1/account/login",
        "Content-Type: application/json\r\n",
        &json!({ "username": user, "password": "secret1" }).to_string(),
    )
    .await;
    assert_eq!(status, 200, "{body}");
    let line = head
        .lines()
        .find(|l| l.to_lowercase().starts_with("set-cookie:"))
        .unwrap();
    let cookie = line.split_once(':').unwrap().1.trim();
    format!("Cookie: {}\r\n", cookie.split(';').next().unwrap())
}

async fn flow(store: Arc<dyn Store>, t: &str) {
    // Đường thư cảm ơn; cộng thẳng (mặc định) ở `promo_flow`.
    let (game, web, api) =
        start_with(store.clone(), true, t, |cat| cat.donate.via_mail = true).await;
    // Tên có `_`: ngân hàng hay bỏ dấu này, server vẫn khớp.
    let user = format!("uh_{t}");
    let name = format!("Uh{}", &t[2..]);
    let (_r, _w) = new_player(game, &user, &name).await;
    let c = store.character(&user).await.unwrap().unwrap();
    let lonely = format!("uhx_{t}");
    register_only(game, &lonely).await;

    // Sai hay thiếu chữ ký: 401, không ghi gì.
    let one = json!({ "transactions": [tx(&format!("SAI{t}"), "TNSQ x", json!(50000), "IN")] });
    for sig in [None, Some("sai")] {
        let (status, body) = hook(web, sig, &one).await;
        assert_eq!((status, &body["status"]), (401, &json!(false)), "{body}");
    }
    let f = DonationFilter {
        search: Some(format!("SAI{t}")),
        ..DonationFilter::default()
    };
    assert_eq!(store.donations(&f, 10, 0).await.unwrap().total, 0);

    let upper = user.replace('_', "").to_uppercase();
    let batch = json!({ "transactions": [
        tx(&format!("FT{t}A"), &format!("MBVCB.5512.123456.TNSQ {upper}.CT tu 0123 NGUYEN VAN B"), json!(100000), "IN"),
        tx(&format!("FT{t}B"), &format!("TNSQ {user}"), json!("5000"), "IN"),
        tx(&format!("FT{t}C"), "rut tien", json!(70000), "OUT"),
        tx(&format!("FT{t}D"), "chuyen tien an trua", json!(20000), "IN"),
        tx(&format!("FT{t}E"), &format!("Ủng hộ TNSQ {lonely}"), json!(30000.0), "IN"),
    ] });
    let (status, body) = hook(web, Some(HOOK_SECRET), &batch).await;
    assert_eq!(
        (status, &body),
        (200, &json!({ "status": true, "msg": "OK" }))
    );

    // 100.000 đồng × 2 Kim mỗi nghìn = 200, bậc 100.000 thưởng 10% = 220.
    let a = row(store.as_ref(), &format!("FT{t}A")).await;
    assert_eq!(
        (
            a.status,
            a.username.as_deref(),
            a.character_id,
            a.kim,
            a.bonus_percent
        ),
        (
            DonationStatus::Credited,
            Some(user.as_str()),
            Some(c.id),
            220,
            10
        )
    );
    let mails = store.mails(c.id, 50).await.unwrap();
    let thanks: Vec<_> = mails
        .iter()
        .filter(|m| m.title == "Nạp Kim thành công")
        .collect();
    assert_eq!(thanks.len(), 1);
    assert_eq!((thanks[0].kim, thanks[0].xu), (220, 0));
    assert!(
        thanks[0].body.contains("100.000 đồng"),
        "{}",
        thanks[0].body
    );
    assert_eq!(
        row(store.as_ref(), &format!("FT{t}B")).await.status,
        DonationStatus::BelowMin
    );
    let out = row(store.as_ref(), &format!("FT{t}C")).await;
    assert_eq!(
        (out.status, out.incoming, out.kim, out.amount),
        (DonationStatus::Outgoing, false, 0, 70_000)
    );
    assert_eq!(
        row(store.as_ref(), &format!("FT{t}D")).await.status,
        DonationStatus::NoMatch
    );
    let e = row(store.as_ref(), &format!("FT{t}E")).await;
    assert_eq!(
        (e.status, e.username.as_deref(), e.amount),
        (DonationStatus::NoCharacter, Some(lonely.as_str()), 30_000)
    );

    // Trường sai kiểu không làm hỏng cả lô; số tiền chuỗi kiểu Việt Nam; số tiền hỏng không giữ người nhận (không gửi
    // lại thành thư 0 Kim, không vào lịch sử của người chơi).
    let odd = json!({ "transactions": [
        { "transactionID": format!("ODD{t}A"), "description": null, "amount": 20000, "type": "IN" },
        tx(&format!("ODD{t}B"), &format!("TNSQ {lonely}"), json!("50.000"), "IN"),
        tx(&format!("ODD{t}C"), &format!("TNSQ {user}"), json!("100k"), "IN"),
        { "transactionID": null, "amount": null },
    ] });
    let (status, body) = hook(web, Some(HOOK_SECRET), &odd).await;
    assert_eq!(status, 200, "{body}");
    assert_eq!(
        row(store.as_ref(), &format!("ODD{t}A")).await.status,
        DonationStatus::NoMatch
    );
    let b = row(store.as_ref(), &format!("ODD{t}B")).await;
    assert_eq!((b.status, b.amount), (DonationStatus::NoCharacter, 50_000));
    let bad = row(store.as_ref(), &format!("ODD{t}C")).await;
    assert_eq!(
        (bad.status, bad.username, bad.character_id),
        (DonationStatus::Failed, None, None)
    );
    let too_many = json!({ "transactions": vec![json!({}); game_public::WEBHOOK_TX_MAX + 1] });
    assert_eq!(hook(web, Some(HOOK_SECRET), &too_many).await.0, 413);

    // Báo lại cùng giao dịch: không ghi thêm, không gửi thư thứ hai.
    let (status, _) = hook(web, Some(HOOK_SECRET), &batch).await;
    assert_eq!(status, 200);
    let again = row(store.as_ref(), &format!("FT{t}A")).await;
    assert_eq!(again, a);
    let n = store
        .mails(c.id, 50)
        .await
        .unwrap()
        .iter()
        .filter(|m| m.title == "Nạp Kim thành công")
        .count();
    assert_eq!(n, 1);

    // Trang web: cấu hình không có tỉ lệ Kim.
    let (status, body, _) = http(web, "GET", "/api/v1/donate/config", "", "").await;
    assert_eq!(status, 200);
    let d = &body["data"];
    assert_eq!(d["enabled"], true);
    assert_eq!(d["bank"]["bin"], "970422");
    assert_eq!(d["memoTemplate"], "TNSQ {username}");
    assert!(!body.to_string().to_lowercase().contains("kim"), "{body}");

    // Lịch sử của mình: nội dung chuyển khoản, trạng thái người chơi thấy, không có Kim.
    let (status, _, _) = http(web, "GET", "/api/v1/donate/mine", "", "").await;
    assert_eq!(status, 401);
    let cookie = web_login(web, &user).await;
    let (status, body, _) = http(web, "GET", "/api/v1/donate/mine", &cookie, "").await;
    assert_eq!(status, 200, "{body}");
    let d = &body["data"];
    assert_eq!(d["memo"], format!("TNSQ {user}"));
    let rows = d["donations"].as_array().unwrap();
    let pick = |amount: u64| rows.iter().find(|r| r["amount"] == amount).unwrap()["status"].clone();
    assert_eq!(pick(100_000), "done");
    assert_eq!(pick(5_000), "review");
    assert_eq!(rows.len(), 2);
    assert!(!body.to_string().to_lowercase().contains("kim"), "{body}");

    // Quản trị: danh sách dòng cần xem (dưới mức, không khớp, chưa có nhân vật).
    let q = format!("/donations?pending=true&search=FT{t}");
    let (status, page) = admin(api, "GET", &q, None).await;
    assert_eq!(status, 200, "{page}");
    assert_eq!(page["total"], 3, "{page}");
    let id_of = |tx_id: String| {
        page["items"]
            .as_array()
            .unwrap()
            .iter()
            .find(|r| r["txId"] == tx_id)
            .unwrap_or_else(|| panic!("{tx_id}: {page}"))["id"]
            .as_u64()
            .unwrap()
    };
    let (d_id, e_id) = (id_of(format!("FT{t}D")), id_of(format!("FT{t}E")));
    assert_eq!(page["webhook"], true);
    let a_id = row(store.as_ref(), &format!("FT{t}A")).await.id;

    // Gán dòng không khớp cho người chơi: Kim tính theo cấu hình (20.000 × 2 / 1000 = 40), thư thứ hai.
    let path = format!("/donations/{d_id}/assign");
    let (status, d) = admin(
        api,
        "POST",
        &path,
        Some(json!({ "username": user, "note": "nhắn tin" })),
    )
    .await;
    assert_eq!(status, 200, "{d}");
    assert_eq!(
        (d["status"].as_str(), d["kim"].as_u64()),
        (Some("credited"), Some(40)),
        "{d}"
    );
    assert_eq!(d["actor"], api.user);
    // Gán lần hai: 409.
    let (status, _) = admin(api, "POST", &path, Some(json!({ "username": user }))).await;
    assert_eq!(status, 409);
    let thanks: Vec<_> = store
        .mails(c.id, 50)
        .await
        .unwrap()
        .into_iter()
        .filter(|m| m.title == "Nạp Kim thành công")
        .collect();
    assert_eq!(thanks.iter().map(|m| m.kim).sum::<u64>(), 260);

    // Tài khoản chưa có nhân vật: 400; tài khoản không có: 400; rồi bỏ qua.
    let path = format!("/donations/{e_id}/assign");
    let (status, _) = admin(api, "POST", &path, Some(json!({ "username": lonely }))).await;
    assert_eq!(status, 400);
    let (status, _) = admin(
        api,
        "POST",
        &path,
        Some(json!({ "username": format!("khong_co_{t}") })),
    )
    .await;
    assert_eq!(status, 400);
    let (status, e) = admin(
        api,
        "POST",
        &format!("/donations/{e_id}/ignore"),
        Some(json!({ "note": "trùng" })),
    )
    .await;
    assert_eq!(
        (status, e["status"].as_str()),
        (200, Some("ignored")),
        "{e}"
    );
    let (status, _) = admin(
        api,
        "POST",
        &format!("/donations/{e_id}/ignore"),
        Some(json!({})),
    )
    .await;
    assert_eq!(status, 409);

    // Gửi lại chỉ cho dòng dở hay lỗi.
    let (status, _) = admin(api, "POST", &format!("/donations/{a_id}/retry"), None).await;
    assert_eq!(status, 409);

    // Lọc tiền vào/ra và cách cộng: A server tự gửi, D quản trị viên gán tay, C tiền ra, B và E chưa gửi quà.
    for (filter, want) in [
        ("incoming=true", "ABDE"),
        ("incoming=false", "C"),
        ("manual=true", "D"),
        ("manual=false", "A"),
        ("incoming=false&manual=true", ""),
    ] {
        let path = format!("/donations?{filter}&search=FT{t}");
        let (status, page) = admin(api, "GET", &path, None).await;
        assert_eq!(status, 200, "{page}");
        let mut got: Vec<_> = page["items"]
            .as_array()
            .unwrap()
            .iter()
            .map(|d| d["txId"].as_str().unwrap().chars().last().unwrap())
            .collect();
        got.sort_unstable();
        assert_eq!(got.into_iter().collect::<String>(), want, "{filter}");
        assert_eq!(page["total"], want.len(), "{filter}");
    }

    // Thống kê chỉ tính dòng đã gửi: 100.000 + 20.000 hôm nay, người chơi đứng đầu.
    let (status, st) = admin(api, "GET", "/donations/stats", None).await;
    assert_eq!(status, 200, "{st}");
    assert!(st["today"]["amount"].as_u64().unwrap() >= 120_000, "{st}");
    let top = st["top"].as_array().unwrap();
    let me = top.iter().find(|d| d["username"] == user.as_str()).unwrap();
    assert_eq!(
        (
            me["count"].as_u64(),
            me["amount"].as_u64(),
            me["kim"].as_u64()
        ),
        (Some(2), Some(120_000), Some(260))
    );
    assert_eq!(me["name"], name.as_str());
    let (_, page) = admin(api, "GET", &q, None).await;
    assert_eq!(page["total"], 1, "{page}");
    drop_admin(store.as_ref(), api).await;
}

#[tokio::test]
async fn donations_in_memory() {
    flow(Arc::new(MemoryStore::default()), &tag()).await;
}

#[tokio::test]
async fn donations_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    flow(pg, &tag()).await;
}

/// Đợt khuyến mại (lấy mức cao hơn giữa bậc và đợt, đợt chỉ lần đầu) và mốc tích luỹ (thư quà riêng, không trả hai lần
/// khi báo lại), gán tay tính đợt theo giờ giao dịch, trang quản trị xem quà mốc đã gửi.
async fn promo_flow(store: Arc<dyn Store>, t: &str) {
    let now = game_core::common::time::now_ms();
    let hour = 3_600_000;
    let gift = Catalog::sample().items[0].id;
    let (game, web, api) = start_with(store.clone(), true, t, |cat| {
        let d = &mut cat.donate;
        d.promos = vec![
            Promo {
                name: "Đợt thử".into(),
                start: now - hour,
                end: now + hour,
                percent: 50,
                first_only: false,
            },
            Promo {
                name: "Lần đầu".into(),
                start: now - hour,
                end: now + hour,
                percent: 100,
                first_only: true,
            },
            Promo {
                name: "Đã hết".into(),
                start: now - 3 * hour,
                end: now - 2 * hour,
                percent: 900,
                first_only: false,
            },
        ];
        d.milestones = Milestones {
            period: MilestonePeriod::All,
            tiers: vec![
                MilestoneTier {
                    amount: 300_000,
                    kim: 9,
                    items: Vec::new(),
                },
                MilestoneTier {
                    amount: 150_000,
                    kim: 7,
                    items: vec![game_core::items::RewardItem::locked(gift, 2)],
                },
            ],
        };
    })
    .await;
    let user = format!("km_{t}");
    let (mut r, mut w) = new_player(game, &user, &format!("Km{}", &t[2..])).await;
    let c = store.character(&user).await.unwrap().unwrap();
    let send = |id: String, amount: u64| json!({ "transactions": [tx(&id, &format!("TNSQ {user}"), json!(amount), "IN")] });

    // Cửa sổ Nạp Kim: tỉ lệ, bậc thưởng và đợt tài khoản đang được (chưa nạp: đợt "Lần đầu" 100 %; đợt đã hết không có).
    let mut offer = async || {
        let got = exchange(&mut r, &mut w, c2s::DONATE_INFO, &[]).await;
        let info = client::donate::info(find(&got, s2c::DONATE_INFO))
            .unwrap()
            .expect("đang mở");
        (info.kim_per_thousand, info.bonus, info.promo)
    };
    assert_eq!(
        offer().await,
        (2, vec![(100_000, 10)], (100, "Lần đầu".to_string()))
    );

    // Lần đầu trong đợt: đợt "Lần đầu" 100 % cao hơn bậc 10 %: 100.000 × 2 / 1000 = 200, gấp đôi 400.
    let (status, _) = hook(web, Some(HOOK_SECRET), &send(format!("KM{t}A"), 100_000)).await;
    assert_eq!(status, 200);
    let a = row(store.as_ref(), &format!("KM{t}A")).await;
    assert_eq!(
        (a.status, a.kim, a.bonus_percent, a.promo.as_deref()),
        (DonationStatus::Credited, 400, 100, Some("Lần đầu"))
    );
    // Đã nạp trong đợt "Lần đầu": cửa sổ chuyển sang đợt thường.
    assert_eq!(offer().await.2, (50, "Đợt thử".to_string()));
    // Lần hai: đợt "Lần đầu" không tính nữa, "Đợt thử" 50 % → 300; tổng 200.000 vượt mốc 150.000.
    let (status, _) = hook(web, Some(HOOK_SECRET), &send(format!("KM{t}B"), 100_000)).await;
    assert_eq!(status, 200);
    let b = row(store.as_ref(), &format!("KM{t}B")).await;
    assert_eq!(
        (b.kim, b.bonus_percent, b.promo.as_deref()),
        (300, 50, Some("Đợt thử"))
    );
    // Tổng 400.000 vượt mốc 300.000; báo lại cùng giao dịch không gửi thêm.
    let c_tx = send(format!("KM{t}C"), 200_000);
    for _ in 0..2 {
        let (status, _) = hook(web, Some(HOOK_SECRET), &c_tx).await;
        assert_eq!(status, 200);
    }
    // Cộng thẳng (mặc định): 400 + 300 + (200.000 × 2 / 1000 = 400, "Đợt thử" 50 % → 600), không thư cảm ơn; báo lại
    // không cộng thêm.
    let kim = |store: Arc<dyn Store>, user: String| async move {
        store.character(&user).await.unwrap().unwrap().kim
    };
    assert_eq!(kim(store.clone(), user.clone()).await, c.kim + 1_300);
    let mails = store.mails(c.id, 50).await.unwrap();
    assert!(
        !mails.iter().any(|m| m.title == "Nạp Kim thành công"),
        "{mails:?}"
    );
    let mut ms: Vec<_> = mails
        .iter()
        .filter(|m| m.title == "Quà mốc nạp Kim")
        .map(|m| {
            (
                m.kim,
                m.items
                    .iter()
                    .map(|i| (i.item_id, i.qty))
                    .collect::<Vec<_>>(),
            )
        })
        .collect();
    ms.sort();
    assert_eq!(ms, vec![(7, vec![(gift, 2)]), (9, vec![])], "{mails:?}");
    assert!(mails
        .iter()
        .any(|m| m.title == "Quà mốc nạp Kim" && m.body.contains("150.000 đồng")));

    // Quản trị xem quà mốc đã gửi.
    let (status, page) = admin(api, "GET", "/donations/milestones?limit=200", None).await;
    assert_eq!(status, 200, "{page}");
    let mine: Vec<_> = page["items"]
        .as_array()
        .unwrap()
        .iter()
        .filter(|m| m["username"] == user.as_str())
        .map(|m| {
            (
                m["amount"].as_u64().unwrap(),
                m["txId"].as_str().unwrap().to_string(),
                m["period"].clone(),
            )
        })
        .collect();
    assert_eq!(
        mine,
        vec![
            (300_000, format!("KM{t}C"), json!("all")),
            (150_000, format!("KM{t}B"), json!("all")),
        ],
        "{page}"
    );

    // Gán tay giao dịch không khớp: Kim tính như webhook (đợt "Đợt thử" theo giờ giao dịch), ghi tên đợt.
    let lost =
        json!({ "transactions": [tx(&format!("KM{t}D"), "chuyen khoan", json!(50_000), "IN")] });
    let (status, _) = hook(web, Some(HOOK_SECRET), &lost).await;
    assert_eq!(status, 200);
    let d_id = row(store.as_ref(), &format!("KM{t}D")).await.id;
    let (status, d) = admin(
        api,
        "POST",
        &format!("/donations/{d_id}/assign"),
        Some(json!({ "username": user })),
    )
    .await;
    assert_eq!(status, 200, "{d}");
    assert_eq!(
        (&d["kim"], &d["bonusPercent"], &d["promo"], &d["status"]),
        (
            &json!(150),
            &json!(50),
            &json!("Đợt thử"),
            &json!("credited")
        ),
        "{d}"
    );

    // Gán tay với Kim nhập tay: không còn mức thưởng hay tên đợt của bản xem trước (dòng chưa khớp tính như chưa
    // ủng hộ lần nào, nên xem trước là đợt "Lần đầu").
    let lost =
        json!({ "transactions": [tx(&format!("KM{t}G"), "chuyen khoan", json!(50_000), "IN")] });
    let (status, _) = hook(web, Some(HOOK_SECRET), &lost).await;
    assert_eq!(status, 200);
    let g = row(store.as_ref(), &format!("KM{t}G")).await;
    assert_eq!(g.promo.as_deref(), Some("Lần đầu"));
    let (status, d) = admin(
        api,
        "POST",
        &format!("/donations/{}/assign", g.id),
        Some(json!({ "username": user, "kim": 77 })),
    )
    .await;
    assert_eq!(status, 200, "{d}");
    assert_eq!(
        (&d["kim"], &d["bonusPercent"], &d["promo"]),
        (&json!(77), &json!(0), &json!(null)),
        "{d}"
    );

    assert_eq!(
        kim(store.clone(), user.clone()).await,
        c.kim + 1_300 + 150 + 77
    );

    // Ví Kim đầy: không cộng (mất phần vượt), gửi thư cảm ơn thay; dòng vẫn `credited`.
    store
        .update_player(
            c.id,
            Box::new(|p| p.character.kim = game_core::data::XU_MAX),
        )
        .await
        .unwrap();
    let (status, _) = hook(web, Some(HOOK_SECRET), &send(format!("KM{t}H"), 50_000)).await;
    assert_eq!(status, 200);
    let h = row(store.as_ref(), &format!("KM{t}H")).await;
    assert_eq!(h.status, DonationStatus::Credited);
    assert_eq!(
        kim(store.clone(), user.clone()).await,
        game_core::data::XU_MAX
    );
    let thanks: Vec<_> = store
        .mails(c.id, 50)
        .await
        .unwrap()
        .into_iter()
        .filter(|m| m.title == "Nạp Kim thành công")
        .collect();
    assert_eq!(thanks.len(), 1, "{thanks:?}");
    assert_eq!(thanks[0].kim, h.kim);

    // Dòng lỗi mà thư cảm ơn đã gửi ở lần trước (ví đầy, hay lúc còn gửi qua thư; thư đã xoá thì khoá vẫn còn): Gửi lại
    // chỉ đổi dòng, không cộng thêm Kim.
    store
        .update_player(c.id, Box::new(|p| p.character.kim = 0))
        .await
        .unwrap();
    let (m_row, _) = store
        .donation_insert(game_storage::NewDonation {
            tx_id: format!("KM{t}M"),
            description: format!("TNSQ {user}"),
            amount: 50_000,
            incoming: true,
            status: DonationStatus::Failed,
            username: Some(user.clone()),
            character_id: Some(c.id),
            kim: 100,
            bonus_percent: 0,
            promo: None,
            note: None,
            at: now,
        })
        .await
        .unwrap();
    let mail = game_core::mail::NewMail {
        kim: 100,
        ..game_core::mail::NewMail::system("Hệ thống", "Nạp Kim thành công", "")
    }
    .with_key(m_row.mail_key());
    let sent = store.send_mail(c.id, mail, now).await.unwrap().unwrap();
    store.delete_mail(c.id, sent.id, now).await.unwrap();
    let (status, body) = admin(api, "POST", &format!("/donations/{}/retry", m_row.id), None).await;
    assert_eq!(status, 200, "{body}");
    assert_eq!(
        row(store.as_ref(), &format!("KM{t}M")).await.status,
        DonationStatus::Credited
    );
    assert_eq!(kim(store.clone(), user.clone()).await, 0);

    // Hai giao dịch của một người trong cùng một lô (có thể cùng mili giây): chỉ giao dịch đầu được đợt "Lần đầu".
    let other = format!("kn_{t}");
    let (_r2, _w2) = new_player(game, &other, &format!("Kn{}", &t[2..])).await;
    // Một giao dịch ghi sai nội dung tới trước (chưa khớp ai), gán tay sau ở dưới.
    let early =
        json!({ "transactions": [tx(&format!("KM{t}P"), "chuyen khoan", json!(50_000), "IN")] });
    let (status, _) = hook(web, Some(HOOK_SECRET), &early).await;
    assert_eq!(status, 200);
    tokio::time::sleep(std::time::Duration::from_millis(5)).await;
    let pair = json!({ "transactions": [
        tx(&format!("KM{t}E"), &format!("TNSQ {other}"), json!(50_000), "IN"),
        tx(&format!("KM{t}F"), &format!("TNSQ {other}"), json!(50_000), "IN"),
    ] });
    let (status, _) = hook(web, Some(HOOK_SECRET), &pair).await;
    assert_eq!(status, 200);
    let e = row(store.as_ref(), &format!("KM{t}E")).await;
    let f = row(store.as_ref(), &format!("KM{t}F")).await;
    assert_eq!(
        (e.promo.as_deref(), f.promo.as_deref()),
        (Some("Lần đầu"), Some("Đợt thử"))
    );
    // Gán tay giao dịch sớm hơn sau khi E đã nhận đợt "Lần đầu": không được đợt "Lần đầu" lần nữa, chỉ "Đợt thử".
    let p_id = row(store.as_ref(), &format!("KM{t}P")).await.id;
    let (status, d) = admin(
        api,
        "POST",
        &format!("/donations/{p_id}/assign"),
        Some(json!({ "username": other })),
    )
    .await;
    assert_eq!(status, 200, "{d}");
    assert_eq!(
        (&d["kim"], &d["bonusPercent"], &d["promo"]),
        (&json!(150), &json!(50), &json!("Đợt thử")),
        "{d}"
    );
    drop_admin(store.as_ref(), api).await;
}

#[tokio::test]
async fn promos_and_milestones_in_memory() {
    promo_flow(Arc::new(MemoryStore::default()), &tag()).await;
}

#[tokio::test]
async fn promos_and_milestones_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    promo_flow(pg, &tag()).await;
}

/// Chưa đặt khoá webhook: 503, không ghi gì.
#[tokio::test]
async fn the_webhook_is_off_without_a_secret() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let (_game, web, api) = start_all(store.clone(), false, &tag()).await;
    let body = json!({ "transactions": [tx("FT1", "TNSQ abcdef", json!(50000), "IN")] });
    let (status, reply) = hook(web, Some("bat-ky"), &body).await;
    assert_eq!((status, &reply["status"]), (503, &json!(false)));
    assert_eq!(store.donation_last().await.unwrap(), None);
    let (_, page) = admin(api, "GET", "/donations", None).await;
    assert_eq!(page["webhook"], false, "{page}");
    let (_, k) = admin(api, "GET", "/donations/webhook-key", None).await;
    assert_eq!(
        (&k["active"], &k["source"], &k["env"]),
        (&json!(false), &Value::Null, &json!(false)),
        "{k}"
    );
}

/// Khoá đặt trên trang quản trị: dùng ngay thay khoá của biến môi trường, server chỉ giữ băm, lịch sử thao tác không có
/// khoá, khởi động lại vẫn còn, xoá thì về khoá của biến môi trường.
async fn admin_key(store: Arc<dyn Store>, t: &str) {
    let (_game, web, api) = start_all(store.clone(), true, t).await;
    let user = api.user;
    let (status, k) = admin(api, "GET", "/donations/webhook-key", None).await;
    assert_eq!(status, 200, "{k}");
    assert_eq!(
        (&k["active"], &k["source"], &k["hint"], &k["env"]),
        (&json!(true), &json!("env"), &json!("code"), &json!(true)),
        "{k}"
    );
    assert_eq!(k["path"], HOOK);

    for bad in ["ngan", "khoa co dau cach o giua 123"] {
        let (status, e) = admin(
            api,
            "PUT",
            "/donations/webhook-key",
            Some(json!({ "secret": bad })),
        )
        .await;
        assert_eq!(status, 400, "{bad}: {e}");
    }

    let key = format!("khoa-trang-quan-tri-{t}-ab12");
    let (status, k) = admin(
        api,
        "PUT",
        "/donations/webhook-key",
        Some(json!({ "secret": format!("  {key} ") })),
    )
    .await;
    assert_eq!(status, 200, "{k}");
    assert_eq!(
        (&k["source"], &k["hint"], &k["updatedBy"]),
        (&json!("admin"), &json!("ab12"), &json!(user)),
        "{k}"
    );
    let body = |id: &str| json!({ "transactions": [tx(id, "TNSQ khong ai", json!(50000), "IN")] });
    let (status, _) = hook(web, Some(HOOK_SECRET), &body(&format!("KA{t}"))).await;
    assert_eq!(status, 401, "khoá biến môi trường không dùng nữa");
    let (status, reply) = hook(web, Some(&key), &body(&format!("KB{t}"))).await;
    assert_eq!(status, 200, "{reply}");
    row(store.as_ref(), &format!("KB{t}")).await;

    let f = game_storage::AuditFilter {
        action: "donation.webhook_key".into(),
        actor: user.to_string(),
        ..Default::default()
    };
    let logs = store.audit_list(&f, 50, 0).await.unwrap();
    assert_eq!(logs.rows.len(), 3, "2 lần sai + 1 lần đặt");
    for l in &logs.rows {
        let all = format!("{} {}", l.request, l.result.clone().unwrap_or_default());
        assert!(!all.contains(&key) && !all.contains(HOOK_SECRET), "{all}");
    }
    let saved = store.donate_webhook_key().await.unwrap().unwrap();
    assert_eq!(saved.hash, game_server::donate::hash_key(&key));

    // Khởi động lại (Shared mới, cùng database): khoá đã lưu được nạp.
    let again = Shared::new(store.clone());
    again.apply_saved().await.unwrap();
    assert_eq!(
        again.donate_keys.check(&key),
        game_server::donate::KeyCheck::Ok
    );

    let (status, k) = admin(
        api,
        "PUT",
        "/donations/webhook-key",
        Some(json!({ "secret": null })),
    )
    .await;
    assert_eq!(status, 200, "{k}");
    assert_eq!(
        (&k["source"], &k["updatedBy"]),
        (&json!("env"), &Value::Null)
    );
    let (status, _) = hook(web, Some(HOOK_SECRET), &body(&format!("KC{t}"))).await;
    assert_eq!(
        status, 200,
        "xoá khoá trang quản trị thì về khoá biến môi trường"
    );
    assert_eq!(store.donate_webhook_key().await.unwrap(), None);
}

#[tokio::test]
async fn the_admin_page_sets_the_webhook_key_in_memory() {
    admin_key(Arc::new(MemoryStore::default()), &tag()).await;
}

#[tokio::test]
async fn the_admin_page_sets_the_webhook_key_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    admin_key(pg, &tag()).await;
}

/// Nút Nạp Kim trong game: mặc định không gửi gì; quản trị bật Android thì người đang online nhận ngay và lần vào game sau
/// cũng nhận; đóng donate thì nút ẩn ngay với mọi người.
#[tokio::test]
async fn the_game_button_follows_the_admin_switches() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let t = tag();
    let (game, _web, api) = start_all(store.clone(), false, &t).await;
    let user = format!("nd_{t}");
    let (mut r, mut w) = new_player(game, &user, &format!("Nd{}", &t[2..])).await;
    let got = exchange(&mut r, &mut w, c2s::PING, &[0; 4]).await;
    assert!(all(&got, s2c::DONATE_BUTTON).is_empty(), "mặc định tắt");

    let save = async |value: Value| {
        let (status, now) = admin(api, "GET", "/config/donate", None).await;
        assert_eq!(status, 200, "{now}");
        let body = json!({ "value": value, "version": now["version"] });
        let (status, out) = admin(api, "PUT", "/config/donate", Some(body)).await;
        assert_eq!(status, 200, "{out}");
    };
    let (_, now) = admin(api, "GET", "/config/donate", None).await;
    let mut value = now["value"].clone();
    assert_eq!(
        value["game_button"],
        json!({ "android": false, "ios": false, "pc": false })
    );
    value["game_button"]["android"] = json!(true);
    save(value.clone()).await;
    let got = until_button(&mut r).await;
    assert_eq!(got, GameButton::ANDROID);

    drop((r, w));
    let (mut r, mut w) = login(game, &user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(
        client::donate::button(find(&got, s2c::DONATE_BUTTON)),
        Some(GameButton::ANDROID)
    );

    // Cửa sổ Nạp Kim: ngân hàng, nội dung có tên tài khoản, các mức tiền, tỉ lệ Kim và bậc thưởng; không có đợt.
    let got = exchange(&mut r, &mut w, c2s::DONATE_INFO, &[]).await;
    let info = client::donate::info(find(&got, s2c::DONATE_INFO))
        .unwrap()
        .expect("đang mở");
    let r0 = rules();
    assert_eq!(info.memo, format!("TNSQ {user}"));
    assert_eq!(
        (info.bin, info.account_number, info.account_name),
        (
            r0.bank.bin.clone(),
            r0.bank.account_number.clone(),
            r0.bank.account_name.clone()
        )
    );
    assert_eq!(
        (info.min, info.step, info.presets),
        (r0.min_amount, r0.step_amount, r0.presets.clone())
    );
    assert_eq!(
        (info.kim_per_thousand, info.bonus, info.promo),
        (2, vec![(100_000, 10)], (0, String::new()))
    );

    value["enabled"] = json!(false);
    save(value).await;
    assert_eq!(until_button(&mut r).await, 0);
    let got = exchange(&mut r, &mut w, c2s::DONATE_INFO, &[]).await;
    assert_eq!(
        client::donate::info(find(&got, s2c::DONATE_INFO)),
        Some(None)
    );
}

/// Đọc tới gói DonateButton kế.
async fn until_button(r: &mut tokio::net::tcp::OwnedReadHalf) -> u8 {
    tokio::time::timeout(Duration::from_secs(10), async {
        loop {
            let f = read_frame(r).await.unwrap();
            if f.opcode == s2c::DONATE_BUTTON {
                return client::donate::button(&f.payload).unwrap();
            }
        }
    })
    .await
    .expect("DonateButton tới kịp")
}
