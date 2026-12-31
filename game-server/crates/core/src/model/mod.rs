//! Kiểu dữ liệu chung của nhân vật. Luật: docs/rules/items.md#thuộc-tính-của-món

use crate::common::Date;

mod gems;
mod term;

pub use gems::{Gems, HOLES_MAX, STARS_MAX};
pub use term::{Term, DAYS_MAX, DAY_MS};

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Account {
    pub username: String,
    pub full_name: String,
    pub birth_date: String,
    pub email: String,
    /// Lúc xác minh Gmail (ms Unix); `None`: chưa (docs/rules/verify.md).
    pub email_verified_at: Option<u64>,
    pub salt: [u8; 16],
    pub hash: [u8; 32],
    pub iterations: u32,
    /// ms Unix; `None` là không khoá, `u64::MAX` là khoá vĩnh viễn (docs/rules/admin.md#khoá-tài-khoản).
    pub locked_until: Option<u64>,
    pub lock_reason: Option<String>,
    /// Quản trị đánh dấu là nick clone (docs/rules/admin.md#tài-khoản-clone): mã quà bật `no_clone` từ chối tài khoản này.
    pub clone: bool,
}

impl Account {
    /// Còn khoá lúc `now` (ms Unix) không.
    pub fn locked_at(&self, now: u64) -> bool {
        self.locked_until.is_some_and(|t| now < t)
    }
}

/// Sáu hàng: giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ.
pub type Appearance = [u8; 6];

/// Theo thứ tự trong gói tin và `Character::alloc`.
pub const STATS: [crate::inventory::PointStat; 4] = {
    use crate::inventory::PointStat as S;
    [S::Power, S::Agility, S::Inner, S::Vitality]
};

/// Chỉ số tối đa (HP, nội lực, sức đánh…) không lưu mà tính lại (`stats`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Character {
    pub id: i64,
    pub username: String,
    pub name: String,
    /// 1 Hỏa, 2 Lôi, 4 Thủy.
    pub element: u8,
    pub level: u16,
    pub exp: u64,
    pub hp: u32,
    pub xu: u64,
    pub kim: u64,
    pub map: u16,
    pub x: u16,
    pub y: u16,
    pub appearance: Appearance,
    pub points: u32,
    pub alloc: [u16; 4],
    pub skill_points: u32,
    /// ms Unix; 0 là chưa từng dùng.
    pub exp_x2_until: u64,
    /// Ẩn Binh Phù: không nhận EXP khi đánh tới lúc này (ms Unix); 0 là chưa từng dùng (docs/rules/items.md#khoá-exp).
    pub exp_lock_until: u64,
    /// Ô túi mở thêm bằng Túi vải, trên 42 ô sẵn có (`items::capacity`).
    pub bag_extra: u8,
    /// Ẩn Nón: vẽ tóc thay cho nón đang đội (docs/rules/items.md#ẩn-nón).
    pub hide_hat: bool,
    /// Ẩn Cải Trang (docs/rules/items.md#ẩn-cải-trang): mình và người khác thấy nón, áo thật; cải trang vẫn cộng chỉ số.
    pub hide_costume: bool,
    /// Ẩn Chỉ Số (docs/rules/social.md#ẩn-chỉ-số): bảng Thông tin gửi cho người khác không có chỉ số và máu.
    pub hide_stats: bool,
    /// Khoá đồ (docs/rules/pin-lock.md); `None`: chưa đặt mã.
    pub pin_lock: Option<PinLock>,
    /// Quản trị viên vừa dời chỗ lúc offline: lần đăng nhập kế tiếp đứng đúng chỗ đó (thả xuống chỗ đứng được) thay vì rơi
    /// từ mép trên bản đồ, rồi tắt (docs/rules/movement.md#đáy-bản-đồ-vào-bản-đồ).
    pub keep_spot: bool,
    /// Số trận Khiêu chiến tự do đã thắng, đã thua (đầu hàng, rớt mạng là thua); hiện trong lời mời (docs/rules/arena.md).
    pub duel_wins: u32,
    pub duel_losses: u32,
    /// Danh vọng (docs/rules/arena.md#danh-vọng): cộng khi nhận thưởng ngày, thưởng tuần Đấu Trường xếp hạng; chỉ để hiện.
    pub fame: u32,
    /// Danh hiệu đang đeo: mã vật phẩm danh hiệu (723 Đấu Trường Vô Song…), 0 là không đeo (docs/rules/arena.md#danh-hiệu).
    /// Danh hiệu này cũng nằm trong Sổ danh hiệu (`Player::titles`).
    pub title: u32,
    /// ms Unix; danh hiệu đang đeo hết tác dụng từ lúc này (`titles::active`). Bản chép hạn của dòng đang đeo trong sổ, để dáng
    /// nhân vật và CharacterInfo chỉ cần `Character` (các hàm của `titles` giữ hai chỗ khớp nhau).
    pub title_until: u64,
    /// Điểm của thanh vàng (`crate::gold_bar`, docs/rules/gold-bar.md): cộng khi thắng quái, trừ `cap` mỗi lần tự đổi.
    pub gold_bar: u64,
}

