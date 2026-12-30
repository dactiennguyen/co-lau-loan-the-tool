//! Lịch sử đập, mở (docs/rules/admin.md#lịch-sử-đập-mở): mỗi việc ở Pháp sư (Nâng cấp, Luyện đá, Tách đá, Chuyển hoá,
//! Đổi hệ, Ghép Nhẫn, Ghép bùa, Khai Linh, Tẩy Linh, Phóng sinh, Tẩy cánh / cải trang), đập trứng / mở rương, Chế tạo, Lật hình là **một** dòng: món
//! làm, cấp + trước và sau, kết quả, tỉ lệ thật đã dùng, số bốc, tiền và món đã tốn, món nhận được. Hàm luật của từng
//! nghiệp vụ dựng dòng này từ chính số nó đã tính (không tính lại ở server); server chỉ ghi khi việc đã làm xong.

use serde::{Deserialize, Serialize};
use strum::EnumIter;

use crate::action::Msg;
use crate::items::Grant;
use crate::model::{BagItem, Gems, Term};
use crate::wallet::Currency;

/// Loại việc. Database lưu `code()` (chữ ngắn, không đổi); tên hiển thị ở `admin.text.action_kind.*`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum ActionKind {
    /// Pháp sư → Nâng cấp (cường hoá +N).
    Upgrade,
    /// Pháp sư → Luyện đá.
    Fuse,
    /// Pháp sư → Tách đá.
    Split,
    /// Pháp sư → Chuyển hoá (dời cấp + sang món khác).
    Transmute,
    /// Trang bị → Đổi hệ trang bị.
    Reelement,
    /// Chế tạo → Ghép Nhẫn Luyện Ngục.
    RingMerge,
    /// Pháp sư → Ghép bùa.
    CharmMerge,
    /// Linh thú → Khai Linh.
    SpiritOpen,
    /// Linh thú → Tẩy Linh.
    SpiritWash,
    /// Linh thú → Phóng sinh.
    SpiritRelease,
    /// Linh thú & cánh → Tẩy cánh, cải trang.
    GearWash,
    /// Đập trứng, mở rương (OpenItem hay UseItem).
    Open,
    /// Chế tạo ở Pháp sư.
    Craft,
    /// Lật hình may mắn (một lần bấm, Lật x10 là một dòng).
    Lucky,
    /// Pháp sư → Bảo thạch → Đục lỗ.
    Drill,
    /// Pháp sư → Bảo thạch → Nâng sao.
    StarUp,
    /// Pháp sư → Bảo thạch → Khảm bảo thạch.
    Inlay,
    /// Pháp sư → Bảo thạch → Tháo bảo thạch.
    Unsocket,
    /// Pháp sư → Bảo thạch → Chế Tạo Bảo Thạch.
    GemCraft,
    /// Pháp sư → Bảo thạch → Dung hợp bảo thạch.
    GemFuse,
}

impl ActionKind {
    pub fn code(self) -> &'static str {
        match self {
            Self::Upgrade => "upgrade",
            Self::Fuse => "fuse",
            Self::Split => "split",
            Self::Transmute => "transmute",
            Self::Reelement => "reelement",
            Self::RingMerge => "ring_merge",
            Self::CharmMerge => "charm_merge",
            Self::SpiritOpen => "spirit_open",
            Self::SpiritWash => "spirit_wash",
            Self::SpiritRelease => "spirit_release",
            Self::GearWash => "gear_wash",
            Self::Open => "open",
            Self::Craft => "craft",
            Self::Lucky => "lucky",
            Self::Drill => "drill",
            Self::StarUp => "star_up",
            Self::Inlay => "inlay",
            Self::Unsocket => "unsocket",
            Self::GemCraft => "gem_craft",
            Self::GemFuse => "gem_fuse",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        Self::all().find(|k| k.code() == s)
    }

    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    /// Thống kê tách theo cấp + đích (chỉ Nâng cấp: tỉ lệ đổi theo cấp).
    pub fn by_plus(self) -> bool {
        self == Self::Upgrade
    }
}

