//! Lịch sử phiên boss thế giới của `MemoryStore` (`crate::boss`); khoá riêng, không giữ cùng khoá khác.

use game_core::boss::{HistoryPage, Record};

use super::MemoryStore;
use crate::{BossStore, BoxFuture, StoreError, BOSS_PAGE_MAX};

impl BossStore for MemoryStore {
    fn boss_session_insert<'a>(&'a self, r: &'a Record) -> BoxFuture<'a, Result<u64, StoreError>> {
        let mut rows = self.boss.lock().unwrap();
        let id = match rows
            .iter()
            .find(|x| x.spawn == r.spawn && x.started == r.started)
        {
            Some(x) => x.id,
            None => {
                let id = rows.len() as u64 + 1;
                rows.push(Record { id, ..r.clone() });
                id
            }
        };
        Box::pin(async move { Ok(id) })
    }

    fn boss_sessions(
        &self,
        spawn: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage, StoreError>> {
        let rows = self.boss.lock().unwrap();
        let mut all: Vec<&Record> = rows
            .iter()
            .filter(|r| spawn.is_none_or(|s| r.spawn == s))
            .collect();
        all.sort_by_key(|r| std::cmp::Reverse((r.started, r.id)));
        let page = HistoryPage {
            total: all.len() as u64,
            rows: all
                .into_iter()
                .skip(offset)
                .take(limit.min(BOSS_PAGE_MAX))
                .map(Record::summary)
                .collect(),
        };
        Box::pin(async move { Ok(page) })
    }

    fn boss_session(&self, id: u64) -> BoxFuture<'_, Result<Option<Record>, StoreError>> {
        let r = self
            .boss
            .lock()
            .unwrap()
            .iter()
            .find(|r| r.id == id)
            .cloned();
        Box::pin(async move { Ok(r) })
    }
}
