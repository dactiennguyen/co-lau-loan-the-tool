//! Giao dịch ủng hộ trong bộ nhớ (test). Khoá riêng `donations`, chỉ đọc `inner` khi không giữ khoá này.

use std::collections::BTreeMap;

use game_core::donate::{memo::fold, Donation, DonationStatus};
use game_core::wallet::{self, Currency};

use super::MemoryStore;
use crate::donate::*;
use crate::history::HistoryPage;
use crate::{BoxFuture, Store, StoreError};

fn add(t: &mut DonationTotals, d: &Donation) {
    t.count += 1;
    t.amount += d.amount;
    t.luong += d.luong;
}

impl MemoryStore {
    fn credited_between(&self, from: u64, to: u64) -> Vec<Donation> {
        self.donations
            .lock()
            .unwrap()
            .iter()
            .filter(|d| {
                d.status == DonationStatus::Credited && d.created_at >= from && d.created_at < to
            })
            .cloned()
            .collect()
    }
}

impl DonateStore for MemoryStore {
    fn donation_insert(
        &self,
        n: NewDonation,
    ) -> BoxFuture<'_, Result<(Donation, bool), StoreError>> {
        let r = {
            let mut list = self.donations.lock().unwrap();
            match list.iter().find(|d| d.tx_id == n.tx_id) {
                Some(d) => (d.clone(), false),
                None => {
                    let d = Donation {
                        id: list.len() as u64 + 1,
                        tx_id: n.tx_id,
                        description: n.description,
                        amount: n.amount,
                        incoming: n.incoming,
                        status: n.status,
                        username: n.username,
                        character_id: n.character_id,
                        luong: n.luong,
                        bonus_percent: n.bonus_percent,
                        promo: n.promo,
                        note: n.note,
                        actor: None,
                        created_at: n.at,
                        updated_at: n.at,
                    };
                    list.push(d.clone());
                    (d, true)
                }
            }
        };
        Box::pin(async move { Ok(r) })
    }

    fn donation(&self, id: u64) -> BoxFuture<'_, Result<Option<Donation>, StoreError>> {
        let d = self
            .donations
            .lock()
            .unwrap()
            .iter()
            .find(|d| d.id == id)
            .cloned();
        Box::pin(async move { Ok(d) })
    }

    fn donation_move<'a>(
        &'a self,
        id: u64,
        from: &'a [DonationStatus],
        set: DonationSet,
    ) -> BoxFuture<'a, Result<Option<Donation>, StoreError>> {
        let r = {
            let mut list = self.donations.lock().unwrap();
            list.iter_mut()
                .find(|d| d.id == id && from.contains(&d.status))
                .map(|d| {
                    set.apply(d);
                    d.clone()
                })
        };
        Box::pin(async move { Ok(r) })
    }

    fn donation_credit_wallet<'a>(
        &'a self,
        id: u64,
        from: &'a [DonationStatus],
        to: i64,
        luong: u64,
        mail_key: &'a str,
        set: DonationSet,
    ) -> BoxFuture<'a, Result<WalletCredit, StoreError>> {
        Box::pin(async move {
            let open = {
                let list = self.donations.lock().unwrap();
                list.iter().any(|d| d.id == id && from.contains(&d.status))
            };
            if !open {
                return Ok(WalletCredit::Gone);
            }
            let mailed = self
                .mail
                .lock()
                .unwrap()
                .keys()
                .any(|(c, k)| *c == to && k == mail_key);
            if mailed {
                return Ok(WalletCredit::Mailed);
            }
            let mut balance = None;
            self.update_player(
                to,
                Box::new(|p| {
                    if wallet::fits(&p.character, Currency::Luong, luong) {
                        wallet::gain(&mut p.character, Currency::Luong, luong);
                        balance = Some(p.character.luong);
                    }
                }),
            )
            .await?;
            let Some(balance) = balance else {
                return Ok(WalletCredit::Full);
            };
            let row = {
                let mut list = self.donations.lock().unwrap();
                list.iter_mut()
                    .find(|d| d.id == id && from.contains(&d.status))
                    .map(|d| {
                        set.apply(d);
                        d.clone()
                    })
            };
            Ok(match row {
                Some(row) => WalletCredit::Done {
                    row: Box::new(row),
                    balance,
                },
                None => WalletCredit::Gone,
            })
        })
    }

    fn donations<'a>(
        &'a self,
        f: &'a DonationFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<HistoryPage<Donation>, StoreError>> {
        let mut all: Vec<Donation> = self
            .donations
            .lock()
            .unwrap()
            .iter()
            .filter(|d| f.matches(d))
            .cloned()
            .collect();
        all.sort_by(|a, b| (b.created_at, b.id).cmp(&(a.created_at, a.id)));
        let total = all.len() as u64;
        let rows = all.into_iter().skip(offset).take(limit).collect();
        Box::pin(async move { Ok(HistoryPage { rows, total }) })
    }

    fn donations_of<'a>(
        &'a self,
        username: &'a str,
        limit: usize,
    ) -> BoxFuture<'a, Result<Vec<Donation>, StoreError>> {
        let mut all: Vec<Donation> = self
            .donations
            .lock()
            .unwrap()
            .iter()
            .filter(|d| d.incoming && d.username.as_deref() == Some(username))
            .cloned()
            .collect();
        all.sort_by(|a, b| (b.created_at, b.id).cmp(&(a.created_at, a.id)));
        all.truncate(limit);
        Box::pin(async move { Ok(all) })
    }

    fn donation_days(
        &self,
        from: u64,
        to: u64,
    ) -> BoxFuture<'_, Result<Vec<DonationDay>, StoreError>> {
        let mut days: BTreeMap<i64, DonationTotals> = BTreeMap::new();
        for d in self.credited_between(from, to) {
            add(days.entry(vn_day_of(d.created_at)).or_default(), &d);
        }
        let out = days
            .into_iter()
            .map(|(day, totals)| DonationDay { day, totals })
            .collect();
        Box::pin(async move { Ok(out) })
    }

    fn donation_top(
        &self,
        from: u64,
        to: u64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Donor>, StoreError>> {
        let mut by: BTreeMap<String, DonationTotals> = BTreeMap::new();
        for d in self.credited_between(from, to) {
            if let Some(u) = &d.username {
                add(by.entry(u.clone()).or_default(), &d);
            }
        }
        let names: BTreeMap<String, String> = {
            let m = self.inner.lock().unwrap();
            m.characters
                .iter()
                .map(|c| (c.username.clone(), c.name.clone()))
                .collect()
        };
        let mut out: Vec<Donor> = by
            .into_iter()
            .map(|(username, totals)| Donor {
                name: names.get(&username).cloned().unwrap_or_default(),
                username,
                totals,
            })
            .collect();
        out.sort_by(|a, b| {
            b.totals
                .amount
                .cmp(&a.totals.amount)
                .then(a.username.cmp(&b.username))
        });
        out.truncate(limit);
        Box::pin(async move { Ok(out) })
    }

    fn donation_pending(&self) -> BoxFuture<'_, Result<DonationTotals, StoreError>> {
        let mut t = DonationTotals::default();
        for d in self.donations.lock().unwrap().iter() {
            if d.status.pending() {
                add(&mut t, d);
            }
        }
        Box::pin(async move { Ok(t) })
    }

    fn donation_last(&self) -> BoxFuture<'_, Result<Option<u64>, StoreError>> {
        let last = self
            .donations
            .lock()
            .unwrap()
            .iter()
            .map(|d| d.created_at)
            .max();
        Box::pin(async move { Ok(last) })
    }

    fn donate_webhook_key(&self) -> BoxFuture<'_, Result<Option<WebhookKeyRow>, StoreError>> {
        let k = self.donate_key.lock().unwrap().clone();
        Box::pin(async move { Ok(k) })
    }

    fn donate_webhook_key_set(
        &self,
        key: Option<WebhookKeyRow>,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        *self.donate_key.lock().unwrap() = key;
        Box::pin(async move { Ok(()) })
    }

    fn donation_sum<'a>(
        &'a self,
        username: &'a str,
        from: u64,
        to: u64,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let sum = self
            .credited_between(from, to)
            .iter()
            .filter(|d| d.incoming && d.username.as_deref() == Some(username))
            .map(|d| d.amount)
            .sum();
        Box::pin(async move { Ok(sum) })
    }

    fn donation_had<'a>(
        &'a self,
        username: &'a str,
        from: u64,
        to: u64,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let had = self.donations.lock().unwrap().iter().any(|d| {
            d.incoming
                && d.username.as_deref() == Some(username)
                && GIFTED.contains(&d.status)
                && d.created_at >= from
                && d.created_at < to
        });
        Box::pin(async move { Ok(had) })
    }

    fn donate_milestone_add(
        &self,
        mut m: MilestoneGrant,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        let added = {
            let mut list = self.donate_milestones.lock().unwrap();
            let dup = list
                .iter()
                .any(|x| x.username == m.username && x.window == m.window && x.amount == m.amount);
            if !dup {
                m.id = list.len() as u64 + 1;
                list.push(m);
            }
            !dup
        };
        Box::pin(async move { Ok(added) })
    }

    fn donate_milestones(
        &self,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<HistoryPage<MilestoneGrant>, StoreError>> {
        let mut all = self.donate_milestones.lock().unwrap().clone();
        all.sort_by(|a, b| (b.at, b.id).cmp(&(a.at, a.id)));
        let total = all.len() as u64;
        let rows = all.into_iter().skip(offset).take(limit).collect();
        Box::pin(async move { Ok(HistoryPage { rows, total }) })
    }

    fn donation_accounts<'a>(
        &'a self,
        folded: &'a str,
    ) -> BoxFuture<'a, Result<Vec<AccountMatch>, StoreError>> {
        let out = {
            let m = self.inner.lock().unwrap();
            let mut v: Vec<AccountMatch> = m
                .accounts
                .keys()
                .filter(|u| fold(u) == folded)
                .map(|u| {
                    let c = m.characters.iter().find(|c| &c.username == u).map(|c| c.id);
                    (u.clone(), c)
                })
                .collect();
            v.sort();
            v
        };
        Box::pin(async move { Ok(out) })
    }
}
