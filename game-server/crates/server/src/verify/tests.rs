use std::sync::Arc;

use game_core::common::time::{HOUR_MS, MINUTE_MS};
use game_core::common::Date;
use game_core::rules::RegisterForm;
use game_storage::{BoxFuture, MemoryStore};

use super::*;
use crate::email::{KeyChange, MailSender};

/// Ghi thư thay vì gửi.
#[derive(Default)]
struct Fake(Mutex<Vec<OutMail>>);

impl MailSender for Fake {
    fn send<'a>(
        &'a self,
        _key: &'a str,
        _from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        self.0.lock().unwrap().push(mail.clone());
        Box::pin(async { Ok(()) })
    }
}

impl Fake {
    /// Nơi nhận và mã của thư mới nhất.
    fn last(&self) -> (String, String) {
        let sent = self.0.lock().unwrap();
        let m = sent.last().expect("có thư");
        let at = m.text.find("là:").expect("có mã") + "là:".len();
        (
            m.to.clone(),
            m.text[at..].trim_start().chars().take(6).collect(),
        )
    }
}

async fn register(shared: &Shared, user: &str, email: &str) {
    let today = Date {
        year: 2026,
        month: 12,
        day: 14,
    };
    crate::accounts::register(
        shared.store.as_ref(),
        &shared.hashing,
        form(user, email),
        today,
    )
    .await
    .unwrap();
}

async fn email_on(shared: &Shared, on: bool) {
    let key = KeyChange::Set("re_test_123456789".into());
    crate::email::set_settings(shared, on, "no-reply@anhhungloanthe.com", key, "admin")
        .await
        .unwrap();
}

fn on() -> VerifyRules {
    VerifyRules {
        enabled: true,
        ..VerifyRules::default()
    }
}

async fn setup() -> (Shared, Arc<Fake>) {
    let shared = Shared::new(Arc::new(MemoryStore::default()));
    let fake = Arc::new(Fake::default());
    shared.email.set_sender(fake.clone());
    register(&shared, "nguyen_an", "nguyenvanan@gmail.com").await;
    register(&shared, "tran_binh", "tranvanbinh@gmail.com").await;
    email_on(&shared, true).await;
    set_settings(&shared, on(), "admin").await.unwrap();
    (shared, fake)
}

async fn account(shared: &Shared, user: &str) -> Account {
    shared.store.find_account(user).await.unwrap().unwrap()
}

fn text<T: std::fmt::Debug>(r: Result<T, Refused>) -> String {
    r.unwrap_err().text()
}

#[tokio::test]
async fn it_needs_the_mail_settings_and_stops_when_they_are_turned_off() {
    let shared = Shared::new(Arc::new(MemoryStore::default()));
    register(&shared, "nguyen_an", "nguyenvanan@gmail.com").await;
    let a = account(&shared, "nguyen_an").await;
    assert_eq!(needed(&shared, &a), None, "mặc định tắt");
    assert!(matches!(
        set_settings(&shared, on(), "admin").await,
        Err(SettingsError::Invalid(VerifyError::EmailOff))
    ));
    email_on(&shared, true).await;
    set_settings(&shared, on(), "admin").await.unwrap();
    assert_eq!(needed(&shared, &a), Some(true));
    let remind = VerifyRules {
        required: false,
        ..on()
    };
    set_settings(&shared, remind, "admin").await.unwrap();
    assert_eq!(needed(&shared, &a), Some(false));
    // Tắt Gửi email: không ai bị chặn vì không nhận được mã.
    email_on(&shared, false).await;
    assert_eq!(needed(&shared, &a), None);
    // Luật còn nguyên sau khi khởi động lại.
    let again = Shared::new(shared.store.clone());
    load_settings(&again).await.unwrap();
    assert!(again.verify.rules().enabled && !again.verify.rules().required);
}

