//! Mã giới thiệu của `MemoryStore`: cùng luật với PostgreSQL (migration 0084). Bộ nhớ không giữ lúc tạo tài khoản: coi mọi tài
//! khoản như vừa tạo.

use std::collections::{BTreeMap, BTreeSet};

use game_core::common::text::fold;
use game_core::common::time::now_ms;
use game_core::model::Character;
use game_core::referral::Paid;
use game_core::wallet::{self, Currency};

use super::MemoryStore;
use crate::history::HistoryPage;
use crate::referral::*;
use crate::store::Store;
use crate::{BoxFuture, StoreError};

#[derive(Default)]
pub struct MemoryReferral {
    /// Mã của từng nhân vật.
    codes: BTreeMap<i64, String>,
    /// Theo người nhập mã: người giới thiệu, lúc nhập.
    links: BTreeMap<i64, (i64, u64)>,
    grants: Vec<ReferralGrant>,
}

impl MemoryReferral {
    fn paid(&self, inviter: i64, invitee: i64) -> u64 {
        self.of(inviter, invitee).map(|g| g.inviter_kim).sum()
    }

    fn of(&self, inviter: i64, invitee: i64) -> impl Iterator<Item = &ReferralGrant> {
        self.grants
            .iter()
            .filter(move |g| g.inviter == inviter && g.invitee == invitee)
    }

    /// Nhập mã gần nhất trước: người nhập, người giới thiệu, lúc nhập.
    fn newest(&self) -> Vec<(i64, i64, u64)> {
        let mut v: Vec<_> = self.links.iter().map(|(&e, &(i, at))| (e, i, at)).collect();
        v.sort_by_key(|&(e, _, at)| std::cmp::Reverse((at, e)));
        v
    }
}

impl MemoryStore {
    fn with_referral<R>(&self, f: impl FnOnce(&[Character], &mut MemoryReferral) -> R) -> R {
        let m = self.inner.lock().unwrap();
        let mut r = self.referral.lock().unwrap();
        // Như ON DELETE CASCADE: quan hệ mất theo nhân vật.
        let alive: BTreeSet<i64> = m.characters.iter().map(|c| c.id).collect();
        r.links
            .retain(|e, (i, _)| alive.contains(e) && alive.contains(i));
        r.codes.retain(|id, _| alive.contains(id));
        f(&m.characters, &mut r)
    }
}

fn find(list: &[Character], id: i64) -> Option<&Character> {
    list.iter().find(|c| c.id == id)
}

fn name(list: &[Character], id: i64) -> String {
    find(list, id).map_or(String::new(), |c| c.name.clone())
}

fn person(c: &Character) -> ReferralPerson {
    ReferralPerson {
        id: c.id,
        username: c.username.clone(),
        name: c.name.clone(),
        created_at: now_ms(),
    }
}

