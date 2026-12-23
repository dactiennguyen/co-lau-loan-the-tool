//! Giới hạn của cổng quản trị theo từng IP (docs/rules/admin.md#đăng-nhập): thùng request riêng mỗi IP, lần đăng nhập
//! sai đếm theo tên trên từng IP cộng một mức cho mọi IP, IP thật lấy từ `X-Forwarded-For` chỉ khi kết nối tới từ máy
//! này hay mạng riêng.

use std::net::{IpAddr, SocketAddr};
use std::time::{Duration, Instant};

use axum::extract::ConnectInfo;

use super::*;
use crate::auth::{
    client_ip, Limits, LOGIN_FAILS, LOGIN_NAME_FAILS, LOGIN_WINDOW, RATE_BURST, RATE_PER_SEC,
};

fn ip(s: &str) -> IpAddr {
    s.parse().unwrap()
}

/// Caddy trên cùng máy: kết nối tới từ loopback, IP người gọi ở `X-Forwarded-For`.
const PROXY: &str = "127.0.0.1";

/// Request như đi qua kết nối từ `peer`, kèm `X-Forwarded-For: forwarded` khi có.
fn from(
    b: axum::http::request::Builder,
    peer: &str,
    forwarded: Option<&str>,
) -> axum::http::request::Builder {
    let b = b.extension(ConnectInfo(SocketAddr::new(ip(peer), 40_000)));
    match forwarded {
        Some(v) => b.header("x-forwarded-for", v),
        None => b,
    }
}

async fn login_from(
    app: &Router,
    peer: &str,
    forwarded: Option<&str>,
    username: &str,
    password: &str,
) -> Res {
    let v = json!({ "username": username, "password": password });
    let r = from(
        req(Method::POST, "/api/v1/admin/auth/login", Some(v.clone())),
        peer,
        forwarded,
    )
    .body(body(Some(v)))
    .unwrap();
    send(app, r).await
}

#[test]
fn the_caller_ip_comes_from_the_proxy_header_only_for_local_peers() {
    let headers = |values: &[&str]| {
        let mut h = axum::http::HeaderMap::new();
        for v in values {
            h.append("x-forwarded-for", v.parse().unwrap());
        }
        h
    };
    let real = headers(&["203.0.113.7"]);
    // Proxy cùng máy, cổng Docker, mạng riêng: tin header.
    for peer in [
        "127.0.0.1",
        "::1",
        "172.17.0.1",
        "10.1.2.3",
        "192.168.1.9",
        "fd00::1",
        "::ffff:127.0.0.1",
    ] {
        assert_eq!(client_ip(ip(peer), &real), ip("203.0.113.7"), "{peer}");
    }
    // Kết nối từ ngoài vào: header ai cũng tự gửi được, bỏ qua.
    for peer in ["198.51.100.4", "172.32.0.1", "0.0.0.0", "2001:db8::5"] {
        assert_ne!(client_ip(ip(peer), &real), ip("203.0.113.7"), "{peer}");
    }
    assert_eq!(client_ip(ip("198.51.100.4"), &real), ip("198.51.100.4"));
    // Địa chỉ cuối cùng là của proxy ghi; các địa chỉ trước người gọi tự thêm được.
    assert_eq!(
        client_ip(ip(PROXY), &headers(&["1.2.3.4, 203.0.113.8"])),
        ip("203.0.113.8")
    );
    assert_eq!(
        client_ip(ip(PROXY), &headers(&["1.2.3.4", "9.9.9.9, 203.0.113.9"])),
        ip("203.0.113.9")
    );
    // Trang quản trị production: trình duyệt → Caddy → nginx của image tnsq-admin → cổng này. Caddy ghi đúng một địa
    // chỉ (IP người gọi) và nginx chuyển nguyên header (admin/docker/default.conf.template): mỗi người một IP.
    let nginx = "172.18.0.5";
    for caller in ["203.0.113.7", "198.51.100.20"] {
        assert_eq!(client_ip(ip(nginx), &headers(&[caller])), ip(caller));
    }
    // Nếu nginx nối thêm IP kết nối của nó (`$proxy_add_x_forwarded_for`: cổng Docker, vì Caddy vào qua cổng đã mở) thì
    // địa chỉ cuối là cổng Docker với mọi người gọi: ai cũng thành một IP. Vì vậy nginx không được nối thêm.
    let gateway = "172.18.0.1";
    for caller in ["203.0.113.7", "198.51.100.20"] {
        let appended = format!("{caller}, {gateway}");
        assert_eq!(
            client_ip(ip(nginx), &headers(&[appended.as_str()])),
            ip(gateway)
        );
    }
    // Không có header hay header rác: IP của kết nối.
    assert_eq!(client_ip(ip(PROXY), &headers(&[])), ip(PROXY));
    assert_eq!(
        client_ip(ip(PROXY), &headers(&["khong-phai-ip"])),
        ip(PROXY)
    );
    // IPv6: cả /64 là một IP; IPv4 gói trong IPv6 tính như IPv4.
    assert_eq!(
        client_ip(ip(PROXY), &headers(&["2001:db8:1:2:3:4:5:6"])),
        ip("2001:db8:1:2::")
    );
    assert_eq!(
        client_ip(ip(PROXY), &headers(&["::ffff:203.0.113.7"])),
        ip("203.0.113.7")
    );
}

