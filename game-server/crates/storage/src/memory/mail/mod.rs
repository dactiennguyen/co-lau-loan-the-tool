//! Hòm thư của `MemoryStore`.

use std::collections::HashMap;

use game_core::data::Catalog;
use game_core::mail::send::{self, Draft, PostDone, Posted, Sent};
use game_core::mail::*;
use game_core::model::name_key;

use super::MemoryStore;
use crate::{BoxFuture, MailStore, Store, StoreError};

/// Thư của `MemoryStore` (khoá riêng; thứ tự khoá: nhân vật → chợ → thư).
#[derive(Default)]
pub struct MemoryMail {
    last_id: u64,
    by_character: HashMap<i64, Vec<Mail>>,
    /// Khoá chống trùng đã dùng `(nhân vật, khoá)` → (giờ dùng, mã thư).
    keys: HashMap<(i64, String), (u64, u64)>,
    /// Thư đã gửi `(người gửi, thư)`, theo thứ tự gửi.
    sent: Vec<(i64, Sent)>,
}

impl MemoryMail {
    pub(crate) fn insert(&mut self, to: i64, mail: NewMail, now: u64) -> Option<Mail> {
        let mail = mail.clamped();
        if let Some(k) = &mail.key {
            if self.keys.contains_key(&(to, k.clone())) {
                return None;
            }
            self.keys.insert((to, k.clone()), (now, self.last_id + 1));
        }
        self.last_id += 1;
        let m = mail.into_mail(self.last_id, now);
        self.by_character.entry(to).or_default().push(m.clone());
        Some(m)
    }

    /// Thư người chơi gửi từ `since`: (người gửi, tên người nhận lúc gửi, lúc gửi, tổng số món).
    pub(crate) fn sent_since(&self, since: u64) -> Vec<(i64, String, u64, u64)> {
        self.sent
            .iter()
            .filter(|(_, s)| s.sent_at >= since)
            .map(|(from, s)| {
                let items = s.items.iter().map(|i| i.qty as u64).sum();
                (*from, s.to.clone(), s.sent_at, items)
            })
            .collect()
    }

    /// Mọi khoá chống trùng đã dùng `(nhân vật, khoá)`.
    pub(crate) fn keys(&self) -> impl Iterator<Item = &(i64, String)> {
        self.keys.keys()
    }

    /// Khoá chống trùng kèm (giờ dùng, mã thư).
    pub(crate) fn keys_with(&self) -> impl Iterator<Item = (&(i64, String), &(u64, u64))> {
        self.keys.iter()
    }

    /// Thư `id` của nhân vật còn trong hòm thư.
    pub(crate) fn mail(&self, character_id: i64, id: u64) -> Option<&Mail> {
        self.by_character
            .get(&character_id)?
            .iter()
            .find(|m| m.id == id)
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
        #[cfg(feature = "fail-points")]
        let gate = self.send_mail_gate.lock().unwrap().take();
        Box::pin(async move {
            #[cfg(feature = "fail-points")]
            if let Some(gate) = gate {
                gate.await;
            }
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

    fn mail_by_key<'a>(
        &'a self,
        character_id: i64,
        key: &'a str,
    ) -> BoxFuture<'a, Result<Option<Mail>, StoreError>> {
        let book = self.mail.lock().unwrap();
        let found = book
            .keys
            .get(&(character_id, key.to_string()))
            .and_then(|&(_, id)| book.mail(character_id, id).cloned());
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
                    for (_, s) in book.sent.iter_mut() {
                        s.claimed |= done.claimed.contains(&s.id);
                    }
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
        now: u64,
    ) -> BoxFuture<'_, Result<Delete, StoreError>> {
        let mut book = self.mail.lock().unwrap();
        let v = book.of(character_id);
        let r = match v.iter().position(|m| m.id == mail_id) {
            None => Delete::NotFound,
            Some(i) if v[i].claimable(now) => Delete::HasGift,
            Some(i) => {
                v.remove(i);
                Delete::Deleted
            }
        };
        Box::pin(async move { Ok(r) })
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

    fn send_player_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        from: i64,
        draft: Draft,
        now: u64,
    ) -> BoxFuture<'a, Result<PostDone, StoreError>> {
        Box::pin(async move {
            let key = name_key(&draft.to);
            let found = self
                .inner
                .lock()
                .unwrap()
                .characters
                .iter()
                .find(|c| name_key(&c.name) == key)
                .map(|c| (c.id, c.name.clone()));
            let Some((to, to_name)) = found else {
                let name = draft.to.clone();
                return Ok(Err(MailError::NoSuchCharacter { name }.into()));
            };
            if to == from {
                return Ok(Err(MailError::SendToSelf.into()));
            }
            // Thay bằng kết quả của `send::take` khi `update_player` chạy hàm (người gửi có trong database).
            let mut out: PostDone = Err(MailError::NotFound.into());
            // Thứ tự khoá như mọi đường: `inner` (người gửi) → `mail`.
            self.update_player(
                from,
                Box::new(|p| {
                    let mut book = self.mail.lock().unwrap();
                    let since = now.saturating_sub(send::DAY_MS);
                    let recent = book
                        .sent
                        .iter()
                        .filter(|(s, m)| *s == from && m.sent_at > since)
                        .count();
                    let (mut c, mut bag) = (p.character.clone(), p.bag.clone());
                    out = send::take(cat, &mut c, &mut bag, &draft, recent).map(|items| {
                        let letter = send::letter(&c.name, &draft, items);
                        // Thư người chơi không có khoá chống trùng nên luôn thêm được.
                        let mail = book.insert(to, letter, now).unwrap_or_default();
                        book.sent.push((from, Sent::of(&to_name, &mail)));
                        let bag_before = std::mem::replace(&mut p.bag, bag.clone());
                        p.character = c;
                        Posted {
                            to,
                            to_name: to_name.clone(),
                            mail,
                            bag_before,
                            bag,
                        }
                    });
                }),
            )
            .await?;
            Ok(out)
        })
    }

    fn sent_mails(&self, from: i64, limit: usize) -> BoxFuture<'_, Result<Vec<Sent>, StoreError>> {
        let v: Vec<Sent> = self
            .mail
            .lock()
            .unwrap()
            .sent
            .iter()
            .rev()
            .filter(|(s, _)| *s == from)
            .take(limit)
            .map(|(_, m)| m.clone())
            .collect();
        Box::pin(async move { Ok(v) })
    }
}

#[cfg(test)]
mod tests;
