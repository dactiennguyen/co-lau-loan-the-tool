use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;

use game_core::register_guard::{CaptchaWhen, LoginWhen};
use game_core::rules::RegisterForm;
use game_storage::MemoryStore;

use super::*;
use crate::accounts::{register_from, RegisterError};

fn ip(s: &str) -> IpAddr {
    s.parse().unwrap()
}

fn shared() -> Shared {
    Shared::new(Arc::new(MemoryStore::default()))
}

fn form(n: u32) -> RegisterForm {
    RegisterForm {
        username: format!("nick_{n}"),
        password: "matkhau123".into(),
        confirm: "matkhau123".into(),
        full_name: "Nguyen Van An".into(),
        birth_date: "2000-01-15".into(),
        email: format!("nguyenvanan{n}@gmail.com"),
    }
}

/// Đáp án của mã đang chờ (test đọc thẳng bảng mã).
fn answer_of(s: &Shared, id: u32) -> String {
    s.guard.pending().get(&id).unwrap().answer.clone()
}

async fn set(s: &Shared, rules: GuardRules) {
    set_settings(s, rules, "admin").await.unwrap();
}

#[test]
fn a_code_is_used_once_from_the_same_ip() {
    let g = Guard::default();
    let home = Some(ip("14.251.3.7"));
    let i = g.issue(home, 1_000).unwrap();
    assert_ne!(i.id, 0);
    assert_eq!(i.length, 5);
    assert_eq!(&i.png[..4], b"\x89PNG");
    let right = g.pending().get(&i.id).unwrap().answer.clone();
    let a = |text: &str| CaptchaAnswer {
        id: i.id,
        text: text.into(),
    };
    // Sai IP: sai, và mã đã bỏ.
    assert_eq!(
        g.take(&a(&right), Some(ip("1.2.3.4")), 2_000),
        Err(GuardError::CaptchaWrong)
    );
    assert_eq!(
        g.take(&a(&right), home, 2_000),
        Err(GuardError::CaptchaWrong)
    );

    let i = g.issue(home, 1_000).unwrap();
    let right = g.pending().get(&i.id).unwrap().answer.clone();
    let typed = format!(" {} ", right.to_lowercase());
    let a = CaptchaAnswer {
        id: i.id,
        text: typed,
    };
    assert_eq!(g.take(&a, home, 2_000), Ok(()));
    assert_eq!(g.take(&a, home, 2_000), Err(GuardError::CaptchaWrong));

    let i = g.issue(home, 1_000).unwrap();
    let a = CaptchaAnswer {
        id: i.id,
        text: g.pending().get(&i.id).unwrap().answer.clone(),
    };
    assert_eq!(
        g.take(&a, home, 1_000 + 120 * SECOND_MS),
        Err(GuardError::CaptchaExpired)
    );
}

#[test]
fn images_per_ip_are_limited() {
    let g = Guard::default();
    let home = Some(ip("14.251.3.7"));
    for _ in 0..IMAGES_PER_IP_HOUR {
        g.issue(home, 5_000).unwrap();
    }
    assert_eq!(g.issue(home, 5_000), Err(GuardError::CaptchaTooMany));
    assert!(g.images_used_up(home, 5_000));
    assert!(!g.images_used_up(None, 5_000));
    assert!(g.issue(Some(ip("14.251.4.7")), 5_000).is_ok());
    assert!(g.issue(home, 5_000 + HOUR_MS).is_ok());
}

#[tokio::test]
async fn signups_are_limited_per_ip_and_subnet_and_counted_in_the_store() {
    let s = shared();
    set(
        &s,
        GuardRules {
            per_ip_hour: 2,
            per_subnet_hour: 3,
            ..GuardRules::default()
        },
    )
    .await;
    let plain = Attempt::plain(Channel::Game);
    let a = ip("14.251.3.7");
    register_from(&s, a, form(1), &plain).await.unwrap();
    register_from(&s, a, form(2), &plain).await.unwrap();
    assert_eq!(
        register_from(&s, a, form(3), &plain).await,
        Err(RegisterError::Guard(GuardError::IpLimited))
    );
    // Cùng dải /24, IP khác: còn một chỗ của dải.
    register_from(&s, ip("14.251.3.99"), form(4), &plain)
        .await
        .unwrap();
    assert_eq!(
        register_from(&s, ip("14.251.3.100"), form(5), &plain).await,
        Err(RegisterError::Guard(GuardError::IpLimited))
    );
    register_from(&s, ip("14.251.4.1"), form(6), &plain)
        .await
        .unwrap();
    // Lỗi form không tính là một lần lập nick.
    let mut bad = form(7);
    bad.confirm = "khac".into();
    assert!(matches!(
        register_from(&s, ip("14.251.5.1"), bad, &plain).await,
        Err(RegisterError::Form(..))
    ));
    assert_eq!(signups_last_hour(&s).await.unwrap(), 4);
    // Loopback không tính giới hạn (như docs/rules/limits.md).
    for n in 10..14 {
        register_from(&s, ip("127.0.0.1"), form(n), &plain)
            .await
            .unwrap();
    }
}

#[tokio::test]
async fn total_limit_counts_every_ip() {
    let s = shared();
    set(
        &s,
        GuardRules {
            total_hour: 2,
            ..GuardRules::default()
        },
    )
    .await;
    let plain = Attempt::plain(Channel::Web);
    register_from(&s, ip("1.1.1.1"), form(1), &plain)
        .await
        .unwrap();
    register_from(&s, ip("2.2.2.2"), form(2), &plain)
        .await
        .unwrap();
    assert_eq!(
        register_from(&s, ip("3.3.3.3"), form(3), &plain).await,
        Err(RegisterError::Guard(GuardError::TotalLimited))
    );
}

