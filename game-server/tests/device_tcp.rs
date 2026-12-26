//! Kiểm tra thiết bị qua TCP (docs/rules/device.md): vào game nhận DeviceCheck; DeviceReport lưu bản mới nhất, mở cảnh báo
//! `device_tamper` / `device_rooted` (mỗi phiên ghi một lần mỗi cờ), nhắc người chơi một lần mỗi phiên, bỏ báo cáo gửi dày
//! quá, gói sai bố cục bị đóng; báo cáo đầu tiên mỗi phiên ghi máy vào dòng đăng nhập (cả khi công tắc tắt), trang
//! quản trị tìm được tài khoản khác cùng máy. Bộ nhớ và PostgreSQL (nếu có `TEST_DATABASE_URL`).

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;

use common::*;
use game_core::alerts::{AlertRule, Severity};
use game_core::data::Catalog;
use game_core::device::{DeviceFlag, Platform, REPORT_GAP_MS};
use game_protocol::{c2s, s2c};
use game_server::client;
use game_server::client::device::{device_report, Machine};
use game_storage::{AlertFilter, LoginFilter, LoginRow, MemoryStore, PgStore, Store};
use serde_json::json;

static CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn clock() -> u64 {
    CLOCK.load(Ordering::SeqCst)
}

fn later() {
    CLOCK.fetch_add(REPORT_GAP_MS, Ordering::SeqCst);
}

const WARNING: &str = "Phát hiện công cụ can thiệp vào game. Tài khoản có thể bị kiểm tra.";
const ALL: u32 = 0x7ff;
const PIXEL: Machine = Machine {
    model: "Pixel 7",
    os: "Android OS 14 / API-34",
    id: "0123456789ABCDEF0123456789abcdef",
};
const PIXEL_ID: &str = "0123456789abcdef0123456789abcdef";
const PC: Machine = Machine {
    model: "PC",
    os: "Windows 11 (10.0.22631) 64bit",
    id: "fedcba9876543210fedcba9876543210",
};

/// Chờ task ghi lịch sử (mỗi giây một lô) tới khi `ready` đúng.
async fn until<F, Fut>(mut ready: F)
where
    F: FnMut() -> Fut,
    Fut: std::future::Future<Output = bool>,
{
    for _ in 0..50 {
        if ready().await {
            return;
        }
        tokio::time::sleep(std::time::Duration::from_millis(100)).await;
    }
    panic!("lịch sử chưa ghi sau 5 giây");
}

/// Các lần đăng nhập của `user`, mới trước, chờ tới khi đủ `n` dòng có máy (lịch sử ghi theo lô).
async fn logins_with_device(store: &dyn Store, user: &str, n: usize) -> Vec<LoginRow> {
    let f = LoginFilter {
        username: Some(user.to_string()),
        ..Default::default()
    };
    let rows = || async { store.login_log(&f, 20, 0).await.unwrap().rows };
    until(|| async { rows().await.iter().filter(|r| r.device.is_some()).count() >= n }).await;
    rows().await
}

fn world() -> Catalog {
    let mut cat = Catalog::sample();
    cat.welfare = Default::default();
    cat.level_mails.clear();
    cat
}

