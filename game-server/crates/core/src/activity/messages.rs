//! Lời của Điểm năng động. Câu: `crates/i18n/locales/activity/vi.toml`.

use strum::EnumIter;

use crate::action::{List, Msg};

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ActivityError {
    Closed,
    NotEnough {
        need: u32,
        have: u32,
    },
    /// [project đặt] game gốc chưa đo.
    Already,
    /// [project đặt] cấp dưới 10 có hạn mức 0.
    LevelTooLow,
    /// [project đặt]
    SoldOut,
    /// Đổi vật phẩm: điểm còn để đổi ít hơn giá của dòng [project đặt].
    NoPoints {
        cost: u32,
        left: u32,
    },
    /// Đổi vật phẩm: đã đổi dòng này đủ `weekly` lần tuần này [project đặt].
    ItemWeekly {
        max: u32,
    },
    /// Đổi vật phẩm: cả server đã đổi hết `slots` lần của dòng này tuần này [project đặt].
    ItemSoldOut {
        item: String,
    },
    /// Đổi vật phẩm: danh sách đổi đã sửa (quản trị) sau khi menu mở [project đặt].
    Stale,
}

impl Msg for ActivityError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "activity.closed",
            Self::NotEnough { .. } => "activity.not_enough",
            Self::Already => "activity.already",
            Self::LevelTooLow => "activity.level_too_low",
            Self::SoldOut => "activity.sold_out",
            Self::NoPoints { .. } => "activity.no_points",
            Self::ItemWeekly { .. } => "activity.item_weekly",
            Self::ItemSoldOut { .. } => "activity.item_sold_out",
            Self::Stale => "activity.stale",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotEnough { need, have } => {
                vec![("need", need.to_string()), ("have", have.to_string())]
            }
            Self::NoPoints { cost, left } => {
                vec![("cost", cost.to_string()), ("left", left.to_string())]
            }
            Self::ItemWeekly { max } => vec![("max", max.to_string())],
            Self::ItemSoldOut { item } => vec![("item", item.clone())],
            Self::Closed | Self::Already | Self::LevelTooLow | Self::SoldOut | Self::Stale => {
                Vec::new()
            }
        }
    }
}

/// Thông báo, và chữ của menu Điểm năng động (NpcSay). Số tiền đã viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ActivityNotice {
    /// [project đặt] cùng câu với Đổi Ken (`s2c/1256` "Bạn vừa nhận được 50.000 Xu").
    Exchanged {
        xu: String,
    },
    /// Lời của menu; `left`: số suất còn lại tuần này.
    Menu {
        points: u32,
        need: u32,
        level: u16,
        xu: String,
        cost: String,
        left: u32,
        slots: u32,
    },
    /// Cách tính điểm theo cấu hình; `steps`: các mốc thắng trận nối bằng " / ".
    Help {
        quest_points: u32,
        quest_max: u8,
        steps: String,
        win_points: u32,
        boss_level: u16,
        boss_points: u32,
        need: u32,
        slots: u32,
    },
    /// Như `Menu`, thêm dòng điểm còn để đổi vật phẩm (`spend`) khi có `[[activity.items]]` [project đặt].
    MenuItems {
        points: u32,
        need: u32,
        level: u16,
        xu: String,
        cost: String,
        left: u32,
        slots: u32,
        spend: u32,
    },
    /// Như `Help`, thêm câu Đổi vật phẩm với các dòng của `[[activity.items]]` [project đặt].
    HelpItems {
        quest_points: u32,
        quest_max: u8,
        steps: String,
        win_points: u32,
        boss_level: u16,
        boss_points: u32,
        need: u32,
        slots: u32,
        items: List<ActivityLine>,
    },
    /// Đổi vật phẩm được; `left`: điểm còn để đổi sau lần này [project đặt].
    ItemExchanged {
        qty: u16,
        item: String,
        price: ActivityPrice,
        left: u32,
    },
    RowExchange,
    /// Nút một dòng Đổi vật phẩm [project đặt].
    RowItem {
        qty: u16,
        item: String,
        price: ActivityPrice,
    },
    RowHelp,
    RowClose,
}

