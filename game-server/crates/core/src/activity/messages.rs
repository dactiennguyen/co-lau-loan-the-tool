//! Lời của Điểm năng động. Câu: `crates/i18n/locales/activity/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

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
}

impl Msg for ActivityError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "activity.closed",
            Self::NotEnough { .. } => "activity.not_enough",
            Self::Already => "activity.already",
            Self::LevelTooLow => "activity.level_too_low",
            Self::SoldOut => "activity.sold_out",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotEnough { need, have } => {
                vec![("need", need.to_string()), ("have", have.to_string())]
            }
            Self::Closed | Self::Already | Self::LevelTooLow | Self::SoldOut => Vec::new(),
        }
    }
}

/// Thông báo, và chữ của menu Điểm năng động (NpcSay). Số tiền đã viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ActivityNotice {
    /// [project đặt] cùng câu với Đổi lượng (`s2c/1256` "Bạn vừa nhận được 50.000 Xu").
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
    RowExchange,
    RowHelp,
    RowClose,
}

impl Msg for ActivityNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Exchanged { .. } => "activity.exchanged",
            Self::Menu { .. } => "activity.menu",
            Self::Help { .. } => "activity.help",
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
            Self::RowExchange | Self::RowHelp | Self::RowClose => Vec::new(),
        }
    }
}