#[tokio::test]
async fn captcha_is_asked_only_where_switched_on() {
    let s = shared();
    let home = ip("14.251.3.7");
    // Mặc định tắt: không có ảnh, đăng ký như cũ.
    assert_eq!(image_for(&s, Channel::Game, home).await, Ok(None));
    set(
        &s,
        GuardRules {
            captcha_game: true,
            ..GuardRules::default()
        },
    )
    .await;
    assert!(captcha_on(&s, Channel::Game) && !captcha_on(&s, Channel::Web));
    assert_eq!(image_for(&s, Channel::Web, home).await, Ok(None));
    register_from(&s, home, form(1), &Attempt::plain(Channel::Web))
        .await
        .unwrap();

    let old_app = Attempt {
        channel: Channel::Game,
        captcha: None,
        knows_captcha: false,
        free_image: false,
    };
    assert_eq!(
        register_from(&s, home, form(2), &old_app).await,
        Err(RegisterError::Guard(GuardError::CaptchaOldClient))
    );
    assert_eq!(
        register_from(&s, home, form(2), &Attempt::plain(Channel::Game)).await,
        Err(RegisterError::Guard(GuardError::CaptchaMissing))
    );
    let i = image_for(&s, Channel::Game, home).await.unwrap().unwrap();
    let wrong = Attempt {
        channel: Channel::Game,
        captcha: Some(CaptchaAnswer {
            id: i.id,
            text: "ZZZZZ9".into(),
        }),
        knows_captcha: true,
        free_image: false,
    };
    assert_eq!(
        register_from(&s, home, form(2), &wrong).await,
        Err(RegisterError::Guard(GuardError::CaptchaWrong))
    );
    let i = image_for(&s, Channel::Game, home).await.unwrap().unwrap();
    let right = Attempt {
        channel: Channel::Game,
        captcha: Some(CaptchaAnswer {
            id: i.id,
            text: answer_of(&s, i.id),
        }),
        knows_captcha: true,
        free_image: false,
    };
    register_from(&s, home, form(2), &right).await.unwrap();
}

#[tokio::test]
async fn suspicious_mode_asks_once_the_subnet_has_signed_up() {
    let s = shared();
    set(
        &s,
        GuardRules {
            captcha_web: true,
            captcha_when: CaptchaWhen::Suspicious,
            suspicious_after: 1,
            ..GuardRules::default()
        },
    )
    .await;
    let home = ip("14.251.3.7");
    assert_eq!(image_for(&s, Channel::Web, home).await, Ok(None));
    register_from(&s, home, form(1), &Attempt::plain(Channel::Web))
        .await
        .unwrap();
    assert!(image_for(&s, Channel::Web, ip("14.251.3.8"))
        .await
        .unwrap()
        .is_some());
    assert_eq!(
        image_for(&s, Channel::Web, ip("14.252.3.8")).await,
        Ok(None)
    );
}

#[tokio::test]
async fn settings_are_checked_and_reloaded() {
    let s = shared();
    let bad = GuardRules {
        captcha_secs: 5,
        ..GuardRules::default()
    };
    assert!(matches!(
        set_settings(&s, bad, "admin").await,
        Err(SettingsError::Invalid(GuardError::OutOfRange { .. }))
    ));
    set(
        &s,
        GuardRules {
            captcha_game: true,
            captcha_length: 7,
            ..GuardRules::default()
        },
    )
    .await;
    let again = Shared::new(s.store.clone());
    load_settings(&again).await.unwrap();
    assert!(again.guard.rules().captcha_game);
    assert_eq!(again.guard.row().unwrap().updated_by, "admin");
    let i = again.guard.issue(None, 0).unwrap();
    assert_eq!(i.length, 7);
}

fn login<'a>(channel: Channel, username: &'a str) -> LoginAttempt<'a> {
    LoginAttempt {
        channel,
        username,
        captcha: None,
        ticket: None,
        knows_captcha: true,
        free_image: false,
    }
}

fn login_always() -> GuardRules {
    GuardRules {
        captcha_login_game: true,
        captcha_login_web: true,
        login_when: LoginWhen::Always,
        ..GuardRules::default()
    }
}

#[tokio::test]
async fn login_captcha_off_changes_nothing() {
    let s = shared();
    let home = ip("14.251.3.7");
    assert!(!login_captcha_on(&s, Channel::Game) && !login_captcha_on(&s, Channel::Web));
    assert_eq!(login_image_for(&s, Channel::Game, home, None), Ok(None));
    // Bản cũ, bản mới, có kèm mã hay vé rác: đều qua.
    let old_app = LoginAttempt {
        knows_captcha: false,
        free_image: false,
        ..login(Channel::Game, "an")
    };
    assert_eq!(login_check(&s, home, &old_app), Ok(()));
    let junk = LoginAttempt {
        captcha: Some(CaptchaAnswer {
            id: 7,
            text: "ZZZZZ".into(),
        }),
        ticket: Some("khong-phai-ve"),
        ..login(Channel::Game, "an")
    };
    assert_eq!(login_check(&s, home, &junk), Ok(()));
    // Không đếm lần sai cho ngưỡng hỏi mã. Vé vẫn cấp (mặc định có giới hạn lần sai theo tài khoản và theo IP: vé giúp
    // máy đang chơi nối lại được lúc tài khoản bị dò hay IP bị chặn); tắt cả hai giới hạn đó nữa thì không cấp.
    assert!(login_ticket(&s, "an", None).is_some());
    for _ in 0..10 {
        login_failed(&s, home, "an", true, Gate::Open);
    }
    set(
        &s,
        GuardRules {
            login_account_fails: 0,
            login_ip_fails: 0,
            ..GuardRules::default()
        },
    )
    .await;
    assert_eq!(login_ticket(&s, "binh", None), None);
    set(&s, login_always()).await;
    set(
        &s,
        GuardRules {
            login_when: LoginWhen::AfterFails,
            ..login_always()
        },
    )
    .await;
    assert_eq!(login_image_for(&s, Channel::Game, home, None), Ok(None));
}

#[tokio::test]
async fn login_always_needs_a_code_each_time() {
    let s = shared();
    let home = ip("14.251.3.7");
    set(&s, login_always()).await;
    // Mã đăng nhập bật không đụng tới đăng ký.
    assert!(!captcha_on(&s, Channel::Game));
    register_from(&s, home, form(1), &Attempt::plain(Channel::Game))
        .await
        .unwrap();

    let old_app = LoginAttempt {
        knows_captcha: false,
        free_image: false,
        ..login(Channel::Game, "nick_1")
    };
    assert_eq!(
        login_check(&s, home, &old_app),
        Err(GuardError::LoginOldClient)
    );
    assert_eq!(
        login_check(&s, home, &login(Channel::Game, "nick_1")),
        Err(GuardError::CaptchaMissing)
    );
    for channel in [Channel::Game, Channel::Web] {
        let i = login_image_for(&s, channel, home, None).unwrap().unwrap();
        let wrong = LoginAttempt {
            captcha: Some(CaptchaAnswer {
                id: i.id,
                text: "ZZZZZ9".into(),
            }),
            ..login(channel, "nick_1")
        };
        assert_eq!(login_check(&s, home, &wrong), Err(GuardError::CaptchaWrong));
        let i = login_image_for(&s, channel, home, None).unwrap().unwrap();
        let right = LoginAttempt {
            captcha: Some(CaptchaAnswer {
                id: i.id,
                text: answer_of(&s, i.id),
            }),
            ..login(channel, "nick_1")
        };
        assert_eq!(login_check(&s, home, &right), Ok(()));
        // Mỗi mã dùng một lần.
        assert_eq!(login_check(&s, home, &right), Err(GuardError::CaptchaWrong));
    }
}

