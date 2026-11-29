//! Nơi lưu tài khoản và nhân vật. `MemoryStore` cho test và chạy thử; `PgStore` (pg.rs) cho PostgreSQL.

use std::collections::HashMap;
use std::future::Future;
use std::pin::Pin;
use std::sync::Mutex;

pub type BoxFuture<'a, T> = Pin<Box<dyn Future<Output = T> + Send + 'a>>;

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Account {
    pub username: String,
    pub full_name: String,
    pub birth_date: String,
    pub phone: String,
    pub salt: [u8; 16],
    pub hash: [u8; 32],
    pub iterations: u32,
}

/// Lựa chọn ở màn tạo nhân vật: chỉ số trên sáu hàng (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ).
pub type Appearance = [u8; 6];

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Character {
    pub username: String,
    pub server_id: String,
    pub name: String,
    /// Mã hệ: 1 Hỏa, 2 Lôi, 4 Thủy.
    pub element: u8,
    pub level: u16,
    pub appearance: Appearance,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum StoreError {
    /// Tên tài khoản đã có.
    UsernameTaken,
    /// Tài khoản đã có nhân vật ở máy chủ này.
    ServerTaken,
    /// Tên nhân vật đã có người dùng ở máy chủ này.
    NameTaken,
    /// Lỗi của database; nội dung chỉ ghi log, không gửi cho người chơi.
    Backend(String),
}

pub trait Store: Send + Sync {
    fn find_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Account>, StoreError>>;
    /// Thêm tài khoản trong một bước (kiểm trùng tên cùng lúc).
    fn insert_account(&self, account: Account) -> BoxFuture<'_, Result<(), StoreError>>;
    fn characters<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Vec<Character>, StoreError>>;
    /// Thêm nhân vật trong một bước: mỗi tài khoản một nhân vật mỗi máy chủ, tên không trùng trong một máy chủ.
    fn insert_character(&self, character: Character) -> BoxFuture<'_, Result<(), StoreError>>;
}

/// So tên nhân vật không phân biệt hoa thường.
pub fn name_key(name: &str) -> String {
    name.to_lowercase()
}

#[derive(Default)]
pub struct MemoryStore {
    inner: Mutex<Memory>,
}

#[derive(Default)]
struct Memory {
    accounts: HashMap<String, Account>,
    characters: Vec<Character>,
}

impl Store for MemoryStore {
    fn find_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Account>, StoreError>> {
        let found = self.inner.lock().unwrap().accounts.get(username).cloned();
        Box::pin(async move { Ok(found) })
    }

    fn insert_account(&self, account: Account) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let r = if m.accounts.contains_key(&account.username) {
            Err(StoreError::UsernameTaken)
        } else {
            m.accounts.insert(account.username.clone(), account);
            Ok(())
        };
        Box::pin(async move { r })
    }

    fn characters<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Vec<Character>, StoreError>> {
        let list = self
            .inner
            .lock()
            .unwrap()
            .characters
            .iter()
            .filter(|c| c.username == username)
            .cloned()
            .collect();
        Box::pin(async move { Ok(list) })
    }

    fn insert_character(&self, character: Character) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let key = name_key(&character.name);
        let r = if m
            .characters
            .iter()
            .any(|c| c.username == character.username && c.server_id == character.server_id)
        {
            Err(StoreError::ServerTaken)
        } else if m
            .characters
            .iter()
            .any(|c| c.server_id == character.server_id && name_key(&c.name) == key)
        {
            Err(StoreError::NameTaken)
        } else {
            m.characters.push(character);
            Ok(())
        };
        Box::pin(async move { r })
    }
}
