//! Gói Sổ danh hiệu (giao thức 14, docs/rules/arena.md#danh-hiệu) [project đặt: gói `com.g.r.sqi` của game gốc chưa đo].

use game_core::titles;

use crate::prelude::*;

/// Titles: `u64 giờ máy chủ (ms Unix), u16 đang đeo (0 = không đeo), u16 n, n × {u16 danh hiệu, u64 hạn (ms Unix)}`, theo mã
/// danh hiệu. Chỉ có danh hiệu còn hạn lúc `now` (`titles::book`); client tính hạn còn lại = hạn − giờ máy chủ, không dùng
/// đồng hồ máy.
pub(crate) fn titles_body(p: &Player, now: u64) -> Vec<u8> {
    let rows = titles::book(p, now);
    let n = rows.len().min(u16::MAX as usize);
    let worn = u16::try_from(titles::active(&p.character, now)).unwrap_or(0);
    rows[..n]
        .iter()
        .fold(Writer::new().u64(now).u16(worn).u16(n as u16), |w, t| {
            w.u16(u16::try_from(t.title).unwrap_or(0)).u64(t.until)
        })
        .into_bytes()
}

pub mod client {
    use super::*;

    /// Gói Titles đã đọc.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Book {
        /// Giờ máy chủ lúc gửi, ms Unix.
        pub now: u64,
        /// Danh hiệu đang đeo, 0 là không đeo.
        pub worn: u16,
        /// `(danh hiệu, hạn ms Unix)`.
        pub rows: Vec<(u16, u64)>,
    }

    pub fn titles(payload: &[u8]) -> Option<Book> {
        let mut rd = Reader::new(payload);
        let (now, worn) = (rd.u64()?, rd.u16()?);
        let rows = rd.list_u16(|rd| Some((rd.u16()?, rd.u64()?)))?;
        rd.done().then_some(Book { now, worn, rows })
    }

    /// TitleWear: `u16 danh hiệu` cần đeo; 0 là tháo danh hiệu đang đeo.
    pub fn title_wear(title: u16) -> Vec<u8> {
        title.to_be_bytes().to_vec()
    }
}
