//! Lời server ghép của nhiệm vụ (lời thoại trong world.toml là nội dung, không dịch). Câu:
//! `crates/i18n/locales/quests/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Thông báo, dòng phần thưởng (gói QuestDone) và lời NPC server ghép. Tên NPC, nhiệm vụ, món lấy từ world.toml.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum QuestNotice {
    BagFull {
        giver: String,
        quest: String,
    },
    /// Như `BagFull` khi NPC giao nhiệm vụ không còn trong world.toml.
    BagFullNoGiver {
        quest: String,
    },
    LevelUp {
        level: u16,
    },
    RewardExp {
        exp: u64,
    },
    RewardXuKhoa {
        xu: u64,
    },
    RewardItem {
        qty: u16,
        item: String,
    },
    /// Lời NPC ở bước giao đồ khi chưa đủ.
    NotEnough {
        have: u32,
        count: u32,
        item: String,
    },
}

impl Msg for QuestNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::BagFull { .. } => "quests.bag_full",
            Self::BagFullNoGiver { .. } => "quests.bag_full_no_giver",
            Self::LevelUp { .. } => "quests.level_up",
            Self::RewardExp { .. } => "quests.reward_exp",
            Self::RewardXuKhoa { .. } => "quests.reward_xu_khoa",
            Self::RewardItem { .. } => "quests.reward_item",
            Self::NotEnough { .. } => "quests.not_enough",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BagFull { giver, quest } => {
                vec![("giver", giver.clone()), ("quest", quest.clone())]
            }
            Self::BagFullNoGiver { quest } => vec![("quest", quest.clone())],
            Self::LevelUp { level } => vec![("level", level.to_string())],
            Self::RewardExp { exp } => vec![("exp", exp.to_string())],
            Self::RewardXuKhoa { xu } => vec![("xu", xu.to_string())],
            Self::RewardItem { qty, item } => {
                vec![("qty", qty.to_string()), ("item", item.clone())]
            }
            Self::NotEnough { have, count, item } => vec![
                ("have", have.to_string()),
                ("count", count.to_string()),
                ("item", item.clone()),
            ],
        }
    }
}

/// Một lời NPC của nhiệm vụ (gói NpcSay có nút OK).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Say {
    /// Lời thoại trong world.toml: nội dung game, gửi nguyên.
    Content(String),
    /// Lời server ghép: server dịch.
    Quest(QuestNotice),
}
