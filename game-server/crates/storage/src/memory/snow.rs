//! Sự kiện Noel của `MemoryStore`: đọc từ Phúc lợi của các nhân vật.

use game_core::model::Snow;
use game_core::ranking::{self, Mine, Row};

use super::MemoryStore;
use crate::{BoxFuture, SnowNeeds, SnowStats, SnowStore, StoreError};

/// Số đã làm mà một mốc đếm (`hộp` 0 là mọi hộp) và các mốc đã nhận của bảng đó.
type Of = fn(&Snow, u32) -> (u32, &[u32]);

fn boxes(s: &Snow, item: u32) -> (u32, &[u32]) {
    let n = if item == 0 {
        s.boxes
    } else {
        s.opened
            .iter()
            .find(|(i, _)| *i == item)
            .map_or(0, |&(_, n)| n)
    };
    (n, &s.box_claimed)
}

fn built(s: &Snow, _: u32) -> (u32, &[u32]) {
    (s.built, &s.build_claimed)
}

impl SnowStore for MemoryStore {
    fn snow_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>> {
        let owes = |rows: &[(u32, u32, u32)], s: &Snow, of: Of| {
            let (_, claimed) = of(s, 0);
            rows.iter()
                .any(|&(id, need, item)| need <= of(s, item).0 && !claimed.contains(&id))
        };
        let m = self.inner.lock().unwrap();
        let mut ids: Vec<i64> = m
            .welfare
            .iter()
            .filter(|(_, w)| event > 0 && w.snow.event == event)
            .filter(|(_, w)| {
                let s = &w.snow;
                owes(&needs.boxes, s, boxes) || owes(&needs.build, s, built)
            })
            .map(|(id, _)| *id)
            .collect();
        ids.sort_unstable();
        Box::pin(async move { Ok(ids) })
    }

    fn snow_stats<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
        top: u32,
    ) -> BoxFuture<'a, Result<SnowStats, StoreError>> {
        let m = self.inner.lock().unwrap();
        let rows: Vec<(i64, &Snow)> = m
            .welfare
            .iter()
            .filter(|(_, w)| event > 0 && w.snow.event == event)
            .map(|(id, w)| (*id, &w.snow))
            .collect();
        let name = |id: i64| {
            m.characters
                .iter()
                .find(|c| c.id == id)
                .map_or_else(String::new, |c| c.name.clone())
        };
        let mut list: Vec<(i64, String, u32, u32)> = rows
            .iter()
            .map(|(id, s)| (*id, name(*id), s.boxes, s.built))
            .collect();
        list.sort_by_key(|r| (std::cmp::Reverse(r.2), r.0));
        list.truncate(top as usize);
        let count = |needs: &[(u32, u32, u32)], of: Of| {
            needs
                .iter()
                .map(|&(id, need, item)| {
                    let n = |f: &dyn Fn(u32, &[u32]) -> bool| {
                        rows.iter()
                            .filter(|(_, s)| {
                                let (have, claimed) = of(s, item);
                                f(have, claimed)
                            })
                            .count() as u64
                    };
                    (n(&|have, _| have >= need), n(&|_, c| c.contains(&id)))
                })
                .collect()
        };
        let out = SnowStats {
            players: rows.len() as u64,
            boxes: rows.iter().map(|(_, s)| s.boxes as u64).sum(),
            built: rows.iter().map(|(_, s)| s.built as u64).sum(),
            box_milestones: count(&needs.boxes, boxes),
            build_milestones: count(&needs.build, built),
            top: list,
        };
        Box::pin(async move { Ok(out) })
    }

    fn snow_top(&self, event: u64, limit: usize) -> BoxFuture<'_, Result<Vec<Row>, StoreError>> {
        let rows = self.snow_board(event);
        let top = rows
            .into_iter()
            .take(limit)
            .enumerate()
            .map(|(i, (id, name, value, at))| Row {
                rank: i as u32 + 1,
                id,
                name,
                value,
                at,
            })
            .collect();
        Box::pin(async move { Ok(top) })
    }

    fn snow_mine(&self, event: u64, character_id: i64) -> BoxFuture<'_, Result<Mine, StoreError>> {
        let rows = self.snow_board(event);
        let mine = rows
            .iter()
            .position(|r| r.0 == character_id)
            .map_or_else(Mine::default, |i| Mine {
                rank: i as u32 + 1,
                value: rows[i].2,
                at: rows[i].3,
            });
        Box::pin(async move { Ok(mine) })
    }
}

impl MemoryStore {
    /// Mọi người đã đắp trong đợt `event`, theo thứ tự của bảng: `(mã, tên, số khối, lúc đắp lần cuối)`.
    fn snow_board(&self, event: u64) -> Vec<(i64, String, u32, u64)> {
        let m = self.inner.lock().unwrap();
        let mut rows: Vec<(i64, String, u32, u64)> = m
            .welfare
            .iter()
            .filter(|(_, w)| event > 0 && w.snow.event == event && w.snow.built > 0)
            .map(|(id, w)| {
                let name = m
                    .characters
                    .iter()
                    .find(|c| c.id == *id)
                    .map_or_else(String::new, |c| c.name.clone());
                (*id, name, w.snow.built, w.snow.built_at)
            })
            .collect();
        rows.sort_by(|a, b| ranking::order((a.2, a.3, a.0), (b.2, b.3, b.0)));
        rows
    }
}
