//! Người chơi khác (`docs/rules/social.md`): Xem thông tin, Chặn chat, Báo cáo. Luật thuần, không database, không gói tin.
//!
//! Đo trên game gốc (`docs/app/player-menu-ui.md`, `docs/app/events/18-players-checkin.md`,
//! `docs/app/events/09-players-chat.md#chặn-chat-và-báo-cáo`): chặn là client tự lọc tin, server chỉ giữ danh sách và gửi
//! lại cả danh sách sau mỗi lần đổi; báo cáo thành công thì người bị báo vào danh sách chặn (client tự thêm, không gửi
//! lệnh chặn). Giới hạn và câu lỗi không đo được ghi `[project]`.

use crate::action::{GameError, Outcome};
use crate::model::Player;

mod messages;
pub use messages::SocialError;

/// Số người chặn tối đa của một nhân vật. [project: game gốc chưa đo]
pub const BLOCKS_MAX: usize = 100;

/// Lệnh của gói ChatBlock (như `c2s/1284`): u8 đầu của gói, dội lại ở ChatBlocks.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum BlockOp {
    /// Xin danh sách (client gửi lúc vào game, như `c2s/1284 00`).
    List = 0,
    Block = 1,
    Unblock = 2,
}

impl BlockOp {
    pub fn from_code(v: u8) -> Option<Self> {
        match v {
            0 => Some(Self::List),
            1 => Some(Self::Block),
            2 => Some(Self::Unblock),
            _ => None,
        }
    }

    pub fn code(self) -> u8 {
        self as u8
    }
}

/// Xem thông tin mở từ đâu (byte cuối gói PlayerInfo). Game gốc dùng hai gói: menu người chơi gửi `c2s/9` theo tên (người
/// offline: "Người chơi hiện tại không online"), dòng Bảng xếp hạng gửi `c2s/1255` theo mã và xem được cả người offline
/// (đo 05/12, `docs/rules/social.md#xem-thông-tin`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum InfoFrom {
    /// Menu người chơi trên bản đồ: chỉ người đang trong game.
    Map = 0,
    /// Dòng Bảng xếp hạng: cả người không trong game.
    Ranking = 1,
}

impl InfoFrom {
    pub fn from_code(v: u8) -> Option<Self> {
        match v {
            0 => Some(Self::Map),
            1 => Some(Self::Ranking),
            _ => None,
        }
    }

    pub fn code(self) -> u8 {
        self as u8
    }

    /// Người không trong game vẫn xem được.
    pub fn allows_offline(self) -> bool {
        self == Self::Ranking
    }
}

/// Lý do báo cáo, mã gửi đi theo `com.g.d.sql` (clinit 0x293f994): hộp xếp Spam, Xúc phạm, Lừa đảo, Khác.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ReportReason {
    Other = 0,
    Spam = 1,
    Insult = 2,
    Scam = 3,
}

impl ReportReason {
    pub fn from_code(v: u8) -> Option<Self> {
        match v {
            0 => Some(Self::Other),
            1 => Some(Self::Spam),
            2 => Some(Self::Insult),
            3 => Some(Self::Scam),
            _ => None,
        }
    }

    pub fn code(self) -> u8 {
        self as u8
    }

    /// Tên ngắn cho trang quản trị.
    pub fn name(self) -> &'static str {
        match self {
            Self::Other => "other",
            Self::Spam => "spam",
            Self::Insult => "insult",
            Self::Scam => "scam",
        }
    }
}

/// Một người trong danh sách chặn.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Blocked {
    pub id: i64,
    pub name: String,
}

/// Kết quả chặn trong `SocialStore::block`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum BlockResult {
    /// Đã thêm, hay đã có sẵn trong danh sách (chặn lại không báo lỗi, như bỏ chặn người chưa chặn).
    Done,
    Full,
    NoSuchCharacter,
}

/// Kết quả báo cáo trong `SocialStore::report`.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum ReportResult {
    /// Đã ghi; `blocked` khi người bị báo đã nằm trong danh sách chặn (thêm mới hay có sẵn), `false` khi danh sách đầy.
    Done {
        blocked: bool,
    },
    NoSuchCharacter,
}

/// Một báo cáo đã lưu (trang quản trị).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Report {
    pub reporter_id: i64,
    pub reporter: String,
    pub target_id: i64,
    pub target: String,
    pub reason: u8,
    /// Số lần người này báo người kia (báo lại chỉ đổi lý do và giờ).
    pub count: u32,
    /// ms Unix của lần báo gần nhất.
    pub at: u64,
}

/// Ẩn Chỉ Số (docs/rules/social.md#ẩn-chỉ-số): chỉ đổi bảng Thông tin người khác xem, không đổi chỉ số hay cách vẽ nhân vật.
pub fn hide_stats(p: &mut Player, hide: bool, _: &mut Outcome) -> Result<(), GameError> {
    p.character.hide_stats = hide;
    Ok(())
}

/// Kiểm một lệnh chặn trước khi gọi database: không chặn chính mình.
pub fn check_block(me: i64, op: BlockOp, target: i64) -> Result<(), GameError> {
    if op == BlockOp::Block && me == target {
        return Err(SocialError::BlockSelf.into());
    }
    Ok(())
}

/// Lỗi của một lần chặn đã chạy trong database.
pub fn block_error(r: &BlockResult) -> Option<GameError> {
    match r {
        BlockResult::Done => None,
        BlockResult::Full => Some(SocialError::BlockFull { max: BLOCKS_MAX }.into()),
        BlockResult::NoSuchCharacter => Some(SocialError::NotFound.into()),
    }
}

/// Kiểm một báo cáo trước khi gọi database: không báo chính mình.
pub fn check_report(me: i64, target: i64) -> Result<(), GameError> {
    if me == target {
        return Err(SocialError::ReportSelf.into());
    }
    Ok(())
}

/// Thứ tự danh sách chặn gửi cho client: theo tên (không phân biệt hoa thường), rồi mã. [project]
pub fn order(list: &mut [Blocked]) {
    list.sort_by_cached_key(|b| (b.name.to_lowercase(), b.id));
}

#[cfg(test)]
mod tests;
