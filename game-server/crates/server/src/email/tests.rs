use std::sync::{Arc, Mutex};

use game_core::common::Date;
use game_core::recover::{
    MailProvider, RecoverError, CODE_TTL_MS, PROVIDER_PAUSE_MS, RESEND_MS, WRONG_MAX,
};
use game_core::rules::RegisterForm;
use game_storage::{MemoryStore, Store};

use super::*;

const TODAY: Date = Date {
    year: 2026,
    month: 12,
    day: 12,
};

/// Ghi thư thay vì gửi; `fail` thì trả lỗi như Resend từ chối.
#[derive(Default)]
struct Fake {
    sent: Mutex<Vec<(String, String, OutMail)>>,
    fail: std::sync::atomic::AtomicBool,
}

impl MailSender for Fake {
    fn send<'a>(
        &'a self,
        api_key: &'a str,
        from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        Box::pin(async move {
            if self.fail.load(std::sync::atomic::Ordering::Relaxed) {
                return Err("422".into());
            }
            self.sent
                .lock()
                .unwrap()
                .push((api_key.into(), from.into(), mail.clone()));
            Ok(())
        })
    }
}

impl Fake {
    fn last_code(&self) -> String {
        let sent = self.sent.lock().unwrap();
        let text = &sent.last().expect("có thư").2.text;
        let at = text.find("là:").expect("có mã") + "là:".len();
        text[at..].trim_start()[..6].to_string()
    }

    fn count(&self) -> usize {
        self.sent.lock().unwrap().len()
    }
}

const KEY: &str = "re_test_123456789";
const FROM: &str = "Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>";

async fn setup(email: &str) -> (Shared, Arc<Fake>) {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let shared = Shared::new(store);
    let fake = Arc::new(Fake::default());
    shared.email.set_sender(fake.clone());
    let form = RegisterForm {
        username: "tester_01".into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "Nguyễn Văn An".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
    };
    crate::accounts::register(shared.store.as_ref(), &shared.hashing, form, TODAY)
        .await
        .unwrap();
    if email != "nguyenvanan@gmail.com" {
        // Tài khoản cũ giữ số điện thoại ở cột email.
        let mut a = shared
            .store
            .find_account("tester_01")
            .await
            .unwrap()
            .unwrap();
        a.email = email.into();
        let store = MemoryStore::default();
        store.insert_account(a).await.unwrap();
        let shared2 = Shared::new(Arc::new(store));
        shared2.email.set_sender(fake.clone());
        return (shared2, fake);
    }
    (shared, fake)
}

async fn turn_on(shared: &Shared) {
    set_settings(shared, true, FROM, KeyChange::Set(KEY.into()), "admin")
        .await
        .unwrap();
}

fn recover_err<T: std::fmt::Debug>(r: Result<T, ForgotError>) -> RecoverError {
    match r {
        Err(ForgotError::Recover(e)) => e,
        other => panic!("{other:?}"),
    }
}

#[tokio::test]
async fn forgot_is_off_until_the_admin_turns_it_on_with_a_key_and_sender() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    assert!(!shared.email.enabled());
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 0).await),
        RecoverError::Off
    );
    // Bật khi chưa có key: từ chối.
    match set_settings(&shared, true, FROM, KeyChange::Keep, "admin").await {
        Err(SettingsError::Invalid(RecoverError::NoApiKey {
            provider: MailProvider::Resend,
        })) => {}
        other => panic!("{other:?}"),
    }
    match set_settings(&shared, true, "no-reply", KeyChange::Set(KEY.into()), "a").await {
        Err(SettingsError::Invalid(RecoverError::FromInvalid)) => {}
        other => panic!("{other:?}"),
    }
    // Lưu key khi đang tắt: được, vẫn tắt.
    let st = set_settings(&shared, false, FROM, KeyChange::Set(KEY.into()), "admin")
        .await
        .unwrap();
    let resend = st.provider(MailProvider::Resend).unwrap();
    assert!(!st.enabled && resend.enabled && resend.has_key);
    assert_eq!(resend.key_hint.as_deref(), Some("6789"));
    let brevo = st.provider(MailProvider::Brevo).unwrap();
    assert!(!brevo.enabled && !brevo.has_key && brevo.key_hint.is_none());
    assert!(!shared.email.enabled());
    // Bật, giữ key cũ.
    let st = set_settings(&shared, true, FROM, KeyChange::Keep, "admin")
        .await
        .unwrap();
    assert!(st.enabled && shared.email.enabled());
    assert_eq!(st.updated_by.as_deref(), Some("admin"));
    // Đã lưu xuống database: nạp lại thấy y vậy.
    shared.email.set_row(None);
    load_settings(&shared).await.unwrap();
    assert!(shared.email.enabled());
    assert_eq!(fake.count(), 0);
}

