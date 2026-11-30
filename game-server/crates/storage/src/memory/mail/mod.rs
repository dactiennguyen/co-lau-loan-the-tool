//! Hòm thư của `MemoryStore`.

use std::collections::{HashMap, HashSet};

use game_core::data::Catalog;
use game_core::mail::*;

use super::MemoryStore;
use crate::{BoxFuture, MailStore, Store, StoreError};

/// Thư của `MemoryStore` (khoá riêng; thứ tự khoá: nhân vật → chợ → thư).
#[derive(Default)]
pub struct MemoryMail {
    last_id: u64,
    by_character: HashMap<i64, Vec<Mail>>,
    keys: HashSet<(i64, String)>,
}

impl MemoryMail {
    pub(crate) fn insert(&mut self, to: i64, mail: NewMail, now: u64) -> Option<Mail> {
        let mail = mail.clamped();
        if let Some(k) = &mail.key {
            if !self.keys.insert((to, k.clone())) {
                return None;
            }
        }
        self.last_id += 1;
        let m = mail.into_mail(self.last_id, now);
        self.by_character.entry(to).or_default().push(m.clone());
        Some(m)
    }

    fn of(&mut self, character_id: i64) -> &mut Vec<Mail> {
        self.by_character.entry(character_id).or_default()
    }
}

impl MailStore for MemoryStore {
    fn send_mail(
        &self,
        to: i64,
        mail: NewMail,
        now: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        Box::pin(async move {
            // Qua `update_player` để nhân vật không có thì báo lỗi như khoá ngoại của PostgreSQL.
            let mut sent = None;
            self.update_player(
                to,
                Box::new(|_| sent = self.mail.lock().unwrap().insert(to, mail, now)),
            )
            .await?;
            Ok(sent)
        })
    }

    fn mails(
        &self,
        character_id: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Mail>, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v: Vec<Mail> = book
            .of(character_id)
            .iter()
            .rev()
            .take(limit)
            .cloned()
            .collect();
        Box::pin(async move { Ok(v) })
    }

    fn open_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let found = book
            .of(character_id)
            .iter_mut()
            .find(|m| m.id == mail_id)
            .map(|m| {
                m.read = true;
                m.clone()
            });
        Box::pin(async move { Ok(found) })
    }

    fn has_unread(&self, character_id: i64) -> BoxFuture<'_, Result<bool, StoreError>> {
        let any = self
            .mail
            .lock()
            .unwrap()
            .of(character_id)
            .iter()
            .any(|m| !m.read);
        Box::pin(async move { Ok(any) })
    }

    fn claim_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        character_id: i64,
        pick: Pick,
        now: u64,
    ) -> BoxFuture<'a, Result<Claim, StoreError>> {
        Box::pin(async move {
            let mut done = Claim::default();
            self.update_player(
                character_id,
                Box::new(|p| {
                    let mut book = self.mail.lock().unwrap();
                    done = claim(
                        cat,
                        &mut p.character,
                        &mut p.bag,
                        book.of(character_id),
                        pick,
                        now,
                    );
                }),
            )
            .await?;
            Ok(done)
        })
    }

    fn delete_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<bool, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v = book.of(character_id);
        let before = v.len();
        v.retain(|m| m.id != mail_id);
        let gone = v.len() < before;
        Box::pin(async move { Ok(gone) })
    }

    fn delete_spent_mails(
        &self,
        character_id: i64,
        now: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v = book.of(character_id);
        let before = v.len();
        v.retain(|m| !m.spent(now));
        let n = (before - v.len()) as u32;
        Box::pin(async move { Ok(n) })
    }
}

#[cfg(test)]
mod tests;
