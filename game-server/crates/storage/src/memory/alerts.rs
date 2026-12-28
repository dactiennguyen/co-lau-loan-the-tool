//! Cảnh báo bất thường của `MemoryStore` (`crate::alerts`): cùng kết quả với PostgreSQL. Mỗi khoá giữ riêng, không lồng.

use std::collections::{BTreeMap, BTreeSet, HashMap};

use game_core::alerts::{
    continues, gap_stats, play_runs, status_after, Alert, AlertRule, AlertStatus, EarlySum,
    ExpGain, Found, GapStat, IpTrade, MoneyNet, NoDeviceSum, PaceGroup, PlayRun, RatedGroup,
    RejectSum, TradeVia,
};
use game_core::history::{ActionResult, JournalKind, LoginResult};
use game_core::wallet::{MONEY_KIM, MONEY_XU};

use super::market::SOLD;
use super::MemoryStore;
use crate::alerts::*;
use crate::history::HistoryPage;
use crate::{BoxFuture, StoreError};

/// Nguồn nhật ký `exp` không tính vào `exp_rate` (như câu Postgres): admin sửa tay và dùng vật phẩm (Bình Kinh Nghiệm,
/// docs/rules/items.md#bình-kinh-nghiệm) không phải EXP đánh ra.
const EXP_NOT_PLAYED: [&str; 2] = ["admin", "use"];

/// Một cặp (từ, tới, cách): (lần, giá, món, lần cuối).
/// (lần, giá Xu, món, lần cuối, giá Kim).
type Tally = (u64, u64, u64, u64, u64);