#[tokio::test]
async fn a_code_is_mailed_to_the_gmail_and_resets_the_password_once() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    let sent = request_code(&shared, " Tester_01 ", 1_000).await.unwrap();
    assert_eq!(
        sent,
        CodeSent {
            username: "tester_01".into(),
            email: "ng•••@gmail.com".into(),
            resend_after: 60,
        }
    );
    {
        let mails = fake.sent.lock().unwrap();
        let (key, from, mail) = &mails[0];
        assert_eq!((key.as_str(), from.as_str()), (KEY, FROM));
        assert_eq!(mail.to, "nguyenvanan@gmail.com");
        assert_eq!(mail.subject, "Mã đặt lại mật khẩu Thập Nhị Sứ Quân");
        assert!(mail.text.starts_with("Chào tester_01,"));
        assert!(mail.text.contains("trong 15 phút"));
        assert!(mail.text.contains("Mã đặt lại mật khẩu của bạn là:\n\n"));
        assert!(mail.html.contains("<h1 "));
        assert!(mail.html.contains("letter-spacing:10px"));
    }
    let code = fake.last_code();

    // Sai mật khẩu xác nhận: chưa tốn mã.
    match reset(&shared, "tester_01", &code, "newpass1", "newpass2", 2_000).await {
        Err(ResetError::Field(ResetField::Confirm, _)) => {}
        other => panic!("{other:?}"),
    }
    match reset(
        &shared,
        "tester_01",
        "000000x",
        "newpass1",
        "newpass1",
        2_000,
    )
    .await
    {
        Err(ResetError::Code(RecoverError::CodeWrong)) => {}
        other => panic!("{other:?}"),
    }
    let spaced = format!("{} {}", &code[..3], &code[3..]);
    assert_eq!(
        reset(&shared, "TESTER_01", &spaced, "newpass1", "newpass1", 3_000)
            .await
            .unwrap(),
        "tester_01"
    );
    let store = shared.store.as_ref();
    assert!(
        crate::accounts::login_checked(store, &shared.hashing, "tester_01", "newpass1", 0)
            .await
            .is_ok()
    );
    assert!(
        crate::accounts::login_checked(store, &shared.hashing, "tester_01", "secret1", 0)
            .await
            .is_err()
    );
    // Mã đã dùng.
    match reset(&shared, "tester_01", &code, "other12", "other12", 4_000).await {
        Err(ResetError::Code(RecoverError::CodeWrong)) => {}
        other => panic!("{other:?}"),
    }
}

#[tokio::test]
async fn codes_wait_between_sends_expire_and_stop_after_wrong_tries() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    request_code(&shared, "tester_01", 0).await.unwrap();
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 30_000).await),
        RecoverError::TooSoon { secs: 30 }
    );
    let code = fake.last_code();
    match reset(
        &shared,
        "tester_01",
        &code,
        "newpass1",
        "newpass1",
        CODE_TTL_MS,
    )
    .await
    {
        Err(ResetError::Code(RecoverError::CodeExpired)) => {}
        other => panic!("{other:?}"),
    }

    request_code(&shared, "tester_01", CODE_TTL_MS + RESEND_MS)
        .await
        .unwrap();
    let code = fake.last_code();
    let wrong = if code == "000000" { "111111" } else { "000000" };
    for i in 1..=WRONG_MAX {
        let want = if i == WRONG_MAX {
            RecoverError::TooManyWrong
        } else {
            RecoverError::CodeWrong
        };
        match reset(
            &shared,
            "tester_01",
            wrong,
            "newpass1",
            "newpass1",
            CODE_TTL_MS + RESEND_MS,
        )
        .await
        {
            Err(ResetError::Code(e)) => assert_eq!(e, want),
            other => panic!("{other:?}"),
        }
    }
    match reset(
        &shared,
        "tester_01",
        &code,
        "newpass1",
        "newpass1",
        CODE_TTL_MS + RESEND_MS,
    )
    .await
    {
        Err(ResetError::Code(RecoverError::CodeWrong)) => {}
        other => panic!("{other:?}"),
    }
}

#[tokio::test]
async fn an_admin_password_reset_drops_the_pending_code() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    request_code(&shared, "tester_01", 0).await.unwrap();
    let code = fake.last_code();
    shared.email.forget_codes("tester_01");
    match reset(&shared, "tester_01", &code, "newpass1", "newpass1", 1_000).await {
        Err(ResetError::Code(RecoverError::CodeWrong)) => {}
        other => panic!("{other:?}"),
    }
    // Lần gửi cũ cũng bỏ: xin mã mới được ngay.
    request_code(&shared, "tester_01", 2_000).await.unwrap();
}

#[tokio::test]
async fn unknown_accounts_old_phone_numbers_and_send_failures_are_reported() {
    let (shared, fake) = setup("0912345678").await;
    turn_on(&shared).await;
    assert_eq!(
        recover_err(request_code(&shared, "", 0).await),
        RecoverError::UsernameEmpty
    );
    assert_eq!(
        recover_err(request_code(&shared, "nobody_here", 0).await),
        RecoverError::NoAccount
    );
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 0).await),
        RecoverError::NoEmail
    );
    assert_eq!(fake.count(), 0);

    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    fake.fail.store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 0).await),
        RecoverError::SendFailed
    );
    // Lần gửi lỗi vẫn tính: không gọi dồn Resend.
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 1_000).await),
        RecoverError::TooSoon { secs: 59 }
    );
}

