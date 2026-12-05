//! Cảnh báo bất thường của `MemoryStore` (`crate::alerts`): cùng kết quả với PostgreSQL. Mỗi khoá giữ riêng, không lồng.

use std::collections::{BTreeMap, BTreeSet, HashMap};

use game_core::alerts::{
    continues, status_after, Alert, AlertStatus, ExpGain, Found, IpTrade, MoneyNet, RatedGroup,
    TradeVia,
};
use game_core::history::{ActionResult, JournalKind, LoginResult};
use game_core::wallet::{MONEY_LUONG, MONEY_XU};

use super::market::SOLD;
use super::MemoryStore;
use crate::alerts::*;
use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

/// Một cặp (từ, tới, cách): (lần, giá, món, lần cuối).
type Tally = (u64, u64, u64, u64);

impl AlertStore for MemoryStore {
    fn alert_money(
        &self,
        since_day: u64,
        since_hour: u64,
    ) -> BoxFuture<'_, Result<Vec<MoneyNet>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut by: BTreeMap<(i64, u32, String), (i64, i64)> = BTreeMap::new();
        for r in h.items.iter().filter(|r| {
            r.at >= since_day
                && (MONEY_XU..=MONEY_LUONG).contains(&r.item_id)
                && r.source != "admin"
        }) {
            let e = by
                .entry((r.character_id, r.item_id, r.source.clone()))
                .or_default();
            e.1 += r.qty;
            if r.at >= since_hour {
                e.0 += r.qty;
            }
        }
        let out = by
            .into_iter()
            .map(|((character_id, item_id, source), (hour, day))| MoneyNet {
                character_id,
                item_id,
                source,
                hour,
                day,
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_exp(&self, since: u64) -> BoxFuture<'_, Result<Vec<ExpGain>, StoreError>> {
        let mut sums: BTreeMap<i64, i64> = BTreeMap::new();
        {
            let h = self.history.lock().unwrap();
            for b in h.battles.iter().filter(|b| b.at >= since && b.exp > 0) {
                *sums.entry(b.character_id).or_default() += b.exp;
            }
            for j in h
                .journal
                .iter()
                .filter(|j| j.at >= since && j.kind == JournalKind::Exp && j.source != "admin")
            {
                let exp = j.detail["exp"].as_i64().unwrap_or(0);
                if exp > 0 {
                    *sums.entry(j.character_id).or_default() += exp;
                }
            }
        }
        let levels: HashMap<i64, u16> = {
            let m = self.inner.lock().unwrap();
            m.characters.iter().map(|c| (c.id, c.level)).collect()
        };
        let out = sums
            .into_iter()
            .filter_map(|(id, exp)| {
                levels.get(&id).map(|&level| ExpGain {
                    character_id: id,
                    level,
                    exp,
                })
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_rated(&self, since: u64) -> BoxFuture<'_, Result<Vec<RatedGroup>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut by: BTreeMap<(i64, game_core::history::ActionKind, u32), (u64, u64)> =
            BTreeMap::new();
        for r in h.actions.iter().filter(|r| r.at >= since) {
            let Some(rate) = r.action.rate.filter(|x| (1..100).contains(x)) else {
                continue;
            };
            let e = by.entry((r.character_id, r.action.kind, rate)).or_default();
            e.0 += 1;
            if r.action.result == ActionResult::Success {
                e.1 += 1;
            }
        }
        let out = by
            .into_iter()
            .map(
                |((character_id, kind, rate), (rows, successes))| RatedGroup {
                    character_id,
                    kind,
                    rate,
                    rows,
                    successes,
                },
            )
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_trades<'a>(
        &'a self,
        since: u64,
        ignore: &'a [String],
    ) -> BoxFuture<'a, Result<Vec<IpTrade>, StoreError>> {
        let (names, by_user, by_name): (
            HashMap<i64, String>,
            HashMap<String, i64>,
            HashMap<String, i64>,
        ) = {
            let m = self.inner.lock().unwrap();
            (
                m.characters
                    .iter()
                    .map(|c| (c.id, c.name.clone()))
                    .collect(),
                m.characters
                    .iter()
                    .map(|c| (c.username.clone(), c.id))
                    .collect(),
                m.characters
                    .iter()
                    .map(|c| (game_core::model::name_key(&c.name), c.id))
                    .collect(),
            )
        };
        let ips: HashMap<i64, BTreeSet<String>> = {
            let h = self.history.lock().unwrap();
            let mut ips: HashMap<i64, BTreeSet<String>> = HashMap::new();
            for l in h.logins.iter().filter(|l| {
                l.at >= since
                    && matches!(l.result, LoginResult::Ok | LoginResult::Registered)
                    && !l.ip.is_empty()
                    && !ignore.contains(&l.ip)
            }) {
                if let Some(&id) = by_user.get(&l.username) {
                    ips.entry(id).or_default().insert(l.ip.clone());
                }
            }
            ips
        };
        let mut trades: BTreeMap<(i64, i64, TradeVia), Tally> = BTreeMap::new();
        for c in self
            .market
            .lock()
            .unwrap()
            .closed
            .iter()
            .filter(|c| c.status == SOLD && c.at >= since)
        {
            if let Some(b) = c.buyer.filter(|&b| b != c.listing.seller_id) {
                let e = trades
                    .entry((c.listing.seller_id, b, TradeVia::Market))
                    .or_default();
                (e.0, e.1, e.3) = (e.0 + 1, e.1 + c.listing.price, e.3.max(c.at));
            }
        }
        for (from, to, at, items) in self.mail.lock().unwrap().sent_since(since) {
            if let Some(&to) = by_name.get(&game_core::model::name_key(&to)) {
                if to != from {
                    let e = trades.entry((from, to, TradeVia::Mail)).or_default();
                    (e.0, e.2, e.3) = (e.0 + 1, e.2 + items, e.3.max(at));
                }
            }
        }
        let empty = BTreeSet::new();
        let out = trades
            .into_iter()
            .filter_map(|((from, to, via), (count, xu, items, last_at))| {
                let shared: Vec<String> = ips
                    .get(&from)
                    .unwrap_or(&empty)
                    .intersection(ips.get(&to).unwrap_or(&empty))
                    .cloned()
                    .collect();
                (!shared.is_empty()).then(|| IpTrade {
                    from,
                    from_name: names.get(&from).cloned().unwrap_or_default(),
                    to,
                    to_name: names.get(&to).cloned().unwrap_or_default(),
                    via,
                    count,
                    xu,
                    items,
                    ips: shared,
                    last_at,
                })
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_record(
        &self,
        found: Found,
        now: u64,
        span_ms: u64,
    ) -> BoxFuture<'_, Result<Recorded, StoreError>> {
        let mut list = self.alerts.lock().unwrap();
        let last = list
            .iter_mut()
            .filter(|a| a.rule == found.rule && a.character_id == found.character_id)
            .max_by_key(|a| a.id);
        let r = match last {
            Some(a) if continues(a.status, a.last_seen, now, span_ms) => {
                a.status = status_after(a.status, a.severity, found.severity);
                a.severity = found.severity;
                a.evidence = found.evidence;
                a.last_seen = now;
                a.hits += 1;
                Recorded {
                    id: a.id,
                    created: false,
                }
            }
            _ => {
                let id = list.iter().map(|a| a.id).max().unwrap_or(0) + 1;
                list.push(Alert {
                    id,
                    rule: found.rule,
                    character_id: found.character_id,
                    name: String::new(),
                    severity: found.severity,
                    status: AlertStatus::New,
                    evidence: found.evidence,
                    first_seen: now,
                    last_seen: now,
                    hits: 1,
                    note: String::new(),
                    updated_by: None,
                    updated_at: None,
                });
                Recorded { id, created: true }
            }
        };
        Box::pin(async move { Ok(r) })
    }

    fn alerts<'a>(
        &'a self,
        f: &'a AlertFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<Alert>, StoreError>> {
        let names = self.names();
        let mut all: Vec<Alert> = self
            .alerts
            .lock()
            .unwrap()
            .iter()
            .filter(|a| f.matches(a))
            .map(|a| Alert {
                name: names.get(&a.character_id).cloned().unwrap_or_default(),
                ..a.clone()
            })
            .collect();
        all.sort_by(|a, b| (b.last_seen, b.id).cmp(&(a.last_seen, a.id)));
        let total = all.len() as u64;
        let rows = all.into_iter().skip(offset).take(limit).collect();
        Box::pin(async move { Ok(HistoryPage { rows, total }) })
    }

    fn alert(&self, id: u64) -> BoxFuture<'_, Result<Option<Alert>, StoreError>> {
        let names = self.names();
        let a = self
            .alerts
            .lock()
            .unwrap()
            .iter()
            .find(|a| a.id == id)
            .map(|a| Alert {
                name: names.get(&a.character_id).cloned().unwrap_or_default(),
                ..a.clone()
            });
        Box::pin(async move { Ok(a) })
    }

    fn alert_set<'a>(
        &'a self,
        id: u64,
        status: Option<AlertStatus>,
        note: Option<&'a str>,
        actor: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<Option<Alert>, StoreError>> {
        {
            let mut list = self.alerts.lock().unwrap();
            if let Some(a) = list.iter_mut().find(|a| a.id == id) {
                if let Some(s) = status {
                    a.status = s;
                }
                if let Some(n) = note {
                    a.note = n.to_string();
                }
                a.updated_by = Some(actor.to_string());
                a.updated_at = Some(now);
            }
        }
        self.alert(id)
    }

    fn alert_counts(&self) -> BoxFuture<'_, Result<AlertCounts, StoreError>> {
        let mut c = AlertCounts::default();
        for a in self.alerts.lock().unwrap().iter() {
            match a.status {
                AlertStatus::New => c.new += 1,
                AlertStatus::Seen => c.seen += 1,
                AlertStatus::Ignored => c.ignored += 1,
            }
        }
        Box::pin(async move { Ok(c) })
    }

    fn alerts_prune(&self, before: u64) -> BoxFuture<'_, Result<u64, StoreError>> {
        let mut list = self.alerts.lock().unwrap();
        let n = list.len();
        list.retain(|a| a.last_seen >= before);
        let gone = (n - list.len()) as u64;
        Box::pin(async move { Ok(gone) })
    }
}
