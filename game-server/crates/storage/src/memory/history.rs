//! Phần lịch sử trận và đồ của `MemoryStore` (`crate::history`).

use std::collections::{BTreeMap, HashMap, HashSet};

use game_core::common::text::fold;
use game_core::history::{ActionKind, ActionResult, JournalKind, LoginResult};

use super::MemoryStore;
use crate::history::*;
use crate::{BoxFuture, StoreError};

#[derive(Default)]
pub(crate) struct MemoryHistory {
    /// Đọc cả ở `stats.rs` (dòng tiền).
    pub(crate) battles: Vec<BattleRow>,
    pub(crate) items: Vec<ItemRow>,
    pub(crate) actions: Vec<ActionRow>,
    pub(crate) logins: Vec<LoginRow>,
    pub(crate) journal: Vec<JournalRow>,
}

/// Như `admin_fold(x) LIKE 'q%'` của PostgreSQL (không phân biệt hoa thường, dấu).
fn starts(x: &str, q: &str) -> bool {
    fold(x).starts_with(&fold(q))
}

/// Mã tăng dần như BIGSERIAL (không dùng lại sau khi dọn).
fn next<T>(v: &[T], id: impl Fn(&T) -> u64) -> u64 {
    v.last().map_or(0, id) + 1
}

fn cut<T>(v: &mut Vec<T>, keep: impl Fn(&T) -> bool) -> u64 {
    let n = v.len();
    v.retain(keep);
    (n - v.len()) as u64
}

impl MemoryStore {
    /// Mã → tên của mọi nhân vật (khoá `inner` rồi nhả ngay, trước khi khoá `history`); dùng cả ở `stats.rs`.
    pub(super) fn names(&self) -> HashMap<i64, String> {
        let m = self.inner.lock().unwrap();
        m.characters
            .iter()
            .map(|c| (c.id, c.name.clone()))
            .collect()
    }
}

fn page<T: Clone>(all: Vec<&T>, limit: usize, offset: usize) -> HistoryPage<T> {
    HistoryPage {
        total: all.len() as u64,
        rows: all
            .into_iter()
            .skip(offset)
            .take(limit.min(HISTORY_PAGE_MAX))
            .cloned()
            .collect(),
    }
}

