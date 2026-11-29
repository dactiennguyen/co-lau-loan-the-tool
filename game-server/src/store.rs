//! Nơi lưu tài khoản, nhân vật và túi đồ. `MemoryStore` cho test và chạy thử; `PgStore` (pg.rs) cho PostgreSQL.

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

/// Bốn chỉ số cộng bằng điểm tiềm năng, theo thứ tự trong gói tin và `Character::alloc`.
pub const STATS: [&str; 4] = ["Sức mạnh", "Thể lực", "Nội công", "Phòng thủ"];

/// Nhân vật đã lưu. Chỉ số tối đa (HP, nội lực, sức đánh…) không lưu mà tính từ cấp, điểm đã cộng và đồ đang mặc
/// (`stats.rs`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Character {
    /// Mã trong database; 0 khi chưa lưu.
    pub id: i64,
    pub username: String,
    pub name: String,
    /// Mã hệ: 1 Hỏa, 2 Lôi, 4 Thủy.
    pub element: u8,
    pub level: u16,
    pub exp: u64,
    pub hp: u32,
    /// Nội lực.
    pub mp: u32,
    pub xu: u64,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    pub appearance: Appearance,
    /// Điểm tiềm năng chưa cộng.
    pub points: u32,
    /// Điểm đã cộng vào Sức mạnh, Thể lực, Nội công, Phòng thủ.
    pub alloc: [u16; 4],
    /// Điểm kỹ năng chưa dùng.
    pub skill_points: u32,
}

/// Một món đang mặc.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Equipped {
    /// Ô trang bị (`world::EquipSlot::index`).
    pub slot: u8,
    pub item_id: u32,
}

/// Một kỹ năng đã học.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SkillLevel {
    pub skill_id: u32,
    pub level: u8,
}

/// Một ô có đồ trong túi.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct BagItem {
    pub slot: u8,
    pub item_id: u32,
    pub qty: u16,
}

/// Tiến độ một nhiệm vụ của nhân vật.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct QuestProgress {
    pub quest_id: u32,
    /// Bước đang làm (0 là bước đầu). Bằng số bước là đã xong hết bước, chờ nhận thưởng.
    pub step: u8,
    /// Tiến độ trong bước đang làm (số con đã diệt…).
    pub progress: u32,
    pub done: bool,
}

/// Những gì một thao tác của người chơi có thể đổi: nhân vật, túi đồ, nhiệm vụ.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Player {
    pub character: Character,
    pub bag: Vec<BagItem>,
    pub quests: Vec<QuestProgress>,
    pub equipment: Vec<Equipped>,
    pub skills: Vec<SkillLevel>,
}

/// Việc đổi `Player`, chạy trong `Store::update_player`.
pub type Update<'a> = Box<dyn FnOnce(&mut Player) + Send + 'a>;

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum StoreError {
    /// Tên tài khoản đã có.
    UsernameTaken,
    /// Tài khoản đã có nhân vật.
    HasCharacter,
    /// Tên nhân vật đã có người dùng.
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
    /// Nhân vật của tài khoản (mỗi tài khoản tối đa một).
    fn character<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Character>, StoreError>>;
    /// Thêm nhân vật cùng túi đồ khởi đầu trong một bước: mỗi tài khoản một nhân vật, tên không trùng.
    /// Trả nhân vật đã có `id`.
    fn insert_character(
        &self,
        character: Character,
        bag: Vec<BagItem>,
    ) -> BoxFuture<'_, Result<Character, StoreError>>;
    /// Các ô có đồ trong túi, theo thứ tự ô.
    fn bag(&self, character_id: i64) -> BoxFuture<'_, Result<Vec<BagItem>, StoreError>>;
    /// Đọc nhân vật, túi đồ và nhiệm vụ, chạy `f`, rồi lưu phần đã đổi, **trong một transaction** và giữ khoá
    /// dòng nhân vật: hai kết nối cùng tài khoản không thể nhận thưởng hai lần hay ghi đè lên nhau.
    fn update_player<'a>(
        &'a self,
        character_id: i64,
        f: Update<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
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
    bags: HashMap<i64, Vec<BagItem>>,
    quests: HashMap<i64, Vec<QuestProgress>>,
    equipment: HashMap<i64, Vec<Equipped>>,
    skills: HashMap<i64, Vec<SkillLevel>>,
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

    fn character<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Character>, StoreError>> {
        let found = self
            .inner
            .lock()
            .unwrap()
            .characters
            .iter()
            .find(|c| c.username == username)
            .cloned();
        Box::pin(async move { Ok(found) })
    }

    fn insert_character(
        &self,
        mut character: Character,
        bag: Vec<BagItem>,
    ) -> BoxFuture<'_, Result<Character, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let key = name_key(&character.name);
        let r = if m
            .characters
            .iter()
            .any(|c| c.username == character.username)
        {
            Err(StoreError::HasCharacter)
        } else if m.characters.iter().any(|c| name_key(&c.name) == key) {
            Err(StoreError::NameTaken)
        } else {
            character.id = m.characters.len() as i64 + 1;
            m.bags.insert(character.id, bag);
            m.characters.push(character.clone());
            Ok(character)
        };
        Box::pin(async move { r })
    }

    fn bag(&self, character_id: i64) -> BoxFuture<'_, Result<Vec<BagItem>, StoreError>> {
        let mut items = self
            .inner
            .lock()
            .unwrap()
            .bags
            .get(&character_id)
            .cloned()
            .unwrap_or_default();
        items.sort_by_key(|i| i.slot);
        Box::pin(async move { Ok(items) })
    }

    fn update_player<'a>(
        &'a self,
        character_id: i64,
        f: Update<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        // Giữ khoá suốt lúc chạy `f`, như transaction của PgStore.
        let mut m = self.inner.lock().unwrap();
        let r = match m.characters.iter().position(|c| c.id == character_id) {
            None => Err(StoreError::Backend(format!(
                "không có nhân vật {character_id}"
            ))),
            Some(i) => {
                let mut p = Player {
                    character: m.characters[i].clone(),
                    bag: m.bags.get(&character_id).cloned().unwrap_or_default(),
                    quests: m.quests.get(&character_id).cloned().unwrap_or_default(),
                    equipment: m.equipment.get(&character_id).cloned().unwrap_or_default(),
                    skills: m.skills.get(&character_id).cloned().unwrap_or_default(),
                };
                f(&mut p);
                m.characters[i] = p.character;
                m.bags.insert(character_id, p.bag);
                m.quests.insert(character_id, p.quests);
                m.equipment.insert(character_id, p.equipment);
                m.skills.insert(character_id, p.skills);
                Ok(())
            }
        };
        Box::pin(async move { r })
    }
}
