//! Phần quản trị của `MemoryStore` (`crate::admin`).

use game_core::action::Translate;
use game_core::admin::perms::{Perm, Role};
use game_core::common::text::fold;
use game_core::data::Catalog;
use game_core::friends::Friend;
use game_core::market::removed_mail;
use game_core::model::{Account, Player};

use super::MemoryStore;
use crate::admin::*;
use crate::{BoxFuture, StoreError};

impl AdminStore for MemoryStore {
    fn audit(&self, mut entry: AuditEntry) -> BoxFuture<'_, Result<u64, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        entry.id = m.audit.len() as u64 + 1;
        let id = entry.id;
        m.audit.push(entry);
        Box::pin(async move { Ok(id) })
    }

    fn audit_list<'a>(
        &'a self,
        f: &'a AuditFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<AuditPage, StoreError>> {
        let m = self.inner.lock().unwrap();
        let hits: Vec<&AuditEntry> = m
            .audit
            .iter()
            .rev()
            .filter(|e| e.action.starts_with(&f.action) && e.actor.starts_with(&f.actor))
            .filter(|e| f.target.is_empty() || e.target.as_deref() == Some(f.target.as_str()))
            .filter(|e| f.ok.is_none_or(|ok| e.ok == ok))
            .filter(|e| f.from.is_none_or(|t| e.at >= t) && f.to.is_none_or(|t| e.at < t))
            .collect();
        let total = hits.len() as u64;
        let rows = hits
            .into_iter()
            .skip(offset)
            .take(limit.min(AUDIT_MAX))
            .cloned()
            .collect();
        Box::pin(async move { Ok(AuditPage { rows, total }) })
    }

    fn search<'a>(
        &'a self,
        f: &'a PlayerFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<SearchPage, StoreError>> {
        let q = fold(f.query.trim());
        // Thiết bị và lịch sử đăng nhập giữ khoá riêng: đọc xong rồi mới khoá phần chính.
        let platforms: std::collections::HashMap<i64, u8> = self
            .devices
            .lock()
            .unwrap()
            .iter()
            .map(|(id, d)| (*id, d.report.platform.id()))
            .collect();
        let from_ip: Option<std::collections::HashSet<String>> = f.ip.as_ref().map(|ip| {
            self.history
                .lock()
                .unwrap()
                .logins
                .iter()
                .filter(|l| &l.ip == ip && l.result.entered())
                .map(|l| l.username.clone())
                .collect()
        });
        let m = self.inner.lock().unwrap();
        // Người trong danh sách: (nhân vật nếu có, tên đăng nhập). Tài khoản chưa tạo nhân vật chỉ có khi được hỏi.
        let mut people: Vec<(Option<&game_core::model::Character>, &str)> = Vec::new();
        if f.characters != CharacterScope::Without {
            people.extend(m.characters.iter().map(|c| (Some(c), c.username.as_str())));
        }
        if f.characters != CharacterScope::With {
            let taken: std::collections::HashSet<&str> =
                m.characters.iter().map(|c| c.username.as_str()).collect();
            people.extend(
                m.accounts
                    .keys()
                    .filter(|u| !taken.contains(u.as_str()))
                    .map(|u| (None, u.as_str())),
            );
        }
        // Ô theo nhân vật: tài khoản chưa có nhân vật chỉ khớp khi ô đó bỏ trống (như NULL trong câu SQL).
        let amount = |r: &AmountRange, v: Option<u64>| v.map_or(r.is_open(), |v| r.has(v));
        let mut hits: Vec<SearchRow> = people
            .into_iter()
            .filter(|(c, u)| {
                fold(u).starts_with(&q) || c.is_some_and(|c| fold(&c.name).starts_with(&q))
            })
            .filter(|(c, _)| f.min_level.is_none_or(|l| c.is_some_and(|c| c.level >= l)))
            .filter(|(c, _)| f.max_level.is_none_or(|l| c.is_some_and(|c| c.level <= l)))
            .filter(|(c, _)| f.map.is_none_or(|map| c.is_some_and(|c| c.map == map)))
            .filter(|(c, _)| {
                f.ids
                    .as_ref()
                    .is_none_or(|ids| c.is_some_and(|c| ids.contains(&c.id) != f.exclude))
            })
            .filter(|(c, _)| f.element.is_none_or(|e| c.is_some_and(|c| c.element == e)))
            .filter(|(c, _)| {
                amount(&f.xu, c.map(|c| c.xu))
                    && amount(&f.kim, c.map(|c| c.kim))
                    && amount(&f.gold_bar, c.map(|c| c.gold_bar))
            })
            .filter(|(c, _)| {
                let id = c.map(|c| c.id);
                f.platform
                    .is_none_or(|p| id.and_then(|id| platforms.get(&id)).copied().unwrap_or(0) == p)
            })
            .filter(|(_, u)| from_ip.as_ref().is_none_or(|set| set.contains(*u)))
            .filter_map(|(c, u)| {
                let acc = m.accounts.get(u);
                let locked_until = acc.and_then(|a| a.locked_until);
                let locked = locked_until.is_some_and(|t| f.now < t);
                let clone = acc.is_some_and(|a| a.clone);
                (f.locked.is_none_or(|want| want == locked)
                    && f.clone.is_none_or(|want| want == clone))
                .then(|| SearchRow {
                    character_id: c.map(|c| c.id),
                    name: c.map(|c| c.name.clone()).unwrap_or_default(),
                    level: c.map_or(0, |c| c.level),
                    map: c.map_or(0, |c| c.map),
                    username: u.to_string(),
                    element: c.map_or(0, |c| c.element),
                    xu: c.map_or(0, |c| c.xu),
                    kim: c.map_or(0, |c| c.kim),
                    gold_bar: c.map_or(0, |c| c.gold_bar),
                    locked_until,
                    clone,
                    platform: c.and_then(|c| platforms.get(&c.id)).copied().unwrap_or(0),
                })
            })
            .collect();
        use std::cmp::Reverse;
        // Tài khoản chưa có nhân vật luôn xếp sau, theo tên đăng nhập (như `NULLS LAST` của Postgres).
        let tail = |r: &SearchRow| (r.character_id.is_none(), r.character_id, r.username.clone());
        match f.sort {
            PlayerSort::Id => hits.sort_by_key(tail),
            PlayerSort::LevelDesc => {
                hits.sort_by_key(|r| (r.character_id.is_none(), Reverse(r.level), tail(r)))
            }
            PlayerSort::LevelAsc => {
                hits.sort_by_key(|r| (r.character_id.is_none(), r.level, tail(r)))
            }
            PlayerSort::XuDesc => {
                hits.sort_by_key(|r| (r.character_id.is_none(), Reverse(r.xu), tail(r)))
            }
            PlayerSort::XuAsc => hits.sort_by_key(|r| (r.character_id.is_none(), r.xu, tail(r))),
            PlayerSort::KimDesc => {
                hits.sort_by_key(|r| (r.character_id.is_none(), Reverse(r.kim), tail(r)))
            }
            PlayerSort::KimAsc => hits.sort_by_key(|r| (r.character_id.is_none(), r.kim, tail(r))),
            PlayerSort::GoldBarDesc => {
                hits.sort_by_key(|r| (r.character_id.is_none(), Reverse(r.gold_bar), tail(r)))
            }
            PlayerSort::GoldBarAsc => {
                hits.sort_by_key(|r| (r.character_id.is_none(), r.gold_bar, tail(r)))
            }
        }
        let total = hits.len() as u64;
        let rows = hits
            .into_iter()
            .skip(offset)
            .take(limit.min(LIST_MAX))
            .collect();
        Box::pin(async move { Ok(SearchPage { rows, total }) })
    }

    fn player(&self, id: i64) -> BoxFuture<'_, Result<Option<(Account, Player)>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let found = m.characters.iter().find(|c| c.id == id).and_then(|c| {
            let a = m.accounts.get(&c.username)?.clone();
            let p = Player {
                character: c.clone(),
                bag: m.bags.get(&id).cloned().unwrap_or_default(),
                quests: m.quests.get(&id).cloned().unwrap_or_default(),
                equipment: m.equipment.get(&id).cloned().unwrap_or_default(),
                skills: m.skills.get(&id).cloned().unwrap_or_default(),
                daily: m.daily.get(&id).copied().unwrap_or_default(),
                welfare: m.welfare.get(&id).cloned().unwrap_or_default(),
                titles: m.titles.get(&id).cloned().unwrap_or_default(),
                stash: m.stash.get(&id).cloned().unwrap_or_default(),
                outbox: Vec::new(),
            };
            Some((a, p))
        });
        Box::pin(async move { Ok(found) })
    }

    fn lock<'a>(
        &'a self,
        username: &'a str,
        until: u64,
        reason: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| {
            a.locked_until = Some(until);
            a.lock_reason = Some(reason.to_string());
        });
        self.forget_devices(username);
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn unlock<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| {
            a.locked_until = None;
            a.lock_reason = None;
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn set_clone<'a>(
        &'a self,
        username: &'a str,
        clone: bool,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| a.clone = clone);
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn set_password<'a>(
        &'a self,
        username: &'a str,
        salt: [u8; 16],
        hash: [u8; 32],
        iterations: u32,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| {
            a.salt = salt;
            a.hash = hash;
            a.iterations = iterations;
        });
        self.forget_devices(username);
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn quest_steps(&self) -> BoxFuture<'_, Result<Vec<QuestStep>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let mut counts: std::collections::BTreeMap<(u32, u8), u32> = Default::default();
        for q in m.quests.values().flatten().filter(|q| !q.done) {
            *counts.entry((q.quest_id, q.step)).or_default() += 1;
        }
        let mut rows: Vec<QuestStep> = counts
            .into_iter()
            .map(|((quest_id, step), players)| QuestStep {
                quest_id,
                step,
                players,
            })
            .collect();
        rows.sort_by_key(|r| std::cmp::Reverse(r.players));
        Box::pin(async move { Ok(rows) })
    }

    fn market_all<'a>(
        &'a self,
        f: &'a ListingFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<ListingPage, StoreError>> {
        let m = self.market.lock().unwrap();
        let seller = fold(f.seller.trim());
        let mut hits: Vec<&game_core::market::Listing> = m
            .open
            .iter()
            .filter(|l| f.item.is_none_or(|i| l.item.item_id == i))
            .filter(|l| fold(&l.seller).starts_with(&seller))
            .filter(|l| {
                f.min_price.is_none_or(|p| l.price >= p) && f.max_price.is_none_or(|p| l.price <= p)
            })
            .filter(|l| f.expired.is_none_or(|e| l.expired(f.now) == e))
            .filter(|l| f.currency.is_none_or(|c| l.currency == c))
            .collect();
        let cur = |l: &game_core::market::Listing| l.currency as u8;
        match f.sort {
            ListingSort::Newest => hits.sort_by_key(|l| std::cmp::Reverse(l.id)),
            ListingSort::PriceAsc => {
                hits.sort_by_key(|l| (cur(l), l.price, std::cmp::Reverse(l.id)))
            }
            ListingSort::PriceDesc => {
                hits.sort_by_key(|l| (cur(l), std::cmp::Reverse(l.price), std::cmp::Reverse(l.id)))
            }
        }
        let total = hits.len() as u64;
        let rows = hits
            .into_iter()
            .skip(offset)
            .take(limit.min(LIST_MAX))
            .cloned()
            .collect();
        Box::pin(async move { Ok(ListingPage { rows, total }) })
    }

    fn market_remove<'a>(
        &'a self,
        cat: &'a Catalog,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Option<Removed>, StoreError>> {
        let mut m = self.market.lock().unwrap();
        let r = m.open.iter().position(|l| l.id == id).map(|i| {
            let l = m.open.remove(i);
            m.close(l.clone(), super::market::REMOVED, None, now);
            let mail =
                self.mail
                    .lock()
                    .unwrap()
                    .insert(l.seller_id, removed_mail(cat, &l, text), now);
            (l, mail)
        });
        Box::pin(async move { Ok(r) })
    }

    fn admin_accounts(&self) -> BoxFuture<'_, Result<Vec<AdminAccount>, StoreError>> {
        let rows = self.inner.lock().unwrap().admin_accounts.clone();
        Box::pin(async move { Ok(rows) })
    }

    fn admin_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<AdminAccount>, StoreError>> {
        let row = self
            .inner
            .lock()
            .unwrap()
            .admin_accounts
            .iter()
            .find(|a| a.username == username)
            .cloned();
        Box::pin(async move { Ok(row) })
    }

    fn admin_account_create(
        &self,
        mut account: AdminAccount,
    ) -> BoxFuture<'_, Result<Option<u64>, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let id = if m
            .admin_accounts
            .iter()
            .any(|a| a.username == account.username)
        {
            None
        } else {
            account.id = m.admin_accounts.iter().map(|a| a.id).max().unwrap_or(0) + 1;
            let id = account.id;
            m.admin_accounts.push(account);
            Some(id)
        };
        Box::pin(async move { Ok(id) })
    }

    fn admin_account_password<'a>(
        &'a self,
        id: u64,
        hash: &'a str,
        at: u64,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.admin_accounts.iter_mut().find(|a| a.id == id).map(|a| {
            a.password_hash = hash.to_string();
            a.password_changed_at = at;
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn admin_account_lock(&self, id: u64, locked: bool) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.admin_accounts.iter_mut().find(|a| a.id == id).map(|a| {
            if locked {
                a.token_epoch += 1;
            }
            a.locked = locked;
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn admin_account_access<'a>(
        &'a self,
        id: u64,
        role: Role,
        perms: &'a [Perm],
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.admin_accounts.iter_mut().find(|a| a.id == id).map(|a| {
            a.role = role;
            a.perms = perms.to_vec();
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn admin_account_login(&self, id: u64, at: u64) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        if let Some(a) = m.admin_accounts.iter_mut().find(|a| a.id == id) {
            a.last_login_at = Some(at);
        }
        Box::pin(async move { Ok(()) })
    }

    fn admin_account_delete(&self, id: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let before = m.admin_accounts.len();
        m.admin_accounts.retain(|a| a.id != id);
        m.admin_refresh.retain(|t| t.account_id != id);
        let removed = m.admin_accounts.len() != before;
        Box::pin(async move { Ok(removed) })
    }

    fn admin_refresh_create(
        &self,
        mut t: AdminRefresh,
        keep: usize,
    ) -> BoxFuture<'_, Result<u64, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let now = t.created_at;
        m.admin_refresh.retain(|x| x.expires_at > now);
        // Lần đăng nhập còn sống của tài khoản (trừ lần của token này), mới trước.
        let mut live: Vec<(u64, String)> = Vec::new();
        for x in m
            .admin_refresh
            .iter()
            .filter(|x| x.account_id == t.account_id && x.family != t.family && x.used_at.is_none())
        {
            match live.iter_mut().find(|(_, f)| *f == x.family) {
                Some(e) => e.0 = e.0.max(x.created_at),
                None => live.push((x.created_at, x.family.clone())),
            }
        }
        live.sort_by(|a, b| b.0.cmp(&a.0));
        let drop: Vec<String> = live
            .into_iter()
            .skip(keep.saturating_sub(1))
            .map(|(_, f)| f)
            .collect();
        m.admin_refresh
            .retain(|x| !(x.account_id == t.account_id && drop.contains(&x.family)));
        t.id = m.admin_refresh.iter().map(|x| x.id).max().unwrap_or(0) + 1;
        let id = t.id;
        m.admin_refresh.push(t);
        Box::pin(async move { Ok(id) })
    }

    fn admin_refresh_get<'a>(
        &'a self,
        hash: &'a str,
    ) -> BoxFuture<'a, Result<Option<AdminRefresh>, StoreError>> {
        let row = self
            .inner
            .lock()
            .unwrap()
            .admin_refresh
            .iter()
            .find(|x| x.token_hash == hash)
            .cloned();
        Box::pin(async move { Ok(row) })
    }

    fn admin_refresh_use(&self, id: u64, at: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let ok = match m
            .admin_refresh
            .iter_mut()
            .find(|x| x.id == id && x.used_at.is_none())
        {
            Some(x) => {
                x.used_at = Some(at);
                true
            }
            None => false,
        };
        Box::pin(async move { Ok(ok) })
    }

    fn admin_refresh_revoke<'a>(
        &'a self,
        family: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let before = m.admin_refresh.len();
        m.admin_refresh.retain(|x| x.family != family);
        let n = (before - m.admin_refresh.len()) as u64;
        Box::pin(async move { Ok(n) })
    }

    fn admin_refresh_revoke_account<'a>(
        &'a self,
        account: u64,
        keep: Option<&'a str>,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let gone = |x: &AdminRefresh| x.account_id == account && keep != Some(x.family.as_str());
        let mut families: Vec<&str> = m
            .admin_refresh
            .iter()
            .filter(|x| gone(x) && x.used_at.is_none())
            .map(|x| x.family.as_str())
            .collect();
        families.sort_unstable();
        families.dedup();
        let n = families.len() as u64;
        m.admin_refresh.retain(|x| !gone(x));
        Box::pin(async move { Ok(n) })
    }

    fn admin_refresh_sessions(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<Vec<(u64, u64)>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let mut seen: Vec<(u64, &str)> = m
            .admin_refresh
            .iter()
            .filter(|x| x.used_at.is_none() && x.expires_at > now)
            .map(|x| (x.account_id, x.family.as_str()))
            .collect();
        seen.sort_unstable();
        seen.dedup();
        let mut out: Vec<(u64, u64)> = Vec::new();
        for (a, _) in seen {
            match out.last_mut() {
                Some((b, n)) if *b == a => *n += 1,
                _ => out.push((a, 1)),
            }
        }
        Box::pin(async move { Ok(out) })
    }

    fn mail_key_counts<'a>(
        &'a self,
        prefix: &'a str,
    ) -> BoxFuture<'a, Result<Vec<(String, u64)>, StoreError>> {
        let mut counts = std::collections::BTreeMap::<String, u64>::new();
        for (_, k) in self.mail.lock().unwrap().keys() {
            if k.starts_with(prefix) {
                *counts.entry(k.clone()).or_default() += 1;
            }
        }
        Box::pin(async move { Ok(counts.into_iter().collect()) })
    }

    fn mail_key_holders<'a>(
        &'a self,
        key: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<(Vec<Friend>, u64), StoreError>> {
        let mut ids: Vec<i64> = self
            .mail
            .lock()
            .unwrap()
            .keys()
            .filter(|(_, k)| k == key)
            .map(|(id, _)| *id)
            .collect();
        ids.sort_unstable();
        let m = self.inner.lock().unwrap();
        let total = ids.len() as u64;
        let rows = ids
            .into_iter()
            .skip(offset)
            .take(limit)
            .filter_map(|id| m.characters.iter().find(|c| c.id == id))
            .map(|c| Friend {
                id: c.id,
                name: c.name.clone(),
                level: c.level,
            })
            .collect();
        Box::pin(async move { Ok((rows, total)) })
    }
}
