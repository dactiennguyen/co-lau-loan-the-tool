//! Chi tiết một sứ quân (lệnh 2, `sqx.a(I)`; hộp `com.g.r.sqbg` của game gốc mở khi chạm một dòng danh sách):
//! `docs/app/events/22-su-quan.md#sqn-chi-tiết-sứ-quân`.

use super::{Admission, Book};

/// Các trường của `sqn` (`a`…`m`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Detail {
    pub id: u32,
    pub name: String,
    pub flag: u8,
    pub level: u8,
    pub prestige: u64,
    pub members: u8,
    pub capacity: u8,
    pub admission: Admission,
    pub min_level: u16,
    pub leader: String,
    pub notice: String,
    /// `viewer` đang có đơn còn hạn ở sứ quân này.
    pub applied: bool,
    /// Hạng ở tab Sứ quân của BXH (từ 1), 0 khi ngoài top ([`crate::ranking::TOP`]); hộp chỉ ghi ", hạng m" khi m > 0.
    pub rank: u16,
}

impl Book {
    /// Chi tiết sứ quân `id` cho `viewer`; `None` khi không có hay đang giải tán (danh sách cũng không hiện).
    pub fn detail(&self, id: u32, viewer: i64, now: u64) -> Option<Detail> {
        let c = self.clans.get(&id).filter(|c| !c.disbanding())?;
        let rank = self
            .ranking()
            .iter()
            .take(crate::ranking::TOP)
            .position(|r| r.id == id)
            .map_or(0, |i| i as u16 + 1);
        let applied = c
            .applications
            .iter()
            .any(|a| a.id == viewer && a.at.saturating_add(super::APPLICATION_MS) > now);
        Some(Detail {
            id: c.id,
            name: c.name.clone(),
            flag: c.flag,
            level: c.level,
            prestige: c.prestige,
            members: c.members.len().min(u8::MAX as usize) as u8,
            capacity: c.capacity(&self.core).min(u8::MAX as usize) as u8,
            admission: c.admission,
            min_level: c.min_level,
            leader: c.leader().map(|m| m.name.clone()).unwrap_or_default(),
            notice: c.notice.clone(),
            applied,
            rank,
        })
    }
}
