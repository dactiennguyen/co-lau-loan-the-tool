//! Chống lập nick của `MemoryStore` (`crate::register_guard`).

use game_core::register_guard::SignupCounts;

use super::MemoryStore;
use crate::register_guard::SIGNUP_KEEP_MS;
use crate::{BoxFuture, GuardSettingsRow, GuardStore, Signup, StoreError};

/// Luật và các lần lập nick `(lúc, ip, dải)`.
#[derive(Debug, Default)]
pub(crate) struct MemoryGuard {
    row: Option<GuardSettingsRow>,
    signups: Vec<(u64, String, String)>,
}

impl GuardStore for MemoryStore {
    fn guard_settings(&self) -> BoxFuture<'_, Result<Option<GuardSettingsRow>, StoreError>> {
        let row = self.guard.lock().unwrap().row.clone();
        Box::pin(async move { Ok(row) })
    }

    fn guard_settings_set(&self, row: GuardSettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        self.guard.lock().unwrap().row = Some(row);
        Box::pin(async move { Ok(()) })
    }

    fn signup_add<'a>(&'a self, s: Signup<'a>) -> BoxFuture<'a, Result<(), StoreError>> {
        let mut g = self.guard.lock().unwrap();
        g.signups
            .retain(|(at, _, _)| s.at.saturating_sub(*at) < SIGNUP_KEEP_MS);
        g.signups
            .push((s.at, s.ip.to_string(), s.subnet.to_string()));
        Box::pin(async move { Ok(()) })
    }

    fn signup_counts<'a>(
        &'a self,
        ip: &'a str,
        subnet: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<SignupCounts, StoreError>> {
        let g = self.guard.lock().unwrap();
        let fresh = g.signups.iter().filter(|(at, _, _)| *at >= since);
        let mut n = SignupCounts::default();
        for (_, i, s) in fresh {
            n.total += 1;
            n.ip += u64::from(i == ip);
            n.subnet += u64::from(s == subnet);
        }
        Box::pin(async move { Ok(n) })
    }
}
