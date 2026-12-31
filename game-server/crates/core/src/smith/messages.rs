//! Lời của Pháp sư: từ chối (`SmithError`), các dòng của báo giá (`SmithLine`) và câu kết quả (`SmithDone`). Câu:
//! `crates/i18n/locales/smith/vi.toml`.
//!
//! Báo giá và kết quả đi trong thân gói SmithQuote, SmithResult: core trả enum, server dịch từng dòng rồi nối bằng `\n`.
//! Tên món có cấp + (`plus_name`, "Nhẫn Trơn +3") và tên hệ lấy từ world.toml nên là chuỗi.

use strum::EnumIter;

use crate::action::{GameError, Msg};
use crate::gear::{Line, StatLower};
use crate::wallet::{amount_text, Currency};

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SmithError {
    NoSmith,
    ComeCloser {
        npc: String,
    },
    BadQty,
    NotEnoughQty,
    NotSuitable,
    NeedItemAndStones,
    NeedUpgraded,
    BagNoRoom,
    NeedTransmute,
    TransmuteSameKind,
    TransmuteTier,
    TransmuteMax {
        item: String,
        max: u8,
    },
    NeedFuseCount {
        min: u32,
        max: u32,
    },
    FuseRateTooLow {
        rate: u32,
    },
    FuseTooHigh,
    NoStoneItem,
    NoKim,
    /// `currency`: tên tiền (`names.currency.*`).
    NoCurrency {
        currency: Currency,
    },
    PlusMaxed {
        item: String,
        cap: u8,
    },
    /// Cánh tới trần theo cấp nhân vật: cấp `level` trở lên mới nâng quá +`cap`.
    PlusLevelCap {
        item: String,
        cap: u8,
        level: u16,
    },
    CharmTooLow {
        item: String,
        max: u8,
    },
    TooManyStones {
        max: u32,
    },
    /// Tự chọn đá: túi không có viên đá nào.
    NoStonesInBag,
    /// Cửa sổ Đổi hệ lúc trống [Đo CR1]; số Linh Châu theo `smith.reelement` (admin sửa được).
    ReelementPrompt {
        needs: ReelementNeeds,
    },
    ReelementNeed {
        item: String,
        element: String,
        need: u16,
    },
    /// Như `ReelementNeed`, món không hệ.
    ReelementNeedNoElement {
        item: String,
        need: u16,
    },
    AlreadyElement {
        item: String,
        element: String,
    },
    /// Đổi hệ: hai chồng Linh Châu khác loại.
    ReelementMixed,
    NeedItems {
        need: u16,
        item: String,
        have: u16,
    },
    /// Cửa sổ Ghép Nhẫn Luyện Ngục với `n` nhẫn đã đặt (`n` = 0 là lời lúc trống [Đo CR1]).
    RingPrompt {
        rate: u8,
        n: usize,
    },
    RingSameTier,
    RingWorn {
        item: String,
    },
    RingTop {
        item: String,
    },
    /// Cửa sổ Ghép bùa lúc trống.
    CharmPrompt {
        min: u32,
        max: u32,
    },
    /// Mới đặt 1 bùa: % theo từng số bùa đặt được.
    CharmNeedMore {
        item: String,
        rates: CharmRates,
    },
    CharmTooMany {
        max: u32,
    },
    CharmSameKind,
    CharmTop {
        item: String,
    },
    /// Admin tắt bậc ghép này.
    CharmClosed {
        item: String,
    },
    /// Cửa sổ Khai Linh lúc trống; `step`: % mỗi lần.
    OpenPrompt {
        cost: u16,
        pill: String,
        max: u8,
        step: u32,
    },
    /// `keep`: tên Định Linh Phù.
    WashPrompt {
        item: String,
        keep: String,
    },
    /// Cửa sổ Phóng sinh lúc trống, không trả lại gì.
    ReleasePrompt,
    ReleasePromptRefund {
        n: u16,
        item: String,
    },
    SpiritMaxed {
        pet: String,
        max: u8,
    },
    OpenNeedPill {
        pet: String,
        cost: u16,
        pill: String,
    },
    NeverOpened {
        pet: String,
    },
    WashNeedItem {
        pet: String,
        item: String,
    },
    /// Tẩy Linh có Định Linh Phù mà chưa chọn dòng giữ lại.
    WashChooseLine {
        item: String,
    },
    /// Cửa sổ Tẩy cánh, cải trang lúc trống.
    GearWashPrompt {
        wing_cost: u16,
        wing_item: String,
        costume_cost: u16,
        costume_item: String,
    },
    GearWashNeedItem {
        gear: String,
        cost: u16,
        item: String,
    },
    /// Đặt phù của loại kia (cánh với phù cải trang).
    GearWashWrongItem {
        gear: String,
        item: String,
    },
    /// Chuyển hoá: món đích đã đục lỗ hay nâng sao (docs/rules/smith.md#bảo-thạch).
    TransmuteTargetGems,
    /// Bảo thạch: chưa đặt trang bị.
    NeedGemGear,
    /// Đục lỗ, Nâng sao: chưa đặt búa / vật phẩm nâng sao vào ô (không tự lấy trong túi).
    PlaceItems {
        need: u16,
        item: String,
    },
    HolesFull {
        item: String,
        max: u8,
    },
    StarsFull {
        item: String,
        max: u8,
    },
    /// Khảm vào món chưa đục lỗ.
    NoHoles {
        item: String,
    },
    /// Mọi lỗ đã có đá ("không thể khảm thêm").
    HolesFilled,
    NeedGem,
    /// Tắt "cho khảm trùng loại" mà món đã có viên cùng loại.
    GemSameKind,
    /// Tháo ở lỗ trống.
    HoleEmpty,
    GemFuseCount {
        min: u32,
        max: u32,
    },
    GemFuseMixed,
    GemMaxLevel {
        max: u8,
    },
    GemCraftLevel {
        max: u8,
    },
    /// Giá app gửi khác giá theo luật hiện tại (admin vừa đổi số, app chưa nhận `GemRules` mới).
    GemPriceChanged,
}

