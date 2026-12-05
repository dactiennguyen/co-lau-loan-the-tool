//! Lời của Đấu Trường và Khiêu chiến. Câu: `crates/i18n/locales/arena/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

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
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LowLevel { level } | Self::TargetLowLevel { level } => {
                vec![("level", level.to_string())]
            }
            Self::Busy { name } => vec![("name", name.clone())],
            Self::Wait { secs } => vec![("secs", secs.to_string())],
            Self::Closed
            | Self::SelfTarget
            | Self::NotHere
            | Self::TargetGone
            | Self::Expired
            | Self::NoPotion
            | Self::NoSkills
            | Self::WatchNotHere
            | Self::MatchGone => Vec::new(),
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
}

impl Msg for ArenaText {
    fn key(&self) -> &'static str {
        match self {
            Self::Watch { .. } => "arena.watch",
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
        }
    }
}