#[tokio::test]
async fn a_ticket_skips_the_code_for_its_account_only() {
    let s = shared();
    let (home, away) = (ip("14.251.3.7"), ip("113.160.9.9"));
    set(&s, login_always()).await;
    let t = login_ticket(&s, "  Nick_1 ", None).unwrap();
    // 16 byte ngẫu nhiên của hệ điều hành, dạng hex.
    assert_eq!(t.len(), 2 * TICKET_BYTES);
    assert!(t
        .bytes()
        .all(|b| b.is_ascii_digit() || (b'a'..=b'f').contains(&b)));
    let with = |user, ticket| LoginAttempt {
        ticket: Some(ticket),
        ..login(Channel::Game, user)
    };
    // Đổi mạng (IP khác), tên gõ hoa thường khác: vé vẫn dùng được, dùng nhiều lần được tới khi có vé mới.
    assert_eq!(login_check(&s, home, &with("nick_1", &t)), Ok(()));
    assert_eq!(login_check(&s, away, &with("NICK_1", &t)), Ok(()));
    // Vé của tài khoản khác, vé rỗng, vé sai (khác độ dài, thiếu một ký tự, sai ký tự cuối, viết hoa): hỏi mã.
    let short = &t[..t.len() - 1];
    let last = if t.ends_with('0') { "1" } else { "0" };
    let (off_by_one, upper) = (format!("{short}{last}"), t.to_uppercase().replace('0', "O"));
    for (user, ticket) in [
        ("nick_2", t.as_str()),
        ("nick_1", ""),
        ("nick_1", "0123"),
        ("nick_1", short),
        ("nick_1", off_by_one.as_str()),
        ("nick_1", upper.as_str()),
    ] {
        assert_eq!(
            login_check(&s, home, &with(user, ticket)),
            Err(GuardError::CaptchaMissing),
            "{user} {ticket}"
        );
    }
    // Đăng nhập đúng kèm vé còn hạn: giữ nguyên vé (gói LoginTicket có thể không tới client lúc rớt mạng).
    assert_eq!(login_ticket(&s, "NICK_1", Some(&t)), Some(t.clone()));
    assert_eq!(login_check(&s, home, &with("nick_1", &t)), Ok(()));
    // Đăng nhập đúng không kèm vé (gõ mã, máy khác) hay kèm vé sai: vé mới thay vé cũ.
    let other = login_ticket(&s, "nick_1", Some("0123")).unwrap();
    assert_ne!(other, t);
    let next = login_ticket(&s, "nick_1", None).unwrap();
    assert!(next != t && next != other);
    assert_eq!(
        login_check(&s, home, &with("nick_1", &t)),
        Err(GuardError::CaptchaMissing)
    );
    assert_eq!(login_check(&s, home, &with("nick_1", &next)), Ok(()));
    // Hết hạn sau 24 giờ.
    let g = Guard::default();
    let t = g.ticket_for("an", None, 1_000).unwrap();
    let last = 1_000 + LOGIN_TICKET_SECS * SECOND_MS;
    assert!(g.ticket_ok("an", &t, last - 1));
    assert!(!g.ticket_ok("an", &t, last));
    // Dùng vé trước hạn thì gia hạn thêm 24 giờ từ lúc đó; vé đã hết hạn thì cấp vé khác.
    assert_eq!(g.ticket_for("an", Some(&t), last - 1), Some(t.clone()));
    assert!(g.ticket_ok("an", &t, last + 1_000));
    let late = last - 1 + LOGIN_TICKET_SECS * SECOND_MS;
    assert_ne!(g.ticket_for("an", Some(&t), late), Some(t.clone()));
    // Web không có vé: tắt mã đăng nhập trong game và hai giới hạn lần sai (tài khoản, IP) thì không cấp.
    set(
        &s,
        GuardRules {
            captcha_login_game: false,
            login_account_fails: 0,
            login_ip_fails: 0,
            ..login_always()
        },
    )
    .await;
    assert_eq!(login_ticket(&s, "nick_1", None), None);
}

#[tokio::test]
async fn after_fails_asks_only_the_account_that_keeps_failing_from_that_ip() {
    let s = shared();
    let (home, away) = (ip("14.251.3.7"), ip("113.160.9.9"));
    set(
        &s,
        GuardRules {
            captcha_login_game: true,
            captcha_login_web: true,
            login_fails_after: 3,
            ..GuardRules::default()
        },
    )
    .await;
    let old_app = |user| LoginAttempt {
        knows_captcha: false,
        ..login(Channel::Game, user)
    };
    // Chưa sai lần nào: bản cũ đăng nhập như thường, không có ảnh.
    assert_eq!(login_check(&s, home, &old_app("an")), Ok(()));
    assert_eq!(
        login_image_for(&s, Channel::Game, home, Some("an")),
        Ok(None)
    );
    login_failed(&s, home, "an", true, Gate::Open);
    login_failed(&s, home, " AN ", true, Gate::Open);
    assert_eq!(login_check(&s, home, &old_app("an")), Ok(()));
    // Lần sai thứ ba của tài khoản đó từ IP đó (game hay web đều tính): bị hỏi mã trên cả hai đường.
    login_failed(&s, home, "An", true, Gate::Open);
    assert_eq!(
        login_check(&s, home, &old_app("an")),
        Err(GuardError::LoginOldClient)
    );
    assert_eq!(
        login_check(&s, home, &login(Channel::Web, "AN")),
        Err(GuardError::CaptchaMissing)
    );
    assert!(matches!(
        login_image_for(&s, Channel::Web, home, Some("an")),
        Ok(Some(_))
    ));
    // Người khác chung IP (4G, quán net) không bị hỏi, kể cả bản cũ; chưa biết tài khoản nào thì cũng chưa có ảnh.
    assert_eq!(login_check(&s, home, &old_app("binh")), Ok(()));
    assert_eq!(
        login_image_for(&s, Channel::Game, home, Some("binh")),
        Ok(None)
    );
    assert_eq!(login_image_for(&s, Channel::Game, home, None), Ok(None));
    // Tài khoản đó từ IP khác không bị ảnh hưởng.
    assert_eq!(login_check(&s, away, &old_app("an")), Ok(()));
    // Dò nhiều tài khoản từ một IP (mỗi cái một lần): đủ 3 × 10 lần thì cả IP bị hỏi.
    for n in 3..(3 * LOGIN_IP_FAILS_FACTOR - 1) {
        login_failed(&s, home, &format!("nick_{n}"), true, Gate::Open);
    }
    assert_eq!(login_check(&s, home, &old_app("binh")), Ok(()));
    login_failed(&s, home, "nick_cuoi", true, Gate::Open);
    assert_eq!(
        login_check(&s, home, &old_app("binh")),
        Err(GuardError::LoginOldClient)
    );
    assert!(matches!(
        login_image_for(&s, Channel::Game, home, None),
        Ok(Some(_))
    ));
    assert_eq!(login_check(&s, away, &old_app("binh")), Ok(()));
    // Loopback không đếm.
    for _ in 0..5 {
        login_failed(&s, ip("127.0.0.1"), "an", true, Gate::Open);
    }
    assert_eq!(login_check(&s, ip("127.0.0.1"), &old_app("an")), Ok(()));
}

