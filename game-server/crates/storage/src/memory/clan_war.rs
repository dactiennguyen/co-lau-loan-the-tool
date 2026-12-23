//! Tranh Bá Sứ Quân của `MemoryStore` (`crate::clan_war`); khoá riêng, không giữ cùng khoá khác.

use std::collections::BTreeMap;

use game_core::clan::war::{WarClan, WarMail, WarPerson, WarResult};

use super::MemoryStore;
use crate::{BoxFuture, ClanWarStore, StoreError, WarMailRow};

#[derive(Default)]
pub(crate) struct MemoryClanWar {
    people: BTreeMap<(i64, i64), WarPerson>,
    clans: BTreeMap<(i64, u32), WarClan>,
    results: BTreeMap<i64, WarResult>,
    mails: BTreeMap<(i64, u8, i64), WarMailRow>,
}

impl ClanWarStore for MemoryStore {
    fn clan_war_load(
        &self,
        week: i64,
    ) -> BoxFuture<'_, Result<crate::clan_war::WarRows, StoreError>> {
        let w = self.clan_war.lock().unwrap();
        let people = w
            .people
            .range((week, i64::MIN)..=(week, i64::MAX))
            .map(|(_, p)| p.clone())
            .collect();
        let clans = w
            .clans
            .range((week, 0)..=(week, u32::MAX))
            .map(|(_, c)| c.clone())
            .collect();
        Box::pin(async move { Ok((people, clans)) })
    }

    fn clan_war_save<'a>(
        &'a self,
        week: i64,
        people: &'a [WarPerson],
        clans: &'a [WarClan],
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        let mut w = self.clan_war.lock().unwrap();
        for p in people {
            w.people.insert((week, p.character), p.clone());
        }
        for c in clans {
            w.clans.insert((week, c.clan), c.clone());
        }
        Box::pin(async { Ok(()) })
    }

    fn clan_war_settle<'a>(
        &'a self,
        result: &'a WarResult,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        self.clan_war
            .lock()
            .unwrap()
            .results
            .insert(result.week, result.clone());
        Box::pin(async { Ok(()) })
    }

    fn clan_war_result(
        &self,
        week: Option<i64>,
    ) -> BoxFuture<'_, Result<Option<WarResult>, StoreError>> {
        let w = self.clan_war.lock().unwrap();
        let r = match week {
            Some(k) => w.results.get(&k).cloned(),
            None => w.results.values().next_back().cloned(),
        };
        #[cfg(feature = "fail-points")]
        if let Some(r) = &r {
            let bad = self
                .fail_clan_war_result
                .load(std::sync::atomic::Ordering::SeqCst);
            if bad == r.week {
                let week = r.week;
                return Box::pin(async move {
                    Err(StoreError::Backend(format!(
                        "clan_war_results: cột pending của tuần {week} không đọc được: thử lỗi"
                    )))
                });
            }
        }
        Box::pin(async move { Ok(r) })
    }

    fn clan_war_unmailed_weeks(&self, limit: usize) -> BoxFuture<'_, Result<Vec<i64>, StoreError>> {
        let v: Vec<i64> = self
            .clan_war
            .lock()
            .unwrap()
            .results
            .values()
            .filter(|r| !r.mailed)
            .map(|r| r.week)
            .take(limit)
            .collect();
        Box::pin(async move { Ok(v) })
    }

    fn clan_war_open_weeks(&self) -> BoxFuture<'_, Result<Vec<i64>, StoreError>> {
        let w = self.clan_war.lock().unwrap();
        let weeks: std::collections::BTreeSet<i64> = w
            .people
            .keys()
            .map(|k| k.0)
            .chain(w.clans.keys().map(|k| k.0))
            .filter(|k| !w.results.contains_key(k))
            .collect();
        let v = weeks.into_iter().collect();
        Box::pin(async move { Ok(v) })
    }

    fn clan_war_results(&self, limit: usize) -> BoxFuture<'_, Result<Vec<WarResult>, StoreError>> {
        let v = self
            .clan_war
            .lock()
            .unwrap()
            .results
            .values()
            .rev()
            .take(limit)
            .cloned()
            .collect();
        Box::pin(async move { Ok(v) })
    }

    fn clan_war_mailed<'a>(
        &'a self,
        mail: &'a WarMail,
        at: u64,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        self.clan_war
            .lock()
            .unwrap()
            .mails
            .entry((mail.week, mail.board.id(), mail.character))
            .or_insert_with(|| WarMailRow {
                mail: mail.clone(),
                sent_at: at,
            });
        Box::pin(async { Ok(()) })
    }

    fn clan_war_mails(&self, week: i64) -> BoxFuture<'_, Result<Vec<WarMailRow>, StoreError>> {
        let mut v: Vec<WarMailRow> = self
            .clan_war
            .lock()
            .unwrap()
            .mails
            .values()
            .filter(|r| r.mail.week == week)
            .cloned()
            .collect();
        v.sort_by(|a, b| {
            (a.mail.board.id(), a.mail.rank, &a.mail.name).cmp(&(
                b.mail.board.id(),
                b.mail.rank,
                &b.mail.name,
            ))
        });
        Box::pin(async move { Ok(v) })
    }

    fn clan_war_mail_counts<'a>(
        &'a self,
        weeks: &'a [i64],
    ) -> BoxFuture<'a, Result<Vec<(i64, u32)>, StoreError>> {
        let mut by: std::collections::BTreeMap<i64, u32> = std::collections::BTreeMap::new();
        for r in self.clan_war.lock().unwrap().mails.values() {
            if weeks.contains(&r.mail.week) {
                *by.entry(r.mail.week).or_default() += 1;
            }
        }
        Box::pin(async move { Ok(by.into_iter().collect()) })
    }
}
