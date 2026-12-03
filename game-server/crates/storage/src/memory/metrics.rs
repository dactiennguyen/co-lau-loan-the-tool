//! Số liệu vận hành của `MemoryStore`.

use std::collections::BTreeMap;

use super::MemoryStore;
use crate::metrics::{Cohort, DayCount, MetricsStore, ONLINE_KEEP_MS};
use crate::{BoxFuture, StoreError};

#[derive(Default)]
pub(crate) struct MemoryMetrics {
    /// (ngày, tài khoản) → (đăng ký, vào game).
    days: BTreeMap<(i64, String), (bool, bool)>,
    online: BTreeMap<u64, u32>,
}

impl MemoryMetrics {
    fn active(&self, day: i64, user: &str) -> bool {
        self.days.get(&(day, user.to_string())).is_some_and(|d| d.1)
    }
}

impl MetricsStore for MemoryStore {
    fn mark_signup<'a>(
        &'a self,
        username: &'a str,
        day: i64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        self.metrics
            .lock()
            .unwrap()
            .days
            .entry((day, username.to_string()))
            .or_default()
            .0 = true;
        Box::pin(async { Ok(()) })
    }

    fn mark_active<'a>(
        &'a self,
        username: &'a str,
        day: i64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        self.metrics
            .lock()
            .unwrap()
            .days
            .entry((day, username.to_string()))
            .or_default()
            .1 = true;
        Box::pin(async { Ok(()) })
    }

    fn sample_online(&self, at: u64, online: u32) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.metrics.lock().unwrap();
        m.online.insert(at, online);
        let keep = at.saturating_sub(ONLINE_KEEP_MS);
        m.online.retain(|&t, _| t >= keep);
        Box::pin(async { Ok(()) })
    }

    fn online_samples(
        &self,
        from: u64,
        to: u64,
    ) -> BoxFuture<'_, Result<Vec<(u64, u32)>, StoreError>> {
        let out = if from > to {
            Vec::new()
        } else {
            let m = self.metrics.lock().unwrap();
            m.online.range(from..=to).map(|(&t, &n)| (t, n)).collect()
        };
        Box::pin(async move { Ok(out) })
    }

    fn day_counts(&self, from: i64, to: i64) -> BoxFuture<'_, Result<Vec<DayCount>, StoreError>> {
        let m = self.metrics.lock().unwrap();
        let mut by_day: BTreeMap<i64, DayCount> = BTreeMap::new();
        for ((day, _), &(signup, active)) in &m.days {
            if *day < from || *day > to {
                continue;
            }
            let c = by_day.entry(*day).or_insert(DayCount {
                day: *day,
                ..Default::default()
            });
            c.signups += signup as u32;
            c.active += active as u32;
        }
        let out: Vec<DayCount> = by_day.into_values().collect();
        Box::pin(async move { Ok(out) })
    }

    fn cohorts(&self, from: i64, to: i64) -> BoxFuture<'_, Result<Vec<Cohort>, StoreError>> {
        let m = self.metrics.lock().unwrap();
        let mut by_day: BTreeMap<i64, Cohort> = BTreeMap::new();
        for ((day, user), &(signup, _)) in &m.days {
            if !signup || *day < from || *day > to {
                continue;
            }
            let c = by_day.entry(*day).or_insert(Cohort {
                day: *day,
                ..Default::default()
            });
            c.size += 1;
            c.d1 += m.active(day + 1, user) as u32;
            c.d7 += m.active(day + 7, user) as u32;
            c.d30 += m.active(day + 30, user) as u32;
        }
        let out: Vec<Cohort> = by_day.into_values().collect();
        Box::pin(async move { Ok(out) })
    }
}