/// Khoá đồ bằng mã 4 số (`crate::pin_lock`).
#[derive(Clone, PartialEq, Eq)]
pub struct PinLock {
    pub salt: [u8; 16],
    pub hash: [u8; 32],
    /// Lúc đặt mã đang dùng (ms Unix): Gmail xác minh sau lúc này không lấy lại được mã.
    pub set_at: u64,
    /// Số phút tự khoá người chơi chọn, 0 là không tự khoá; `None`: theo `[pin_lock] open_hours`.
    pub auto_minutes: Option<u32>,
    /// Đang mở tới lúc này (ms Unix), chỉ trên máy `device`; 0 là đang khoá.
    pub open_until: u64,
    /// Mã máy đã băm lúc nhập đúng mã (docs/rules/device.md#thông-tin-máy).
    pub device: String,
    /// Số lần nhập sai liền nhau; nhập đúng thì về 0.
    pub fails: u32,
    /// Chưa được nhập mã tới lúc này (ms Unix).
    pub blocked_until: u64,
}

/// Không in muối và băm: mã chỉ có 4 số nên lộ băm là dò ra mã.
impl std::fmt::Debug for PinLock {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.debug_struct("PinLock")
            .field("set_at", &self.set_at)
            .field("auto_minutes", &self.auto_minutes)
            .field("open_until", &self.open_until)
            .field("fails", &self.fails)
            .field("blocked_until", &self.blocked_until)
            .finish_non_exhaustive()
    }
}

/// Một danh hiệu trong Sổ danh hiệu của nhân vật (bảng `character_titles`, docs/rules/arena.md#danh-hiệu).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct OwnedTitle {
    /// Mã vật phẩm danh hiệu.
    pub title: u32,
    /// ms Unix; hết hạn từ lúc này.
    pub until: u64,
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Equipped {
    pub slot: u8,
    pub item_id: u32,
    /// 0 là hỏng, không cộng chỉ số.
    pub durability: u32,
    pub locked: bool,
    pub plus: u8,
    /// 1 Hỏa, 2 Lôi, 4 Thủy; 0 không hệ.
    pub element: u8,
    /// 0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi.
    pub quality: u8,
    /// Mã bốc chỉ số của món (docs/rules/items.md#chỉ-số-riêng-từng-món); 0 là chỉ số cố định của bảng.
    pub roll: u64,
    /// Hạn dùng (cải trang); món khác luôn `Forever`.
    pub term: Term,
    /// Lỗ, bảo thạch, sao (docs/rules/smith.md#bảo-thạch).
    pub gems: Gems,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SkillLevel {
    pub skill_id: u32,
    pub level: u8,
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct BagItem {
    pub slot: u8,
    pub item_id: u32,
    pub qty: u16,
    /// 0 với món không có độ bền.
    pub durability: u32,
    /// Cùng loại mà khác cờ khoá thì không chung ô.
    pub locked: bool,
    pub plus: u8,
    pub element: u8,
    pub quality: u8,
    /// Mã bốc chỉ số của món (docs/rules/items.md#chỉ-số-riêng-từng-món); 0 là chỉ số cố định của bảng.
    pub roll: u64,
    /// Hạn dùng (cải trang); món khác luôn `Forever`.
    pub term: Term,
    /// Lỗ, bảo thạch, sao của trang bị (docs/rules/smith.md#bảo-thạch); bảo thạch rời để cấp ở `plus`, không ở đây.
    pub gems: Gems,
}

impl BagItem {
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
            roll: e.roll,
            term: e.term,
            gems: e.gems,
        }
    }
}