#[test]
fn login_fails_are_forgotten_after_an_hour() {
    let g = Guard::default();
    let home = ip("14.251.3.7");
    for at in [0, 1_000, 2_000] {
        g.login_fail_add(home, "an", at);
    }
    let an = |after, now| g.login_failed_enough(Some(home), Some("an"), after, now);
    assert!(an(3, 2_000));
    assert!(an(3, HOUR_MS - 1));
    // Lần sai đầu ra khỏi giờ: còn hai.
    assert!(!an(3, HOUR_MS));
    assert!(an(2, HOUR_MS));
    assert!(!g.login_failed_enough(None, Some("an"), 1, 2_000));
    // Tài khoản khác, hay chưa biết tài khoản: chỉ tính khi cả IP sai đủ gấp 10.
    assert!(!g.login_failed_enough(Some(home), Some("binh"), 1, 2_000));
    assert!(!g.login_failed_enough(Some(home), None, 1, 2_000));
}

#[tokio::test]
async fn players_online_before_the_switch_get_one_relogin_without_a_code() {
    let s = shared();
    let home = ip("14.251.3.7");
    // Tắt: Ping không ghi gì.
    online(&s, "an");
    set(&s, login_always()).await;
    let relogin = |user| LoginAttempt {
        knows_captcha: false,
        ..login(Channel::Game, user)
    };
    assert_eq!(
        login_check(&s, home, &relogin("an")),
        Err(GuardError::LoginOldClient)
    );
    // Đang online từ trước lúc bật (không có vé): Ping kế tiếp ghi một lần đăng nhập lại không cần mã.
    online(&s, " An ");
    assert_eq!(login_check(&s, home, &relogin("an")), Ok(()));
    // Chỉ một lần; người khác không được hưởng.
    assert_eq!(
        login_check(&s, home, &relogin("an")),
        Err(GuardError::LoginOldClient)
    );
    online(&s, "an");
    assert_eq!(
        login_check(&s, home, &relogin("binh")),
        Err(GuardError::LoginOldClient)
    );
    // Trên web không có lần này.
    assert_eq!(
        login_check(&s, home, &login(Channel::Web, "an")),
        Err(GuardError::CaptchaMissing)
    );
    // Lần đăng nhập đúng cấp vé: từ đó Ping giữ vé chứ không ghi thêm lần miễn mã.
    let t = login_ticket(&s, "an", None).unwrap();
    online(&s, "an");
    assert_eq!(
        login_check(&s, home, &relogin("an")),
        Err(GuardError::LoginOldClient)
    );
    let with_ticket = LoginAttempt {
        ticket: Some(&t),
        ..login(Channel::Game, "an")
    };
    assert_eq!(login_check(&s, home, &with_ticket), Ok(()));
}

#[test]
fn a_ticket_lives_while_its_player_stays_online() {
    let g = Guard::default();
    let t = g.ticket_for("an", None, 0).unwrap();
    let day = LOGIN_TICKET_SECS * SECOND_MS;
    // Treo máy 3 ngày, Ping đều: vé còn dùng được, và còn thêm 24 giờ sau Ping cuối.
    let mut now = 0;
    while now < 3 * day {
        now += HOUR_MS;
        g.seen_online("an", now, true);
    }
    assert!(g.ticket_ok("an", &t, now + day - 1));
    assert!(!g.ticket_ok("an", &t, now + day));
    // Vé đã hết hạn (rời game quá 24 giờ) thì Ping của phiên khác không làm sống lại; ghi lần miễn mã, hết hạn sau 24 giờ.
    let late = now + day + 5;
    g.seen_online("an", late, true);
    assert!(!g.ticket_ok("an", &t, late));
    assert!(!g.grace_take("binh", late));
    assert!(g.grace_take("an", late + day - 1));
    assert!(!g.grace_take("an", late + day - 1));
    g.seen_online("an", late, true);
    assert!(!g.grace_take("an", late + day));
}

#[tokio::test]
async fn login_images_are_counted_apart_from_register_images() {
    let s = shared();
    let home = ip("14.251.3.7");
    set(
        &s,
        GuardRules {
            captcha_game: true,
            ..login_always()
        },
    )
    .await;
    // Đốt hết ảnh đăng ký của IP: đăng nhập vẫn lấy được ảnh, vẫn báo "nhập mã" chứ không phải "quá nhiều lần".
    let now = (s.clock)();
    for _ in 0..IMAGES_PER_IP_HOUR {
        s.guard.issue(Some(home), now).unwrap();
    }
    assert!(matches!(
        image_for(&s, Channel::Game, home).await,
        Err(GuardError::CaptchaTooMany)
    ));
    assert!(matches!(
        login_image_for(&s, Channel::Game, home, None),
        Ok(Some(_))
    ));
    assert_eq!(
        login_check(&s, home, &login(Channel::Game, "an")),
        Err(GuardError::CaptchaMissing)
    );
    // Hết ảnh đăng nhập (số riêng, rộng hơn): báo rõ; IP khác không sao.
    let g = Guard::default();
    for _ in 0..LOGIN_IMAGES_PER_IP_HOUR {
        g.issue_login(Some(home), 5_000).unwrap();
    }
    assert!(matches!(
        g.issue_login(Some(home), 5_000),
        Err(GuardError::CaptchaTooMany)
    ));
    assert!(g.login_images_used_up(Some(home), 5_000) && !g.images_used_up(Some(home), 5_000));
    assert!(g.issue(Some(home), 5_000).is_ok());
    assert!(g.issue_login(Some(ip("14.251.4.7")), 5_000).is_ok());
    assert!(g.issue_login(Some(home), 5_000 + HOUR_MS).is_ok());
}

