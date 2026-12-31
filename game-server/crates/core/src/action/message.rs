use super::error::CommonNotice;
use crate::activity::ActivityNotice;
use crate::arena::ranked::RankedNotice;
use crate::battle::BattleNotice;
use crate::boss::BossNotice;
use crate::clan::{ClanNotice, ClanWarNotice};
use crate::craft::CraftNotice;
use crate::daily::DailyNotice;
use crate::device::DeviceNotice;
use crate::friends::FriendsNotice;
use crate::giftcode::GiftCodeNotice;
use crate::gold_bar::GoldBarNotice;
use crate::ground::GroundNotice;
use crate::inventory::InventoryNotice;
use crate::lucky::LuckyNotice;
use crate::luyen_nguc::LuyenNgucNotice;
use crate::mail::MailNotice;
use crate::market::MarketNotice;
use crate::open::OpenNotice;
use crate::profile::ProfileNotice;
use crate::quests::QuestNotice;
use crate::shops::ShopsNotice;
use crate::snow::SnowNotice;
use crate::titles::TitlesNotice;
use crate::trials::TrialNotice;
use crate::welfare::WelfareNotice;

/// Lời hiển thị: khoá i18n (`<thư mục>.<tên>`, ví dụ `inventory.repaired`) và tham số (`%{tên}` trong câu).
pub trait Msg {
    fn key(&self) -> &'static str;

    fn args(&self) -> Vec<(&'static str, String)> {
        Vec::new()
    }

    /// Tham số là một lời khác (ví dụ lý do dừng là một lỗi): nơi dịch dịch lời đó cùng ngôn ngữ rồi chèn vào `%{tên}`.
    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        Vec::new()
    }
}

/// Hàm dịch lời truyền từ biên (server, admin: `game_i18n::tr` ở ngôn ngữ của người nhận) vào hàm của core hay storage
/// phải ghi chữ vào database, như tiêu đề, nội dung và người gửi của thư Hệ Thống.
pub type Translate<'a> = &'a (dyn Fn(&dyn Msg) -> String + Send + Sync);

/// `Translate` cho test của core (không có i18n): khoá và tham số thay cho câu, như `GameError` in ra log.
#[cfg(test)]
pub(crate) fn test_translate() -> Translate<'static> {
    fn any(msg: &dyn Msg) -> String {
        format!("{} {:?}", msg.key(), msg.args())
    }
    &any
}

/// Để `nested` trả lời con đang nằm trong enum mà không phải chép.
impl<M: Msg + ?Sized> Msg for &M {
    fn key(&self) -> &'static str {
        (**self).key()
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        (**self).args()
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        (**self).nested()
    }
}

/// Khoá của câu ghép sẵn (`Text`): câu i18n chỉ là `%{text}`.
pub(crate) const TEXT_KEY: &str = "common.text";

/// Thông báo (gói Notice) sau một thao tác.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Notice {
    Inventory(InventoryNotice),
    Shops(ShopsNotice),
    Market(MarketNotice),
    Craft(CraftNotice),
    Ground(GroundNotice),
    Open(OpenNotice),
    Mail(MailNotice),
    GiftCode(GiftCodeNotice),
    Friends(FriendsNotice),
    /// Câu ghép sẵn của nghiệp vụ chưa chuyển sang enum.
    Text(String),
    Battle(BattleNotice),
    Boss(BossNotice),
    LuyenNguc(LuyenNgucNotice),
    Ranked(RankedNotice),
    Daily(DailyNotice),
    Welfare(WelfareNotice),
    Snow(SnowNotice),
    Trials(TrialNotice),
    Activity(ActivityNotice),
    Lucky(LuckyNotice),
    Quest(QuestNotice),
    Common(CommonNotice),
    Clan(ClanNotice),
    ClanWar(ClanWarNotice),
    GoldBar(GoldBarNotice),
    Titles(TitlesNotice),
    Device(DeviceNotice),
    Profile(ProfileNotice),
}

impl Notice {
    /// Câu ghép sẵn, `None` với thông báo đã là enum.
    pub fn as_text(&self) -> Option<&str> {
        match self {
            Self::Text(s) => Some(s),
            _ => None,
        }
    }
}