impl Msg for SmithError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoSmith => "smith.no_smith",
            Self::ComeCloser { .. } => "smith.come_closer",
            Self::BadQty => "smith.bad_qty",
            Self::NotEnoughQty => "smith.not_enough_qty",
            Self::NotSuitable => "smith.not_suitable",
            Self::NeedItemAndStones => "smith.need_item_and_stones",
            Self::NeedUpgraded => "smith.need_upgraded",
            Self::BagNoRoom => "smith.bag_no_room",
            Self::NeedTransmute => "smith.need_transmute",
            Self::TransmuteSameKind => "smith.transmute_same_kind",
            Self::TransmuteTier => "smith.transmute_tier",
            Self::TransmuteMax { .. } => "smith.transmute_max",
            Self::NeedFuseCount { .. } => "smith.need_fuse_count",
            Self::FuseRateTooLow { .. } => "smith.fuse_rate_too_low",
            Self::FuseTooHigh => "smith.fuse_too_high",
            Self::NoStoneItem => "smith.no_stone_item",
            Self::NoKim => "smith.no_kim",
            Self::NoCurrency { .. } => "smith.no_currency",
            Self::PlusMaxed { .. } => "smith.plus_maxed",
            Self::PlusLevelCap { .. } => "smith.plus_level_cap",
            Self::CharmTooLow { .. } => "smith.charm_too_low",
            Self::TooManyStones { .. } => "smith.too_many_stones",
            Self::NoStonesInBag => "smith.no_stones_in_bag",
            Self::ReelementPrompt { .. } => "smith.pair.reelement_prompt",
            Self::ReelementNeed { .. } => "smith.pair.reelement_need",
            Self::ReelementNeedNoElement { .. } => "smith.pair.reelement_need_no_element",
            Self::AlreadyElement { .. } => "smith.pair.already_element",
            Self::ReelementMixed => "smith.pair.reelement_mixed",
            Self::NeedItems { .. } => "smith.need_items",
            Self::RingPrompt { .. } => "smith.pair.ring_prompt",
            Self::RingSameTier => "smith.pair.ring_same_tier",
            Self::RingWorn { .. } => "smith.pair.ring_worn",
            Self::RingTop { .. } => "smith.pair.ring_top",
            Self::CharmPrompt { .. } => "smith.charm.prompt",
            Self::CharmNeedMore { .. } => "smith.charm.need_more",
            Self::CharmTooMany { .. } => "smith.charm.too_many",
            Self::CharmSameKind => "smith.charm.same_kind",
            Self::CharmTop { .. } => "smith.charm.top",
            Self::CharmClosed { .. } => "smith.charm.closed",
            Self::OpenPrompt { .. } => "smith.spirit.open_prompt",
            Self::WashPrompt { .. } => "smith.spirit.wash_prompt",
            Self::ReleasePrompt => "smith.spirit.release_prompt",
            Self::ReleasePromptRefund { .. } => "smith.spirit.release_prompt_refund",
            Self::SpiritMaxed { .. } => "smith.spirit.maxed",
            Self::OpenNeedPill { .. } => "smith.spirit.open_need_pill",
            Self::NeverOpened { .. } => "smith.spirit.never_opened",
            Self::WashNeedItem { .. } => "smith.spirit.wash_need_item",
            Self::WashChooseLine { .. } => "smith.spirit.wash_choose_line",
            Self::GearWashPrompt { .. } => "smith.gear_wash.prompt",
            Self::GearWashNeedItem { .. } => "smith.gear_wash.need_item",
            Self::GearWashWrongItem { .. } => "smith.gear_wash.wrong_item",
            Self::TransmuteTargetGems => "smith.transmute_target_gems",
            Self::NeedGemGear => "smith.gem.need_gear",
            Self::PlaceItems { .. } => "smith.gem.place_items",
            Self::HolesFull { .. } => "smith.gem.holes_full",
            Self::StarsFull { .. } => "smith.gem.stars_full",
            Self::NoHoles { .. } => "smith.gem.no_holes",
            Self::HolesFilled => "smith.gem.holes_filled",
            Self::NeedGem => "smith.gem.need_gem",
            Self::GemSameKind => "smith.gem.same_kind",
            Self::HoleEmpty => "smith.gem.hole_empty",
            Self::GemFuseCount { .. } => "smith.gem.fuse_count",
            Self::GemFuseMixed => "smith.gem.fuse_mixed",
            Self::GemMaxLevel { .. } => "smith.gem.max_level",
            Self::GemCraftLevel { .. } => "smith.gem.craft_level",
            Self::GemPriceChanged => "smith.gem.price_changed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::ComeCloser { npc } => vec![("npc", npc.clone())],
            Self::TransmuteMax { item, max } | Self::CharmTooLow { item, max } => {
                vec![("item", item.clone()), ("max", max.to_string())]
            }
            Self::NeedFuseCount { min, max }
            | Self::CharmPrompt { min, max }
            | Self::GemFuseCount { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::FuseRateTooLow { rate } => vec![("rate", rate.to_string())],
            Self::NoCurrency { .. } | Self::ReelementPrompt { .. } => Vec::new(),
            Self::PlusMaxed { item, cap } => vec![("item", item.clone()), ("cap", cap.to_string())],
            Self::HolesFull { item, max } | Self::StarsFull { item, max } => {
                vec![("item", item.clone()), ("max", max.to_string())]
            }
            Self::NoHoles { item } => vec![("item", item.clone())],
            Self::PlaceItems { need, item } => {
                vec![("need", need.to_string()), ("item", item.clone())]
            }
            Self::GemMaxLevel { max } | Self::GemCraftLevel { max } => {
                vec![("max", max.to_string())]
            }
            Self::PlusLevelCap { item, cap, level } => vec![
                ("item", item.clone()),
                ("cap", cap.to_string()),
                ("level", level.to_string()),
            ],
            Self::TooManyStones { max } | Self::CharmTooMany { max } => {
                vec![("max", max.to_string())]
            }
            Self::ReelementNeed {
                item,
                element,
                need,
            } => vec![
                ("item", item.clone()),
                ("element", element.clone()),
                ("need", need.to_string()),
            ],
            Self::ReelementNeedNoElement { item, need } => {
                vec![("item", item.clone()), ("need", need.to_string())]
            }
            Self::AlreadyElement { item, element } => {
                vec![("item", item.clone()), ("element", element.clone())]
            }
            Self::NeedItems { need, item, have } => vec![
                ("need", need.to_string()),
                ("item", item.clone()),
                ("have", have.to_string()),
            ],
            Self::RingPrompt { rate, n } => vec![("rate", rate.to_string()), ("n", n.to_string())],
            Self::WashPrompt { item, keep } => vec![("item", item.clone()), ("keep", keep.clone())],
            Self::RingWorn { item }
            | Self::RingTop { item }
            | Self::CharmTop { item }
            | Self::CharmClosed { item }
            | Self::WashChooseLine { item } => vec![("item", item.clone())],
            Self::CharmNeedMore { item, .. } => vec![("item", item.clone())],
            Self::OpenPrompt {
                cost,
                pill,
                max,
                step,
            } => vec![
                ("cost", cost.to_string()),
                ("pill", pill.clone()),
                ("max", max.to_string()),
                ("step", step.to_string()),
            ],
            Self::ReleasePromptRefund { n, item } => {
                vec![("n", n.to_string()), ("item", item.clone())]
            }
            Self::SpiritMaxed { pet, max } => vec![("pet", pet.clone()), ("max", max.to_string())],
            Self::OpenNeedPill { pet, cost, pill } => vec![
                ("pet", pet.clone()),
                ("cost", cost.to_string()),
                ("pill", pill.clone()),
            ],
            Self::NeverOpened { pet } => vec![("pet", pet.clone())],
            Self::WashNeedItem { pet, item } => vec![("pet", pet.clone()), ("item", item.clone())],
            Self::GearWashPrompt {
                wing_cost,
                wing_item,
                costume_cost,
                costume_item,
            } => vec![
                ("wing_cost", wing_cost.to_string()),
                ("wing_item", wing_item.clone()),
                ("costume_cost", costume_cost.to_string()),
                ("costume_item", costume_item.clone()),
            ],
            Self::GearWashNeedItem { gear, cost, item } => vec![
                ("gear", gear.clone()),
                ("cost", cost.to_string()),
                ("item", item.clone()),
            ],
            Self::GearWashWrongItem { gear, item } => {
                vec![("gear", gear.clone()), ("item", item.clone())]
            }
            Self::NoSmith
            | Self::BadQty
            | Self::NotEnoughQty
            | Self::NotSuitable
            | Self::NeedItemAndStones
            | Self::NoStonesInBag
            | Self::NeedUpgraded
            | Self::BagNoRoom
            | Self::NeedTransmute
            | Self::TransmuteSameKind
            | Self::TransmuteTier
            | Self::FuseTooHigh
            | Self::NoStoneItem
            | Self::NoKim
            | Self::ReelementMixed
            | Self::RingSameTier
            | Self::CharmSameKind
            | Self::ReleasePrompt
            | Self::TransmuteTargetGems
            | Self::NeedGemGear
            | Self::HolesFilled
            | Self::NeedGem
            | Self::GemSameKind
            | Self::HoleEmpty
            | Self::GemFuseMixed
            | Self::GemPriceChanged => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::NoCurrency { currency } => vec![("currency", Box::new(*currency))],
            Self::ReelementPrompt { needs } => vec![("needs", Box::new(needs))],
            Self::CharmNeedMore { rates, .. } => vec![("rates", Box::new(rates))],
            _ => Vec::new(),
        }
    }
}