impl Equipped {
    pub fn worn(slot: u8, b: &BagItem) -> Self {
        Equipped {
            slot,
            item_id: b.item_id,
            durability: b.durability,
            locked: true,
            plus: b.plus,
            element: b.element,
            quality: b.quality,
            roll: b.roll,
            term: b.term,
            gems: b.gems,
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct QuestProgress {
    pub quest_id: u32,
    /// Bằng số bước là đã xong hết bước, chờ nhận thưởng.
    pub step: u8,
    pub progress: u32,
    pub done: bool,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct DailyQuest {
    pub quest_id: u32,
    /// Phần thưởng tính theo cấp lúc nhận.
    pub level: u16,
    pub progress: u32,
    pub target: u32,
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Daily {
    /// Giờ Việt Nam; khác hôm nay thì coi như chưa nhận lượt nào.
    pub day: Option<Date>,
    pub taken: u8,
    /// Sang ngày mới vẫn giữ, chỉ số lượt về 0.
    pub quest: Option<DailyQuest>,
}

/// Phúc lợi của một nhân vật (`crate::welfare`, docs/rules/welfare.md). Giờ Việt Nam.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Welfare {
    /// `năm × 100 + tháng` của `days` và `month_claimed`; khác tháng này thì coi như chưa điểm danh ngày nào.
    pub month: u32,
    /// Bit `ngày − 1`: các ngày đã điểm danh trong `month`.
    pub days: u32,
    /// Mã mốc tháng đã nhận trong `month`.
    pub month_claimed: Vec<u32>,
    /// Mã mốc thăng cấp đã nhận: mỗi nhân vật một lần, không về 0.
    pub level_claimed: Vec<u32>,
    /// Ngày của `online_secs` và `online_claimed`; khác hôm nay thì coi như 0.
    pub online_day: Option<Date>,
    /// Giây online đã cộng; phần của phiên đang chạy server giữ riêng tới lúc cộng (`welfare::credit`).
    pub online_secs: u32,
    pub online_claimed: Vec<u32>,
    /// Ngày của `lucky_flips` (Lật hình may mắn, `crate::lucky`); khác hôm nay thì coi như 0.
    pub lucky_day: Option<Date>,
    /// Số lượt đã lật trong `lucky_day`.
    pub lucky_flips: u32,
    /// Đợt thưởng mốc Lật hình đang đếm, nhận diện bằng `LuckyRules::event_key` của `[lucky_flip]` (`event_id`, bản cũ là
    /// `event_start`; 0: chưa đếm đợt nào); khác đợt hiện tại thì coi như 0 lượt, chưa gửi mốc nào
    /// (`crate::lucky::event_progress`).
    pub lucky_event: u64,
    /// Số lượt lật thành công trong đợt `lucky_event`.
    pub lucky_event_flips: u32,
    /// Id các mốc của đợt `lucky_event` đã gửi thư.
    pub lucky_sent: Vec<u32>,
    /// Mốc tiêu Kim của đợt đang đếm (`crate::spend`, docs/rules/spend.md).
    pub spend: Spend,
    /// Mốc nạp đã nhận (`crate::topup`, docs/rules/topup.md).
    pub topup: Topup,
    /// Sự kiện Noel của đợt đang đếm (`crate::snow`, docs/rules/snow.md).
    pub snow: Snow,
    /// Điểm năng động của tuần (`crate::activity`, docs/rules/activity.md).
    pub activity: Activity,
    /// Giờ tự động đánh quái (`crate::auto`, docs/rules/auto.md).
    pub auto: AutoTime,
    /// Số món đã mua tuần này ở các dòng cửa hàng có giới hạn tuần (`crate::shops`, docs/rules/shops.md#giới-hạn-tuần).
    pub shop_week: ShopWeek,
    /// Lượt leo Thập Nhị Ải gần nhất (`crate::trials`, docs/rules/trials.md); `None`: chưa leo hay vừa được đặt lại.
    pub trial: Option<crate::trials::Run>,
}

/// Kim một nhân vật đã tiêu trong một đợt Mốc tiêu Kim. `event` khác đợt hiện tại thì coi như chưa tiêu, chưa nhận mốc nào.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Spend {
    /// `SpendRules::event_key` của đợt đang đếm; 0: chưa đếm đợt nào.
    pub event: u64,
    pub total: u64,
    /// Id các mốc của đợt `event` đã nhận (bấm Nhận, hay đã gửi thư lúc hết đợt).
    pub claimed: Vec<u32>,
}

/// Mốc nạp một nhân vật đã nhận. Tổng tiền nạp không lưu ở đây: server đọc từ bảng giao dịch.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Topup {
    /// `(TopupRules::event_key của đợt, id mốc)` đã nhận (bấm Nhận, hay đã gửi thư lúc hết đợt), các đợt còn trong cấu hình.
    pub claimed: Vec<(u64, u32)>,
}

/// Sự kiện Noel của một nhân vật (`crate::snow`). `event` khác đợt hiện tại thì coi như chưa có gì; `day` khác hôm nay (giờ
/// Việt Nam) thì các số đếm ngày coi như 0.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Snow {
    /// `SnowRules::event_key` của đợt đang đếm; 0: chưa đếm đợt nào.
    pub event: u64,
    /// Số hộp đã mở, số Khối Tuyết đã đắp trong đợt.
    pub boxes: u32,
    /// Số đã mở của từng loại hộp trong đợt: `(mã hộp, số)`, theo lần mở đầu tiên (mốc hộp có `item`).
    pub opened: Vec<(u32, u32)>,
    /// Số đã chế của từng loại hộp trong đợt: `(mã hộp, số)`, cho `snow::Recipe::limit`.
    pub crafted: Vec<(u32, u32)>,
    pub built: u32,
    /// Lúc đắp lần cuối, ms Unix (0: chưa đắp): bảng xếp hạng Người Tuyết, bằng khối thì ai đắp xong trước xếp trên.
    pub built_at: u64,
    /// Id các mốc đã nhận của từng bảng.
    pub box_claimed: Vec<u32>,
    pub build_claimed: Vec<u32>,
    /// Ngày của các số dưới.
    pub day: Option<Date>,
    /// Số món sự kiện đã rơi ở bản đồ thường, ở Luyện Ngục.
    pub map_drops: u32,
    pub ln_drops: u32,
    /// Đã nhận Hoa Tuyết phát hôm nay.
    pub free_taken: bool,
    /// Số nhiệm vụ ngày đã được thưởng Hoa Tuyết.
    pub quests: u32,
    /// Số Hoa Tuyết đã mua.
    pub bought: u32,
}

/// Lượt mua trong tuần của một nhân vật ở các dòng có `week` của `[[shop]]`. Giờ Việt Nam; `week` khác tuần này thì coi như
/// chưa mua gì (không cần việc chạy lúc 0 giờ thứ Hai).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct ShopWeek {
    /// Thứ Hai của tuần chứa `bought`.
    pub week: Option<Date>,
    /// (mã cửa hàng, ô cửa hàng, số đã mua), chỉ dòng đã mua.
    pub bought: Vec<(u16, u32, u16)>,
}

