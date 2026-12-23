//! Gói Sứ quân thêm ở đợt 2b (giao thức 10): loại 2 Detail của `s2c` 250 (như `sqn` của `s2c/1265`, lệnh 2) và `s2c` 252
//! ClanChat (như `s2c/1266`). docs/rules/clan.md#giao-thức.

use game_core::clan::{ChatLine, ChatText, Detail};

use crate::prelude::*;

/// Loại Detail của gói Clan (= số lệnh 2 như game gốc).
pub(crate) const DETAIL: u8 = 2;

/// Detail: `u32 mã, str tên, u8 cờ, u8 cấp, u64 Thanh thế, u8 quân số, u8 tối đa, u8 cách nhận, u16 cấp tối thiểu,
/// str Chủ soái, str cáo thị, u8 đã xin, u16 hạng (0 = ngoài top)` (thứ tự trường `a`…`m` của `sqn`).
pub(crate) fn detail_body(d: &Detail) -> Vec<u8> {
    Writer::new()
        .u8(DETAIL)
        .u32(d.id)
        .str(&d.name)
        .u8(d.flag)
        .u8(d.level)
        .u64(d.prestige)
        .u8(d.members)
        .u8(d.capacity)
        .u8(d.admission.id())
        .u16(d.min_level)
        .str(&d.leader)
        .str(&d.notice)
        .u8(d.applied as u8)
        .u16(d.rank)
        .into_bytes()
}

/// ClanChat: `u8 thay (1 = client xoá kênh sứ quân rồi thêm), u8 n, n × {u64 lúc (ms), u64 mã người nói (0 hệ thống),
/// str tên, u8 chức, str chữ}`, dòng cũ trước. Dòng hệ thống dịch lúc gửi.
pub(crate) fn chat_history_body(replace: bool, lines: &[ChatLine]) -> Vec<u8> {
    let lines = &lines[lines.len().saturating_sub(u8::MAX as usize)..];
    lines
        .iter()
        .fold(
            Writer::new().u8(replace as u8).u8(lines.len() as u8),
            |w, l| {
                let text = match &l.text {
                    ChatText::Said(t) => t.clone(),
                    ChatText::System(s) => crate::text::tr(s),
                };
                w.u64(l.at)
                    .u64(l.from.max(0) as u64)
                    .str(&l.name)
                    .u8(l.role.id())
                    .str(&text)
            },
        )
        .into_bytes()
}

/// Lệnh Detail và đọc gói Detail, ClanChat cho test.
pub mod client {
    use crate::prelude::*;

    /// Lệnh 2: `u32 mã sứ quân`.
    pub fn detail(clan: u32) -> Vec<u8> {
        Writer::new().u8(super::DETAIL).u32(clan).into_bytes()
    }

    /// Detail đã đọc.
    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct Detail {
        pub id: u32,
        pub name: String,
        pub flag: u8,
        pub level: u8,
        pub prestige: u64,
        pub members: u8,
        pub capacity: u8,
        pub admission: u8,
        pub min_level: u16,
        pub leader: String,
        pub notice: String,
        pub applied: bool,
        pub rank: u16,
    }

    pub fn detail_of(payload: &[u8]) -> Option<Detail> {
        let mut rd = Reader::new(payload);
        if rd.u8()? != super::DETAIL {
            return None;
        }
        let d = Detail {
            id: rd.u32()?,
            name: rd.str()?,
            flag: rd.u8()?,
            level: rd.u8()?,
            prestige: rd.u64()?,
            members: rd.u8()?,
            capacity: rd.u8()?,
            admission: rd.u8()?,
            min_level: rd.u16()?,
            leader: rd.str()?,
            notice: rd.str()?,
            applied: rd.u8()? != 0,
            rank: rd.u16()?,
        };
        rd.done().then_some(d)
    }

    /// Một dòng ClanChat: `(lúc, mã người nói, tên, chức, chữ)`.
    pub type ChatRow = (u64, i64, String, u8, String);

    /// ClanChat: `(thay, dòng)`.
    pub fn chat_history(payload: &[u8]) -> Option<(bool, Vec<ChatRow>)> {
        let mut rd = Reader::new(payload);
        let replace = rd.u8()? != 0;
        let v = rd.list_u8(|r| Some((r.u64()?, r.u64()? as i64, r.str()?, r.u8()?, r.str()?)))?;
        rd.done().then_some((replace, v))
    }
}
