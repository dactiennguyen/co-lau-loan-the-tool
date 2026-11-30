use super::*;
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
        phone: "0385123456".into(),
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
    assert!(login(&store, &h, "TESTER_01", "secret1").await.is_ok());
    assert_eq!(
        login(&store, &h, "tester_01", "wrong!!").await.unwrap_err(),
        WRONG_LOGIN
    );
    assert_eq!(
        login(&store, &h, "", "").await.unwrap_err(),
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