#[test]
fn each_ip_has_its_own_request_bucket() {
    let l = Limits::default();
    let t0 = Instant::now();
    let (a, b) = (ip("203.0.113.1"), ip("203.0.113.2"));
    // Một IP gọi dồn hết lượt của mình.
    for n in 0..RATE_BURST as u32 {
        assert!(l.take(a, t0), "{n}");
    }
    assert!(!l.take(a, t0));
    // IP khác không bị ảnh hưởng (trước đây cả cổng chung một thùng: ai cũng bị 429).
    for n in 0..RATE_BURST as u32 {
        assert!(l.take(b, t0), "{n}");
    }
    // Hồi `RATE_PER_SEC` lượt mỗi giây, tối đa `RATE_BURST`.
    let later = t0 + Duration::from_secs(1);
    for n in 0..RATE_PER_SEC as u32 {
        assert!(l.take(a, later), "{n}");
    }
    assert!(!l.take(a, later));
    let much_later = t0 + Duration::from_secs(3600);
    for n in 0..RATE_BURST as u32 {
        assert!(l.take(a, much_later), "{n}");
    }
    assert!(!l.take(a, much_later));
}

#[test]
fn request_buckets_are_bounded() {
    let l = Limits::default();
    let t0 = Instant::now();
    let nth = |n: u32| IpAddr::from(std::net::Ipv4Addr::from(0x0b00_0000 + n));
    for n in 0..10_000 {
        assert!(l.take(nth(n), t0));
    }
    assert_eq!(l.buckets(), 10_000);
    // Bảng đầy, các thùng chưa hồi đầy: xoá hết để nhận IP mới (IP giả không làm đầy bộ nhớ).
    assert!(l.take(nth(10_000), t0));
    assert_eq!(l.buckets(), 1);
    // Bảng đầy, các thùng đã hồi đầy: chỉ bỏ thùng đầy, thùng còn đang trừ lượt được giữ.
    for n in 0..9_999 {
        assert!(l.take(nth(n), t0));
    }
    assert_eq!(l.buckets(), 10_000);
    let later = t0 + Duration::from_secs(60);
    for _ in 0..RATE_BURST as u32 {
        assert!(l.take(nth(5), later));
    }
    assert!(l.take(nth(20_000), later));
    assert_eq!(l.buckets(), 2);
    assert!(!l.take(nth(5), later));
}

