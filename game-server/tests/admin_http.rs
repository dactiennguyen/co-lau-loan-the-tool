//! API quản trị qua HTTP thật, cùng tiến trình với cổng game (docs/rules/admin.md): thư tới người đang online,
//! sửa khi online, đẩy ra rồi sửa, khoá tài khoản; trên bộ nhớ và PostgreSQL.

mod common;

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_admin::Admin;
use game_core::data::Catalog;
use game_protocol::{c2s, s2c, Frame, Reader};
use game_server::client::{self, read_frame};
use game_server::{serve, Shared};
use game_storage::{MemoryStore, PgStore, Store};
use serde_json::{json, Value};
use tokio::io::{AsyncReadExt, AsyncWriteExt};
use tokio::net::tcp::OwnedReadHalf;
use tokio::net::{TcpListener, TcpStream};

/// Cổng game và cổng admin dùng chung một `Shared`.
async fn start_both(store: Arc<dyn Store>, tag: &str) -> (SocketAddr, AdminApi) {
    let game = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let admin = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let (user, id, pwd) = test_admin(store.as_ref(), &format!("http_{tag}")).await;
    let addrs = (
        game.local_addr().unwrap(),
        AdminApi {
            addr: admin.local_addr().unwrap(),
            user,
            id,
            pwd,
        },
    );
    let shared = Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(Catalog::sample())
        .with_seed(42);
    tokio::spawn(serve(game, shared.clone()));
    let a = Admin::new(shared, "bộ nhớ")
        .with_iterations(1_000)
        .with_jwt_secret(ADMIN_JWT_SECRET);
    tokio::spawn(game_admin::serve(admin, a, None));
    addrs
}

/// HTTP/1.1 tối thiểu (một request mỗi kết nối) để khỏi thêm thư viện client.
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
    assert_eq!(v["status"], status, "envelope: {v}");
    // Thành công thì trả `data`; lỗi thì cả envelope (có `error`).
    if v["success"] == true {
        (status, v["data"].clone())
    } else {
        (status, v)
    }
}

/// Đọc gói tới khi gặp `opcode` (bỏ qua gói khác, như quái, người chơi).
async fn until(r: &mut OwnedReadHalf, opcode: u16) -> Frame {
    tokio::time::timeout(Duration::from_secs(20), async {
        loop {
            let f = read_frame(r).await.expect("kết nối còn mở");
            if f.opcode == opcode {
                return f;
            }
        }
    })
    .await
    .unwrap_or_else(|_| panic!("không nhận được gói {opcode}"))
}

async fn id_of(store: &dyn Store, user: &str) -> i64 {
    store.character(user).await.unwrap().unwrap().id
}

