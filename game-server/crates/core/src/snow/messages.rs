//! Lời của Sự kiện Noel. Câu: `crates/i18n/locales/snow/vi.toml`. Nhận quà mốc dùng chung lời của Phúc lợi (`WelfareNotice`).

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::amount_text;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SnowError {
    /// Ngoài đợt, hay việc chỉ làm được khi đợt đang diễn ra (nhận, mua Hoa Tuyết).
    Closed,
    NoRecipe,
    /// Thiếu nguyên liệu: cần `need`, có `have`.
    Lack {
        item: String,
        need: u32,
        have: u32,
    },
    /// Quá số hộp `item` chế được trong cả đợt: đã chế `have` trên `max`.
    CraftLimit {
        item: String,
        have: u32,
        max: u32,
    },
    NoFree,
    FreeTaken,
    NotSold,
    /// Đã mua đủ số bông của ngày; `left`: còn mua được.
    BuyLimit {
        left: u32,
    },
    /// Đã đắp tới mốc cuối.
    BuildDone,
    NoMilestone {
        id: u32,
    },
}

impl Msg for SnowError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "snow.closed",
            Self::NoRecipe => "snow.no_recipe",
            Self::Lack { .. } => "snow.lack",
            Self::CraftLimit { .. } => "snow.craft_limit",
            Self::NoFree => "snow.no_free",
            Self::FreeTaken => "snow.free_taken",
            Self::NotSold => "snow.not_sold",
            Self::BuyLimit { .. } => "snow.buy_limit",
            Self::BuildDone => "snow.build_done",
            Self::NoMilestone { .. } => "snow.no_milestone",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Lack { item, need, have } => vec![
                ("item", item.clone()),
                ("need", amount_text(*need as u64)),
                ("have", amount_text(*have as u64)),
            ],
            Self::CraftLimit { item, have, max } => vec![
                ("item", item.clone()),
                ("have", amount_text(*have as u64)),
                ("max", amount_text(*max as u64)),
                ("left", amount_text(max.saturating_sub(*have) as u64)),
            ],
            Self::BuyLimit { left } => vec![("left", left.to_string())],
            Self::NoMilestone { id } => vec![("id", id.to_string())],
            Self::Closed
            | Self::NoRecipe
            | Self::NoFree
            | Self::FreeTaken
            | Self::NotSold
            | Self::BuildDone => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SnowNotice {
    Crafted {
        qty: u32,
        item: String,
    },
    /// Nhận hay mua Hoa Tuyết, Khối Tuyết rơi thêm khi mở hộp.
    Received {
        qty: u32,
        item: String,
    },
    /// Túi đầy: món nằm trong Hòm thư.
    Mailed {
        qty: u32,
        item: String,
    },
    Built {
        qty: u32,
        total: u32,
    },
}

impl Msg for SnowNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Crafted { .. } => "snow.crafted",
            Self::Received { .. } => "snow.received",
            Self::Mailed { .. } => "snow.mailed",
            Self::Built { .. } => "snow.built",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Crafted { qty, item }
            | Self::Received { qty, item }
            | Self::Mailed { qty, item } => vec![("qty", qty.to_string()), ("item", item.clone())],
            Self::Built { qty, total } => {
                vec![
                    ("qty", qty.to_string()),
                    ("total", amount_text(*total as u64)),
                ]
            }
        }
    }
}

/// Chữ của thư (ghi vào database lúc gửi). `event`: tên sự kiện trong cấu hình.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum SnowText {
    /// Quà mốc đã đạt mà chưa nhận lúc hết đợt.
    MailTitle {
        event: String,
        need: u32,
    },
    BoxMail {
        event: String,
        need: u32,
    },
    BuildMail {
        event: String,
        need: u32,
    },
    /// Món nhận được lúc túi đầy.
    FullBagTitle {
        event: String,
    },
    FullBagBody {
        event: String,
    },
}

impl Msg for SnowText {
    fn key(&self) -> &'static str {
        match self {
            Self::BoxMail { .. } => "snow.box_mail",
            Self::BuildMail { .. } => "snow.build_mail",
            Self::MailTitle { .. } => "snow.mail_title",
            Self::FullBagTitle { .. } => "snow.full_bag_title",
            Self::FullBagBody { .. } => "snow.full_bag_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MailTitle { event, need }
            | Self::BoxMail { event, need }
            | Self::BuildMail { event, need } => {
                vec![
                    ("event", event.clone()),
                    ("need", amount_text(*need as u64)),
                ]
            }
            Self::FullBagTitle { event } | Self::FullBagBody { event } => {
                vec![("event", event.clone())]
            }
        }
    }
}
