//! Bảng xếp hạng của `MemoryStore`: cùng luật xếp với PostgreSQL (`game_core::ranking`).

use std::collections::HashMap;

use game_core::common::time::now_ms;
use game_core::model::Player;
use game_core::ranking::{self, Entry, Mine, Row, Source};

use super::{Memory, MemoryStore};
use crate::{BoxFuture, RankingStore, StoreError};

/// Mốc của một nhân vật, như các cột `level_reached_at`, `equip_plus`, `plus_reached_at` (migration 0016) và
/// `fame_reached_at` (migration 0058).
#[derive(Debug, Clone, Copy, Default)]
pub(crate) struct Stamps {
    level_at: u64,
    plus: u32,
    plus_at: u64,
    fame_at: u64,
}

pub(crate) fn created(stamps: &mut HashMap<i64, Stamps>, id: i64) {
    stamps.insert(
        id,
        Stamps {
            level_at: now_ms(),
            ..Default::default()
        },
    );
}

/// Sau `update_player`: cấp đổi thì ghi lúc đạt cấp, tổng cấp cường hoá đổi thì ghi lúc đổi, danh vọng đổi thì ghi
/// lúc đổi. `before` là `(cấp, danh vọng)` trước khi sửa.
pub(crate) fn stamp(stamps: &mut HashMap<i64, Stamps>, before: (u16, u32), after: &Player) {
    let s = stamps.entry(after.character.id).or_default();
    let now = now_ms();
    if after.character.level != before.0 {
        s.level_at = now;
    }
    if after.character.fame != before.1 {
        s.fame_at = now;
    }
    let plus = ranking::total_plus(&after.equipment);
    if plus != s.plus {
        (s.plus, s.plus_at) = (plus, now);
    }
}

fn entries(m: &Memory) -> Vec<Entry> {
    m.characters
        .iter()
        .map(|c| {
            let s = m.stamps.get(&c.id).copied().unwrap_or_default();
            Entry {
                id: c.id,
                name: c.name.clone(),
                element: c.element,
                level: c.level,
                level_at: s.level_at,
                plus: s.plus,
                plus_at: s.plus_at,
                fame: c.fame,
                fame_at: s.fame_at,
            }
        })
        .collect()
}

impl RankingStore for MemoryStore {
    fn ranking_top(
        &self,
        src: Source,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Row>, StoreError>> {
        let rows = ranking::top(src, &entries(&self.inner.lock().unwrap()), limit);
        Box::pin(async move { Ok(rows) })
    }

    fn ranking_mine(
        &self,
        src: Source,
        character_id: i64,
    ) -> BoxFuture<'_, Result<Mine, StoreError>> {
        let mine = ranking::mine(src, &entries(&self.inner.lock().unwrap()), character_id);
        Box::pin(async move { Ok(mine) })
    }
}
