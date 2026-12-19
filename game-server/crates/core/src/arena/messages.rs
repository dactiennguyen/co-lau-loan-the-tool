//! Lời của Đấu Trường và Khiêu chiến. Câu: `crates/i18n/locales/arena/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::{amount_text, Currency};

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ArenaError {
    /// `[arena]` tắt.
    Closed,
    /// Client gốc: "Không thể khiêu chiến chính mình."
    SelfTarget,
    /// Client gốc: "Cần đạt cấp 10 để khiêu chiến".
    LowLevel { level: u16 },
    /// Client gốc: "Người chơi này chưa đạt cấp 10".
    TargetLowLevel { level: u16 },
    /// Người mời không đứng ở Đấu Trường [Đo DT3, `s2c/1256`].
    NotHere,
    /// [project đặt] người được mời không online hay không còn ở Đấu Trường cùng khu.
    TargetGone,
    /// [project đặt] người được mời (hay người mời, lúc đồng ý) đang trong một trận.
    Busy { name: String },
    /// Mời lại cùng người trong `cooldown_secs` [Đo DT3, `s2c/1256`].
    Wait { secs: u32 },
    /// Trả lời lời mời đã hết hạn hay không còn [Đo DT3, `s2c/1256`].
    Expired,
    /// [Suy luận từ Luật "Không dùng bình trong trận"] dùng bình trong trận khiêu chiến.
    NoPotion,
    /// [project đặt] dùng kỹ năng trong trận "Không dùng kỹ năng".
    NoSkills,
    /// [project đặt] xem trận khi không đứng ở Đấu Trường.
    WatchNotHere,
    /// [project đặt] trận chọn xem đã hết, không cho xem hay không còn.
    MatchGone,
    /// [project đặt] phần thưởng đang tắt, hay loại tiền đó đang tắt.
    PrizeOff,
    /// [project đặt] số góp ngoài khoảng.
    PrizeRange {
        currency: Currency,
        min: u64,
        max: u64,
    },
    /// [project đặt] người kia không đủ tiền góp.
    PrizeFoeNoMoney { name: String, currency: Currency },
    /// [project đặt] mình đã đánh đủ số trận có phần thưởng hôm nay.
    PrizePerDay { max: u16 },
    /// [project đặt] người kia đã đánh đủ số trận có phần thưởng hôm nay.
    PrizeFoePerDay { name: String, max: u16 },
}

impl Msg for ArenaError {
    fn key(&self) -> &'static str {
        match self {
            Self::Closed => "arena.closed",
            Self::SelfTarget => "arena.self_target",
            Self::LowLevel { .. } => "arena.low_level",
            Self::TargetLowLevel { .. } => "arena.target_low_level",
            Self::NotHere => "arena.not_here",
            Self::TargetGone => "arena.target_gone",
            Self::Busy { .. } => "arena.busy",
            Self::Wait { .. } => "arena.wait",
            Self::Expired => "arena.expired",
            Self::NoPotion => "arena.no_potion",
            Self::NoSkills => "arena.no_skills",
            Self::WatchNotHere => "arena.watch_not_here",
            Self::MatchGone => "arena.match_gone",
            Self::PrizeOff => "arena.prize_off",
            Self::PrizeRange { .. } => "arena.prize_range",
            Self::PrizeFoeNoMoney { .. } => "arena.prize_foe_no_money",
            Self::PrizePerDay { .. } => "arena.prize_per_day",
            Self::PrizeFoePerDay { .. } => "arena.prize_foe_per_day",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LowLevel { level } | Self::TargetLowLevel { level } => {
                vec![("level", level.to_string())]
            }
            Self::Busy { name } | Self::PrizeFoeNoMoney { name, .. } => {
                vec![("name", name.clone())]
            }
            Self::PrizeRange { min, max, .. } => {
                vec![("min", amount_text(*min)), ("max", amount_text(*max))]
            }
            Self::PrizePerDay { max } => vec![("max", max.to_string())],
            Self::PrizeFoePerDay { name, max } => {
                vec![("name", name.clone()), ("max", max.to_string())]
            }
            Self::Wait { secs } => vec![("secs", secs.to_string())],
            Self::Closed
            | Self::SelfTarget
            | Self::NotHere
            | Self::TargetGone
            | Self::Expired
            | Self::NoPotion
            | Self::NoSkills
            | Self::WatchNotHere
            | Self::MatchGone
            | Self::PrizeOff => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::PrizeRange { currency, .. } | Self::PrizeFoeNoMoney { currency, .. } => {
                vec![("currency", Box::new(*currency))]
            }
            _ => Vec::new(),
        }
    }
}

/// Chữ server ghép gửi đi (không phải lỗi).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ArenaText {
    /// Dòng chạy báo trận có "Cho xem" (DT1: "[Đấu trường] A (Lv.35) đang thi đấu với B (Lv.39)").
    Watch {
        a: String,
        a_level: u16,
        b: String,
        b_level: u16,
    },
    /// Notice sau trận có phần thưởng: thắng (vào ví, hay ví đầy nên vào thư), thua, được hoàn.
    PrizeWon {
        amount: u64,
        currency: Currency,
        fee_percent: u8,
    },
    PrizeWonByMail {
        amount: u64,
        currency: Currency,
        fee_percent: u8,
    },
    PrizeLost {
        amount: u64,
        currency: Currency,
    },
    PrizeRefund {
        amount: u64,
        currency: Currency,
    },
    /// Thư trả phần thưởng: tiêu đề, nội dung khi thắng mà ví đầy, nội dung khi hoàn.
    PrizeMailTitle,
    PrizeMailWon {
        fee_percent: u8,
    },
    PrizeMailRefund,
}

impl Msg for ArenaText {
    fn key(&self) -> &'static str {
        match self {
            Self::Watch { .. } => "arena.watch",
            Self::PrizeWon { .. } => "arena.prize_won",
            Self::PrizeWonByMail { .. } => "arena.prize_won_by_mail",
            Self::PrizeLost { .. } => "arena.prize_lost",
            Self::PrizeRefund { .. } => "arena.prize_refund",
            Self::PrizeMailTitle => "arena.prize_mail_title",
            Self::PrizeMailWon { .. } => "arena.prize_mail_won",
            Self::PrizeMailRefund => "arena.prize_mail_refund",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Watch {
                a,
                a_level,
                b,
                b_level,
            } => vec![
                ("a", a.clone()),
                ("a_level", a_level.to_string()),
                ("b", b.clone()),
                ("b_level", b_level.to_string()),
            ],
            Self::PrizeWon {
                amount,
                fee_percent,
                ..
            }
            | Self::PrizeWonByMail {
                amount,
                fee_percent,
                ..
            } => vec![
                ("amount", amount_text(*amount)),
                ("fee", fee_percent.to_string()),
            ],
            Self::PrizeLost { amount, .. } | Self::PrizeRefund { amount, .. } => {
                vec![("amount", amount_text(*amount))]
            }
            Self::PrizeMailWon { fee_percent } => vec![("fee", fee_percent.to_string())],
            Self::PrizeMailTitle | Self::PrizeMailRefund => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::PrizeWon { currency, .. }
            | Self::PrizeWonByMail { currency, .. }
            | Self::PrizeLost { currency, .. }
            | Self::PrizeRefund { currency, .. } => vec![("currency", Box::new(*currency))],
            _ => Vec::new(),
        }
    }
}