/// Số Linh Châu theo bậc trong lời lúc trống của Đổi hệ: "1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên".
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ReelementNeeds {
    Last {
        levels: String,
        need: u16,
    },
    More {
        levels: String,
        need: u16,
        rest: Box<ReelementNeeds>,
    },
}

impl Default for ReelementNeeds {
    fn default() -> Self {
        Self::Last {
            levels: String::new(),
            need: 0,
        }
    }
}

impl ReelementNeeds {
    /// `rows`: `(các bậc, số viên)` theo thứ tự bậc.
    pub fn new(rows: &[(Vec<u16>, u16)]) -> Self {
        let Some(((tiers, need), rest)) = rows.split_first() else {
            return Self::default();
        };
        let levels = tiers
            .iter()
            .map(u16::to_string)
            .collect::<Vec<_>>()
            .join(", ");
        if rest.is_empty() {
            Self::Last {
                levels,
                need: *need,
            }
        } else {
            Self::More {
                levels,
                need: *need,
                rest: Box::new(Self::new(rest)),
            }
        }
    }
}

impl Msg for ReelementNeeds {
    fn key(&self) -> &'static str {
        match self {
            Self::Last { .. } => "smith.pair.reelement_last",
            Self::More { .. } => "smith.pair.reelement_more",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        let (Self::Last { levels, need } | Self::More { levels, need, .. }) = self;
        vec![("levels", levels.clone()), ("need", need.to_string())]
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Last { .. } => Vec::new(),
            Self::More { rest, .. } => vec![("rest", Box::new(&**rest))],
        }
    }
}

