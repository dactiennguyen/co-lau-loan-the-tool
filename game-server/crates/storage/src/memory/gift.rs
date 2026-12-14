//! Mã quà tặng của `MemoryStore`: cùng luật với PostgreSQL (migration 0028).

use std::collections::BTreeMap;

use super::MemoryStore;
use crate::gift::{stat_key, vn_day};
use crate::{
    BatchCode, BoxFuture, Claimed, GiftBatch, GiftClaim, GiftKeyStat, GiftStats, GiftStore,
    StoreError,
};

/// (lô, người dùng, lúc dùng) của một mã.
type CodeRow = (i64, Option<i64>, Option<u64>);

/// Khoá riêng; thứ tự khoá: nhân vật → mã quà → thư.
#[derive(Default)]
pub struct MemoryGift {
    batches: Vec<GiftBatch>,
    /// Mã → (lô, người dùng, lúc dùng).
    codes: BTreeMap<String, CodeRow>,
}

impl MemoryGift {
    fn counted(&self, b: &GiftBatch) -> GiftBatch {
        let mut b = b.clone();
        let mine = self.codes.values().filter(|c| c.0 == b.id);
        (b.total, b.used) = mine.fold((0, 0), |(t, u), c| (t + 1, u + c.2.is_some() as u64));
        b
    }
}

impl MemoryStore {
    fn name_of(&self, id: Option<i64>) -> Option<String> {
        let id = id?;
        let m = self.inner.lock().unwrap();
        m.characters
            .iter()
            .find(|c| c.id == id)
            .map(|c| c.name.clone())
    }

    fn code_row(&self, code: &str, row: &CodeRow) -> BatchCode {
        BatchCode {
            code: code.to_string(),
            used_by: row.1,
            used_name: self.name_of(row.1),
            used_at: row.2,
        }
    }
}