fn notices(got: &[game_protocol::Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .filter_map(client::notice)
        .collect()
}

async fn alerts(store: &dyn Store, id: i64) -> Vec<game_core::alerts::Alert> {
    let f = AlertFilter {
        character_id: Some(id),
        ..Default::default()
    };
    let mut rows = store.alerts(&f, 10, 0).await.unwrap().rows;
    rows.sort_by_key(|a| a.rule);
    rows
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, user: &str, name: &str) -> i64 {
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;
    let t0 = clock();

    // Máy sạch: không trả lời, lưu bản mới nhất, không cảnh báo.
    let clean = device_report(1, 0, ALL, "0.1.118", PIXEL, &[]);
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &clean).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let d = store.device_report(id).await.unwrap().unwrap();
    assert_eq!((d.report.platform, d.report.flags), (Platform::Android, 0));
    assert_eq!((d.report.checked, d.reports, d.at), (ALL, 1, t0));
    assert_eq!(
        (d.report.os.as_str(), d.report.device_id.as_str()),
        (PIXEL.os, PIXEL_ID)
    );
    assert!(alerts(store.as_ref(), id).await.is_empty());

    // Gửi lại ngay: bỏ, không trả lời, không ghi.
    let frida = DeviceFlag::Frida.bit();
    let body = device_report(1, frida, ALL, "0.1.118", PIXEL, &["port:27042"]);
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
    assert!(got.is_empty());
    assert_eq!(store.device_report(id).await.unwrap().unwrap().reports, 1);

    // Một phút sau: root + Frida. Một Notice chung chung, hai cảnh báo.
    later();
    let root_frida = DeviceFlag::Root.bit() | frida;
    let body = device_report(
        1,
        root_frida,
        ALL,
        "0.1.118",
        PIXEL,
        &["su:/system/xbin/su", "maps:frida-agent"],
    );
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
    assert_eq!(notices(&got), [WARNING]);
    let d = store.device_report(id).await.unwrap().unwrap();
    assert_eq!((d.report.flags, d.reports), (root_frida, 2));
    assert_eq!((d.first_at, d.at), (t0, t0 + REPORT_GAP_MS));
    assert_eq!(
        d.report.evidence,
        ["su:/system/xbin/su", "maps:frida-agent"]
    );
    let a = alerts(store.as_ref(), id).await;
    assert_eq!(
        a.iter()
            .map(|a| (a.rule, a.severity, a.hits))
            .collect::<Vec<_>>(),
        [
            (AlertRule::DeviceTamper, Severity::High, 1),
            (AlertRule::DeviceRooted, Severity::Low, 1)
        ]
    );
    assert_eq!(a[0].evidence["flags"], json!(["root", "frida"]));
    assert_eq!(a[0].evidence["evidence"][1], "maps:frida-agent");
    assert_eq!(a[0].evidence["model"], "Pixel 7");
    assert_eq!(a[0].evidence["deviceId"], PIXEL_ID);

    // Cùng cờ: lưu, không nhắc lại, không ghi cảnh báo nữa.
    later();
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
    assert!(notices(&got).is_empty());
    assert_eq!(store.device_report(id).await.unwrap().unwrap().reports, 3);
    assert!(alerts(store.as_ref(), id).await.iter().all(|a| a.hits == 1));

    // Thêm debugger: cập nhật cảnh báo can thiệp (không mở cái mới), vẫn không nhắc.
    later();
    let more = root_frida | DeviceFlag::Debugger.bit();
    let body = device_report(1, more, ALL, "0.1.118", PIXEL, &["tracer:1234"]);
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
    assert!(notices(&got).is_empty());
    let a = alerts(store.as_ref(), id).await;
    assert_eq!((a.len(), a[0].hits, a[1].hits), (2, 2, 1));

    // Gói sai bố cục: Error rồi đóng.
    let f = call(&mut r, &mut w, c2s::DEVICE_REPORT, &[1, 0, 0]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    drop((r, w));

    // Phiên mới: lại nhắc một lần; cùng cảnh báo đang mở được cập nhật.
    later();
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    let body = device_report(3, frida, ALL, "0.1.118", PC, &["proc:frida-server"]);
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
    assert_eq!(notices(&got), [WARNING]);
    let a = alerts(store.as_ref(), id).await;
    assert_eq!(a.len(), 2);
    assert_eq!((a[0].rule, a[0].hits), (AlertRule::DeviceTamper, 3));
    assert_eq!(a[0].evidence["platform"], "windows");
    assert_eq!(
        store
            .device_report(id)
            .await
            .unwrap()
            .unwrap()
            .report
            .platform,
        Platform::Windows
    );

    // Dòng đăng nhập: mỗi phiên ghi máy của báo cáo đầu tiên (phiên đầu Pixel, dù sau đó còn gửi báo cáo khác).
    let rows = logins_with_device(store.as_ref(), user, 2).await;
    let devices: Vec<_> = rows.iter().filter_map(|r| r.device.as_ref()).collect();
    assert_eq!(devices.len(), 2, "{rows:?}");
    assert_eq!(
        (
            devices[0].platform,
            devices[0].model.as_str(),
            devices[0].id.as_str()
        ),
        (Platform::Windows, "PC", PC.id)
    );
    assert_eq!(
        (
            devices[1].platform,
            devices[1].os.as_str(),
            devices[1].id.as_str()
        ),
        (Platform::Android, PIXEL.os, PIXEL_ID)
    );
    let f = LoginFilter {
        device_id: Some(PIXEL_ID.into()),
        ..Default::default()
    };
    let by_device = store.login_log(&f, 20, 0).await.unwrap().rows;
    assert!(by_device.iter().any(|r| r.username == user));
    assert!(by_device
        .iter()
        .all(|r| r.device.as_ref().unwrap().id == PIXEL_ID));
    id
}

#[tokio::test]
async fn device_reports_are_stored_alerted_and_rate_limited() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_clock(clock)).await;
    flow(store, addr, "thiet_bi_mem", "ThietBiMem").await;

    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = Arc::new(PgStore::connect(&url).await.unwrap());
    let store: Arc<dyn Store> = pg.clone();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000;
    let user = format!("tb_pg_{tag}");
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_clock(clock)).await;
    let id = flow(store, addr, &user, &format!("ThietBi{tag}")).await;
    sqlx::query("DELETE FROM alerts WHERE character_id = $1")
        .bind(id)
        .execute(pg.pool())
        .await
        .unwrap();
    sqlx::query("DELETE FROM accounts WHERE username = $1")
        .bind(&user)
        .execute(pg.pool())
        .await
        .unwrap();
    let left: i64 =
        sqlx::query_scalar("SELECT COUNT(*) FROM device_reports WHERE character_id = $1")
            .bind(id)
            .fetch_one(pg.pool())
            .await
            .unwrap();
    assert_eq!(left, 0, "xoá nhân vật thì báo cáo thiết bị đi theo");
}