impl Msg for Notice {
    fn key(&self) -> &'static str {
        match self {
            Self::Inventory(n) => n.key(),
            Self::Shops(n) => n.key(),
            Self::Market(n) => n.key(),
            Self::Craft(n) => n.key(),
            Self::Ground(n) => n.key(),
            Self::Open(n) => n.key(),
            Self::Mail(n) => n.key(),
            Self::GiftCode(n) => n.key(),
            Self::Friends(n) => n.key(),
            Self::Text(_) => TEXT_KEY,
            Self::Battle(n) => n.key(),
            Self::Boss(n) => n.key(),
            Self::LuyenNguc(n) => n.key(),
            Self::Ranked(n) => n.key(),
            Self::Daily(n) => n.key(),
            Self::Welfare(n) => n.key(),
            Self::Snow(n) => n.key(),
            Self::Trials(n) => n.key(),
            Self::Activity(n) => n.key(),
            Self::Lucky(n) => n.key(),
            Self::Quest(n) => n.key(),
            Self::Common(n) => n.key(),
            Self::Clan(n) => n.key(),
            Self::ClanWar(n) => n.key(),
            Self::GoldBar(n) => n.key(),
            Self::Titles(n) => n.key(),
            Self::Device(n) => n.key(),
            Self::Profile(n) => n.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Inventory(n) => n.args(),
            Self::Shops(n) => n.args(),
            Self::Market(n) => n.args(),
            Self::Craft(n) => n.args(),
            Self::Ground(n) => n.args(),
            Self::Open(n) => n.args(),
            Self::Mail(n) => n.args(),
            Self::GiftCode(n) => n.args(),
            Self::Friends(n) => n.args(),
            Self::Text(s) => vec![("text", s.clone())],
            Self::Battle(n) => n.args(),
            Self::Boss(n) => n.args(),
            Self::LuyenNguc(n) => n.args(),
            Self::Ranked(n) => n.args(),
            Self::Daily(n) => n.args(),
            Self::Welfare(n) => n.args(),
            Self::Snow(n) => n.args(),
            Self::Trials(n) => n.args(),
            Self::Activity(n) => n.args(),
            Self::Lucky(n) => n.args(),
            Self::Quest(n) => n.args(),
            Self::Common(n) => n.args(),
            Self::Clan(n) => n.args(),
            Self::ClanWar(n) => n.args(),
            Self::GoldBar(n) => n.args(),
            Self::Titles(n) => n.args(),
            Self::Device(n) => n.args(),
            Self::Profile(n) => n.args(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Welfare(n) => n.nested(),
            Self::Lucky(n) => n.nested(),
            Self::Shops(n) => n.nested(),
            Self::Open(n) => n.nested(),
            Self::Inventory(n) => n.nested(),
            Self::Ground(n) => n.nested(),
            Self::Clan(n) => n.nested(),
            Self::GoldBar(n) => n.nested(),
            Self::Activity(n) => n.nested(),
            _ => Vec::new(),
        }
    }
}

impl From<String> for Notice {
    fn from(s: String) -> Self {
        Self::Text(s)
    }
}

impl From<&str> for Notice {
    fn from(s: &str) -> Self {
        Self::Text(s.to_string())
    }
}

impl From<InventoryNotice> for Notice {
    fn from(n: InventoryNotice) -> Self {
        Self::Inventory(n)
    }
}

impl From<ShopsNotice> for Notice {
    fn from(n: ShopsNotice) -> Self {
        Self::Shops(n)
    }
}

impl From<MarketNotice> for Notice {
    fn from(n: MarketNotice) -> Self {
        Self::Market(n)
    }
}

impl From<CraftNotice> for Notice {
    fn from(n: CraftNotice) -> Self {
        Self::Craft(n)
    }
}

impl From<GroundNotice> for Notice {
    fn from(n: GroundNotice) -> Self {
        Self::Ground(n)
    }
}

impl From<OpenNotice> for Notice {
    fn from(n: OpenNotice) -> Self {
        Self::Open(n)
    }
}

impl From<MailNotice> for Notice {
    fn from(n: MailNotice) -> Self {
        Self::Mail(n)
    }
}

impl From<GiftCodeNotice> for Notice {
    fn from(n: GiftCodeNotice) -> Self {
        Self::GiftCode(n)
    }
}

impl From<FriendsNotice> for Notice {
    fn from(n: FriendsNotice) -> Self {
        Self::Friends(n)
    }
}

impl From<RankedNotice> for Notice {
    fn from(n: RankedNotice) -> Self {
        Self::Ranked(n)
    }
}

impl From<DailyNotice> for Notice {
    fn from(n: DailyNotice) -> Self {
        Self::Daily(n)
    }
}

impl From<WelfareNotice> for Notice {
    fn from(n: WelfareNotice) -> Self {
        Self::Welfare(n)
    }
}

impl From<TrialNotice> for Notice {
    fn from(n: TrialNotice) -> Self {
        Self::Trials(n)
    }
}

impl From<SnowNotice> for Notice {
    fn from(n: SnowNotice) -> Self {
        Self::Snow(n)
    }
}

impl From<GoldBarNotice> for Notice {
    fn from(n: GoldBarNotice) -> Self {
        Self::GoldBar(n)
    }
}