#[tokio::test]
async fn the_admin_test_mail_uses_the_saved_key_even_when_switched_off() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    assert_eq!(
        send_test(&shared, "admin@gmail.com", None).await,
        Err(RecoverError::NoProvider.into())
    );
    assert_eq!(
        send_test(&shared, "admin@gmail.com", Some(MailProvider::Brevo)).await,
        Err(RecoverError::NoApiKey {
            provider: MailProvider::Brevo
        }
        .into())
    );
    set_settings(&shared, false, FROM, KeyChange::Set(KEY.into()), "admin")
        .await
        .unwrap();
    assert_eq!(
        send_test(&shared, "not-an-address", None).await,
        Err(RecoverError::TestToInvalid.into())
    );
    assert_eq!(
        send_test(&shared, " admin@gmail.com ", None).await,
        Ok(MailProvider::Resend)
    );
    {
        let mails = fake.sent.lock().unwrap();
        assert_eq!(mails[0].2.to, "admin@gmail.com");
        assert_eq!(mails[0].2.subject, "Thư thử của Thập Nhị Sứ Quân");
    }
    // Resend từ chối: quản trị viên thấy lời Resend trả.
    fake.fail.store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(
        send_test(&shared, "admin@gmail.com", None).await,
        Err(TestFailed {
            error: RecoverError::SendFailed,
            detail: Some("Resend: 422".into()),
        })
    );
    assert_eq!(
        send_test(&shared, "admin@gmail.com", Some(MailProvider::Resend)).await,
        Err(TestFailed {
            error: RecoverError::SendFailed,
            detail: Some("422".into()),
        })
    );
}

#[test]
fn letter_escapes_every_text_and_fills_the_frame() {
    let m = OutMail::letter(
        "a@b.c",
        Letter {
            subject: "S <1>".into(),
            preheader: "P {{content}}".into(),
            heading: "H & 'x'".into(),
            blocks: vec![
                Block::Text("<x> & dòng 1\nok".into()),
                Block::Code("12<3".into()),
            ],
        },
    );
    assert!(m.html.starts_with("<!DOCTYPE html>"));
    assert!(m.html.contains("<title>S &lt;1&gt;</title>"));
    // Chữ đã thay không bị thay tiếp.
    assert!(m.html.contains("P {{content}}"));
    assert!(m.html.contains("H &amp; &#39;x&#39;"));
    assert!(m.html.contains("&lt;x&gt; &amp; dòng 1<br>\nok"));
    assert!(m.html.contains(">12&lt;3</td>"));
    assert!(m.html.contains("Thập Nhị Sứ Quân"));
    assert!(!m.html.contains("{{brand}}") && !m.html.contains("{{footer}}"));
    assert_eq!(
        m.text,
        "<x> & dòng 1\nok\n\n12<3\n\nThập Nhị Sứ Quân\nThư tự động, vui lòng không trả lời thư này."
    );
}

#[test]
fn fill_keeps_unknown_names() {
    assert_eq!(fill("a{{x}}b{{y}}c{{", &[("x", "1")]), "a1b{{y}}c{{");
}

/// Mọi thư dựng xong không còn chỗ trống; `MAIL_PREVIEW_DIR=...` thì ghi ra file HTML để mở xem.
#[test]
fn mails_fill_every_slot() {
    let mails = [
        ("code", code_mail("a@b.c", "tester_01", "482915")),
        ("test", test_mail("a@b.c")),
        (
            "verify",
            crate::verify::code_mail("a@b.c", "tester_01", "482915", 15),
        ),
        (
            "change",
            crate::verify::change_mail("a@b.c", "tester_01", "482915", 15),
        ),
        (
            "change-old",
            crate::verify::change_old_mail("a@b.c", "tester_01", "moi@gmail.com", "482915", 15),
        ),
        (
            "changed",
            crate::verify::changed_mail("a@b.c", "tester_01", "moi@gmail.com"),
        ),
        (
            "pin",
            crate::verify::pin_mail("a@b.c", "tester_01", "TuAnh", "482915", 15),
        ),
    ];
    for (name, m) in &mails {
        assert!(!m.html.contains("{{"), "{name}: còn chỗ chưa thay");
        assert!(
            m.html.contains("Mười hai sứ quân, một cõi giang sơn"),
            "{name}: thiếu khẩu hiệu"
        );
        if let Ok(dir) = std::env::var("MAIL_PREVIEW_DIR") {
            std::fs::write(format!("{dir}/{name}.html"), &m.html).unwrap();
        }
    }
    assert!(mails[0]
        .1
        .html
        .contains("Mã của bạn: 482915, dùng được trong 15 phút."));
}

/// Cho các task `ask_code` vừa tạo chạy xong. Runtime của test một luồng, kho bộ nhớ và thư giả trả lời ngay, nên nhường
/// lượt vài lần là đủ; không chờ theo đồng hồ.
async fn settle() {
    for _ in 0..100 {
        tokio::task::yield_now().await;
    }
}

fn ip(s: &str) -> IpAddr {
    s.parse().unwrap()
}