/// % theo số bùa trong lời Ghép bùa: "2 bùa: 40%, 3 bùa: 60%, 4 bùa: 80%".
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CharmRates {
    Last {
        n: u32,
        rate: u8,
    },
    More {
        n: u32,
        rate: u8,
        rest: Box<CharmRates>,
    },
}

impl Default for CharmRates {
    fn default() -> Self {
        Self::Last { n: 0, rate: 0 }
    }
}

impl CharmRates {
    /// `rates`: % khi đặt `from`, `from + 1`… bùa.
    pub fn new(from: u32, rates: &[u8]) -> Self {
        match rates {
            [] => Self::default(),
            &[rate] => Self::Last { n: from, rate },
            &[rate, ref rest @ ..] => Self::More {
                n: from,
                rate,
                rest: Box::new(Self::new(from + 1, rest)),
            },
        }
    }
}

impl Msg for CharmRates {
    fn key(&self) -> &'static str {
        match self {
            Self::Last { .. } => "smith.charm.rate_last",
            Self::More { .. } => "smith.charm.rate_more",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        let (Self::Last { n, rate } | Self::More { n, rate, .. }) = self;
        vec![("n", n.to_string()), ("rate", rate.to_string())]
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Last { .. } => Vec::new(),
            Self::More { rest, .. } => vec![("rest", Box::new(&**rest))],
        }
    }
}

/// Các dòng chỉ số của một món trong lời Tẩy cánh, cải trang: "sinh lực +18%, sức tấn công +24%". `amount`: "18%" hay "270".
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum StatList {
    Empty,
    Last {
        stat: StatLower,
        amount: String,
    },
    More {
        stat: StatLower,
        amount: String,
        rest: Box<StatList>,
    },
}

impl Default for StatList {
    fn default() -> Self {
        Self::Empty
    }
}

impl StatList {
    pub fn new(lines: &[Line]) -> Self {
        let Some((l, rest)) = lines.split_first() else {
            return Self::Empty;
        };
        let stat = l.stat.lower();
        let amount = match l.stat.percent() {
            true => format!("{}%", l.total()),
            false => l.total().to_string(),
        };
        if rest.is_empty() {
            Self::Last { stat, amount }
        } else {
            Self::More {
                stat,
                amount,
                rest: Box::new(Self::new(rest)),
            }
        }
    }
}

impl Msg for StatList {
    fn key(&self) -> &'static str {
        match self {
            Self::Empty => "smith.gear_wash.stat_none",
            Self::Last { .. } => "smith.gear_wash.stat_last",
            Self::More { .. } => "smith.gear_wash.stat_more",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Empty => Vec::new(),
            Self::Last { amount, .. } | Self::More { amount, .. } => {
                vec![("amount", amount.clone())]
            }
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Empty => Vec::new(),
            Self::Last { stat, .. } => vec![("stat", Box::new(*stat))],
            Self::More { stat, rest, .. } => {
                vec![("stat", Box::new(*stat)), ("rest", Box::new(&**rest))]
            }
        }
    }
}

