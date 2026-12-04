//! Chặn chat và báo cáo của `MemoryStore`: cùng luật với PostgreSQL (migration 0043).

use game_core::common::time::now_ms;
use game_core::social::{BlockResult, Blocked, Report, ReportResult};

use super::{Memory, MemoryStore};
use crate::{BoxFuture, SocialStore, StoreError};

/// Một báo cáo trong bộ nhớ.
#[derive(Debug, Clone)]
pub(crate) struct Reported {
    reporter: i64,
    target: i64,
    reason: u8,
    count: u32,
    at: u64,
}

fn name_of(m: &Memory, id: i64) -> Option<String> {
    m.characters
        .iter()
        .find(|c| c.id == id)
        .map(|c| c.name.clone())
}

/// Thêm `target` vào danh sách của `owner` (đã kiểm nhân vật có thật).
fn add(m: &mut Memory, owner: i64, target: i64, max: usize) -> BlockResult {
    let list = m.blocks.entry(owner).or_default();
    if list.contains(&target) {
        BlockResult::Done
    } else if list.len() >= max {
        BlockResult::Full
    } else {
        list.push(target);
        BlockResult::Done
    }
}

impl SocialStore for MemoryStore {
    fn blocks(&self, owner: i64) -> BoxFuture<'_, Result<Vec<Blocked>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let list = m
            .blocks
            .get(&owner)
            .into_iter()
            .flatten()
            .filter_map(|id| name_of(&m, *id).map(|name| Blocked { id: *id, name }))
            .collect();
        Box::pin(async move { Ok(list) })
    }

    fn block(
        &self,
        owner: i64,
        target: i64,
        max: usize,
    ) -> BoxFuture<'_, Result<BlockResult, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let r = if name_of(&m, target).is_none() {
            BlockResult::NoSuchCharacter
        } else {
            add(&mut m, owner, target, max)
        };
        Box::pin(async move { Ok(r) })
    }

    fn unblock(&self, owner: i64, target: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let had = m.blocks.get_mut(&owner).is_some_and(|list| {
            let n = list.len();
            list.retain(|id| *id != target);
            list.len() != n
        });
        Box::pin(async move { Ok(had) })
    }

    fn report(
        &self,
        reporter: i64,
        target: i64,
        reason: u8,
        max_blocks: usize,
    ) -> BoxFuture<'_, Result<ReportResult, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let r = if name_of(&m, target).is_none() {
            ReportResult::NoSuchCharacter
        } else {
            let at = now_ms();
            match m
                .reports
                .iter_mut()
                .find(|r| r.reporter == reporter && r.target == target)
            {
                Some(r) => {
                    r.reason = reason;
                    r.count = r.count.saturating_add(1);
                    r.at = at;
                }
                None => m.reports.push(Reported {
                    reporter,
                    target,
                    reason,
                    count: 1,
                    at,
                }),
            }
            let blocked = add(&mut m, reporter, target, max_blocks) == BlockResult::Done;
            ReportResult::Done { blocked }
        };
        Box::pin(async move { Ok(r) })
    }

    fn reports(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<(Vec<Report>, u64), StoreError>> {
        let m = self.inner.lock().unwrap();
        let mut all: Vec<&Reported> = m.reports.iter().collect();
        all.sort_by(|a, b| b.at.cmp(&a.at).then(b.reporter.cmp(&a.reporter)));
        let total = all.len() as u64;
        let page = all
            .into_iter()
            .skip(offset)
            .take(limit)
            .map(|r| Report {
                reporter_id: r.reporter,
                reporter: name_of(&m, r.reporter).unwrap_or_default(),
                target_id: r.target,
                target: name_of(&m, r.target).unwrap_or_default(),
                reason: r.reason,
                count: r.count,
                at: r.at,
            })
            .collect();
        Box::pin(async move { Ok((page, total)) })
    }
}
