//! Thanh vàng của `MemoryStore` (`crate::gold_bar`). Thứ tự khoá: `inner` → `gold_bar`.

use std::collections::HashMap;

use game_core::common::text::fold;
use game_core::common::Date;

use super::MemoryStore;
use crate::{
    BoxFuture, GoldBarFilter, GoldBarRow, GoldBarStore, GoldBarUpdate, HistoryPage, StoreError,
    HISTORY_PAGE_MAX,
};

#[derive(Default)]
pub(crate) struct MemoryGoldBar {
    /// Ngày nhận thưởng lần đầu gần nhất của từng tài khoản.
    first_days: HashMap<String, Date>,
    rows: Vec<GoldBarRow>,
}

fn starts(x: &str, q: &str) -> bool {
    fold(x).starts_with(&fold(q))
}

impl GoldBarStore for MemoryStore {
    fn gold_bar_exchange<'a>(
        &'a self,
        character_id: i64,
        at: u64,
        f: GoldBarUpdate<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        // Giữ cả hai khoá suốt lúc chạy `f`, như transaction của PgStore.
        let r = self.with_player(character_id, |p| {
            let mut g = self.gold_bar.lock().unwrap();
            let username = p.character.username.clone();
            let mut first_day = g.first_days.get(&username).copied();
            let done = f(p, &mut first_day);
            match first_day {
                Some(d) => g.first_days.insert(username.clone(), d),
                None => g.first_days.remove(&username),
            };
            for exchange in done {
                let id = g.rows.last().map_or(0, |r| r.id) + 1;
                g.rows.push(GoldBarRow {
                    id,
                    at,
                    username: username.clone(),
                    character_id,
                    name: String::new(),
                    exchange,
                });
            }
        });
        Box::pin(async move { r })
    }

    fn gold_bar_first_day<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Date>, StoreError>> {
        let d = self
            .gold_bar
            .lock()
            .unwrap()
            .first_days
            .get(username)
            .copied();
        Box::pin(async move { Ok(d) })
    }

    fn gold_bar_log<'a>(
        &'a self,
        f: &'a GoldBarFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<GoldBarRow>, StoreError>> {
        let names = self.names();
        let g = self.gold_bar.lock().unwrap();
        let mut all: Vec<GoldBarRow> = g
            .rows
            .iter()
            .filter(|r| f.matches(r))
            .map(|r| GoldBarRow {
                name: names.get(&r.character_id).cloned().unwrap_or_default(),
                ..r.clone()
            })
            .filter(|r| f.name.as_deref().is_none_or(|q| starts(&r.name, q)))
            .filter(|r| f.username.as_deref().is_none_or(|q| starts(&r.username, q)))
            .collect();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let page = HistoryPage {
            total: all.len() as u64,
            rows: all
                .into_iter()
                .skip(offset)
                .take(limit.min(HISTORY_PAGE_MAX))
                .collect(),
        };
        Box::pin(async move { Ok(page) })
    }
}