/// `(số lượng, tên)` thành "3 Đá cấp 1, 1 Đá cấp 4" (game gốc có dấu phẩy cả sau món cuối, project bỏ).
fn list_text(items: &[(u16, String)]) -> String {
    items
        .iter()
        .map(|(n, name)| format!("{n} {name}"))
        .collect::<Vec<_>>()
        .join(", ")
}

/// Một dòng của báo giá (gói SmithQuote).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SmithLine {
    /// `currency`: tên tiền (`names.currency.*`).
    Fee {
        fee: u64,
        currency: Currency,
    },
    Kim {
        kim: u64,
    },
    Rate {
        rate: u32,
    },
    FailTo {
        plus: u8,
    },
    /// Thất bại không tụt (dưới +4): chỉ mất đá.
    FailKeep {
        plus: u8,
    },
    /// Thất bại giữ cấp nhờ bùa bảo vệ.
    CharmKeep {
        plus: u8,
    },
    /// Có bùa bảo vệ mà ở cấp này thất bại vốn không tụt: bùa vẫn bị dùng.
    CharmUnused {
        plus: u8,
    },
    FuseTarget {
        level: u8,
    },
    FuseTargetLocked {
        level: u8,
    },
    /// `items`: `(số lượng, tên)` các món nhận được.
    Received {
        items: Vec<(u16, String)>,
    },
    /// `source_tier`, `target_tier`: bậc viết số La Mã (`tier_name`).
    Transmute {
        source: String,
        source_tier: String,
        target: String,
        target_tier: String,
        item: String,
        max: u8,
        plus: u8,
        source_item: String,
    },
    Reelement {
        item: String,
        from: String,
        to: String,
    },
    /// Như `Reelement`, món đang không hệ.
    ReelementFromNone {
        item: String,
        to: String,
    },
    /// "Lôi Linh Châu: 5/1": số đang đặt / số cần.
    ItemCount {
        item: String,
        have: u16,
        need: u16,
    },
    ReelementLockedNote,
    RingResult {
        item: String,
    },
    RingResultLocked {
        item: String,
    },
    CharmResult {
        item: String,
    },
    CharmResultLocked {
        item: String,
    },
    /// Bùa ra khoá theo tỉ lệ `lock` (phần vạn).
    CharmResultMaybeLocked {
        item: String,
        lock: u16,
    },
    /// Ghép bùa thất bại: mất `lost` bùa, còn lại `kept`.
    CharmFail {
        lost: u32,
        kept: u32,
    },
    OpenHeader {
        pet: String,
    },
    OpenStep {
        level: u8,
        next: u8,
        pct: u32,
    },
    PetLockedNote {
        item: String,
    },
    WashHeader {
        pet: String,
    },
    WashStep {
        level: u8,
    },
    /// Tẩy Linh giữ dòng `stat` `pct`%: thú về +`level`.
    WashKeepStep {
        stat: StatLower,
        pct: u32,
        level: u8,
    },
    /// Một lựa chọn của hộp chọn dòng giữ lại (`Quote::choices`).
    KeepChoice {
        stat: StatLower,
        pct: u32,
        level: u8,
    },
    ReleaseHeader {
        pet: String,
    },
    ReleaseGone,
    ReleaseBack {
        qty: u16,
        item: String,
    },
    ReleaseNothing,
    GearWashHeader {
        gear: String,
    },
    /// Các dòng đang có, sắp mất.
    GearWashNow {
        stats: StatList,
    },
    /// Giữ nguyên +`plus`.
    GearWashStep {
        plus: u8,
    },
    /// Dùng phù khoá thì món khoá giao dịch.
    GearLockedNote {
        item: String,
    },
    /// Bảo thạch: lỗ thứ `hole` cần `need` `item`.
    DrillHole {
        hole: u8,
        need: u16,
        item: String,
    },
    /// Lên `star` sao: `need` `item`; món cộng tổng `pct`% chỉ số.
    StarStep {
        star: u8,
        need: u16,
        item: String,
        pct: u32,
    },
    /// Khảm viên `gem` cấp `level` vào lỗ `hole` (từ 1), cộng `value` `stat`.
    InlayGem {
        gem: String,
        level: u8,
        hole: u8,
        stat: StatLower,
        value: u32,
    },
    UnsocketGem {
        gem: String,
        level: u8,
        hole: u8,
    },
    GemCraft {
        level: u8,
        blood: u16,
        blood_item: String,
        gold: u16,
        gold_item: String,
    },
    GemFuse {
        n: u32,
        gem: String,
        level: u8,
        next: u8,
    },
    /// Có nguyên liệu khoá: bảo thạch ra khoá.
    GemLockedResult,
    /// Món chưa khoá sẽ khoá giao dịch sau khi làm.
    GemGearLocks {
        item: String,
    },
}