#[test]
fn wrong_logins_are_counted_per_name_and_ip_with_a_ceiling_per_name() {
    let l = Limits::default();
    let t0 = Instant::now();
    let nth = |n: usize| IpAddr::from([203, 0, 113, n as u8]);
    let home = nth(200);
    // Kẻ dò từ một IP: đủ 5 lần thì tên đó bị chặn từ IP đó; chủ tài khoản từ IP khác không bị.
    for n in 0..LOGIN_FAILS {
        assert_eq!(l.blocked("quantri", nth(0), t0), None, "{n}");
        l.failed("quantri", nth(0), t0);
    }
    assert_eq!(l.blocked("quantri", nth(0), t0), Some(60));
    assert_eq!(l.blocked("quantri", home, t0), None);
    assert_eq!(l.blocked("nguoi-khac", nth(0), t0), None);
    // Hết cửa sổ thì IP đó thử lại được.
    let almost = t0 + LOGIN_WINDOW - Duration::from_millis(1);
    assert_eq!(l.blocked("quantri", nth(0), almost), Some(1));
    assert_eq!(l.blocked("quantri", nth(0), t0 + LOGIN_WINDOW), None);

    // Kẻ dò đổi IP liên tục: mỗi IP dưới 5 lần, nhưng cả tên đủ 30 lần thì bị chặn từ mọi IP.
    let l = Limits::default();
    for n in 0..LOGIN_NAME_FAILS {
        assert_eq!(l.blocked("quantri", home, t0), None, "{n}");
        l.failed("quantri", nth(n % 10), t0 + Duration::from_secs(n as u64));
    }
    let now = t0 + Duration::from_secs(LOGIN_NAME_FAILS as u64);
    assert_eq!(l.blocked("quantri", home, now), Some(30));
    assert_eq!(l.blocked("nguoi-khac", home, now), None);
    // Lần sai đầu tiên ra khỏi cửa sổ: còn 29 lần, mở lại cho IP chưa sai lần nào.
    assert_eq!(l.blocked("quantri", home, t0 + LOGIN_WINDOW), None);

    // Đăng nhập đúng từ một IP xoá lần sai của tên đó từ IP đó, không xoá hộ số đếm mọi IP.
    let l = Limits::default();
    for _ in 0..LOGIN_FAILS - 1 {
        l.failed("quantri", home, t0);
    }
    l.passed("quantri", home);
    for _ in 0..LOGIN_FAILS - 1 {
        l.failed("quantri", home, t0);
    }
    assert_eq!(l.blocked("quantri", home, t0), None);
    l.failed("quantri", home, t0);
    assert_eq!(l.blocked("quantri", home, t0), Some(60));
    assert_eq!(l.name_fails("quantri"), 2 * LOGIN_FAILS - 1);
}

/// Hai request sai xong gần như cùng lúc có thể ghi lần sai lệch thứ tự giờ (request bắt đầu trước xong sau): hàng lần
/// sai vẫn cũ trước, tính giây chờ không bao giờ trừ quá tay (trước đây `LOGIN_WINDOW - đã qua` có thể âm và panic).
#[test]
fn wrong_logins_recorded_out_of_order_never_break_the_wait() {
    let l = Limits::default();
    let t0 = Instant::now();
    let home = ip("203.0.113.9");
    let at = |secs: u64| t0 + Duration::from_secs(secs);
    // Lần sai lúc giây 5 ghi trước, rồi tới các lần lúc giây 0 (ghi sau dù xảy ra trước).
    l.failed("quantri", home, at(5));
    for _ in 0..LOGIN_FAILS {
        l.failed("quantri", home, at(0));
    }
    // Các lần ghi sau lấy mốc của lần ghi trước (giây 5), không lùi về giây 0. Mọi mốc tới lúc hết cửa sổ: không panic,
    // luôn đang chặn, giây chờ không vượt cửa sổ; hết hẳn sau cửa sổ của lần ghi muộn nhất.
    for ms in (0..65_000).step_by(250) {
        let now = t0 + Duration::from_millis(ms);
        let wait = l.blocked("quantri", home, now);
        assert!(
            wait.is_some_and(|w| (1..=60).contains(&w)),
            "{ms}: {wait:?}"
        );
    }
    assert_eq!(l.blocked("quantri", home, at(64)), Some(1));
    assert_eq!(l.blocked("quantri", home, at(65)), None);
    assert_eq!(l.name_fails("quantri"), 0);
    // Đồng hồ của request ghi sau còn chạy trước cả mốc đang hỏi (`now` nhỏ hơn mọi lần sai): cũng không panic.
    for _ in 0..LOGIN_FAILS {
        l.failed("quantri", home, at(100));
    }
    assert_eq!(l.blocked("quantri", home, at(90)), Some(60));
}

