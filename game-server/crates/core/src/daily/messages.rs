//! Lời của nhiệm vụ hằng ngày. Câu: `crates/i18n/locales/daily/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Tên NPC, bản đồ, mô tả nhiệm vụ lấy từ world.toml nên là chuỗi.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum DailyError {
    NotDailyNpc,
    GoTo {
        map: String,
        npc: String,
    },
    ComeCloser {
        npc: String,
    },
    HasQuest,
    TakenAll {
        taken: u8,
        per_day: u8,
    },
    NoQuests,
    NoQuest,
    /// `what`: chữ của nhiệm vụ trong world.toml đã điền tiến độ (`DailyDef::describe`).
    NotDone {
        what: String,
    },
    /// Nhiệm vụ đã bị xoá khỏi world.toml: chỉ còn số.
    NotDoneCount {
        progress: u32,
        target: u32,
    },
    NoAction {
        action: u8,
    },
}

impl Msg for DailyError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotDailyNpc => "daily.not_daily_npc",
            Self::GoTo { .. } => "daily.go_to",
            Self::ComeCloser { .. } => "daily.come_closer",
            Self::HasQuest => "daily.has_quest",
            Self::TakenAll { .. } => "daily.taken_all",
            Self::NoQuests => "daily.no_quests",
            Self::NoQuest => "daily.no_quest",
            Self::NotDone { .. } => "daily.not_done",
            Self::NotDoneCount { .. } => "daily.not_done_count",
            Self::NoAction { .. } => "daily.no_action",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::GoTo { map, npc } => vec![("map", map.clone()), ("npc", npc.clone())],
            Self::ComeCloser { npc } => vec![("npc", npc.clone())],
            Self::TakenAll { taken, per_day } => {
                vec![
                    ("taken", taken.to_string()),
                    ("per_day", per_day.to_string()),
                ]
            }
            Self::NotDone { what } => vec![("what", what.clone())],
            Self::NotDoneCount { progress, target } => vec![
                ("progress", progress.to_string()),
                ("target", target.to_string()),
            ],
            Self::NoAction { action } => vec![("action", action.to_string())],
            Self::NotDailyNpc | Self::HasQuest | Self::NoQuests | Self::NoQuest => Vec::new(),
        }
    }
}

/// Thông báo, và chữ trong gói (menu, dòng phần thưởng, tên nhiệm vụ đã bị xoá).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum DailyNotice {
    Accepted,
    Cancelled,
    LevelUp {
        level: u16,
    },
    RewardExp {
        exp: u64,
    },
    RewardXuKhoa {
        xu: u64,
    },
    /// Lời của menu nhiệm vụ ngày.
    Menu {
        taken: u8,
        per_day: u8,
    },
    AcceptLabel,
    CompleteLabel,
    CancelLabel,
    /// Tên nhiệm vụ không còn trong world.toml.
    RemovedName {
        id: u32,
    },
}

impl Msg for DailyNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Accepted => "daily.accepted",
            Self::Cancelled => "daily.cancelled",
            Self::LevelUp { .. } => "daily.level_up",
            Self::RewardExp { .. } => "daily.reward_exp",
            Self::RewardXuKhoa { .. } => "daily.reward_xu_khoa",
            Self::Menu { .. } => "daily.menu",
            Self::AcceptLabel => "daily.accept_label",
            Self::CompleteLabel => "daily.complete_label",
            Self::CancelLabel => "daily.cancel_label",
            Self::RemovedName { .. } => "daily.removed_name",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LevelUp { level } => vec![("level", level.to_string())],
            Self::RewardExp { exp } => vec![("exp", exp.to_string())],
            Self::RewardXuKhoa { xu } => vec![("xu", xu.to_string())],
            Self::Menu { taken, per_day } => {
                vec![
                    ("taken", taken.to_string()),
                    ("per_day", per_day.to_string()),
                ]
            }
            Self::RemovedName { id } => vec![("id", id.to_string())],
            Self::Accepted
            | Self::Cancelled
            | Self::AcceptLabel
            | Self::CompleteLabel
            | Self::CancelLabel => Vec::new(),
        }
    }
}