#[tokio::test]
async fn a_code_verifies_the_account_once() {
    let (shared, fake) = setup().await;
    send_code(&shared, "nguyen_an", None, 0).await.unwrap();
    let (to, code) = fake.last();
    assert_eq!(to, "nguyenvanan@gmail.com");
    assert!(shared.verify.has_code("nguyen_an", 1));
    assert_eq!(
        text(send_code(&shared, "nguyen_an", None, 1).await),
        "Vừa gửi mã, hãy chờ 60 giây rồi gửi lại"
    );
    assert_eq!(
        text(confirm(&shared, "nguyen_an", "abc", 2).await),
        "Mã không đúng"
    );
    // Mã của người này không dùng cho người khác.
    assert!(confirm(&shared, "tran_binh", &code, 2).await.is_err());
    confirm(&shared, "nguyen_an", &code, 3).await.unwrap();
    let a = account(&shared, "nguyen_an").await;
    assert_eq!(a.email_verified_at, Some(3));
    assert_eq!(needed(&shared, &a), None);
    assert!(confirm(&shared, "nguyen_an", &code, 4).await.is_err());
}

#[tokio::test]
async fn only_admins_change_the_gmail_and_old_codes_die() {
    let (shared, fake) = setup().await;
    send_code(&shared, "nguyen_an", None, 0).await.unwrap();
    let (_, code) = fake.last();
    assert!(matches!(
        change_email(&shared, "nguyen_an", "gmailmoi01+1@gmail.com").await,
        Err(ChangeError::Email(AccountError::EmailInvalid))
    ));
    let a = change_email(&shared, "nguyen_an", " GmailMoi01@gmail.com")
        .await
        .unwrap()
        .unwrap();
    assert_eq!(a.email, "gmailmoi01@gmail.com");
    assert!(
        confirm(&shared, "nguyen_an", &code, 1).await.is_err(),
        "mã gửi tới hòm cũ"
    );
    send_code(&shared, "nguyen_an", None, 2).await.unwrap();
    let (to, code) = fake.last();
    assert_eq!(to, "gmailmoi01@gmail.com");
    confirm(&shared, "nguyen_an", &code, 3).await.unwrap();
    // Đổi sang Gmail khác thì phải xác minh lại; hòm nick khác đang dùng thì không nhận.
    assert!(matches!(
        change_email(&shared, "tran_binh", "gmail.moi01@gmail.com").await,
        Err(ChangeError::Email(AccountError::EmailUsed))
    ));
    let a = change_email(&shared, "nguyen_an", "gmailkhac@gmail.com")
        .await
        .unwrap()
        .unwrap();
    assert_eq!(a.email_verified_at, None);
    assert!(change_email(&shared, "khong_co", "gmailkhac2@gmail.com")
        .await
        .unwrap()
        .is_none());
}

fn form(user: &str, email: &str) -> RegisterForm {
    RegisterForm {
        username: user.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: email.into(),
    }
}

#[tokio::test]
async fn one_gmail_makes_one_account_even_while_verification_is_off() {
    let shared = Shared::new(Arc::new(MemoryStore::default()));
    let ip: IpAddr = "127.0.0.1".parse().unwrap();
    let s = &shared;
    let join = |user: &'static str, email: &'static str| async move {
        let attempt =
            crate::register_guard::Attempt::plain(game_core::register_guard::Channel::Game);
        crate::accounts::register_from(s, ip, form(user, email), &attempt).await
    };
    join("nguyen_an", "nguyenvanan@gmail.com").await.unwrap();
    for same in ["nguyenvanan@gmail.com", "Nguyen.Van.An@gmail.com"] {
        let r = join("nguyen_an2", same).await;
        // Câu báo nằm ở ô email của form.
        assert!(
            matches!(
                r,
                Err(crate::accounts::RegisterError::Form(
                    rules::Field::Email,
                    AccountError::EmailUsed
                ))
            ),
            "{r:?}"
        );
    }
    // Hai người cùng lúc: đúng một người được.
    let (a, b) = tokio::join!(
        join("cung_luc1", "cungluc@gmail.com"),
        join("cung_luc2", "cung.luc@gmail.com")
    );
    assert_ne!(a.is_ok(), b.is_ok());
    // 0 là không giới hạn.
    let free = VerifyRules {
        accounts_per_gmail: 0,
        ..VerifyRules::default()
    };
    set_settings(&shared, free, "admin").await.unwrap();
    join("nguyen_an2", "nguyenvanan@gmail.com").await.unwrap();
}