impl Msg for ActionKind {
    fn key(&self) -> &'static str {
        match self {
            Self::Upgrade => "admin.text.action_kind.upgrade",
            Self::Fuse => "admin.text.action_kind.fuse",
            Self::Split => "admin.text.action_kind.split",
            Self::Transmute => "admin.text.action_kind.transmute",
            Self::Reelement => "admin.text.action_kind.reelement",
            Self::RingMerge => "admin.text.action_kind.ring_merge",
            Self::CharmMerge => "admin.text.action_kind.charm_merge",
            Self::SpiritOpen => "admin.text.action_kind.spirit_open",
            Self::SpiritWash => "admin.text.action_kind.spirit_wash",
            Self::SpiritRelease => "admin.text.action_kind.spirit_release",
            Self::GearWash => "admin.text.action_kind.gear_wash",
            Self::Open => "admin.text.action_kind.open",
            Self::Craft => "admin.text.action_kind.craft",
            Self::Lucky => "admin.text.action_kind.lucky",
            Self::Drill => "admin.text.action_kind.drill",
            Self::StarUp => "admin.text.action_kind.star_up",
            Self::Inlay => "admin.text.action_kind.inlay",
            Self::Unsocket => "admin.text.action_kind.unsocket",
            Self::GemCraft => "admin.text.action_kind.gem_craft",
            Self::GemFuse => "admin.text.action_kind.gem_fuse",
        }
    }
}

/// Kết quả có thật trong luật: thành công; thất bại giữ cấp (Bùa bảo vệ, cấp dưới +4, mốc +4/+8/+12/+14/+16; Luyện đá mất
/// đá trừ một viên; Ghép Nhẫn mất một nhẫn; Chế tạo mất nguyên liệu); thất bại tụt cấp (Nâng cấp không Bùa từ trên mốc
/// về mốc, `smith::fail_level`). Không có kết quả vỡ món: luật không huỷ trang bị khi đập hỏng.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum ActionResult {
    Success,
    Failed,
    Downgraded,
}

impl ActionResult {
    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Success => "success",
            Self::Failed => "fail",
            Self::Downgraded => "downgrade",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        <Self as strum::IntoEnumIterator>::iter().find(|k| k.code() == s)
    }

    /// Thất bại mà cấp + sau thấp hơn trước là tụt cấp.
    pub fn of(success: bool, plus_before: u8, plus_after: u8) -> Self {
        match (success, plus_after < plus_before) {
            (true, _) => Self::Success,
            (false, true) => Self::Downgraded,
            (false, false) => Self::Failed,
        }
    }
}

impl Msg for ActionResult {
    fn key(&self) -> &'static str {
        match self {
            Self::Success => "admin.text.action_result.success",
            Self::Failed => "admin.text.action_result.fail",
            Self::Downgraded => "admin.text.action_result.downgrade",
        }
    }
}

/// Một món đã tốn hay nhận được; tiền nhận (quà Xu của trứng, Lật hình) là món 40, 42. `roll`, `element`, `locked` để hoàn
/// lại đúng món đó (docs/rules/admin.md#hoàn-đồ); JSON bỏ trường khi là mặc định (0, 0, khoá), nên dòng cũ đọc lại như món
/// khoá không hệ.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub struct ActionItem {
    pub item: u32,
    pub qty: u32,
    #[serde(default)]
    pub plus: u8,
    #[serde(default)]
    pub quality: u8,
    #[serde(default, skip_serializing_if = "is_zero_u64")]
    pub roll: u64,
    #[serde(default, skip_serializing_if = "is_zero_u8")]
    pub element: u8,
    #[serde(default = "yes", skip_serializing_if = "is_true")]
    pub locked: bool,
    /// Hạn dùng (cải trang).
    #[serde(default, skip_serializing_if = "is_forever")]
    pub term: Term,
    /// Lỗ, bảo thạch, sao (docs/rules/smith.md#bảo-thạch).
    #[serde(default, skip_serializing_if = "Gems::is_none")]
    pub gems: Gems,
}

fn is_forever(t: &Term) -> bool {
    *t == Term::Forever
}

fn is_zero_u64(v: &u64) -> bool {
    *v == 0
}

fn is_zero_u8(v: &u8) -> bool {
    *v == 0
}

fn is_true(v: &bool) -> bool {
    *v
}

fn yes() -> bool {
    true
}

impl Default for ActionItem {
    fn default() -> Self {
        Self {
            item: 0,
            qty: 0,
            plus: 0,
            quality: 0,
            roll: 0,
            element: 0,
            locked: true,
            term: Term::Forever,
            gems: Gems::NONE,
        }
    }
}