/// Lượt của (tên, IP) được giữ từ trước khi băm: một IP gửi dồn nhiều lần cùng lúc chỉ có `LOGIN_FAILS` lần được kiểm,
/// nên không tự mình đẩy tên đó tới mức chặn của mọi IP.
#[test]
fn attempts_in_flight_count_towards_the_ip_limit() {
    let l = Limits::default();
    let t0 = Instant::now();
    let (bad, home) = (ip("203.0.113.66"), ip("198.51.100.20"));
    // Năm lần đang băm: lần thứ sáu từ IP đó bị từ chối ngay; IP khác và tên khác không bị ảnh hưởng.
    let mut running: Vec<_> = (0..LOGIN_FAILS)
        .map(|n| {
            l.begin("quantri", bad, t0)
                .unwrap_or_else(|w| panic!("{n}: {w}"))
        })
        .collect();
    assert_eq!(l.begin("quantri", bad, t0).err(), Some(1));
    assert!(l.begin("quantri", home, t0).is_ok());
    assert!(l.begin("nguoi-khac", bad, t0).is_ok());
    // Một lần bỏ dở (lỗi database, người gọi ngắt): trả lượt, không tính lần sai.
    drop(running.pop());
    assert_eq!(l.name_fails("quantri"), 0);
    let again = l.begin("quantri", bad, t0).unwrap();
    assert_eq!(l.begin("quantri", bad, t0).err(), Some(1));
    // Bốn lần sai: lượt đang giữ thành lần sai. Còn một lần đang băm: 4 + 1 đủ mức, vẫn chưa được thử thêm.
    for a in running {
        a.failed(t0);
    }
    assert_eq!(l.name_fails("quantri"), LOGIN_FAILS - 1);
    assert_eq!(l.blocked("quantri", bad, t0), None);
    assert_eq!(l.begin("quantri", bad, t0).err(), Some(1));
    // Lần cuối cũng sai: đủ năm lần sai, chặn tới hết cửa sổ như thường.
    again.failed(t0);
    assert_eq!(l.name_fails("quantri"), LOGIN_FAILS);
    assert_eq!(l.begin("quantri", bad, t0).err(), Some(60));
    assert_eq!(l.checking(), 0);
    assert!(l.begin("quantri", bad, t0 + LOGIN_WINDOW).is_ok());
    // Đăng nhập đúng: trả lượt và xoá lần sai của tên đó từ IP đó.
    let l = Limits::default();
    for _ in 0..LOGIN_FAILS - 1 {
        l.begin("quantri", home, t0).unwrap().failed(t0);
    }
    l.begin("quantri", home, t0).unwrap().passed();
    assert_eq!(l.checking(), 0);
    for _ in 0..LOGIN_FAILS - 1 {
        l.begin("quantri", home, t0).unwrap().failed(t0);
    }
    assert_eq!(l.blocked("quantri", home, t0), None);
}

/// 30 lần đăng nhập sai gửi cùng lúc từ một IP: chỉ 5 lần được kiểm mật khẩu, tên đó không chạm mức 30 lần của mọi IP,
/// quản trị viên thật từ IP khác vẫn vào được.
#[tokio::test]
async fn one_ip_flooding_wrong_logins_at_once_cannot_lock_the_admin_out_everywhere() {
    let admin = admin_of(shared_with(Arc::new(MemoryStore::default())));
    let app = router(admin.clone(), None);
    let flood: Vec<_> = (0..LOGIN_NAME_FAILS)
        .map(|_| {
            let app = app.clone();
            tokio::spawn(async move {
                login_from(&app, PROXY, Some("203.0.113.66"), ADMIN, "sai-mat-khau-123")
                    .await
                    .status
            })
        })
        .collect();
    let mut wrong = 0;
    for task in flood {
        match task.await.unwrap() {
            StatusCode::UNAUTHORIZED => wrong += 1,
            other => assert_eq!(other, StatusCode::TOO_MANY_REQUESTS),
        }
    }
    assert!((1..=LOGIN_FAILS).contains(&wrong), "{wrong}");
    assert_eq!(admin.limits.name_fails(ADMIN), wrong);
    assert_eq!(admin.limits.checking(), 0);
    let r = login_from(&app, PROXY, Some("198.51.100.20"), ADMIN, PASSWORD).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
}

/// Tên dài hơn mọi tên quản trị viên có thể có: trả lời như sai tên, không băm, không vào bảng đếm (một "tên" vài chục
/// KiB không nằm lại trong bộ nhớ), gửi bao nhiêu lần cũng vậy.
#[tokio::test]
async fn an_overlong_username_is_refused_without_being_counted() {
    let admin = admin_of(shared_with(Arc::new(MemoryStore::default())));
    let app = router(admin.clone(), None);
    let from = Some("203.0.113.70");
    let huge = "a".repeat(40_000);
    let just_over = "b".repeat(crate::accounts::USERNAME_MAX + 1);
    for name in [huge.as_str(), just_over.as_str()] {
        for n in 0..LOGIN_FAILS + 2 {
            let r = login_from(&app, PROXY, from, name, "sai-mat-khau-123").await;
            assert_eq!(r.status, StatusCode::UNAUTHORIZED, "{n}");
            assert_eq!(r.code(), "wrong_login");
        }
        assert_eq!(admin.limits.name_fails(name), 0);
        assert_eq!(
            admin
                .limits
                .blocked(name, ip("203.0.113.70"), Instant::now()),
            None
        );
    }
    // Tên dài đúng mức tối đa (không có tài khoản): vẫn đếm và chặn như thường.
    let longest = "c".repeat(crate::accounts::USERNAME_MAX);
    for _ in 0..LOGIN_FAILS {
        let r = login_from(&app, PROXY, from, &longest, "sai-mat-khau-123").await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    }
    assert_eq!(admin.limits.name_fails(&longest), LOGIN_FAILS);
    let r = login_from(&app, PROXY, from, &longest, "sai-mat-khau-123").await;
    assert_eq!(r.status, StatusCode::TOO_MANY_REQUESTS);
}