impl Msg for SmithLine {
    fn key(&self) -> &'static str {
        match self {
            Self::Fee { .. } => "smith.line.fee",
            Self::Kim { .. } => "smith.line.kim",
            Self::Rate { .. } => "smith.line.rate",
            Self::FailTo { .. } => "smith.line.fail_to",
            Self::FailKeep { .. } => "smith.line.fail_keep",
            Self::CharmKeep { .. } => "smith.line.charm_keep",
            Self::CharmUnused { .. } => "smith.line.charm_unused",
            Self::FuseTarget { .. } => "smith.line.fuse_target",
            Self::FuseTargetLocked { .. } => "smith.line.fuse_target_locked",
            Self::Received { .. } => "smith.line.received",
            Self::Transmute { .. } => "smith.line.transmute",
            Self::Reelement { .. } => "smith.line.reelement",
            Self::ReelementFromNone { .. } => "smith.line.reelement_from_none",
            Self::ItemCount { .. } => "smith.line.item_count",
            Self::ReelementLockedNote => "smith.line.reelement_locked_note",
            Self::RingResult { .. } => "smith.line.ring_result",
            Self::RingResultLocked { .. } => "smith.line.ring_result_locked",
            Self::CharmResult { .. } => "smith.line.charm_result",
            Self::CharmResultLocked { .. } => "smith.line.charm_result_locked",
            Self::CharmResultMaybeLocked { .. } => "smith.line.charm_result_maybe_locked",
            Self::CharmFail { .. } => "smith.line.charm_fail",
            Self::OpenHeader { .. } => "smith.line.open_header",
            Self::OpenStep { .. } => "smith.line.open_step",
            Self::PetLockedNote { .. } => "smith.line.pet_locked_note",
            Self::WashHeader { .. } => "smith.line.wash_header",
            Self::WashStep { .. } => "smith.line.wash_step",
            Self::WashKeepStep { .. } => "smith.line.wash_keep_step",
            Self::KeepChoice { .. } => "smith.line.keep_choice",
            Self::ReleaseHeader { .. } => "smith.line.release_header",
            Self::ReleaseGone => "smith.line.release_gone",
            Self::ReleaseBack { .. } => "smith.line.release_back",
            Self::ReleaseNothing => "smith.line.release_nothing",
            Self::GearWashHeader { .. } => "smith.line.gear_wash_header",
            Self::GearWashNow { .. } => "smith.line.gear_wash_now",
            Self::GearWashStep { .. } => "smith.line.gear_wash_step",
            Self::GearLockedNote { .. } => "smith.line.gear_locked_note",
            Self::DrillHole { .. } => "smith.gem.line_drill",
            Self::StarStep { .. } => "smith.gem.line_star",
            Self::InlayGem { .. } => "smith.gem.line_inlay",
            Self::UnsocketGem { .. } => "smith.gem.line_unsocket",
            Self::GemCraft { .. } => "smith.gem.line_craft",
            Self::GemFuse { .. } => "smith.gem.line_fuse",
            Self::GemLockedResult => "smith.gem.line_locked_result",
            Self::GemGearLocks { .. } => "smith.gem.line_gear_locks",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Fee { fee, .. } => {
                vec![("fee", amount_text(*fee))]
            }
            Self::Kim { kim } => vec![("kim", kim.to_string())],
            Self::Rate { rate } => vec![("rate", rate.to_string())],
            Self::FailTo { plus }
            | Self::FailKeep { plus }
            | Self::CharmKeep { plus }
            | Self::CharmUnused { plus } => {
                vec![("plus", plus.to_string())]
            }
            Self::FuseTarget { level } | Self::FuseTargetLocked { level } => {
                vec![("level", level.to_string())]
            }
            Self::Received { items } => vec![("items", list_text(items))],
            Self::Transmute {
                source,
                source_tier,
                target,
                target_tier,
                item,
                max,
                plus,
                source_item,
            } => vec![
                ("source", source.clone()),
                ("source_tier", source_tier.clone()),
                ("target", target.clone()),
                ("target_tier", target_tier.clone()),
                ("item", item.clone()),
                ("max", max.to_string()),
                ("plus", plus.to_string()),
                ("source_item", source_item.clone()),
            ],
            Self::Reelement { item, from, to } => vec![
                ("item", item.clone()),
                ("from", from.clone()),
                ("to", to.clone()),
            ],
            Self::ReelementFromNone { item, to } => {
                vec![("item", item.clone()), ("to", to.clone())]
            }
            Self::ItemCount { item, have, need } => vec![
                ("item", item.clone()),
                ("have", have.to_string()),
                ("need", need.to_string()),
            ],
            Self::RingResult { item }
            | Self::RingResultLocked { item }
            | Self::CharmResult { item }
            | Self::CharmResultLocked { item }
            | Self::PetLockedNote { item }
            | Self::GearLockedNote { item }
            | Self::GemGearLocks { item } => vec![("item", item.clone())],
            Self::DrillHole { hole, need, item } => vec![
                ("hole", hole.to_string()),
                ("need", need.to_string()),
                ("item", item.clone()),
            ],
            Self::StarStep {
                star,
                need,
                item,
                pct,
            } => vec![
                ("star", star.to_string()),
                ("need", need.to_string()),
                ("item", item.clone()),
                ("pct", pct.to_string()),
            ],
            Self::InlayGem {
                gem,
                level,
                hole,
                value,
                ..
            } => vec![
                ("gem", gem.clone()),
                ("level", level.to_string()),
                ("hole", hole.to_string()),
                ("value", value.to_string()),
            ],
            Self::UnsocketGem { gem, level, hole } => vec![
                ("gem", gem.clone()),
                ("level", level.to_string()),
                ("hole", hole.to_string()),
            ],
            Self::GemCraft {
                level,
                blood,
                blood_item,
                gold,
                gold_item,
            } => vec![
                ("level", level.to_string()),
                ("blood", blood.to_string()),
                ("blood_item", blood_item.clone()),
                ("gold", gold.to_string()),
                ("gold_item", gold_item.clone()),
            ],
            Self::GemFuse {
                n,
                gem,
                level,
                next,
            } => vec![
                ("n", n.to_string()),
                ("gem", gem.clone()),
                ("level", level.to_string()),
                ("next", next.to_string()),
            ],
            Self::OpenHeader { pet } | Self::WashHeader { pet } | Self::ReleaseHeader { pet } => {
                vec![("pet", pet.clone())]
            }
            Self::CharmResultMaybeLocked { item, lock } => {
                vec![("item", item.clone()), ("pct", percent(*lock))]
            }
            Self::CharmFail { lost, kept } => {
                vec![("lost", lost.to_string()), ("kept", kept.to_string())]
            }
            Self::OpenStep { level, next, pct } => vec![
                ("level", level.to_string()),
                ("next", next.to_string()),
                ("pct", pct.to_string()),
            ],
            Self::WashStep { level } => vec![("level", level.to_string())],
            Self::WashKeepStep { pct, level, .. } | Self::KeepChoice { pct, level, .. } => {
                vec![("pct", pct.to_string()), ("level", level.to_string())]
            }
            Self::ReleaseBack { qty, item } => {
                vec![("qty", qty.to_string()), ("item", item.clone())]
            }
            Self::GearWashHeader { gear } => vec![("gear", gear.clone())],
            Self::GearWashStep { plus } => vec![("plus", plus.to_string())],
            Self::ReelementLockedNote
            | Self::ReleaseGone
            | Self::ReleaseNothing
            | Self::GemLockedResult
            | Self::GearWashNow { .. } => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Fee { currency, .. } => vec![("currency", Box::new(*currency))],
            Self::GearWashNow { stats } => vec![("stats", Box::new(stats))],
            Self::WashKeepStep { stat, .. }
            | Self::KeepChoice { stat, .. }
            | Self::InlayGem { stat, .. } => {
                vec![("stat", Box::new(*stat))]
            }
            _ => Vec::new(),
        }
    }
}

