//! Nơi lưu tài khoản, nhân vật và túi đồ. `MemoryStore` cho test và chạy thử; `PgStore` (pg.rs) cho PostgreSQL.

use std::collections::HashMap;
use std::future::Future;
use std::pin::Pin;
use std::sync::Mutex;

use crate::rules::Date;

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

/// Bốn tiềm năng cộng bằng điểm tiềm năng, theo thứ tự trong gói tin và `Character::alloc` (`world::Potential`).
pub const STATS: [&str; 4] = ["Cường Lực", "Thân Pháp", "Nội Lực", "Thể Lực"];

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
    pub xu: u64,
    /// Xu khóa: nhặt từ quái, quà nhiệm vụ ngày và boss; trả phí Pháp sư, mua ở cửa hàng [Xu khóa] (đồ mua bị khoá).
    pub xu_khoa: u64,
    /// Lượng: tiền nạp của game gốc; ở đây chỉ có qua thư quà. Dùng cho Nâng cấp [Cẩn thận], cửa hàng [Lượng].
    pub luong: u64,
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
    /// x2 EXP (Tăng Kinh Nghiệm) còn hiệu lực tới lúc này, ms Unix; 0 là chưa từng dùng. Giờ trôi cả lúc offline.
    pub exp_x2_until: u64,
}

/// Một món đang mặc.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Equipped {
    /// Ô trang bị (`world::EquipSlot::index`).
    pub slot: u8,
    pub item_id: u32,
    /// Độ bền còn lại (tối đa ở `EquipDef::durability`); 0 là hỏng, không cộng chỉ số.
    pub durability: u32,
    /// Khoá giao dịch (`field1` = 0 của game gốc): đồ mua bằng Xu khóa, đồ rơi, quà, đồ đã mặc hay đã nâng cấp. Món
    /// khoá không bán ở Chợ trời được; cùng loại mà khác cờ khoá thì không chung ô.
    pub locked: bool,
    /// Cấp cường hoá (+0 … +16), nâng ở Pháp sư.
    pub plus: u8,
    /// Hệ của trang bị (1 Hỏa, 2 Lôi, 4 Thủy; 0 không hệ).
    pub element: u8,
    /// Phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi), như `field4` của game gốc.
    pub quality: u8,
}

/// Một kỹ năng đã học.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SkillLevel {
    pub skill_id: u32,
    pub level: u8,
}

/// Một ô có đồ trong túi.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct BagItem {
    pub slot: u8,
    pub item_id: u32,
    pub qty: u16,
    /// Độ bền của trang bị trong ô (cởi ra vẫn giữ, mặc lại vẫn hỏng); 0 với món không có độ bền.
    pub durability: u32,
    /// Khoá giao dịch (`field1` = 0 của game gốc): đồ mua bằng Xu khóa, đồ rơi, quà, đồ đã mặc hay đã nâng cấp. Món
    /// khoá không bán ở Chợ trời được; cùng loại mà khác cờ khoá thì không chung ô.
    pub locked: bool,
    /// Cấp cường hoá (+0 … +16), nâng ở Pháp sư.
    pub plus: u8,
    /// Hệ của trang bị (1 Hỏa, 2 Lôi, 4 Thủy; 0 không hệ).
    pub element: u8,
    /// Phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi), như `field4` của game gốc.
    pub quality: u8,
}

impl BagItem {
    /// Món đang mặc `e` cởi ra ô `slot`: giữ độ bền, khoá, cấp cường hoá, hệ, phẩm chất.
    pub fn unequipped(slot: u8, e: &Equipped) -> Self {
        BagItem {
            slot,
            item_id: e.item_id,
            qty: 1,
            durability: e.durability,
            locked: e.locked,
            plus: e.plus,
            element: e.element,
            quality: e.quality,
        }
    }
}

impl Equipped {
    /// Mặc món `b` của túi vào ô trang bị `slot`. Game gốc khoá giao dịch đồ khi mặc lần đầu.
    pub fn worn(slot: u8, b: &BagItem) -> Self {
        Equipped {
            slot,
            item_id: b.item_id,
            durability: b.durability,
            locked: true,
            plus: b.plus,
            element: b.element,
            quality: b.quality,
        }
    }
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

/// Nhiệm vụ ngày đang giữ (`daily.rs`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct DailyQuest {
    /// Mã trong `[daily]` của `data/world.toml`.
    pub quest_id: u32,
    /// Cấp nhân vật lúc nhận: phần thưởng tính theo cấp này.
    pub level: u16,
    pub progress: u32,
    /// Mục tiêu, tính lúc nhận.
    pub target: u32,
}

/// Lượt nhiệm vụ ngày của nhân vật.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Daily {
    /// Ngày (giờ Việt Nam) của các lượt đã nhận; khác hôm nay thì coi như chưa nhận lượt nào.
    pub day: Option<Date>,
    /// Số lượt đã nhận trong ngày `day`, kể cả lượt đã hủy.
    pub taken: u8,
    /// Nhiệm vụ đang giữ. Sang ngày mới vẫn giữ, chỉ số lượt về 0.
    pub quest: Option<DailyQuest>,
}

/// Những gì một thao tác của người chơi có thể đổi: nhân vật, túi đồ, nhiệm vụ.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Player {
    pub character: Character,
    pub bag: Vec<BagItem>,
    pub quests: Vec<QuestProgress>,
    pub equipment: Vec<Equipped>,
    pub skills: Vec<SkillLevel>,
    /// Nhiệm vụ ngày (bảng `character_daily`).
    pub daily: Daily,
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

/// Hòm thư và Chợ trời là hai trait riêng (`mail.rs`, `market.rs`), nằm trong `Store` để `Arc<dyn Store>` có đủ.
pub trait Store: Send + Sync + crate::mail::MailStore + crate::market::MarketStore {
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
    /// Hòm thư, Chợ trời (`mail.rs`, `market.rs`). Thứ tự khoá: `inner` (trong `update_player`) → `market` → `mail`.
    pub(crate) mail: Mutex<crate::mail::MemoryMail>,
    pub(crate) market: Mutex<crate::market::MemoryMarket>,
}

#[derive(Default)]
struct Memory {
    accounts: HashMap<String, Account>,
    characters: Vec<Character>,
    bags: HashMap<i64, Vec<BagItem>>,
    quests: HashMap<i64, Vec<QuestProgress>>,
    equipment: HashMap<i64, Vec<Equipped>>,
    skills: HashMap<i64, Vec<SkillLevel>>,
    daily: HashMap<i64, Daily>,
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
                    daily: m.daily.get(&character_id).copied().unwrap_or_default(),
                };
                f(&mut p);
                m.characters[i] = p.character;
                m.bags.insert(character_id, p.bag);
                m.quests.insert(character_id, p.quests);
                m.equipment.insert(character_id, p.equipment);
                m.skills.insert(character_id, p.skills);
                m.daily.insert(character_id, p.daily);
                Ok(())
            }
        };
        Box::pin(async move { r })
    }
}
