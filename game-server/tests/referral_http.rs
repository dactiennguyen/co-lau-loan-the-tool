//! Mã giới thiệu (docs/rules/referral.md) qua gói thật và HTTP thật: nhập mã trong game và trên web, các lý do từ chối, mỗi lần
//! ủng hộ thưởng cho cả hai bên đúng một lần (qua thư hay cộng thẳng) và dừng ở mức tối đa, trang quản trị xem, tìm, gỡ và đổi tỉ lệ; trên bộ
//! nhớ và PostgreSQL (`TEST_DATABASE_URL`).

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::{Catalog, XU_MAX};
use game_core::donate::{BankInfo, BonusTier, DonateRules};
use game_core::referral::ReferralRules;
use game_protocol::{c2s, s2c};
use game_public::Public;
use game_server::client::device::{device_report, Machine};
use game_server::client::{self, read_frame, referral::Info};
use game_server::{serve, Shared};
use game_storage::{MemoryStore, PgStore, ReferralAdd, ReferralCredit, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

const HOOK: &str = "/api/v1/donate/webhook/sieuthicode";
const HOOK_SECRET: &str = "khoa-webhook-sieuthicode";
const SESSION: &[u8] = b"khoa-thu-phien-dang-nhap-du-32-byte!!";
const REFERRAL: &str = "/api/v1/referral";

fn tag() -> String {
    let ns = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_nanos();
    format!("{:08}", ns / 1000 % 100_000_000)
}

/// Cổng game, web và quản trị chung một `Shared`: 2 Kim mỗi 1.000 đồng, bậc 100.000 đồng thưởng 10 %.
async fn start_all(store: Arc<dyn Store>, t: &str) -> (SocketAddr, SocketAddr, AdminApi) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let public = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), &format!("gt_{t}")).await;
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
    cat.donate = DonateRules {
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
    };
    cat.referral = ReferralRules::default();
    let shared = Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(cat)
        .with_seed(42);
    tokio::spawn(serve(game, shared.clone()));
    let a = Admin::new(shared.clone(), "bộ nhớ")
        .with_iterations(1_000)
        .with_jwt_secret(ADMIN_JWT_SECRET);
    tokio::spawn(game_admin::serve(admin, a, None));
    let p = Public::new(shared)
        .with_requests_per_min(0)
        .with_session_secret(SESSION)
        .with_donate_secret(HOOK_SECRET);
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

/// Sửa vài ô của mục cấu hình `referral`.
async fn save(api: AdminApi, edit: impl FnOnce(&mut Value)) {
    let (status, now) = admin(api, "GET", "/config/referral", None).await;
    assert_eq!(status, 200, "{now}");
    let mut value = now["value"].clone();
    edit(&mut value);
    let body = json!({ "value": value, "version": now["version"] });
    let (status, out) = admin(api, "PUT", "/config/referral", Some(body)).await;
    assert_eq!(status, 200, "{out}");
}

/// Nhập mã trong game: các câu báo và ReferralInfo.
async fn enter_code(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    code: &str,
) -> (Vec<String>, Info) {
    let got = exchange(r, w, c2s::REFERRAL, &client::referral::enter(code)).await;
    let notices = all(&got, s2c::NOTICE)
        .into_iter()
        .filter_map(client::notice)
        .collect();
    let info = client::referral::info(find(&got, s2c::REFERRAL_INFO)).unwrap();
    (notices, info.expect("đang bật"))
}