/// Phần vạn thành số phần trăm kiểu Việt, bỏ số 0 thừa: 3000 → "30", 3333 → "33,33".
fn percent(per_10k: u16) -> String {
    let (whole, part) = (per_10k / 100, per_10k % 100);
    if part == 0 {
        return whole.to_string();
    }
    format!("{whole},{part:02}")
        .trim_end_matches('0')
        .to_string()
}

/// Câu kết quả (gói SmithResult).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SmithDone {
    UpgradeOk {
        item: String,
        plus: u8,
    },
    /// `item`: tên kèm cấp + sau khi lùi.
    UpgradeFail {
        item: String,
    },
    UpgradeFailCharm {
        item: String,
    },
    FuseOk {
        item: String,
    },
    /// `kept`: tên viên ở lại ô cũ.
    FuseFail {
        lost: u32,
        kept: String,
    },
    Split {
        items: Vec<(u16, String)>,
    },
    Transmute {
        target: String,
        source: String,
    },
    Reelement {
        item: String,
        element: String,
    },
    RingOk {
        item: String,
    },
    RingFail {
        item: String,
    },
    CharmOk {
        item: String,
    },
    CharmFail {
        lost: u32,
        item: String,
    },
    /// `stat`: tên chỉ số viết thường chữ đầu (`Stat::lower`).
    SpiritOpen {
        pet: String,
        pct: u32,
        stat: StatLower,
    },
    SpiritWash {
        pet: String,
    },
    /// Tẩy Linh giữ một dòng bằng Định Linh Phù; `pet`: tên kèm cấp + mới.
    SpiritWashKeep {
        pet: String,
        pct: u32,
        stat: StatLower,
    },
    SpiritRelease {
        pet: String,
    },
    /// `gear`: tên kèm cấp +; `stats`: các dòng mới.
    GearWash {
        gear: String,
        stats: StatList,
    },
    /// Bảo thạch; `item`: tên kèm cấp +.
    Drilled {
        item: String,
        hole: u8,
    },
    StarUp {
        item: String,
        stars: u8,
    },
    Inlaid {
        item: String,
        gem: String,
        level: u8,
    },
    Unsocketed {
        item: String,
        gem: String,
        level: u8,
    },
    GemCrafted {
        gem: String,
        level: u8,
    },
    GemFuseOk {
        gem: String,
        level: u8,
    },
    /// Mất `lost` viên, còn lại một viên `gem` cấp `level`.
    GemFuseFail {
        lost: u32,
        gem: String,
        level: u8,
    },
}

