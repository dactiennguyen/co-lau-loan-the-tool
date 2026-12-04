use std::fmt;

use strum::EnumIter;

use super::message::{Msg, TEXT_KEY};
use crate::activity::ActivityError;
use crate::daily::DailyError;
use crate::inventory::InventoryError;
use crate::lucky::LuckyError;
use crate::travel::TravelError;
use crate::welfare::WelfareError;

/// Lỗi dùng ở nhiều nghiệp vụ (i18n `common.*`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CommonError {
    /// Gói cần đã vào game (có nhân vật) mà chưa vào.
    NotInGame,
    /// Thao tác không làm được trong trận.
    InBattle,
    /// Ô túi trống.
    SlotEmpty,
    /// Mã vật phẩm của món không còn trong world.toml.
    ItemGone,
    NoSuchNpc {
        npc: u32,
    },
}

impl Msg for CommonError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotInGame => "common.not_in_game",
            Self::InBattle => "common.in_battle",
            Self::SlotEmpty => "common.slot_empty",
            Self::ItemGone => "common.item_gone",
            Self::NoSuchNpc { .. } => "common.no_such_npc",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoSuchNpc { npc } => vec![("npc", npc.to_string())],
            Self::NotInGame | Self::InBattle | Self::SlotEmpty | Self::ItemGone => Vec::new(),
        }
    }
}

/// Gói của client sai (i18n `protocol.*`): server gửi Error rồi đóng kết nối.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ProtocolError {
    /// `packet`: tên gói như trong `protocol/src/opcodes.rs` viết hoa chữ đầu (Challenge, BattleMove…).
    BadLayout { packet: String },
}

impl Msg for ProtocolError {
    fn key(&self) -> &'static str {
        match self {
            Self::BadLayout { .. } => "protocol.bad_layout",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BadLayout { packet } => vec![("packet", packet.clone())],
        }
    }
}

/// Lỗi của một thao tác: server bỏ mọi thay đổi và gửi Notice với câu đã dịch.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum GameError {
    Common(CommonError),
    Protocol(ProtocolError),
    Inventory(InventoryError),
    /// Câu ghép sẵn của nghiệp vụ chưa chuyển sang enum.
    Text(String),
    Daily(DailyError),
    Welfare(WelfareError),
    Activity(ActivityError),
    Lucky(LuckyError),
    Travel(TravelError),
}

/// Chỉ để `EnumIter` liệt kê được biến thể mang lỗi con (`Box<GameError>`); code nghiệp vụ không dùng.
impl Default for GameError {
    fn default() -> Self {
        Self::Text(String::new())
    }
}

impl GameError {
    /// Câu ghép sẵn, `None` với lỗi đã là enum.
    pub fn as_text(&self) -> Option<&str> {
        match self {
            Self::Text(s) => Some(s),
            _ => None,
        }
    }
}

impl Msg for GameError {
    fn key(&self) -> &'static str {
        match self {
            Self::Common(e) => e.key(),
            Self::Protocol(e) => e.key(),
            Self::Inventory(e) => e.key(),
            Self::Text(_) => TEXT_KEY,
            Self::Daily(e) => e.key(),
            Self::Welfare(e) => e.key(),
            Self::Activity(e) => e.key(),
            Self::Lucky(e) => e.key(),
            Self::Travel(e) => e.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Common(e) => e.args(),
            Self::Protocol(e) => e.args(),
            Self::Inventory(e) => e.args(),
            Self::Text(s) => vec![("text", s.clone())],
            Self::Daily(e) => e.args(),
            Self::Welfare(e) => e.args(),
            Self::Activity(e) => e.args(),
            Self::Lucky(e) => e.args(),
            Self::Travel(e) => e.args(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Welfare(e) => e.nested(),
            _ => Vec::new(),
        }
    }
}

/// Cho log: khoá i18n và tham số, không phải câu cho người chơi.
impl fmt::Display for GameError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            Self::Text(s) => f.write_str(s),
            e => write!(f, "{} {:?}", e.key(), e.args()),
        }
    }
}

impl std::error::Error for GameError {}

impl From<String> for GameError {
    fn from(s: String) -> Self {
        Self::Text(s)
    }
}

impl From<&str> for GameError {
    fn from(s: &str) -> Self {
        Self::Text(s.to_string())
    }
}

impl From<CommonError> for GameError {
    fn from(e: CommonError) -> Self {
        Self::Common(e)
    }
}

impl From<ProtocolError> for GameError {
    fn from(e: ProtocolError) -> Self {
        Self::Protocol(e)
    }
}

impl From<InventoryError> for GameError {
    fn from(e: InventoryError) -> Self {
        Self::Inventory(e)
    }
}

impl From<DailyError> for GameError {
    fn from(e: DailyError) -> Self {
        Self::Daily(e)
    }
}

impl From<WelfareError> for GameError {
    fn from(e: WelfareError) -> Self {
        Self::Welfare(e)
    }
}

impl From<ActivityError> for GameError {
    fn from(e: ActivityError) -> Self {
        Self::Activity(e)
    }
}

impl From<LuckyError> for GameError {
    fn from(e: LuckyError) -> Self {
        Self::Lucky(e)
    }
}

impl From<TravelError> for GameError {
    fn from(e: TravelError) -> Self {
        Self::Travel(e)
    }
}

/// Test của nghiệp vụ chưa chuyển vẫn so lỗi với chuỗi: `assert_eq!(r, Err("…".into()))` chạy như cũ.
impl PartialEq<&str> for GameError {
    fn eq(&self, other: &&str) -> bool {
        matches!(self, Self::Text(s) if s == other)
    }
}