async fn info(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Option<Info> {
    let got = exchange(r, w, c2s::REFERRAL, &client::referral::ask()).await;
    client::referral::info(find(&got, s2c::REFERRAL_INFO)).unwrap()
}

/// Chờ gói ReferralState khi quản trị lưu cấu hình.
async fn until_state(r: &mut OwnedReadHalf) -> bool {
    tokio::time::timeout(Duration::from_secs(10), async {
        loop {
            let f = read_frame(r).await.unwrap();
            if f.opcode == s2c::REFERRAL_STATE {
                return client::referral::state(&f.payload).unwrap();
            }
        }
    })
    .await
    .expect("ReferralState tới kịp")
}

/// Kim của các thư quà giới thiệu của `id`, mới trước.
async fn gifts(store: &dyn Store, id: i64) -> Vec<u64> {
    let mails = store.mails(id, 50).await.unwrap();
    mails
        .iter()
        .filter(|m| m.title == "Quà mã giới thiệu")
        .map(|m| m.kim)
        .collect()
}

async fn flow(store: Arc<dyn Store>, t: &str) {
    let (game, web, api) = start_all(store.clone(), t).await;
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("gt{x}{t}"))
        .collect();
    let names: Vec<String> = ["A", "B", "C"].iter().map(|x| format!("G{x}{t}")).collect();
    let (mut ar, mut aw) = new_player(game, &users[0], &names[0]).await;
    let (mut br, mut bw) = new_player(game, &users[1], &names[1]).await;
    let (mut cr, mut cw) = new_player(game, &users[2], &names[2]).await;
    let mut ids = Vec::new();
    for u in &users {
        ids.push(store.character(u).await.unwrap().unwrap().id);
    }
    let cookie = web_login(web, &users[2]).await;
    let post = |body: Value| {
        let extra = format!("{cookie}Content-Type: application/json\r\n");
        async move { http(web, "POST", REFERRAL, &extra, &body.to_string()).await }
    };

    // Mặc định tắt: game và web đều không cho nhập.
    assert_eq!(info(&mut br, &mut bw).await, None);
    assert_eq!(store.referral_by_code("KTRMQB").await.unwrap(), None);
    let (status, v, _) = http(web, "GET", REFERRAL, &cookie, "").await;
    assert_eq!((status, &v["data"]["enabled"]), (200, &json!(false)), "{v}");
    let (status, v, _) = post(json!({ "code": "KTRMQB" })).await;
    assert_eq!(
        (status, &v["error"], &v["details"]["field"]),
        (400, &json!("Mã giới thiệu đang tạm đóng"), &json!("code"))
    );
    assert_eq!(http(web, "GET", REFERRAL, "", "").await.0, 401);

    // Bật trong admin: người đang chơi nhận trạng thái ngay, lần vào sau cũng nhận.
    save(api, |v| {
        assert_eq!((&v["percent"], &v["via_mail"]), (&json!(5), &json!(true)));
        v["enabled"] = json!(true);
        v["percent"] = json!(10);
    })
    .await;
    assert!(until_state(&mut br).await);
    drop((ar, aw));
    (ar, aw) = login(game, &users[0]).await;
    let got = exchange(&mut ar, &mut aw, c2s::ENTER_GAME, &[]).await;
    let state = client::referral::state(find(&got, s2c::REFERRAL_STATE));
    assert_eq!(state, Some(true));

    let mine = info(&mut br, &mut bw).await.unwrap();
    assert_eq!((mine.percent, mine.invitee_percent, mine.days), (10, 5, 0));
    // Mỗi người một mã 6 chữ in hoa, hỏi lại vẫn mã đó; mã đã có chủ thì không cấp cho người khác.
    let codes = [
        info(&mut ar, &mut aw).await.unwrap().code,
        mine.code.clone(),
        info(&mut cr, &mut cw).await.unwrap().code,
    ];
    let code = |i: usize| codes[i].clone();
    for (i, c) in codes.iter().enumerate() {
        assert_eq!(game_core::referral::parse_code(c).as_ref(), Ok(c));
        assert_eq!(codes.iter().filter(|x| *x == c).count(), 1, "{codes:?}");
        let kept = store.referral_code(ids[i], "ZZZZZZ".into()).await.unwrap();
        assert_eq!(kept.as_ref(), Some(c));
    }
    assert_eq!(info(&mut br, &mut bw).await.unwrap().code, codes[1]);
    assert_eq!(store.referral_code(i64::MAX, code(0)).await.unwrap(), None);
    let user = format!("gtd{t}");
    let (dr, dw) = new_player(game, &user, &format!("GD{t}")).await;
    let d = store.character(&user).await.unwrap().unwrap().id;
    assert_eq!(store.referral_code(d, code(0)).await.unwrap(), None);
    drop((dr, dw));
    assert_eq!((mine.inviter.as_str(), mine.refused.as_str()), ("", ""));

    // Mã sai, mã của mình, mã không có ai.
    for (text, why) in [
        ("100000051", "Mã giới thiệu gồm 6 chữ cái, không có số"),
        (code(1).as_str(), "Không nhập được mã của chính mình"),
        ("AEIOUY", "Không có người chơi nào có mã này"),
    ] {
        let (notices, now) = enter_code(&mut br, &mut bw, text).await;
        assert_eq!(notices, [why], "{text}");
        assert_eq!(now.inviter, "");
    }

    // B nhập mã của A trong game (chữ thường, có dấu cách xen giữa), chỉ một lần; A không nhập lại mã của B.
    let spaced = format!(" {} {}", &code(0)[..3], &code(0)[3..]).to_lowercase();
    let (notices, now) = enter_code(&mut br, &mut bw, &spaced).await;
    assert_eq!(notices, [format!("Đã nhập mã giới thiệu của {}", names[0])]);
    assert_eq!(now.inviter, names[0]);
    let (notices, now) = enter_code(&mut br, &mut bw, &code(2)).await;
    assert_eq!(notices, ["Bạn đã nhập mã giới thiệu rồi"]);
    assert_eq!(now.inviter, names[0]);
    let (notices, _) = enter_code(&mut ar, &mut aw, &code(1)).await;
    assert_eq!(notices.len(), 1);
    assert!(
        notices[0].starts_with("Người này đã nhập mã"),
        "{notices:?}"
    );

    // C nhập trên web. Web không nói Kim hay tỉ lệ.
    let (_, v, _) = http(web, "GET", REFERRAL, &cookie, "").await;
    assert_eq!(
        v["data"],
        json!({ "enabled": true, "code": code(2), "inviter": null, "canEnter": true, "refused": null, "invited": 0 })
    );
    let (status, v, _) = post(json!({ "code": code(0) })).await;
    assert_eq!(status, 200, "{v}");
    assert_eq!(
        v["data"],
        json!({ "enabled": true, "code": code(2), "inviter": names[0], "canEnter": false, "refused": null, "invited": 0 })
    );
    assert_eq!(post(json!({ "code": code(1) })).await.0, 400);

    // B ủng hộ 100.000: Kim gốc 200 (thưởng bậc 10 % không tính), A nhận 20, B nhận 10. Báo lại không gửi thêm.
    let send = |id: &str, amount: u64| {
        json!({ "transactions": [{
            "transactionID": format!("GT{t}{id}"), "description": format!("TNSQ {}", users[1]),
            "amount": amount, "type": "IN"
        }] })
    };
    for _ in 0..2 {
        let (status, _) = hook(web, Some(HOOK_SECRET), &send("A", 100_000)).await;
        assert_eq!(status, 200);
    }
    assert_eq!(gifts(store.as_ref(), ids[0]).await, [20]);
    assert_eq!(gifts(store.as_ref(), ids[1]).await, [10]);
    let mail = store.mails(ids[0], 50).await.unwrap();
    let mail = mail.iter().find(|m| m.kim == 20).unwrap();
    assert!(mail.body.contains(&names[1]), "{}", mail.body);
    let now = info(&mut ar, &mut aw).await.unwrap();
    assert_eq!((now.invited, now.kim), (2, 20));
    let mut rows = now.rows.clone();
    rows.sort();
    assert_eq!(rows, [(names[1].clone(), 1, 20), (names[2].clone(), 1, 0)]);

    // Đổi tỉ lệ và mức tối đa 50 Kim mỗi người: lần sau 20 % của 400 = 80, chỉ còn 30.
    save(api, |v| {
        v["percent"] = json!(20);
        v["invitee_percent"] = json!(0);
        v["cap"] = json!(50);
    })
    .await;
    for (id, a) in [("B", vec![30, 20]), ("C", vec![30, 20])] {
        hook(web, Some(HOOK_SECRET), &send(id, 200_000)).await;
        assert_eq!(gifts(store.as_ref(), ids[0]).await, a, "{id}");
        assert_eq!(gifts(store.as_ref(), ids[1]).await, [10], "{id}");
    }

    // Quản trị: tìm theo tên hay mã, tổng, gỡ.
    for q in [names[1].to_lowercase(), (100_000_000 + ids[1]).to_string()] {
        let (status, page) = admin(api, "GET", &format!("/referrals?search={q}"), None).await;
        assert_eq!((status, &page["total"]), (200, &json!(1)), "{page}");
        let x = &page["items"][0];
        assert_eq!(
            (
                &x["inviteeName"],
                &x["inviterName"],
                &x["inviterId"],
                &x["code"]
            ),
            (
                &json!(names[1]),
                &json!(names[0]),
                &json!(ids[0]),
                &json!(code(0))
            )
        );
        assert_eq!(
            (
                &x["donations"],
                &x["amount"],
                &x["inviterKim"],
                &x["inviteeKim"]
            ),
            (&json!(3), &json!(500_000), &json!(50), &json!(10))
        );
    }
    for q in [
        (100_000_000 + ids[0]).to_string(),
        code(0),
        code(0).to_lowercase(),
    ] {
        let (_, page) = admin(api, "GET", &format!("/referrals?search={q}"), None).await;
        assert_eq!(page["total"], 2, "tìm theo người giới thiệu {q}: {page}");
    }
    let (status, s) = admin(api, "GET", "/referrals/stats", None).await;
    assert_eq!((status, &s["kimPerThousand"]), (200, &json!(2)));
    let top = s["top"].as_array().unwrap();
    let a = top.iter().find(|x| x["inviterId"] == json!(ids[0]));
    // Database dùng chung có thể đã đầy 20 người đứng đầu.
    if let Some(a) = a.or_else(|| (top.len() < 20).then(|| panic!("{s}"))) {
        assert_eq!(
            (&a["invited"], &a["amount"], &a["kim"]),
            (&json!(2), &json!(500_000), &json!(50))
        );
    }
    let path = format!("/referrals/{}", ids[1]);
    assert_eq!(admin(api, "DELETE", &path, None).await.0, 200);
    assert_eq!(admin(api, "DELETE", &path, None).await.0, 404);
    save(api, |v| v["cap"] = json!(0)).await;
    hook(web, Some(HOOK_SECRET), &send("D", 100_000)).await;
    assert_eq!(gifts(store.as_ref(), ids[0]).await, [30, 20], "đã gỡ");
    assert_eq!(info(&mut br, &mut bw).await.unwrap().inviter, "");

    // Số sai bị từ chối.
    let (_, now) = admin(api, "GET", "/config/referral", None).await;
    let mut value = now["value"].clone();
    value["percent"] = json!(101);
    let body = json!({ "value": value, "version": now["version"] });
    let (status, _) = admin(api, "PUT", "/config/referral", Some(body)).await;
    assert_ne!(status, 200);

    // Cùng máy thì không giới thiệu cho nhau (A và B báo cùng một mã máy).
    let id = format!("{:0>32}", format!("{t}abc"));
    let machine = Machine {
        model: "Pixel 7",
        os: "Android OS 14 / API-34",
        id: &id,
    };
    for (r, w) in [(&mut br, &mut bw), (&mut cr, &mut cw)] {
        let body = device_report(1, 0, 0, "0.1.118", machine, &[]);
        exchange(r, w, c2s::DEVICE_REPORT, &body).await;
    }
    tokio::time::timeout(Duration::from_secs(10), async {
        while store.login_devices(&users[1], 0).await.unwrap().len() < 2 {
            tokio::time::sleep(Duration::from_millis(100)).await;
        }
    })
    .await
    .expect("lịch sử đăng nhập ghi kịp");
    let (notices, _) = enter_code(&mut br, &mut bw, &code(2)).await;
    assert_eq!(notices.len(), 1);
    assert!(notices[0].contains("cùng một máy"), "{notices:?}");
    save(api, |v| v["block_same_device"] = json!(false)).await;
    let (_, now) = enter_code(&mut br, &mut bw, &code(2)).await;
    assert_eq!(now.inviter, names[2]);

    // Không gửi thư: B ủng hộ 100.000, C được cộng thẳng 20 và thấy thông báo, B được 10 ngoài 220 của mình. Báo lại không cộng thêm.
    save(api, |v| {
        v["via_mail"] = json!(false);
        v["percent"] = json!(10);
        v["invitee_percent"] = json!(5);
    })
    .await;
    let kim = |u: usize| {
        let (store, name) = (store.clone(), users[u].clone());
        async move { store.character(&name).await.unwrap().unwrap().kim }
    };
    let (b, c) = (kim(1).await, kim(2).await);
    for _ in 0..2 {
        hook(web, Some(HOOK_SECRET), &send("E", 100_000)).await;
        assert_eq!((kim(1).await - b, kim(2).await - c), (230, 20));
    }
    let note = tokio::time::timeout(Duration::from_secs(10), async {
        loop {
            let f = read_frame(&mut cr).await.unwrap();
            if f.opcode == s2c::NOTICE {
                return client::notice(&f.payload).unwrap();
            }
        }
    })
    .await
    .expect("thông báo tới kịp");
    assert!(
        note.contains(&names[1]) && note.contains("20 Kim"),
        "{note}"
    );
    assert!(gifts(store.as_ref(), ids[2]).await.is_empty());
    assert_eq!(gifts(store.as_ref(), ids[1]).await, [10]);

    // Phần lẻ: 15.000 đồng ra 30 Kim gốc, 5 % là 1,5. Lần đầu nhận 1, lần sau 2.
    save(api, |v| v["percent"] = json!(5)).await;
    let c = kim(2).await;
    for (id, more) in [("G", 1), ("H", 3)] {
        hook(web, Some(HOOK_SECRET), &send(id, 15_000)).await;
        assert_eq!(kim(2).await - c, more, "{id}");
    }
    save(api, |v| v["percent"] = json!(10)).await;

    // Ví đầy thì vẫn gửi thư; thư đã gửi thì lần sau không cộng thẳng nữa, kể cả khi ví đã có chỗ.
    let fill = |kim: u64| store.update_player(ids[2], Box::new(move |p| p.character.kim = kim));
    fill(XU_MAX).await.unwrap();
    hook(web, Some(HOOK_SECRET), &send("F", 100_000)).await;
    assert_eq!(gifts(store.as_ref(), ids[2]).await, [20]);
    fill(0).await.unwrap();
    let tx = format!("GT{t}F");
    let again = |to: i64| {
        let (store, tx) = (store.clone(), tx.clone());
        async move {
            let key = game_core::referral::mail_key(&tx);
            store.referral_credit(&tx, to, 20, &key).await.unwrap()
        }
    };
    assert_eq!(again(ids[2]).await, ReferralCredit::Mailed);
    assert_eq!(again(ids[1]).await, ReferralCredit::Gone, "đã cộng");
    assert_eq!(again(ids[0]).await, ReferralCredit::Gone, "người ngoài");
    assert_eq!(kim(2).await, 0);

    // Hai người nhập mã của nhau cùng lúc: chỉ một người được.
    for (a, b) in [(0, 1), (1, 2), (0, 2)] {
        for x in ids.iter() {
            store.referral_remove(*x).await.unwrap();
        }
        let (x, y) = tokio::join!(
            store.referral_add(ids[a], ids[b], 1),
            store.referral_add(ids[b], ids[a], 1)
        );
        let mut got = [x.unwrap(), y.unwrap()];
        got.sort_by_key(|r| *r != ReferralAdd::Added);
        assert_eq!(got, [ReferralAdd::Added, ReferralAdd::Mutual]);
    }

    drop_admin(store.as_ref(), api).await;
}

#[tokio::test]
async fn referrals_in_memory() {
    flow(Arc::new(MemoryStore::default()), &tag()).await;
}

#[tokio::test]
async fn referrals_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    flow(pg, &tag()).await;
}
