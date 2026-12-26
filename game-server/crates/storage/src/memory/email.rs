//! Cấu hình gửi email của `MemoryStore` (`crate::email`).

use std::collections::BTreeMap;

use game_core::recover::MailProvider;
use game_core::verify::gmail_key;

use super::MemoryStore;
use crate::{
    BoxFuture, EmailSettingsRow, EmailStore, StoreError, VerifiedGmail, VerifyCounts, VerifySaved,
    VerifySettingsRow,
};

impl EmailStore for MemoryStore {
    fn email_settings(&self) -> BoxFuture<'_, Result<Option<EmailSettingsRow>, StoreError>> {
        let row = self.email.lock().unwrap().clone();
        Box::pin(async move { Ok(row) })
    }

    fn email_settings_set(&self, row: EmailSettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        *self.email.lock().unwrap() = Some(row);
        Box::pin(async move { Ok(()) })
    }

    fn email_sent(
        &self,
        provider: MailProvider,
        day: i64,
    ) -> BoxFuture<'_, Result<(), StoreError>> {
        *self
            .email_sends
            .lock()
            .unwrap()
            .entry((provider.index(), day))
            .or_default() += 1;
        Box::pin(async move { Ok(()) })
    }

    fn email_sends_since(
        &self,
        from: i64,
    ) -> BoxFuture<'_, Result<Vec<crate::DaySends>, StoreError>> {
        let rows = self
            .email_sends
            .lock()
            .unwrap()
            .iter()
            .filter(|((_, day), _)| *day >= from)
            .map(|((p, day), sent)| (MailProvider::ALL[*p], *day, *sent))
            .collect();
        Box::pin(async move { Ok(rows) })
    }

    fn verify_settings(&self) -> BoxFuture<'_, Result<Option<VerifySettingsRow>, StoreError>> {
        let row = self.verify.lock().unwrap().clone();
        Box::pin(async move { Ok(row) })
    }

    fn verify_settings_set(&self, row: VerifySettingsRow) -> BoxFuture<'_, Result<(), StoreError>> {
        *self.verify.lock().unwrap() = Some(row);
        Box::pin(async move { Ok(()) })
    }

    fn set_verified<'a>(
        &'a self,
        username: &'a str,
        gmail: VerifiedGmail<'a>,
    ) -> BoxFuture<'a, Result<VerifySaved, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let used = gmail.key.map_or(0, |key| {
            m.accounts
                .values()
                .filter(|a| a.username != username && verified_key(a).as_deref() == Some(key))
                .count()
        });
        let r = if gmail.per_key > 0 && used >= gmail.per_key as usize {
            VerifySaved::KeyFull
        } else if let Some(a) = m
            .accounts
            .get_mut(username)
            .filter(|a| a.email == gmail.email)
        {
            a.email_verified_at = Some(gmail.at);
            VerifySaved::Done
        } else {
            VerifySaved::NoAccount
        };
        Box::pin(async move { Ok(r) })
    }

    fn clear_verified<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m
            .accounts
            .get_mut(username)
            .map(|a| a.email_verified_at = None);
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn verified_with<'a>(
        &'a self,
        key: &'a str,
        except: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let m = self.inner.lock().unwrap();
        let n = m
            .accounts
            .values()
            .filter(|a| a.username != except && verified_key(a).as_deref() == Some(key))
            .count() as u64;
        Box::pin(async move { Ok(n) })
    }

    fn register_account<'a>(
        &'a self,
        account: game_core::model::Account,
        key: &'a str,
        max: u32,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let same = |a: &&game_core::model::Account| gmail(a).as_deref() == Some(key);
        let r = if m.accounts.contains_key(&account.username) {
            Err(StoreError::UsernameTaken)
        } else if m.accounts.values().filter(same).count() >= max as usize {
            Ok(false)
        } else {
            m.accounts.insert(account.username.clone(), account);
            Ok(true)
        };
        Box::pin(async move { r })
    }

    fn registered_with<'a>(
        &'a self,
        key: &'a str,
        except: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        let m = self.inner.lock().unwrap();
        let n = m
            .accounts
            .values()
            .filter(|a| a.username != except && gmail(a).as_deref() == Some(key))
            .count() as u64;
        Box::pin(async move { Ok(n) })
    }

    fn set_email<'a>(
        &'a self,
        username: &'a str,
        email: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let found = m.accounts.get_mut(username).map(|a| {
            a.email = email.to_string();
            a.email_verified_at = None;
        });
        Box::pin(async move { Ok(found.is_some()) })
    }

    fn verify_counts(&self, per_key: u32) -> BoxFuture<'_, Result<VerifyCounts, StoreError>> {
        let m = self.inner.lock().unwrap();
        let (mut counts, mut keys) = (VerifyCounts::default(), BTreeMap::new());
        for a in m.accounts.values() {
            counts.total += 1;
            let verified = a.email_verified_at.is_some();
            counts.verified += u64::from(verified);
            match gmail(a) {
                Some(key) => {
                    let (v, u): &mut (u64, u64) = keys.entry(key).or_default();
                    *(if verified { v } else { u }) += 1;
                }
                None => counts.stuck += u64::from(!verified),
            }
        }
        if per_key > 0 {
            for (v, u) in keys.values() {
                counts.stuck += u.saturating_sub(u64::from(per_key).saturating_sub(*v));
            }
        }
        Box::pin(async move { Ok(counts) })
    }
}

/// Hòm Gmail của tài khoản; `None` khi cột email không phải Gmail (tài khoản cũ giữ số điện thoại).
fn gmail(a: &game_core::model::Account) -> Option<String> {
    a.email
        .ends_with(game_core::rules::GMAIL_DOMAIN)
        .then(|| gmail_key(&a.email))
}

/// Hòm Gmail của tài khoản đã xác minh (cột `email_key` của Postgres).
fn verified_key(a: &game_core::model::Account) -> Option<String> {
    a.email_verified_at.and_then(|_| gmail(a))
}