#[tokio::test]
async fn a_connection_keeps_a_few_images_when_the_ip_has_none_left() {
    let s = shared();
    let home = ip("14.251.3.7");
    set(
        &s,
        GuardRules {
            captcha_game: true,
            ..login_always()
        },
    )
    .await;
    // IP còn ảnh: tính vào IP như thường, kết nối không mất ảnh riêng.
    let got = login_image_with(&s, Channel::Game, home, None, true).unwrap();
    assert!(matches!(got, Some((_, false))));
    let got = image_with(&s, Channel::Game, home, true).await.unwrap();
    assert!(matches!(got, Some((_, false))));

    // Một máy chung IP xin hết ảnh của cả hai việc.
    let now = (s.clock)();
    while s.guard.issue_login(Some(home), now).is_ok() {}
    while s.guard.issue(Some(home), now).is_ok() {}
    // Kết nối hết ảnh riêng (và web): bị từ chối, báo rõ.
    assert!(matches!(
        login_image_with(&s, Channel::Game, home, None, false),
        Err(GuardError::CaptchaTooMany)
    ));
    assert!(matches!(
        login_image_for(&s, Channel::Web, home, None),
        Err(GuardError::CaptchaTooMany)
    ));
    assert!(matches!(
        image_with(&s, Channel::Game, home, false).await,
        Err(GuardError::CaptchaTooMany)
    ));
    assert_eq!(
        login_check(&s, home, &login(Channel::Game, "an")),
        Err(GuardError::CaptchaTooMany)
    );
    // Kết nối còn ảnh riêng: vẫn có ảnh (trả `true`), được nhắc nhập mã, và mã đúng thì qua.
    let free = LoginAttempt {
        free_image: true,
        ..login(Channel::Game, "an")
    };
    assert_eq!(
        login_check(&s, home, &free),
        Err(GuardError::CaptchaMissing)
    );
    let (i, used_free) = login_image_with(&s, Channel::Game, home, None, true)
        .unwrap()
        .unwrap();
    assert!(used_free);
    let right = LoginAttempt {
        captcha: Some(CaptchaAnswer {
            id: i.id,
            text: answer_of(&s, i.id),
        }),
        ..login(Channel::Game, "an")
    };
    assert_eq!(login_check(&s, home, &right), Ok(()));
    // Đăng ký cũng vậy.
    let (i, used_free) = image_with(&s, Channel::Game, home, true)
        .await
        .unwrap()
        .unwrap();
    assert!(used_free);
    let mine = Attempt {
        channel: Channel::Game,
        captcha: None,
        knows_captcha: true,
        free_image: true,
    };
    assert_eq!(
        register_from(&s, home, form(9), &mine).await,
        Err(RegisterError::Guard(GuardError::CaptchaMissing))
    );
    let right = Attempt {
        captcha: Some(CaptchaAnswer {
            id: i.id,
            text: answer_of(&s, i.id),
        }),
        ..mine
    };
    register_from(&s, home, form(9), &right).await.unwrap();
}

static LOCK_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn lock_clock() -> u64 {
    LOCK_CLOCK.load(Ordering::Relaxed)
}

const LOCK_WINDOW: u64 = 15 * MINUTE_MS;

fn locked(minutes: u64) -> Result<Gate, GuardError> {
    Err(GuardError::LoginLocked { minutes })
}

/// Chặn dò mật khẩu theo IP: luôn chạy (captcha tắt hết), tên bịa cũng tính, lần bị từ chối không tính thêm, hết khoảng
/// thì mở. Nhiều người chơi chung một IP của nhà mạng: vé còn hạn của chính tài khoản đang đăng nhập vẫn qua được.
#[tokio::test]
async fn thirty_wrong_logins_lock_the_ip_for_the_window_except_for_a_ticket_holder() {
    let s = shared().with_clock(lock_clock);
    let (home, away) = (ip("14.251.3.7"), ip("113.160.9.9"));
    let t0 = lock_clock();
    assert_eq!(s.guard.rules(), GuardRules::default());
    let max = s.guard.rules().login_ip_fails;
    assert_eq!(max, 30);
    // 29 lần sai, mỗi lần một tên bịa: chưa chặn.
    for n in 0..max - 1 {
        assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open), "{n}");
        login_failed(&s, home, &format!("ten_bia_{n}"), false, Gate::Open);
    }
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    // Lần sai thứ ba mươi, một phút sau: từ lần kế tiếp thì từ chối, với mọi tài khoản không kèm vé.
    LOCK_CLOCK.store(t0 + MINUTE_MS, Ordering::Relaxed);
    login_failed(&s, home, "ten_bia_cuoi", false, Gate::Open);
    assert_eq!(login_gate(&s, home, "an", None), locked(14));
    assert_eq!(login_gate(&s, home, "binh", None), locked(14));
    // Người đang chơi sau cùng IP đó (có vé của lần mật khẩu đúng trước): vẫn được kiểm mật khẩu. Vé chỉ mở cho đúng
    // tài khoản của nó; vé sai, vé rỗng thì như không có.
    let ticket = login_ticket(&s, "an", None).unwrap();
    assert_eq!(
        login_gate(&s, home, " An ", Some(&ticket)),
        Ok(Gate::Ticket)
    );
    assert_eq!(login_gate(&s, home, "binh", Some(&ticket)), locked(14));
    for bad in ["", "0123456789abcdef0123456789abcdef"] {
        assert_eq!(login_gate(&s, home, "an", Some(bad)), locked(14), "{bad}");
    }
    // Mật khẩu đúng kèm vé: vé giữ nguyên. Qua được nhờ vé mà sai mật khẩu: bỏ vé, lần sau bị từ chối như mọi người.
    assert_eq!(login_ticket(&s, "an", Some(&ticket)), Some(ticket.clone()));
    assert_eq!(login_gate(&s, home, "an", Some(&ticket)), Ok(Gate::Ticket));
    login_failed(&s, home, "an", true, Gate::Ticket);
    assert_eq!(login_gate(&s, home, "an", Some(&ticket)), locked(14));
    // Tên bịa không vào bảng tài khoản (chỉ lần sai kèm vé ở trên là của tài khoản thật), IP khác vẫn đăng nhập được.
    assert_eq!(s.guard.lock_user.lock().unwrap().len(), 1);
    assert_eq!(login_gate(&s, away, "an", None), Ok(Gate::Open));
    assert_eq!(login_gate(&s, away, "ten_bia_0", None), Ok(Gate::Open));
    // Hỏi lại bao nhiêu lần cũng không tính thêm: 29 lần sai đầu ra khỏi khoảng là còn hai lần, mở lại.
    for _ in 0..50 {
        assert!(login_gate(&s, home, "an", None).is_err());
    }
    LOCK_CLOCK.store(t0 + LOCK_WINDOW - 1, Ordering::Relaxed);
    assert_eq!(login_gate(&s, home, "an", None), locked(1));
    LOCK_CLOCK.store(t0 + LOCK_WINDOW, Ordering::Relaxed);
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
}