#[tokio::test]
async fn asking_for_a_code_answers_the_same_for_any_username() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    // Đang tắt, chưa nhập tên: báo ngay (không phụ thuộc tài khoản).
    assert_eq!(
        ask_code(&shared, "tester_01", None, 0),
        Err(RecoverError::Off)
    );
    turn_on(&shared).await;
    assert_eq!(
        ask_code(&shared, "  ", None, 0),
        Err(RecoverError::UsernameEmpty)
    );
    let asked = |name: &str| CodeAsked {
        username: name.into(),
        resend_after: 60,
    };
    // Tên không có: cùng câu trả lời với tên có thật, không có thư nào.
    assert_eq!(
        ask_code(&shared, " Nobody_Here ", None, 0),
        Ok(asked("nobody_here"))
    );
    settle().await;
    assert_eq!(fake.count(), 0);
    assert_eq!(
        ask_code(&shared, " Tester_01 ", None, 0),
        Ok(asked("tester_01"))
    );
    settle().await;
    assert_eq!(fake.count(), 1);
    let code = fake.last_code();
    // Xin lại quá sớm: vẫn câu đó, không gửi thư mới, mã cũ còn dùng được.
    assert_eq!(
        ask_code(&shared, "tester_01", None, 30_000),
        Ok(asked("tester_01"))
    );
    settle().await;
    assert_eq!(fake.count(), 1);
    reset(&shared, "tester_01", &code, "newpass1", "newpass1", 40_000)
        .await
        .unwrap();
    // Resend lỗi: vẫn câu đó.
    fake.fail.store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(
        ask_code(&shared, "tester_01", None, HOUR),
        Ok(asked("tester_01"))
    );
    settle().await;
    assert_eq!(fake.count(), 1);

    // Tài khoản không có Gmail: vẫn câu đó, không có thư.
    let (shared, fake) = setup("0912345678").await;
    turn_on(&shared).await;
    assert_eq!(
        ask_code(&shared, "tester_01", None, 0),
        Ok(asked("tester_01"))
    );
    settle().await;
    assert_eq!(fake.count(), 0);
}

const HOUR: u64 = game_core::common::time::HOUR_MS;

#[tokio::test]
async fn one_ip_asks_for_five_codes_an_hour_whatever_the_username() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    let home = Some(ip("203.0.113.9"));
    let max = u64::from(game_core::recover::SENDS_PER_IP_HOUR);
    // Tên bịa cũng tính: IP không dò tên, không đốt thư được quá chừng đó lần.
    for n in 0..max {
        assert!(ask_code(&shared, &format!("khong_co_{n}"), home, n * 1_000).is_ok());
    }
    assert_eq!(
        ask_code(&shared, "tester_01", home, max * 1_000),
        Err(RecoverError::IpLimited { minutes: 60 })
    );
    settle().await;
    assert_eq!(fake.count(), 0);
    // Cùng /64 của IPv6 là một IP; IP khác và loopback (`None`) không bị ảnh hưởng.
    let v6 = |tail: &str| Some(ip(&format!("2001:db8:1:2::{tail}")));
    for n in 0..max {
        assert!(ask_code(&shared, "khong_co", v6(&n.to_string()), 0).is_ok());
    }
    assert!(matches!(
        ask_code(&shared, "khong_co", v6("ffff"), 0),
        Err(RecoverError::IpLimited { .. })
    ));
    assert!(ask_code(&shared, "tester_01", Some(ip("203.0.113.10")), 0).is_ok());
    settle().await;
    assert_eq!(fake.count(), 1);
    assert!(ask_code(&shared, "khong_co", None, 0).is_ok());
    // Lần xin cũ nhất ra khỏi giờ thì xin lại được.
    assert_eq!(
        ask_code(&shared, "khong_co", home, HOUR - 1),
        Err(RecoverError::IpLimited { minutes: 1 })
    );
    assert!(ask_code(&shared, "khong_co", home, HOUR).is_ok());
}

/// Bảng đếm theo IP đầy (kẻ đổi IP liên tục): IP chưa có dòng bị từ chối chứ không được xin mà không đếm; IP đã có dòng
/// vẫn theo số lượt của mình; qua một giờ thì bảng dọn và nhận IP mới.
#[tokio::test]
async fn a_full_ip_table_refuses_new_ips_instead_of_letting_them_ask_uncounted() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    let nth = |n: u32| IpAddr::from(std::net::Ipv4Addr::from(0x0b00_0000 + n));
    let mut filled = 0;
    {
        let mut asks = shared.email.ip_asks.lock().unwrap();
        while asks.room(&nth(filled), 0) {
            asks.add(nth(filled), 0);
            filled += 1;
            assert!(filled < 1_000_000, "bảng phải có giới hạn");
        }
    }
    let fresh = Some(ip("203.0.113.9"));
    for now in [1_000, HOUR - 1] {
        assert_eq!(
            ask_code(&shared, "tester_01", fresh, now),
            Err(RecoverError::IpLimited { minutes: 60 })
        );
    }
    settle().await;
    assert_eq!(fake.count(), 0);
    // IP đã có dòng (mới xin một lần): còn lượt của mình.
    assert!(ask_code(&shared, "tester_01", Some(nth(0)), 1_000).is_ok());
    settle().await;
    assert_eq!(fake.count(), 1);
    // Một giờ sau lần xin của các IP kia: bảng dọn, IP mới xin được.
    assert!(ask_code(&shared, "khong_co", fresh, HOUR).is_ok());
}