#[tokio::test]
async fn a_refused_send_does_not_use_up_the_quota_of_the_network() {
    let (shared, _) = setup().await;
    let strict = VerifyRules {
        accounts_per_gmail: 0,
        sends_per_hour: 1,
        sends_per_ip_hour: 2,
        ..on()
    };
    set_settings(&shared, strict, "admin").await.unwrap();
    let ip = Some("203.0.113.8".parse().unwrap());
    register(&shared, "chung_hom", "nguyenvanan@gmail.com").await;
    send_code(&shared, "nguyen_an", ip, 0).await.unwrap();
    for _ in 0..5 {
        assert_eq!(
            text(send_code(&shared, "chung_hom", ip, 1).await),
            "Đã gửi quá nhiều mã, hãy thử lại sau 60 phút"
        );
    }
    send_code(&shared, "tran_binh", ip, 2).await.unwrap();
}

#[tokio::test]
async fn limits_follow_the_settings_page() {
    let (shared, fake) = setup().await;
    let strict = VerifyRules {
        resend_secs: 30,
        sends_per_hour: 2,
        sends_per_ip_hour: 3,
        wrong_max: 3,
        code_minutes: 5,
        ..on()
    };
    set_settings(&shared, strict, "admin").await.unwrap();
    let ip: Option<IpAddr> = Some("203.0.113.7".parse().unwrap());
    send_code(&shared, "nguyen_an", ip, 0).await.unwrap();
    send_code(&shared, "nguyen_an", ip, 30_000).await.unwrap();
    assert_eq!(shared.verify.wait("nguyen_an", MINUTE_MS), 59 * 60);
    assert!(send_code(&shared, "nguyen_an", ip, MINUTE_MS)
        .await
        .is_err());
    // Sai 3 lần thì mã bỏ, mã đúng cũng không còn dùng được.
    let code = fake.last().1;
    for _ in 0..3 {
        assert!(confirm(&shared, "nguyen_an", "x", MINUTE_MS).await.is_err());
    }
    assert_eq!(
        text(confirm(&shared, "nguyen_an", &code, MINUTE_MS).await),
        "Mã không đúng"
    );
    // Cả IP: 3 thư mỗi giờ, tính mọi tài khoản.
    send_code(&shared, "tran_binh", ip, MINUTE_MS)
        .await
        .unwrap();
    assert!(send_code(&shared, "tran_binh", ip, 2 * MINUTE_MS)
        .await
        .is_err());
    // Mã hết hạn sau 5 phút.
    let code = fake.last().1;
    assert_eq!(
        text(confirm(&shared, "tran_binh", &code, 6 * MINUTE_MS).await),
        "Mã đã hết hạn, hãy gửi mã mới"
    );
    send_code(&shared, "tran_binh", ip, HOUR_MS + MINUTE_MS)
        .await
        .unwrap();
}

#[tokio::test]
async fn admins_mark_accounts_and_a_password_reset_proves_the_gmail() {
    let (shared, _) = setup().await;
    let a = set_by_admin(&shared, "nguyen_an", true, 9)
        .await
        .unwrap()
        .unwrap();
    assert_eq!(a.email_verified_at, Some(9));
    let n = shared.store.verify_counts(1).await.unwrap();
    assert_eq!((n.verified, n.total), (1, 2));
    let a = set_by_admin(&shared, "nguyen_an", false, 10)
        .await
        .unwrap()
        .unwrap();
    assert_eq!(a.email_verified_at, None);
    assert!(set_by_admin(&shared, "khong_co", true, 10)
        .await
        .unwrap()
        .is_none());
    proved_by_reset(&shared, "tran_binh", 11).await;
    assert_eq!(
        account(&shared, "tran_binh").await.email_verified_at,
        Some(11)
    );
}

#[tokio::test]
async fn one_mailbox_gets_a_limited_number_of_mails_whatever_the_accounts() {
    let (shared, _) = setup().await;
    let free = VerifyRules {
        accounts_per_gmail: 0,
        sends_per_hour: 2,
        ..on()
    };
    set_settings(&shared, free, "admin").await.unwrap();
    for (i, user) in ["phu_nick1", "phu_nick2", "phu_nick3"].iter().enumerate() {
        register(&shared, user, "nan.nhan@gmail.com").await;
        let sent = send_code(&shared, user, None, i as u64).await;
        assert_eq!(sent.is_ok(), i < 2, "{user}: {sent:?}");
    }
}