static TOKEN_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn token_clock() -> u64 {
    TOKEN_CLOCK.load(Ordering::Relaxed)
}

/// Mã ghi nhớ máy không dùng được (`token_failed`): tính cho IP và ngưỡng hỏi mã, không tính cho tài khoản; IP đang bị
/// chặn thì từ chối mà không tính thêm lần sai nào.
#[tokio::test]
async fn a_bad_device_token_counts_for_the_ip_only_and_not_at_all_while_the_ip_is_locked() {
    let s = shared().with_clock(token_clock);
    let home = ip("14.251.3.7");
    let t0 = token_clock();
    set(
        &s,
        GuardRules {
            login_ip_fails: 3,
            login_account_fails: 2,
            ..GuardRules::default()
        },
    )
    .await;
    // Hai mã bịa cho tài khoản `an` lúc đầu, một mã nữa mười phút sau: IP đủ ba lần sai, tài khoản không bị tính lần nào.
    assert_eq!(token_failed(&s, home, "an"), Ok(()));
    assert_eq!(token_failed(&s, home, " AN "), Ok(()));
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    TOKEN_CLOCK.store(t0 + 10 * MINUTE_MS, Ordering::Relaxed);
    assert_eq!(token_failed(&s, home, "an"), Ok(()));
    assert!(s.guard.lock_user.lock().unwrap().is_empty());
    assert_eq!(login_gate(&s, home, "binh", None), locked(5));
    assert_eq!(
        login_gate(&s, ip("113.160.9.9"), "an", None),
        Ok(Gate::Open)
    );
    // IP đang bị chặn: mã bịa bị từ chối với câu của chặn dò mật khẩu, gửi bao nhiêu cũng không tính thêm.
    for _ in 0..20 {
        assert_eq!(
            token_failed(&s, home, "an"),
            Err(GuardError::LoginLocked { minutes: 5 })
        );
    }
    // Hai lần sai đầu ra khỏi khoảng: còn đúng một lần (lần ở phút thứ mười), IP mở lại.
    TOKEN_CLOCK.store(t0 + LOCK_WINDOW, Ordering::Relaxed);
    assert_eq!(login_gate(&s, home, "binh", None), Ok(Gate::Open));
    assert_eq!(token_failed(&s, home, "an"), Ok(()));
    assert_eq!(login_gate(&s, home, "binh", None), Ok(Gate::Open));
    assert_eq!(token_failed(&s, home, "an"), Ok(()));
    assert_eq!(login_gate(&s, home, "binh", None), locked(10));
    // Loopback không tính.
    for _ in 0..10 {
        assert_eq!(token_failed(&s, ip("127.0.0.1"), "an"), Ok(()));
    }
    assert_eq!(login_gate(&s, ip("127.0.0.1"), "an", None), Ok(Gate::Open));
}

/// Phiên vào bằng mã ghi nhớ máy (`token_session`) có vé như sau một lần mật khẩu đúng: Ping của phiên đó giữ vé, không
/// ghi lần đăng nhập lại không cần mã cho kết nối khác dùng.
#[tokio::test]
async fn a_token_session_holds_a_ticket_so_its_pings_leave_no_free_relogin() {
    let s = shared();
    let home = ip("14.251.3.7");
    set(&s, login_always()).await;
    let relogin = |user| LoginAttempt {
        knows_captcha: false,
        ..login(Channel::Game, user)
    };
    // Vào bằng mã (không có vé nào trước đó), rồi Ping nhiều lần: kết nối khác không được miễn mã.
    token_session(&s, " An ");
    for _ in 0..3 {
        online(&s, "an");
        assert_eq!(
            login_check(&s, home, &relogin("an")),
            Err(GuardError::LoginOldClient)
        );
    }
    assert!(s.guard.grace.lock().unwrap().is_empty());
    // Đang có lần miễn mã (online từ trước lúc bật): vào bằng mã thì lần đó mất.
    let s = shared();
    online(&s, "binh");
    set(&s, login_always()).await;
    online(&s, "binh");
    assert_eq!(s.guard.grace.lock().unwrap().len(), 1);
    token_session(&s, "binh");
    assert!(s.guard.grace.lock().unwrap().is_empty());
    assert_eq!(
        login_check(&s, home, &relogin("binh")),
        Err(GuardError::LoginOldClient)
    );
    // Máy khác đang cầm vé còn hạn của tài khoản: vào bằng mã không làm vé đó chết.
    let t = login_ticket(&s, "chi", None).unwrap();
    token_session(&s, "chi");
    let with_ticket = LoginAttempt {
        ticket: Some(&t),
        ..login(Channel::Game, "chi")
    };
    assert_eq!(login_check(&s, home, &with_ticket), Ok(()));
    // Không cấp vé (captcha đăng nhập trong game tắt, không giới hạn lần sai nào): không ghi gì.
    let s = shared();
    set(
        &s,
        GuardRules {
            login_account_fails: 0,
            login_ip_fails: 0,
            ..GuardRules::default()
        },
    )
    .await;
    token_session(&s, "an");
    assert!(s.guard.tickets.lock().unwrap().is_empty());
}

static ACCOUNT_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn account_clock() -> u64 {
    ACCOUNT_CLOCK.load(Ordering::Relaxed)
}