#[tokio::test]
async fn wrong_codes_and_sends_are_capped_per_day() {
    use game_core::common::time::{DAY_MS, MINUTE_MS, VN_OFFSET_MS};
    use game_core::recover::{SENDS_PER_DAY, WRONG_PER_DAY};
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    // 00:00 giờ Việt Nam của một ngày.
    let day0 = 20_000 * DAY_MS - VN_OFFSET_MS;
    let at = |i: u64| day0 + i * 13 * MINUTE_MS;
    let try_reset = |code: String, now: u64| {
        let shared = shared.clone();
        async move {
            match reset(&shared, "tester_01", &code, "newpass1", "newpass1", now).await {
                Ok(_) => None,
                Err(ResetError::Code(e)) => Some(e),
                Err(other) => panic!("{other:?}"),
            }
        }
    };
    // Mỗi mã sai 4 lần rồi xin mã mới: trước đây dò được mãi, giờ tới lần sai thứ 20 của ngày thì khoá.
    let mut wrongs = 0;
    let mut sent = 0;
    'day: loop {
        request_code(&shared, "tester_01", at(sent)).await.unwrap();
        sent += 1;
        let code = fake.last_code();
        let wrong = if code == "000000" { "111111" } else { "000000" };
        for _ in 1..WRONG_MAX {
            wrongs += 1;
            let e = try_reset(wrong.into(), at(sent - 1)).await;
            if wrongs == WRONG_PER_DAY {
                assert_eq!(e, Some(RecoverError::DayLimit));
                // Mã đúng cũng không dùng được nữa.
                assert_eq!(
                    try_reset(code.clone(), at(sent - 1)).await,
                    Some(RecoverError::DayLimit)
                );
                break 'day;
            }
            assert_eq!(e, Some(RecoverError::CodeWrong), "lần sai {wrongs}");
        }
    }
    assert_eq!(sent, 5);
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", at(sent + 1)).await),
        RecoverError::DayLimit
    );
    // Hôm sau: xin được mã, đặt lại được.
    let next = day0 + DAY_MS;
    request_code(&shared, "tester_01", next).await.unwrap();
    assert_eq!(try_reset(fake.last_code(), next).await, None);

    // Số mã mỗi ngày: mã thứ 11 bị từ chối, sang ngày thì gửi được.
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    turn_on(&shared).await;
    for i in 0..u64::from(SENDS_PER_DAY) {
        request_code(&shared, "tester_01", at(i)).await.unwrap();
    }
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", at(u64::from(SENDS_PER_DAY))).await),
        RecoverError::DayLimit
    );
    assert_eq!(fake.count(), SENDS_PER_DAY as usize);
    request_code(&shared, "tester_01", next).await.unwrap();
}

const BREVO_KEY: &str = "xkeysib-test-abcdef";

/// Cấu hình cả hai dịch vụ, mỗi dịch vụ một bản giả riêng: `(Resend, Brevo)`.
async fn both_on(shared: &Shared) -> (Arc<Fake>, Arc<Fake>) {
    let (resend, brevo) = (Arc::new(Fake::default()), Arc::new(Fake::default()));
    shared
        .email
        .set_provider_sender(MailProvider::Resend, resend.clone());
    shared
        .email
        .set_provider_sender(MailProvider::Brevo, brevo.clone());
    let change = SettingsChange {
        enabled: true,
        sender: FROM.into(),
        providers: vec![
            (
                MailProvider::Resend,
                ProviderChange::switch(true, KeyChange::Set(KEY.into())),
            ),
            (
                MailProvider::Brevo,
                ProviderChange::switch(true, KeyChange::Set(BREVO_KEY.into())),
            ),
        ],
    };
    save_settings(shared, change, "admin").await.unwrap();
    (resend, brevo)
}

fn only(
    provider: MailProvider,
    enabled: bool,
    key: KeyChange,
) -> Vec<(MailProvider, ProviderChange)> {
    vec![(provider, ProviderChange::switch(enabled, key))]
}

#[tokio::test]
async fn two_providers_share_the_mails_in_turn_each_with_its_own_key() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    let (resend, brevo) = both_on(&shared).await;
    let mail = test_mail("a@gmail.com");
    let mut via = Vec::new();
    for _ in 0..4 {
        via.push(shared.email.deliver(&mail, 0).await.unwrap());
    }
    use MailProvider::{Brevo, Resend};
    assert_eq!(via, vec![Resend, Brevo, Resend, Brevo]);
    assert_eq!((resend.count(), brevo.count()), (2, 2));
    assert!(resend
        .sent
        .lock()
        .unwrap()
        .iter()
        .all(|m| m.0 == KEY && m.1 == FROM));
    assert!(brevo
        .sent
        .lock()
        .unwrap()
        .iter()
        .all(|m| m.0 == BREVO_KEY && m.1 == FROM));
}

