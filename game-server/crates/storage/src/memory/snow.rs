//! Sự kiện Noel của `MemoryStore`: đọc từ Phúc lợi của các nhân vật.

use game_core::model::Snow;

use super::MemoryStore;
use crate::{BoxFuture, SnowNeeds, SnowStats, SnowStore, StoreError};

impl SnowStore for MemoryStore {
    fn snow_owed<'a>(
        &'a self,
        event: u64,
        needs: &'a SnowNeeds,
    ) -> BoxFuture<'a, Result<Vec<i64>, StoreError>> {
        let owes = |rows: &[(u32, u32)], have: u32, claimed: &[u32]| {
            rows.iter()
                .any(|(id, need)| *need <= have && !claimed.contains(id))
        };
        let m = self.inner.lock().unwrap();
        let mut ids: Vec<i64> = m
            .welfare
            .iter()
            .filter(|(_, w)| event > 0 && w.snow.event == event)
            .filter(|(_, w)| {
                let s = &w.snow;
                owes(&needs.boxes, s.boxes, &s.box_claimed)
                    || owes(&needs.build, s.built, &s.build_claimed)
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
        let count = |needs: &[(u32, u32)], of: fn(&Snow) -> (u32, &[u32])| {
            needs
                .iter()
                .map(|(id, need)| {
                    let n = |f: &dyn Fn(u32, &[u32]) -> bool| {
                        rows.iter()
                            .filter(|(_, s)| {
                                let (have, claimed) = of(s);
                                f(have, claimed)
                            })
                            .count() as u64
                    };
                    (n(&|have, _| have >= *need), n(&|_, c| c.contains(id)))
                })
                .collect()
        };
        let out = SnowStats {
            players: rows.len() as u64,
            boxes: rows.iter().map(|(_, s)| s.boxes as u64).sum(),
            built: rows.iter().map(|(_, s)| s.built as u64).sum(),
            box_milestones: count(&needs.boxes, |s| (s.boxes, &s.box_claimed)),
            build_milestones: count(&needs.build, |s| (s.built, &s.build_claimed)),
            top: list,
        };
        Box::pin(async move { Ok(out) })
    }
}