async fn flow(store: Arc<dyn Store>, tag: &str) {
    let (game, admin) = start_both(store.clone(), tag).await;
    let user = format!("ad{tag}");
    let (mut r, w) = new_player(game, &user, &format!("Quan{tag}")).await;
    let id = id_of(store.as_ref(), &user).await;

    let (st, s) = http(admin, "GET", "/api/v1/admin/dashboard/overview", None).await;
    assert_eq!(st, 200);
    assert_eq!(s["online"], 1, "{s}");
    let (_, p) = http(admin, "GET", &format!("/api/v1/admin/players/{id}"), None).await;
    assert_eq!(p["online"], true, "{p}");

    // Thư tới người đang online: nhận MailNew ngay.
    let (st, m) = http(
        admin,
        "POST",
        "/api/v1/admin/mails",
        Some(
            json!({ "to": [id], "title": "Quà quản trị", "xu": 77, "dedupKey": format!("t{tag}") }),
        ),
    )
    .await;
    assert_eq!(st, 200, "{m}");
    assert_eq!(m["online"], 1);
    let f = until(&mut r, s2c::MAIL_NEW).await;
    assert_eq!(client::mail_new(&f.payload).unwrap().title, "Quà quản trị");

    // Sửa khi online: 409; với kick thì client nhận Kicked và database có giá trị mới.
    let edit = json!({ "level": 7, "xu": 4242 });
    let (st, e) = http(
        admin,
        "PATCH",
        &format!("/api/v1/admin/players/{id}"),
        Some(edit),
    )
    .await;
    assert_eq!(
        (st, e["error"].as_str(), e["code"].as_str()),
        (409, Some("Người chơi đang online"), Some("player_online"))
    );
    // Lệnh sẽ không qua kiểm thì không đẩy ai ra, kể cả có `kick` (kiểm trước khi đẩy).
    for (path, body, want) in [
        ("", json!({ "x": 60000, "kick": true }), 400),
        (
            "/items",
            json!({ "item": 3, "qty": 999, "kick": true }),
            409,
        ),
        (
            "/items/remove",
            json!({ "place": "bag", "slot": 40, "item": 1, "kick": true }),
            404,
        ),
        (
            "/items/lock",
            json!({ "place": "bag", "slot": 40, "item": 1, "locked": false, "kick": true }),
            404,
        ),
    ] {
        let method = if path.is_empty() { "PATCH" } else { "POST" };
        let (st, e) = http(
            admin,
            method,
            &format!("/api/v1/admin/players/{id}{path}"),
            Some(body),
        )
        .await;
        assert_eq!(st, want, "{path}: {e}");
        let (_, p) = http(admin, "GET", &format!("/api/v1/admin/players/{id}"), None).await;
        assert_eq!(p["online"], true, "{path}: lệnh lỗi thì không đẩy ra");
    }
    let edit = json!({ "level": 7, "xu": 4242, "kick": true });
    let (st, e) = http(
        admin,
        "PATCH",
        &format!("/api/v1/admin/players/{id}"),
        Some(edit),
    )
    .await;
    assert_eq!(st, 200, "{e}");
    assert_eq!(e["kicked"], true);
    let f = until(&mut r, s2c::KICKED).await;
    assert_eq!(
        client::kicked(&f.payload).unwrap(),
        "Bị quản trị viên đẩy ra khỏi game"
    );
    drop((r, w));
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!((p.character.level, p.character.xu), (7, 4242));

    // Mở khoá, khoá lại một món trong túi: lưu thật, món giữ nguyên.
    let items = format!("/api/v1/admin/players/{id}/items");
    let (st, e) = http(admin, "POST", &items, Some(json!({ "item": 3, "qty": 1 }))).await;
    assert_eq!(st, 200, "{e}");
    let slot = e["slots"][0]["slot"].as_u64().unwrap() as u8;
    let at = |p: &game_core::model::Player| *p.bag.iter().find(|b| b.slot == slot).unwrap();
    let was = at(&store.player(id).await.unwrap().unwrap().1);
    assert!(was.locked);
    for locked in [false, true] {
        let body = json!({ "place": "bag", "slot": slot, "item": 3, "locked": locked });
        let (st, e) = http(admin, "POST", &format!("{items}/lock"), Some(body)).await;
        assert_eq!((st, &e["item"]["locked"]), (200, &json!(locked)), "{e}");
        let now = at(&store.player(id).await.unwrap().unwrap().1);
        assert_eq!(now, game_core::model::BagItem { locked, ..was });
    }

    // Vào lại game; khoá thì bị đẩy ra, đăng nhập lại bị từ chối với câu khoá.
    let (mut r, mut w) = login(game, &user).await;
    enter(&mut r, &mut w).await;
    let (st, l) = http(
        admin,
        "POST",
        &format!("/api/v1/admin/accounts/{user}/lock"),
        Some(json!({ "untilMs": null, "reason": "Thử khoá" })),
    )
    .await;
    assert_eq!(st, 200, "{l}");
    assert_eq!(l["kicked"], true);
    let f = until(&mut r, s2c::KICKED).await;
    assert_eq!(
        client::kicked(&f.payload).unwrap(),
        "Tài khoản đã bị khoá vĩnh viễn. Lý do: Thử khoá"
    );
    drop((r, w));
    let (mut r, mut w) = connect(game).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert_eq!(
        client::result(&f.payload),
        Some(Err("Tài khoản đã bị khoá vĩnh viễn. Lý do: Thử khoá".into()))
    );
    let (st, _) = http(
        admin,
        "POST",
        &format!("/api/v1/admin/accounts/{user}/unlock"),
        Some(json!({})),
    )
    .await;
    assert_eq!(st, 200);
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));

    // Khoá lúc đã đăng nhập mà chưa vào game: không có gì để đẩy ra, nhưng EnterGame bị từ chối.
    let (st, l) = http(
        admin,
        "POST",
        &format!("/api/v1/admin/accounts/{user}/lock"),
        Some(json!({ "untilMs": null, "reason": "Khoá lần hai" })),
    )
    .await;
    assert_eq!((st, &l["kicked"]), (200, &json!(false)), "{l}");
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(
        (f.opcode, Reader::new(&f.payload).str().as_deref()),
        (
            s2c::ERROR,
            Some("Tài khoản đã bị khoá vĩnh viễn. Lý do: Khoá lần hai")
        )
    );
    drop((r, w));
    let (st, _) = http(
        admin,
        "POST",
        &format!("/api/v1/admin/accounts/{user}/unlock"),
        Some(json!({})),
    )
    .await;
    assert_eq!(st, 200);

    // Đánh dấu clone (docs/rules/admin.md#tài-khoản-clone): chi tiết người chơi và bộ lọc danh sách thấy ngay; bỏ dấu thì về như cũ.
    let clone_path = format!("/api/v1/admin/accounts/{user}/clone");
    let (st, c) = http(admin, "PUT", &clone_path, Some(json!({ "clone": true }))).await;
    assert_eq!((st, &c["clone"]), (200, &json!(true)), "{c}");
    let (_, d) = http(admin, "GET", &format!("/api/v1/admin/players/{id}"), None).await;
    assert_eq!(d["account"]["clone"], true, "{d}");
    for (query, want) in [
        (format!("q=AD{tag}&clone=true"), 1),
        (format!("q=AD{tag}&clone=false"), 0),
    ] {
        let (st, r) = http(
            admin,
            "GET",
            &format!("/api/v1/admin/players?{query}"),
            None,
        )
        .await;
        assert_eq!((st, &r["total"]), (200, &json!(want)), "{query}: {r}");
        if want == 1 {
            assert_eq!(r["items"][0]["clone"], true, "{r}");
        }
    }
    let (st, _) = http(
        admin,
        "PUT",
        "/api/v1/admin/accounts/khong_co_ai_ca/clone",
        Some(json!({ "clone": true })),
    )
    .await;
    assert_eq!(st, 404);
    let (st, c) = http(admin, "PUT", &clone_path, Some(json!({ "clone": false }))).await;
    assert_eq!((st, &c["clone"]), (200, &json!(false)), "{c}");
    let (_, r) = http(
        admin,
        "GET",
        &format!("/api/v1/admin/players?q=AD{tag}&clone=false"),
        None,
    )
    .await;
    assert_eq!(r["total"], 1, "{r}");

    // Các truy vấn đọc của trang quản trị (trên PostgreSQL là SQL thật).
    let (st, found) = http(
        admin,
        "GET",
        &format!("/api/v1/admin/players?q=AD{tag}"),
        None,
    )
    .await;
    assert_eq!(st, 200, "{found}");
    assert_eq!(found["total"], 1, "{found}");
    assert_eq!(found["items"][0]["id"], id);
    // Lọc (cấp đã sửa thành 7, đã bị đẩy ra nên offline).
    let ch = store.character(&user).await.unwrap().unwrap();
    let (map, element, xu) = (ch.map, ch.element, ch.xu);
    for (query, want) in [
        (
            format!("q=AD{tag}&minLevel=7&maxLevel=7&map={map}&online=false"),
            1,
        ),
        (
            format!("q=AD{tag}&element={element}&minXu={xu}&maxXu={xu}&maxKim=0&maxGoldBar=0"),
            1,
        ),
        (format!("q=AD{tag}&minXu={}", xu + 1), 0),
        (
            format!("q=AD{tag}&locked=false&platform=unknown&clan=none"),
            1,
        ),
        (format!("q=AD{tag}&locked=true"), 0),
        (format!("q=AD{tag}&clan=any"), 0),
        (format!("q=AD{tag}&ip=203.0.113.250"), 0),
        (format!("q=AD{tag}&sort=xu"), 1),
        (format!("q=AD{tag}&sort=-goldBar"), 1),
        (format!("q=AD{tag}&minLevel=8"), 0),
        (format!("q=AD{tag}&online=true"), 0),
        (format!("q=AD{tag}&map={}", map + 1), 0),
        (format!("q=AD{tag}&sort=-level"), 1),
    ] {
        let (st, r) = http(
            admin,
            "GET",
            &format!("/api/v1/admin/players?{query}"),
            None,
        )
        .await;
        assert_eq!((st, &r["total"]), (200, &json!(want)), "{query}: {r}");
    }
    let (st, _) = http(admin, "GET", "/api/v1/admin/players?sort=khong-co", None).await;
    assert_eq!(st, 400);

    // Tài khoản chưa tạo nhân vật (`GET /players` trong docs/rules/admin.md): mặc định không có trong danh sách (ô chọn
    // người chơi, thư gửi mọi người giữ như cũ); `character=without`/`any` thì có, mã null. Ô lọc theo nhân vật (cấp,
    // tiền, online, sứ quân) thì tài khoản đó không khớp; ô theo tài khoản (khoá, clone, IP) vẫn khớp.
    // Đoạn này gọi nhiều request liền: chờ thùng giới hạn request của admin (`RATE_BURST`) đầy lại trước và sau.
    let refill = Duration::from_secs_f64(game_admin::RATE_BURST / game_admin::RATE_PER_SEC);
    tokio::time::sleep(refill).await;
    let bare = format!("ad{tag}x");
    store
        .insert_account(game_core::model::Account {
            username: bare.clone(),
            full_name: "Chưa Tạo".into(),
            birth_date: "2000-01-01".into(),
            email: format!("{bare}@example.com"),
            email_verified_at: None,
            salt: [1; 16],
            hash: [2; 32],
            iterations: 1,
            locked_until: None,
            lock_reason: None,
            clone: false,
        })
        .await
        .unwrap();
    for (query, want) in [
        (format!("q=AD{tag}"), 1),
        (format!("q=AD{tag}&character=with"), 1),
        (format!("q=AD{tag}&character=without"), 1),
        (format!("q=AD{tag}&character=any"), 2),
        (
            format!("q=AD{tag}&character=any&locked=false&clone=false&platform=unknown"),
            2,
        ),
        (format!("q=AD{tag}&character=any&minLevel=1"), 1),
        (format!("q=AD{tag}&character=any&maxXu=0"), 0),
        (format!("q=AD{tag}&character=any&online=false"), 1),
        (format!("q=AD{tag}&character=any&clan=none"), 1),
        (format!("q=AD{tag}&character=any&ip=203.0.113.250"), 0),
        (format!("q=AD{tag}&character=without&sort=-level"), 1),
    ] {
        let (st, r) = http(
            admin,
            "GET",
            &format!("/api/v1/admin/players?{query}"),
            None,
        )
        .await;
        assert_eq!((st, &r["total"]), (200, &json!(want)), "{query}: {r}");
    }
    for sort in ["id", "level", "-xu"] {
        let (_, r) = http(
            admin,
            "GET",
            &format!("/api/v1/admin/players?q=AD{tag}&character=any&sort={sort}"),
            None,
        )
        .await;
        // Có nhân vật trước, tài khoản chưa tạo nhân vật sau cùng (cả khi xếp lớn trước).
        assert_eq!(r["items"][0]["id"], id, "{sort}: {r}");
        let b = &r["items"][1];
        assert_eq!(b["username"], bare.as_str(), "{sort}: {r}");
        assert!(b["id"].is_null() && b["gameId"].is_null(), "{r}");
        assert_eq!(
            (&b["name"], &b["mapName"], &b["level"]),
            (&json!(""), &json!(""), &json!(0))
        );
        assert_eq!(
            (&b["online"], &b["platform"]),
            (&json!(false), &json!("unknown"))
        );
    }
    let (st, _) = http(admin, "GET", "/api/v1/admin/players?character=ca-hai", None).await;
    assert_eq!(st, 400);
    tokio::time::sleep(refill).await;
    let (st, r) = http(
        admin,
        "GET",
        &format!("/api/v1/admin/logs?action=player.edit&target=character:{id}&ok=true"),
        None,
    )
    .await;
    assert_eq!(st, 200, "{r}");
    assert!(r["total"].as_u64().unwrap() >= 1, "{r}");
    assert!(r["items"]
        .as_array()
        .unwrap()
        .iter()
        .all(|e| e["action"] == "player.edit" && e["ok"] == true));
    let (_, r) = http(
        admin,
        "GET",
        &format!(
            "/api/v1/admin/logs?action=player.edit&target=character:{id}&ok=false&from=0&to=1"
        ),
        None,
    )
    .await;
    assert_eq!(r["total"], 0, "{r}");
    let (st, r) = http(
        admin,
        "GET",
        "/api/v1/admin/market/listings?item=1&seller=khong-ai-ten-nay&minPrice=1&maxPrice=9&expired=true&sort=-price",
        None,
    )
    .await;
    assert_eq!((st, &r["total"]), (200, &json!(0)), "{r}");
    let (st, _) = http(admin, "GET", "/api/v1/admin/quests/stuck", None).await;
    assert_eq!(st, 200);
    let (st, _) = http(
        admin,
        "GET",
        "/api/v1/admin/market/listings?limit=10&offset=0",
        None,
    )
    .await;
    assert_eq!(st, 200);
    let (st, _) = http(
        admin,
        "POST",
        "/api/v1/admin/market/listings/999999999/remove",
        Some(json!({})),
    )
    .await;
    assert_eq!(st, 404);
    let (st, p) = http(admin, "GET", &format!("/api/v1/admin/players/{id}"), None).await;
    assert_eq!(st, 200);
    // Email che: hai ký tự đầu và phần sau @ (mỗi nick test một Gmail, common::gmail).
    let masked = p["account"]["email"].as_str().unwrap();
    assert!(
        masked.starts_with("ad**") && masked.ends_with("*@gmail.com"),
        "{masked}"
    );
    assert_eq!(p["unreadMail"], 1);

    // Cấu hình: lưu vào config_versions (trên PostgreSQL là bảng thật), dựng lại Shared trên cùng store thì còn.
    let quality = json!([{ "level": 1, "weights": [1, 2, 3, 4] }]);
    let (st, c) = http(
        admin,
        "PUT",
        "/api/v1/admin/config/drop_quality",
        Some(json!({ "value": quality, "note": format!("test {tag}") })),
    )
    .await;
    assert_eq!(st, 200, "{c}");
    assert_eq!(c["applied"], true);
    let again = Shared::with_today(store.clone(), fixed_day).with_catalog(Catalog::sample());
    again.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert_eq!(again.cat().gear.drop_quality.len(), 1);
    assert_eq!(again.cat().gear.drop_quality[0].weights, [1, 2, 3, 4]);
    let (_, h) = http(
        admin,
        "GET",
        "/api/v1/admin/config/drop_quality/history?limit=1",
        None,
    )
    .await;
    assert_eq!(h["items"][0]["note"], format!("test {tag}"), "{h}");
    // Về mặc định để database dùng chung (PostgreSQL dev) không giữ bản sửa của test.
    let (st, _) = http(admin, "DELETE", "/api/v1/admin/config/drop_quality", None).await;
    assert_eq!(st, 200);
    let again = Shared::with_today(store.clone(), fixed_day).with_catalog(Catalog::sample());
    again.catalog.apply_saved(store.as_ref()).await.unwrap();
    assert!(again.cat().gear.drop_quality.is_empty());

    let (_, rows) = http(admin, "GET", "/api/v1/admin/logs?limit=50", None).await;
    let got: Vec<(String, bool)> = rows["items"]
        .as_array()
        .unwrap()
        .iter()
        .map(|e| {
            (
                e["action"].as_str().unwrap().to_string(),
                e["ok"].as_bool().unwrap(),
            )
        })
        .collect();
    for want in [
        ("mail.send", true),
        ("player.edit", false),
        ("player.edit", true),
        ("account.lock", true),
        ("account.unlock", true),
    ] {
        assert!(
            got.contains(&(want.0.to_string(), want.1)),
            "{want:?} không có trong {got:?}"
        );
    }
    // Database dùng chung không giữ tài khoản quản trị test.
    drop_admin(store.as_ref(), admin).await;
}

#[tokio::test]
async fn admin_over_http_in_memory() {
    flow(Arc::new(MemoryStore::default()), "mem01").await;
}

#[tokio::test]
async fn admin_over_http_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    flow(pg, &format!("{tag:08}")).await;
}

/// `admin_fold` của PostgreSQL (migration 0050) ra đúng như `fold` của Rust (MemoryStore), kể cả dấu rời NFD.
#[tokio::test]
async fn admin_fold_matches_fold_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    for s in [
        "Đỗ Thị Hằng",
        "NGUYỄN Ưng Ẩn",
        "Ha\u{300}ng",
        "Nguye\u{302}\u{303}n",
        "Tiheo2_x.y-Z",
        "",
    ] {
        let (got,): (String,) = sqlx::query_as("SELECT admin_fold($1)")
            .bind(s)
            .fetch_one(pg.pool())
            .await
            .unwrap();
        assert_eq!(got, game_core::common::text::fold(s), "{s:?}");
    }
}