/// Chặn theo tài khoản: lần sai từ mọi IP cộng lại; đang chặn thì mật khẩu đúng cũng không được kiểm, trừ lần kèm vé còn
/// hạn của chính tài khoản đó. Cả IP lẫn tài khoản cùng bị chặn thì vé vẫn qua, không vé thì chờ cái lâu hơn.
#[tokio::test]
async fn ten_wrong_passwords_lock_the_account_everywhere_except_for_its_ticket() {
    let s = shared().with_clock(account_clock);
    let t0 = account_clock();
    let from = |n: u32| ip(&format!("14.251.{n}.7"));
    // Máy của chủ tài khoản đăng nhập đúng từ trước: có vé.
    let ticket = login_ticket(&s, "an", None).unwrap();
    // Mười IP, mỗi IP sai một lần (tên gõ hoa thường khác nhau vẫn là một tài khoản): không IP nào chạm giới hạn của IP.
    for n in 0..10 {
        assert_eq!(login_gate(&s, from(n), "an", None), Ok(Gate::Open), "{n}");
        login_failed(
            &s,
            from(n),
            if n % 2 == 0 { "an" } else { " AN " },
            true,
            Gate::Open,
        );
    }
    let fresh = ip("113.160.9.9");
    assert_eq!(login_gate(&s, fresh, "an", None), locked(15));
    assert_eq!(login_gate(&s, from(0), "An", None), locked(15));
    // Tài khoản khác, từ IP mới hay từ chính các IP vừa sai, không bị ảnh hưởng.
    assert_eq!(login_gate(&s, fresh, "binh", None), Ok(Gate::Open));
    assert_eq!(login_gate(&s, from(0), "binh", None), Ok(Gate::Open));
    // Vé còn hạn của tài khoản đó: được kiểm mật khẩu. Vé sai, vé rỗng, vé của tài khoản khác: không.
    assert_eq!(login_gate(&s, fresh, "an", Some(&ticket)), Ok(Gate::Ticket));
    let other = login_ticket(&s, "binh", None).unwrap();
    for bad in ["", "0123456789abcdef0123456789abcdef", other.as_str()] {
        assert_eq!(login_gate(&s, fresh, "an", Some(bad)), locked(15), "{bad}");
    }
    // Mật khẩu đúng kèm vé: vé giữ nguyên, lần sau vẫn qua.
    assert_eq!(login_ticket(&s, "an", Some(&ticket)), Some(ticket.clone()));
    assert_eq!(login_gate(&s, fresh, "an", Some(&ticket)), Ok(Gate::Ticket));
    // Qua được nhờ vé mà sai mật khẩu: bỏ vé, người cầm vé cũ không dò tiếp được.
    login_failed(&s, fresh, "an", true, Gate::Ticket);
    assert_eq!(login_gate(&s, fresh, "an", Some(&ticket)), locked(15));
    // IP `fresh` cũng bị chặn (30 lần sai tên bịa, năm phút sau): tài khoản khác chờ theo IP, tài khoản đang bị chặn chờ
    // cái lâu hơn; vé mới của `an` (đăng nhập đúng từ IP khác) qua được cả hai.
    ACCOUNT_CLOCK.store(t0 + 5 * MINUTE_MS, Ordering::Relaxed);
    for n in 0..30 {
        login_failed(&s, fresh, &format!("ten_bia_{n}"), false, Gate::Open);
    }
    assert_eq!(login_gate(&s, fresh, "binh", None), locked(15));
    assert_eq!(login_gate(&s, fresh, "an", None), locked(15));
    assert_eq!(login_gate(&s, from(0), "an", None), locked(10));
    assert_eq!(login_gate(&s, from(0), "binh", None), Ok(Gate::Open));
    let again = login_ticket(&s, "an", None).unwrap();
    assert_eq!(login_gate(&s, fresh, "an", Some(&again)), Ok(Gate::Ticket));
    // Hết khoảng của tài khoản (tính từ lần sai kèm vé ở trên, lúc t0): `an` từ IP sạch mở lại, từ IP `fresh` còn chờ IP.
    ACCOUNT_CLOCK.store(t0 + LOCK_WINDOW - 1, Ordering::Relaxed);
    assert_eq!(login_gate(&s, from(0), "an", None), locked(1));
    assert_eq!(login_gate(&s, fresh, "an", None), locked(6));
    ACCOUNT_CLOCK.store(t0 + LOCK_WINDOW, Ordering::Relaxed);
    assert_eq!(login_gate(&s, from(0), "an", None), Ok(Gate::Open));
    assert_eq!(login_gate(&s, fresh, "an", None), locked(5));
    ACCOUNT_CLOCK.store(t0 + LOCK_WINDOW + 5 * MINUTE_MS, Ordering::Relaxed);
    assert_eq!(login_gate(&s, fresh, "an", None), Ok(Gate::Open));
}

/// 0 là tắt từng giới hạn; quản trị viên đổi số thì áp dụng ngay cho các lần sai đã ghi; loopback không tính trừ khi bật.
#[tokio::test]
async fn login_lock_limits_follow_the_saved_rules_and_skip_loopback() {
    let s = shared();
    let home = ip("14.251.3.7");
    let rules = |ip_fails, account_fails, minutes| GuardRules {
        login_ip_fails: ip_fails,
        login_account_fails: account_fails,
        login_lock_minutes: minutes,
        ..GuardRules::default()
    };
    // Tắt cả hai: sai bao nhiêu cũng không chặn, không ghi gì.
    set(&s, rules(0, 0, 15)).await;
    for _ in 0..50 {
        login_failed(&s, home, "an", true, Gate::Open);
    }
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    assert!(s.guard.lock_ip.lock().unwrap().is_empty());
    assert!(s.guard.lock_user.lock().unwrap().is_empty());
    // Chỉ theo tài khoản, 3 lần: IP không bị chặn (tài khoản khác vẫn vào), tài khoản đó thì bị.
    set(&s, rules(0, 3, 15)).await;
    for _ in 0..3 {
        login_failed(&s, home, "an", true, Gate::Open);
    }
    assert_eq!(login_gate(&s, home, "an", None), locked(15));
    assert_eq!(login_gate(&s, home, "binh", None), Ok(Gate::Open));
    // Nâng lên 4 lần thì hết chặn ngay; kéo khoảng lên 60 phút thì chờ theo khoảng mới.
    set(&s, rules(0, 4, 15)).await;
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    set(&s, rules(0, 3, 60)).await;
    assert_eq!(login_gate(&s, home, "an", None), locked(60));
    // Chỉ theo IP, 2 lần.
    let other = ip("113.160.9.9");
    set(&s, rules(2, 0, 15)).await;
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    for _ in 0..2 {
        login_failed(&s, other, "an", true, Gate::Open);
    }
    assert_eq!(login_gate(&s, other, "binh", None), locked(15));
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    // IPv6: cả /64 là một IP.
    for tail in ["1", "2"] {
        login_failed(
            &s,
            ip(&format!("2001:db8:1:2::{tail}")),
            "x",
            false,
            Gate::Open,
        );
    }
    assert_eq!(
        login_gate(&s, ip("2001:db8:1:2::ffff"), "an", None),
        locked(15)
    );
    assert_eq!(
        login_gate(&s, ip("2001:db8:1:3::1"), "an", None),
        Ok(Gate::Open)
    );

    // Loopback không đếm, không bị chặn.
    let s = shared();
    let me = ip("127.0.0.1");
    for _ in 0..30 {
        login_failed(&s, me, "an", true, Gate::Open);
    }
    assert_eq!(login_gate(&s, me, "an", None), Ok(Gate::Open));
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    // `GAME_LIMIT_LOOPBACK=1`: tính như mọi IP.
    let s = shared().with_limits(crate::limits::Limits {
        limit_loopback: true,
        ..crate::limits::Limits::none()
    });
    for _ in 0..10 {
        login_failed(&s, me, "an", true, Gate::Open);
    }
    assert_eq!(login_gate(&s, me, "an", None), locked(15));
}

