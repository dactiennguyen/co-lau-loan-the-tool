use std::fmt;

use strum::EnumIter;

use super::message::{Msg, TEXT_KEY};
use crate::auto::AutoError;
use crate::battle::BattleError;
use crate::boss::BossError;
use crate::inventory::InventoryError;
use crate::luyen_nguc::LuyenNgucError;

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
    Battle(BattleError),
    Boss(BossError),
    LuyenNguc(LuyenNgucError),
    Auto(AutoError),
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
            Self::Battle(e) => e.key(),
            Self::Boss(e) => e.key(),
            Self::LuyenNguc(e) => e.key(),
            Self::Auto(e) => e.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Common(e) => e.args(),
            Self::Protocol(e) => e.args(),
            Self::Inventory(e) => e.args(),
            Self::Text(s) => vec![("text", s.clone())],
            Self::Battle(e) => e.args(),
            Self::Boss(e) => e.args(),
            Self::LuyenNguc(e) => e.args(),
            Self::Auto(e) => e.args(),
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

/// Test của nghiệp vụ chưa chuyển vẫn so lỗi với chuỗi: `assert_eq!(r, Err("…".into()))` chạy như cũ.
impl PartialEq<&str> for GameError {
    fn eq(&self, other: &&str) -> bool {
        matches!(self, Self::Text(s) if s == other)
    }
}

impl From<BattleError> for GameError {
    fn from(e: BattleError) -> Self {
        Self::Battle(e)
    }
}

impl From<BossError> for GameError {
    fn from(e: BossError) -> Self {
        Self::Boss(e)
    }
}

impl From<LuyenNgucError> for GameError {
    fn from(e: LuyenNgucError) -> Self {
        Self::LuyenNguc(e)
    }
}

impl From<AutoError> for GameError {
    fn from(e: AutoError) -> Self {
        Self::Auto(e)
    }
}
