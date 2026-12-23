//! Thông báo hẹn giờ của `MemoryStore` (`crate::announce`); khoá riêng, không giữ cùng khoá khác.

use game_core::announce::Announcement;

use super::MemoryStore;
use crate::{AnnounceStore, BoxFuture, StoreError};

#[derive(Default)]
pub(crate) struct MemoryAnnounce {
    last_id: u64,
    rows: Vec<Announcement>,
}

impl MemoryStore {
    /// Sửa dòng `id` dưới khoá; `None` khi không có.
    fn with_announcement<T>(&self, id: u64, f: impl FnOnce(&mut Announcement) -> T) -> Option<T> {
        let mut m = self.announce.lock().unwrap();
        m.rows.iter_mut().find(|a| a.id == id).map(f)
    }
}

impl AnnounceStore for MemoryStore {
    fn announcements(&self) -> BoxFuture<'_, Result<Vec<Announcement>, StoreError>> {
        let rows = self.announce.lock().unwrap().rows.clone();
        Box::pin(async move { Ok(rows) })
    }

    fn announcement(&self, id: u64) -> BoxFuture<'_, Result<Option<Announcement>, StoreError>> {
        let a = self.with_announcement(id, |a| a.clone());
        Box::pin(async move { Ok(a) })
    }

    fn announcement_insert(
        &self,
        mut a: Announcement,
    ) -> BoxFuture<'_, Result<Announcement, StoreError>> {
        let mut m = self.announce.lock().unwrap();
        m.last_id += 1;
        a.id = m.last_id;
        m.rows.push(a.clone());
        Box::pin(async move { Ok(a) })
    }

    fn announcement_update<'a>(
        &'a self,
        a: &'a Announcement,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let ok = self
            .with_announcement(a.id, |row| {
                row.text = a.text.clone();
                row.start_at = a.start_at;
                row.end_at = a.end_at;
                row.repeat = a.repeat;
                row.mail_title = a.mail_title.clone();
                row.enabled = a.enabled;
                row.last_slot = a.last_slot;
                row.updated_by = a.updated_by.clone();
                row.updated_at = a.updated_at;
            })
            .is_some();
        Box::pin(async move { Ok(ok) })
    }

    fn announcement_delete(&self, id: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut m = self.announce.lock().unwrap();
        let before = m.rows.len();
        m.rows.retain(|a| a.id != id);
        let ok = m.rows.len() < before;
        Box::pin(async move { Ok(ok) })
    }

    fn announcement_claim(
        &self,
        id: u64,
        slot: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        let ok = self
            .with_announcement(id, |a| {
                let free = a.enabled && a.last_slot.is_none_or(|last| last < slot);
                if free {
                    a.last_slot = Some(slot);
                    a.sent_at = Some(now);
                    a.sent_count += 1;
                }
                free
            })
            .unwrap_or(false);
        Box::pin(async move { Ok(ok) })
    }

    fn announcement_sent(&self, id: u64, now: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let ok = self
            .with_announcement(id, |a| {
                a.sent_at = Some(now);
                a.sent_count += 1;
            })
            .is_some();
        Box::pin(async move { Ok(ok) })
    }

    fn announcement_mail_claim(
        &self,
        id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        let ok = self
            .with_announcement(id, |a| {
                let free = a.mailed_at.is_none();
                if free {
                    a.mailed_at = Some(now);
                }
                free
            })
            .unwrap_or(false);
        Box::pin(async move { Ok(ok) })
    }
}