impl HistoryStore for MemoryStore {
    fn history_write(&self, batch: HistoryBatch) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut h = self.history.lock().unwrap();
        for mut b in batch.battles {
            b.id = next(&h.battles, |r| r.id);
            h.battles.push(b);
        }
        for mut i in batch.items {
            i.id = next(&h.items, |r| r.id);
            h.items.push(i);
        }
        for mut a in batch.actions {
            a.id = next(&h.actions, |r| r.id);
            a.name.clear();
            h.actions.push(a);
        }
        for mut l in batch.logins {
            l.id = next(&h.logins, |r| r.id);
            h.logins.push(l);
        }
        for u in batch.login_updates {
            let session = u.session();
            for l in h.logins.iter_mut().filter(|l| l.session == Some(session)) {
                match &u {
                    LoginUpdate::Enter {
                        at,
                        character_id,
                        character_name,
                        ..
                    } => {
                        l.entered_at = Some(*at);
                        l.character_id = Some(*character_id);
                        l.character_name = Some(character_name.clone());
                    }
                    LoginUpdate::End {
                        at, reason, note, ..
                    } => {
                        l.ended_at = Some(*at);
                        l.end_reason = Some(*reason);
                        l.end_note = note.clone();
                    }
                    LoginUpdate::Device { device, .. } => {
                        // Như PostgreSQL: báo cáo không có mã máy thì giữ mã của Hello.
                        let kept = l.device.as_ref().map(|d| d.id.clone()).unwrap_or_default();
                        let mut d = device.clone();
                        if d.id.is_empty() {
                            d.id = kept;
                        }
                        l.device = Some(d);
                    }
                }
            }
        }
        for mut j in batch.journal {
            j.id = next(&h.journal, |r| r.id);
            h.journal.push(j);
        }
        Box::pin(async { Ok(()) })
    }

    fn battle_log(
        &self,
        character_id: i64,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<BattleRow>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut all: Vec<&BattleRow> = h
            .battles
            .iter()
            .filter(|b| b.character_id == character_id)
            .collect();
        // Như PostgreSQL: mới nhất trước theo `at`, rồi `id`.
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all, limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn item_log<'a>(
        &'a self,
        character_id: i64,
        source: Option<&'a str>,
        item: Option<u32>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ItemRow>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut all: Vec<&ItemRow> = h
            .items
            .iter()
            .filter(|i| i.character_id == character_id)
            .filter(|i| source.is_none_or(|s| i.source == s))
            .filter(|i| item.is_none_or(|id| i.item_id == id))
            .collect();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all, limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn drop_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<DropStat>, StoreError>> {
        let h = self.history.lock().unwrap();
        // (quái, % rơi, % Xu) → (số trận, món → (tổng, tổng bình phương, số trận có)).
        type Items = BTreeMap<u32, (u64, u64, u64)>;
        let mut groups: BTreeMap<(u32, u32, u32), (u64, Items)> = BTreeMap::new();
        for b in h
            .battles
            .iter()
            .filter(|b| b.at >= since && b.result == RESULT_WON && b.rolled)
        {
            let g = groups
                .entry((b.mob_id, b.drop_percent, b.xu_percent))
                .or_default();
            g.0 += 1;
            let mut per: BTreeMap<u32, u64> = BTreeMap::new();
            for d in &b.drops {
                *per.entry(d.item).or_default() += d.qty as u64;
            }
            for (item, q) in per {
                let e = g.1.entry(item).or_default();
                e.0 += q;
                e.1 += q * q;
                e.2 += 1;
            }
        }
        let out = groups
            .into_iter()
            .map(
                |((mob_id, drop_percent, xu_percent), (battles, items))| DropStat {
                    mob_id,
                    drop_percent,
                    xu_percent,
                    battles,
                    items: items
                        .into_iter()
                        .map(|(item_id, (sum, sum_sq, hits))| ItemStat {
                            item_id,
                            sum,
                            sum_sq,
                            hits,
                        })
                        .collect(),
                },
            )
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn history_prune(&self, before: u64) -> BoxFuture<'_, Result<Pruned, StoreError>> {
        let mut h = self.history.lock().unwrap();
        let n = Pruned {
            battles: cut(&mut h.battles, |r| r.at >= before),
            items: cut(&mut h.items, |r| r.at >= before),
            actions: cut(&mut h.actions, |r| r.at >= before),
            logins: cut(&mut h.logins, |r| r.at >= before),
            journal: cut(&mut h.journal, |r| r.at >= before),
        };
        Box::pin(async move { Ok(n) })
    }

    fn action_log<'a>(
        &'a self,
        f: &'a ActionFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ActionRow>, StoreError>> {
        let names = self.names();
        let h = self.history.lock().unwrap();
        let mut all: Vec<ActionRow> = h
            .actions
            .iter()
            .filter(|r| f.matches(r))
            .map(|r| ActionRow {
                name: names.get(&r.character_id).cloned().unwrap_or_default(),
                ..r.clone()
            })
            .filter(|r| f.name.as_deref().is_none_or(|q| starts(&r.name, q)))
            .collect();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all.iter().collect(), limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn item_log_row(&self, id: u64) -> BoxFuture<'_, Result<Option<ItemRow>, StoreError>> {
        let r = self
            .history
            .lock()
            .unwrap()
            .items
            .iter()
            .find(|r| r.id == id)
            .cloned();
        Box::pin(async move { Ok(r) })
    }

    fn action_log_row(&self, id: u64) -> BoxFuture<'_, Result<Option<ActionRow>, StoreError>> {
        let names = self.names();
        let r = self
            .history
            .lock()
            .unwrap()
            .actions
            .iter()
            .find(|r| r.id == id)
            .map(|r| ActionRow {
                name: names.get(&r.character_id).cloned().unwrap_or_default(),
                ..r.clone()
            });
        Box::pin(async move { Ok(r) })
    }

    fn action_stats(&self, since: u64) -> BoxFuture<'_, Result<Vec<ActionStat>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut groups: BTreeMap<(ActionKind, u8), ActionStat> = BTreeMap::new();
        for r in h.actions.iter().filter(|r| r.at >= since) {
            let a = &r.action;
            let plus = if a.kind.by_plus() {
                a.plus_before.saturating_add(1)
            } else {
                0
            };
            let g = groups.entry((a.kind, plus)).or_insert(ActionStat {
                kind: a.kind,
                plus,
                count: 0,
                success: 0,
                downgraded: 0,
                rated: 0,
                rate_sum: 0,
                rate_sq_sum: 0,
                rated_success: 0,
                xu: 0,
                kim: 0,
            });
            let ok = a.result == ActionResult::Success;
            g.count += 1;
            g.success += ok as u64;
            g.downgraded += (a.result == ActionResult::Downgraded) as u64;
            if let Some(rate) = a.rate {
                let rate = rate.min(100) as u64;
                g.rated += 1;
                g.rate_sum += rate;
                g.rate_sq_sum += rate * rate;
                g.rated_success += ok as u64;
            }
            g.xu += a.spent.xu;
            g.kim += a.spent.kim;
        }
        let out = groups.into_values().collect();
        Box::pin(async move { Ok(out) })
    }

    fn login_log<'a>(
        &'a self,
        f: &'a LoginFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<LoginRow>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut all: Vec<&LoginRow> = h
            .logins
            .iter()
            .filter(|r| f.username.as_deref().is_none_or(|u| r.username == u))
            .filter(|r| {
                f.query.as_deref().is_none_or(|q| {
                    starts(&r.username, q)
                        || r.character_name.as_deref().is_some_and(|n| starts(n, q))
                })
            })
            .filter(|r| f.ip.as_deref().is_none_or(|ip| r.ip == ip))
            .filter(|r| {
                f.device_id
                    .as_deref()
                    .is_none_or(|id| r.device.as_ref().is_some_and(|d| d.id == id))
            })
            .filter(|r| f.result.is_none_or(|x| r.result == x))
            .filter(|r| f.channel.is_none_or(|x| r.channel == x))
            .filter(|r| f.from.is_none_or(|t| r.at >= t))
            .filter(|r| f.to.is_none_or(|t| r.at < t))
            .collect();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all, limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn login_ips<'a>(
        &'a self,
        username: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<Vec<IpAccount>, StoreError>> {
        let h = self.history.lock().unwrap();
        let recent = || h.logins.iter().filter(|r| r.at >= since);
        let mine: Vec<&str> = recent()
            .filter(|r| r.username == username)
            .map(|r| r.ip.as_str())
            .collect();
        let mut acc: BTreeMap<(String, String), (u64, u64)> = BTreeMap::new();
        for r in recent().filter(|r| !r.username.is_empty() && mine.contains(&r.ip.as_str())) {
            let e = acc.entry((r.ip.clone(), r.username.clone())).or_default();
            e.0 += 1;
            e.1 = e.1.max(r.at);
        }
        let mut out: Vec<IpAccount> = acc
            .into_iter()
            .map(|((ip, username), (count, last_at))| IpAccount {
                ip,
                username,
                count,
                last_at,
            })
            .collect();
        // Như PostgreSQL: theo IP, rồi lần cuối mới trước, rồi tên.
        out.sort_by(|a, b| (&a.ip, b.last_at, &a.username).cmp(&(&b.ip, a.last_at, &b.username)));
        Box::pin(async move { Ok(out) })
    }

    fn login_devices<'a>(
        &'a self,
        username: &'a str,
        since: u64,
    ) -> BoxFuture<'a, Result<Vec<DeviceAccount>, StoreError>> {
        let h = self.history.lock().unwrap();
        let id_of = |r: &LoginRow| {
            r.device
                .as_ref()
                .map(|d| d.id.clone())
                .filter(|id| !id.is_empty())
        };
        let recent = || h.logins.iter().filter(|r| r.at >= since);
        let mine: Vec<String> = recent()
            .filter(|r| r.username == username)
            .filter_map(id_of)
            .collect();
        let mut acc: BTreeMap<(String, String), DeviceAccount> = BTreeMap::new();
        let mut latest: BTreeMap<(String, String), u64> = BTreeMap::new();
        for r in recent().filter(|r| !r.username.is_empty()) {
            let (Some(id), Some(d)) = (id_of(r).filter(|id| mine.contains(id)), &r.device) else {
                continue;
            };
            let e = acc
                .entry((id.clone(), r.username.clone()))
                .or_insert_with(|| DeviceAccount {
                    device_id: id,
                    username: r.username.clone(),
                    count: 0,
                    fails: 0,
                    first_at: r.at,
                    last_at: 0,
                    platform: Default::default(),
                    model: String::new(),
                    os: String::new(),
                });
            if r.result.entered() || r.result == LoginResult::Registered {
                e.count += 1;
            } else {
                e.fails += 1;
            }
            e.first_at = e.first_at.min(r.at);
            e.last_at = e.last_at.max(r.at);
            // Như PostgreSQL: tên máy của lần mới nhất có tên máy.
            if !d.model.is_empty()
                && r.at
                    >= latest
                        .get(&(e.device_id.clone(), e.username.clone()))
                        .copied()
                        .unwrap_or(0)
            {
                latest.insert((e.device_id.clone(), e.username.clone()), r.at);
                e.platform = d.platform;
                e.model = d.model.clone();
                e.os = d.os.clone();
            }
        }
        let mut out: Vec<DeviceAccount> = acc.into_values().collect();
        // Như PostgreSQL: theo mã máy, rồi lần cuối mới trước, rồi tên.
        out.sort_by(|a, b| {
            (&a.device_id, b.last_at, &a.username).cmp(&(&b.device_id, a.last_at, &b.username))
        });
        Box::pin(async move { Ok(out) })
    }

    fn journal_log<'a>(
        &'a self,
        character_id: i64,
        kind: Option<JournalKind>,
        range: (Option<u64>, Option<u64>),
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<JournalRow>, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut all: Vec<&JournalRow> = h
            .journal
            .iter()
            .filter(|r| r.character_id == character_id)
            .filter(|r| kind.is_none_or(|k| r.kind == k))
            .filter(|r| range.0.is_none_or(|t| r.at >= t))
            .filter(|r| range.1.is_none_or(|t| r.at < t))
            .collect();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let p = page(all, limit, offset);
        Box::pin(async move { Ok(p) })
    }

    fn trial_stats(&self, since: u64) -> BoxFuture<'_, Result<TrialStats, StoreError>> {
        let h = self.history.lock().unwrap();
        let mut players = HashSet::new();
        let mut groups: BTreeMap<(u16, u32, String), TrialGroup> = BTreeMap::new();
        let mut cards: BTreeMap<u8, u64> = BTreeMap::new();
        let ended = |r: &&JournalRow| r.kind == JournalKind::Trial && r.at >= since;
        for r in h.journal.iter().filter(ended) {
            let n = |k: &str| r.detail[k].as_u64().unwrap_or(0);
            let end = r.detail["end"].as_str().unwrap_or_default().to_string();
            let (level, cleared) = (n("level") as u16, n("cleared") as u32);
            players.insert(r.character_id);
            let g = groups
                .entry((level, cleared, end.clone()))
                .or_insert_with(|| TrialGroup {
                    level,
                    cleared,
                    end,
                    ..TrialGroup::default()
                });
            g.runs += 1;
            for (sum, k) in g.counts.iter_mut().zip(TRIAL_COUNTS) {
                *sum += n(k);
            }
            for c in r.detail["cards"].as_array().into_iter().flatten() {
                *cards.entry(c[0].as_u64().unwrap_or(0) as u8).or_default() += 1;
            }
        }
        let out = TrialStats {
            players: players.len() as u64,
            groups: groups.into_values().collect(),
            cards: cards.into_iter().collect(),
        };
        Box::pin(async move { Ok(out) })
    }
}
