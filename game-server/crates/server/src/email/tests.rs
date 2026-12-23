use std::sync::{Arc, Mutex};

use game_core::common::Date;
use game_core::recover::{RecoverError, CODE_TTL_MS, RESEND_MS, WRONG_MAX};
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
const FROM: &str = "Anh Hùng Loạn Thế <no-reply@anhhungloanthe.com>";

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
        Err(SettingsError::Invalid(RecoverError::NoApiKey)) => {}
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
    assert!(!st.enabled && st.has_key);
    assert_eq!(st.key_hint.as_deref(), Some("6789"));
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
        assert_eq!(mail.subject, "Mã đặt lại mật khẩu Anh Hùng Loạn Thế");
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
        send_test(&shared, "admin@gmail.com").await,
        Err(RecoverError::NoApiKey.into())
    );
    set_settings(&shared, false, FROM, KeyChange::Set(KEY.into()), "admin")
        .await
        .unwrap();
    assert_eq!(
        send_test(&shared, "not-an-address").await,
        Err(RecoverError::TestToInvalid.into())
    );
    send_test(&shared, " admin@gmail.com ").await.unwrap();
    {
        let mails = fake.sent.lock().unwrap();
        assert_eq!(mails[0].2.to, "admin@gmail.com");
        assert_eq!(mails[0].2.subject, "Thư thử của Anh Hùng Loạn Thế");
    }
    // Resend từ chối: quản trị viên thấy lời Resend trả.
    fake.fail.store(true, std::sync::atomic::Ordering::Relaxed);
    assert_eq!(
        send_test(&shared, "admin@gmail.com").await,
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
    assert!(m.html.contains("Anh Hùng Loạn Thế"));
    assert!(!m.html.contains("{{brand}}") && !m.html.contains("{{footer}}"));
    assert_eq!(
        m.text,
        "<x> & dòng 1\nok\n\n12<3\n\nAnh Hùng Loạn Thế\nThư tự động, vui lòng không trả lời thư này."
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
    ];
    for (name, m) in &mails {
        assert!(!m.html.contains("{{"), "{name}: còn chỗ chưa thay");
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
