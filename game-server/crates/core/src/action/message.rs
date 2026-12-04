use crate::activity::ActivityNotice;
use crate::daily::DailyNotice;
use crate::inventory::InventoryNotice;
use crate::lucky::LuckyNotice;
use crate::quests::QuestNotice;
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
    /// Câu ghép sẵn của nghiệp vụ chưa chuyển sang enum.
    Text(String),
    Daily(DailyNotice),
    Welfare(WelfareNotice),
    Activity(ActivityNotice),
    Lucky(LuckyNotice),
    Quest(QuestNotice),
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
            Self::Text(_) => TEXT_KEY,
            Self::Daily(n) => n.key(),
            Self::Welfare(n) => n.key(),
            Self::Activity(n) => n.key(),
            Self::Lucky(n) => n.key(),
            Self::Quest(n) => n.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Inventory(n) => n.args(),
            Self::Text(s) => vec![("text", s.clone())],
            Self::Daily(n) => n.args(),
            Self::Welfare(n) => n.args(),
            Self::Activity(n) => n.args(),
            Self::Lucky(n) => n.args(),
            Self::Quest(n) => n.args(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Welfare(n) => n.nested(),
            Self::Lucky(n) => n.nested(),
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