/// Công tắc từ xa `[alerts] device_checks = false`: DeviceCheck báo client không kiểm, server bỏ báo cáo vẫn tới.
#[tokio::test]
async fn the_remote_switch_turns_checks_off() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = world();
    cat.alerts.device_checks = false;
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("tb_tat")),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create("TbTat", [0; 6]),
    )
    .await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(
        client::device::device_check(find(&got, s2c::DEVICE_CHECK)),
        Some((false, game_core::device::RECHECK_SECS))
    );
    let id = store.character("tb_tat").await.unwrap().unwrap().id;
    let body = device_report(1, DeviceFlag::Frida.bit(), ALL, "0.1.118", PIXEL, &[]);
    let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
    assert!(notices(&got).is_empty());
    assert_eq!(store.device_report(id).await.unwrap(), None);
    assert!(alerts(store.as_ref(), id).await.is_empty());
    // Không kiểm nhưng vẫn ghi máy vào dòng đăng nhập.
    let rows = logins_with_device(store.as_ref(), "tb_tat", 1).await;
    let d = rows.iter().find_map(|r| r.device.as_ref()).unwrap();
    assert_eq!((d.model.as_str(), d.id.as_str()), ("Pixel 7", PIXEL_ID));
}

/// Báo cáo chỉ có thông tin máy (client nhận DeviceCheck tắt, `checked = 0`) khi công tắc đang bật: ghi máy, không lưu kết
/// quả kiểm. Hai tài khoản cùng máy thì `login_devices` thấy nhau, tài khoản máy khác thì không.
#[tokio::test]
async fn logins_share_a_device() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    share(store, addr, "maychung").await;

    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = Arc::new(PgStore::connect(&url).await.unwrap());
    let store: Arc<dyn Store> = pg.clone();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000;
    let prefix = format!("maypg{tag}");
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let users = share(store, addr, &prefix).await;
    for user in users {
        for sql in [
            "DELETE FROM login_log WHERE username = $1",
            "DELETE FROM accounts WHERE username = $1",
        ] {
            sqlx::query(sql)
                .bind(&user)
                .execute(pg.pool())
                .await
                .unwrap();
        }
    }
}