impl From<ActivityNotice> for Notice {
    fn from(n: ActivityNotice) -> Self {
        Self::Activity(n)
    }
}

impl From<LuckyNotice> for Notice {
    fn from(n: LuckyNotice) -> Self {
        Self::Lucky(n)
    }
}

impl From<QuestNotice> for Notice {
    fn from(n: QuestNotice) -> Self {
        Self::Quest(n)
    }
}

/// Test của nghiệp vụ chưa chuyển vẫn so `out.notices` với chuỗi.
impl PartialEq<&str> for Notice {
    fn eq(&self, other: &&str) -> bool {
        self.as_text() == Some(*other)
    }
}

impl PartialEq<String> for Notice {
    fn eq(&self, other: &String) -> bool {
        self.as_text() == Some(other.as_str())
    }
}

/// Các thông báo của một thao tác, theo thứ tự gửi. `push` nhận enum lời hoặc câu ghép sẵn (nghiệp vụ chưa chuyển).
#[derive(Debug, Default, Clone, PartialEq, Eq)]
pub struct Notices(Vec<Notice>);

impl Notices {
    pub fn push(&mut self, n: impl Into<Notice>) {
        self.0.push(n.into());
    }

    pub fn is_empty(&self) -> bool {
        self.0.is_empty()
    }

    pub fn len(&self) -> usize {
        self.0.len()
    }

    pub fn iter(&self) -> std::slice::Iter<'_, Notice> {
        self.0.iter()
    }

    pub fn clear(&mut self) {
        self.0.clear();
    }

    pub fn contains<T: ?Sized>(&self, x: &T) -> bool
    where
        Notice: PartialEq<T>,
    {
        self.0.iter().any(|n| n == x)
    }
}

impl<N: Into<Notice>> Extend<N> for Notices {
    fn extend<I: IntoIterator<Item = N>>(&mut self, iter: I) {
        self.0.extend(iter.into_iter().map(Into::into));
    }
}

impl<'a> IntoIterator for &'a Notices {
    type Item = &'a Notice;
    type IntoIter = std::slice::Iter<'a, Notice>;

    fn into_iter(self) -> Self::IntoIter {
        self.0.iter()
    }
}

impl std::ops::Index<usize> for Notices {
    type Output = Notice;

    fn index(&self, i: usize) -> &Notice {
        &self.0[i]
    }
}

impl PartialEq<[Notice]> for Notices {
    fn eq(&self, other: &[Notice]) -> bool {
        self.0 == other
    }
}

impl<const N: usize> PartialEq<[Notice; N]> for Notices {
    fn eq(&self, other: &[Notice; N]) -> bool {
        self.0 == other
    }
}

impl<const N: usize> PartialEq<[&str; N]> for Notices {
    fn eq(&self, other: &[&str; N]) -> bool {
        self.0 == other
    }
}

impl PartialEq<Vec<&str>> for Notices {
    fn eq(&self, other: &Vec<&str>) -> bool {
        self.0 == *other
    }
}

impl PartialEq<Vec<String>> for Notices {
    fn eq(&self, other: &Vec<String>) -> bool {
        self.0 == *other
    }
}

impl<const N: usize> PartialEq<[String; N]> for Notices {
    fn eq(&self, other: &[String; N]) -> bool {
        self.0 == other
    }
}

impl<N: Into<Notice>> FromIterator<N> for Notices {
    fn from_iter<I: IntoIterator<Item = N>>(iter: I) -> Self {
        Self(iter.into_iter().map(Into::into).collect())
    }
}

impl From<BattleNotice> for Notice {
    fn from(n: BattleNotice) -> Self {
        Self::Battle(n)
    }
}

impl From<BossNotice> for Notice {
    fn from(n: BossNotice) -> Self {
        Self::Boss(n)
    }
}

impl From<LuyenNgucNotice> for Notice {
    fn from(n: LuyenNgucNotice) -> Self {
        Self::LuyenNguc(n)
    }
}

impl From<CommonNotice> for Notice {
    fn from(n: CommonNotice) -> Self {
        Self::Common(n)
    }
}

impl From<ClanNotice> for Notice {
    fn from(n: ClanNotice) -> Self {
        Self::Clan(n)
    }
}

impl From<ClanWarNotice> for Notice {
    fn from(n: ClanWarNotice) -> Self {
        Self::ClanWar(n)
    }
}

impl From<TitlesNotice> for Notice {
    fn from(n: TitlesNotice) -> Self {
        Self::Titles(n)
    }
}

impl From<ProfileNotice> for Notice {
    fn from(n: ProfileNotice) -> Self {
        Self::Profile(n)
    }
}

impl From<DeviceNotice> for Notice {
    fn from(n: DeviceNotice) -> Self {
        Self::Device(n)
    }
}