#[tokio::test]
async fn a_failing_provider_hands_the_mail_to_the_other_and_waits_at_the_back() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    let (resend, brevo) = both_on(&shared).await;
    resend
        .fail
        .store(true, std::sync::atomic::Ordering::Relaxed);
    // Thư đầu tới lượt Resend: Resend từ chối, Brevo nhận; người chơi vẫn có mã.
    request_code(&shared, "tester_01", 0).await.unwrap();
    assert_eq!((resend.count(), brevo.count()), (0, 1));
    let st = shared.email.status(1_000);
    let r = st.provider(MailProvider::Resend).unwrap();
    assert_eq!(r.paused_secs, (PROVIDER_PAUSE_MS - 1_000) / 1_000);
    assert_eq!(r.last_error.as_deref(), Some("422"));
    let b = st.provider(MailProvider::Brevo).unwrap();
    assert_eq!((b.paused_secs, b.last_error.clone()), (0, None));
    // Trong lúc Resend bị xếp sau, thư nào cũng đi thẳng Brevo.
    let mail = test_mail("a@gmail.com");
    for _ in 0..3 {
        assert_eq!(
            shared.email.deliver(&mail, 60_000).await,
            Ok(MailProvider::Brevo)
        );
    }
    assert_eq!((resend.count(), brevo.count()), (0, 4));
    // Hết thời gian xếp sau, Resend đã chạy lại: thư lại chia lần lượt và lỗi cũ được xoá.
    resend
        .fail
        .store(false, std::sync::atomic::Ordering::Relaxed);
    let later = PROVIDER_PAUSE_MS + 1;
    let mut via = Vec::new();
    for _ in 0..2 {
        via.push(shared.email.deliver(&mail, later).await.unwrap());
    }
    via.sort_by_key(|p| p.index());
    assert_eq!(via, vec![MailProvider::Resend, MailProvider::Brevo]);
    let st = shared.email.status(later);
    assert!(st
        .providers
        .iter()
        .all(|p| p.paused_secs == 0 && p.last_error.is_none()));
}

#[tokio::test]
async fn the_mail_fails_only_when_every_provider_refuses() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    let (resend, brevo) = both_on(&shared).await;
    resend
        .fail
        .store(true, std::sync::atomic::Ordering::Relaxed);
    brevo.fail.store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(
        shared.email.deliver(&test_mail("a@gmail.com"), 0).await,
        Err("Resend: 422 | Brevo: 422".into())
    );
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 0).await),
        RecoverError::SendFailed
    );
    // Cả hai đang bị xếp sau mà Brevo chạy lại: thư vẫn tới được qua Brevo.
    brevo
        .fail
        .store(false, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(
        shared.email.deliver(&test_mail("a@gmail.com"), 1).await,
        Ok(MailProvider::Brevo)
    );
}

#[tokio::test]
async fn each_provider_needs_its_key_and_sending_needs_one_provider_on() {
    let (shared, fake) = setup("nguyenvanan@gmail.com").await;
    let save = |enabled: bool, providers| {
        let change = SettingsChange {
            enabled,
            sender: FROM.into(),
            providers,
        };
        save_settings(&shared, change, "admin")
    };
    // Bật Brevo khi chưa có key của Brevo.
    match save(false, only(MailProvider::Brevo, true, KeyChange::Keep)).await {
        Err(SettingsError::Invalid(RecoverError::NoApiKey {
            provider: MailProvider::Brevo,
        })) => {}
        other => panic!("{other:?}"),
    }
    // Lưu key Brevo nhưng chưa bật dịch vụ nào: công tắc chung chưa bật được.
    save(
        false,
        only(MailProvider::Brevo, false, KeyChange::Set(BREVO_KEY.into())),
    )
    .await
    .unwrap();
    match save(true, vec![]).await {
        Err(SettingsError::Invalid(RecoverError::NoProvider)) => {}
        other => panic!("{other:?}"),
    }
    // Chỉ bật Brevo: gửi thư chạy, mọi thư qua Brevo bằng key của Brevo. Danh sách trống thì giữ nguyên từng dịch vụ.
    save(false, only(MailProvider::Brevo, true, KeyChange::Keep))
        .await
        .unwrap();
    let st = save(true, vec![]).await.unwrap();
    assert!(shared.email.enabled());
    let b = st.provider(MailProvider::Brevo).unwrap();
    assert!(b.enabled && b.key_hint.as_deref() == Some("cdef"));
    assert!(!st.provider(MailProvider::Resend).unwrap().enabled);
    request_code(&shared, "tester_01", 0).await.unwrap();
    assert_eq!(fake.sent.lock().unwrap()[0].0, BREVO_KEY);
    // Gửi thử qua Resend: chưa có key Resend. Tắt Brevo đi thì key vẫn còn, thử riêng Brevo vẫn được.
    assert_eq!(
        send_test(&shared, "admin@gmail.com", Some(MailProvider::Resend)).await,
        Err(RecoverError::NoApiKey {
            provider: MailProvider::Resend
        }
        .into())
    );
    match save(true, only(MailProvider::Brevo, false, KeyChange::Keep)).await {
        Err(SettingsError::Invalid(RecoverError::NoProvider)) => {}
        other => panic!("{other:?}"),
    }
    save(false, only(MailProvider::Brevo, false, KeyChange::Keep))
        .await
        .unwrap();
    assert!(!shared.email.enabled());
    assert_eq!(
        send_test(&shared, "admin@gmail.com", Some(MailProvider::Brevo)).await,
        Ok(MailProvider::Brevo)
    );
    // Đã lưu xuống database: nạp lại thấy y vậy.
    let before = shared.email.status(0);
    shared.email.set_row(None);
    load_settings(&shared).await.unwrap();
    assert_eq!(shared.email.status(0), before);
}

