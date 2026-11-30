//! Phần quản trị của `MemoryStore` (`crate::admin`).

use game_core::data::Catalog;
use game_core::model::{Account, Player};

use super::MemoryStore;
use crate::admin::*;
use crate::{BoxFuture, StoreError};

impl AdminStore for MemoryStore {
    fn audit(&self, mut entry: AuditEntry) -> BoxFuture<'_, Result<u64, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        entry.id = m.audit.len() as u64 + 1;
        let id = entry.id;
        m.audit.push(entry);
        Box::pin(async move { Ok(id) })
    }

    fn audit_list(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<AuditPage, StoreError>> {
        let m = self.inner.lock().unwrap();
        let rows = m
            .audit
            .iter()
            .rev()
            .skip(offset)
            .take(limit.min(AUDIT_MAX))
            .cloned()
            .collect();
        let total = m.audit.len() as u64;
        Box::pin(async move { Ok(AuditPage { rows, total }) })
    }

    fn search<'a>(
        &'a self,
        query: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<SearchPage, StoreError>> {
        let q = query.trim().to_lowercase();
        let m = self.inner.lock().unwrap();
        let mut hits: Vec<SearchRow> = m
            .characters
            .iter()
            .filter(|c| {
                c.username.to_lowercase().starts_with(&q) || c.name.to_lowercase().starts_with(&q)
            })
            .map(|c| SearchRow {
                character_id: c.id,
                name: c.name.clone(),
                level: c.level,
                map: c.map,
                username: c.username.clone(),
            })
            .collect();
        hits.sort_by_key(|r| r.character_id);
        let total = hits.len() as u64;
        let rows = hits
            .into_iter()
            .skip(offset)
            .take(limit.min(LIST_MAX))
            .collect();
        Box::pin(async move { Ok(SearchPage { rows, total }) })
    }

    fn player(&self, id: i64) -> BoxFuture<'_, Result<Option<(Account, Player)>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let found = m.characters.iter().find(|c| c.id == id).and_then(|c| {
            let a = m.accounts.get(&c.username)?.clone();
            let p = Player {
                character: c.clone(),
                bag: m.bags.get(&id).cloned().unwrap_or_default(),
                quests: m.quests.get(&id).cloned().unwrap_or_default(),
                equipment: m.equipment.get(&id).cloned().unwrap_or_default(),
                skills: m.skills.get(&id).cloned().unwrap_or_default(),
                daily: m.daily.get(&id).copied().unwrap_or_default(),
                welfare: m.welfare.get(&id).cloned().unwrap_or_default(),
            };
            Some((a, p))
        });
        Box::pin(async move { Ok(found) })
    }

    fn lock<'a>(
        &'a self,
        username: &'a str,
        until: u64,
        reason: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| {
            a.locked_until = Some(until);
            a.lock_reason = Some(reason.to_string());
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn unlock<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| {
            a.locked_until = None;
            a.lock_reason = None;
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn quest_steps(&self) -> BoxFuture<'_, Result<Vec<QuestStep>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let mut counts: std::collections::BTreeMap<(u32, u8), u32> = Default::default();
        for q in m.quests.values().flatten().filter(|q| !q.done) {
            *counts.entry((q.quest_id, q.step)).or_default() += 1;
        }
        let mut rows: Vec<QuestStep> = counts
            .into_iter()
            .map(|((quest_id, step), players)| QuestStep {
                quest_id,
                step,
                players,
            })
            .collect();
        rows.sort_by_key(|r| std::cmp::Reverse(r.players));
        Box::pin(async move { Ok(rows) })
    }

    fn market_all(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<ListingPage, StoreError>> {
        let m = self.market.lock().unwrap();
        let total = m.open.len() as u64;
        let rows = m
            .open
            .iter()
            .rev()
            .skip(offset)
            .take(limit.min(LIST_MAX))
            .cloned()
            .collect();
        Box::pin(async move { Ok(ListingPage { rows, total }) })
    }

    fn market_remove<'a>(
        &'a self,
        cat: &'a Catalog,
        id: u64,
        now: u64,
    ) -> BoxFuture<'a, Result<Option<Removed>, StoreError>> {
        let mut m = self.market.lock().unwrap();
        let r = m.open.iter().position(|l| l.id == id).map(|i| {
            let l = m.open.remove(i);
            let mail = self
                .mail
                .lock()
                .unwrap()
                .insert(l.seller_id, removed_mail(cat, &l), now);
            (l, mail)
        });
        Box::pin(async move { Ok(r) })
    }
}
