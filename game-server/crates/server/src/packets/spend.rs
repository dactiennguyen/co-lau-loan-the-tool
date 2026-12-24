//! Gói Mốc tiêu Kim (README.md, bảng giao thức; docs/rules/spend.md#gói).

use game_core::data::Catalog;
use game_core::model::Spend;
use game_core::spend::{self, SpendRules, View};
use game_core::wallet::Currency;

use crate::prelude::*;

/// SpendInfo của một nhân vật lúc `now`: `u8 trạng thái (0 không có đợt: hết gói, 1 sắp mở, 2 đang diễn ra), u64 bắt đầu,
/// u64 kết thúc (ms Unix), u64 Kim đã tiêu trong đợt, str ghi chú, u8 n, n × mốc` theo số Kim tăng dần. **Mốc**: `u32 mã, u32
/// số Kim cần, u8 trạng thái (0 chưa đủ, 1 nhận được, 2 đã nhận), u8 m, m × {u32 mã món (tiền 40, 42), str tên, u32 số lượng,
/// u8 khoá}` (tiền luôn khoá 0).
pub(crate) fn info_body(cat: &Catalog, rules: &SpendRules, s: &Spend, now: u64) -> Vec<u8> {
    view_body(
        cat,
        spend::view(rules, s, now).as_ref(),
        &crate::text::tr(&spend::note(rules)),
    )
}

/// Thân gói của một bảng mốc `v` (SpendInfo, TopupInfo cùng khuôn), `None` là gói tắt; `note`: dòng ghi chú.
pub(crate) fn view_body(cat: &Catalog, v: Option<&View>, note: &str) -> Vec<u8> {
    let Some(v) = v else {
        return off_body();
    };
    let w = Writer::new()
        .u8(v.state.id())
        .u64(v.start)
        .u64(v.end)
        .u64(v.total)
        .str(note);
    let rows = &v.rows[..v.rows.len().min(u8::MAX as usize)];
    rows.iter()
        .fold(w.u8(rows.len() as u8), |w, r| {
            let m = r.milestone;
            let items = &m.items[..m.items.len().min(u8::MAX as usize)];
            let w = w.u32(m.id).u32(m.need).u8(r.status).u8(items.len() as u8);
            items.iter().fold(w, |w, it| {
                let money = Currency::of_item(it.item).is_some();
                w.u32(it.item)
                    .str(&crate::text::item_name(cat, it.item))
                    .u32(it.qty)
                    .u8((it.locked && !money) as u8)
            })
        })
        .into_bytes()
}

/// SpendInfo (TopupInfo) khi không có đợt: client ẩn tab Mốc tiêu (Mốc nạp).
pub(crate) fn off_body() -> Vec<u8> {
    vec![0]
}

pub mod client {
    use super::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct SpendRow {
        pub id: u32,
        pub need: u32,
        pub status: u8,
        /// `(mã, tên, số lượng, khoá)`.
        pub items: Vec<(u32, String, u32, bool)>,
    }

    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct SpendInfo {
        pub state: u8,
        pub start: u64,
        pub end: u64,
        pub total: u64,
        pub note: String,
        pub rows: Vec<SpendRow>,
    }

    /// SpendClaim: mã mốc, 0 là mọi mốc nhận được.
    pub fn spend_claim(id: u32) -> Vec<u8> {
        Writer::new().u32(id).into_bytes()
    }

    pub fn spend_info(payload: &[u8]) -> Option<SpendInfo> {
        let mut rd = Reader::new(payload);
        let state = rd.u8()?;
        if state == 0 {
            return rd.done().then(SpendInfo::default);
        }
        let (start, end, total, note) = (rd.u64()?, rd.u64()?, rd.u64()?, rd.str()?);
        let rows = rd.list_u8(|rd| {
            Some(SpendRow {
                id: rd.u32()?,
                need: rd.u32()?,
                status: rd.u8()?,
                items: rd.list_u8(|rd| Some((rd.u32()?, rd.str()?, rd.u32()?, rd.u8()? != 0)))?,
            })
        })?;
        rd.done().then_some(SpendInfo {
            state,
            start,
            end,
            total,
            note,
            rows,
        })
    }
}