/// Chặn dò mật khẩu đứng trước mã xác nhận: đang chặn thì mã gửi kèm chưa bị dùng.
#[tokio::test]
async fn the_login_lock_comes_before_the_captcha_and_keeps_the_code() {
    let s = shared();
    let home = ip("14.251.3.7");
    set(
        &s,
        GuardRules {
            login_account_fails: 2,
            ..login_always()
        },
    )
    .await;
    let image = login_image_for(&s, Channel::Game, home, Some("an"))
        .unwrap()
        .unwrap();
    for _ in 0..2 {
        login_failed(&s, home, "an", true, Gate::Open);
    }
    assert_eq!(login_gate(&s, home, "an", None), locked(15));
    // Người gọi dừng ở `login_gate`, không gọi `login_check`: mã còn nguyên, hết chặn thì dùng được.
    let answer = CaptchaAnswer {
        id: image.id,
        text: answer_of(&s, image.id),
    };
    let attempt = LoginAttempt {
        captcha: Some(answer),
        ..login(Channel::Game, "an")
    };
    set(
        &s,
        GuardRules {
            login_account_fails: 0,
            ..login_always()
        },
    )
    .await;
    assert_eq!(login_gate(&s, home, "an", None), Ok(Gate::Open));
    assert_eq!(login_check(&s, home, &attempt), Ok(()));
}

static HOLD_CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

fn hold_clock() -> u64 {
    HOLD_CLOCK.load(Ordering::Relaxed)
}

/// Các gói Login gửi cùng lúc cho một tài khoản (`login_hold`): lần đang kiểm tính như một lần sai, nên số lần được kiểm
/// trong một khoảng không vượt giới hạn của tài khoản dù chưa lần sai nào kịp ghi. Trả chỗ (có kết quả) thì có chỗ lại.
#[tokio::test]
async fn logins_sent_at_once_cannot_all_slip_under_the_account_limit() {
    let s = shared().with_clock(hold_clock);
    let max = s.guard.rules().login_account_fails;
    assert_eq!(max, 10);
    // Mỗi gói từ một IP khác: giới hạn theo IP không chạm, chỉ còn giới hạn của tài khoản.
    let from = |n: u32| ip(&format!("203.0.113.{}", n + 1));
    let hold = |n: u32| {
        login_gate(&s, from(n), "an", None).and_then(|g| login_hold(&s, from(n), " An ", g))
    };
    let mut held: Vec<Hold> = (0..max).map(|n| hold(n).expect("còn chỗ")).collect();
    assert_eq!(
        hold(max).err(),
        Some(GuardError::LoginLocked { minutes: 1 }),
        "lần thứ mười một cùng lúc không được kiểm"
    );
    // Tài khoản khác không bị ảnh hưởng.
    assert!(login_hold(&s, from(max), "binh", Gate::Open).is_ok());
    // Ba lần có kết quả sai (ghi lần sai rồi mới trả chỗ), hai lần đúng (chỉ trả chỗ): 3 lần sai + 5 đang kiểm, còn 2 chỗ.
    for n in 0..3 {
        login_failed(&s, from(n), "an", true, Gate::Open);
        drop(held.pop());
    }
    drop(held.pop());
    drop(held.pop());
    held.push(hold(20).expect("còn chỗ"));
    held.push(hold(21).expect("còn chỗ"));
    assert!(hold(22).is_err());
    // Mọi lần xong: bảng giữ chỗ trống, chỉ còn 3 lần sai đã ghi.
    held.clear();
    assert!(s.guard.checking.lock().unwrap().is_empty());
    for n in 0..max - 3 {
        login_failed(&s, from(n), "an", true, Gate::Open);
    }
    assert!(
        login_gate(&s, from(30), "an", None).is_err(),
        "đủ 10 lần sai"
    );
    // Giới hạn theo tài khoản tắt, hay IP không tính (loopback): không giữ gì.
    let rules = GuardRules {
        login_account_fails: 0,
        ..GuardRules::default()
    };
    set(&s, rules).await;
    let many: Vec<Hold> = (0..50)
        .map(|n| login_hold(&s, from(n), "an", Gate::Open).expect("không giới hạn"))
        .collect();
    assert!(s.guard.checking.lock().unwrap().is_empty());
    drop(many);
}

/// Đang bị chặn mà qua nhờ vé (`Gate::Ticket`): mỗi lúc chỉ một lần kiểm, nên nhiều gói Login kèm cùng một vé gửi cùng
/// lúc không cho thêm lượt dò nào. Đổi mật khẩu (`password_changed`) thì vé của mật khẩu cũ bị bỏ.
#[tokio::test]
async fn a_ticket_passes_one_check_at_a_time_and_dies_with_the_old_password() {
    let s = shared().with_clock(hold_clock);
    let home = ip("14.251.3.7");
    let ticket = login_ticket(&s, "an", None).unwrap();
    for n in 0..s.guard.rules().login_account_fails {
        login_failed(
            &s,
            ip(&format!("198.51.100.{}", n + 1)),
            "an",
            true,
            Gate::Open,
        );
    }
    assert!(login_gate(&s, home, "an", None).is_err());
    assert_eq!(login_gate(&s, home, "an", Some(&ticket)), Ok(Gate::Ticket));
    let first = login_hold(&s, home, "an", Gate::Ticket).expect("lần đầu được kiểm");
    assert_eq!(
        login_hold(&s, home, "an", Gate::Ticket).err(),
        Some(GuardError::LoginLocked { minutes: 1 })
    );
    drop(first);
    assert!(login_hold(&s, home, "an", Gate::Ticket).is_ok());
    // Mật khẩu vừa đổi: vé cũ không còn mở được đường nào.
    password_changed(&s, " An ");
    assert!(login_gate(&s, home, "an", Some(&ticket)).is_err());
    // Vé mới của lần mật khẩu đúng sau đó thì dùng được như thường.
    let fresh = login_ticket(&s, "an", None).unwrap();
    assert_ne!(fresh, ticket);
    assert_eq!(login_gate(&s, home, "an", Some(&fresh)), Ok(Gate::Ticket));
}