impl Msg for ActivityNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Exchanged { .. } => "activity.exchanged",
            Self::Menu { .. } => "activity.menu",
            Self::Help { .. } => "activity.help",
            Self::MenuItems { .. } => "activity.menu_items",
            Self::HelpItems { .. } => "activity.help_items",
            Self::ItemExchanged { .. } => "activity.item_exchanged",
            Self::RowItem { .. } => "activity.row_item",
            Self::RowExchange => "activity.row_exchange",
            Self::RowHelp => "activity.row_help",
            Self::RowClose => "activity.row_close",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Exchanged { xu } => vec![("xu", xu.clone())],
            Self::Menu {
                points,
                need,
                level,
                xu,
                cost,
                left,
                slots,
            } => vec![
                ("points", points.to_string()),
                ("need", need.to_string()),
                ("level", level.to_string()),
                ("xu", xu.clone()),
                ("cost", cost.clone()),
                ("left", left.to_string()),
                ("slots", slots.to_string()),
            ],
            Self::Help {
                quest_points,
                quest_max,
                steps,
                win_points,
                boss_level,
                boss_points,
                need,
                slots,
            } => vec![
                ("quest_points", quest_points.to_string()),
                ("quest_max", quest_max.to_string()),
                ("steps", steps.clone()),
                ("win_points", win_points.to_string()),
                ("boss_level", boss_level.to_string()),
                ("boss_points", boss_points.to_string()),
                ("need", need.to_string()),
                ("slots", slots.to_string()),
            ],
            Self::MenuItems {
                points,
                need,
                level,
                xu,
                cost,
                left,
                slots,
                spend,
            } => vec![
                ("points", points.to_string()),
                ("need", need.to_string()),
                ("level", level.to_string()),
                ("xu", xu.clone()),
                ("cost", cost.clone()),
                ("left", left.to_string()),
                ("slots", slots.to_string()),
                ("spend", spend.to_string()),
            ],
            Self::HelpItems {
                quest_points,
                quest_max,
                steps,
                win_points,
                boss_level,
                boss_points,
                need,
                slots,
                items: _,
            } => vec![
                ("quest_points", quest_points.to_string()),
                ("quest_max", quest_max.to_string()),
                ("steps", steps.clone()),
                ("win_points", win_points.to_string()),
                ("boss_level", boss_level.to_string()),
                ("boss_points", boss_points.to_string()),
                ("need", need.to_string()),
                ("slots", slots.to_string()),
            ],
            Self::ItemExchanged {
                qty, item, left, ..
            } => vec![
                ("qty", qty.to_string()),
                ("item", item.clone()),
                ("left", left.to_string()),
            ],
            Self::RowItem { qty, item, .. } => {
                vec![("qty", qty.to_string()), ("item", item.clone())]
            }
            Self::RowExchange | Self::RowHelp | Self::RowClose => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::HelpItems { items, .. } => vec![("items", Box::new(items))],
            Self::ItemExchanged { price, .. } | Self::RowItem { price, .. } => {
                vec![("price", Box::new(price))]
            }
            _ => Vec::new(),
        }
    }
}

/// Giá một lần Đổi vật phẩm: điểm, cộng Xu khi dòng có `xu` (số Xu đã viết thành chữ, `amount_text`) [project đặt].
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ActivityPrice {
    Points { points: u32 },
    PointsXu { points: u32, xu: String },
}

impl Default for ActivityPrice {
    fn default() -> Self {
        Self::Points { points: 0 }
    }
}

impl Msg for ActivityPrice {
    fn key(&self) -> &'static str {
        match self {
            Self::Points { .. } => "activity.price",
            Self::PointsXu { .. } => "activity.price_xu",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Points { points } => vec![("points", points.to_string())],
            Self::PointsXu { points, xu } => {
                vec![("points", points.to_string()), ("xu", xu.clone())]
            }
        }
    }
}

/// Một dòng Đổi vật phẩm trong Cách tính điểm (nối bằng ", " qua `List`). Số lần, suất viết thành chữ (`amount_text`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct ActivityLine {
    pub qty: u16,
    pub item: String,
    pub price: ActivityPrice,
    pub weekly: u32,
    pub slots: String,
}

impl Msg for ActivityLine {
    fn key(&self) -> &'static str {
        "activity.help_item"
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        vec![
            ("qty", self.qty.to_string()),
            ("item", self.item.clone()),
            ("weekly", self.weekly.to_string()),
            ("slots", self.slots.clone()),
        ]
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        vec![("price", Box::new(&self.price))]
    }
}
