//! App nguy hiểm qua TCP (docs/rules/package-guard.md): PackageCheck tới ngay sau Welcome, trước LoginNotice, chỉ khi bật và
//! nền tảng máy có nhóm; PackageReport ghi máy có gói khớp; nhóm không cho vào thì Login, LoginToken, EnterGame bị từ chối;
//! nhóm cho vào thì vẫn vào được. Bộ nhớ và PostgreSQL (nếu có `TEST_DATABASE_URL`).

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::device::Platform;
use game_core::login_notice::LoginNoticeRules;
use game_core::package_guard::{HitGroup, PackageGroup, PackageGuardRules, PackageHit};
use game_protocol::{c2s, s2c, Reader};
use game_server::client;
use game_server::client::package_guard::{package_check, package_report};
use game_storage::{MemoryStore, PackageHitFilter, PgStore, Store};

const HACK: &str = "catch_.me_.if_.you_.can_";
const CLONE: &str = "com.lbe.parallel.intl";
const REFUSAL: &str = "Gỡ app hack\nrồi vào lại";

fn group(name: &str, allow: bool, message: &str, packages: &[&str]) -> PackageGroup {
    PackageGroup {
        name: name.into(),
        allow,
        message: message.into(),
        packages: packages.iter().map(|p| p.to_string()).collect(),
    }
}

fn world(enabled: bool, notice: bool) -> Catalog {
    let mut cat = Catalog::sample();
    cat.welfare = Default::default();
    cat.level_mails.clear();
    cat.package_guard = PackageGuardRules {
        enabled,
        android: vec![
            group("Hack", false, REFUSAL, &[HACK]),
            group("Nhân bản", true, "Không nên dùng app nhân bản", &[CLONE]),
        ],
        ios: vec![],
    };
    cat.login_notice = LoginNoticeRules {
        show: notice,
        title: "OPEN".into(),
        text: "Mở cửa".into(),
    };
    cat
}

fn machine(seed: u64) -> String {
    format!("{seed:032x}")
}

fn hello_android(seed: u64) -> Vec<u8> {
    client::hello_with_machine(1, "Pixel 7", "Android OS 14", &machine(seed))
}

/// Câu của gói Error (`str`).
fn reason(payload: &[u8]) -> String {
    Reader::new(payload).str().unwrap_or_default()
}

async fn hits(store: &dyn Store, query: &str) -> Vec<PackageHit> {
    let f = PackageHitFilter {
        query: query.into(),
        limit: 50,
        ..Default::default()
    };
    store.package_hits(&f).await.unwrap().0
}

