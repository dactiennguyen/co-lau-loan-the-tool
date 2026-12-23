use super::*;

const PASSWORD: &str = "mat-khau-du-dai-12";

fn check(vars: &[(&str, &str)], args: &[&str]) -> Result<Settings, Vec<String>> {
    let map: BTreeMap<String, String> = vars
        .iter()
        .map(|(k, v)| (k.to_string(), v.to_string()))
        .collect();
    let present: Vec<String> = map.keys().cloned().collect();
    Settings::from_vars(
        |k| map.get(k).cloned(),
        present,
        args.iter().map(|a| a.to_string()),
    )
}

fn errors(vars: &[(&str, &str)]) -> Vec<String> {
    check(vars, &[]).unwrap_err()
}

#[test]
fn defaults_need_no_variables() {
    let s = check(&[], &[]).unwrap();
    assert_eq!(s.addr.to_string(), DEFAULT_ADDR);
    assert!(s.database_url.is_none());
    assert!(s.admin.is_none());
    assert!(s.public.is_none());
    assert!(s.warnings.is_empty());
}

#[test]
fn public_api_variables() {
    let s = check(
        &[
            ("GAME_PUBLIC_ADDR", "127.0.0.1:7781"),
            ("GAME_PUBLIC_TRUST_PROXY", "1"),
            ("GAME_PUBLIC_REQUESTS_PER_MIN", "5"),
            ("GAME_PUBLIC_PORT", "7781"),
        ],
        &[],
    )
    .unwrap();
    let p = s.public.unwrap();
    assert_eq!(
        (p.addr.port(), p.trust_proxy, p.requests_per_min),
        (7781, true, 5)
    );
    assert!(s.warnings.is_empty(), "{:?}", s.warnings);
    let e = errors(&[("GAME_PUBLIC_ADDR", "0.0.0.0:7781"), ("GAME_LOG_DAYS", "0")]);
    assert_eq!(e.len(), 2, "{e:?}");
    assert!(e.iter().any(|m| m.contains("GAME_PUBLIC_ADDR")));
    let s = check(&[("GAME_PUBLIC_TRUST_PROXY", "1")], &[]).unwrap();
    assert!(s.public.is_none());
    assert!(
        s.warnings[0].contains("GAME_PUBLIC_ADDR"),
        "{:?}",
        s.warnings
    );
}

#[test]
fn every_bad_variable_is_reported_at_once() {
    let e = errors(&[
        ("GAME_SERVER_ADDR", "khong-phai-dia-chi"),
        ("GAME_LOG_DAYS", "abc"),
        ("GAME_ADMIN_SWAGGER", "bat"),
        ("GAME_BIND_ANY", "co"),
        ("GAME_CONNS_PER_IP", "-1"),
        ("DATABASE_URL", "mysql://x@y/z"),
        ("GAME_DATA", "/khong/co/world.toml"),
        ("GAME_MAPS", "/khong/co/maps"),
    ]);
    for want in [
        "GAME_SERVER_ADDR",
        "GAME_LOG_DAYS",
        "GAME_ADMIN_SWAGGER",
        "GAME_BIND_ANY",
        "GAME_CONNS_PER_IP",
        "DATABASE_URL",
        "GAME_DATA",
        "GAME_MAPS",
    ] {
        assert!(e.iter().any(|m| m.contains(want)), "{want}: {e:?}");
    }
}

#[test]
fn database_url_error_hides_the_value() {
    let e = errors(&[("DATABASE_URL", "postgres-matkhau-bimat")]);
    assert!(e.iter().all(|m| !m.contains("matkhau-bimat")), "{e:?}");
    let s = check(
        &[("DATABASE_URL", "postgres://game:pw@127.0.0.1:5434/game")],
        &[],
    )
    .unwrap();
    assert!(s.database_url.is_some());
    // Để trống: lưu trong bộ nhớ.
    assert!(check(&[("DATABASE_URL", " ")], &[])
        .unwrap()
        .database_url
        .is_none());
}

#[test]
fn log_days_range() {
    assert!(check(&[("GAME_LOG_DAYS", "1")], &[]).is_ok());
    assert!(check(&[("GAME_LOG_DAYS", "3650")], &[]).is_ok());
    assert!(check(&[("GAME_LOG_DAYS", "0")], &[]).is_err());
    assert!(check(&[("GAME_LOG_DAYS", "3651")], &[]).is_err());
}

#[test]
fn non_loopback_needs_bind_any() {
    let e = errors(&[("GAME_SERVER_ADDR", "0.0.0.0:7777")]);
    assert!(e[0].contains("GAME_BIND_ANY"), "{e:?}");
    for on in ["1", "true", "ON"] {
        let s = check(
            &[("GAME_SERVER_ADDR", "0.0.0.0:7777"), ("GAME_BIND_ANY", on)],
            &[],
        )
        .unwrap();
        assert!(s.addr.ip().is_unspecified());
    }
    // Cổng quản trị theo cùng biến.
    let s = check(
        &[("GAME_BIND_ANY", "1"), ("GAME_ADMIN_ADDR", "0.0.0.0:7780")],
        &[],
    )
    .unwrap();
    assert!(s.admin.unwrap().addr.ip().is_unspecified());
}