impl ActionItem {
    pub fn of_bag(b: &BagItem, qty: u16) -> Self {
        Self {
            item: b.item_id,
            qty: qty as u32,
            plus: b.plus,
            quality: b.quality,
            roll: b.roll,
            element: b.element,
            locked: b.locked,
            term: b.term,
            gems: b.gems,
        }
    }

    pub fn of_grant(g: &Grant) -> Self {
        Self {
            item: g.item_id,
            qty: g.qty as u32,
            plus: g.plus,
            quality: g.quality,
            roll: g.roll,
            element: g.element,
            locked: g.locked,
            term: g.term,
            gems: g.gems,
        }
    }

    pub fn plain(item: u32, qty: u32) -> Self {
        Self {
            item,
            qty,
            ..Default::default()
        }
    }
}

/// Tiền đã trả cho một việc.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Spent {
    pub xu: u64,
    pub kim: u64,
}

impl Spent {
    pub fn of(cur: Currency, amount: u64) -> Self {
        let mut s = Self::default();
        match cur {
            Currency::Xu => s.xu = amount,
            Currency::Kim => s.kim = amount,
        }
        s
    }
}

/// Một dòng của Lịch sử đập, mở.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Action {
    pub kind: ActionKind,
    pub result: ActionResult,
    /// Món làm: trang bị nâng, tách, đổi hệ; viên đá muốn luyện ra; nhẫn ghép; thú; trứng / rương; món chế ra (công
    /// thức ra trang bị ngẫu nhiên mà thất bại: 0); vé Lật hình.
    pub item: u32,
    /// Ô túi của món làm (mọi việc ở đây chỉ nhận món trong túi, không có món đang mặc).
    pub slot: Option<u8>,
    pub quality: u8,
    /// Mã bốc chỉ số và cờ khoá của món làm lúc trước (hoàn món về cấp + trước khi tụt, docs/rules/admin.md#hoàn-đồ).
    pub item_roll: u64,
    pub item_locked: bool,
    pub item_term: Term,
    /// Lỗ, bảo thạch, sao của món làm lúc trước (cột `item_gems`).
    pub item_gems: Gems,
    pub element_before: u8,
    pub element_after: u8,
    pub plus_before: u8,
    pub plus_after: u8,
    /// % thành công thật đã dùng (sau Cẩn thận…); `None`: việc không bốc tỉ lệ (mở, Lật hình).
    pub rate: Option<u32>,
    /// Số đã bốc 0..100 (thành công khi nhỏ hơn `rate`, `rate` ≥ 100 luôn thành công).
    pub roll: Option<u32>,
    pub spent: Spent,
    /// Món đã tốn (đá, Bùa, cuộn, nguyên liệu, nhẫn mất, thú phóng sinh…).
    pub materials: Vec<ActionItem>,
    /// Món nhận được.
    pub received: Vec<ActionItem>,
    /// Mã công thức (Chế tạo).
    pub recipe: Option<u16>,
}

impl Action {
    /// Dòng thành công cho món `b` (cấp +, hệ, phẩm chất trước = sau); hàm luật sửa phần đổi.
    pub fn on(kind: ActionKind, b: &BagItem) -> Self {
        Self {
            item: b.item_id,
            slot: Some(b.slot),
            quality: b.quality,
            item_roll: b.roll,
            item_locked: b.locked,
            item_term: b.term,
            item_gems: b.gems,
            element_before: b.element,
            element_after: b.element,
            plus_before: b.plus,
            plus_after: b.plus,
            ..Self::new(kind, b.item_id)
        }
    }

    /// Dòng thành công cho món `item` không ở ô nào.
    pub fn new(kind: ActionKind, item: u32) -> Self {
        Self {
            kind,
            result: ActionResult::Success,
            item,
            slot: None,
            quality: 0,
            item_roll: 0,
            item_locked: true,
            item_term: Term::Forever,
            item_gems: Gems::NONE,
            element_before: 0,
            element_after: 0,
            plus_before: 0,
            plus_after: 0,
            rate: None,
            roll: None,
            spent: Spent::default(),
            materials: Vec::new(),
            received: Vec::new(),
            recipe: None,
        }
    }
}
