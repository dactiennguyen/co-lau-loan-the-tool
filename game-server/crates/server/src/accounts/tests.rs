use super::*;

/// Câu cũ, so qua `login`/`register` (đã dịch).
const WRONG_LOGIN: &str = "Sai tên tài khoản hoặc mật khẩu";
const USERNAME_TAKEN: &str = "Tên tài khoản đã có người dùng";
use game_storage::MemoryStore;

const TODAY: Date = Date {
    year: 2026,
    month: 11,
    day: 29,
};

fn form(u: &str) -> RegisterForm {
    RegisterForm {
        username: u.into(),
        password: "secret1".into(),
        confirm: "secret1".into(),
        full_name: "  Nguyễn   Văn An ".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
    }
}

#[tokio::test]
async fn register_then_login_with_the_right_password_only() {
    let (store, h) = (MemoryStore::default(), Semaphore::new(2));
    let a = register(&store, &h, form("Tester_01"), TODAY)
        .await
        .unwrap();
    assert_eq!(a.username, "tester_01");
    assert_eq!(a.full_name, "Nguyễn Văn An");
    assert!(login(&store, &h, "TESTER_01", "secret1", 0).await.is_ok());
    assert_eq!(
        login(&store, &h, "tester_01", "wrong!!", 0)
            .await
            .unwrap_err(),
        WRONG_LOGIN
    );
    assert_eq!(
        login(&store, &h, "", "", 0).await.unwrap_err(),
        "Chưa nhập tài khoản và mật khẩu!"
    );
}

#[tokio::test]
async fn the_same_username_cannot_register_twice() {
    let (store, h) = (MemoryStore::default(), Semaphore::new(2));
    assert!(register(&store, &h, form("abcdef"), TODAY).await.is_ok());
    assert_eq!(
        register(&store, &h, form("ABCDEF"), TODAY)
            .await
            .unwrap_err(),
        USERNAME_TAKEN
    );
}

#[tokio::test]
async fn a_locked_account_is_refused_with_the_lock_message_until_it_ends() {
    use game_storage::AdminStore;
    let (store, h) = (MemoryStore::default(), Semaphore::new(2));
    register(&store, &h, form("locked01"), TODAY).await.unwrap();
    // 10:30 01/12/2026 giờ Việt Nam = 03:30 UTC.
    let until = 1_796_095_800_000;
    assert!(store
        .lock("locked01", until, "Dùng phần mềm thứ ba")
        .await
        .unwrap());
    assert_eq!(
        login(&store, &h, "locked01", "secret1", until - 1)
            .await
            .unwrap_err(),
        "Tài khoản đã bị khoá tới 10:30 01/12/2026. Lý do: Dùng phần mềm thứ ba"
    );
    // Sai mật khẩu thì không lộ là đang khoá.
    assert_eq!(
        login(&store, &h, "locked01", "wrong!!", 0)
            .await
            .unwrap_err(),
        WRONG_LOGIN
    );
    assert!(login(&store, &h, "locked01", "secret1", until)
        .await
        .is_ok());

    store.lock("locked01", u64::MAX, "").await.unwrap();
    assert_eq!(
        login(&store, &h, "locked01", "secret1", until)
            .await
            .unwrap_err(),
        "Tài khoản đã bị khoá vĩnh viễn."
    );
    store.unlock("locked01").await.unwrap();
    assert!(login(&store, &h, "locked01", "secret1", until)
        .await
        .is_ok());
}