impl GiftStore for MemoryStore {
    fn gift_stats(&self, since: u64) -> BoxFuture<'_, Result<GiftStats, StoreError>> {
        let mail = self.mail.lock().unwrap();
        let mut keys = BTreeMap::<String, GiftKeyStat>::new();
        let mut daily = BTreeMap::<(i64, bool), u64>::new();
        for ((who, k), &(at, mail_id)) in mail.keys_with() {
            let Some(sk) = stat_key(k) else { continue };
            let batch = sk.starts_with(crate::gift::BATCH_KEY);
            let e = keys.entry(sk.to_string()).or_insert_with(|| GiftKeyStat {
                key: sk.to_string(),
                used: 0,
                unclaimed: 0,
                last_at: None,
            });
            e.used += 1;
            e.last_at = e.last_at.max(Some(at));
            if mail.mail(*who, mail_id).is_some_and(|m| !m.claimed) {
                e.unclaimed += 1;
            }
            if at >= since {
                *daily.entry((vn_day(at), batch)).or_default() += 1;
            }
        }
        let stats = GiftStats {
            keys: keys.into_values().collect(),
            daily: daily.into_iter().map(|((d, b), n)| (d, b, n)).collect(),
        };
        Box::pin(async move { Ok(stats) })
    }

    fn claim_gift(&self, c: GiftClaim, now: u64) -> BoxFuture<'_, Result<Claimed, StoreError>> {
        let r = (|| {
            let Some(key) = c.mail.key.clone() else {
                return Err(StoreError::Backend("thư quà thiếu khoá".into()));
            };
            if !self
                .inner
                .lock()
                .unwrap()
                .characters
                .iter()
                .any(|x| x.id == c.to)
            {
                return Err(StoreError::Backend(format!("không có nhân vật {}", c.to)));
            }
            let mut gift = self.gift.lock().unwrap();
            let mut mail = self.mail.lock().unwrap();
            if mail.keys().any(|(id, k)| *id == c.to && *k == key) {
                return Ok(Claimed::Used);
            }
            if c.max_uses > 0
                && mail.keys().filter(|(_, k)| *k == key).count() >= c.max_uses as usize
            {
                return Ok(Claimed::SoldOut);
            }
            if let Some(code) = &c.batch_code {
                match gift.codes.get(code) {
                    Some((_, _, None)) => {}
                    _ => return Ok(Claimed::Taken),
                }
            }
            let Some(sent) = mail.insert(c.to, c.mail, now) else {
                return Ok(Claimed::Used);
            };
            if let Some(code) = &c.batch_code {
                if let Some(row) = gift.codes.get_mut(code) {
                    (row.1, row.2) = (Some(c.to), Some(now));
                }
            }
            Ok(Claimed::Sent(sent))
        })();
        Box::pin(async move { r })
    }

    fn gift_batch_insert(&self, batch: GiftBatch) -> BoxFuture<'_, Result<GiftBatch, StoreError>> {
        let mut g = self.gift.lock().unwrap();
        let id = g.batches.iter().map(|b| b.id).max().unwrap_or(0) + 1;
        let b = GiftBatch {
            id,
            total: 0,
            used: 0,
            ..batch
        };
        g.batches.push(b.clone());
        Box::pin(async move { Ok(b) })
    }

    fn gift_batch_add_codes(
        &self,
        batch: i64,
        codes: Vec<String>,
    ) -> BoxFuture<'_, Result<Vec<String>, StoreError>> {
        let mut g = self.gift.lock().unwrap();
        let r = if g.batches.iter().any(|b| b.id == batch) {
            let mut added = Vec::new();
            for code in codes {
                if !g.codes.contains_key(&code) {
                    g.codes.insert(code.clone(), (batch, None, None));
                    added.push(code);
                }
            }
            Ok(added)
        } else {
            Err(StoreError::Backend(format!("không có lô {batch}")))
        };
        Box::pin(async move { r })
    }

    fn gift_batches(&self) -> BoxFuture<'_, Result<Vec<GiftBatch>, StoreError>> {
        let g = self.gift.lock().unwrap();
        let v: Vec<GiftBatch> = g.batches.iter().rev().map(|b| g.counted(b)).collect();
        Box::pin(async move { Ok(v) })
    }

    fn gift_batch(&self, id: i64) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>> {
        let g = self.gift.lock().unwrap();
        let b = g.batches.iter().find(|b| b.id == id).map(|b| g.counted(b));
        Box::pin(async move { Ok(b) })
    }

    fn gift_batch_of_code<'a>(
        &'a self,
        code: &'a str,
    ) -> BoxFuture<'a, Result<Option<(GiftBatch, BatchCode)>, StoreError>> {
        let found = {
            let g = self.gift.lock().unwrap();
            g.codes.get(code).and_then(|row| {
                let b = g.batches.iter().find(|b| b.id == row.0)?;
                Some((g.counted(b), *row))
            })
        };
        let r = found.map(|(b, row)| (b, self.code_row(code, &row)));
        Box::pin(async move { Ok(r) })
    }

    fn gift_batch_codes(
        &self,
        batch: i64,
        used: Option<bool>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<(Vec<BatchCode>, u64), StoreError>> {
        let rows: Vec<(String, CodeRow)> = {
            let g = self.gift.lock().unwrap();
            g.codes
                .iter()
                .filter(|(_, r)| r.0 == batch && used.is_none_or(|u| r.2.is_some() == u))
                .map(|(k, r)| (k.clone(), *r))
                .collect()
        };
        let total = rows.len() as u64;
        let page = rows
            .iter()
            .skip(offset)
            .take(limit)
            .map(|(k, r)| self.code_row(k, r))
            .collect();
        Box::pin(async move { Ok((page, total)) })
    }

    fn gift_batch_set_disabled(
        &self,
        id: i64,
        disabled: bool,
    ) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>> {
        let mut g = self.gift.lock().unwrap();
        let b = g.batches.iter_mut().find(|b| b.id == id).map(|b| {
            b.disabled = disabled;
            b.clone()
        });
        let b = b.map(|b| g.counted(&b));
        Box::pin(async move { Ok(b) })
    }

    fn gift_batch_set_time(
        &self,
        id: i64,
        from: Option<String>,
        until: Option<String>,
    ) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>> {
        let mut g = self.gift.lock().unwrap();
        let b = g.batches.iter_mut().find(|b| b.id == id).map(|b| {
            (b.template.from, b.template.until) = (from, until);
            b.clone()
        });
        let b = b.map(|b| g.counted(&b));
        Box::pin(async move { Ok(b) })
    }
}