#[tokio::test]
async fn saving_a_provider_again_clears_its_pause() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    let (resend, _brevo) = both_on(&shared).await;
    resend
        .fail
        .store(true, std::sync::atomic::Ordering::Relaxed);
    let now = (shared.clock)();
    shared
        .email
        .deliver(&test_mail("a@gmail.com"), now)
        .await
        .unwrap();
    assert!(
        shared
            .email
            .status(now)
            .provider(MailProvider::Resend)
            .unwrap()
            .paused_secs
            > 0
    );
    // Quản trị viên nhập key mới cho Resend: hết bị xếp sau ngay, không phải chờ.
    let change = SettingsChange {
        enabled: true,
        sender: FROM.into(),
        providers: only(
            MailProvider::Resend,
            true,
            KeyChange::Set("re_new_987654321".into()),
        ),
    };
    let st = save_settings(&shared, change, "admin").await.unwrap();
    let r = st.provider(MailProvider::Resend).unwrap();
    assert_eq!((r.paused_secs, r.last_error.clone()), (0, None));
}

#[test]
fn brevo_takes_the_sender_as_name_and_address() {
    let mail = test_mail("a@gmail.com");
    let body = brevo_body(FROM, &mail);
    assert_eq!(body["sender"]["name"], "Thập Nhị Sứ Quân");
    assert_eq!(body["sender"]["email"], "no-reply@thapnhisuquan.com");
    assert_eq!(body["to"], serde_json::json!([{ "email": "a@gmail.com" }]));
    assert_eq!(body["subject"], mail.subject);
    assert_eq!(body["textContent"], mail.text);
    assert_eq!(body["htmlContent"], mail.html);
    let plain = brevo_body("no-reply@thapnhisuquan.com", &mail);
    assert_eq!(
        plain["sender"],
        serde_json::json!({ "email": "no-reply@thapnhisuquan.com" })
    );
}

const MAILTRAP_KEY: &str = "mt_test_0123456789abcdef";

/// Cả ba dịch vụ bật, mỗi dịch vụ một bản giả riêng, với ưu tiên và giới hạn (ngày, tháng) cho từng bên theo thứ tự
/// Resend, Brevo, Mailtrap: `[Resend, Brevo, Mailtrap]`.
async fn three_on(shared: &Shared, plan: [(u8, u32, u32); 3]) -> [Arc<Fake>; 3] {
    let fakes: [Arc<Fake>; 3] = std::array::from_fn(|_| Arc::new(Fake::default()));
    let keys = [KEY, BREVO_KEY, MAILTRAP_KEY];
    let mut providers = Vec::new();
    for p in MailProvider::ALL {
        shared
            .email
            .set_provider_sender(p, fakes[p.index()].clone());
        let (priority, day, month) = plan[p.index()];
        providers.push((
            p,
            ProviderChange {
                enabled: true,
                key: KeyChange::Set(keys[p.index()].into()),
                priority: Some(priority),
                day_limit: Some(day),
                month_limit: Some(month),
            },
        ));
    }
    let change = SettingsChange {
        enabled: true,
        sender: FROM.into(),
        providers,
    };
    save_settings(shared, change, "admin").await.unwrap();
    fakes
}

#[tokio::test]
async fn mails_go_to_the_highest_priority_and_fall_back_in_order() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    use MailProvider::{Brevo, Mailtrap, Resend};
    // Mailtrap ưu tiên 1, Resend 2, Brevo 3: mọi thư qua Mailtrap.
    let [resend, brevo, mailtrap] = three_on(&shared, [(2, 0, 0), (3, 0, 0), (1, 0, 0)]).await;
    let mail = test_mail("a@gmail.com");
    for _ in 0..3 {
        assert_eq!(shared.email.deliver(&mail, 0).await, Ok(Mailtrap));
    }
    assert!(mailtrap
        .sent
        .lock()
        .unwrap()
        .iter()
        .all(|m| m.0 == MAILTRAP_KEY));
    // Mailtrap lỗi: thư chuyển sang Resend (ưu tiên 2), không sang Brevo.
    mailtrap
        .fail
        .store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(shared.email.deliver(&mail, 0).await, Ok(Resend));
    // Resend cũng lỗi: tới Brevo.
    resend
        .fail
        .store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(shared.email.deliver(&mail, 0).await, Ok(Brevo));
    assert_eq!((resend.count(), brevo.count(), mailtrap.count()), (1, 1, 3));
    let st = shared.email.status(0);
    assert_eq!(st.provider(Mailtrap).unwrap().state, ProviderState::Paused);
    assert_eq!(st.provider(Brevo).unwrap().state, ProviderState::Ready);
    assert_eq!(st.provider(Brevo).unwrap().last_ok_at, Some(0));
    assert_eq!(st.provider(Mailtrap).unwrap().sent_today, 3);
}