impl AlertStore for MemoryStore {
    fn alert_money(
        &self,
        since_day: u64,
        since_hour: u64,
    ) -> BoxFuture<'_, Result<Vec<MoneyNet>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut by: BTreeMap<(i64, u32, String), (i64, i64)> = BTreeMap::new();
        for r in h.items.iter().filter(|r| {
            r.at >= since_day && (MONEY_XU..=MONEY_KIM).contains(&r.item_id) && r.source != "admin"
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
            for j in h.journal.iter().filter(|j| {
                j.at >= since
                    && j.kind == JournalKind::Exp
                    && !EXP_NOT_PLAYED.contains(&j.source.as_str())
            }) {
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
                    && (l.result.entered() || l.result == LoginResult::Registered)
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
                let (xu, kim) = match c.listing.currency {
                    game_core::wallet::Currency::Kim => (0, c.listing.price),
                    _ => (c.listing.price, 0),
                };
                (e.0, e.1, e.3, e.4) = (e.0 + 1, e.1 + xu, e.3.max(c.at), e.4 + kim);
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
            .filter_map(|((from, to, via), (count, xu, items, last_at, kim))| {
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
                    kim,
                    items,
                    ips: shared,
                    last_at,
                })
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_pace(
        &self,
        since: u64,
        min_actions: u32,
        fast_ms: u32,
        regular_sd_ms: u32,
        auto_min_actions: u32,
        auto_ms: u32,
    ) -> BoxFuture<'_, Result<Vec<PaceGroup>, StoreError>> {
        // (nhóm, tổng trung vị các trận đo, tổng trung vị các trận tự động)
        let mut by: BTreeMap<i64, (PaceGroup, u64, u64)> = BTreeMap::new();
        {
            let h = self.history.lock().unwrap();
            for b in h.battles.iter().filter(|b| b.at >= since) {
                let Some(p) = b.pace else {
                    continue;
                };
                let auto = b.auto == Some(true);
                let measured = p.actions >= min_actions;
                let auto_measured = auto && p.actions >= auto_min_actions;
                if !measured && !auto_measured {
                    continue;
                }
                let (g, sum, auto_sum) = by.entry(b.character_id).or_insert_with(|| {
                    (
                        PaceGroup {
                            character_id: b.character_id,
                            best_median_ms: u32::MAX,
                            min_ms: u32::MAX,
                            auto_best_median_ms: u32::MAX,
                            auto_min_ms: u32::MAX,
                            ..PaceGroup::default()
                        },
                        0,
                        0,
                    )
                });
                if measured {
                    g.battles += 1;
                    g.fast += u64::from(fast_ms > 0 && p.median_ms < fast_ms);
                    g.regular += u64::from(
                        regular_sd_ms > 0 && b.auto == Some(false) && p.sd_ms < regular_sd_ms,
                    );
                    g.auto += u64::from(auto);
                    g.best_median_ms = g.best_median_ms.min(p.median_ms);
                    g.min_ms = g.min_ms.min(p.min_ms);
                    g.last_at = g.last_at.max(b.at);
                    *sum += p.median_ms as u64;
                }
                if auto_measured {
                    g.auto_battles += 1;
                    if auto_ms > 0 && p.median_ms < auto_ms {
                        g.auto_fast += 1;
                        g.auto_last_at = g.auto_last_at.max(b.at);
                    }
                    g.auto_best_median_ms = g.auto_best_median_ms.min(p.median_ms);
                    g.auto_min_ms = g.auto_min_ms.min(p.min_ms);
                    *auto_sum += p.median_ms as u64;
                }
            }
        }
        let avg = |sum: u64, n: u64| ((sum as f64) / n.max(1) as f64).round() as u32;
        let out = by
            .into_values()
            .filter(|(g, _, _)| g.fast > 0 || g.regular > 0 || g.auto_fast > 0)
            .map(|(mut g, sum, auto_sum)| {
                g.avg_median_ms = avg(sum, g.battles);
                g.auto_avg_median_ms = avg(auto_sum, g.auto_battles);
                for v in [
                    &mut g.best_median_ms,
                    &mut g.min_ms,
                    &mut g.auto_best_median_ms,
                    &mut g.auto_min_ms,
                ] {
                    if *v == u32::MAX {
                        *v = 0;
                    }
                }
                g
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_early(
        &self,
        since: u64,
        min_early: u32,
    ) -> BoxFuture<'_, Result<Vec<EarlySum>, StoreError>> {
        let mut by: BTreeMap<i64, EarlySum> = BTreeMap::new();
        {
            let h = self.history.lock().unwrap();
            for b in h.battles.iter().filter(|b| b.at >= since) {
                let Some(p) = b.pace else {
                    continue;
                };
                let g = by.entry(b.character_id).or_insert_with(|| EarlySum {
                    character_id: b.character_id,
                    ..EarlySum::default()
                });
                g.moves += p.actions as u64;
                if p.early > 0 {
                    g.battles += 1;
                    g.early += p.early as u64;
                    g.max_gap_ms = g.max_gap_ms.max(p.early_gap_ms);
                    g.last_at = g.last_at.max(b.at);
                }
            }
        }
        let min = min_early.max(1) as u64;
        let out = by.into_values().filter(|g| g.early >= min).collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_gaps(
        &self,
        since: u64,
        max_ms: u64,
        min_gaps: u32,
    ) -> BoxFuture<'_, Result<Vec<GapStat>, StoreError>> {
        let battles: Vec<(i64, u64, u64)> = {
            let h = self.history.lock().unwrap();
            h.battles
                .iter()
                .filter(|b| b.at >= since && b.auto == Some(false))
                .map(|b| (b.character_id, b.at.saturating_sub(b.ms), b.at))
                .collect()
        };
        let out = gap_stats(&battles, max_ms, min_gaps.max(1) as u64);
        Box::pin(async move { Ok(out) })
    }

    fn alert_no_device(
        &self,
        since: u64,
        min_battles: u32,
        report_since: u64,
    ) -> BoxFuture<'_, Result<Vec<NoDeviceSum>, StoreError>> {
        let mut by: BTreeMap<i64, NoDeviceSum> = BTreeMap::new();
        {
            let h = self.history.lock().unwrap();
            for b in h
                .battles
                .iter()
                .filter(|b| b.at >= since && b.auto == Some(false))
            {
                let g = by.entry(b.character_id).or_insert_with(|| NoDeviceSum {
                    character_id: b.character_id,
                    ..NoDeviceSum::default()
                });
                g.battles += 1;
                g.last_at = g.last_at.max(b.at);
            }
        }
        let min = min_battles.max(1) as u64;
        let out: Vec<NoDeviceSum> = {
            let d = self.devices.lock().unwrap();
            by.into_values()
                .filter(|g| g.battles >= min)
                .map(|mut g| {
                    g.last_report_at = d.get(&g.character_id).map_or(0, |r| r.at);
                    g
                })
                .filter(|g| g.last_report_at < report_since || g.last_report_at == 0)
                .collect()
        };
        Box::pin(async move { Ok(out) })
    }

    fn alert_rejects(&self, since: u64) -> BoxFuture<'_, Result<Vec<RejectSum>, StoreError>> {
        let mut by: BTreeMap<i64, (RejectSum, BTreeSet<u16>)> = BTreeMap::new();
        {
            let h = self.history.lock().unwrap();
            for j in h
                .journal
                .iter()
                .filter(|j| j.at >= since && j.kind == JournalKind::MoveReject)
            {
                let (g, maps) = by.entry(j.character_id).or_insert_with(|| {
                    (
                        RejectSum {
                            character_id: j.character_id,
                            ..RejectSum::default()
                        },
                        BTreeSet::new(),
                    )
                });
                let n = |k: &str| j.detail[k].as_u64().unwrap_or(0);
                g.count += n("count");
                g.outside += n("outside");
                g.jump += n("jump");
                g.physics += n("physics");
                g.speed += n("speed");
                g.lag += n("lag");
                g.clock += n("clock");
                g.clock_percent = g.clock_percent.max(n("clockPercent"));
                g.last_at = g.last_at.max(j.at);
                maps.insert(n("map").min(u16::MAX as u64) as u16);
            }
        }
        let out = by
            .into_values()
            .map(|(mut g, maps)| {
                g.maps = maps.into_iter().collect();
                g
            })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn alert_runs(
        &self,
        since: u64,
        gap_ms: u64,
        min_ms: u64,
    ) -> BoxFuture<'_, Result<Vec<PlayRun>, StoreError>> {
        let battles: Vec<(i64, u64, u64)> = {
            let h = self.history.lock().unwrap();
            h.battles
                .iter()
                .filter(|b| b.at >= since && b.auto == Some(false))
                .map(|b| (b.character_id, b.at.saturating_sub(b.ms), b.at))
                .collect()
        };
        let out = play_runs(&battles, gap_ms)
            .into_iter()
            .filter(|r| r.to - r.from >= min_ms)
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

    fn alerts_seen<'a>(
        &'a self,
        f: &'a AlertFilter,
        actor: &'a str,
        now: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let only_new = AlertFilter {
            status: Some(AlertStatus::New),
            ..f.clone()
        };
        let mut n = 0;
        for a in self
            .alerts
            .lock()
            .unwrap()
            .iter_mut()
            .filter(|a| only_new.matches(a))
        {
            a.status = AlertStatus::Seen;
            a.updated_by = Some(actor.to_string());
            a.updated_at = Some(now);
            n += 1;
        }
        Box::pin(async move { Ok(n) })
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

    fn alert_rule_counts<'a>(
        &'a self,
        f: &'a AlertFilter,
    ) -> BoxFuture<'a, Result<Vec<(AlertRule, u64)>, StoreError>> {
        let mut by: Vec<(AlertRule, u64)> = Vec::new();
        for a in self.alerts.lock().unwrap().iter() {
            if !f.matches_except_rule(a) {
                continue;
            }
            match by.iter_mut().find(|(r, _)| *r == a.rule) {
                Some((_, n)) => *n += 1,
                None => by.push((a.rule, 1)),
            }
        }
        Box::pin(async move { Ok(by) })
    }

    fn alerts_prune(&self, before: u64) -> BoxFuture<'_, Result<u64, StoreError>> {
        let mut list = self.alerts.lock().unwrap();
        let n = list.len();
        list.retain(|a| a.last_seen >= before);
        let gone = (n - list.len()) as u64;
        Box::pin(async move { Ok(gone) })
    }
}

