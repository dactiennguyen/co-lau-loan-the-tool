//! Lời của tự động đánh quái (trong gói AutoStatus). Câu: `crates/i18n/locales/auto/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum AutoError {
    PickMobs,
    LowLevel { level: u16 },
    NotHere,
    OutOfTime,
}

impl Msg for AutoError {
    fn key(&self) -> &'static str {
        match self {
            Self::PickMobs => "auto.pick_mobs",
            Self::LowLevel { .. } => "auto.low_level",
            Self::NotHere => "auto.not_here",
            Self::OutOfTime => "auto.out_of_time",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LowLevel { level } => vec![("level", level.to_string())],
            Self::PickMobs | Self::NotHere | Self::OutOfTime => Vec::new(),
        }
    }
}