#[tokio::test]
async fn a_provider_that_reached_its_limit_is_skipped_until_the_next_utc_day() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    use game_core::common::time::DAY_MS;
    use MailProvider::{Brevo, Mailtrap, Resend};
    // Resend ưu tiên 1, 2 thư mỗi ngày; Brevo ưu tiên 2, 3 thư mỗi tháng; Mailtrap ưu tiên 9, 1 thư mỗi ngày.
    let [resend, brevo, _mailtrap] = three_on(&shared, [(1, 2, 0), (2, 0, 3), (9, 1, 0)]).await;
    let mail = test_mail("a@gmail.com");
    let mut via = Vec::new();
    for _ in 0..6 {
        via.push(shared.email.deliver(&mail, 0).await.unwrap());
    }
    assert_eq!(via, vec![Resend, Resend, Brevo, Brevo, Brevo, Mailtrap]);
    assert!(shared.email.deliver(&mail, 0).await.is_err());
    // Thư thứ 7 không đi được: cả ba đều đủ giới hạn.
    let st = shared.email.status(0);
    assert_eq!(st.provider(Resend).unwrap().state, ProviderState::DayFull);
    assert_eq!(st.provider(Brevo).unwrap().state, ProviderState::MonthFull);
    assert_eq!(st.provider(Mailtrap).unwrap().state, ProviderState::DayFull);
    assert_eq!(
        (
            st.provider(Resend).unwrap().sent_today,
            st.provider(Brevo).unwrap().sent_month
        ),
        (2, 3)
    );
    assert_eq!((resend.count(), brevo.count()), (2, 3));
    // Ngày UTC mới: Resend và Mailtrap có lượt lại, Brevo vẫn đủ tháng.
    let tomorrow = DAY_MS + 1;
    assert_eq!(shared.email.deliver(&mail, tomorrow).await, Ok(Resend));
    let st = shared.email.status(tomorrow);
    assert_eq!(st.provider(Brevo).unwrap().state, ProviderState::MonthFull);
    assert_eq!(st.provider(Resend).unwrap().sent_today, 1);
}

#[tokio::test]
async fn every_provider_full_fails_the_mail() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    three_on(&shared, [(1, 1, 0), (1, 1, 0), (1, 1, 0)]).await;
    let mail = test_mail("a@gmail.com");
    for _ in 0..3 {
        shared.email.deliver(&mail, 0).await.unwrap();
    }
    assert!(shared
        .email
        .deliver(&mail, 0)
        .await
        .unwrap_err()
        .contains("giới hạn"));
    assert_eq!(
        recover_err(request_code(&shared, "tester_01", 0).await),
        RecoverError::SendFailed
    );
    // Thư thử qua đúng một dịch vụ vẫn đi được (quản trị viên tự chọn), và được đếm.
    assert_eq!(
        send_test(&shared, "admin@gmail.com", Some(MailProvider::Brevo)).await,
        Ok(MailProvider::Brevo)
    );
}

#[tokio::test]
async fn sent_counts_are_saved_and_loaded_back_after_a_restart() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    three_on(&shared, [(1, 0, 0), (2, 0, 0), (3, 0, 0)]).await;
    let now = (shared.clock)();
    let mail = test_mail("a@gmail.com");
    for _ in 0..4 {
        shared.email.deliver(&mail, now).await.unwrap();
    }
    let before = shared.email.status(now);
    assert_eq!(before.provider(MailProvider::Resend).unwrap().sent_today, 4);
    // Server khởi động lại: đếm trong bộ nhớ mất, nạp lại từ database.
    *shared.email.counts() = SendCounts::default();
    load_settings(&shared).await.unwrap();
    let after = shared.email.status(now);
    let r = after.provider(MailProvider::Resend).unwrap();
    assert_eq!((r.sent_today, r.sent_month), (4, 4));
    assert_eq!(r.priority, 1);
    assert_eq!(after.provider(MailProvider::Mailtrap).unwrap().priority, 3);
}

#[tokio::test]
async fn priorities_and_limits_are_checked_and_kept_when_not_sent() {
    let (shared, _) = setup("nguyenvanan@gmail.com").await;
    let save = |c: ProviderChange| {
        save_settings(
            &shared,
            SettingsChange {
                enabled: false,
                sender: FROM.into(),
                providers: vec![(MailProvider::Mailtrap, c)],
            },
            "admin",
        )
    };
    let with = |priority, day, month| ProviderChange {
        enabled: false,
        key: KeyChange::Set(MAILTRAP_KEY.into()),
        priority,
        day_limit: day,
        month_limit: month,
    };
    match save(with(Some(0), None, None)).await {
        Err(SettingsError::Invalid(RecoverError::PriorityRange { .. })) => {}
        other => panic!("{other:?}"),
    }
    match save(with(None, Some(recover::SEND_LIMIT_MAX + 1), None)).await {
        Err(SettingsError::Invalid(RecoverError::SendLimitRange { .. })) => {}
        other => panic!("{other:?}"),
    }
    let st = save(with(Some(4), Some(150), Some(4_000))).await.unwrap();
    let m = st.provider(MailProvider::Mailtrap).unwrap();
    assert_eq!((m.priority, m.day_limit, m.month_limit), (4, 150, 4_000));
    assert_eq!(m.state, ProviderState::Off);
    // Chỉ đổi công tắc: ưu tiên và giới hạn giữ nguyên.
    let st = save(ProviderChange::switch(true, KeyChange::Keep))
        .await
        .unwrap();
    let m = st.provider(MailProvider::Mailtrap).unwrap();
    assert_eq!(
        (m.priority, m.day_limit, m.month_limit, m.state),
        (4, 150, 4_000, ProviderState::Ready)
    );
}

#[test]
fn mailtrap_takes_the_sender_as_name_and_address() {
    let mail = test_mail("a@gmail.com");
    let body = mailtrap_body(FROM, &mail);
    assert_eq!(body["from"]["name"], "Thập Nhị Sứ Quân");
    assert_eq!(body["from"]["email"], "no-reply@thapnhisuquan.com");
    assert_eq!(body["to"], serde_json::json!([{ "email": "a@gmail.com" }]));
    assert_eq!(body["subject"], mail.subject);
    assert_eq!(body["text"], mail.text);
    assert_eq!(body["html"], mail.html);
}