/// Biết tên quản trị viên không đủ để khoá người đó: kẻ dò bị chặn theo IP của mình, quản trị viên vẫn đăng nhập được.
#[tokio::test]
async fn a_guesser_is_locked_by_ip_and_cannot_lock_the_admin_out() {
    let app = app();
    let guesser = Some("203.0.113.66");
    for _ in 0..LOGIN_FAILS {
        let r = login_from(&app, PROXY, guesser, ADMIN, "sai-mat-khau-123").await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED);
    }
    let r = login_from(&app, PROXY, guesser, ADMIN, PASSWORD).await;
    assert_eq!(r.status, StatusCode::TOO_MANY_REQUESTS);
    assert_eq!(r.code(), "login_throttled");
    // Quản trị viên thật, từ IP của mình (cùng proxy): vào được.
    let r = login_from(&app, PROXY, Some("198.51.100.20"), ADMIN, PASSWORD).await;
    assert_eq!(r.status, StatusCode::OK, "{}", r.text);
    // Kết nối thẳng từ ngoài (không qua proxy) tự gửi header giả: IP vẫn là IP của kết nối, đổi header không né được.
    for n in 0..LOGIN_FAILS {
        let fake = format!("10.0.0.{n}");
        let r = login_from(
            &app,
            "198.51.100.99",
            Some(&fake),
            ADMIN,
            "sai-mat-khau-123",
        )
        .await;
        assert_eq!(r.status, StatusCode::UNAUTHORIZED, "{n}");
    }
    let r = login_from(&app, "198.51.100.99", Some("10.0.0.200"), ADMIN, PASSWORD).await;
    assert_eq!(r.status, StatusCode::TOO_MANY_REQUESTS);

    // Lịch sử thao tác ghi IP của từng lần đăng nhập, đúng hay sai.
    let logs = get(&app, "/api/v1/admin/logs?action=admin.login&limit=50").await;
    assert_eq!(logs.status, StatusCode::OK, "{}", logs.text);
    for want in ["203.0.113.66", "198.51.100.20", "198.51.100.99"] {
        assert!(logs.text.contains(want), "{want}: {}", logs.text);
    }
    assert!(!logs.text.contains("10.0.0.2"), "{}", logs.text);
}

/// Một IP gọi dồn dập chỉ làm chính nó bị 429.
#[tokio::test]
async fn one_caller_cannot_use_up_everyones_requests() {
    let admin = admin_of(shared_with(Arc::new(MemoryStore::default())));
    let app = router(admin.clone(), None);
    let ask = |forwarded: &'static str| {
        let app = app.clone();
        async move {
            let r = from(
                req(Method::GET, "/api/v1/admin/auth/me", None),
                PROXY,
                Some(forwarded),
            )
            .header(header::AUTHORIZATION, bearer(1, ADMIN, 1))
            .body(body(None))
            .unwrap();
            send(&app, r).await
        }
    };
    assert_eq!(ask("203.0.113.30").await.status, StatusCode::OK);
    // Dùng hết lượt của IP đó với mốc giờ ở tương lai: thùng không hồi lại trong lúc test chạy, không phụ thuộc máy
    // nhanh hay chậm.
    let ahead = Instant::now() + Duration::from_secs(3600);
    while admin.limits.take(ip("203.0.113.30"), ahead) {}
    let r = ask("203.0.113.30").await;
    assert_eq!(r.status, StatusCode::TOO_MANY_REQUESTS);
    assert_eq!(r.code(), "too_many_requests");
    // Người khác, qua cùng proxy, vẫn gọi được.
    assert_eq!(ask("203.0.113.31").await.status, StatusCode::OK);
}