impl Msg for SmithDone {
    fn key(&self) -> &'static str {
        match self {
            Self::UpgradeOk { .. } => "smith.done.upgrade_ok",
            Self::UpgradeFail { .. } => "smith.done.upgrade_fail",
            Self::UpgradeFailCharm { .. } => "smith.done.upgrade_fail_charm",
            Self::FuseOk { .. } => "smith.done.fuse_ok",
            Self::FuseFail { .. } => "smith.done.fuse_fail",
            Self::Split { .. } => "smith.done.split",
            Self::Transmute { .. } => "smith.done.transmute",
            Self::Reelement { .. } => "smith.done.reelement",
            Self::RingOk { .. } => "smith.done.ring_ok",
            Self::RingFail { .. } => "smith.done.ring_fail",
            Self::CharmOk { .. } => "smith.done.charm_ok",
            Self::CharmFail { .. } => "smith.done.charm_fail",
            Self::SpiritOpen { .. } => "smith.done.spirit_open",
            Self::SpiritWash { .. } => "smith.done.spirit_wash",
            Self::SpiritWashKeep { .. } => "smith.done.spirit_wash_keep",
            Self::SpiritRelease { .. } => "smith.done.spirit_release",
            Self::GearWash { .. } => "smith.done.gear_wash",
            Self::Drilled { .. } => "smith.gem.done_drill",
            Self::StarUp { .. } => "smith.gem.done_star",
            Self::Inlaid { .. } => "smith.gem.done_inlay",
            Self::Unsocketed { .. } => "smith.gem.done_unsocket",
            Self::GemCrafted { .. } => "smith.gem.done_craft",
            Self::GemFuseOk { .. } => "smith.gem.done_fuse_ok",
            Self::GemFuseFail { .. } => "smith.gem.done_fuse_fail",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::UpgradeOk { item, plus } => {
                vec![("item", item.clone()), ("plus", plus.to_string())]
            }
            Self::UpgradeFail { item }
            | Self::UpgradeFailCharm { item }
            | Self::FuseOk { item }
            | Self::RingOk { item }
            | Self::RingFail { item }
            | Self::CharmOk { item } => vec![("item", item.clone())],
            Self::CharmFail { lost, item } => {
                vec![("lost", lost.to_string()), ("item", item.clone())]
            }
            Self::FuseFail { lost, kept } => {
                vec![("lost", lost.to_string()), ("kept", kept.clone())]
            }
            Self::Split { items } => vec![("items", list_text(items))],
            Self::Transmute { target, source } => {
                vec![("target", target.clone()), ("source", source.clone())]
            }
            Self::Reelement { item, element } => {
                vec![("item", item.clone()), ("element", element.clone())]
            }
            Self::SpiritOpen { pet, pct, .. } | Self::SpiritWashKeep { pet, pct, .. } => {
                vec![("pet", pet.clone()), ("pct", pct.to_string())]
            }
            Self::SpiritWash { pet } | Self::SpiritRelease { pet } => vec![("pet", pet.clone())],
            Self::GearWash { gear, .. } => vec![("gear", gear.clone())],
            Self::Drilled { item, hole } => {
                vec![("item", item.clone()), ("hole", hole.to_string())]
            }
            Self::StarUp { item, stars } => {
                vec![("item", item.clone()), ("stars", stars.to_string())]
            }
            Self::Inlaid { item, gem, level } | Self::Unsocketed { item, gem, level } => vec![
                ("item", item.clone()),
                ("gem", gem.clone()),
                ("level", level.to_string()),
            ],
            Self::GemCrafted { gem, level } | Self::GemFuseOk { gem, level } => {
                vec![("gem", gem.clone()), ("level", level.to_string())]
            }
            Self::GemFuseFail { lost, gem, level } => vec![
                ("lost", lost.to_string()),
                ("gem", gem.clone()),
                ("level", level.to_string()),
            ],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::GearWash { stats, .. } => vec![("stats", Box::new(stats))],
            Self::SpiritOpen { stat, .. } | Self::SpiritWashKeep { stat, .. } => {
                vec![("stat", Box::new(*stat))]
            }
            _ => Vec::new(),
        }
    }
}

/// Một dòng của báo giá: dòng của Pháp sư hay lời từ chối (kể cả lỗi của nghiệp vụ chưa chuyển, như ví tiền).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum QuoteLine {
    Smith(SmithLine),
    Game(GameError),
}

impl Msg for QuoteLine {
    fn key(&self) -> &'static str {
        match self {
            Self::Smith(l) => l.key(),
            Self::Game(e) => e.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Smith(l) => l.args(),
            Self::Game(e) => e.args(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Smith(l) => l.nested(),
            Self::Game(e) => e.nested(),
        }
    }
}

impl From<SmithLine> for QuoteLine {
    fn from(l: SmithLine) -> Self {
        Self::Smith(l)
    }
}

impl From<GameError> for QuoteLine {
    fn from(e: GameError) -> Self {
        Self::Game(e)
    }
}

impl From<SmithError> for QuoteLine {
    fn from(e: SmithError) -> Self {
        Self::Game(e.into())
    }
}