/// Ba tài khoản `<prefix>_1`, `_2` (cùng Pixel), `_3` (PC); trả tên các tài khoản.
async fn share(store: Arc<dyn Store>, addr: std::net::SocketAddr, prefix: &str) -> Vec<String> {
    let users: Vec<String> = (1..=3).map(|i| format!("{prefix}_{i}")).collect();
    for (i, (user, machine)) in users.iter().zip([PIXEL, PIXEL, PC]).enumerate() {
        let (mut r, mut w) = new_player(addr, user, &format!("{prefix}N{i}")).await;
        let body = device_report(1, 0, 0, "0.1.118", machine, &[]);
        exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &body).await;
        let id = store.character(user).await.unwrap().unwrap().id;
        assert_eq!(
            store.device_report(id).await.unwrap(),
            None,
            "báo cáo chưa kiểm không lưu"
        );
        logins_with_device(store.as_ref(), user, 1).await;
    }
    // Từ lúc test chạy: database dùng chung có thể còn dòng cũ của máy giả này.
    let since = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        - 60_000;
    let shared = store.login_devices(&users[0], since).await.unwrap();
    let mine: Vec<&str> = shared
        .iter()
        .map(|d| d.username.as_str())
        .filter(|u| u.starts_with(prefix))
        .collect();
    assert_eq!(mine.len(), 2, "{shared:?}");
    assert!(mine.contains(&users[0].as_str()) && mine.contains(&users[1].as_str()));
    assert!(shared
        .iter()
        .all(|d| d.device_id == PIXEL_ID && d.model == "Pixel 7"));
    let pc = store.login_devices(&users[2], since).await.unwrap();
    assert!(pc.iter().any(|d| d.username == users[2] && d.os == PC.os));
    assert!(pc.iter().all(|d| d.device_id == PC.id));
    users
}

/// Máy trong Hello (docs/rules/device.md#mã-máy): mọi dòng đăng nhập của kết nối có máy, kể cả lần sai mật khẩu và khi chưa
/// vào game; `login_devices` đếm riêng lần vào được và không vào được. Đuôi Hello sai bố cục bị từ chối như giao thức lạ.
#[tokio::test]
async fn hello_machine_marks_every_login_row() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    hello_rows(store, addr, "hellomay").await;

    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = Arc::new(PgStore::connect(&url).await.unwrap());
    let store: Arc<dyn Store> = pg.clone();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000;
    let user = format!("hellopg{tag}");
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    hello_rows(store, addr, &user).await;
    for sql in [
        "DELETE FROM login_log WHERE username = $1",
        "DELETE FROM accounts WHERE username = $1",
    ] {
        sqlx::query(sql)
            .bind(&user)
            .execute(pg.pool())
            .await
            .unwrap();
    }
}

async fn hello_rows(store: Arc<dyn Store>, addr: std::net::SocketAddr, user: &str) {
    let hello = client::hello_with_machine(Platform::Android.id(), PIXEL.model, PIXEL.os, PIXEL.id);
    // Lập nick trên kết nối có máy, không tạo nhân vật (chưa vào game: không có DeviceReport).
    let (mut r, mut w) = connect(addr).await;
    assert_eq!(
        call(&mut r, &mut w, c2s::HELLO, &hello).await.opcode,
        s2c::WELCOME
    );
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    drop((r, w));
    // Sai mật khẩu.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &hello).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login(user, "sai-mat-khau"),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Err(_))));
    drop((r, w));

    let rows = logins_with_device(store.as_ref(), user, 2).await;
    for row in rows.iter().take(2) {
        let d = row.device.as_ref().unwrap();
        assert_eq!(
            (d.platform, d.model.as_str(), d.os.as_str(), d.id.as_str()),
            (Platform::Android, PIXEL.model, PIXEL.os, PIXEL_ID),
            "{row:?}"
        );
    }
    let since = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        - 60_000;
    let devices = store.login_devices(user, since).await.unwrap();
    let mine: Vec<_> = devices.iter().filter(|d| d.username == user).collect();
    assert_eq!(mine.len(), 1, "{devices:?}");
    let d = mine[0];
    assert_eq!((d.count, d.fails, d.platform), (1, 1, Platform::Android));
    assert!(d.first_at <= d.last_at);

    // Đuôi thừa sau máy, hay máy thiếu ô: giao thức lạ.
    for bad in [[hello.clone(), vec![0]].concat(), hello[..3].to_vec()] {
        let (mut r, mut w) = connect(addr).await;
        assert_eq!(
            call(&mut r, &mut w, c2s::HELLO, &bad).await.opcode,
            s2c::ERROR
        );
    }
}
