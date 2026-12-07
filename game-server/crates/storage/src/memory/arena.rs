//! Đấu Trường xếp hạng của `MemoryStore`: cùng luật với PostgreSQL (migration 0048).

use game_core::arena::ranked::{Bracket, Entry, Standing};

use super::MemoryStore;
use crate::{ArenaStore, BoxFuture, StoreError};

impl ArenaStore for MemoryStore {
    fn arena_standing(
        &self,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Option<Standing>, StoreError>> {
        let s = self.inner.lock().unwrap().arena.get(&character_id).cloned();
        Box::pin(async move { Ok(s) })
    }

    fn arena_save(
        &self,
        character_id: i64,
        standing: Standing,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        if m.characters.iter().any(|c| c.id == character_id) {
            m.arena.insert(character_id, standing);
        }
        Box::pin(async move { Ok(()) })
    }

    fn arena_save_pair(
        &self,
        a: (i64, Standing),
        b: (i64, Standing),
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        for (id, s) in [a, b] {
            if m.characters.iter().any(|c| c.id == id) {
                m.arena.insert(id, s);
            }
        }
        Box::pin(async move { Ok(()) })
    }

    fn arena_rank(
        &self,
        week: i64,
        bracket: Bracket,
        character_id: i64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        let m = self.inner.lock().unwrap();
        let entries: Vec<Entry> = m
            .arena
            .iter()
            .filter(|(id, s)| {
                s.week == week && s.bracket == bracket && m.characters.iter().any(|c| c.id == **id)
            })
            .map(|(id, s)| Entry {
                id: *id,
                name: String::new(),
                standing: s.clone(),
            })
            .collect();
        let rank = game_core::arena::ranked::rank_of(&entries, week, bracket, character_id);
        Box::pin(async move { Ok(rank) })
    }

    fn arena_entries(
        &self,
        week: i64,
        bracket: Bracket,
    ) -> BoxFuture<'_, Result<Vec<Entry>, StoreError>> {
        #[cfg(feature = "fail-points")]
        if self
            .fail_arena_entries
            .load(std::sync::atomic::Ordering::SeqCst)
        {
            return Box::pin(async { Err(StoreError::Backend("thử lỗi".into())) });
        }
        let m = self.inner.lock().unwrap();
        let mut v: Vec<Entry> = m
            .arena
            .iter()
            .filter(|(_, s)| s.week == week && s.bracket == bracket)
            .filter_map(|(id, s)| {
                let c = m.characters.iter().find(|c| c.id == *id)?;
                Some(Entry {
                    id: *id,
                    name: c.name.clone(),
                    standing: s.clone(),
                })
            })
            .collect();
        v.sort_by_key(|e| e.id);
        Box::pin(async move { Ok(v) })
    }

    fn arena_week_paid(&self, week: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let paid = self.inner.lock().unwrap().arena_weeks_paid.contains(&week);
        Box::pin(async move { Ok(paid) })
    }

    fn arena_set_week_paid(&self, week: i64, _at: u64) -> BoxFuture<'_, Result<(), StoreError>> {
        self.inner.lock().unwrap().arena_weeks_paid.insert(week);
        Box::pin(async { Ok(()) })
    }
}