#[test]
fn admin_errors_come_with_the_rest() {
    let e = errors(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_USER", "phong"),
        ("GAME_LOG_DAYS", "x"),
    ]);
    assert!(e.iter().any(|m| m.contains("phải đặt cùng nhau")), "{e:?}");
    assert!(e.iter().any(|m| m.contains("GAME_LOG_DAYS")), "{e:?}");
    // Mật khẩu ngắn, tên sai dạng, token cũ còn trong .env.
    let e = errors(&[
        ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
        ("GAME_ADMIN_USER", "phong"),
        ("GAME_ADMIN_PASSWORD", "ngan"),
    ]);
    assert!(e.iter().any(|m| m.contains("GAME_ADMIN_PASSWORD")), "{e:?}");
    let e = errors(&[
        ("GAME_ADMIN_USER", "Có Dấu"),
        ("GAME_ADMIN_PASSWORD", PASSWORD),
    ]);
    assert!(e.iter().any(|m| m.contains("GAME_ADMIN_USER")), "{e:?}");
    let e = errors(&[("GAME_ADMIN_TOKEN", "0123456789abcdef0123456789abcdef")]);
    assert_eq!(e.len(), 1, "{e:?}");
    assert!(e[0].contains("GAME_ADMIN_TOKEN đã bỏ"), "{e:?}");
}

#[test]
fn the_first_admin_password_is_never_printed() {
    let s = check(
        &[
            ("GAME_ADMIN_ADDR", "127.0.0.1:7780"),
            ("GAME_ADMIN_USER", "Phong"),
            ("GAME_ADMIN_PASSWORD", PASSWORD),
        ],
        &[],
    )
    .unwrap();
    let first = s.admin.as_ref().unwrap().first.as_ref().unwrap();
    assert_eq!((first.0.as_str(), first.1 .0.as_str()), ("phong", PASSWORD));
    assert!(!format!("{s:?}").contains(PASSWORD));
}

#[test]
fn unknown_game_variables_only_warn() {
    let s = check(
        &[
            ("GAME_ADMIN_USR", "phong"),
            ("GAME_PORT", "7777"),
            ("POSTGRES_PASSWORD", "x"),
            ("GAME_ADMIN_USER", "phong"),
            ("GAME_ADMIN_PASSWORD", PASSWORD),
        ],
        &[],
    )
    .unwrap();
    assert_eq!(s.warnings.len(), 2, "{:?}", s.warnings);
    assert!(s.warnings.iter().any(|w| w.contains("GAME_ADMIN_USR")));
    assert!(s.warnings.iter().any(|w| w.contains("GAME_ADMIN_ADDR")));
}

#[test]
fn command_line_overrides_environment() {
    let s = check(
        &[("GAME_SERVER_ADDR", "khong-hop-le")],
        &["--addr", "127.0.0.1:9000"],
    )
    .unwrap();
    assert_eq!(s.addr.port(), 9000);
    assert!(check(&[], &["--addr"]).unwrap_err()[0].contains("--addr cần"));
    assert!(check(&[], &["--la"]).unwrap_err()[0].contains("Tham số không hiểu"));
}

#[test]
fn dotenv_lines() {
    let m = parse_dotenv(
        "# chú thích\n\nDATABASE_URL=\"postgres://a:b@c/d\"\nexport GAME_LOG_DAYS = 30\nGAME_ADMIN_PASSWORD='x=y'\nrac\n",
    );
    assert_eq!(m["DATABASE_URL"], "postgres://a:b@c/d");
    assert_eq!(m["GAME_LOG_DAYS"], "30");
    assert_eq!(m["GAME_ADMIN_PASSWORD"], "x=y");
    assert_eq!(m.len(), 3);
}

#[test]
fn db_connections_range() {
    let n = |v: &str| check(&[("GAME_DB_CONNECTIONS", v)], &[]).map(|s| s.db_connections);
    assert_eq!(
        check(&[], &[]).unwrap().db_connections,
        game_storage::PgStore::DEFAULT_CONNECTIONS
    );
    assert_eq!(n("1"), Ok(1));
    assert_eq!(n("40"), Ok(40));
    assert_eq!(n(&DB_CONNECTIONS_MAX.to_string()), Ok(DB_CONNECTIONS_MAX));
    for bad in ["0", "-1", "abc", "501"] {
        let e = n(bad).unwrap_err();
        assert!(
            e.iter().any(|m| m.contains("GAME_DB_CONNECTIONS")),
            "{bad}: {e:?}"
        );
    }
}
