//! Gói Bảng xếp hạng (README.md, bảng giao thức; như `s2c/1254` của game gốc, `docs/rules/ranking.md`).

use game_core::arena::ranked::{board_tab, Bracket};
use game_core::ranking::{Mine, RankingLabel, Row, TABS, WAR_TABS};

use crate::prelude::*;

/// RankingTabs: `u8 n, n × {u8 tab, str tên, str cột}` (kiểu 0 của `s2c/1254`). BXH chung: 7 tab của game gốc rồi tab
/// Danh vọng (mã 11).
pub(crate) fn tabs_body() -> Vec<u8> {
    tabs_of(&TABS)
}

/// RankingTabs cho client giao thức 18 trở lên: thêm hai tab Tranh Bá (mã 12, 13) sau Danh vọng.
pub(crate) fn tabs_with_war_body() -> Vec<u8> {
    let all: Vec<_> = TABS.iter().chain(WAR_TABS.iter()).copied().collect();
    tabs_of(&all)
}

/// RankingTabs của một danh sách tab bất kỳ (vector byte giữ mẫu 7 tab của game gốc).
pub(crate) fn tabs_of(tabs: &[(u8, RankingLabel, RankingLabel)]) -> Vec<u8> {
    tabs.iter()
        .fold(Writer::new().u8(tabs.len() as u8), |w, (id, name, col)| {
            w.u8(*id)
                .str(&crate::text::tr(name))
                .str(&crate::text::tr(col))
        })
        .into_bytes()
}

/// RankingTabs của BXH Đấu Trường (chỉ mở từ Lôi Đài Quan): tab 7–10 "Đấu 30+" … "Đấu 151+", cột "Điểm" (DT5).
pub(crate) fn arena_tabs_body() -> Vec<u8> {
    let col = crate::text::tr(&RankingLabel::PointsColumn);
    Bracket::ALL
        .into_iter()
        .fold(Writer::new().u8(Bracket::ALL.len() as u8), |w, b| {
            w.u8(board_tab(b))
                .str(&crate::text::tr(&RankingLabel::Arena {
                    min: b.min_level(),
                }))
                .str(&col)
        })
        .into_bytes()
}

/// RankingList: `u8 tab, u8 n, n × {u32 hạng, u64 mã, str tên, u32 giá trị, u64 đạt lúc}`, rồi
/// `u32 hạng, u32 giá trị, u64 đạt lúc` của người hỏi (kiểu 1 của `s2c/1254`, mốc đặt cạnh từng dòng).
pub(crate) fn list_body(tab: u8, rows: &[Row], mine: &Mine) -> Vec<u8> {
    let rows = &rows[..rows.len().min(u8::MAX as usize)];
    rows.iter()
        .fold(Writer::new().u8(tab).u8(rows.len() as u8), |w, r| {
            w.u32(r.rank)
                .u64(r.id as u64)
                .str(&r.name)
                .u32(r.value)
                .u64(r.at)
        })
        .u32(mine.rank)
        .u32(mine.value)
        .u64(mine.at)
        .into_bytes()
}

pub mod client {
    use game_core::ranking::{Board, Mine, Row};

    use super::*;

    pub fn ranking_tab(tab: u8) -> Vec<u8> {
        vec![tab]
    }

    /// `(mã tab, tên, tên cột)`.
    pub fn ranking_tabs(payload: &[u8]) -> Option<Vec<(u8, String, String)>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u8(|rd| Some((rd.u8()?, rd.str()?, rd.str()?)))?;
        rd.done().then_some(v)
    }

    pub fn ranking_list(payload: &[u8]) -> Option<Board> {
        let mut rd = Reader::new(payload);
        let tab = rd.u8()?;
        let rows = rd.list_u8(|rd| {
            Some(Row {
                rank: rd.u32()?,
                id: rd.u64()? as i64,
                name: rd.str()?,
                value: rd.u32()?,
                at: rd.u64()?,
            })
        })?;
        let mine = Mine {
            rank: rd.u32()?,
            value: rd.u32()?,
            at: rd.u64()?,
        };
        rd.done().then_some(Board { tab, rows, mine })
    }
}
