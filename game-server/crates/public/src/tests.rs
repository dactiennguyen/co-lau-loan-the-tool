use std::collections::HashMap;
use std::net::IpAddr;
use std::time::{Duration, Instant};

use axum::http::HeaderMap;

use super::*;

fn cfg(vars: &[(&str, &str)]) -> Result<Option<Config>, String> {
    let m: HashMap<String, String> = vars
        .iter()
        .map(|(k, v)| (k.to_string(), v.to_string()))
        .collect();
    Config::from_vars(|k| m.get(k).cloned())
}

#[test]
fn closed_unless_the_address_is_set() {
    assert_eq!(cfg(&[]), Ok(None));
    assert_eq!(cfg(&[("GAME_PUBLIC_TRUST_PROXY", "1")]), Ok(None));
    assert_eq!(cfg(&[("GAME_PUBLIC_ADDR", "  ")]), Ok(None));
}

#[test]
fn config_defaults_and_checks() {
    let c = cfg(&[("GAME_PUBLIC_ADDR", "127.0.0.1:7781")])
        .unwrap()
        .unwrap();
    assert_eq!(
        c,
        Config {
            addr: "127.0.0.1:7781".parse().unwrap(),
            trust_proxy: false,
            requests_per_min: REQUESTS_PER_MIN,
            session_secret: None,
            cookie_secure: true,
            login_fails: LOGIN_FAILS,
            donate_secret: None,
        }
    );
    let c = cfg(&[
        ("GAME_PUBLIC_ADDR", "127.0.0.1:7781"),
        ("GAME_PUBLIC_DONATE_SECRET", " khoa-sieuthicode "),
    ])
    .unwrap()
    .unwrap();
    assert_eq!(c.donate_secret, Some(Secret("khoa-sieuthicode".into())));
    assert!(c
        .describe()
        .contains("khoá webhook ủng hộ từ GAME_PUBLIC_DONATE_SECRET"));
    assert!(cfg(&[("GAME_PUBLIC_ADDR", "0.0.0.0:7781")])
        .unwrap_err()
        .contains("127.0.0.1"));
    let c = cfg(&[
        ("GAME_PUBLIC_ADDR", "0.0.0.0:7781"),
        ("GAME_BIND_ANY", "1"),
        ("GAME_PUBLIC_TRUST_PROXY", "true"),
        ("GAME_PUBLIC_REQUESTS_PER_MIN", "0"),
    ])
    .unwrap()
    .unwrap();
    assert!(c.trust_proxy);
    assert_eq!(c.requests_per_min, 0);
    assert!(cfg(&[("GAME_PUBLIC_ADDR", "abc")]).is_err());
    assert!(cfg(&[
        ("GAME_PUBLIC_ADDR", "127.0.0.1:7781"),
        ("GAME_PUBLIC_TRUST_PROXY", "maybe")
    ])
    .is_err());
    assert!(cfg(&[
        ("GAME_PUBLIC_ADDR", "127.0.0.1:7781"),
        ("GAME_PUBLIC_REQUESTS_PER_MIN", "-1")
    ])
    .is_err());
}

fn xff(values: &[&str]) -> HeaderMap {
    let mut h = HeaderMap::new();
    for v in values {
        h.append("x-forwarded-for", v.parse().unwrap());
    }
    h
}

#[test]
fn forwarded_for_counts_only_when_trusted() {
    let peer: IpAddr = "172.18.0.1".parse().unwrap();
    let h = xff(&["203.0.113.7"]);
    assert_eq!(client_ip(peer, &h, false), peer);
    assert_eq!(
        client_ip(peer, &h, true),
        "203.0.113.7".parse::<IpAddr>().unwrap()
    );
    // Địa chỉ cuối cùng (do proxy ghi), không phải địa chỉ người gọi tự thêm ở đầu.
    let h = xff(&["1.1.1.1, 203.0.113.7"]);
    assert_eq!(client_ip(peer, &h, true).to_string(), "203.0.113.7");
    let h = xff(&["1.1.1.1", "198.51.100.2"]);
    assert_eq!(client_ip(peer, &h, true).to_string(), "198.51.100.2");
    // Không đọc được hay không có: IP kết nối.
    assert_eq!(client_ip(peer, &xff(&["rác"]), true), peer);
    assert_eq!(client_ip(peer, &HeaderMap::new(), true), peer);
    assert_eq!(
        client_ip(peer, &xff(&["::ffff:203.0.113.9"]), true).to_string(),
        "203.0.113.9"
    );
}

