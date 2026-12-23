//! Lời của trận đấu, thách đấu, giữ quái (`mobs`), kết quả trận. Câu: `crates/i18n/locales/battle/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Tham số tên (quái, món, kỹ năng) lấy từ world.toml nên là chuỗi.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum BattleError {
    /// Nước hay kỹ năng gửi sau khi trận đã có kết quả.
    Over,
    NotYourTurn,
    BadMove,
    NoMana {
        need: u32,
        have: u32,
    },
    /// Quái to đang có người khác giữ (`mobs`).
    MobBusy,
    /// Quái to chưa hồi sinh (`mobs`).
    MobDead,
    /// Mã spawn hay mã quái không có trong world.toml.
    NoSuchMob {
        mob: u32,
    },
    ComeCloser {
        mob: String,
    },
    NotInBattle,
    /// Bình trong trận mà món chỉ có công dụng ngoài trận.
    OutOfBattleOnly {
        item: String,
    },
    MpFull,
    HpMpFull,
    NotLearned {
        skill: String,
    },
    NoBattleEffect {
        skill: String,
    },
}

impl Msg for BattleError {
    fn key(&self) -> &'static str {
        match self {
            Self::Over => "battle.over",
            Self::NotYourTurn => "battle.not_your_turn",
            Self::BadMove => "battle.bad_move",
            Self::NoMana { .. } => "battle.no_mana",
            Self::MobBusy => "battle.mob_busy",
            Self::MobDead => "battle.mob_dead",
            Self::NoSuchMob { .. } => "battle.no_such_mob",
            Self::ComeCloser { .. } => "battle.come_closer",
            Self::NotInBattle => "battle.not_in_battle",
            Self::OutOfBattleOnly { .. } => "battle.out_of_battle_only",
            Self::MpFull => "battle.mp_full",
            Self::HpMpFull => "battle.hp_mp_full",
            Self::NotLearned { .. } => "battle.not_learned",
            Self::NoBattleEffect { .. } => "battle.no_battle_effect",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoMana { need, have } => {
                vec![("need", need.to_string()), ("have", have.to_string())]
            }
            Self::NoSuchMob { mob } => vec![("mob", mob.to_string())],
            Self::ComeCloser { mob } => vec![("mob", mob.clone())],
            Self::OutOfBattleOnly { item } => vec![("item", item.clone())],
            Self::NotLearned { skill } | Self::NoBattleEffect { skill } => {
                vec![("skill", skill.clone())]
            }
            Self::Over
            | Self::NotYourTurn
            | Self::BadMove
            | Self::MobBusy
            | Self::MobDead
            | Self::NotInBattle
            | Self::MpFull
            | Self::HpMpFull => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum BattleNotice {
    LostExp { exp: u64 },
    SurrenderLostExp { exp: u64 },
    NoReward { mob: String, gap: u16 },
}

impl Msg for BattleNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::LostExp { .. } => "battle.lost_exp",
            Self::SurrenderLostExp { .. } => "battle.surrender_lost_exp",
            Self::NoReward { .. } => "battle.no_reward",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LostExp { exp } | Self::SurrenderLostExp { exp } => {
                vec![("exp", exp.to_string())]
            }
            Self::NoReward { mob, gap } => vec![("mob", mob.clone()), ("gap", gap.to_string())],
        }
    }
}
