//! Lịch sử phiên boss thế giới (docs/rules/boss.md#lịch-sử-phiên; khác game gốc, chủ game chọn 08/12): mỗi phiên hết
//! (bị tiêu diệt hay tẩu thoát) ghi lại cả bảng, mọi bậc, mọi dòng, giữ mãi. Game gốc (`s2c/1275`) chỉ có phiên gần nhất.

use super::{Board, End, Killer, Mine, Row, TierBoard};

/// Một trang danh sách phiên trong game (BossHistory).
pub const HISTORY_PAGE: usize = 20;
/// Mỗi bậc trong gói BossSession tối đa chừng này dòng (số dòng là `u8` như BossBoard).
pub const HISTORY_ROWS: usize = 255;
/// Byte cho các dòng của cả gói BossSession (khung tối đa 64 KiB): chia đều cho các bậc.
pub const HISTORY_ROW_BYTES: usize = 56_000;

impl End {
    /// Mã trong database và gói tin: 1 bị tiêu diệt, 2 tẩu thoát (như `state` của BossBoard).
    pub fn id(self) -> u8 {
        match self {
            End::Killed => 1,
            End::Escaped => 2,
        }
    }

    pub fn from_id(id: u8) -> Option<End> {
        match id {
            1 => Some(End::Killed),
            2 => Some(End::Escaped),
            _ => None,
        }
    }
}

/// Một phiên đã hết, đủ cả bảng (`rows` của mỗi bậc không cắt ở `BOARD_ROWS`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Record {
    /// Mã trong database (0 khi chưa ghi).
    pub id: u64,
    pub spawn: u32,
    /// Số phiên của lần chạy server (đếm lại từ 1 sau khi khởi động lại, nên không duy nhất).
    pub session: u32,
    pub started: u64,
    pub ended: u64,
    pub end: End,
    /// Máu còn lúc hết (0 khi bị tiêu diệt).
    pub hp: u32,
    pub max_hp: u32,
    /// Mọi người đã vào đánh, kể cả chưa gây sát thương.
    pub participants: u32,
    pub killer: Option<Killer>,
    pub tiers: Vec<TierBoard>,
}

/// Người đứng đầu một bậc trong danh sách phiên.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Leader {
    pub tier: u8,
    pub min_level: u16,
    /// 0: không giới hạn trên.
    pub max_level: u16,
    pub row: Row,
}

/// Một dòng của danh sách phiên: không có bảng, chỉ người đứng đầu mỗi bậc.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Summary {
    pub id: u64,
    pub spawn: u32,
    pub session: u32,
    pub started: u64,
    pub ended: u64,
    pub end: End,
    pub hp: u32,
    pub max_hp: u32,
    pub participants: u32,
    pub killer: Option<Killer>,
    /// Bậc có người gây sát thương, bậc thấp trước.
    pub leaders: Vec<Leader>,
}

/// Một trang danh sách phiên, mới trước.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct HistoryPage {
    pub rows: Vec<Summary>,
    pub total: u64,
}

impl TierBoard {
    /// Dòng đủ ngưỡng quà tham gia của bậc (như `awards`).
    pub fn reached(&self, r: &Row) -> bool {
        r.damage > 0 && r.damage >= self.threshold
    }
}

impl Record {
    pub fn summary(&self) -> Summary {
        Summary {
            id: self.id,
            spawn: self.spawn,
            session: self.session,
            started: self.started,
            ended: self.ended,
            end: self.end,
            hp: self.hp,
            max_hp: self.max_hp,
            participants: self.participants,
            killer: self.killer.clone(),
            leaders: self
                .tiers
                .iter()
                .filter_map(|t| {
                    Some(Leader {
                        tier: t.tier,
                        min_level: t.min_level,
                        max_level: t.max_level,
                        row: t.rows.first()?.clone(),
                    })
                })
                .collect(),
        }
    }

    /// Bảng như BossBoard cho người xem `viewer` (chỉ đọc): trạng thái 1 hay 2, không có giờ mở tới. Mỗi bậc tối đa
    /// `HISTORY_ROWS` dòng và phần `HISTORY_ROW_BYTES` chia đều (`count` vẫn là số người của cả bậc); dòng của người
    /// xem tính trên cả bảng.
    pub fn board(&self, viewer: i64) -> Board {
        let share = HISTORY_ROW_BYTES / self.tiers.len().max(1);
        let tiers = self
            .tiers
            .iter()
            .map(|t| {
                let mut used = 0;
                let rows = t
                    .rows
                    .iter()
                    .take(HISTORY_ROWS)
                    .take_while(|r| {
                        // u32 hạng, u64 mã, u16 độ dài tên, tên, u16 cấp, u64 sát thương.
                        used += 24 + r.name.len();
                        used <= share
                    })
                    .cloned()
                    .collect();
                TierBoard { rows, ..t.clone() }
            })
            .collect();
        let me = self.tiers.iter().find_map(|t| {
            let r = t.rows.iter().find(|r| r.id == viewer)?;
            Some(Mine {
                tier: t.tier,
                rank: r.rank,
                damage: r.damage,
                reached: t.reached(r),
            })
        });
        Board {
            spawn: self.spawn,
            state: self.end.id(),
            session: self.session,
            started: self.started,
            next_open: 0,
            hp: self.hp,
            max_hp: self.max_hp,
            killer: self.killer.clone(),
            tiers,
            me,
        }
    }
}