#[cfg(test)]
mod tests {
    use std::task::{Context, Poll, Waker};

    use game_core::model::Character;

    use super::*;
    use crate::history::JournalRow;

    fn now_or_never<T>(f: BoxFuture<'_, T>) -> T {
        let mut f = f;
        match f.as_mut().poll(&mut Context::from_waker(Waker::noop())) {
            Poll::Ready(v) => v,
            Poll::Pending => panic!("bộ nhớ không chờ"),
        }
    }

    /// EXP nhật ký của nhiệm vụ tính vào `exp_rate`; admin sửa và Bình Kinh Nghiệm (nguồn `use`) thì không.
    #[test]
    fn exp_alert_skips_admin_edits_and_potions() {
        let store = MemoryStore::default();
        store.inner.lock().unwrap().characters.push(Character {
            id: 1,
            level: 40,
            ..Character::default()
        });
        let row = |id, source: &str, exp: i64| JournalRow {
            id,
            at: 100,
            character_id: 1,
            kind: JournalKind::Exp,
            source: source.into(),
            detail: serde_json::json!({ "exp": exp }),
        };
        store.history.lock().unwrap().journal.extend([
            row(1, "quest", 500),
            row(2, "admin", 1_000_000),
            row(3, "use", 10_000_000),
        ]);
        let got = now_or_never(store.alert_exp(0)).unwrap();
        assert_eq!(got.len(), 1);
        assert_eq!((got[0].character_id, got[0].exp), (1, 500));
    }
}