#[test]
fn each_ip_gets_its_own_requests_per_minute() {
    let r = Rate::new(3);
    let (a, b): (IpAddr, IpAddr) = ("10.0.0.1".parse().unwrap(), "10.0.0.2".parse().unwrap());
    let t = Instant::now();
    assert!((0..3).all(|_| r.take(a, t).is_ok()));
    // Hồi 3 lượt mỗi phút: chờ 20 giây cho một lượt.
    assert_eq!(r.take(a, t), Err(20));
    assert!(r.take(b, t).is_ok());
    assert!(r.take(a, t + Duration::from_secs(20)).is_ok());
    assert!(r.take(a, t + Duration::from_secs(21)).is_err());
    let none = Rate::new(0);
    assert!((0..100).all(|_| none.take(a, t).is_ok()));
}

#[test]
fn session_secret_is_checked_and_never_printed() {
    let base = ("GAME_PUBLIC_ADDR", "127.0.0.1:7781");
    let e = cfg(&[base, ("GAME_PUBLIC_SESSION_SECRET", "ngan-qua")]).unwrap_err();
    assert!(e.contains("32") && !e.contains("ngan-qua"), "{e}");
    let secret = "k".repeat(40);
    let c = cfg(&[
        base,
        ("GAME_PUBLIC_SESSION_SECRET", &secret),
        ("GAME_PUBLIC_COOKIE_SECURE", "0"),
        ("GAME_PUBLIC_LOGIN_FAILS", "3"),
    ])
    .unwrap()
    .unwrap();
    assert_eq!(c.session_secret, Some(Secret(secret.clone())));
    assert!(!c.cookie_secure);
    assert_eq!(c.login_fails, 3);
    assert!(!format!("{c:?}").contains(&secret));
    assert!(!c.describe().contains(&secret));
    assert!(cfg(&[base, ("GAME_PUBLIC_COOKIE_SECURE", "x")]).is_err());
}

#[test]
fn login_fails_block_an_ip_for_the_window() {
    let f = Fails::new(2);
    let (a, b): (IpAddr, IpAddr) = ("10.0.0.1".parse().unwrap(), "10.0.0.2".parse().unwrap());
    let t = Instant::now();
    f.failed(a, t);
    assert_eq!(f.blocked(a, t), None);
    f.failed(a, t + Duration::from_secs(60));
    assert_eq!(f.blocked(a, t + Duration::from_secs(60)), Some(14 * 60));
    assert_eq!(f.blocked(b, t), None);
    assert_eq!(
        f.blocked(a, t + ip::LOGIN_WINDOW),
        None,
        "lần sai đầu ra khỏi khoảng"
    );
    let off = Fails::new(0);
    (0..50).for_each(|_| off.failed(a, t));
    assert_eq!(off.blocked(a, t), None);
}

#[test]
fn session_tokens() {
    let keys = Keys::new(&[7u8; 32]);
    let mut a = game_core::model::Account {
        username: "tester_01".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
        salt: [2; 16],
        hash: [1; 32],
        iterations: 1,
        locked_until: None,
        lock_reason: None,
        clone: false,
        email_verified_at: None,
    };
    let now = 1_800_000_000_000;
    let t = keys.issue(&a, now);
    let c = keys.verify(&t, now).unwrap();
    assert!(keys.matches(&c, &a));
    // Hết hạn sau 7 ngày.
    assert!(keys
        .verify(&t, now + session::TTL_SECS * 1000 + 1000)
        .is_none());
    // Khoá khác, token bị sửa: không nhận.
    assert!(Keys::new(&[8u8; 32]).verify(&t, now).is_none());
    let mut forged = t.clone();
    forged.pop();
    assert!(keys.verify(&forged, now).is_none());
    // Đổi mật khẩu: token cũ không khớp.
    a.hash = [3; 32];
    assert!(!keys.matches(&c, &a));
    let cookie = session::cookie(Some(&t), true);
    assert!(cookie.contains("HttpOnly") && cookie.contains("SameSite=Strict"));
    assert!(cookie.contains("Path=/api") && cookie.ends_with("; Secure"));
    assert!(!session::cookie(None, false).contains("Secure"));
    let mut h = HeaderMap::new();
    h.insert(
        "cookie",
        format!("a=1; {}={t}; b=2", session::COOKIE)
            .parse()
            .unwrap(),
    );
    assert_eq!(session::from_headers(&h), Some(t));
}