impl ReferralStore for MemoryStore {
    fn referral_person(
        &self,
        id: i64,
    ) -> BoxFuture<'_, Result<Option<ReferralPerson>, StoreError>> {
        let p = self.with_referral(|cs, _| find(cs, id).map(person));
        Box::pin(async move { Ok(p) })
    }

    fn referral_code(
        &self,
        id: i64,
        fresh: String,
    ) -> BoxFuture<'_, Result<Option<String>, StoreError>> {
        let code = self.with_referral(|cs, r| {
            if let Some(c) = r.codes.get(&id) {
                return Some(c.clone());
            }
            if find(cs, id).is_none() || r.codes.values().any(|c| *c == fresh) {
                return None;
            }
            r.codes.insert(id, fresh.clone());
            Some(fresh)
        });
        Box::pin(async move { Ok(code) })
    }

    fn referral_by_code<'a>(
        &'a self,
        code: &'a str,
    ) -> BoxFuture<'a, Result<Option<ReferralPerson>, StoreError>> {
        let p = self.with_referral(|cs, r| {
            let (&id, _) = r.codes.iter().find(|(_, c)| *c == code)?;
            find(cs, id).map(person)
        });
        Box::pin(async move { Ok(p) })
    }

    fn referral_of(&self, invitee: i64) -> BoxFuture<'_, Result<Option<ReferralLink>, StoreError>> {
        let l = self.with_referral(|cs, r| {
            r.links.get(&invitee).map(|&(inviter, at)| ReferralLink {
                inviter,
                name: name(cs, inviter),
                at,
            })
        });
        Box::pin(async move { Ok(l) })
    }

    fn referral_add(
        &self,
        invitee: i64,
        inviter: i64,
        at: u64,
    ) -> BoxFuture<'_, Result<ReferralAdd, StoreError>> {
        let added = self.with_referral(|cs, r| {
            if find(cs, invitee).is_none() || find(cs, inviter).is_none() {
                return ReferralAdd::Missing;
            }
            if r.links.get(&inviter).is_some_and(|l| l.0 == invitee) {
                return ReferralAdd::Mutual;
            }
            if r.links.contains_key(&invitee) {
                return ReferralAdd::Already;
            }
            r.links.insert(invitee, (inviter, at));
            ReferralAdd::Added
        });
        Box::pin(async move { Ok(added) })
    }

    fn referral_remove(&self, invitee: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let had = self.with_referral(|_, r| r.links.remove(&invitee).is_some());
        Box::pin(async move { Ok(had) })
    }

    fn referral_invited(
        &self,
        inviter: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<InvitedList, StoreError>> {
        let list = self.with_referral(|cs, r| {
            let mine: Vec<_> = r.newest().into_iter().filter(|x| x.1 == inviter).collect();
            InvitedList {
                total: mine.len() as u64,
                kim: r
                    .grants
                    .iter()
                    .filter(|g| g.inviter == inviter)
                    .map(|g| g.inviter_kim)
                    .sum(),
                rows: mine
                    .iter()
                    .take(limit)
                    .filter_map(|&(e, _, _)| {
                        find(cs, e).map(|c| Invited {
                            name: c.name.clone(),
                            level: c.level,
                            kim: r.paid(inviter, e),
                        })
                    })
                    .collect(),
            }
        });
        Box::pin(async move { Ok(list) })
    }

    fn referral_paid(&self, inviter: i64, invitee: i64) -> BoxFuture<'_, Result<Paid, StoreError>> {
        let paid = self.with_referral(|_, r| {
            let last = r.of(inviter, invitee).last();
            Paid {
                kim: r.paid(inviter, invitee),
                inviter_rest: last.map_or(0, |g| g.inviter_rest),
                invitee_rest: last.map_or(0, |g| g.invitee_rest),
            }
        });
        Box::pin(async move { Ok(paid) })
    }

    fn referral_grant<'a>(
        &'a self,
        tx_id: &'a str,
    ) -> BoxFuture<'a, Result<Option<ReferralGrant>, StoreError>> {
        let g = self.with_referral(|_, r| r.grants.iter().find(|g| g.tx_id == tx_id).cloned());
        Box::pin(async move { Ok(g) })
    }

    fn referral_grant_add(
        &self,
        g: ReferralGrant,
    ) -> BoxFuture<'_, Result<ReferralGrant, StoreError>> {
        let g = self.with_referral(|_, r| {
            if let Some(old) = r.grants.iter().find(|x| x.tx_id == g.tx_id) {
                return old.clone();
            }
            r.grants.push(g.clone());
            g
        });
        Box::pin(async move { Ok(g) })
    }

    fn referral_credit<'a>(
        &'a self,
        tx_id: &'a str,
        to: i64,
        kim: u64,
        mail_key: &'a str,
    ) -> BoxFuture<'a, Result<ReferralCredit, StoreError>> {
        Box::pin(async move {
            // Dấu "đã cộng" của `to` trong dòng thưởng còn chưa đặt.
            let open = |g: &ReferralGrant| {
                g.tx_id == tx_id
                    && ((g.inviter == to && !g.inviter_credited)
                        || (g.invitee == to && !g.invitee_credited))
            };
            if !self.with_referral(|_, r| r.grants.iter().any(open)) {
                return Ok(ReferralCredit::Gone);
            }
            let mailed = self
                .mail
                .lock()
                .unwrap()
                .keys()
                .any(|(c, k)| *c == to && k == mail_key);
            if mailed {
                return Ok(ReferralCredit::Mailed);
            }
            let mut balance = None;
            self.update_player(
                to,
                Box::new(|p| {
                    if wallet::fits(&p.character, Currency::Kim, kim) {
                        wallet::gain(&mut p.character, Currency::Kim, kim);
                        balance = Some(p.character.kim);
                    }
                }),
            )
            .await?;
            let Some(balance) = balance else {
                return Ok(ReferralCredit::Full);
            };
            self.with_referral(|_, r| {
                if let Some(g) = r.grants.iter_mut().find(|g| open(g)) {
                    g.inviter_credited |= g.inviter == to;
                    g.invitee_credited |= g.invitee == to;
                }
            });
            Ok(ReferralCredit::Done { balance })
        })
    }

    fn referral_rows<'a>(
        &'a self,
        search: Option<&'a str>,
        id: Option<i64>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<ReferralRow>, StoreError>> {
        let page = self.with_referral(|cs, r| {
            let q = search.map(fold);
            let all: Vec<ReferralRow> = r
                .newest()
                .into_iter()
                .map(|(invitee, inviter, at)| {
                    let sum = |f: fn(&ReferralGrant) -> u64| r.of(inviter, invitee).map(f).sum();
                    ReferralRow {
                        invitee,
                        invitee_name: name(cs, invitee),
                        inviter,
                        inviter_name: name(cs, inviter),
                        code: r.codes.get(&inviter).cloned().unwrap_or_default(),
                        at,
                        donations: r.of(inviter, invitee).count() as u64,
                        amount: sum(|g| g.amount),
                        inviter_kim: sum(|g| g.inviter_kim),
                        invitee_kim: sum(|g| g.invitee_kim),
                    }
                })
                .filter(|x| {
                    (q.is_none() && id.is_none())
                        || q.as_ref().is_some_and(|q| {
                            fold(&x.invitee_name).starts_with(q)
                                || fold(&x.inviter_name).starts_with(q)
                                || fold(&x.code) == *q
                        })
                        || id.is_some_and(|id| x.invitee == id || x.inviter == id)
                })
                .collect();
            HistoryPage {
                total: all.len() as u64,
                rows: all.into_iter().skip(offset).take(limit).collect(),
            }
        });
        Box::pin(async move { Ok(page) })
    }

    fn referral_stats(&self) -> BoxFuture<'_, Result<ReferralStats, StoreError>> {
        let s = self.with_referral(|_, r| {
            let inviters: BTreeSet<i64> = r.links.values().map(|l| l.0).collect();
            ReferralStats {
                links: r.links.len() as u64,
                inviters: inviters.len() as u64,
                donations: r.grants.len() as u64,
                amount: r.grants.iter().map(|g| g.amount).sum(),
                inviter_kim: r.grants.iter().map(|g| g.inviter_kim).sum(),
                invitee_kim: r.grants.iter().map(|g| g.invitee_kim).sum(),
            }
        });
        Box::pin(async move { Ok(s) })
    }

    fn referral_top(&self, limit: usize) -> BoxFuture<'_, Result<Vec<ReferralTop>, StoreError>> {
        let top = self.with_referral(|cs, r| {
            let ids: BTreeSet<i64> = r
                .links
                .values()
                .map(|l| l.0)
                .chain(r.grants.iter().map(|g| g.inviter))
                .collect();
            let mut v: Vec<ReferralTop> = ids
                .into_iter()
                .filter_map(|id| {
                    let mine = || r.grants.iter().filter(|g| g.inviter == id);
                    find(cs, id).map(|c| ReferralTop {
                        inviter: id,
                        name: c.name.clone(),
                        invited: r.links.values().filter(|l| l.0 == id).count() as u64,
                        amount: mine().map(|g| g.amount).sum(),
                        kim: mine().map(|g| g.inviter_kim).sum(),
                    })
                })
                .collect();
            v.sort_by_key(|t| (std::cmp::Reverse((t.kim, t.invited)), t.inviter));
            v.truncate(limit);
            v
        });
        Box::pin(async move { Ok(top) })
    }
}