/// Giờ tự động của một nhân vật (`crate::auto`). Giờ Việt Nam; `day` khác hôm nay thì coi như chưa dùng miễn phí.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct AutoTime {
    /// Giờ của Bùa Tự Động còn lại, ms; không hết hạn, chỉ trừ khi đang chạy sau khi hết miễn phí.
    pub bought_ms: u64,
    /// Ngày của `free_used_ms`.
    pub day: Option<Date>,
    pub free_used_ms: u64,
}

/// Điểm năng động của một nhân vật (`crate::activity`). Giờ Việt Nam; tuần khác hay ngày khác thì coi như 0.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Activity {
    /// Thứ Hai của tuần chứa `points`, `spent` và `items`.
    pub week: Option<Date>,
    /// Điểm đã kiếm trong `week` (không quá `need`).
    pub points: u32,
    /// Điểm đã tiêu vào Đổi vật phẩm trong `week`; còn để đổi = `points − spent`. Điểm đã tiêu không kiếm lại được trong
    /// tuần vì `points` đã chạm trần.
    pub spent: u32,
    /// Lần đổi vật phẩm trong `week` theo mã món của dòng `[[activity.items]]`: `(mã món, số lần)`, chỉ món đã đổi. Số
    /// suất đã dùng của một dòng là tổng số lần của mọi nhân vật trong tuần đó.
    pub items: Vec<(u32, u32)>,
    /// Ngày của ba bộ đếm dưới.
    pub day: Option<Date>,
    /// Lần nhận thưởng nhiệm vụ ngày đã tính điểm trong `day`.
    pub quests: u8,
    /// Trận thắng quái đã tính (quái không quá thấp) trong `day`.
    pub wins: u32,
    /// Đã tính điểm tham gia Bạch Hổ trong `day`.
    pub boss: bool,
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Player {
    pub character: Character,
    pub bag: Vec<BagItem>,
    pub quests: Vec<QuestProgress>,
    pub equipment: Vec<Equipped>,
    pub skills: Vec<SkillLevel>,
    pub daily: Daily,
    pub welfare: Welfare,
    /// Sổ danh hiệu: mỗi danh hiệu một dòng, kể cả danh hiệu đang đeo (`Character::title`); dòng hết hạn bị bỏ ở lần đổi sổ
    /// kế tiếp (`titles::expire`).
    pub titles: Vec<OwnedTitle>,
    /// Kho đồ (bảng `stash_items`, `crate::stash`, docs/rules/stash.md): cùng kiểu với túi, ô tính riêng.
    pub stash: Vec<BagItem>,
    /// Thư Hệ Thống gửi cùng transaction của `update_player` (thưởng mốc Lật hình): store thêm vào hòm thư khi ghi
    /// nhân vật, cùng commit; không đọc từ database (luôn rỗng khi tải).
    pub outbox: Vec<crate::mail::Queued>,
}

pub fn name_key(name: &str) -> String {
    name.to_lowercase()
}