/// Mở kết nối Android, chào, gửi báo cáo `found`; trả hai nửa kết nối.
async fn report(
    addr: std::net::SocketAddr,
    seed: u64,
    found: &[&str],
) -> (
    tokio::net::tcp::OwnedReadHalf,
    tokio::net::tcp::OwnedWriteHalf,
) {
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &hello_android(seed)).await;
    assert_eq!(opcodes(&got), vec![s2c::WELCOME, s2c::PACKAGE_CHECK]);
    let got = exchange(&mut r, &mut w, c2s::PACKAGE_REPORT, &package_report(found)).await;
    assert!(got.is_empty(), "server không trả lời PackageReport");
    (r, w)
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, prefix: &str, seed: u64) {
    // Tài khoản có nhân vật (đăng ký trên kết nối không gửi máy: không có PackageCheck).
    let user = format!("{prefix}a");
    drop(new_player(addr, &user, &format!("{prefix}nv")).await);

    // Máy có app hack: đúng mật khẩu vẫn bị từ chối bằng lời của nhóm, máy được ghi cùng tài khoản.
    let (mut r, mut w) = report(addr, seed, &[HACK, CLONE, "com.khac"]).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert_eq!(client::result(&f.payload), Some(Err(REFUSAL.to_string())));
    // Kết nối vẫn mở, chưa đăng nhập: vào game là gói cần đăng nhập.
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    let h = hits(store.as_ref(), &machine(seed)).await;
    assert_eq!(h.len(), 1, "{h:?}");
    assert_eq!(
        (
            h[0].platform,
            h[0].username.as_str(),
            h[0].blocked,
            h[0].hits
        ),
        (Platform::Android, user.as_str(), true, 1)
    );
    assert_eq!(
        h[0].groups,
        vec![
            HitGroup {
                name: "Hack".into(),
                allow: false,
                packages: vec![HACK.into()]
            },
            HitGroup {
                name: "Nhân bản".into(),
                allow: true,
                packages: vec![CLONE.into()]
            },
        ]
    );
    assert_eq!(h[0].device_id, machine(seed));
    assert_eq!(h[0].ip, "127.0.0.1");

    // Gỡ app hack, chỉ còn app nhân bản (nhóm cho vào): vào được; dòng máy đổi sang không chặn, số lần cộng một.
    let (mut r, mut w) = report(addr, seed, &[CLONE]).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    let h = hits(store.as_ref(), &machine(seed)).await;
    assert_eq!((h[0].blocked, h[0].hits, h[0].groups.len()), (false, 2, 1));
    assert_eq!(h[0].username, user);

    // Quay lại game với app hack (quét lại ở màn chọn): chốt cuối ở EnterGame.
    exchange(
        &mut r,
        &mut w,
        c2s::PACKAGE_REPORT,
        &package_report(&[HACK]),
    )
    .await;
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    assert_eq!(reason(&f.payload), REFUSAL);

    // Máy sạch (báo cáo rỗng): vào game như thường, không ghi dòng mới.
    let (mut r, mut w) = report(addr, seed + 1, &[]).await;
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(&user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    enter(&mut r, &mut w).await;
    assert!(hits(store.as_ref(), &machine(seed + 1)).await.is_empty());

    // Bị chặn từ màn Đăng nhập, chưa ai đăng nhập: dòng máy có tài khoản rỗng.
    drop(report(addr, seed + 2, &[HACK]).await);
    let h = hits(store.as_ref(), &machine(seed + 2)).await;
    assert_eq!((h[0].username.as_str(), h[0].blocked), ("", true));
    let blocked = PackageHitFilter {
        blocked: Some(true),
        query: prefix_seed(seed),
        limit: 50,
        ..Default::default()
    };
    let (rows, total) = store.package_hits(&blocked).await.unwrap();
    assert_eq!(total, 2, "{rows:?}");
    assert!(rows.iter().all(|h| h.blocked));
    assert!(rows[0].at >= rows[1].at);
}

/// Đoạn chung của mã máy các lần trong một `flow` (seed, seed + 1, seed + 2 chỉ khác chữ số cuối).
fn prefix_seed(seed: u64) -> String {
    machine(seed)[..31].to_string()
}

#[tokio::test]
async fn blocked_groups_refuse_login_and_enter() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(true, false), fixed_day, |s| s).await;
    flow(store, addr, "goihack", 0x10).await;

    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = Arc::new(PgStore::connect(&url).await.unwrap());
    let store: Arc<dyn Store> = pg.clone();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
        % 1_000_000_000;
    let addr = start(store.clone(), world(true, false), fixed_day, |s| s).await;
    flow(store, addr, &format!("pk{}", tag % 100_000), tag << 8).await;
}

#[tokio::test]
async fn no_check_when_off_or_platform_has_no_groups() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(false, true), fixed_day, |s| s).await;
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &hello_android(1)).await;
    assert_eq!(opcodes(&got), vec![s2c::WELCOME, s2c::LOGIN_NOTICE]);
    // Chưa được mời: báo cáo bị bỏ, không ghi gì.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::PACKAGE_REPORT,
        &package_report(&[HACK]),
    )
    .await;
    assert!(got.is_empty());
    assert!(hits(store.as_ref(), "").await.is_empty());

    let addr = start(store.clone(), world(true, true), fixed_day, |s| s).await;
    // Client không gửi máy, hay máy iOS (không có nhóm iOS): không mời.
    for hello in [
        client::hello(),
        client::hello_with_machine(2, "iPhone", "iOS 18", &machine(2)),
    ] {
        let (mut r, mut w) = connect(addr).await;
        let got = exchange(&mut r, &mut w, c2s::HELLO, &hello).await;
        assert_eq!(opcodes(&got), vec![s2c::WELCOME, s2c::LOGIN_NOTICE]);
    }

    // Android: PackageCheck trước LoginNotice; hai nhóm, nhóm chặn trước, đúng gói.
    let (mut r, mut w) = connect(addr).await;
    let got = exchange(&mut r, &mut w, c2s::HELLO, &hello_android(3)).await;
    assert_eq!(
        opcodes(&got),
        vec![s2c::WELCOME, s2c::PACKAGE_CHECK, s2c::LOGIN_NOTICE]
    );
    let groups = package_check(find(&got, s2c::PACKAGE_CHECK)).unwrap();
    assert_eq!(
        groups,
        vec![
            (REFUSAL.to_string(), false, vec![HACK.to_string()]),
            (
                "Không nên dùng app nhân bản".to_string(),
                true,
                vec![CLONE.to_string()]
            ),
        ]
    );
    // Sai bố cục: đóng kết nối.
    let f = call(&mut r, &mut w, c2s::PACKAGE_REPORT, &[1]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
